using System;

namespace SalvageRun.Orbit.Sim
{
    // 🪐 11-14 행성 늘리기 2단계 — 옛 저장(행성 12 · 청구서 12)을 새 줄(행성 15 · 청구서 15)로 옮긴다
    //    행성 id(S.orbit · S.planets 비트)는 그대로. 「순위」로 저장된 것만 옛 순위 → 새 순위 (NewRankOf)
    //    끼운 행성(케레스 4 · 유로파 6 · 타이탄 8)은 바로 뒤 행성이 열려 있으면 「지나온 것」으로 친다 (비트 · 청구서 · 도착 기록)
    public sealed partial class SweepSim
    {
        public const int PlanetsV = 1;                                           // 저장 판 — 0 옛 12 · 1 새 15

        void PlanetsMigrate()
        {
            if (!M.flags.Contains("pv15"))
            {   // 메타 — 지난 회사 기록의 「몇 장째에서 파산」(청구서 번호)
                M.flags.Add("pv15");
                if (S.billV >= BillsV && M.history != null) foreach (var h in M.history) if (!h.won && h.bill >= 0 && h.bill < OldPlanetCount) h.bill = NewRankOf(h.bill);
            }
            if (S.planetV >= PlanetsV) return;
            S.planetV = PlanetsV;
            // 1) 끼운 행성 비트 — 뒤 행성이 열려 있으면 연다 (ZoneOpen 은 앞에서부터 끊김 없이 센다)
            for (int r = PlanetCount - 2; r >= 1; r--)
                if (InsertedRank(r) && (S.planets & (1 << OrbitOrder[r + 1])) != 0) S.planets |= 1 << OrbitOrder[r];
            int front = ZoneOpen;
            // 2) 청구서 — 옛 0..b-1 장은 새 번호로 · 끼운 장은 그 행성을 지나왔으면 낸 것으로 (돈 안 받음)
            int b = S.bill, nb;
            if (b >= OldPlanetCount) nb = OldBillCount;   // 🧾 11-19 여기는 옛 청구서 15장 번호 — 할부 6장은 뒤 BillsMigrate
            else
            {
                var paid = new bool[OldBillCount];
                for (int i = 0; i < b; i++) paid[NewRankOf(i)] = true;
                for (int j = 0; j < paid.Length; j++) if (InsertedRank(j) && front >= j + 1) paid[j] = true;
                nb = 0; while (nb < paid.Length && paid[nb]) nb++;
            }
            bool sameNext = b < OldPlanetCount && nb == NewRankOf(b);
            S.bill = nb;
            if (!sameNext && nb < OldBillCount) { S.billAmount = -1; S.overdue = false; S.overRuns = 0; }   // 다음 장이 새 청구서로 바뀜 — 기한은 BillsMigrate 가 새로
            // 3) 순위 비트 · 순위 배열
            S.voyageArrivalMask = RemapMask(S.voyageArrivalMask, front);
            S.regionalRecoveryMask = RemapMask(S.regionalRecoveryMask, front);
            if (S.expeditionWork != null)
            {
                var ow = S.expeditionWork; var nw = new double[PlanetCount];
                for (int r = 0; r < Math.Min(ow.Length, OldPlanetCount); r++) nw[NewRankOf(r)] = ow[r];
                for (int r = 0; r < PlanetCount; r++) if (InsertedRank(r) && front >= r + 1) nw[r] = ExpeditionQuota[r];
                S.expeditionWork = nw;
            }
            if (S.gateDownAt >= 0 && S.gateDownAt < OldPlanetCount) S.gateDownAt = NewRankOf(S.gateDownAt);
            if (S.voyageVersion > 0) S.voyageComplete = front == LastRank && (S.voyageArrivalMask & (1 << LastRank)) != 0;
            Audit("planets15_migrate", 0, "bill=" + b + "->" + nb + ";front=" + front);
        }

