using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using SalvageRun.Orbit.Sim;

static partial class Program
{
    // 12-06 성장표: 본 진행과 무관한 복사본에서 같은 주포의 관문 판을 한 번 잰다.
    internal sealed class Ladder
    {
        internal sealed class Row
        {
            internal double arrival = double.NaN, ready = double.NaN, levelPct = double.NaN, valuePct = double.NaN;
            internal int runs, waitRuns, winningBossRuns;
            internal double minutes, shoot, waitShoot, startFuel, income, waitIncome, boxTotal;
        }

        internal readonly Row[] rows = Enumerable.Range(0, 12).Select(_ => new Row()).ToArray();
        double before;
        int currentBossRuns;
        int lastClone = -1;
        static readonly double[] GrowthGoal = { 2.5, 2.2, 2.0, 2.0, 2.0, 1.9, 1.9, 1.8, 1.8, 2.2, 2.4, 3.0 }; // 임시값
        static readonly JsonSerializerOptions CopyOptions = new JsonSerializerOptions { IncludeFields = true };

        internal void BeforeShop(SweepSim sim, double minutes)
        {
            int z = sim.Frontier;
            if (z < 0 || z >= rows.Length) return;
            if (lastClone != sim.M.clone) { lastClone = sim.M.clone; currentBossRuns = 0; }
            before = minutes;
            Row row = rows[z];
            if (double.IsNaN(row.arrival)) row.arrival = Probe(sim, z);
            if (sim.S.gateWait == 0 && double.IsNaN(row.ready))
            {
                row.ready = Probe(sim, z);
                PurchasePct(sim, z, out row.levelPct, out row.valuePct, out row.boxTotal);
            }
        }

        internal void AfterRun(SweepSim sim, int z, bool hadGate, SweepRun run, double minutes)
        {
            if (z < 0 || z >= rows.Length) return;
            Row row = rows[z];
            row.runs++;
            row.minutes += minutes - before;
            row.shoot += run.t;
            row.startFuel += run.max;
            row.income += run.Earned;
            if (!hadGate && !run.clean) { row.waitRuns++; row.waitShoot += run.t; row.waitIncome += run.Earned; }
            if (hadGate) currentBossRuns++;
            if (sim.Frontier > z || sim.M.won) { row.winningBossRuns = currentBossRuns; currentBossRuns = 0; }
            if (z == rows.Length - 1 && sim.M.won) PurchasePct(sim, z, out row.levelPct, out row.valuePct, out row.boxTotal);
        }

        internal void AfterShop(SweepSim sim)
        {
            if (sim.Frontier != 11 || !double.IsNaN(rows[11].ready)) return;
            rows[11].ready = Probe(sim, 11);
        }

        static double Probe(SweepSim source, int z)
        {
            double sum = 0;
            for (int sample = 0; sample < 3; sample++)
            {
                var state = JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(source.S, CopyOptions), CopyOptions);
                var meta = JsonSerializer.Deserialize<SweepMeta>(JsonSerializer.Serialize(source.M, CopyOptions), CopyOptions);
                var sim = new SweepSim(state, meta, 9173 + z * 3 + sample);
                sim.S.gateWait = 0;
                sim.StartRun();
                var gate = sim.GateJunk;
                if (sim.R.over) return double.NaN;
                bool normal = gate == null;
                if (normal) { gate = new Junk { k = SweepSim.Big, x = 650, y = 300, hp = 2000000000, max = 2000000000, free = true, fade = 1 }; sim.R.junk.Add(gate); }   // 임시값: 관문 없는 성간은 같은 고정 표적의 전후 화력
                sim.DebugGateProbe = !normal;
                var run = sim.R;
                sim.ManualFire = true; sim.FireHeld = true;
                double ax = 600, ay = 360;
                for (int tick = 0; tick < 20000 && !run.over; tick++)
                {
                    gate.hp = gate.max; gate.dead = false;
                    if (!run.junk.Contains(gate)) run.junk.Add(gate);
                    if (gate != null) { double k = Math.Min(1, Dt * 8); ax += (gate.x - ax) * k; ay += (gate.y - ay) * k; }
                    sim.Tick(Dt, ax, ay, true, false);
                    while (sim.Events.Count > 0) sim.Events.Dequeue();
                }
                sum += normal ? run.dmgDone : run.gateDmgDone;
            }
            return sum / 3;
        }

