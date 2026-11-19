using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 집속 광선은 표적 하나의 열을 쌓고 파괴 직후 다음 표적으로 이어진다.
    public sealed partial class SweepSim
    {
        public const int LaserShip = 7;
        public static double LzChargeT = 1.0, LzBeamT = 0.6, LzTickT = 0.01, LzK = 25, LzGateK = 0.05;   // 11-19 봇 40씨앗: LzK 30 · 관문 0.6 → 25 · 0.9 (완납 111 → 124분 · 파산 2 → 1 · 다른 형태 가운데)
        public static double LzHeatMax = 5, LzHeatRamp = 1.5, LzFocusK = 0.5, LzGateZK = 0.9;   // 외행성(목성 뒤) 증폭 — 잔해 × (1 + LzFocusK·z²) · 관문 × (1 + LzGateZK·z³) · z = 열린 구역 − 8
        public static double LzGearFocus = 0.35, LzGearGate = 0.35;   // 11-20 장비 규칙일 때만 외행성 증폭(LzFocusK · LzGateZK)에 곱함 (레이저 16씨앗: 1 → 마지막 행성 68분 · 0.35 → 81분 · 0.2 는 파산 56%)
        public static double LzSlow0 = 0, LzPierce0 = 1, LzPierceFull = 1; // 이전 도구의 공개 설정 유지
        public const double LzLen = 1600;
        public bool LzAuto = true;
        public bool LzHeld => LzAuto || !ManualFire || FireHeld || MouseHeld;
        public double LzCharge => R == null ? 0 : R.lzCharge;
        public bool LzBeaming => R != null && R.lzBeam > 0 && R.lzTarget != null && !R.lzTarget.dead;
        public double LzBeamLeft => LzBeaming ? 1 : 0;
        public double LzTargetX => R?.lzTarget?.x ?? ShipX;
        public double LzTargetY => R?.lzTarget?.y ?? ShipY;
        public double LzHeat => R == null ? 1 : Math.Max(1, R.lzHeat);
        public double LzHalfW => (1.5 + 2.5 * LzCharge) * (R != null && R.lzAwkT > 0 ? 3 : 1);
        public double LzReach = LzLen;
        public int LzPierce => 1;
        public double LzRateF { get { double over = Lv("c_over") > 0 && R != null && R.fuel < 5 ? 0.5 : 1; return Math.Max(0.05, FormGapK * (1 + LzSlow0 * FormRaw) * SkGapK * over * Rate(0) / (1 + SpinMax * SpinFrac) * (1 - Math.Min(0, Part("rate"))) * (1 - 0.06 * Lv("m2_rate")) / (1 + Part("charge") + GearCurrentLine("charge") + GearCurrentLine("rate"))); } }
        public double LzBeamMul => 1 / LzRateF;
        public static long DbgLzBurn, DbgLzGateN;
        public static double DbgLzGateD;

        Junk LzNearest(double x, double y, double radius, HashSet<Junk> skip = null, bool junkOnly = false)
        {
            Junk best = null; double distance = radius * radius;
            foreach (var d in R.junk)
            {
                if (d.dead || junkOnly && d.sig == GateSig || d.fade < 0.5 || d.sig == GateSig && !GateReady || skip != null && skip.Contains(d)) continue;
                double dx = d.x - x, dy = d.y - y, q = dx * dx + dy * dy;
                if (q < distance) { distance = q; best = d; }
            }
            return best;
        }
        void LzLock()
        {
            var r = R; var old = r.lzTarget;
            bool valid = old != null && !old.dead && r.junk.Contains(old) && (old.sig != GateSig || GateReady);
            var next = GateReady ? GateJunk : null;
            if (next == null || next.dead) next = valid ? old : LzNearest(r.ax, r.ay, LzLen);
            if (next != old)
            {
                r.lzHeat = old != null && old.dead ? 1 + (LzHeat - 1) * Math.Min(0.9, 0.5 + 0.1 * FLv('a')) : 1;
                r.lzTarget = next;
            }
            r.lzBeam = next == null ? 0 : LzBeamT;
            r.lzCharge = next == null ? 0 : LzHeat / LzHeatMax;
            double dx = LzTargetX - ShipX, dy = LzTargetY - ShipY;
            LzReach = next == null ? 0 : Math.Sqrt(dx * dx + dy * dy);
        }
        void LaserShipTick(double dt)
        {
            var r = R;
            r.lzAwkT = Math.Max(0, r.lzAwkT - dt);
            if (!LzHeld || r.fuel <= 0) { r.lzTarget = null; r.lzBeam = r.lzCharge = r.lzTick = 0; r.lzHeat = 1; LzReach = 0; return; }
            r.lzProc -= dt;
            if (r.lzProc <= 0) { r.lzProc += Gap; Procs(); } // 보조 무기는 빔 틱과 독립된 기존 주기
            LzLock();
            if (!LzBeaming) { r.lzHeat = 1; r.lzTick = 0; DbgRest++; return; }
            r.fuel = Math.Max(0, r.fuel - ShotFuel * dt * (1 - 0.08 * Lv("m2_fuel"))); r.lastShot = r.t;
            r.lzHeat = Math.Min(LzHeatMax, LzHeat + dt * LzHeatRamp * (1 + 0.5 * FLv('c')));
            r.lzCharge = r.lzHeat / LzHeatMax;
            r.lzShot -= dt;
            if (r.lzShot <= 0) { r.lzShot += 0.5 * LzRateF; DbgFire++; MainShotBegin(); MainShotAfter(); }
            r.lzTick -= dt;
            while (r.lzTick <= 0 && LzBeaming)
            {
                r.lzTick += LzTickT;
                LzBurn(LzTickT / (0.5 * LzRateF));
                LzLock(); // 파괴된 표적은 같은 틱에 교체
            }
        }
        void LzHit(Junk d, double power)
        {
            if (d == null || d.dead) return;
            bool gate = d.sig == GateSig;
            int damage = RoundP(power * (gate ? LzGateK * (1 + Math.Pow(Math.Max(0, ZoneOpen - 8), 3) * LzGateZK * (S.gearV > 0 ? LzGearGate : 1)) : 1));
            if (damage <= 0) return;
            if (gate) { DbgLzGateN++; DbgLzGateD += damage; }
            double x = d.x, y = d.y;
            Hit(d, damage, 0, true);
            if (!d.dead) return;
            LzDroplets(d, x, y, power);
        }
        void LzDroplets(Junk d, double x, double y, double power)
        {
            var used = new HashSet<Junk> { d };
            for (int i = 0; i < 2 + FLv('b'); i++)
            {
                var q = LzNearest(x, y, 180 + ClawR, used, true);
                if (q == null) break;
                used.Add(q);
                Emit(SwEv.Bolt, x, y, 0, 7, null, q.x, q.y);
                Hit(q, Math.Max(1, RoundP(power * 0.2)), 0, false); // 용융 방울은 재귀 폭발 없이 작은 피해
            }
        }
        void LzBurn(double mul)
        {
            LzLock(); if (!LzBeaming) return;
            var r = R; DbgLzBurn++;
            double focus = 1 + LzFocusK * (S.gearV > 0 ? LzGearFocus : 1) * Math.Pow(Math.Max(0, ZoneOpen - 8), 2); // 외행성의 두꺼운 잔해를 자르는 집속 증폭
            double power = Pow * LzK * focus * mul * LzHeat * (Rnd() < Crit ? CritX : 1) * (1 + 0.1 * Lv("c_double") + Part("dbl"));
            var target = r.lzTarget;
            var sides = new List<Junk>();
            if (r.lzAwkT > 0)
            {
                var used = new HashSet<Junk> { target };
                for (int i = 0; i < 2; i++) { var q = LzNearest(target.x, target.y, LzLen, used); if (q == null) break; used.Add(q); sides.Add(q); }
            }
            LzHit(target, power * (r.lzAwkT > 0 ? 2 : 1));
            if (!target.dead && LzHeat >= 2 && (r.lzMelt -= LzTickT) <= 0) { r.lzMelt = 0.1; LzDroplets(target, target.x, target.y, power); } // 가열된 표면의 용융 방울로 관문 둘레 잔해도 절단
            foreach (var q in sides) { if (q.dead) continue; Emit(SwEv.Bolt, ShipX, ShipY, 0, 8, null, q.x, q.y); LzHit(q, power); }
            OnHit(0.2);
        }
        void LzStrike() { LzLock(); if (!LzBeaming) return; double x = LzTargetX, y = LzTargetY; LzBurn(1); LzLock(); Emit(SwEv.Strike, x, y, LzHalfW, 1); }
    }
}
