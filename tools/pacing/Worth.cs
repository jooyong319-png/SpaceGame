using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SalvageRun.Orbit.Sim;

// 📐 10-20 사장님 「스킬 효과(게임에 주는 영향) 대비 비싼 경우가 많다 · 가치에 따라 자리를 다시」
//    봇이 진행하다 청구서 k장 시점의 상태를 떠 두고, 칸마다 「다음 한 칸을 더 샀다면」 판 벌이가 몇 % 느는지 같은 난수로 비교한다.
//    본전 = 그 칸 값 ÷ (판 벌이 × 늘어난 몫) — 몇 판이면 산 값을 뽑는가. 작을수록 값어치가 크다.
//    판 벌이에 안 잡히는 칸(청구서 기한 · 주식 · 복권 · 이자 …)은 「판 밖」으로 따로 적는다.
static class Worth
{
    static object Clone(object o)
    {
        if (o == null) return null;
        var t = o.GetType();
        if (t.IsPrimitive || t.IsEnum || o is string || o is decimal) return o;
        if (t.IsArray) { var a = (Array)o; var b = Array.CreateInstance(t.GetElementType(), a.Length); for (int i = 0; i < a.Length; i++) b.SetValue(Clone(a.GetValue(i)), i); return b; }
        if (o is IList l && t.IsGenericType) { var nl = (IList)Activator.CreateInstance(t); foreach (var x in l) nl.Add(Clone(x)); return nl; }
        if (t.IsValueType) return o;
        var c = Activator.CreateInstance(t, true);
        for (var tt = t; tt != null && tt != typeof(object); tt = tt.BaseType)
            foreach (var f in tt.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                f.SetValue(c, Clone(f.GetValue(o)));
        return c;
    }
    static SweepSim Make(SweepState s, SweepMeta m, int seed)
    {
        var sim = new SweepSim((SweepState)Clone(s), (SweepMeta)Clone(m), seed);
        return sim;
    }

    // 봇 한 판 (Program.Run 안쪽 판 고리와 같다 · 관문만 노리는 판은 없음)
    static double PlayOne(SweepSim sim, int seed)
    {
        const double Dt = 0.05;
        var rng = new Random(seed * 31 + 1);
        double ax = 600, ay = 360, tx = 600, ty = 360, retarget = 0, handSeg = 0, tapHold = 0; bool segHeld = true;
        sim.SetOrbit(sim.MaxOrbit);
        sim.StartRun();
        var R = sim.R; int hb = Math.Min(SweepSim.PlanetCount, sim.S.bill); long ticks = 0;
        sim.ManualFire = Hand.On; sim.FireHeld = true;
        while (!R.over && ++ticks < 20000)
        {
            if (Hand.On)
            {
                handSeg -= Dt; if (handSeg <= 0) { handSeg = 1; segHeld = rng.NextDouble() < Hand.Held[hb]; }
                tapHold -= Dt;
                if (rng.NextDouble() < Hand.Rate[hb] * Dt) { tapHold = 0.1; sim.FireHeld = true; sim.PressFire(); }
                sim.FireHeld = segHeld || tapHold > 0;
            }
            else sim.MouseHeld = ((int)R.t) % 2 == 0;
            retarget -= Dt;
            if (sim.ClawR <= 0)
            {
                if (retarget <= 0) { retarget = 0.4; Program.Nearest(sim, ax, ay, ref tx, ref ty); }
                double kk = Math.Min(1, Dt * 12); ax += (tx - ax) * kk; ay += (ty - ay) * kk;
            }
            else
            {
                if (retarget <= 0) { retarget = 1.5; Program.Densest(sim, rng, ref tx, ref ty); }
                double k = Math.Min(1, Dt * 3); ax += (tx - ax) * k; ay += (ty - ay) * k;
            }
            bool cast = false;
            if (!R.holding && R.shots > 0 && R.t > 3 && R.fuel > 4 && rng.NextDouble() < Dt / 2.5) { Program.Densest(sim, rng, ref tx, ref ty); ax = tx; ay = ty; cast = true; }
            sim.Tick(Dt, ax, ay, true, cast);
            while (sim.Events.Count > 0) sim.Events.Dequeue();
        }
        return R.Earned;
    }

    static readonly HashSet<string> OffRun = new HashSet<string> { "e_talk", "e_guard", "e_save", "e_used", "e_shop", "q_tour", "l_more", "l_luck", "l_free", "l_jack", "l_wild", "l_again", "x_bh_eco", "w_hub" };

