using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Text.Json;
using SalvageRun.Orbit.Sim;

// 🧪 헤드리스 반복 테스트 (09-25 사장님 「반복 테스트 가능해? 헤드리스」) — 유니티 없이 게임 규칙(Sim)만 돌린다.
//
//   dotnet run -c Release -- test          씨앗 12 · 퍼징 12 · 저장 · 구역 · 무한 궤도
//   dotnet run -c Release -- test 50       씨앗 50 (퍼징도 50)
//
// 통과 = 오류 없음 + 규칙 검사(돈 · 관문 기한 · 칸 레벨 · 가격 · 구역)가 한 번도 안 깨짐. 실패하면 씨앗과 걸음을 찍는다.
static partial class Tests
{
    static int fails;
    static SweepSim New(int seed) { var sim = new SweepSim(null, null, seed); sim.PickMain(0); sim.S.gateWait = 0; return sim; }   // 즉시 보스가 필요할 때만 대기 생략
    static void Fail(string what) { fails++; if (fails <= 100) Console.WriteLine("  ✗ " + what); }
    static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

    static void SpinBarrel()
    {
        var sim = New(901);
        sim.S.lv[Ix("c_spin")] = 1;
        sim.StartRun(); sim.R.fuel = sim.R.max = 999; sim.MouseHeld = true;
        for (int i = 0; i < 125; i++) sim.Tick(1.0 / 60, 5000, 5000, true, false);
        if (Math.Abs(sim.SpinFrac - 1) > 1e-9 || Math.Abs(sim.SpinMax - 0.3) > 1e-9) Fail("예열 포신 2초 예열");
        sim.MouseHeld = false;
        for (int i = 0; i < 60; i++) sim.Tick(1.0 / 60, 5000, 5000, true, false);
        if (sim.SpinFrac > 1e-9) Fail("예열 포신 냉각");
        var restored = new SweepSim(sim.S, sim.M, 902);
        if (restored.Lv("c_spin") != 1 || restored.S.version != new SweepState().version) Fail("예열 포신 저장 왕복");
    }

    public static int RunAll(int n)
    {
        fails = 0;
        var sw = Stopwatch.StartNew();
        Console.WriteLine($"🧪 헤드리스 테스트 — 씨앗 {n}");
        if (n > 0)
        {
            Section("1. 새 저장 완주", () => Bots(n));
            Section("2. 무작위 입력", () => Fuzz(n));
        }
        else Console.WriteLine("완주 봇과 퍼징 생략");
        Section("3. 저장 판 버전", Migration);
        Section("4. 행성 관문 · 한도", Zones);
        Section("5. 무한 궤도", Endless);
        Section("6. GAME OVER 만 거듭하기 · 다시 불러오기", () => GameOvers(Math.Max(3, n / 4)));
        Section("7. 무한 궤도 60층", DeepEndless);
        Section("8. 가게 제거·기존 소모품 호환", Consumables);
        Section("9. 수동 사격", () => Clicks(Math.Max(4, n / 2)));
        Section("10. 회로 단계 · 선행 · 갈래 · 환불", Circuit);
        Section("11. 일반 출동 특성 · 환경 공격 분리", Traits);
        Section("12. 배 — PickMain 주포 · 전용 칸은 그 주포에서만", Ships);
        Section("13. 작살선 욘두 화살 — 커서 아래 첫 방 · 꺾여 이어 튐", Yondu);
        Section("14. 궤도 포격 — 칸 사면 발동 · 늦게 떨어져 피해", OrbStrike);
        Section("15. 새 주포 · 보조 무기 · 자석 삭제", ModernWeapons);
        Section("16. 예열 포신", SpinBarrel);
        Section("17. 보조 무기 피해 70%", SideDamage);
        Section("18. 초신성 씨앗 · 쌍둥이 · 저장", Nova);
        Section("19. 트리 펼침 연출 없음", TreeIntroSave);
        Section("20. 피해 집계 — 드론 · 폭발 · 행성 특성", DamageAttribution);
        Section("21. 플레이 기록 — 지정 파일 격리 · 손상 줄 · 재로딩", HandProfiles);
        Section("22. 저장 값 검증 — 손상된 숫자 · 진행 · 버전", SaveValidation);
        Section("23. 첫 발 강타 · 대왕 드론 · 여진", NewSkills);
        Section("24. 관문 기한 · 복제 · 기록 보너스", GateDeadline);
        Section("25. 구역별 루트 공개와 AUTO", Discovery);
        Section("26. 이전 궤도에서 보스 도전 진입", LockedOrbit);
        Section("27. 고유 패턴 수동 저지와 AUTO 구분", Counters);
        Section("28. 버전별 저장 확장과 구매 이력", UpgradeSaves);
        Section("29. 관문 3판 대기 · 2판 기한 · 체력 이어짐", GateWaitFlow);
        Section("30. 연료 곡선", FuelCurve);
        Section("31. 성장표", GrowthTable);
        Section("32. 영어판 스킬 및 행성 안내", EnglishTooltips);
        Console.WriteLine();
        Console.WriteLine(fails == 0 ? $"✅ 모두 통과 ({sw.Elapsed.TotalSeconds:0}초)" : $"❌ 실패 {fails}건 ({sw.Elapsed.TotalSeconds:0}초)");
        return fails == 0 ? 0 : 1;
    }

