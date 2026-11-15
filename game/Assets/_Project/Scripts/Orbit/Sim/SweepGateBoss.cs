using System;

namespace SalvageRun.Orbit.Sim
{
    // 👾 11-09 밤 후반 관문 보스 (사장님 「ㄱㄱ」 후반 콘텐츠 A안 · GPT 순서: 보스 하나 시범 → 나머지)
    //    공통 틀 — 관문 순위 7~10 (폭풍 관측소 · 명왕성 탐사선 · 혜성 채굴 기지 · 보이저) 만 패턴. 앞 관문(1~7장)은 그대로.
    public sealed partial class SweepSim
    {
        public const int GenSig = 101;                                           // 보호막 생성기 (Junk.sig)
        public const double ShieldK = 0.4, BreachK = 1.6, BreachDur = 8, GenRegen = 14, GenHpK = 2;   // 시범 값 (GPT 컨펌 · 봇 비교 뒤 확정)
        public static int DbgGenSpawn, DbgBreach, DbgBossRuns, DbgBossHits; public static double DbgBossDmg;   // 📊 봇 측정 — 생성기 깔린 수 · 해제 · 보스 판 · 관문 맞은 수 · 관문 피해
        static readonly double[] GenDa = { 0.22, -0.22, 0 }, GenDr = { -55, -55, 75 };   // 관문 기준 자리 (각도 · 반지름)

        /// <summary>👾 관문 패턴 — 0 없음 · 1 보호막 생성기(폭풍 관측소) · 2~4 는 아직</summary>
        public int GatePat => HasGate && !M.endless && R != null && !R.clean && !Trial && !TestNoBoss && GensOn && Rank == RankOf(ONeptune) ? 1 : 0;
        const bool GensOn = false;                                              // 11-10 사장님 「공격 범위가 넓어서 의미 없는 기믹」 → 끔 (틀은 남김)
        public static bool TestNoBoss;                                          // 시험용 — 전 사진 (패턴 끔)
        /// <summary>👾 생성기가 하나라도 살아 있으면 관문 보호막</summary>
        public bool GateShielded { get { if (R == null || GatePat != 1 || !GateReady) return false; foreach (var d in R.junk) if (d.sig == GenSig && !d.dead) return true; return false; } }
        /// <summary>👾 생성기를 다 부순 뒤 잠깐 — 관문 피해 ×1.6</summary>
        public bool GateBreach => R != null && R.breachT > 0 && GatePat == 1;
        /// <summary>👾 관문에 가는 피해 배율 (Hit · DoBlast 같이 씀) — 특성 ×1.5 와 곱해진다</summary>
        double GatePatK => (GateShielded ? ShieldK : GateBreach ? BreachK : 1) * KnotGateK * (R != null && R.consGate > 0 ? 1 + R.consGate / 100.0 : 1);   // 🧨 11-15 관문 폭약 (가게 보급)   // 🪐 오르트 매듭 ×1.3 도 같이

        void SpawnGens(Junk g)
        {
            int hp = (int)Math.Min(HpCap, Math.Max(1, Math.Round(Types[Big].hp * HpMul * GenHpK)));
            for (int i = 0; i < 3; i++)
            {
                var d = Spawn(Sat, g.a + GenDa[i], g.rr + GenDr[i], Att.None, false, g.ws);
                d.sig = GenSig; d.grp = i; d.hp = d.max = hp; d.fade = 0.4; DbgGenSpawn++;
            }
            R.genAlive = 3;                                                      // 깔린 틱에 다 부서져도 해제 · 재생성이 이어지게 (GPT)
        }

        // ───────── 👾 11-10 관문 셋 · 이동 (사장님 「맵 위에 관문 3개 · 다 부숴야 · 맵을 이동하며」 · GPT 컨펌: 각 0.45 · 깬 것 저장 · 반지름 왕복 느리고 좁게)
        public const double GateShare = 0.45;                                   // 관문 하나 체력 = GateMax × 0.45 (셋 합 1.35배)
        static readonly double[] Gate3Ws = { 0.9, -0.7, 1.2 };                   // 서로 다른 속도 · 방향
        public bool GateMulti => AbyssRun || HasGate && Rank >= RankOf(ONeptune);   // 해왕성부터 관문 셋
        int GateDownBits { get { if (AbyssRun) return M.abyssDown; if (Rank != Frontier) return R != null ? R.passDown : 0; if (S.gateDownAt != Frontier) { S.gateDown = 0; S.gateDownAt = Frontier; } return S.gateDown; } }   // 관문 구역이 바뀌면 기록을 비운다
        public bool GateIsDown(int i) => (GateDownBits >> i & 1) != 0;
        public int GateDownCount { get { int n = 0; for (int i = 0; i < 3; i++) if (GateIsDown(i)) n++; return n; } }
        public int GateMax1 => Math.Max(1, (int)Math.Round(GateMax * GateShare));
        public int GateLines1 => Math.Max(1, (int)Math.Ceiling(GateLines * GateShare));
        public Junk GateOf(int i) { if (R == null) return null; foreach (var d in R.junk) if (d.sig == GateSig && !d.dead && d.grp == i) return d; return null; }
        double GateLeft3 { get { double s = 0; for (int i = 0; i < 3; i++) { if (GateIsDown(i)) continue; var g = GateOf(i); s += g != null ? (double)g.hp / Math.Max(1, g.max) : 1; } return s / 3; } }
        /// <summary>👾 조준점에 가장 가까운 살아 있는 관문 (관문 셋에서 집중 파쇄 등)</summary>
        public Junk GateNear(double x, double y) { if (R == null) return null; Junk best = null; double bd = double.MaxValue; foreach (var d in R.junk) { if (d.sig != GateSig || d.dead) continue; double dx = d.x - x, dy = d.y - y, dd = dx * dx + dy * dy; if (dd < bd) { bd = dd; best = d; } } return best; }
        int GateOthers(Junk d) { int n = 0; foreach (var q in R.junk) if (q != d && q.sig == GateSig && !q.dead) n++; return n; }

