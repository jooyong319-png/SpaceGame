using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public double FrzMul => (2 + (FamT(FamFrost) >= 1 ? 0.5 : 0)) * (1 + Part("frz"));

        // ❄ 냉동선 — 무기고 냉동 빔을 매번 쏜다. 한 방은 약하고, 냉동 빔 줄(강화 · 각성 · 특화 · 3단계)이 그대로 세게 한다 (09-27)
        public static double FrostGap = 0.3, FrostK = 0.34, FrostGateK = 0.9, FrostHold = 1.0;   // 10-19 사장님 소감 14 · 16 「냉동선이 너무 셈 · 깨고도 돈이 남음」 FrostK 0.42 → 0.34
        public double FrostR => RadK * awkRad * (44 + 6 * Lv("c_rad")) * (1 + Part("rad")) * (1 + 0.04 * Up(2)) * (FamT(FamFrost) >= 2 ? 1.2 : 1) * (1 + Part("frost"));
        void FrostShot()
        {
            var r = R; double cx = r.ax, cy = r.ay, rad = FrostR, hold = (FrostHold + 0.5 * FLv('a')) * (1 + GearCurrentLine("cool"));
            bool crit = Rnd() < Crit, any = false; int dmg = Math.Max(1, RoundP(Pow * FrostK * (1 + 0.1 * FLv('a')) * (crit ? CritX : 1)));
            var nq = Near(cx, cy, rad); int jn = nq.list.Count;   // 🗺 격자
            for (Junk d; (d = nq.NextUpTo(jn)) != null; )
            {
                if (d.dead) continue;
                double dx = d.x - cx, dy = d.y - cy; if (dx * dx + dy * dy > (rad + Rad(d)) * (rad + Rad(d))) continue;
                any = true; Hit(d, d.sig == GateSig ? (int)Math.Round(dmg * (1 + 0.3 * FLv('b'))) : dmg, 0, true);   // 🔫 빙점 균열   // 치고 나서 얼린다 — 다음 방부터 두 배
                if (!d.dead) { if (d.frz <= 0) Emit(SwEv.Shatter, d.x, d.y, 0, 1); d.frz = Math.Max(d.frz, hold); }
            }
            Done(nq);
            Emit(SwEv.Laser, ShipX, ShipY, rad, 32 | 64, null, cx, cy);
            Emit(SwEv.Strike, cx, cy, rad, any ? 1 : 0);
            if (any && crit) Emit(SwEv.Crit, cx, cy - rad - 8);
            if (any) OnHit(1);
        }

    }
}
