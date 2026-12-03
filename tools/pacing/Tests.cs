using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Text.Json;
using SalvageRun.Orbit.Sim;

// 🧪 헤드리스 반복 테스트 (09-25 사장님 「반복 테스트 가능해? 헤드리스」) — 유니티 없이 게임 규칙(Sim)만 돌린다.
//
//   dotnet run -c Release -- test          씨앗 12 · 퍼징 30 · 저장 · 구역 · 무한 궤도
//   dotnet run -c Release -- test 50       씨앗 50 (퍼징도 50)
//
// 통과 = 오류 없음 + 규칙 검사(돈 · 빚 · 칸 레벨 · 가격 · 구역)가 한 번도 안 깨짐. 실패하면 씨앗과 걸음을 찍는다.
static class Tests
{
    static int fails;
    static void Fail(string what) { fails++; if (fails <= 30) Console.WriteLine("  ✗ " + what); }
    static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

    static void SpinBarrel()
    {
        var sim = new SweepSim(null, null, 901);
        sim.S.lv[Ix("c_spin")] = 1;
        sim.StartRun(); sim.R.fuel = sim.R.max = 999; sim.MouseHeld = true;
        for (int i = 0; i < 125; i++) sim.Tick(1.0 / 60, 5000, 5000, true, false);
        if (Math.Abs(sim.SpinFrac - 1) > 1e-9 || Math.Abs(sim.SpinMax - 0.3) > 1e-9) Fail("예열 포신 2초 예열");
        sim.MouseHeld = false;
        for (int i = 0; i < 60; i++) sim.Tick(1.0 / 60, 5000, 5000, true, false);
        if (sim.SpinFrac > 1e-9) Fail("예열 포신 냉각");
        var restored = new SweepSim(sim.S, sim.M, 902);
        if (restored.Lv("c_spin") != 1 || restored.S.version != 34) Fail("예열 포신 저장 왕복");
    }

    static void Brink()
    {
        var sim = new SweepSim(null, null, 903);
        sim.S.lv[Ix("e_brink")] = 1;
        sim.StartRun(); sim.R.fuel = 3;
        var junk = sim.R.junk.First(d => !d.dead && d.sig != SweepSim.GateSig && d.k != SweepSim.Fuel && d.k != SweepSim.Tank && SweepSim.Types[d.k].val > 0);
        sim.DebugKill(junk);
        if (!sim.R.brinkSaid || sim.R.Earned <= 0) Fail("벼랑 끝 발동");
        var plain = new SweepSim(null, null, 903);
        plain.StartRun(); plain.R.fuel = 3;
        var same = plain.R.junk.First(d => !d.dead && d.sig != SweepSim.GateSig && d.k != SweepSim.Fuel && d.k != SweepSim.Tank && SweepSim.Types[d.k].val > 0);
        plain.DebugKill(same);
        if (Math.Abs(sim.R.Earned - 2 * plain.R.Earned) > 1e-6) Fail("벼랑 끝 값 두 배");
        var restored = new SweepSim(sim.S, sim.M, 904);
        if (restored.Lv("e_brink") != 1 || restored.S.version != 34) Fail("벼랑 끝 저장 왕복");
    }

    public static int RunAll(int n)
    {
        var sw = Stopwatch.StartNew();
        Console.WriteLine($"🧪 헤드리스 테스트 — 씨앗 {n}");
        Section("1. 봇이 끝까지 간다", () => Bots(n));
        Section("2. 무작위 손 (퍼징)", () => Fuzz(n));
        Section("3. 저장 판 버전", Migration);
        Section("4. 행성 관문 · 한도", Zones);
        Section("5. 무한 궤도", Endless);
        Section("6. 파산만 거듭하기 · 다시 불러오기", () => Bankrupts(Math.Max(3, n / 4)));
        Section("7. 무한 궤도 60층", DeepEndless);
        Section("8. 가게 소모품", Consumables);
        Section("9. 수동 사격", () => Clicks(Math.Max(4, n / 2)));
        Section("10. 트리 자동 배치 — 겹침 금지", TreeLayout);
        Section("10b. Tree rules", TreeRules);
        Section("11. 행성 특성 — 행성마다 나오나", Traits);
        Section("12. 배 — 값 오르는 순 · 작살선 구매 · 전용 칸은 그 배에서만", Ships);
        Section("13. 작살선 욘두 화살 — 커서 아래 첫 방 · 꺾여 이어 튐", Yondu);
        Section("14. 궤도 포격 — 칸 사면 발동 · 늦게 떨어져 피해", OrbStrike);
        Section("15. 새 주포 · 보조 무기 · 자석 삭제", ModernWeapons);
        Section("16. 예열 포신", SpinBarrel);
        Section("17. 벼랑 끝", Brink);
        Section("18. 보조 무기 피해 70%", SideDamage);
        Section("19. 초신성 씨앗 · 쌍둥이 · 저장", Nova);
        Section("20. 새 회사 트리 첫 연출 저장", TreeIntroSave);
        Section("21. 피해 집계 — 드론 · 폭발 · 행성 특성", DamageAttribution);
        Section("22. 플레이 기록 — 지정 파일 격리 · 손상 줄 · 재로딩", HandProfiles);
        Section("23. 저장 값 검증 — 손상된 숫자 · 진행 · 버전", SaveValidation);
        Section("24. 새 스킬 다섯 칸 효과", NewSkills);
        Console.WriteLine();
        Console.WriteLine(fails == 0 ? $"✅ 모두 통과 ({sw.Elapsed.TotalSeconds:0}초)" : $"❌ 실패 {fails}건 ({sw.Elapsed.TotalSeconds:0}초)");
        return fails == 0 ? 0 : 1;
    }
    static void SideDamage()
    {
        for (int cat = 1; cat <= 7; cat++) if (SweepSim.SideDamage(100, cat) != 70) Fail("보조 피해 분류 " + cat);
        if (SweepSim.SideDamage(100, SweepSim.OrbCat) != 70) Fail("궤도 포격 피해");
        foreach (int cat in new[] { 0, SweepSim.DroneCat, SweepSim.BlastCat, SweepSim.HoleCat, SweepSim.TraitCat, SweepSim.NovaCat }) if (SweepSim.SideDamage(100, cat) != 100) Fail("보조 외 피해 분류 " + cat);
        var sim = new SweepSim(null, null, 701); sim.S.lv[Ix("w_laser")] = 1;
        if (Math.Abs(sim.ProcChance(1) - SweepSim.ProcBase[1] * SweepSim.ProcK) > 1e-9) Fail("발동률 변경");
    }
    static void SaveValidation()
    {
        SweepSaveValidation.Validate(new SweepState(), new SweepMeta());
        void Reject(Action<SweepState, SweepMeta> corrupt, string name)
        {
            var s = new SweepState(); var m = new SweepMeta(); corrupt(s, m);
            try { SweepSaveValidation.Validate(s, m); Fail("손상 저장 허용: " + name); }
            catch (FormatException) { }
        }
        Reject((s, m) => s.cash = double.NaN, "NaN 돈");
        Reject((s, m) => s.debt = double.PositiveInfinity, "무한 빚");
        Reject((s, m) => m.credit = -1, "음수 신용");
        Reject((s, m) => s.lv[0] = -1, "음수 강화");
        Reject((s, m) => s.orbit = 999, "없는 행성");
        Reject((s, m) => s.bill = -1, "음수 청구서");
        Reject((s, m) => s.version = 999, "미래 저장");
        Reject((s, m) => m.history = null, "회사 기록 없음");
        Reject((s, m) => s.lv = new int[129], "34판 칸 수");
    }

