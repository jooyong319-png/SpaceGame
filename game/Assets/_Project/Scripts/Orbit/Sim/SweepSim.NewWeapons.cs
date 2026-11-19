using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public class Holo { public double x, y, t, next, mul, tx, ty, idle; }   // idle = 쏠 게 없이 선 시간 (11-15 2차 재배치)

    // 🔫 11-05 사장님 「보조 무기 중 배 무기랑 겹치는 건 다른 걸로」 — 레이저 · 번개 · 냉동 빔 · 분열탄을 빼고 셋 (사장님이 고름)
    //    자리는 그대로: 1 궤도 포격 (옛 레이저) · 2 전자 채찍 (옛 번개) · 5 홀로 포대 (옛 냉동 빔) · 6 분열탄은 뺌 (Retired)
    public sealed partial class SweepSim
    {
        // ☄ 궤도 포격 — 잠시 뒤 하늘에서 빛기둥이 떨어져 크게 터진다
        public static double OrbDelay = 0.6, OrbK = 2.2, OrbRK = 0.85;   // ☄ 11-15 3차 포격 범위 ×0.85 — 어느 형태든 잔해 몫 38~46% 로 혼자 일을 다 했다 (분열 45.8%) · 피해 OrbK 2.2 → 2.0 · 발동률 0.12 → 0.09 는 몫이 1%p 밖에 안 줄어(남는 피해) 범위로 · 그만큼 기뢰 파편으로
        public double OrbR => OrbRK * (44 + 0.3 * ClawR) * (Lv("w_orb_u") >= 1 ? 1.3 : 1) * (1 + 0.15 * We("orb")) * (Lv("w_orb_x") > 0 ? 1.3 : 1) * BlastK;   // 폭발 범위 칸 · 부품도 먹게 (11-05)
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
            for (int extra = 0; extra < (u >= 2 ? 1 : 0) + (int)GearWeaponLine(1, "shots"); extra++) Drop(x + Rnd(-40, 40), y + Rnd(-28, 28), OrbDelay + 0.25 + extra * 0.1, rad * 0.8, dk * 0.7);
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
            int passes = Math.Min(3, (u >= 2 ? 2 : 1) + (int)GearWeaponLine(2, "chain"));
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
        public static double HoloT = 5, HoloGap = 0.25, HoloK = 2.0, HoloRange = 300; public static int HoloSpread = 5;   // 🛰 11-15 2차 사거리 190 → 300 (쏠 때 사거리 안 잔해가 평균 1.9개 · 판이 성기다) · 한 발 1.2 → 2.0 · 표적 3 → 5 (재배치 · 빽빽한 곳 뒤에도 잔해 몫 1.9% · 조건부 최대 2대 × 5 × 2.0 ÷ 0.25 = 초당 80×Pow 지만 표적이 다 있을 때만 · 봇 몫으로 확인)   // 🛰 11-15 사장님 「포탑 설치하는 건 애매 · 더 강화」 — 유지 3 → 5초 · 연사 0.35 → 0.25 · 한 발 0.4 → 0.6 · 사거리 150 → 190 (봇 피해 몫 0~0.5%) · 한 발 0.6 → 1.2 · 한 발에 가까운 3개 (단일 표적이라 잔해 몫 1.1% 에 그쳤다)
        public int HoloMax => 2 + (Lv("w_holo_u") >= 2 ? 1 : 0) + (Lv("w_holo_x") > 0 ? 1 : 0) + (int)GearWeaponLine(5, "turret");
        public static long DbgHoloS, DbgHoloF, DbgHoloIdle, DbgHoloTick, DbgHoloMove, DbgHoloPick, DbgHoloAll;
        readonly List<(double dd, Junk d)> holoPick = new List<(double dd, Junk d)>();   // 📊 봇 진단 — 홀로 포대 깔림 · 발사
        public IReadOnlyList<Holo> Holos => R == null ? (IReadOnlyList<Holo>)Array.Empty<Holo>() : R.holos;
        void HoloSpawn()
        {
            var r = R; double a = Rnd(0, Math.PI * 2); DenseSpot(r.ax, r.ay, HoloSpot * Math.Max(1, RadK), 60 * Math.Max(1, RadK), 6, out double sx, out double sy);   // 🛰 11-15 2차 — 둘레 빽빽한 곳 옆에 (조준점은 주포가 이미 쓸어 비어 있다)
            var h = new Holo { x = sx + Math.Cos(a) * 46, y = sy + Math.Sin(a) * 46 * Tilt, t = HoloT + (Lv("w_holo_u") >= 1 ? 1 : 0) + Part("holo"), next = 0.15, mul = wMul, tx = r.ax, ty = r.ay };
            if (r.holos.Count >= HoloMax)
            {   // 🛰 11-15 다 깔렸으면 지우지 않고 — 있는 포대가 곧바로 한 발씩 · 시간 연장 (전: 앞 포대를 지워 발동이 잦을수록 포대가 1초도 못 살았다 · 깔림 8.8만 번에 발사 25만 = 포대당 2.9발)
                Holo far = null; double fd = -1;
                foreach (var o in r.holos) { o.next = 0; o.t = Math.Max(o.t, h.t * 0.6); double ex = o.x - r.ax, ey = o.y - r.ay, ee = ex * ex + ey * ey + o.idle * 1e6; if (ee > fd) { fd = ee; far = o; } }
                if (far != null) HoloMove(far, h.x, h.y);   // 🛰 11-15 2차 — 조준점에서 가장 먼(빈 곳에 오래 선) 포대 하나는 새 자리로 (전: 깔린 자리에 남아 56% 시간을 빈 곳에서 놀았다 · 잔해 몫 1.2%)
                return;
            }
            r.holos.Add(h); DbgHoloS++;
            Emit(SwEv.Holo, h.x, h.y, 0, 0);
        }
        public static double HoloIdleMove = 0.5, HoloSpot = 200;   // 🛰 11-15 2차 — 쏠 게 없이 이만큼 서 있으면 조준점 옆으로 옮겨 간다
        void HoloMove(Holo h, double x, double y)
        {
            Emit(SwEv.Holo, h.x, h.y, 0, 1);                                    // 옛 자리 — 사라짐
            h.x = x; h.y = y; h.idle = 0; h.next = Math.Min(h.next, 0.1); DbgHoloMove++;
            Emit(SwEv.Holo, h.x, h.y, 0, 0);                                    // 새 자리 — 나타남
        }
        void HoloTick(double dt)
        {
            var r = R; if (r.holos.Count == 0) return;
            double range = HoloRange * Math.Max(1, RadK) * (1 + 0.15 * We("holo")), gap = HoloGap * (Awk("holo", FamDrone) ? 0.5 : 1);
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
                holoPick.Clear();
                foreach (var d in r.junk) { if (d.dead) continue; double dx = d.x - h.x, dy = d.y - h.y, dd = dx * dx + dy * dy; if (dd < range * range) DbgHoloAll++; if (d.fade < 0.35) continue;   /* 🛰 11-15 2차 0.6 → 0.35 (폭발 · 기뢰와 같게 · 사거리 안 잔해 7.2개 중 2/3 가 막 스며드는 중이라 못 쐈다) */ if (dd < range * range) holoPick.Add((dd / (1 + Math.Log(1 + d.hp)) + (d.sig >= GateSig ? 1e9 : 0), d)); }   // 🛰 11-15 단단한 것 먼저 (가까운 조각만 쏴 잔해 몫 1%) · 관문 · 생성기는 다른 게 없을 때만 (크고 가까워 관문만 쏘다 1/6 이 됐다)
                DbgHoloTick++;
                if (holoPick.Count == 0)
                {   // 📊 11-15 빈 곳에 선 포대 → 2차: 조금 서 있다가 조준점 옆으로
                    DbgHoloIdle++; h.idle += gap;
                    if (h.idle >= HoloIdleMove) { double a = Rnd(0, Math.PI * 2); DenseSpot(r.ax, r.ay, HoloSpot * Math.Max(1, RadK), 60 * Math.Max(1, RadK), 6, out double sx, out double sy); HoloMove(h, sx + Math.Cos(a) * 46, sy + Math.Sin(a) * 46 * Tilt); }
                    continue;
                }
                h.idle = 0;
                holoPick.Sort((p, q) => p.dd.CompareTo(q.dd));
                var best = holoPick[0].d; h.tx = best.x; h.ty = best.y; DbgHoloF++; DbgHoloPick += holoPick.Count;
                int sv = dmgCat; dmgCat = 5;
                for (int k = 0; k < Math.Min(HoloSpread, holoPick.Count); k++)
                {   // 🛰 11-15 산탄 — 가까운 셋 (첫 줄기만 그림 · 둘째부터 가는 줄)
                    var tg = holoPick[k].d; if (tg.dead) continue;
                    Hit(tg, Math.Max(1, RoundP(Pow * HoloK * h.mul * (1 + 0.15 * We("holo")) / (tg.sig == GateSig ? 6 : 1))), 0, true);   // 🛰 11-15 관문엔 다른 보조 무기처럼 1/6 (주포 몫 src 0 으로 맞혀 관문에 통째로 들어갔다)
                    if (k > 0) Emit(SwEv.Bolt, h.x, h.y, 0, 0, null, tg.x, tg.y);
                }
                dmgCat = sv;
                Emit(SwEv.Holo, h.x, h.y, 0, 2, null, best.x, best.y);
            }
        }
    }
}
