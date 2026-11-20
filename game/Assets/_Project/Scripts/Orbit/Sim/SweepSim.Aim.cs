using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        /// <summary>🎯 약점 탐지기 — 약점 점 자리 (3초마다 옮김)</summary>
        public void WeakPt(Junk d, out double wx, out double wy)
        {
            double a = d.id * 2.39 + Math.Floor((R != null ? R.t : 0) / 3) * 1.7, rr = Rad(d) * 0.6;
            wx = d.x + Math.Cos(a) * rr; wy = d.y + Math.Sin(a) * rr * 0.8;
        }
        public bool HasWeak(Junk d) => Part("weak") > 0 && !d.dead && d.max >= 3 && d.sig != GateSig;
        /// <summary>😮‍💨 숨 고르기 — 마지막 기본 공격 뒤 1초부터 차서 3초에 가득 (0~1)</summary>
        public double BreathFrac => R == null || Lv("c_breath") <= 0 ? 0 : Math.Max(0, Math.Min(1, (R.t - R.lastShot - 1) / 2));
        /// <summary>🎯 현상금 — 판 5초부터 잔해 하나에 표 · 15초 안에 못 깨면 옮김 · 판마다 한 번</summary>
        void BountyTick(double dt)
        {
            var r = R; if (Lv("e_bounty") <= 0 || r.bountyDone || r.t < 5) return;
            r.bountyT -= dt;
            if (r.bountyJ != null && !r.bountyJ.dead && r.bountyT > 0) return;
            if (r.bountyJ != null) r.bountyJ.bounty = false;
            Junk pick = null; int seen = 0;
            foreach (var d in r.junk) { if (d.dead || d.sig == GateSig || d.fade < 0.9 || d.convoy) continue; seen++; if (rng.Next(seen) == 0) pick = d; }
            r.bountyJ = pick; r.bountyT = 15;
            if (pick != null) { pick.bounty = true; Emit(SwEv.Pop, pick.x, pick.y - 18, 0, 4, Loc.T("현상금!")); }
        }
    }
}
