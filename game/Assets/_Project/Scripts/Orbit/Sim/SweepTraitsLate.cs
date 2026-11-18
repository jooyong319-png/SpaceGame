using System;

namespace SalvageRun.Orbit.Sim
{
    // 🪐 11-10 후반 행성 특성 셋 (사장님 「범위 공격이 알아서 처리하는 기믹은 의미 없음」 → 플레이어가 직접 하는 셋만 바꾼다 · GPT 안 1)
    //    오르트 = 블랙홀 「어디서 열리게 하나」(블랙홀은 쏠 때 확률로 조준점에 열린다 — 매듭을 겨누고 있어야) · 태양권 계면 = 전탄 「언제 쏘나」 · 성간 = 조준점 「어디를 잠깐 겨누나」
    public sealed partial class SweepSim
    {
        public const double KnotR = 60, CalR = 45;
        public double KnotBoost => 1.3 + 0.1 * Lv("t_knot");   // 🌳 11-13 매듭 강화
        public double CalHold => Math.Max(0.4, 0.8 - 0.1 * Lv("t_cal"));   // 🌳 11-13 교정 숙련
        public double CalBoost => 1.5 + 0.1 * Lv("t_cal");
        public double RevBoost => 1.6 + 0.15 * Lv("t_rev");   // 🌳 11-13 반전 증폭
        public static int DbgKnot, DbgRevVolley, DbgCal;                          // 📊 봇 측정 — 성공 횟수

        public bool KnotOn => R != null && !R.over && Trait == 10 && R.knotLeft > 0;
        public bool RevWarn => R != null && !R.over && Trait == 11 && R.revWarn > 0;
        public bool RevOn => R != null && !R.over && Trait == 11 && R.revLeft > 0;
        public bool CalOn => R != null && !R.over && Trait == 12 && R.calLeft > 0;
        public double CalProgress => R != null ? Math.Min(1, R.calHold / CalHold) : 0;
        bool KnotAim { get { if (!KnotOn) return false; double dx = R.ax - R.knotX, dy = R.ay - R.knotY; return dx * dx + dy * dy < KnotR * KnotR; } }   // 매듭 안을 겨누는 중 — 블랙홀 확률 ×8
        double KnotGateK => R != null && R.knotBoostT > 0 ? KnotBoost : 1;

        /// <summary>관문에서 떨어진 띠 위 빈자리 (표식 자리)</summary>
        void FreeSpot(out double x, out double y)
        {
            var o = Orbits[S.orbit]; x = EX; y = EY;
            for (int t = 0; t < 8; t++)
            {
                double a = Rnd(0, Math.PI * 2), rr = (o.bi + Bo) / 2 + Rnd(-0.2, 0.2) * (Bo - o.bi);
                x = EX + Math.Cos(a) * rr; y = EY + Math.Sin(a) * rr * Tilt;
                bool near = false; foreach (var d in R.junk) if (d.sig == GateSig && !d.dead) { double dx = d.x - x, dy = d.y - y; if (dx * dx + dy * dy < 150 * 150) near = true; }
                if (!near && y > 70) return;                                       // 위 HP 바 밑은 피한다
            }
        }

        void LateTraitTick(int tr, double dt)
        {
            var r = R;
            if (r.knotBoostT > 0) r.knotBoostT -= dt;
            if (r.mainBoostT > 0) r.mainBoostT -= dt;
            switch (tr)
            {
                case 10:   // 오르트 — 중력 매듭: 12초마다 5초 · 그 안에서 블랙홀이 터지면 5초간 관문 피해 ×1.3
                    if (r.knotLeft > 0) { r.knotLeft -= dt; if (r.knotLeft < 0.1 && r.holding) { double kx = r.hx - r.knotX, ky = r.hy - r.knotY; if (kx * kx + ky * ky <= KnotR * KnotR) r.knotLeft = 0.1; } }   // 11-18 E 매듭 안에서 연 블랙홀이 터질 때까지 매듭 유지 (블랙홀 3초 · 매듭 5초라 늦게 연 것은 닫힌 뒤 터져 봇 성공 4/20)
                    else if ((r.knotT -= dt) <= 0) { r.knotT = 12; r.knotLeft = 5; FreeSpot(out r.knotX, out r.knotY); Emit(SwEv.Pop, r.knotX, r.knotY - 30, 0, 3, Loc.T("★ 중력 매듭 · 여기서 블랙홀")); }
                    break;
                case 11:   // 태양권 계면 — 압력 반전: 14초 주기 · 2초 예고 → 3초 · 그때 전탄을 시작하면 그 전탄 ×1.6
                    if (r.revLeft > 0) { r.revLeft -= dt; break; }
                    if (r.revWarn > 0) { r.revWarn -= dt; if (r.revWarn <= 0) { r.revLeft = 3; Emit(SwEv.Pop, EX, EY - 150, 0, 4, Loc.T("★ 압력 반전 · 지금 전탄 ×1.6")); } break; }
                    if ((r.revT -= dt) <= 0) { r.revT = 14; r.revWarn = 2; Emit(SwEv.Pop, EX, EY - 150, 0, 3, Loc.T("★ 압력 반전 예고")); }
                    break;
                case 12:   // 성간 — 심우주 교정: 10초마다 4초 · 조준점을 0.8초 대고 있으면 5초간 주포 ×1.5
                    if (r.calLeft > 0)
                    {
                        r.calLeft -= dt;
                        double dx = r.ax - r.calX, dy = r.ay - r.calY;
                        if (dx * dx + dy * dy < CalR * CalR) r.calHold += dt; else r.calHold = Math.Max(0, r.calHold - dt * 2);
                        if (r.calHold >= CalHold) { r.calLeft = 0; r.calHold = 0; r.mainBoostT = 5; r.calDoneT = r.t; DbgCal++; Emit(SwEv.Ring, r.calX, r.calY, 60, 2); Emit(SwEv.Pop, r.calX, r.calY - 30, 0, 4, Loc.T("교정 완료 · 주포 ×1.5")); }
                        else if (r.calLeft <= 0) r.calHold = 0;
                    }
                    else if ((r.calT -= dt) <= 0) { r.calT = 10; r.calLeft = 4; r.calHold = 0; FreeSpot(out r.calX, out r.calY); Emit(SwEv.Pop, r.calX, r.calY - 30, 0, 3, Loc.T("★ 심우주 교정 · 조준 유지")); }
                    break;
            }
        }

        /// <summary>블랙홀이 터질 때 (Release) — 매듭 안이면</summary>
        void KnotCheck(double x, double y)
        {
            var r = R; if (Trait != 10 || r.knotLeft <= 0) return;
            double dx = x - r.knotX, dy = y - r.knotY; if (dx * dx + dy * dy > KnotR * KnotR) return;
            r.knotLeft = 0; r.knotBoostT = 5; r.knotDoneT = r.t; DbgKnot++;
            Emit(SwEv.Ring, r.knotX, r.knotY, 120, 2); Emit(SwEv.Pop, r.knotX, r.knotY - 30, 0, 4, Loc.T("매듭 붕괴 · 관문 피해 ×1.3"));
            if (Lv("b_knot") > 0 && Rnd() < 0.3 * Lv("b_knot")) { r.magHole = 0.4; r.magX = r.knotX; r.magY = r.knotY; Emit(SwEv.Pop, r.knotX, r.knotY - 50, 0, 4, Loc.T("매듭 블랙홀")); }   // 🌳 11-13 매듭 블랙홀
        }
    }
}
