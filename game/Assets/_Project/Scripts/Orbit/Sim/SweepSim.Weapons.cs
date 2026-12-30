using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // ⚔ 무기 · 빔 · 맞음 · 부서짐 · 돈 받기 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // Presentation milestones only. The payout multiplier has its own cap.
        public static readonly IReadOnlyList<int> ChainMarks =
            Array.AsReadOnly(new[] { 0, 10, 30, 80, 200, 500, 750, 1000, 1500 });

        // ───────────────────────── ⚔ 무기 여섯 더 (09-24 설계서 4단계) — 진공 청소기 · 기뢰 · 냉동 빔 · 분열탄 · 자석 펄스 · 레일건
        public static readonly double[] FireRate = { 1, 0.25, 1, 0.25, 2.2, 0.25, 1.6, 3, 3.2 };   // 무기마다 쏘는 간격 (Gap 배수)
        double BPower(string w) => (1 + 0.2 * Lv("w_" + w + "_be")) * (Lv("w_" + w + "_bx") > 0 ? 2 : 1);   // 임시값
        void BEvent(int weapon, double x, double y, double x2 = 0, double y2 = 0, double value = 0, TeslaCast tesla = TeslaCast.None) =>
            Emit(SwEv.WeaponB, x, y, value, weapon, null, x2, y2, tesla: tesla);
        Junk BNearest(double x, double y, Junk except = null, bool big = false)
        {
            Junk best = null; double distance = double.MaxValue;
            foreach (var d in R.junk) { if (d.dead || d == except || big && !Types[d.k].big) continue; double dx = d.x - x, dy = d.y - y, dd = dx * dx + dy * dy; if (dd < distance) { best = d; distance = dd; } }
            return best;
        }
        double vacMul = 1;                                                   // 청소기로 부순 것 — 값이 더 붙는다

        // 🌀 진공 청소기 — 청소선에서 부채꼴로 빨아들인다 (작은 것 떼에 강함 · 큰 것은 못 삼킨다)
        // 🌀 청소기 — 조준점에 소용돌이 원. 원 안의 것이 가운데로 빨려 들며 부서진다, 가운데 닿으면 흡수 (09-24 사장님 「원 영역 그리고 그 부분이 흡수되게」)
        public double VacR => (46 + 0.8 * ClawR) * (Lv("w_vac_u") >= 1 ? 1.3 : 1) * (1 + 0.2 * Lv("w_vac_u"));
        void Vac()
        {
            var r = R; int u = Lv("w_vac_u"); bool awk = Lv("w_vac_a") > 0;
            double cx = r.ax, cy = r.ay, rad = VacR, per = Pow * 0.45;
            var tip = LaunchSide(3, cx, cy);
            bool any = false;
            vacMul = (u >= 2 ? 1.6 : 1.3) + 0.2 * Lv("w_vac_u");
            for (int ji = 0, jn = r.junk.Count; ji < jn && ji < r.junk.Count; ji++)
            {
                var d = r.junk[ji]; if (d.dead || Types[d.k].big) continue;
                double dx = cx - d.x, dy = cy - d.y, dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist > rad + JR(d)) continue;
                if (!d.free) { d.free = true; d.vx = d.vy = 0; }
                d.capT = 0.5; d.vx += dx * 1.2; d.vy += dy * 1.2;                     // 가운데로 끌려온다
                int dmg = RoundP(per * (dist < 16 ? 4 : 1)); if (dmg <= 0) continue;   // 가운데 닿으면 흡수
                bool was = d.dead; Hit(d, dmg, 0, true); any = true;
                if (!was && d.dead && Lv("w_vac_b") > 0) { var target = GateJunk ?? BBiggest(); if (target != null) { BEvent(3, d.x, d.y, target.x, target.y, BPower("vac")); Hit(target, Math.Max(1, RoundP(Pow * 0.6 * BPower("vac"))), 0, false); } }   // 임시값
                if (!was && d.dead && awk) { r.vacAmmo++; if (r.vacAmmo >= 25) { r.vacAmmo = 0; r.pend.Add(new Blast { wid = 3, x = cx, y = cy, t = 0.25, R = 70, w = true }); Emit(SwEv.Bolt, tip.x, tip.y, 0, 1, null, cx, cy); Emit(SwEv.Pop, cx, cy - 20, 0, 3, Loc.T("압축 고철탄!")); } }
            }
            vacMul = 1;
            Emit(SwEv.Vac, cx, cy, rad, 0);
            if (any) OnHit(0.25);
        }

        // 💣 기뢰 — 조준 자리에 깔아 둔다. 궤도를 돌던 잔해가 지나가면 쾅 (무기 폭발이라 번질 수 있다)
        Junk BBiggest() { Junk best = null; foreach (var d in R.junk) if (!d.dead && (best == null || d.max > best.max)) best = d; return best; }
        // Presentation IDs within Ring and Blast. A launch is not an electric impact.
        public const int MinePlacementRing = 5, MineBlastFx = 4;
        public const double MineStickSeconds = 1, MineChainSeconds = .14, MineFenceSeconds = .2;
        public double MineArmSeconds => Lv("mine_fuse") > 0 ? .2 : .4;

        void MineLay()
        {
            var r = R; int u = Lv("w_mine_u");
            int cap = 3 + (u >= 1 ? 2 : 0) + Lv("w_mine_u") + 2*Lv("mine_stock");
            int count = Lv("w_mine_a") > 0 ? 2 : 1;
            var tip = LaunchSide(4, r.ax, r.ay);
            double dx = r.ax - tip.x, dy = r.ay - tip.y, length = Math.Max(1, Math.Sqrt(dx*dx+dy*dy));
            for (int i=0;i<count;i++)
            {
                double offset = count == 1 ? 0 : (i == 0 ? -32 : 32);
                double x = r.ax - dy/length*offset, y = r.ay + dx/length*offset;
                if (r.mines.Count >= cap) r.mines.RemoveAt(0);
                r.mines.Add(new Blast { launchX = tip.x, launchY = tip.y, powerScale = wMul, x = x, y = y, t = MineArmSeconds, R = (45 + 0.25 * ClawR) * (u >= 2 ? 1.4 : 1) * (1 + 0.15 * Lv("w_mine_u")) });
                Emit(SwEv.Ring, x, y, 18, MinePlacementRing);
            }
        }
        void Mines(double dt)
        {
            var r = R; if (r.mines.Count == 0) return;
            bool awk = Lv("w_mine_a") > 0;
            for (int i = r.mines.Count - 1; i >= 0; i--)
            {
                var m = r.mines[i];
                if(m.attached!=null&&!m.attached.dead){m.x=m.attached.x;m.y=m.attached.y;}
                bool chainTriggered=false;
                if(m.chainDelay>=0){m.chainDelay-=dt;chainTriggered=m.chainDelay<=0;}
                if (m.t > 0 && !chainTriggered) { m.t -= dt; continue; }
                if (m.attached==null && Lv("w_mine_b") > 0) { var target = BNearest(m.x, m.y, null, true); if (target != null) { double dx = target.x - m.x, dy = target.y - m.y, dist = Math.Sqrt(dx * dx + dy * dy); if (dist > 1) { double step = Math.Min(dist, (25 * BPower("mine")) * dt); m.x += dx / dist * step; m.y += dy / dist * step; } } }   // 임시값
                bool boom = chainTriggered;
                if(m.attached!=null){m.stickTime-=dt;boom|=m.stickTime<=0;}
                if(!boom&&m.attached==null)foreach (var d in r.junk) { if (d.dead || d.fade < 0.35) continue; double dx = d.x - m.x, dy = d.y - m.y; if (dx * dx + dy * dy < 18 * 18) { if(Lv("path_mine_stick")>0){m.attached=d;m.stickTime=MineStickSeconds;m.x=d.x;m.y=d.y;}else boom = true; break; } }
                if (!boom) continue;
                r.mines.RemoveAt(i);
                QueueMineChain(m);
                if(m.attached!=null&&Lv("path_mine_stick_up")>0)m.powerScale*=1.5;
                P5MineBlast(m.x, m.y);
                r.pend.Add(new Blast { powerScale = m.powerScale, wid = 4, x = m.x, y = m.y, t = 0.01, R = m.R, w = true });
                if (Lv("w_mine_b") > 0) { r.pend.Add(new Blast { wid = 4, x = m.x, y = m.y, t = 0.02, R = m.R, dk = 0.4 * BPower("mine") }); BEvent(4, m.x, m.y, m.x, m.y, BPower("mine")); }   // 임시값
                OnHit(1);
            }
            // 각성 — 기뢰끼리 레이저 울타리 (지나가는 것을 태운다)
            if (awk && r.mines.Count >= 2)
            {
                r.fenceT -= dt; if (r.fenceT > 0) return; r.fenceT = MineFenceSeconds;
                for (int i = 0; i + 1 < r.mines.Count; i++)
                {
                    var a = r.mines[i]; var b = r.mines[i + 1];
                    double ux = b.x - a.x, uy = b.y - a.y, L = Math.Sqrt(ux * ux + uy * uy); if (L < 1) continue; ux /= L; uy /= L;
                    for (int ji = 0, jn = r.junk.Count; ji < jn && ji < r.junk.Count; ji++)
                    {
                        var d = r.junk[ji]; if (d.dead) continue;
                        double px = d.x - a.x, py = d.y - a.y, t = px * ux + py * uy; if (t < 0 || t > L) continue;
                        if (Math.Abs(px * uy - py * ux) > 8 + JR(d)) continue;
                        Hit(d, Math.Max(1, RoundP(Pow * 0.5)), 0, true);
                    }
                    Emit(SwEv.Laser, a.x, a.y, 3, 16, null, b.x, b.y);
                }
            }
        }

        // 서리 원 폭발 — 보조 냉동 무기
        public static double FrostK = 0.42, FrostHold = 1.0;   // 임시값
        public double FrzMul => 2 * (1+.35*Lv("frost_brittle"));
        public double BossFrzMul => 1.25 + .15 * Lv("frost_brittle");
        public double FrostR => awkRad * (44 + 6 * EffectLevel("c_rad") + 8 * Lv("w_frz_u")) * (1 + Part("rad")) * (Lv("w_frz_u") >= 1 ? 1.3 : 1) * (1 + 0.2 * Lv("w_frz_u"));
        double FrostDuration => FrostHold + .8 * Lv("frost_hold") + (Lv("w_frz_u")>0 ? .5 : 0) + .5 * Lv("w_frz_u");

        void FrostShot()
        {
            var r = R; double cx = r.ax, cy = r.ay, rad = FrostR, hold = FrostDuration;
            bool crit = Rnd() < Crit, any = false; int dmg = Math.Max(1, RoundP(Pow * FrostK * (1 + 0.1 * Lv("w_frz_u")) * (crit ? CritX : 1)));
            for (int ji = 0, jn = r.junk.Count; ji < jn && ji < r.junk.Count; ji++)
            {
                var d = r.junk[ji]; if (d.dead) continue;
                double dx = d.x - cx, dy = d.y - cy; if (dx * dx + dy * dy > (rad + JR(d)) * (rad + JR(d))) continue;
                any = true; Hit(d, d.sig == GateSig ? (int)Math.Round(dmg * (1 + 0.2 * Lv("w_frz_u"))) : dmg, 0, true);   // 🔫 빙점 균열 · 치고 나서 얼린다 — 다음 방부터 두 배
                if (!d.dead) { if (d.frz <= 0) Emit(SwEv.Shatter, d.x, d.y, 0, 1); d.frz = ExtendedFreeze(d, hold); if (d.sig == GateSig && Lv("z5_prison") > 0) { r.prisonUntil = r.t + 2; Emit(SwEv.P5Mark, d.x, d.y); } }   // 임시값
            }
            var tip = LaunchSide(5, cx, cy);
            Emit(SwEv.Laser, tip.x, tip.y, rad, 32 | 64, null, cx, cy);
            Emit(SwEv.Strike, cx, cy, rad, any ? 1 : 0, "aux");
            if (any && crit) Emit(SwEv.Crit, cx, cy - rad - 8);
            if (any) OnHit(1);
        }

        // 낙하 후 여러 파편으로 갈라지는 보조 분열탄
        public const double ClusterFlightTime = .35;
        public static double ClusK = 0.8, ClusFragK = 0.5;   // 임시값
        public int ClusN => 4 + EffectLevel("c_rad") / 3 + 2 * Lv("w_clus_u") + Lv("w_clus_u");
        void ClusShot() => ClusterFrom(LaunchSide(6, R.ax, R.ay));
        void ClusterFrom((double x, double y) tip)
        {
            var r = R; int u = Lv("w_clus_u"); bool awk = awakening && Lv("w_clus_a") > 0; double xk = awkPow * UpgradeDamageScale(Lv("w_clus_u"));   // ✨ 각성 한 방은 늦게 터지는 포탄에도
            double ax = r.ax, ay = r.ay, R0 = awkRad * (26 + 5 * EffectLevel("c_rad")) * (1 + Part("rad"));
            Emit(SwEv.Shell, tip.x, tip.y, 0, 0, null, ax, ay, ClusterPart.Shell);
            r.pend.Add(new Blast { x = ax, y = ay, t = ClusterFlightTime, R = R0, dk = ClusK * xk, cluster = ClusterPart.Shell, wid = 6, awake = awakening });
            int n = ClusN;
            var targets = new List<Junk>();
            if (u >= 2 || Lv("cluster_target")>0) { foreach (var d in r.junk) if (!d.dead) { double dx = d.x - ax, dy = d.y - ay; if (dx * dx + dy * dy < 130 * 130) targets.Add(d); } }
            for (int k = 0; k < n; k++)
            {
                double fx, fy;
                if ((u >= 2 || Lv("cluster_target")>0) && targets.Count > 0) { var t = targets[Lv("cluster_target")>0?k%targets.Count:rng.Next(targets.Count)]; fx = t.x; fy = t.y; }
                else { double a = k * Math.PI * 2 / n + Rnd(-0.3, 0.3), dd = Rnd(40, 85); fx = ax + Math.Cos(a) * dd; fy = ay + Math.Sin(a) * dd * Tilt; }
                double t0 = 0.47 + k * 0.03;
                r.pend.Add(new Blast { x = fx, y = fy, t = t0, R = (16 + 5 * Lv("w_clus_u")) * awkRad * (1+.25*Lv("cluster_radius")), dk = ClusFragK * xk, cluster = ClusterPart.Shard, wid = 6, awake = awakening });   // 🔫 파편 관통
                Emit(SwEv.Shell, ax, ay, t0, 1, null, fx, fy, ClusterPart.Shard);
                for (int j = 0; j < (awk ? 2 : 0) + (u >= 3 ? 1 : 0); j++) r.pend.Add(new Blast { x = fx + Rnd(-28, 28), y = fy + Rnd(-20, 20), t = t0 + 0.16 + j * 0.03, R = 11, dk = ClusFragK * 0.5 * xk, cluster = ClusterPart.Splinter, wid = 6, awake = awakening });   // 🔫 이차 분열
            }
            if (u >= 2) { var gj = GateJunk; if (gj != null && GateReady) { double gx = gj.x - ax, gy = gj.y - ay; if (gx * gx + gy * gy < (R0 + 60) * (R0 + 60)) for (int q = 0; q < u - 1; q++) r.pend.Add(new Blast { x = gj.x, y = gj.y, t = 0.5 + q * 0.05, R = 18, dk = ClusFragK * xk, cluster = ClusterPart.Shard, wid = 6, awake = awakening }); } }   // 🔫 집중 파쇄
            if (Lv("w_clus_b") > 0) { r.pend.Add(new Blast { x = ax, y = ay, t = 0.9, R = R0 * 0.8, dk = ClusFragK * BPower("clus"), cluster = ClusterPart.Shard, wid = 6 }); BEvent(6, ax, ay, ax, ay, BPower("clus")); }   // 임시값
            Emit(SwEv.Strike, ax, ay, R0, 1, "aux");
            OnHit(0.5);
        }
        // ☄ 궤도 포격 — 조준점에 과녁 · 잠시 뒤 철갑탄이 떨어져 크게 터진다 (원본 gear-era-1124 SweepSim.NewWeapons.cs · 11-27 9번째 보조 무기 · 장비 · 전설 효과는 뺌)
        public static double OrbDelay = 0.6, OrbK = 2.2, OrbRK = 0.85;   // 원본 11-15 3차 포격 범위 ×0.85 (07b601a7)
        public double OrbR => (1+.25*Lv("orb_radius")) * OrbRK * (44 + 0.3 * ClawR) * (Lv("w_orb_u") >= 1 ? 1.3 : 1) * (1 + 0.15 * Lv("w_orb_u")) * (Lv("w_orb_x") > 0 ? 1.3 : 1) * BlastK;   // 폭발 범위 칸도 먹게 (a271d80c)
        void Orbital()
        {
            var r = R; double x = r.ax, y = r.ay, rad = OrbR * RadK, dk = OrbK * wMul * (1 + 0.15 * Lv("w_orb_u")) * clickMul;
            P53Orb(Pow * dk);
            int u = Lv("w_orb_u"); bool awk = Lv("w_orb_a") > 0;
            void Drop(double px, double py, double t, double R0, double k)
            {
                t*=Lv("orb_fast")>0?.7:1;
                r.pend.Add(new Blast { x = px, y = py, t = t, R = R0, dk = k, wid = OrbCat });
                Emit(SwEv.Orb, px, py, R0, 0, null, t);                             // 화면: 과녁 표시 → t초 뒤 철갑탄
            }
            if (Lv("w_orb_b") > 0) { var target = BNearest(x, y, null, true); if (target != null) { x = target.x; y = target.y; BEvent(8, r.ax, r.ay, x, y, BPower("orb")); } }   // 임시값
            // Launch a carrier above the playfield, then fan the shells out on descent.
            double top = RackCenterY - RackHalf * 54;
            LaunchSide(OrbCat, x + (y - top) * .35, top);
            Drop(x, y, OrbDelay, rad, dk * (Lv("w_orb_b") > 0 ? BPower("orb") : 1));
            if (u >= 2) Drop(x + Rnd(-40, 40), y + Rnd(-28, 28), OrbDelay + 0.25, rad * 0.8, dk * 0.7);   // 한 발 더
            if (u >= 3) for (int k = 0; k < 4; k++) { double a = k * Math.PI / 2 + Rnd(-0.3, 0.3); Drop(x + Math.Cos(a) * rad * 1.3, y + Math.Sin(a) * rad * 1.3 * Tilt, OrbDelay + 0.12 + k * 0.05, rad * 0.5, dk * 0.4); }   // 특화 3단계 — 둘레에 작은 포격 넷
            if (awk) for (int k = 1; k <= 3; k++) r.pend.Add(new Blast { x = x, y = y, t = (OrbDelay + 0.5 * k)*(Lv("orb_fast")>0?.7:1), R = rad * (0.6 + 0.3 * k), dk = dk * 0.35, wid = OrbCat, orbAfter = true });   // 각성 — 떨어진 자리가 세 번 더 터진다
            OnHit(0.5);
        }

        void ShellBurst(double x, double y, double Rb, double dk, int source = 0, bool orbAfter = false, ClusterPart cluster = ClusterPart.None, TeslaCast tesla = TeslaCast.None)
        {
            Emit(orbAfter ? SwEv.OrbAfter : SwEv.Blast, x, y, Rb, dmgCat == OrbCat ? 3 : 1, cluster: cluster, tesla: tesla);               // k 1 = 맞는 범위 그대로 그린다 · 3 = 궤도 포격 (화면이 섬광 · 팔각 범위를 따로 그린다)
            bool crit = Rnd() < Crit; int dmg = Math.Max(1, RoundP(Pow * dk * (crit ? CritX : 1)));
            var list = R.junk;
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i]; if (d.dead) continue;
                double dx = d.x - x, dy = d.y - y, rr = Rb + JR(d);
                if (dx * dx + dy * dy > rr * rr) continue;
                P53Ice(d, x, y); Hit(d, dmg, source, true);
                if (dmgCat == 6) P53Fan(d, dmg);
            }
            if (crit) Emit(SwEv.Crit, x, y - Rb - 8);
        }
        void Shatter(Junk d)                                                  // 언 것이 부서질 때 — 옆을 친다 (각성: 옆도 얼린다)
        {
            bool awk = Lv("w_frz_a") > 0;
            for (int ji = 0, jn = R.junk.Count; ji < jn && ji < R.junk.Count; ji++)
            {
                var q = R.junk[ji]; if (q.dead || q == d) continue;
                int fc = Lv("w_frz_u"); double dx = q.x - d.x, dy = q.y - d.y, sr = 34 + 12 * fc; if (dx * dx + dy * dy > sr * sr) continue;   // 🔫 빙쇄 전파
                if ((awk || fc > 0) && q.frz <= 0) q.frz = 2;
                if (q.sig == GateSig && !GateReady) continue;
                { int sd = awakening ? Math.Max(1, RoundP(Pow * (0.6 + 0.2 * fc))) : SideDamage(Math.Max(1, RoundP(Pow * (0.6 + 0.2 * fc))), 5, Rnd()); sd = BoostHit(sd); if (R != null) { double a = Math.Min(sd, Math.Max(0, q.hp)); R.dmgBy[5] += a; DbgCat[5] += a; } q.hp -= sd; }
                q.hit = 0.12; if (q.hp <= 0) { int sv = dmgCat; dmgCat = 5; Kill(q, 0, 1); dmgCat = sv; }
            }
            if (Lv("w_frz_b") > 0) { var target = BNearest(d.x, d.y, d); if (target != null) { double ux = target.x - d.x, uy = target.y - d.y, len = Math.Sqrt(ux * ux + uy * uy); if (len > 1) { ux /= len; uy /= len; BEvent(5, d.x, d.y, d.x + ux * 180, d.y + uy * 180, BPower("frz")); foreach (var q in R.CurrentTargets) { if (q.dead || q == d) continue; double px = q.x - d.x, py = q.y - d.y, t = px * ux + py * uy; if (t > 0 && t < 180 && Math.Abs(px * uy - py * ux) < JR(q) + 5) Hit(q, Math.Max(1, RoundP(Pow * 0.5 * BPower("frz"))), 0, false); } } } }   // 임시값
            Emit(SwEv.Shatter, d.x, d.y, 0, 2);
        }

        // ⚡ 레일건 — 모았다가 한 줄로 관통. 엄청 세다 · 장갑도 뚫는다 (강화: 빨리 모음 · 뚫을수록 세짐 · 각성: 튕겨 한 번 더)
        void Rail()
        {
            var r = R; int u = Lv("w_rail_u"); bool awk = Lv("w_rail_a") > 0;
            var (sx, sy) = LaunchSide(7, r.ax, r.ay);
            double dx0 = r.ax - sx, dy0 = r.ay - sy, L0 = Math.Sqrt(dx0 * dx0 + dy0 * dy0);
            if (L0 < 1) return;
            double ux = dx0 / L0, uy = dy0 / L0, len = L0 + 420 + 120 * Lv("w_rail_u");
            RailLine(sx, sy, ux, uy, len, u >= 2);
            if (Lv("w_rail_b") > 0) { double edge = len; if (ux > 0) edge = Math.Min(edge, (960 - sx) / ux); else if (ux < 0) edge = Math.Min(edge, -sx / ux); if (uy > 0) edge = Math.Min(edge, (600 - sy) / uy); else if (uy < 0) edge = Math.Min(edge, -sy / uy); double ex = sx + ux * edge, ey = sy + uy * edge; BEvent(7, ex, ey, sx, sy, BPower("rail")); RailLine(ex, ey, -ux, -uy, edge, u >= 2, BPower("rail"), 1); }   // 임시값
            if (awk) { double back = L0 + 40; RailLine(sx + ux * back, sy + uy * back, -ux, -uy, back, u >= 2, 1, 2); }
            OnHit(1);
        }
        void RailLine(double sx, double sy, double ux, double uy, double len, bool grow, double power = 1, int visual = 0)
        {
            double originalLength = len;
            if (P53Gap(sx, sy, sx + ux * len, sy + uy * len)) len += 80;   // 임시값
            var r = R; double dmg = Pow * 6 * power * (Rnd() < Crit ? CritX : 1);
            var hit = new List<Junk>();
            for (int ji = 0, jn = r.junk.Count; ji < jn && ji < r.junk.Count; ji++)
            {
                var d = r.junk[ji]; if (d.dead) continue;
                double px = d.x - sx, py = d.y - sy, t = px * ux + py * uy; if (t < 0 || t > len) continue;
                if (Math.Abs(px * uy - py * ux) > 10*(1+.4*Lv("rail_width")) + JR(d)) continue;
                hit.Add(d);
            }
            hit.Sort((a, b) => ((a.x - sx) * ux + (a.y - sy) * uy).CompareTo((b.x - sx) * ux + (b.y - sy) * uy));
            bool extraHit = false;
            double firstDamage = dmg;
            int passed = 0;
            foreach (var d in hit)
            {
                if ((d.x - sx) * ux + (d.y - sy) * uy > originalLength)
                {
                    if (extraHit) continue;
                    extraHit = true;
                }
                // Dense, durable debris can put 60+ hits ahead of an endless boss.
                // Each additional pierce after ten adds 15% of the initial shot against that boss.
                double applied = M.endless && d.sig == GateSig && passed > 10
                    ? firstDamage * (Math.Pow(1.15, 10) + .15 * (passed - 10))
                    : dmg;
                pierce = true;
                Hit(d, Math.Max(1, (int)Math.Round(applied)), 0, true);
                pierce = false;
                if (grow) { dmg *= 1.15; passed++; }
            }
            if(visual==0 && hit.Count>0 && Lv("rail_finish")>0) { var last=hit[hit.Count-1]; r.pend.Add(new Blast { x=last.x,y=last.y,t=.08,R=30,dk=1.8*wMul,wid=7 }); }
            Emit(SwEv.Rail, sx, sy, hit.Count, visual, null, sx + ux * len, sy + uy * len);
        }

        void Claw(double dt)
        {
            var r = R;
            r.next -= dt;
            if (Lv("c_magnet") > 0)
            {
                double mr = Math.Max(ClawR, PickR) + 40 + 20 * Lv("c_magnet");
                foreach (var d in r.junk)
                {
                    if (d.dead || d.k != Chip) continue;
                    double dx = r.ax - d.x, dy = r.ay - d.y, dd = dx * dx + dy * dy;
                    if (dd > mr * mr || dd < 100) continue;
                    if (!d.free) { d.free = true; d.vx = d.vy = 0; }
                    d.capT = 0.5; d.vx += dx * 2.5 * dt; d.vy += dy * 2.5 * dt;
                }
            }
            // 청소선 — 조준 방향 쪽 바깥 궤도로 (무기는 여기서 나간다)
            {
                double want = Math.Atan2((r.ay - EY) / Tilt, r.ax - EX), da = want - r.shipA;
                while (da > Math.PI) da -= 2 * Math.PI; while (da < -Math.PI) da += 2 * Math.PI;
                r.shipA += da * Math.Min(1, dt * 3);
            }
            if (r.clickCd > 0) r.clickCd -= dt;
            for (int cw = 1; cw <= 3; cw += 2)                                  // 이어서 쏘는 확률 효과 (레이저 1 · 청소기 3 · 냉동 5)
                if (r.chan[cw] > 0) { r.chan[cw] -= dt; r.chanNext[cw] -= dt; if (r.chanNext[cw] <= 0) { r.chanNext[cw] = Gap * 0.25; Emit(SwEv.Proc, r.chanX[cw], r.chanY[cw], cw, 2); FireAt(cw, r.chanX[cw], r.chanY[cw]); } }   // kk 2 = 이어 쏘기 (포대만)
            VolleyTick(dt);
            if (r.next > 0) return;
            if (ManualFire && !FireHeld && !(r.presses > 0 && r.t - r.lastPress <= .15)) return;                               // 👆 수동 공격 — 누르고 있는 동안만 (09-26 사장님 「공격을 수동으로 바꿔 봐」)
            if (r.fuel <= 0 || !TargetNear(r.ax, r.ay)) { r.next = 0; return; }
            double over = Lv("c_over") > 0 && r.fuel < 5 ? 0.5 : 1;
            r.next = (r.clean ? .72 : 1) * Gap / MainRateFactor * over * Rate(0) / ((1 + SpinMax * SpinFrac) * (Lv("x_barrage") > 0 ? 1.4 : 1));   // 임시값
            r.fuel = Math.Max(0, r.fuel - ShotFuel * r.next * BaseBurnFactor); r.lastShot = r.t;                 // ⛽ 쏠 때마다 — 간격에 비례해서 연사가 빨라도 초당 몫은 같다
            Fire(0); Procs(); MainShotAfter();                                   // ✨ 배 전용 각성
            if (Rnd() < DoubleShotChance && ExtraPrimary(1)) Procs();
            if (Lv("c_twin") > 0 && ExtraPrimary(2))
            {
                Procs();
                if (Rnd() < DoubleShotChance && ExtraPrimary(1)) Procs();
            }
        }
        // 👆 수동 사격 — 누를 때마다 조준점에 한 방 더 (위력 ×1.5 · 0.2초 간격). 무기 발동 · 전탄 게이지도 굴러간다 (09-24 사장님 37번 「클릭에 요소」)
        public void PressFire() { var r = R; if (r == null || r.over) return; r.presses++; r.tapCombo = r.t - r.lastPress <= 0.3 ? Math.Min(10, r.tapCombo + 1) : 0; r.lastPress = r.t; } // Clicking records input; it must not bypass the weapon cooldown.
        public const double SpinT = 2;
        public double SpinMax => 0.3 * Lv("c_spin");
        public double SpinFrac => R == null || Lv("c_spin") <= 0 ? 0 : R.spin / SpinT;
        public bool MouseHeld, ManualFire, FireHeld = true;                               // 👆 수동 공격 (설정) · 지금 누르고 있나 — 게임이 매 프레임 넣는다. 봇 · 시험은 자동
        public bool ClickShot(double x, double y)
        {
            var r = R; if (r != null && !r.over && !ManualFire) r.presses++;   // 🖱 손 기록 — 자동 사격 설정에서 누른 것도 센다
            if (r == null || r.over || r.clickCd > 0 || r.fuel <= 0 || ManualFire || !TargetNear(x, y)) return false;   // 수동 공격일 땐 누르는 게 곧 사격 — 따로 한 방은 없다
            r.clickCd = 0.3; double ox = r.ax, oy = r.ay; r.ax = x; r.ay = y;
            r.fuel = Math.Max(0, r.fuel - ClickFuel * BaseBurnFactor);                         // ⛽ 손으로 쏘면 한 방에 더
            clickMul = 1.3;
            Fire(0);
            bool twin = Lv("c_twin") > 0 && ExtraPrimary(2);
            clickMul = 1;
            Procs();
            if (twin) Procs();
            r.ax = ox; r.ay = oy;
            return true;
        }
        double clickMul = 1;
        void Fire2(double dt)
        {
            var r = R; int w2 = S.weapon2;
            if (Lv("w_slot2") <= 0 || w2 < 0 || w2 == Weapon || !WeaponOwned(w2)) return;
            r.next2 -= dt; if (r.next2 > 0) return;
            r.next2 = Gap * 2 * Rate(w2);                                       // 보조 무기 — 절반 빠르기
            Fire(w2);
        }
        // 🔫 조종실 포구 — 무기마다 모양 · 개수가 다르다 (09-24 사장님 「조종선에서 쏜다」 · 시안 DbsvFEEy1K5ddbZsM61B2y)
        // 시안 화면(1280×720) 좌표로 (x, y, 포신 길이) 셋씩. 화면 아래 가운데 = (640, 720)
        public static readonly double[][] Mounts = {
            new double[] { 640, 654, 52 },                                                   // 집게 빔 — 큰 집게 포 하나
            new double[] { 598, 650, 74, 682, 650, 74 },                                     // 레이저 — 가는 장포신 둘 (선체 안쪽)
            new double[] { 640, 586, 0 },                                                    // 번개 — 테슬라 코일 탑
            new double[] { 640, 660, 50 },                                                   // 청소기 — 넓은 흡입구
            new double[] { 622, 640, 24, 658, 640, 24, 622, 664, 24, 658, 664, 24 },         // 기뢰 — 박격포 넷
            new double[] { 640, 654, 58 },                                                   // 냉동 빔 — 냉각 노즐
            PodMounts(),                                                                     // 분열탄 — 로켓 포드 열
            new double[] { 640, 656, 60 },                                                   // 자석 — 말굽
            new double[] { 640, 660, 108 },                                                  // 레일건 — 긴 레일
        };
        static double[] PodMounts() { var m = new List<double>(); for (int r = 0; r < 2; r++) for (int c = 0; c < 5; c++) { m.Add(596 + c * 22); m.Add(630 + r * 22); m.Add(9); } return m.ToArray(); }
        // 📷 10-10 궤도 확장 때 카메라는 넓어진 만큼의 절반만 물러난다 — 테가 화면에서 커져 「넓어졌다」가 보이고, 잔해는 덜 작아진다 · ◆ 광역 궤도면 상한도 같이
        public double ViewHalfAt(double widen) { var o = Orbits[S.orbit]; double bo = o.bi + (o.bo - o.bi) * widen; return Math.Min(7 * Math.Max(1, widen - 0.6), Math.Max(3.8, (o.bo + bo) / 2 * 0.0145)) * 1.1; }
        public double ViewHalf => R != null && HomeFlight ? HomeHalf : ViewHalfAt(Widen);   // SweepGame 카메라 크기와 같은 식 (월드 단위, 화면 절반 높이) — 계기판 몫 10% 물림
        public const double TurS = 1.4;                                        // 포구 크기 (시안보다 1.4배 — 09-24 작아 보였다)
        double bossCameraHalf,bossCameraX,bossCameraY;
        // Runtime view coordinates keep physical shots at the fixed cockpit muzzle during a boss zoom.
        public void SetBossCameraView(double half,double x,double y){bossCameraHalf=Math.Max(0,half);bossCameraX=x;bossCameraY=y;}
        double MountViewHalf => bossCameraHalf>0?bossCameraHalf:ViewHalf;
        // Model-space side rack shared with the cockpit renderer. Slot 0 is always on the left.
        public const int RackHeight = 668;
        static readonly int[] RackSlots = { -70, 70, -140, 140, -210, -280, -350, -420 };
        public int RackX(int weapon)
        {
            int slot = 0;
            for (int w = 1; w < weapon; w++) if (WeaponOwned(w)) slot++;
            return 640 + RackSlots[Math.Min(slot, RackSlots.Length - 1)];
        }

        // First opaque row of each resting 64×96 side turret, in WeaponNode order.
        // The pivot is 22% from the bottom. Flash frames include flame above the barrel.
        static readonly int[] SideTop = { 0, 26, 13, 3, 30, 7, 12, 13, 20 };
        public const float SideSpriteWidth = 46;
        public static double SideReach(int w) => (96 * .78 - SideTop[w]) * SideSpriteWidth / 64;

        // The live camera may be easing or fitting an expanded orbit. Headless runs use ViewHalf.
        double rackHalf, rackX, rackY;
        public void SetRackView(double half, double x, double y)
        {
            rackHalf = half; rackX = x; rackY = y;
        }
        double RackHalf => bossCameraHalf > 0 ? bossCameraHalf : rackHalf > 0 ? rackHalf : ViewHalf;
        double RackK => RackHalf * 100 * TurS / 720;
        double RackCenterY => bossCameraHalf > 0 ? bossCameraY : rackHalf > 0 ? rackY : EY + ViewHalf * 5;
        public void SidePivot(int w, out double bx, out double by)
        {
            double centre = bossCameraHalf > 0 ? bossCameraX : rackHalf > 0 ? rackX : EX;
            bx = centre + (RackX(w) - 640) * RackK;
            by = RackCenterY + RackHalf * 50 - (720 - RackHeight) * RackK;
        }
        public (double x, double y) SideOrigin(int w, double x, double y)
        {
            SidePivot(w, out double bx, out double by);
            double dx = x - bx, dy = y - by;
            if (dx * dx + dy * dy < 1e-6) { dx = 0; dy = -1; }
            double length = SideReach(w) * RackK / Math.Sqrt(dx * dx + dy * dy);
            return (bx + dx * length, by + dy * length);
        }
        public void LaserOrigin(double x, double y, out double sx, out double sy)
        {
            (sx, sy) = SideOrigin(1, x, y);
        }

        // Emit at the actual release, even for a deferred laser, a volley or a direct awakening.
        // A fan has a single barrel and several trajectories starting at the same point.
        (double x, double y) LaunchSide(int weapon, double x, double y)
        {
            var tip = SideOrigin(weapon, x, y);
            Emit(SwEv.SideShot, tip.x, tip.y, awakening ? 1 : 0, weapon, null, x, y);
            return tip;
        }
        public double MountK => 100 * MountViewHalf / 720 * TurS;                   // 시안 1px → 시뮬 px
        public int MountCount(int w) => Mounts[Math.Min(w, Mounts.Length - 1)].Length / 3;
        public void MountPx(int w, int i, out double bx, out double by, out double tx, out double ty)
        {
            var m = Mounts[Math.Min(w, Mounts.Length - 1)]; i %= m.Length / 3; double k = MountK;
            bx = EX + (m[i * 3] - 640) * k; by = EY + ViewHalf * 1.1 * 50 - (720 - m[i * 3 + 1]) * k;   // 화면 아래 가운데 기준으로 TurS배   // 카메라가 0.1 내려가 있다
            if(bossCameraHalf>0){bx=bossCameraX+(m[i*3]-640)*k;by=bossCameraY+bossCameraHalf*50-(720-m[i*3+1])*k;}
            double L = m[i * 3 + 2] * k, dx = (R != null ? R.ax : EX) - bx, dy = (R != null ? R.ay : EY) - by, d = Math.Sqrt(dx * dx + dy * dy) + 1e-6;
            tx = bx + dx / d * L; ty = by + dy / d * L;
        }
        public double ShipX { get { MountPx(Weapon, 0, out _, out _, out var x, out _); return x; } }
        public double ShipY { get { MountPx(Weapon, 0, out _, out _, out _, out var y); return y; } }
        bool smiteShot;
        bool weakPrimary;
        int visualShot;
        bool ExtraPrimary(int kind)
        {
            // The first impact can remove the last target before a twin or bonus shot.
            if (!TargetNear(R.ax, R.ay)) return false;
            int previous = visualShot;
            visualShot = kind;
            try { Fire(0); return true; }
            finally { visualShot = previous; }
        }
        void Fire(int w) { bool previous = smiteShot, oldPrimary = weakPrimary; weakPrimary = w == 0; if (w == 0 && Lv("x_smite") > 0) smiteShot = ++R.mainHits % 10 == 0; switch (w) { case 1: Laser(); break; case 2: Tesla(); break; case 3: Vac(); break; case 4: MineLay(); break; case 5: FrostShot(); break; case 6: ClusShot(); break; case 7: Rail(); break; case 8: Orbital(); break; default: Strike(); break; } smiteShot = previous; weakPrimary = oldPrimary; }
        double Rate(int w) => FireRate[Math.Min(w, FireRate.Length - 1)] * (w == 8 && Lv("w_rail_u") >= 1 ? 0.75 : 1);
        bool pierce;                                                       // 레이저 각성 — 장갑판 한도 무시

        // 🔴 레이저 — 청소선에서 조준점 너머까지. 네 배 자주 · 한 번은 화력의 0.3 (소수는 확률로)
        // 🔴 레이저 — 빔은 조준점에서 멈추고 끝의 작은 원만 태운다 (09-24 사장님: 화면 끝까지 한 줄로 쓸던 것이 말이 안 됐다)
        public double LaserR => (1 + .4 * Lv("moon_laser_width")) * (12 + 0.25 * Math.Max(ClawR, PickR * 0.6)) * (Lv("w_laser_u") >= 1 ? 1.4 : 1) * (Lv("w_laser_a") > 0 ? 1.5 : 1) * (1 + 0.2 * Lv("w_laser_u"));
        void LaserCore()
        {
            var r = R;
            int u = Lv("w_laser_u"); bool awk = Lv("w_laser_a") > 0;
            double cx = r.ax, cy = r.ay, rad = LaserR;
            var (sx, sy) = secondaryLaser ? pairedLaserTip : LaunchSide(1, cx, cy);
            bool crit = Rnd() < Crit, any = false;
            double per = FocusedLaserDamage() * (1 + .5 * Lv("moon_laser_power")) * Pow * 0.36 * (u >= 2 ? r.heat : 1) * (crit ? CritX : 1) * (1 + 0.15 * Lv("w_laser_u"));
            for (int ji = 0, jn = r.junk.Count; ji < jn && ji < r.junk.Count; ji++)   // 부서지며 조각이 새로 붙어도 괜찮게 (번호로 돈다)
            {
                var d = r.junk[ji];
                if (d.dead) continue;
                double dx = d.x - cx, dy = d.y - cy, rr = rad + JR(d);
                if (SegmentDistance2(d.x, d.y, sx, sy, cx, cy) > rr * rr) continue;
                int dmg = (int)per + (Rnd() < per - (int)per ? 1 : 0);
                if (dmg <= 0) continue;
                int hpBefore = d.hp;
                any = true; if (Lv("x_resonance") > 0 && Ship == 0) { d.laserHitAt = r.t; if (r.t - d.beamHitAt <= 1) d.resonating = true; } pierce = awk; Hit(d, dmg, 0, true); pierce = false;   // 임시값
                if (d.hp < hpBefore || d.dead) Emit(SwEv.LaserContact, d.x, d.y, dmg);
                if (Lv("w_laser_b") > 0) { var target = BNearest(d.x, d.y, d); if (target != null && (target.x - d.x) * (target.x - d.x) + (target.y - d.y) * (target.y - d.y) <= 160 * 160) { BEvent(1, d.x, d.y, target.x, target.y, BPower("laser")); Hit(target, Math.Max(1, RoundP(dmg * 0.6 * BPower("laser"))), 0, false); } }   // 임시값
            }
            if (Lv("z1_ruler") > 0)
            {
                double bx = cx + r.aimDirY * 55, by = cy - r.aimDirX * 55;   // 임시값
                Emit(SwEv.Beam, cx, cy, 0, 0, null, bx, by);
                for (int i = 0, count = r.junk.Count; i < count; i++)
                {
                    var d = r.junk[i]; double dx = d.x - cx, dy = d.y - cy, rr = rad + JR(d);
                    if (d.dead || dx * dx + dy * dy <= rr * rr) continue;
                    if (SegmentDistance2(d.x, d.y, cx, cy, bx, by) <= 49) Hit(d, Math.Max(1, RoundP(per * 0.5)), 0, false);   // 임시값
                }
            }
            Emit(SwEv.Laser, sx, sy, rad, (crit ? 1 : 0) + (awk ? 2 : 0), null, cx, cy);
            if (Lv("z1_reflect") > 0 && (cx < 60 || cx > 900)) { double bx = cx < 480 ? 0 : 960, ex = bx == 0 ? 120 : 840, by = Math.Max(0, Math.Min(620, cy)); Emit(SwEv.ReflectedLaser, bx, by, 0, 0, null, ex, by); foreach (var d in r.CurrentTargets) if (!d.dead && Math.Abs(d.y - by) < 5 + JR(d) && Math.Abs(d.x - bx) < 120) Hit(d, Math.Max(1, RoundP(per * 0.2)), 0, false); }   // 임시값
            r.heat = any ? Math.Min(1.8, r.heat + 0.04) : 1;
            if (any && Lv("w_laser_u") >= 3 && Rnd() < 0.25) r.pend.Add(new Blast { wid = 1, x = cx, y = cy, t = 0.05, R = rad * 1.4, w = true });   // ◇ 3단계 — 태운 자리가 터진다
            if (any) OnHit(0.25);
        }

        public double AimRadius => Math.Max(PickR, ClawR);
        double SteadyPower => Lv("z1_lock") > 0 && R.aimStill >= 1 ? 3 : 1;   // 임시값
        static double SegmentDistance2(double x, double y, double ax, double ay, double bx, double by)
        {
            double dx = bx - ax, dy = by - ay, len = dx * dx + dy * dy;
            double t = len > 0 ? Math.Max(0, Math.Min(1, ((x - ax) * dx + (y - ay) * dy) / len)) : 0;
            x -= ax + t * dx; y -= ay + t * dy; return x * x + y * y;
        }
        // The reticle, trigger and actual strike use the same aim in simulation units.
        // Beam/harpoon touch a body's edge. Missile lock tests its centre.
        internal readonly struct PrimaryAim
        {
            readonly SweepSim sim;
            readonly double x, y;
            readonly bool missile;
            internal readonly double Radius, Stretch;
            internal readonly bool SingleBeam, Counter;

            internal PrimaryAim(SweepSim sim, double x, double y)
            {
                this.sim = sim; this.x = x; this.y = y;
                missile = sim.Ship == MissileShip;
                double reach = missile ? sim.LockR : sim.Ship == HarpoonShip ? sim.HarpoonGrab : sim.ClawR;
                SingleBeam = reach <= 0;
                Radius = SingleBeam ? PickR * (sim.R.stormLeft > 0 && sim.Lv("z2_storm") > 0 ? 1.3 : 1) : reach;
                Stretch = sim.R.t < sim.R.verticalUntil && sim.Lv("z6_vertical") > 0 ? 1.4 : 1;
                Counter = sim.SignaturePoint(x, y) >= 0 || sim.HazardAt(x, y) != null;
            }

            internal bool Covers(Junk d)
            {
                if (!sim.PrimaryEligible(d)) return false;
                double dx = d.x - x, dy = (d.y - y) / Stretch;
                double limit = missile ? Radius : Radius + sim.JR(d);
                return dx * dx + dy * dy <= limit * limit;
            }

            internal Junk NearestBeam()
            {
                Junk best = null, priority = null;
                double nearest = double.MaxValue, nearestPriority = double.MaxValue;
                foreach (var d in sim.R.junk)
                {
                    if (!Covers(d)) continue;
                    double dx = d.x - x, dy = d.y - y, distance = dx * dx + dy * dy;
                    if (distance < nearest) { nearest = distance; best = d; }
                    if (d.BossConstruct && distance < nearestPriority)
                    {
                        priority = d;
                        nearestPriority = distance;
                    }
                }
                return priority ?? best;
            }
        }

        bool PrimaryEligible(Junk d)
        {
            if (d.dead || d.charged || d.fade < .3 || AutoIgnores(d)) return false;
            if (d.bossRelay) return Boss.phase == 2;
            if (d.bossClone) return Boss.phase != 1;
            if (d.sig != GateSig) return true;
            if (!GateReady) return false;
            if (!BossPatternsEnabled) return true;
            // Shooting the charging hull fills the interrupt gauge even though HP is protected.
            if (SignatureArmor) return Boss.kind == BossPatternKind.Charge && Boss.phase == 2 && !AutoControlling;
            return !(Boss.kind == BossPatternKind.Teleport && Boss.phase == 2 && Boss.t < BossTeleportAt);
        }

        bool TargetNear(double x, double y)
        {
            var aim = new PrimaryAim(this, x, y);
            if (aim.Counter) return true;
            foreach (var d in R.junk) if (aim.Covers(d)) return true;
            return false;
        }

        void BeamImpact(Junk target, double radius, bool hit)
        {
            // An isolated scrap can sit at the very edge. Put the spark on the scrap.
            // For a group, a large hull or a manual objective, keep the aimed point.
            bool direct = target != null && target.sig != GateSig && !target.BossConstruct;
            Emit(SwEv.Strike, direct ? target.x : R.ax, direct ? target.y : R.ay, radius, hit ? 1 : 0);
        }

        void Strike()
        {
            if (InterceptSignature() || InterceptHazard()) return;
            var r = R;
            bool oldPrimary = weakPrimary; weakPrimary = true; p53MainHits.Clear();
            if (Ship != 0 && Lv("z6_vertical") > 0 && r.t < r.verticalUntil) { double vertical = Ship == MissileShip ? LockR : HarpoonGrab; Emit(SwEv.VerticalSweep, r.ax, r.ay, vertical); }   // 임시값
            if (Ship == HarpoonShip) { Harpoon(); if (Lv("z1_cross") > 0 && r.aimStill >= 1) CrossAim(); r.aimStill = 0; P53GapShot(); weakPrimary = oldPrimary; return; }
            if (Ship == MissileShip) { MissileFire(); if (Lv("z1_cross") > 0 && r.aimStill >= 1) CrossAim(); r.aimStill = 0; P53GapShot(); weakPrimary = oldPrimary; return; }
            var aim = new PrimaryAim(this, r.ax, r.ay);
            if (aim.Stretch > 1) Emit(SwEv.VerticalSweep, r.ax, r.ay, aim.Radius);
            if (aim.SingleBeam)
            {
                double pickRadius = aim.Radius;
                Junk best = aim.NearestBeam();
                bool c1 = best != null && Rnd() < Crit;
                if (best != null) { int damage = Math.Max(1, RoundP(Pow * (c1 ? CritX : 1) * (Lv("z1_lock") > 0 && r.aimStill >= 1 ? 3 : 1))); BeamResonate(best); Hit(best, damage, 0, true); BeamPierce(best, damage); OnHit(1); }
                BeamImpact(best, pickRadius, best != null);
                ScheduleBeamEcho(r.ax, r.ay, pickRadius, Pow);
                if (c1) Emit(SwEv.Crit, r.ax, r.ay - 20);
                if (Lv("z1_cross") > 0 && r.aimStill >= 1) CrossAim(); r.aimStill = 0; P53GapShot(); weakPrimary = oldPrimary; return;
            }
            Junk isolated = null;
            double R0 = aim.Radius; bool hit = false, crit = Rnd() < Crit; int dmg = Math.Max(1, RoundP(Pow * (crit ? CritX : 1) * (Lv("z1_lock") > 0 && r.aimStill >= 1 ? 3 : 1)));
            var list = r.junk;
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i];
                if (!aim.Covers(d)) continue;
                isolated = hit ? null : d;
                hit = true; BeamResonate(d); Hit(d, dmg, 0, true); BeamPierce(d, dmg);
            }
            BeamImpact(isolated, R0, hit);
            ScheduleBeamEcho(r.ax, r.ay, R0, dmg);
            if (hit && crit) Emit(SwEv.Crit, r.ax, r.ay - R0 - 8);
            if (hit) OnHit(1);
            if (Lv("z1_cross") > 0 && r.aimStill >= 1) CrossAim(); r.aimStill = 0;
            P53GapShot(); weakPrimary = oldPrimary;
        }
        void CrossAim()
        {
            var r = R; double reach = 70, width = 6;   // 임시값
            foreach (var d in r.CurrentTargets) if (!d.dead && d.sig != GateSig && (Math.Abs(d.x - r.ax) < width && Math.Abs(d.y - r.ay) < reach || Math.Abs(d.y - r.ay) < width && Math.Abs(d.x - r.ax) < reach)) Hit(d, Math.Max(1, RoundP(Pow * 0.5)), 0, false);   // 임시값
            Emit(SwEv.Beam, r.ax - reach, r.ay, 0, 0, null, r.ax + reach, r.ay); Emit(SwEv.Beam, r.ax, r.ay - reach, 0, 0, null, r.ax, r.ay + reach);
        }
        void BeamPierce(Junk from, int damage)
        {
            if (Ship != 0 || Lv("g_pierce") == 0) return;
            Junk next = null; double best = double.MaxValue;
            foreach (var d in R.junk)
            {
                if (d == from || d.dead || d.sig == GateSig && !GateReady) continue;
                double dx = d.x - from.x, dy = d.y - from.y, dist = dx * dx + dy * dy;
                if (dist < best) { best = dist; next = d; }
            }
            if (next != null) { Emit(SwEv.PierceTrace, from.x, from.y, 0, 0, null, next.x, next.y); Hit(next, Math.Max(1, RoundP(damage * 0.3)), 0, false); }   // 임시값
        }
        void BeamResonate(Junk d)
        {
            if (Lv("x_resonance") <= 0 || Ship != 0) return;
            d.beamHitAt = R.t;
            if (R.t - d.laserHitAt <= 1) d.resonating = true;   // 임시값
        }
        void ScheduleBeamEcho(double x, double y, double radius, double damage)
        {
            if (Ship == 0 && Lv("g_echo") > 0) { R.pend.Add(new Blast { x = x, y = y, R = radius, dk = damage, t = 0.2, beamEcho = true }); Emit(SwEv.BeamEcho,x,y,radius,1); }   // 임시값
        }
        void BeamEchoStrike(double x, double y, double radius, double damage)
        {
            Emit(SwEv.BeamEcho, x, y, radius, 0);   // 임시값
            int dealt = Math.Max(1, RoundP(damage * 0.3));   // 임시값
            foreach (var d in R.CurrentTargets)
            {
                if (d.dead || d.sig == GateSig && !GateReady) continue;
                double dx = d.x - x, dy = d.y - y, rr = radius + JR(d);
                if (dx * dx + dy * dy <= rr * rr) { Hit(d, dealt, 0, true); BeamPierce(d, dealt); }
            }
        }
        void BeamCurtainTick(double dt)
        {
            if (Ship != 0 || Lv("g_curtain") == 0) return;
            R.beamCurtainT += dt;
            if (R.beamCurtainT + 1e-9 < 10) return;
            R.beamCurtainT = Math.Max(0, R.beamCurtainT - 10);   // 임시값
            double y = R.ay;
            Emit(SwEv.BeamCurtain, 0, y, 960, 0);   // 임시값
            int damage = Math.Max(1, RoundP(Pow));
            foreach (var d in R.CurrentTargets) if (!d.dead && (d.sig != GateSig || GateReady) && Math.Abs(d.y - y) <= 8 + JR(d)) Hit(d, damage, 0, true);   // 임시값
        }
        /// <summary>🚀 작살선 — 10-18 사장님 「욘두 화살처럼」 (c64a2d03 · 11-27 gear-era-1124 에서 가져옴): 커서 바로 아래 잔해부터 맞히고, 가까운 다음 잔해로 꺾여 이어 튄다. 튈 때마다 피해가 줄고 · 다 튀면 배로 돌아온다 (예전 09-26 은 조준 방향 한 줄 관통)</summary>
        public static double HarpoonHopBase = 150, HarpoonExtraN = 0, HarpoonPerLv = 1, HarpoonPerPlanet = 1;   // 11-10 45280154 범위 단계당 튀는 수 2 → 1 · 임시값
        public double HarpoonHop => (HarpoonHopBase + 15 * EffectLevel("c_rad")) * (1 + Part("rad")) * RadK;   // 다음 표적까지 튀는 반경 · 🗺 맵 배율
        public double HarpoonGrab => HarpoonHop;                                // 조준점에서 첫 표적을 찾는 반경 (+ 잔해 크기) — 찾아가는 화살이라 튀는 반경과 같게
        public int HarpoonN => Lv("g_har_b") + 3 + (int)HarpoonExtraN + (int)(HarpoonPerLv * EffectLevel("c_rad")) + (int)(HarpoonPerPlanet * Rank);   // 🏹 튀는 횟수 — 칸 단계 · 먼 행성일수록 늘어난다 (10-18 사장님 「반경보다 횟수」) · 관문에 닿아도 세지 않는다
        public double HarpoonPower => Pow * (1 + 0.20 * Lv("g_har_p"));   // 임시값
        public static double HarpoonDecay = 0.86, HarpoonFirst = 1.6;           // 튈 때마다 남는 피해 · 첫 방 배수 (10-18 「첫 1방이 매우 강해야」 2.5 → 11-10 1.8 → 11-15 6d271f87 「작살은 좀 너프」 1.6 · 0.86) · 임시값
        public readonly List<double> HarpoonPath = new List<double>();          // 그림용 — 배 · 맞힌 자리들 (x, y 차례로). 쏠 때마다 새로
        public readonly List<double[]> HarpoonLog = new List<double[]>();       // 그림용 — 쏜 차례대로 경로 (한 프레임 여러 발 · 작살 폭우)
        public static double HarpoonBoomK = 4;                                  // 폭발 탱크 · 기폭 장치 · 연료 점수 배수 — 연쇄 폭발을 일으켜야 예전 한 줄 관통만큼 번다 (봇 10-18)
        /// <summary>작살이 고를 표적 점수 — 가까울수록 · 비쌀수록 · 깎였을수록 · 폭발물 · 연료는 먼저 (가장 가까운 것만 고르면 흔한 작은 파편만 맞혔다 · 봇 10-18 · 1ddb119e 연료 우대)</summary>
        double HarpoonScore(Junk d, double dist) => Math.Sqrt(Types[d.k].val) / (1 + dist / 60) * (1 + 3.0 * (1 - (double)d.hp / Math.Max(1, d.max))) * (d.k == Tank || d.att == Att.Det || d.k == Fuel || d.att == Att.FuelPod ? HarpoonBoomK : 1);
        void Harpoon()
        {
            var r = R;
            double sx = ShipX, sy = ShipY;
            HarpoonPath.Clear(); HarpoonPath.Add(sx); HarpoonPath.Add(sy);
            var aim = new PrimaryAim(this, r.ax, r.ay);
            Junk cur = null; double bd = 0;
            {   // 🎯 10-18 사장님 「위에 연료선 이런 걸 못 먹네」 (1ddb119e) — 커서 바로 아래 잔해는 값과 상관없이 첫 방 (겨눈 걸 맞힌다)
                double ud = double.MaxValue;
                foreach (var d in r.junk)
                {
                    if (!aim.Covers(d)) continue;
                    double dx = d.x - r.ax, dy = d.y - r.ay, dd = Math.Sqrt(dx * dx + dy * dy);
                    if (dd <= JR(d) + 12 && dd < ud) { ud = dd; cur = d; }
                }
            }
            cur=AimedBossConstruct(r.ax,r.ay,12)??cur;
            if (cur == null) foreach (var d in r.junk)
            {
                if (!aim.Covers(d)) continue;
                if (d.sig == GateSig) { cur = d; break; }
                double dx = d.x - r.ax, dy = d.y - r.ay, dd = Math.Sqrt(dx * dx + dy * dy);
                double sc = HarpoonScore(d, Math.Max(0, dd - JR(d)));               // 🎯 찾아가는 화살 — 조준점 근처에서 가깝고 · 비싸고 · 깎인 것
                if (cur == null || sc > bd) { bd = sc; cur = d; }
            }
            var hits = new List<Junk>();
            bool crit = Rnd() < Crit;
            double hop = HarpoonHop, dec = 1 - (1 - HarpoonDecay) * Math.Max(0, 1 - 0.25 * FLv('b')); int keep = FLv('a');   // 🔫 반동 회수 · 강철 관통 (a4a9fe48)
            int n = 0;                                                          // 관문은 세지 않는다 (예전 한 줄 관통과 같게)
            int maxHops = HarpoonN + (crit && Lv("x_har_crit") > 0 ? 1 : 0);   // 임시값
            while (cur != null && hits.Count < maxHops + 2)
            {
                bool gate = cur.sig == GateSig, ice = cur.frz > 0;              // 🔗 11-09 27e60021 맞물림 — 언 잔해는 꺾이는 기점: 튀는 수 · 감쇠를 안 씀
                Hit(cur, Math.Max(1, RoundP(HarpoonPower * SteadyPower * (hits.Count == 0 ? HarpoonFirst : gate ? 1 : Math.Pow(dec, Math.Max(0, n - keep))) * (crit ? CritX : 1))), 0, true);   // 🎯 첫 방은 세게 · 튈수록 약하게 · 🛰 관문은 늘 제 위력
                hits.Add(cur); HarpoonPath.Add(cur.x); HarpoonPath.Add(cur.y);
                if (!gate && !ice) n++;
                if (n >= maxHops) break;
                Junk nx = null; double ns = 0;
                foreach (var d in r.junk)
                {
                    if (d.dead || AutoIgnores(d) || hits.Contains(d) || d.sig == GateSig) continue;   // 튀는 대상에 관문은 없다
                    double dx = d.x - cur.x, dy = d.y - cur.y, dd = Math.Sqrt(dx * dx + dy * dy);
                    if (dd > hop) continue;
                    double sc = HarpoonScore(d, dd);                            // 🎯 가까울수록 · 비쌀수록 (가장 가까운 것만 고르면 흔한 작은 파편만 맞혔다)
                    if (sc > ns) { ns = sc; nx = d; }
                }
                cur = nx;
            }
            for (int q = 0; q < FLv('c'); q++)
            {
                var returning = hits.Find(d => !d.dead);
                if (returning == null) break;
                Hit(returning, Math.Max(1, RoundP(Pow * 1.2)), 0, true);
                HarpoonPath.Add(returning.x); HarpoonPath.Add(returning.y);
            }   // 🔫 귀환 작살 — 다 튀고 첫 대상으로 돌아와 한 번 더
            if (hits.Count == 0) { HarpoonPath.Add(r.ax); HarpoonPath.Add(r.ay); }   // 빗나감 — 조준점까지 갔다 돌아온다
            int lp = HarpoonPath.Count - 2;
            if (HarpoonLog.Count >= 32) HarpoonLog.RemoveAt(0);
            HarpoonLog.Add(HarpoonPath.ToArray());
            Emit(SwEv.Strike, r.ax, r.ay, hits.Count, hits.Count > 0 ? 1 : 0, null, HarpoonPath[lp], HarpoonPath[lp + 1]);
            if (hits.Count > 0 && crit) Emit(SwEv.Crit, hits[0].x, hits[0].y - 20);
            if (hits.Count > 0) OnHit(1);
        }
        /// <summary>보조 전격 구체: 날아가며 번개를 내고 도착 후 폭발한다.</summary>
        // A salvo can fire every 0.09 s. Limit overlapping fields independently of the main gun.
        public const double TeslaInterval = 0.4, StormInterval = 3;
        public const double OrbSpeed = 520, OrbHover = 0.5, ZapEvery = 0.15, ZapK = 0.2, BurstK = 1.0;   // 임시값
        public double ZapR => (70 + 10 * EffectLevel("c_rad")) * (1 + Part("rad"));
        int TeslaTargets(int level) => 2 + EffectLevel("c_rad") / 3 + level;
        public int ZapN => TeslaTargets(Lv("w_chain_u"));   // 🔫 잔류 전하
        public double BurstR => (55 + 8 * EffectLevel("c_rad")) * (1 + Part("rad"));
        public double TeslaHoverDuration => OrbHover + 0.15 * Lv("w_chain_u");
        void Tesla() => TeslaFrom(LaunchSide(TeslaCat, R.ax, R.ay));
        void TeslaFrom((double sx, double sy) tip)
        {
            var r = R;
            var (sx, sy) = tip;
            double dx = r.ax - sx, dy = r.ay - sy, len = Math.Sqrt(dx * dx + dy * dy);
            len = Math.Max(1, len); // A point-blank shot should still hover and discharge.
            if (!awakening) r.teslaReadyAt = r.t + TeslaInterval;
            var cast = awakening ? TeslaCast.Awakened : Lv("w_chain_u") > 0 ? TeslaCast.Upgraded : TeslaCast.None;
            // FireW restores wMul before the first zap. Keep this shot's strength through both blasts.
            double power = awakening ? awkPow * UpgradeDamageScale(Lv("w_chain_u")) : wMul;
            r.orbs.Add(new Orb { tesla = cast, launchX = sx, launchY = sy, x = sx, y = sy, tx = r.ax, ty = r.ay, vx = dx / len * OrbSpeed, vy = dy / len * OrbSpeed, zap = 0.05, mul = power });
            Emit(SwEv.Strike, r.ax, r.ay, 0, 1, "aux");
        }
        /// <summary>🚀 미사일선 — 조준점 둘레 잔해를 골라 쫓는 작은 미사일 (09-27)</summary>
        public const double MissileGap = 0.25, MissileK = 0.8, MissileSpeed = 620;
        public double LockR => (1+.3*Lv("fm_lock")) * (140 + 10 * EffectLevel("c_rad")) * (1 + Part("rad"));
        public int MissileN => Lv("g_mis_n") + 1 + EffectLevel("c_rad") / 3 + (Ship == MissileShip ? FLv('a') + Lv("x_mis_load") : 0);   // 임시값
        Junk LockOn(double x, double y, double retargetRadius = 0)
        {
            bool aiming = retargetRadius == 0;
            var incoming = aiming ? AimedBossConstruct(x, y, 12) : null;
            if (incoming != null) return incoming;
            var c = new List<(double dd, Junk d)>();
            var aim = aiming ? new PrimaryAim(this, x, y) : default;
            foreach (var d in R.junk)
            {
                if (aiming ? !aim.Covers(d) : d.dead || AutoIgnores(d)) continue;
                double ex = d.x - x, ey = d.y - y, dd = ex * ex + ey * ey;
                if (aiming || dd < retargetRadius * retargetRadius) c.Add((dd, d));
            }
            if (c.Count == 0) return null;
            c.Sort((a, b) => a.dd.CompareTo(b.dd));
            // A deliberately aimed absorption carrier takes priority over nearby random locks/the boss.
            if(aiming&&BossPatternsEnabled&&Boss.kind==BossPatternKind.AbsorbAttack&&Boss.phase>0&&Boss.phase<3)
                foreach(var q in c)if(q.dd<=Math.Pow(JR(q.d)+12,2)&&Boss.targets.Exists(t=>t.junk==q.d&&!t.done&&!t.absorbed))return q.d;
            foreach (var q in c) if (q.d.sig == GateSig && GateReady && q.dd < 90 * 90) return q.d;   // 🛰 조준점 가까이 관문이 있으면 관문부터 (흩어져서 관문이 안 깨졌다)
            return c[rng.Next(Math.Min(4, c.Count))].d;
        }
        public static long DbgMisF, DbgMisH, DbgMisCall;
        void MissileFire()
        {
            var r = R; bool any = false; DbgMisCall++;
            for (int k = 0; k < MissileN; k++)
            {
                var tg = LockOn(r.ax, r.ay); if (tg == null) break;
                DbgMisF++; r.missiles.Add(new Missile { awakened = awakening, x = ShipX, y = ShipY, vx = Rnd(-150, 150) + (k - MissileN / 2.0) * 80, vy = -260, tg = tg, manualLock = !AutoControlling && BossObjective(tg), life = 3, mul = awkPow * SteadyPower, smite = smiteShot, aimX = r.ax, aimY = r.ay });
                any = true;
            }
            Emit(SwEv.Strike, r.ax, r.ay, 0, any ? 1 : 0);
        }
        void MissileTick(double dt)
        {
            var r = R;
            for (int i = r.missiles.Count - 1; i >= 0; i--)
            {
                var m = r.missiles[i]; m.life -= dt;
                if (m.tg == null || m.tg.dead) { m.manualLock = false; m.tg = LockOn(m.x, m.y, 160); }                 // 과녁이 먼저 부서지면 가까운 걸로
                if (m.tg == null || m.life <= 0) { r.missiles.RemoveAt(i); continue; }
                double dx = m.tg.x - m.x, dy = m.tg.y - m.y, L = Math.Sqrt(dx * dx + dy * dy) + 1e-6;
                // The incoming round travels in screen pixels. An aimed interceptor
                // needs the same scale on a widened orbit to keep up with its last turn.
                bool intercept = m.manualLock && m.tg.bossProjectile && m.tg == Boss.patrolShot?.junk && BossRank>0;
                if (L < 12 + JR(m.tg) * (intercept ? 1 : .6))
                {
                    bool crit = Rnd() < Crit;
                    double fk = (1 + 0.15 * FLv('b')) * (m.tg.sig == GateSig ? 1 + 0.3 * FLv('b') : 1);   // 🔫 관통 탄두
                    bool previous = smiteShot; smiteShot = m.smite; DbgMisH++; Hit(m.tg, Math.Max(1, RoundP(Pow * MissileK * m.mul * fk * (crit ? CritX : 1))), 0, true, m.aimX, m.aimY, m.manualLock); smiteShot = previous;
                    if (FLv('c') > 0 || Lv("g_mis_r") > 0) r.pend.Add(new Blast { x = m.x, y = m.y, t = 0.25, R = (16 + 6 * FLv('c')) * (1 + 0.15 * Lv("g_mis_r")), dk = (0.25 * FLv('c') + 0.3 * Lv("g_mis_r")) * m.mul });   // 🔫 후속 탄두
                    Emit(SwEv.Ring, m.x, m.y, 14, 4);
                    if (crit) Emit(SwEv.Crit, m.x, m.y - 16);
                    OnHit(0.25);
                    r.missiles.RemoveAt(i); continue;
                }
                double speed = (intercept ? Math.Max(MissileSpeed,520*Boss.patrolUnit) : MissileSpeed) * (1+.4*Lv("fm_speed"));
                double wx = dx/L*speed, wy = dy/L*speed;
                if (L < (intercept ? Math.Max(70,80*Boss.patrolUnit) : 70)) { m.vx = wx; m.vy = wy; }
                else { double k = 1 - Math.Exp(-7 * dt); m.vx += (wx - m.vx) * k; m.vy += (wy - m.vy) * k; }
                m.x += m.vx * dt; m.y += m.vy * dt;
            }
        }
        void OrbTick(double dt)
        {
            var r = R; int oldCat = dmgCat; dmgCat = TeslaCat;
            for (int i = r.orbs.Count - 1; i >= 0; i--)
            {
                var o = r.orbs[i]; double oldX = o.x, oldY = o.y;
                if (!o.there)
                {
                    double ddx = o.tx - o.x, ddy = o.ty - o.y, rem = Math.Sqrt(ddx * ddx + ddy * ddy), step = OrbSpeed * dt;
                    if (rem <= step) { o.x = o.tx; o.y = o.ty; o.there = true; } else { o.x += o.vx * dt; o.y += o.vy * dt; }
                }
                else o.t += dt;
                P5OrbMove(o, oldX, oldY);
                o.zap -= dt;
                if (o.zap <= 0)
                {
                       // ⚡ 가까운 잔해 몇 개에 번개
                    o.zap = ZapEvery; double zr = ZapR;
                    var near = new List<(double dd, Junk d)>();
                    foreach (var d in r.junk) { if (d.dead) continue; double ex = d.x - o.x, ey = d.y - o.y, dd = ex * ex + ey * ey, lim = zr + JR(d); if (dd < lim * lim) near.Add((dd, d)); }
                    near.Sort((a, b) => a.dd.CompareTo(b.dd));
                    for (int k = 0; k < Math.Min(ZapN, near.Count); k++)
                    {
                        var d = near[k].d; bool crit = Rnd() < Crit;
                        Emit(SwEv.Bolt, o.x, o.y, 0, crit ? 1 : 0, null, d.x, d.y, zapEmitter: o);
                        Hit(d, Math.Max(1, RoundP(Pow * ZapK * o.mul * (crit ? CritX : 1))), 0, true);   // 🔫 집중 방전
                    }
                    if (near.Count > 0) OnHit(0.3);
                }
                if (o.there && o.t >= TeslaHoverDuration)   // 🔫 잔류 전하
                {   // 💥 펑
                    double br = BurstR; bool crit = Rnd() < Crit;
                    foreach (var d in r.CurrentTargets) { if (d.dead) continue; double ex = d.x - o.x, ey = d.y - o.y, lim = br + JR(d); if (ex * ex + ey * ey < lim * lim) Hit(d, Math.Max(1, RoundP(Pow * BurstK * o.mul * (crit ? CritX : 1))), 0, true); }
                    Emit(SwEv.Ring, o.x, o.y, br, 3, tesla: o.tesla);
                    if (Lv("w_chain_u") >= 3) r.pend.Add(new Blast { x = o.x, y = o.y, t = 0.35, R = br * 0.8, dk = 0.6 * o.mul, wid = TeslaCat, tesla = o.tesla });   // 🔫 연쇄 폭발
                    if (Lv("w_chain_b") > 0) { double x = o.x, y = o.y; var seen = new HashSet<Junk>(); for (int hop = 0; hop < 5; hop++) { Junk target = null; double distance = double.MaxValue; foreach (var d in r.junk) { if (d.dead || seen.Contains(d)) continue; double dx = d.x - x, dy = d.y - y, dd = dx * dx + dy * dy; if (dd < distance) { target = d; distance = dd; } } if (target == null) break; seen.Add(target); BEvent(2, x, y, target.x, target.y, BPower("chain"), o.tesla); Hit(target, Math.Max(1, RoundP(Pow * ZapK * BPower("chain"))), 0, false); x = target.x; y = target.y; } }   // 임시값
                    r.orbs.RemoveAt(i);
                }
            }
            dmgCat = oldCat;
        }
        void HoleRoll() { if (BombsOn && !R.holeTriggered && R.t >= (Lv("bh_ready")>0?5:8) || Rnd() < HoleChance) OpenHole(); }
        /// <summary>무기가 맞았다 — 블랙홀 · ★ 내부자 거래 (share = 레이저처럼 자주 쏘는 무기는 몫을 나눈다)</summary>
        void OnHit(double share)
        {
            if (Rnd() < share) HoleRoll();
            var r = R;
        }
        /// <summary>블랙홀이 저절로 열린다 — 조준점에서 3초 빨아들이고 터진다 (하나씩만)</summary>
        void OpenHole()
        {
            var r = R;
            if (r.holding || r.fuel <= 0 || (!BombsOn && !r.clean) || r.t < r.gravity.released + GravityEcho) return;
            r.holeTriggered = true;
            r.holding = true; r.holdT = 0; if (!r.clean) { r.chain = 0; r.tier = 0; } r.hx = r.ax; r.hy = r.ay; r.shots++;   // 임시값
            StartGravity();
            if (Lv("z3_aim") > 0) Emit(SwEv.Proc, r.hx, r.hy, 0, 3);   // 임시값
            if (Lv("z3_fan") > 0) foreach (var d in r.junk) if (!d.dead && d.sig != GateSig) { double dx = d.x - r.hx, dy = d.y - r.hy, dot = dx * r.aimDirX + dy * r.aimDirY; if (dot > 0 && dot < 220 && Math.Abs(dx * r.aimDirY - dy * r.aimDirX) < dot * 0.65) { d.free = true; d.vx = -dx * 2; d.vy = -dy * 2; d.capT = 1; Emit(SwEv.Beam, d.x, d.y, 0, 0, null, r.hx, r.hy); } }   // 임시값
            Emit(SwEv.SkillReady, r.ax, r.ay, 1);
        }

        public static long DbgHits, DbgOneShot, DbgKills;                      // 📊 봇 진단 (tools/pacing econ) — 맞은 수 · 한 방 · 부서진 수
        public const double SideDmgK = 0.7;   // 임시값 (사장님 11-28 보조 하향)
        public static int SideDamage(int damage, int category, double roll = 0.5) { if (!(category >= 1 && category <= 7 || category == OrbCat)) return damage; double v = damage * SideDmgK; int b = (int)v; return Math.Max(1, b + (roll < v - b ? 1 : 0)); }   // 소수는 확률로 (작은 피해 2 → 1 고정 막음)
        bool sideAwakeDamage;
        void Hit(Junk d, int dmg, int src, bool spread, double weakX = double.NaN, double weakY = double.NaN, bool manualLock = false)
        {
            if (d.dead) return;
            if(d.charged || AutoControlling && !manualLock && BossObjective(d))return;
            dmg = BoostHit(dmg);
            if(d.bossRelay){if(dmg<=0||Boss.phase!=2)return;d.hp-=Math.Max(1,SideDamage(dmg,dmgCat));d.hit=.12;if(d.hp<=0)DestroyBossRelay(d);return;}
            if(d.bossClone){if(dmg<=0||Boss.phase==1)return;d.hp-=Math.Max(1,SideDamage(dmg,dmgCat));d.hit=.12;if(d.hp<=0)DestroyBossReplica(d);return;}
            if(d.bossProjectile){if(dmg<=0)return;d.hp-=Math.Max(1,SideDamage(dmg,dmgCat));d.hit=.12;if(d.hp<=0)DestroyBossProjectile(d);return;}
            dmg = BossInterceptDamage(d,dmg); if (dmg <= 0) return;
            bool primary = src == 0 && dmgCat <= 0 && spread && (weakPrimary || !double.IsNaN(weakX));
            if (primary && weakPrimary) p53MainHits.Add(d);
            dmg = P53Damage(d, dmg, primary, double.IsNaN(weakX) ? R.ax : weakX, double.IsNaN(weakY) ? R.ay : weakY);
            if (src == 0 && dmgCat <= 0 && d.sig != GateSig && !d.mainHit) { d.mainHit = true; if (Lv("c_first") > 0) dmg = Math.Max(1, RoundP(dmg * 1.3)); }   // 임시값
            int rawDmg = dmg;
            if (!awakening && !sideAwakeDamage) dmg = SideDamage(dmg, dmgCat, p5SuckDamage ? 0.5 : Rnd());
            if (d.resonating && Lv("x_resonance") > 0) dmg = Math.Max(1, RoundP(dmg * 1.25));   // 임시값
            if (d.att == Att.Armor && src == 0 && !pierce) dmg = Math.Min(dmg, 1);
            if (d.frz > 0) dmg = (int)Math.Round(dmg * (d.sig == GateSig ? BossFrzMul : FrzMul));
            dmg = P5HitDamage(d, dmg, rawDmg, src, spread, double.IsNaN(weakX) ? R.ax : weakX, double.IsNaN(weakY) ? R.ay : weakY);                        // 언 것은 두 배
            if (d.att == Att.Ice && Lv("z2_ice") > 0 && src == 0) d.hp = Math.Min(d.hp, dmg);   // 임시값
            if (src == 0 && Lv("z1_slow") > 0 && R.aimStill >= 1 && d.sig != GateSig && (d.x - R.ax) * (d.x - R.ax) + (d.y - R.ay) * (d.y - R.ay) <= AimRadius * AimRadius) dmg = Math.Max(1, RoundP(dmg * 1.5));   // 임시값
            // An orb's repeated hits and delayed blasts must not recharge its own awakening.
            bool chargesAwakening = src == 0 && dmgCat != TeslaCat;
            if (chargesAwakening && R != null && AwkOwned && !(d.sig == GateSig && !GateReady)) MainHitMod(d);   // ✨ 각성 충전 (배 전용 각성 칸이 있을 때)
            if (d.sig == GateSig && !GateReady) return;   // 🛡 방어막
            if (src == 0 && dmgCat <= 0 && smiteShot) { dmg *= 5; Emit(SwEv.Crit, d.x, d.y - 24, 5); }   // 임시값 · 화면 「×5」
            if (d.sig == GateSig) { if (src != 0 && !(src == 1 && Lv("f_spot") > 0)) dmg = Math.Max(1, dmg / 3); dmg = GateDamage(d, dmg); GateHit(d); }   // 🛰 연쇄 · 드론 · 폭발은 조금만
            dmg = P53GateExtra(d, dmg, primary, double.IsNaN(weakX) ? R.ax : weakX, double.IsNaN(weakY) ? R.ay : weakY);
            if (d.sig == GateSig && R.stellar.clearing && dmgCat == NovaCat)
                dmg = Math.Min(dmg, Math.Max(1, d.max / 20));
            if (src == 0 && Lv("f_spot") > 0) R.spotTarget = d;
            if (d.sig != GateSig) R.dmgDone += Math.Min(dmg, Math.Max(0, d.hp));
            else R.gateDmgDone += Math.Min(dmg, Math.Max(0, d.hp)); // 시험용 관문 피해 누적
            Tally(Math.Min(dmg, Math.Max(0, d.hp)), src);
            if (dmgCat == TeslaCat && dmg > 0) d.chargeLightUntil = R.t + .28;
            bool fresh = d.hp >= d.max; d.hp -= dmg; if (d.sig != GateSig && Lv("f_execute") > 0 && d.hp > 0 && d.hp * 5 <= d.max) { d.hp = 0; Emit(SwEv.Crit, d.x, d.y - 24, 6); } d.hit = 0.12; DbgHits++; if (fresh && d.hp <= 0) DbgOneShot++;   // 임시값
            TraitOnHit(d, src);                                                      // 🪐 광맥 소행성
            if (d.att == Att.Ice && d.hp <= d.max - 2)
            {
                P5IceBreak(d, dmg); d.att = Att.None;
                for (int i = 0; i < 4; i++) SpawnFree(Chip, d.x, d.y, Rnd(-90, 90), Rnd(-90, 90), 1.2);
                Emit(SwEv.Shatter, d.x, d.y);
            }
            if (spread && d.att == Att.Cable && Lv("z4_link") == 0)
            {
                if (d.link1 != null && !d.link1.dead) Hit(d.link1, Math.Max(1, rawDmg / 2), src, false);
                if (d.link2 != null && d.link2 != d.link1 && !d.link2.dead) Hit(d.link2, Math.Max(1, rawDmg / 2), src, false);
            }
            P5LinkedHit(d, rawDmg, src, spread);
            if (DebugGateProbe && d.sig == GateSig) d.hp = d.max;
            if (d.hp <= 0 && p5SuckDamage && R.holding && (d.x - R.hx) * (d.x - R.hx) + (d.y - R.hy) * (d.y - R.hy) <= PullR * PullR) { P53Removed(d); d.dead = true; R.packed.Add(d); R.pullCaptured++; return; }
            if (d.hp <= 0) { Kill(d, src, 1, src == 0 && dmgCat <= 0 && spread && (weakPrimary || !double.IsNaN(weakX))); if (chargesAwakening && Ship >= 1) MainKill(); }   // ✨ 각성 충전
        }

        void Drones(double dt)
        {
            P53Drones();
            var r = R; var o = Orbits[S.orbit];
            if (r.rushT > 0) r.rushT -= dt;
            double mid = (o.bi + Bo) / 2, reach = Reach, cd = DroneCd; int grade = DroneDmg, per = Lv("d_pair") > 0 ? 2 : 1;
            int cycle = (int)(r.t / 4); double phase = r.t - cycle * 4;   // 임시값
            bool patrol = Lv("z2_patrol") > 0 && cycle > 0 && phase - dt < 1;   // 임시값
            if (patrol && r.patrolCycle != cycle) { r.patrolCycle = cycle; r.patrolHits = 0; }
            Junk swarmTarget = null;
            bool canSwarm = Lv("f_swarm") > 0, canSpot = Lv("f_spot") > 0;
            bool dismantle = Lv("d_grade") >= 1, heavyDismantle = Lv("d_grade") >= 2;
            bool scout = Lv("z2_scout") > 0;
            for (int i = 0; i < r.drones.Count; i++)
            {
                var dr = r.drones[i];
                int damage = dr.merged ? grade * 4 : i == 0 && Lv("d_king") > 0 ? grade * 3 : grade;   // 임시값   // 임시값
                if(Lv("path_drone_focus_up")>0)damage++;
                dr.a += dt * 0.45;
                double tx = EX + Math.Cos(dr.a) * mid, ty = EY + Math.Sin(dr.a) * mid * Tilt;
                if(Lv("path_drone_focus")>0&&dr.branchTarget!=null&&!dr.branchTarget.dead){tx=dr.branchTarget.x+Math.Cos(dr.a)*24;ty=dr.branchTarget.y+Math.Sin(dr.a)*16;}
                if (r.rushT > 0) { tx = r.rushX + Math.Cos(dr.a * 3) * 30; ty = r.rushY + Math.Sin(dr.a * 3) * 20; }
                if (dr.x == 0 && dr.y == 0) { dr.x = tx; dr.y = ty; }
                double kk = Math.Min(1, dt * (r.rushT > 0 ? 4 : 6)); dr.x += (tx - dr.x) * kk; dr.y += (ty - dr.y) * kk;
                if (patrol)
                {
                    double angle = i * Math.PI * 2 / r.drones.Count, previous = Math.Max(0, phase - dt), current = Math.Min(1, phase);   // 임시값
                    double px = r.ax + Math.Cos(angle + previous * Math.PI * 2) * 60, py = r.ay + Math.Sin(angle + previous * Math.PI * 2) * 60;   // 임시값
                    dr.x = r.ax + Math.Cos(angle + current * Math.PI * 2) * 60; dr.y = r.ay + Math.Sin(angle + current * Math.PI * 2) * 60;   // 임시값
                    Emit(SwEv.Beam, px, py, 0, 0, null, dr.x, dr.y);
                    for (int j = 0, count = r.junk.Count; j < count && r.patrolHits < 8; j++)   // 임시값
                    {
                        var q = r.junk[j];
                        if (q.dead || q.sig == GateSig || q.patrolCycle == cycle || SegmentDistance2(q.x, q.y, px, py, dr.x, dr.y) > 36) continue;   // 임시값
                        q.patrolCycle = cycle; r.patrolHits++; Hit(q, Math.Max(1, damage), 1, false);
                    }
                    continue;
                }
                if (Lv("z2_net") > 0) foreach (var q in r.junk) if (!q.dead && !q.BossConstruct && q.k == Chip && r.t >= q.netNext && (q.x - dr.x) * (q.x - dr.x) + (q.y - dr.y) * (q.y - dr.y) < 2500) { q.netNext = r.t + 0.5; q.x = r.ax; q.y = r.ay; q.vx = q.vy = 0; Emit(SwEv.Beam, dr.x, dr.y, 0, 0, null, q.x, q.y); }   // 임시값
                P5Herd(dt, dr);
                dr.cd -= dt; if (dr.cd > 0) continue;
                dr.cd = (r.rushT > 0 ? cd * 0.35 : cd)*(Lv("path_drone_spread_up")>0?.75:1);
                for (int p = 0; p < per; p++)
                {
                    Junk best = canSpot ? GateJunk : null; double bd = best != null ? -1 : reach * reach;
                    foreach (var d in r.junk)
                    {
                        bool swarm = canSwarm && Types[d.k].big && d.sig != GateSig;
                        bool spot = canSpot && (d == r.spotTarget || d.sig == GateSig);
                        if (d.dead || d.sig == GateSig && !spot || (!dismantle && !swarm && !spot && d.hp > damage) || (Types[d.k].big && !heavyDismantle && !swarm && !spot) || d.k == Fuel || d.k == Tank || d.att == Att.Det || d.att == Att.Armor && !dismantle || d.att == Att.FuelPod) continue;
                        double dx = d.x - dr.x, dy = d.y - dr.y, dd = dx * dx + dy * dy;
                        if (spot || (swarm && d == swarmTarget)) dd *= 0.01;   // 임시값
                        if (scout && (d.k == Vault || d.att == Att.BBox)) dd *= 0.1;   // 임시값
                        if (dd < bd) { bd = dd; best = d; }
                    }
                    best=BranchDroneTarget(dr,best);
                    if (best == null) break;
                    if (canSwarm && Types[best.k].big) swarmTarget = best;
                    if (swarmTarget == best) { dr.x += (best.x - dr.x) * Math.Min(1, dt * 3); dr.y += (best.y - dr.y) * Math.Min(1, dt * 3); }   // 임시값
                    dr.lastShot = r.t;
                    Emit(SwEv.Beam, dr.x, dr.y, 0, 1, null, best.x, best.y);
                    if (best.sig == GateSig) dr.gateAttackUntil = r.t + cd + 0.1;
                    int hitDamage = best.sig == GateSig ? Math.Max(1, (int)Math.Round(damage * (double)DroneBossDmg / Math.Max(1, grade))) : damage;
                    Hit(best, hitDamage, 1, false);
                    if (Lv("x_arm_drone") > 0) OnHit(0.3);
                }
            }
        }

        void DoBlast(double x, double y, double Rb, bool chainable = true) => DoBlastScaled(x, y, Rb, chainable, 1);
        void DoBlastScaled(double x, double y, double Rb, bool chainable, double powerScale)
        {
            blastOriginX=x;blastOriginY=y;
            Emit(SwEv.Blast, x, y, Rb, redBlast ? 2 : afterBlast ? 6 : bhBlast ? 5 : blastW && dmgCat == 4 ? MineBlastFx : 0);      // k 2 = 빨간 폭발 · 5 = 블랙홀 · 6 = 여진
            var list = R.junk;
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i];
                if (d.dead || d.fade < 0.35) continue;              // 막 스며든 것은 아직 안 맞는다
                double dx = d.x - x, dy = d.y - y, rr = Rb + JR(d);
                if (dx * dx + dy * dy > rr * rr) continue;
                if (d.sig == GateSig && (!GateReady || SignatureArmor)) continue;                        // 🛡 방어막
                if ((bhBlast || afterBlast) && R.gravity.mode != 0 && BossObjective(d)) continue;
                P53Ice(d, x, y);
                if (bhBlast || afterBlast)
                {
                    int burst = Math.Max(1, (int)Math.Round(BlackHoleBurstDamage(blackHoleMass) * powerScale * (afterBlast ? .5 : 1)));
                    if (d.sig == GateSig && bhBlast && !afterBlast)
                        burst += (int)(d.max * R.gravity.GateBonus * Math.Min(1, blackHoleMass / 12.0));
                    Hit(d, burst, 2, false);
                    continue;
                }
                int baseDamage = Math.Max(1, (int)Math.Round((Types[d.k].big ? 3 : BlastDmg) * powerScale));
                int damage = awakening || sideAwakeDamage ? baseDamage : SideDamage(baseDamage, dmgCat, Rnd());
                damage = BoostHit(damage);
                if (d.sig == GateSig) { damage = GateDamage(d, Math.Max(1, damage / 3)); GateHit(d); }   // 임시값
                if (d.sig == GateSig) R.gateDmgDone += Math.Min(damage, Math.Max(0, d.hp)); // 시험용 관문 피해 누적
                Tally(Math.Min(damage, Math.Max(0, d.hp)), 2); d.hp -= damage; d.hit = 0.15; if (d.hp <= 0) Kill(d, 2, 1);
            }
        }

        void DroneHomeBlast()
        {
            if (Lv("d_home") <= 0) return;
            double radius = 60 * BlastK;   // 임시값
            foreach (var dr in R.drones)
            {
                Emit(SwEv.Blast, dr.x, dr.y, radius);
                foreach (var d in R.CurrentTargets)
                {
                    if (d.dead || d.fade < 0.35 || d.sig == GateSig) continue;
                    double dx = d.x - dr.x, dy = d.y - dr.y, reach = radius + JR(d);
                    if (dx * dx + dy * dy <= reach * reach) Kill(d, 1, 1);
                }
            }
        }

        double blastOriginX,blastOriginY;
        int blackHoleMass;
        public int BlackHoleBurstDamage(int captured) => Math.Max(1, (int)Math.Round(Pow * (12 + 4 * Math.Min(40, Math.Max(0, captured))) * (1 + .35 * Lv("b_br"))));
        bool blastW, redBlast, bhBlast, afterBlast; int shatterDepth, redGen;                                // redBlast = 폭발 탱크 · 기폭 장치 (휩쓸린 것 값 ×2)
        void Kill(Junk d, int src, double mult, bool primary = false)
        {
            if(d.charged || AutoControlling && BossObjective(d))return;
            if(d.bossRelay){DestroyBossRelay(d);return;}
            if(d.bossClone){if(Boss.phase!=1)DestroyBossReplica(d);return;}
            if(d.bossProjectile){DestroyBossProjectile(d);return;}
            if (DebugGateProbe && d.sig == GateSig) { d.hp = d.max; return; }
            if (d.sig == GateSig) { if (!GateReady) { d.hp = d.max; return; } if (d.hp > 0) return; GateBroken(d); }
            if (!d.dead && d.hp > 0) Tally(d.hp, src);                          // 블랙홀 · 행성 특성처럼 체력을 안 깎고 없애는 것   // 🛡 방어막 — 폭발 · 얼음 파편은 Hit 를 안 거쳐서 여기서 막는다   // 🛰 관문은 빨려 들거나 휩쓸려 사라지지 않는다
            DbgKills++;
            if (d.dead) return;
            P53Removed(d); d.dead = true;
            if (d.cargoCache) R.crackedCaches.Add(d);
            SpreadFreeze(d);
            P5Kill(d, src, primary);
            // Multiple simultaneous kills give one quick follow-up, never a shot every render tick.
            if (Lv("f_chainload") > 0) R.next = Math.Min(R.next, Math.Max(0, R.lastShot + 0.15 - R.t));
            NovaEat(d);
            if (d.frz > 0 && Lv("w_frz") > 0 && shatterDepth < 40) { shatterDepth++; Shatter(d); shatterDepth--; }
            var r = R;
            r.broke++; M.broken++;
            switch (d.k) { case Vault: r.cVault++; break; case Rocket: r.cFuel++; break; case Chip: r.cChip++; break; case Sat: r.cSat++; break; case Tank: r.cTank++; break; case Big: r.cBig++; break; }
            if (d.k == Big) Record("big1", Loc.T("30년 떠다닌 우주선 잔해, 드디어 사라져"), Loc.T("큰 잔해 하나가 궤도에서 사라졌다. 청소업계는 「보험료가 아깝지 않다」고 했다."));
            // 연쇄 = 잇달아 부순 수 (어떤 무기든 · 1.6초 안에 다음 것을 부수면 이어진다)
            {
                r.chain++; r.chainT = 1.6;
                r.chainBest = Math.Max(r.chainBest, r.chain); M.bestChain = Math.Max(M.bestChain, r.chain);
                int tier = r.tier;
                while (tier + 1 < ChainMarks.Count && r.chain >= ChainMarks[tier + 1]) tier++;
                if (tier > r.tier) { r.tier = tier; Emit(SwEv.Tier, d.x, d.y, r.chain, tier); }
                if (r.chain == 30 || r.chain == 80 || r.chain == 200) Record("chain" + r.chain, Loc.T("민간 청소선, 잔해 ") + r.chain + Loc.T("개 연쇄 파괴") + (r.chain >= 200 ? Loc.T(" — 지상에서도 보였다") : ""), Loc.T("폭발이 폭발을 불렀다. 궤도일보 관측팀은 「케슬러 연쇄를 일부러 일으킨 첫 사례」라고 적었다."));
                if (src == 2 && blastW && r.chain < ChainMax && Rnd() < ChainP) { r.pend.Add(new Blast { x = d.x, y = d.y, t = Rnd(0.06, 0.14), R = 40, w = true }); Emit(SwEv.ChainBloom,d.x,d.y,40*BlastK,0,null,blastOriginX,blastOriginY); }   // 무기 폭발만 번진다
            }
            // ★ 운석 호출 — 80개마다
            if (src == 0) r.weaponKills++;
            if (src == 0 && Lv("z0_end") > 0 && r.pend.Count < PendCap) { r.pend.Add(new Blast { x = d.x, y = d.y, t = 0.05, R = 25, dk = 0.2, wid = 0 }); Emit(SwEv.P5Burst, d.x, d.y); }   // 임시값
            if (Lv("q_meteor") > 0 && r.meteors < 3 && r.weaponKills >= r.meteorAt) { r.meteorAt += 80; r.meteors++; Meteor(); }   // 무기로 부순 것만 센다 · 한 판 4번 (운석이 운석을 부르지 않게)
            // ★ 관광 명소 — 한 판에 연쇄 100
            if (d.sig == 0 && d.solarHeated) mult *= SolarScrap;
            mult *= TraitMult(d);                                               // 🪐 월면 금고 ×3 · 탐사차 ×5 · 혜성 ×4 · 대적점 안 ×2
            double v = Types[d.k].val * ValMult * mult * vacMul * P5ComboValue();
            double p53Value = P53Value(d);   // 임시값
            if (Lv("z5_edge") > 0 && P5Edge(d)) v *= 1.5;   // 임시값
            if (Lv("z0_price") > 0 && d.k == (Frontier % 2 == 0 ? Sat : Vault)) v *= 2;   // 임시값
            if (Lv("z1_vault") > 0 && d.k == Vault) v *= Lv("z1_vault") == 1 ? 1.5 : Lv("z1_vault") == 2 ? 2 : 3;   // 임시값
            if (Lv("z3_ore") > 0 && d.att == Att.Rock) v *= 2;   // 임시값
            if (Lv("z3_split") > 0 && d.k == Chip && d.sp == -2) v *= 1.5;   // 임시값
            if (d.att == Att.Gold) v *= 3;   // ✨ 황금 잔해 — 값 ×3 (11-25 복권 보상 뺌)
            if (d.att == Att.Rock)
            {
                 { double cash = IncomeBonusBase * 0.4; S.cash += cash; Emit(SwEv.Pop, d.x, d.y - 14, 0, 4, Loc.T("돈 뭉치 +") + Math.Round(cash).ToString("N0")); }
            }
            if (d.att == Att.Pouch) { v *= PouchK; if (Lv("z2_cash") > 0) { v *= 1.2; Emit(SwEv.P5Cash, d.x, d.y, 0, 0, null, r.ax, r.ay); } }   // 임시값
            if (src == 1) v *= DroneMag * DroneValK;
            if (src == 2 && redBlast) v *= RedBlastVal;                        // 💥 09-27 사장님 「폭발 잔해가 의미가 없다」 — 빨간 폭발에 휩쓸린 것은 값 ×1.5
            { double cm = Math.Min(r.chain, 200 + Part("combo")) / 200.0;          // 잇달아 부수면 값이 더 붙는다 (최대 ×2 · 어떤 무기든)
              if (cm > 0)
              {
                  r.chainBank += v * cm * BotEarn;
                  r.chainBankPeak = Math.Max(r.chainBankPeak, r.chain);
                  r.chainX = d.x; r.chainY = d.y;
              }
              v *= 1 + cm; }
            if (Lv("e_brink") > 0 && r.fuel > 0 && r.fuel <= 2 + Lv("e_brink") && d.sig != GateSig) { v *= 2; if (!r.brinkSaid) { r.brinkSaid = true; Emit(SwEv.Pop, EX, EY - 140, 0, 4, Loc.T("벼랑 끝! 값 ×2")); } }
            v *= p53Value;
            Pay(d, src, v, d.x, d.y, true);
            if (d.att == Att.Pouch && v * BotEarn >= 1) Emit(SwEv.Pop, d.x, d.y - 14, 0, 0, Loc.T("돈 주머니 +") + KFmt(v));
            Emit(SwEv.Broke, d.x, d.y, d.id + 1, d.k * 100 + (int)d.att);   // v = 잔해 번호 + 1 (화면이 탄 닿을 때까지 그림을 남기는 데 씀 · 11-10)
            if (d.k == Fuel && AddFuel(3) > 0) Emit(SwEv.Pop, d.x, d.y, 0, 1, Loc.T("연료 +3초"));
            if (d.k == Tank && r.pend.Count < PendCap && (!redBlast || redGen < RedGenMax)) r.pend.Add(new Blast { x = d.x, y = d.y, t = 0.05, R = TankR * (Lv("z0_fuel") > 0 ? 2 : 1), red = true, gen = redBlast ? redGen + 1 : 1 });   // 임시값
            if (Lv("z0_fuel") > 0 && (d.k == Fuel || d.att == Att.FuelPod) && r.pend.Count < PendCap) r.pend.Add(new Blast { x = d.x, y = d.y, t = 0.05, R = TankR * 2, red = true });   // 임시값
            if (Lv("z0_chain") > 0 && d.k == Tank) foreach (var q in r.CurrentTargets) if (!q.dead && q.k == Tank && q != d && (q.x - d.x) * (q.x - d.x) + (q.y - d.y) * (q.y - d.y) < 10000) { q.hp = 0; Kill(q, 2, 1); }   // 임시값
            if (Lv("z3_split") > 0 && d.k == Big && d.sig != GateSig) for (int i = 0; i < 3; i++) { var chip = SpawnFree(Chip, d.x, d.y, Rnd(-130, 130), Rnd(-130, 130), 1); chip.sp = -2; }   // 임시값
            if (Lv("z3_crack") > 0 && d.att == Att.Rock) foreach (var q in r.junk) if (!q.dead && q.att == Att.Rock && q != d && (q.x - d.x) * (q.x - d.x) + (q.y - d.y) * (q.y - d.y) < 14400) { q.hp = 1; Emit(SwEv.Shatter, q.x, q.y); }   // 임시값
            switch (d.att)
            {
                case Att.FuelPod: if (AddFuel(2) > 0) Emit(SwEv.Pop, d.x, d.y - 10, 0, 1, Loc.T("연료 +2초")); break;
                case Att.Det: if (r.pend.Count < PendCap && (!redBlast || redGen < RedGenMax)) r.pend.Add(new Blast { x = d.x, y = d.y, t = 0.07, R = DetR, red = true, gen = redBlast ? redGen + 1 : 1 }); break;
                case Att.Ice: for (int i = 0; i < 4; i++) SpawnFree(Chip, d.x, d.y, Rnd(-90, 90), Rnd(-90, 90), 1.2); break;
                case Att.Magnet:
                    Emit(SwEv.Ring, d.x, d.y, 90, 2);
                    foreach (var q in r.junk) if (!q.dead && q.k == Chip) { double dx = d.x - q.x, dy = d.y - q.y; if (dx * dx + dy * dy < 8100) { q.free = true; q.vx = dx * 2.2; q.vy = dy * 2.2; q.capT = 1; } }
                    break;
                case Att.Beacon: r.rushT = 3 + 2 * Lv("d_sig"); r.rushX = d.x; r.rushY = d.y; Emit(SwEv.Ring, d.x, d.y, 40, 2); break;
                case Att.BBox:
                    M.scoops++;
                    AddNews("s" + M.scoops);
                    Emit(SwEv.Pop, d.x, d.y - 14, 0, 3, Loc.T("블랙박스 — 특종 제보!"));
                    break;
            }
            TraitOnKill(d, src);                                                // 행성 잔해 보상도 실제 수거 수단으로 집계
        }

        // 연료는 탱크를 넘지 않고, 한 판에 되찾는 양도 탱크의 60%까지 — 판이 끝없이 길어지지 않게
        double AddFuel(double s) { var r = R; double room = Math.Max(0, r.max * 0.25 - r.fuelGot); s = Math.Min(s, Math.Min(room, r.max - r.fuel)); if (s <= 0) return 0; r.fuelGot += s; r.fuel += s; return s; }

        void Pay(Junk d, int src, double v, double x, double y, bool coin)
        {
            var r = R;
            if (v <= 0) return;
            v *= BotEarn * (1 + RecordBonus) * AudienceMultiplier;
            double got = v;
            S.cash += got;
            if (src == 0) r.earnClaw += got; else if (src == 1) r.earnDrone += got; else r.earnBlast += got;
            if (coin) Emit(SwEv.Coin, x, y, got, src);
        }

        void ChainPay()
        {   // 💰 연쇄가 끝나면 이번 연쇄로 더 붙은 돈을 한꺼번에 보여 준다 (돈은 부술 때 이미 들어갔다)
            var r = R;
            if (r == null) return;
            if (r.chainBank >= 1)
                Emit(SwEv.ChainPay, r.chainX, r.chainY, r.chainBank, Math.Max(r.chain, r.chainBankPeak));
            r.chainBank = 0;
            r.chainBankPeak = 0;
        }
    }
}
