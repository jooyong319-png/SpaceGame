using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // ⚡ 레일건 — 모았다가 한 줄로 관통. 엄청 세다 · 장갑도 뚫는다 (강화: 빨리 모음 · 뚫을수록 세짐 · ✦ 전설: 이중 방출)
        void Rail()
        {
            var r = R; int u = Lv("w_rail_u");
            double sx = ShipX, sy = ShipY, dx0 = r.ax - sx, dy0 = r.ay - sy, L0 = Math.Sqrt(dx0 * dx0 + dy0 * dy0);
            if (L0 < 1) return;
            double ux = dx0 / L0, uy = dy0 / L0, len = L0 + (420 + 120 * We("rail")) * RadK;
            RailLine(sx, sy, ux, uy, len, u >= 2);
            if (LegendOn(8)) {   // ✦ 전설 — 이중 방출 (한 번에 두 줄)
                double ex = sx + ux * (L0 + 40), ey = sy + uy * (L0 + 40), a = Math.Atan2(uy, ux) + Math.PI + Rnd(-0.6, 0.6); RailLine(ex, ey, Math.Cos(a), Math.Sin(a), 360, u >= 2); }
            OnHit(1);
        }
        void RailLine(double sx, double sy, double ux, double uy, double len, bool grow)
        {
            var r = R; double dmg = Pow * 6 * (Rnd() < Crit ? CritX : 1);
            var hit = new List<Junk>();
            for (int ji = 0, jn = r.junk.Count; ji < jn && ji < r.junk.Count; ji++)
            {
                var d = r.junk[ji]; if (d.dead) continue;
                double px = d.x - sx, py = d.y - sy, t = px * ux + py * uy; if (t < 0 || t > len) continue;
                if (Math.Abs(px * uy - py * ux) > 10 + Rad(d)) continue;
                hit.Add(d);
            }
            hit.Sort((a, b) => ((a.x - sx) * ux + (a.y - sy) * uy).CompareTo((b.x - sx) * ux + (b.y - sy) * uy));
            foreach (var d in hit) { pierce = true; Hit(d, Math.Max(1, (int)Math.Min(DmgCap, Math.Round(dmg))), 0, true); pierce = false; if (grow) dmg *= 1.15 + 0.05 * GearWeaponLine(8, "pierce"); }
            Emit(SwEv.Rail, sx, sy, hit.Count, 0, null, sx + ux * len, sy + uy * len);
        }

    }
}