    static void NewSkills()
    {
        Junk Target(SweepSim sim, int hp, double x = SweepSim.EX, double y = SweepSim.EY)
        {
            var d = new Junk { id = 9000 + sim.R.junk.Count, k = SweepSim.Chip, hp = hp, max = hp, x = x, y = y, free = true, fade = 1 };
            sim.R.junk.Add(d); return d;
        }
        SweepSim Empty(int seed)
        {
            var sim = new SweepSim(null, null, seed); sim.StartRun(); sim.R.junk.Clear(); sim.R.pend.Clear(); sim.R.drones.Clear(); sim.R.fuel = sim.R.max = 999; return sim;
        }
        var first = Empty(1801); first.S.lv[Ix("c_first")] = 1;
        var d1 = Target(first, 100000); first.ClickShot(d1.x, d1.y); int hit1 = d1.max - d1.hp;
        first.R.clickCd = 0; first.ClickShot(d1.x, d1.y); int hit2 = d1.max - d1.hp - hit1;
        if (hit1 != 2 * hit2 || !d1.mainHit) Fail("첫 발 강타 피해가 잔해마다 한 번 적용되지 않음");
        var plain = Empty(1802); var twin = Empty(1802); twin.S.lv[Ix("c_twin")] = 1;
        Target(plain, 100000); Target(twin, 100000);
        plain.ClickShot(SweepSim.EX, SweepSim.EY); twin.ClickShot(SweepSim.EX, SweepSim.EY);
        if (twin.Events.Count(e => e.kind == SwEv.Strike) != 2 * plain.Events.Count(e => e.kind == SwEv.Strike) || Math.Abs(twin.R.fuel - plain.R.fuel) > 1e-9 || Math.Abs(twin.GateShotDmg - 2 * plain.GateShotDmg) > 1e-9) Fail("쌍열 포신 두 발·연료·관문 식");
        var king = Empty(1806); king.S.lv[Ix("d_king")] = 1;
        int droneDamage = king.DroneDmg;
        king.R.drones.Add(new Drone { x = SweepSim.EX, y = SweepSim.EY, cd = 0 });
        king.R.drones.Add(new Drone { x = SweepSim.EX, y = SweepSim.EY, cd = 999 });
        var kingTarget = Target(king, droneDamage * 2);
        king.Tick(0.01, SweepSim.EX, SweepSim.EY, false, false);
        if (!kingTarget.dead) Fail("대왕 드론 첫 기체 피해 ×3");
        king.R.drones[0].cd = 999; king.R.drones[1].cd = 0;
        var regularTarget = Target(king, droneDamage * 2);
        king.Tick(0.01, SweepSim.EX, SweepSim.EY, false, false);
        if (regularTarget.dead || regularTarget.hp != regularTarget.max) Fail("대왕 드론 외 기체 피해 유지");
        var home = Empty(1803); home.S.lv[Ix("d_home")] = 1; home.R.drones.Add(new Drone { x = SweepSim.EX, y = SweepSim.EY, cd = 999 });
        var collected = Target(home, 100000, 631, 376); home.R.fuel = 0; home.Tick(1.4, 5000, 5000, false, false);
        if (!home.R.over || !collected.dead || home.R.earnDrone <= 0 || !home.Events.Any(e => e.kind == SwEv.Blast)) Fail($"귀환 폭발 파괴·값·이펙트 over={home.R.over} dead={collected.dead} earned={home.R.earnDrone} blast={home.Events.Any(e => e.kind == SwEv.Blast)} drone=({home.R.drones[0].x:0},{home.R.drones[0].y:0})");
        var after = Empty(1804); after.S.lv[Ix("b_after")] = 1; after.R.holding = true; after.R.hx = SweepSim.EX; after.R.hy = SweepSim.EY; after.R.holdT = SweepSim.HoleDur;
        after.Tick(0.01, 5000, 5000, false, false);
        var wave = after.R.pend.FirstOrDefault(p => p.after);
        if (wave == null) Fail("여진 예약 없음");
        else
        {
            var victim = Target(after, 100000); int hp = victim.hp;
            after.Tick(0.5, 5000, 5000, false, false);
            if (victim.hp >= hp || after.R.pend.Any(p => p.after) || !after.Events.Any(e => e.kind == SwEv.Blast && e.k == 6)) Fail("여진 피해·이펙트");
        }
        var old = new SweepState { version = 33, lv = new int[129] };
        old.lv[Ix("c_double")] = old.lv[Ix("c_magnet")] = old.lv[Ix("b_chain")] = old.lv[Ix("d_grade")] = 1;
        var moved = new SweepSim(old, null, 1805);
        if (moved.S.version != 34 || moved.Lv("c_first") != 1 || moved.Lv("c_twin") != 1 || moved.Lv("b_after") != 1 || moved.Lv("d_home") != 0 || moved.Lv("d_king") != 1) Fail("34판 뒤 칸 이주");
    }

    static void HandProfiles()
    {
        string dir = Path.Combine(Path.GetTempPath(), "salvage-hand-" + Guid.NewGuid().ToString("N"));
        string oldHand = Environment.GetEnvironmentVariable("HAND"), oldLog = Environment.GetEnvironmentVariable("HANDLOG");
        bool on = Hand.On; int rows = Hand.Rows; string source = Hand.SourcePath;
        double[][] values = { (double[])Hand.Rate.Clone(), (double[])Hand.Held.Clone(), (double[])Hand.GateAim.Clone() }; var counts = (int[])Hand.N.Clone();
        try
        {
            Directory.CreateDirectory(dir); string path = Path.Combine(dir, "sample.tsv");
            string head = "청구서\t초당누름\t누른%\t관문초\t관문노림%\t판초\n";
            File.WriteAllText(path, head + string.Concat(Enumerable.Repeat("0\t2\t50\t10\t25\t20\n", 5)) + "0\t3\t90\n0\tNaN\t50\t10\t20\t20\n0\t2\t101\t10\t20\t20\n");
            Environment.SetEnvironmentVariable("HAND", "1"); Environment.SetEnvironmentVariable("HANDLOG", path);
            Hand.Load();
            if (!Hand.On || Hand.Rows != 5 || Hand.Rate[0] != 2 || Hand.Held[0] != 0.5 || Hand.GateAim[0] != 0.25) Fail("지정한 기록 외 자료 혼합 또는 잘린/손상 줄 허용");
            Hand.Load(); if (Hand.Rows != 5) Fail("기록을 다시 읽을 때 누적됨");
            File.WriteAllText(path, head + string.Concat(Enumerable.Repeat("0\t1\t20\t10\t25\t20\n", 30)) + string.Concat(Enumerable.Repeat("5\t6\t75\t10\t50\t20\n", 3)));
            Hand.Load();
            if (Hand.Rate[12] != 6 || Hand.Held[12] != 0.75 || Hand.GateAim[12] != 0.5) Fail("후반 미관측 구간을 초반 반복 기록으로 추정함");
            Environment.SetEnvironmentVariable("HANDLOG", Path.Combine(dir, "missing.tsv"));
            try { Hand.Load(); Fail("없는 지정 파일을 자동 사격으로 대체함"); } catch (FileNotFoundException) { }
            Environment.SetEnvironmentVariable("HANDLOG", path); File.WriteAllText(path, head);
            try { Hand.Load(); Fail("빈 지정 파일을 자동 사격으로 대체함"); } catch (InvalidDataException) { }
            Environment.SetEnvironmentVariable("HAND", "0"); Hand.Load();
            if (Hand.On || Hand.Rows != 0 || Hand.Rate.Any(v => v != 0)) Fail("기록 사용 해제 뒤 예전 프로필이 남음");
        }
        finally
        {
            Environment.SetEnvironmentVariable("HAND", oldHand); Environment.SetEnvironmentVariable("HANDLOG", oldLog);
            Hand.On = on; Hand.Rows = rows; Hand.SourcePath = source;
            Array.Copy(values[0], Hand.Rate, 13); Array.Copy(values[1], Hand.Held, 13); Array.Copy(values[2], Hand.GateAim, 13); Array.Copy(counts, Hand.N, 13);
            if (File.Exists(Path.Combine(dir, "sample.tsv"))) File.Delete(Path.Combine(dir, "sample.tsv"));
            if (Directory.Exists(dir)) Directory.Delete(dir);
        }
    }

