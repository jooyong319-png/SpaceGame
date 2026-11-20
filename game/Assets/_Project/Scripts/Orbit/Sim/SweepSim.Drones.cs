using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        void Drones(double dt)
        {
            var r = R; var o = Orbits[S.orbit];
            if (r.rushT > 0) r.rushT -= dt;
            double mid = (o.bi + Bo) / 2, reach = Reach, cd = DroneCd; int grade = DroneDmg, per = Lv("d_pair") > 0 ? 2 : 1;
            foreach (var dr in r.drones)
            {
                dr.a += dt * 0.45;
                double tx = EX + Math.Cos(dr.a) * mid, ty = EY + Math.Sin(dr.a) * mid * Tilt;
                if (r.rushT > 0) { tx = r.rushX + Math.Cos(dr.a * 3) * 30; ty = r.rushY + Math.Sin(dr.a * 3) * 20; }
                if (Lv("d_escort") > 0 && r.rushT <= 0) { double lim = Reach * (1 + 0.5 * Lv("d_escort")), bd = lim * lim; foreach (var p in r.pods) { if (!p.up || p.got || p.kind != 0) continue; double ex = p.x - dr.x, ey = p.y - dr.y, dd = ex * ex + ey * ey; if (dd < bd) { bd = dd; tx = p.x; ty = p.y; } } }   // 🛡 11-08 호위 드론 — 연료 보급 캡슐로 날아감
                if (r.rushT <= 0) MarkDrone(dr, ref tx, ref ty);                   // 🖱 11-13 표식 둘레로 몰린다
                if (dr.x == 0 && dr.y == 0) { dr.x = tx; dr.y = ty; }
                double kk = Math.Min(1, dt * (r.rushT > 0 ? 4 : 6)); dr.x += (tx - dr.x) * kk; dr.y += (ty - dr.y) * kk;
                dr.cd -= dt; if (dr.cd > 0) continue;
                dr.cd = r.rushT > 0 ? cd * 0.35 : cd;
                for (int p = 0; p < per; p++)
                {
                    Junk best = p == 0 ? MarkDroneTarget(dr, reach) : null; double bd = best != null ? -1 : reach * reach;   // 🖱 11-13 표식이 닿으면 그것부터 (-1 = 다른 것이 못 이김)
                    var nq = Near(dr.x, dr.y, reach);                           // 🗺 격자
                    for (Junk d; (d = nq.Next()) != null; )
                    {
                        if (d.dead || d.hp > grade || Types[d.k].big || (d.k == Fuel && Lv("d_escort") <= 0) || d.k == Tank || d.att == Att.Det || d.att == Att.Armor || d.att == Att.FuelPod) continue;   // 💥 폭탄은 드론이 안 건드린다 (09-27 — 가만히 있어도 터졌다)   // 🔴 한 방에 부술 수 있는 것만 줍는다
                        double dx = d.x - dr.x, dy = d.y - dr.y, dd = dx * dx + dy * dy;
                        if (dd > reach * reach) continue;
                        if (Lv("d_escort") > 0 && (d.k == Vault || d.k == Fuel || d.bounty)) dd *= 0.15 / Lv("d_escort");   // 🛡 호위 드론 — 금고 · 연료통 · 현상금 먼저
                        if (dd < bd) { bd = dd; best = d; }
                    }
                    Done(nq);
                    if (best == null) break;
                    Emit(SwEv.Beam, dr.x, dr.y, 0, 0, null, best.x, best.y);
                    Hit(best, grade, 1, false);
                    if (best.dead && Lv("d_fix") > 0 && Rnd() < 0.06 * Lv("d_fix") && AddFuel(0.5) > 0) Emit(SwEv.Pop, best.x, best.y - 10, 0, 1, Loc.T("연료 +0.5초"));   // ⛽ 10-17 급유 드론 — 전엔 드론과 상관없이 연료통 +1초였다
                    if (Lv("x_arm_drone") > 0) OnHit(0.3);
                }
            }
        }

    }
}
