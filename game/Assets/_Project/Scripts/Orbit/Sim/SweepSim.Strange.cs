using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🌌 11-18 특수 무기 셋 (wiki/plan-arms-1118.md 「GPT 지적으로 바뀐 것」) — 일반 칸 3(WeaponNode · Procs) 과 따로 「특수 칸 3」
    //    무기와 함께 열림: 웜홀 천왕성 · 시간 정지장 카이퍼 벨트 · 초신성 씨앗 태양권 계면 · 성간 공간 도착 = 셋 다 자동 각성 (칸 없음)
    //    발동은 공격 확률(Procs)이 아니라 제 시계로 (형태 · 연사와 상관없이 늘 같은 박자) · 전탄 발사엔 안 낀다 (지속형이라 전탄 0.1초 간격에 겹치면 과함)
    //    화면(Unity)은 Strange 상태를 읽어 그리고, 순간은 SwEv.Worm · Stop · Nova 로 받는다
    public class WormSuck { public Junk d; public double t, sx, sy; }                     // 입구로 빨려 드는 잔해 — t 0 → 1 (위치 보간)
    public class WormShot { public double x, y, vx, vy, life, dmg; public int pierce; public Junk last; }   // 출구에서 나간 탄환 — 선분 충돌
    /// <summary>🌌 한 판의 특수 무기 상태 (화면이 읽는다 · 판이 바뀌거나 다음 행성으로 가면 새로)</summary>
    public sealed class StrangeRun
    {
        public int rank = -1;
        // 🕳 웜홀 — wOn 동안 입구(wIx, wIy) 둘레 wR 안 잔해를 빨아들여 출구(wOx, wOy)에서 (wTx, wTy) 쪽으로 쏜다
        public bool wOn; public double wT, wCd = 2.5, wNext, wIx, wIy, wOx, wOy, wR, wTx, wTy; public int wEaten, wMiss;
        public readonly List<WormSuck> suck = new List<WormSuck>();
        public readonly List<WormShot> shots = new List<WormShot>();
        // ⏸ 시간 정지장 — sOn 동안 (sX, sY) 둘레 sR 안 잔해가 멈추고 준 피해 일부가 sPool 에 모임 (sCap 까지) · sT 초 뒤 덤 피해
        public bool sOn; public double sT, sCd = 4, sX, sY, sR, sPool, sPoolG, sCap, sDur; public Junk gate;   // sPoolG = 관문 몫 (따로 · 관문 체력 비례 상한)
        // ✷ 초신성 씨앗 — nOn 동안 (nX, nY) 둘레 nEatR 안에서 부서진 잔해를 먹고 커짐 (nEat · 단계 nStage) · nT 초 뒤 고리 폭발
        public bool nOn; public double nT, nCd = 3, nX, nY, nR, nEatR, nGateAcc, nGateFed; public int nEat, nStage, nCap; public Junk nGate;   // nGateAcc = 먹이로 바뀌기 전 관문 피해 · nGateFed = 별이 먹은 관문 피해 합 (터질 때 일부를 관문에 되돌림)
    }

    public sealed partial class SweepSim
    {
        public static readonly string[] StrangeNode = { "w_worm", "w_stop", "w_nova" };
        public static readonly int[] StrangeOrbit = { OUranus, OKuiper, OHelio };            // 특수 칸이 열리는 행성 (무기와 같이)
        public const int DmgWorm = 13, DmgStop = 14, DmgNova = 15;                         // 📊 피해 분류 (9 드론 · 10 폭발 · 11 블랙홀 · 12 행성 특성 뒤)
        public static bool IsStrangeNode(string id) => Array.IndexOf(StrangeNode, id) >= 0;
        public bool StrangeOwned(int k) => k >= 0 && k < StrangeNode.Length && Lv(StrangeNode[k]) > 0;
        public int OwnedStrange { get { int n = 0; for (int k = 0; k < StrangeNode.Length; k++) if (StrangeOwned(k)) n++; return n; } }
        /// <summary>지금 열린 특수 칸 수 (0~3) — 일반 칸(WeaponMax)과 따로 세고 특수 무기만 들어간다</summary>
        public int StrangeMax { get { int n = 0; foreach (var o in StrangeOrbit) if (ZoneOpen >= RankOf(o)) n++; return n; } }
        /// <summary>성간 공간에 닿으면 특수 무기 셋이 저절로 각성</summary>
        public bool StrangeAwk => ZoneOpen >= LastRank;

        StrangeRun strange; SweepRun strangeOf;
        /// <summary>화면용 — 이번 판 특수 무기 상태 (판이 없으면 null)</summary>
        public StrangeRun Strange => R == null ? null : SR;
        StrangeRun SR { get { if (strangeOf != R || strange == null) { strangeOf = R; strange = new StrangeRun(); } return strange; } }
        bool StopLive => strange != null && strangeOf == R && strange.sOn;

        // ───────────────────────── 숫자 (봇 40씨앗으로 맞춤)
        public static double WormCd = 8, WormT = 4.5, WormR0 = 200, WormGap = 0.16, WormTravel = 0.3, WormK = 6, WormSpeed = 1100, WormLife = 0.55; public static int WormShotMax = 10;
        public static double StopCd = 8, StopDur = 2, StopR0 = 110, StopK0 = 0.5, StopCapK = 80, StopGateCap = 0.08;   // 11-18 관문 몫 상한 5% → 8% (특수 무기 관문 1/6 없앤 김에 · 각성 ×1.5)
        public static double NovaCd = 12, NovaT = 6, NovaEatR0 = 120, NovaK0 = 4, NovaKPer = 0.6, NovaRing0 = 90, NovaRingPer = 3, NovaGateEat = 0.002, NovaGateBack = 0.5, NovaGateCap = 0.08, WormGateMin = 0.004; public static int NovaCap0 = 30;   // NovaGateEat = 관문 최대 체력의 이만큼 피해가 들어가면 한 입
        public static long DbgWormEat, DbgWormShot, DbgWormOpen, DbgWormMiss, DbgStopN, DbgNovaN, DbgNovaAtGate, DbgNovaReady; public static double DbgStopPool, DbgStopGate, DbgNovaEat, DbgNovaGate;   // 📊 봇 진단

        double WormR => WormR0 * RadK * (Lv("w_worm_u") >= 1 ? 1.3 : 1);
        int WormMaxShots => WormShotMax + (Lv("w_worm_u") >= 1 ? 4 : 0) + (StrangeAwk ? 6 : 0);
        double StopR => StopR0 * RadK * (Lv("w_stop_u") >= 2 ? 1.3 : 1) * (StrangeAwk ? 1.2 : 1);
        double StopK => (Lv("w_stop_u") >= 1 ? 0.8 : StopK0) + (StrangeAwk ? 0.3 : 0);
        int NovaCap => (int)Math.Round(NovaCap0 * (Lv("w_nova_u") >= 1 ? 1.5 : 1) * (StrangeAwk ? 1.5 : 1));

        /// <summary>에디터 시험용 — 특수 무기 바로 한 번 (0 웜홀 · 1 정지장 · 2 초신성)</summary>
        public void DebugFireStrange(int k) { var s = SR; if (k == 0) WormOpen(s); else if (k == 1) StopOpen(s); else if (k == 2) NovaOpen(s); }

        void StrangeTick(double dt)
        {
            var r = R; if (r == null || r.over || r.clean) return;
            var s = SR;
            if (s.rank != Rank) { if (s.rank >= 0) { strange = null; s = SR; } s.rank = Rank; }   // 다음 행성 — 잔해가 다 바뀌었다
            if (StrangeOwned(0)) WormTick(s, dt);
            if (StrangeOwned(1)) StopTick(s, dt);
            if (StrangeOwned(2)) NovaTick(s, dt);
        }

        bool Swallowable(Junk d) => !d.dead && d.sig < GateSig && !Types[d.k].big && !d.convoy && d.fade >= 0.2;   // 막 스며드는 것도 (주포가 쓸고 간 자리는 늘 새로 채워지는 중)

        // ───────────────────────── 🕳 웜홀
        void WormOpen(StrangeRun s)
        {
            var r = R; double lim = 260 * RadK;
            DenseSpot(r.ax, r.ay, lim, 60 * RadK, 10, out double ix, out double iy);
            double a = Rnd(0, Math.PI * 2), far = 230 * RadK;
            double ox = ix + Math.Cos(a) * far, oy = iy + Math.Sin(a) * far * Tilt;
            ox = Math.Max(60, Math.Min(900, ox)); oy = Math.Max(60, Math.Min(560, oy));
            DenseSpot(ox, oy, 320 * RadK, 50 * RadK, 8, out double tx, out double ty);
            { double ex = tx - ox, ey = ty - oy; if (ex * ex + ey * ey < 60 * 60) { tx = ix; ty = iy; } }   // 출구 둘레가 비었으면 입구 쪽 무리로 되쏜다
            if (GateReady) { var g = GateNear(ox, oy); if (g != null) { double gx = g.x - ox, gy = g.y - oy; if (gx * gx + gy * gy < 520 * 520 * RadK * RadK) { tx = g.x; ty = g.y; } } }   // 관문이 열려 있으면 출구는 관문을 겨눈다 (탄환 피해만)
            DbgWormOpen++;
            s.wOn = true; s.wT = WormT; s.wNext = 0.2; s.wIx = ix; s.wIy = iy; s.wOx = ox; s.wOy = oy; s.wR = WormR; s.wTx = tx; s.wTy = ty; s.wEaten = 0;
            Emit(SwEv.Worm, ix, iy, s.wR, 0, null, ox, oy);                                 // kk 0 열림 — 입구 · 출구 · 반지름 (지속 WormT)
        }
        void WormTick(StrangeRun s, double dt)
        {
            var r = R;
            if (!s.wOn) { s.wCd -= dt; if (s.wCd <= 0) WormOpen(s); }
            else
            {
                s.wT -= dt; s.wNext -= dt;
                if (s.wNext <= 0 && s.wT > WormTravel)
                {
                    s.wNext = WormGap / (StrangeAwk ? 1.5 : 1);
                    for (int pull = 0; pull < 2; pull++) {   // 한 번에 둘 (뒤 행성은 판이 늘 성겨 하나씩이면 입구가 놀았다 · 봇 판 평균 잔해 30개)
                    Junk best = null; double bd = s.wR * s.wR;
                    var nq = Near(s.wIx, s.wIy, s.wR);
                    for (Junk d; (d = nq.Next()) != null; )
                    {
                        if (!Swallowable(d) || d.free && d.capT > 5) continue;                  // capT > 5 = 이미 빨려 드는 중
                        double dx = d.x - s.wIx, dy = (d.y - s.wIy) / Tilt, dd = dx * dx + dy * dy;
                        if (dd < bd) { bd = dd; best = d; }
                    }
                    Done(nq);
                    if (best == null)
                    {   // 둘레가 비었다 (주포가 이미 쓸었다) — 입구만 가까운 빽빽한 곳으로 옮긴다 · 출구 · 쏘는 쪽은 그대로
                        DbgWormMiss++;
                        if (++s.wMiss >= 3)
                        {   // 세 번 (약 0.5초) 빈손이면
                            s.wMiss = 0; double ox = s.wIx, oy = s.wIy;
                            DenseSpot(ox, oy, 300 * RadK, s.wR, 8, out s.wIx, out s.wIy);
                            Emit(SwEv.Worm, s.wIx, s.wIy, s.wR, 5, null, ox, oy);               // kk 5 입구 이동 — 새 자리 · x2, y2 = 옛 자리
                        }
                    }
                    if (best != null)
                    {
                        s.wMiss = 0; best.free = true; best.vx = best.vy = 0; best.capT = 9; best.tr = 0;
                        s.suck.Add(new WormSuck { d = best, sx = best.x, sy = best.y });
                        Emit(SwEv.Worm, best.x, best.y, WormTravel, 1, null, s.wIx, s.wIy);    // kk 1 빨려 듦 — 시작 자리 → 입구 (v = 걸리는 초)
                    }
                    else break;
                    }
                }
                if (s.wT <= 0 && s.suck.Count == 0) { s.wOn = false; s.wCd = WormCd; Emit(SwEv.Worm, s.wIx, s.wIy, s.wR, 3, null, s.wOx, s.wOy); }   // kk 3 닫힘
            }
            for (int i = s.suck.Count - 1; i >= 0; i--)
            {
                var q = s.suck[i]; var d = q.d;
                if (d.dead) { s.suck.RemoveAt(i); continue; }
                q.t += dt / WormTravel; double e = Math.Min(1, q.t); e = e * e;              // 끝으로 갈수록 빨라짐
                d.x = q.sx + (s.wIx - q.sx) * e; d.y = q.sy + (s.wIy - q.sy) * e;
                if (q.t < 1) continue;
                s.suck.RemoveAt(i);
                int sv = dmgCat; dmgCat = DmgWorm; Kill(d, 2, 1); dmgCat = sv;             // 삼킨 잔해는 값을 주고 사라진다
                s.wEaten++; DbgWormEat++;
                if (s.shots.Count >= WormMaxShots) continue;
                double ax = s.wTx - s.wOx, ay = s.wTy - s.wOy, a = Math.Atan2(ay, ax) + Rnd(-0.22, 0.22), sp = WormSpeed * Math.Max(1, RadK);
                double hk = 1 + 0.15 * Math.Min(4, Types[d.k].hp / 2.0);                    // 무거운 잔해일수록 센 탄
                s.shots.Add(new WormShot { x = s.wOx, y = s.wOy, vx = Math.Cos(a) * sp, vy = Math.Sin(a) * sp, life = WormLife, dmg = Pow * WormK * hk * (StrangeAwk ? 1.3 : 1), pierce = 1 + (Lv("w_worm_u") >= 2 ? 1 : 0) + (StrangeAwk ? 1 : 0) });
                DbgWormShot++;
                Emit(SwEv.Worm, s.wOx, s.wOy, sp, 2, null, s.wOx + Math.Cos(a) * sp * WormLife, s.wOy + Math.Sin(a) * sp * WormLife);   // kk 2 발사 — 출구 → 날아갈 끝 (v = 빠르기)
            }
            if (s.shots.Count > 0) WormShots(s, dt);
        }
        void WormShots(StrangeRun s, double dt)
        {
            int sv = dmgCat; dmgCat = DmgWorm;
            for (int i = s.shots.Count - 1; i >= 0; i--)
            {
                var b = s.shots[i];
                double x0 = b.x, y0 = b.y, x1 = b.x + b.vx * dt, y1 = b.y + b.vy * dt, sx = x1 - x0, sy = y1 - y0, L2 = sx * sx + sy * sy;
                b.x = x1; b.y = y1; b.life -= dt;
                var nq = Near((x0 + x1) / 2, (y0 + y1) / 2, Math.Sqrt(L2) / 2 + 20);
                for (Junk d; b.pierce > 0 && (d = nq.Next()) != null; )
                {
                    if (d.dead || d == b.last || d.fade < 0.35) continue;
                    double t = L2 > 0 ? Math.Max(0, Math.Min(1, ((d.x - x0) * sx + (d.y - y0) * sy) / L2)) : 0;
                    double px = x0 + sx * t - d.x, py = y0 + sy * t - d.y, rr = Rad(d) + 5;
                    if (px * px + py * py > rr * rr) continue;
                    int dmg = Math.Max(1, RoundP(d.sig == GateSig ? Math.Max(b.dmg, d.max * WormGateMin * (StrangeAwk ? 1.5 : 1)) : b.dmg));                                     // 관문은 옮기지 않고 탄환 피해만 (11-18 사장님 「블랙홀처럼 도파민」 → 1/6 없앰 · 제 피해)
                    Hit(d, dmg, 0, true); b.last = d; b.pierce--;
                    Emit(SwEv.Worm, d.x, d.y, 0, 4);                                         // kk 4 탄환 맞음
                }
                Done(nq);
                if (b.pierce <= 0 || b.life <= 0 || b.x < -80 || b.x > 1040 || b.y < -80 || b.y > 700) s.shots.RemoveAt(i);
            }
            dmgCat = sv;
        }

        // ───────────────────────── ⏸ 시간 정지장
        void StopOpen(StrangeRun s)
        {
            var r = R; DenseSpot(r.ax, r.ay, 240 * RadK, 60 * RadK, 10, out double x, out double y);
            if (GateReady) { var g = GateNear(r.ax, r.ay); if (g != null) { double gx = g.x - r.ax, gy = g.y - r.ay; if (gx * gx + gy * gy < 300 * 300 * RadK * RadK) { x = g.x; y = g.y; } } }   // 조준점 둘레에 관문이 열려 있으면 관문에 (주포가 거기를 쏜다)
            s.sOn = true; s.sX = x; s.sY = y; s.sR = StopR; s.sPool = 0; s.sPoolG = 0; s.gate = null; s.sCap = Pow * StopCapK * (StrangeAwk ? 1.5 : 1); s.sDur = StopDur; s.sT = StopDur;
            DbgStopN++;
            Emit(SwEv.Stop, x, y, s.sR, 0, null, StopDur);                                    // kk 0 열림 — 자리 · 반지름 · x2 = 지속 초
        }
        /// <summary>거품 안 잔해 (관문 포함) — 궤도 · 날아가는 것 모두 멈춘다 (SweepSim.Run.cs Motion)</summary>
        bool StopHeld(Junk d)
        {
            var s = strange;
            double dx = d.x - s.sX, dy = (d.y - s.sY) / Tilt, rr = s.sR + Rad(d);
            return dx * dx + dy * dy <= rr * rr;
        }
        /// <summary>거품 안에서 준 피해 — 일부를 모은다 (Hit · DoBlast · ShellBurst 가 hp 를 깎기 직전에 부름 · 덤 피해는 이 길을 안 지나 다시 모이지 않는다)</summary>
        void StopAdd(Junk d, double amt)
        {
            if (d.sig == GateSig && !d.dead) NovaGateFeed(d, amt);                           // ✷ 초신성도 같은 길에서 관문 피해를 먹는다
            if (!StopLive || amt <= 0 || d.dead) return;
            var s = strange; if (!StopHeld(d)) return;
            double a = Math.Min(amt, Math.Max(0, d.hp)) * StopK;
            if (d.sig == GateSig) { s.gate = d; s.sPoolG = Math.Min(d.max * StopGateCap * (StrangeAwk ? 1.5 : 1), s.sPoolG + a); return; }   // 관문 몫은 따로 · 관문 최대 체력의 StopGateCap 까지 (관문 피해 배수가 이미 붙은 값)
            s.sPool = Math.Min(s.sCap, s.sPool + a);
        }
        void StopTick(StrangeRun s, double dt)
        {
            if (!s.sOn) { s.sCd -= dt; if (s.sCd <= 0) StopOpen(s); return; }
            s.sT -= dt; if (s.sT > 0) return;
            s.sOn = false; s.sCd = StopCd;                                                    // 먼저 끈다 — 덤 피해가 다시 모이거나 멈춤이 남지 않게
            double pool = s.sPool; DbgStopPool += pool;
            var list = new List<Junk>();
            var nq = Near(s.sX, s.sY, s.sR);
            for (Junk d; (d = nq.Next()) != null; ) { if (d.dead || d.sig >= GateSig || d.fade < 0.35) continue; double dx = d.x - s.sX, dy = (d.y - s.sY) / Tilt, rr = s.sR + Rad(d); if (dx * dx + dy * dy <= rr * rr) list.Add(d); }
            Done(nq);
            var gj = s.gate; double pg = gj != null && !gj.dead && GateReady ? s.sPoolG : 0; DbgStopGate += pg;
            Emit(SwEv.Stop, s.sX, s.sY, s.sR, 1, null, pool + pg, list.Count + (pg > 0 ? 1 : 0));   // kk 1 풀림 — x2 = 덤 피해 합 (큰 숫자 하나) · y2 = 맞는 수
            int sv = dmgCat; dmgCat = DmgStop;
            if (pg >= 1)
            {   // 관문 — 모은 몫 그대로 (GateHit · 관문 배수를 다시 안 거친다)
                int gd = (int)Math.Min(DmgCap, Math.Round(pg));
                tallyGate = true; Tally(Math.Min(gd, Math.Max(0, gj.hp)), 2);
                gj.hp -= gd; gj.hit = 0.15; Emit(SwEv.Stop, gj.x, gj.y, gd, 2);                // kk 2 관문 덤 피해 — v = 피해
                if (gj.hp <= 0) Kill(gj, 2, 1);
            }
            if (pool < 1 || list.Count == 0) { dmgCat = sv; return; }
            double per = Math.Min(DmgCap, pool / list.Count);
            foreach (var d in list)
            {   // 🔴 Hit 를 안 거친다 — 장갑 · 관문 · 각성 · 표식 · 빙결 배수는 처음 맞을 때 이미 붙었다 (두 번 안 붙게) · 연쇄는 Kill 이 세던 대로
                if (d.dead) continue;
                int dmg = Math.Max(1, RoundP(per));
                Tally(Math.Min(dmg, Math.Max(0, d.hp)), 2);
                d.hp -= dmg; d.hit = 0.15;
                if (d.hp <= 0) Kill(d, 2, 1);
            }
            dmgCat = sv;
        }

        // ───────────────────────── ✷ 초신성 씨앗
        void NovaOpen(StrangeRun s)
        {
            var r = R; DenseSpot(r.ax, r.ay, 240 * RadK, 70 * RadK, 10, out double x, out double y);
            if (GateReady) { DbgNovaReady++; var g = GateNear(r.ax, r.ay); if (g != null) { double gx = g.x - r.ax, gy = g.y - r.ay; if (gx * gx + gy * gy < 300 * 300 * RadK * RadK) { x = g.x; y = g.y; DbgNovaAtGate++; } } }   // 11-18 관문이 열려 있으면 관문 곁에 (후반 판은 잔해가 거의 없어 관문에 들어간 피해를 먹고 큰다)
            s.nOn = true; s.nX = x; s.nY = y; s.nT = NovaT; s.nEat = 0; s.nStage = 0; s.nCap = NovaCap; s.nEatR = NovaEatR0 * RadK; s.nR = 8; s.nGateAcc = 0; s.nGateFed = 0; s.nGate = null;
            Emit(SwEv.Nova, x, y, s.nR, 0, null, NovaT, s.nEatR);                             // kk 0 별 생김 — 반지름 · x2 = 터질 때까지 초 · y2 = 먹는 반경
        }
        /// <summary>잔해가 부서질 때 (Kill) — 별 둘레면 먹고 커진다 (상한 nCap)</summary>
        void NovaEat(Junk d)
        {
            var s = strange; if (s == null || strangeOf != R || !s.nOn || s.nEat >= s.nCap || d.sig == GateSig) return;
            double dx = d.x - s.nX, dy = (d.y - s.nY) / Tilt; if (dx * dx + dy * dy > s.nEatR * s.nEatR) return;
            NovaGrow(s);
        }
        /// <summary>11-18 관문에 들어간 피해 (StopAdd 길 · 모든 Hit) — 별 둘레 관문이면 최대 체력 NovaGateEat 마다 한 입</summary>
        void NovaGateFeed(Junk d, double amt)
        {
            var s = strange; if (s == null || strangeOf != R || !s.nOn || amt <= 0 || !GateReady) return;   // 다 먹어도 피해는 계속 모은다 (되돌릴 몫)
            double dx = d.x - s.nX, dy = (d.y - s.nY) / Tilt, rr = s.nEatR + Rad(d); if (dx * dx + dy * dy > rr * rr) return;
            double fed = Math.Min(amt, Math.Max(0, d.hp)); s.nGateAcc += fed; s.nGateFed += fed; s.nGate = d; double per = Math.Max(1, d.max * NovaGateEat);
            while (s.nGateAcc >= per && s.nEat < s.nCap) { s.nGateAcc -= per; NovaGrow(s); }
            if (s.nEat >= s.nCap) s.nGateAcc = 0;
        }
        void NovaGrow(StrangeRun s)
        {
            s.nEat++; DbgNovaEat++;
            s.nR = 8 + 0.6 * s.nEat; s.nEatR = NovaEatR0 * RadK * (1 + 0.012 * s.nEat);
            int st = s.nEat >= s.nCap ? 3 : s.nEat * 3 / Math.Max(1, s.nCap);                 // 크기 단계 0~3
            if (st != s.nStage) { s.nStage = st; Emit(SwEv.Nova, s.nX, s.nY, s.nR, 1, null, s.nEat, st); }   // kk 1 커짐 — x2 = 먹은 수 · y2 = 단계
            if (s.nEat >= s.nCap) s.nT = Math.Min(s.nT, 0.4);                                // 다 먹으면 곧 터진다
        }
        void NovaTick(StrangeRun s, double dt)
        {
            if (!s.nOn) { s.nCd -= dt; if (s.nCd <= 0) NovaOpen(s); return; }
            s.nT -= dt; if (s.nT > 0) return;
            s.nOn = false; s.nCd = NovaCd * (StrangeAwk ? 0.75 : 1); DbgNovaN++;             // 먼저 끈다 — 제 폭발로 부순 것을 또 먹지 않게
            double ring = (NovaRing0 + NovaRingPer * s.nEat) * RadK * (Lv("w_nova_u") >= 2 ? 1.3 : 1) * (StrangeAwk ? 1.2 : 1);
            double dk = (NovaK0 + NovaKPer * s.nEat) * (StrangeAwk ? 1.3 : 1);
            Emit(SwEv.Nova, s.nX, s.nY, ring, 2, null, s.nEat);                               // kk 2 고리 폭발 — 반지름 · x2 = 먹은 수
            int dmg = Math.Max(1, RoundP(Pow * dk)), sv = dmgCat; dmgCat = DmgNova;
            var nq = Near(s.nX, s.nY, ring);
            for (Junk d; (d = nq.Next()) != null; )
            {
                if (d.dead || d.fade < 0.35) continue;
                double dx = d.x - s.nX, dy = d.y - s.nY, rr = ring + Rad(d); if (dx * dx + dy * dy > rr * rr) continue;
                Hit(d, dmg, 0, true);   // 11-18 관문에도 제 피해 (1/6 없앰)
            }
            Done(nq);
            var gj = s.nGate;
            if (gj != null && !gj.dead && GateReady && s.nGateFed >= 1)
            {   // 11-18 관문에 되돌림 — 먹은 관문 피해의 NovaGateBack (관문 최대 체력 NovaGateCap 까지 · 각성 ×1.5) · 배수를 다시 안 거친다 (정지장과 같은 길)
                int gd = (int)Math.Min(DmgCap, Math.Round(Math.Min(gj.max * NovaGateCap * (StrangeAwk ? 1.5 : 1), s.nGateFed * NovaGateBack)));
                tallyGate = true; Tally(Math.Min(gd, Math.Max(0, gj.hp)), 2); DbgNovaGate += gd;
                gj.hp -= gd; gj.hit = 0.15; Emit(SwEv.Nova, gj.x, gj.y, gd, 3);                                       // kk 3 관문 되돌림 — v = 피해
                if (gj.hp <= 0) Kill(gj, 2, 1);
            }
            dmgCat = sv;
            OnHit(0.5);
        }
    }
}
