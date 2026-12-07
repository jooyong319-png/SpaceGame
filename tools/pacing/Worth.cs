using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using SalvageRun.Orbit.Sim;

static class Worth
{
    const double Dt = 0.05;
    static readonly JsonSerializerOptions SaveOptions = new JsonSerializerOptions { IncludeFields = true };
    static readonly int[] Wanted = { 0, 1, 2, 3, 4, 5, 7, 8, 9, 10 };
    static readonly HashSet<string> LengthIds = new HashSet<string> { "c_fuel", "c_find", "d_fix", "e_brink", "z11_clean" };
    static readonly HashSet<string> MapIds = new HashSet<string> { "o_wide", "o_mega", "z2_storm", "z4_lens", "z6_vertical", "z8_gap", "z11_comb" };
    static readonly HashSet<string> GateIds = new HashSet<string> { "h_gate1", "f_spot", "f_execute", "x_smite", "z0_weak", "z1_weak", "z2_weak", "z3_weak", "z3_shell", "z4_split", "z4_heat", "z5_prison", "z5_wedge", "z5_weak", "z6_weak", "z7_mark", "z7_weak", "z8_merge", "z8_pincer", "z9_sun", "z9_shell", "z9_weak", "z10_nail", "z10_cut", "z10_choir", "z10_weak", "z11_weak" };
    static readonly HashSet<string> EconomyIds = new HashSet<string> { "e_shop", "e_used", "e_save", "x_compound", "x_cash", "e_tip", "e_vault", "e_att", "q_gold", "q_rock", "z0_price", "z1_vault", "z2_cash", "z3_ore", "z7_combo", "z8_box", "z8_donate", "z9_jackpot", "z10_bounty", "z10_sail", "z11_sparse" };
    static readonly HashSet<string> FeelIds = new HashSet<string> { "x_mis_load", "x_har_crit", "x_resonance", "x_eclipse", "x_drone_bh", "x_route_claw", "x_arm_drone", "x_claw_arm", "v_volley", "q_sling", "q_meteor", "c_magnet", "z0_trail", "z0_end", "z0_fuel", "z0_chain", "z1_lock", "z1_cross", "z1_ruler", "z1_reflect", "z1_slow", "z2_ice", "z2_net", "z2_patrol", "z2_scout", "z3_split", "z3_aim", "z3_fan", "z3_crack", "z4_guide", "z4_cut", "z4_link", "z5_herd", "z5_cable", "z6_suckshot", "z6_charge", "z6_grid", "z6_ice", "z7_live", "z7_minebelt", "z7_eye", "z7_fall", "z9_melt", "z11_shower", "z11_fan", "z11_sector", "z11_last" };

    internal sealed class Snapshot
    {
        public string state, meta;
        public int frontier;
    }

    internal sealed class Value
    {
        public int index, frontier, next, max, fork, side, runs;
        public string id, name, branch, planet, kind;
        public double bossBefore, bossAfter, rawBefore, rawAfter, timeBefore, timeAfter;
        public double cost, income, incomeLow, incomeHigh, metricLow, metricHigh, debrisLow, debrisHigh, gate, length, cash, debris, payback;
        public bool hasGate;
    }

    struct Sample { public double claw, drone, blast; public double income, gate, length, cash, debris, captured, crossed, overflow, suckKills, bossRuns; public bool hasGate; }

    internal static string Kind(string id)
    {
        if (LengthIds.Contains(id)) return "판 길이";
        if (MapIds.Contains(id)) return "맵";
        if (GateIds.Contains(id)) return "관문 전용";
        if (EconomyIds.Contains(id) || id.EndsWith("_market")) return "가게·경제";
        if (FeelIds.Contains(id) || id.StartsWith("w_") && (id.EndsWith("_a") || id.EndsWith("_b"))) return "손맛·연출";
        return "숫자형";
    }

    static Snapshot Capture(SweepSim sim) => new Snapshot
    {
        state = JsonSerializer.Serialize(sim.S, SaveOptions),
        meta = JsonSerializer.Serialize(sim.M, SaveOptions),
        frontier = sim.Frontier
    };

