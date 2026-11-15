using System;

namespace SalvageRun.Orbit.Sim
{
    // 🔴 11-05 사장님 「꾹 누르는 무기 — 어느 정도 누르면 레이저처럼 쭉 나가는」 → 새 배 레이저선 (배 번호 7)
    //    누르고 있으면 충전 → 가득 차면 굵은 빔이 LzBeamT 초 동안 나가며 조준을 따라 쓸어 버린다 · 떼면 충전이 빠르게 빠진다
    //    한 마리 기준 몫은 낡은 청소선 빔과 같게 (충전 1.2 + 빔 1.2 = 2.4초에 화력 4.8배) · 한 줄 관통이 덤
    public sealed partial class SweepSim
    {
        public const int LaserShip = 7;
        public static double LzChargeT = 1.0, LzBeamT = 0.6, LzTickT = 0.1, LzK = 1.6, LzGateK = 9.0;   // 🔫 11-15 2차 한 번 1.1 → 1.6 (뒤 청구서가 늦어 완납 177분 · 1.3 = 147 · 1.6 = 132) · 관문 ×3 → ×9 (서리는 관문을 얼려 포격 · 채찍까지 ×2.5 로 넣는데 레이저는 관문 성장이 없어 카이퍼 · 오르트 · 계면 관문에서 한 판에 1/3~1/2 · 봇 완주 3/10 · LZG 7 = 7/10 · 10 = 10/10)   // 🔫 11-15 사장님 「충전 레이저 구조 손봐도 됨」 — 충전 → 짧고 굵은 일격 (전 충전 1.2 · 빔 1.2 · 틱 0.48 = 판당 관문 피해가 서리의 65~90% · 형태 칸을 다 사도 소행성대 관문에서 멈춤 · 완주 0/10)   // 관문엔 ×3 (1.5 · 2 는 유로파 · 타이탄 관문에서 6/10 막힘 · 레이저 전용 칸(축전 유지 · 측면 광선 · 잔광)은 AUTO · 관문엔 덤이 거의 없어 행성마다 크는 몫이 작다 · 꿰뚫기가 관문 하나엔 덤이 없어 관문에서만 막혔다 · 잔해 · 청구서는 다른 형태와 같았다)   // 11-08 0.4 → 0.48
        public bool LzAuto = true;                                              // 봇 · 시험은 늘 누른 셈 — 게임은 매 프레임 false 로 넣는다
        public bool LzHeld => LzAuto ? FireHeld : (MouseHeld || ManualFire && FireHeld);
        public double LzCharge => R == null ? 0 : R.lzCharge;
        public bool LzBeaming => R != null && R.lzBeam > 0;
        public double LzBeamLeft => R == null ? 0 : R.lzBeam / LzBeamT;
        public double LzHalfW => (5 + 0.35 * ClawR) * (1 + 0.2 * (MainTier - 1)) * (R != null && R.lzAwkT > 0 ? 3 : 1);   // 🔫 11-15 사장님 「처음부터 너무 큼」 — 처음엔 가늘게(9 → 5) · 전용 둘째 칸 · 각성 단계마다 ×1.2 · 1.4   // 🔫 천공광 — 각성 빔은 세 배 굵게                               // 빔 굵기 (반) — 「빔 굵기」 칸(c_rad)
        public const double LzLen = 1600;                                       // 화면 끝까지