    static void GrowthTable()
    {
        if (SweepSim.GateHp.Length != SweepSim.ZoneName.Length) Fail("보스 체력 표 길이");
        for (int z = 1; z < SweepSim.GateHp.Length; z++)
            if (SweepSim.GateHp[z] <= SweepSim.GateHp[z - 1]) Fail("보스 체력 증가 " + z);
        var sim = New(3500);
        sim.S.planets = 4095;
        for (int z = 0; z < SweepSim.ZoneName.Length; z++)
        {
            double box = 0;
            for (int i = 0; i < SweepSim.NodeCount; i++)
            {
                if (SweepSim.Zone[i] != z || SweepSim.Retired(i) || SweepSim.Nodes[i].id.StartsWith("p_") || sim.OtherShipNode(i)) continue;
                int saved = sim.S.lv[i];
                for (int level = 0; level < SweepSim.Nodes[i].max; level++) { sim.S.lv[i] = level; box += sim.Cost(i); }
                sim.S.lv[i] = saved;
            }
            if (box <= 0 || !Finite(box)) Fail("상자 값 합 " + z);
        }
    }

    static void FuelCurve()
    {
        double wanted = 1 + (150.0 / 18 - 1) / 2; // 임시값: 늘어나는 연료의 절반은 행성 기본값
        double ratio = SweepSim.PlanetFuel[11] / SweepSim.PlanetFuel[0];
        if (SweepSim.PlanetFuel.Length != 12 || ratio < 4 || ratio > 7) Fail($"행성 기본 연료 비 {ratio:0.00} (설계 {wanted:0.00})");
        for (int z = 1; z < SweepSim.PlanetFuel.Length; z++) if (SweepSim.PlanetFuel[z] <= SweepSim.PlanetFuel[z - 1]) Fail("행성 기본 연료 증가 " + z);
        var sim = New(3400);
        double plain = sim.FuelMax;
        sim.S.lv[Ix("c_fuel")] = 1;
        if (sim.FuelMax <= plain) Fail("연료 탱크가 판 연료를 늘리지 않음");
        double tank = sim.FuelMax;
        sim.S.lv[Ix("d_fix")] = 1;
        if (!SweepSim.Retired(Ix("d_fix")) || sim.FuelMax != tank) Fail("폐기된 급유 드론이 기본 연료를 바꿈");
        sim.StartRun();
        if (Math.Abs(sim.R.max - sim.FuelMax) > 1e-9) Fail("판 시작 연료에 연료 칸 미반영");
        var late = New(3401);
        for (int z = 1; z < SweepSim.PlanetFuel.Length; z++) late.S.planets |= 1 << SweepSim.OrbitOrder[z];
        late.S.gateWait = 1;
        late.SetOrbit(SweepSim.OrbitOrder[11]);
        if (Math.Abs(late.FuelMax / plain - ratio) > 1e-9) Fail("마지막 행성 기본 연료 미반영");
    }
    static void SideDamage()
    {
        for (int cat = 1; cat <= 7; cat++) if (SweepSim.SideDamage(100, cat) != 70) Fail("보조 피해 분류 " + cat);
        if (SweepSim.SideDamage(100, SweepSim.OrbCat) != 70) Fail("궤도 포격 피해");
        foreach (int cat in new[] { 0, SweepSim.DroneCat, SweepSim.BlastCat, SweepSim.HoleCat, SweepSim.TraitCat, SweepSim.NovaCat }) if (SweepSim.SideDamage(100, cat) != 100) Fail("보조 외 피해 분류 " + cat);
        var sim = New(701); sim.S.lv[Ix("w_laser")] = 1;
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
        Reject((s, m) => s.gateMax = double.PositiveInfinity, "무한 관문 체력");
        Reject((s, m) => m.bestZone = -1, "음수 최고 순위");
        Reject((s, m) => s.lv[0] = -1, "음수 강화");
        Reject((s, m) => s.orbit = 999, "없는 행성");
        Reject((s, m) => s.gateRuns = -1, "음수 남은 출동");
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
            var sim = New(seed); sim.S.main = 0; sim.StartRun(); sim.R.junk.Clear(); sim.R.pend.Clear(); sim.R.drones.Clear(); sim.R.fuel = sim.R.max = 999; return sim;
        }
        var first = Empty(1801); first.S.lv[Ix("c_first")] = 1; first.R.consDmg = 1000;   // 임시값
        var d1 = Target(first, 100000); first.ClickShot(d1.x, d1.y); int hit1 = d1.max - d1.hp;
        first.R.clickCd = 0; first.ClickShot(d1.x, d1.y); int hit2 = d1.max - d1.hp - hit1;
        if (Math.Abs(hit1 - 1.3 * hit2) > 2 || !d1.mainHit) Fail("첫 발 강타 피해가 잔해마다 한 번 적용되지 않음");   // 임시값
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
        var old = new SweepState { version = 34, lv = new int[129] };
        var moved = new SweepSim(old, null, 1805);
        if (moved.S.version != new SweepState().version || moved.Lv("c_first") != 0 || moved.Lv("c_twin") != 0 || moved.Lv("b_after") != 0 || moved.Lv("d_home") != 0 || moved.Lv("d_king") != 0) Fail("34판 저장 초기화");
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
            string head = "행성순위\t초당누름\t누른%\t관문초\t관문노림%\t판초\n";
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
        SweepSim EmptyRun(int zone)
        {
            var sim = AtZone(zone, 1); // 일반 출동에서만 행성 특성이 작동한다.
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
        var drone = EmptyRun(0);
        double mid = (SweepSim.Orbits[0].bi + drone.Bo) / 2;
        var chip = Target(drone, 1, SweepSim.EX + mid, SweepSim.EY);
        drone.DebugDrones(1); drone.R.drones[0].cd = 0;
        drone.Tick(1.0 / 60, 5000, 5000, false, false);
        if (!chip.dead) Fail("드론 집계 시험 표적이 살아 있음");
        Only(drone, 9, 1, "드론");

        var blast = EmptyRun(0); var tough = Target(blast, 1000000);
        blast.DebugBlast(tough.x, tough.y);
        if (tough.hp == tough.max) Fail("폭발 집계 시험 피해 없음");
        Only(blast, 10, tough.max - tough.hp, "폭발");

        var trait = EmptyRun(6);
        var first = Target(trait, 7); var second = Target(trait, 11, 485);
        first.sig = second.sig = 7; first.grp = second.grp = 44;
        trait.DebugKill(first);
        Array.Clear(trait.R.dmgBy, 0, trait.R.dmgBy.Length);
        trait.Tick(0.2, 5000, 5000, false, false);
        if (!second.dead) Fail("천왕성 결정 연쇄가 발생하지 않음");
        Only(trait, 12, 11, "행성 특성");
        Console.WriteLine("   드론 → 드론 · 폭발 → 폭발·연쇄 · 천왕성 결정 → 행성 특성");
    }
    static void Nova()
    {
        var sim = New(711);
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
        var twin = New(712);
        twin.S.lv[Ix("n_seed")] = 1; twin.S.lv[Ix("n_twin")] = 1;
        twin.StartRun(); twin.R.fuel = twin.R.max = 999;
        twin.Tick(12.1, 480, 310, false, false);
        if (twin.R.novas.Count != 2) Fail("쌍둥이 별 생성");
        var saved = new SweepSim(twin.S, twin.M, 713);
        if (saved.S.version != new SweepState().version || saved.Lv("n_seed") != 1 || saved.Lv("n_twin") != 1 || saved.S.lv.Length != SweepSim.NodeCount) Fail("초신성 칸 저장 왕복");
        var old = new SweepSim(new SweepState { version = 30, lv = new int[129] }, null, 714);
        if (old.S.version != new SweepState().version || old.S.lv.Length != SweepSim.NodeCount || old.Lv("n_seed") != 0) Fail("판 30 → 현재 이주");
    }
    // ☄ 11-27 궤도 포격 (9번째 보조 무기 · 원본 gear-era-1124) — 안 사면 0 · 사면 공격 때 발동 · 과녁 뒤 OrbDelay 초에 터져 제 몫(13)으로 센다
    static void OrbStrike()
    {
        var sim = New(91);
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
        if (SweepSim.NodeCount != SweepSim.Nodes.Length || SweepSim.Nodes.Select(n => n.id).Distinct().Count() != SweepSim.NodeCount || SweepSim.WeaponNode.Length != 9) Fail("스킬 ID 및 무기 칸 수");
        foreach (var n in SweepSim.Nodes) if (n.id.StartsWith("w_mag") || n.id.StartsWith("ft_") || n.id.StartsWith("ff_") || n.id.StartsWith("fc_")) Fail("삭제 칸 잔존 " + n.id);
        foreach (var id in new[] { "w_chain", "w_frz", "w_clus" })
            if (SweepSim.Nodes.Count(n => n.id == id || n.id == id + "_u" || n.id == id + "_a") != 3) Fail("보조 무기 세 칸 " + id);
        var a = New(78);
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
        if (!a.AwkOwned || a.AwkEffectCount != 1) Fail("냉동 각성 보유 상태 오류");
        if (a.AwkName != "빙창 낙하") Fail("냉동 각성 이름 불일치: " + a.AwkName);
        Console.WriteLine("   보조 무기 냉동·전격·분열 동작 · 3칸 압축 · 자석 삭제");
    }

