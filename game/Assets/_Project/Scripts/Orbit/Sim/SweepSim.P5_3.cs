using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        sealed class SectorShot { public double x, y, at; public int damage, category; public bool awake; }
        readonly List<SectorShot> p53Sectors = new List<SectorShot>();
        readonly List<Drone> p53Merged = new List<Drone>();
        readonly HashSet<Junk> p53MainHits = new HashSet<Junk>();
        int p53AliveCount;
        double p53AliveAt = -1;
        int p53Initial, p53Shells, p53Nails, p53NailUses, p53OrbShots;
        double p53ShellDamage, p53PincerAt, p53BonusUntil, p53EndUntil, p53LastX, p53LastY;
        bool p53CleanUsed, p53LastUsed, p53Bounty, p53FanBusy;
        public int SavedShells => p53Shells;
        public bool DroneMerged => p53Merged.Count > 0;
        public bool BonusOrbit => R != null && R.t < p53BonusUntil;
        public double AudienceIndex => R == null ? 0 : (600 + 450 * Frontier + 90 * M.clone + R.broke * 5 + R.chainBest * 10) * AudienceMultiplier;   // 임시값
        public double DonationRate => Lv("z8_donate") * Math.Min(0.15, Math.Floor(AudienceIndex / 100) * 0.01);   // 임시값
        int P53Alive() { int count = 0; foreach (var d in R.junk) if (!d.dead && d.sig != GateSig) count++; return count; }
        void P53Removed(Junk d)
        {
            if (d.dead || d.sig == GateSig || Lv("z11_sparse") <= 0) return;
            if (p53AliveAt != R.t) { p53AliveCount = P53Alive(); p53AliveAt = R.t; }
            d.p53AliveBefore = p53AliveCount; p53AliveCount = Math.Max(0, p53AliveCount - 1);
        }
        void P53Added(Junk d) { if (d.sig != GateSig && p53AliveAt == R.t) p53AliveCount++; }
        void P53Start()
        {
            p53Sectors.Clear(); p53Merged.Clear(); p53MainHits.Clear();
            p53AliveAt = -1; p53Initial = P53Alive(); p53Nails = S.gateNailHits; p53NailUses = S.gateNailUses; p53OrbShots = 0;
            p53PincerAt = p53BonusUntil = p53EndUntil = 0;
            p53CleanUsed = p53LastUsed = p53Bounty = p53FanBusy = false;
            p53Shells = Lv("z9_shell") > 0 && GateJunk != null && S.savedShellBudget > 0 ? 10 : 0;   // 임시값
            p53ShellDamage = S.savedShellBudget / 10; if (p53Shells > 0) S.savedShellBudget = 0;   // 임시값
        }
        double P53Range(double x, double y)
        {
            double dx = x - EX, dy = (y - EY) / Tilt, radius = Math.Sqrt(dx * dx + dy * dy);
            return Math.Max(0, Math.Min(1, (radius - Orbits[S.orbit].bi) / Math.Max(1, Bo - Orbits[S.orbit].bi)));
        }
        bool P53Gap(double x1, double y1, double x2, double y2)
        {
            if (Lv("z8_gap") <= 0 || Frontier != 8) return false;
            double inner = Orbits[S.orbit].bi, width = Bo - inner, gap = Orbits[S.orbit].gap;
            double lo = inner + width * (1 - gap) * 0.5, hi = inner + width * (1 + gap) * 0.5;   // 임시값
            double Radius(double x, double y) { double dx = x - EX, dy = (y - EY) / Tilt; return Math.Sqrt(dx * dx + dy * dy); }
            double a = Radius(x1, y1), b = Radius(x2, y2);
            double vx = x2 - x1, vy = (y2 - y1) / Tilt, px = x1 - EX, py = (y1 - EY) / Tilt;
            double t = Math.Max(0, Math.Min(1, -(px * vx + py * vy) / Math.Max(1, vx * vx + vy * vy)));
            double nearest = Math.Sqrt((px + t * vx) * (px + t * vx) + (py + t * vy) * (py + t * vy));
            return gap > 0 && nearest <= lo && Math.Max(a, b) >= hi;
        }
        void P53GapShot()
        {
            if (!P53Gap(ShipX, ShipY, R.ax, R.ay)) return;
            double dx = R.ax - ShipX, dy = R.ay - ShipY, len = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
            double x2 = R.ax + dx / len * 100, y2 = R.ay + dy / len * 100, best = double.MaxValue; Junk target = null;   // 임시값
            foreach (var d in R.junk)
            {
                double distance = (d.x - R.ax) * (d.x - R.ax) + (d.y - R.ay) * (d.y - R.ay);
                if (d.dead || p53MainHits.Contains(d) || distance <= (AimRadius + JR(d)) * (AimRadius + JR(d)) || SegmentDistance2(d.x, d.y, R.ax, R.ay, x2, y2) > 49 || distance >= best) continue;   // 임시값
                target = d; best = distance;
            }
            if (target != null) { Emit(SwEv.P5Edge, R.ax, R.ay, 0, 0, null, target.x, target.y); Hit(target, Math.Max(1, (int)Math.Round(Pow)), 0, false); }
        }
        int P53Damage(Junk d, int damage, bool primary, double x, double y)
        {
            if (Lv("z9_slow") > 0 && d.sig != GateSig && d.speedKnown && d.speed <= 12) { damage = Math.Max(1, (int)Math.Round(damage * 1.4)); if (R.t >= d.p53MarkAt) { d.p53MarkAt = R.t + 0.5; Emit(SwEv.P5Mark, d.x, d.y); } }   // 임시값
            if (!primary) return damage;
            if (Lv("z8_range") > 0) { double extra = Lv("z8_range") == 1 ? 0.3 : Lv("z8_range") == 2 ? 0.45 : 0.6; damage = Math.Max(1, (int)Math.Round(damage * (1 + extra * P53Range(x, y)))); Emit(SwEv.P5Edge, ShipX, ShipY, Lv("z8_range") * P53Range(x, y), 0, null, x, y); }   // 임시값
            return damage;
        }
        int P53GateExtra(Junk d, int damage, bool primary, double x, double y)
        {
            if (!primary || d.sig != GateSig) return damage;
            int reflection = Math.Max(1, (int)Math.Round(damage * 0.5));   // 임시값
            if (p53Shells > 0) { p53Shells--; double extra = Math.Min(Math.Round(p53ShellDamage), Math.Max(0, Math.Floor(d.max * 0.15) - S.gateShellUsed)); S.gateShellUsed += extra; damage = P53Add(damage, extra); Emit(SwEv.P5Mark, x, y, p53Shells, 53); }   // 임시값
            if (Lv("z10_nail") > 0 && p53NailUses < 3)
            {
                p53Nails++; double angle = p53Nails * Math.PI * 2 / 3; Emit(SwEv.P5Mark, d.x + Math.Cos(angle) * JR(d), d.y + Math.Sin(angle) * JR(d), 0, 53);   // 임시값
                if (p53Nails % 3 == 0) { p53NailUses++; damage = P53Add(damage, d.max * 0.03); Emit(SwEv.P5Edge, d.x - JR(d), d.y, 0, 53, null, d.x + JR(d), d.y); }   // 임시값
                S.gateNailHits = p53Nails; S.gateNailUses = p53NailUses;
            }
            if (Frontier == 10 && Ship == 0 && P53GoldHit(d, x, y)) { damage = P53Add(damage, reflection); WeakPoint(out double wx, out double wy); Emit(SwEv.WeakHit, wx, wy, 1.5); Emit(SwEv.P5Edge, wx, wy, 0, 53, null, wx + JR(d), wy - JR(d)); Emit(SwEv.P5Edge, wx + JR(d), wy - JR(d), 0, 53, null, d.x, d.y); }   // 임시값
            return damage;
        }
        bool P53GoldHit(Junk gate, double x, double y)
        {
            if (!WeakOpen || gate != GateJunk) return false;
            WeakPoint(out double wx, out double wy);
            return SegmentDistance2(wx, wy, ShipX, ShipY, x, y) <= JR(gate) * JR(gate) * 0.0625;   // 임시값
        }
        static int P53Add(int damage, double extra) => (int)Math.Min(int.MaxValue, damage + Math.Max(0, Math.Round(extra)));
        void P53FixedGate(Junk gate, double fraction)
        {
            if (gate == null || !GateReady) return;
            int damage = (int)Math.Min(Math.Round(gate.max * fraction), Math.Max(0, Math.Floor(gate.max * 0.10) - S.gateCutUsed)); S.gateCutUsed += damage; if (damage <= 0) return;   // 임시값
            R.gateDmgDone += Math.Min(gate.hp, damage); Tally(Math.Min(gate.hp, damage), 2); gate.hp -= damage; GateHit(gate);
            Emit(SwEv.P5Edge, gate.x - JR(gate), gate.y, 0, 53, null, gate.x + JR(gate), gate.y);
            if (DebugGateProbe) gate.hp = gate.max;
            if (gate.hp <= 0) Kill(gate, 2, 1);
        }
        void P53Release()
        {
            var g = GateJunk;
            if (Lv("z10_cut") > 0 && g != null && (g.x - R.hx) * (g.x - R.hx) + (g.y - R.hy) * (g.y - R.hy) <= 45 * 45) P53FixedGate(g, 0.02);   // 임시값
        }
        void P53Ice(Junk d, double x, double y)
        {
            if (Lv("z9_melt") <= 0 || d.att != Att.Ice || (d.x - x) * (d.x - x) + (d.y - y) * (d.y - y) > 70 * 70) return;   // 임시값
            d.hp = Math.Max(1, d.hp - 2); d.max = Math.Max(d.hp, d.max - 2); P5IceBreak(d, 2); d.att = Att.None; Emit(SwEv.P5Burst, d.x, d.y);   // 임시값
        }
        double P53Value(Junk d)
        {
            double value = 1;
            if (Lv("z8_box") > 0 && d.att == Att.BBox) { value *= 3; Emit(SwEv.P5Mark, d.x, d.y); }   // 임시값
            if (Lv("z10_sail") > 0 && GustOn) value *= 1 + Lv("z10_sail") * 0.5;   // 임시값
            if (BonusOrbit) value *= 2;   // 임시값
            if (Lv("z11_sparse") > 0 && d.sig != GateSig)
            {
                value *= 1 + (0.1 + Lv("z11_sparse") * 0.3) * Math.Max(0, 1 - (double)d.p53AliveBefore / Math.Max(1, p53Initial));   // 임시값
            }
            return value;
        }
        void P53EndRewards()
        {
            double rate = DonationRate + (Lv("z9_jackpot") > 0 ? R.cVault / 10 * 0.2 : 0) + (p53Bounty ? 0.5 : 0);   // 임시값
            double bonus = Math.Floor(R.Earned * rate); R.bonus += bonus; S.cash += bonus; S.earnedAll += bonus;
            if (bonus > 0) Emit(SwEv.P53Donation, R.ax, R.ay, bonus);
            if (Lv("z9_shell") > 0) S.savedShellBudget = S.cash * 0.001;   // 임시값
        }
        bool P53BeforeEnd()
        {
            if (BonusOrbit || p53EndUntil > R.t) return true;
            if (p53LastUsed || Lv("z11_last") <= 0 || R.fuel < 1 || !VolleyOn) return false;
            p53LastUsed = true; p53LastX = R.ax; p53LastY = R.ay;
            double fuel = R.fuel; R.volley = 1; R.volleyT = 0;
            if (FireVolley()) { R.fuel = Math.Max(0, fuel - Math.Min(5, fuel)); p53EndUntil = R.t + R.volleyT + 1; }   // 임시값
            return true;
        }
        void P53Volley()
        {
            var gate = GateJunk; if (Lv("z10_choir") <= 0 || Lv("d_king") <= 0 || gate == null) return;
            foreach (var drone in R.drones) if (drone.gateAttackUntil > R.t) { Emit(SwEv.P5Edge, drone.x, drone.y, 0, 54, null, gate.x, gate.y); Hit(gate, DroneDmg, 1, false); }
        }
        void P53Drones()
        {
            var gate = GateJunk; var drones = R.drones;
            if (gate != null && Lv("z8_merge") > 0 && Lv("z8_pincer") <= 0 && !DroneMerged && drones.Count >= 3)
            {
                for (int n = 0; n < 2; n++) { var dr = drones[drones.Count - 1]; Emit(SwEv.P5Edge, dr.x, dr.y, 0, 0, null, drones[0].x, drones[0].y); p53Merged.Add(dr); drones.RemoveAt(drones.Count - 1); }
                drones[0].merged = true;
            }
            if ((gate == null || Lv("z8_pincer") > 0) && DroneMerged) { drones.AddRange(p53Merged); p53Merged.Clear(); foreach (var dr in drones) dr.merged = false; }
            if (gate == null || DroneMerged || Lv("z8_pincer") <= 0 || Lv("d_king") <= 0 || R.t < p53PincerAt) return;
            for (int a = 0; a < drones.Count; a++) for (int b = a + 1; b < drones.Count; b++)
            {
                var l = drones[a]; var r = drones[b]; double ax = l.x - gate.x, ay = l.y - gate.y, bx = r.x - gate.x, by = r.y - gate.y;
                if (ax * bx + ay * by >= 0 || ax * ax + ay * ay > Reach * Reach || bx * bx + by * by > Reach * Reach) continue;
                p53PincerAt = R.t + 1; Emit(SwEv.P5Edge, l.x, l.y, 0, 0, null, r.x, r.y); Hit(gate, Math.Max(1, (int)Math.Round(DroneDmg * 0.5)), 1, false); return;   // 임시값
            }
        }
        bool P53PullProtected(Junk d) => d.sig != GateSig && R.holding && (d.x - R.hx) * (d.x - R.hx) + (d.y - R.hy) * (d.y - R.hy) <= PullR * PullR * (R.collapseRepeat ? 0.25 : 1);   // 임시값
        void P53ExtraHit(Junk d, int damage, bool preservePull = true)
        {
            if (!preservePull) { Hit(d, damage, 2, false); return; }
            if (P53PullProtected(d)) return;
            var previous = rng; rng = p53Random;
            try { Hit(d, damage, 2, false); }
            finally { rng = previous; }
        }
        void P53Ray(double x, double y, double angle, double length, int damage, HashSet<Junk> hit = null, bool preservePull = true)
        {
            double x2 = x + Math.Cos(angle) * length, y2 = y + Math.Sin(angle) * length;
            Emit(SwEv.P5Edge, x, y, 0, 0, null, x2, y2);
            for (int i = 0, count = R.junk.Count; i < count; i++) { var d = R.junk[i]; if (d.dead || preservePull && P53PullProtected(d) || SegmentDistance2(d.x, d.y, x, y, x2, y2) > 49 || hit != null && !hit.Add(d)) continue; P53ExtraHit(d, damage, preservePull); }   // 임시값
        }
        void P53Nova(NovaStar star, int damage)
        {
            if (Lv("z11_shower") <= 0) return;
            for (int k = 0; k < 5; k++) P53Ray(star.x, star.y, k * Math.PI * 2 / 5, 150, Math.Max(1, (int)Math.Round(damage * 0.2)));   // 임시값
        }
        int P53Sun(NovaStar star, Junk target, int damage)
        {
            P53Ice(target, star.x, star.y);
            double dx = target.x - star.x, dy = target.y - star.y;
            if (Lv("z9_sun") <= 0 || target.sig != GateSig || dx * dx + dy * dy > 3600) return damage;   // 임시값
            for (int n = -2; n <= 2; n++) Emit(SwEv.P5Edge, star.x, star.y, 0, 54, null, target.x + n * 4, target.y - Math.Abs(n) * 4);   // 임시값
            return (int)Math.Min(int.MaxValue, damage * 3.0);   // 임시값
        }
        void P53Comb(NovaStar star, double dt)
        {
            if (Lv("z11_comb") <= 0) return;
            star.combTime += dt; if (star.combTime < 6) return; star.combTime -= 6;   // 임시값
            double radius = 45 + star.lane * 30, angle = Math.Atan2(R.ay - star.y, R.ax - star.x);   // 임시값
            double x = star.x + Math.Cos(angle) * radius, y = star.y + Math.Sin(angle) * radius;
            P53Ray(x - Math.Cos(angle + Math.PI / 2) * 40, y - Math.Sin(angle + Math.PI / 2) * 40, angle + Math.PI / 2, 80, Math.Max(1, (int)Math.Round(Pow * NovaDamageK(star.eaten) * 0.3)), preservePull: false);   // 임시값
        }
        void P53Fan(Junk target, int damage)
        {
            if (Lv("z11_fan") <= 0 || p53FanBusy || !Types[target.k].big || target.sig == GateSig) return;
            p53FanBusy = true; double angle = Math.Atan2(R.ay - EY, R.ax - EX); var hit = new HashSet<Junk> { target };
            for (int k = 0; k < 5; k++) P53Ray(target.x, target.y, angle + (k - 2) * 0.22, 100, Math.Max(1, (int)Math.Round(damage * 0.3)), hit);   // 임시값
            p53FanBusy = false;
        }
        void P53Orb(double damage)
        {
            if (Lv("z11_sector") <= 0 || ++p53OrbShots % 3 != 0 || p53Sectors.Count > 12) return;   // 임시값
            for (int n = 0; n < 4; n++) p53Sectors.Add(new SectorShot { x = R.ax + (n % 2 == 0 ? -20 : 20), y = R.ay + (n < 2 ? -20 : 20), at = R.t + OrbDelay + n * 0.2, damage = Math.Max(1, (int)Math.Round(damage * 0.5)), category = OrbCat, awake = awakening || sideAwakeDamage });   // 임시값
        }
        void P53Tick()
        {
            for (int i = p53Sectors.Count - 1; i >= 0; i--)
            {
                var shot = p53Sectors[i]; if (R.t < shot.at) continue; p53Sectors.RemoveAt(i);
                Emit(SwEv.P53Sector, shot.x, shot.y, 40);   // 임시값
                int oldCategory = dmgCat; bool oldAwake = sideAwakeDamage; dmgCat = shot.category; sideAwakeDamage = shot.awake;
                for (int j = 0, count = R.junk.Count; j < count; j++) { var d = R.junk[j]; if (!d.dead && !P53PullProtected(d) && d.x >= shot.x - 20 && d.x < shot.x + 20 && d.y >= shot.y - 20 && d.y < shot.y + 20) P53ExtraHit(d, shot.damage); }   // 임시값
                dmgCat = oldCategory; sideAwakeDamage = oldAwake;
            }
            if (Lv("z11_clean") > 0 && !p53CleanUsed && p53Initial > 0 && P53Alive() == 0) { p53CleanUsed = true; p53BonusUntil = R.t + 10; R.fuel += 10; Emit(SwEv.P53Sector, R.ax, R.ay, 160); }   // 임시값
        }
    }
}
