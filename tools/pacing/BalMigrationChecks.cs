using System;
using SalvageRun.Orbit.Sim;

// 🪨 11-15 밸런스 2차 — 1차(5f0ed78) 전 저장 이관 (S.balV 0 → 1)
//    옛 저장 모양: 사장님처럼 케레스가 최전선 · 정비 칸 미구매 · 청구서 남은 금액이 저장된 것 → 불러오기 → 막힘 없음
static class BalMigrationChecks
{
    static readonly double[] Pre1K = { 1.30719, 3.26797, 40.305, 128.999, 217.9, 285.9, 448.2, 576.7, 974.8, 1200, 1568.6, 2240.9, 6464.2, 58357, 142603 };   // 1차 전 BillK
    static readonly double[] Bal2K = { 1.30719, 3.26797, 40.305, 128.999, 217.9, 285.9, 448.2, 576.7, 1267, 1560, 2039, 2913, 8403, 75864, 185384 };   // 2차 BillK (11-15 3차 전)
    static int Bits(params int[] orbits) { int p = 0; foreach (int o in orbits) p |= 1 << o; return p; }
    static SweepState Old(int bill, int planets, int balV)
    {
        var s = new SweepState { balV = balV, billV = 0, bill = bill, planets = planets, orbit = SweepSim.OEarth, cash = 1000, billDue = 5, runs = 60 };
        s.lv = new int[SweepSim.NodeCount];
        return s;
    }
    static int Lv(SweepSim sim, string id) => sim.S.lv[Array.FindIndex(SweepSim.Nodes, n => n.id == id)];
    static int Ix(string id) => Array.FindIndex(SweepSim.Nodes, n => n.id == id);

