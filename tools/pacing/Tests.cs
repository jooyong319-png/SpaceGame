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
// 통과 = 오류 없음 + 규칙 검사(돈 · 관문 기한 · 칸 레벨 · 가격 · 구역)가 한 번도 안 깨짐. 실패하면 씨앗과 걸음을 찍는다.
static class Tests
{
    static int fails;
    static SweepSim New(int seed) { var sim = new SweepSim(null, null, seed); sim.PickMain(0); sim.S.gateWait = 0; return sim; }   // 옛 시험은 관문이 바로 있는 상태 (대기 3판은 30절)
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
        if (restored.Lv("c_spin") != 1 || restored.S.version != 45) Fail("예열 포신 저장 왕복");
    }

    static void Brink()
    {
        var sim = New(903);
        sim.S.lv[Ix("e_brink")] = 1;
        sim.StartRun(); sim.R.fuel = 3;
        var junk = sim.R.junk.First(d => !d.dead && d.sig != SweepSim.GateSig && d.k != SweepSim.Fuel && d.k != SweepSim.Tank && SweepSim.Types[d.k].val > 0);
        sim.DebugKill(junk);
        if (!sim.R.brinkSaid || sim.R.Earned <= 0) Fail("벼랑 끝 발동");
        var plain = New(903);
        plain.StartRun(); plain.R.fuel = 3;
        var same = plain.R.junk.First(d => !d.dead && d.sig != SweepSim.GateSig && d.k != SweepSim.Fuel && d.k != SweepSim.Tank && SweepSim.Types[d.k].val > 0);
        plain.DebugKill(same);
        if (Math.Abs(sim.R.Earned - 2 * plain.R.Earned) > 1e-6) Fail("벼랑 끝 값 두 배");
        var restored = new SweepSim(sim.S, sim.M, 904);
        if (restored.Lv("e_brink") != 1 || restored.S.version != 45) Fail("벼랑 끝 저장 왕복");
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
        Section("6. GAME OVER 만 거듭하기 · 다시 불러오기", () => GameOvers(Math.Max(3, n / 4)));
        Section("7. 무한 궤도 60층", DeepEndless);
        Section("8. 가게 제거·기존 소모품 호환", Consumables);
        Section("9. 수동 사격", () => Clicks(Math.Max(4, n / 2)));
        Section("10. 트리 자동 배치 — 겹침 금지", TreeLayout);
        Section("10b. Tree rules", TreeRules);
        Section("11. 행성 특성 — 행성마다 나오나", Traits);
        Section("12. 배 — PickMain 주포 · 전용 칸은 그 주포에서만", Ships);
        Section("13. 작살선 욘두 화살 — 커서 아래 첫 방 · 꺾여 이어 튐", Yondu);
        Section("14. 궤도 포격 — 칸 사면 발동 · 늦게 떨어져 피해", OrbStrike);
        Section("15. 새 주포 · 보조 무기 · 자석 삭제", ModernWeapons);
        Section("16. 예열 포신", SpinBarrel);
        Section("17. 벼랑 끝", Brink);
        Section("18. 보조 무기 피해 70%", SideDamage);
        Section("19. 초신성 씨앗 · 쌍둥이 · 저장", Nova);
        Section("20. 트리 펼침 연출 없음", TreeIntroSave);
        Section("21. 피해 집계 — 드론 · 폭발 · 행성 특성", DamageAttribution);
        Section("22. 플레이 기록 — 지정 파일 격리 · 손상 줄 · 재로딩", HandProfiles);
        Section("23. 저장 값 검증 — 손상된 숫자 · 진행 · 버전", SaveValidation);
        Section("24. 새 스킬 다섯 칸 효과", NewSkills);
        Section("25. 관문 기한 · 복제 · 기록 보너스", GateDeadline);
        Section("26. 갈림 · 완성 칸", Forks);
        Section("27. 탄종 가지 · 녹인 칸 · 보완", BranchAndHangar);
        Section("28. 각성 B", WeaponB);
        Section("29. 새 교차", NewCrosses);
        Section("30. 관문 3판 대기 · 2판 기한 · 체력 이어짐", GateWaitFlow);
        Section("31. 트리 개편", TreeReform);
        Section("32. 행성별 새 칸 · ★ 값", PlanetCellsAndFinishCost);
        Section("33. 칸 효과 측정", WorthCells);
        Section("34. 연료 곡선", FuelCurve);
        Section("35. 성장표", GrowthTable);
        Section("36. 약점 표식", WeakPoint);
        Section("37. P5-1 새 칸", () => { P5Cells(); P5Regression(); });
        Section("38. P5-2 새 칸", P5Second);
        Section("39. P5-2 검수 회귀 · 사슬 · HP 바", P5Review);
        Section("40. P5-3 새 칸", P5Third);
        Section("41. P6-1 행성 계단", PlanetStair);
        Section("42. P6-2 행성 값", PlanetBoxPrice);
        Section("43. P6-4 후반 출력 · 시세", LateOutputMarket);
        Section("44. P6-5 성장 측정", GrowthP65);
        Console.WriteLine();
        Console.WriteLine(fails == 0 ? $"✅ 모두 통과 ({sw.Elapsed.TotalSeconds:0}초)" : $"❌ 실패 {fails}건 ({sw.Elapsed.TotalSeconds:0}초)");
        return fails == 0 ? 0 : 1;
    }
    static void PlanetBoxPrice()
    {
        var sim = New(6202);
        for (int z = 0; z < 12; z++)
        {
            int one = Ix(SweepSim.PlanetBigOneId(z)), two = Ix(SweepSim.PlanetBigTwoId(z));
            double income = SweepSim.PlanetRunIncome[z];
            if (Math.Abs(sim.Cost(one) - Math.Ceiling(income * SweepSim.BoxPriceK)) > 1) Fail("큰 칸 ① 값 " + z);
            if (Math.Abs(sim.Cost(two) - Math.Ceiling(income * SweepSim.BoxPriceK * 1.6)) > 1) Fail("큰 칸 ② 값 " + z);   // 임시값
            int small = Enumerable.Range(0, SweepSim.NodeCount).First(i => sim.HasChain(i) && SweepSim.Zone[i] == z && !SweepSim.BigNodes.Contains(SweepSim.Nodes[i].id) && sim.ForkOf(i) < 0);
            double first = sim.Cost(small); sim.S.lv[small] = 1;
            if (Math.Abs(sim.Cost(small) - Math.Ceiling((first - 0.5) * SweepSim.LevelK)) > 3) Fail("단계 값 " + z);   // 임시값
            sim.S.lv[small] = 0;
            if (first < income * SweepSim.BoxPriceK * 0.25 || first > income * SweepSim.BoxPriceK * 0.61 + 1) Fail("작은 칸 값 " + z);   // 임시값
            double boxTotal = 0;
            for (int i = 0; i < SweepSim.NodeCount; i++)
            {
                if (SweepSim.Zone[i] != z || SweepSim.Retired(i) || sim.OtherShipNode(i) || !sim.HasChain(i)) continue;
                int saved = sim.S.lv[i];
                for (int level = 0; level < SweepSim.Nodes[i].max; level++) { sim.S.lv[i] = level; boxTotal += sim.Cost(i); }
                sim.S.lv[i] = saved;
            }
            if (boxTotal > income * SweepSim.BoxPriceK * 100) Fail("상자 합 상한 " + z);   // 임시값
        }
        int fork = Ix("w_laser_a");
        if (Math.Abs(sim.Cost(fork) - Math.Ceiling(SweepSim.PlanetRunIncome[4] * SweepSim.BoxPriceK * 0.8)) > 1) Fail("작은 갈림 값");   // 임시값
        int shipNode = Ix("fm_a");
        if (sim.Cost(shipNode) < SweepSim.PlanetRunIncome[1] * SweepSim.BoxPriceK * 0.25 || sim.Cost(shipNode) > SweepSim.PlanetRunIncome[1] * SweepSim.BoxPriceK * 0.61 + 1) Fail("배 전용 상자 값");   // 임시값
        int longNode = Ix("o_wide"); sim.S.lv[longNode] = 3; double third = sim.Cost(longNode); sim.S.lv[longNode] = 4;
        if (Math.Abs(sim.Cost(longNode) - Math.Ceiling((third - 0.5) * SweepSim.LateLevelK)) > 3) Fail("긴 단계 값");   // 임시값
    }
    static void GrowthP65()
    {
        var sim = New(6500); double plain = sim.DmgMul, fuel = sim.FuelMax;
        double[] power = { 1, 1.3, 1.6, 2.0 };   // 임시값
        for (int level = 1; level <= 3; level++) { sim.S.lv[Ix("c_pow")] = level; if (Math.Abs(sim.DmgMul / plain - power[level]) > 1e-9) Fail("빔 위력 " + level); }
        sim.S.lv[Ix("c_pow")] = 0;
        for (int level = 1; level <= 3; level++) { sim.S.lv[Ix("d_fix")] = level; if (Math.Abs(sim.FuelMax / fuel - (1 + 0.05 * level)) > 1e-9) Fail("급유 드론 " + level); }   // 임시값
        sim.S.lv[Ix("d_fix")] = 0;
        sim.S.lv[Ix("z11_output")] = 3;
        if (Math.Abs(sim.DmgMul / plain - 3) > 1e-9) Fail("성간 출력 3단계");   // 임시값
        var late = New(6501); late.M.bestZone = 99; late.S.planets = 4095; late.SetOrbit(late.MaxOrbit); late.S.gateWait = 3;   // 임시값
        var ladder = new Program.Ladder(); ladder.BeforeShop(late, 0); ladder.AfterShop(late, 0);
        if (late.Frontier != 11 || !double.IsNaN(ladder.rows[11].ready)) Fail("성간 첫 가게를 대기 뒤로 잘못 측정");
        late.S.gateWait = 0; ladder.BeforeShop(late, 0);
        if (double.IsNaN(ladder.rows[11].ready) || ladder.rows[11].ready <= 0) Fail("성간 대기 뒤 화력 측정");
    }

    static void LateOutputMarket()
    {
        var sim = New(6430); double baseDamage = sim.DmgMul, baseValue = sim.ValMult;
        string[] names = { "해왕성", "카이퍼", "오르트", "계면", "성간" };
        double[][] outputExpected = { new[] { 1.0, 1.10, 1.20, 1.30 }, new[] { 1.0, 1.10, 1.20, 1.30 }, new[] { 1.0, 1.08, 1.14, 1.20 }, new[] { 1.0, 1.15, 1.30, 1.50 }, new[] { 1.0, 1.50, 2.00, 3.00 } };   // 임시값
        double[][] marketExpected = { new[] { 1.0, 1.15, 1.30, 1.50 }, new[] { 1.0, 1.15, 1.30, 1.50 }, new[] { 1.0, 1.15, 1.30, 1.50 }, new[] { 1.0, 1.15, 1.30, 1.50 }, new[] { 1.0, 1.15, 1.30, 1.50 } };   // 임시값
        for (int z = 7; z <= 11; z++)
        {
            string output = "z" + z + "_output", market = "z" + z + "_market";
            int oi = Ix(output), mi = Ix(market);
            if (oi < 273 || mi != oi + 1 || SweepSim.Zone[oi] != z || SweepSim.Zone[mi] != z || SweepSim.Nodes[oi].max != 3 || SweepSim.Nodes[mi].max != 3 || !SweepSim.IconOrder.Contains(output) || !SweepSim.IconOrder.Contains(market) || SweepSim.IconAlias[output] != "c_pow" || SweepSim.IconAlias[market] != "e_val" || SweepSim.Nodes[oi].name != names[z - 7] + " 출력" || SweepSim.Nodes[mi].name != names[z - 7] + " 시세") Fail("후반 칸 데이터 " + z);   // 임시값
            if (sim.ChainParentIndex(mi) != oi || SweepSim.PlanetChains[SweepSim.ChainOf[oi]].name != Loc.T("강화")) Fail("강화 사슬 " + z);
            for (int level = 1; level <= 3; level++)
            {
                sim.S.lv[oi] = level; sim.S.lv[mi] = level;
                if (Math.Abs(sim.DmgMul / baseDamage - outputExpected[z - 7][level]) > 1e-9 || Math.Abs(sim.ValMult / baseValue - marketExpected[z - 7][level]) > 1e-9) Fail("후반 배율 " + z + "/" + level);
            }
            sim.S.lv[oi] = sim.S.lv[mi] = 0;
        }
        sim.S.lv[Ix("z7_output")] = 1; sim.S.lv[Ix("z8_output")] = 2;
        sim.S.lv[Ix("z7_market")] = 1; sim.S.lv[Ix("z8_market")] = 2;
        if (Math.Abs(sim.DmgMul / baseDamage - 1.10 * 1.20) > 1e-9 || Math.Abs(sim.ValMult / baseValue - 1.15 * 1.30) > 1e-9) Fail("행성 간 곱");   // 임시값
        double GateDamage(int level)
        {
            var s = P5Gate(7, false); s.S.lv[Ix("c_pow")] = 3; s.S.lv[Ix("z7_output")] = level;
            var gate = s.GateJunk; s.R.junk.RemoveAll(d => d != gate); gate.hp = gate.max = 1000000;
            s.DebugStrike(gate.x, gate.y); return gate.max - gate.hp;
        }
        double Reward(int level)
        {
            var s = P5Gate(7, false); s.S.lv[Ix("z7_market")] = level;
            var d = new Junk { k = SweepSim.Chip, x = 480, y = 300, hp = 1, max = 1, fade = 1 }; s.R.junk.Add(d);
            s.DebugHit(d, 100); return s.R.Earned;
        }
        double plainGate = GateDamage(0), plainReward = Reward(0);
        if (plainGate <= 0 || GateDamage(3) < plainGate * 1.27 || plainReward <= 0 || Math.Abs(Reward(3) / plainReward - 1.5) > 0.01) Fail("실제 관문 피해와 보상");   // 임시값
        var old = new SweepState { version = 44, lv = new int[273] }; old.lv[Ix("z11_weak")] = 2;
        SweepSaveValidation.Validate(old, new SweepMeta()); var moved = new SweepSim(old, new SweepMeta(), 6431);
        if (moved.S.version != 45 || moved.S.lv.Length != 283 || moved.Lv("z11_weak") != 2 || Enumerable.Range(273, 10).Any(i => moved.S.lv[i] != 0)) Fail("44→45 저장 확장");   // 임시값
    }
    static SweepSim P5Gate(int zone, bool bought)
    {
        var sim = New(4100 + zone + (bought ? 10 : 0));
        for (int i = 1; i <= zone; i++) sim.S.planets |= 1 << SweepSim.OrbitOrder[i];
        sim.SetOrbit(sim.MaxOrbit);
        sim.S.gateWait = 0;
        if (bought) sim.S.lv[Ix("z" + zone + "_weak")] = 1;
        sim.StartRun();
        return sim;
    }
    static void WeakPoint()
    {
        for (int zone = 0; zone < 4; zone++)
        {
            var none = P5Gate(zone, false);
            if (none.WeakVisible) Fail("안 산 약점 " + zone);
            var sim = P5Gate(zone, true); var gate = sim.GateJunk;
            if (gate == null || !sim.WeakVisible) { Fail("산 약점 " + zone); continue; }
            sim.R.junk.RemoveAll(d => d != gate); gate.hp = gate.max = 100000;
            sim.R.t = 0.5; sim.WeakPoint(out double x, out double y);
            int hp = gate.hp; sim.DebugStrike(x, y); int marked = hp - gate.hp;
            var plainGate = none.GateJunk; none.R.junk.RemoveAll(d => d != plainGate); plainGate.x = gate.x; plainGate.y = gate.y; plainGate.hp = plainGate.max = 100000; none.DebugStrike(x, y); int ordinary = 100000 - plainGate.hp;
            double firstK = zone == 0 || zone == 2 ? 1.35 : zone == 1 ? 1.3 : 2;   // 임시값
            if (ordinary <= 0 || Math.Abs(marked - ordinary * firstK) > 2) Fail("열린 약점 피해 " + zone + ": " + marked + "/" + ordinary);
            for (int level = 2; level <= 3; level++) { gate.hp = hp; sim.Events.Clear(); sim.S.lv[Ix("z" + zone + "_weak")] = level; sim.DebugStrike(x, y); double expectedK = zone <= 2 ? level == 2 ? 1.5 : 1.65 : level == 2 ? 2.5 : 3; if (!sim.Events.Any(e => e.kind == SwEv.WeakHit && Math.Abs(e.v - expectedK) < 1e-9)) Fail("약점 단계 " + zone + "/" + level); }   // 임시값
            sim.S.lv[Ix("z" + zone + "_weak")] = 1;
            if (!sim.Events.Any(e => e.kind == SwEv.WeakHit)) Fail("약점 명중 사건 " + zone);
            sim.Events.Clear(); gate.hp = hp; sim.DebugStrike(gate.x - 1000, gate.y - 1000);
            if (marked <= 0) Fail("약점 피해 " + zone);
            sim.R.t = zone == 3 ? 3 : 2.5;
            if (zone == 3) { if (sim.WeakOpen) Fail("드릴 닫힘"); sim.WeakPoint(out x, out y); gate.hp = hp; sim.DebugStrike(x, y); if (sim.Events.Any(e => e.kind == SwEv.WeakHit) || hp - gate.hp != ordinary) Fail("닫힌 약점 피해 ×1"); }
            sim.R.t += zone == 0 ? 3 : zone == 3 ? 4 : zone == 2 ? 0 : 2;
            sim.WeakPoint(out double nx, out double ny);
            if (zone < 3 && Math.Abs(nx - x) + Math.Abs(ny - y) < 1) Fail("약점 순환 " + zone);
        }
    }
    static void P5Cells()
    {
        var ids = SweepSim.Nodes.Skip(194).Take(27).Select(n => n.id).ToArray();
        if (ids.Length != 27 || ids.Distinct().Count() != 27) Fail("P5-1 칸 수");
        var saved40 = new SweepState { version = 40, lv = new int[194] }; saved40.lv[Ix("c_pow")] = 1;
        SweepSaveValidation.Validate(saved40, new SweepMeta()); var expanded = new SweepSim(saved40, new SweepMeta(), 4299);
        if (expanded.S.version != 45 || expanded.S.lv.Length != SweepSim.NodeCount || expanded.Lv("c_pow") != 1 || ids.Any(id => expanded.Lv(id) != 0)) Fail("40→41 새 칸 초기화");
        foreach (string id in ids)
        {
            int i = Ix(id); var sim = New(4200 + i);
            sim.S.cash = 1e30; sim.S.planets = 4095;
            ReadyParents(sim, id);
            if (sim.ForkOf(i) >= 0 && sim.ForkChosen(sim.ForkOf(i)) != -1) { sim.S.lv[i] = 1; }
            else if (!sim.Buy(i)) Fail("P5-1 구매 " + id);
            if (sim.Lv(id) <= 0 || SweepSim.Zone[i] < 0 || SweepSim.Zone[i] > 3 || !SweepSim.IconOrder.Contains(id) || !SweepSim.IconAlias.ContainsKey(id)) Fail("P5-1 데이터 " + id);
            if (!id.EndsWith("_weak") && !P5Effect(id)) Fail("P5-1 효과 " + id);
        }
        for (int zone = 0; zone < 4; zone++) if (!P5Gate(zone, true).WeakVisible) Fail("P5-1 보스 칸 " + zone);
    }
    static bool P5Effect(string id)
    {
        var s = New(5000 + Ix(id)); s.S.lv[Ix(id)] = 1; s.S.lv[Ix("b_n")] = 1; s.StartRun();
        s.R.junk.RemoveAll(d => d != s.GateJunk); s.R.fuel = s.R.max = 999; s.ManualFire = true;
        Junk Add(int k, int hp = 100, double x = 480, double y = 300, Att att = Att.None)
        { var d = new Junk { id = 9000 + s.R.junk.Count, k = k, hp = hp, max = hp, x = x, y = y, att = att, fade = 1, free = true }; s.R.junk.Add(d); return d; }
        switch (id)
        {
            case "z0_trail": { var d = Add(SweepSim.Sat, 10, 480, 300); s.R.ax = 475; s.R.ay = 300; s.Tick(.05, 485, 300, true, false); return d.hp < 10 && s.Events.Any(e => e.kind == SwEv.Beam); }
            case "z0_end": { var d = Add(SweepSim.Sat, 1); s.DebugStrike(d.x, d.y); return s.R.pend.Any(p => p.dk > 0); }
            case "z0_fuel": { var d = Add(SweepSim.Fuel, 1); s.DebugKill(d); return s.R.pend.Any(p => p.red && p.R > SweepSim.TankR); }
            case "z0_price": return P5Value(s, Add, SweepSim.Sat, Att.None, id);
            case "z0_chain": { var a = Add(SweepSim.Tank, 1); var b = Add(SweepSim.Tank, 1, 495, 300); s.DebugKill(a); return b.dead; }
            case "z1_lock": { var d = Add(SweepSim.Big, 1000); s.R.aimStill = 1; s.DebugStrike(480, 300); int strong = 1000 - d.hp; d.hp = 1000; s.S.lv[Ix(id)] = 0; s.R.aimStill = 1; s.DebugStrike(480, 300); return strong > 1000 - d.hp; }
            case "z1_cross": { var d = Add(SweepSim.Sat, 100, 540, 300); s.R.aimStill = 1; s.DebugStrike(480, 300); return d.hp < 100 && s.Events.Any(e => e.kind == SwEv.Beam); }
            case "z1_ruler": { s.S.lv[Ix("c_pow")] = 3; Add(SweepSim.Sat, 100); s.DebugFireW(1, 480, 300); return s.Events.Any(e => e.kind == SwEv.Beam && e.x == 480 && e.y == 300 && e.y2 == 245); }
            case "z1_reflect": { Add(SweepSim.Sat, 100, 20, 300); s.DebugFireW(1, 20, 300); return s.Events.Any(e => e.kind == SwEv.Beam && (e.x == 0 || e.x == 960)); }
            case "z1_vault": return P5Value(s, Add, SweepSim.Vault, Att.None, id);
            case "z1_slow": { s.S.lv[Ix("c_pow")] = 3; var d = Add(SweepSim.Big, 1000); s.R.aimStill = 1; s.DebugStrike(480, 300); int strong = 1000 - d.hp; d.hp = 1000; s.S.lv[Ix(id)] = 0; s.R.aimStill = 1; s.DebugStrike(480, 300); return strong > 1000 - d.hp; }
            case "z2_ice": { var d = Add(SweepSim.Sat, 100, 480, 300, Att.Ice); s.DebugHit(d, 1); return d.dead || d.att == Att.None; }
            case "z2_net": { double mid = (SweepSim.Orbits[s.S.orbit].bi + s.Bo) / 2; s.R.drones.Clear(); s.R.drones.Add(new Drone { a = 0, cd = 10, x = SweepSim.EX + mid, y = SweepSim.EY }); var d = Add(SweepSim.Chip, 1, SweepSim.EX + mid, SweepSim.EY); s.Tick(.05, 480, 300, false, false); return d.x == s.R.ax && d.y == s.R.ay && s.Events.Any(e => e.kind == SwEv.Beam); }
            case "z2_patrol": { s.R.drones.Clear(); s.R.drones.Add(new Drone { a = 0, cd = 10, x = SweepSim.EX + 120, y = SweepSim.EY }); var d = Add(SweepSim.Sat, 100, 540, 300); s.R.ax = 480; s.R.ay = 300; s.R.t = 3.99; s.Tick(.05, 480, 300, false, false); return d.hp < 100; }
            case "z2_scout": { s.R.drones.Clear(); s.R.drones.Add(new Drone { a = 0, cd = 0, x = SweepSim.EX + 120, y = SweepSim.EY }); var d = Add(SweepSim.Vault, 1, SweepSim.EX + 122, SweepSim.EY); s.Tick(.05, 480, 300, false, false); return d.dead; }
            case "z2_cash": return P5Value(s, Add, SweepSim.Sat, Att.Pouch, id);
            case "z2_storm": { s.S.lv[Ix("c_rad")] = 1; double before = s.ClawR; s.R.stormLeft = 1; return s.ClawR > before; }
            case "z3_split": { var d = Add(SweepSim.Big, 1); s.DebugKill(d); return s.R.junk.Count(q => !q.dead && q.k == SweepSim.Chip && q.sp == -2) == 3; }
            case "z3_aim": { s.DebugOpenHole(480, 300); s.Tick(.05, 580, 300, true, false); return s.R.holding && s.R.hx > 480 && s.R.hx < 580 && s.R.hy == 300; }
            case "z3_fan": { s.S.lv[Ix("z3_aim")] = 1; var d = Add(SweepSim.Sat, 100, 530, 300); s.R.aimDirX = 1; s.R.aimDirY = 0; s.DebugOpenHole(480, 300); return d.vx < 0 && s.Events.Any(e => e.kind == SwEv.Beam); }
            case "z3_shell": { var g = s.GateJunk; if (g == null) return false; for (int n = 0; n < 20; n++) s.R.packed.Add(new Junk { k = SweepSim.Chip, hp = 1, max = 1, dead = true }); s.R.holding = true; s.R.shots = 1; int hp = g.hp; s.DebugRelease(); return g.hp < hp && s.Events.Any(e => e.kind == SwEv.HoleCore); }
            case "z3_ore": return P5Value(s, Add, SweepSim.Sat, Att.Rock, id);
            case "z3_crack": { var a = Add(SweepSim.Sat, 1, 480, 300, Att.Rock); var b = Add(SweepSim.Sat, 100, 490, 300, Att.Rock); s.DebugKill(a); return b.hp == 1; }
        }
        return false;
    }
    static void P5Regression()
    {
        SweepSim Fresh(int ship = 0, string id = null)
        {
            var s = new SweepSim(null, null, 7123); s.M.bestZone = 10; if (!s.PickMain(ship)) Fail("P5 배 선택 " + ship); s.S.gateWait = 0;
            s.S.cash = 1e20; s.S.planets = 4095; if (id != null) Buy(s, id); s.StartRun(); s.R.junk.Clear(); s.R.drones.Clear();
            s.ManualFire = true; s.FireHeld = false; s.R.fuel = s.R.max = 999; s.R.consDmg = 9900; s.R.ax = 480; s.R.ay = 300; return s;   // 임시값
        }
        Junk Add(SweepSim s, double x = 480, double y = 300, int hp = 10000, int kind = SweepSim.Sat)
        {
            var d = new Junk { id = 9000 + s.R.junk.Count, k = kind, hp = hp, max = hp, x = x, y = y, free = true, fade = 1 }; s.R.junk.Add(d); return d;   // 임시값
        }
        void Buy(SweepSim s, string id)
        {
            ReadyParents(s, id);
            if (!s.Buy(Ix(id))) Fail("P5 회귀 구매 " + id + "/" + s.S.main);
        }
        void Fly(SweepSim s) { for (int i = 0; i < 180 && s.R.missiles.Count > 0; i++) s.Tick(1.0 / 60, 480, 300, false, false); }   // 임시값
        {
            var s = Fresh(0, "z0_end"); var d = Add(s, hp: 1); var near = Add(s, 500);
            double power = s.Pow; s.DebugStrike(480, 300); int hp = near.hp; s.Tick(.06, 480, 300, false, false);
            if (Math.Abs(hp - near.hp - power * .2) > 1) Fail("끝점 폭발 실제 주포 피해 20%: " + (hp - near.hp) + "/" + power);   // 임시값
        }
        {
            var s = Fresh(0, "z1_ruler"); Add(s); Add(s, 482); var a = Add(s, 480, 250); var b = Add(s, 481, 252); var wrong = Add(s, 480, 350); var beyond = Add(s, 480, 235);
            long hits = SweepSim.DbgHits; s.DebugFireW(1, 480, 300);
            if (SweepSim.DbgHits - hits != 4 || a.hp == a.max || b.hp == b.max || a.max - a.hp > s.Pow * .36 * .5 + 1 || b.max - b.hp > s.Pow * .36 * .5 + 1 || wrong.hp != wrong.max || beyond.hp != beyond.max) Fail("레이저 자 대상별 1회 · 선분 방향과 끝점");   // 임시값
            if (s.Events.Count(e => e.kind == SwEv.Beam && e.x == 480 && e.y == 300 && e.y2 == 245) != 1) Fail("레이저 자 한 발 보조선 1개");   // 임시값
        }
        for (int ship = 0; ship < 3; ship++)
        {
            var plain = Fresh(ship); ReadyParents(plain, "z1_lock"); var enhanced = Fresh(ship, "z1_lock");
            var a = Add(plain); var b = Add(enhanced); plain.R.aimStill = enhanced.R.aimStill = 1;
            plain.DebugStrike(480, 300); enhanced.DebugStrike(480, 300); Fly(plain); Fly(enhanced);
            int normal = a.max - a.hp, locked = b.max - b.hp;
            if (normal <= 0 || Math.Abs(locked - normal * 3) > 3) Fail("정조준 배 " + ship + ": " + locked + "/" + normal);   // 임시값
            var cross = Fresh(ship, "z1_cross"); var target = Add(cross, 540); cross.R.aimStill = 1; cross.DebugStrike(480, 300);
            if (target.hp == target.max || cross.Events.Count(e => e.kind == SwEv.Beam) < 2) Fail("십자 조준 배 " + ship);
        }
        {
            var s = Fresh(0, "z1_slow"); s.R.aimStill = 1; var inside = Add(s); var outside = Add(s, 480 + s.AimRadius + 1);
            s.DebugHit(inside, 100); s.DebugHit(outside, 100);
            if (inside.max - inside.hp != 150 || outside.max - outside.hp != 100) Fail("느린 궤도 조준 원 안 +50% · 원 밖 미적용");   // 임시값
        }
        {
            var s = Fresh(); s.S.lv[Ix("b_n")] = 1; s.DebugOpenHole(410, 270);
            if (!s.R.holding || s.R.hx != 410 || s.R.hy != 270) Fail("블랙홀 기본 위치 조준점");   // 임시값
            s.Tick(.1, 610, 370, true, false);
            if (s.R.hx != 410 || s.R.hy != 270) Fail("기본 블랙홀 위치 유지");   // 임시값
            s = Fresh(0, "z3_aim"); s.DebugOpenHole(410, 270); s.Tick(.1, 610, 370, true, false);
            if (s.R.hx <= 410 || s.R.hx >= 610 || s.R.hy <= 270 || s.R.hy >= 370) Fail("블랙홀 조준점으로 천천히 이동");   // 임시값
        }
        {
            var s = Fresh(0, "z2_patrol"); s.R.drones.Add(new Drone { cd = 100 }); s.R.drones.Add(new Drone { cd = 100 }); s.R.t = 3.99; s.R.ax = 210; s.R.ay = 170;
            var center = Add(s, 210, 170); var remote = Add(s, 800, 500); var targets = new List<Junk>();
            for (int i = 0; i < 12; i++) { double angle = i * Math.PI / 6; targets.Add(Add(s, 210 + 60 * Math.Cos(angle), 170 + 60 * Math.Sin(angle))); }   // 임시값
            for (int i = 0; i < 21; i++) s.Tick(.05, 210, 170, false, false);   // 임시값
            if (center.hp != center.max || remote.hp != remote.max || targets.Count(d => d.hp < d.max) != 8 || targets.Any(d => d.max - d.hp > s.DroneDmg)) Fail("원형 순찰 조준점 둘레 · 대상 상한 8 · 대상별 드론 1회 피해");   // 임시값
        }
        {
            var s = Fresh(0, "z0_trail"); var d = Add(s); s.R.ax = 475;
            for (int i = 0; i < 5; i++) s.Tick(.02, i % 2 == 0 ? 485 : 475, 300, true, false);   // 임시값
            if (d.max - d.hp != 1) Fail("조준 잔광 대상별 0.3초 간격");   // 임시값
            for (int i = 0; i < 15; i++) s.Tick(.02, i % 2 == 0 ? 485 : 475, 300, true, false);   // 임시값
            if (d.max - d.hp != 2) Fail("조준 잔광 간격 후 재명중: " + (d.max - d.hp) + " time=" + s.R.t + " pos=" + d.x + "," + d.y + " next=" + d.trailNext);   // 임시값
        }
        {
            var s = Fresh(0, "z2_net"); double mid = (SweepSim.Orbits[s.S.orbit].bi + s.Bo) / 2; s.R.ax = SweepSim.EX + mid; s.R.ay = SweepSim.EY;
            s.R.drones.Add(new Drone { a = 0, cd = 100, x = s.R.ax, y = s.R.ay }); var d = Add(s, s.R.ax, s.R.ay, kind: SweepSim.Chip);
            for (int i = 0; i < 5; i++) s.Tick(.02, s.R.ax, s.R.ay, false, false);   // 임시값
            if (s.Events.Count(e => e.kind == SwEv.Beam) != 1 || d.netNext <= s.R.t) Fail("드론 수거망 대상별 0.5초 사건 간격");   // 임시값
        }
    }
    static bool P5Value(SweepSim s, Func<int, int, double, double, Att, Junk> add, int kind, Att att, string id)
    {
        var d = add(kind, 1, 480, 300, att); s.DebugKill(d); double improved = s.R.Earned;
        s.R.earnClaw = s.R.earnDrone = s.R.earnBlast = 0; s.S.lv[Ix(id)] = 0;
        d = add(kind, 1, 480, 300, att); s.DebugKill(d); return improved > s.R.Earned;
    }
    static void ReadyParents(SweepSim sim, string id)
    {
        var seen = new HashSet<int>();
        void Own(int i)
        {
            if (i < 0 || !seen.Add(i)) return;
            Parents(i); sim.S.lv[i] = Math.Max(1, sim.S.lv[i]);
        }
        void Parents(int i)
        {
            if (sim.HasChain(i)) { Own(sim.ChainParentIndex(i)); foreach (string p in sim.ChainExternal(i)) Own(Ix(p)); }
            else foreach (string p in SweepSim.Nodes[i].par) Own(Ix(p));
        }
        Parents(Ix(id));
        int target = Ix(id), z = SweepSim.Zone[target];
        if (z < 0 || z >= 12 || SweepSim.Nodes[target].id.StartsWith("p_")) return;
        int big = Ix(SweepSim.PlanetBigOneId(z));
        if (sim.S.lv[big] == 0)
        {
            int needed = z == 0 ? 1 : 2;
            for (int j = 0; j < SweepSim.NodeCount && needed > 0; j++)
                if (j != big && j != target && SweepSim.Zone[j] == z && !SweepSim.Retired(j) && !SweepSim.BigNodes.Contains(SweepSim.Nodes[j].id) && sim.ForkOf(j) < 0 && !SweepSim.Nodes[j].id.StartsWith("p_")) { sim.S.lv[j] = Math.Max(1, sim.S.lv[j]); needed--; }
            if (target != big) sim.S.lv[big] = 1;
        }
        if (SweepSim.PlanetBigTwoId(z) == id)
        {
            int fork = SweepSim.PlanetMajorForkId(z);
            if (fork >= 0 && sim.ForkChosen(fork) < 0)
                for (int j = 0; j < SweepSim.NodeCount; j++) if (sim.ForkOf(j) == fork && sim.SideOf(j) == 0 && SweepSim.Zone[j] == z) { sim.S.lv[j] = 1; break; }
        }
    }

    static void PlanetStair()
    {
        for (int z = 0; z < 12; z++)
        {
            var sim = new SweepSim(null, null, 9600 + z); sim.M.bestZone = 99; sim.PickMain(0); sim.S.planets = 4095; sim.S.cash = 1e30;
            int one = Ix(SweepSim.PlanetBigOneId(z)), two = Ix(SweepSim.PlanetBigTwoId(z));
            if (!SweepSim.BigNodes.Contains(SweepSim.Nodes[one].id) || !SweepSim.BigNodes.Contains(SweepSim.Nodes[two].id)) Fail("큰 칸 등록 " + z);
            if (sim.PlanetStepNeed(one) == "") Fail("큰 칸 1 조기 해금 " + z);
            if (sim.PlanetStepNeed(two) == "") Fail("큰 칸 2 조기 해금 " + z);
            ReadyParents(sim, SweepSim.Nodes[one].id);
            if (sim.PlanetStepNeed(one) != "" || !sim.Buy(one)) Fail("작은 칸 뒤 큰 칸 1 구매 " + z);
            int fork = SweepSim.PlanetMajorForkId(z);
            if (fork >= 0 && sim.PlanetStepNeed(two) == "") Fail("큰 갈림 전 큰 칸 2 잠금 " + z);
            if (fork >= 0)
            {
                int pick = Enumerable.Range(0, SweepSim.NodeCount).First(i => sim.ForkOf(i) == fork && sim.SideOf(i) == 0 && SweepSim.Zone[i] == z);
                ReadyParents(sim, SweepSim.Nodes[pick].id);
                if (!sim.Buy(pick)) Fail("큰 갈림 구매 " + z);
            }
            if (sim.PlanetStepNeed(two) != "") Fail("큰 칸 2 해금 " + z);
        }
        for (int f = 5; f < 13; f++)
        {
            var s = new SweepSim(null, null, 9700 + f); s.M.bestZone = 99; s.PickMain(0); s.S.planets = 4095; s.S.cash = 1e30;
            int z = s.ForkFirstZone(f);
            int a = Enumerable.Range(0, SweepSim.NodeCount).First(i => s.ForkOf(i) == f && s.SideOf(i) == 0);
            int b = Enumerable.Range(0, SweepSim.NodeCount).First(i => s.ForkOf(i) == f && s.SideOf(i) == 1);
            if (s.PlanetStepNeed(a) == "" || s.PlanetStepNeed(b) == "") Fail("무기 갈림 새 장난감 잠금 " + f);
            ReadyParents(s, SweepSim.Nodes[a].id);
            if (!s.Buy(a) || s.Buy(b) || s.ForkChosen(f) != 0) Fail("무기 갈림 배타 " + f);
            if (SweepSim.Zone[a] != z || SweepSim.Zone[b] != z) Fail("무기 갈림 행성 " + f);
        }
        var old = new SweepState { version = 43, lv = new int[272] }; old.lv[Ix("w_chain_a")] = old.lv[Ix("w_chain_b")] = 1;
        SweepSaveValidation.Validate(old, new SweepMeta()); var moved = new SweepSim(old, new SweepMeta(), 9800);
        if (moved.S.version != 45 || moved.S.lv.Length != SweepSim.NodeCount || moved.Lv("w_chain_a") != 1 || moved.Lv("w_chain_b") != 1 || moved.Lv("z11_weak") != 0) Fail("43 저장 양쪽 구매 보존 및 새 칸 0");
        var weak = new SweepSim(null, null, 9801); weak.M.bestZone = 99; weak.PickMain(0); weak.S.planets = 4095; weak.S.gateWait = 0; weak.S.lv[Ix("z11_weak")] = 1; weak.SetOrbit(weak.MaxOrbit); weak.StartRun(); weak.ManualFire = true; weak.FireHeld = false; weak.R.consDmg = 9900;
        var gate = weak.GateJunk;
        if (gate == null || !weak.WeakVisible) { Fail("성간 관문 약점 출현"); return; }
        weak.R.t = 0; weak.WeakPoint(out double x, out double y); int hp = gate.hp; weak.DebugStrike(x, y); int open = hp - gate.hp;
        gate.hp = hp; weak.R.t = 2; weak.DebugStrike(x, y); int closed = hp - gate.hp;
        if (open < 2 * closed - 2 || weak.WeakOpen || closed <= 0) Fail("성간 관문 약점 열림 피해");
    }

    static void P5Third()
    {
        void Call(SweepSim s, string name, params object[] args) => typeof(SweepSim).GetMethod(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(s, args);
        SweepSim Setup(string id = null, int zone = 10, int ship = 0, double budget = 0)
        {
            var s = new SweepSim(null, null, 9400); s.M.bestZone = 99; s.PickMain(ship);
            for (int z = 1; z <= zone; z++) s.S.planets |= 1 << SweepSim.OrbitOrder[z];
            s.SetOrbit(s.MaxOrbit); s.S.gateWait = 0; s.S.savedShellBudget = budget;
            if (id != null) s.S.lv[Ix(id)] = 1;
            s.StartRun(); s.R.junk.Clear(); s.R.drones.Clear(); s.R.pend.Clear(); s.Events.Clear(); s.R.fuel = s.R.max = 999;
            s.ManualFire = true; s.FireHeld = false; s.VolleyManual = true; s.R.consDmg = 9900; s.R.novaCd = s.R.sigT = 999; s.R.refill = -10000; s.R.ev1T = s.R.ev2T = -1; return s;
        }
        Junk Add(SweepSim s, double x = 650, double y = 300, int hp = 10000, int kind = SweepSim.Sat, Att att = Att.None, bool gate = false)
        {
            var d = new Junk { id = 9900 + s.R.junk.Count, x = x, y = y, hp = hp, max = hp, k = kind, att = att, free = true, fade = 1, sig = gate ? SweepSim.GateSig : 0 }; s.R.junk.Add(d); return d;
        }
        void Eq(double a, double b, string message) { if (Math.Abs(a - b) > 0.001) Fail(message + " actual=" + a + " expected=" + b); }
        foreach (string effect in new[] { "z11_shower", "z11_fan", "z11_sector" })
        {
            double Reward(bool on, out int captured)
            {
                var sim = Setup(on ? effect : null, 11); sim.S.lv[Ix("n_seed")] = 1; sim.R.ax = 650; sim.R.ay = 300; var target = Add(sim, x: 730, hp: 1); sim.DebugHole(650, 300);
                if (effect == "z11_shower") { sim.R.novas.Add(new NovaStar { x = 590, y = 300, t = .01 }); Call(sim, "NovaTick", .02); }
                else if (effect == "z11_fan") { Add(sim, kind: SweepSim.Big); typeof(SweepSim).GetField("dmgCat", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(sim, 6); Call(sim, "ShellBurst", 650.0, 300.0, 10.0, .8, 0); }
                else { for (int n = 0; n < 3; n++) sim.DebugFireW(8, 750, 320); sim.R.t = .61; Call(sim, "P53Tick"); }
                if (target.dead || target.hp != 1) Fail(effect + " 흡입 중 추가 타격 보호");
                sim.R.pend.Clear(); target.x = 660; Call(sim, "Pull", .01); captured = sim.R.pullCaptured; sim.DebugRelease(); return sim.R.Earned;
            }
            double off = Reward(false, out int a), on = Reward(true, out int b); Eq(on, off, effect + " 실제 포획 압축 보상 보존"); if (a < 1 || a != b) Fail(effect + " 포획 수 보존");
        }
        var ids = SweepSim.Nodes.Skip(247).Take(25).Select(n => n.id).ToArray();
        if (ids.Length != 25 || ids.Any(id => !SweepSim.IconAlias.ContainsKey(id) || !SweepSim.IconOrder.Contains(id))) Fail("P5-3 25칸 등록");
        var old = new SweepState { version = 42, lv = new int[247] }; old.lv[Ix("z7_weak")] = 1;
        SweepSaveValidation.Validate(old, new SweepMeta());
        var migrated = new SweepSim(old, new SweepMeta(), 9401);
        if (migrated.S.version != 45 || migrated.S.lv.Length != SweepSim.NodeCount || migrated.Lv("z7_weak") != 1 || ids.Any(id => migrated.Lv(id) != 0)) Fail("42→43 저장 확장");
        foreach (int ship in new[] { 0, 1, 2 })
        {
            double Damage(bool on) { var s = Setup(on ? "z8_range" : null, 8, ship); var d = Add(s, SweepSim.EX + s.Bo, SweepSim.EY); s.DebugStrike(d.x, d.y); for (int tick = 0; tick < 200; tick++) Call(s, "MissileTick", .01); return d.max - d.hp; }
            if (Damage(true) <= Damage(false)) Fail("원거리 조준 배 " + ship);
        }
        {
            double Reward(bool on) { var s = Setup(on ? "z8_box" : null); var d = Add(s, hp: 1, att: Att.BBox); s.DebugStrike(d.x, d.y); if (s.M.scoops != 1 || s.M.news.Count(n => n.id == "s1") != 1) Fail("블랙박스 특종 1회"); return s.R.Earned; }
            Eq(Reward(true), Reward(false) * 3, "블랙박스 값 3배");
        }
        {
            var s = Setup("z8_donate"); s.R.earnClaw = 1000; double rate = s.DonationRate, cash = s.S.cash; Call(s, "EndRun"); Eq(s.S.cash - cash, Math.Floor(1000 * rate), "후원 실제 정산");
            var more = Setup("z8_donate"); more.R.broke = 1000; if (more.DonationRate < rate || more.DonationRate > .15) Fail("시청자 후원 상한");
        }
        {
            var s = Setup("z8_merge"); s.S.lv[Ix("d_king")] = s.S.lv[Ix("f_spot")] = 1; var g = Add(s, gate: true); s.DebugDrones(3); foreach (var dr in s.R.drones) dr.cd = 0;
            Call(s, "Drones", .01); if (s.R.drones.Count != 1 || !s.R.drones[0].merged || g.hp == g.max) Fail("드론 합체 실제 공격");
            Eq(g.max - g.hp, s.GateDamage(g, s.DroneDmg * 4), "합체 피해 4배"); g.dead = true; Call(s, "Drones", .01); if (s.R.drones.Count != 3 || s.DroneMerged) Fail("드론 합체 복원");
        }
        {
            var s = Setup("z8_pincer"); s.S.lv[Ix("z8_merge")] = s.S.lv[Ix("d_king")] = s.S.lv[Ix("f_spot")] = 1; var g = Add(s, gate: true);
            s.R.drones.Add(new Drone { x = g.x - 10, y = g.y, cd = 999 }); s.R.drones.Add(new Drone { x = g.x + 10, y = g.y, cd = 999 }); Call(s, "Drones", .01);
            Eq(g.max - g.hp, s.GateDamage(g, Math.Max(1, (int)Math.Round(s.DroneDmg * .5))), "양편 협공 피해"); int hp = g.hp; Call(s, "Drones", .01); Eq(g.hp, hp, "협공 초당 간격");
            s.R.drones.Add(new Drone { cd = 999 }); Call(s, "Drones", .01); if (s.DroneMerged || s.R.drones.Count != 3) Fail("합체 선행 구매 후 협공 모드");
        }
        {
            int Gap(bool on) { var s = Setup(on ? "z8_gap" : null, 8); double ax = SweepSim.EX, ay = SweepSim.EY - s.Bo * SweepSim.Tilt, dx = ax - s.ShipX, dy = ay - s.ShipY, len = Math.Sqrt(dx * dx + dy * dy); var d = Add(s, ax + dx / len * 80, ay + dy / len * 80); s.DebugStrike(ax, ay); return d.max - d.hp; }
            if (Gap(true) <= Gap(false)) Fail("고리 틈 실제 추가 대상");
            var rail = Setup("z8_gap", 8); var first = Add(rail, SweepSim.EX + rail.Bo + 20, SweepSim.EY); var second = Add(rail, SweepSim.EX + rail.Bo + 40, SweepSim.EY);
            Call(rail, "RailLine", SweepSim.EX, SweepSim.EY, 1.0, 0.0, rail.Bo, false, 1.0);
            if (first.hp == first.max || second.hp != second.max) Fail("고리 틈 레일 추가 대상 정확히 1개");
        }
        {
            int Nova(bool on, bool hyper, double distance) { var s = Setup(on ? "z9_sun" : null, 9); s.S.lv[Ix("n_seed")] = 1; s.S.lv[Ix("x_hyper")] = hyper ? 1 : 0; var g = Add(s, gate: true); s.R.novas.Add(new NovaStar { x = g.x - distance, y = g.y, t = .01 }); Call(s, "NovaTick", .02); return g.max - g.hp; }
            Eq(Nova(true, false, 20), 400, "태양 폭발 3배"); Eq(Nova(true, true, 20), 800, "거성 중복 없이 조건 3배"); Eq(Nova(true, false, 90), Nova(false, false, 90), "태양 폭발 거리 밖");
        }
        {
            double Jackpot(int n) { var s = Setup("z9_jackpot"); for (int k = 0; k < n; k++) { var d = Add(s, hp: 1, kind: SweepSim.Vault); s.DebugStrike(d.x, d.y); } double income = s.R.Earned, cash = s.S.cash; Call(s, "EndRun"); return s.S.cash - cash - Math.Floor(income * (n / 10 * .2)); }
            Eq(Jackpot(9), 0, "금고 9개 무보너스"); Eq(Jackpot(10), 0, "금고 10개 20% 정산");
        }
        {
            var s = Setup("z9_shell", 9, budget: 1000); var g = Add(s, gate: true); for (int n = 0; n < 11; n++) s.DebugStrike(g.x, g.y);
            Eq(g.max - g.hp, 2100, "적립 포탄 실제 주포 10발 추가100"); Eq(s.SavedShells, 0, "포탄 소모 10회");
        }
        {
            foreach (double speed in new[] { 0.0, 30.0 }) { var s = Setup("z9_slow"); var d = Add(s); d.vx = speed; Call(s, "Motion", .01); s.DebugStrike(d.x, d.y); Eq(d.max - d.hp, speed == 0 ? 140 : 100, "느린 실제 이동 피해"); }
            var melt = Setup("z9_melt"); var a = Add(melt, att: Att.Ice); var b = Add(melt, x: 750, att: Att.Ice); Call(melt, "ShellBurst", 650.0, 300.0, 160.0, 1.0, 0); Eq(b.hp - a.hp, 2, "폭발 중심 얼음 추가체력만 제거"); if (a.att != Att.None) Fail("얼음 녹이기 제거");
        }
        foreach (int zone in new[] { 9, 10 })
        {
            var s = Setup(zone == 9 ? "z9_weak" : "z10_weak", zone); var g = Add(s, gate: true); s.R.t = 0; s.WeakPoint(out double x, out double y); s.DebugStrike(x, y);
            Eq(g.max - g.hp, zone == 9 ? 200 : 150, "새 약점 실제 피해 " + zone); g.hp = g.max; s.R.t = 3; s.WeakPoint(out x, out y); s.DebugStrike(x, y); Eq(g.max - g.hp, 100, "새 약점 닫힘 " + zone);
            if (zone == 10)
            {
                s.R.t = 0; g.hp = g.max; s.WeakPoint(out x, out y); double dx = x - s.ShipX, dy = y - s.ShipY, len = Math.Sqrt(dx * dx + dy * dy), extra = s.WeakMarkRadius / .35 * .5;   // 임시값
                s.DebugStrike(x + dx / len * extra, y + dy / len * extra); Eq(g.max - g.hp, 150, "금판 조준 끝점 밖 실제 선분 반사");
                foreach (int ship in new[] { 1, 2 }) { var other = Setup("z10_weak", 10, ship); var q = Add(other, gate: true); other.WeakPoint(out x, out y); other.DebugStrike(x, y); for (int tick = 0; tick < 200; tick++) Call(other, "MissileTick", .01); if (other.Events.Any(e => e.kind == SwEv.P5Edge)) Fail("금판 비빔 반사 없음"); }
            }
        }
        {
            var probe = Setup("z10_nail"); var pg = Add(probe, hp: 100, gate: true); probe.DebugGateProbe = true; probe.DebugStrike(pg.x, pg.y); if (pg.dead || pg.hp != pg.max || probe.S.gateNext != 0 || probe.R.gateDmgDone != 100) Fail("실제 관문 최대체력 측정 복구");
            var s = Setup("z10_nail"); var g = Add(s, hp: 1000000, gate: true); for (int n = 0; n < 12; n++) s.DebugStrike(g.x, g.y); Eq(g.max - g.hp, 91200, "관문 못 3회 상한 실제 주포");
            if (s.S.gateNailUses != 3) Fail("관문 못 저장 상한");
            s.R.fuel = 0; Call(s, "EndRun"); s.StartRun(); s.R.junk.Clear(); s.R.consDmg = 9900; var nextGate = Add(s, hp: 1000000, gate: true);
            for (int n = 0; n < 3; n++) s.DebugStrike(nextGate.x, nextGate.y);
            Eq(nextGate.max - nextGate.hp, 300, "관문 못 두 판 합계 3회 상한");
            var capped = Setup("z9_shell", 9, budget: 1e20); var capGate = Add(capped, hp: 1000000, gate: true); for (int n = 0; n < 10; n++) capped.DebugStrike(capGate.x, capGate.y); Eq(capGate.max - capGate.hp, 151000, "적립 포탄 보스당15% 상한");
            capped.R.fuel = 0; Call(capped, "EndRun"); capped.S.savedShellBudget = 1e20; capped.StartRun(); capped.R.junk.Clear(); capped.R.consDmg = 9900; capGate = Add(capped, hp: 1000000, gate: true); for (int n = 0; n < 10; n++) capped.DebugStrike(capGate.x, capGate.y); Eq(capGate.max - capGate.hp, 1000, "적립 포탄 두 번째 판 예산 상한");
            var cut = Setup("z10_cut"); var cg = Add(cut, hp: 1000000, gate: true); cut.DebugHole(cg.x, cg.y); cut.DebugRelease(); if (cg.max - cg.hp < 20000 || cg.max - cg.hp > 20100) Fail("빈 블랙홀 절개 2% 실제 종료");
            cut.S.lv[Ix("x_collapse")] = 1; for (int n = 0; n < 12; n++) { cut.R.collapseRepeat = n % 2 == 0; cut.DebugHole(cg.x, cg.y); cut.DebugRelease(); } Eq(cut.S.gateCutUsed, 100000, "재종료 포함 핵심 절개10% 상한");
            cut.R.holding = false; cut.R.fuel = 0; Call(cut, "EndRun"); cut.StartRun(); cut.R.junk.Clear(); cg = Add(cut, hp: 1000000, gate: true); cut.DebugHole(cg.x, cg.y); cut.DebugRelease(); Eq(cut.S.gateCutUsed, 100000, "두 번째 판 절개 상한");
        }
        {
            foreach (int runs in new[] { SweepSim.GateRunsN, SweepSim.GateRunsN - 1 }) { var s = Setup("z10_bounty"); s.S.gateRuns = runs; var g = Add(s, hp: 1, gate: true); s.DebugStrike(g.x, g.y); s.R.earnClaw = 1000; double cash = s.S.cash; Call(s, "EndRun"); Eq(s.S.cash - cash, runs == SweepSim.GateRunsN ? 500 : 0, "첫 보스 판 보너스"); }
            var choir = Setup("z10_choir"); choir.S.lv[Ix("w_frz")] = choir.S.lv[Ix("w_laser")] = choir.S.lv[Ix("v_volley")] = choir.S.lv[Ix("d_king")] = choir.S.lv[Ix("f_spot")] = 1; var cg = Add(choir, gate: true); choir.R.drones.Add(new Drone { x = cg.x, y = cg.y }); Call(choir, "Drones", .01); int hp = cg.hp; choir.R.volley = 1; if (!choir.FireVolley() || cg.hp >= hp) Fail("전탄 관문 합창 실제 피해");
        }
        {
            double Reward(string id, bool storm, bool sparse) { var s = Setup(id, id == "z10_sail" ? 10 : 11); s.R.t = storm ? 11 : 0; s.R.stormLeft = storm ? 2 : 0; if (!sparse) for (int n = 0; n < 500; n++) Add(s, x: 800); var d = Add(s, hp: 1); s.DebugStrike(d.x, d.y); return s.R.Earned; }
            if (Reward("z11_sparse", false, true) <= Reward(null, false, true)) Fail("드문드문 실제 값");
            var s = Setup("z10_sail"); double on = 0, off = 0; for (int t = 0; t < 30; t++) { s.R.t = t; if (s.GustOn) on = t; else off = t; } s.R.t = on; s.R.gustLeft = 2; var d = Add(s, hp: 1); s.DebugStrike(d.x, d.y); double earned = s.R.Earned; var b = Setup(); b.R.t = on; b.R.gustLeft = 2; var q = Add(b, hp: 1); b.DebugStrike(q.x, q.y); Eq(earned, b.R.Earned * 1.5, "태양풍 돛 실제 값");
        }
        {
            var s = Setup("z11_clean", 11); var d = Add(s, hp: 1); s.DebugStrike(d.x, d.y); double fuel = s.R.fuel; s.Tick(.01, 650, 300, false, false); if (!s.BonusOrbit || s.R.fuel < fuel + 9) Fail("청소 완료 10초 실제 구간");
            var q = Add(s, hp: 1); double before = s.R.Earned; s.R.chain = 0; s.DebugStrike(q.x, q.y); var b = Setup(null, 11); var baseJunk = Add(b, hp: 1); b.DebugStrike(baseJunk.x, baseJunk.y); Eq(s.R.Earned - before, b.R.Earned * 2, "보너스 구간 값 2배");
        }
        {
            var s = Setup("z11_shower", 11); s.S.lv[Ix("n_seed")] = 1; var d = Add(s, x: 790); s.R.novas.Add(new NovaStar { x = 650, y = 300, t = .01 }); Call(s, "NovaTick", .02); Eq(d.max - d.hp, 80, "유성우 실제 선분 피해20%");
            var comb = Setup("z11_comb", 11); comb.S.lv[Ix("n_seed")] = 1; comb.R.ax = 800; comb.R.ay = 300; var q = Add(comb, x: 695); comb.R.novas.Add(new NovaStar { x = 650, y = 300, t = 10, combTime = 5.99, lane = 0 }); Call(comb, "NovaTick", .02); Eq(q.max - q.hp, 120, "성단 조준방향 띠30%");
            var fan = Setup("z11_fan", 11); Add(fan, kind: SweepSim.Big); var f = Add(fan, x: 730); fan.R.ax = 650; fan.R.ay = SweepSim.EY; typeof(SweepSim).GetField("dmgCat", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(fan, 6); Call(fan, "ShellBurst", 650.0, 300.0, 10.0, .8, 0); Eq(f.max - f.hp, SweepSim.SideDamage(24, 6), "분열 부채 대상별 1회30%");
            double Sector(bool on, bool pull, out double tally) { var sector = Setup(on ? "z11_sector" : null, 11); var target = Add(sector, x: 630, y: 280); if (pull) sector.DebugHole(630, 280); for (int n = 0; n < 3; n++) sector.DebugFireW(8, 650, 300); for (int n = 0; n < 13; n++) sector.Tick(.05, 650, 300, false, false); tally = sector.R.dmgBy[SweepSim.OrbCat]; return target.max - target.hp; }
            double off = Sector(false, false, out double offTally), on = Sector(true, false, out double onTally);
            Eq(on - off, SweepSim.SideDamage(110, SweepSim.OrbCat), "실제 예약 포격 구획50% 보정1회"); Eq(onTally - offTally, on - off, "구획 포격 피해 분류");
            Eq(Sector(true, true, out _), Sector(false, true, out _), "포획 직전 구획 보호");
        }
        {
            var s = Setup("z11_last", 11); s.S.lv[Ix("w_frz")] = s.S.lv[Ix("w_laser")] = s.S.lv[Ix("v_volley")] = 1; s.R.ax = 650; s.R.ay = 300; s.R.fuel = 3; var near = Add(s); var far = Add(s, x: 850); Call(s, "EndRun"); if (s.R.over || s.R.fuel != 0) Fail("마지막 한 방 종료 지연과 연료");
            for (int n = 0; n < 300 && !s.R.over; n++) s.Tick(.05, 850, 300, false, false);
            if (near.hp == near.max || far.hp != far.max || s.Events.Count(e => e.kind == SwEv.Volley) != 1 || !s.R.over) Fail("마지막 조준점 전탄1회 실제 공격 종료");
            var natural = Setup("z11_last", 11); natural.S.lv[Ix("v_volley")] = natural.S.lv[Ix("w_laser")] = natural.S.lv[Ix("w_frz")] = 1; natural.R.fuel = 4; var naturalTarget = Add(natural); natural.Tick(.05, naturalTarget.x, naturalTarget.y, false, false); if (!natural.Events.Any(e => e.kind == SwEv.Volley)) Fail("자연 종료 마지막 전탄");
            var combined = Setup("z11_last", 11); combined.S.lv[Ix("z11_clean")] = combined.S.lv[Ix("v_volley")] = combined.S.lv[Ix("w_laser")] = combined.S.lv[Ix("w_frz")] = 1; combined.R.ax = 650; combined.R.ay = 300; combined.R.fuel = 3; Add(combined, hp: 1); Call(combined, "EndRun"); for (int n = 0; n < 40 && !combined.BonusOrbit; n++) combined.Tick(.05, 650, 300, false, false);
            if (!combined.BonusOrbit) Fail("마지막 전탄 중 청소 완료");
            for (int n = 0; n < 180; n++) combined.Tick(.05, 650, 300, false, false);
            if (combined.R.over || !combined.BonusOrbit) Fail("마지막 전탄 뒤 보너스 10초 보존");
            for (int n = 0; n < 100 && !combined.R.over; n++) combined.Tick(.05, 650, 300, false, false);
            if (!combined.R.over || combined.Events.Count(e => e.kind == SwEv.Volley) != 1) Fail("보너스 뒤 전탄 재발사 없이 종료");
            var ordinary = Setup(null, 5); ordinary.R.fuel = 0; ordinary.R.volleyT = 1;
            for (int n = 0; n < 60; n++) ordinary.Tick(.05, 650, 300, false, false);
            if (!ordinary.R.over) Fail("미구매 판 종료 전탄 잔여 시간 회귀");
            var empty = Setup("z11_last", 11); empty.S.lv[Ix("v_volley")] = 1; empty.R.fuel = 0; Call(empty, "EndRun"); if (empty.Events.Any(e => e.kind == SwEv.Volley)) Fail("연료0 마지막 전탄 없음");
        }
    }

    static void P5Review()
    {
        SweepSim Setup(int zone = 6, int ship = 0, string id = null, int level = 1, bool empty = true)
        {
            var s = new SweepSim(null, null, 8100); s.M.bestZone = 10; s.PickMain(ship);
            for (int z = 1; z <= zone; z++) s.S.planets |= 1 << SweepSim.OrbitOrder[z];
            s.SetOrbit(s.MaxOrbit); s.S.gateWait = 0; if (id != null) s.S.lv[Ix(id)] = level;
            s.StartRun(); s.ManualFire = true; s.FireHeld = false; s.R.fuel = s.R.max = 999; s.R.consDmg = 9900; s.R.refill = -10000; s.R.novaCd = s.R.sigT = 999; s.R.ev1T = s.R.ev2T = -1; s.R.drones.Clear();
            if (empty) s.R.junk.Clear(); s.R.ax = 480; s.R.ay = 300; return s;   // 임시값
        }
        Junk Add(SweepSim s, double x = 480, double y = 300, int hp = 10000, Att att = Att.None, int group = 0)
        {
            var d = new Junk { id = 9000 + s.R.junk.Count, k = SweepSim.Sat, x = x, y = y, hp = hp, max = hp, free = true, fade = 1, att = att, grp = group }; s.R.junk.Add(d); return d;   // 임시값
        }
        string Map(SweepSim s) => string.Join(";", s.R.junk.Select(d => $"{d.id}/{d.k}/{d.att}/{d.hp}/{d.x:R}/{d.y:R}/{d.grp}/{d.link1?.id}/{d.link2?.id}"));
        for (int i = 221; i < SweepSim.NodeCount; i++)
        {
            var off = Setup(SweepSim.Zone[i], empty: false); var on = Setup(SweepSim.Zone[i], id: SweepSim.Nodes[i].id, empty: false);
            if (Map(off) != Map(on)) Fail("구매 전후 동일 맵 " + SweepSim.Nodes[i].id);
        }
        var naturalCable = Setup(4, empty: false); var naturalIce = Setup(6, empty: false);
        if (naturalCable.R.junk.Count(d => d.att == Att.Cable && d.link1 != null) < 2 || naturalIce.R.junk.Count(d => d.att == Att.Ice && d.grp > 0) < 3) Fail("미구매 행성 기믹 생성");
        {
            int Transfer(bool on)
            {
                var s = Setup(4, id: on ? "z4_link" : null); var d = Add(s, att: Att.Cable); var linked = Add(s, 650); var other = Add(s, 700); d.link1 = d.link2 = linked;
                long hits = SweepSim.DbgHits; s.DebugStrike(d.x, d.y);
                if (SweepSim.DbgHits - hits != 2 || other.hp != other.max) Fail("케이블 한 발 대상별 1회 실제 주포");
                return linked.max - linked.hp;
            }
            if (Transfer(true) - Transfer(false) != 50) Fail("사슬 전달 동일 맵 추가 피해 50%");   // 임시값
        }
        {
            double PackedValue(bool on)
            {
                var s = Setup(id: on ? "z6_suckshot" : null); s.DebugHole(500, 300); var d = Add(s, 440, hp: 20);
                for (int n = 0; n < 100 && s.R.packed.Count == 0; n++) s.Tick(.01, 400, 300, true, false);
                if (!s.R.packed.Contains(d)) Fail("흡입 사격 처치의 포획 묶음 보존");
                s.DebugRelease(); return s.R.Earned;
            }
            double off = PackedValue(false), on = PackedValue(true); if (off <= 0 || on < off) Fail("흡입 사격 실제 압축 보상 보존");
        }
        {
            var s = Setup(4, id: "z4_lens"); double x = SweepSim.EX + SweepSim.Orbits[s.S.orbit].bi + 5;
            s.DebugHole(x, SweepSim.EY); int count = s.Cap + 1; for (int n = 0; n < count; n++) Add(s, x, SweepSim.EY);
            s.Tick(.01, x, SweepSim.EY, true, false);
            if (s.R.holding || s.R.packBest != count || s.R.pullOverflow != 1 || s.Events.Any(e => e.kind == SwEv.Collapse)) Fail("중력 렌즈 용량 초과 반값 손실 없음");
        }
        {
            var s = Setup(id: "z6_ice"); var d = Add(s, hp: 1000, att: Att.Ice, group: 3); var near = Add(s, 600, att: Att.Ice, group: 3); var other = Add(s, 700, att: Att.Ice, group: 4);
            s.DebugStrike(d.x, d.y);
            if (d.dead || d.att != Att.None || near.max - near.hp != Math.Round(s.Pow * .3) || other.hp != other.max) Fail("얼음 부착물 실제 주포 파괴 공명");
            int hp = near.hp; s.DebugStrike(d.x, d.y); if (near.hp != hp) Fail("얼음 부착물 중복 공명");
        }
        {
            var s = Setup(id: "z6_charge");
            for (int i = 0; i < 8; i++) { var d = Add(s, hp: 1); s.DebugStrike(d.x, d.y); }
            var victims = new List<Junk>(); for (int i = 0; i < 8; i++) victims.Add(Add(s, 500, hp: 50));
            s.Tick(.4, 480, 300, false, false);
            if (s.R.chargeKills != 8 || victims.Any(d => !d.dead) || s.R.pend.Any(p => p.p5Charge)) Fail("조준 폭뢰 실제 처치와 자기 충전 차단");
        }
        for (int level = 1; level <= 3; level++)
        {
            var off = Setup(7); var on = Setup(7, id: "z7_combo", level: level); double a = 0, b = 0;
            for (int i = 0; i < 12; i++)
            {
                double beforeA = off.R.Earned, beforeB = on.R.Earned;
                off.DebugStrike(Add(off, hp: 1).x, 300); on.DebugStrike(Add(on, hp: 1).x, 300);
                a = off.R.Earned - beforeA; b = on.R.Earned - beforeB; off.R.t += .1; on.R.t += .1;
                if (i == 0 && Math.Abs(a - b) > .001) Fail("콤보 첫 처치 보너스 없음");
            }
            if (Math.Abs(b / a - (1.2 + level * .1)) > .0001) Fail("콤보 실제 수입 최대치 " + level);
        }
        {
            double Gain(bool on)
            {
                var s = Setup(7, id: on ? "z7_live" : null); s.DebugFireW(4, 480, 300);
                for (int i = 0; i < 21; i++) Add(s, hp: 1);
                s.Tick(.5, 480, 300, false, false); s.Tick(.05, 480, 300, false, false); s.Tick(.05, 480, 300, false, false);
                if (s.AudienceMultiplier != (on ? 1.1 : 1)) Fail("하이라이트 실제 시청자 배율");
                double cash = s.S.cash; s.DebugStrike(Add(s, hp: 1).x, 300); return s.S.cash - cash;
            }
            double off = Gain(false), on = Gain(true); if (off <= 0 || Math.Abs(on / off - 1.1) > .0001) Fail("하이라이트 후 실제 잔해 보상 +10%");
        }
        {
            var s = Setup(4, id: "z4_heat", empty: false); var g = s.GateJunk; s.R.junk.RemoveAll(d => d != g); s.S.lv[Ix("n_seed")] = 1; s.S.lv[Ix("h_gate1")] = 3; s.S.lv[Ix("z5_prison")] = 1;
            if (g == null) Fail("복사열 시험 관문");
            else
            {
                g.hp = g.max = 1000000; g.frz = 100; s.R.prisonUntil = 100;
                s.R.novas.Add(new NovaStar { x = g.x, y = g.y, t = .01, eatR = 120 }); s.Tick(.05, g.x, g.y, false, false);
                int initial = g.max - g.hp, expected = (int)Math.Round(initial * .3);
                for (int n = 0; n < 3; n++) { int hp = g.hp; s.Tick(1, g.x, g.y, false, false); if (hp - g.hp != expected) Fail("복사열 관문 강화·빙결 최종 피해 30%"); }
                int end = g.hp; s.Tick(1, g.x, g.y, false, false); if (g.hp != end) Fail("복사열 3회 종료");
            }
        }
        {
            var s = Setup(5, id: "z5_cable"); var d = Add(s, hp: 1, att: Att.Cable, group: 3); var a = Add(s, 650, att: Att.Cable, group: 3); var b = Add(s, 700, att: Att.Cable, group: 3); var far = Add(s, 750, att: Att.Cable, group: 4); d.link1 = a; d.link2 = b;
            s.DebugHole(d.x, d.y); s.Tick(.01, d.x, d.y, false, false); s.DebugRelease();
            if (a.max - a.hp != Math.Round(s.Pow * .5) || b.max - b.hp != Math.Round(s.Pow * .5) || far.hp != far.max) Fail("케이블 직접 포획 파괴 이웃 포함 50%");
        }
        {
            int Damage(bool on, int shots)
            {
                var s = Setup(id: on ? "z6_grid" : null); var d = Add(s, 500, 300);
                for (int n = 0; n < shots; n++)
                {
                    s.DebugFireW(2, 500, 300);
                    for (int t = 0; t < 45; t++) s.Tick(.02, 500, 300, false, false);
                }
                if (shots == 1 && s.R.gridVisits.Values.Any(n => n > 1)) Fail("정지 구체 방전을 구역 통과로 집계");
                return d.max - d.hp;
            }
            if (Damage(true, 1) != Damage(false, 1)) Fail("전하 격자 첫 통과 추가 피해 없음");
            if (Damage(true, 3) <= Damage(false, 3)) Fail("전하 격자 실제 세 구체 통과 추가 피해");
        }
        for (int ship = 0; ship < 3; ship++) foreach (double dt in new[] { 1.0 / 30, 1.0 / 120 })
        {
            int Damage(bool on)
            {
                var s = Setup(ship: ship, id: on ? "z6_vertical" : null); s.R.ay = 290;
                for (int i = 1; i <= (int)Math.Round(.1 / dt); i++) s.Tick(dt, 480, 290 + 100 * dt * i, true, false);   // 임시값
                double radius = ship == 1 ? s.LockR : (ship == 2 ? s.HarpoonGrab : SweepSim.PickR) + SweepSim.Types[SweepSim.Sat].r * s.JunkK;
                var d = Add(s, 480, 300 + radius * 1.2); s.DebugStrike(480, 300);
                for (int i = 0; i < 180 && s.R.missiles.Count > 0; i++) s.Tick(1.0 / 60, 480, 300, false, false);
                return d.max - d.hp;
            }
            if (Damage(false) != 0 || Damage(true) <= 0) Fail("세로 쓸기 실제 배·프레임률 " + ship + "/" + dt);
        }
        {
            var s = Setup(4, id: "z4_split"); var d = Add(s, att: Att.Armor);
            for (int cycle = 0; cycle < 2; cycle++)
            {
                for (int n = 0; n < 3; n++) s.DebugStrike(d.x, d.y);
                int hp = d.hp; s.DebugStrike(d.x, d.y); if (hp - d.hp != 2 || d.armorHits != 0) Fail("장갑 벌림 반복 실제 주포 " + cycle);
                s.R.t += 2.1;
            }
        }
        {
            var s = Setup(5); s.S.gateLines = 999; s.S.gateLinesV = 3;
            if (s.GateLines < 1 || s.GateLines > 30 || s.S.gateLinesV != 4) Fail("관문 HP 최대 30줄과 옛 999줄 갱신");
        }
        if (SweepSim.PlanetChains.Any(c => c.zone >= 8 && !c.listed)) Fail("뒤 행성 기타 사슬 금지");
        var covered = new HashSet<string>();
        foreach (var chain in SweepSim.PlanetChains) foreach (string id in chain.ids) if (!covered.Add(id)) Fail("사슬 중복 " + id);
        for (int i = 0; i < SweepSim.NodeCount; i++) if (!SweepSim.Retired(i) && !SweepSim.Nodes[i].id.StartsWith("p_") && !covered.Contains(SweepSim.Nodes[i].id)) Fail("사슬 누락 " + SweepSim.Nodes[i].id);
        for (int ship = 0; ship < 3; ship++) foreach (var chain in SweepSim.PlanetChains.Where(c => c.listed)) foreach (string id in chain.ids)
        {
            var s = new SweepSim(null, null, 8200); s.M.bestZone = 10; s.PickMain(ship); s.S.planets = 4095; s.S.cash = 1e30; int i = Ix(id);
            ReadyParents(s, id); s.S.lv[Ix("p_jup")] = 1; if (id == "x_mis_load") s.S.lv[Ix("c_spin")] = 1; if (id == "x_har_crit") s.S.lv[Ix("c_first")] = 1;
            if (s.OtherShipNode(i) || !s.CrossReady(i) || s.ForkLocked(i)) continue;
            int p = s.ChainParentIndex(i);
            if (p >= 0)
            {
                s.S.lv[p] = 0; if (s.State(i) != NodeSt.Hidden && s.State(i) != NodeSt.Locked) Fail("사슬 선행 없이 열림 " + id);
                s.S.lv[p] = 1;
                int saved = s.S.lv[p]; s.S.lv[p] = 0; double before = s.Cost(p); s.S.lv[p] = saved;
                if (!s.HasChain(i) && id != "z4_armor" && s.Cost(i) <= before) Fail("사슬 첫 값 증가 " + id);
            }
            if (SweepSim.IsFinish(id)) { for (int q = 0; q < SweepSim.NodeCount; q++) if (q != i && s.ForkOf(q) == s.ForkOf(i) && s.SideOf(q) == s.SideOf(i)) { ReadyParents(s, SweepSim.Nodes[q].id); s.S.lv[q] = SweepSim.Nodes[q].max; } }
            if (s.State(i) != NodeSt.Can || !s.Buy(i)) Fail("사슬 선행 1단계 구매 가능 " + ship + "/" + id);
        }
        for (int ship = 0; ship < 3; ship++) for (int mask = 0; mask < 32; mask++)
        {
            var normal = new SweepSim(null, null, 8300); normal.PickMain(ship); normal.M.bestZone = 99; normal.S.planets = 4095; normal.S.cash = 1e30;
            bool progress; do { progress = false; for (int i = 0; i < SweepSim.NodeCount; i++) { int fork = normal.ForkOf(i); if (fork >= 0 && normal.SideOf(i) != (fork < 5 ? (mask >> fork) & 1 : 0)) continue; if (normal.State(i) == NodeSt.Can && normal.Buy(i)) progress = true; } } while (progress);
            for (int f = 0; f < 5; f++) if (normal.ForkChosen(f) != ((mask >> f) & 1)) Fail("정상 Buy 갈림 선택 " + mask + "/" + f);
            for (int i = 0; i < SweepSim.NodeCount; i++) { string id = SweepSim.Nodes[i].id; if (SweepSim.Retired(i) || id.StartsWith("p_") || normal.ForkOf(i) >= 0 || normal.OtherShipNode(i) || !normal.CrossReady(i)) continue; if (normal.S.lv[i] == 0) Fail("정상 Buy 공통 칸 접근 " + ship + "/" + mask + "/" + id); }
        }
        Console.WriteLine("   사슬 " + SweepSim.PlanetChains.Count + "개 · 살아 있는 칸 " + covered.Count + "개");
        foreach (var c in SweepSim.PlanetChains.Where(c => !c.listed)) Console.WriteLine("   기타 " + c.zone + ": " + string.Join(" ", c.ids));
    }
    static void P5Second()
    {
        var ids = SweepSim.Nodes.Skip(221).Take(26).Select(n => n.id).ToArray();
        if (ids.Length != 26 || ids.Distinct().Count() != 26 || ids.Any(id => !SweepSim.IconOrder.Contains(id) || !SweepSim.IconAlias.ContainsKey(id))) Fail("P5-2 등록 26칸");
        var old = new SweepState { version = 41, lv = new int[221] }; old.lv[Ix("z3_weak")] = 1;
        SweepSaveValidation.Validate(old, new SweepMeta()); var moved = new SweepSim(old, new SweepMeta(), 6000);
        if (moved.S.version != 45 || moved.S.lv.Length != SweepSim.NodeCount || moved.Lv("z3_weak") != 1 || ids.Any(id => moved.Lv(id) != 0)) Fail("P5-2 41→42 저장 확장");
        SweepSim Fresh(int zone, string id, int ship = 0)
        {
            var a = new SweepSim(null, null, 6100 + Ix(id)); a.M.bestZone = 10; a.PickMain(ship);
            for (int z = 1; z <= zone; z++) a.S.planets |= 1 << SweepSim.OrbitOrder[z];
            a.SetOrbit(a.MaxOrbit); a.S.gateWait = 0; a.S.cash = 1e30;
            ReadyParents(a, id);
            if (id == "z4_cut") a.S.lv[Ix("n_seed")] = 1;
            if (!a.Buy(Ix(id))) Fail("P5-2 구매 " + id);
            a.StartRun(); a.R.fuel = a.R.max = 999; a.ManualFire = true; a.FireHeld = false;
            a.R.consDmg = 9900; var gate = a.GateJunk; a.R.junk.RemoveAll(d => d != gate); a.R.drones.Clear(); a.Events.Clear();
            if (gate != null) gate.hp = gate.max = 100000;
            return a;   // 임시값
        }
        Junk Add(SweepSim a, double x = 480, double y = 300, int hp = 10000, int kind = SweepSim.Sat, Att att = Att.None, int grp = 0)
        {
            var d = new Junk { id = 9000 + a.R.junk.Count, x = x, y = y, k = kind, hp = hp, max = hp, att = att, grp = grp, free = true, fade = 1 }; a.R.junk.Add(d); return d;   // 임시값
        }
        void Check(string id, bool okay) { if (!okay) Fail("P5-2 효과 " + id); }
        {
            var iceRun = new SweepSim(null, null, 6199); iceRun.M.bestZone = 10; iceRun.PickMain(0);
            for (int z = 1; z <= 6; z++) iceRun.S.planets |= 1 << SweepSim.OrbitOrder[z];
            iceRun.SetOrbit(iceRun.MaxOrbit); iceRun.S.cash = 1e30; iceRun.Buy(Ix("z6_ice")); iceRun.StartRun();
            var iceGroup = iceRun.R.junk.Where(d => d.att == Att.Ice && d.grp > 0).GroupBy(d => d.grp).FirstOrDefault(g => g.Count() >= 2);
            Check("z6_ice 실제 판 무리", iceGroup != null);
        }
        foreach (string cableId in new[] { "z4_link", "z5_cable" })
        {
            var cableRun = new SweepSim(null, null, 6200 + Ix(cableId)); cableRun.M.bestZone = 10; cableRun.PickMain(0);
            for (int z = 1; z <= SweepSim.Zone[Ix(cableId)]; z++) cableRun.S.planets |= 1 << SweepSim.OrbitOrder[z];
            cableRun.SetOrbit(cableRun.MaxOrbit); cableRun.S.cash = 1e30;
            foreach (string parent in SweepSim.Nodes[Ix(cableId)].par) cableRun.S.lv[Ix(parent)] = 1;
            cableRun.Buy(Ix(cableId)); cableRun.StartRun();
            Check(cableId + " 실제 판 무리", cableRun.R.junk.Any(d => d.att == Att.Cable && d.grp > 0 && d.link1 != null));
        }
        for (int ship = 0; ship < 3; ship++)
        {
            var marked = Fresh(7, "z7_mark", ship); var gate = marked.GateJunk;
            if (gate == null) { Fail("과녁 표시 관문 배 " + ship); continue; }
            void Fire()
            {
                marked.DebugStrike(gate.x, gate.y);
                for (int n = 0; n < 70 && marked.R.missiles.Count > 0; n++) marked.Tick(.05, gate.x, gate.y, false, false);   // 임시값
            }
            Fire(); int first = 100000 - gate.hp, before = gate.hp; Fire(); int second = before - gate.hp;
            if (first <= 0 || second <= first) Fail("과녁 표시 주포 배 " + ship + " " + first + "/" + second);
        }
        foreach (string id in ids)
        {
            int zone = SweepSim.Zone[Ix(id)]; var a = Fresh(zone, id);
            switch (id)
            {
                case "z4_armor": { var d = Add(a, att: Att.Armor); for (int n = 0; n < 12; n++) a.DebugHit(d, 100); Check(id, d.max - d.hp > 12); break; }
                case "z4_split": { var d = Add(a, att: Att.Armor); for (int n = 0; n < 3; n++) a.DebugHit(d, 100); int before = d.hp; a.DebugHit(d, 100); Check(id, d.armorOpenUntil > a.R.t && before - d.hp == 2); break; }
                case "z4_guide": { a.R.novas.Add(new NovaStar { x = 300, y = 300, t = 5, eatR = 120 }); a.Tick(.5, 500, 300, true, false); Check(id, a.R.novas[0].x > 300 && a.R.novas[0].x <= 312.5); break; }
                case "z4_cut": { a.R.novas.Add(new NovaStar { x = 480, y = 300, t = 5, eatR = 120 }); var trigger = Add(a, 480, 300, 1); var victim = Add(a, 550, 300); a.R.ax = 600; a.R.ay = 300; a.DebugKill(trigger); a.Tick(.05, 600, 300, false, false); Check(id, victim.hp < victim.max && a.R.p5Lines.Count > 0); break; }
                case "z4_heat": { var g = a.GateJunk; if (g == null) { Check(id, false); break; } a.R.novas.Add(new NovaStar { x = g.x, y = g.y, t = .01, eatR = 120 }); a.Tick(.05, g.x, g.y, false, false); int first = g.hp; bool each = true; for (int n = 0; n < 3; n++) { int prev = g.hp; a.Tick(1, g.x, g.y, false, false); each &= g.hp < prev && Math.Abs((prev - g.hp) - (100000 - first) * .3) <= 2; } int done = g.hp; a.Tick(1, g.x, g.y, false, false); Check(id, first < 100000 && each && g.hp == done && a.R.heatDamage == 100000 - first); break; }
                case "z4_lens": { var inner = SweepSim.Orbits[a.S.orbit].bi; a.DebugHole(SweepSim.EX + inner + 5, SweepSim.EY); var d = Add(a, a.R.hx + 50, a.R.hy); a.Tick(.05, a.R.hx, a.R.hy, false, false); Check(id, d.vx < 0 && d.vx < -15); break; }
                case "z4_link": { var d = Add(a, att: Att.Cable); var link = Add(a, 510); var remote = Add(a, 550); d.link1 = link; a.DebugHit(d, 100); Check(id, link.max - link.hp == 100 && remote.hp == remote.max); break; }
                case "z5_prison": { var g = a.GateJunk; if (g == null) { Check(id, false); break; } a.DebugFireW(5, g.x, g.y); int hp = g.hp; a.DebugHit(g, 100); Check(id, a.R.prisonUntil > a.R.t && g.hp < hp - 100); break; }
                case "z5_wedge": { var g = a.GateJunk; if (g == null) { Check(id, false); break; } g.frz = 3; a.DebugHit(g, 100); int one = 100000 - g.hp; a.DebugHit(g, 100); int before = g.hp; a.DebugHit(g, 100); Check(id, before - g.hp > one && g.wedgeHits == 0); break; }
                case "z5_herd": { double inner = SweepSim.Orbits[a.S.orbit].bi, middle = inner + (a.Bo - inner) * .5; var d = Add(a, SweepSim.EX + middle - 25, SweepSim.EY); d.free = false; d.rr = middle - 25; d.a = 0; a.R.drones.Add(new Drone { x = d.x, y = d.y, cd = 100 }); a.Tick(.2, 480, 300, false, false); Check(id, d.rr > middle - 25); break; }
                case "z5_edge": { double inner = SweepSim.Orbits[a.S.orbit].bi, rr = inner + (a.Bo - inner) * (1 - SweepSim.Orbits[a.S.orbit].gap) * .5; var d = Add(a, SweepSim.EX + rr, SweepSim.EY); a.DebugHit(d, 100); int damage = d.max - d.hp; d.hp = 1; a.DebugKill(d); double edgeValue = a.R.Earned; a.R.earnClaw = a.R.earnDrone = a.R.earnBlast = 0; a.R.chain = 0; a.S.lv[Ix(id)] = 0; var plain = Add(a, SweepSim.EX + rr, SweepSim.EY, 1); a.DebugKill(plain); Check(id, damage > 100 && edgeValue > a.R.Earned); break; }
                case "z5_cable": { var d = Add(a, att: Att.Cable, grp: 7); var x = Add(a, 500, att: Att.Cable, grp: 7); var y = Add(a, 520, att: Att.Cable, grp: 7); var remote = Add(a, 540, att: Att.Cable, grp: 8); d.link1 = x; x.link1 = d; a.DebugKill(d); Check(id, y.hp < y.max && remote.hp == remote.max); break; }
                case "z5_weak": { var g = a.GateJunk; if (g == null) { Check(id, false); break; } a.R.t = .5; a.WeakPoint(out double x, out double y); a.DebugStrike(x, y); int first = 100000 - g.hp, after = g.hp; a.DebugStrike(x, y); int second = after - g.hp; a.R.t = 2.5; after = g.hp; a.DebugStrike(x, y); int closed = after - g.hp; Check(id, first > 0 && second > closed && Math.Abs(second - closed * 1.25) <= 3 && Math.Abs(first - closed * 2) <= 3 && !a.WeakOpen); break; }   // 임시값
                case "z6_suckshot": { a.R.ax = 420; a.R.ay = 300; a.DebugHole(540, 300); var d = Add(a, 480, 300); var off = Add(a, 480, 340); a.Tick(.05, 420, 300, false, false); Check(id, d.max - d.hp == 40 && off.hp == off.max); break; }
                case "z6_charge": { for (int n = 0; n < 7; n++) { var hit = Add(a, 250, 300, 1); a.DebugStrike(hit.x, hit.y); } var last = Add(a, 480, 300, 1); var target = Add(a, 500, 300); a.DebugStrike(last.x, last.y); int before = target.hp; a.Tick(.4, 480, 300, false, false); Check(id, before - target.hp == Math.Round(a.Pow * .6) && a.R.chargeKills == 8); break; }
                case "z6_grid": { for (int n = 0; n < 3; n++) a.R.orbs.Add(new Orb { x = 460, y = 300, tx = 530, ty = 300, vx = SweepSim.OrbSpeed, zap = 99 }); var d = Add(a, 500, 300); a.Tick(.1, 480, 300, false, false); a.Tick(.05, 480, 300, false, false); Check(id, a.R.p5Lines.Count > 0 && d.hp < d.max); break; }
                case "z6_vertical": { var d = Add(a, 480, 346); var side = Add(a, 526, 300); a.R.verticalUntil = a.R.t + 1; a.DebugStrike(480, 300); Check(id, d.hp < d.max && side.hp == side.max); break; }
                case "z6_ice": { var d = Add(a, att: Att.Ice, grp: 9); var same = Add(a, 510, att: Att.Ice, grp: 9); var other = Add(a, 540, att: Att.Ice, grp: 10); a.DebugHit(d, 100); Check(id, same.max - same.hp == Math.Round(a.Pow * .3) && other.hp == other.max && d.att == Att.None); break; }
                case "z6_weak": { var g = a.GateJunk; if (g == null) { Check(id, false); break; } a.R.t = .5; a.WeakPoint(out double x, out double y); a.DebugStrike(x, y); int first = 100000 - g.hp; g.hp = 100000; a.R.t = 2; a.DebugStrike(x, y); Check(id, first >= 2 * (100000 - g.hp) - 2 && !a.WeakOpen); break; }
                case "z7_combo": { var d = Add(a, hp: 1); a.DebugKill(d); double first = a.R.Earned; var e = Add(a, hp: 1); a.DebugKill(e); bool increased = a.R.Earned - first > first && a.R.comboKills == 2; a.R.t += 1.1; a.DebugKill(Add(a, hp: 1)); Check(id, increased && a.R.comboKills == 1); break; }
                case "z7_live": { for (int n = 0; n < 20; n++) Add(a, 480, 300, 1); a.R.pend.Add(new Blast { x = 480, y = 300, t = .01, R = 80, wid = 2 }); a.Tick(.05, 480, 300, false, false); bool noBonus = a.R.audience == 0; for (int n = 0; n < 21; n++) Add(a, 480, 300, 1); a.R.pend.Add(new Blast { x = 480, y = 300, t = .01, R = 80, wid = 2 }); a.Tick(.05, 480, 300, false, false); Check(id, noBonus && a.R.audience > 0 && a.R.highlightUntil > a.R.t); break; }
                case "z7_minebelt": { a.R.mines.Add(new Blast { x = 480, y = 300, R = 40, t = 0 }); Add(a, 480, 300, 1); var target = Add(a, 550, 300); a.Tick(.02, 480, 300, false, false); a.Tick(.02, 480, 300, false, false); Check(id, target.max - target.hp == Math.Max(1, (int)Math.Round(a.BlastDmg * .3))); break; }
                case "z7_mark": { var g = a.GateJunk; if (g == null) { Check(id, false); break; } a.DebugStrike(g.x, g.y); int first = 100000 - g.hp; int before = g.hp; a.DebugStrike(g.x, g.y); Check(id, before - g.hp > first && g.markUntil > a.R.t); break; }
                case "z7_eye": { a.R.gustLeft = 1; var near = Add(a, 500, 300); near.free = false; near.a = 0; near.rr = 20; var far = Add(a, 650, 300); far.free = false; far.a = 0; far.rr = 170; a.R.ax = 480; a.R.ay = 300; a.R.gustA = 2; a.Tick(.2, 480, 300, false, false); Check(id, near.a == 0 && far.a != 0); break; }
                case "z7_fall": { var heavy = Add(a, 630, 300, 1, SweepSim.Big); var victim = Add(a, 590, 300); a.DebugKill(heavy); a.Tick(.25, 480, 300, false, false); Check(id, victim.hp < victim.max && a.R.falling.Count == 0); break; }
                case "z7_weak": { var g = a.GateJunk; if (g == null) { Check(id, false); break; } a.R.gustLeft = 1; a.R.t = .5; a.WeakPoint(out double x, out double y); a.DebugStrike(x, y); int first = 100000 - g.hp; g.hp = 100000; a.R.gustLeft = 0; a.DebugStrike(x, y); Check(id, first >= 3 * (100000 - g.hp) - 2 && !a.WeakOpen); break; }
            }
        }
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
        if (sim.FuelMax <= tank) Fail("급유 드론이 판 연료를 늘리지 않음");
        sim.StartRun();
        if (Math.Abs(sim.R.max - sim.FuelMax) > 1e-9) Fail("판 시작 연료에 연료 칸 미반영");
        var late = New(3401);
        for (int z = 1; z < SweepSim.PlanetFuel.Length; z++) late.S.planets |= 1 << SweepSim.OrbitOrder[z];
        late.SetOrbit(SweepSim.OrbitOrder[11]);
        if (Math.Abs(late.FuelMax / plain - ratio) > 1e-9) Fail("마지막 행성 기본 연료 미반영");
    }
    static void WorthCells()
    {
        var kinds = new HashSet<string> { "숫자형", "판 길이", "맵", "관문 전용", "가게·경제", "손맛·연출" };
        for (int i = 0; i < SweepSim.NodeCount; i++)
        {
            string id = SweepSim.Nodes[i].id;
            if (SweepSim.Retired(i) || id.StartsWith("p_")) continue;
            if (!kinds.Contains(Worth.Kind(id))) Fail("측정 종류 누락 " + id);
        }
        var earth = Worth.Earth();
        var value = Worth.Measure(earth, Ix("c_pow"), 2);
        Console.WriteLine("   c_pow income " + (value == null ? "null" : value.income.ToString("0.###")));
        if (value == null || value.income <= 0) Fail("c_pow 1단계 수입 증가");
        var gate = New(3333); gate.StartRun(); var target = gate.GateJunk;
        if (target == null) Fail("측정용 관문 없음");
        else { int hp = target.hp; gate.DebugHit(target, 1000000); if (gate.R.gateDmgDone != hp) Fail("관문 파괴 판 피해 누적"); }
        for (int i = 0; i < SweepSim.NodeCount; i++)
            if (SweepSim.Retired(i) && Worth.Measure(earth, i, 2) != null) Fail("은퇴 칸 측정 " + SweepSim.Nodes[i].id);
    }
    static void PlanetCellsAndFinishCost()
    {
        for (int ship = 0; ship < 3; ship++)
        {
            var sim = new SweepSim(null, null, 4100 + ship); sim.M.bestZone = 99; if (!sim.PickMain(ship)) Fail("32절 배 선택 " + ship); sim.S.planets = 4095; sim.S.cash = 1e30;
            for (int z = 0; z < SweepSim.ZoneName.Length; z++)
            {
                int count = Enumerable.Range(0, SweepSim.NodeCount).Count(i => !SweepSim.Retired(i) && !SweepSim.Nodes[i].id.StartsWith("p_") && !sim.OtherShipNode(i) && SweepSim.Zone[i] == z);
                if (count < 4) Fail($"배 {ship} {SweepSim.ZoneName[z]} 새 칸 {count}개");
            }
            for (int i = 0; i < SweepSim.NodeCount; i++)
            {
                if (!SweepSim.IsFinish(SweepSim.Nodes[i].id) || sim.OtherShipNode(i)) continue;
                double side = sim.FinishSideCost(i);
                if (side <= 0 || sim.HasChain(i) && (sim.Cost(i) < SweepSim.PlanetRunIncome[SweepSim.Zone[i]] * SweepSim.BoxPriceK * 0.25 || sim.Cost(i) > SweepSim.PlanetRunIncome[SweepSim.Zone[i]] * SweepSim.BoxPriceK * 1.61) || !sim.HasChain(i) && (sim.Cost(i) < side * 0.5 || sim.Cost(i) > Math.Max(side, sim.ChainParentIndex(i) >= 0 ? sim.Cost(sim.ChainParentIndex(i)) * 1.15 + 1 : 0))) Fail("★ 값 " + SweepSim.Nodes[i].id);
            }
        }
    }
    static void TreeReform()
    {
        var sim = New(4000); sim.S.cash = 1e30;
        int can = Enumerable.Range(0, SweepSim.NodeCount).Count(i => sim.State(i) == NodeSt.Can);
        if (can != 2) Fail("지구 사슬 첫 선택지 " + can);   // 12-06 B안 — 드론 · 블랙홀이 뒤 행성으로 · 지구 새 칸은 P5 에서 (그때 다시 6)
        for (int i = 0; i < SweepSim.NodeCount; i++)
        {
            if (SweepSim.Tiles(i) > 3 || SweepSim.Nodes[i].id != "o_wide" && SweepSim.Nodes[i].max > 3 || sim.CapLocked(i)) Fail("구매 단위 " + SweepSim.Nodes[i].id);
            for (int k = 1; k <= SweepSim.Tiles(i); k++) if (SweepSim.TileZone(i, k) != SweepSim.Zone[i]) Fail("같은 칸 구역 " + SweepSim.Nodes[i].id);
            foreach (string parent in SweepSim.Nodes[i].par) if (!SweepSim.Retired(i) && !SweepSim.Retired(Ix(parent)) && SweepSim.Zone[i] < SweepSim.Zone[Ix(parent)]) Fail("역순 구역 " + SweepSim.Nodes[i].id);
            if (!SweepSim.Retired(i)) continue;
            sim.S.lv[i] = SweepSim.Nodes[i].max;
            if (sim.Lv(SweepSim.Nodes[i].id) != 0 || sim.State(i) != NodeSt.Locked || sim.Buy(i)) Fail("은퇴 칸 " + SweepSim.Nodes[i].id);
        }
        for (int z = 0; z < 12; z++) if (!Enumerable.Range(0, SweepSim.NodeCount).Any(i => !SweepSim.Retired(i) && !SweepSim.Nodes[i].id.StartsWith("p_") && SweepSim.Zone[i] == z)) Fail("빈 행성 " + z);
        var old = new SweepState { version = 39, lv = new int[194] }; old.lv[Ix("c_pow")] = 6; old.lv[Ix("h_pow1")] = 1; old.lv[Ix("c_fuel")] = 10; old.lv[Ix("c_rad")] = 4;
        SweepSaveValidation.Validate(old, new SweepMeta()); var migrated = new SweepSim(old, new SweepMeta(), 4001);
        if (migrated.S.version != 45 || migrated.Lv("c_pow") != 2 || migrated.Lv("h_pow1") != 0 || migrated.S.lv[Ix("h_pow1")] != 0 || migrated.Lv("c_fuel") != 3 || migrated.Lv("c_rad") != 2) Fail("39→40 이주");
        SweepSaveValidation.Validate(migrated.S, migrated.M);
        Console.WriteLine($"   지구 선택지 {can} · 구역 12곳 · 은퇴 {Enumerable.Range(0, SweepSim.NodeCount).Count(SweepSim.Retired)}칸");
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
        var old = new SweepState { version = 34, lv = new int[129] };
        var moved = new SweepSim(old, null, 1805);
        if (moved.S.version != 45 || moved.Lv("c_first") != 0 || moved.Lv("c_twin") != 0 || moved.Lv("b_after") != 0 || moved.Lv("d_home") != 0 || moved.Lv("d_king") != 0) Fail("34판 저장 초기화");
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
        SweepSim EmptyRun(int seed)
        {
            var sim = New(seed);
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
        if (saved.S.version != 45 || saved.Lv("n_seed") != 1 || saved.Lv("n_twin") != 1 || saved.S.lv.Length != SweepSim.NodeCount) Fail("초신성 칸 저장 왕복");
        var old = new SweepSim(new SweepState { version = 30, lv = new int[129] }, null, 714);
        if (old.S.version != 45 || old.S.lv.Length != SweepSim.NodeCount || old.Lv("n_seed") != 0) Fail("판 30 → 34 이주");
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
        if (SweepSim.NodeCount != 283 || SweepSim.Nodes.Length != 283 || SweepSim.WeaponNode.Length != 9) Fail("판 37 배·무기 칸 수");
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
        if (!a.AwkOwned || a.AwkName != "절대영도") Fail("장착 보조 무기 각성 없음");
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
        if (S.gateRuns < 0) Fail($"{where}: 남은 출동 {S.gateRuns}");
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
        var mins = new List<double>(); var overs = new List<int>(); int stuck = 0;
        for (int seed = 1; seed <= n; seed++)
        {
            var r = Program.RunQuiet(seed * 7 + 1);
            if (!r.won) { stuck++; Fail($"씨앗 {seed * 7 + 1}: 끝나지 않음 ({r.minutes:0}분 · 순위 {r.frontier})"); continue; }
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
                        case 5: sim.RerollShop(); break;
                        case 6: if (sim.S.shop != null && sim.S.shop.Count > 0) sim.BuyPart(rng.Next(sim.S.shop.Count)); break;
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
            if (reset.S.version != 45 || reset.S.cash != 0 || reset.S.main != -1 || reset.M.clone != 1 || reset.S.lv.Length != SweepSim.NodeCount)
                Fail($"판 {version} 저장 초기화");
        }
        var current = New(7); current.S.cash = 123; current.S.lv[Ix("c_pow")] = 2;
        var opts = new JsonSerializerOptions { IncludeFields = true };
        var state = JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(current.S, opts), opts);
        var meta = JsonSerializer.Deserialize<SweepMeta>(JsonSerializer.Serialize(current.M, opts), opts);
        var loaded = new SweepSim(state, meta, 7);
        if (loaded.S.version != 45 || loaded.S.cash != 123 || loaded.S.main != 0 || loaded.Lv("c_pow") != 2)
            Fail("35판 저장 왕복");
    }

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
        for (int r = 0; r < 6; r++) { PlayRun(sim, rng, false); Check(sim, $"무한 {r}"); }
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
        for (int r = 0; r < 60; r++) { PlayRun(sim, rng, false); Check(sim, $"무한 {sim.M.depth}층"); if (fails > 0 && fails > 20) break; }
        Console.WriteLine($"   {sim.M.depth}층 · 체력 ×{sim.HpMul:0} · 값 ×{sim.ValMult:0.0e0} · 돈 {sim.S.cash:0.0e0}");
    }

    // 8 — 소모품은 다음 판에만 먹고 사라진다
    static void Consumables()
    {
        var sim = New(33); var rng = new Random(33);
        sim.S.cash = 1e9;
        sim.S.lv[Ix("e_shop")] = 1;
        sim = new SweepSim(sim.S, sim.M, 33);
        if (sim.ShopOpen || sim.S.lv[Ix("e_shop")] != 0 || !SweepSim.Retired(Ix("e_shop"))) Fail("가게 제거 또는 해금 환불 실패");
        double refunded = sim.S.cash;
        if (refunded <= 1e9) Fail("가게 해금 비용 미환불");
        sim = new SweepSim(sim.S, sim.M, 33);
        if (sim.S.cash != refunded) Fail("가게 해금 비용 중복 환불");
        double fuel0 = sim.FuelMax;
        // 진열을 소모품으로 채워 산다
        sim.S.shop.Clear(); for (int i = 0; i < 3; i++) sim.S.shop.Add(SweepSim.Cons0 + i); sim.S.shopSale = -1;
        if (sim.BuyPart(0) || sim.RerollShop() || sim.BuyTile(Ix("e_shop"))) Fail("제거된 가게 접근 가능");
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
        var sim = New(1130);
        sim.S.cash = 1e18;
        sim.S.planets |= 1 << SweepSim.OrbitOrder[1] | 1 << SweepSim.OrbitOrder[2];
        if (sim.State(Ix("w_laser")) == NodeSt.Hidden) Fail("12-06 B안 — 드론 없이도 달에서 레이저 해금이 보임");
        sim.S.lv[Ix("d_n")] = 2;
        int prevZone = 0; string[] ws = { "laser", "chain", "vac", "mine", "frz", "clus", "rail", "orb" };   // 12-05 루프 3 — 보조 무기는 달부터 행성마다 하나씩 (예전: 화성에 여덟 개 한꺼번에)
        for (int wi = 0; wi < ws.Length; wi++)
        {
            string w = ws[wi]; int i = Ix("w_" + w);
            if (SweepSim.Zone[i] != wi + 1) Fail("보조 무기 해금 행성 (달부터 하나씩): " + w);
            if (SweepSim.Zone[i] < prevZone) Fail("보조 무기 해금 순서: " + w); prevZone = SweepSim.Zone[i];
            if (SweepSim.Zone[Ix("w_" + w + "_u")] != SweepSim.Zone[i] + 1) Fail("보조 무기 강화는 해금 다음 행성: " + w);
            if (SweepSim.Zone[Ix("w_" + w + "_a")] != SweepSim.Zone[i] + 3 || SweepSim.Zone[Ix("w_" + w + "_b")] != SweepSim.Zone[i] + 3) Fail("보조 무기 각성 A · B 같은 행성: " + w);
        }
        for (int i = 0; i < SweepSim.NodeCount; i++)   // 12-05 행성 배치표 — 앞 칸(살아 있는 부모)보다 일찍 열리는 칸 없음
        {
            if (SweepSim.Retired(i) || SweepSim.Nodes[i].id.StartsWith("p_")) continue;
            foreach (var pid in SweepSim.Nodes[i].par.Append(SweepSim.Layout[SweepSim.Nodes[i].id].par))
            {
                int pj = pid == "R" ? -1 : Ix(pid); if (pj < 0 || SweepSim.Retired(pj) || pid.StartsWith("p_")) continue; if (pid == "d_n" && Array.IndexOf(SweepSim.WeaponNode, SweepSim.Nodes[i].id) > 0) continue;   // 무기 해금은 행성으로 열림 (드론 조건 없앰)
                if (SweepSim.Zone[pj] > SweepSim.Zone[i]) Fail("앞 칸보다 일찍 열림: " + SweepSim.Nodes[i].id + " < " + pid);
            }
        }
        sim.S.planets = 1; for (int oi = 1; oi < SweepSim.OrbitOrder.Length; oi++) sim.S.planets |= 1 << SweepSim.OrbitOrder[oi];
        foreach (var w in ws)
        {
            int i = Ix("w_" + w);
            ReadyParents(sim, "w_" + w);
            if (sim.State(i) != NodeSt.Can && sim.State(i) != NodeSt.Poor) Fail("Weapon unlock blocked: " + w);
            if (!sim.Buy(i) || sim.S.lv[i] != 1) Fail("Weapon unlock cannot be bought: " + w);
        }
        if (SweepSim.Nodes[Ix("v_volley")].par[0] != "w_laser" || SweepSim.Nodes[Ix("w_slot2")].par[0] != "w_laser" || !SweepSim.Nodes[Ix("x_claw_arm")].par.Contains("w_laser") || !SweepSim.Nodes[Ix("x_arm_drone")].par.Contains("w_laser")) Fail("보조 무기 새 부모 관계");
        foreach (var stage in new[] { ("", 5000d, 1d), ("_u", 24000d, 4d), ("_a", 300000d, 1d), ("_e", 180000d, 4d), ("_x", 8000000d, 1d) })
            foreach (var w in new[] { "laser", "chain", "vac", "mine", "frz", "clus", "rail", "orb" })
            {
                int i = Ix("w_" + w + stage.Item1);
                if (i < 0) continue;
                if (SweepSim.Nodes[i].first < stage.Item2 || SweepSim.Nodes[i].mult != stage.Item3) Fail("Weapon stage value: " + w + stage.Item1);
            }
        int moon = Enumerable.Range(0, SweepSim.NodeCount).First(i => SweepSim.Zone[i] == 1 && SweepSim.Tiles(i) == 3 && SweepSim.ZoneNeed(i));
        sim.S.lv[moon] = SweepSim.TileLv(moon, 1);
        if (sim.CapLocked(moon)) Fail("Moon tile 2 should be open on Moon");
        sim.S.planets |= 1 << SweepSim.OrbitOrder[3];
        if (sim.CapLocked(moon)) Fail("Moon tile 2 should open in belt");
        int earth = Ix("c_fuel");
        double late = sim.TileCost(earth);
        double earthFirst = sim.Cost(earth);
        sim.S.planets |= 1 << SweepSim.OrbitOrder[4] | 1 << SweepSim.OrbitOrder[5] | 1 << SweepSim.OrbitOrder[6] | 1 << SweepSim.OrbitOrder[7];
        if (late != sim.TileCost(earth)) Fail("Earth tile 1 changed with current orbit");
        sim.S.lv[earth] = SweepSim.TileLv(earth, 1);
        if (SweepSim.TileZone(earth, 2) != SweepSim.Zone[earth]) Fail("Earth tile 2 zone");
        double laterFirst = sim.Cost(earth);
        double expected = earthFirst * SweepSim.LevelK;
        if (Math.Abs(laterFirst - expected) > expected * 0.1) Fail("Earth later tile cost mismatch");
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
            var s1 = New(seed); var s2 = New(seed);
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
            var sim = New(100 + orbit);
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
                foreach (var suf in new[] { "_a", "_b", "_c", "_x" })
                {
                    int i = Ix(SweepSim.FormKey[s] + suf);
                    for (int k = 0; k < 40 && sim.State(i) == NodeSt.Can; k++) sim.BuyTile(i);
                }
                if (sim.MainTier != 3 || !sim.AwkOwned) Fail($"주포 {s} 전용 칸 각성");
            }
            sim.StartRun(); var r = sim.R; r.fuel = r.max = 20;
            for (int t = 0; t < 400 && !r.over; t++) { sim.Tick(.05, 480, 300, true, false); Check(sim, $"주포 {s} 걸음 {t}"); sim.Events.Clear(); }
        }
        Console.WriteLine($"   PickMain 3종 · 전용 칸 격리 · 출동");
    }


    static void BranchAndHangar()
    {
        SweepSim Empty(int seed, int main = 0)
        {
            var sim = New(seed); sim.S.main = main; sim.StartRun(); sim.R.junk.Clear(); sim.R.pend.Clear(); sim.R.drones.Clear(); sim.R.fuel = sim.R.max = 999; sim.ManualFire = true; return sim;
        }
        Junk Target(SweepSim sim, int hp, double x = 480, double y = 300)
        {
            var d = new Junk { id = 10000 + sim.R.junk.Count, k = SweepSim.Big, hp = hp, max = hp, x = x, y = y, free = true, fade = 1 };
            sim.R.junk.Add(d); return d;
        }
        var ids = new[] { "g_echo", "g_pierce", "g_curtain", "g_beam_r", "g_mis_n", "g_mis_r", "g_har_b", "g_har_p" };
        var zones = new Dictionary<string, int> { ["g_echo"] = 5, ["g_pierce"] = 8, ["g_curtain"] = 10, ["g_mis_n"] = 2, ["g_mis_r"] = 3, ["g_har_b"] = 2, ["g_har_p"] = 3, ["h_gate1"] = 2 };
        foreach (var pair in zones)
        {
            int i = Ix(pair.Key);
            if (i < 145 || SweepSim.Zone[i] < 0 || !SweepSim.IconAlias.ContainsKey(pair.Key) || !SweepSim.IconOrder.Contains(pair.Key) || (SweepSim.Layout[pair.Key].par != "R" && !SweepSim.Nodes[i].par.Contains(SweepSim.Layout[pair.Key].par))) Fail("새 칸 구역·부모·아이콘 " + pair.Key);
        }
        for (int main = 0; main < 3; main++)
        {
            var ship = New(3700 + main); ship.S.main = main;
            foreach (string id in ids) if (ship.OtherShipNode(Ix(id)) != (SweepSim.ShipOfNode(id) != main)) Fail("탄종 숨김 " + main + " " + id);
        }
        var beam = Empty(3703); beam.S.lv[Ix("g_echo")] = 1; var a = Target(beam, 1000);
        beam.DebugStrike(a.x, a.y); int first = a.max - a.hp; beam.Tick(0.21, 5000, 5000, false, false);
        if (a.max - a.hp <= first || !beam.Events.Any(e => e.kind == SwEv.BeamEcho)) Fail("잔상 포 피해·사건");
        var pierce = Empty(3704); pierce.S.lv[Ix("g_pierce")] = 1; pierce.R.consDmg = 1000; var p = Target(pierce, 1000); var behind = Target(pierce, 1000, 540, 300);   // 임시값
        pierce.DebugStrike(p.x, p.y); if (behind.hp >= behind.max || Math.Abs(behind.max - behind.hp - (p.max - p.hp) * 0.3) > 2) Fail("관통 빔 뒤 잔해 피해 30%");   // 임시값
        var curtain = Empty(3705); curtain.S.lv[Ix("g_curtain")] = 1; var line = Target(curtain, 1000, 650, 300);
        for (int t = 0; t < 100; t++) curtain.Tick(0.1, 480, 300, true, false);
        if (line.hp >= line.max || !curtain.Events.Any(e => e.kind == SwEv.BeamCurtain)) Fail("레이저 커튼 피해·사건");
        var stats = Empty(3706); double radius = stats.ClawR; stats.S.lv[Ix("g_beam_r")] = 1;
        if (stats.ClawR != radius || stats.Lv("g_beam_r") != 0) Fail("은퇴 빔 굵기");
        var missile = Empty(3707, 1); int missiles = missile.MissileN; missile.S.lv[Ix("g_mis_n")] = 2;
        if (missile.MissileN != missiles + 2) Fail("미사일 탄수");
        Target(missile, 1000); missile.S.lv[Ix("g_mis_r")] = 1; missile.DebugStrike(480, 300);
        for (int t = 0; t < 100 && !missile.R.pend.Any(x => x.dk > 0); t++) missile.Tick(0.05, 480, 300, false, false);
        if (!missile.R.pend.Any(x => x.dk > 0 && x.R > 16)) Fail("탄두 폭발 예약 반경");
        var harpoon = Empty(3708, 2); int hops = harpoon.HarpoonN; double power = harpoon.Pow;
        harpoon.S.lv[Ix("g_har_b")] = 2; harpoon.S.lv[Ix("g_har_p")] = 1;
        if (harpoon.HarpoonN != hops + 2 || harpoon.HarpoonPower <= power) Fail("작살 튕김·위력");
        var baseStats = Empty(3710); baseStats.S.lv[Ix("w_laser")] = 1; double pow = baseStats.Pow, crit = baseStats.Crit, proc = baseStats.ProcChance(1), blast = baseStats.BlastK, val = baseStats.ValMult, fuel = baseStats.FuelMax;
        foreach (string id in new[] { "h_pow1", "h_pow2", "h_pow3", "h_luck", "h_dr", "h_chain", "h_val", "h_shop", "h_fuel" }) { baseStats.S.lv[Ix(id)] = 1; if (baseStats.Lv(id) != 0) Fail("은퇴 효과 " + id); }
        baseStats.S.lv[Ix("c_pow")] = 1; if (baseStats.Pow <= pow) Fail("합친 화력");
        baseStats.S.lv[Ix("c_crit")] = 1; if (baseStats.Crit <= crit) Fail("합친 치명타");
        baseStats.S.lv[Ix("d_n")] = 1; int drones = baseStats.DroneCount; baseStats.S.lv[Ix("d_n")] = 2; if (baseStats.DroneCount <= drones) Fail("합친 드론");
        baseStats.S.lv[Ix("b_br")] = 1; if (baseStats.BlastK <= blast) Fail("합친 폭발 반경");
        baseStats.S.lv[Ix("e_val")] = 1; if (baseStats.ValMult <= val) Fail("합친 고철 시세");
        baseStats.S.lv[Ix("c_fuel")] = 1; if (baseStats.FuelMax <= fuel) Fail("합친 연료 탱크");
        var gate = Empty(3711); var g = Target(gate, 1000); g.sig = SweepSim.GateSig;
        int gateDamage = gate.GateDamage(g, 100);
        for (int level = 1; level <= 3; level++) { gate.S.lv[Ix("h_gate1")] = level; int next = gate.GateDamage(g, 100); if (next <= gateDamage) Fail("관문 파쇄 " + level); gateDamage = next; }
        g.hp = 190; gate.S.lv[Ix("f_execute")] = 1; if (gate.GateDamage(g, 100) < gateDamage * 3) Fail("처형 관문 세 배");
        var spot = Empty(3712); spot.S.lv[Ix("f_spot")] = 1; spot.S.lv[Ix("d_n")] = 1; var sg = Target(spot, 1000); sg.sig = SweepSim.GateSig; Target(spot, 1000, 481, 300); spot.R.drones.Add(new Drone { x = 480, y = 300, cd = 0 }); spot.Tick(0.05, 480, 300, false, false); if (sg.hp >= sg.max) Fail("조준 공유 관문 집중");
        var core = Empty(3713); core.S.lv[Ix("m_bh")] = 1; var cg = Target(core, 1000); cg.sig = SweepSim.GateSig; core.R.holding = true; core.R.shots = 1; core.R.hx = 480; core.R.hy = 300; core.R.packed.Add(new Junk { k = SweepSim.Chip, hp = 1, max = 1, dead = true }); core.DebugRelease(); if (cg.hp >= cg.max || !core.Events.Any(e => e.kind == SwEv.HoleCore)) Fail("사건의 지평선 압축 덩어리");
        var heavy = Empty(3714); heavy.S.lv[Ix("n_seed")] = 1; heavy.S.lv[Ix("f_heavy")] = 1; var hg = Target(heavy, 1000); hg.sig = SweepSim.GateSig; heavy.R.novaCd = 999; heavy.R.novas.Add(new NovaStar { x = hg.x, y = hg.y, radius = 30, t = 3 }); heavy.Tick(0.1, 480, 300, false, false); if (hg.hp >= hg.max) Fail("무거운 별 관문 지속 피해");
        var interest = Empty(3715); interest.S.lv[Ix("e_save")] = 1; interest.S.cash = 10000; interest.R.earnClaw = 1000; interest.R.fuel = 0; EndRunNow(interest); if (interest.R.interest <= 0) Fail("적립 판 끝 즉시 이자");
        foreach (int version in new[] { 35, 36 }) { var old = new SweepState { version = version, lv = new int[version == 35 ? 130 : 145] }; old.lv[Ix("c_pow")] = 1; SweepSaveValidation.Validate(old, new SweepMeta()); var moved = new SweepSim(old, new SweepMeta(), 3720 + version); if (moved.S.version != 45 || moved.S.lv.Length != SweepSim.NodeCount || moved.Lv("c_pow") != 1 || moved.Lv("h_gate4") != 0) Fail("저장 " + version + "→37"); }
    }

    static void WeaponB()
    {
        string[] ids = { "laser", "chain", "vac", "mine", "frz", "clus", "rail", "orb" };
        for (int w = 0; w < ids.Length; w++)
        {
            string p = "w_" + ids[w] + "_"; var sim = New(3800 + w);
            if (sim.ForkOf(Ix(p + "b")) != 5 + w || sim.SideOf(Ix(p + "b")) != 1) Fail("B 갈림 " + p);
            sim.S.cash = 1e30; sim.S.planets = 4095;
            sim.S.lv[Ix("w_" + ids[w])] = 1;
            sim.S.lv[Ix(p + "u")] = SweepSim.Nodes[Ix(p + "u")].max;
            ReadyParents(sim, p + "b");
            if (!sim.Buy(Ix(p + "b")) || !sim.Events.Any(e => e.kind == SwEv.ForkChosen && e.k == 5 + w && e.v == 1)) Fail("B 구매 사건 " + p);
            if (sim.ForkChosen(5 + w) != 1 || !sim.ForkLocked(Ix(p + "a"))) Fail("A 잠금 " + p);
            if (!SweepSim.Retired(Ix(p + "be")) || !SweepSim.Retired(Ix(p + "bx"))) Fail("B 중복 은퇴 " + p);
            double chance = sim.ProcChance(w + 1);
            sim.S.lv[Ix(p + "bx")] = 1;
            if (Math.Abs(sim.ProcChance(w + 1) - chance) > 1e-9) Fail("은퇴 B 발동 확률 " + p);
            if (!SweepSim.IconAlias.ContainsKey(p + "b") || !SweepSim.IconOrder.Contains(p + "bx")) Fail("B 아이콘 " + p);
            sim.S.lv[Ix("c_pow")] = SweepSim.Nodes[Ix("c_pow")].max;
            sim.StartRun(); sim.R.junk.Clear(); sim.R.ax = 480; sim.R.ay = 300;
            var first = new Junk { id = 10001, k = SweepSim.Chip, hp = 1, max = 1, x = 480, y = 300, fade = 1 };
            var big = new Junk { id = 10002, k = SweepSim.Big, hp = 100000, max = 100000, x = 510, y = 300, fade = 1 };
            sim.R.junk.Add(first); sim.R.junk.Add(big);
            void Call(string method, params object[] args) => typeof(SweepSim).GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(sim, args);
            if (w == 1) { sim.R.orbs.Add(new Orb { x = 480, y = 300, there = true, t = 100, zap = 100 }); Call("OrbTick", 0.1); }
            else if (w == 3) { Call("MineLay"); Call("Mines", 0.5); Call("Mines", 0.1); }
            else if (w == 4) { first.frz = 2; sim.DebugKill(first); }
            else Call("Fire", w + 1);
            if (!sim.Events.Any(e => e.kind == SwEv.WeaponB && e.k == w + 1)) Fail("B 효과 사건 " + p);
        }
        var old37 = new SweepState { version = 37, lv = new int[166] }; old37.lv[Ix("w_laser_a")] = 1;
        SweepSaveValidation.Validate(old37, new SweepMeta()); var moved = new SweepSim(old37, new SweepMeta(), 3810);
        if (moved.S.version != 45 || moved.S.lv.Length != SweepSim.NodeCount || moved.ForkChosen(5) != 0 || moved.Lv("w_laser_b") != 0) Fail("37→38 이주");
        var old35 = new SweepState { version = 35, lv = new int[130] }; old35.lv[Ix("c_pow")] = 2;
        SweepSaveValidation.Validate(old35, new SweepMeta()); moved = new SweepSim(old35, new SweepMeta(), 3811);
        if (moved.S.version != 45 || moved.S.lv.Length != SweepSim.NodeCount || moved.Lv("c_pow") != 1) Fail("35→40 이주");
    }

    static void Forks()
    {
        string[][][] forks =
        {
            new[] { new[] { "c_spin", "c_over", "k_claw", "f_chainload", "x_barrage" }, new[] { "c_crit", "c_first", "c_double", "m_crit", "f_execute", "h_pow2", "h_pow3", "h_luck", "x_smite" } },
            new[] { new[] { "d_pair", "d_fact", "m_dcount", "k_drone", "f_swarm", "h_dr", "x_horde" }, new[] { "d_king", "d_grade", "d_sig", "i_drone", "f_spot", "x_elite" } },
            new[] { new[] { "b_pr", "b_pf", "b_pack", "q_sling", "m_bh" }, new[] { "b_br", "b_after", "b_chain", "q_meteor", "h_chain", "x_collapse" } },
            new[] { new[] { "n_feed", "n_blast", "f_heavy", "x_hyper" }, new[] { "n_twin", "f_comet", "x_cluster" } },
            new[] { new[] { "e_vault", "e_att", "e_tip", "e_brink", "x_cash" }, new[] { "e_save", "e_used", "e_shop", "k_eco", "h_shop", "x_compound" } }
        };
        for (int f = 0; f < forks.Length; f++) for (int side = 0; side < 2; side++)
        {
            var sim = New(2600 + f * 2 + side); sim.S.cash = 1e30; sim.S.planets = 4095;
            for (int j = 0; j < SweepSim.NodeCount; j++) if (sim.ForkOf(j) < 0) sim.S.lv[j] = SweepSim.Nodes[j].max;
            string first = forks[f][side][0], other = forks[f][1 - side][0], finish = forks[f][side].Last();
            if (sim.ForkOf(Ix(first)) != f || sim.SideOf(Ix(first)) != side || sim.ForkChosen(f) != -1) Fail("갈림 API " + first);
            if (sim.State(Ix(finish)) != NodeSt.Locked) Fail("완성 선행 잠금 " + finish);
            sim.S.lv[Ix(first)] = 1;
            if (sim.ForkChosen(f) != side || !sim.ForkLocked(Ix(other)) || sim.State(Ix(other)) != NodeSt.Locked) Fail("반대 가지 잠금 " + other);
            foreach (string id in forks[f][side]) if (id != finish) sim.S.lv[Ix(id)] = SweepSim.Nodes[Ix(id)].max;
            for (int j = 0; j < SweepSim.NodeCount; j++) if (sim.ForkOf(j) == f && sim.SideOf(j) == side && SweepSim.Nodes[j].id != finish) sim.S.lv[j] = SweepSim.Nodes[j].max;
            if (sim.State(Ix(finish)) != NodeSt.Can) Fail("완성 해금 " + finish + " = " + sim.State(Ix(finish)));
            if (!sim.Buy(Ix(finish))) Fail("완성 구매 " + finish);
            while (sim.State(Ix(finish)) == NodeSt.Can) sim.Buy(Ix(finish));
            if (sim.State(Ix(finish)) != NodeSt.Max) Fail("완성 최대 " + finish);
            sim.S.lv[Ix(other)] = SweepSim.Nodes[Ix(other)].max;
            if (sim.State(Ix(other)) != NodeSt.Max) Fail("옛 양쪽 구매 보존 " + other);
            sim.NextClone();
            if (sim.ForkChosen(f) != -1 || sim.ForkLocked(Ix(first)) || sim.ForkLocked(Ix(other))) Fail("복제 후 갈림 초기화 " + f);
        }
        var newZones = new Dictionary<string, int> { ["f_chainload"] = 6, ["x_barrage"] = 11, ["f_execute"] = 6, ["x_smite"] = 11, ["f_swarm"] = 7, ["x_horde"] = 10, ["f_spot"] = 7, ["x_elite"] = 10, ["x_collapse"] = 11, ["f_heavy"] = 9, ["x_hyper"] = 11, ["f_comet"] = 10, ["x_cluster"] = 10, ["x_cash"] = 9, ["x_compound"] = 10 };
        var tree = New(2699);
        foreach (var pair in newZones)
        {
            int i = Ix(pair.Key);
            if (i < 130 || SweepSim.Zone[i] < 0 || !SweepSim.IconAlias.ContainsKey(pair.Key) || !SweepSim.IconOrder.Contains(pair.Key)) Fail("새 칸 데이터 " + pair.Key);
        }
        for (int i = 0; i < SweepSim.NodeCount; i++)
        {
            int fork = tree.ForkOf(i); if (fork < 0) continue;
            foreach (string parent in SweepSim.Nodes[i].par.Concat(new[] { SweepSim.Layout[SweepSim.Nodes[i].id].par }))
            {
                if (parent == "R") continue;
                int p = Ix(parent);
                if (p < 0 || tree.ForkOf(p) == fork && tree.SideOf(p) != tree.SideOf(i)) Fail("반대쪽 부모 " + SweepSim.Nodes[i].id + " → " + parent);
            }
        }
        var eventSim = New(2700); eventSim.S.cash = 1e10; eventSim.S.planets = 4095; eventSim.S.lv[Ix("c_pow")] = 9; eventSim.S.lv[Ix("c_spd")] = 9;
        ReadyParents(eventSim, "c_spin");
        if (!eventSim.Buy(Ix("c_spin")) || !eventSim.Events.Any(e => e.kind == SwEv.ForkChosen && e.k == 0 && e.v == 0)) Fail("첫 구매 갈림 사건");
        var old = new SweepState { version = 35, lv = new int[130] }; old.lv[Ix("c_spin")] = 1;
        SweepSaveValidation.Validate(old, new SweepMeta());
        var moved = new SweepSim(old, new SweepMeta(), 2701);
        if (moved.S.lv.Length != SweepSim.NodeCount || moved.Lv("c_spin") != 1 || moved.Lv("x_compound") != 0 || moved.S.version != 45) Fail("35 → 36 저장 이주");
        var simFx = New(2702); simFx.S.lv[Ix("d_n")] = 1; simFx.S.lv[Ix("n_seed")] = 1;
        int droneCount = simFx.DroneCount, droneDmg = simFx.DroneDmg;
        simFx.S.lv[Ix("x_horde")] = 1; simFx.S.lv[Ix("x_elite")] = 1;
        if (simFx.DroneCount != (int)Math.Ceiling(droneCount * 1.5) || simFx.DroneDmg != droneDmg * 2) Fail("대군 · 정예 효과");
        double novaR = simFx.NovaRingR(0), novaD = simFx.NovaDamageK(0);
        simFx.S.lv[Ix("f_heavy")] = 1; simFx.S.lv[Ix("x_hyper")] = 1;
        if (simFx.NovaRingR(0) != novaR * 2 || simFx.NovaDamageK(0) != novaD * 4) Fail("무거운 별 · 극초신성 효과");
        simFx.S.lv[Ix("f_chainload")] = 1; simFx.StartRun(); simFx.R.next = 5;
        simFx.DebugKill(new Junk { k = SweepSim.Chip, hp = 1, max = 1, x = 480, y = 300 });
        if (simFx.R.next != 0) Fail("연쇄 장전 효과");
        simFx.S.lv[Ix("f_execute")] = 1;
        var weak = new Junk { k = SweepSim.Big, hp = 21, max = 100, x = 480, y = 300 };
        simFx.DebugHit(weak, 1); if (!weak.dead) Fail("처형 효과");
        simFx.S.lv[Ix("x_smite")] = 1; simFx.R.mainHits = 0;
        var tough = new Junk { k = SweepSim.Big, hp = 1000, max = 1000, x = 480, y = 300, fade = 1 };
        simFx.R.junk.Clear(); simFx.R.junk.Add(tough);
        for (int i = 0; i < 10; i++) simFx.DebugFireW(0, 480, 300);
        if (tough.hp > 986 || simFx.R.mainHits != 10) Fail("일격 효과");
        simFx.S.lv[Ix("x_collapse")] = 1; simFx.DebugHole(480, 300); simFx.DebugRelease();
        if (!simFx.R.holding || !simFx.R.collapseRepeat) Fail("연쇄 붕괴 재생성");
        simFx.DebugRelease(); if (simFx.R.collapseRepeat) Fail("연쇄 붕괴 재귀 제한");
        var stars = New(2703); stars.S.lv[Ix("n_seed")] = 1; stars.S.lv[Ix("x_cluster")] = 1; stars.S.lv[Ix("f_comet")] = 1;
        stars.StartRun(); stars.R.novaCd = 0; stars.Tick(0.05, 480, 300, false, false);
        if (stars.R.novas.Count != 4 || stars.R.novas.All(s => s.vx == 0 && s.vy == 0)) Fail("성단 · 별똥 꼬리 효과");
        SweepSim FireSim(bool barrage)
        {
            var s = New(2710); if (barrage) s.S.lv[Ix("x_barrage")] = 1;
            s.StartRun(); s.R.fuel = s.R.max = 100;
            var target = s.R.junk.First(d => !d.dead && d.sig != SweepSim.GateSig);
            s.R.next = 0; s.Tick(0.05, target.x, target.y, true, false);
            return s;
        }
        var normalFire = FireSim(false); var rapidFire = FireSim(true);
        if (normalFire.R.next <= 0 || rapidFire.R.next >= normalFire.R.next) Fail("탄막 공격 간격");
        SweepSim DroneSim(string id)
        {
            var s = New(2711); s.S.lv[Ix("d_n")] = 1; s.S.lv[Ix(id)] = 1; s.StartRun();
            s.R.junk.Clear(); s.R.drones.Clear(); s.R.drones.Add(new Drone { x = 480, y = 310, cd = 0 });
            s.R.fuel = s.R.max = 100;
            return s;
        }
        var swarm = DroneSim("f_swarm");
        var big = new Junk { id = 10001, k = SweepSim.Big, hp = 100, max = 100, x = 480, y = 310, fade = 1, free = true };
        swarm.R.junk.Add(big); swarm.Tick(0.05, 480, 310, false, false);
        if (big.hp >= 100) Fail("벌떼 돌격 큰 잔해 집중");
        var spot = DroneSim("f_spot");
        var mark = new Junk { id = 10002, k = SweepSim.Big, hp = 100, max = 100, x = 480, y = 310, fade = 1, free = true };
        spot.R.junk.Add(mark); spot.DebugHit(mark, 1); int beforeDrone = mark.hp;
        spot.Tick(0.05, 480, 310, false, false);
        if (spot.R.spotTarget != mark || mark.hp >= beforeDrone) Fail("조준 공유 집중");
        double EndMoney(string id, out double interest)
        {
            var s = New(2712); if (id != null) s.S.lv[Ix(id)] = 1;
            if (id == "x_compound") s.S.lv[Ix("e_save")] = 1;
            if (id == "e_save") s.S.lv[Ix("e_save")] = 1;
            s.S.cash = 1000; s.StartRun();
            s.DebugKill(new Junk { id = 10003, k = SweepSim.Big, hp = 1, max = 1, x = 480, y = 310, fade = 1 });
            EndRunNow(s); interest = s.R.interest; return s.S.cash;
        }
        double plainCash = EndMoney(null, out _), bonusCash = EndMoney("x_cash", out _);
        if (bonusCash <= plainCash) Fail("현찰 결산 보너스");
        EndMoney("e_save", out double baseInterest); EndMoney("x_compound", out double compoundInterest);
        if (baseInterest <= 0 || compoundInterest != baseInterest * 2) Fail("복리 이자 두 배");
        Console.WriteLine("   5갈림 양쪽 · 완성 · 사건 · 복제 · 저장 · 새 효과 확인");
    }

    static void NewCrosses()
    {
        string[] ids = { "x_mis_load", "x_har_crit", "x_eclipse", "x_resonance" };
        var sim = New(3900); sim.S.cash = 1e30; sim.S.planets = 4095;
        foreach (string id in ids)
        {
            int i = Ix(id);
            if (i < 190 || sim.State(i) != NodeSt.Locked || sim.CrossReady(i) || string.IsNullOrEmpty(sim.CrossNeed(i)) || sim.ForkOf(i) != -1 || !SweepSim.IconOrder.Contains(id) || !SweepSim.IconOrder.Contains(SweepSim.IconAlias[id])) Fail("교차 기본 " + id);
        }
        if (!sim.CrossReady(Ix("c_pow")) || sim.CrossNeed(Ix("c_pow")) != "") Fail("일반 칸 교차 API");
        sim.S.main = 1; sim.S.lv[Ix("c_spin")] = 1;
        ReadyParents(sim, "x_mis_load");
        if (!sim.CrossReady(Ix("x_mis_load")) || sim.State(Ix("x_mis_load")) != NodeSt.Can) Fail("미사일 조건");
        if (!sim.Buy(Ix("x_mis_load"))) Fail("미사일 교차 구매");
        int missiles = sim.MissileN; sim.S.lv[Ix("x_mis_load")] = 0;
        if (sim.MissileN != missiles - 1) Fail("미사일 추가 한 발");
        sim.S.lv[Ix("c_spin")] = 0; sim.S.lv[Ix("c_crit")] = 1; sim.S.main = 2;
        ReadyParents(sim, "x_har_crit");
        if (!sim.CrossReady(Ix("x_har_crit")) || sim.State(Ix("x_har_crit")) != NodeSt.Can) Fail("작살 조건");
        var harpoon = New(3901); harpoon.S.main = 2; harpoon.S.lv[Ix("x_har_crit")] = 1; harpoon.S.lv[Ix("c_crit")] = SweepSim.Nodes[Ix("c_crit")].max;
        harpoon.StartRun(); harpoon.R.junk.Clear(); harpoon.R.drones.Clear(); harpoon.R.fuel = harpoon.R.max = 999; harpoon.ManualFire = true;
        for (int j = 0; j < 12; j++) harpoon.R.junk.Add(new Junk { id = 9000 + j, k = SweepSim.Big, hp = 100000000, max = 100000000, x = 360 + j * 20, y = 300, free = true, fade = 1 });
        bool extra = false;
        for (int shot = 0; shot < 40; shot++) { harpoon.DebugStrike(360, 300); if (harpoon.HarpoonPath.Count / 2 - 1 > harpoon.HarpoonN) { extra = true; break; } }
        if (!extra) Fail("작살 치명 추가 도약");
        sim.S.main = 0; sim.S.lv[Ix("c_crit")] = 0; sim.S.lv[Ix("n_twin")] = 1; sim.S.lv[Ix("b_pr")] = 1;   // 흡입 쪽 (갈림 2)
        ReadyParents(sim, "x_eclipse");
        if (!sim.CrossReady(Ix("x_eclipse")) || sim.State(Ix("x_eclipse")) != NodeSt.Can) Fail("일식 조건");
        var eclipse = New(3902); eclipse.S.lv[Ix("x_eclipse")] = 1; eclipse.S.lv[Ix("n_seed")] = 1; eclipse.StartRun(); eclipse.R.junk.Clear(); eclipse.R.drones.Clear(); eclipse.R.novaCd = 999; eclipse.R.fuel = eclipse.R.max = 999;
        var target = new Junk { id = 9999, k = SweepSim.Big, hp = 100000, max = 100000, x = 540, y = 300, free = true, fade = 1 }; eclipse.R.junk.Add(target);
        eclipse.R.novas.Add(new NovaStar { x = 480, y = 300, t = 3 }); eclipse.DebugHole(480, 300); eclipse.Tick(0.05, 480, 300, false, false);
        if (target.hp >= target.max || eclipse.R.novas.Count != 0 || eclipse.Events.Count(e => e.kind == SwEv.Eclipse) != 1) Fail("일식 충돌파·사건");
        sim.S.lv[Ix("w_laser")] = 1;
        ReadyParents(sim, "x_resonance");
        if (!sim.CrossReady(Ix("x_resonance")) || sim.State(Ix("x_resonance")) != NodeSt.Can) Fail("공명 조건");
        var resonance = New(3903); resonance.S.lv[Ix("x_resonance")] = 1; resonance.S.lv[Ix("w_laser")] = 1; resonance.StartRun(); resonance.R.junk.Clear(); resonance.R.drones.Clear(); resonance.R.fuel = resonance.R.max = 999;
        var d = new Junk { id = 9998, k = SweepSim.Big, hp = 100000, max = 100000, x = 480, y = 300, free = true, fade = 1 }; resonance.R.junk.Add(d);
        resonance.DebugStrike(480, 300); resonance.DebugFireW(1, 480, 300);
        if (!d.resonating) Fail("광선 공명 1초 명중");
        int before = d.hp; resonance.DebugHit(d, 20);
        if (before - d.hp != 25) Fail("광선 공명 피해 ×1.25");   // 임시값
        var stale = new Junk { id = 9997, k = SweepSim.Big, hp = 100000, max = 100000, x = 480, y = 300, free = true, fade = 1, beamHitAt = 0 };
        resonance.R.junk.Add(stale); resonance.R.t = 2; resonance.DebugFireW(1, 480, 300);
        if (stale.resonating) Fail("광선 공명 1초 제한");
        var old38 = new SweepState { version = 38, lv = new int[190] }; old38.lv[Ix("c_pow")] = 2;
        SweepSaveValidation.Validate(old38, new SweepMeta()); var moved = new SweepSim(old38, new SweepMeta(), 3904);
        if (moved.S.version != 45 || moved.S.lv.Length != SweepSim.NodeCount || moved.Lv("c_pow") != 1 || ids.Any(id => moved.Lv(id) != 0)) Fail("38→40 저장 이주");
        SweepSaveValidation.Validate(moved.S, moved.M);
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
        EndRunNow(s); if (!s.S.dead) Fail("2판 안에 못 잡았는데 GAME OVER 아님");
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
        if (migrated.S.version != 45 || migrated.S.cash != 0 || migrated.S.main != -1) Fail("v34 저장 초기화");
        var saved = New(2); saved.S.cash = 123; saved.M.bestZone = 4;
        var options = new JsonSerializerOptions { IncludeFields = true };
        var loaded = new SweepSim(JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(saved.S, options), options), JsonSerializer.Deserialize<SweepMeta>(JsonSerializer.Serialize(saved.M, options), options), 2);
        SweepSaveValidation.Validate(loaded.S, loaded.M);
        if (loaded.S.cash != 123 || loaded.S.main != 0 || loaded.M.bestZone != 4) Fail("저장 정상");
    }
}
