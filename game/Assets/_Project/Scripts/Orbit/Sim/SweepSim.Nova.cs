using System;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public const double NovaLife = 6, NovaBaseCd = 12, NovaBaseEatR = 120, NovaBaseRingR = 90;   // 임시값
        public double NovaCd => Math.Max(3, NovaBaseCd - 1.5 * EffectLevel("n_rate"));
        public double NovaEatR => NovaBaseEatR * (1 + 0.2 * EffectLevel("n_feed")) * RadK;
        public double NovaRingR(int eaten) => (NovaBaseRingR + 3 * eaten) * (1 + 0.15 * EffectLevel("n_blast")) * RadK * (Lv("x_hyper") > 0 ? 2 : 1);   // 임시값
        public double NovaDamageK(int eaten) => (4 + 0.6 * eaten) * (1 + 0.15 * EffectLevel("n_blast")) * (Lv("f_heavy") > 0 ? 2 : 1) * (Lv("x_hyper") > 0 ? 2 : 1);   // 임시값

        void NovaTick(double dt)
        {
            if (Lv("n_seed") <= 0 || R == null || R.over) return;
            var r = R;
            int existingStars = r.novas.Count;
            r.novaCd -= dt;
            if (r.novaCd <= 0)
            {
                r.novaCd += NovaCd;
                if (r.novaCd <= 0) r.novaCd = NovaCd;
                int count = (Lv("n_twin") > 0 ? 2 : 1) + (Lv("x_cluster") > 0 ? 3 : 0);   // 임시값
                for (int i = 0; i < count; i++)
                {
                    Junk target = null;
                    double best = double.MaxValue;
                    foreach (var d in r.junk)
                    {
                        if (d.dead || d.fade < 0.35 || d.sig == GateSig) continue;
                        if (i > 0)
                        {
                            var previous = r.novas[r.novas.Count - 1];
                            double px = d.x - previous.x, py = d.y - previous.y;
                            if (px * px + py * py < 180 * 180) continue;
                        }
                        double dx = d.x - r.ax, dy = d.y - r.ay, dist = dx * dx + dy * dy;
                        if (dist < best) { best = dist; target = d; }
                    }
                    double x = target != null ? target.x : r.ax, y = target != null ? target.y : r.ay;
                    if (i > 0 && target == null)
                    {
                        var previous = r.novas[r.novas.Count - 1];
                        x = previous.x + (previous.x < 480 ? 180 : -180); y = previous.y;
                    }
                    var star = new NovaStar { lane = i, x = x, y = y, t = NovaLife, eatR = NovaEatR, radius = 8, vx = Lv("f_comet") > 0 ? 18 * Math.Cos(i * 2.4) : 0, vy = Lv("f_comet") > 0 ? 12 * Math.Sin(i * 2.4) : 0 };   // 임시값
                    r.novas.Add(star);
                    Emit(SwEv.Nova, x, y, star.radius, 0, null, NovaLife, star.eatR);
                }
            }
            for (int i = existingStars - 1; i >= 0; i--)
            {
                var star = r.novas[i]; star.t -= dt; star.x += star.vx * dt; star.y += star.vy * dt; if (Lv("z4_guide") > 0) { double dx = r.ax - star.x, dy = r.ay - star.y, len = Math.Sqrt(dx * dx + dy * dy), step = Math.Min(len, 25 * dt); if (len > 0) { star.x += dx / len * step; star.y += dy / len * step; } }   // 임시값
                if (Lv("x_eclipse") > 0 && r.holding)
                {
                    double hx = star.x - r.hx, hy = star.y - r.hy, pull = PullR * (r.collapseRepeat ? 0.5 : 1);
                    if (hx * hx + hy * hy <= pull * pull)
                    {
                        r.novas.RemoveAt(i);
                        double eclipseRadius = NovaRingR(star.eaten); int eclipseDamage = Math.Max(1, RoundP(Pow * NovaDamageK(star.eaten)));   // 임시값
                        Emit(SwEv.Eclipse, star.x, star.y, eclipseRadius, 0);
                        int eclipseOldCat = dmgCat; dmgCat = NovaCat;
                        P53Nova(star, eclipseDamage);
                        foreach (var d in r.junk.ToArray())
                        {
                            if (d.dead || d.fade < 0.35) continue;
                            double dx = d.x - star.x, dy = d.y - star.y, reach = eclipseRadius + JR(d);
                            if (dx * dx + dy * dy <= reach * reach) Hit(d, P53Sun(star, d, eclipseDamage), 2, true);
                        }
                        dmgCat = eclipseOldCat;
                        continue;
                    }
                }
                if (Lv("f_heavy") > 0 && star.t > 0) { var gate = GateJunk; if (gate != null) { double gx = gate.x - star.x, gy = gate.y - star.y, rr = star.radius + JR(gate); if (gx * gx + gy * gy <= rr * rr) Hit(gate, Math.Max(1, RoundP(Pow * 0.2 * dt)), 2, false); } }   // 임시값
                if (Lv("f_comet") > 0 && star.t > 0) Emit(SwEv.Nova, star.x, star.y, star.radius, 1, null, star.eaten);
                P53Comb(star, dt);
                if (star.t > 0) continue;
                r.novas.RemoveAt(i);
                double radius = NovaRingR(star.eaten);
                Emit(SwEv.Nova, star.x, star.y, radius, 2, null, star.eaten);
                int damage = Math.Max(1, RoundP(Pow * NovaDamageK(star.eaten)));
                P53Nova(star, damage);
                int oldCat = dmgCat; dmgCat = NovaCat;
                foreach (var d in r.junk.ToArray())
                {
                    if (d.dead || d.fade < 0.35) continue;
                    double dx = d.x - star.x, dy = d.y - star.y, reach = radius + JR(d);
                    if (dx * dx + dy * dy <= reach * reach) { int hpBefore = d.hp; Hit(d, P53Sun(star, d, damage), 2, true); P5NovaBlast(d, hpBefore - d.hp); }
                }
                dmgCat = oldCat;
            }
        }

        void NovaEat(Junk d)
        {
            if (R == null || Lv("n_seed") <= 0 || d.sig == GateSig) return;
            foreach (var star in R.novas)
            {
                if (star.eaten >= 30) continue;
                double dx = d.x - star.x, dy = (d.y - star.y) / Tilt;
                if (dx * dx + dy * dy > star.eatR * star.eatR) continue;
                NovaGrow(star);
            }
        }

        void NovaGrow(NovaStar star)
        {
            star.eaten++;
            star.radius = 8 + (Lv("f_heavy") > 0 ? 0.3 : 0.6) * star.eaten;   // 임시값
            star.eatR = NovaEatR * (1 + (Lv("f_heavy") > 0 ? 0.006 : 0.012) * star.eaten);   // 임시값
            Emit(SwEv.Nova, star.x, star.y, star.radius, 1, null, star.eaten);
            P5NovaGrowth(star);
            if (star.eaten >= 30) star.t = Math.Min(star.t, 0.4);
        }
    }
}
