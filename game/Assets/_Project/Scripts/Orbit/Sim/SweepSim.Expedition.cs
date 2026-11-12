using System;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // Productive work, not a minimum timer/run count. Faster builds complete jobs sooner.
        public static readonly int[] ExpeditionQuota = { 0,0,0,8000,14000,24000,48000,42000,50000,85000,85000,100000 };
        void InitExpedition(bool existing)
        {
            if (S.expeditionWork == null) S.expeditionWork = new double[12];
            Array.Resize(ref S.expeditionWork,12);
            if (S.expeditionVersion == 0 && existing)
                for (int i=0;i<=ZoneOpen;i++) S.expeditionWork[i]=ExpeditionQuota[i];
            if (S.expeditionVersion == 1)
            {
                int[] previous = {0,0,0,1600,2500,3500,4500,5500,6500,7500,8500,9500};
                for(int i=3;i<12;i++) S.expeditionWork[i]=Math.Min(1,S.expeditionWork[i]/previous[i])*ExpeditionQuota[i];
            }
            S.expeditionVersion=2;
            // Old bills already granted these rewards. Retain them without granting them twice.
            if(S.regionalRecoveryVersion==0)
                S.regionalRecoveryMask=(1<<Math.Max(0,Math.Min(12,S.bill)))-1;
            S.regionalRecoveryVersion=1;
        }
        public int ExpeditionStage(int rank) => ExpeditionQuota[rank] == 0 ? 3 : Math.Min(3,(int)(S.expeditionWork[rank]*3/ExpeditionQuota[rank]));
        public bool ExpeditionReady => M.endless || ExpeditionStage(Frontier) >= 3;
        public bool CampaignWorkComplete => Frontier == 11 && ExpeditionStage(11) >= 3;
        public bool BillClockRunning => M.endless || S.bill <= ZoneOpen;
        public string GateLockReason => S.bill < GateBill
            ? (Loc.En ? "Pay bill " : "청구서 납부 ") + GateBill
            : (Loc.En ? "Complete regional salvage work " : "지역 인양 작업 완료 ") + ExpeditionStage(Frontier) + "/3";
        public string ExpeditionSpecialty => Rank%3==0 ? (Loc.En ? "Vault recovery" : "금고 회수") : Rank%3==1 ? (Loc.En ? "Satellite cleanup" : "위성 정리") : (Loc.En ? "Chain salvage" : "연쇄 회수");
        public string ExpeditionStatus => (Loc.En ? "Salvage work " : "지역 인양 작업 ") + ExpeditionStage(Rank) + "/3 · " + (int)S.expeditionWork[Rank] + "/" + ExpeditionQuota[Rank];
        void AdvanceExpedition(SweepRun r)
        {
            if (Trial || r.clean || M.endless) return;
            for (int rank = 0; rank < ExpeditionQuota.Length; rank++)
            {   // 🚀 11-13 항해 — 이번 판에 지나온 행성마다 따로 (전: 출발 행성 하나)
                if (r.lgBroke[rank] <= 0) continue;
                if (rank < 3) { RecoverRegionalParts(rank); continue; }
                int before = ExpeditionStage(rank);
                double work = r.lgWork[rank] + (rank % 3 == 2 ? r.lgChain[rank] * .35 : 0);
                S.expeditionWork[rank] = Math.Min(ExpeditionQuota[rank], S.expeditionWork[rank] + Math.Max(0, work));
                for (int stage = before; stage < ExpeditionStage(rank); stage++)
                {
                    double reward = RegionBudget[rank] * .6;
                    S.cash += reward;
                    Audit("expedition_reward", reward, "stage=" + (stage + 1));
                    Emit(SwEv.Pop, EX, EY - 100, 0, 4, (Loc.En ? "Salvage milestone " : "인양 작업 완료 ") + (stage + 1) + "/3");
                }
                if (ExpeditionStage(rank) >= 1) RecoverRegionalParts(rank);
            }
        }
        void RecoverRegionalParts(int rank)
        {
            int bit=1<<rank;if((S.regionalRecoveryMask&bit)!=0)return;
            S.regionalRecoveryMask|=bit;S.keys++;QueueSalvage();
            Audit("regional_recovery",0,"rank="+rank+";core=1;salvage=1");
            Emit(SwEv.Pop,EX,EY-130,0,4,Loc.En?"Recovered: core +1 / salvage +1":"지역 인양: 코어 +1 · 인양품 +1");
        }
    }
}