        static void PurchasePct(SweepSim sim, int z, out double levelPct, out double valuePct, out double boxTotal)
        {
            double levels = 0, owned = 0, totalValue = 0, ownedValue = 0;
            for (int i = 0; i < SweepSim.NodeCount; i++)
            {
                var node = SweepSim.Nodes[i];
                if (SweepSim.Zone[i] != z || SweepSim.Retired(i) || node.id.StartsWith("p_") || sim.OtherShipNode(i) || SweepSim.Infinite(i)) continue;
                int bought = Math.Max(0, Math.Min(node.max, sim.S.lv[i]));
                levels += node.max; owned += bought;
                int saved = sim.S.lv[i];
                for (int level = 0; level < node.max; level++)
                {
                    sim.S.lv[i] = level;
                    double cost = sim.Cost(i);
                    totalValue += cost;
                    if (level < bought) ownedValue += cost;
                }
                sim.S.lv[i] = saved;
            }
            levelPct = levels == 0 ? 0 : 100 * owned / levels;
            valuePct = totalValue == 0 ? 0 : 100 * ownedValue / totalValue;
            boxTotal = totalValue;
        }

        static string Num(double n, string format = "0.0") => double.IsNaN(n) ? "-" : n.ToString(format, System.Globalization.CultureInfo.InvariantCulture);

        internal string Report(int seed, Result result)
        {
            var b = new StringBuilder();
            b.AppendLine("행성\t이름\t도착화력\t대기뒤화력\t성장실측\t성장목표\t구매단계%\t구매값%\t보스격파판수\t행성판수\t행성분\t평균시작연료\t평균쏘는초\t대기평균쏘는초\t판수입\t안샀을때판수\t대기3판수입\t상자합\t상자합/목표%");
            for (int z = 0; z < rows.Length; z++)
            {
                Row r = rows[z];
                double growth = r.arrival > 0 && !double.IsNaN(r.ready) ? r.ready / r.arrival : double.NaN;
                double noBuy = z < SweepSim.GateHp.Length && r.arrival > 0 ? SweepSim.GateHp[z] / r.arrival : double.NaN;
                double waitThree = r.waitRuns == 0 ? double.NaN : 3 * r.waitIncome / r.waitRuns;
                double boxRatio = waitThree > 0 ? 100 * r.boxTotal / (waitThree * 1.4) : double.NaN;
                b.Append(z).Append('\t').Append(SweepSim.ZoneName[z]).Append('\t').Append(Num(r.arrival)).Append('\t').Append(Num(r.ready)).Append('\t')
                    .Append(Num(growth, "0.00")).Append('\t').Append(Num(GrowthGoal[z], "0.00")).Append('\t').Append(Num(r.levelPct)).Append('\t').Append(Num(r.valuePct)).Append('\t')
                    .Append(r.winningBossRuns == 0 ? "-" : r.winningBossRuns.ToString()).Append('\t').Append(r.runs).Append('\t').Append(Num(r.minutes)).Append('\t')
                    .Append(r.runs == 0 ? "-" : Num(r.startFuel / r.runs)).Append('\t').Append(r.runs == 0 ? "-" : Num(r.shoot / r.runs)).Append('\t').Append(r.waitRuns == 0 ? "-" : Num(r.waitShoot / r.waitRuns)).Append('\t')
                    .Append(r.runs == 0 ? "-" : Num(r.income / r.runs)).Append('\t').Append(Num(noBuy, "0.00")).Append('\t')
                    .Append(Num(waitThree)).Append('\t').Append(Num(r.boxTotal)).Append('\t').Append(Num(boxRatio)).AppendLine();
            }
            b.Append("요약\t씨앗 ").Append(seed).Append("\t완주분\t").Append(result.won ? Num(result.minutes) : "실패").Append("\t행성별시간합\t")
                .Append(Num(rows.Sum(r => r.minutes))).AppendLine();
            return b.ToString();
        }
    }

    static void RunLadder(int seed)
    {
        var ladder = new Ladder();
        quiet = true;
        Result result;
        try { result = Run(seed, false, 0, ladder: ladder); }
        finally { quiet = false; }
        string report = ladder.Report(seed, result);
        string output = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "out", "ladder.tsv"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        File.WriteAllText(output, report, new UTF8Encoding(false));
        Console.Write(report);
    }
}
