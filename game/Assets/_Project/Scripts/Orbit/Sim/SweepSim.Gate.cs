using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🛰 행성 관문 · 행성 허가 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ───────────────────────── 🛰 행성 관문 (09-26 사장님 「엄청 안 부서지는 무언가를 두고 그걸 레벨 디자인으로」 · 시안 HTSncyfVCbLX9kZiSBaGwo)
        public static readonly string[] GateNames = { Loc.T("폐우주정거장"), Loc.T("달 착륙선 잔해"), Loc.T("궤도 엘리베이터"), Loc.T("소행성 채굴기"), Loc.T("두 동강 난 화물선"), Loc.T("얼음 요새"), Loc.T("탐사 모선"), Loc.T("폭풍 관측소"), Loc.T("명왕성 탐사선"), Loc.T("혜성 채굴 기지"), Loc.T("보이저 탐사선"), Loc.T("성간 관문") };   // 항로 순위 0~7 (카이퍼는 끝)
        public static readonly double[] GateHp = { 120, 506, 1275, 2088, 5725, 23000, 74510, 170000, 250000, 1000000, 2200000, 7000000 };   // 씨앗 3 대기뒤 화력 × 행성별 K · 임시값
        public const int GateSig = 100;                                          // 관문 잔해 표시 (Junk.sig)
        public bool DebugGateProbe;   // pacing 전용: 실제 최대 체력으로 과잉 피해 제외, 공격 뒤 체력 복구
        public enum WeakRule { Always, Sequence, Periodic, Storm }
        public static readonly WeakRule[] WeakRules = { WeakRule.Always, WeakRule.Sequence, WeakRule.Sequence, WeakRule.Periodic, WeakRule.Always, WeakRule.Periodic, WeakRule.Periodic, WeakRule.Storm, WeakRule.Always, WeakRule.Periodic, WeakRule.Periodic, WeakRule.Periodic };   // 뒤 행성은 규칙 데이터 자리 · 임시값
        public int Frontier => ZoneOpen;                                         // 가장 먼 열린 행성의 순위
        public bool HasGate => Frontier < OrbitOrder.Length && !M.endless && !M.cleanReady;  // 카이퍼 · 무한 궤도는 관문 없음
        public bool GateReady => HasGate;
        public bool GateUp => HasGate && S.gateWait <= 0;                        // 🛰 12-05 사장님 「3판 → 2판 동안 보스 잡기」 — 행성마다 3판은 보스 없이 · 그다음 보스
        public string GateName => HasGate ? GateNames[Frontier] : "";
        public string NextName => HasGate && Frontier + 1 < OrbitOrder.Length ? Orbits[OrbitOrder[Frontier + 1]].name : "";
        public int GateMax { get { S.gateMax = GateHp[Math.Min(Frontier, GateHp.Length - 1)]; return (int)Math.Round(S.gateMax); } }   // 첫 관문은 옛 저장에 큰 값이 남아 있어도 새 값으로 줄인다
        public double GateShotDmg => ShipGateK * Pow * (1 + Crit * (CritX - 1)) * (1 + 0.1 * EffectLevel("c_double") + Part("dbl")) * (Lv("c_twin") > 0 ? 2 : 1);   // 임시값
        /// <summary>👾 11-10 HP 바 줄 수 — 줄 하나 = 주포 세 방 · 관문이 뜰 때 정해 판을 넘어 그대로</summary>
        public int GateLines { get { if (S.gateLines <= 0 || S.gateLinesV != 4) { S.gateLinesV = 4; S.gateLines = (int)Math.Max(1, Math.Min(30, Math.Ceiling(GateMax / Math.Max(1e-9, GateShotDmg * 3)))); } return S.gateLines = Math.Max(1, Math.Min(30, S.gateLines)); } }   // 초반 한 줄 = 주포 세 방 · 최대 30줄, 이후 줄당 체력 증가 · 임시값
        public Junk GateJunk { get { if (R == null) return null; foreach (var d in R.junk) if (d.sig == GateSig && !d.dead) return d; return null; } }
        static readonly string[] WeakIds = { "z0_weak", "z1_weak", "z2_weak", "z3_weak", null, "z5_weak", "z6_weak", "z7_weak", null, "z9_weak", "z10_weak", "z11_weak" };
        static readonly double[] EarthWeakK = { 1, 1.35, 1.5, 1.65 };   // 임시값
        static readonly double[] MoonWeakK = { 1, 1.3, 1.5, 1.65 };   // 임시값
        static readonly double[] LaterWeakK = { 1, 2, 2.5, 3 };   // 임시값
        public bool WeakVisible => R != null && GateJunk != null && Frontier < WeakIds.Length && WeakIds[Frontier] != null && Lv(WeakIds[Frontier]) > 0;
        public double WeakDamageK => Frontier == 0 ? EarthWeakK[Lv("z0_weak")] : Frontier == 1 ? MoonWeakK[Lv("z1_weak")] : Frontier == 2 ? EarthWeakK[Lv("z2_weak")] : LaterWeakK[Lv(WeakIds[Frontier])];   // 임시값
        public double WeakMarkRadius => GateJunk == null ? 0 : JR(GateJunk) * 0.35;   // 임시값
        public bool WeakOpen => WeakVisible && (Frontier != 3 || R.t % 6 < 2) && (Frontier != 5 || R.t % 4 < 2) && (Frontier != 6 || R.t % 5 < 1.5) && (Frontier != 7 || GustOn) && (Frontier != 9 || R.t % 6 < 2) && (Frontier != 10 || R.t % 4 < 2) && (Frontier != 11 || R.t % 6 < 1.5);   // 임시값   // 임시값
        public void WeakPoint(out double x, out double y)
        {
            var g = GateJunk;
            x = g == null ? 0 : g.x; y = g == null ? 0 : g.y;
            if (!WeakVisible) return;
            double t = R.t, a = Frontier == 0 ? Math.Floor(t / 3) * 2.399 : Frontier == 1 ? Math.Floor(t / 2) * Math.PI / 2 + Math.PI / 4 : Frontier == 2 ? Math.PI / 2 : Frontier == 5 ? -Math.PI / 2 : Frontier == 6 ? Math.PI : Frontier == 7 ? -Math.PI / 4 : Frontier == 9 ? (WeakOpen ? -Math.PI / 4 : 0) : 0;   // 임시값
            double radius = JR(g) * (Frontier == 2 ? Math.Sin(Math.Floor(t / 2) * Math.PI / 2) * 0.55 : Frontier == 7 || Frontier == 9 && WeakOpen ? 0.65 : 0.5);   // 임시값
            x += Math.Cos(a) * radius; y += Math.Sin(a) * radius;
        }
        bool WeakHit(Junk g, double px, double py)
        {
            if (!WeakOpen || g != GateJunk) return false;
            WeakPoint(out double x, out double y);
            double dx = px - x, dy = py - y, radius = JR(g) * 0.25;   // 임시값
            return dx * dx + dy * dy <= radius * radius;
        }
        public double GateLeft { get { var g = GateJunk; return g != null ? Math.Max(0, (double)g.hp / Math.Max(1, g.max)) : S.gateFrac; } }
        public bool CapLocked(int i) => false;
        void SpawnGate()
        {
            if (!GateUp || R.clean || S.orbit != OrbitOrder[Frontier]) return;
            var o = Orbits[S.orbit];
            var g = Spawn(Big, Rnd(0, Math.PI * 2), (o.bi + Bo) / 2, Att.None, false, 0.35);
            g.sig = GateSig; g.fade = 1;
            g.max = Math.Max(1, GateMax); g.hp = Math.Max(1, (int)Math.Round(g.max * Math.Max(0.02, S.gateFrac)));
            _ = GateLines;                                                      // 👾 줄 수를 관문이 뜰 때 정해 저장 (화면 없는 봇도 같게 · GPT)
        }
        public void DebugHit(Junk d, int dmg) => Hit(d, dmg, 0, true);             // 시험용
        public void DebugBlast(double x, double y) { for (int i = 0; i < 40; i++) DoBlast(x, y, 80); }   // 시험용
        public void DebugKill(Junk d) => Kill(d, 0, 1);                                   // 시험용
        public void DebugStrike(double ax, double ay) { R.ax = ax; R.ay = ay; Strike(); }
        public void DebugHole(double x, double y) { var r = R; if (r == null || r.holding) return; r.holding = true; r.holdT = 0; r.chain = 0; r.tier = 0; r.hx = x; r.hy = y; r.shots++; }   // 시험용 — 블랙홀 열기 (OpenHole 과 같음 · 11-27 V3 화면 검사)
        public void DebugOpenHole(double x, double y) { if (R == null) return; R.ax = x; R.ay = y; OpenHole(); }
        public void DebugDrones(int n) { if (R == null) return; for (int i = 0; i < n; i++) R.drones.Add(new Drone { a = i * Math.PI * 2 / Math.Max(1, n), cd = 0.3 }); }   // 시험용 — 이번 판에만 드론 (11-27 V4 화면 검사)
        public void DebugRelease() { if (R != null && R.holding) Release(); }                 // 시험용 — 블랙홀 바로 터뜨리기
        public void DebugFireW(int w, double ax, double ay) { Emit(SwEv.Proc, ax, ay - 26, w, 0); FireAt(w, ax, ay); }                // 시험용 — 보조 무기 한 번 (11-27 궤도 포격 · 화면 검사)   // 시험용 — 조준점에 주 무기 한 발 (c64a2d03 작살선)
        public bool DebugBreakGate() { var g = GateJunk; if (g == null) return false; g.hp = 0; Kill(g, 0, 1); return true; }   // 시험용
        public int GateDamage(Junk d, int damage) => Math.Max(1, RoundP(damage * (1 + 0.08 * Lv("h_gate1")) * (Lv("f_execute") > 0 && d.hp * 5 <= d.max ? 3 : 1)));   // 임시값
        void GateHit(Junk d)
        {   // 칠 때마다 가끔 비싼 파편이 떨어진다 — 관문을 치는 판도 손해만은 아니게
            Emit(SwEv.GateFx, d.x, d.y, 0, 1);                                     // ✨ 11-27 V3 풀린 관문 맞음 (화면이 간격을 둔다)
            if (Rnd() < 0.25) SpawnFree(Rnd() < 0.75 ? Chip : Rnd() < 0.7 ? Sat : Vault, d.x, d.y, Rnd(-120, 120), Rnd(-90, 90), 2.4);
        }
        void GateBroken(Junk d)
        {
            S.gateNailHits = S.gateNailUses = 0; S.gateShellUsed = S.gateCutUsed = 0;
            if (Lv("z10_bounty") > 0 && S.gateRuns == GateRunsN) { p53Bounty = true; Emit(SwEv.P53Sector, d.x, d.y, JR(d) * 2); }   // 임시값
            if (Frontier + 1 >= OrbitOrder.Length) { M.cleanReady = true; S.gateFrac = 1; S.gateMax = 0; S.gateLines = 0; Emit(SwEv.Act, 0, 0, 1, 0, GateNames[Frontier] + Loc.T(" 붕괴")); return; }
            int next = OrbitOrder[Frontier + 1];
            S.gateNext = next; S.gateFrac = 1; S.gateMax = 0; S.gateLines = 0;
            double bonus = S.runAvg * 3; S.cash += bonus;
            Emit(SwEv.Pop, d.x, d.y - 30, 0, 3, Loc.T("🛰 관문 붕괴! ") + Orbits[next].name + Loc.T(" 항로 · +") + Math.Round(bonus));
            Emit(SwEv.Act, 0, 0, 1, 0, GateName + Loc.T(" 붕괴 — ") + Orbits[next].name + Loc.T(" 항로"));
            AddNews(null, GateName + Loc.T(" 붕괴 — 민간 청소선이 해냈다"), Orbits[S.orbit].name + Loc.T(" 궤도를 막고 있던 ") + GateName + Loc.T("이(가) 부서졌다. ") + Orbits[next].name + Loc.T(" 항로가 열렸다."));
        }
        public static double PermitCost(int orbit) => orbit <= 0 ? 0 : Nodes[NodeIx[PlanetNode[orbit]]].first;   // 항로 값은 트리 칸 값 하나 — Orbits.permit 은 표시에 섞여 실제 값과 달랐다 (09-25 밸런스)
        public bool BuyPermit(int i)
        {
            if (!R.over || !OnSale(i) || S.cash < PermitCost(i)) return false;
            return BuyTile(NodeIx[PlanetNode[i]]);
        }
        void PlanetBought(int i)
        {
            S.planets |= 1 << i;
            // 🎬 막 전환 (09-24 레벨 설계) — 목성 = 2막 외행성 · 해왕성 = 3막 심우주
            if (i == 3) { Emit(SwEv.Act, 0, 0, 2, 0, Loc.T("2막 · 외행성")); AddNews(null, Loc.T("외행성 면허 발급 — 청소선, 목성 너머로"), Loc.T("궤도청이 외행성 청소 면허를 내줬다. 정비고 바깥 고리가 열렸다는 소문이다.")); }
            if (i == 7) { Emit(SwEv.Act, 0, 0, 3, 0, Loc.T("3막 · 심우주")); }
            AddNews(null, Orbits[i].name + Loc.T(" 궤도 방송 시작"), Orbits[i].name + Loc.T(" 궤도 청소가 처음 전파를 탔다. ") + Orbits[i].desc + Loc.T(". 값은 지구의 ") + PlanetMulOf(i).ToString("N0") + Loc.T("배라고 한다."));
            S.orbit = i;
            if (Frontier > M.bestZone) { M.bestZone = Frontier; if (M.clone > 1) Emit(SwEv.Record, 0, 0, Frontier, 0); }
            RollContract(); Preview();
        }
    }
}