        /// <summary>🔫 11-15 2차 — 다른 형태의 발사 간격 ÷ 기본 0.5초 (형태 초반 감속 · 고속 충전 · 출발 가속 · 돌풍 · 예열 포신 · 연사 부품 · 과부하까지). 1 = 처음</summary>
        public double LzRateF { get { double over = Lv("c_over") > 0 && R != null && R.fuel < 5 ? 0.5 : 1; return Math.Max(0.05, FormGapK * (1 + LzSlow0 * FormRaw) * SkGapK * over * Rate(0) / (1 + SpinMax * SpinFrac) * (1 - Math.Min(0, Part("rate"))) * (1 - 0.06 * Lv("m2_rate")) / (1 + Part("charge"))); } }
        /// <summary>빔 한 번의 세기 배수 — 충전이 빨라져 한 바퀴(충전 + 빔)가 짧아진 만큼 · 처음 1</summary>
        public double LzBeamMul { get { double f = LzRateF; return (LzChargeT * f + LzBeamT) / ((LzChargeT + LzBeamT) * f); } }
        void LaserShipTick(double dt)
        {
            var r = R;
            bool held = LzHeld && r.fuel > 0;
            if (held || r.lzBeam > 0) { r.lzProc -= dt; if (r.lzProc <= 0) { r.lzProc += Gap; Procs(); } }   // 🔫 11-15 보조 무기 — 누르는 내내 기본 공격과 같은 빈도 (전: 빔이 나가는 동안만 · 빔이 짧아져 발동이 줄지 않게)
            if (r.lzBeam > 0)
            {
                r.lzBeam -= dt; r.lzTick -= dt;
                r.fuel = Math.Max(0, r.fuel - ShotFuel * dt); r.lastShot = r.t;
                if (r.lzAwkT > 0) r.lzAwkT -= dt;
                double bm = LzBeamMul;   // 🔫 11-15 2차 — 연사가 빨라진 만큼 빔도 세게 (빔 길이는 그대로 · 초당 피해가 다른 형태처럼 연사에 비례)
                while (r.lzTick <= 0) { r.lzTick += LzTickT; LzBurn((r.lzAwkT > 0 ? 2 : 1) * bm); int sd = FLv('b'); if (sd > 0) { LzBurn(0.25 * sd * bm, 0.2); LzBurn(0.25 * sd * bm, -0.2); } }   // 🔫 측면 광선
                if (r.lzBeam <= 0)
                {
                    r.lzBeam = 0; r.lzAwkT = 0; if (FLv('a') > 0) { r.lzLinger = 0.6; r.lzLTick = 0; }   // 🔫 잔광
                    r.lzCharge = Rnd() < 0.1 * Lv("c_double") + Part("dbl") ? 0.999 : 0;   // 🔫 11-15 연발 칸 · 부품 — 다른 형태의 「한 발 더」처럼 곧바로 한 번 더 (전: 레이저만 못 받음)
                }
                return;
            }
            if (r.lzLinger > 0) { r.lzLinger -= dt; r.lzLTick -= dt; if (r.lzLTick <= 0) { r.lzLTick += 0.15; LzBurn(0.3 * FLv('a')); } }   // 🔫 잔광 — 마지막 빔 자리
            if (!held) { r.lzCharge = Math.Max(0, r.lzCharge - dt * 3 / LzChargeT * Math.Max(0, 1 - 0.35 * FLv('c'))); return; }   // 🔫 축전 유지
            if (!TargetNear(r.ax, r.ay)) { DbgRest++; return; }   // 🔫 11-15 2차 — 조준점 근처에 잔해가 없으면 충전을 멈춘다 · 연료도 안 닳는다 (다른 형태와 같게 · 전: 빈 곳에서도 충전하며 연료를 써 판이 31초 · 서리 43초)
            r.lzCharge += dt / (LzChargeT * LzRateF);   // 🔫 11-15 2차 — 다른 형태의 발사 간격과 같은 식 (전: Gap · 고속 충전 뒤 단계 · 출발 가속 · 돌풍 · 연사 부품을 못 받아 뒤 행성 관문에서 막힘 · 완주 1/10)   // 🔫 11-08 고속 충전이 레이저 충전에도
            r.fuel = Math.Max(0, r.fuel - ShotFuel * dt * 0.5);
            if (r.lzCharge >= 1) { r.lzCharge = 1; r.lzBeam = LzBeamT; r.lzTick = 0; DbgFire++; MainShotBegin(); MainShotAfter(); }   // 🔫 이중 방출 · 각성
        }