    static void DamageAttribution()
    {
        SweepSim EmptyRun(int seed)
        {
            var sim = new SweepSim(null, null, seed);
            sim.StartRun(); sim.R.junk.Clear(); sim.R.drones.Clear(); sim.R.pend.Clear();
            sim.ManualFire = true; sim.FireHeld = false;
            return sim;
        }
        Junk Target(SweepSim sim, int hp, double x = 480, double y = 310)
        {
            var target = new Junk { id = 9000 + sim.R.junk.Count, k = SweepSim.Chip, hp = hp, max = hp, x = x, y = y, free = true, fade = 1 };
            sim.R.junk.Add(target); return target;
        }
        void Only(SweepSim sim, int category, double damage, string name)
        {
            if (sim.R.dmgBy[category] != damage || sim.R.dmgBy.Where((v, i) => i != category).Any(v => v != 0)) Fail(name + " 피해가 다른 항목에 집계됨");
        }
        var drone = EmptyRun(931);
        double mid = (SweepSim.Orbits[0].bi + drone.Bo) / 2;
        var chip = Target(drone, 1, SweepSim.EX + mid, SweepSim.EY);
        drone.DebugDrones(1); drone.R.drones[0].cd = 0;
        drone.Tick(1.0 / 60, 5000, 5000, false, false);
        if (!chip.dead) Fail("드론 집계 시험 표적이 살아 있음");
        Only(drone, 9, 1, "드론");

        var blast = EmptyRun(932); var tough = Target(blast, 1000000);
        blast.DebugBlast(tough.x, tough.y);
        if (tough.hp == tough.max) Fail("폭발 집계 시험 피해 없음");
        Only(blast, 10, tough.max - tough.hp, "폭발");

        var trait = EmptyRun(933);
        var first = Target(trait, 7); var second = Target(trait, 11, 485);
        first.sig = second.sig = 1; first.grp = second.grp = 44;
        trait.DebugKill(first);
        Array.Clear(trait.R.dmgBy, 0, trait.R.dmgBy.Length);
        trait.Tick(0.2, 5000, 5000, false, false);
        if (!second.dead) Fail("위성 줄 연쇄가 발생하지 않음");
        Only(trait, 12, 11, "행성 특성");
        Console.WriteLine("   드론 → 드론 · 폭발 → 폭발·연쇄 · 위성 줄 → 행성 특성");
    }
    static void Nova()
    {
        var sim = new SweepSim(null, null, 711);
        sim.S.lv[Ix("n_seed")] = 1;
        sim.StartRun(); sim.R.fuel = sim.R.max = 999;
        sim.Tick(12.1, 480, 310, false, false);
        if (sim.R.novas.Count != 1) { Fail("별 생성"); return; }
        var star = sim.R.novas[0];
        var food = sim.R.junk.First(d => !d.dead && d.sig != SweepSim.GateSig);
        food.x = star.x; food.y = star.y;
        sim.DebugKill(food);
        if (star.eaten != 1 || star.radius <= 8) Fail("잔해 섭취와 성장");
        var target = sim.R.junk.First(d => !d.dead && d.sig != SweepSim.GateSig);
        target.x = star.x; target.y = star.y; target.free = true; target.vx = target.vy = 0; target.hp = target.max = 1000000; target.fade = 1;
        int hp = target.hp;
        star.t = 0.01;
        sim.Tick(0.02, 480, 310, false, false);
        if (sim.R.novas.Count != 0 || target.hp >= hp || sim.R.dmgBy[SweepSim.NovaCat] <= 0 || !sim.Events.Any(e => e.kind == SwEv.Nova && e.k == 2)) Fail($"고리 폭발 피해 별 {sim.R.novas.Count} 체력 {hp - target.hp} 집계 {sim.R.dmgBy[SweepSim.NovaCat]} 사건 {sim.Events.Any(e => e.kind == SwEv.Nova && e.k == 2)}");
        var twin = new SweepSim(null, null, 712);
        twin.S.lv[Ix("n_seed")] = 1; twin.S.lv[Ix("n_twin")] = 1;
        twin.StartRun(); twin.R.fuel = twin.R.max = 999;
        twin.Tick(12.1, 480, 310, false, false);
        if (twin.R.novas.Count != 2) Fail("쌍둥이 별 생성");
        var saved = new SweepSim(twin.S, twin.M, 713);
        if (saved.S.version != 34 || saved.Lv("n_seed") != 1 || saved.Lv("n_twin") != 1 || saved.S.lv.Length != SweepSim.NodeCount) Fail("초신성 칸 저장 왕복");
        var old = new SweepSim(new SweepState { version = 30, lv = new int[129] }, null, 714);
        if (old.S.version != 34 || old.S.lv.Length != SweepSim.NodeCount || old.Lv("n_seed") != 0) Fail("판 30 → 34 이주");
    }
    // ☄ 11-27 궤도 포격 (9번째 보조 무기 · 원본 gear-era-1124) — 안 사면 0 · 사면 공격 때 발동 · 과녁 뒤 OrbDelay 초에 터져 제 몫(13)으로 센다
    static void OrbStrike()
    {
        var sim = new SweepSim(null, null, 91);
        if (sim.ProcChance(8) != 0 || sim.WeaponOwned(8)) Fail($"안 샀는데 궤도 포격 발동 {sim.ProcChance(8)}");
        sim.S.lv[Ix("w_orb")] = 1;
        if (!sim.WeaponOwned(8) || sim.ProcChance(8) <= 0) Fail($"사도 궤도 포격이 안 켜짐 {sim.ProcChance(8)}");
        sim.StartRun(); var R = sim.R; R.fuel = R.max = 999;
        var live = R.junk.Where(d => !d.dead && d.sig != SweepSim.GateSig).ToList();
        if (live.Count < 2) { Fail($"잔해가 모자람 {live.Count}"); return; }
        foreach (var d in R.junk) { d.x = 5000 + d.id * 300; d.y = 5000; }
        Junk A = live[0]; A.k = SweepSim.Chip; A.x = 480; A.y = 300; A.hp = A.max = 1 << 28; A.free = true; A.vx = A.vy = 0;
        while (sim.Events.Count > 0) sim.Events.Dequeue();
        int hp0 = A.hp; sim.DebugFireW(8, 480, 300);
        bool orbEv = sim.Events.Any(e => e.kind == SwEv.Orb);
        if (!orbEv) Fail("궤도 포격 과녁(SwEv.Orb) 신호가 없음");
        if (A.hp != hp0) Fail($"과녁만 떴는데 바로 피해 {hp0 - A.hp}");
        for (int i = 0; i < 60; i++) { A.x = 480; A.y = 300; A.vx = A.vy = 0; sim.Tick(1.0 / 60, 5000, 5000, false, false); }
        double od = R.dmgBy[SweepSim.OrbCat];
        if (od <= 0 || A.hp >= hp0) Fail($"궤도 포격 피해 없음 (몫 {od} · 체력 {hp0 - A.hp})");
        if (R.dmgBy[8] != hp0 - A.hp || R.dmgBy[SweepSim.TraitCat] != 0) Fail("궤도 포격 피해가 다른 이름으로 집계됨");
        // 공격 때 확률로 — 조준점에 두고 쏘면 저절로 떨어진다
        int n = 0; for (int i = 0; i < 1200 && !R.over; i++) { A.x = 480; A.y = 300; A.vx = A.vy = 0; R.fuel = 999; sim.Tick(1.0 / 60, 480, 300, true, true); foreach (var e in sim.Events) if (e.kind == SwEv.Orb) n++; sim.Events.Clear(); }
        if (n == 0) Fail("20초 동안 궤도 포격이 한 번도 발동 안 함");
        Console.WriteLine($"   발동 {sim.ProcChance(8) * 100:0.#}% · 직접 한 발 피해 {od:0} · 20초 발동 {n}번 · 범위 {sim.OrbR:0}");
    }
    static void ModernWeapons()
    {
        if (SweepSim.NodeCount != 134 || SweepSim.Nodes.Length != 134 || SweepSim.WeaponNode.Length != 9) Fail("판 34 배·무기 칸 수");
        foreach (var n in SweepSim.Nodes) if (n.id.StartsWith("w_mag") || n.id.StartsWith("ft_") || n.id.StartsWith("ff_") || n.id.StartsWith("fc_")) Fail("삭제 칸 잔존 " + n.id);
        foreach (var id in new[] { "w_chain", "w_frz", "w_clus" })
            if (SweepSim.Nodes.Count(n => n.id == id || n.id == id + "_u" || n.id == id + "_a") != 3) Fail("보조 무기 세 칸 " + id);
        var a = new SweepSim(null, null, 78);
        foreach (var id in new[] { "w_chain", "w_frz", "w_clus" }) a.S.lv[Ix(id)] = 1;
        a.StartRun(); a.R.fuel = 99;
        var target = a.R.junk.First(d => !d.dead && d.sig != SweepSim.GateSig);
        a.DebugFireW(2, target.x, target.y);
        if (a.R.orbs.Count == 0) Fail("전격 구체 발사 없음");
        a.DebugFireW(5, target.x, target.y);
        if (target.frz <= 0) Fail("서리 폭발 빙결 없음");
        int before = a.R.pend.Count; a.DebugFireW(6, target.x, target.y);
        if (a.R.pend.Count <= before + 1) Fail("분열 포탄 파편 없음");
        a.S.lv[Ix("w_frz_a")] = 1; a.S.weapon = 5;
        if (!a.AwkOwned || a.AwkName != "절대영도") Fail("장착 보조 무기 각성 없음");
        Console.WriteLine("   보조 무기 냉동·전격·분열 동작 · 3칸 압축 · 자석 삭제");
    }

    // 🏹 11-27 작살선 (c64a2d03 · 1ddb119e) — 커서 바로 아래 싼 잔해를 비싼 이웃보다 먼저 · 다음 잔해로 꺾여 튄다 · 언 잔해는 튀는 수를 안 쓴다
    static void Yondu()
    {
        var sim = new SweepSim(null, null, 77); sim.M.shipsOwned = 255; sim.M.ship = SweepSim.HarpoonShip;
        sim.StartRun(); var R = sim.R; R.fuel = R.max = 30;
        var live = R.junk.Where(d => !d.dead && d.sig != SweepSim.GateSig).ToList();
        if (live.Count < 4) { Fail($"잔해가 모자람 {live.Count}"); return; }
        foreach (var d in R.junk) { d.x = 5000 + d.id * 300; d.y = 5000; }        // 다 멀리 치우고 넷만 줄 세운다
        Junk A = live[0], B = live[1], C = live[2], D = live[3];
        A.k = SweepSim.Chip; A.x = 480; A.y = 300; A.hp = A.max = 999;
        B.k = SweepSim.Vault; B.x = 560; B.y = 300; B.hp = B.max = 999;          // 비싼 이웃 — 커서 아래가 아니면 먼저 골랐을 것
        C.k = SweepSim.Chip; C.x = 600; C.y = 380; C.hp = C.max = 999;
        D.k = SweepSim.Chip; D.x = 520; D.y = 440; D.hp = D.max = 999;
        sim.DebugStrike(480, 300);
        var p = sim.HarpoonPath; int hits = p.Count / 2 - 1;   // 경로 = 배 + 맞힌 자리들
        if (p.Count < 6 || p[2] != 480 || p[3] != 300) Fail($"첫 방이 커서 아래가 아님: {string.Join(",", p.Select(v => v.ToString("0")))}");
        if (hits < 3) Fail($"꺾여 튀지 않음: 맞힌 수 {hits} · 경로 {string.Join(",", p.Select(v => v.ToString("0")))}");
        else
        {   // 꺾였나 — 이어지는 두 구간이 한 줄이 아니다
            double ux = p[4] - p[2], uy = p[5] - p[3], vx = p[6] - p[4], vy = p[7] - p[5];
            if (Math.Abs(ux * vy - uy * vx) < 1e-6) Fail("두 번째 구간이 한 줄로 이어짐 (꺾이지 않음)");
        }
        if (sim.HarpoonLog.Count < 1) Fail("작살 경로 기록(HarpoonLog)이 비었음");
        int n0 = hits;
        // 언 잔해는 꺾이는 기점 — 튀는 수를 안 쓴다 (27e60021)
        sim.HarpoonLog.Clear();
        A.frz = B.frz = 5; foreach (var d in new[] { A, B, C, D }) d.hp = d.max = 999;
        var E = live.Count > 4 ? live[4] : null; if (E != null) { E.k = SweepSim.Chip; E.x = 440; E.y = 400; E.hp = E.max = 999; }
        sim.DebugStrike(480, 300);
        int n1 = sim.HarpoonPath.Count / 2 - 1;
        if (E != null && n1 <= Math.Min(n0, sim.HarpoonN)) Fail($"언 잔해에서 튀는 수를 썼음: 얼리기 전 {n0} · 뒤 {n1} (튀는 수 {sim.HarpoonN})");
        Console.WriteLine($"   맞힌 수 {n0} → 언 잔해 둘 {n1} · 튀는 수 {sim.HarpoonN} · 반경 {sim.HarpoonHop:0}");
        EndRunNow(sim);
    }
    static void Section(string name, Action a)
    {
        int f0 = fails; var sw = Stopwatch.StartNew();
        Console.WriteLine(); Console.WriteLine("── " + name);
        try { a(); } catch (Exception e) { Fail("예외: " + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace?.Split('\n').FirstOrDefault()); }
        Console.WriteLine($"   {(fails == f0 ? "통과" : "실패 " + (fails - f0))} · {sw.Elapsed.TotalSeconds:0.0}초");
    }