    static SweepSim Restore(Snapshot shot, int seed) => new SweepSim(
        JsonSerializer.Deserialize<SweepState>(shot.state, SaveOptions),
        JsonSerializer.Deserialize<SweepMeta>(shot.meta, SaveOptions), seed);

    internal static Snapshot Earth()
    {
        var sim = new SweepSim(null, null, 3);
        sim.PickMain(0);
        sim.S.lv[Array.FindIndex(SweepSim.Nodes, n => n.id == "e_val")] = 1;
        sim.S.gateWait = 0;
        sim.SetOrbit(sim.MaxOrbit);
        return Capture(sim);
    }

    static List<Snapshot> Opened()
    {
        var found = new Dictionary<int, Snapshot>();
        Program.quiet = true;
        try { Program.Run(3, false, 0, sim => { if (!found.ContainsKey(sim.Frontier)) found.Add(sim.Frontier, Capture(sim)); }); }
        finally { Program.quiet = false; }
        return Wanted.Where(found.ContainsKey).Select(f => found[f]).ToList();
    }

    static Sample Play(Snapshot shot, int index, int seed, bool second = false, bool aimWeak = true, List<(double x, double y, bool cast)> replay = null, bool record = false)
    {
        var sim = Restore(shot, seed);
        if (index >= 0)
        {
            double cash = sim.S.cash;
            sim.S.cash = Math.Max(cash, sim.TileCost(index));
            if (!sim.Buy(index)) throw new InvalidOperationException("구매 실패: " + SweepSim.Nodes[index].id);
            sim.S.cash = cash;
        }
        sim.S.gateWait = 0; // 시험용: 도착 후 대기 3판을 건너뛰고 관문 판을 잰다.
        sim.SetOrbit(sim.MaxOrbit);
        double cashStart = sim.S.cash;
        sim.StartRun();
        var r = sim.R;
        if (r.over) return new Sample();
        var total = new Sample { hasGate = sim.GateJunk != null, debris = r.junk.Count(d => !d.dead && d.sig != SweepSim.GateSig) };
        var hand = new Random(seed * 7919 + 17);
        double ax = 600, ay = 360, tx = ax, ty = ay, retarget = 0;
        bool gateRun = total.hasGate && hand.NextDouble() < (sim.S.gateRuns <= 2 ? 1 : sim.S.gateRuns <= 3 ? .9 : .05);
            sim.ManualFire = true; sim.FireHeld = true;
            long ticks = 0;
            while (!r.over && ++ticks <= 20000)
            {
                retarget -= Dt;
                var gj = gateRun ? sim.GateJunk : null;
                if (gj != null) { if (aimWeak && sim.WeakVisible && sim.WeakOpen) sim.WeakPoint(out tx, out ty); else { tx = gj.x; ty = gj.y; } double k = Math.Min(1, Dt * 8); ax += (tx - ax) * k; ay += (ty - ay) * k; }
                else { if (retarget <= 0) { retarget = .5; Program.Densest(sim, hand, ref tx, ref ty); } double k = Math.Min(1, Dt * 3); ax += (tx - ax) * k; ay += (ty - ay) * k; }
                bool cast = !r.holding && r.shots > 0 && r.t > 3 && r.fuel > 4 && hand.NextDouble() < Dt / 2.5;
                if (replay != null) { if (record) replay.Add((ax, ay, cast)); else { var input = replay[Math.Min((int)ticks - 1, replay.Count - 1)]; ax = input.x; ay = input.y; cast = input.cast; } }
                sim.Tick(Dt, ax, ay, true, cast);
                while (sim.Events.Count > 0) sim.Events.Dequeue();
            }
        total.bossRuns = sim.Frontier > shot.frontier ? 1 : 3;
        if (replay == null && total.hasGate && total.bossRuns == 3 && !second && !sim.S.dead)
        {
            var next = Play(Capture(sim), -1, seed + 101, true, aimWeak);
            if (next.bossRuns == 1) total.bossRuns = 2;
        }
        total.claw = r.earnClaw; total.drone = r.earnDrone; total.blast = r.earnBlast; total.income = r.Earned; total.gate = r.gateDmgDone; total.length = r.t;
        total.cash = sim.S.cash - cashStart; total.captured = r.pullCaptured; total.crossed = r.pullCrossed; total.overflow = r.pullOverflow; total.suckKills = r.suckKills;
        return total;
    }