    // 🏹 11-27 작살선 (c64a2d03 · 1ddb119e) — 커서 바로 아래 싼 잔해를 비싼 이웃보다 먼저 · 다음 잔해로 꺾여 튄다 · 언 잔해는 튀는 수를 안 쓴다
    static void Yondu()
    {
        var sim = New(77); sim.S.main = SweepSim.HarpoonShip;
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
        if (sim.M.endless ? S.orbit != SweepSim.Mobius : sim.GateUp && S.orbit != SweepSim.OrbitOrder[sim.Frontier]) Fail($"{where}: 보스 도전 중 이전 궤도 선택");
        if (S.gateRuns < 0) Fail($"{where}: 남은 출동 {S.gateRuns}");
        for (int i = 0; i < SweepSim.NodeCount; i++)
        {
            var nd = SweepSim.Nodes[i];
            if (S.lv[i] < 0 || S.lv[i] > nd.max) { Fail($"{where}: {nd.id} 레벨 {S.lv[i]} / {nd.max}"); break; }
            if (sim.State(i) != NodeSt.Can) continue;
            int route = SweepSim.SkillRoute(i);
            if (route < 0 ? SweepSim.PurchaseZone(i, S.lv[i] + 1) > sim.ZoneOpen : !sim.ResearchVisible(route))
                Fail($"{where}: {nd.id} 공개 전 구매 가능");
            if (!(sim.TileCost(i) > 0 && Finite(sim.TileCost(i)))) { Fail($"{where}: {nd.id} 값 {sim.TileCost(i)}"); break; }
        }
        if (!(sim.ValMult > 0 && Finite(sim.ValMult))) Fail($"{where}: 값 배율 {sim.ValMult}");
        if (!(sim.HpMul > 0 && Finite(sim.HpMul))) Fail($"{where}: 체력 배율 {sim.HpMul}");
    }

