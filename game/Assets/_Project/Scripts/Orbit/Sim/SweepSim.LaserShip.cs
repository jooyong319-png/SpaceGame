using System;

namespace SalvageRun.Orbit.Sim
{
    // 🔴 11-05 사장님 「꾹 누르는 무기 — 어느 정도 누르면 레이저처럼 쭉 나가는」 → 새 배 레이저선 (배 번호 7)
    //    누르고 있으면 충전 → 가득 차면 굵은 빔이 LzBeamT 초 동안 나가며 조준을 따라 쓸어 버린다 · 떼면 충전이 빠르게 빠진다
    //    한 마리 기준 몫은 낡은 청소선 빔과 같게 (충전 1.2 + 빔 1.2 = 2.4초에 화력 4.8배) · 한 줄 관통이 덤
    public sealed partial class SweepSim
    {
        public const int LaserShip = 7;
        public static double LzChargeT = 1.2, LzBeamT = 1.2, LzTickT = 0.1, LzK = 0.4;
        public bool LzAuto = true;                                              // 봇 · 시험은 늘 누른 셈 — 게임은 매 프레임 false 로 넣는다
        public bool LzHeld => LzAuto ? FireHeld : (MouseHeld || ManualFire && FireHeld);
        public double LzCharge => R == null ? 0 : R.lzCharge;
        public bool LzBeaming => R != null && R.lzBeam > 0;
        public double LzBeamLeft => R == null ? 0 : R.lzBeam / LzBeamT;
        public double LzHalfW => 9 + 0.35 * ClawR;                               // 빔 굵기 (반) — 「빔 굵기」 칸(c_rad)
        public const double LzLen = 1600;                                       // 화면 끝까지

        void LaserShipTick(double dt)
        {
            var r = R;
            if (r.lzBeam > 0)
            {
                r.lzBeam -= dt; r.lzTick -= dt; r.lzProc -= dt;
                r.fuel = Math.Max(0, r.fuel - ShotFuel * dt); r.lastShot = r.t;
                while (r.lzTick <= 0) { r.lzTick += LzTickT; LzBurn(1); }
                if (r.lzProc <= 0) { r.lzProc += Gap * 0.5; Procs(); }        // 보조 무기 — 빔이 나가는 동안 기본 공격과 비슷한 빈도로
                if (r.lzBeam <= 0) { r.lzBeam = 0; r.lzCharge = 0; }
                return;
            }
            bool held = LzHeld && r.fuel > 0;
            if (!held) { r.lzCharge = Math.Max(0, r.lzCharge - dt * 3 / LzChargeT); return; }
            r.lzCharge += dt / (LzChargeT * AtkK) * (1 + SpinMax * SpinFrac) * (1 + Part("charge"));   // 🔩 고속 사출구           // 🔥 예열 포신이 있으면 더 빨리 찬다
            r.fuel = Math.Max(0, r.fuel - ShotFuel * dt * 0.5);
            if (r.lzCharge >= 1) { r.lzCharge = 1; r.lzBeam = LzBeamT; r.lzTick = 0; r.lzProc = 0; DbgFire++; }
        }

        /// <summary>빔 한 번 태우기 — 청소선에서 조준 방향으로 화면 끝까지, 굵기 안의 잔해 전부</summary>
        void LzBurn(double mul)
        {
            var r = R;
            double sx = ShipX, sy = ShipY, dx = r.ax - sx, dy = r.ay - sy, L = Math.Sqrt(dx * dx + dy * dy) + 1e-6; dx /= L; dy /= L;
            bool crit = Rnd() < Crit, any = false; double per = Pow * LzK * mul * (crit ? CritX : 1), hw = LzHalfW;
            for (int ji = 0, jn = r.junk.Count; ji < jn && ji < r.junk.Count; ji++)
            {
                var d = r.junk[ji]; if (d.dead) continue;
                double px = d.x - sx, py = d.y - sy, along = px * dx + py * dy;
                if (along < 0 || along > LzLen) continue;
                if (Math.Abs(px * dy - py * dx) > hw + Rad(d)) continue;
                int dmg = RoundP(per); if (dmg <= 0) continue;
                any = true; Hit(d, dmg, 0, true);
            }
            if (any) OnHit(0.2);
        }

        /// <summary>전탄 발사 · 한 발 더 같은 「기본 공격 한 번」 — 레이저선은 짧은 빔 한 번 (태우기 셋 몫)</summary>
        void LzStrike() { var r = R; LzBurn(3); Emit(SwEv.Strike, r.ax, r.ay, LzHalfW, 1); }
    }
}
