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
            internal int runs, waitRuns, bossRuns, winningBossRuns;
            internal double minutes, shoot, waitShoot, startFuel, income, waitIncome, boxTotal, bossDamage, firstIncome = double.NaN;
        }

        internal readonly Row[] rows = Enumerable.Range(0, 12).Select(_ => new Row()).ToArray();
        internal bool explain;
        internal readonly StringBuilder explanation = new StringBuilder("zone\tid\tlevel\twith\twithout\tratio\n");
        internal readonly StringBuilder gateRuns = new StringBuilder("clone\tzone\tgate_hp\tdamage\tremaining\n");
        double before;
        int arrivalClone, waitBefore;
        int[] beforeLevels;
        readonly StringBuilder power = new StringBuilder("행성\t판 번호\t분\t화력 지수\t산 칸 수\t큰 칸·갈림 구매\t그 판 쓴 돈 / 그 판 수입\n");
        double shopCash, afterShopCash, shopSpent, shopMinutes, shopPower;
        int boughtCount;
        string boughtKey = "-";
        internal string PowerReport => power.ToString();
        int currentBossRuns;
        int lastClone = -1;
        static readonly double[] GrowthGoal = { 2.5, 2.2, 2.0, 2.0, 2.0, 1.9, 1.9, 1.8, 1.8, 2.2, 2.4, 3.0 }; // 임시값
        static readonly JsonSerializerOptions CopyOptions = new JsonSerializerOptions { IncludeFields = true };

        internal void BeforeShop(SweepSim sim, double minutes)
        {
            int z = sim.Frontier;
            if (z < 0 || z >= rows.Length) return;
            if (lastClone != sim.M.clone) { lastClone = sim.M.clone; currentBossRuns = 0; }
            before = minutes; shopCash = sim.S.cash; beforeLevels = (int[])sim.S.lv.Clone(); waitBefore = sim.S.gateWait;
            Row row = rows[z];
            if (double.IsNaN(row.arrival)) { row.arrival = Probe(sim, z); arrivalClone = sim.M.clone; }
            if (sim.S.gateWait == 0 && double.IsNaN(row.ready))
            {
                row.ready = Probe(sim, z);
                PurchasePct(sim, z, out row.levelPct, out row.valuePct, out row.boxTotal);
                if (explain && new[] { 0, 1, 2, 3, 5, 7, 8, 9, 11 }.Contains(z))
                {
                    double powerWith = Probe(sim, z, 1);
                    for (int i = 0; i < SweepSim.NodeCount; i++)
                    {
                        if (SweepSim.Zone[i] != z || sim.S.lv[i] <= 0 || SweepSim.Retired(i) || SweepSim.Nodes[i].id.StartsWith("p_")) continue;
                        int level = sim.S.lv[i]; sim.S.lv[i] = 0;
                        double without = Probe(sim, z, 1);
                        sim.S.lv[i] = level;
                        explanation.Append(z).Append('\t').Append(SweepSim.Nodes[i].id).Append('\t').Append(level).Append('\t').Append(Num(powerWith)).Append('\t').Append(Num(without)).Append('\t').Append(without > 0 ? Num(powerWith / without, "0.000") : "-").AppendLine();
                    }
                }
            }
        }

        internal void AfterRun(SweepSim sim, int z, bool hadGate, SweepRun run, double minutes)
        {
            if (z < 0 || z >= rows.Length) return;
            Row row = rows[z];
            double runIncome = Math.Max(0, sim.S.cash - afterShopCash);
            row.runs++;
            row.minutes += minutes - before;
            row.shoot += run.t;
            row.startFuel += run.max;
            row.income += runIncome;
            power.Append(SweepSim.ZoneName[z]).Append('\t').Append(row.runs).Append('\t').Append(Num(shopMinutes)).Append('\t').Append(Num(shopPower)).Append('\t').Append(boughtCount).Append('\t').Append(boughtKey).Append('\t').Append(runIncome > 0 ? Num(shopSpent / runIncome, "0.000") : "-").Append('	').Append(Num(runIncome)).Append('	').Append(Num(SweepSim.PlanetRunIncome[z])).AppendLine();
            if (!hadGate && !run.clean) { if (row.runs == 1 && sim.M.clone == arrivalClone && waitBefore > 0) row.firstIncome = runIncome; row.waitRuns++; row.waitShoot += run.t; row.waitIncome += runIncome; }
            if (hadGate) { currentBossRuns++; row.bossRuns++; row.bossDamage += run.gateDmgDone; gateRuns.Append(sim.M.clone).Append('\t').Append(z).Append('\t').Append(Num(SweepSim.GateHp[z])).Append('\t').Append(Num(run.gateDmgDone)).Append('\t').Append(Num(sim.S.gateFrac * sim.S.gateMax)).AppendLine(); }
            if (sim.Frontier > z || sim.M.won) { row.winningBossRuns = currentBossRuns; currentBossRuns = 0; }
            if (z == rows.Length - 1 && sim.M.won) PurchasePct(sim, z, out row.levelPct, out row.valuePct, out row.boxTotal);
        }

        internal void AfterShop(SweepSim sim, double minutes)
        {
            int z = sim.Frontier;
            if (z >= 0 && z < rows.Length)
            {
                var bought = Enumerable.Range(0, SweepSim.NodeCount).Where(i => beforeLevels != null && sim.S.lv[i] > beforeLevels[i]).ToArray();
                boughtKey = string.Join(",", bought.Where(i => SweepSim.BigNodes.Contains(SweepSim.Nodes[i].id) || sim.ForkOf(i) >= 0 || SweepSim.Nodes[i].id.EndsWith("_output") || SweepSim.Nodes[i].id.EndsWith("_market")).Select(i => SweepSim.Nodes[i].id));
                if (boughtKey.Length == 0) boughtKey = "-";
                boughtCount = bought.Length; shopSpent = shopCash - sim.S.cash; afterShopCash = sim.S.cash; shopMinutes = minutes; shopPower = Probe(sim, z, 1);
            }
        }

        static double Probe(SweepSim source, int z, int samples = 3)
        {
            double sum = 0;
            for (int sample = 0; sample < samples; sample++)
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
                    if (gate != null) { double tx = gate.x, ty = gate.y; if (sim.WeakVisible && sim.WeakOpen) sim.WeakPoint(out tx, out ty); double k = Math.Min(1, Dt * 8); ax += (tx - ax) * k; ay += (ty - ay) * k; }
                    sim.Tick(Dt, ax, ay, true, false);
                    while (sim.Events.Count > 0) sim.Events.Dequeue();
                }
                sum += normal ? run.dmgDone : run.gateDmgDone;
            }
            return sum / samples;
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
            b.AppendLine("행성\t이름\t도착화력\t대기뒤화력\t성장실측\t성장목표\t구매단계%\t구매값%\t보스격파판수\t행성판수\t행성분\t평균시작연료\t평균쏘는초\t대기평균쏘는초\t판수입\t안샀을때판수\t대기3판수입\t상자합\t상자합/목표%\t첫 대기판 수입\t실전 보스 피해/판");
            for (int z = 0; z < rows.Length; z++)
            {
                Row r = rows[z];
                double growth = r.arrival > 0 && !double.IsNaN(r.ready) ? r.ready / r.arrival : double.NaN;
                double noBuy = z < SweepSim.GateHp.Length && r.arrival > 0 ? SweepSim.GateHp[z] / r.arrival : double.NaN;
                double waitThree = r.waitRuns == 0 ? double.NaN : 3 * r.waitIncome / r.waitRuns;
                double boxRatio = waitThree > 0 ? 100 * r.boxTotal / (waitThree * 2.0) : double.NaN;
                b.Append(z).Append('\t').Append(SweepSim.ZoneName[z]).Append('\t').Append(Num(r.arrival)).Append('\t').Append(Num(r.ready)).Append('\t')
                    .Append(Num(growth, "0.00")).Append('\t').Append(Num(GrowthGoal[z], "0.00")).Append('\t').Append(Num(r.levelPct)).Append('\t').Append(Num(r.valuePct)).Append('\t')
                    .Append(r.winningBossRuns == 0 ? "-" : r.winningBossRuns.ToString()).Append('\t').Append(r.runs).Append('\t').Append(Num(r.minutes)).Append('\t')
                    .Append(r.runs == 0 ? "-" : Num(r.startFuel / r.runs)).Append('\t').Append(r.runs == 0 ? "-" : Num(r.shoot / r.runs)).Append('\t').Append(r.waitRuns == 0 ? "-" : Num(r.waitShoot / r.waitRuns)).Append('\t')
                    .Append(r.runs == 0 ? "-" : Num(r.income / r.runs)).Append('\t').Append(Num(noBuy, "0.00")).Append('\t')
                    .Append(Num(waitThree)).Append('\t').Append(Num(r.boxTotal)).Append('\t').Append(Num(boxRatio)).Append('\t').Append(Num(r.firstIncome)).Append('\t').Append(r.bossRuns == 0 ? "-" : Num(r.bossDamage / r.bossRuns)).AppendLine();
            }
            b.Append("요약\t씨앗 ").Append(seed).Append("\t완주분\t").Append(result.won ? Num(result.minutes) : "실패").Append("\t행성별시간합\t")
                .Append(Num(rows.Sum(r => r.minutes))).Append("\t게임오버\t").Append(result.gameOvers).AppendLine();
            b.Append("패배 행성\t").Append(result.gameOverZones.Count == 0 ? "없음" : string.Join(",", result.gameOverZones.Select(z => SweepSim.ZoneName[z]))).AppendLine();
            return b.ToString();
        }
    }

    static void RunLadder(int seed, bool explain = false)
    {
        var ladder = new Ladder { explain = explain };
        quiet = true;
        Result result;
        try { result = Run(seed, false, 0, ladder: ladder); }
        finally { quiet = false; }
        string report = ladder.Report(seed, result);
        string output = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "out", "ladder.tsv"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        File.WriteAllText(output, report, new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(output), "ladder-power.tsv"), ladder.PowerReport, new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(output), "ladder-gates.tsv"), ladder.gateRuns.ToString(), new UTF8Encoding(false));
        if (explain) File.WriteAllText(Path.Combine(Path.GetDirectoryName(output), "ladder-explain.tsv"), ladder.explanation.ToString(), new UTF8Encoding(false));
        Console.Write(report);
    }

    static void RunLadderFit(int seed)
    {
        string source = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "game", "Assets", "_Project", "Scripts", "Orbit", "Sim", "SweepSim.Tree.cs"));
        if (!File.Exists(source)) throw new FileNotFoundException("가격 원본", source);
        string gateSource = Path.Combine(Path.GetDirectoryName(source), "SweepSim.Gate.cs");
        for (int pass = 1; pass <= 4; pass++)
        {
            var ladder = new Ladder();
            quiet = true;
            Result result;
            try { result = Run(seed, false, 0, ladder: ladder); }
            finally { quiet = false; }
            for (int z = 0; z < ladder.rows.Length; z++)
            {
                if (ladder.rows[z].firstIncome > 0) SweepSim.PlanetRunIncome[z] = double.Parse(ladder.rows[z].firstIncome.ToString("G4", System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture);
                if (!double.IsNaN(ladder.rows[z].ready) && ladder.rows[z].ready > 0) SweepSim.GateHp[z] = double.Parse((1.7 * ladder.rows[z].ready).ToString("G4", System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture);   // 임시값
            }
            string file = File.ReadAllText(source, Encoding.UTF8);
            string values = string.Join(", ", SweepSim.PlanetRunIncome.Select(v => v.ToString("G4", System.Globalization.CultureInfo.InvariantCulture)));
            file = System.Text.RegularExpressions.Regex.Replace(file, @"public static readonly double\[\] PlanetRunIncome = \{[^}]+\};", "public static readonly double[] PlanetRunIncome = { " + values + " };");
            File.WriteAllText(source, file, new UTF8Encoding(false));
            string gates = File.ReadAllText(gateSource, Encoding.UTF8);
            string gateValues = string.Join(", ", SweepSim.GateHp.Select(v => v.ToString("G4", System.Globalization.CultureInfo.InvariantCulture)));
            gates = System.Text.RegularExpressions.Regex.Replace(gates, @"public static readonly double\[\] GateHp = \{[^}]+\};", "public static readonly double[] GateHp = { " + gateValues + " };");
            File.WriteAllText(gateSource, gates, new UTF8Encoding(false));
            Console.WriteLine($"fit {pass}/4 · {(result.won ? "완주 " + result.minutes.ToString("0.0") + "분" : "완주 실패")} · 게임오버 {result.gameOvers}");
        }
        RunLadder(seed);
    }
}