    static void EndRunNow(SweepSim sim)
    {
        var run = sim.R;
        run.fuel = 0;
        for (int i = 0; !run.over && i < 20000; i++)
        {
            sim.Tick(.05, 480, 300, false, false);
            sim.Events.Clear();
        }
        if (!run.over) Fail("연료 소진 후 정산 시간 초과");
    }

    static void PlayRun(SweepSim sim, Random rng, bool clicks, bool clearCheckpoint = false)
    {
        sim.StartRun(); var R = sim.R; double ax = 480, ay = 300; long ticks = 0;
        if (clearCheckpoint)
        {
            // Exercise the full floor progression deterministically, independent of pilot DPS.
            bool due = sim.M.depth % 5 == 0;
            if ((R.launchGate != null) != due || due && !sim.DebugBreakGate())
                Fail($"무한 {sim.M.depth}층 보스 등장 또는 격파 오류");
        }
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
        var mins = new List<double>(); var overs = new List<int>();
        for (int seed = 1; seed <= n; seed++)
        {
            var r = Program.RunQuiet(seed * 7 + 1);
            if (!r.won) { Fail($"씨앗 {seed * 7 + 1}: 끝나지 않음 ({r.minutes:0}분 · 순위 {r.frontier})"); continue; }
            if (r.gateUsed.Any(n => n < 1)) Fail($"씨앗 {seed * 7 + 1}: 보스 구역 누락");
            mins.Add(r.minutes); overs.Add(r.gameOvers);
        }
        if (mins.Count == 0) return;
        mins.Sort();
        Console.WriteLine($"   끝 {mins.Count}/{n} · 분 최소 {mins[0]:0} · 가운데 {mins[mins.Count / 2]:0} · 최대 {mins[^1]:0} · GAME OVER 평균 {overs.Average():0.0}");
        if (mins[^1] > 360) Fail($"너무 긴 판 {mins[^1]:0}분");
    }

