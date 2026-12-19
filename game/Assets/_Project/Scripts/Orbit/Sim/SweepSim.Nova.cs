using System;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public const double NovaLife = 6, NovaBaseCd = 9, NovaBaseEatR = 120, NovaBaseRingR = 90;   // 임시값
        public double FirstNovaDelay => Lv("nova_early")>0?3:Math.Min(7,NovaCd);
        public double NovaCd => Math.Max(3, NovaBaseCd - 1.0 * EffectLevel("n_rate"));
        public double NovaEatR => NovaBaseEatR * (1 + 0.2 * EffectLevel("n_feed")) * RadK;
        public double NovaRingR(int eaten) => (NovaBaseRingR + 3 * eaten) * (1 + 0.15 * EffectLevel("n_blast")) * RadK * (Lv("x_hyper") > 0 ? 2 : 1);   // 임시값
        public double NovaDamageK(int eaten) => (4 + 0.6 * eaten) * (1 + 0.15 * EffectLevel("n_blast")) * (Lv("f_heavy") > 0 ? 2 : 1) * (Lv("x_hyper") > 0 ? 2 : 1);   // 임시값

        // Shared by the simulation, the shock front and the arc renderer.
        public const int HyperFirst = 60, HyperSecond = 180, SolarScrap = 3;
        public const double HyperWindup = .92, HyperAfterglow = 1.35, HyperCooldown = 45, SolarArcDuration = 1.25;
        public const int HyperStart = 10, HyperImpact = 11, SunBorn = 12, SunFlare = 13;
        public sealed class NovaEvolution
        {
            public int absorbed, blasts, solarFood;
            public double hyperAt = -99, hx, hy, birth = -99, sx, sy;
            public double flareAt = -99, angle, span, reach, flareRadius, nextFlare, nextHeat;
            public bool pending, clearing, flareHit;
            public bool Sun => birth >= 0;
            public int Threshold => blasts == 0 ? HyperFirst : HyperSecond;
            public double Heat => Math.Min(1, solarFood / 28.0);
            public double Radius(double scale) => (21 + 22 * Heat) * scale;
        }

        bool EvolveNova(NovaStar star)
        {
            var r = R; var v = r.stellar;
            if (star.lane == 0 && !v.Sun && Lv("n_sun") > 0)
            {
                v.sx = star.x; v.sy = star.y; v.birth = r.t;
                v.solarFood = Math.Min(10, star.eaten);
                v.nextHeat = r.t + .5; v.nextFlare = r.t + 1.05;
                Emit(SwEv.Nova, v.sx, v.sy, 0, SunBorn);
                return true;
            }
            if (Lv("n_hyper") == 0 || v.Sun || v.blasts >= 2 || v.pending || v.absorbed < v.Threshold
                || (v.blasts > 0 && r.t < v.hyperAt + HyperCooldown)) return false;
            v.pending = true; v.hyperAt = r.t + HyperWindup; v.hx = star.x; v.hy = star.y;
            Emit(SwEv.Nova, star.x, star.y, 0, HyperStart);
            return true;
        }

        bool StellarTarget(Junk d) => !d.dead && !d.charged && !BossObjective(d);

        void Hypernova()
        {
            var r = R; var v = r.stellar;
            v.pending = false; v.blasts++; v.absorbed = 0;
            Emit(SwEv.Nova, v.hx, v.hy, v.blasts, HyperImpact);
            // One snapshot. Fragments spawned by the blast cannot recursively fuel a second one.
            int previous = dmgCat;
            dmgCat = NovaCat; v.clearing = true;
            try
            {
                foreach (var d in r.CurrentTargets)
                {
                    if (!StellarTarget(d)) continue;
                    if (d.sig == GateSig)
                    {
                        if (!SignatureArmor && GateReady && !AutoIgnores(d))
                            Hit(d, Math.Max(1, (int)(d.max * .15)), 2, false);
                        continue;
                    }
                    if (d.sig != 0) continue; // Passing special ships keep their own rules.
                    r.dmgDone += Math.Max(0, d.hp);
                    Kill(d, 2, 1);
                }
            }
            finally { v.clearing = false; dmgCat = previous; }
        }

        void BeginSolarArc(NovaEvolution v, double radius)
        {
            // Aim at an actual group. Use a regular rhythm when nothing has drifted into range.
            double best = double.MaxValue, angle = v.angle + 2.40;
            double limit = (158 + 132 * v.Heat) * RadK;
            foreach (var d in R.junk)
            {
                if (!StellarTarget(d) || d.fade < .35 || AutoIgnores(d)) continue;
                double dx = d.x - v.sx, dy = d.y - v.sy, distance = Math.Sqrt(dx*dx + dy*dy);
                if (distance < radius || distance > limit + JR(d)) continue;
                double score = d.sig == GateSig ? -1 : Math.Abs(distance - .72 * limit);
                if (score < best) { best = score; angle = Math.Atan2(dy, dx); }
            }
            v.angle = angle; v.reach = limit; v.flareRadius = radius;
            v.span = .70 + .30 * v.Heat;
            v.flareAt = R.t; v.flareHit = false; v.nextFlare = R.t + 2.45 - .80 * v.Heat;
            Emit(SwEv.Nova, v.sx, v.sy, v.Heat, SunFlare);
        }

        void SolarTick(NovaEvolution v)
        {
            double radius = v.Radius(RadK);
            if (R.t >= v.nextFlare) BeginSolarArc(v, radius);
            bool flare = !v.flareHit && R.t >= v.flareAt + .5 * SolarArcDuration && v.flareAt >= 0;
            bool pulse = R.t >= v.nextHeat;
            if (!pulse && !flare) return;
            if (pulse) v.nextHeat = R.t + .40;
            if (flare) v.flareHit = true;
            int previous = dmgCat; dmgCat = NovaCat;
            double heat = v.Heat, power = Pow * (1 + .15 * EffectLevel("n_blast"));
            double c = Math.Cos(v.angle), s = Math.Sin(v.angle);
            foreach (var d in R.CurrentTargets)
            {
                if (!StellarTarget(d) || d.fade < .35 || AutoIgnores(d) || d.sig == GateSig && SignatureArmor) continue;
                double dx = d.x - v.sx, dy = d.y - v.sy, jr = JR(d);
                double dist2 = dx*dx + dy*dy;
                bool burn = pulse && dist2 <= Math.Pow(radius * 1.60 + jr, 2);
                bool eruption = false;
                if (flare)
                {
                    // Match the parabolic arch swept by the shader, including its two footpoints.
                    double a = Math.Max(0, Math.Abs(Math.Atan2(dy*c-dx*s, dx*c+dy*s)) - jr/Math.Max(radius,Math.Sqrt(dist2)));
                    double t = a / v.span;
                    double edge = v.flareRadius + (v.reach - v.flareRadius) * (1 - t*t);
                    eruption = t <= 1 && dist2 <= (edge+jr)*(edge+jr);
                }
                if (!burn && !eruption) continue;
                if (d.sig == 0) d.solarHeated = true;
                double damage = power * (eruption ? 13 + 14 * heat : 1 + 1.25 * heat);
                if (d.sig == GateSig && eruption) damage += .024 * d.max;
                Hit(d, Math.Max(1, RoundP(damage)), 2, false);
            }
            dmgCat = previous;
        }

        void NovaTick(double dt)
        {
            if (Lv("n_seed") <= 0 || R == null || R.over) return;
            var r = R;
            var v = r.stellar;
            if (v.pending && r.t >= v.hyperAt) Hypernova();
            if (v.Sun) SolarTick(v);
            int existingStars = r.novas.Count;
            r.novaCd -= dt;
            if (r.novaCd <= 0)
            {
                r.novaCd += NovaCd;
                if (r.novaCd <= 0) r.novaCd = NovaCd;
                int count = (Lv("n_twin") > 0 ? 2 : 1) + (Lv("x_cluster") > 0 ? 3 : 0);   // 임시값
                for (int i = v.Sun ? 1 : 0; i < count; i++)
                {
                    var previous = i > 0 && r.novas.Count > 0 ? r.novas[r.novas.Count - 1] : null;
                    double prevX = previous?.x ?? v.sx, prevY = previous?.y ?? v.sy;
                    Junk target = null;
                    double best = double.MaxValue;
                    foreach (var d in r.junk)
                    {
                        if (d.dead || d.fade < 0.35 || d.sig == GateSig) continue;
                        if (i > 0)
                        {
                            double px = d.x - prevX, py = d.y - prevY;
                            if (px * px + py * py < 180 * 180) continue;
                        }
                        double dx = d.x - r.ax, dy = d.y - r.ay, dist = dx * dx + dy * dy;
                        if (dist < best) { best = dist; target = d; }
                    }
                    double x = target != null ? target.x : r.ax, y = target != null ? target.y : r.ay;
                    if (i > 0 && target == null)
                    {
                        x = prevX + (prevX < 480 ? 180 : -180); y = prevY;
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
                        foreach (var d in r.CurrentTargets)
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
                if (EvolveNova(star)) continue;
                double radius = NovaRingR(star.eaten);
                Emit(SwEv.Nova, star.x, star.y, radius, 2, null, star.eaten);
                int damage = Math.Max(1, RoundP(Pow * NovaDamageK(star.eaten)));
                P53Nova(star, damage);
                int oldCat = dmgCat; dmgCat = NovaCat;
                foreach (var d in r.CurrentTargets)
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
            var v = R.stellar;
            if (v.clearing) return;
            if (v.Sun && v.solarFood < 28)
            {
                double sx = d.x - v.sx, sy = d.y - v.sy;
                if (sx*sx + sy*sy <= NovaEatR*NovaEatR) v.solarFood++;
            }
            bool fed = false;
            foreach (var star in R.novas)
            {
                if (star.eaten >= 30) continue;
                double dx = d.x - star.x, dy = (d.y - star.y) / Tilt;
                if (dx * dx + dy * dy > star.eatR * star.eatR) continue;
                NovaGrow(star);
                fed = true;
            }
            if (fed && !v.pending && v.blasts < 2 && Lv("n_hyper") > 0)
                v.absorbed = Math.Min(v.Threshold, v.absorbed + 1);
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
