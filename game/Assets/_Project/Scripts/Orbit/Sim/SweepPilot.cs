using System;

namespace SalvageRun.Orbit.Sim
{
    // Player AUTO and headless tests share this controller. No hidden income or aim bonuses.
    public sealed class SweepPilot
    {
        SweepRun run;
        Junk target, ordered;
        double nextPick, lastDamage;
        bool salvageAfterFailedGate;
        int hp;
        public void Order(SweepSim sim, double x, double y)
        {
            ResetRun(sim);
            ordered = null; double near = 90 * 90;
            foreach (var j in run.junk)
            {
                if (!Valid(sim, j)) continue;
                double d = (j.x - x) * (j.x - x) + (j.y - y) * (j.y - y);
                if (d < near) { near = d; ordered = j; }
            }
            nextPick = 0;
        }
        void ResetRun(SweepSim sim)
        {
            var r = sim.R;
            if (run == r) return;
            // A failed full boss attempt yields little upgrade money. Spend the next run
            // collecting salvage, then retry. Explicit player orders always override this.
            var previous = sim.LastRun;
            salvageAfterFailedGate = previous != null && previous != r   // 🚀 11-13 항해 — 판마다 지구 출발이라 출발 행성 비교를 뺌 (gateStart/EndHp 는 가장 먼 행성 관문만 셈)
                && previous.gateStartHp > 0 && previous.gateEndHp > 0 && previous.gateStartHp - previous.gateEndHp > 0;
            // A farming run also sees the gate, but does not spend sustained time attacking it.
            salvageAfterFailedGate &= previous != null && previous.gateAimT > previous.t * .4;
            run = r; target = ordered = null; nextPick = lastDamage = 0; hp = 0;
        }
        static bool Valid(SweepSim s, Junk j) => j != null && !j.dead && j.fade >= .5 && (j.sig != SweepSim.GateSig || s.GateReady);
        public void Aim(SweepSim sim, double dt, out double x, out double y)
        {
            ResetRun(sim);
            x = run.ax; y = run.ay;
            if (run.over) return;
            if (!Valid(sim, ordered)) ordered = ordered != null && ordered == sim.HopFrom && Valid(sim, sim.HopTo) ? sim.HopTo : null;   // 🖱 11-14 표식 이어 붙기 — 옮겨 간 표식을 따라간다 (봇은 표식이 없어 늘 null)
            if (target != null && target.hp < hp) lastDamage = run.t;
            if (run.t >= nextPick || !Valid(sim, target) || ordered != null && ordered != target)
            {
                nextPick = run.t + .25;
                Junk best = ordered; double score = best == null ? -1 : double.MaxValue;
                foreach (var j in run.junk)
                {
                    if (!Valid(sim, j)) continue;
                    double dist = Math.Sqrt((j.x - x) * (j.x - x) + (j.y - y) * (j.y - y));
                    double value = j.k == SweepSim.Vault ? 6 : j.k == SweepSim.Fuel || j.k == SweepSim.Rocket ? 3 : j.k == SweepSim.Big ? 2 : 1;
                    if (j.bounty || j.convoy) value *= 2;
                    int clustered = 0;
                    foreach (var other in run.junk)
                        if (!other.dead && (other.x-j.x)*(other.x-j.x)+(other.y-j.y)*(other.y-j.y) < 6400) clustered++;
                    double sc = (value + Math.Min(12, clustered) * .5) / (1 + dist / 240);
                    if (j.sig == SweepSim.GateSig) sc = salvageAfterFailedGate && sim.Rank == sim.Frontier || !sim.GateWorth ? -1 : sim.GateShielded ? 10 : 1000;   // 🧾 11-19 방어막이 없어져 한 판에 못 깰 최전선 관문은 미룸 (GateWorth)
                    if (j.sig == SweepSim.GenSig && sim.GateReady) sc = salvageAfterFailedGate ? -1 : 2000;
                    if (j == target) sc *= 1.2;
                    // A stalled normal target must not monopolize the cursor. Bosses remain objectives.
                    if (j == target && j.sig < SweepSim.GateSig && run.t-lastDamage > 2.5) sc *= .05;
                    if (sc > score) { score = sc; best = j; }
                }
                if (best != target) { target = best; lastDamage = run.t; }
            }
            double tx = target != null ? target.x : x, ty = target != null ? target.y : y;
            if (ordered == null && (target == null || target.sig != SweepSim.GenSig))
            {
                if (sim.EarlyOn && (!sim.GateReady || !sim.GateWorth)) { tx = run.emX; ty = run.emY; }
                if (sim.CalOn) { tx = run.calX; ty = run.calY; }
                if (sim.KnotOn && !run.holding) { tx = run.knotX; ty = run.knotY; }
            }
            double dx = tx-x, dy = ty-y, len = Math.Sqrt(dx*dx+dy*dy), step = 600 * Math.Max(0, Math.Min(.1, dt));
            if (len > 0) { double k = Math.Min(1, step/len); x += dx*k; y += dy*k; }
            hp = target != null ? target.hp : 0;
        }
    }
}