    static void Fuzz(int n)
    {
        long steps = 0;
        for (int seed = 1; seed <= n; seed++)
        {
            var rng = new Random(seed * 131);
            var sim = New(seed);
            for (int cyc = 0; cyc < 80 && !sim.M.won; cyc++)
            {
                string at = $"씨앗 {seed} 걸음 {cyc}";
                if (sim.S.dead) { sim.NextClone(); if (!sim.PickMain(rng.Next(SweepSim.Ships.Length))) sim.PickMain(0); }
                if (rng.NextDouble() < .25) sim.S.cash += Math.Pow(10, rng.Next(2, 10));
                int acts = rng.Next(1, 12);
                for (int a = 0; a < acts; a++)
                {
                    switch (rng.Next(9))
                    {
                        case 0: case 1: case 2: case 3: sim.BuyTile(rng.Next(SweepSim.NodeCount)); break;
                        case 4: sim.PickMain(rng.Next(SweepSim.Ships.Length)); break;
                        case 5: sim.ResetSkillRoute(rng.Next(SweepSim.SkillRoutes.Length)); break;
                        case 6:
                            var available = Enumerable.Range(0, SweepSim.NodeCount).Where(i => sim.State(i) == NodeSt.Can).ToArray();
                            if (available.Length > 0) sim.BuyTile(available[rng.Next(available.Length)]);
                            break;
                        case 7: sim.SetOrbit(rng.Next(SweepSim.Orbits.Length)); break;
                        case 8: sim.BuyPermit(rng.Next(SweepSim.Orbits.Length)); break;
                    }
                    steps++; Check(sim, at);
                }
                PlayRun(sim, rng, true);
                Check(sim, at + " 판 뒤");
            }
        }
        Console.WriteLine($"   걸음 {steps}");
    }

    static int Ix(string id) => Array.FindIndex(SweepSim.Nodes, x => x.id == id);

