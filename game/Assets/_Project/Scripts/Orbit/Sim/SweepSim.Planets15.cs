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
                if (M.history != null) foreach (var h in M.history) if (!h.won && h.bill >= 0 && h.bill < OldPlanetCount) h.bill = NewRankOf(h.bill);
            }
            if (S.planetV >= PlanetsV) return;
            S.planetV = PlanetsV;
            // 1) 끼운 행성 비트 — 뒤 행성이 열려 있으면 연다 (ZoneOpen 은 앞에서부터 끊김 없이 센다)
            for (int r = PlanetCount - 2; r >= 1; r--)
                if (InsertedRank(r) && (S.planets & (1 << OrbitOrder[r + 1])) != 0) S.planets |= 1 << OrbitOrder[r];
            int front = ZoneOpen;
            // 2) 청구서 — 옛 0..b-1 장은 새 번호로 · 끼운 장은 그 행성을 지나왔으면 낸 것으로 (돈 안 받음)
            int b = S.bill, nb;
            if (b >= OldPlanetCount) nb = Bills.Length;
            else
            {
                var paid = new bool[Bills.Length];
                for (int i = 0; i < b; i++) paid[NewRankOf(i)] = true;
                for (int j = 0; j < paid.Length; j++) if (InsertedRank(j) && front >= j + 1) paid[j] = true;
                nb = 0; while (nb < paid.Length && paid[nb]) nb++;
            }
            bool sameNext = b < OldPlanetCount && nb == NewRankOf(b);
            S.bill = nb;
            if (!sameNext && nb < Bills.Length) { S.billAmount = -1; S.billDue = Bills[nb].due + Lv("e_talk"); S.overdue = false; S.overRuns = 0; }   // 다음 장이 새 청구서로 바뀜 — 기한 새로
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
