using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        void PlanetMechanics()
        {
            var hosts = new List<Junk>();
            foreach (var d in R.junk) if (IsHost(d.k) && d.att == Att.None && d.sig == 0) hosts.Add(d);
            if (S.orbit == 3 || S.orbit == 4)
            {
                int count = Math.Min(6, hosts.Count), group = ++R.grpId;   // 임시값
                for (int i = 0; i < count; i++) { var d = hosts[i]; d.att = Att.Cable; d.grp = group; d.link1 = hosts[(i + 1) % count]; d.link2 = hosts[(i + count - 1) % count]; }
            }
            if (S.orbit == 6)
            {
                var ice = new List<Junk>(); foreach (var d in R.junk) if (d.att == Att.Ice) ice.Add(d);
                for (int i = 0; ice.Count < 3 && i < hosts.Count; i++) { var d = hosts[i]; d.att = Att.Ice; d.hp += 2; d.max += 2; ice.Add(d); }   // 임시값
                foreach (var d in ice)
                {
                    if (d.grp > 0) continue;
                    int group = ++R.grpId, count = 1; d.grp = group;
                    foreach (var q in ice) if (q != d && q.grp == 0 && count < 6 && (q.x - d.x) * (q.x - d.x) + (q.y - d.y) * (q.y - d.y) <= 160 * 160) { q.grp = group; count++; }   // 임시값
                }
            }
        }
        public double AudienceMultiplier => 1 + (R == null ? 0 : R.audience);
        bool p5SuckDamage;
        bool P5VerticalHit(Junk d, double radius, double dx, double dy) => Lv("z6_vertical") > 0 && R.t < R.verticalUntil ? dx * dx + dy * dy / 1.96 <= radius * radius : dx * dx + dy * dy <= radius * radius;   // 임시값
        double P5Radius(Junk d) { double x = d.x - EX, y = (d.y - EY) / Tilt; return d.free ? Math.Sqrt(x * x + y * y) : d.rr; }
        bool P5Edge(Junk d)
        {
            if (Frontier != 5 || d.sig == GateSig) return false;
            double inner = Orbits[S.orbit].bi, width = Bo - inner, gap = Orbits[S.orbit].gap, radius = P5Radius(d);
            return Math.Abs(radius - inner - width * (1 - gap) * 0.5) <= 16 || Math.Abs(radius - inner - width * (1 + gap) * 0.5) <= 16;   // 임시값
        }
        bool P5InnerHole(double x, double y)
        {
            double dx = x - EX, dy = (y - EY) / Tilt, radius = Math.Sqrt(dx * dx + dy * dy);
            return radius >= Orbits[S.orbit].bi && radius <= Orbits[S.orbit].bi + (Bo - Orbits[S.orbit].bi) * 0.4;   // 임시값
        }
        int P5HitDamage(Junk d, int dmg, int raw, int src, bool spread, double px, double py)
        {
            var r = R;
            if (d.att == Att.Armor && Lv("z4_armor") > 0 && src == 0 && !pierce)
            {
                double extra = Lv("z4_armor") == 1 ? 0.25 : Lv("z4_armor") == 2 ? 0.4 : 0.5;   // 임시값
                dmg = Math.Max(1, RoundP(dmg * (1 + extra)));
                Emit(SwEv.P5Mark, d.x, d.y);
            }
            if (d.att == Att.Armor && Lv("z4_split") > 0 && src == 0 && dmgCat <= 0 && spread)
            {
                if (r.t < d.armorOpenUntil) dmg *= 2;
                if (r.t >= d.armorOpenUntil && ++d.armorHits >= 3) { d.armorHits = 0; d.armorOpenUntil = r.t + 2; Emit(SwEv.P5Burst, d.x, d.y); }   // 임시값
            }
            if (d.sig == GateSig)
            {
                if (Lv("z5_prison") > 0 && r.t < r.prisonUntil) dmg = Math.Max(1, RoundP(dmg * 1.5));   // 임시값
                if (Lv("z5_wedge") > 0 && d.frz > 0 && src == 0 && dmgCat <= 0 && spread)
                {
                    if (++d.wedgeHits == 3) { dmg += Math.Max(1, RoundP(Pow * 2)); d.wedgeHits = 0; Emit(SwEv.P5Burst, d.x, d.y); }   // 임시값
                }
                if (Lv("z5_weak") > 0 && r.t < r.shellUntil) dmg = Math.Max(1, RoundP(dmg * 1.25));   // 임시값
                if (Lv("z7_mark") > 0 && src == 0 && dmgCat <= 0 && spread)
                {
                    if (r.t < d.markUntil && !(Frontier >= 5 && Frontier <= 7 && (WeakHit(d, px, py) || Frontier == 5 && r.t < r.shellUntil)) && (px - (d.x + d.markX)) * (px - (d.x + d.markX)) + (py - (d.y + d.markY)) * (py - (d.y + d.markY)) <= JR(d) * JR(d) * 0.0625) dmg *= 2;   // 임시값
                    d.markX = px - d.x; d.markY = py - d.y; d.markUntil = r.t + 3; Emit(SwEv.P5Mark, px, py);   // 임시값
                }
            }
            if (Lv("z5_edge") > 0 && P5Edge(d)) { dmg = Math.Max(1, RoundP(dmg * 1.5)); Emit(SwEv.P5Edge, d.x - 12, d.y, 0, 0, null, d.x + 12, d.y); }   // 임시값   // 임시값
            return dmg;
        }
        void P5LinkedHit(Junk d, int raw, int src, bool spread)
        {
            if (R.p5LinkBusy || !spread) return;
            if (Lv("z4_link") <= 0 && Lv("z5_cable") <= 0) return;
            R.p5LinkBusy = true;
            var seen = new HashSet<Junk> { d };
            if (Lv("z4_link") > 0 && (d.att == Att.Cable || d.k == Tank))
            {
                foreach (var q in new[] { d.link1, d.link2 }) if (q != null && !q.dead && seen.Add(q)) { Emit(SwEv.Beam, d.x, d.y, 0, 0, null, q.x, q.y); Hit(q, Math.Max(1, RoundP(raw * (d.att == Att.Cable ? 1 : 0.5))), src, false); }   // 임시값
            }
            R.p5LinkBusy = false;
        }
        void P5Kill(Junk d, int src, bool primary)
        {
            var r = R;
            if (Lv("z6_charge") > 0 && primary && d.sig != GateSig && ++r.chargeKills % 8 == 0 && r.pend.Count < PendCap)
            {
                r.pend.Add(new Blast { x = d.x, y = d.y, t = 0.3, R = 28, dk = 0.6, wid = HoleCat, p5Charge = true }); Emit(SwEv.P5Mark, d.x, d.y);   // 임시값
            }
            if (Lv("z5_cable") > 0 && d.att == Att.Cable && d.grp > 0 && !r.p5LinkBusy)
            {
                r.p5LinkBusy = true; int count = 0;
                for (int i = 0, total = r.junk.Count; i < total && count < 12; i++) { var q = r.junk[i]; if (q.dead || q.att != Att.Cable || q.grp != d.grp || q == d) continue; count++; Emit(SwEv.Beam, d.x, d.y, 0, 0, null, q.x, q.y); Hit(q, Math.Max(1, RoundP(Pow * 0.5)), 2, false); }   // 임시값
                r.p5LinkBusy = false;
            }
            if (Lv("z6_ice") > 0 && d.att == Att.Ice) P5IceBreak(d, Math.Max(1, (int)Math.Round(Pow)));
            if (Lv("z7_fall") > 0 && d.sig != GateSig && (Types[d.k].heavy || Types[d.k].big) && r.falling.Count < 8)
            {
                double dx = EX - d.x, dy = EY - d.y, len = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
                var f = SpawnFree(Chip, d.x, d.y, dx / len * 180, dy / len * 180, 1); f.sp = -3; f.hp = f.max = 1; r.falling.Add(f); Emit(SwEv.P5Burst, d.x, d.y);   // 임시값
            }
            if (Lv("z7_combo") > 0 && d.sig != GateSig)
            {
                r.comboKills = r.t - r.comboAt <= 1 ? Math.Min(11, r.comboKills + 1) : 1; r.comboAt = r.t;   // 임시값
                if (r.comboKills == 2 || r.comboKills == 5 || r.comboKills == 10) Emit(SwEv.P5Combo, r.ax, r.ay - 24, r.comboKills);
            }
            if (r.p5BlastActive && d.sig != GateSig) r.blastKills++;
        }
        double P5ComboValue() => Lv("z7_combo") > 0 ? 1 + Math.Min(10, Math.Max(0, R.comboKills - 1)) * (Lv("z7_combo") == 1 ? 0.03 : Lv("z7_combo") == 2 ? 0.04 : 0.05) : 1;   // 임시값
        void P5BlastEnd()
        {
            var r = R;
            if (Lv("z7_live") > 0 && r.blastKills >= 21) { r.highlightUntil = r.t + 0.5; r.audience += 0.1; Emit(SwEv.P5Highlight, r.ax, r.ay, r.blastKills); }   // 임시값
            r.p5BlastActive = false; r.blastKills = 0;
        }
        void P5Tick(double dt)
        {
            var r = R;
            if (Lv("z4_heat") > 0 && r.heatUntil > r.t && r.t >= r.heatNext)
            {
                r.heatNext += 1; var gate = GateJunk;
                if (gate != null && GateReady) { int damage = Math.Max(1, (int)Math.Round(r.heatDamage * 0.3)); r.gateDmgDone += Math.Min(damage, gate.hp); int old = dmgCat; dmgCat = NovaCat; Tally(Math.Min(damage, gate.hp), 2); gate.hp -= damage; gate.hit = 0.12; GateHit(gate); if (gate.hp <= 0) Kill(gate, 2, 1); dmgCat = old; Emit(SwEv.P5Mark, gate.x, gate.y); }   // 임시값
            }
            if (Lv("z6_suckshot") > 0 && r.holding && r.t >= r.suckNext)
            {
                r.suckNext = r.t + 0.5; Emit(SwEv.Beam, r.ax, r.ay, 0, 0, null, r.hx, r.hy);   // 임시값
                int count = r.junk.Count;
                for (int i = 0; i < count; i++) { var d = r.junk[i]; if (d.dead || d.sig == GateSig || SegmentDistance2(d.x, d.y, r.ax, r.ay, r.hx, r.hy) > 49) continue; p5SuckDamage = true; Hit(d, Math.Max(1, (int)Math.Round(Pow * 0.4)), 2, false); p5SuckDamage = false; if (d.dead) r.suckKills++; }   // 임시값
            }
            for (int i = r.p5Lines.Count - 1; i >= 0; i--)
            {
                var line = r.p5Lines[i]; if (r.t >= line.until) { r.p5Lines.RemoveAt(i); continue; }
                if (r.t < line.next) continue;
                line.next = r.t + 0.2;
                if (line.grid) { Emit(SwEv.Beam, line.x, line.y, 0, 0, null, line.x2, line.y); Emit(SwEv.Beam, line.x2, line.y, 0, 0, null, line.x2, line.y2); Emit(SwEv.Beam, line.x2, line.y2, 0, 0, null, line.x, line.y2); Emit(SwEv.Beam, line.x, line.y2, 0, 0, null, line.x, line.y); }
                else Emit(SwEv.Beam, line.x, line.y, 0, 0, null, line.x2, line.y2);   // 임시값
                for (int j = 0, count = r.junk.Count; j < count; j++)
                {
                    var d = r.junk[j]; if (d.dead || d.sig == GateSig || line.hit.Contains(d) || (line.grid ? d.x < line.x || d.x > line.x2 || d.y < line.y || d.y > line.y2 : SegmentDistance2(d.x, d.y, line.x, line.y, line.x2, line.y2) > 49)) continue;   // 임시값
                    line.hit.Add(d); Hit(d, line.damage, line.source, false);
                }
            }
            for (int i = r.falling.Count - 1; i >= 0; i--)
            {
                var f = r.falling[i]; if (f.dead || !r.junk.Contains(f)) { r.falling.RemoveAt(i); continue; }
                foreach (var d in r.junk) if (!d.dead && d != f && d.sig != GateSig && SegmentDistance2(d.x, d.y, f.x - f.vx * dt, f.y - f.vy * dt, f.x, f.y) <= 100) { Hit(d, Math.Max(1, RoundP(Pow * 0.7)), 2, false); P53Removed(f); f.dead = true; break; }   // 임시값
                if (f.dead) r.falling.RemoveAt(i);
            }
        }
        void P5NovaGrowth(NovaStar star)
        {
            if (Lv("z4_cut") <= 0 || R.p5Lines.Count >= 16) return;
            double dx = R.ax - star.x, dy = R.ay - star.y, len = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
            var line = new P5Line { x = star.x, y = star.y, x2 = star.x + dx / len * 160, y2 = star.y + dy / len * 160, until = R.t + 1, damage = Math.Max(1, RoundP(Pow * NovaDamageK(star.eaten) * 0.35)), source = 2 };   // 임시값
            R.p5Lines.Add(line); Emit(SwEv.Beam, line.x, line.y, 0, 0, null, line.x2, line.y2);
        }
        void P5NovaBlast(Junk d, int damage)
        {
            if (Lv("z4_heat") <= 0 || d.sig != GateSig || damage <= 0) return;
            R.heatDamage = damage; R.heatNext = R.t + 1; R.heatUntil = R.t + 3.01; Emit(SwEv.P5Mark, d.x, d.y);   // 임시값
        }
        void P5IceBreak(Junk d, int damage)
        {
            var r = R;
            if (Lv("z6_ice") > 0 && d.att == Att.Ice && d.grp > 0 && !r.p5IceBusy)
            {
                r.p5IceBusy = true; int count = 0;
                for (int i = 0, total = r.junk.Count; i < total && count < 12; i++) { var q = r.junk[i]; if (q.dead || q == d || q.att != Att.Ice || q.grp != d.grp) continue; count++; Emit(SwEv.Beam, d.x, d.y, 0, 0, null, q.x, q.y); Hit(q, Math.Max(1, RoundP(damage * 0.3)), 2, false); }   // 임시값
                r.p5IceBusy = false;
            }
        }
        void P5OrbMove(Orb o, double oldX, double oldY)
        {
            if (Lv("z6_grid") <= 0 || o.x == oldX && o.y == oldY) return;
            int steps = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(o.x - oldX), Math.Abs(o.y - oldY)) / 10));   // 임시값
            for (int n = 0; n <= steps; n++)
            {
                int cx = (int)Math.Floor((oldX + (o.x - oldX) * n / steps) / 40), cy = (int)Math.Floor((oldY + (o.y - oldY) * n / steps) / 40), cell = cx + cy * 4096;   // 임시값
                if (cell == o.gridCell) continue;
                o.gridCell = cell; R.gridVisits.TryGetValue(cell, out int passes); R.gridVisits[cell] = ++passes;
                if (passes % 3 != 0 || R.p5Lines.Count >= 16) continue;   // 임시값
                R.p5Lines.Add(new P5Line { x = cx * 40, y = cy * 40, x2 = cx * 40 + 40, y2 = cy * 40 + 40, grid = true, until = R.t + 1, damage = Math.Max(1, RoundP(Pow * ZapK * 0.3)), source = 2 });   // 임시값
            }
        }
        void P5MineBlast(double x, double y)
        {
            if (Lv("z7_minebelt") <= 0 || R.p5Lines.Count >= 16) return;
            double dx = x - EX, dy = (y - EY) / Tilt, len = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
            var line = new P5Line { x = x, y = y, x2 = x - dy / len * 100, y2 = y + dx / len * 100 * Tilt, until = R.t + 1, damage = Math.Max(1, RoundP(BlastDmg * 0.3)), source = 2 };   // 임시값
            R.p5Lines.Add(line); Emit(SwEv.Beam, line.x, line.y, 0, 0, null, line.x2, line.y2);
        }
        void P5Herd(double dt, Drone dr)
        {
            if (Lv("z5_herd") <= 0 || Frontier != 5) return;
            double inner = Orbits[S.orbit].bi, middle = inner + (Bo - inner) * 0.5, gapHalf = (Bo - inner) * Orbits[S.orbit].gap * 0.5;   // 임시값
            foreach (var d in R.junk)
            {
                if (d.dead || d.sig == GateSig || d.free || Math.Abs(P5Radius(d) - middle) > gapHalf + 30) continue;   // 임시값
                double dx = d.x - dr.x, dy = d.y - dr.y;
                if (dx * dx + dy * dy > 3600) continue;   // 임시값
                double previous = d.rr; d.rr += Math.Sign(middle - d.rr) * Math.Min(Math.Abs(middle - d.rr), 15 * dt);
                if (Math.Abs(d.rr - previous) > 0.01 && R.t >= d.netNext) { d.netNext = R.t + 0.3; Emit(SwEv.Beam, dr.x, dr.y, 0, 0, null, d.x, d.y); }   // 임시값
            }
        }
    }
}