    static double Change(double before, double after) => before == 0 ? (after == 0 ? 0 : double.PositiveInfinity) : (after / before - 1) * 100;
    static (double low, double high) Interval(Sample[] before, Sample[] after, Func<Sample, double> metric)
    {
        double baseline = before.Average(metric);
        if (baseline == 0) return (double.NaN, double.NaN);
        var differences = Enumerable.Range(0, before.Length).Select(j => metric(after[j]) - metric(before[j])).ToArray();
        double mean = differences.Average();
        double se = differences.Length > 1 ? Math.Sqrt(differences.Sum(d => (d - mean) * (d - mean)) / (differences.Length - 1) / differences.Length) : 0;
        double a = (mean - 1.96 * se) / baseline * 100, b = (mean + 1.96 * se) / baseline * 100;
        return (Math.Min(a, b), Math.Max(a, b));
    }

    internal static Value Measure(Snapshot shot, int index, int n)
    {
        var sim = Restore(shot, 100003 + shot.frontier * 1009);
        var state = sim.State(index);
        if (SweepSim.Retired(index) || SweepSim.Nodes[index].id.StartsWith("p_") || state != NodeSt.Can && state != NodeSt.Poor) return null;
        var before = new Sample[n]; var after = new Sample[n];
        for (int j = 0; j < n; j++)
        {
            int seed = 100003 + shot.frontier * 1009 + j;
            before[j] = Play(shot, -1, seed); after[j] = Play(shot, index, seed);
        }
        double oldIncome = before.Average(x => x.income);
        double newIncome = after.Average(x => x.income);
        double gain = newIncome - oldIncome;
        var incomeCi = Interval(before, after, x => x.income);
        string kind = Kind(SweepSim.Nodes[index].id);
        var metricCi = Interval(before, after, kind == "판 길이" ? x => x.length : kind == "관문 전용" ? x => x.gate : kind == "가게·경제" ? x => x.cash : x => x.income);
        var debrisCi = Interval(before, after, x => x.debris);
        int fork = sim.ForkOf(index);
        return new Value
        {
            bossBefore = before.Average(x => x.bossRuns), bossAfter = after.Average(x => x.bossRuns), rawBefore = oldIncome, rawAfter = newIncome, timeBefore = before.Average(x => x.length), timeAfter = after.Average(x => x.length),
            index = index, frontier = shot.frontier, id = SweepSim.Nodes[index].id, name = SweepSim.Nodes[index].name,
            branch = SweepSim.Nodes[index].branch, planet = SweepSim.Orbits[SweepSim.OrbitOrder[shot.frontier]].name,
            kind = kind,
            next = sim.PurchaseLevel(index), max = SweepSim.Nodes[index].max, cost = sim.TileCost(index),
            fork = fork, side = sim.SideOf(index), runs = n, hasGate = before.Any(x => x.hasGate),
            income = Change(oldIncome, newIncome),
            incomeLow = incomeCi.low, incomeHigh = incomeCi.high,
            metricLow = metricCi.low, metricHigh = metricCi.high,
            debrisLow = debrisCi.low, debrisHigh = debrisCi.high,
            gate = Change(before.Average(x => x.gate), after.Average(x => x.gate)),
            length = Change(before.Average(x => x.length), after.Average(x => x.length)),
            cash = Change(before.Average(x => x.cash), after.Average(x => x.cash)),
            debris = Change(before.Average(x => x.debris), after.Average(x => x.debris)),
            payback = gain > 0 ? sim.TileCost(index) / gain : double.PositiveInfinity
        };
    }