        void SpawnGates3(OrbitDef o)
        {
            double a0 = Rnd(0, Math.PI * 2);
            for (int i = 0; i < 3; i++)
            {
                if (GateIsDown(i)) continue;
                var g = Spawn(Big, a0 + i * 2.094, (o.bi + Bo) / 2, Att.None, false, Gate3Ws[i]);
                g.sig = GateSig; g.grp = i; g.fade = 1;
                if (!GateReady) { g.max = g.hp = 1; continue; }
                g.max = GateMax1; g.hp = g.max;
            }
            if (GateReady) _ = GateLines;                                       // 방어막 동안엔 줄 수를 안 정한다 (GPT)
        }

        void GatePartBroken(Junk d)
        {
            if (AbyssRun) M.abyssDown |= 1 << d.grp; else if (Rank != Frontier) R.passDown |= 1 << d.grp; else S.gateDown = GateDownBits | 1 << d.grp;
            Emit(SwEv.GateDie, d.x, d.y, d.grp, 0, null, d.rot);
            Emit(SwEv.Ring, d.x, d.y, 160, 2);
            Emit(SwEv.Pop, d.x, d.y - 30, 0, 5, Loc.T("관문 파괴 ") + GateDownCount + "/3");
        }

        /// <summary>🕳 11-10 심연 관문 셋을 다 깼다 — 코어 +2 (5층 보급 +1 과 합해 +3) · 다음 유지비 한 번 면제 · 기록 (GPT 컨펌)</summary>
        void AbyssCleared(Junk d)
        {
            Emit(SwEv.GateDie, d.x, d.y, d.grp, 1, null, d.rot);
            M.abyssN++; M.abyssDown = 0; S.keys += 2; S.endWaive = true; Mark("abyss_" + M.abyssN);
            Emit(SwEv.Ring, d.x, d.y, 200, 2);
            Emit(SwEv.Pop, d.x, d.y - 30, 0, 6, Loc.T("심연 관문 돌파 · 코어 +2 · 다음 유지비 면제"));
            AddNews(null, Loc.T("심연 관문 ") + M.abyssN + Loc.T(" 돌파"), Loc.T("무한 궤도 ") + M.depth + Loc.T("층의 관문 셋이 부서졌다. 케슬러가 유지비 한 번을 눈감아 주기로 했다."));
        }
        void GateMoveTick()
        {
            if (!GateMulti || R == null) return;
            var o = Orbits[S.orbit]; double mid = (o.bi + Bo) / 2, amp = (Bo - o.bi) * 0.25;
            foreach (var d in R.junk) if (d.sig == GateSig && !d.dead && !d.free) { d.rr = mid + amp * Math.Sin(R.t * 2 * Math.PI * 0.1 + d.grp * 2.1); Place(d); }   // 띠 안쪽 ~ 바깥쪽을 10초에 한 번 (GPT 「느리고 좁게」)
        }

        void GateBossTick(double dt)
        {
            GateMoveTick();
            var r = R; if (GatePat != 1) return;
            var g = GateJunk;
            if (g == null || !GateReady) { foreach (var d in r.junk) if (d.sig == GenSig && !d.dead) { d.dead = true; Emit(SwEv.Broke, d.x, d.y, 0, Sat * 100); } r.breachT = 0; r.genT = -1; return; }   // 관문이 깨졌거나 아직 방어막 — 생성기 · 타이머 정리
            if (!r.gensUp) { r.gensUp = true; SpawnGens(g); DbgBossRuns++; }
            int alive = 0;
            foreach (var d in r.junk)
            {
                if (d.sig != GenSig || d.dead) continue;
                alive++; d.a = g.a + GenDa[d.grp]; d.rr = g.rr + GenDr[d.grp]; d.free = false; Place(d);   // 관문을 따라다닌다 (얼어도 대형 유지)
            }
            if (r.breachT > 0) r.breachT -= dt;
            if (alive > 0) { r.genAlive = alive; r.genZap -= dt; if (r.genZap <= 0) { r.genZap = 1.2; foreach (var d in r.junk) if (d.sig == GenSig && !d.dead) Emit(SwEv.Bolt, d.x, d.y, 1, 1, null, g.x, g.y); } return; }
            if (r.genAlive > 0) { r.genAlive = 0; r.breachT = BreachDur; r.genT = GenRegen; r.breaches++; DbgBreach++; Emit(SwEv.Ring, g.x, g.y, 120, 2); Emit(SwEv.Pop, g.x, g.y - 40, 0, 4, Loc.T("보호막 해제")); }
            if (r.genT > 0) { r.genT -= dt; if (r.genT <= 0) { SpawnGens(g); Emit(SwEv.Pop, g.x, g.y - 40, 0, 3, Loc.T("보호막 재생성")); } }
        }
    }
}