        /// <summary>빔 한 번 태우기 — 청소선에서 조준 방향으로 화면 끝까지, 굵기 안의 잔해 전부</summary>
        public static long DbgLzBurn, DbgLzGateN; public static double DbgLzGateD;   // 📊 봇 진단 — 태우기 수 · 관문에 닿은 수 · 관문 피해
        void LzBurn(double mul, double rot = 0)
        {
            var r = R; DbgLzBurn++;
            double sx = ShipX, sy = ShipY, dx = r.ax - sx, dy = r.ay - sy, L = Math.Sqrt(dx * dx + dy * dy) + 1e-6; dx /= L; dy /= L;
            if (rot != 0) { double c = Math.Cos(rot), s = Math.Sin(rot), ndx = dx * c - dy * s; dy = dx * s + dy * c; dx = ndx; Emit(SwEv.Bolt, sx, sy, 0, 0, null, sx + dx * 700, sy + dy * 700); }   // 🔫 측면 광선 — 옆으로 꺾은 약한 광선 (번개 선으로 그림)
            bool crit = Rnd() < Crit, any = false; double per = Pow * LzK * mul * (crit ? CritX : 1), hw = LzHalfW;
            int cap = LzPierce; var lzHits = new System.Collections.Generic.List<(double along, Junk d)>();   // 지역 목록 (Hit 안에서 다시 불려도 안전)
            for (int ji = 0, jn = r.junk.Count; ji < jn && ji < r.junk.Count; ji++)
            {
                var d = r.junk[ji]; if (d.dead) continue;
                double px = d.x - sx, py = d.y - sy, along = px * dx + py * dy;
                if (along < 0 || along > LzLen) continue;
                if (Math.Abs(px * dy - py * dx) > hw + Rad(d)) continue;
                lzHits.Add((along, d));
            }
            if (lzHits.Count > cap) lzHits.Sort((a, b) => a.along.CompareTo(b.along));   // 🔫 11-15 가까운 것부터
            int n = 0; bool cut = false; if (rot == 0) LzReach = LzLen; else cut = true;   // 측면 광선은 LzReach 를 안 건드림
            foreach (var (along, d) in lzHits)
            {
                if (d.dead) continue;
                bool gate = d.sig == GateSig; if (!gate && n >= cap) { if (!cut) { cut = true; LzReach = along; } continue; }   // 관문은 늘 맞는다
                int dmg = RoundP(gate ? per * LzGateK : per); if (dmg <= 0) continue;   // 🔫 11-15 관문 배수
                if (!gate) n++;
                any = true; if (gate) { DbgLzGateN++; DbgLzGateD += dmg; } Hit(d, dmg, 0, true);
            }
            if (any) OnHit(0.2);
        }
        /// <summary>🔫 11-15 사장님 「형태 바꾸는 순간 갑자기 팍」 — 레이저는 피해를 깎아도 화면 끝까지 한 줄을 다 태워 달에서 형태 없이보다 ×30 · 손에 덜 익었을 땐 가까운 잔해 몇 개만 꿰뚫는다 (전용 칸 · 행성마다 늘어 다 익으면 끝까지)</summary>
        public static double LzSlow0 = 1.5;   // 🔫 11-15 손에 덜 익었을 때 충전 더 느리게 (1.5 = 막 쥐었을 때 ×2.5 · 다 익으면 ×1 · 피해 0.3 + 꿰뚫기 1~8 + 감속 1 = 형태 없이 대비 ×0.39 · 2~12 + 1.5 + 피해 0.4 = ×1.00)
        public static double LzPierce0 = 2, LzPierceFull = 40;   // 🔫 11-15 손에 막 쥐었을 때 2개 → 다 익기 직전 40개 (그 사이는 제곱 곡선 · 다 익으면 끝까지 · 전 12개 곱 곡선)
        public int LzPierce { get { double q = FormRaw; if (q <= 0 || LzPierce0 >= LzPierceFull) return int.MaxValue; return (int)Math.Round(LzPierce0 * Math.Pow(LzPierceFull / LzPierce0, (1 - q) * (1 - q))); } }   // GPT 「다 익는 순간 12 → 끝까지로 뜀」 — 제곱 곡선 2 · 2.4 · 4.2 · 10.8 · (끝 무렵 40) → 끝까지
        /// <summary>마지막 빔이 실제로 닿은 거리 (꿰뚫기 상한에 걸리면 그 앞 · 그림이 쓸 수 있게)</summary>
        public double LzReach = LzLen;

        /// <summary>전탄 발사 · 한 발 더 같은 「기본 공격 한 번」 — 레이저선은 짧은 빔 한 번 (태우기 셋 몫)</summary>
        void LzStrike() { var r = R; LzBurn(3); Emit(SwEv.Strike, r.ax, r.ay, LzHalfW, 1); }
    }
}
