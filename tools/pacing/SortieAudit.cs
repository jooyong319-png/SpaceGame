using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using SalvageRun.Orbit.Sim;

// dotnet run --project tools/pacing -c Release -- audit out.csv firstSeed count [campaign|endless|moon|paired]
static partial class Program
{
    static void Audit(string[] a)
    {
        if (a.Length != 5 || a[4] is not ("campaign" or "endless" or "moon" or "paired") || int.Parse(a[3]) <= 0)
            throw new ArgumentException("audit out.csv firstSeed count campaign|endless|moon|paired");
        using var output = new StreamWriter(File.Open(a[1], FileMode.CreateNew)) { AutoFlush = true };
        string mode = a[4];
        output.WriteLine("seed,plan,zone,local,sortie,depth,hole,nova,start,spent,earned,time,broke,gate,remaining,success,fail,waves,auto,skills,cart,over");
        for (int seed = int.Parse(a[2]); seed < int.Parse(a[2]) + int.Parse(a[3]); seed++)
        {
            if (mode == "endless")
            {
                foreach (int f in new[] { 1, 5, 15, 25, 50, 75, 100 })
                    foreach (string h in new[] { "b_binary", "b_white" })
                        foreach (string n in new[] { "n_hyper", "n_sun" })
                        {
                            var sim = new SweepSim(new SweepState { main = 0, orbit = 11, planets = 4095, runs = 62, gateWait = 2 }, new SweepMeta { bestZone = 11 }, seed);
                            BuyEverything(sim, h, n);
                            sim.M.won = true;
                            sim.EnterEndless();
                            sim.M.depth = f;
                            sim = new SweepSim(sim.S, sim.M, seed);
                            var rng = new Random(seed * 31 + 1);
                            for (int attempt = 1; attempt <= 3 && sim.M.depth == f && !sim.S.dead; attempt++)
                                Measure(sim, rng, output, seed, h + "+" + n, attempt, 0, 0, 159, "");
                        }
            }
            else foreach (string plan in mode == "paired" ? new[] { "normal" } : mode == "moon" ? new[] { "power", "fuel", "ignore" } : new[] { "normal", "save", "miss1", "miss2" })
            {
                var s = new SweepSim(null, null, seed);
                s.PickMain(0);
                int zone = -1, local = 0, skills = 0;
                var rng = new Random(seed * 31 + 1);
                while (!s.S.dead && !s.M.won && s.S.runs < 110)
                {
                    if (s.Frontier != zone) { zone = s.Frontier; local = 0; }
                    if (mode == "moon" && zone > 1) break;
                    if (s.M.cleanReady) break;
                    double start = s.S.cash;
                    var cart = Shop(s, "hole", out _, plan);
                    skills += cart.Count;
                    if (mode == "paired" && zone >= 4 && s.GateUp && s.S.gateFrac >= 1 && s.S.gateRuns == s.BossAttemptRuns)
                        CompareCues(s, output, seed, skills);
                    Measure(s, rng, mode == "paired" ? TextWriter.Null : output, seed, plan, ++local, start, start - s.S.cash, skills, string.Join("|", cart));
                }
            }
        }
    }

    // Replay each frontier from an independent copy of the same post-shop save.
    // Only withhold fire on the first attempt. Do not carry a loss into the next test.
    static readonly JsonSerializerOptions SnapshotOptions = new() { IncludeFields = true };
    static T CopySave<T>(T value) => JsonSerializer.Deserialize<T>(
        JsonSerializer.SerializeToUtf8Bytes(value, SnapshotOptions), SnapshotOptions);
    static void CompareCues(SweepSim original, TextWriter output, int seed, int skills)
    {
        int zone = original.Frontier;
        foreach (int delay in new[] { 0, 1, 2 })
        {
            var trial = new SweepSim(CopySave(original.S), CopySave(original.M), seed + zone * 500);
            var rng = new Random(seed);
            for (int attempt = 1; attempt <= trial.BossAttemptRuns && trial.GateUp && !trial.S.dead && trial.Frontier == zone; attempt++)
                Measure(trial, rng, output, seed, "hold" + delay, attempt, trial.S.cash, 0, skills, "", attempt == 1 ? delay : 0);
        }
    }

    static void BuyEverything(SweepSim s, string h, string n)
    {
        s.S.cash = 1e15;
        int count = 0;
        foreach (string id in SweepSim.CommonSkills)
        {
            int i = Array.FindIndex(SweepSim.Nodes, node => node.id == id);
            if (s.OtherShipNode(i)) continue;
            while (s.State(i) == NodeSt.Can) { if (!s.BuyTile(i)) throw new Exception(id); count++; }
        }
        for (int route = 0; route < SweepSim.SkillRoutes.Length; route++)
        {
            s.MarkResearchSeen(route);
            foreach (var step in s.RouteSteps(route))
            {
                int i = step.stat;
                string id = SweepSim.Nodes[i].id;
                if (SweepSim.RouteBranchSlot(i) >= 0 && (route == 1 && id != h || route == 2 && id != n)) continue;
                if (s.RouteBranchBlocked(i)) continue;
                if (!s.BuyTile(i)) throw new Exception(id);
                count++;
            }
        }
        if (count != 159 || s.Lv(h) == 0 || s.Lv(n) == 0) throw new Exception("Loadout " + count);
        s.S.cash = 0;
    }

    static void Measure(SweepSim s, Random rng, TextWriter log, int seed, string plan, int local, double start, double spent, int count, string cart, int hold = 0)
    {
        int z = s.Frontier, f = s.M.depth;
        bool bh = s.Lv("b_binary") + s.Lv("b_white") > 0, nv = s.Lv("n_hyper") + s.Lv("n_sun") > 0;
        s.StartRun();
        var r = s.R;
        if (r.over) throw new Exception("Launch failed");
        var gate = r.launchGate;
        int skip = z >= 4 && (plan == "miss1" || plan == "miss2") ? plan == "miss1" ? 1 : 2 : 0;
        Fly(s, rng, plan == "ignore" && z == 1, null, 1.0 / 30, skip, hold);
        log.WriteLine(FormattableString.Invariant($"{seed},{plan},{z},{local},{s.S.runs},{f},{(bh ? 1 : 0)},{(nv ? 1 : 0)},{start:F0},{spent:F0},{r.Earned:F0},{r.t:F2},{r.broke},{gate?.max ?? 0},{Math.Max(0, gate?.hp ?? 0)},{s.Boss.successes},{s.Boss.failures},{r.stellar.blasts},{(s.AutoUnlocked ? 1 : 0)},{count},{cart},{(s.S.dead ? 1 : 0)}"));
    }
}
