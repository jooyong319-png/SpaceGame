using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🛰 행성 관문 · 행성 허가 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ───────────────────────── 🛰 행성 관문 (09-26 사장님 「엄청 안 부서지는 무언가를 두고 그걸 레벨 디자인으로」 · 시안 HTSncyfVCbLX9kZiSBaGwo)
        public static readonly string[] GateNames = { Loc.T("폐우주정거장"), Loc.T("달 착륙선 잔해"), Loc.T("궤도 엘리베이터"), Loc.T("소행성 채굴기"), Loc.T("두 동강 난 화물선"), Loc.T("얼음 요새"), Loc.T("탐사 모선"), Loc.T("폭풍 관측소"), Loc.T("명왕성 탐사선"), Loc.T("혜성 채굴 기지"), Loc.T("보이저 탐사선"), Loc.T("성간 관문") };   // 항로 순위 0~7 (카이퍼는 끝)
        public static readonly double[] GateHp = { 84, 155, 270, 465, 1_480, 2_420, 7_000, 18_200, 40_000, 154_000, 220_000, 256_000 };
        public const int GateSig = 100;                                          // 관문 잔해 표시 (Junk.sig)
        public bool DebugGateProbe;   // pacing 전용: 실제 최대 체력으로 과잉 피해 제외, 공격 뒤 체력 복구
        public enum WeakRule { Always, Sequence, Periodic, Storm }
        public static readonly WeakRule[] WeakRules = { WeakRule.Always, WeakRule.Sequence, WeakRule.Sequence, WeakRule.Periodic, WeakRule.Always, WeakRule.Periodic, WeakRule.Periodic, WeakRule.Storm, WeakRule.Always, WeakRule.Periodic, WeakRule.Periodic, WeakRule.Periodic };   // 뒤 행성은 규칙 데이터 자리 · 임시값
        public int Frontier => ZoneOpen;                                         // 가장 먼 열린 행성의 순위
        public const int EndlessBossInterval = 5;
        public int FloorsToBoss => (EndlessBossInterval - M.depth % EndlessBossInterval) % EndlessBossInterval;
        public bool EndlessBossFloor => M.endless && M.depth > 0 && FloorsToBoss == 0;
        // Encounter identity is independent of the last unlocked orbit and its economy.
        public int BossRank => EndlessBossFloor && S.endlessBoss > 0 ? S.endlessBoss - 1 : Frontier;
        public bool HasGate => M.endless ? EndlessBossFloor : Frontier < OrbitOrder.Length && !M.cleanReady;
        public bool GateReady => HasGate && !OrbitWarpHidden;
        public bool GateUp => HasGate && (M.endless || S.gateWait <= 0);
        public int LaunchOrbit => M.endless ? Mobius : GateUp ? OrbitOrder[Frontier] : M.cleanReady ? MaxOrbit : S.orbit;
        public string GateName => HasGate ? GateNames[BossRank] : "";
        public string NextName => !M.endless && HasGate && Frontier + 1 < OrbitOrder.Length ? Orbits[OrbitOrder[Frontier + 1]].name : "";
        // Keep the existing floor-5 challenge and record progression independent
        // of campaign tuning. Deep saves must stay within damage/meter limits.
        const int FirstEndlessBossHealth = 93_750;
        // Keep the first ten boss floors. Full builds have few ways to scale past floor 50.
        static double EndlessHull(int depth)
        {
            int clears = depth / EndlessBossInterval - 1;
            return FirstEndlessBossHealth * Math.Pow(1.35, Math.Min(9, clears))
                * Math.Pow(1.14, Math.Max(0, clears - 9));
        }
        int CurrentGateHealth => EndlessBossFloor
            ? (int)Math.Round(Math.Min(100_000_000, EndlessHull(M.depth)))
            : (int)Math.Round(GateHp[Math.Min(Frontier, GateHp.Length-1)]);
        public int GateMax { get { int hp = CurrentGateHealth; S.gateMax = hp; return hp; } }
        public double GateShotDmg => KeepsakePower * ShipGateK * Pow * (1 + Crit * (CritX - 1)) * (1 + DoubleShotChance) * (Lv("c_twin") > 0 ? 2 : 1);   // 임시값
        // Display only. A boss keeps the same number of rows on a retry, regardless
        // of the player's ship or upgrades. The authoritative save value is gateFrac.
        // Both the number of rows and HP per row grow with the square root of hull HP.
        public static int RowsForHealth(int maxHp) => (int)Math.Ceiling(Math.Sqrt(Math.Max(1,maxHp)/3.0));
        public int GateLines => RowsForHealth(CurrentGateHealth);

        internal static int RemainingGateLines(int hp, int maximum, int rows)
        {
            maximum = Math.Max(1, maximum);
            long scaled = (long)Math.Max(0, Math.Min(hp, maximum)) * rows;
            return (int)((scaled + maximum - 1) / maximum);
        }
        public Junk GateJunk { get { if (R == null) return null; foreach (var d in R.junk) if (d.sig == GateSig && !d.dead) return d; return null; } }
        static readonly double[] EarthWeakK = { 1, 1.35, 1.5, 1.65 };   // 임시값
        static readonly double[] MoonWeakK = { 1, 1.3, 1.5, 1.65 };   // 임시값
        static readonly double[] LaterWeakK = { 1, 2, 2.5, 3 };   // 임시값
        // Compatibility accessors for old save/debug clients; weak-point gameplay is retired.
        public bool WeakVisible => false;
        public bool WeakOpen => false;
        public double WeakDamageK => 1;
        public double WeakMarkRadius => GateJunk == null ? 0 : JR(GateJunk)*.35;
        public void WeakPoint(out double x,out double y) { var g=GateJunk;x=g==null?0:g.x;y=g==null?0:g.y; }
        internal static double HullFraction(Junk gate) => (double)gate.hp / Math.Max(1, gate.max);
        public double GateLeft => GateJunk is Junk gate ? Math.Max(0, HullFraction(gate)) : S.gateFrac;
        public bool CapLocked(int i) => false;
        void SpawnGate()
        {
            if (!GateUp || R.clean || S.orbit != LaunchOrbit) return;
            var o = Orbits[S.orbit];
            var g = Spawn(Big, Rnd(0, Math.PI * 2), (o.bi + Bo) / 2, Att.None, false, 0.35);
            g.sig = GateSig; g.fade = 1;
            R.launchGate = g;
            g.max = Math.Max(1, GateMax); g.hp = Math.Max(1, (int)Math.Round(g.max * Math.Max(M.endless ? 0 : MinimumGateFraction, S.gateFrac)));
            S.gateLines = GateLines; S.gateLinesV = 5;
        }
        public void DebugHit(Junk d, int dmg) => Hit(d, dmg, 0, true);             // 시험용
        public void DebugBlast(double x, double y) { for (int i = 0; i < 40; i++) DoBlast(x, y, 80); }   // 시험용
        public void DebugKill(Junk d) => Kill(d, 0, 1);                                   // 시험용
        public void DebugStrike(double ax, double ay) { R.ax = ax; R.ay = ay; Strike(); }
        public void DebugHole(double x, double y) { var r = R; if (r == null || r.holding) return; r.holding = true; r.holdT = 0; r.chain = 0; r.tier = 0; r.hx = x; r.hy = y; r.shots++; StartGravity(); }   // 시험용 — 블랙홀 열기 (OpenHole 과 같음 · 11-27 V3 화면 검사)
        public void DebugOpenHole(double x, double y) { if (R == null) return; R.ax = x; R.ay = y; OpenHole(); }
        public void DebugDrones(int n) { if (R == null) return; for (int i = 0; i < n; i++) R.drones.Add(new Drone { a = i * Math.PI * 2 / Math.Max(1, n), cd = 0.3 }); }   // 시험용 — 이번 판에만 드론 (11-27 V4 화면 검사)
        public void DebugRelease() { if (R != null && R.holding) Release(); }                 // 시험용 — 블랙홀 바로 터뜨리기
        public void DebugFireW(int w, double ax, double ay) { Emit(SwEv.Proc, ax, ay - 26, w, 0); FireAt(w, ax, ay); }                // 시험용 — 보조 무기 한 번 (11-27 궤도 포격 · 화면 검사)   // 시험용 — 조준점에 주 무기 한 발 (c64a2d03 작살선)
        public bool DebugBreakGate() { var g = GateJunk; if (g == null) return false; g.hp = 0; Kill(g, 0, 1); return true; }   // 시험용
        public int GateDamage(Junk d, int damage) => Math.Max(1, RoundP(damage * (BossStunned ? StaggerPower : 1) * (1 + 0.08 * Lv("h_gate1")) * (Lv("f_execute") > 0 && d.hp * 5 <= d.max ? 3 : 1)));   // 임시값
        void GateHit(Junk d)
        {   // 칠 때마다 가끔 비싼 파편이 떨어진다 — 관문을 치는 판도 손해만은 아니게
            Emit(SwEv.GateFx, d.x, d.y, 0, 1);                                     // ✨ 11-27 V3 풀린 관문 맞음 (화면이 간격을 둔다)
            if (Rnd() < 0.25) SpawnFree(Rnd() < 0.75 ? Chip : Rnd() < 0.7 ? Sat : Vault, d.x, d.y, Rnd(-120, 120), Rnd(-90, 90), 2.4);
        }
        void GateBroken(Junk d)
        {
            if (SignatureActive) CancelBossPattern();
            S.gateNailHits = S.gateNailUses = 0; S.gateShellUsed = S.gateCutUsed = 0;
            if (Lv("z10_bounty") > 0 && S.gateRuns == BossAttemptRuns) { p53Bounty = true; Emit(SwEv.P53Sector, d.x, d.y, JR(d) * 2); }   // 임시값
            if (M.endless)
            {
                // Stay on the same floor until settlement, including the death animation.
                Emit(SwEv.Act, 0, 0, 1, 0, GateName + Loc.T(" 격파"));
                return;
            }
            if (Frontier + 1 >= OrbitOrder.Length) { M.cleanReady = true; S.gateFrac = 1; S.gateMax = 0; S.gateLines = 0; Emit(SwEv.Act, 0, 0, 1, 0, GateNames[Frontier] + Loc.T(" 붕괴")); return; }
            int next = OrbitOrder[Frontier + 1];
            S.gateNext = next; S.gateFrac = 1; S.gateMax = 0; S.gateLines = 0;
            double bonus = S.runAvg; S.cash += bonus;
            Emit(SwEv.Pop, d.x, d.y - 30, 0, 3, Loc.T("관문 붕괴!") + " " + Orbits[next].name + Loc.T(" 항로 · +") + Math.Round(bonus));
            Emit(SwEv.Act, 0, 0, 1, 0, GateName + Loc.T(" 붕괴 — ") + Orbits[next].name + Loc.T(" 항로"));
            AddNews(null, GateName + Loc.T(" 붕괴 — 민간 청소선이 해냈다"), Orbits[S.orbit].name + Loc.T(" 궤도를 막고 있던 ") + GateName + Loc.T("이(가) 부서졌다. ") + Orbits[next].name + Loc.T(" 항로가 열렸다."));
        }
        public static double PermitCost(int orbit) => orbit <= 0 || orbit == Mobius ? 0 : Nodes[NodeIx[PlanetNode[orbit]]].first;   // 항로 값은 트리 칸 값 하나 — Orbits.permit 은 표시에 섞여 실제 값과 달랐다 (09-25 밸런스)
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
            RecordArrivalStory();
            RollContract(); Preview();
        }
    }
}
