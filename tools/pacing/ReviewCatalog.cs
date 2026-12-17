using System;
using System.IO;
using System.Linq;
using System.Text;
using SalvageRun.Orbit.Sim;

static partial class Program
{
    static void ReviewLoop(string path)
    {
        SweepSim.BotEarn = 1;
        int stopZone = int.TryParse(Environment.GetEnvironmentVariable("REVIEW_ZONES"), out int zoneLimit) ? zoneLimit : 5;
        int stopRuns = int.TryParse(Environment.GetEnvironmentVariable("REVIEW_RUNS"), out int runLimit) ? runLimit : 40;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var output = new StreamWriter(path, false, new UTF8Encoding(false)) { AutoFlush = true };
        output.WriteLine("mode\tseed\trun\tzone\tseconds\tearned\taffordable\tpurchases\tcash_left\towned_pct\tdead\tnew_zone\tgate_damage\twon\tauto\tbought_ids");
        foreach (string mode in (Environment.GetEnvironmentVariable("REVIEW_MODES") ?? "tap,hold,tap-priority,hold-priority").Split(',')) foreach (int seed in (Environment.GetEnvironmentVariable("REVIEW_SEEDS") ?? "3,7,11").Split(',').Select(int.Parse))
        {
            var sim = new SweepSim(null, null, seed); sim.PickMain(0); var rng = new Random(seed * 31 + 1);
            for (int run = 0; run < stopRuns && sim.Frontier < stopZone && !sim.S.dead && !sim.M.won; run++)
            {
                int zone = sim.Frontier; sim.StartRun(); var flight = sim.R; sim.ManualFire = true;
                double x = 480, y = 300, tx = x, ty = y, retarget = 0, pressAt = 0;
                int ticks = 0; var pilot = new SweepAutoAim();
                while (!sim.R.over && ++ticks < 16000)
                {
                    bool tapping = mode.StartsWith("tap") && !sim.AutoUnlocked;
                    sim.FireHeld = !tapping || sim.R.t % .2 < .1;
                    if (tapping && sim.R.t >= pressAt) { sim.PressFire(); pressAt += .2; }
                    retarget -= Dt;
                    if (sim.GateUp && sim.GateJunk != null) sim.WeakPoint(out tx, out ty);
                    else if (retarget <= 0) { Densest(sim, rng, ref tx, ref ty); retarget = .5; }
                    double distance = Math.Sqrt((tx - x) * (tx - x) + (ty - y) * (ty - y));
                    double step = distance <= .001 ? 1 : Math.Min(1, 380 * Dt / distance); if(!sim.AutoUnlocked) { x += (tx - x) * step; y += (ty - y) * step; }
                    if(sim.AutoUnlocked) { sim.FireHeld=pilot.Tick(sim,Dt,ref x,ref y); sim.VolleyManual=false; }
                    sim.Tick(Dt, x, y, true, false); sim.Events.Clear();
                }
                int affordable = Enumerable.Range(0, SweepSim.NodeCount).Count(i => sim.State(i) == NodeSt.Can && !SweepSim.Nodes[i].id.StartsWith("p_"));
                int purchases = 0;var boughtIds=new System.Collections.Generic.List<string>();
                if (!sim.S.dead) for (int buy = 0; buy < 200; buy++)
                {
                    int candidate = Enumerable.Range(0, SweepSim.NodeCount).Where(i => sim.State(i) == NodeSt.Can && !SweepSim.Nodes[i].id.StartsWith("p_")).OrderBy(i => sim.TileCost(i)).FirstOrDefault(-1);
                    if (mode.EndsWith("priority"))
                    {
                        int priority = new[] { "c_pow", "c_rad", sim.Frontier>=4?"auto_pilot":SweepSim.PlanetBigOneId(sim.Frontier), SweepSim.PlanetBigOneId(sim.Frontier) }.Select(id => Array.FindIndex(SweepSim.Nodes, n => n.id == id)).FirstOrDefault(i => sim.S.lv[i] == 0 && (sim.State(i) == NodeSt.Can || sim.State(i) == NodeSt.Poor), -1);
                        if (priority >= 0) { if (sim.State(priority) == NodeSt.Poor) break; candidate = priority; }
                    }
                    if (candidate < 0 || !sim.BuyTile(candidate)) break; purchases++;boughtIds.Add(SweepSim.Nodes[candidate].id);
                }
                var nodes = Enumerable.Range(0, SweepSim.NodeCount).Where(i => SweepSim.Zone[i] == zone && !SweepSim.Retired(i) && !sim.OtherShipNode(i) && !SweepSim.Nodes[i].id.StartsWith("p_") && !sim.ForkLocked(i)).ToArray();
                double pct = nodes.Length == 0 ? 0 : 100.0 * nodes.Count(i => sim.S.lv[i] >= SweepSim.Nodes[i].max) / nodes.Length;
                output.WriteLine($"{mode}\t{seed}\t{run + 1}\t{zone}\t{flight.t:0.00}\t{flight.Earned:0}\t{affordable}\t{purchases}\t{sim.S.cash:0}\t{pct:0.0}\t{sim.S.dead}\t{sim.Frontier}\t{flight.gateDmgDone:0}\t{sim.M.won}\t{sim.AutoUnlocked}\t{string.Join(",",boughtIds)}");
            }
        }
        Console.WriteLine("Wrote reproducible tap/hold loop measurements: " + path);
    }
    static void ReviewCatalog(string directory)
    {
        Directory.CreateDirectory(directory);
        var sim = new SweepSim(new SweepState { main = 0, planets = 4095 }, new SweepMeta { bestZone = 11 }, 3);
        var rows = new StringBuilder("id\tzone\tname\tdescription\tmax_level\tpurchase_levels\tfirst_price\tfork\tprerequisites\n");
        for (int i = 0; i < SweepSim.NodeCount; i++)
        {
            if (SweepSim.Retired(i) || SweepSim.Nodes[i].id.StartsWith("p_")) continue;
            var n = SweepSim.Nodes[i];
            string levels = SweepSim.GradualSkill(i) ? "1.." + n.max : string.Join(",", Enumerable.Range(1, SweepSim.Tiles(i)).Select(j => SweepSim.TileLv(i, j)));
            string Clean(string s) => (s ?? "").Replace('\t', ' ').Replace('\n', ' ');
            rows.AppendLine(string.Join("\t", n.id, SweepSim.Zone[i], Clean(n.name), Clean(sim.NodeDesc(i)), n.max, levels, sim.Cost(i).ToString("0.##"), sim.ForkOf(i), (n.par.Length == 0 ? "-" : string.Join(",", n.par))));
        }
        File.WriteAllText(Path.Combine(directory, "active-skills.tsv"), rows.ToString(), new UTF8Encoding(false));
        Console.WriteLine("Exported " + (rows.ToString().Count(c => c == '\n') - 1) + " active skill definitions.");
    }
}
