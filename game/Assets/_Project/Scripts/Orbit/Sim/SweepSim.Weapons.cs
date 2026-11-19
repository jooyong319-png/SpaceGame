using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // ⚔ 무기 · 빔 · 맞음 · 부서짐 · 돈 받기 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ───────────────────────── ⚔ 무기 여섯 더 (09-24 설계서 4단계) — 진공 청소기 · 기뢰 · 냉동 빔 · 분열탄 · 자석 펄스 · 레일건
        public static readonly double[] FireRate = { 1, 0.25, 1, 0.25, 2.2, 0.25, 1.6, 3, 3.2 };   // 무기마다 쏘는 간격 (Gap 배수)
        double vacMul = 1;                                                   // 청소기로 부순 것 — 값이 더 붙는다

        // 🌀 진공 청소기 — 청소선에서 부채꼴로 빨아들인다 (작은 것 떼에 강함 · 큰 것은 못 삼킨다)
        // 🌀 청소기 — 조준점에 소용돌이 원. 원 안의 것이 가운데로 빨려 들며 부서진다, 가운데 닿으면 흡수 (09-24 사장님 「원 영역 그리고 그 부분이 흡수되게」)
        int We(string w) => Lv("w_" + w + "_e");                            // ◇ 무기 특화 단계
        public double VacR => (46 * RadK + 0.8 * ClawR) * (Lv("w_vac_u") >= 1 ? 1.3 : 1) * (1 + 0.2 * We("vac")) * (1 + GearWeaponLine(3, "pull"));
        public static double VacPerK = 1.2, MagBlastK = 2.5, VacGateK = 0.5, MagGateK = 3;   // 11-18 F 진공 한 틱 피해 주포 ×0.6 → ×1.2 · 자석 폭발 ×2.5 (채찍 · 진공 · 자석 경로가 포격 없이 190분 → 169분 · 기본 경로 115분)
        void Vac()
        {
            var r = R; int u = Lv("w_vac_u"); bool awk = Lv("w_vac_a") > 0;
            double cx = r.ax, cy = r.ay, rad = VacR, per = Pow * VacPerK;   // 🌀 11-15 0.45 → 0.6 (봇 잔해 몫 5%)
            bool any = false;
            vacMul = (u >= 2 ? 1.6 : 1.3) + 0.2 * We("vac");
            var nq = Near(cx, cy, rad); int jn = nq.list.Count;   // 🗺 격자 — 쏘는 중 생긴 파편은 빼고 (전: 처음 수만큼)
            for (Junk d; (d = nq.NextUpTo(jn)) != null; )
            {
                if (d.dead || Types[d.k].big && d.sig != GateSig) continue;
                double dx = cx - d.x, dy = cy - d.y, dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist > rad + Rad(d)) continue;
                if (d.sig == GateSig) { int gd = RoundP(per * VacGateK); if (gd > 0) { Hit(d, gd, 0, false); any = true; } continue; }   // 11-18 G 관문은 안 끌려오고 깎이기만 (전: 큰 잔해라 건너뜀 · 관문 몫 0)
                if (!d.free) { d.free = true; d.vx = d.vy = 0; }
                d.capT = 0.5; d.vx += dx * 1.2; d.vy += dy * 1.2;                     // 가운데로 끌려온다
                int dmg = RoundP(per * (dist < 16 ? 4 : 1)); if (dmg <= 0) continue;   // 가운데 닿으면 흡수
                bool was = d.dead; Hit(d, dmg, 0, true); any = true;
                if (!was && d.dead && awk) { r.vacAmmo++; if (r.vacAmmo >= 25) { r.vacAmmo = 0; r.pend.Add(new Blast { mul = wMul, wid = 3, x = cx, y = cy, t = 0.25, R = 70, w = true }); Emit(SwEv.Bolt, ShipX, ShipY, 0, 1, null, cx, cy); Emit(SwEv.Pop, cx, cy - 20, 0, 3, Loc.T("압축 고철탄!")); } }
            }
            Done(nq); vacMul = 1;
            Emit(SwEv.Vac, cx, cy, rad, 0);
            if (any) OnHit(0.25);
        }

        // 💣 기뢰 — 조준 자리에 깔아 둔다. 궤도를 돌던 잔해가 지나가면 쾅 (무기 폭발이라 번질 수 있다)
        public static double MineTrig = 22, MineR = 120, MineSpot = 140;   // 💣 11-15 2차 — 기뢰가 터지는 거리 (전 18) · 폭발 반경 45 → 120 (90 = 폭발당 3.8개 · 잔해 몫 3.8% · 120 = 5.2% · 150 + 발동 0.24 = 5.7% 지만 봇 완납 116 → 132분 · 파산 2 → 3/20 · 60 에서도 폭발당 맞음 2.8개 · 판이 성겨 궤도 포격도 2.9개 · 대신 포격은 폭발 수가 기뢰의 10배)
        void MineLay()
        {
            var r = R; int u = Lv("w_mine_u");
            int cap = 3 + (u >= 1 ? 2 : 0) + We("mine");
            if (r.mines.Count >= cap) { var old = r.mines[0]; r.mines.RemoveAt(0); DbgMineDrop++; if (old.t <= 0) r.pend.Add(new Blast { mul = old.mul, wid = 4, x = old.x, y = old.y, t = 0.01, R = old.R, w = true }); }   // 💣 11-15 2차 — 밀려난 기뢰는 그 자리에서 터진다 (전: 그냥 사라져 깔린 것의 61%가 헛것 · 잔해 몫 0.5%)
            DenseSpot(r.ax, r.ay, MineSpot * Math.Max(1, RadK), 40 * Math.Max(1, RadK), 6, out double mx, out double my);   // 💣 11-15 2차 — 조준점(주포가 이미 쓸어 빈 곳) 대신 둘레 빽빽한 곳에 깐다 (폭발당 맞음 2.4개 · 연쇄 폭발 12~15개)
            DbgMineLay++; r.mines.Add(new Blast { mul = wMul, x = mx, y = my, t = 0.4, life = S.gearV > 0 ? 18 + GearWeaponLine(4, "duration") : 0, R = (MineR + 0.25 * ClawR / RadK) * (u >= 2 ? 1.4 : 1) * (1 + 0.15 * We("mine")) });
            Emit(SwEv.Ring, mx, my, 18, 3);
        }
        public static double MineFragR = 2.4, MineFragK = 0.6, MineFragBigK = 0.5; public static int MineFragN = 12;   // 💣 11-15 3차 파편 기뢰 — 터질 때 폭발 반경 ×2.4 안 (폭발에 안 닿은) 잔해 12개에 파편 · 한 개 폭발 피해의 60% (2차: 반경 · 발동률만 올리면 판이 성겨 폭발당 맞음 5.5개 · 잔해 몫 5.2% · 끌어당김 · 터짐 지연 · 연쇄 기폭은 시험해 보니 끌어 모은 덩어리를 포격 · 주포가 먼저 가져가 2.6~5.6% · 파편 6개 7.0% · 12개 7.4% · 피해 ×1.7 이나 발동률 0.24 는 그대로(이미 한 번에 부숨) · 포격 범위 ×0.85 와 같이 bal 20 8.1% · 형태별 5~10%)
        readonly List<(double dd, Junk d)> fragPick = new List<(double dd, Junk d)>();
        /// <summary>💣 11-15 3차 — 기뢰가 터질 때 둘레로 파편이 튄다. 폭발 원 밖 · 파편 원 안에서 가까운 것부터 (관문 · 생성기 · 막 스며드는 것은 빼고)</summary>
        void MineFrag(double x, double y, double R0, double mul)
        {
            if (MineFragN <= 0 || MineFragK <= 0) return;
            var r = R; double rb = R0 * RadK * BlastK, rf = rb * MineFragR;
            fragPick.Clear();
            var nq = Near(x, y, rf);
            for (Junk d; (d = nq.Next()) != null; )
            {
                if (d.dead || d.sig >= GateSig || d.fade < 0.35) continue;
                double dx = d.x - x, dy = d.y - y, dd = dx * dx + dy * dy, rin = rb + Rad(d);
                if (dd <= rin * rin || dd > rf * rf) continue;
                fragPick.Add((dd, d));
            }
            Done(nq);
            if (fragPick.Count == 0) return;
            fragPick.Sort((p, q) => p.dd.CompareTo(q.dd));
            int dmg = (int)Math.Max(1, Math.Min(DmgCap, BlastDmg * WeapBlastK * MineFragK * mul)), sv = dmgCat; dmgCat = 4;
            for (int k = 0; k < Math.Min(MineFragN, fragPick.Count); k++)
            {
                var tg = fragPick[k].d; if (tg.dead) continue;
                Hit(tg, Types[tg.k].big ? Math.Max(1, (int)(dmg * MineFragBigK)) : dmg, 2, false);   // 큰 잔해엔 줄여서 (GPT 「바깥 파편이 큰 잔해를 본체 폭발보다 잘 부숨」 · 아예 빼면 기뢰 몫 9 → 6.9%)
                Emit(SwEv.Shell, x, y, 0, 2, null, tg.x, tg.y);                  // 화면: 기뢰 자리 → 맞은 잔해로 튀는 불똥 (k 2)
            }
            dmgCat = sv;
        }
        /// <summary>🔗 11-09 맞물림 — 주포 분열 포탄 폭발에 닿은 기뢰는 바로 터진다 (GPT 규칙 4 · 예비 포신 분열 + 기뢰)</summary>
        void MinesDetonate(double x, double y, double rad)
        {
            var r = R;
            for (int i = r.mines.Count - 1; i >= 0; i--)
            {
                var m = r.mines[i]; double dx = m.x - x, dy = m.y - y; if (dx * dx + dy * dy > (rad + 18) * (rad + 18)) continue;
                r.mines.RemoveAt(i);
                r.pend.Add(new Blast { mul = m.mul, wid = 4, x = m.x, y = m.y, t = 0.06, R = m.R, w = true });
            }
        }
        void Mines(double dt)
        {
            var r = R; if (r.mines.Count == 0) return;
            bool awk = Lv("w_mine_a") > 0;
            for (int i = r.mines.Count - 1; i >= 0; i--)
            {
                var m = r.mines[i];
                if (m.life > 0) { m.life -= dt; if (m.life <= 0) { r.mines.RemoveAt(i); continue; } }
                if (m.t > 0) { m.t -= dt; continue; }
                bool boom = false;
                { double tr = MineTrig * Math.Max(1, RadK); var nq = Near(m.x, m.y, tr); for (Junk d; (d = nq.Next()) != null; ) { if (d.dead || d.fade < 0.35) continue; double dx = d.x - m.x, dy = d.y - m.y, lim = tr + 0.5 * Rad(d); if (dx * dx + dy * dy < lim * lim) { boom = true; break; } } Done(nq); }   // 🗺 격자   // 💣 11-15 2차 — 닿는 거리 18 → 22 · 맵 배율 · 잔해 크기 반 (큰 맵에서 잔해가 기뢰 옆을 스쳐 지나갔다)
                if (!boom) continue;
                r.mines.RemoveAt(i);
                r.pend.Add(new Blast { mul = m.mul, wid = 4, x = m.x, y = m.y, t = 0.01, R = m.R, w = true });
                OnHit(1);
            }
            // 각성 — 기뢰끼리 레이저 울타리 (지나가는 것을 태운다)
            if (awk && r.mines.Count >= 2)
            {
                r.fenceT -= dt; if (r.fenceT > 0) return; r.fenceT = 0.2;
                for (int i = 0; i + 1 < r.mines.Count; i++)
                {
                    var a = r.mines[i]; var b = r.mines[i + 1];
                    double ux = b.x - a.x, uy = b.y - a.y, L = Math.Sqrt(ux * ux + uy * uy); if (L < 1) continue; ux /= L; uy /= L;
                    for (int ji = 0, jn = r.junk.Count; ji < jn && ji < r.junk.Count; ji++)
                    {
                        var d = r.junk[ji]; if (d.dead) continue;
                        double px = d.x - a.x, py = d.y - a.y, t = px * ux + py * uy; if (t < 0 || t > L) continue;
                        if (Math.Abs(px * uy - py * ux) > 8 + Rad(d)) continue;
                        Hit(d, Math.Max(1, RoundP(Pow * 0.5)), 0, true);
                    }
                    Emit(SwEv.Laser, a.x, a.y, 3, 16, null, b.x, b.y);
                }
            }
        }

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

        // 🎆 분열탄선 — 무기고 분열탄을 매번 쏜다. 포탄이 떨어져 터지고 파편 넷 (분열탄 줄이 그대로 세게 한다 · 09-27)
        public static double ClusGap = 0.45, ClusK = 0.8, ClusFragK = 0.5, ClusGateK = 1.0;
        public int ClusN => 4 + Lv("c_rad") / 3 + (Lv("w_clus_u") >= 1 ? 2 : 0) + We("clus") + (Ship == 6 ? (int)GearCurrentLine("shots") : 0);
        void ClusShot()
        {
            var r = R; int u = Lv("w_clus_u"); bool awk = Awk("clus", FamBlast); double xk = (Lv("w_clus_x") > 0 ? 2 : 1) * clickMul * awkPow;
            double ax = r.ax, ay = r.ay, R0 = awkRad * (26 + 5 * Lv("c_rad")) * (1 + Part("rad")) * (1 + 0.04 * Up(2));
            Emit(SwEv.Shell, ShipX, ShipY, 0, 0, null, ax, ay);
            r.pend.Add(new Blast { x = ax, y = ay, t = 0.35, R = R0, dk = ClusK * xk, det = true });   // 🔗 det — 닿은 기뢰도 터진다
            int n = ClusN;
            var targets = new List<Junk>();
            if (u >= 2) { double tr = 130 * RadK; foreach (var d in r.junk) if (!d.dead) { double dx = d.x - ax, dy = d.y - ay; if (dx * dx + dy * dy < tr * tr) targets.Add(d); } }
            for (int k = 0; k < n; k++)
            {
                double fx, fy;
                if (u >= 2 && targets.Count > 0) { var t = targets[rng.Next(targets.Count)]; fx = t.x; fy = t.y; }
                else { double a = k * Math.PI * 2 / n + Rnd(-0.3, 0.3), dd = Rnd(40, 85) * RadK; fx = ax + Math.Cos(a) * dd; fy = ay + Math.Sin(a) * dd * Tilt; }
                double t0 = 0.47 + k * 0.03;
                r.pend.Add(new Blast { x = fx, y = fy, t = t0, R = (16 + 5 * FLv('a')) * awkRad, dk = ClusFragK * xk, det = true });   // 🔫 파편 관통 · 🔗 기뢰도
                Emit(SwEv.Shell, ax, ay, t0, 1, null, fx, fy);
                for (int j = 0; j < (awk ? 2 : 0) + FLv('c'); j++) r.pend.Add(   // 🔫 이차 분열
                    new Blast { x = fx + Rnd(-28, 28), y = fy + Rnd(-20, 20), t = t0 + 0.16 + j * 0.03, R = 11, dk = ClusFragK * 0.5 * xk, det = true });
            }
            if (FLv('b') > 0) { var gj = GateNear(ax, ay); if (gj != null && GateReady) { double gx = gj.x - ax, gy = gj.y - ay; if (gx * gx + gy * gy < (R0 + 60) * (R0 + 60)) for (int q = 0; q < FLv('b'); q++) r.pend.Add(new Blast { x = gj.x, y = gj.y, t = 0.5 + q * 0.05, R = 18, dk = ClusFragK * xk }); } }   // 🔫 집중 파쇄
            Emit(SwEv.Strike, ax, ay, R0, 1);
            OnHit(0.5);
        }
        void ShellBurst(double x, double y, double Rb, double dk)
        {
            Rb *= RadK;                                                         // 🗺 11-13 맵 √배 (포탄 · 파편 · 궤도 포격 R 은 기본 값으로 넣는다)
            Emit(SwEv.Blast, x, y, Rb, 1);                                      // k 1 = 맞는 범위 그대로 그린다
            bool crit = Rnd() < Crit; int dmg = Math.Max(1, RoundP(Pow * dk * (crit ? CritX : 1)));
            bool tallyB = dmgCat >= 0 && dmgCat < DmgCatN; if (tallyB) { DbgBlastN[dmgCat]++; DbgBlastD[dmgCat] += dmg; }   // 📊 11-15 2차 포격 · 포탄 폭발 수
            var nq = Near(x, y, Rb);                                            // 🗺 격자 — 맞는 중 생긴 파편도 이어서 (전과 같게)
            for (Junk d; (d = nq.Next()) != null; )
            {
                if (d.dead) continue;
                double dx = d.x - x, dy = d.y - y, rr = Rb + Rad(d);
                if (dx * dx + dy * dy > rr * rr) continue;
                if (tallyB) DbgBlastHit[dmgCat]++;
                Hit(d, dmg, 0, true);
            }
            Done(nq);
            if (crit) Emit(SwEv.Crit, x, y - Rb - 8);
        }
        void Shatter(Junk d)                                                  // 언 것이 부서질 때 — 옆을 친다 (각성: 옆도 얼린다)
        {
            bool awk = FamT(FamFrost) >= 3;
            var nq = Near(d.x, d.y, (34 + 12 * (Ship == 5 ? FLv('c') : 0)) * RadK); int jn = nq.list.Count;   // 🗺 격자
            for (Junk q; (q = nq.NextUpTo(jn)) != null; )
            {
                if (q.dead || q == d) continue;
                int fc = Ship == 5 ? FLv('c') : 0; double dx = q.x - d.x, dy = q.y - d.y, sr = (34 + 12 * fc) * RadK; if (dx * dx + dy * dy > sr * sr) continue;   // 🔫 빙쇄 전파
                if ((awk || fc > 0) && q.frz <= 0) q.frz = 2;
                if (q.sig == GateSig && !GateReady) continue;
                { int sd = Math.Max(1, RoundP(Pow * (0.6 + 0.2 * (Ship == 5 ? FLv('c') : 0)))); if (R != null) { double a = Math.Min(sd, Math.Max(0, q.hp)); R.dmgBy[0] += a; DbgCat[0] += a; if (q.sig != GateSig) DbgCatJ[0] += a; } q.hp -= sd; }   // 📊 11-15 서리 파편은 주포 몫 (전: 5 = 홀로 포대로 셌다 · 결과 원그래프에 서리 형태가 홀로 포대로 보임)
                q.hit = 0.12; if (q.hp <= 0) { int sv = dmgCat; dmgCat = 0; Kill(q, 0, 1); dmgCat = sv; }
            }
            Done(nq);
            Emit(SwEv.Shatter, d.x, d.y, 0, 2);
        }

        // 🎆 분열탄 — 조준점에 떨어져 터지며 파편 여섯 (강화: 아홉 · 가장 가까운 것을 노림 · 각성: 파편이 한 번 더)
        void Cluster()
        {
            var r = R; int u = Lv("w_clus_u"); bool awk = Awk("clus", FamBlast);
            double ax = r.ax, ay = r.ay;
            Emit(SwEv.Shell, ShipX, ShipY, 0, 0, null, ax, ay);
            r.pend.Add(new Blast { mul = wMul, wid = 6, x = ax, y = ay, t = 0.35, R = 42 + 0.2 * ClawR / RadK, w = true });
            int n = 6 + (u >= 1 ? 3 : 0) + 2 * We("clus");
            var targets = new List<Junk>();
            if (u >= 2) { double tr = 150 * RadK; foreach (var d in r.junk) if (!d.dead) { double dx = d.x - ax, dy = d.y - ay; if (dx * dx + dy * dy < tr * tr) targets.Add(d); } }
            for (int k = 0; k < n; k++)
            {
                double fx, fy;
                if (u >= 2 && targets.Count > 0) { var t = targets[rng.Next(targets.Count)]; fx = t.x; fy = t.y; }
                else { double a = k * Math.PI * 2 / n + Rnd(-0.2, 0.2), d = Rnd(55, 110) * RadK; fx = ax + Math.Cos(a) * d; fy = ay + Math.Sin(a) * d * Tilt; }
                double t0 = 0.5 + k * 0.04;
                r.pend.Add(new Blast { mul = wMul, wid = 6, x = fx, y = fy, t = t0, R = 22, w = true });
                Emit(SwEv.Shell, ax, ay, t0, 1, null, fx, fy);                       // 🚀 자탄 — 화면만 (터진 자리 → 파편 자리, t0에 떨어짐)
                if (awk) for (int j = 0; j < 3; j++) r.pend.Add(new Blast { mul = wMul, wid = 6, x = fx + Rnd(-35, 35), y = fy + Rnd(-25, 25), t = t0 + 0.18 + j * 0.03, R = 14, w = true });
            }
            OnHit(1);
        }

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

        // ⚡ 레일건 — 모았다가 한 줄로 관통. 엄청 세다 · 장갑도 뚫는다 (강화: 빨리 모음 · 뚫을수록 세짐 · 각성: 튕겨 한 번 더)
        void Rail()
        {
            var r = R; int u = Lv("w_rail_u"); bool awk = Lv("w_rail_a") > 0;
            double sx = ShipX, sy = ShipY, dx0 = r.ax - sx, dy0 = r.ay - sy, L0 = Math.Sqrt(dx0 * dx0 + dy0 * dy0);
            if (L0 < 1) return;
            double ux = dx0 / L0, uy = dy0 / L0, len = L0 + (420 + 120 * We("rail")) * RadK;
            RailLine(sx, sy, ux, uy, len, u >= 2);
            if (awk || We("rail") >= 3) { double ex = sx + ux * (L0 + 40), ey = sy + uy * (L0 + 40), a = Math.Atan2(uy, ux) + Math.PI + Rnd(-0.6, 0.6); RailLine(ex, ey, Math.Cos(a), Math.Sin(a), 360, u >= 2); }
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

        public double TowR => Lv("c_magnet") > 0 ? Math.Max(ClawR, PickR) + (40 + 20 * Lv("c_magnet")) * RadK : 0;   // 🧲 견인 빔 반지름 (화면에도 그린다)
        void Claw(double dt)
        {
            var r = R;
            r.next -= dt;
            if (Lv("c_magnet") > 0)
            {
                double mr = TowR;
                int existing=r.junk.Count;
                for(int ji=0;ji<existing;ji++)
                {
                    var d=r.junk[ji]; if(d.dead || d.k!=Chip || d.sig!=0) continue;
                    double dx=r.ax-d.x,dy=r.ay-d.y,dd=dx*dx+dy*dy;
                    if(dd>mr*mr) continue;
                    if(dd<225)
                    {
                        double before=r.Earned; Kill(d,0,1); r.towCollected++; r.towValue+=r.Earned-before; continue;
                    }
                    if(!d.free) { d.free=true;d.vx=d.vy=0; }
                    d.capT=.5; d.vx+=dx*(3+Lv("c_magnet"))*dt;d.vy+=dy*(3+Lv("c_magnet"))*dt;
                }
            }
            // 청소선 — 조준 방향 쪽 바깥 궤도로 (무기는 여기서 나간다)
            {
                double want = Math.Atan2((r.ay - EY) / Tilt, r.ax - EX), da = want - r.shipA;
                while (da > Math.PI) da -= 2 * Math.PI; while (da < -Math.PI) da += 2 * Math.PI;
                r.shipA += da * Math.Min(1, dt * 3);
            }
            if (r.clickCd > 0) r.clickCd -= dt;
            BountyTick(dt);
            bool spinHeld = Lv("c_spin") > 0 && (ManualFire ? FireHeld : MouseHeld) && r.fuel > 0;   // 🔥 예열 포신 — 누르고 있으면 달아오르고 떼면 두 배로 빨리 식는다
            r.spin = spinHeld ? Math.Min(SpinT, r.spin + dt) : Math.Max(0, r.spin - dt * 2);
            for (int cw = 1; cw <= 5; cw += 2)                                  // 이어서 쏘는 확률 효과 (레이저 1 · 청소기 3 · 냉동 5)
                if (r.chan[cw] > 0) { r.chan[cw] -= dt; r.chanNext[cw] -= dt; if (r.chanNext[cw] <= 0) { r.chanNext[cw] = Gap * 0.25; Emit(SwEv.Proc, r.chanX[cw], r.chanY[cw], cw, 2); FireAt(cw, r.chanX[cw], r.chanY[cw]); } }   // kk 2 = 이어 쏘기 (포대만)
            if (Ship == LaserShip) { LaserShipTick(dt); return; }            // 🔴 11-05 레이저선 — 누르고 있으면 충전 · 차면 빔
            if (r.next > 0) return;
            if (ManualFire && !FireHeld) return;                               // 👆 수동 공격 — 누르고 있는 동안만 (09-26 사장님 「공격을 수동으로 바꿔 봐」)
            if (!TargetNear(r.ax, r.ay)) { r.next = 0.05; DbgRest++; return; }         // ⛽ 조준점 근처에 잔해가 없으면 쉰다 — 연료도 안 닳는다
            double over = Lv("c_over") > 0 && r.fuel < 5 ? 0.5 : 1;
            double breath = BreathFrac;                                       // 😮‍💨 숨 고르기 — 쉬었다 쏜 첫 방 (lastShot 이 바뀌기 전에 잼)
            r.next = Gap * over * Rate(0) / (1 + SpinMax * SpinFrac) * (1 - Math.Min(0, Part("rate"))) * (1 - 0.06 * Lv("m2_rate"));         // 기본 공격 간격 · 예열 포신만큼 빨라짐
            r.fuel = Math.Max(0, r.fuel - ShotFuel * r.next * (Ship == 4 ? 0.75 : 1) * (1 - 0.08 * Lv("m2_fuel"))); r.lastShot = r.t;                 // ⛽ 쏠 때마다 — 간격에 비례해서 연사가 빨라도 초당 몫은 같다
            if (breath > 0) { clickMul = 1 + (1 + Lv("c_breath")) * breath; if (breath >= 1) Emit(SwEv.Pop, r.ax, r.ay - 24, 0, 4, Loc.T("충전탄!")); }
            DbgFire++; MainShotBegin(); Fire(0); clickMul = 1; Procs(); MainShotAfter();   // 🔫 이중 방출 · 각성
            if (Rnd() < 0.1 * Lv("c_double") + Part("dbl")) { Fire(0); Procs(); }
            if (Part("ricochet") > 0) Ricochet();
            if (r.ignite) { r.ignite = false; r.pend.Add(new Blast { x = r.ax, y = r.ay, t = 0.05, R = 60 + 15 * (Lv("b_ignite") - 1), w = true }); }   // 🔥 연쇄 점화 — 같은 종류 셋 뒤 첫 방이 폭발
        }
        /// <summary>↪ 도탄 사출구 — 조준점에서 가장 가까운 옆 잔해(12~110px)로 한 번 튐 · 피해 50%</summary>
        void Ricochet()
        {
            var r = R; Junk best = null; double rk = 110 * RadK, bd = rk * rk;
            var nq = Near(r.ax, r.ay, rk);                                      // 🗺 격자
            for (Junk d; (d = nq.Next()) != null; )
            {
                if (d.dead || d.fade < 0.6 || d.sig == GateSig) continue;
                double dx = d.x - r.ax, dy = d.y - r.ay, dd = dx * dx + dy * dy;
                if (dd < 144 || dd >= bd) continue; bd = dd; best = d;
            }
            Done(nq);
            if (best == null) return;
            Emit(SwEv.Beam, r.ax, r.ay, 0, 0, null, best.x, best.y);
            Hit(best, Math.Max(1, RoundP(Pow * 0.5)), 0, false);
        }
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
        // 👆 수동 사격 — 누를 때마다 조준점에 한 방 더 (위력 ×1.5 · 0.2초 간격). 무기 발동 · 전탄 게이지도 굴러간다 (09-24 사장님 37번 「클릭에 요소」)
        public void PressFire() { var r = R; if (r == null || r.over) return; r.presses++; r.tapCombo = r.t - r.lastPress <= 0.3 ? Math.Min(10, r.tapCombo + 1) : 0; r.lastPress = r.t; if (r.t - r.lastShot >= 0.12) r.next = 0; }   // 👆 누르는 순간 바로 쏜다 (너무 빠른 연타는 0.12초로 막음)
        public bool MouseHeld;                                                  // 🔥 마우스 왼쪽을 누르고 있나 (자동 조준이어도) — 예열 포신
        public const double SpinT = 2;
        public double SpinMax => 0.3 * Lv("c_spin");
        public double SpinFrac => R == null || Lv("c_spin") <= 0 ? 0 : R.spin / SpinT;
        public bool ManualFire, FireHeld = true;                               // 👆 수동 공격 (설정) · 지금 누르고 있나 — 게임이 매 프레임 넣는다. 봇 · 시험은 자동
        public bool ClickShot(double x, double y)
        {
            var r = R; if (r != null && !r.over && !ManualFire) r.presses++;   // 🖱 손 기록 — 자동 사격 설정에서 누른 것도 센다
            if (r == null || r.over || r.clickCd > 0 || r.fuel <= 0 || ManualFire || Ship == LaserShip) return false;   // 수동 공격일 땐 누르는 게 곧 사격 — 따로 한 방은 없다
            r.clickCd = 0.3; double ox = r.ax, oy = r.ay; r.ax = x; r.ay = y;
            r.fuel = Math.Max(0, r.fuel - ClickFuel);                         // ⛽ 손으로 쏘면 한 방에 더
            clickMul = 1.3; Fire(0); clickMul = 1; Procs();
            r.ax = ox; r.ay = oy;
            return true;
        }
        double clickMul = 1, snipeSaid = -9;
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
        // 📷 10-10 궤도 확장 때 카메라는 넓어진 만큼의 절반만 물러난다 — 테가 화면에서 커져 「넓어졌다」가 보이고, 잔해는 덜 작아진다 (시안 CCmZGdDP3devVa5uT5W4gU)
        public double ViewHalfAt(double widen) => MapLegacy ? Math.Min(7 * Math.Max(1, widen - 0.6), Math.Max(3.8, (Orbits[S.orbit].bo + BoAt(widen)) / 2 * 0.0145)) * 1.1 : Math.Max(3.4, (BoAt(widen) * Tilt + 37) * 0.022);   // 🗺 11-13 띠 위아래가 화면에 딱 차게 — 폭 1 이면 전과 같다(지구 4.72) · 새 게임 3.76 · 지구 끝 11.5 (전: 절반만 물러남 · 상한 7~10.5)   // ◆ 광역 궤도(폭 2.1)면 상한 7 → 10.5 (GPT)
        public double ViewHalf => ViewHalfAt(Widen);   // SweepGame 카메라 크기와 같은 식 (월드 단위, 화면 절반 높이) — 계기판 몫 10% 물림
        public const double TurS = 1.4;                                        // 포구 크기 (시안보다 1.4배 — 09-24 작아 보였다)
        public double MountK => 100 * ViewHalf / 720 * TurS;                   // 시안 1px → 시뮬 px
        public int MountCount(int w) => Mounts[Math.Min(w, Mounts.Length - 1)].Length / 3;
        public void MountPx(int w, int i, out double bx, out double by, out double tx, out double ty)
        {
            var m = Mounts[Math.Min(w, Mounts.Length - 1)]; i %= m.Length / 3; double k = MountK;
            bx = EX + (m[i * 3] - 640) * k; by = EY + ViewHalf * 1.1 * 50 - (720 - m[i * 3 + 1]) * k;   // 화면 아래 가운데 기준으로 TurS배   // 카메라가 0.1 내려가 있다
            double L = m[i * 3 + 2] * k, dx = (R != null ? R.ax : EX) - bx, dy = (R != null ? R.ay : EY) - by, d = Math.Sqrt(dx * dx + dy * dy) + 1e-6;
            tx = bx + dx / d * L; ty = by + dy / d * L;
        }
        public double ShipX { get { MountPx(Weapon, 0, out _, out _, out var x, out _); return x; } }
        public double ShipY { get { MountPx(Weapon, 0, out _, out _, out _, out var y); return y; } }
        void Fire(int w) { switch (w) { case 1: Orbital(); break; case 2: Whip(); break; case 3: Vac(); break; case 4: MineLay(); break; case 5: HoloSpawn(); break; case 6: Cluster(); break; case 7: MagPulse(); break; case 8: Rail(); break; default: Strike(); break; } }
        double Rate(int w) => FireRate[Math.Min(w, FireRate.Length - 1)] * (w == 8 && Lv("w_rail_u") >= 1 ? 0.75 : 1);
        bool pierce;                                                       // 레이저 각성 — 장갑판 한도 무시

        bool spareNow;
        /// <summary>◇ 11-09 예비 포신 — 주 무기 네 발마다 고른 형태 한 발 · 위력 50% (둘째 회사 체감 · GPT B안)</summary>
        void SpareShot()
        {
            spareNow = true; double sv = awkPow; awkPow = sv * 0.2;
            switch (S.spare) { case 2: Harpoon(); break; case 3: Tesla(); break; case 4: MissileFire(); break; case 5: FrostShot(); break; case 6: ClusShot(); break; }
            awkPow = sv; spareNow = false;
        }
        void Strike()
        {
            var r = R;
            if (S.spare >= 2 && !spareNow && Lv("r_spare") > 0 && ++r.spareN % 4 == 0) SpareShot();   // ◇ 예비 포신 (첫 회사 · 안 산 회사는 아무것도 안 바뀜 — 봇 난수 그대로)
            if (Ship == 1) { Scatter(); return; }
            if (Ship == 2) { Harpoon(); return; }
            if (Ship == 3) { Tesla(); return; }
            if (Ship == 4) { MissileFire(); return; }
            if (Ship == 5) { FrostShot(); return; }
            if (Ship == 6) { ClusShot(); return; }
            if (Ship == LaserShip) { LzStrike(); return; }
            if (ClawR <= 0)
            {
                // 범위가 없으면 커서 밑의 하나만
                Junk best = null; double bd = double.MaxValue;
                var nq = Near(r.ax, r.ay, PickR);                               // 🗺 격자
                for (Junk d; (d = nq.Next()) != null; )
                {
                    if (d.dead) continue;
                    double dx = d.x - r.ax, dy = d.y - r.ay, dd = dx * dx + dy * dy, lim = PickR + Rad(d);
                    if (dd < lim * lim && dd < bd) { bd = dd; best = d; }
                }
                Done(nq);
                bool c1 = best != null && Rnd() < Crit;
                if (best != null) { Hit(best, Math.Max(1, RoundP(Pow * (c1 ? CritX : 1))), 0, true); OnHit(1); }
                Emit(SwEv.Strike, r.ax, r.ay, PickR, best != null ? 1 : 0);
                if (c1) Emit(SwEv.Crit, r.ax, r.ay - 20);
                return;
            }
            bool crit = Rnd() < Crit; int dmg = Math.Max(1, RoundP(Pow * (crit ? CritX : 1)));
            AreaHit(ClawR, dmg, crit);
        }
        /// <summary>조준점 반경 안 잔해를 모두 같은 피해로 — 기본 집게 · 산탄선이 같이 쓴다 (11-09 GPT 지적 · 맞는 중 생긴 파편도 list.Count 로 이어서 센다)</summary>
        void AreaHit(double R0, int dmg, bool crit)
        {
            var r = R; bool hit = false;
            var nq = Near(r.ax, r.ay, R0);                                      // 🗺 격자 — 맞는 중 생긴 파편도 이어서 (전과 같게)
            for (Junk d; (d = nq.Next()) != null; )
            {
                if (d.dead) continue;
                double dx = d.x - r.ax, dy = d.y - r.ay;
                if (dx * dx + dy * dy > (R0 + Rad(d)) * (R0 + Rad(d))) continue;
                hit = true; Hit(d, dmg, 0, true);
            }
            Done(nq);
            Emit(SwEv.Strike, r.ax, r.ay, R0, hit ? 1 : 0);
            if (hit && crit) Emit(SwEv.Crit, r.ax, r.ay - R0 - 8);
            if (hit) OnHit(1);
        }
        /// <summary>🚀 산탄선 — 처음부터 넓게, 가까울수록 세다 (09-26)</summary>
        void Scatter()
        {
            var r = R;
            double R0 = ScatterR, dx0 = r.ax - ShipX, dy0 = r.ay - ShipY, near = Math.Max(0.6, Math.Min(1.3, 1.4 - Math.Sqrt(dx0 * dx0 + dy0 * dy0) / 560));
            bool crit = Rnd() < Crit; int dmg = Math.Max(1, RoundP(Pow * 0.7 * near * (crit ? CritX : 1)));
            AreaHit(R0, dmg, crit);
        }
        /// <summary>🚀 작살선 — 10-18 사장님 「욘두 화살처럼」: 조준점 가까운 잔해부터 맞히고, 가까운 다음 잔해로 꺾여 이어 튄다. 튈 때마다 피해 ×0.8 · 다 튀면 배로 돌아온다 (예전 09-26 은 조준 방향 한 줄 관통)</summary>
        public static double HarpoonHopBase = 150, HarpoonExtraN = 0, HarpoonPerLv = 1, HarpoonPerPlanet = 1;   // 11-10 사장님 「주포 형태 초반에 너무 셈」 · GPT — 작살은 후반도 주포만의 2.7~3.7배로 혼자 셈: 범위 단계당 튀는 수 2 → 1
        public double HarpoonHop => (HarpoonHopBase + 15 * Lv("c_rad")) * (1 + Part("rad")) * (1 + 0.04 * Up(2)) * RadK;   // 🗺 맵 √배   // 다음 표적까지 튀는 반경
        public double HarpoonGrab => HarpoonHop;                                // 조준점에서 첫 표적을 찾는 반경 (+ 잔해 크기) — 찾아가는 화살이라 튀는 반경과 같게
        public int HarpoonN => 3 + (int)HarpoonExtraN + (int)(HarpoonPerLv * Lv("c_rad")) + (int)(HarpoonPerPlanet * Rank);   // 🏹 튀는 횟수 — 칸 단계 · 먼 행성일수록 늘어난다 (10-18 사장님 「반경보다 횟수」)                                    // 한 번에 맞히는 수 (관문에 닿으면 거기서 끝)
        public static double HarpoonDecay = 0.86, HarpoonFirst = 1.6;   // 11-15 사장님 「작살은 좀 너프」 0.9 · 1.8 → 0.86 · 1.6 (튈수록 더 약하게 · 첫 방도 조금) · 봇 형태 비교 작살 123분 = 미사일 125 · 서리 129 와 비슷했지만 손 조준에선 더 셈   // 11-10 첫 방 2.5 → 1.8 (GPT)            // 튈 때마다 남는 피해 · 첫 방 배수 (10-18 사장님 「작살은 첫 1방이 매우 강해야 메리트」)
        public readonly List<double> HarpoonPath = new List<double>();
        public readonly List<double[]> HarpoonLog = new List<double[]>();   // 그림용 — 쏜 차례대로 경로 (한 프레임 여러 발 · 작살 폭우)
        public static long DbgHarpShot, DbgHarpHit, DbgHarpMiss, DbgRest, DbgFire;               // 📊 봇 진단 — 쏜 수 · 맞힌 수 · 빗나감          // 그림용 — 배 · 맞힌 자리들 (x, y 차례로). 쏠 때마다 새로
        /// <summary>작살이 고를 표적 점수 — 가까울수록 · 비쌀수록 · 깎였을수록 (가장 가까운 것만 고르면 흔한 작은 파편만 맞히고, 단단한 금고엔 피해를 흩뿌렸다 · 봇 10-18)</summary>
        public static double HarpoonBoomK = 4;                                    // 폭발 탱크 · 기폭 장치 점수 배수 — 연쇄 폭발(휩쓸린 것 값 ×2)을 일으켜야 예전 한 줄 관통만큼 번다 (봇 10-18)
        double HarpoonScore(Junk d, double dist) => Math.Sqrt(Types[d.k].val) / (1 + dist / 60) * (1 + 3.0 * (1 - (double)d.hp / Math.Max(1, d.max))) * (d.k == Tank || d.att == Att.Det || d.k == Fuel || d.att == Att.FuelPod ? HarpoonBoomK : 1);   // 폭발물 · 연료는 먼저
        void Harpoon()
        {
            var r = R;
            double sx = ShipX, sy = ShipY;
            HarpoonPath.Clear(); HarpoonPath.Add(sx); HarpoonPath.Add(sy);
            Junk cur = null; double bd = 0;
            {   // 🎯 10-18 사장님 「위에 연료선 이런 걸 못 먹네」 — 커서 바로 아래 잔해는 값과 상관없이 첫 방 (겨눈 걸 맞힌다)
                Junk under = null; double ud = double.MaxValue;
                var uq = Near(r.ax, r.ay, 12);                                  // 🗺 격자
                for (Junk d; (d = uq.Next()) != null; )
                {
                    if (d.dead || (d.sig == GateSig && !GateReady)) continue;
                    double dx = d.x - r.ax, dy = d.y - r.ay, dd = Math.Sqrt(dx * dx + dy * dy);
                    if (dd <= Rad(d) + 12 && dd < ud) { ud = dd; under = d; }
                }
                Done(uq);
                cur = under;
            }
            var gq = cur == null ? Near(r.ax, r.ay, HarpoonGrab) : null;      // 🗺 격자
            if (gq != null) for (Junk d; (d = gq.Next()) != null; )
            {
                if (d.dead) continue;
                double dx = d.x - r.ax, dy = d.y - r.ay, dd = Math.Sqrt(dx * dx + dy * dy), gr = HarpoonGrab + Rad(d);
                if (d.sig == GateSig) { if (GateReady && dd <= gr) { cur = d; break; } continue; }   // 🛰 깰 수 있는 관문이 근처면 먼저 들른다 (세지 않음 — 예전 한 줄 관통도 관문을 덤으로 쳤다) · 방어막 관문은 건너뛴다
                if (dd > gr) continue;
                double sc = HarpoonScore(d, Math.Max(0, dd - Rad(d)));   // 🎯 찾아가는 화살 — 조준점 근처에서 가깝고 · 비싸고 · 깎인 것
                if (sc > bd) { bd = sc; cur = d; }
            }
            if (gq != null) Done(gq);
            var hits = new List<Junk>();
            bool crit = Rnd() < Crit;
            double hop = HarpoonHop, dec = 1 - (1 - HarpoonDecay) * Math.Max(0, 1 - 0.25 * FLv('b')); int keep = FLv('a') + (int)GearCurrentLine("chain");
            int n = 0;                                                          // 관문은 세지 않는다 (예전 한 줄 관통과 같게)
            while (cur != null && hits.Count < HarpoonN + 2)
            {
                bool gate = cur.sig == GateSig, ice = cur.frz > 0;   // 🔗 11-09 맞물림 — 언 잔해는 꺾이는 기점: 튀는 수 · 감쇠를 안 씀 (GPT 규칙 2)
                Hit(cur, Math.Max(1, RoundP(Pow * (hits.Count == 0 ? HarpoonFirst : gate ? 1 : Math.Pow(dec, Math.Max(0, n - keep))) * (crit ? CritX : 1))), 0, true);   // 🎯 첫 방은 세게 · 튈수록 약하게 · 🛰 관문은 늘 제 위력
                hits.Add(cur); HarpoonPath.Add(cur.x); HarpoonPath.Add(cur.y);
                if (!gate && !ice) n++;
                if (n >= HarpoonN) break;
                Junk nx = null; double ns = 0;
                var hq = Near(cur.x, cur.y, hop);                               // 🗺 격자
                for (Junk d; (d = hq.Next()) != null; )
                {
                    if (d.dead || hits.Contains(d) || d.sig == GateSig) continue;   // 튀는 대상에 관문은 없다
                    double dx = d.x - cur.x, dy = d.y - cur.y, dd = Math.Sqrt(dx * dx + dy * dy);
                    if (dd > hop) continue;
                    double sc = HarpoonScore(d, dd);       // 🎯 가까울수록 · 비쌀수록 — 가장 가까운 것만 고르면 흔한 작은 파편만 맞혔다 (봇: 큰 잔해 3656 → 1)
                    if (sc > ns) { ns = sc; nx = d; }
                }
                Done(hq);
                cur = nx;
            }
            for (int q = 0; q < FLv('c') && hits.Count > 0 && !hits[0].dead; q++) { Hit(hits[0], Math.Max(1, RoundP(Pow * 1.2)), 0, true); HarpoonPath.Add(hits[0].x); HarpoonPath.Add(hits[0].y); }   // 🔫 귀환 작살
            DbgHarpShot++; DbgHarpHit += hits.Count; if (hits.Count == 0) DbgHarpMiss++;
            if (hits.Count == 0) { HarpoonPath.Add(r.ax); HarpoonPath.Add(r.ay); }   // 빗나감 — 조준점까지 갔다 돌아온다
            int lp = HarpoonPath.Count - 2;
            if (HarpoonLog.Count >= 32) HarpoonLog.RemoveAt(0);
            HarpoonLog.Add(HarpoonPath.ToArray());
            Emit(SwEv.Strike, r.ax, r.ay, hits.Count, hits.Count > 0 ? 1 : 0, null, HarpoonPath[lp], HarpoonPath[lp + 1]);
            if (hits.Count > 0 && crit) Emit(SwEv.Crit, hits[0].x, hits[0].y - 20);
            if (hits.Count > 0) OnHit(1);
        }
        /// <summary>🚀 전격선 — 전기 구체를 던진다: 날아가며 번개로 지지고, 닿으면 머물다 터진다 (09-27)</summary>
        public const double TeslaGap = 0.9, OrbSpeed = 520, OrbHover = 0.5, ZapEvery = 0.15, ZapK = 0.2, BurstK = 1.0;
        public static double OrbGateK = 1.5;   // ⚡ 11-15 전기 구체가 관문에 넣는 피해 배수 — 번개가 여럿을 나눠 치는 무기라 관문 하나엔 약해 소행성대 · 유로파 관문에서 칸을 다 사고도 막혔다 (봇 완주 7/10 · 205분)
        public double ZapR => (70 + 10 * Lv("c_rad")) * (1 + Part("rad")) * (1 + 0.04 * Up(2)) * RadK;
        public int ZapN => 2 + Lv("c_rad") / 3 + (FamT(FamShock) >= 2 ? 1 : 0) + (Ship == 3 ? FLv('a') + (int)GearCurrentLine("chain") : 0);
        public double BurstR => (55 + 8 * Lv("c_rad")) * (1 + Part("rad")) * (1 + 0.04 * Up(2)) * RadK;
        void Tesla()
        {
            var r = R;
            double sx = ShipX, sy = ShipY, dx = r.ax - sx, dy = r.ay - sy, len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1) return;
            r.orbs.Add(new Orb { spare = spareNow, x = sx, y = sy, tx = r.ax, ty = r.ay, vx = dx / len * OrbSpeed, vy = dy / len * OrbSpeed, zap = 0.05, mul = clickMul * awkPow });   // 10-31 mul = 쏠 때의 숨 고르기 · 클릭 배수 (맞을 땐 clickMul 이 이미 1)
            Emit(SwEv.Strike, r.ax, r.ay, 0, 1);
        }
        /// <summary>🚀 미사일선 — 조준점 둘레 잔해를 골라 쫓는 작은 미사일 (09-27)</summary>
        // 🚀 10-10 사장님 「유도 미사일만의 특성」 → A 일제 사격: 한 번에 여러 발이 퍼져 조준점 둘레의 서로 다른 잔해를 하나씩 (간격은 길게)
        public static double MissileGap = 1.0, MissileK = 0.8, MissileSpeed = 620; public static int MissileBase = 4;   // 10-19 사장님 소감 11 「미사일선 약하고 연료가 빨리 닳음」 0.7 → 0.8 · 3 → 4발 · 쏠 때 연료 −25% |   // 10-10 사장님 「처음부터 개수가 많아 셈 — 범위 찍으면 늘게」: 6 + 범위/2 → 3 + 범위 (봇: 1대 2장 · 2대 5장 · 3대 11장)
        public double LockR => (160 + 10 * Lv("c_rad")) * (1 + Part("rad")) * (1 + 0.04 * Up(2)) * RadK;
        public int MissileN => MissileBase + Lv("c_rad") + (Ship == 4 ? FLv('a') + (int)GearCurrentLine("shots") : 0);
        // 🎯 10-10 사장님 「자동으로 잡으니 우선순위를 잘」 — 과녁 고르는 순서
        //   ① 조준점 가까이 관문(방어막 풀림) — 한 번에 절반까지  ② 금고 · 연료통(값진 것)  ③ 보통 잔해  ④ 장갑(미사일은 1씩만 박힌다) — 같은 급이면 조준점에 가까운 것
        //   한 잔해엔 부술 만큼만 — 날아가는 미사일이 이미 맡은 피해를 빼고, 남은 체력 ÷ 한 발 피해 만큼만 보낸다. 다 맡겨도 남으면 앞에서부터 한 발씩 더.
        int MisDmg(Junk d) => d.att == Att.Armor && !pierce && Part("pierce") <= 0 ? 1 : Math.Max(1, RoundP(Pow * MissileK));
        int MisRank(Junk d) => d.sig == GateSig ? 0 : d.att == Att.Armor && !pierce && Part("pierce") <= 0 ? 3 : d.k == Vault || d.k == Fuel ? 1 : 2;
        int MisIncoming(Junk d) { int n = 0; foreach (var m in R.missiles) if (m.tg == d) n++; return n * MisDmg(d); }
        Junk LockOn(double x, double y, double rad)
        {
            Junk best = null; double bs = double.MaxValue;
            var nq = Near(x, y, rad);                                           // 🗺 격자
            for (Junk d; (d = nq.Next()) != null; )
            {
                if (d.dead || d.sig == GateSig && !GateReady) continue;
                double ex = d.x - x, ey = d.y - y, dd = ex * ex + ey * ey; if (dd >= rad * rad) continue;
                double sc = dd + (MisIncoming(d) >= d.hp ? 1e9 : 0) + MisRank(d) * 40 * 40;   // 이미 맡은 것은 뒤로 · 값진 게 조금 멀어도 먼저
                if (sc < bs) { bs = sc; best = d; }
            }
            Done(nq);
            return best;
        }
        public static long DbgMisF, DbgMisH, DbgMisCall;
        void MissileFire()
        {
            var r = R; DbgMisCall++;
            var c = new List<(int rank, double dd, Junk d)>(); double rad = LockR;
            var nq = Near(r.ax, r.ay, rad);                                     // 🗺 격자
            for (Junk d; (d = nq.Next()) != null; )
            {
                if (d.dead || d.sig == GateSig && !GateReady) continue;
                double ex = d.x - r.ax, ey = d.y - r.ay, dd = ex * ex + ey * ey; if (dd >= rad * rad) continue;
                int rk = MisRank(d); if (rk == 0 && dd >= 90 * 90) rk = 2;              // 관문은 조준점 가까이일 때만 먼저
                c.Add((rk, dd, d));
            }
            Done(nq);
            c.Sort((a, b) => a.rank != b.rank ? a.rank.CompareTo(b.rank) : a.dd.CompareTo(b.dd));
            int n = MissileN; var pick = new List<Junk>();
            foreach (var q in c)
            {
                if (pick.Count >= n) break;
                int need = q.d.hp - MisIncoming(q.d); if (need <= 0) continue;
                int want = (need + MisDmg(q.d) - 1) / MisDmg(q.d);
                if (q.d.sig == GateSig) want = Math.Min(want, (n + 1) / 2);
                for (int w = 0; w < want && pick.Count < n; w++) pick.Add(q.d);
            }
            for (int w = 0; pick.Count < n && c.Count > 0; w++) pick.Add(c[w % c.Count].d);   // 다 맡기고도 남으면 앞에서부터 한 발씩 더
            for (int k = 0; k < pick.Count; k++)
            {
                double sp = (k - (n - 1) / 2.0) / Math.Max(1, n - 1);              // 부채꼴로 퍼져 나간다
                DbgMisF++; r.missiles.Add(new Missile { spare = spareNow, x = ShipX, y = ShipY, vx = sp * 520 + Rnd(-40, 40), vy = -300 + Math.Abs(sp) * 80, tg = pick[k], life = 3, mul = clickMul * awkPow });
            }
            Emit(SwEv.Strike, r.ax, r.ay, 0, pick.Count > 0 ? 1 : 0);
        }
        void MissileTick(double dt)
        {
            var r = R;
            for (int i = r.missiles.Count - 1; i >= 0; i--)
            {
                var m = r.missiles[i]; m.life -= dt; m.age += dt; spareNow = m.spare;   // ◇ 예비 포신 미사일은 맞을 때도 그 형태 기준 (GPT)
                if (m.tg == null || m.tg.dead) m.tg = LockOn(m.x, m.y, 160 * RadK);                 // 과녁이 먼저 부서지면 가까운 걸로
                if (m.tg == null || m.life <= 0) { r.missiles.RemoveAt(i); continue; }
                double dx = m.tg.x - m.x, dy = m.tg.y - m.y, L = Math.Sqrt(dx * dx + dy * dy) + 1e-6;
                if (L < 12 + Rad(m.tg) * 0.6)
                {
                    bool crit = Rnd() < Crit;
                    double fk = (1 + 0.15 * FLv('b')) * (m.tg.sig == GateSig ? 1 + 0.3 * FLv('b') : 1);   // 🔫 관통 탄두
                    DbgMisH++; Hit(m.tg, Math.Max(1, RoundP(Pow * MissileK * m.mul * fk * (crit ? CritX : 1))), 0, true);
                    if (FLv('c') > 0) r.pend.Add(new Blast { x = m.x, y = m.y, t = 0.25, R = 16 + 6 * FLv('c'), dk = 0.25 * FLv('c') * m.mul });   // 🔫 후속 탄두
                    Emit(SwEv.Ring, m.x, m.y, 14, 4);
                    if (crit) Emit(SwEv.Crit, m.x, m.y - 16);
                    OnHit(0.25);
                    r.missiles.RemoveAt(i); continue;
                }
                double wx = dx / L * MissileSpeed, wy = dy / L * MissileSpeed;       // 과녁 쪽으로 방향을 부드럽게 튼다 — 가속만 주면 과녁 둘레를 빙빙 돌다 수명이 끝났다 (22%만 맞음)
                if (L < 70) { m.vx = wx; m.vy = wy; }
                else { double k = m.age < 0.16 ? 0 : 1 - Math.Exp(-7 * dt);   // 10-10 처음 잠깐은 곧게 — 부채꼴로 퍼지는 게 보이게
                       m.vx += (wx - m.vx) * k; m.vy += (wy - m.vy) * k; }
                m.x += m.vx * dt; m.y += m.vy * dt;
            }
            spareNow = false;
        }
        void OrbTick(double dt)
        {
            var r = R;
            for (int i = r.orbs.Count - 1; i >= 0; i--)
            {
                var o = r.orbs[i]; spareNow = o.spare;   // ◇ 예비 포신 구체는 맞을 때도 그 형태 기준 (GPT)
                if (!o.there)
                {
                    double ddx = o.tx - o.x, ddy = o.ty - o.y, rem = Math.Sqrt(ddx * ddx + ddy * ddy), step = OrbSpeed * dt;
                    if (rem <= step) { o.x = o.tx; o.y = o.ty; o.there = true; } else { o.x += o.vx * dt; o.y += o.vy * dt; }
                }
                else o.t += dt;
                o.zap -= dt;
                if (o.zap <= 0)
                {   // ⚡ 가까운 잔해 몇 개에 번개
                    o.zap = ZapEvery; double zr = ZapR;
                    var near = new List<(double dd, Junk d)>();
                    { var nq = Near(o.x, o.y, zr); for (Junk d; (d = nq.Next()) != null; ) { if (d.dead) continue; double ex = d.x - o.x, ey = d.y - o.y, dd = ex * ex + ey * ey, lim = zr + Rad(d); if (dd < lim * lim) near.Add((dd, d)); } Done(nq); }   // 🗺 격자
                    near.Sort((a, b) => a.dd.CompareTo(b.dd));
                    for (int k = 0; k < Math.Min(ZapN, near.Count); k++)
                    {
                        var d = near[k].d; bool crit = Rnd() < Crit;
                        Emit(SwEv.Bolt, o.x, o.y, 0, crit ? 1 : 0, null, d.x, d.y);
                        boltNow = true; Hit(d, Math.Max(1, RoundP(Pow * ZapK * o.mul * (1 + 0.2 * FLv('b') * (near.Count <= 2 ? 2 : 1)) * (crit ? CritX : 1) * (d.sig == GateSig ? OrbGateK : 1))), 0, true); boltNow = false;   // 🔫 집중 방전 · 🔗 언 잔해를 깨면 산산조각
                    }
                    if (near.Count > 0) OnHit(0.3);
                }
                if (o.there && o.t >= OrbHover + 0.25 * FLv('a'))   // 🔫 잔류 전하
                {   // 💥 펑
                    double br = BurstR; bool crit = Rnd() < Crit;
                    { var nq = Near(o.x, o.y, br); int jn = nq.list.Count; for (Junk d; (d = nq.NextUpTo(jn)) != null; ) { if (d.dead) continue; double ex = d.x - o.x, ey = d.y - o.y, lim = br + Rad(d); if (ex * ex + ey * ey < lim * lim) Hit(d, Math.Max(1, RoundP(Pow * BurstK * o.mul * (crit ? CritX : 1) * (d.sig == GateSig ? OrbGateK : 1))), 0, true); } Done(nq); }   // 🗺 격자 (전: ToArray 로 그 순간 것만)
                    Emit(SwEv.Ring, o.x, o.y, br, 3);
                    if (FLv('c') > 0) r.pend.Add(new Blast { x = o.x, y = o.y, t = 0.35, R = br * 0.8 / RadK, dk = 0.4 * FLv('c') * o.mul });   // 🔫 연쇄 폭발
                    r.orbs.RemoveAt(i);
                }
            }
            spareNow = false;
        }
        void HoleRoll() { if (Rnd() < HoleChance * (KnotAim || EarlyAim ? 8 : 1)) OpenHole(); }   // 🪐 오르트 매듭을 겨누고 있으면 블랙홀이 잘 열린다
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
            if (r.holding || r.holeCd > 0 || r.fuel <= 0 || (!BombsOn && !r.clean)) return;
            r.holding = true; r.holdT = 0; r.hx = r.ax; r.hy = r.ay; r.shots++;   // Release 가 하나 뺀다   // 🌀 11-15 2차 — 열릴 때 연쇄를 지우지 않는다 (전: r.chain = 0 · 연쇄 값 ×2 까지가 블랙홀마다 날아가 블랙홀을 자주 열수록 벌이가 줄었다 · 봇 bal 20 123 → 152분)
            if (!KnotAim && !EarlyAim && !r.clean) HoleSpot(r);   // 🌀 11-15 2차 — 조준점 둘레에서 잔해가 가장 빽빽한 곳 (오르트 매듭 · 첫 블랙홀 안내는 조준점 그대로)
            Emit(SwEv.SkillReady, r.hx, r.hy, 1);
        }
        readonly List<Junk> spotCand = new List<Junk>();
        public static double HoleSpotR = 1.4;   // 🌀 11-15 2차 — 조준점에서 끌어당김 반경 × 이만큼 안에서 고른다
        /// <summary>🌀 11-15 2차 사장님 「블랙홀 아쉬움」 — 조준점은 주포 · 포격이 이미 쓸고 있어 끌려오던 잔해가 도중에 다 부서졌다 (한 번에 2.7개 · 잔해 몫 0.4%) → 둘레에서 가장 빽빽한 곳에 연다</summary>
        void HoleSpot(SweepRun r)
        {
            double pr = PullR; DenseSpot(r.ax, r.ay, pr * HoleSpotR, pr * 0.45, 12, out r.hx, out r.hy);
        }
        /// <summary>🎯 11-15 2차 — (x0, y0) 에서 lim 안 잔해 몇 개를 뽑아 둘레 cr 안에 잔해가 가장 많은 자리 (없으면 그 자리). 블랙홀 · 기뢰 · 홀로 포대가 이미 쓸린 조준점 대신 빽빽한 곳에</summary>
        void DenseSpot(double x0, double y0, double lim, double cr, int tries, out double bx, out double by)
        {
            var r = R; bx = x0; by = y0; if (r.junk.Count == 0) return;
            spotCand.Clear();
            { var cq = Near(x0, y0, lim); for (Junk d; (d = cq.Next()) != null; ) { if (d.dead || d.sig >= GateSig || d.fade < 0.6) continue; double ex = d.x - x0, ey = d.y - y0; if (ex * ex + ey * ey <= lim * lim) spotCand.Add(d); } Done(cq); }   // 조준점 둘레 후보만
            int bestN = -1;
            for (int t = 0; t < tries && spotCand.Count > 0; t++)
            {
                var q = spotCand[rng.Next(spotCand.Count)];
                int c = 0; var nq = Near(q.x, q.y, cr); for (Junk d; (d = nq.Next()) != null; ) { if (d.dead || d.sig >= GateSig) continue; double dx = d.x - q.x, dy = d.y - q.y; if (dx * dx + dy * dy < cr * cr) c++; } Done(nq);
                if (c > bestN) { bestN = c; bx = q.x; by = q.y; }
            }
        }

        readonly List<(double x, double y)> shardQ = new List<(double x, double y)>();
        public static double VolleyGateK = 0.35;                                // 전탄 발사 중 관문이 받는 피해 배수
        public static long DbgHits, DbgOneShot, DbgKills;                      // 📊 봇 진단 (tools/pacing econ) — 맞은 수 · 한 방 · 부서진 수
        bool boltNow;                                                          // 🔗 지금 맞히는 것이 전기 구체 번개
        void Hit(Junk d, int dmg, int src, bool spread)
        {
            if (d.dead) return;
            if (d.att == Att.Armor && src == 0 && !pierce && Part("pierce") <= 0) dmg = Math.Min(dmg, 1);   // 🔩 장갑 관통탄
            if (d.frz > 0) dmg = (int)Math.Min(DmgCap, Math.Round(dmg * FrzMul));      // 언 것은 두 배 · 뒤의 정조준 ×2 까지 int 안
            if (src == 0 && R != null && d.sig != GateSig)
            {
                double ax = d.x - R.ax, ay = d.y - R.ay, dd = ax * ax + ay * ay, rr = Rad(d) + 6;
                if (Part("snipe") > 0 && dd <= rr * rr) { dmg *= 2; if (R.t - snipeSaid > 0.6) { snipeSaid = R.t; Emit(SwEv.Pop, d.x, d.y - 16, 0, 4, Loc.T("정조준!")); } }                                 // 🔭 저격 조준기 — 한가운데
                if (dmgCat <= 0 && d.frz <= 0 && d.hp > dmg)   // ❄ 11-05 빙결 부품 (이번 방에 안 부서질 것만) — 배의 기본 공격만 · 이미 언 건 다시 안 얼림 · 최대 30% · 레이저선은 0.1초마다 맞혀 ¼
                { double ch = Math.Min(0.3, Part("chill")) * (Ship == LaserShip ? 0.25 : 1); if (ch > 0 && Rnd() < ch) { d.frz = 1.2; Emit(SwEv.Shatter, d.x, d.y, 0, 1); } }
                if (HasWeak(d)) { WeakPt(d, out double wx, out double wy); double ex = wx - R.ax, ey = wy - R.ay; if (ex * ex + ey * ey <= 10 * 10) { dmg = Math.Max(dmg, d.hp); Emit(SwEv.Pop, d.x, d.y - 18, 0, 4, Loc.T("약점!")); } }   // 🎯 약점 탐지기
            }
            if (src == 0 && R != null && MainChosen && !(d.sig == GateSig && !GateReady)) dmg = MainHitMod(d, dmg);
            dmg = MarkDmg(d, dmg);                                              // 🖱 11-13 표식 대상 ×MarkK
            if (R != null && (src == 0 && R.mainBoostT > 0 || R.volleyT > 0 && R.volleyBoost)) dmg = Math.Max(1, (int)Math.Round(dmg * (src == 0 && R.mainBoostT > 0 ? CalBoost : 1) * (R.volleyT > 0 && R.volleyBoost ? RevBoost : 1)));   // 🪐 성간 교정 · 태양권 반전 전탄   // 🔫 관문 공략 · 각성 충전 (주포 특화 형태)
            if (d.sig == GateSig && !GateReady) { if (Rnd() < 0.08) Emit(SwEv.Pop, d.x, d.y - 30, 0, 4, Loc.T("방어막 · 할부 1차 납부 뒤")); return; }   // 🛡 방어막
            if (d.sig == GateSig) { dmg = Math.Max(1, (int)Math.Round(dmg * SkCareGateK)); /* 🪨 11-15 정비 칸 늘어난 몫은 관문엔 빼기 */ if (src != 0) dmg = Math.Max(1, dmg / 6); if (GateBoost) dmg = Math.Max(1, (int)Math.Round(dmg * 1.5)); if (GatePatK != 1) dmg = Math.Max(1, (int)Math.Round(dmg * GatePatK));   /* 11-07 사장님 「보조 무기로 관문 깨기가 너무 쉬움」 — 1/3 → 1/6 (임시) */ if (R.volleyT > 0) dmg = Math.Max(1, (int)Math.Round(dmg * VolleyGateK));   /* 10-17 사장님 「전탄 발사 생기는 순간 보스 깨기가 정말 쉬워져」 */ if (Up(9) > 0) dmg = Math.Max(1, (int)Math.Round(dmg * (1 + 0.10 * Up(9)))); GateHit(d); }   // 🛰 연쇄 · 드론 · 폭발은 조금만
            if (d.sig != GateSig) R.dmgDone += Math.Min(dmg, Math.Max(0, d.hp));
            tallyGate = d.sig == GateSig; Tally(Math.Min(dmg, Math.Max(0, d.hp)), src);
            StopAdd(d, dmg);                                                    // ⏸ 11-18 시간 정지장 — 거품 안 피해 일부를 모음
            bool fresh = d.hp >= d.max; d.hp -= dmg; d.hit = 0.12; DbgHits++; if (fresh && d.hp <= 0) DbgOneShot++;   // 📊 봇 진단 — 단단함
            TraitOnHit(d);                                                      // 🪐 광맥 소행성
            if (d.att == Att.Ice && d.hp <= d.max - 2)
            {
                d.att = Att.None;
                for (int i = 0; i < 4; i++) SpawnFree(Chip, d.x, d.y, Rnd(-90, 90), Rnd(-90, 90), 1.2);
                Emit(SwEv.Shatter, d.x, d.y);
            }
            if (spread && d.att == Att.Cable)
                foreach (var l in new[] { d.link1, d.link2 }) if (l != null && !l.dead) Hit(l, Math.Max(1, dmg / 2), src, false);
            if (d.hp <= 0) { Kill(d, src, 1); if (src == 0 && MainChosen) { MainKill(); MgKill(d); } }   // 🔫 잔열 회수 · 각성 충전
        }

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

        public static double HoleBlastR = 90, HoleBlastK = 2; bool holeBlast;   // 🌀 11-15 2차 블랙홀이 터질 때 폭발 — 반경 60 → 90 · 피해 ×2 (폭발당 11개 · 잔해 몫 0.5%)
        public static double WeapBlastK = 4;   // 💣 11-15 기뢰 · 자석 폭발 피해 배수 — 폭발 한 번이 연쇄 폭발의 1/20 (봇 잔해 몫 0.5% · 0%) 이라 「찍어도 모름」
        public static readonly long[] DbgBlastN = new long[DmgCatN], DbgBlastHit = new long[DmgCatN]; public static long DbgMineLay, DbgMineDrop; public static readonly double[] DbgBlastD = new double[DmgCatN];
        void DoBlast(double x, double y, double Rb, bool chainable = true)
        {
            Rb *= RadK;                                                         // 🗺 11-13 맵 √배 — 폭발 R 은 기본 값으로 넣는다 (탱크 · 기뢰 · 블랙홀 · 연쇄 …)
            Emit(SwEv.Blast, x, y, Rb, redBlast ? 2 : 0);                    // k 2 = 빨간 폭발 — 그림 하나로
            int bd = BlastDmg; if (blastW && (dmgCat == 4 || dmgCat == 7)) bd = (int)Math.Min(DmgCap, (double)bd * WeapBlastK); if (holeBlast) bd = (int)Math.Min(DmgCap, (double)bd * HoleBlastK); if (dmgCat >= 0 && dmgCat < DbgBlastN.Length) { DbgBlastN[dmgCat]++; DbgBlastD[dmgCat] += bd; }   // 📊 봇 진단 — 폭발 수 · 한 번 피해
            var nq = Near(x, y, Rb);                                            // 🗺 격자 — 잔해 1000개 · 폭발 수십 개/틱
            for (Junk d; (d = nq.Next()) != null; )
            {
                if (d.dead || d.fade < 0.35) continue;              // 막 스며든 것은 아직 안 맞는다
                double dx = d.x - x, dy = d.y - y, rr = Rb + Rad(d);
                if (dx * dx + dy * dy > rr * rr) continue;
                if (d.sig == GateSig && !GateReady) continue;                        // 🛡 방어막
                if (dmgCat >= 0 && dmgCat < DmgCatN) DbgBlastHit[dmgCat]++;   // 📊 11-15 폭발 한 번에 맞은 수
                if (Types[d.k].big) { tallyGate = d.sig == GateSig; int bh = d.sig == GateSig && GateBoost ? 5 : 3; if (d.sig == GateSig && GatePatK != 1) bh = Math.Max(1, (int)Math.Round(bh * GatePatK)); Tally(Math.Min(bh, Math.Max(0, d.hp)), 2); d.hp -= bh; d.hit = 0.15; if (d.hp <= 0) Kill(d, 2, 1); }   // 🪐 대적점 · 돌풍 중 관문은 폭발도 ×1.5 (3 → 5)
                else { Tally(Math.Min(bd, Math.Max(0, d.hp)), 2); StopAdd(d, bd); d.hp -= bd; d.hit = 0.15; if (d.hp <= 0) Kill(d, 2, 1); }
            }
            Done(nq);
        }

        // ───────────────────────── 🗺 11-13 공간 격자 — 잔해 1000개에서 폭발 · 드론 · 작살 · 기뢰가 둘레 칸만 본다
        //    틱마다 처음 물을 때 한 번 만든다(64px 칸 · 목록 번호를 칸마다 엮음). 만든 뒤 목록 뒤에 붙은 것(파편 · 스며든 것)은 꼬리로 같이 돈다.
        //    목록에서 지운 게 생기면(틱 끝 RemoveAll) 다시 만든다. 그 틱 안에서 조금 움직인 것은 여유(40px)로 덮는다 · 아주 큰 것(관문 · 큰 특성 잔해)은 늘 후보
        const double GCell = 64;
        double gT = -1, gX0, gY0; SweepRun gR; int gN, gW, gH; Junk gLast;
        int[] gHead = new int[0], gNext = new int[0];
        readonly List<Junk> gBig = new List<Junk>();
        sealed class NearQ
        {
            public readonly List<Junk> buf = new List<Junk>(64); public List<Junk> list; public int i, tail;
            public Junk Next() { if (i < buf.Count) return buf[i++]; int k = tail + (i++ - buf.Count); return k < list.Count ? list[k] : null; }
            public Junk NextUpTo(int end) { if (i < buf.Count) return buf[i++]; int k = tail + (i++ - buf.Count); return k < list.Count && k < end ? list[k] : null; }   // 물은 순간까지 붙은 것만 (전: jn = 처음 수)
        }
        readonly Stack<NearQ> nearPool = new Stack<NearQ>();
        public static long DbgGridBuild, DbgGridQ, DbgGridCand;                 // 📊 봇 진단 — 격자 만든 수 · 물은 수 · 후보 수
        public static bool GridOff = Environment.GetEnvironmentVariable("SWEEP_GRID_OFF") == "1";   // 🔧 시험용 — 켜면 격자 없이 전부 (봇 비교)
        void GridEnsure()
        {
            var r = R; var list = r.junk;
            if (gR == r && gT == r.t && list.Count >= gN && (gN == 0 || list[gN - 1] == gLast)) return;
            DbgGridBuild++;
            gR = r; gT = r.t; gN = list.Count; gLast = gN > 0 ? list[gN - 1] : null;
            double ext = Bo + 260; gX0 = EX - ext; gY0 = EY - ext; gW = Math.Max(1, (int)(2 * ext / GCell) + 1); gH = gW;
            int cells = gW * gH; if (gHead.Length < cells) gHead = new int[cells];
            for (int c = 0; c < cells; c++) gHead[c] = -1;
            if (gNext.Length < gN) gNext = new int[gN * 2];
            gBig.Clear(); double bigR = 40 * JunkK;
            for (int i = 0; i < gN; i++)
            {
                var d = list[i]; if (d.dead) continue;
                if (Rad(d) > bigR) { gBig.Add(d); continue; }
                int c = GCy(d.y) * gW + GCx(d.x); gNext[i] = gHead[c]; gHead[c] = i;
            }
        }
        int GCx(double x) => Math.Max(0, Math.Min(gW - 1, (int)((x - gX0) / GCell)));
        int GCy(double y) => Math.Max(0, Math.Min(gH - 1, (int)((y - gY0) / GCell)));
        /// <summary>(x, y) 둘레 rad (+ 잔해 크기 · 움직인 여유) 안에 있을 수 있는 잔해 — 거리는 부르는 쪽이 다시 잰다. 다 쓰면 Done</summary>
        NearQ Near(double x, double y, double rad)
        {
            var q = nearPool.Count > 0 ? nearPool.Pop() : new NearQ();
            var list = R.junk; q.list = list; q.i = 0; DbgGridQ++;
            if (GridOff) { q.tail = 0; return q; }
            GridEnsure(); q.tail = gN;
            double rr = rad + 40 * JunkK + 40;
            int x0 = GCx(x - rr), x1 = GCx(x + rr), y0 = GCy(y - rr), y1 = GCy(y + rr);
            for (int cy = y0; cy <= y1; cy++) for (int cx = x0; cx <= x1; cx++) for (int i = gHead[cy * gW + cx]; i >= 0; i = gNext[i]) q.buf.Add(list[i]);
            q.buf.AddRange(gBig); DbgGridCand += q.buf.Count;
            return q;
        }
        void Done(NearQ q) { q.buf.Clear(); q.list = null; nearPool.Push(q); }

        bool blastW, redBlast; int shatterDepth, redGen;                                // redBlast = 폭발 탱크 · 기폭 장치 (휩쓸린 것 값 ×2)
        public static long[] DbgKillK = new long[16]; public static double[] DbgPayK = new double[16]; public static double DbgFuelGot;
        void Kill(Junk d, int src, double mult)
        {
            DbgKillK[d.k]++;
            if (d.sig == GateSig) { if (!GateReady) { d.hp = d.max; return; } if (d.hp > 0) return; if (GateMulti && GateOthers(d) > 0) GatePartBroken(d); else GateBroken(d); }   // 👾 셋 중 하나면 그것만
            if (!d.dead && d.hp > 0) Tally(d.hp, src);                          // 블랙홀 · 행성 특성처럼 체력을 안 깎고 없애는 것   // 🛡 방어막 — 폭발 · 얼음 파편은 Hit 를 안 거쳐서 여기서 막는다   // 🛰 관문은 빨려 들거나 휩쓸려 사라지지 않는다
            DbgKills++;
            if (d.dead) return;
            d.dead = true;
            NovaEat(d);                                                         // ✷ 11-18 초신성 씨앗 — 둘레에서 부서지면 먹고 커짐
            if (Orbits[S.orbit].shard && d.k != Chip && Rnd() < 0.35) shardQ.Add((d.x, d.y));   // ❄ 천왕성 얼음 결정 — 파편은 판 틱에서 뿌린다 (목록을 도는 중일 수 있다)
            if (d.frz > 0 && (Ship == 5 || boltNow) && shatterDepth < 40) { shatterDepth++; Shatter(d); shatterDepth--; }   // 🔗 11-09 맞물림 — 전기 구체 번개로 깨도 산산조각 (GPT 규칙 1)
            if (d.frz > 0 && Lv("f_perma") > 0 && shatterDepth < 40)
            {   // 🧊 영구 동토 — 붙어 있던 언 잔해까지 같이 깨짐 (한 번에 6개까지)
                int n = 0; shatterDepth++;
                for (int i = 0; i < R.junk.Count && n < 6; i++) { var o = R.junk[i]; if (o.dead || o == d || o.frz <= 0 || o.sig == GateSig) continue; double dx = o.x - d.x, dy = o.y - d.y; if (dx * dx + dy * dy > 46 * 46) continue; n++; Kill(o, src, 1); }
                shatterDepth--;
            }
            var r = R;
            r.broke++; M.broken++;
            { int lg = Rank; r.lgBroke[lg]++; r.lgWork[lg] += 1 + (lg % 3 == 0 && d.k == Vault ? 12 : lg % 3 == 1 && d.k == Sat ? 3 : 0); }   // 🚀 행성별 인양 작업 (전: 판 전체를 출발 행성에)
            if (r.clean) r.cleanKills++;
            switch (d.k) { case Vault: r.cVault++; GearTryRunDrop(GearVaultDrop); break; case Rocket: r.cFuel++; break; case Chip: r.cChip++; break; case Sat: r.cSat++; break; case Tank: r.cTank++; break; case Big: r.cBig++; break; }
            if (d.k == Big) Record("big1", Loc.T("30년 떠다닌 우주선 잔해, 드디어 사라져"), Loc.T("큰 잔해 하나가 궤도에서 사라졌다. 청소업계는 「보험료가 아깝지 않다」고 했다."));
            // 연쇄 = 잇달아 부순 수 (어떤 무기든 · 1.6초 안에 다음 것을 부수면 이어진다)
            {
                r.chain++; r.chainT = 1.6;
                if (Lv("s_recycle") > 0 && r.chain % 10 == 0 && r.recycleGot < 15) { double got = AddFuel(Math.Min(15 - r.recycleGot, 1 + 0.5 * (Lv("s_recycle") - 1))); r.recycleGot += got; if (got > 0) Emit(SwEv.Pop, d.x, d.y - 12, 0, 1, Loc.T("연료 +") + got.ToString("0.#") + Loc.T("초")); }   // ♻ 연료 재활용
                if (src == 0 && Lv("b_ignite") > 0) { if (d.k == r.igniteK) r.igniteN++; else { r.igniteK = d.k; r.igniteN = 1; } if (r.igniteN >= 3 && !r.ignite) { r.ignite = true; r.igniteN = 0; Emit(SwEv.Pop, d.x, d.y - 14, 0, 4, Loc.T("점화!")); } }   // 🔥 연쇄 점화
                r.chainBest = Math.Max(r.chainBest, r.chain); M.bestChain = Math.Max(M.bestChain, r.chain); r.lgChain[Rank] = Math.Max(r.lgChain[Rank], r.chain);
                int tier = r.chain >= 200 ? 4 : r.chain >= 80 ? 3 : r.chain >= 30 ? 2 : r.chain >= 10 ? 1 : 0;
                if (tier > r.tier) { r.tier = tier; Emit(SwEv.Tier, d.x, d.y, r.chain, tier); }
                if (r.chain == 30 || r.chain == 80 || r.chain == 200) Record("chain" + r.chain, Loc.T("민간 청소선, 잔해 ") + r.chain + Loc.T("개 연쇄 파괴") + (r.chain >= 200 ? Loc.T(" — 지상에서도 보였다") : ""), Loc.T("폭발이 폭발을 불렀다. 궤도일보 관측팀은 「케슬러 연쇄를 일부러 일으킨 첫 사례」라고 적었다."));
                if (src == 2 && blastW && r.chain < ChainMax && Rnd() < ChainP) r.pend.Add(new Blast { x = d.x, y = d.y, t = Rnd(0.06, 0.14), R = 40, w = true });   // 무기 폭발만 번진다
            }
            // ★ 운석 호출 — 80개마다
            if (src == 0) r.weaponKills++;
            if (Lv("q_meteor") > 0 && r.meteors < 3 && r.weaponKills >= r.meteorAt) { r.meteorAt += 80; r.meteors++; Meteor(); }   // 무기로 부순 것만 센다 · 한 판 4번 (운석이 운석을 부르지 않게)
            // ★ 관광 명소 — 한 판에 연쇄 100
            if (Lv("q_tour") > 0 && !r.tourDone && r.chain >= 100) { r.tourDone = true; Emit(SwEv.Pop, EX, EY - 120, 0, 4, Loc.T("관광객이 몰려든다!")); Emit(SwEv.Tourist, 0, 0); }
            if (d.sig == GenSig) mult *= 0.2;                                   // 👾 보호막 생성기 — 다시 생겨도 파밍이 안 되게 (GPT)
            mult *= TraitMult(d);                                               // 🪐 월면 금고 ×3 · 탐사차 ×5 · 혜성 ×4 · 대적점 안 ×2
            double v = Types[d.k].val * ValMult * mult * vacMul;
            if (d.att == Att.Gold) { v *= 3; if (r.goldN < 3) { r.goldN++; S.freeTix++; Emit(SwEv.Pop, d.x, d.y - 14, 0, 4, Loc.T("황금! 공짜 복권 +1")); } }   // 🎟 09-27 사장님 「공짜 복권을 주는 게 낫다」 — 전엔 살 수 있는 장수만 늘었다
            if (d.att == Att.Rock)
            {
                if (Rnd() < 0.4) { S.keys++; Emit(SwEv.Pop, d.x, d.y - 14, 0, 5, Loc.T("코어 +1!")); AddNews(null, Loc.T("떠돌이 소행성 속에서 이상한 코어가 나왔다"), Loc.T("청소선이 부순 소행성 속에서 반짝이는 금속 조각이 발견됐다. 케슬러 금융은 「우리 것이 아니다」라고 했다.")); }
                else { double cash = ShopBase * 0.4; S.cash += cash; Audit("direct_drop", cash); Emit(SwEv.Pop, d.x, d.y - 14, 0, 4, Loc.T("오르브 뭉치 +") + Math.Round(cash).ToString("N0")); }
            }
            if (d.att == Att.Pouch) v *= PouchK;                                // 💰 09-27 「다른 것도 의미 있게」 — 돈 주머니 ×2 → ×2.5 · 늘 숫자가 뜬다
            if (src == 1) v *= DroneMag * DroneValK;
            if (src == 2 && redBlast) v *= RedBlastVal;                        // 💥 09-27 사장님 「폭발 잔해가 의미가 없다」 — 빨간 폭발에 휩쓸린 것은 값 ×1.5
            { double cm = Math.Min(r.chain, 200 + Part("combo")) / 200.0;          // 잇달아 부수면 값이 더 붙는다 (최대 ×2 · 어떤 무기든)
              if (!r.clean && cm > 0) { r.chainBank += v * cm * BotEarn; r.chainX = d.x; r.chainY = d.y; }   // 💰 09-27 사장님 「연쇄 끝나면 돈을 파파팍」 — 보너스 합계만 세어 두었다가 연쇄가 끝날 때 보여 준다 (돈은 바로 들어간다 · 경제 그대로)
              v *= 1 + cm; }
            if (d.convoy && d.k == Vault) v *= ConvoyVaultK;
            v *= VaultK(d);                                                     // 🪙 10-26 2배 넘는 금고 몫은 값으로 (PickType)
            if (d.convoy && Part("foresee") > 0) v *= 1.3;                      // 📡 사건 예보기
            if (Lv("e_brink") > 0 && r.fuel > 0 && r.fuel <= 2 + Lv("e_brink") && d.sig != GateSig) { v *= 2; if (!r.brinkSaid) { r.brinkSaid = true; Emit(SwEv.Pop, EX, EY - 140, 0, 4, Loc.T("벼랑 끝! 값 ×2")); } }   // 🔥 벼랑 끝
            if (d.bounty) { d.bounty = false; r.bountyDone = true; double pay = Math.Max(v * 20, (r.earnClaw + r.earnDrone + r.earnBlast) * (0.15 + 0.1 * (Lv("e_bounty") - 1))); v += pay; Emit(SwEv.Pop, d.x, d.y - 20, 0, 4, Loc.T("현상금 +") + KFmt(pay)); }   // 🎯 현상금
            if (d.gm > 0 && src == 0 && Lv("mg_gold") > 0) { v *= 1 + Lv("mg_gold"); Emit(SwEv.Pop, d.x, d.y - 24, 0, 4, Loc.T("회수 ×") + (1 + Lv("mg_gold"))); }   // 🔫 회수 표식
            v = MarkVal(d, v);                                                  // 🔩 현상금 수첩 · 표식 잔해 값
            Pay(d, src, v, d.x, d.y, true);
            if (d.convoy && d.k == Vault && v * BotEarn >= 1) Emit(SwEv.Pop, d.x, d.y - 14, 0, 4, Loc.T("호송 금고 +") + KFmt(v));
            if (d.att == Att.Pouch && v * BotEarn >= 1) Emit(SwEv.Pop, d.x, d.y - 14, 0, 0, Loc.T("금고 상자 +") + KFmt(v));
            Emit(SwEv.Broke, d.x, d.y, d.id + 1, d.k * 100 + (int)d.att);   // v = 잔해 번호 + 1 (화면이 탄 닿을 때까지 그림을 남기는 데 씀 · 11-10)
            if (d.k == Fuel && AddFuel(3) > 0) Emit(SwEv.Pop, d.x, d.y, 0, 1, Loc.T("연료 +3초"));
            if (d.k == Tank && r.pend.Count < PendCap && (!redBlast || redGen < RedGenMax)) r.pend.Add(new Blast { x = d.x, y = d.y, t = 0.05, R = d.sig == 15 ? TankR * CloudTankK : TankR, red = true, gen = redBlast ? redGen + 1 : 1 });   // 💥 09-27 사장님 「빨간 폭탄 안 터지는 것도 있나?」 — 연쇄 한도(지구 40)를 넘으면 조용히 안 터졌다. 이제 늘 (렉 막는 건 대기 폭발 수로)
            switch (d.att)
            {
                case Att.FuelPod: if (AddFuel(2) > 0) Emit(SwEv.Pop, d.x, d.y - 10, 0, 1, Loc.T("연료 +2초")); break;
                case Att.Det: if (r.pend.Count < PendCap && (!redBlast || redGen < RedGenMax)) r.pend.Add(new Blast { x = d.x, y = d.y, t = 0.07, R = DetR, red = true, gen = redBlast ? redGen + 1 : 1 }); break;
                case Att.Ice: for (int i = 0; i < 4; i++) SpawnFree(Chip, d.x, d.y, Rnd(-90, 90), Rnd(-90, 90), 1.2); break;
                case Att.Magnet:
                    Emit(SwEv.Ring, d.x, d.y, 90 * RadK, 2);
                    foreach (var q in r.junk) if (!q.dead && q.k == Chip) { double dx = d.x - q.x, dy = d.y - q.y; if (dx * dx + dy * dy < 8100 * MapK) { q.free = true; q.vx = dx * 2.2; q.vy = dy * 2.2; q.capT = 1; } }
                    break;
                case Att.Beacon: r.rushT = 3 + 2 * Lv("d_sig"); r.rushX = d.x; r.rushY = d.y; Emit(SwEv.Ring, d.x, d.y, 40, 2); break;
            }
            TraitOnKill(d);                                                     // 🪐 위성 줄 · 결정 공명 · 금고 · 얼음 · 혜성
        }

        // 연료는 탱크를 넘지 않고, 드롭 · 보급 · 잔열을 합쳐 한 판에 탱크의 35%까지 — 판이 끝없이 길어지지 않게
        double AddFuel(double s, int source = 0) { var r = R; if (r.endT > 0 || r.fuel <= 0) return 0;   /* 10-16 사장님 「끝났는데 연료를 먹으면 살아나」 — 바닥난 뒤엔 안 채운다 */ double room = Math.Max(0, r.max * 0.35 - r.fuelRecovered); s = Math.Min(s, Math.Min(room, r.max - r.fuel)); if (s <= 0) return 0; r.fuelGot += s; r.fuelRecovered += s; r.fuelBy[source] += s; r.fuel += s; return s; }

        void Pay(Junk d, int src, double v, double x, double y, bool coin)
        {
            var r = R;
            if (v <= 0) return;
            v *= BotEarn; DbgPayK[d.k] += v;
            if (d.att == Att.Tag && S.bill < Bills.Length)
            {
                double toBill = v * 1.5;
                r.toBill += toBill; r.cTag++;
                SetBillLeft(BillLeft - toBill);   // 🧾 11-19 남은 금액은 k_eco 전 값으로
                Emit(SwEv.Coin, x, y, toBill, 3);
                return;
            }
            double cutAmt = Math.Min(v * Cut, S.debt), got = v - cutAmt;
            S.cash += got; r.cut += cutAmt; S.debt -= cutAmt;
            if (src == 0) r.earnClaw += got; else if (src == 1) r.earnDrone += got; else r.earnBlast += got;
            if (coin) Emit(SwEv.Coin, x, y, got, src + (cutAmt > 0 ? 10 : 0));
        }

        void ChainPay()
        {   // 💰 연쇄가 끝나면 이번 연쇄로 더 붙은 돈을 한꺼번에 보여 준다 (돈은 부술 때 이미 들어갔다)
            var r = R; if (r == null || r.chainBank < 1) { if (r != null) r.chainBank = 0; return; }
            double v = r.chainBank; r.chainBank = 0;
            Emit(SwEv.ChainPay, r.chainX, r.chainY, v, r.chain);
        }
        void OpenGateNext() { if (S.gateNext <= 0) return; int nx = S.gateNext; S.gateNext = 0; if (PlanetNode[nx] != null) { int pn = NodeIx[PlanetNode[nx]]; if (S.lv[pn] <= 0) S.lv[pn] = 1; } PlanetBought(nx); }
        public SweepRun LastRun;                                              // 🛰 10-17 막 끝난 판 — 관문을 깨면 EndRun 안에서 다음 행성 Preview() 가 R 을 새것으로 바꿔, 결산이 빈 판(벌이 0 · 공로주 없음)을 읽었다
        void EndRun()
        {
            var r = R; LastRun = r; S.inRun = false;
            if (Trial) { r.over = true; Emit(SwEv.RunEnd); return; }            // 🎯 시험 사격 — 결산 · 기한 · 추첨 없이 끝 (게임이 저장째 되돌린다)
            ChainPay();                                                        // 판이 끝나도 남은 연쇄 보너스는 준다
            r.over = true; M.totalRuns++;
            if (r.clean)
            {
                M.won = true; Audit("ending"); M.cleanReady = false; M.legend++;                   // ★ 전설 경력
                M.history.Add(new PastCompany { company = M.company, bill = S.bill, runs = S.runs, minutes = (M.playSeconds - S.startedAt) / 60, won = true });
                Mark("clean");                                                  // 📍 진행 기록
                AddNews("clean");
                Emit(SwEv.Won);
                return;
            }
            if (M.endless)
            {   // ∞ 무한 궤도 — 판이 끝날 때마다 한 층 아래로
                string fee = EndFeeName; M.depth++; if (M.depth > M.bestDepth) M.bestDepth = M.depth; EndSectorNews();   // 🌌 11-14 유지비 이름은 막 끝난 판의 구역 것
                if (S.endBill <= 0) EndBillStart();                               // ∞ 옛 저장 — 유지비 시작
                else if (--S.endDue <= 0)
                {   // ∞ 11-08 유지비 청구서 — 자동 납부 · 못 내면 무한 궤도 끝
                    double amt = EndBillAmount;
                    if (S.endWaive) { S.endWaive = false; S.endDue = EndEvery; Emit(SwEv.Pop, EX, EY - 140, 0, 4, fee + Loc.T(" 면제 · 심연 관문")); }   // 🕳 알림 하나만 (GPT)
                    else if (S.cash >= amt) { S.cash -= amt; Spend.bill += amt; S.endDue = EndEvery; Emit(SwEv.Pop, EX, EY - 140, 0, 4, fee + Loc.T(" 납부 −") + KFmt(amt)); }
                    else { S.endFail = true; Emit(SwEv.Pop, EX, EY - 140, 0, 6, fee + Loc.T(" 미납 · 무한 궤도 끝")); AddNews(null, Loc.T("무한 궤도 ") + M.depth + Loc.T("층에서 멈춤"), Loc.T("케슬러 유지비 청구서를 내지 못했다. 최고 기록 ") + M.bestDepth + Loc.T("층.")); }
                }
                if (M.depth % 5 == 0) { S.keys++; AddNews(null, Loc.T("무한 궤도 ") + M.depth + Loc.T("층 · 심연 보급"), Loc.T("깊은 궤도에서 낡은 코어 하나가 떠올랐다. (코어 +1)")); }
            }
            double ir = 0.02 * Lv("e_save") + (FamT(FamMoney) >= 2 ? 0.02 : 0); if (ir > 0) { r.interest = Math.Min(r.Earned, Math.Floor(S.cash * ir)); S.cash += r.interest; Audit("interest", r.interest); }   // 🧬 돈 2단계 +2%
            if (S.bill < Bills.Length)
            {
                if (BillAmount <= 0) FinishBill();              // 압류 딱지로 다 갚았다
                else if (!S.overdue && BillClockRunning)
                {
                    S.billDue--;
                    if (S.bill == 1 && S.billDue == Bills[1].due / 2) MerchantDue();   // 🧳 11-19 긴 2차 할부는 기한 가운데에도 상인
                    if (S.billDue <= 0) { S.overdue = true; S.overRuns = 0; Emit(SwEv.Overdue); }   // 납부일 — 갚거나 · 대출받아 갚거나 · 파산 (연체 이자 · 추심은 없앴다)
                }
                else if (S.overdue) S.overRuns++;
            }
            if (r.cut > 0) LogLoan(1, r.cut);
            S.lastClaw = r.earnClaw; S.lastDrone = r.earnDrone; S.lastBlast = r.earnBlast; S.runEarn.Add(r.earnClaw + r.earnDrone + r.earnBlast); if (S.runEarn.Count > 6) S.runEarn.RemoveAt(0); S.lastBroke = r.broke; S.lastChain = r.chainBest;
            S.lastContract = 0;   // 의뢰 없음 (11-09 의뢰 코드 삭제 · 저장 필드는 그대로)
            LottoDraw();                                                // 🎱 추첨 날이면
            if (!R.clean && R.Earned > 0) S.runAvg = S.runAvg <= 0 ? R.Earned : S.runAvg * 0.6 + R.Earned * 0.4;   // 💰 가게 값 기준
            if (!R.clean && R.dmgDone > 0) S.dmgAvg = S.dmgAvg <= 0 ? R.dmgDone : S.dmgAvg * 0.6 + R.dmgDone * 0.4;
            S.gateFrac = 1;                                                  // 🛰 한 판 안에 못 부수면 다음 판엔 다시 가득 (09-26 사장님)
            if (Rank == Frontier) foreach (var g in r.junk) if (g.sig == GateSig && !g.dead && GateReady) r.gateEndHp += g.hp;
            if (!AbyssRun && !M.endless && S.gateMax > 0 && ++S.gateFails > GateCrackAfter && Frontier >= PassedGateFrom) { S.gateMax = Math.Max(1, S.gateMax * GateCrackK); S.gateLines = 0; }   // 11-18 E · F 관문 균열 (못 깬 판 수 gateFails 는 모든 관문에서 셈 — H 가게 관문 폭약 추천에도 씀 · 체력 깎기는 유로파 관문부터 · 청구서를 내 방어막이 풀린 최전선 관문을 그 판에 못 깨면 셈 — F: 최전선에 못 닿은 판도 셈 · 약한 씨앗이 유로파 20분) — 못 깬 판이 2번을 넘으면 판마다 체력 25%씩 (설계 §6.4 「같은 관문에서 성장 없이 3출동 넘게 막히지 않게」 · 후반 관문을 올려도 영구 벽 없음)
            PurchaseOptions(out r.affordableEnd, out r.cheapestEnd);
            AdvanceExpedition(r);
            Audit("run_end", r.Earned, "interest=" + r.interest.ToString(System.Globalization.CultureInfo.InvariantCulture) + ";towCount=" + r.towCollected + ";towValue=" + r.towValue.ToString(System.Globalization.CultureInfo.InvariantCulture));
            SalvageRunReward();
            GearSettleRunDrops();
            OpenGateNext();
            S.rolls = 0;
            ShopRunEnd(r);                                                   // 🧳 11-15 예약된 상인 도착 · 머무는 중이면 진열 새로 (SweepSim.Shop.cs)
            CheckClean();                                               // 판 수입에서 떼어 빚을 다 갚았을 수도
            RollContract();
            Emit(SwEv.RunEnd);
        }

        /// <summary>출동 사이 — 조종실 창밖에서 궤도와 드론이 계속 돈다 (규칙은 안 움직인다)</summary>
        /// <summary>조종실 창밖에 보일 궤도 — 출동 전에도 쓰레기와 드론이 떠 있다</summary>
        public void Preview()
        {
            R = new SweepRun { over = true };
            int n = JunkTarget;
            for (int i = 0; i < n; i++) Spawn(-1, -1, -1, null, false).fade = 1;
            for (int i = 0; i < DroneCount; i++) R.drones.Add(new Drone { a = i * Math.PI * 2 / Math.Max(1, DroneCount) });
        }

        public void IdleTick(double dt)
        {
            var o = Orbits[S.orbit];
            foreach (var d in R.junk)
            {
                if (d.dead) continue;
                d.hit = 0; d.fade = 1; d.rot += d.vr * dt;
                if (d.free) Recapture(d, o.bi, Bo);
                d.a += 0.12 * d.ws * dt * o.spin; Place(d);                  // 행성마다 도는 빠르기 (창밖도)
            }
            double mid = (o.bi + Bo) / 2;
            foreach (var dr in R.drones) { dr.a += dt * 0.45; dr.x = EX + Math.Cos(dr.a) * mid; dr.y = EY + Math.Sin(dr.a) * mid * Tilt; }
        }

    }
}
