using System;

namespace SalvageRun.Orbit.Sim
{
    // 🎯 11-10 앞쪽 행성 「겨누면 보너스」 표식 — 사장님 「덧붙이기(추천) · 이펙트는 괜찮게」 · GPT 안. 기존 특별 잔해는 그대로, 둘째 회사부터만 (첫 회사 흐름 그대로)
    //    지구 위성 신호(움직임 · 0.8초 → 연료 +3% · 한 판 2번) · 화성 폭풍 틈(9초마다 1.2초 · 0.5초 → 3초간 주포 ×1.5) · 천왕성 공명점(블랙홀 있을 때 · 겨누면 블랙홀 ×8 · 거기서 터지면 관문 ×1.3)
    public sealed partial class SweepSim
    {
        public const double EmR = 45;
        public static int DbgEarly;
        /// <summary>🎯 이번 판 앞쪽 표식 종류 — 0 없음 · 1 지구 · 2 화성 · 3 천왕성</summary>
        public int EarlyKind => R == null || R.clean || Trial || M.endless || M.company < 2 ? 0 : S.orbit == OEarth ? 1 : S.orbit == OMars ? 2 : S.orbit == OUranus && HoleChance > 0 ? 3 : 0;
        public bool EarlyOn => R != null && !R.over && EarlyKind > 0 && R.emLeft > 0;
        public double EarlyHoldNeed => EarlyKind == 2 ? 0.5 : 0.8;
        public double EarlyProgress => R != null && EarlyKind != 3 ? Math.Min(1, R.emHold / EarlyHoldNeed) : -1;
        bool EarlyAim { get { if (!EarlyOn || EarlyKind != 3) return false; double dx = R.ax - R.emX, dy = R.ay - R.emY; return dx * dx + dy * dy < EmR * EmR; } }   // 천왕성 — 블랙홀 확률 ×8

        void EarlyPlace()
        {
            var o = Orbits[S.orbit]; var r = R;
            if (EarlyKind == 1) { r.emA = Rnd(0, Math.PI * 2); double rr = (o.bi + Bo) / 2; r.emX = EX + Math.Cos(r.emA) * rr; r.emY = EY + Math.Sin(r.emA) * rr * Tilt; }
            else FreeSpot(out r.emX, out r.emY);
        }

        void EarlyMarkTick(double dt)
        {
            var r = R;
            if (Trait < 10) { if (r.knotBoostT > 0) r.knotBoostT -= dt; if (r.mainBoostT > 0) r.mainBoostT -= dt; }   // 후반 셋은 LateTraitTick 이 줄인다 — 앞쪽 행성에서도 보상 시간이 끝나게
            int k = EarlyKind; if (k == 0) return;
            if (r.emCall >= 0) { bool busy = false; foreach (var d in r.junk) if (d.convoy && !d.dead) { busy = true; break; } if (!busy) { FireEvent(r.emCall); r.emCall = -1; } }   // 호송대 · 보급선이 지나가는 중이면 끝난 뒤에 (GPT — 겹치지 않게)
            if (r.emT > 0) r.emT -= dt;                                          // 나와 있는 동안에도 다음 차례 시간이 흐른다 (화성 9초 주기 · GPT)
            if (r.emLeft > 0)
            {
                r.emLeft -= dt;
                if (k == 1) { var o = Orbits[S.orbit]; r.emA += 0.25 * dt; double rr = (o.bi + Bo) / 2; r.emX = EX + Math.Cos(r.emA) * rr; r.emY = EY + Math.Sin(r.emA) * rr * Tilt; }   // 신호는 궤도를 따라 움직인다
                if (k != 3)
                {
                    double dx = r.ax - r.emX, dy = r.ay - r.emY;
                    if (dx * dx + dy * dy < EmR * EmR) r.emHold += dt; else r.emHold = k == 2 ? 0 : Math.Max(0, r.emHold - dt * 2);   // 화성은 놓치면 처음부터
                    if (r.emHold >= EarlyHoldNeed)
                    {
                        r.emLeft = 0; r.emHold = 0; r.emDoneT = r.t; DbgEarly++;
                        r.emFuelN++; r.emCall = k == 1 ? 0 : 3;                       // 🎯 11-10 사장님 「표식을 잡으면 사건이 온다」 — 지구 = 연료 보급선 · 화성 = 금고 호송대 (기존 확률 사건은 그대로 · 추가 호출)
                        Emit(SwEv.Pop, r.emX, r.emY - 30, 0, 4, k == 1 ? Loc.T("신호 포착 · 보급선 호출") : Loc.T("틈 포착 · 호송대 호출"));
                        Emit(SwEv.Ring, r.emX, r.emY, 60, 2);
                    }
                }
                if (r.emLeft <= 0) r.emHold = 0;
                return;
            }
            if (k == 1 && r.emFuelN >= 2 || k == 2 && r.emFuelN >= 1) return;    // 호출은 한 판 지구 2번 · 화성 1번 (호송 금고는 값이 커서 · GPT)
            if (r.emT > 0) return;
            r.emT = k == 2 ? 9 : 12; r.emLeft = k == 2 ? 1.2 : k == 1 ? 6 : 5; r.emHold = 0; EarlyPlace();
            if (!r.emSaid) { r.emSaid = true; Emit(SwEv.Pop, r.emX, r.emY - 30, 0, 3, k == 1 ? Loc.T("★ 위성 신호 · 꺾쇠 안 겨누기") : k == 2 ? Loc.T("★ 폭풍 틈 · 열릴 때 겨누기") : Loc.T("★ 공명점 · 여기서 블랙홀")); }
        }

        /// <summary>천왕성 공명점 — 블랙홀이 그 안에서 열려 터지면 (Release)</summary>
        void EarlyHoleCheck(double x, double y)
        {
            var r = R; if (EarlyKind != 3 || r.emLeft <= 0) return;
            double dx = x - r.emX, dy = y - r.emY; if (dx * dx + dy * dy > EmR * EmR) return;
            r.emLeft = 0; r.knotBoostT = 5; r.emDoneT = r.t; DbgEarly++;
            Emit(SwEv.Ring, r.emX, r.emY, 120, 2); Emit(SwEv.Pop, r.emX, r.emY - 30, 0, 4, Loc.T("공명 · 관문 피해 ×1.3"));
        }
    }
}
