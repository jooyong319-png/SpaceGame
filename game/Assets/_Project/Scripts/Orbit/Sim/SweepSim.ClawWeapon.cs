using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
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
    }
}
