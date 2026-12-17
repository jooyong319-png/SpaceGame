using System.Globalization;
using System.Security.Cryptography;
using SalvageRun.Orbit.Sim;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args.Length != 0 && (args.Length != 2 || args[0] is not ("--record" or "--compare")))
    throw new ArgumentException("Expected no arguments, --record <file> or --compare <file>.");

var rows = new List<string>();
int priceChecks = 0, battles = 0;
int mask = 0;
foreach (int orbit in SweepSim.OrbitOrder)
{
    mask |= 1 << orbit;
    for (int ship = 0; ship < 3; ship++)
    {
        var state = new SweepState { main = ship, planets = mask, orbit = orbit, cash = 1e23 };
        var sim = new SweepSim(state, new SweepMeta(), 21);
        string key = $"{ship}/{orbit}";
        for (int route = 0; route < SweepSim.SkillRoutes.Length; route++)
            foreach (var node in sim.RouteSteps(route))
                rows.Add($"order {key} {route} {node.stat} {node.stage} {node.level} {node.from}");

        for (int i = 0; i < SweepSim.NodeCount; i++)
        {
            var node = SweepSim.Nodes[i];
            rows.Add($"slot {key} {i} {node.id} {node.max} {SweepSim.SkillRoute(i)} {SweepSim.RouteBranchSlot(i)} {SweepSim.Retired(i)}");
            if (SweepSim.Retired(i) && node.id != "e_shop") continue;

            int savedLevel = state.lv[i];
            for (int level = 0; level < node.max; level++)
            {
                state.lv[i] = level;
                double cost = sim.TileCost(i);
                if (!double.IsFinite(cost) || cost < 0)
                    throw new InvalidOperationException($"Invalid cost {key} {node.id} {level}");
                rows.Add($"price {key} {node.id} {level} {sim.Cost(i):R} {cost:R} {sim.StageCost(i, 0, node.max):R} {sim.State(i)} {sim.PurchaseLevel(i)}");
                priceChecks++;
            }
            state.lv[i] = savedLevel;
        }
    }

    foreach (var kind in Enum.GetValues<BossPatternKind>())
    {
        if (kind == BossPatternKind.None) continue;
        foreach (bool respond in new[] { false, true })
        {
            rows.Add($"boss {orbit} {kind} {respond} {PatternTrace(orbit, mask, kind, respond)}");
            battles++;
        }
    }
}

if (args.Length == 2 && args[0] == "--record")
{
    using var file = new StreamWriter(File.Open(args[1], FileMode.CreateNew, FileAccess.Write));
    foreach (string row in rows) file.WriteLine(row);
}
if (args.Length == 2 && args[0] == "--compare")
{
    string[] baseline = File.ReadAllLines(args[1]);
    if (baseline.Length != rows.Count)
    {
        Console.Error.WriteLine($"Row count changed from {baseline.Length} to {rows.Count}.");
        return 1;
    }
    for (int i = 0; i < rows.Count; i++)
    {
        if (rows[i] == baseline[i]) continue;
        Console.Error.WriteLine($"First difference on row {i + 1}\n{baseline[i]}\n{rows[i]}");
        return 1;
    }
}
Console.WriteLine($"PASS {priceChecks} price checks, {battles} pattern replays, {rows.Count} rows");
return 0;

static string PatternTrace(int orbit, int mask, BossPatternKind pattern, bool respond)
{
    var state = new SweepState { main = 0, orbit = orbit, planets = mask, runs = 3, gateWait = 0 };
    var sim = new SweepSim(state, new SweepMeta(), 202612 + orbit);
    sim.StartRun();
    sim.ManualFire = true;
    sim.DebugStartBossPattern(pattern);
    var boss = sim.Boss;
    if (boss.kind != pattern || boss.phase == 0) throw new InvalidOperationException($"Missing {pattern} at {orbit}");
    using var data = new MemoryStream();
    using var writer = new BinaryWriter(data);
    for (int frame = 0; frame < 300; frame++)
    {
        var body = sim.GateJunk;
        if (body == null || sim.R.over || boss.phase == 0) break;
        var target = boss.targets.FirstOrDefault(t => !t.done && !t.absorbed);
        double x = target?.x ?? body.x, y = target?.y ?? body.y;
        if (pattern == BossPatternKind.Cables) { x = (body.x + x) / 2; y = (body.y + y) / 2; }
        bool fire = respond && boss.phase == 2;
        sim.BossPointer(x, y, fire, fire && frame % 4 == 0);
        sim.MouseHeld = sim.FireHeld = fire;
        sim.Tick(.05, x, y, fire, false);
        if (!double.IsFinite(body.x + body.y + sim.R.fuel)) throw new InvalidOperationException($"Invalid {pattern} at {orbit}");

        writer.Write(boss.phase);
        writer.Write(boss.t);
        writer.Write(body.x);
        writer.Write(body.y);
        writer.Write(body.hp);
        writer.Write(sim.R.fuel);
        writer.Write(sim.BossFocus);
        writer.Write(boss.shield);
        writer.Write(boss.chargeDamage);
        writer.Write(boss.successes);
        writer.Write(boss.failures);
        writer.Write(boss.hitsTaken);
        writer.Write(boss.targets.Count);
        foreach (var q in boss.targets)
        {
            writer.Write(q.done);
            writer.Write(q.absorbed);
            writer.Write(q.x);
            writer.Write(q.y);
            writer.Write(q.hp);
        }
        writer.Write(sim.Events.Count);
        foreach (var e in sim.Events)
        {
            writer.Write((int)e.kind);
            writer.Write(e.x);
            writer.Write(e.y);
            writer.Write(e.v);
            writer.Write(e.k);
        }
        sim.Events.Clear();
    }
    if (boss.phase != 0 && sim.GateJunk != null && !sim.R.over)
        throw new InvalidOperationException($"Unfinished {pattern} at {orbit}");
    return Convert.ToHexString(SHA256.HashData(data.GetBuffer().AsSpan(0, (int)data.Length)));
}