    // 규칙 검사 — 어느 걸음에서든 깨지면 안 되는 것
    static void Check(SweepSim sim, string where)
    {
        var S = sim.S;
        if (!Finite(S.cash) || S.cash < -1e-6) Fail($"{where}: 돈 {S.cash}");
        if (!Finite(S.debt) || S.debt < -1e-6) Fail($"{where}: 빚 {S.debt}");
        if (S.keys < 0) Fail($"{where}: 열쇠 {S.keys}");
        for (int i = 0; i < SweepSim.NodeCount; i++)
        {
            var nd = SweepSim.Nodes[i];
            if (S.lv[i] < 0 || S.lv[i] > nd.max) { Fail($"{where}: {nd.id} 레벨 {S.lv[i]} / {nd.max}"); break; }
            if (sim.State(i) == NodeSt.Can && SweepSim.Zone[i] > sim.ZoneOpen) { Fail($"{where}: {nd.id} 구역 {SweepSim.Zone[i]} > 열린 {sim.ZoneOpen} 인데 살 수 있음"); break; }
            if (sim.State(i) == NodeSt.Can && !(sim.TileCost(i) > 0 && Finite(sim.TileCost(i)))) { Fail($"{where}: {nd.id} 값 {sim.TileCost(i)}"); break; }
        }
        if (!(sim.ValMult > 0 && Finite(sim.ValMult))) Fail($"{where}: 값 배율 {sim.ValMult}");
        if (!(sim.HpMul > 0 && Finite(sim.HpMul))) Fail($"{where}: 체력 배율 {sim.HpMul}");
        if (S.shop != null) for (int k = 0; k < S.shop.Count; k++) if (!(sim.ShelfPrice(k) > 0)) { Fail($"{where}: 가게 {k}번 값 {sim.ShelfPrice(k)}"); break; }
    }

    // 한 판 — 조준은 가까운 쓰레기 · 가끔 수동 사격 · 블랙홀
    static void EndRunNow(SweepSim sim) { var R = sim.R; long t = 0; R.fuel = 0; while (!R.over && ++t < 20000) { sim.Tick(0.05, 480, 300, false, false); while (sim.Events.Count > 0) sim.Events.Dequeue(); } }
    static void PlayRun(SweepSim sim, Random rng, bool clicks)
    {
        sim.StartRun(); var R = sim.R; double ax = 480, ay = 300; long ticks = 0;
        while (!R.over)
        {
            if (++ticks > 30000) { Fail($"판이 안 끝난다 (연료 {R.fuel:0.0} · 잔해 {R.junk.Count})"); break; }
            if (ticks % 8 == 0 && R.junk.Count > 0) { var j = R.junk[rng.Next(R.junk.Count)]; if (!j.dead) { ax = j.x; ay = j.y; } }
            bool cast = !R.holding && R.shots > 0 && rng.NextDouble() < 0.01;
            sim.Tick(0.05, ax, ay, true, cast);
            if (clicks && rng.NextDouble() < 0.15) sim.ClickShot(ax, ay);
            while (sim.Events.Count > 0) sim.Events.Dequeue();
        }
    }

    static void Bots(int n)
    {
        var mins = new List<double>(); var banks = new List<int>(); int stuck = 0;
        for (int seed = 1; seed <= n; seed++)
        {
            var r = Program.RunQuiet(seed * 7 + 1);
            if (!r.won) { stuck++; Fail($"씨앗 {seed * 7 + 1}: 끝나지 않음 ({r.minutes:0}분 · 청구서 {r.bill})"); continue; }
            mins.Add(r.minutes); banks.Add(r.bankrupt);
        }
        if (mins.Count == 0) return;
        mins.Sort();
        Console.WriteLine($"   끝 {mins.Count}/{n} · 분 최소 {mins[0]:0} · 가운데 {mins[mins.Count / 2]:0} · 최대 {mins[^1]:0} · 파산 평균 {banks.Average():0.0} (최대 {banks.Max()})");
        if (mins[^1] > 360) Fail($"너무 긴 판 {mins[^1]:0}분");   // 09-26 사장님 「파산을 강요 · 간신히」 — 300 → 360
    }

    static void Fuzz(int n)
    {
        long steps = 0;
        for (int seed = 1; seed <= n; seed++)
        {
            var rng = new Random(seed * 131);
            var sim = new SweepSim(null, null, seed);
            for (int cyc = 0; cyc < 80 && !sim.M.won; cyc++)
            {
                string at = $"씨앗 {seed} 걸음 {cyc}";
                if (sim.M.careerOpen) { for (int i = 0; i < SweepSim.UpCount; i++) if (rng.NextDouble() < .5) sim.BuyUp(i); if (rng.NextDouble() < .3) sim.RefundUps(); if (rng.NextDouble() < .5) sim.BuyShip(1); sim.SelectShip(rng.Next(2)); sim.CloseCareer(); }
                // 부자 흉내 — 가끔 돈을 크게 준다 (뒤쪽 칸 · 행성까지 닿게)
                if (rng.NextDouble() < .25) sim.S.cash += Math.Pow(10, rng.Next(2, 10));
                if (rng.NextDouble() < .2) sim.S.keys += rng.Next(0, 3);
                int acts = rng.Next(1, 12);
                for (int a = 0; a < acts; a++)
                {
                    switch (rng.Next(12))
                    {
                        case 0: case 1: case 2: case 3: sim.BuyTile(rng.Next(SweepSim.NodeCount)); break;           // 아무 칸이나 눌러 본다
                        case 4: sim.PayBill(); break;
                        case 5: sim.TakeLoan(sim.LoanCap * rng.NextDouble()); break;
                        case 6: sim.RepayDebt(); break;
                        case 7: sim.BuyTile(rng.Next(SweepSim.NodeCount)); break;
                        case 8: if (sim.S.shop != null && sim.S.shop.Count > 0) sim.BuyPart(rng.Next(sim.S.shop.Count)); break;
                        case 9: sim.RerollShop(); break;
                        case 10: sim.SetOrbit(rng.Next(SweepSim.Orbits.Length)); break;
                        case 11: if (sim.CanBankrupt && rng.NextDouble() < .3) sim.Bankrupt(); break;
                    }
                    for (int pi = 1; pi < SweepSim.Orbits.Length; pi++) if (rng.NextDouble() < .3) sim.BuyPermit(pi);
                    steps++;
                    Check(sim, at);
                }
                if (sim.M.careerOpen) continue;
                if (sim.S.overdue && sim.S.cash < sim.BillAmount && !sim.LoanAndPay() && sim.CanBankrupt) { sim.Bankrupt(); continue; }
                PlayRun(sim, rng, true);
                Check(sim, at + " 판 뒤");
            }
        }
        Console.WriteLine($"   걸음 {steps}");
    }

    static int Ix(string id) => Array.FindIndex(SweepSim.Nodes, x => x.id == id);