    static string Num(double x) => double.IsNaN(x) ? "-" : double.IsPositiveInfinity(x) ? "∞" : double.IsNegativeInfinity(x) ? "-∞" : x.ToString("0.##", CultureInfo.InvariantCulture);
    internal static void P5()
    {
        Directory.CreateDirectory(Path.Combine("tools", "pacing", "out"));
        using var file = new StreamWriter(Path.Combine("tools", "pacing", "out", "p5-worth.tsv"), false, new UTF8Encoding(false));
        void Line(string value) { Console.WriteLine(value); file.WriteLine(value); }
        Line("행성\tid\t이름\t종류\t수입%\t관문피해%\t판길이%\t현금%\t잔해수%\tN\t보스판OFF\t보스판ON");
        for (int i = 221; i < SweepSim.NodeCount; i++)
        {
            var node = SweepSim.Nodes[i]; int zone = SweepSim.Zone[i];
            var sim = new SweepSim(null, null, 6100 + i); sim.PickMain(0); sim.S.cash = 1e12;
            for (int z = 1; z <= zone; z++) sim.S.planets |= 1 << SweepSim.OrbitOrder[z];
            sim.SetOrbit(sim.MaxOrbit);
            var seen = new HashSet<int>();
            void Parents(int k)
            {
                if (!seen.Add(k)) return;
                var parents = new List<int>();
                if (sim.HasChain(k)) { int p = sim.ChainParentIndex(k); if (p >= 0) parents.Add(p); foreach (string id in sim.ChainExternal(k)) parents.Add(Array.FindIndex(SweepSim.Nodes, n => n.id == id)); }
                else foreach (string id in SweepSim.Nodes[k].par) parents.Add(Array.FindIndex(SweepSim.Nodes, n => n.id == id));
                foreach (int p in parents) { Parents(p); sim.S.lv[p] = Math.Max(1, sim.S.lv[p]); }
            }
            Parents(i); if (node.id == "z4_cut") sim.S.lv[Array.FindIndex(SweepSim.Nodes, n => n.id == "n_seed")] = 1;
            if (zone >= 8)
            {
                foreach (string core in new[] { "c_pow", "c_rad", "c_fuel", "d_n", "n_seed", "b_n" }) sim.S.lv[Array.FindIndex(SweepSim.Nodes, n => n.id == core)] = core == "c_pow" ? 6 : core == "d_n" ? 3 : 1;   // 임시값: 같은 행성 공용 기준 장비
                if (node.id == "z8_merge" || node.id == "z8_pincer" || node.id == "z10_choir") sim.S.lv[Array.FindIndex(SweepSim.Nodes, n => n.id == "f_spot")] = 1;
                if (node.id == "z11_last" || node.id == "z10_choir") foreach (string weapon in new[] { "w_laser", "w_frz", "v_volley" }) sim.S.lv[Array.FindIndex(SweepSim.Nodes, n => n.id == weapon)] = 1;
                sim.S.cash = 100000; sim.S.savedShellBudget = 100;   // 임시값: 잔금과 이전 판 적립 예산
            }
            var value = Measure(Capture(sim), i, 12);
            Line(string.Join("\t", SweepSim.ZoneName[zone], node.id, node.name, Kind(node.id), value == null ? "구매 불가" : Kind(node.id) == "관문 전용" ? "-" : Num(value.income), value == null ? "-" : Num(value.gate), value == null ? "-" : Num(value.length), value == null || Kind(node.id) == "관문 전용" ? "-" : Num(value.cash), value == null ? "-" : Num(value.debris), value == null ? "0" : "12", value == null || Kind(node.id) != "관문 전용" ? "-" : Num(value.bossBefore), value == null || Kind(node.id) != "관문 전용" ? "-" : Num(value.bossAfter)));
            if (node.id == "z7_weak" && value != null) Line("# z7_weak 원자료: 수입 " + Num(value.rawBefore) + " → " + Num(value.rawAfter) + ", 판 시간 " + Num(value.timeBefore) + " → " + Num(value.timeAfter) + ", 보스 판 " + Num(value.bossBefore) + " → " + Num(value.bossAfter) + " (3은 2판 내 미격파)");
            if (node.id == "z11_shower" || node.id == "z11_fan" || node.id == "z11_sector")
            {
                var before = new List<Sample>(); var after = new List<Sample>();
                for (int seed = 0; seed < 12; seed++) { var inputs = new List<(double x, double y, bool cast)>(); var snapshot = Capture(sim); before.Add(Play(snapshot, -1, 111000 + seed, replay: inputs, record: true)); after.Add(Play(snapshot, i, 111000 + seed, replay: inputs)); }
                Line("# fixed-replay " + node.id + " income " + Num(before.Average(x => x.income)) + " -> " + Num(after.Average(x => x.income)) + " (" + Num(Change(before.Average(x => x.income), after.Average(x => x.income))) + "%) captured " + Num(before.Average(x => x.captured)) + " -> " + Num(after.Average(x => x.captured)) + " overflow " + Num(before.Average(x => x.overflow)) + " -> " + Num(after.Average(x => x.overflow)) + " claw " + Num(before.Average(x => x.claw)) + " -> " + Num(after.Average(x => x.claw)) + " drone " + Num(before.Average(x => x.drone)) + " -> " + Num(after.Average(x => x.drone)) + " blast " + Num(before.Average(x => x.blast)) + " -> " + Num(after.Average(x => x.blast)));
            }
            if (node.id == "z7_weak")
            {
                var shot = Capture(sim);
                var fixedOff = Enumerable.Range(0, 12).Select(j => Play(shot, -1, 100003 + zone * 1009 + j, aimWeak: false)).ToArray();
                var fixedOn = Enumerable.Range(0, 12).Select(j => Play(shot, i, 100003 + zone * 1009 + j, aimWeak: false)).ToArray();
                Line("# z7_weak 동일 중심 조준: 수입 " + Num(fixedOff.Average(x => x.income)) + " → " + Num(fixedOn.Average(x => x.income)) + ", 관문 피해 " + Num(fixedOff.Average(x => x.gate)) + " → " + Num(fixedOn.Average(x => x.gate)));
            }
        }
    }
    internal static void P5Pull()
    {
        Console.WriteLine("id\ton\tincome\tcaptured\tcenterCross\toverflow\tsuckKills");
        foreach (string id in new[] { "z4_lens", "z6_suckshot" })
        {
            var sim = new SweepSim(null, null, 9001); sim.PickMain(0); int zone = id == "z4_lens" ? 4 : 6;
            for (int z = 1; z <= zone; z++) sim.S.planets |= 1 << SweepSim.OrbitOrder[z];
            sim.SetOrbit(sim.MaxOrbit);
            foreach (string parent in new[] { "b_n", "b_pr", "b_cap", "c_pow" }) sim.S.lv[Array.FindIndex(SweepSim.Nodes, n => n.id == parent)] = 1;
            foreach (int on in new[] { 0, 1 })
            {
                sim.S.lv[Array.FindIndex(SweepSim.Nodes, n => n.id == id)] = on;
                var samples = Enumerable.Range(0, 12).Select(j => Play(Capture(sim), -1, 100003 + zone * 1009 + j)).ToArray();
                Console.WriteLine(string.Join("\t", id, on, Num(samples.Average(x => x.income)), Num(samples.Average(x => x.captured)), Num(samples.Average(x => x.crossed)), Num(samples.Average(x => x.overflow)), Num(samples.Average(x => x.suckKills))));
            }
        }
    }
    static string Label(Value x) => x.planet + "/" + x.id;
    static string List(IEnumerable<Value> values) { var labels = values.Select(Label).ToArray(); return labels.Length == 0 ? "없음" : string.Join(", ", labels); }
    static bool NoDifference(Value v) => !double.IsNaN(v.incomeLow) && v.incomeLow <= 0 && v.incomeHigh >= 0;
    static double Metric(Value v) => v.kind == "판 길이" ? v.length : v.kind == "관문 전용" ? v.gate : v.kind == "가게·경제" ? v.cash : v.income;

