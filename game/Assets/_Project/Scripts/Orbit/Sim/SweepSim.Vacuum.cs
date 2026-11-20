using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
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
    }
}
