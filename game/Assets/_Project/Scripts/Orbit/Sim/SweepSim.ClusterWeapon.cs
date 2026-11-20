using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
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
            var targets = u >= 2 ? JunkWithin(ax, ay, 130 * RadK) : new List<Junk>();
            for (int k = 0; k < n; k++)
            {
                FragSpot(targets, k, n, ax, ay, 0.3, 40, 85, out double fx, out double fy);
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
        /// <summary>🎆 (ax, ay) 둘레 tr 안의 살아 있는 잔해 (분열탄 강화 2 — 파편이 노릴 것)</summary>
        List<Junk> JunkWithin(double ax, double ay, double tr)
        {
            var list = new List<Junk>();
            foreach (var d in R.junk) if (!d.dead) { double dx = d.x - ax, dy = d.y - ay; if (dx * dx + dy * dy < tr * tr) list.Add(d); }
            return list;
        }
        /// <summary>🎆 파편 k/n 떨어질 자리 — 노릴 잔해가 있으면 그중 하나, 없으면 둘레에 고르게 (흔들림 jit · 거리 d0~d1)</summary>
        void FragSpot(List<Junk> targets, int k, int n, double ax, double ay, double jit, double d0, double d1, out double fx, out double fy)
        {
            if (targets.Count > 0) { var t = targets[rng.Next(targets.Count)]; fx = t.x; fy = t.y; }
            else { double a = k * Math.PI * 2 / n + Rnd(-jit, jit), dd = Rnd(d0, d1) * RadK; fx = ax + Math.Cos(a) * dd; fy = ay + Math.Sin(a) * dd * Tilt; }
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
            var targets = u >= 2 ? JunkWithin(ax, ay, 150 * RadK) : new List<Junk>();
            for (int k = 0; k < n; k++)
            {
                FragSpot(targets, k, n, ax, ay, 0.2, 55, 110, out double fx, out double fy);
                double t0 = 0.5 + k * 0.04;
                r.pend.Add(new Blast { mul = wMul, wid = 6, x = fx, y = fy, t = t0, R = 22, w = true });
                Emit(SwEv.Shell, ax, ay, t0, 1, null, fx, fy);                       // 🚀 자탄 — 화면만 (터진 자리 → 파편 자리, t0에 떨어짐)
                if (awk) for (int j = 0; j < 3; j++) r.pend.Add(new Blast { mul = wMul, wid = 6, x = fx + Rnd(-35, 35), y = fy + Rnd(-25, 25), t = t0 + 0.18 + j * 0.03, R = 14, w = true });
            }
            OnHit(1);
        }

    }
}