    static void TreeIntroSave()
    {
        var fresh = new SweepSim(null, null, 714);
        if (!fresh.S.treeIntro) Fail("새 회사 트리 연출 대기 누락");
        var opts = new JsonSerializerOptions { IncludeFields = true };
        var saved = JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(fresh.S, opts), opts);
        if (saved == null || !saved.treeIntro) Fail("트리 연출 대기 저장 왕복 실패");
        var old = JsonSerializer.Deserialize<SweepState>("{\"version\":31,\"cash\":25}", opts);
        if (old == null || new SweepSim(old, null, 714).S.treeIntro) Fail("옛 저장에서 트리 연출이 다시 뜸");
        fresh.S.treeIntro = false;
        var seen = JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(fresh.S, opts), opts);
        if (seen == null || new SweepSim(seen, null, 714).S.treeIntro) Fail("이미 본 회사에서 트리 연출이 다시 뜸");
    }

    static void Migration()
    {
        var v29 = new SweepState { version = 29, cash = 123, lv = new int[127] };
        v29.lv[126] = 1;   // 판 29의 마지막 칸 id는 w_orb_x
        var a30 = new SweepSim(v29, null, 1);
        if (a30.S.version != 34 || a30.S.lv.Length != 134 || a30.Lv("w_orb_x") != 1 || a30.Lv("c_spin") != 0 || a30.Lv("e_brink") != 0 || a30.S.cash != 123) Fail("판 29 끝에 두 칸 붙이기");
        var old = new SweepState { version = 22, cash = 777 };
        var reset = new SweepSim(old, null, 1);
        if (reset.S.cash == 777) Fail("판 22 새 회사");
        var v23 = new SweepState { version = 23, cash = 444, lv = new int[121] };
        v23.lv[0] = 2; v23.lv[26] = 2;
        var c = new SweepSim(v23, null, 1);
        if (c.S.version != 34 || c.Lv("c_pow") != 2 || c.Lv("o_wide") != 4 || c.Widen < 1.2 - 1e-9) Fail("판 23 궤도 확장 이주");
        var v26 = new SweepState { version = 26, cash = 111, lv = new int[150] };
        v26.lv[0] = 4; v26.lv[145] = 1; v26.lv[146] = 2; v26.lv[149] = 1;
        var q26 = new SweepSim(v26, null, 1);
        if (q26.S.version != 34 || q26.Lv("c_pow") != 4 || q26.Lv("w_orb") != 1 || q26.Lv("w_orb_u") != 2 || q26.Lv("w_orb_x") != 1) Fail("판 26 궤도 포격 이주");
        var v27 = new SweepState { version = 27, cash = 100, lv = new int[146] };
        v27.lv[0] = 4; v27.lv[64] = 1; v27.lv[86] = 1; v27.lv[89] = 1;
        v27.lv[92] = 1; v27.lv[93] = 2; v27.lv[109] = 2;
        v27.lv[125] = 2; v27.lv[134] = 1; v27.lv[140] = 1; v27.lv[141] = 1;
        var q = new SweepSim(v27, null, 1);
        if (q.S.version != 34 || q.S.lv.Length != SweepSim.NodeCount || q.Lv("c_pow") != 4 || q.Lv("w_chain") != 1 || q.Lv("w_frz") != 1 || q.Lv("w_clus") != 1 || q.Lv("w_orb") != 1) Fail("판 27 칸 대응");
        double refunded = q.S.cash;
        var again = new SweepSim(q.S, q.M, 1);
        if (again.S.cash != refunded || again.Lv("w_orb") != 1) Fail("판 28 이중 이주");
        var m27 = new SweepMeta { credit = 5, shipVer = 27, ship = 3, shipsOwned = 1 | (1 << 1) | (1 << 2) | (1 << 3) | (1 << 4) | (1 << 5) };
        var ship = new SweepSim(null, m27, 1);
        if (ship.M.credit != 260 || ship.Ship != 0 || ship.M.shipsOwned != (1 | 1 << SweepSim.MissileShip | 1 << SweepSim.HarpoonShip) || ship.M.shipVer != 32) Fail("판 28 배 환불 · 번호 이주");
        var mOld = new SweepMeta { credit = 10, ship = 7, shipsOwned = 1 | 2 | 4 | 16 | 128 };
        var oldShip = new SweepSim(null, mOld, 1);
        if (oldShip.M.credit != 120 || oldShip.M.ship != 0 || oldShip.M.shipsOwned != (1 | 1 << SweepSim.HarpoonShip | 1 << SweepSim.MissileShip)) Fail("판 26 이전 배 번호 이주");
        var v28 = new SweepState { version = 28, cash = 100, lv = new int[131] };
        v28.lv[0] = 2;
        var oldIds = "c_pow|c_rad|c_spd|c_fuel|c_crit|c_double|c_magnet|c_over|d_n|d_spd|d_reach|d_mag|d_sig|d_grade|d_fix|d_pair|d_fact|b_n|c_find|s_speed|b_pr|b_cap|b_pf|b_br|b_chain|b_pack|o_wide|e_val|e_vault|e_att|e_quest|e_talk|e_tip|e_save|e_guard|e_used|p_moon|p_mars|p_jup|p_sat|p_belt|p_ura|p_nep|p_kui|m_claw|m_crit|m_fuel|m_drone|m_dcount|m_bh|m_val|m_route|w_laser_x|w_vac_x|w_mine_x|w_rail_x|w_hub|w_laser|w_laser_u|w_laser_a|w_chain|w_chain_u|w_chain_a|e_shop|k_claw|k_drone|k_bh|k_eco|k_route|w_slot2|q_debt|q_meteor|q_sling|q_rock|q_gold|q_lazy|w_vac|w_vac_u|w_vac_a|w_mine|w_mine_u|w_mine_a|w_frz|w_frz_u|w_frz_a|w_clus|w_clus_u|w_clus_a|w_rail|w_rail_u|w_rail_a|x_claw_arm|x_arm_drone|x_drone_bh|x_bh_eco|x_route_claw|i_claw|i_drone|i_bh|i_eco|i_route|w_laser_e|w_vac_e|w_mine_e|w_rail_e|v_volley|p_oort|p_helio|p_inter|o_mega|fh_a|fh_b|fh_c|fh_x|fm_a|fm_b|fm_c|fm_x|tw_a|tw_b|tw_c|tw_x|wv_a|wv_b|wv_c|wv_x|w_orb|w_orb_u|w_orb_a|w_orb_e|w_orb_x".Split('|');
        v28.lv[Array.IndexOf(oldIds, "w_orb")] = 1;
        v28.lv[Array.IndexOf(oldIds, "tw_a")] = 2; v28.lv[Array.IndexOf(oldIds, "tw_b")] = 1;
        v28.lv[Array.IndexOf(oldIds, "tw_c")] = 1; v28.lv[Array.IndexOf(oldIds, "tw_x")] = 1;
        var m28 = new SweepMeta { credit = 7, shipVer = 28, ship = 1, shipsOwned = 1 | 2 | 4 | 8 | 16 };
        var migrated = new SweepSim(v28, m28, 1);
        if (migrated.M.credit != 132 || migrated.M.ship != 0 || migrated.M.shipsOwned != 7 || migrated.M.shipVer != 32) Fail("판 28 쌍포선 환불과 배 번호 이주");
        if (migrated.S.version != 34 || migrated.S.lv.Length != 134 || migrated.Lv("c_pow") != 2 || migrated.Lv("w_orb") != 1 || migrated.S.cash != 1880596) Fail("판 28 쌍포 칸 환불과 순서 이주");
        for (int oldIndex = 2; oldIndex <= 4; oldIndex++)
        {
            var selected = new SweepSim(null, new SweepMeta { shipVer = 28, ship = oldIndex, shipsOwned = 1 | (1 << oldIndex) }, 1);
            int next = oldIndex == 3 ? 0 : oldIndex == 4 ? SweepSim.HarpoonShip : SweepSim.MissileShip;
            if (selected.M.ship != next || selected.M.shipsOwned != (1 | (next > 0 ? 1 << next : 0)) || selected.M.credit != (oldIndex == 3 ? 90 : 0)) Fail("판 28 보유 배 선택 번호 이주 " + oldIndex);
        }
        double cash29 = migrated.S.cash; var again29 = new SweepSim(migrated.S, migrated.M, 1);
        if (again29.S.cash != cash29 || again29.M.credit != 132) Fail("판 32 이중 환불");
        var ids31 = oldIds.Where(id => !id.StartsWith("tw_")).Concat(new[] { "c_spin", "e_brink", "n_seed", "n_rate", "n_feed", "n_blast", "n_twin" }).ToArray();
        var ids32 = ids31.Where(id => !id.StartsWith("wv_")).ToArray();
        var v32 = new SweepState { version = 32, cash = 123, lv = new int[ids32.Length] };
        v32.lv[Array.IndexOf(ids32, "w_hub")] = 1;
        v32.lv[Array.IndexOf(ids32, "w_laser")] = 1;
        v32.lv[Array.IndexOf(ids32, "w_orb_e")] = 2;
        v32.lv[Array.IndexOf(ids32, "n_twin")] = 1;
        var removedHub = new SweepSim(v32, new SweepMeta { perm = new List<string> { "w_hub" } }, 1);
        if (removedHub.S.version != 34 || removedHub.S.lv.Length != 134 || SweepSim.Nodes.Any(n => n.id == "w_hub") || removedHub.Lv("w_laser") != 1 || removedHub.Lv("w_orb_e") != 2 || removedHub.Lv("n_twin") != 1 || removedHub.S.cash != 123 || removedHub.M.perm.Contains("w_hub")) Fail("판 32 무기고 삭제와 뒤 칸 단계 유지");
        var v31 = new SweepState { version = 31, cash = 100, lv = new int[134] };
        v31.lv[Array.IndexOf(ids31, "wv_a")] = 2; v31.lv[Array.IndexOf(ids31, "wv_b")] = 1;
        v31.lv[Array.IndexOf(ids31, "wv_c")] = 1; v31.lv[Array.IndexOf(ids31, "wv_x")] = 1;
        v31.lv[Array.IndexOf(ids31, "w_orb")] = 1; v31.lv[Array.IndexOf(ids31, "n_seed")] = 1; v31.lv[Array.IndexOf(ids31, "n_twin")] = 1;
        var m31 = new SweepMeta { credit = 7, shipVer = 29, ship = 2, shipsOwned = 1 | 2 | 4 | 8 };
        var waveRemoved = new SweepSim(v31, m31, 1);
        if (waveRemoved.M.credit != 97 || waveRemoved.M.ship != 0 || waveRemoved.M.shipsOwned != 7 || waveRemoved.M.shipVer != 32) Fail("판 31 배 환급 · 번호 이동");
        if (waveRemoved.S.version != 34 || waveRemoved.S.lv.Length != 134 || waveRemoved.Lv("w_orb") != 1 || waveRemoved.Lv("n_seed") != 1 || waveRemoved.Lv("n_twin") != 1 || waveRemoved.S.cash != 1880596) Fail("판 31 파동 칸 환급 · 노드 순서");
        var waveAgain = new SweepSim(waveRemoved.S, waveRemoved.M, 1);
        if (waveAgain.M.credit != 97 || waveAgain.S.cash != 1880596) Fail("판 32 파동선 이중 환급");
        var harp31 = new SweepSim(null, new SweepMeta { shipVer = 29, ship = 3, shipsOwned = 1 | 8 }, 1);
        if (harp31.M.ship != SweepSim.HarpoonShip || harp31.M.shipsOwned != (1 | 1 << SweepSim.HarpoonShip) || harp31.M.credit != 0) Fail("판 31 작살선 번호 이동");
        Console.WriteLine($"   회사 판 23·26·27·28·31·32 → 34 · 삭제 칸 환불 {refunded - 100:0} · 배 환불 · 번호 이동 · 두 번 이주 방지");
    }

    // 사람처럼 — 지금 열린 구역까지에서 살 수 있는 가장 싼 칸 (레벨 상관없이 · 행성 항로는 빼고)
    static bool BuyCheapest(SweepSim sim, int zmax)
    {
        int best = -1; double bc = double.MaxValue;
        for (int i = 0; i < SweepSim.NodeCount; i++)
            if (SweepSim.Zone[i] <= zmax && !SweepSim.Nodes[i].id.StartsWith("p_") && !SweepSim.Infinite(i) && sim.State(i) == NodeSt.Can && sim.TileCost(i) < bc) { bc = sim.TileCost(i); best = i; }
        return best >= 0 && sim.BuyTile(best);
    }
    static string Left(SweepSim sim, int z) => string.Join(" ", Enumerable.Range(0, SweepSim.NodeCount).Where(i => SweepSim.Zone[i] == z && SweepSim.ZoneNeed(i) && sim.S.lv[i] <= 0).Select(i => SweepSim.Nodes[i].id + ":" + sim.State(i)));

    static void Zones()
    {
        // 🛰 09-26 — 항로는 돈으로 못 산다 · 관문을 부숴야 열린다 · 행성 한도 너머는 못 찍는다
        var sim = new SweepSim(null, null, 5); var rng = new Random(5);
        int moon = Ix("p_moon");
        sim.S.cash = 1e12; sim.S.keys = 999;
        if (sim.State(moon) == NodeSt.Can) Fail("돈이 있어도 달 항로를 살 수 있음 (관문을 부숴야 한다)");
        for (int guard = 0; guard < 4000; guard++) if (!BuyCheapest(sim, 0)) break;
        if (sim.Open(1)) Fail("관문을 안 부쉈는데 달이 열림");
        // 관문 — 한 판 안에 못 부수면 다음 판엔 다시 가득 (09-26)
        sim.SetOrbit(0); sim.StartRun();
        { var sg = sim.GateJunk; if (sg == null) Fail("방어막 관문이 안 보임 (09-27 — 차례 청구서 전엔 방어막을 두르고 보인다)"); else { int hp0 = sg.hp; sim.DebugHit(sg, 999999); sim.DebugBlast(sg.x, sg.y); sg.hp = 0; sim.DebugKill(sg); if (sim.GateJunk == null || sim.GateJunk.hp != hp0 || sim.Open(1)) Fail("방어막 관문이 깨짐 (피해 · 폭발 · 바로 부수기 모두 막아야)"); } }
        while (sim.R != null && !sim.R.over) sim.Tick(0.1, 480, 300, false, false);
        sim.S.bill = Math.Max(sim.S.bill, sim.GateBill); sim.SetOrbit(0); sim.StartRun();
        var g = sim.GateJunk; if (g == null) { Fail("지구 판에 관문이 없음"); return; }
        g.hp = g.max / 2; EndRunNow(sim);
        sim.StartRun(); g = sim.GateJunk;
        if (g == null || g.hp != g.max) Fail("못 부순 관문이 다음 판에 가득 차지 않음"); EndRunNow(sim);
        // 관문을 차례로 부수면 끝까지 열린다
        for (int z = 0; z + 1 < SweepSim.OrbitOrder.Length; z++)
        {
            sim.S.bill = Math.Min(SweepSim.Bills.Length - 1, Math.Max(sim.S.bill, sim.GateBill));   // 그 차례 청구서까지 갚았다고 치고
            sim.SetOrbit(SweepSim.OrbitOrder[sim.Frontier]); sim.StartRun();
            if (!sim.DebugBreakGate()) { Fail($"{SweepSim.ZoneName[sim.Frontier]} 판에 관문이 없음"); break; }
            EndRunNow(sim);
            int next = SweepSim.OrbitOrder[z + 1];
            if (!sim.Open(next)) { Fail($"관문을 부쉈는데 {SweepSim.Orbits[next].name} 가 안 열림"); break; }
            Check(sim, "관문 " + z);
        }
        if (sim.HasGate) Fail("카이퍼 벨트에도 관문이 있음");
        if (sim.S.keys < 999) Fail("관문 보상 열쇠가 안 늘어남");
        Console.WriteLine($"   관문 {SweepSim.OrbitOrder.Length - 1}개 → 열린 곳 {SweepSim.ZoneName[sim.ZoneOpen]} · TileZone 한도 · 못 부수면 다시 가득");
    }

    static void Endless()
    {
        var sim = new SweepSim(null, null, 9); var rng = new Random(9);
        sim.S.cash = 1e13; sim.S.keys = 999;
        for (int i = 0; i < 3000; i++) sim.BuyTile(i % SweepSim.NodeCount);
        sim.S.bill = SweepSim.Bills.Length; sim.M.won = true;
        sim.EnterEndless();
        if (!sim.M.endless || sim.M.won) Fail("무한 궤도로 못 들어감");
        double hp0 = sim.HpMul; int d0 = sim.M.depth;
        for (int r = 0; r < 6; r++) { PlayRun(sim, rng, false); Check(sim, $"무한 {r}"); }
        if (sim.M.depth != d0 + 6) Fail($"층이 안 늘어남 {d0} → {sim.M.depth}");
        if (!(sim.HpMul > hp0)) Fail("층이 늘어도 체력이 그대로");
        Console.WriteLine($"   {d0}층 → {sim.M.depth}층 · 체력 ×{sim.HpMul / hp0:0.0}");
    }

    // 6 — 회사 여러 대를 연달아 파산 · 파산 뒤 다시 불러와도 칸이 그대로인가
    static void Bankrupts(int n)
    {
        for (int seed = 1; seed <= n; seed++)
        {
            var sim = new SweepSim(null, null, seed * 17); var rng = new Random(seed);
            for (int c = 0; c < 10; c++)
            {
                if (sim.M.careerOpen) { sim.M.credit += 50; for (int i = 0; i < SweepSim.UpCount; i++) sim.BuyUp(i); sim.BuyShip(1); sim.SelectShip(c % 2); sim.CloseCareer(); }
                sim.S.cash += 1e7; sim.S.keys += 2;
                for (int k = 0; k < 200; k++) BuyCheapest(sim, sim.ZoneOpen);
                for (int pi = 1; pi < SweepSim.Orbits.Length; pi++) sim.BuyPermit(pi);
                for (int k = 0; k < 100; k++) BuyCheapest(sim, sim.ZoneOpen);
                while (sim.S.bill < 3 && sim.PayBill()) { }
                PlayRun(sim, rng, false);
                var ups = (int[])sim.M.up.Clone(); double cr0 = sim.M.credit;
                if (!sim.CanBankrupt) { sim.S.bill = Math.Max(sim.S.bill, 3); }
                if (!sim.Bankrupt()) { Fail($"씨앗 {seed} 회사 {c}: 파산 안 됨"); break; }
                if (sim.S.treeIntro) Fail("파산 후 새 회사에서 트리 연출이 또 뜸");
                if (sim.S.keys != sim.Up(11)) Fail($"씨앗 {seed} 회사 {c}: 열쇠 {sim.S.keys} (기대 예비 열쇠 {sim.Up(11)} — 이월은 없앴다)");
                for (int i = 0; i < SweepSim.UpCount; i++) if (sim.M.up[i] != ups[i]) Fail($"씨앗 {seed} 회사 {c}: 영구 강화 {SweepSim.Ups[i].id} 가 파산 뒤 바뀜");
                if (sim.M.credit < cr0) Fail($"씨앗 {seed} 회사 {c}: 파산했는데 신용이 줄었다");
                { double before = sim.M.credit + sim.UpSpent; sim.RefundUps(); if (Math.Abs(sim.M.credit - before) > 1e-9 || sim.UpSpent != 0) Fail($"씨앗 {seed} 회사 {c}: 환불 합이 안 맞음"); for (int i = 0; i < SweepSim.UpCount; i++) for (int l = 0; l < ups[i]; l++) sim.BuyUp(i); }
                if (sim.S.layout != 2) Fail($"씨앗 {seed} 회사 {c}: 파산 뒤 layout {sim.S.layout}");
                // 새 회사에서 좀 산 뒤 저장 → 다시 불러오기 (칸 번호가 그대로인가)
                if (sim.M.careerOpen) { sim.CloseCareer(); }
                sim.S.cash += 1e9; for (int k = 0; k < 300; k++) BuyCheapest(sim, 9);
                var snap = (int[])sim.S.lv.Clone();
                var re = new SweepSim(sim.S, sim.M, 1);
                for (int i = 0; i < SweepSim.NodeCount; i++) if (re.S.lv[i] != snap[i]) { Fail($"씨앗 {seed} 회사 {c}: 다시 불러오니 {SweepSim.Nodes[i].id} {snap[i]} → {re.S.lv[i]}"); break; }
                sim = re;
                Check(sim, $"씨앗 {seed} 회사 {c}");
            }
        }
        Console.WriteLine($"   {n}씨앗 × 회사 10대");
    }

    // 7 — 무한 궤도를 60층까지: 숫자가 터지지 않고 판이 끝나는가
    static void DeepEndless()
    {
        var sim = new SweepSim(null, null, 21); var rng = new Random(21);
        sim.S.cash = 1e13; sim.S.keys = 999;
        for (int i = 0; i < 3000; i++) sim.BuyTile(i % SweepSim.NodeCount);
        sim.S.bill = SweepSim.Bills.Length; sim.M.won = true; sim.EnterEndless();
        for (int r = 0; r < 60; r++) { PlayRun(sim, rng, false); Check(sim, $"무한 {sim.M.depth}층"); if (fails > 0 && fails > 20) break; }
        Console.WriteLine($"   {sim.M.depth}층 · 체력 ×{sim.HpMul:0} · 값 ×{sim.ValMult:0.0e0} · 돈 {sim.S.cash:0.0e0}");
    }

    // 8 — 소모품은 다음 판에만 먹고 사라진다
    static void Consumables()
    {
        var sim = new SweepSim(null, null, 33); var rng = new Random(33);
        sim.S.cash = 1e9; sim.S.keys = 9;
        sim.BuyTile(Ix("e_shop"));
        for (int k = 0; k < 400 && !sim.ShopOpen; k++) BuyCheapest(sim, 9);
        if (!sim.ShopOpen) { sim.S.lv[Ix("e_shop")] = 1; }
        double fuel0 = sim.FuelMax;
        // 진열을 소모품으로 채워 산다
        sim.S.shop.Clear(); for (int i = 0; i < 3; i++) sim.S.shop.Add(SweepSim.Cons0 + i); sim.S.shopSale = -1;
        for (int i = 0; i < 3; i++) if (!sim.BuyPart(0)) Fail($"소모품 {i} 못 삼");
        if (sim.S.nFuel != 10 || sim.S.nDmg != 20 || sim.S.nVal != 15) Fail($"소모품 쌓임: 연료 {sim.S.nFuel} 화력 {sim.S.nDmg} 값 {sim.S.nVal}");
        double dmgOff = sim.DmgMul, valOff = sim.ValMult;
        sim.StartRun();
        if (Math.Abs(sim.R.max - (fuel0 + 10)) > 1e-6) Fail($"연료 캔: 판 연료 {sim.R.max} (기대 {fuel0 + 10})");
        if (!(sim.DmgMul > dmgOff * 1.19)) Fail($"과부하 탄창: 화력 {dmgOff} → {sim.DmgMul}");
        if (!(sim.ValMult > valOff * 1.14)) Fail($"감정 할인권: 값 {valOff} → {sim.ValMult}");
        while (!sim.R.over) { sim.Tick(0.05, 480, 300, true, false); sim.Events.Clear(); }
        if (sim.S.nFuel != 0 || sim.S.nDmg != 0 || sim.S.nVal != 0) Fail("소모품이 판 뒤에도 남음");
        sim.StartRun();
        if (Math.Abs(sim.R.max - fuel0) > 1e-6) Fail($"다음 판에도 연료 캔이 먹음 {sim.R.max}");
        Console.WriteLine("   연료 캔 · 과부하 탄창 · 감정 할인권");
    }

    // 🌳 트리 배치 — 한 자리에 칸이 둘이면 「같은 곳을 두 번 눌러야」 한다 (09-25 사장님 · 26곳이 겹쳐 있었다)
    static void TreeLayout()
    {
        var themes = new[] { "claw", "drone", "bh", "nova", "eco", "hull", "route", "arm", "cross" };
        var planets = new[] { "p_moon", "p_mars", "p_belt", "p_jup", "p_sat", "p_ura", "p_nep", "p_kui", "p_oort", "p_helio", "p_inter" };
        var weapons = new[] { "laser", "chain", "vac", "mine", "frz", "clus", "rail", "orb" };
        int tested = 0;
        for (int ship = 1; ship <= 3; ship++)
        {
            var ids = new Dictionary<string, int>();
            for (int i = 0; i < SweepSim.NodeCount; i++)
            {
                string id = SweepSim.Nodes[i].id;
                int so = SweepSim.ShipOfNode(id);
                if (!SweepSim.Retired(i) && (so <= 0 || so == ship)) ids[id] = i;
            }
            string Theme(string id) => SweepSim.ShipOfNode(id) > 0 ? "claw" : SweepSim.VisBranch(id);
            var occupied = new HashSet<(int, int, int)>();
            for (int t = 0; t < themes.Length; t++)
            {
                string theme = themes[t];
                var items = ids.Keys.Where(id => Theme(id) == theme).ToList();
                var kids = items.ToDictionary(id => id, id => new List<string>());
                var roots = new List<string>();
                void Add(string id, string parent)
                {
                    if (!kids.ContainsKey(id)) return;
                    if (parent != null && kids.ContainsKey(parent)) kids[parent].Add(id);
                    else roots.Add(id);
                }
                if (theme == "route") for (int i = 0; i < planets.Length; i++) Add(planets[i], i == 0 ? null : planets[i - 1]);
                if (theme == "arm") foreach (string w in weapons)
                {
                    string parent = null;
                    foreach (string suffix in new[] { "", "_u", "_a", "_e", "_x" })
                    {
                        string id = "w_" + w + suffix;
                        if (!kids.ContainsKey(id)) continue;
                        Add(id, parent); parent = id;
                    }
                }
                foreach (string id in items)
                {
                    if (roots.Contains(id) || kids.Values.Any(v => v.Contains(id))) continue;
                    string parent = SweepSim.Nodes[ids[id]].par.FirstOrDefault(p => kids.ContainsKey(p));
                    Add(id, parent);
                }
                int row = 0;
                void Place(string id, int depth)
                {
                    if (!occupied.Add((t, depth, row))) Fail($"자동 배치 겹침: 배 {ship} · {theme} · {id}");
                    tested++;
                    if (kids[id].Count == 0) { row++; return; }
                    foreach (string child in kids[id]) Place(child, depth + 1);
                }
                foreach (string root in roots) Place(root, 0);
                if (row == 0 && items.Count > 0) Fail($"자동 배치 빈 줄: 배 {ship} · {theme}");
            }
        }
        Console.WriteLine($"   자동 배치 {tested}칸 · 겹침 0 · 배 3척");
    }
    static void TreeRules()
    {
        var sim = new SweepSim(null, null, 1130);
        sim.S.cash = 1e18;
        sim.S.planets |= 1 << SweepSim.OrbitOrder[1] | 1 << SweepSim.OrbitOrder[2];
        if (sim.State(Ix("w_laser")) != NodeSt.Hidden) Fail("드론 격납고 둘째 칸 전 무기 해금 숨김");
        sim.S.lv[Ix("d_n")] = 2;
        double unlock = 0;
        foreach (var w in new[] { "laser", "chain", "vac", "mine", "frz", "clus", "rail", "orb" })
        {
            int i = Ix("w_" + w);
            if (SweepSim.Nodes[i].par.Length != 0 || SweepSim.Zone[i] != 2) Fail("Weapon unlock root or Mars zone: " + w);
            if (sim.State(i) != NodeSt.Can && sim.State(i) != NodeSt.Poor) Fail("Weapon unlock blocked: " + w);
            if (unlock == 0) unlock = sim.TileCost(i);
            else if (unlock != sim.TileCost(i)) Fail("Weapon unlock cost mismatch: " + w);
            if (!sim.Buy(i) || sim.S.lv[i] != 1) Fail("Weapon unlock cannot be bought on Mars: " + w);
        }
        if (SweepSim.Nodes[Ix("v_volley")].par[0] != "w_laser" || SweepSim.Nodes[Ix("w_slot2")].par[0] != "w_laser" || SweepSim.Nodes[Ix("x_claw_arm")].par[1] != "w_laser" || SweepSim.Nodes[Ix("x_arm_drone")].par[1] != "w_laser") Fail("보조 무기 새 부모 관계");
        foreach (var stage in new[] { ("", 5000d, 1d), ("_u", 24000d, 4d), ("_a", 300000d, 1d), ("_e", 180000d, 4d), ("_x", 8000000d, 1d) })
            foreach (var w in new[] { "laser", "chain", "vac", "mine", "frz", "clus", "rail", "orb" })
            {
                int i = Ix("w_" + w + stage.Item1);
                if (i < 0) continue;
                if (SweepSim.Nodes[i].first != stage.Item2 || SweepSim.Nodes[i].mult != stage.Item3) Fail("Weapon stage value: " + w + stage.Item1);
            }
        int moon = Enumerable.Range(0, SweepSim.NodeCount).First(i => SweepSim.Zone[i] == 1 && SweepSim.Tiles(i) == 5 && SweepSim.ZoneNeed(i));
        sim.S.lv[moon] = SweepSim.TileLv(moon, 1);
        if (!sim.CapLocked(moon)) Fail("Moon tile 2 should be locked on Mars");
        sim.S.planets |= 1 << SweepSim.OrbitOrder[3];
        if (sim.CapLocked(moon)) Fail("Moon tile 2 should open in belt");
        int earth = Ix("c_fuel");
        double late = sim.TileCost(earth);
        double earthFirst = sim.Cost(earth);
        sim.S.planets |= 1 << SweepSim.OrbitOrder[4] | 1 << SweepSim.OrbitOrder[5] | 1 << SweepSim.OrbitOrder[6] | 1 << SweepSim.OrbitOrder[7];
        if (late != sim.TileCost(earth)) Fail("Earth tile 1 changed with current orbit");
        sim.S.lv[earth] = SweepSim.TileLv(earth, 1);
        if (SweepSim.TileZone(earth, 2) != 2) Fail("Earth tile 2 zone");
        double laterFirst = sim.Cost(earth);
        double expected = earthFirst * SweepSim.ZoneCostK[2] / SweepSim.ZoneCostK[0];
        if (Math.Abs(laterFirst - expected) > 10) Fail("Earth later tile cost mismatch");
        int oldTiles = Enumerable.Range(0, SweepSim.NodeCount).Where(i => !SweepSim.Retired(i)).Sum(SweepSim.Tiles);
        int changed = Enumerable.Range(0, SweepSim.NodeCount).Count(i => !SweepSim.Retired(i) && SweepSim.Tiles(i) > 1);
        Console.WriteLine($"   one tile: {changed} skills; {oldTiles} -> {SweepSim.NodeCount} cells");
        for (int z = 0; z < 12; z++)
        {
            var included = Enumerable.Range(0, SweepSim.NodeCount).Where(i => !SweepSim.Retired(i) && !SweepSim.Nodes[i].id.StartsWith("p_") && SweepSim.ShipOfNode(SweepSim.Nodes[i].id) <= 0);
            int skills = included.Count(i => SweepSim.Zone[i] == z);
            int tiles = included.Sum(i => Enumerable.Range(1, SweepSim.Tiles(i)).Count(k => SweepSim.TileZone(i, k) == z));
            Console.WriteLine($"   zone {z}: skills {skills}, tiles {tiles}");
        }
        sim.S.planets = 4095;
        foreach (var id in new[] { "c_fuel", "d_spd", "w_laser_u" })
        {
            int i = Ix(id);
            var parts = new List<string>();
            for (int k = 1; k <= SweepSim.Tiles(i); k++)
            {
                sim.S.lv[i] = k == 1 ? 0 : SweepSim.TileLv(i, k - 1);
                parts.Add(SweepSim.TileZone(i, k) + ":" + sim.TileCost(i).ToString("0"));
            }
            Console.WriteLine("   cost " + id + " " + string.Join(" ", parts));
        }
    }

    // 10 — 클릭한 판이 더 부순다
    static void Clicks(int n)
    {
        long a = 0, b = 0;
        for (int seed = 1; seed <= n; seed++)
        {
            var s1 = new SweepSim(null, null, seed); var s2 = new SweepSim(null, null, seed);
            PlayRun(s1, new Random(seed), false); PlayRun(s2, new Random(seed), true);
            a += s1.R.broke; b += s2.R.broke;
        }
        if (!(b > a)) Fail($"클릭해도 더 안 부숨 ({a} vs {b})");
        Console.WriteLine($"   첫 판 부순 수 — 클릭 없음 {a} · 클릭 {b} ({(a > 0 ? (double)b / a : 0):0.00}배)");
    }

    // 🪐 행성마다 한 가지 (09-26) — 행성마다 30초 돌려 특성이 실제로 나오고 오류가 없는지
    static void Traits()
    {
        var line = new List<string>();
        for (int orbit = 0; orbit < SweepSim.Orbits.Length; orbit++)
        {
            var sim = new SweepSim(null, null, 100 + orbit);
            sim.S.planets = 511; sim.S.orbit = orbit; sim.S.cash = 1e6;
            sim.StartRun(); sim.R.fuel = sim.R.max = 60;
            int tr = SweepSim.TraitOf(orbit); bool seen = false, fired = false; int notes = 0; var rng = new Random(orbit);
            double ax = 480, ay = 300;
            for (int t = 0; t < 600 && !sim.R.over; t++)
            {
                if (t % 6 == 0 && sim.R.junk.Count > 0) { var j = sim.R.junk[rng.Next(sim.R.junk.Count)]; if (!j.dead) { ax = j.x; ay = j.y; } }
                sim.Tick(0.05, ax, ay, true, false);
                foreach (var d in sim.R.junk) { if (d.sig == tr && tr != 0) seen = true; if (d.sig == 10) fired = true; }
                if (tr == 5 && sim.SpotOn) seen = true;
                if (tr == 8 && sim.GustOn) seen = true;
                if (tr == 9 && sim.Comet != null) seen = true;
                while (sim.Events.Count > 0) { var e = sim.Events.Dequeue(); if (e.kind == SwEv.Pop && e.text != null && e.text.StartsWith("★")) notes++; }
            }
            if (tr > 0 && !seen) Fail($"{SweepSim.Orbits[orbit].name}: 「{SweepSim.TraitName[tr]}」이 30초 안에 안 나옴");
            line.Add($"{SweepSim.Orbits[orbit].name} {(seen ? "○" : "✕")}{(fired ? "연쇄" : "")}·알림{notes}");
        }
        Console.WriteLine("   " + string.Join(" · ", line));
    }

    // 🔫 11-25 배 전용 칸 (고른 배만 보이고 켜짐 · 다른 배 단계는 남음)
    static void Ships()
    {
        var ids = string.Join(",", SweepSim.Ships.Select(x => x.id));
        if (ids != "old,missile,harpoon") Fail($"배 차례: {ids}");
        for (int i = 1; i < SweepSim.Ships.Length; i++) if (SweepSim.Ships[i].price <= SweepSim.Ships[i - 1].price) Fail($"배 값이 오르는 순이 아님: {SweepSim.Ships[i - 1].id} {SweepSim.Ships[i - 1].price} → {SweepSim.Ships[i].id} {SweepSim.Ships[i].price}");
        if (SweepSim.Ships[SweepSim.MissileShip].id != "missile" || SweepSim.Ships[SweepSim.HarpoonShip].id != "harpoon" || SweepSim.Ships[SweepSim.HarpoonShip].price != 120) Fail("배 번호 이름과 Ships 차례가 다름");
        if (SweepSim.FormKey.Length != SweepSim.Ships.Length) Fail($"FormKey {SweepSim.FormKey.Length} · 배 {SweepSim.Ships.Length}");
        for (int s = 1; s < SweepSim.Ships.Length; s++) if (SweepSim.ShipOfNode(SweepSim.FormKey[s] + "_a") != s) Fail($"전용 칸 머리 {SweepSim.FormKey[s]} → 배 {SweepSim.ShipOfNode(SweepSim.FormKey[s] + "_a")} (배 {s} 여야)");
        foreach (var n in SweepSim.Nodes) if (n.id.StartsWith("fl_") || n.id.StartsWith("ft_") || n.id.StartsWith("ff_") || n.id.StartsWith("fc_") || n.id.StartsWith("w_mag")) Fail($"레이저선 전용 칸이 남음 {n.id}");
        var sim = new SweepSim(null, null, 7);
        int H = SweepSim.HarpoonShip, price = SweepSim.Ships[H].price;
        sim.M.credit = price - 1;
        if (sim.BuyShip(H)) Fail("신용이 모자라도 작살선이 사짐");
        sim.M.credit = price + 5;
        if (!sim.BuyShip(H) || sim.Ship != H || sim.M.credit != 5 || sim.M.shipsOwned != (1 | 1 << H)) Fail($"작살선 구매: 배 {sim.Ship} · 신용 {sim.M.credit} · 비트 {sim.M.shipsOwned}");
        // 전용 칸 — 작살선이면 fh_ 만 보이고 산다 · 다른 배 칸은 안 보임
        sim.S.cash = 1e30; sim.S.planets = 2047; sim.S.lv[Ix("c_pow")] = SweepSim.Nodes[Ix("c_pow")].max;
        if (sim.State(Ix("fh_a")) != NodeSt.Can) Fail($"작살선인데 fh_a {sim.State(Ix("fh_a"))}");
        if (sim.State(Ix("fm_a")) != NodeSt.Hidden) Fail($"작살선인데 남의 칸 fm_a {sim.State(Ix("fm_a"))}");
        int bought = 0; for (int k = 0; k < 40; k++) foreach (var id in new[] { "fh_a", "fh_b", "fh_c", "fh_x" }) if (sim.State(Ix(id)) == NodeSt.Can && sim.BuyTile(Ix(id))) bought++;
        if (sim.Lv("fh_x") != 1 || sim.MainTier != 3 || !sim.AwkOwned || sim.AwkName != "작살 폭우") Fail($"fh_ 다 사기: 산 칸 {bought} · fh_x {sim.Lv("fh_x")} · 포탑 단계 {sim.MainTier} · 각성 {sim.AwkOwned} {sim.AwkName}");
        // 배를 바꾸면 — 산 단계는 남고 꺼진다 · 그 배 칸만 보인다
        int Mi = SweepSim.MissileShip; sim.M.shipsOwned |= 1 << Mi; sim.SelectShip(Mi);
        if (sim.Ship != Mi || sim.Lv("fh_a") != SweepSim.Nodes[Ix("fh_a")].max || sim.State(Ix("fh_a")) != NodeSt.Hidden || sim.State(Ix("fm_a")) != NodeSt.Can || sim.MainTier != 1 || sim.AwkOwned) Fail($"미사일선으로: 배 {sim.Ship} · fh_a {sim.Lv("fh_a")} {sim.State(Ix("fh_a"))} · fm_a {sim.State(Ix("fm_a"))} · 포탑 {sim.MainTier} · 각성 {sim.AwkOwned}");
        sim.SelectShip(0);
        if (sim.State(Ix("fh_a")) != NodeSt.Hidden || sim.State(Ix("fm_a")) != NodeSt.Hidden || sim.MainTier != 1) Fail($"낡은 청소선: fh_a {sim.State(Ix("fh_a"))} · fm_a {sim.State(Ix("fm_a"))} · 포탑 {sim.MainTier}");
        sim.SelectShip(H);
        if (sim.MainTier != 3 || !sim.AwkOwned) Fail($"작살선으로 돌아옴: 포탑 {sim.MainTier} · 각성 {sim.AwkOwned}");
        // 다른 배도 한 판씩 — 전용 칸을 다 산 채로 오류 없이 도는지
        var line = new List<string>();
        for (int s = 1; s < SweepSim.Ships.Length; s++)
        {
            var q = new SweepSim(null, null, 20 + s); q.M.shipsOwned = (1 << SweepSim.Ships.Length) - 1; q.M.ship = s; q.S.planets = 2047;
            foreach (var suf in new[] { "_a", "_b", "_c", "_x" }) q.S.lv[Ix(SweepSim.FormKey[s] + suf)] = SweepSim.Nodes[Ix(SweepSim.FormKey[s] + suf)].max;
            q.StartRun(); var qr = q.R; qr.fuel = qr.max = 20; qr.awkG = 1; var qrng = new Random(s); double qx = 480, qy = 300;
            for (int t = 0; t < 400 && !qr.over; t++)
            {
                if (t % 10 == 0 && qr.junk.Count > 0) { var j = qr.junk[qrng.Next(qr.junk.Count)]; if (!j.dead) { qx = j.x; qy = j.y; } }
                q.Tick(0.05, qx, qy, true, false); Check(q, $"배 {s} 걸음 {t}");
                while (q.Events.Count > 0) q.Events.Dequeue();
            }
            line.Add($"{SweepSim.Ships[s].name} {qr.broke}");
        }
        Console.WriteLine($"   배 {SweepSim.Ships.Length}척 ({ids}) · 작살선 신용 {price} · 전용 칸 {bought}번 사기 · 전용 칸 다 산 배 한 판 부순 수: " + string.Join(" · ", line));
    }
}