        // 🪨 11-15 밸런스 2차 — 1차(5f0ed78) 이전 저장 이관 (S.balV 0 → 1 · SweepGame 이 저장 글에 balV 가 없으면 0)
        //    1차에서 정비 칸이 있는 행성 잔해 체력이 ×1.8 (RankHp) · 정비 칸 3단계 = 피해 ×2.02~2.26 으로 짝을 맞췄다.
        //    옛 저장(사장님 케레스 근처 · 정비 칸 미구매)은 체력만 커져 지나온 소행성대 · 케레스가 갑자기 단단해진다 →
        //    ① 지나온 행성의 정비 칸은 다 채워 준다 (그 행성은 옛 숫자로 이미 넘었다 · 체력 ×1.8 ÷ 정비 ×2.02 = 옛날보다 조금 쉬움)
        //    ② 지금 최전선 행성에 정비 칸이 있으면 1단계는 무료 (도착 직후 「단단해짐」은 남기되 막히지 않게)
        //    ③ 청구서 9장부터 ×1.3 — 아직 안 받은 장은 저절로 새 금액 · 표지(Tag)로 이미 깎아 저장된 남은 금액(billAmount)도 ×1.3 해 새 금액과 맞춘다
        //    🪨 11-15 밸런스 3차 (BalV 1 → 2) — 청구서 5~14장 ×1.05 · 완납 ×0.85. 2차 저장(balV 1)의 지금 장 남은 금액도 새 배수에 맞춘다 (GPT 「완납 장 남은 금액이 옛 값이면 새 완납보다 비쌈」)
        public const int BalV = 2;
        static readonly int[] CareOrbit = { OBelt, OJupiter, OSaturn, OUranus, ONeptune, OKuiper, OOort, OHelio, OInter };   // PlanetCare 와 같은 순서 (Skills2.cs)
        static readonly double[] Bal2BillK = { 1.30719, 3.26797, 40.305, 128.999, 217.9, 285.9, 448.2, 576.7, 1267, 1560, 2039, 2913, 8403, 75864, 185384 };   // 2차 BillK (3차 전)
        static readonly double[] Bal3BillK = { 1.08932, 1.1329, 0.87146, 25.8, 228.795, 300.195, 470.61, 605.535, 1330.35, 1638, 2140.95, 3058.65, 8823.15, 79657.2, 118182 };   // 🧾 11-19 청구서 15장 마지막 BillK (할부 6장 전 · 이 이관은 옛 15장 번호로 셈)
        static readonly double[] OldBillK = { 1.30719, 3.26797, 40.305, 128.999, 217.9, 285.9, 448.2, 576.7, 974.8, 1200, 1568.6, 2240.9, 6464.2, 58357, 142603 };   // 1차 전 BillK (Money.cs)
        void BalMigrate()
        {
            if (S.balV >= BalV) return;
            int from = S.balV; S.balV = BalV;
            if (from >= 1)
            {   // 🪨 3차 — 2차 저장: 정비는 이미 맞음 · 지금 장 남은 금액만 새 배수로
                if (S.billV < BillsV && S.billAmount >= 0 && S.bill >= 0 && S.bill < Bal3BillK.Length && S.bill < Bal2BillK.Length && Bal2BillK[S.bill] > 0)
                    S.billAmount = Math.Round(S.billAmount * Bal3BillK[S.bill] / Bal2BillK[S.bill]);
                Audit("bal3_migrate", 0, "bill=" + S.bill);
                return;
            }
            int front = Frontier, gave = 0;
            for (int p = 0; p < PlanetCare.Length && p < CareOrbit.Length; p++)
            {
                if (!NodeIx.TryGetValue(PlanetCare[p], out int i) || i >= S.lv.Length) continue;
                int rank = RankOf(CareOrbit[p]), want = rank < front ? Nodes[i].max : rank == front ? 1 : 0;
                if (S.lv[i] < want) { gave += want - S.lv[i]; S.lv[i] = want; }
            }
            if (gave > 0) SkMarkDirty();
            if (S.billV < BillsV && S.billAmount >= 0 && S.bill >= 0 && S.bill < Bal3BillK.Length && S.bill < OldBillK.Length && OldBillK[S.bill] > 0)
                S.billAmount = Math.Round(S.billAmount * Bal3BillK[S.bill] / OldBillK[S.bill]);
            Audit("bal2_migrate", 0, "front=" + front + ";care+" + gave);
        }

        /// <summary>옛 순위 비트 → 새 순위 비트 (끼운 순위는 지나왔으면 켠다)</summary>
        static int RemapMask(int m, int front)
        {
            int n = 0;
            for (int r = 0; r < OldPlanetCount; r++) if ((m & (1 << r)) != 0) n |= 1 << NewRankOf(r);
            for (int r = 0; r < PlanetCount; r++) if (InsertedRank(r) && front >= r + 1 && (n & (1 << (r + 1))) != 0) n |= 1 << r;
            return n;
        }
    }
}
