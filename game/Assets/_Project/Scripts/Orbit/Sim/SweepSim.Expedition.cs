using System;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // Productive work, not a minimum timer/run count. Faster builds complete jobs sooner.
        public static readonly int[] ExpeditionQuota = { 0,0,0,8000,11000,14000,19000,24000,34000,48000,42000,50000,85000,85000,100000 };   // 🪐 11-14 행성 15 (끼운 셋은 앞뒤 사이)
        void InitExpedition(bool existing)
        {
            if (S.expeditionWork == null) S.expeditionWork = new double[PlanetCount];
            Array.Resize(ref S.expeditionWork,PlanetCount);
            if (S.expeditionVersion == 0 && existing)
                for (int i=0;i<=ZoneOpen;i++) S.expeditionWork[i]=ExpeditionQuota[i];
            if (S.expeditionVersion == 1)
            {
                int[] previous = {0,0,0,1600,2500,3500,4500,5500,6500,7500,8500,9500};
                for(int i=3;i<previous.Length;i++) S.expeditionWork[i]=Math.Min(1,S.expeditionWork[i]/previous[i])*ExpeditionQuota[i];
            }
            S.expeditionVersion=2;
            // Old bills already granted these rewards. Retain them without granting them twice.
            if(S.regionalRecoveryVersion==0)
                S.regionalRecoveryMask=(1<<Math.Max(0,Math.Min(PlanetCount,RouteBill)))-1;   // 🧾 11-19 옛 청구서 수 = 행성 순위
            S.regionalRecoveryVersion=1;
            if(S.voyageVersion==0)
            {
                if(existing) {for(int rank=0;rank<PlanetCount;rank++)if(Open(OrbitOrder[rank]))S.voyageArrivalMask|=1<<rank;S.voyageComplete=Frontier==LastRank;}
                S.voyageVersion=1;
            }
        }
        public int ExpeditionStage(int rank) => ExpeditionQuota[rank] == 0 ? 3 : Math.Min(3,(int)(S.expeditionWork[rank]*3/ExpeditionQuota[rank]));
        public bool ExpeditionReady => true;
        public bool CampaignWorkComplete => S.voyageComplete;
        public bool BillClockRunning => true;   // 🧾 11-19 할부 기한은 늘 흐른다 (전: 그 행성에 닿아야)
        public string GateLockReason => Loc.T("할부 1차 납부");   // 🧾 11-19
        public string ExpeditionSpecialty => Rank%3==0 ? (Loc.En ? "Vault recovery" : "금고 회수") : Rank%3==1 ? (Loc.En ? "Satellite cleanup" : "위성 정리") : (Loc.En ? "Chain salvage" : "연쇄 회수");
        public string ExpeditionStatus => (Loc.En ? "Salvage work " : "지역 인양 작업 ") + ExpeditionStage(Rank) + "/3 · " + (int)S.expeditionWork[Rank] + "/" + ExpeditionQuota[Rank];
        void VoyageArrival(int rank)
        {
            if(Trial || R.clean || M.endless)return;
            if(rank==LastRank)S.voyageComplete=true;
            int bit=1<<rank;if((S.voyageArrivalMask&bit)!=0)return;
            S.voyageArrivalMask|=bit;
            if(rank>=RankOf(OBelt)) {double reward=Math.Round(Math.Max(0,S.runAvg)*ArrivalRuns);S.cash+=reward;Audit("arrival_reward",reward,"rank="+rank);}   // 🪙 11-13 도착 보상 = 최근 판당 벌이 2판치 (전 RegionBudget × 1.8 — 실제 벌이의 3~30배라 도착 → 몰아 사기 → 다음 관문이 줄줄이)
            RecoverRegionalParts(rank);
            if(rank>=RankOf(OMoon)&&rank<=RankOf(ONeptune)&&!InsertedRank(rank)&&!WeaponFull)Emit(SwEv.Pop,EX,EY-110,0,4,Loc.En?"Side weapon unlocked":"보조 무기 해금");   // 🔫 11-13 C안 행성에 닿을 때마다 보조 무기 하나
            if(Array.IndexOf(StrangeOrbit,OrbitOrder[rank])>=0)Emit(SwEv.Pop,EX,EY-80,0,4,Loc.T("특수 칸 해금"));else if(rank==LastRank&&OwnedStrange>0)Emit(SwEv.Pop,EX,EY-80,0,4,Loc.T("특수 무기 각성"));   // 🌌 11-18 특수 칸 · 성간 각성
            Audit("voyage_arrival",0,"rank="+rank);
        }
        void AdvanceExpedition(SweepRun r)
        {
            if(Trial || r.clean || M.endless)return;
            // Earth reward follows the first productive sortie, not merely pressing Launch.
            if(r.lgBroke[0]>0)VoyageArrival(0);
        }
        public static bool EarthFirstReward = true, ArrivalParts = false;   // ArrivalParts = 11-15 전 방식 (도착마다 코어 · 인양품 · 봇 비교용)
        void RecoverRegionalParts(int rank)
        {
            int bit=1<<rank;if((S.regionalRecoveryMask&bit)!=0)return;
            S.regionalRecoveryMask|=bit;
            if(rank==0&&EarthFirstReward||ArrivalParts){S.keys++;QueueSalvage();Audit("regional_recovery",0,"rank="+rank+";core=1;salvage=1");Emit(SwEv.Pop,EX,EY-130,0,4,Loc.En?"Recovered: core +1 / salvage +1":"지역 인양: 코어 +1 · 인양품 +1");return;}   // 🔧 11-15 지구 첫 출동은 관문과 짝이 아니라 그대로 (첫 부품 · 첫 코어)
            // 🔧 11-15 사장님 「부품이 늘 두 개 연달아 · 하나로 합치기」 — 도착 보상(코어 +1 · 인양품 +1)은 없앰 · 관문 첫 돌파가 코어 +2 · 인양품 +1 (비트는 그대로 켜 옛 저장이 두 번 받지 않게)
            Audit("regional_recovery",0,"rank="+rank+";core=0;salvage=0");
        }
    }
}