    // 앞 칸(선행 · 자리 부모의 그 칸 단계)을 채운다 — 바꿨으면 true
    static bool Fill(SweepState s, int i, int depth)
    {
        if (depth > 30) return false;
        bool ch = false; var n = SweepSim.Nodes[i];
        foreach (var p in n.par) { int pi = Array.FindIndex(SweepSim.Nodes, x => x.id == p); if (pi < 0) continue; if (s.lv[pi] <= 0) { s.lv[pi] = SweepSim.TileLv(pi, 1); ch = true; } ch |= Fill(s, pi, depth + 1); }
        if (SweepSim.Layout.TryGetValue(n.id, out var pl) && pl.par != "R")
        {
            int pi = Array.FindIndex(SweepSim.Nodes, x => x.id == pl.par);
            if (pi >= 0) { int need = SweepSim.TileLv(pi, Math.Max(1, pl.tile)); if (s.lv[pi] < need) { s.lv[pi] = need; ch = true; } ch |= Fill(s, pi, depth + 1); }
        }
        return ch;
    }

    // 📐 10-20 새 배치 (시안) — RELAYOUT=1 이면 봇 시작 때 적용해 지금 배치와 비교한다
    public static readonly (string id, string par, int tile, int x, int y, int dx, int dy, string[] need)[] Moves =
    {
        ("b_ignite", "b_tank", 2, 2, 2, 1, 0, new[] { "b_tank" }),
        ("d_fix", "d_spd", 3, 5, 2, 1, 0, new[] { "d_spd" }),
        ("d_mag", "d_fix", 3, 5, 3, 1, 0, new[] { "d_fix" }),
        ("q_lazy", "d_fix", 3, 8, 2, 0, 0, null),
        ("x_drone_bh", "d_fix", 3, 9, 2, 0, 0, null),
        ("b_pf", "b_n", 4, 1, 5, 1, 0, new[] { "b_n" }),
        ("b_cap", "b_pr", 5, 6, 5, 1, 0, new[] { "b_pr" }),
        ("b_br", "b_pf", 3, 3, 6, 0, 1, new[] { "b_pf" }),
        ("b_chain", "b_pf", 4, 4, 6, 1, 0, new[] { "b_pf" }),
        ("q_meteor", "b_chain", 5, 9, 6, 0, 0, null),
        ("b_pack", "b_chain", 5, 9, 7, 0, 1, new[] { "b_chain" }),
        ("q_sling", "b_pack", 5, 9, 12, 0, 0, null),
        ("c_magnet", "c_rad", 1, 2, -3, 0, -1, null),
        ("x_claw_arm", "c_magnet", 3, 2, -6, 0, 0, null),
        ("e_brink", "e_att", 4, -5, 6, -1, 0, new[] { "e_att" }),
        ("m_fuel", "c_find", 5, -11, 0, -1, 0, new[] { "c_find" }),
    };
    public static void Apply()
    {
        foreach (var m in Moves)
        {
            SweepSim.Layout[m.id] = new SweepSim.TreeSpot { par = m.par, tile = m.tile, x = m.x, y = m.y, dx = m.dx, dy = m.dy };
            if (m.need != null) { int i = Array.FindIndex(SweepSim.Nodes, n => n.id == m.id); SweepSim.Nodes[i].par = m.need; }
        }
        foreach (var f in new[] { "firstEff", "zone" }) typeof(SweepSim).GetField(f, BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
    }

    public static void Costs()
    {
        var sim = new SweepSim(null, null, 1);
        foreach (var m in Moves) { int i = Array.FindIndex(SweepSim.Nodes, n => n.id == m.id); Console.WriteLine($"COST\t{m.id}\t{SweepSim.Nodes[i].name}\t{sim.CostOf(i, 0):0}\t{SweepSim.Zone[i]}"); }
    }

    public static void Run(int reps)
    {
        int[] stages = { 1, 3, 6, 8 };                                       // 청구서 2장째 · 5장째 · 9장째를 갚으려는 때
        var snaps = new List<(int bill, SweepState s, SweepMeta m)>();
        int si = 0;
        Program.ShopHook = sim =>
        {
            if (si >= stages.Length) return true;
            if (sim.S.bill >= stages[si]) { snaps.Add((sim.S.bill, (SweepState)Clone(sim.S), (SweepMeta)Clone(sim.M))); si++; }
            return si >= stages.Length;
        };
        Program.RunQuiet(8);
        Program.ShopHook = null;
        Console.WriteLine($"📐 칸 값어치 — 판 {reps}번씩 같은 난수로 비교 · 본전 = 칸 값 ÷ 늘어난 판 벌이 (판 수, 작을수록 좋음)");
        Console.WriteLine("ROW\tstage\tid\tname\tlv\tmax\tcost\tbase\tgain%\tpayback\tnote");
        foreach (var (bill, s, m) in snaps)
        {
            double Avg(SweepState st) { double t = 0; for (int k = 1; k <= reps; k++) t += PlayOne(Make(st, m, 1000 + k), k); return t / reps; }
            double baseE = Avg(s);
            var probe = Make(s, m, 1);
            Console.WriteLine($"## 청구서 {bill + 1}장째 · 판 벌이 {baseE:N0} · 돈 {s.cash:N0} · 행성 {SweepSim.Orbits[probe.MaxOrbit].name}");
            for (int i = 0; i < SweepSim.NodeCount; i++)
            {
                var n = SweepSim.Nodes[i];
                if (n.id.StartsWith("p_") || SweepSim.Retired(i) || s.lv[i] >= n.max) continue;
                int nt = probe.NextTile(i); int to = SweepSim.TileLv(i, nt);
                double cost = probe.TileCost(i);
                var s1 = (SweepState)Clone(s); bool filled = Fill(s1, i, 0);      // 앞 칸이 없으면 앞 칸부터 채운 상태가 기준 (무기 없이 무기 강화를 재면 0)
                var s2 = (SweepState)Clone(s1); s2.lv[i] = Math.Min(n.max, Math.Max(to, s1.lv[i] + 1));
                bool off = OffRun.Contains(n.id);
                double b1 = off || !filled ? baseE : Avg(s1);
                double e = off ? b1 : Avg(s2);
                double g = e / Math.Max(1, b1) - 1;
                double pay = g > 0.002 ? cost / (baseE * g) : double.PositiveInfinity;
                string st = probe.State(i).ToString();
                Console.WriteLine($"ROW\t{bill + 1}\t{n.id}\t{n.name}\t{s.lv[i]}->{to}\t{n.max}\t{cost:0}\t{baseE:0}\t{g * 100:0.0}\t{(double.IsInfinity(pay) ? "∞" : pay.ToString("0.0"))}\t{(off ? "판밖" : "")}{st}");
            }
        }
    }

    // 🔫 11-10 사장님 「주무기(형태)가 초반에 너무 셈 · 바꾸는 순간 말이 안 되는 성능」 — 같은 상태 · 같은 난수로 보조 무기 길 / 주포만(형태 없음) / 형태 여섯의 판 벌이 · 관문 한 방
    public static void Forms(int reps)
    {
        int[] stages = { 1, 2, 3, 5, 7 };
        var snaps = new List<(int bill, SweepState s, SweepMeta m)>();
        int si = 0;
        Program.ShopHook = sim =>
        {
            if (si >= stages.Length) return true;
            if (sim.S.bill >= stages[si] && sim.BranchOpen | sim.GeneralChosen) { snaps.Add((sim.S.bill, (SweepState)Clone(sim.S), (SweepMeta)Clone(sim.M))); si++; }
            return si >= stages.Length;
        };
        Program.RunQuiet(8);
        Program.ShopHook = null;
        Console.WriteLine("FORM	bill	planet	path	earn	x_vs_main	gateShot");
        foreach (var (bill, s, m) in snaps)
        {
            double Avg(SweepState st) { double t = 0; for (int k = 1; k <= reps; k++) t += PlayOne(Make(st, m, 1000 + k), k); return t / reps; }
            SweepState Strip() { var c = (SweepState)Clone(s); c.genPick = false; for (int i = 0; i < SweepSim.NodeCount; i++) if (SweepSim.IsGeneralCombat(SweepSim.Nodes[i].id) || SweepSim.IsMainGunNode(SweepSim.Nodes[i].id)) c.lv[i] = 0; c.lv[SweepSim.NodeAt("t_main")] = 1; return c; }
            var probe = Make(s, m, 1); string pl = SweepSim.Orbits[probe.MaxOrbit].name;
            Console.WriteLine($"RAD	{bill + 1}	{pl}	c_rad={s.lv[SweepSim.NodeAt("c_rad")]}	ClawR={probe.ClawR:0}	laserHalfW={probe.LzHalfW:0}	pulseR={probe.ClawR:0}");
            var main = Strip(); double eMain = Avg(main);
            double eGen = Avg(s);
            Console.WriteLine($"FORM	{bill + 1}	{pl}	보조 무기 길(봇)	{eGen:0}	{eGen / Math.Max(1, eMain):0.00}	{Make(s, m, 1).GateShotDmg:0.0}");
            Console.WriteLine($"FORM	{bill + 1}	{pl}	주포만	{eMain:0}	1.00	{Make(main, m, 1).GateShotDmg:0.0}");
            foreach (var wid in new[] { "w_orb", "w_whip" }) { var c = Strip(); c.lv[SweepSim.NodeAt("t_main")] = 0; c.genPick = true; c.lv[SweepSim.NodeAt(wid)] = 1; double e = Avg(c); Console.WriteLine($"FORM	{bill + 1}	{pl}	무기 1 · {wid}	{e:0}	{e / Math.Max(1, eMain):0.00}	-"); }
            for (int f = 2; f < SweepSim.FormNode.Length; f++)
            {
                var c = Strip(); c.lv[SweepSim.NodeAt(SweepSim.FormNode[f])] = 1;
                double e = Avg(c);
                Console.WriteLine($"FORM	{bill + 1}	{pl}	{SweepSim.SpareName(f)}	{e:0}	{e / Math.Max(1, eMain):0.00}	{Make(c, m, 1).GateShotDmg:0.0}");
            }
        }
    }
}
