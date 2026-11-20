using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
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
    }
}
