using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public class Holo { public double x, y, t, next, mul, tx, ty; }

    // 🔫 11-05 사장님 「보조 무기 중 배 무기랑 겹치는 건 다른 걸로」 — 레이저 · 번개 · 냉동 빔 · 분열탄을 빼고 셋 (사장님이 고름)
    //    자리는 그대로: 1 궤도 포격 (옛 레이저) · 2 전자 채찍 (옛 번개) · 5 홀로 포대 (옛 냉동 빔) · 6 분열탄은 뺌 (Retired)
    public sealed partial class SweepSim
    {
        // ☄ 궤도 포격 — 잠시 뒤 하늘에서 빛기둥이 떨어져 크게 터진다
        public static double OrbDelay = 0.6, OrbK = 2.2;
        public double OrbR => (44 + 0.3 * ClawR) * (Lv("w_orb_u") >= 1 ? 1.3 : 1) * (1 + 0.15 * We("orb")) * (Lv("w_orb_x") > 0 ? 1.3 : 1) * BlastK;   // 폭발 범위 칸 · 부품도 먹게 (11-05)
        void Orbital()
        {
            var r = R; double x = r.ax, y = r.ay, rad = OrbR, dk = OrbK * wMul * (1 + 0.15 * We("orb")) * clickMul;
            int u = Lv("w_orb_u"); bool awk = Awk("orb", FamBlast);
            void Drop(double px, double py, double t, double R0, double k)
            {
                r.pend.Add(new Blast { x = px, y = py, t = t, R = R0, dk = k, wid = 1 });
                Emit(SwEv.Orb, px, py, R0, 0, null, t);                             // 화면: 과녁 표시 → t초 뒤 빛기둥
            }
            Drop(x, y, OrbDelay, rad, dk);
            if (u >= 2) Drop(x + Rnd(-40, 40), y + Rnd(-28, 28), OrbDelay + 0.25, rad * 0.8, dk * 0.7);   // 한 발 더
            if (We("orb") >= 3) for (int k = 0; k < 4; k++) { double a = k * Math.PI / 2 + Rnd(-0.3, 0.3); Drop(x + Math.Cos(a) * rad * 1.3, y + Math.Sin(a) * rad * 1.3 * Tilt, OrbDelay + 0.12 + k * 0.05, rad * 0.5, dk * 0.4); }
            if (awk) for (int k = 1; k <= 3; k++) r.pend.Add(new Blast { x = x, y = y, t = OrbDelay + 0.5 * k, R = rad * 0.6, dk = dk * 0.35, wid = 1 });   // 각성 — 떨어진 자리가 세 번 더 터진다
            OnHit(0.5);
        }

        // ⚡ 전자 채찍 — 조준점에서 빛 채찍이 반원을 그리며 휘둘러 닿는 잔해를 모두 벤다
        public static double WhipK = 0.9;
        public double WhipR => (80 + 0.4 * ClawR) * (Lv("w_whip_u") >= 1 ? 1.3 : 1) * (1 + 0.15 * We("whip")) * (Lv("w_whip_x") > 0 ? 1.3 : 1) * (FamT(FamShock) >= 2 ? 1.3 : 1) * (1 + Part("whip"));
        void Whip()
        {
            var r = R; double cx = r.ax, cy = r.ay, rad = WhipR, a0 = Math.Atan2(cy - ShipY, cx - ShipX);
            int u = Lv("w_whip_u"); bool awk = Awk("whip", FamShock), any = false, crit = Rnd() < Crit;
            int dmg = Math.Max(1, RoundP(Pow * WhipK * wMul * (1 + 0.15 * We("whip")) * (crit ? CritX : 1)));
            int passes = u >= 2 ? 2 : 1;
            for (int ps = 0; ps < passes; ps++)
                for (int ji = 0, jn = r.junk.Count; ji < jn && ji < r.junk.Count; ji++)
                {
                    var d = r.junk[ji]; if (d.dead) continue;
                    double dx = d.x - cx, dy = (d.y - cy) / Tilt, dd = Math.Sqrt(dx * dx + dy * dy);
                    if (dd > rad + Rad(d)) continue;
                    if (!awk) { double da = Math.Atan2(dy, dx) - a0; while (da > Math.PI) da -= 2 * Math.PI; while (da < -Math.PI) da += 2 * Math.PI; if (Math.Abs(da) > Math.PI / 2 && dd > Rad(d) + 10) continue; }
                    any = true; pierce = awk; Hit(d, dmg, 0, true); pierce = false;
                }
            Emit(SwEv.Whip, cx, cy, rad, (awk ? 1 : 0) + (passes > 1 ? 2 : 0), null, a0);
            if (We("whip") >= 3) r.pend.Add(new Blast { x = cx + Math.Cos(a0) * rad, y = cy + Math.Sin(a0) * rad * Tilt, t = 0.12, R = 30, dk = 0.6 * wMul, wid = 2 });   // 3단계 — 채찍 끝이 터진다
            if (any && crit) Emit(SwEv.Crit, cx, cy - 20);
            if (any) OnHit(0.5);
        }

        // 🛰 홀로 포대 — 조준점 옆에 반투명 포대가 잠시 나타나 근처 잔해를 쏜다
        public static double HoloT = 3, HoloGap = 0.35, HoloK = 0.4, HoloRange = 150;
        public int HoloMax => 1 + (Lv("w_holo_u") >= 2 ? 1 : 0) + (Lv("w_holo_x") > 0 ? 1 : 0);
        public IReadOnlyList<Holo> Holos => R == null ? (IReadOnlyList<Holo>)Array.Empty<Holo>() : R.holos;
        void HoloSpawn()
        {
            var r = R; double a = Rnd(0, Math.PI * 2);
            var h = new Holo { x = r.ax + Math.Cos(a) * 46, y = r.ay + Math.Sin(a) * 46 * Tilt, t = HoloT + (Lv("w_holo_u") >= 1 ? 1 : 0) + Part("holo"), next = 0.15, mul = wMul, tx = r.ax, ty = r.ay };
            if (r.holos.Count >= HoloMax) r.holos.RemoveAt(0);
            r.holos.Add(h);
            Emit(SwEv.Holo, h.x, h.y, 0, 0);
        }
        void HoloTick(double dt)
        {
            var r = R; if (r.holos.Count == 0) return;
            double range = HoloRange * (1 + 0.15 * We("holo")), gap = HoloGap * (Awk("holo", FamDrone) ? 0.5 : 1);
            for (int i = r.holos.Count - 1; i >= 0; i--)
            {
                var h = r.holos[i]; h.t -= dt; h.next -= dt;
                if (h.t <= 0)
                {
                    if (We("holo") >= 3) r.pend.Add(new Blast { x = h.x, y = h.y, t = 0.01, R = 40, dk = 1.0 * h.mul, wid = 5 });   // 3단계 — 사라질 때 터진다
                    Emit(SwEv.Holo, h.x, h.y, 0, 1); r.holos.RemoveAt(i); continue;
                }
                if (h.next > 0) continue;
                h.next = gap;
                Junk best = null; double bd = range * range;
                foreach (var d in r.junk) { if (d.dead || d.fade < 0.6) continue; double dx = d.x - h.x, dy = d.y - h.y, dd = dx * dx + dy * dy; if (dd < bd) { bd = dd; best = d; } }
                if (best == null) continue;
                h.tx = best.x; h.ty = best.y;
                int sv = dmgCat; dmgCat = 5;
                Hit(best, Math.Max(1, RoundP(Pow * HoloK * h.mul * (1 + 0.15 * We("holo")))), 0, true);
                dmgCat = sv;
                Emit(SwEv.Holo, h.x, h.y, 0, 2, null, best.x, best.y);
            }
        }
    }
}
