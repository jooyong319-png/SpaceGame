using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🔫 11-08 사장님 「스킬 개수를 늘려야 · 주포 쪽으로 · 다양하게 · 재활용은 보조 무기도 세지니 안 됨」 (GPT 안 14칸)
    //    ★ 주포 특화(t_main) 아래에만 있고, 주포로 맞히거나 부쉈을 때만 나간다 — 보조 무기 길은 이 칸을 살 수 없다
    public sealed partial class SweepSim
    {
        bool MG => Lv("t_main") > 0;
        int shotSeq, markShot = -1, pushShot = -1;                                   // 한 번의 사격 기준 (GPT 위험 ① — 레이저 틱 · 여러 발이 발동을 독점하지 않게)
        readonly List<(double x, double y, double t)> embers = new List<(double, double, double)>();
        Junk linkA, linkB; int linkShotA = -1; double linkT, goldT, droneCd, coreT; int coreHits; double echoT;
        void MainShotBegin() { shotSeq++; }

        /// <summary>주포로 맞힐 때 — 표적 낙인 · 충격 밀치기 · 냉각 탄흔 · 빙결 파쇄 · 전하 연결 · 전하 도약 · 궤적 점화 · 드론 협공 · 핵심 노출</summary>
        bool mgInner;                                                                 // 파생 피해(파편 · 방전 · 연결선 · 전조)는 다시 효과를 일으키지 않는다 (GPT 위험 ①)
        int MgHit(Junk d, int dmg)
        {
            if (mgInner) return dmg;
            mgInner = true; try { return MgHitIn(d, dmg); } finally { mgInner = false; }
        }
        int MgHitIn(Junk d, int dmg)
        {
            var r = R; bool gate = d.sig == GateSig;
            int lv;
            if ((lv = Lv("mg_core")) > 0 && gate)
            {   // 🛰 핵심 노출 — 관문에 15번 맞히면 3초 약점
                if (r.t < coreT) dmg = (int)Math.Min(DmgCap, Math.Round(dmg * (1.5 + 0.5 * lv)));
                else if (++coreHits >= 15) { coreHits = 0; coreT = r.t + 3; Emit(SwEv.Pop, d.x, d.y - 40, 0, 6, Loc.T("핵심 노출!")); Emit(SwEv.Ring, d.x, d.y, 70, 2); }
            }
            if ((lv = Lv("mg_mark")) > 0)
            {   // 🎯 표적 낙인 — 사격마다 첫 대상에 낙인 · 낙인 찍힌 걸 다음 사격으로 맞히면 터짐
                if (d.mk > 0 && d.mk != shotSeq) { d.mk = 0; r.pend.Add(new Blast { x = d.x, y = d.y, t = 0.05, R = 30 + 10 * lv, dk = 0.5 * lv }); Emit(SwEv.Pop, d.x, d.y - 20, 0, 4, Loc.T("낙인 폭발")); }
                else if (markShot != shotSeq && !gate) { markShot = shotSeq; d.mk = shotSeq; }
            }
            if (Lv("mg_push") > 0 && pushShot != shotSeq)
            {   // 💥 충격 밀치기 — 사격마다 첫 대상 하나를 바깥으로 튕긴다 · 관문엔 충격 피해
                pushShot = shotSeq;
                if (gate) dmg = (int)Math.Min(DmgCap, Math.Round(dmg * 1.25));
                else if (!Types[d.k].big && !d.convoy) { double ex = d.x - EX, ey = d.y - EY, L = Math.Sqrt(ex * ex + ey * ey) + 1e-6; d.free = true; d.vx = ex / L * 220; d.vy = ey / L * 220; d.capT = 1.2; Emit(SwEv.Ring, d.x, d.y, 26, 1); }
            }
            if ((lv = Lv("mg_shard")) > 0 && d.frz > 0)
            {   // 🧊 빙결 파쇄 — 언 것을 맞히면 냉기를 써서 둘레로 얼음 파편
                d.frz = 0; Emit(SwEv.Shatter, d.x, d.y, 0, 1); int n = 0;
                foreach (var q in r.junk.ToArray()) { if (q.dead || q == d || n >= 3 + lv) continue; double ex = q.x - d.x, ey = q.y - d.y; if (ex * ex + ey * ey > 55 * 55 || q.sig == GateSig && !GateReady) continue; n++; Emit(SwEv.Bolt, d.x, d.y, 0, 0, null, q.x, q.y); Hit(q, Math.Max(1, RoundP(Pow * 0.5)), 0, false); }
            }
            else if ((lv = Lv("mg_chill")) > 0 && !gate && Rnd() < 0.2 * lv) { d.frz = Math.Max(d.frz, 0.9); Emit(SwEv.Shatter, d.x, d.y, 0, 1); }   // ❄ 냉각 탄흔
            if (Lv("mg_link") > 0 && !gate)
            {   // ⚡ 전하 연결 — 서로 다른 사격으로 맞힌 둘을 잇는다 · 전하 도약: 이은 것을 맞히면 반대쪽에 방전
                if (Lv("mg_arc") > 0 && (d == linkA || d == linkB)) { var o = d == linkA ? linkB : linkA; if (o != null && !o.dead) { Emit(SwEv.Bolt, d.x, d.y, 0, 1, null, o.x, o.y); Hit(o, Math.Max(1, RoundP(Pow * 1.5)), 0, false); } }
                else if (linkShotA != shotSeq) { linkB = linkA; linkA = d; linkShotA = shotSeq; }
            }
            if ((lv = Lv("mg_ember")) > 0)
                for (int i = embers.Count - 1; i >= 0; i--) { var e = embers[i]; double ex = e.x - d.x, ey = e.y - d.y; if (ex * ex + ey * ey < 34 * 34) { embers.RemoveAt(i); r.pend.Add(new Blast { x = e.x, y = e.y, t = 0.05, R = 40, dk = 0.6 * lv }); } }   // 🔥 궤적 점화
            if (Lv("mg_drone") > 0 && DronesOn && r.t >= droneCd && !gate) { droneCd = r.t + 3; r.rushT = 1.5; r.rushX = d.x; r.rushY = d.y; Emit(SwEv.Ring, d.x, d.y, 34, 2); }   // 🛸 드론 협공
            return dmg;
        }
        /// <summary>주포로 부쉈을 때 — 잔해 압축 · 압축 붕괴 · 궤적 점화 · 각성 잔향</summary>
        void MgKill(Junk d)
        {
            var r = R; int lv;
            if (Lv("mg_crush") > 0 && (Types[d.k].big || d.max >= 5))
            {   // 🌀 잔해 압축 — 큰 잔해가 줄어들며 둘레를 끌어모음
                foreach (var q in r.junk) { if (q.dead || q.sig == GateSig || Types[q.k].big) continue; double ex = d.x - q.x, ey = d.y - q.y; if (ex * ex + ey * ey > 90 * 90) continue; q.free = true; q.vx = ex * 2.2; q.vy = ey * 2.2; q.capT = 0.6; }
                Emit(SwEv.Ring, d.x, d.y, 90, 3);
                if ((lv = Lv("mg_collapse")) > 0) r.pend.Add(new Blast { x = d.x, y = d.y, t = 0.35, R = 50, dk = 0.8 * lv });   // 압축 붕괴
            }
            if (Lv("mg_ember") > 0) { embers.Add((d.x, d.y, r.t + 3)); if (embers.Count > 6) embers.RemoveAt(0); }
            if ((lv = Lv("mg_echo")) > 0 && r.t < echoT) r.pend.Add(new Blast { x = d.x, y = d.y, t = 0.1, R = 26, dk = 0.4 * lv });   // ✨ 각성 잔향
        }
        /// <summary>판마다 — 전하 연결선 피해 · 회수 표식 · 불씨 수명</summary>
        void MgTick(double dt)
        {
            var r = R; if (!MG) return; int lv;
            embers.RemoveAll(e => e.t < r.t);
            mgInner = true; try { MgTickIn(dt, r); } finally { mgInner = false; }
        }
        void MgTickIn(double dt, SweepRun r)
        {
            int lv;
            if ((lv = Lv("mg_link")) > 0 && linkA != null && linkB != null && !linkA.dead && !linkB.dead && (linkT -= dt) <= 0)
            {
                linkT = 0.5; Emit(SwEv.Bolt, linkA.x, linkA.y, 0, 0, null, linkB.x, linkB.y);
                double ax = linkA.x, ay = linkA.y, bx = linkB.x - ax, by = linkB.y - ay, L2 = bx * bx + by * by + 1e-6;
                foreach (var q in r.junk.ToArray())
                {
                    if (q.dead || q == linkA || q == linkB || q.sig == GateSig) continue;
                    double u = Math.Max(0, Math.Min(1, ((q.x - ax) * bx + (q.y - ay) * by) / L2)), ex = ax + bx * u - q.x, ey = ay + by * u - q.y;
                    if (ex * ex + ey * ey < 16 * 16) Hit(q, Math.Max(1, RoundP(Pow * 0.3 * lv)), 0, false);
                }
            }
            if ((lv = Lv("mg_gold")) > 0 && (goldT -= dt) <= 0)
            {   // 💰 회수 표식 — 6초마다 잔해 하나에 금빛 표식 · 주포로 부수면 값 ×(1+단계)
                goldT = 6; Junk pick = null; int seen = 0;
                foreach (var q in r.junk) { if (q.dead || q.sig == GateSig || q.gm > 0 || q.fade < 0.9) continue; if (rng.Next(++seen) == 0) pick = q; }
                if (pick != null) { pick.gm = 1; Emit(SwEv.Pop, pick.x, pick.y - 20, 0, 4, Loc.T("회수 표식")); }
            }
        }
        /// <summary>✨ 각성 전조 — 게이지가 찬 순간 조준점 둘레를 밀고 친다</summary>
        void MgOmen()
        {
            var r = R; if (Lv("mg_omen") <= 0) return;
            mgInner = true; try {
            Emit(SwEv.Ring, r.ax, r.ay, 120, 2);
            foreach (var q in r.junk.ToArray()) { if (q.dead || q.sig == GateSig && !GateReady) continue; double ex = q.x - r.ax, ey = q.y - r.ay; if (ex * ex + ey * ey > 120 * 120) continue; Hit(q, Math.Max(1, RoundP(Pow)), 0, false); }
            } finally { mgInner = false; }
        }
        void MgReset() { embers.Clear(); linkA = linkB = null; linkShotA = markShot = pushShot = -1; linkT = goldT = droneCd = coreT = echoT = 0; coreHits = 0; }
    }
}