    internal static void Run(int n)
    {
        var timer = Stopwatch.StartNew();
        var shots = Opened();
        Directory.CreateDirectory(Path.Combine("tools", "pacing", "out"));
        string path = Path.Combine("tools", "pacing", "out", "worth.tsv");
        using var file = new StreamWriter(path, false, new UTF8Encoding(false));
        void Line(string s) { Console.WriteLine(s); file.WriteLine(s); file.Flush(); }
        Line("행성\tid\t이름\t종류\t상자(branch)\t갈림 쪽\t단계(다음/최대)\t값\t판 수입 변화 %\t판 수입 95% 하한\t판 수입 95% 상한\t판 수입 판정\t관문 피해 변화 %\t판 길이(연료 초) 변화 %\t판 끝 돈 변화 %\t잔해 수 변화 %\t본전 판 수\t실측 판 수");
        var values = new List<Value>();
        foreach (var shot in shots)
        {
            var sim = Restore(shot, 100003 + shot.frontier * 1009);
            for (int i = 0; i < SweepSim.NodeCount; i++)
            {
                var st = sim.State(i);
                if (SweepSim.Retired(i) || SweepSim.Nodes[i].id.StartsWith("p_") || st != NodeSt.Can && st != NodeSt.Poor) continue;
                var v = Measure(shot, i, n); values.Add(v);
                string side = v.fork < 0 ? "-" : SweepSim.ForkNames[v.fork] + ":" + SweepSim.ForkSideNames[v.fork, v.side];
                Line(string.Join("\t", v.planet, v.id, v.name, v.kind, v.branch, side, v.next + "/" + v.max, Num(v.cost), v.kind == "관문 전용" ? "-" : Num(v.income), v.kind == "관문 전용" ? "-" : Num(v.incomeLow), v.kind == "관문 전용" ? "-" : Num(v.incomeHigh), double.IsNaN(v.incomeLow) ? "판정 불가" : NoDifference(v) ? "차이 없음(잡음)" : "차이 있음", v.hasGate ? Num(v.gate) : "-", Num(v.length), v.kind == "관문 전용" ? "-" : Num(v.cash), Num(v.debris), v.kind == "숫자형" ? Num(v.payback) : "-", v.runs));
            }
        }
        foreach (var group in values.GroupBy(v => v.kind))
        {
            var a = group.ToList(); Line("# 종류\t" + group.Key + "\t" + a.Count + "칸");
            if (group.Key == "숫자형")
            {
                Line("# 상위\t" + List(a.OrderByDescending(v => v.income).Take(5)));
                Line("# 하위\t" + List(a.OrderBy(v => v.income).Take(5)));
                Line("# 효과 0(잡음)\t" + List(a.Where(NoDifference)));
                Line("# 본전 1판 이하\t" + List(a.Where(v => v.payback <= 1)));
                Line("# 본전 20판 이상\t" + List(a.Where(v => v.payback >= 20)));
            }
            else if (group.Key == "손맛·연출") Line("# 참고(수치 판정 없음)\t" + string.Join(", ", a.Select(v => Label(v) + " 수입 " + Num(v.income) + "% 관문 " + (v.hasGate ? Num(v.gate) : "-") + "%")));
            else Line("# 특수 지표\t" + string.Join(", ", a.Select(v => Label(v) + " " + (group.Key == "맵" ? "수입 " + Num(v.income) + "% 잔해 " + Num(v.debris) : Num(Metric(v))) + "%")));
            foreach (var g in a.Where(v => v.fork >= 0).GroupBy(v => (v.frontier, v.fork)))
            {
                var left = g.Where(v => v.side == 0).OrderBy(v => v.index).FirstOrDefault();
                var right = g.Where(v => v.side == 1).OrderBy(v => v.index).FirstOrDefault();
                if (left == null || right == null) continue;
                bool similar = left.metricLow <= right.metricHigh && right.metricLow <= left.metricHigh;
                if (group.Key == "맵") similar &= left.debrisLow <= right.debrisHigh && right.debrisLow <= left.debrisHigh;
                string comparison = double.IsNaN(left.metricLow) || double.IsNaN(right.metricLow) ? "판정 불가" : similar ? "비슷" : "차이";
                Line("# 갈림\t" + left.planet + "\t" + SweepSim.ForkNames[left.fork] + "\t" + left.id + " " + Num(Metric(left)) + "%\t" + right.id + " " + Num(Metric(right)) + "%\t" + comparison);
            }
        }
        Line("# 측정\t" + values.Count + "칸\t" + Num(timer.Elapsed.TotalSeconds) + "초\tN=" + n);
    }
}
