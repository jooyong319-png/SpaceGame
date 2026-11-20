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
    }
}
