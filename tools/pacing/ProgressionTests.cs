using System;
using SalvageRun.Orbit.Sim;

static class ProgressionTests
{
    public static void Run(Action<string> fail)
    {
        for (int i = 0; i < SweepSim.NodeCount; i++)
        {
            var n = SweepSim.Nodes[i]; if (SweepSim.Retired(i) || n.id.StartsWith("p_")) continue;
            int previous = -1;
            for (int j = 1; j <= SweepSim.Tiles(i); j++)
            {
                int z = SweepSim.TileZone(i, j);
                if (z < previous || z > SweepSim.EndlessZone) fail("invalid progression: " + n.id + " / " + j);
                previous = z;
            }
        }
        foreach (string prefix in new[] { "fh", "ft", "fm", "ff", "fc", "fl" })   // 11-18 B 형태가 화성(순위 2)으로 — 전용 a 칸도 화성 (b · c · x 그대로)
            for (int j = 0; j < 4; j++)
                if (SweepSim.TileZone(SweepSim.NodeAt(prefix + "_" + "abcx"[j]), 1) != (j == 0 ? 2 : SweepSim.NewRankOf(j + 1))) fail("form milestone moved: " + prefix + " / " + j);
        int fuel = SweepSim.NodeAt("m2_fuel");
        for (int j = 1; j <= 4; j++) if (SweepSim.TileZone(fuel, j) != SweepSim.NewRankOf(j * 2)) fail("fuel stages not spread");
        var sim = ProgressionBench.Build(2, 2, 17); sim.S.cash = 1e20; sim.S.keys = 999;
        sim.S.lv[fuel] = 1;
        if (sim.State(fuel) != NodeSt.Locked || sim.BuyTile(fuel)) fail("money bypassed fuel region gate");
        int endless = SweepSim.NodeAt("m_fuel");
        if (sim.State(endless) == NodeSt.Can || sim.BuyTile(endless)) fail("endless node purchasable in campaign");
        sim.S.lv[endless] = 1;
        var loaded = new SweepSim(sim.S, sim.M, 18);
        if (loaded.S.lv[endless] != 1) fail("existing purchased node lost on load");

        var weak = ProgressionBench.Build(4, 2, 1);
        var strong = ProgressionBench.Build(4, 7, 1);
        if (weak.GateMax != strong.GateMax) fail("boss HP follows player build");
        int hp = weak.GateMax; weak.S.lv[SweepSim.NodeAt("c_pow")] = 12;
        if (weak.GateMax != hp) fail("boss grew after upgrade");

        for (int z = SweepSim.RankOf(SweepSim.ONeptune); z < SweepSim.LastRank; z++)   // 11-14 해왕성 ~ 계면 (관문 셋)
        {
            var shield = ProgressionBench.Build(z, 2, z); SweepSim.GateHold = _ => true; shield.StartRun();   // 🧾 11-19 잠긴 관문은 시험 훅으로 (청구서 방어막 없음)
            int count = 0;
            foreach (var g in shield.R.junk.ToArray())
            {
                if (g.sig != SweepSim.GateSig) continue; count++;
                shield.DebugHit(g, 1000000); shield.DebugBlast(g.x, g.y); shield.DebugKill(g);
                if (g.dead || g.hp != 1) fail("shield bypass on gate " + z + "/" + g.grp);
            }
            if (count != 3) fail("missing shielded gates at " + z);
            SweepSim.GateHold = null;
        }

        var transition = ProgressionBench.Build(0, 0, 23); transition.StartRun(); var run = transition.R;
        transition.DebugBreakGate();
        for (int t = 0; t < 2000 && !run.over; t++) transition.Tick(.1, 480, 300, false, false);
        if (!run.over || run.startOrbit != 0 || transition.S.orbit != 1 || transition.LastRun != run) fail("run provenance lost during planet transition");

        var fuelSim = ProgressionBench.Build(6, 2, 41); fuelSim.StartRun(); var fuelRun = fuelSim.R;
        var addFuel = typeof(SweepSim).GetMethod("AddFuel", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        for (int k = 0; k < 30; k++) { fuelRun.fuel = 1; addFuel.Invoke(fuelSim, new object[] { 4.0, k % 3 }); }
        double total = fuelRun.fuelBy[0] + fuelRun.fuelBy[1] + fuelRun.fuelBy[2];
        if (Math.Abs(total - fuelRun.max * .35) > .0001 || Math.Abs(total - fuelRun.fuelRecovered) > .0001) fail("fuel sources bypass shared recovery limit");
        fuelRun.fuel = 0; addFuel.Invoke(fuelSim, new object[] { 4.0, 1 });
        if (fuelRun.fuel != 0) fail("supply revived an exhausted run");

        for (int form = 2; form <= 7; form++)
        {
            int baseline = Charge(form, 0), upgraded = Charge(form, 10);   // 11-23 D 각성 = 전설 주포 · 노심 해방(+10 강화)이면 충전 +25%
            if (baseline < 1 || baseline > 4 || upgraded < baseline || upgraded > 8)
                fail("awakening pacing " + form + ": " + baseline + " -> " + upgraded);
            Console.WriteLine("   각성 30초 고정 표적 · 형태 " + form + ": " + baseline + " → " + upgraded);
        }
        Console.WriteLine("   단계별 해금 · 기존 구매 유지 · 고정 관문 · 방어막 셋 · 지역 전환 로그");
    }
    static int Charge(int form, int level)
    {
        var sim = ProgressionBench.Build(5, form, 37); if (sim.GearMain == null || sim.GearMain.rarity != 3) throw new InvalidOperationException("전설 주포가 아님"); sim.GearMain.enhance = level;
        sim.StartRun(); var run = sim.R; var gate = sim.GateJunk; gate.hp = 200000000; gate.max = 1;
        sim.ManualFire = true; sim.FireHeld = true;
        for (int t = 0; t < 600; t++) { run.fuel = run.max; sim.Tick(.05, gate.x, gate.y, true, false); sim.Events.Clear(); }
        return run.awakenCount;
    }
}