    static void TreeIntroSave()
    {
        var fresh = New(714);   // 12-04 트리 펼침 연출 뺌 (사장님 「스킬 쫙 하는 연출 빼」) → 조종실이 켜지는 연출로
        if (fresh.S.treeIntro) Fail("새 회사에서 트리 펼침이 아직 켜짐");
        var opts = new JsonSerializerOptions { IncludeFields = true };
        var old = JsonSerializer.Deserialize<SweepState>("{\"version\":31,\"cash\":25}", opts);
        if (old == null || new SweepSim(old, null, 714).S.treeIntro) Fail("옛 저장 초기화 후 트리 펼침이 켜짐");
        fresh.S.treeIntro = false;
        var seen = JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(fresh.S, opts), opts);
        if (seen == null || new SweepSim(seen, null, 714).S.treeIntro) Fail("이미 본 회사에서 트리 연출이 다시 뜸");
    }

    static void Migration()
    {
        foreach (int version in new[] { 22, 23, 26, 27, 28, 29, 30, 31, 32, 33, 34 })
        {
            var old = new SweepState { version = version, cash = 777, lv = new int[129] };
            var reset = new SweepSim(old, new SweepMeta { clone = 9 }, 1);
            if (reset.S.version != new SweepState().version || reset.S.cash != 0 || reset.S.main != -1 || reset.M.clone != 1 || reset.S.lv.Length != SweepSim.NodeCount)
                Fail($"판 {version} 저장 초기화");
        }
        var current = New(7); current.S.cash = 123; current.S.lv[Ix("c_pow")] = 2;
        var opts = new JsonSerializerOptions { IncludeFields = true };
        var state = JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(current.S, opts), opts);
        var meta = JsonSerializer.Deserialize<SweepMeta>(JsonSerializer.Serialize(current.M, opts), opts);
        var loaded = new SweepSim(state, meta, 7);
        if (loaded.S.version != new SweepState().version || loaded.S.cash != 123 || loaded.S.main != 0 || loaded.Lv("c_pow") != 2)
            Fail("현재 저장 왕복");
    }

    static bool BuyCheapest(SweepSim sim, int zmax)
    {
        int best = -1; double bc = double.MaxValue;
        for (int i = 0; i < SweepSim.NodeCount; i++)
            if (SweepSim.Zone[i] <= zmax && !SweepSim.Nodes[i].id.StartsWith("p_") && !SweepSim.Infinite(i) && sim.State(i) == NodeSt.Can && sim.TileCost(i) < bc) { bc = sim.TileCost(i); best = i; }
        return best >= 0 && sim.BuyTile(best);
    }

    static void Zones()
    {
        var sim = New(5); sim.S.cash = 1e12;
        int moon = Ix("p_moon");
        if (sim.State(moon) == NodeSt.Can) Fail("돈이 있어도 달 항로를 살 수 있음");
        for (int guard = 0; guard < 4000; guard++) if (!BuyCheapest(sim, 0)) break;
        if (sim.Open(1)) Fail("관문을 안 부쉈는데 달이 열림");
        sim.SetOrbit(0); sim.StartRun();
        var g = sim.GateJunk; if (g == null) { Fail("지구 판에 관문이 없음"); return; }
        g.hp = g.max / 2; sim.S.gateRuns = 9; EndRunNow(sim);   // 기한은 따로 (여기선 체력 이어짐만)
        sim.StartRun(); g = sim.GateJunk;
        if (g == null || Math.Abs(g.hp - g.max / 2) > 2) Fail("못 부순 관문 체력이 다음 판에 이어지지 않음"); EndRunNow(sim);
        for (int z = 0; z + 1 < SweepSim.OrbitOrder.Length; z++)
        {
            sim.SetOrbit(SweepSim.OrbitOrder[sim.Frontier]); sim.S.gateWait = 0; sim.StartRun();
            if (!sim.DebugBreakGate()) { Fail($"{SweepSim.ZoneName[sim.Frontier]} 판에 관문이 없음"); break; }
            EndRunNow(sim);
            int next = SweepSim.OrbitOrder[z + 1];
            if (!sim.Open(next)) { Fail($"관문을 부쉈는데 {SweepSim.Orbits[next].name} 가 안 열림"); break; }
            Check(sim, "관문 " + z);
        }
        if (!sim.HasGate) Fail("성간 관문 없음");
        sim.S.gateWait = 0; sim.StartRun(); if (!sim.DebugBreakGate() || !sim.M.cleanReady) Fail("성간 관문 뒤 청산 출동"); else { EndRunNow(sim); sim.StartRun(); if (!sim.R.clean) Fail("성간 관문 뒤 최종 판"); }
        Console.WriteLine($"   관문 {SweepSim.OrbitOrder.Length - 1}개 → 열린 곳 {SweepSim.ZoneName[sim.ZoneOpen]}");
    }

    static void Endless()
    {
        var sim = New(9); var rng = new Random(9);
        sim.S.cash = 1e13;
        for (int i = 0; i < 3000; i++) sim.BuyTile(i % SweepSim.NodeCount);
        sim.M.won = true;
        sim.EnterEndless();
        if (!sim.M.endless || sim.M.won) Fail("무한 궤도로 못 들어감");
        double hp0 = sim.HpMul; int d0 = sim.M.depth;
        for (int r = 0; r < 6; r++) { PlayRun(sim, rng, false, clearCheckpoint:true); Check(sim, $"무한 {r}"); }
        if (sim.M.depth != d0 + 6) Fail($"층이 안 늘어남 {d0} → {sim.M.depth}");
        if (!(sim.HpMul > hp0)) Fail("층이 늘어도 체력이 그대로");
        Console.WriteLine($"   {d0}층 → {sim.M.depth}층 · 체력 ×{sim.HpMul / hp0:0.0}");
    }

    // 6 — 회사 여러 대를 연달아 파산 · 파산 뒤 다시 불러와도 칸이 그대로인가
    static void GameOvers(int n)
    {
        var opts = new JsonSerializerOptions { IncludeFields = true };
        for (int seed = 1; seed <= n; seed++)
        {
            var sim = New(seed * 17);
            for (int c = 0; c < 10; c++)
            {
                sim.S.cash = 1e7;
                for (int k = 0; k < 30; k++) BuyCheapest(sim, sim.ZoneOpen);
                sim.S.gateRuns = 1; sim.S.gateWait = 0; sim.StartRun(); EndRunNow(sim);
                if (!sim.S.dead || sim.S.gateRuns != 0) { Fail($"씨앗 {seed} 복제 {c}: GAME OVER 없음"); break; }
                int clone = sim.M.clone, tapes = sim.M.tapes, history = sim.M.history.Count;
                sim.NextClone();
                if (sim.M.clone != clone + 1 || sim.M.tapes != tapes + 1 || sim.M.history.Count != history + 1 || sim.M.lastFail != 0 || sim.S.dead || sim.S.main != -1 || sim.S.gateRuns != SweepSim.GateRunsFirst)
                    Fail($"씨앗 {seed} 복제 {c}: 기록 또는 초기 상태");
                if (!sim.PickMain(c % SweepSim.Ships.Length)) sim.PickMain(0);
                sim.S.cash = 1e9; for (int k = 0; k < 100; k++) BuyCheapest(sim, 0);
                var snap = (int[])sim.S.lv.Clone();
                var state = JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(sim.S, opts), opts);
                var meta = JsonSerializer.Deserialize<SweepMeta>(JsonSerializer.Serialize(sim.M, opts), opts);
                sim = new SweepSim(state, meta, seed);
                if (!sim.S.lv.SequenceEqual(snap) || sim.M.clone != clone + 1 || sim.M.history.Count != history + 1 || sim.M.tapes != tapes + 1)
                    Fail($"씨앗 {seed} 복제 {c}: 저장 왕복");
                Check(sim, $"씨앗 {seed} 복제 {c}");
            }
        }
        Console.WriteLine($"   {n}씨앗 × GAME OVER 10회 · 저장 왕복");
    }

    static void DeepEndless()
    {
        var sim = New(21); var rng = new Random(21);
        sim.S.cash = 1e13;
        for (int i = 0; i < 3000; i++) sim.BuyTile(i % SweepSim.NodeCount);
        sim.M.won = true; sim.EnterEndless();
        for (int r = 0; r < 60; r++) { PlayRun(sim, rng, false, clearCheckpoint:true); Check(sim, $"무한 {sim.M.depth}층"); if (fails > 0 && fails > 20) break; }
        if (sim.S.dead || sim.M.depth != 61 || sim.M.bestDepth != 61 || sim.M.cleanReady || sim.M.won) Fail("무한 60층 진행 또는 최고 기록 오류");
        Console.WriteLine($"   {sim.M.depth}층 · 체력 ×{sim.HpMul:0} · 값 ×{sim.ValMult:0.0e0} · 돈 {sim.S.cash:0.0e0}");
    }

    // 8 — 소모품은 다음 판에만 먹고 사라진다
    static void Consumables()
    {
        var sim = New(33);
        sim.S.cash = 1e9;
        sim.S.lv[Ix("e_shop")] = 1;
        sim = new SweepSim(sim.S, sim.M, 33);
        if (sim.S.lv[Ix("e_shop")] != 0 || !SweepSim.Retired(Ix("e_shop"))) Fail("가게 제거 또는 해금 환불 실패");
        double refunded = sim.S.cash;
        if (refunded <= 1e9) Fail("가게 해금 비용 미환불");
        sim = new SweepSim(sim.S, sim.M, 33);
        if (sim.S.cash != refunded) Fail("가게 해금 비용 중복 환불");
        double fuel0 = sim.FuelMax;
        if (sim.BuyTile(Ix("e_shop"))) Fail("제거된 가게 접근 가능");
        sim.S.nFuel = 10; sim.S.nDmg = 20; sim.S.nVal = 15; // Existing saves retain already purchased consumables.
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

    // 10 — 클릭한 판이 더 부순다
    static void Clicks(int n)
    {
        long a = 0, b = 0;
        for (int seed = 1; seed <= n; seed++)
        {
            var s1 = New(seed); var s2 = New(seed);
            PlayRun(s1, new Random(seed), false); PlayRun(s2, new Random(seed), true);
            a += s1.R.broke; b += s2.R.broke;
        }
        if (!(b > a)) Fail($"클릭해도 더 안 부숨 ({a} vs {b})");
        Console.WriteLine($"   첫 판 부순 수 — 클릭 없음 {a} · 클릭 {b} ({(a > 0 ? (double)b / a : 0):0.00}배)");
    }

    static void Ships()
    {
        var ids = string.Join(",", SweepSim.Ships.Select(x => x.id));
        if (ids != "old,missile,harpoon") Fail($"주포 차례: {ids}");
        if (SweepSim.FormKey.Length != SweepSim.Ships.Length) Fail("전용 칸 머리 수");
        for (int s = 0; s < SweepSim.Ships.Length; s++)
        {
            var sim = new SweepSim(null, null, 20 + s); sim.M.bestZone = 99;   // 주포 다 열림
            if (!sim.PickMain(s) || sim.PickMain((s + 1) % SweepSim.Ships.Length) || sim.Ship != s) Fail($"주포 {s} 선택");
            sim.S.cash = 1e30; sim.S.planets = 2047; sim.S.lv[Ix("c_pow")] = SweepSim.Nodes[Ix("c_pow")].max;
            for (int other = 1; other < SweepSim.Ships.Length; other++)
            {
                string id = SweepSim.FormKey[other] + "_a";
                if (SweepSim.ShipOfNode(id) != other) Fail($"전용 칸 {id} 소유 주포");
                if (sim.State(Ix(id)) != (other == s ? NodeSt.Can : NodeSt.Hidden)) Fail($"주포 {s}의 {id} 표시");
            }
            if (s > 0)
            {
                foreach (var step in sim.RouteSteps(10))
                    if (!sim.BuyTile(step.stat)) Fail($"주포 {s} 전용 칸 구매 실패 {sim.NodeName(step.stat)}");
                if (sim.MainTier != 3 || !sim.AwkOwned) Fail($"주포 {s} 전용 칸 각성");
            }
            sim.StartRun(); var r = sim.R; r.fuel = r.max = 20;
            for (int t = 0; t < 400 && !r.over; t++) { sim.Tick(.05, 480, 300, true, false); Check(sim, $"주포 {s} 걸음 {t}"); sim.Events.Clear(); }
        }
        Console.WriteLine($"   PickMain 3종 · 전용 칸 격리 · 출동");
    }


    static void GateWaitFlow()
    {
        var s = new SweepSim(null, null, 4); s.PickMain(0);
        if (s.S.gateWait != SweepSim.GateWaitN || s.GateUp) Fail("새 게임 관문 대기");
        for (int i = 0; i < SweepSim.GateWaitN; i++)
        {
            s.StartRun(); if (s.GateJunk != null) Fail($"대기 {i + 1}판에 관문이 나옴");
            EndRunNow(s); if (s.S.dead || s.S.gateRuns != SweepSim.GateRunsFirst) Fail($"대기 {i + 1}판에 기한이 줆");
        }
        if (!s.GateUp) Fail("대기 끝에 관문 등장 안 함");
        s.StartRun(); var g = s.GateJunk; if (g == null) { Fail("4판째 관문 없음"); return; }
        g.hp = (int)(g.max * 0.6); EndRunNow(s);
        if (s.S.dead || s.S.gateRuns != SweepSim.GateRunsFirst - 1) Fail("보스 첫 판 뒤 기한");
        s.StartRun(); g = s.GateJunk; if (g == null || Math.Abs(g.hp - g.max * 0.6) > g.max * 0.02 + 1) Fail("관문 체력이 다음 판에 안 이어짐");
        EndRunNow(s);
        for (int attempt = 2; attempt < SweepSim.GateRunsFirst; attempt++) { if (s.S.dead) Fail("Deadline expired early"); s.StartRun(); EndRunNow(s); }
        if (!s.S.dead) Fail("Deadline expired without game over");
        var b = new SweepSim(null, null, 5); b.PickMain(0); b.S.gateWait = 0; b.StartRun();
        if (!b.DebugBreakGate()) Fail("관문 파괴"); EndRunNow(b);
        if (b.Frontier != 1 || b.S.gateWait != SweepSim.GateWaitN || b.S.gateRuns != SweepSim.GateRunsN || b.GateUp) Fail("다음 행성 대기 다시 3판");
    }

    static void GateDeadline()
    {
        var a = new SweepSim(null, null, 1);
        a.StartRun(); if (!a.R.over || a.S.runs != 0) Fail("PickMain 전 StartRun 거절");
        if (a.PickMain(-1) || a.PickMain(3) || !a.PickMain(0) || a.PickMain(1)) Fail("PickMain 범위와 단일 선택");
        a.StartRun(); if (a.R.over || a.S.runs != 1) Fail("출동 시작");
        var lockA = new SweepSim(null, null, 2);
        if (lockA.PickMain(1) || lockA.PickMain(2)) Fail("주포 해금 전 선택");
        lockA.M.bestZone = SweepSim.MainUnlockZone[1]; if (lockA.PickMain(2) || !lockA.PickMain(1)) Fail("미사일 해금 · 작살 잠김");
        var deadline = New(1); deadline.S.gateRuns = 1; deadline.StartRun(); EndRunNow(deadline);
        if (!deadline.S.dead || deadline.S.gateRuns != 0) Fail("기한 0 GAME OVER");
        deadline.StartRun(); if (!deadline.R.over) Fail("dead 출동 거절");
        int oldClone = deadline.M.clone; deadline.NextClone();
        if (deadline.M.clone != oldClone + 1 || deadline.M.tapes != 1 || deadline.M.lastFail != 0 || deadline.M.history.Count != 1) Fail("다음 복제 기록");
        if (deadline.S.gateRuns != SweepSim.GateRunsFirst || deadline.S.main != -1 || deadline.S.dead || deadline.S.runs != 0) Fail("다음 복제 초기 상태");
        var gate = New(1); gate.StartRun(); if (gate.GateJunk == null || !gate.DebugBreakGate()) Fail("지구 관문 파괴");
        EndRunNow(gate); if (gate.Frontier != 1 || gate.S.gateRuns != SweepSim.GateRunsN) Fail("관문 이후 기한");
        var bonus = New(1); bonus.M.bestZone = 3;
        if (Math.Abs(bonus.RecordBonus - .30) > 1e-9) Fail("기록 보너스 30% 시작");
        bonus.S.planets |= 1 << SweepSim.OrbitOrder[1];
        if (bonus.RecordBonus >= .30 || bonus.RecordBonus <= 0) Fail("기록 보너스 감소");
        bonus.S.planets |= 1 << SweepSim.OrbitOrder[2]; bonus.S.planets |= 1 << SweepSim.OrbitOrder[3];
        if (bonus.RecordBonus != 0) Fail("기록 보너스 종료");
        var old = new SweepState { version = 34, cash = 999, lv = null };
        SweepSaveValidation.Validate(old, new SweepMeta());
        var migrated = new SweepSim(old, new SweepMeta { clone = 9, playSeconds = 80 }, 1);
        if (migrated.S.version != new SweepState().version || migrated.S.cash != 0 || migrated.S.main != -1) Fail("v34 저장 초기화");
        var saved = New(2); saved.S.cash = 123; saved.M.bestZone = 4;
        var options = new JsonSerializerOptions { IncludeFields = true };
        var loaded = new SweepSim(JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(saved.S, options), options), JsonSerializer.Deserialize<SweepMeta>(JsonSerializer.Serialize(saved.M, options), options), 2);
        SweepSaveValidation.Validate(loaded.S, loaded.M);
        if (loaded.S.cash != 123 || loaded.S.main != 0 || loaded.M.bestZone != 4) Fail("저장 정상");
    }
}
