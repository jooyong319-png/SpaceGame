using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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

    public static int RunAll(int n)
    {
        var sw = Stopwatch.StartNew();
        Console.WriteLine($"🧪 헤드리스 테스트 — 씨앗 {n}");
        Section("1. 봇이 끝까지 간다", () => Bots(n));
        SweepSim.GearEnabled = false;
        SweepSim.VoyageStart = false;                                           // 🚀 아래는 행성을 직접 정해 시험 (항해 출발 끔)
        Section("2. 무작위 손 (퍼징)", () => Fuzz(n));
        Section("3. 밀린 저장 옮기기", Migration);
        Section("4. 행성 관문 · 한도", Zones);
        Section("5. 무한 궤도", Endless);
        Section("6. 파산만 거듭하기 · 다시 불러오기", () => Bankrupts(Math.Max(3, n / 4)));
        Section("7. 무한 궤도 60층", DeepEndless);
        Section("8. 기존 소모품 저장 호환", Consumables);
        Section("9. 복권 칸", Lotto);
        Section("10. 수동 사격", () => Clicks(Math.Max(4, n / 2)));
        Section("11. 트리 배치 — 같은 자리에 칸 둘 금지", TreeLayout);
        Section("12. 행성 특성 — 행성마다 나오나", Traits);
        Section("13. 부품 — 낀 무기 · 배에 맞는 것만", PartFit);
        Section("14. 주포 형태 여섯 — 각성 · 전용 칸", FormsRun);
        Section("14L. 집속 광선 자동 고정 · 열 계승 · 각성", () => LaserChecks.Run(Fail));
        Section("15. 후반 특성 셋 — 매듭 · 반전 · 교정 보상", LateTraits);
        Section("16. 성장 단계 · 각성 간격 · 기록 · 저장 호환", () => ProgressionTests.Run(Fail));
        Section("17. 단순 부품 · 저장 호환 · 성장 유지", SalvageChecks.Run);
        Section("18. 항해 · 재방문 · 보상 · 저장 이관", VoyageChecks.Run);
        Section("19. 무기 C안 — 주포 늘 · 보조 무기 행성마다 · 3개까지", WeaponPlanC);
        Section("20. 부품 손질 — 은퇴 · 합치기 · 계열 · 새 부품 · 문구", PartsChecks.Run);
        Section("21. 손 조작 — 전탄 착탄 지정 · 표식", () => ManualChecks.Run(Fail));
        Section("22. 행성 12 → 15 저장 이관", () => PlanetMigrationChecks.Run(Fail));   // 🪐 11-14
        Section("24. 밸런스 2차 옛 저장 — 케레스 · 정비 0 · 청구서 남은 금액", () => BalMigrationChecks.Run(Fail));   // 🪨 11-15
        Section("25. 떠돌이 상인 — 도착 · 머묾 · 보급 · 맞춤 부품 · 옛 저장", () => ShopChecks.Run(Fail));   // 🧳 11-15
        Section("23. 무한 궤도 구역 — 5층마다 그림 · 특성 · 유지비 이름 · 저장 뒤 같은 구역", () => EndSectorChecks.Run(Fail));   // 🌌 11-14
        SweepSim.GearEnabled = true;
        Section("26. 장비 장착 · 강화 · 합성 · 저장 변환", () => GearChecks.Run(Fail));
        SweepSim.VoyageStart = true;
        Console.WriteLine();
        Console.WriteLine(fails == 0 ? $"✅ 모두 통과 ({sw.Elapsed.TotalSeconds:0}초)" : $"❌ 실패 {fails}건 ({sw.Elapsed.TotalSeconds:0}초)");
        return fails == 0 ? 0 : 1;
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
            if (sim.State(i) == NodeSt.Can && nd.id != "t_main" && !(sim.TileCost(i) > 0 && Finite(sim.TileCost(i)))) { Fail($"{where}: {nd.id} 값 {sim.TileCost(i)}"); break; }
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
                        case 7: sim.ScratchBuy(out _); sim.ScratchClaim(); break;
                        case 8: if (sim.S.shop != null && sim.S.shop.Count > 0) sim.BuyPart(rng.Next(sim.S.shop.Count)); break;
                        case 9: sim.MerchantArrive(); break;                                  // 11-15 새로고침 삭제 → 상인 도착
                        case 10: sim.SetOrbit(rng.Next(SweepSim.Orbits.Length)); break;
                        case 11: if (sim.CanBankrupt && rng.NextDouble() < .3) sim.Bankrupt(); break;
                    }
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

    static void Migration()
    {
        // 09-24 밤 배치(130칸 · 새 칸 12개가 106번에)로 저장된 판을 만든다 → 불러오면 id 기준으로 제자리
        var ids = new[] { "w_orb_e", "w_whip_e", "w_vac_e", "w_mine_e", "w_holo_e", "w_clus_e", "w_mag_e", "w_rail_e", "l_more", "l_luck", "l_free", "l_jack" };
        var old = new[] { "w_rail_a", "x_claw_arm", "x_arm_drone", "x_drone_bh", "x_bh_eco", "x_eco_route", "x_route_claw", "i_claw", "i_drone", "i_bh", "i_eco", "i_route" };
        var want = new Dictionary<string, int>();
        var s = new SweepState(); s.lv = new int[130];
        for (int k = 0; k < 106; k++) s.lv[k] = 0;
        s.lv[Ix("c_pow")] = 5; want["c_pow"] = 5;                     // 앞쪽은 그대로
        int[] eVals = { 3, 2, 1, 3, 0, 2, 0, 1 }, lVals = { 3, 2, 1, 1 }, oVals = { 1, 1, 0, 1, 0, 0, 1, 4, 0, 7, 2, 0 };
        for (int j = 0; j < 8; j++) { s.lv[106 + j] = eVals[j]; want[ids[j]] = ids[j] == "w_clus_e" ? 0 : eVals[j]; }   // 11-05 분열탄은 뺀 칸 — 불러오면 비운다
        for (int j = 0; j < 4; j++) { s.lv[114 + j] = lVals[j]; want[ids[8 + j]] = Math.Min(lVals[j], SweepSim.Nodes[Ix(ids[8 + j])].max); }   // 10-06 복권 단골(3) → 투시경(1) — 최대치로 잘린다
        for (int j = 0; j < 12; j++) { s.lv[118 + j] = oVals[j]; want[old[j]] = Math.Min(oVals[j], SweepSim.Nodes[Ix(old[j])].max); }   // 예전 ∞ 칸은 5단계로 잘린다 (09-26)
        var sim = new SweepSim(s, null, 1);
        foreach (var key in want.Keys.ToList()) if (SweepSim.Retired(Ix(key))) want[key] = 0;   // 뺀 칸(11-07 투시경 등)은 불러오면 비운다
        foreach (var kv in want) if (sim.Lv(kv.Key) != kv.Value) Fail($"옮기기: {kv.Key} = {sim.Lv(kv.Key)} (기대 {kv.Value})");
        if (sim.S.layout != 2) Fail($"옮기기: layout {sim.S.layout}");
        // 한 번 옮긴 판은 다시 옮기지 않는다
        var again = new SweepSim(sim.S, sim.M, 1);
        foreach (var kv in want) if (again.Lv(kv.Key) != kv.Value) Fail($"두 번째 불러오기: {kv.Key} = {again.Lv(kv.Key)}");
        // 옛 118칸 판 — 뒤에 붙기만
        var s118 = new SweepState(); s118.lv = new int[118]; s118.lv[Ix("i_bh")] = 9;
        var sim118 = new SweepSim(s118, null, 1);
        if (sim118.Lv("i_bh") != 5 || sim118.Lv("w_orb_e") != 0) Fail($"118칸 판: i_bh {sim118.Lv("i_bh")} · w_orb_e {sim118.Lv("w_orb_e")}");
        // 10-08 옛 134칸 판 (와일드 별 · 한 장 더 칸이 생기기 전) — 뒤에 붙기만 · 앞 칸 그대로
        var s134 = new SweepState(); s134.lv = new int[134]; s134.lv[Ix("l_jack")] = 1; s134.lv[Ix("c_pow")] = 3;
        var sim134 = new SweepSim(s134, null, 1);
        if (sim134.S.lv.Length != SweepSim.NodeCount || sim134.Lv("l_jack") != 1 || sim134.Lv("c_pow") != 3 || sim134.Lv("l_wild") != 0 || sim134.Lv("l_again") != 0)
            Fail($"134칸 판: 길이 {sim134.S.lv.Length} · l_jack {sim134.Lv("l_jack")} · c_pow {sim134.Lv("c_pow")} · l_wild {sim134.Lv("l_wild")}");
        // 11-09 주식을 코드째 뺀 뒤 — 옛 저장의 주식 · 레버리지는 켤 때 돈으로 (종목마다 내림 · 두 번 주지 않음)
        var sOld = new SweepState(); sOld.market = new MarketState { seed = 7 };
        for (int i = 0; i < 8; i++) sOld.market.st.Add(new StockState { price = 50.5 + i, shares = 10.3 + i, cost = 500 + i });
        sOld.sdOn = true; sOld.sdStock = 2; sOld.sdSide = 1; sOld.sdP0 = 50.5; sOld.sdStake = 1000; sOld.cash = 7;
        double wantRefund = 0; for (int i = 0; i < 8; i++) wantRefund += Math.Floor((10.3 + i) * (50.5 + i));
        wantRefund += Math.Max(0, Math.Floor(1000 + 1000 * ((52.5 / 50.5) - 1) / (2 * Math.Max(0.005, Market.Defs[2].vol))));
        var simOld = new SweepSim(sOld, null, 1); simOld.CloseStocks(); double got1 = simOld.S.cash - 7; simOld.CloseStocks(); double got2 = simOld.S.cash - 7 - got1;
        if (Math.Abs(got1 - wantRefund) > 0.5 || got2 != 0 || simOld.S.sdOn) Fail($"옛 주식 환급: {got1} (기대 {wantRefund}) · 두 번째 {got2} · 레버리지 {simOld.S.sdOn}");
        Console.WriteLine("   130칸 · 118칸 · 134칸 · 두 번 불러오기 · 옛 주식 환급");
    }

    // 사람처럼 — 지금 열린 구역까지에서 살 수 있는 가장 싼 칸 (레벨 상관없이 · 행성 항로는 빼고)
    static bool BuyCheapest(SweepSim sim, int zmax)
    {
        int best = -1; double bc = double.MaxValue;
        for (int i = 0; i < SweepSim.NodeCount; i++)
            if (SweepSim.Zone[i] <= zmax && !SweepSim.Nodes[i].id.StartsWith("p_") && sim.State(i) == NodeSt.Can && sim.TileCost(i) < bc) { bc = sim.TileCost(i); best = i; }
        return best >= 0 && sim.BuyTile(best);
    }

    static void Zones()
    {
        // 🛰 09-26 — 항로는 돈으로 못 산다 · 관문을 부숴야 열린다 · 행성 한도 너머는 못 찍는다
        var sim = new SweepSim(null, null, 5); var rng = new Random(5);
        int moon = Ix("p_moon");
        sim.S.cash = 1e12; sim.S.keys = 999;
        if (sim.State(moon) == NodeSt.Can) Fail("돈이 있어도 달 항로를 살 수 있음 (관문을 부숴야 한다)");
        for (int guard = 0; guard < 4000; guard++) if (!BuyCheapest(sim, 0)) break;
        for (int i = 0; i < SweepSim.NodeCount; i++)
            if (SweepSim.Tiles(i) > 1 && sim.S.lv[i] > SweepSim.TileLv(i, Math.Min(SweepSim.Tiles(i), sim.TileCap))) { Fail($"{SweepSim.Nodes[i].id} 가 지구 한도({sim.TileCap}칸)를 넘음"); break; }
        if (sim.Open(1)) Fail("관문을 안 부쉈는데 달이 열림");
        // 관문 — 한 판 안에 못 부수면 다음 판엔 다시 가득 (09-26)
        sim.SetOrbit(0); sim.StartRun();
        { var sg = sim.GateJunk; if (sg == null) Fail("방어막 관문이 안 보임 (11-19 지구 관문은 할부 1차 전엔 방어막)"); else { int hp0 = sg.hp; sim.DebugHit(sg, 999999); sim.DebugBlast(sg.x, sg.y); sg.hp = 0; sim.DebugKill(sg); if (sim.GateJunk == null || sim.GateJunk.hp != hp0 || sim.Open(1)) Fail("방어막 관문이 깨짐 (피해 · 폭발 · 바로 부수기 모두 막아야)"); } }
        while (sim.R != null && !sim.R.over) sim.Tick(0.1, 480, 300, false, false);
        sim.S.bill = Math.Max(sim.S.bill, sim.GateBill); sim.SetOrbit(0); sim.StartRun();
        var g = sim.GateJunk; if (g == null) { Fail("지구 판에 관문이 없음"); return; }
        g.hp = g.max / 2; EndRunNow(sim);
        sim.StartRun(); g = sim.GateJunk;
        if (g == null || g.hp != g.max) Fail("못 부순 관문이 다음 판에 가득 차지 않음"); EndRunNow(sim);
        // 관문을 차례로 부수면 끝까지 열린다
        for (int z = 0; z + 1 < SweepSim.OrbitOrder.Length; z++)
        {
            if (sim.Frontier > z) { if (!sim.Open(SweepSim.OrbitOrder[z + 1])) { Fail($"{SweepSim.Orbits[SweepSim.OrbitOrder[z + 1]].name} 가 안 열림"); break; } continue; }   // 🧾 11-19 방어막이 없어 한 판에 다음 관문까지 깰 수 있다
            sim.S.expeditionWork[sim.Frontier] = SweepSim.ExpeditionQuota[sim.Frontier];
            sim.SetOrbit(SweepSim.OrbitOrder[sim.Frontier]); sim.StartRun();
            if (sim.GateMulti)
            {   // 👾 11-10 관문 셋 — 하나만 깨고 판을 끝내면 다음 판엔 둘만 · 깬 기록은 남는다
                int n0 = 0; foreach (var q in sim.R.junk) if (q.sig == SweepSim.GateSig && !q.dead) n0++;
                if (n0 != 3) Fail($"{SweepSim.ZoneName[sim.Frontier]} 관문이 셋이 아님 ({n0})");
                sim.DebugBreakGate(); EndRunNow(sim); sim.StartRun();
                int n1 = 0; foreach (var q in sim.R.junk) if (q.sig == SweepSim.GateSig && !q.dead) n1++;
                { var far = sim.GateOf(2); if (far != null && sim.GateNear(far.x, far.y) != far) Fail("관문 셋 — 조준점 가까운 관문을 못 찾음"); }   // 집중 파쇄가 첫 관문만 보던 것 (GPT)
                if (n1 != 2 || sim.GateDownCount != 1) Fail($"{SweepSim.ZoneName[sim.Frontier]} 깬 관문이 다음 판에 남지 않음 (남은 {n1} · 깬 {sim.GateDownCount})");
            }
            if (!sim.DebugBreakGate()) { Fail($"{SweepSim.ZoneName[sim.Frontier]} 판에 관문이 없음"); break; }
            for (int gateGuard=0; gateGuard<3 && sim.Frontier == z && sim.DebugBreakGate(); gateGuard++) { }                                    // 관문 셋이면 남은 것도
            EndRunNow(sim);
            int next = SweepSim.OrbitOrder[z + 1];
            if (!sim.Open(next)) { Fail($"관문을 부쉈는데 {SweepSim.Orbits[next].name} 가 안 열림"); break; }
            Check(sim, "관문 " + z);
        }
        if (sim.HasGate) Fail("카이퍼 벨트에도 관문이 있음");
        if (sim.S.keys < 999) Fail("관문 보상 열쇠가 안 늘어남");
        Console.WriteLine($"   관문 {SweepSim.OrbitOrder.Length - 1}개 → 열린 곳 {SweepSim.ZoneName[sim.ZoneOpen]} · 지구 한도 3칸 · 못 부수면 다시 가득");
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
        // 🕳 11-10 심연 관문 — 5층마다 관문 셋 · 하나 깨면 다음 세트로 이어짐 · 셋 다 깨면 코어 +2 · 유지비 한 번 면제
        while (sim.M.depth % 5 != 0) { sim.StartRun(); EndRunNow(sim); }
        sim.StartRun();
        int n0 = 0; foreach (var q in sim.R.junk) if (q.sig == SweepSim.GateSig && !q.dead) n0++;
        if (!sim.AbyssRun || n0 != 3) Fail($"심연 관문 판인데 관문 셋이 아님 (판 {sim.AbyssRun} · {n0})");
        sim.DebugBreakGate(); EndRunNow(sim);
        if (sim.M.abyssDown == 0) Fail("심연 관문 하나 깬 기록이 안 남음");
        while (sim.M.depth % 5 != 0) { sim.StartRun(); if (sim.AbyssRun) Fail("5층이 아닌데 심연 관문 판"); EndRunNow(sim); }
        sim.StartRun(); int k0 = sim.S.keys, a0 = sim.M.abyssN;
        int n1 = 0; foreach (var q in sim.R.junk) if (q.sig == SweepSim.GateSig && !q.dead) n1++;
        if (n1 != 2) Fail($"못 깬 심연 세트가 이어지지 않음 (남은 {n1})");
        while (sim.DebugBreakGate()) { }
        if (sim.M.abyssN != a0 + 1 || sim.S.keys < k0 + 2 || !sim.S.endWaive) Fail($"심연 관문 돌파 보상 안 됨 (세트 {sim.M.abyssN} · 코어 +{sim.S.keys - k0} · 면제 {sim.S.endWaive})");
        EndRunNow(sim);
        for (int i = 0; i < 4 && sim.S.endWaive; i++) { sim.StartRun(); double c0 = sim.S.cash; var R = sim.R; R.fuel = 0; long t = 0; while (!R.over && ++t < 20000) { sim.Tick(0.05, 480, 300, false, false); while (sim.Events.Count > 0) sim.Events.Dequeue(); } if (!sim.S.endWaive && sim.S.cash < c0 - 0.5 && sim.R.Earned <= 0) Fail("유지비 면제인데 돈이 나감"); }
        if (sim.S.endWaive) Fail("유지비 면제가 안 쓰임");
        if (sim.S.endFail || !sim.M.endless) Fail("면제 뒤 무한 궤도가 끝남");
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
                for (int k = 0; k < 100; k++) BuyCheapest(sim, sim.ZoneOpen);
                while (sim.S.bill < 3 && sim.PayBill()) { }
                PlayRun(sim, rng, false);
                var ups = (int[])sim.M.up.Clone(); double cr0 = sim.M.credit;
                if (!sim.CanBankrupt) { sim.S.bill = Math.Max(sim.S.bill, 3); }
                if (!sim.Bankrupt()) { Fail($"씨앗 {seed} 회사 {c}: 파산 안 됨"); break; }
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
    {   // 11-15 진열은 보급 · 맞춤 부품으로 바뀜 — 옛 저장 진열(복권 묶음 · 감정 할인권)도 그대로 살 수 있어야 한다
        var sim = new SweepSim(null, null, 33);
        sim.S.cash = 1e9; sim.S.keys = 9;
        sim.MerchantArrive();
        double fuel0 = sim.FuelMax;
        sim.S.shop.Clear(); for (int i = 0; i < 4; i++) sim.S.shop.Add(SweepSim.Cons0 + i); sim.S.shopDone = 0;
        int sc0 = sim.S.freeTix;
        for (int i = 0; i < 4; i++) if (!sim.BuyPart(i)) Fail($"소모품 {i} 못 삼");
        if (sim.BuyPart(0)) Fail("같은 칸을 두 번 삼");
        if (sim.S.nFuel != 10 || sim.S.nDmg != 30 || sim.S.nVal != 15) Fail($"소모품 쌓임: 연료 {sim.S.nFuel} 화력 {sim.S.nDmg} 값 {sim.S.nVal}");
        if (sim.S.freeTix != sc0 + 3) Fail($"복권 묶음: {sc0} → {sim.S.freeTix}");
        double dmgOff = sim.DmgMul, valOff = sim.ValMult;
        sim.StartRun();
        if (Math.Abs(sim.R.max - (fuel0 + 10)) > 1e-6) Fail($"연료 캔: 판 연료 {sim.R.max} (기대 {fuel0 + 10})");
        if (!(sim.DmgMul > dmgOff * 1.29)) Fail($"과부하 탄창: 화력 {dmgOff} → {sim.DmgMul}");
        if (!(sim.ValMult > valOff * 1.14)) Fail($"감정 할인권: 값 {valOff} → {sim.ValMult}");
        EndRunNow(sim); // Consume the run without an unbounded fixed-cursor loop.
        if (sim.S.nFuel != 0 || sim.S.nDmg != 0 || sim.S.nVal != 0) Fail("소모품이 판 뒤에도 남음");
        sim.StartRun();
        if (Math.Abs(sim.R.max - fuel0) > 1e-6) Fail($"다음 판에도 연료 캔이 먹음 {sim.R.max}");
        Console.WriteLine("   연료 캔 · 복권 묶음(옛 진열) · 과부하 탄창 +30% · 감정 할인권(옛 진열) · 한 칸 한 번");
    }

    // 13 — 11-07 사장님 「주무기 관련 아이템이 내가 낀 무기가 아닌 게 많이 나온다」
    static void PartFit()
    {
        var sim = new SweepSim(null, null, 41); sim.S.cash = 1e12;
        int bad = 0, seen = 0;
        for (int t = 0; t < 600; t++)
        {
            sim.DebugRollOffer(); sim.MerchantArrive();
            var all = new List<int>(sim.S.offer); all.AddRange(sim.S.shop);
            foreach (var id in all)
            {
                if (id < 0 || id >= Parts.Defs.Length) continue; seen++;
                foreach (var k in Parts.Defs[id].k) if (k == "charge" || k == "holo" || k == "whip" || k == "shockp" || k == "frost" || k == "drone" || k == "hole" || k == "blast" || k == "spread" || k == "fee0") { bad++; break; }
            }
        }
        Console.WriteLine($"   기본 배 · 집게 빔만 — 부품 {seen}장 중 안 맞는 것 {bad}");
        if (bad > 0) Fail($"낀 무기와 상관없는 부품 {bad}장");
        if (seen < 1000) Fail($"부품이 너무 적게 나옴 {seen}");
        // 🛒 11-07 가게 — 초반엔 싼 등급 위주 · 후반엔 비싼 등급 위주
        double Avg(int rank) { sim.S.planets = 0; for (int r = 0; r <= rank; r++) sim.S.planets |= 1 << SweepSim.OrbitOrder[r]; double sum = 0; int c = 0; for (int t = 0; t < 400; t++) { sim.S.runs++; sim.MerchantArrive(); foreach (var id in sim.S.shop) if (id >= 0 && id < Parts.Defs.Length) { sum += Parts.Defs[id].rar; c++; } } return c > 0 ? sum / c : 0; }
        double a0 = Avg(0), a1 = Avg(3), a2 = Avg(8), a3 = Avg(13);   // 11-15 옛 장 0 · 3 · 6 · 10 = 진열 상한 일반 · 희귀 · 영웅 · 전설 · 11-19 할부 6장 뒤엔 최전선 행성 순위 (RouteBill)
        Console.WriteLine($"   가게 진열 등급 평균 — 행성 순위 1~3 {a0:0.00} · 4~6 {a1:0.00} · 7~9 {a2:0.00} · 10~12 {a3:0.00} (0 일반 ~ 3 전설)");
        if (!(a0 < a1 && a1 < a2 && a2 < a3)) Fail("가게 등급이 단계마다 오르지 않음");
    }
    // 14 — 11-08 주포 형태 여섯: 전용 칸 · 후기 칸을 다 산 채로 40초 · 오류 없이 · 각성이 나가는지
    static void FormsRun()
    {
        var line = new List<string>();
        string[] keys = { null, null, "fh", "ft", "fm", "ff", "fc", "fl" };
        for (int ship = 2; ship <= 7; ship++)
        {
            var sim = new SweepSim(null, null, 300 + ship);
            sim.S.planets = 31; sim.S.orbit = 4; sim.S.cash = 1e9;
            foreach (var id in new[] { "w_hub", "t_main", SweepSim.FormNode[ship], keys[ship] + "_a", keys[ship] + "_b", keys[ship] + "_c", keys[ship] + "_x", "m3_gate", "m3_twin", "m3_heat", "m3_awk", "m3_core", "mg_push", "mg_mark", "mg_chill", "mg_link", "mg_crush", "mg_ember", "mg_gold", "mg_shard", "mg_arc", "mg_collapse", "mg_omen", "mg_echo", "mg_core" })
                sim.S.lv[Ix(id)] = SweepSim.Nodes[Ix(id)].max;
            if (sim.Ship != ship) Fail($"형태 {ship} — Ship {sim.Ship}");
            sim.StartRun(); sim.R.fuel = sim.R.max = 40;
            int awk = 0; var rng = new Random(ship); double ax = 480, ay = 300;
            for (int t = 0; t < 800 && !sim.R.over; t++)
            {
                if (t % 6 == 0 && sim.R.junk.Count > 0) { var j = sim.R.junk[rng.Next(sim.R.junk.Count)]; if (!j.dead) { ax = j.x; ay = j.y; } }
                sim.Tick(0.05, ax, ay, true, true);
                while (sim.Events.Count > 0) { var e = sim.Events.Dequeue(); if (e.kind == SwEv.Pop && e.text != null && e.text.StartsWith("각성 · ")) awk++; }
            }
            line.Add($"{SweepSim.Ships[ship].weapon} 부숨 {sim.R.broke} · 각성 {awk}");
            if (awk == 0) Fail($"{SweepSim.Ships[ship].weapon}: 각성이 한 번도 안 나감");
            if (sim.R.broke < 20) Fail($"{SweepSim.Ships[ship].weapon}: 부순 게 너무 적음 {sim.R.broke}");
        }
        Console.WriteLine("   " + string.Join(" · ", line));
    }
    // 19 — 11-13 C안: 주포(t_main)는 늘 보유 · 형태는 하나 · 보조 무기는 행성마다 하나씩 열리고 3개까지 · 두 갈래 잠금 없음
    static void WeaponPlanC()
    {
        string[] wpn = { "w_orb", "w_whip", "w_mine", "w_vac", "w_holo", "w_mag", "w_rail" };   // 화성 · 소행성대 · 케레스 · 목성 · 토성 · 천왕성 · 해왕성 (11-18 C)
        int Planets(int rank) { int p = 0; for (int k = 0; k <= rank; k++) p |= 1 << SweepSim.OrbitOrder[k]; return p; }
        var sim = new SweepSim(null, null, 41);
        if (sim.Lv("t_main") != 1 || !sim.MainChosen) Fail($"새 회사: t_main {sim.Lv("t_main")}");
        if (sim.BranchOpen || sim.PickGeneral()) Fail("새 회사: 강화 방향 고르기가 남아 있음");
        for (int r = 1; r <= SweepSim.RankOf(SweepSim.ONeptune); r++)   // 11-14 행성 15 — 무기는 제 행성 순위에서 (강화 · 각성 · 특화는 옛 순위 +1 · +3 · +4 를 새 순위로)
        {
            var s = new SweepState(); s.planets = Planets(r); s.cash = 1e15;
            var t = new SweepSim(s, null, 40 + r);
            for (int w = 0; w < wpn.Length; w++)
            {
                int i = Ix(wpn[w]); bool open = !t.ProgressionLocked(i);
                int wz = new[] { 2, 3, 4, 5, 7, 9, 10 }[w];   // 11-18 C 앞 셋 한 칸씩 (포격 화성 · 채찍 소행성대 · 기뢰 케레스 · 형태 21분 뒤 24 · 26 · 32분) · 행성마다 하나 · 3개까지 C안은 그대로 (전 NewRankOf(w + 1))
                if (open != (wz <= r)) Fail($"순위 {r}: {wpn[w]} 해금 {open} (기대 {wz <= r})");
                if (SweepSim.Zone[i] != wz) Fail($"{wpn[w]} 구역 {SweepSim.Zone[i]} (기대 {wz})");
                foreach (var (suf, dz) in new[] { ("_u", 1), ("_a", 3), ("_e", 4) }) { int u = Ix(wpn[w] + suf), ez = SweepSim.NewRankOf(Math.Min(SweepSim.OldPlanetCount - 1, w + 1 + dz)); if (SweepSim.Zone[u] != ez) Fail($"{wpn[w] + suf} 구역 {SweepSim.Zone[u]} (기대 {ez})"); }
            }
            if (t.WeaponMax > 3) Fail($"순위 {r}: 무기 상한 {t.WeaponMax}");
        }
        {   // 🌌 11-18 특수 칸 3 — 일반 칸 3 과 따로 · 천왕성 · 카이퍼 · 계면에서 무기와 같이 열림 · 성간에서 자동 각성 · 판에서 셋 다 피해를 냄
            int[] sz = { 9, 11, 13 };
            for (int k = 0; k < 3; k++) { int i = Ix(SweepSim.StrangeNode[k]); if (SweepSim.Zone[i] != sz[k]) Fail($"{SweepSim.StrangeNode[k]} 구역 {SweepSim.Zone[i]} (기대 {sz[k]})"); if (SweepSim.IsWeaponNode(SweepSim.StrangeNode[k])) Fail("특수 무기가 일반 칸으로 셈"); }
            var s = new SweepState(); s.planets = Planets(SweepSim.LastRank - 1); s.cash = 1e30;
            var t = new SweepSim(s, null, 52);
            if (t.StrangeMax != 3 || t.StrangeAwk) Fail($"계면: 특수 칸 {t.StrangeMax} · 각성 {t.StrangeAwk}");
            int got = 0; foreach (var w in wpn) { int i = Ix(w); if (t.State(i) == NodeSt.Can && t.BuyTile(i)) got++; }
            foreach (var w in SweepSim.StrangeNode) { int i = Ix(w); if (t.State(i) != NodeSt.Can || !t.BuyTile(i)) Fail($"일반 칸이 차도 {w} 구매 가능해야 함 ({t.State(i)})"); }
            if (got != 3 || t.OwnedWeapons != 3 || !t.WeaponFull || t.OwnedStrange != 3) Fail($"일반 {got}/{t.OwnedWeapons} · 특수 {t.OwnedStrange}");
            var s2 = new SweepState(); s2.planets = Planets(2); var t2 = new SweepSim(s2, null, 53);
            if (t2.StrangeMax != 0 || !t2.ProgressionLocked(Ix("w_worm"))) Fail("화성에서 특수 칸이 열림");
            t.R.over = true; t.StartRun(); var R = t.R; long ticks = 0; double ax = 480, ay = 300; var seen = new bool[3];
            while (!R.over && ++ticks < 6000) { R.fuel = Math.Max(R.fuel, 5); t.Tick(0.05, ax, ay, true, false); while (t.Events.Count > 0) { var e = t.Events.Dequeue(); if (e.kind == SwEv.Worm) seen[0] = true; if (e.kind == SwEv.Stop) seen[1] = true; if (e.kind == SwEv.Nova) seen[2] = true; } if (ticks % 40 == 0) { ax = 300 + (ticks * 7) % 360; ay = 220 + (ticks * 3) % 160; } }
            for (int k = 0; k < 3; k++) if (!seen[k] || R.dmgBy[SweepSim.DmgWorm + k] <= 0) Fail($"특수 무기 {SweepSim.StrangeNode[k]} 사건 {seen[k]} · 피해 {R.dmgBy[SweepSim.DmgWorm + k]:0}");
            Console.WriteLine($"   특수 칸 — 구역 9 · 11 · 13 · 일반 3 + 특수 3 · 300초 피해 웜홀 {R.dmgBy[SweepSim.DmgWorm]:0.#e+0} · 정지장 {R.dmgBy[SweepSim.DmgStop]:0.#e+0} · 초신성 {R.dmgBy[SweepSim.DmgNova]:0.#e+0} · 주포 {R.dmgBy[0]:0.#e+0}");
        }
        {   // 형태와 보조 무기를 함께 · 형태는 하나 · 무기는 3개까지
            var s = new SweepState(); s.planets = Planets(7); s.cash = 1e15;
            var t = new SweepSim(s, null, 50);
            int f = Ix("f_tesla"), f2 = Ix("f_frost");
            if (t.State(f) != NodeSt.Can) Fail($"형태 칸 상태 {t.State(f)}");
            t.BuyTile(f);
            if (!t.FormChosen || t.State(f2) != NodeSt.Locked || !t.TreeLocked(f2)) Fail($"형태 하나 규칙: {t.FormChosen} · {t.State(f2)}");
            int got = 0; foreach (var w in wpn) { int i = Ix(w); if (t.State(i) == NodeSt.Can && t.BuyTile(i)) got++; }
            if (got != 3 || t.OwnedWeapons != 3 || !t.WeaponFull) Fail($"무기 3개까지: 산 것 {got} · 보유 {t.OwnedWeapons}");
            foreach (var id in new[] { "m2_pow", "ft_a", "m3_gate" }) { var st = t.State(Ix(id)); if (st == NodeSt.Hidden || st == NodeSt.Locked && t.TreeLocked(Ix(id))) Fail($"무기를 산 뒤 {id} 상태 {st}"); }
        }
        {   // 옛 저장 — 보조 무기 길(genPick): 무기는 그대로 · 주포도 자람 · 형태는 나중에 고름
            var s = new SweepState(); s.planets = Planets(3); s.genPick = true; s.lv = new int[SweepSim.NodeCount];
            s.lv[Ix("w_hub")] = 1; s.lv[Ix("w_orb")] = 1; s.lv[Ix("w_whip")] = 1; s.lv[Ix("w_orb_u")] = 2; s.cash = 1e12;
            var t = new SweepSim(s, null, 51);
            if (t.Lv("t_main") != 1 || t.Lv("w_orb") != 1 || t.Lv("w_whip") != 1 || t.Lv("w_orb_u") != 2 || t.FormChosen) Fail($"옛 보조 무기 저장: t_main {t.Lv("t_main")} · w_orb {t.Lv("w_orb")} · 형태 {t.FormChosen}");
            if (t.State(Ix("f_harpoon")) != NodeSt.Can || t.State(Ix("m2_pow")) == NodeSt.Hidden) Fail($"옛 보조 무기 저장: 형태 {t.State(Ix("f_harpoon"))} · m2_pow {t.State(Ix("m2_pow"))}");
        }
        {   // 옛 저장 — 주포 특화(t_main + 형태): 그대로 · 이제 보조 무기도 열림
            var s = new SweepState(); s.planets = Planets(3); s.lv = new int[SweepSim.NodeCount];
            s.lv[Ix("w_hub")] = 1; s.lv[Ix("t_main")] = 1; s.lv[Ix("f_missile")] = 1; s.lv[Ix("m2_pow")] = 2; s.cash = 1e12;
            var t = new SweepSim(s, null, 52);
            if (t.Lv("t_main") != 1 || t.FormShip != 4 || t.Lv("m2_pow") != 2) Fail($"옛 주포 저장: 형태 {t.FormShip} · m2_pow {t.Lv("m2_pow")}");
            if (t.State(Ix("w_orb")) != NodeSt.Can || t.TreeLocked(Ix("w_orb"))) Fail($"옛 주포 저장: 궤도 포격 {t.State(Ix("w_orb"))}");
        }
        Console.WriteLine("   t_main 늘 보유 · 순위 1~7 행성마다 무기 하나 · 형태 하나 + 무기 3개 · 옛 저장 두 갈래 모두 유지");
    }
    // 9 — 복권 칸
    // 🌳 트리 배치 — 한 자리에 칸이 둘이면 「같은 곳을 두 번 눌러야」 한다 (09-25 사장님 · 26곳이 겹쳐 있었다)
    static void TreeLayout()
    {
        var seen = new Dictionary<(int, int), string>(); int tiles = 0;
        for (int i = 0; i < SweepSim.NodeCount; i++)
        {
            var id = SweepSim.Nodes[i].id;
            if (!SweepSim.Layout.TryGetValue(id, out var pl)) { Fail($"{id} 자리가 없다"); continue; }
            if (pl.par != "R")
            {
                int pix = -1; for (int q = 0; q < SweepSim.NodeCount; q++) if (SweepSim.Nodes[q].id == pl.par) pix = q;
                if (pix < 0) { Fail($"{id} 부모 {pl.par} 없음"); continue; }
                int T = SweepSim.Tiles(pix);
                if (pl.tile < 1 || pl.tile > T) Fail($"{id} 부모 {pl.par} 칸 {pl.tile} / {T}");
            }
            int n = SweepSim.Tiles(i);
            if (n > 1 && pl.dx == 0 && pl.dy == 0) Fail($"{id} 칸 {n}개가 한 자리 (dx · dy 0)");
            for (int j = 1; j <= n; j++)
            {
                var c = (pl.x + pl.dx * (j - 1), pl.y + pl.dy * (j - 1)); tiles++;
                if (seen.TryGetValue(c, out var other))
                {   // 🔫 11-13 C안 — 주포 칸 · 보조 무기 칸이 함께 보이니 겹치면 안 됨. 형태 전용끼리(다른 형태)만 한쪽만 보여 같은 자리 허용 · t_main 은 그리지 않음
                    var oid = other.Split(" #")[0];
                    bool ok = id == "t_main" || oid == "t_main" || SweepSim.Retired(SweepSim.NodeAt(id)) || SweepSim.Retired(SweepSim.NodeAt(oid))
                           || SweepSim.FormOf(id) != null && SweepSim.FormOf(oid) != null && SweepSim.FormOf(id) != SweepSim.FormOf(oid);
                    if (!ok) Fail($"{c} 에 {other} 와 {id} #{j} 가 겹침");
                }
                else seen[c] = id + " #" + j;
            }
        }
        // 선이 남의 칸을 가로지르면 그 칸 뒤에 이어진 것처럼 보인다 — 부모 칸 → 자식 칸 직선이 다른 칸 한가운데를 지나는 곳을 센다
        var cellOf = new Dictionary<(string, int), (int, int)>();
        for (int i = 0; i < SweepSim.NodeCount; i++) { var id2 = SweepSim.Nodes[i].id; if (!SweepSim.Layout.TryGetValue(id2, out var pl2)) continue; for (int j = 1; j <= SweepSim.Tiles(i); j++) cellOf[(id2, j)] = (pl2.x + pl2.dx * (j - 1), pl2.y + pl2.dy * (j - 1)); }   // 11-08 겹침 허용 칸도 (seen 엔 하나만 남는다)
        int cross = 0;
        for (int i = 0; i < SweepSim.NodeCount; i++)
        {
            var nd = SweepSim.Nodes[i]; var pl = SweepSim.Layout[nd.id];
            var ends = new List<(int, int)>();
            if (pl.par != "R") ends.Add(cellOf[(pl.par, pl.tile)]);
            foreach (var p in nd.par) if (p != pl.par && cellOf.ContainsKey((p, 1))) ends.Add(cellOf[(p, 1)]);
            var me = cellOf[(nd.id, 1)];
            foreach (var a0 in ends)
                foreach (var kv in seen)
                {
                    var c = kv.Key; if (c == a0 || c == me) continue;
                    double ax = a0.Item1, ay = a0.Item2, bx = me.Item1, by = me.Item2, L2 = (bx - ax) * (bx - ax) + (by - ay) * (by - ay);
                    double t = ((c.Item1 - ax) * (bx - ax) + (c.Item2 - ay) * (by - ay)) / L2; if (t <= 0 || t >= 1) continue;
                    double dx = ax + t * (bx - ax) - c.Item1, dy = ay + t * (by - ay) - c.Item2;
                    if (dx * dx + dy * dy < 0.3 * 0.3) cross++;                                   // 모양 문제 — 세기만 (✕ 연결 칸의 긴 선이 대부분)
                }
        }
        Console.WriteLine($"   칸 {tiles}개 · 자리 {seen.Count}곳 · ⚠ 선이 남의 칸 위를 지나는 곳 {cross} (실패 아님)");
    }

    static void Lotto()
    {   // 🎟 10-06 개편 — 장수 제한 없음 · 장마다 표값 ×1.3 · 공짜 표는 값이 안 오른다 · 9칸 · 1~8등
        var sim = new SweepSim(null, null, 44);
        sim.S.cash = 1e9;
        if (sim.ScratchLeft != 0) Fail($"처음 공짜 표 {sim.ScratchLeft}장");
        // 🎟 11-07 사장님 「공짜 복권만」 — 돈 내고는 못 산다
        if (sim.ScratchBuy(out _) != null) Fail("공짜 표 없이 샀다");
        sim.S.lv[Ix("l_free")] = 1;
        if (sim.ScratchLeft != 2 || sim.ScratchCost != 0) Fail($"첫 두 장 공짜: {sim.ScratchLeft} {sim.ScratchCost}");
        for (int i = 0; i < 2; i++) { var g = sim.ScratchBuy(out _); if (g == null || g.Length != 9) Fail("9칸이 아님"); sim.ScratchClaim(); }
        if (sim.ScratchBuy(out _) != null) Fail("셋째 장을 돈 내고 샀다");
        sim.S.freeTix = 2; if (sim.ScratchCost != 0) Fail("공짜 표"); int l0 = sim.ScratchLeft; sim.ScratchBuy(out _); sim.ScratchClaim(); if (sim.S.freeTix != 1 || sim.ScratchLeft != l0 - 1) Fail($"공짜 표 쓰기 {sim.S.freeTix} {sim.ScratchLeft}");
        // 9칸 — 당첨이면 그 그림이 셋, 다른 그림은 둘까지 · 꽝이면 셋인 그림 없음
        var s4 = new SweepSim(null, null, 47); s4.S.cash = 1e15;
        for (int i = 0; i < 3000; i++) { s4.S.runs = i; s4.S.freeTix = 1; var g = s4.ScratchBuy(out int w); var c = new int[8]; foreach (var x in g) c[x]++; for (int k = 0; k < 8; k++) if (c[k] >= 3 && k != w || k == w && c[k] != 3) { Fail($"칸 짜임: 등수 {w} · {string.Join(",", c)}"); break; } s4.ScratchClaim(); }
        // ★ 와일드 별 — 약 8% · 당첨이면 그림 둘 + 별 · 꽝이면 별이 있어도 같은 그림 둘이 없다 (별이 뜻밖의 당첨을 만들지 않게)
        var s5 = new SweepSim(null, null, 48); s5.S.cash = 1e15; s5.S.lv[Ix("l_wild")] = 1; int starN = 0;
        for (int i = 0; i < 5000; i++)
        {
            s5.S.runs = i; s5.S.freeTix = 1; var g = s5.ScratchBuy(out int w); var c = new int[8]; int st = 0; foreach (var x in g) { if (x == SweepSim.ScratchStar) st++; else c[x]++; }
            if (st > 0) { starN++; for (int k = 0; k < 8; k++) if (k != w && c[k] + st >= 3) { Fail($"별이 뜻밖의 당첨: 등수 {w} · 그림 {k}"); break; } if (w >= 0 && c[w] != 2) Fail($"별 당첨 짜임 {c[w]}"); }
            s5.ScratchClaim();
        }
        if (starN < 250 || starN > 550) Fail($"와일드 별 {starN}/5000 (약 400 기대)");
        int wins = 0; var s2 = new SweepSim(null, null, 45); s2.S.cash = 1e15; s2.S.lv[Ix("l_luck")] = 3;
        for (int i = 0; i < 4000; i++) { s2.S.runs = i; s2.S.freeTix = 1; s2.ScratchBuy(out int w); s2.ScratchClaim(); if (w >= 0) wins++; }
        var s3 = new SweepSim(null, null, 46); s3.S.cash = 1e15; int wins0 = 0;
        for (int i = 0; i < 4000; i++) { s3.S.runs = i; s3.S.freeTix = 1; s3.ScratchBuy(out int w); s3.ScratchClaim(); if (w >= 0) wins0++; }
        if (!(wins > wins0 * 1.6)) Fail($"행운의 긁개 3: 당첨 {wins} vs 없음 {wins0}");
        Console.WriteLine($"   공짜 표만 · 9칸 · 별 {starN}/5000 · 긁개(당첨 {wins0} → {wins} / 4000)");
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
                if (tr == 10 && sim.KnotOn || tr == 11 && (sim.RevWarn || sim.RevOn) || tr == 12 && sim.CalOn) seen = true;   // 🪐 11-10 후반 셋
                while (sim.Events.Count > 0) { var e = sim.Events.Dequeue(); if (e.kind == SwEv.Pop && e.text != null && e.text.StartsWith("★")) notes++; }
            }
            if (tr > 0 && !seen) Fail($"{SweepSim.Orbits[orbit].name}: 「{SweepSim.TraitName[tr]}」이 30초 안에 안 나옴");
            line.Add($"{SweepSim.Orbits[orbit].name} {(seen ? "○" : "✕")}{(fired ? "연쇄" : "")}·알림{notes}");
        }
        Console.WriteLine("   " + string.Join(" · ", line));
    }

    /// <summary>🪐 11-10 후반 특성 셋 — 보상이 실제로 걸리나 (GPT: 출현만 보던 것)</summary>
    static void LateTraits()
    {
        SweepSim Mk(int orbit) { var sim = new SweepSim(null, null, 300 + orbit); sim.S.planets = SweepSim.AllPlanets; sim.S.orbit = orbit; sim.S.cash = 1e6; sim.StartRun(); sim.R.fuel = sim.R.max = 60; return sim; }
        {   // 오르트 — 매듭 안에서 열린 블랙홀이 터지면 관문 ×1.3
            var sim = Mk(9); { int k = SweepSim.NodeAt("b_n"); if (k >= 0) sim.S.lv[k] = 1; } for (int t = 0; t < 400 && !sim.KnotOn; t++) sim.Tick(0.05, 480, 300, false, false);
            if (!sim.KnotOn) Fail("오르트: 매듭이 안 나옴");
            else { var R = sim.R; sim.DebugHole(R.knotX, R.knotY); for (int t = 0; t < 100 && R.holding; t++) sim.Tick(0.05, R.knotX, R.knotY, true, false); if (!R.holding && R.knotBoostT <= 0 && R.shots == 0) Fail("오르트: 블랙홀이 안 열림"); if (R.knotBoostT <= 0) Fail("오르트: 매듭 안 블랙홀인데 관문 ×1.3 이 안 걸림"); }
        }
        {   // 성간 — 표식을 0.8초 겨누면 주포 ×1.5
            var sim = Mk(11); for (int t = 0; t < 400 && !sim.CalOn; t++) sim.Tick(0.05, 480, 300, false, false);
            if (!sim.CalOn) Fail("성간: 교정 표식이 안 나옴");
            else { var R = sim.R; double x = R.calX, y = R.calY; for (int t = 0; t < 30; t++) sim.Tick(0.05, x, y, true, false); if (R.mainBoostT <= 0) Fail("성간: 표식을 겨눴는데 주포 ×1.5 가 안 걸림"); }
        }
        {   // 태양권 계면 — 반전 중 전탄은 ×1.6 · 아닐 때는 아님
            var sim = Mk(10); foreach (var id in new[] { "v_volley", "w_orb", "w_whip" }) { int k = SweepSim.NodeAt(id); if (k >= 0) sim.S.lv[k] = 1; }
            sim.VolleyManual = true; sim.R.volley = 1;
            if (!sim.FireVolley()) Fail("태양권 계면: 전탄이 안 나감");
            else if (sim.R.volleyBoost) Fail("태양권 계면: 반전 아닐 때도 ×1.6");
            for (int t = 0; t < 600 && !sim.RevOn; t++) sim.Tick(0.05, 480, 300, false, false);
            if (!sim.RevOn) Fail("태양권 계면: 반전이 안 옴");
            else { sim.R.volleyT = 0; sim.R.volley = 1; if (!sim.FireVolley() || !sim.R.volleyBoost) Fail("태양권 계면: 반전 중 전탄인데 ×1.6 이 안 걸림"); }
        }
    }
}
