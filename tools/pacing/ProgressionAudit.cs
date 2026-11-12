using System;
using SalvageRun.Orbit.Sim;

static class ProgressionAudit
{
    public static void Dump()
    {
        var sim = new SweepSim(null, null, 1);
        Console.WriteLine("id\tname\tzone\ttiles\tfirstCost\tlastCost\tparent\tlayoutParent\tlayoutTile\tstepRegions\tstepCosts");
        for (int i = 0; i < SweepSim.Nodes.Length; i++)
        {
            var n = SweepSim.Nodes[i]; if (SweepSim.Retired(i) || n.id.StartsWith("p_")) continue;
            var p = SweepSim.Layout[n.id];
            var zones = new int[SweepSim.Tiles(i)]; var costs = new double[zones.Length];
            for (int j = 1; j <= zones.Length; j++)
            {
                zones[j - 1] = SweepSim.TileZone(i, j);
                int lo = j == 1 ? 0 : SweepSim.TileLv(i, j - 1);
                for (int l = lo; l < SweepSim.TileLv(i, j); l++) costs[j - 1] += sim.CostOf(i, l);
            }
            Console.WriteLine($"{n.id}\t{n.name}\t{SweepSim.Zone[i]}\t{SweepSim.Tiles(i)}\t{sim.CostOf(i, 0):0}\t{sim.CostOf(i, n.max - 1):0}\t{string.Join(",", n.par)}\t{p.par}\t{p.tile}\t{string.Join(",", zones)}\t{string.Join(",", costs)}");
        }
    }
}
