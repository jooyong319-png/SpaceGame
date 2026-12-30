using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 수익 보정, 무한 궤도, 궤도 확장 및 의뢰
    public sealed partial class SweepSim
    {
        // Only the sprite changes. No preview rebuild, contract reroll or combat RNG.
        public int DisplayOrbit => M.endless && S.endlessLook > 0 ? S.endlessLook - 1 : S.orbit;
        public void SetEndlessLook(int orbit)
        {
            if (!M.endless || !R.over || RecapReady || orbit < 0 || orbit > Mobius) return;
            S.endlessLook = orbit == Mobius ? 0 : orbit + 1;
        }

        public bool EndlessRetired => M.endless && S.endlessRetired;
        public bool RecapReady => S.dead || EndlessRetired;
        public bool CanExitEndless => M.endless && !M.won && !RecapReady && S.main >= 0;
        public int EndlessTapeReward => M.depth / EndlessBossInterval * TapesPerEndlessBossFloor;

        // Leaving between flights never books the previous flight again. An interrupted
        // flight keeps its actual totals, but cannot clear a floor just by leaving.
        public bool ExitEndless()
        {
            if (!CanExitEndless) return false;
            if (!R.over)
            {
                ClearSignature();
                ClearBossProjectiles();
                FinishFlightStats(R);
                RecordRun(R);
                if (EndlessBossFloor && R.launchGate?.dead == true) SettleEndlessFloor(R);
                CheckKeepsakes(R);
            }
            S.endlessRetired = true;
            SettleTapes();
            return true;
        }

        public void EnterEndless()
        {
            if (!M.won || M.endless) return;
            M.won = M.cleanReady = M.awaitingSignOff = false;
            M.endless = true;
            S.tapesSettled = false;
            S.tapeReward = 0;
            CheckKeepsakes();
            M.depth = 1;
            M.bestDepth = Math.Max(M.bestDepth, M.depth);
            S.endlessBoss = S.endlessLook = 0;
            S.gateWait = S.gateNext = 0;
            S.orbit = Mobius;
            RollContract();
            Preview();
            AddNews(null, Loc.T("무한 궤도 개장 — 청소선, 끝없는 궤도로"), Loc.T("5층마다 보스가 나타난다. 기회를 다 쓰면 이번 도전은 끝이다."));
        }

        void PrepareEndlessBoss()
        {
            // Draw once at the end of the preceding floor. Retries and reloads retain the draw.
            int previous = S.endlessBoss;
            int pick = rng.Next(1, GateNames.Length + (previous == 0 ? 1 : 0));
            S.endlessBoss = previous > 0 && pick >= previous ? pick + 1 : pick;
            S.gateWait = S.gateNext = 0;
            S.gateRuns = BossAttemptRuns;
            S.gateFrac = 1;
            S.gateMax = S.gateLines = 0;
            S.gateNailHits = S.gateNailUses = 0;
            S.gateShellUsed = S.gateCutUsed = 0;
            S.orbit = Mobius;
        }

        void SettleEndlessFloor(SweepRun run)
        {
            if (EndlessBossFloor)
            {
                var boss = run.launchGate;
                if (boss == null) return;
                if (!boss.dead)
                {
                    S.gateFrac = HullFraction(boss);
                    SpendBossAttempt();
                    return;
                }
                S.gateFrac = 1;
                S.gateMax = S.gateLines = 0;
            }
            run.clearedFloor = M.depth;
            run.newFloorRecord = M.depth >= M.bestDepth;
            M.depth++;
            M.bestDepth = Math.Max(M.bestDepth, M.depth);
            if (!EndlessBossFloor) return;
            PrepareEndlessBoss();
        }

        public static double BotEarn = 1;

        // 구형 장착 부품과 행성 특성이 최근 수익을 기준으로 지급하는 보너스.
        double IncomeBonusBase => Math.Max(80, Math.Round((S.runAvg > 0 ? S.runAvg : 100) / 10) * 10);

        public int TotalLv { get { int n = 0; foreach (var l in S.lv) n += l; return n; } }
        // 🗺 11-13 사장님 「맵은 정말 작은 상태로 시작 → 궤도 확장을 살 때마다 커지는 게 느껴지게」 (gear-era faaa40d6 맵 부분)
        //    띠 폭 배수 Widen = 0.5(새 게임) + 0.175 × 단계 (20단계 = 4.0) + 광역 궤도 0.5 · 단계마다 바깥 반지름이 같은 만큼 커진다
        public const int WideMax = 20;
        public const double WideStart = 0.5, WideStep = 0.175, MegaWide = 0.5;
        public static readonly int[] WideSteps = { 0, 1, 3, 6, 9 };   // 궤도 확장 칸 다섯(1~2 · 3~5 · 6~9 · 10~14 · 15~20 단계)이 열리는 행성 순위
        public static int WideZoneForLevel(int level) => WideSteps[level <= 2 ? 0 : level <= 5 ? 1 : level <= 9 ? 2 : level <= 14 ? 3 : 4];
        public static double WidenAt(int lv) => WideStart + WideStep * Math.Max(0, Math.Min(WideMax, lv));
        public static int WideLvFor(double widen) => Math.Max(0, Math.Min(WideMax, (int)Math.Ceiling((widen - WideStart) / WideStep - 1e-9)));   // 옛 저장 — 그 폭 이상이 되는 가장 낮은 단계
        public double Widen => WidenAt(Lv("o_wide")) + (Lv("o_mega") > 0 ? MegaWide : 0);   // ◆ 광역 궤도 +0.5      // 🔴 정비소에서 산다 (사장님 09-23: "맵 크기도 여기서 늘리게")
        public double BoAt(double widen) { var o = Orbits[S.orbit]; return o.bi + (o.bo - o.bi) * widen; }
        public double Bo => BoAt(Widen);
        public double AreaAt(double widen) { var o = Orbits[S.orbit]; double b = BoAt(widen); return (b * b - o.bi * o.bi) / (o.bo * o.bo - o.bi * o.bi); }   // 폭 1 띠 넓이 대비
        /// <summary>🗺 맵 배율 — 카메라 크기 ÷ 폭 1 일 때 (1 미만은 1). 무기 범위 · 잔해는 RadK(0.3제곱) · 드론 거리 · 블랙홀 용량은 MapK 그대로</summary>
        public double MapK { get { MapCalc(); return mapK; } }
        public double RadK => Math.Pow(MapK, RadPow);
        public const double RadPow = 0.3;   // 🗺 11-13 √ → 0.3제곱 · 큰 맵에서 잔해 · 범위가 화면에서 덜 빽빽하게 (판정 · 그림 같이)
        /// <summary>🗺 잔해 판정 · 그림 배율 (= RadK) · 관문 크기 — 작은 맵(폭 1 미만)에선 관문도 카메라만큼 작게 (지구를 덮지 않게)</summary>
        public double JunkK { get { MapCalc(); return junkK; } }
        public double GateSz { get { MapCalc(); return gateSz; } }
        double JR(Junk d) => d.bossRelay?d.bossRelayRadius:d.bossProjectile?d.bossProjectileRadius:d.bossClone?d.bossCloneRadius:Types[d.k].r * junkK * (d.sig == GateSig ? gateSz : d.cargoCache ? 1.85 : d.fuelDrop ? 1.3 : 1);   // 판정 반지름 — 맵 배율 · 관문 크기를 넣은 값 (MapCalc 는 Tick · 출동 때 돈다)
        public static readonly int[] JunkDens = { 80, 82, 85, 88, 90, 93, 96, 100, 104, 108, 112, 116 };   // 🗺 행성 순위별 — 폭 1 띠 넓이에 들어가는 잔해 수 (넓이 비례 · 상한은 JunkCapAt)
        public const double DensPow = 1.5;                                    // 🗺 잔해가 옛 규칙보다 많아지면 한 개 값을 깎는 세기 (1 = 화면 전체 값 그대로)
        int mapKey = -1, mapN; double mapMul = 1, mapK = 1, junkK = 1, gateSz = 1;
        void MapCalc()
        {
            int wl = Lv("o_wide"), mg = Lv("o_mega") > 0 ? 1 : 0, rank = Math.Min(15, Frontier);
            int key = ((S.orbit * 32 + wl) * 2 + mg) * 16 + rank;
            if (key == mapKey) return;
            mapKey = key; var o = Orbits[S.orbit]; double w = Widen;
            int cap = JunkCapAt(rank, mg > 0);
            mapN = Math.Max(JunkMin, Math.Min(cap, (int)Math.Round(JunkDens[Math.Min(JunkDens.Length - 1, Rank)] * AreaAt(w))));
            // 💰 판 벌이는 옛 규칙(폭 1~1.6 · 상한 없음)에 묶는다 — 잔해가 적으면 줄어든 만큼 한 개 값을 올리고(12edbfb3), 옛 상한보다 많으면 (옛 수 ÷ 새 수)^1.5
            double wOld = Math.Max(1, Math.Min(1.6, w - mg * MegaWide)) + mg * MegaWide;
            int raw = (int)(Math.Max(o.nMin, Math.Min(o.nMax, OldJunkByBill[Math.Min(8, rank)])) * AreaAt(wOld)), oldN = Math.Max(1, Math.Min(raw, cap));
            mapMul = (double)raw / mapN * (mapN > oldN ? Math.Pow((double)oldN / mapN, DensPow - 1) : 1);
            double vk = ViewHalfAt(w) / ViewHalfAt(1);
            mapK = Math.Max(1, vk); junkK = Math.Pow(mapK, RadPow); gateSz = Math.Pow(Math.Min(1, vk), 2.5);
        }
        public int Unread { get { int n = 0; foreach (var it in M.news) if (!it.read) n++; return n; } }
        public Contract? CurContract => ContractsOn && S.contract >= 0 && S.contract < Contracts.Length ? Contracts[S.contract] : (Contract?)null;
        public const int JunkCapMax = 200, JunkMin = 24;                      // 🧹 10-25 사장님 「맵에 너무 많아」 → 화면 잔해 상한 (바깥 궤도 · 궤도 확장 최대면 630개 넘게 떠 있었다)
        public static int JunkCapAt(int bill, bool mega) => Math.Min(JunkCapMax, 50 + 15 * bill) + (mega ? 100 : 0);   // 11-07 사장님 「초반 쓰레기 더 줄이자」 — 첫 청구서 50 · 한 장마다 +15 · 최대 200 · ◆ 광역 궤도 +100
        static readonly int[] OldJunkByBill = { 90, 110, 130, 150, 175, 200, 230, 260, 260 };   // 옛 잔해 수 — 이제 벌이 기준(MapCalc)에만 쓴다
        // Apply the purchased bonus after the orbit cap and the per-piece value calculation.
        // The preview, launch and refill loop all use the same target.
        public const int DensityPercent = 20;
        public int JunkTargetAtDensity(int level)
        {
            MapCalc();
            int target = mapN + (mapN * DensityPercent * level + 50) / 100;
            return target + (target * KeepsakeBonus(KeepsakeEffect.Density) + 50) / 100;
        }
        public int JunkCap => JunkTargetAtDensity(Lv("o_density"));
        public int JunkTarget => JunkCap;
        public double JunkCapMul { get { MapCalc(); return R != null && R.clean ? 400.0 / mapN : mapMul; } }   // 줄어든 만큼 한 개 값을 올려 판 벌이는 그대로 (청산 출동은 옛 400개 몫)

    }
}
