using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // 🧲 자석 펄스 — 주변을 한 점으로 끌어모은 뒤 쾅 (강화: 넓게 · 모인 만큼 크게 · 각성: 모인 자리에 블랙홀)
        void MagPulse()
        {
            var r = R; int u = Lv("w_mag_u"); bool awk = Lv("w_mag_a") > 0;
            double cx = r.ax, cy = r.ay, Rr = (110 * RadK + 0.4 * ClawR) * (u >= 1 ? 1.4 : 1) * (1 + 0.2 * We("mag")) * (1 + GearWeaponLine(7, "pull"));
            int n = 0;
            var nq = Near(cx, cy, Rr);                                          // 🗺 격자
            for (Junk d; (d = nq.Next()) != null; )
            {
                if (d.dead || Types[d.k].big) continue;
                double dx = cx - d.x, dy = cy - d.y; if (dx * dx + dy * dy > Rr * Rr) continue;
                if (!d.free) { d.free = true; d.vx = d.vy = 0; }
                d.vx = dx * 1.9; d.vy = dy * 1.9; d.capT = 1.1; n++;
            }
            Done(nq);
            { var g = GateJunk; if (g != null && GateReady) { double gx = cx - g.x, gy = cy - g.y, gr = Rr + Rad(g); if (gx * gx + gy * gy <= gr * gr) Hit(g, Math.Max(1, RoundP(Pow * MagGateK * wMul)), 0, false); } }   // 11-18 G 펄스가 관문을 감싸면 주포 ×MagGateK (전: 폭발만이라 관문엔 3씩 · 관문 몫 0)
            Emit(SwEv.Ring, cx, cy, Rr, 2);
            r.pend.Add(new Blast { mul = wMul * MagBlastK, wid = 7, x = cx, y = cy, t = 0.55, R = Math.Max(50, 0.7 * Rr / RadK) + (u >= 2 ? Math.Min(60, n * 1.5) : 0), w = true });   // 🧲 11-15 폭발 반경 = 끌어온 반경의 70% (전 50 — 끌려온 무리가 가운데를 지나쳐 폭발 밖에 있어 잔해 몫 0%)
            if (awk && !r.holding) { r.magHole = 0.6; r.magX = cx; r.magY = cy; }
            OnHit(1);
        }

    }
}