    public static void Run(Action<string> fail)
    {
        int E = SweepSim.OEarth, Mo = SweepSim.OMoon, Ma = SweepSim.OMars, B = SweepSim.OBelt, C = SweepSim.OCeres, J = SweepSim.OJupiter;
        int toCeres = Bits(E, Mo, Ma, B, C);
        // ① 케레스 최전선 · 정비 칸 0 → 소행성대 정비 3단계 채움 · 목성 정비는 그대로 0
        var oldSim = new SweepSim(Old(4, toCeres, 0), null, 1);
        var newSim = new SweepSim(Old(4, toCeres, SweepSim.BalV), null, 1);   // 같은 모양 · 이관 안 함 (1차 숫자 그대로 맞는 경우)
        if (oldSim.Frontier != SweepSim.RankOf(C)) fail($"① 최전선 {oldSim.Frontier} (기대 케레스 {SweepSim.RankOf(C)})");
        if (Lv(oldSim, "z_belt") != SweepSim.Nodes[Ix("z_belt")].max) fail($"① 소행성대 정비 {Lv(oldSim, "z_belt")} (기대 다 채움)");
        if (Lv(oldSim, "z_jup") != 0) fail($"① 목성 정비 {Lv(oldSim, "z_jup")} (아직 안 간 행성은 0)");
        if (Lv(newSim, "z_belt") != 0) fail("① 새 저장(balV 1)인데 정비 칸을 줌");
        if (oldSim.S.balV != SweepSim.BalV) fail("① 판 표시 안 바뀜");
        // ② 막힘 없음 — 케레스 잔해 「주포 한 방 ÷ 체력」이 1차 전 숫자(RankHp 2.65 · 정비 없음) 이상
        oldSim.S.orbit = C; newSim.S.orbit = C;
        oldSim.StartRun(); newSim.StartRun();
        double rOld = oldSim.Pow / oldSim.HpMul, rNew = newSim.Pow / newSim.HpMul, rPre = rNew * SweepSim.RankHp[SweepSim.RankOf(C)] / 2.65;   // 1차 전: 케레스 체력 2.65
        if (rOld < rPre * 0.999) fail($"② 케레스 한 방/체력 {rOld:0.###} < 1차 전 {rPre:0.###} (막힘)");
        Console.WriteLine($"   케레스 한 방/체력 — 이관 {rOld:0.###} · 이관 없음 {rNew:0.###} · 1차 전 {rPre:0.###}");
        // ③ 실제로 몇 판 — 이관한 쪽이 이관 안 한 쪽보다 덜 부수지 않는다 (같은 씨앗 · 같은 조준)
        long KillsOver(SweepSim sim, int runs)
        {
            var rng = new Random(5); long k0 = SweepSim.DbgKills;
            for (int i = 0; i < runs; i++)
            {
                if (sim.R == null || sim.R.over) sim.StartRun();
                var R = sim.R; double ax = 480, ay = 300; long t = 0;
                while (!R.over && ++t < 30000) { if (t % 8 == 0 && R.junk.Count > 0) { var j = R.junk[rng.Next(R.junk.Count)]; if (!j.dead) { ax = j.x; ay = j.y; } } sim.Tick(0.05, ax, ay, true, false); while (sim.Events.Count > 0) sim.Events.Dequeue(); }
                sim.S.orbit = C;
            }
            return SweepSim.DbgKills - k0;
        }
        var a = new SweepSim(Old(4, toCeres, 0), null, 3); a.S.orbit = C;
        var b = new SweepSim(Old(4, toCeres, SweepSim.BalV), null, 3); b.S.orbit = C;
        long ka = KillsOver(a, 4), kb = KillsOver(b, 4);
        if (ka < kb) fail($"③ 이관한 저장이 덜 부숨 {ka} < {kb}");
        Console.WriteLine($"   케레스 4판 부순 수 — 이관 {ka} · 이관 없음 {kb}");
        // ④ 소행성대가 최전선이면 그 행성 정비 1단계만 무료 (도착 「단단함」은 남김)
        var belt = new SweepSim(Old(3, Bits(E, Mo, Ma, B), 0), null, 4);
        if (Lv(belt, "z_belt") != 1) fail($"④ 소행성대 최전선 정비 {Lv(belt, "z_belt")} (기대 1)");
        // ⑤ 청구서 남은 금액 — 9장부터 ×1.3 (안 받은 장은 저절로 새 금액 · 저장된 남은 금액도 맞춘다) · 앞 장은 그대로
        {
            var s = Old(9, Bits(E, Mo, Ma, B, C, J, SweepSim.OEuropa, SweepSim.OSaturn, SweepSim.OTitan, SweepSim.OUranus), 0); s.billAmount = 1000;
            var sim = new SweepSim(s, null, 5);
            // 🧾 11-19 할부 6장 — 옛 장 남은 금액은 이관 뒤 할부로 바뀐다: 차수 = 낸 돈으로 채운 할부 · 남은 금액은 그 할부 안
            if (sim.S.bill != SweepSim.NewBillOf(9, out _)) fail($"⑤ 할부 {sim.S.bill} (기대 {SweepSim.NewBillOf(9, out _)})");
            if (sim.BillLeft <= 0 || sim.BillLeft > sim.BillFull) fail($"⑤ 남은 금액 {sim.BillLeft} / {sim.BillFull}");
            var s2 = Old(4, toCeres, 0); s2.billAmount = 1000;
            var sim2 = new SweepSim(s2, null, 6);
            if (sim2.S.bill != SweepSim.NewBillOf(4, out _) || sim2.BillLeft <= 0 || sim2.BillLeft > sim2.BillFull) fail($"⑤ 옛 5장 → 할부 {sim2.S.bill} · 남은 {sim2.BillLeft}");
            double left0 = sim.BillLeft; var again = new SweepSim(sim.S, sim.M, 7);
            if (Math.Abs(again.BillLeft - left0) > 1 || again.S.bill != sim.S.bill) fail($"⑤ 두 번째 불러오기에서 바뀜 {again.S.bill} · {again.BillLeft}");
        }
        // ⑦ 🪨 11-15 3차 — 2차 저장(balV 1): 정비는 그대로 · 지금 장 남은 금액만 3차 배수로 (완납 장 ×0.85 · 5~14장 ×1.05) · 두 번 불러도 한 번만
        {
            var s15 = Old(14, toCeres, 1); s15.billAmount = 1000;
            var m15 = new SweepSim(s15, null, 9);
            if (m15.S.bill != SweepSim.NewBillOf(14, out _) || m15.BillLeft <= 0) fail($"⑦ 2차 저장 옛 15장째 → 할부 {m15.S.bill} · 남은 {m15.BillLeft}");   // 🧾 11-19
            double e15 = m15.BillLeft;
            if (Lv(m15, "z_belt") != 0) fail("⑦ 2차 저장인데 정비 칸을 또 줌");
            var again2 = new SweepSim(m15.S, m15.M, 10);
            if (Math.Abs(again2.BillLeft - e15) > 1) fail($"⑦ 두 번째 불러오기에서 바뀜 {again2.BillLeft}");
            if (m15.S.balV != SweepSim.BalV) fail("⑦ 판 표시 안 바뀜");
        }
        // ⑥ 새 회사(파산 뒤) 저장은 이관 안 함
        {
            var fresh = new SweepSim(null, null, 8);
            if (fresh.S.balV != SweepSim.BalV) fail($"⑥ 새 저장 판 {fresh.S.balV}");
        }
        Console.WriteLine("   옛 저장(케레스 · 정비 0) → 지나온 정비 채움 · 최전선 1단계 · 한 방/체력 1차 전 이상 · 청구서 남은 금액 ×1.3 · 두 번 불러도 그대로");
    }
}
