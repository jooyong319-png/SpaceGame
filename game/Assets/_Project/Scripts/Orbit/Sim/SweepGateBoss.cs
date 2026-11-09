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
        public int GatePat => HasGate && !M.endless && R != null && !R.clean && !Trial && !TestNoBoss && GensOn && Frontier == 7 ? 1 : 0;
        const bool GensOn = false;                                              // 11-10 사장님 「공격 범위가 넓어서 의미 없는 기믹」 → 끔 (틀은 남김)
        public static bool TestNoBoss;                                          // 시험용 — 전 사진 (패턴 끔)
        /// <summary>👾 생성기가 하나라도 살아 있으면 관문 보호막</summary>
        public bool GateShielded { get { if (R == null || GatePat != 1 || !GateReady) return false; foreach (var d in R.junk) if (d.sig == GenSig && !d.dead) return true; return false; } }
        /// <summary>👾 생성기를 다 부순 뒤 잠깐 — 관문 피해 ×1.6</summary>
        public bool GateBreach => R != null && R.breachT > 0 && GatePat == 1;
        /// <summary>👾 관문에 가는 피해 배율 (Hit · DoBlast 같이 씀) — 특성 ×1.5 와 곱해진다</summary>
        double GatePatK => GateShielded ? ShieldK : GateBreach ? BreachK : 1;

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

        void GateBossTick(double dt)
        {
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
