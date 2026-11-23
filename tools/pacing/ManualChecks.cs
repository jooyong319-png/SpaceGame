using System;
using System.Collections.Generic;
using SalvageRun.Orbit.Sim;

// 🖱 11-13 손 조작 — 전탄 착탄 지정 · 표식 (SweepSim.Manual.cs). 봇은 안 쓰니 봇 결과는 그대로여야 한다
static class ManualChecks
{
    static SweepSim Mk(int seed, params string[] lv3)
    {
        var sim = new SweepSim(null, null, seed); sim.S.planets = SweepSim.AllPlanets; sim.S.orbit = 2; sim.S.cash = 1e6;
        foreach (var id in new[] { "v_volley", "d_n" }) { int k = SweepSim.NodeAt(id); if (k >= 0) sim.S.lv[k] = 1; }
        GearKit.Weapon(sim, "w_orb").level = 1; GearKit.Weapon(sim, "w_whip").level = 1;   // 표식 지속 시험은 보조 장비 피해를 낮춰 관찰한다
        foreach (var id in lv3) sim.S.lv[SweepSim.NodeAt(id)] = 3;   // 🖱 11-14 손 조작 연계 칸
        sim.StartRun(); sim.R.fuel = sim.R.max = 60; sim.VolleyManual = true;
        for (int t = 0; t < 60; t++) sim.Tick(0.05, 480, 300, false, false);
        sim.Events.Clear();
        return sim;
    }
    static Junk Pick(SweepSim sim, double nearX, double nearY)
    {
        Junk best = null; double bd = double.MaxValue;
        foreach (var j in sim.R.junk) { if (j.dead || j.fade < 0.5 || j.sig != 0 || SweepSim.Types[j.k].big) continue; double d = (j.x - nearX) * (j.x - nearX) + (j.y - nearY) * (j.y - nearY); if (d < bd) { bd = d; best = j; } }
        return best;
    }
    public static void Run(Action<string> fail)
    {
        int inN = 0, allN = 0, procIn = 0, procAll = 0; double droneD = 0; int droneN = 0;
        for (int seed = 1; seed <= 4; seed++)
        {
            {   // ① 전탄 — 고른 자리 원 안으로
                var sim = Mk(700 + seed); var R = sim.R;
                var j = Pick(sim, 330, 260); if (j == null) { fail("전탄 착탄: 잔해가 없음"); continue; }
                double cx = j.x, cy = j.y; R.volley = 1;
                if (!sim.FireVolley(cx, cy)) { fail("전탄 착탄: 안 나감"); continue; }
                if (!R.vAim || !sim.VolleyAimed) fail("전탄 착탄: 자리 표시가 안 됨");
                double rr = sim.VolleyR + 60;
                for (int t = 0; t < 40 && R.volleyT > 0; t++)
                {
                    sim.Tick(0.05, 480, 300, false, false);
                    while (sim.Events.Count > 0) { var e = sim.Events.Dequeue(); if (e.kind != SwEv.Proc || e.k != 1) continue; allN++; double dx = e.x - cx, dy = e.y + 20 - cy; if (dx * dx + dy * dy <= rr * rr) inN++; }
                }
                R.volley = 1; sim.FireVolley();
                if (R.vAim) fail("전탄: 인자 없는 발사(봇)인데 고른 자리가 남음");
            }
            {   // ② 표식 — 보조 무기 · 드론이 그 둘레로 · 피해 ×MarkK
                var sim = Mk(800 + seed); var R = sim.R;
                var j = Pick(sim, 620, 300); if (j == null) { fail("표식: 잔해가 없음"); continue; }
                var got = sim.MarkAt(j.x, j.y);
                if (got == null) { fail("표식: 찍었는데 안 붙음"); continue; }
                j = got; j.hp = j.max = 1000000000;                                    // 오래 버티게 — 둘레로 몰리는지만 본다
                var far = Pick(sim, 300, 240); double fx = far != null ? far.x : 300, fy = far != null ? far.y : 240;   // 조준은 멀리 — 보조 무기가 조준점이 아니라 표식 쪽으로 가는지
                for (int t = 0; t < 120; t++)
                {
                    sim.Tick(0.05, fx, fy, true, false);
                    if (sim.MarkJ != j) break;
                    while (sim.Events.Count > 0) { var e = sim.Events.Dequeue(); if (e.kind != SwEv.Proc || e.k != 0) continue; procAll++; double dx = e.x - j.x, dy = e.y + 26 - j.y, lim = 170 * sim.RadK + 20; if (dx * dx + dy * dy <= lim * lim) procIn++; }
                    if (t > 40) foreach (var dr in R.drones) { droneD += Math.Sqrt((dr.x - j.x) * (dr.x - j.x) + (dr.y - j.y) * (dr.y - j.y)); droneN++; }
                }
                if (sim.MarkJ != j) fail("표식: 살아 있는데 풀림");
                if (j.max - j.hp <= 0) fail("표식: 표식 대상이 안 맞음");
                j.hp = 0; j.dead = true;
                if (sim.MarkJ != null) fail("표식: 부서졌는데 안 풀림");
                if (sim.MarkAt(-5000, -5000) != null) fail("표식: 빈 곳에 붙음");
            }
        }
        {   // 🖱 11-14 손 조작 연계 칸 — 표식 이어 붙기 · 기폭 · 밀집 착탄
            var sim = Mk(901, "h_markhop", "h_markchain", "h_salvo"); var R = sim.R;
            var j = Pick(sim, 480, 300); var got = j != null ? sim.MarkAt(j.x, j.y) : null;
            if (got == null) fail("이어 붙기: 표식이 안 붙음");
            else
            {
                int pend0 = R.pend.Count; got.hp = 1; sim.Tick(0.05, got.x, got.y, false, false);
                for (int t = 0; t < 40 && !got.dead; t++) sim.Tick(0.05, got.x, got.y, false, false);
                if (!got.dead) fail("이어 붙기: 표식 잔해가 안 부서짐");
                else if (sim.MarkJ == null || sim.MarkJ == got) fail("이어 붙기: 표식이 안 옮겨 감");
                if (sim.HopFrom != got) fail("이어 붙기: 옮겨 간 기록 없음");
            }
            R.volley = 1; var v = Pick(sim, 480, 300);
            if (v != null && sim.FireVolley(v.x, v.y)) { var n = typeof(SweepSim).GetField("mSalvoN", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(sim); if ((int)n <= 0) fail("밀집 착탄: 원 안 잔해를 못 셈"); }
            Console.WriteLine("   손 조작 연계 칸 — 표식 이어 붙기 · 기폭 · 밀집 착탄 셈");
        }
        if (allN == 0) fail("전탄 착탄: 한 발도 안 나감");
        else if (inN < allN * 0.8) fail($"전탄 착탄: 원 안 {inN}/{allN}");
        if (procAll == 0) fail("표식: 보조 무기가 안 쏨");
        else if (procIn < procAll * 0.8) fail($"표식: 보조 무기 둘레 {procIn}/{procAll}");
        double dAvg = droneN > 0 ? droneD / droneN : 0;
        if (droneN > 0 && dAvg > 120) fail($"표식: 드론이 안 몰림 (평균 {dAvg:0}px)");
        Console.WriteLine($"   전탄 원 안 {inN}/{allN} · 보조 무기 표식 둘레 {procIn}/{procAll} · 드론 평균 거리 {dAvg:0}px · 반경 {SweepSim.VolleyAimR} · 표식 ×{SweepSim.MarkK}");
    }
}
