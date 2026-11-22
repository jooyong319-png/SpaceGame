using System;
using SalvageRun.Orbit.Sim;

static class ShopChecks
{
    public static void Run(Action<string> fail)
    {
        var sim = new SweepSim(null, null, 715);
        sim.S.merchant = true;
        sim.S.merchantDue = true;
        var loaded = new SweepSim(sim.S, sim.M, 715);
        if (loaded.S.merchant || loaded.S.merchantDue) fail("옛 저장의 상인 상태가 닫히지 않음");
        if (!SweepSim.Retired(SweepSim.NodeAt("e_shop"))) fail("상인 스킬이 트리에서 살아 있음");
        loaded.S.cash = 1e9;
        loaded.S.lv[SweepSim.NodeAt("p_mars")] = 1;
        loaded.S.planets = (1 << SweepSim.Orbits.Length) - 1;
        if (loaded.GearBoxPrice(1) <= 0 || loaded.GearDraw(1) == null) fail("일반 보급 상자는 유지");
    }
}
