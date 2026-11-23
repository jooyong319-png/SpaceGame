using System;
using System.Collections.Generic;
namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        const double LegacySalvageRefundRate = 0.25;
        // 11-23 회수 부품 고르기는 없어짐 — 판이 끝나면 인양품 하나가 부품 장비로 바로 들어온다 (결산 「얻은 것」 줄). 옛 저장의 offer · salvageTickets 는 불러올 때 부품으로 바꿔 비운다.
        void InitSalvage()
        {
            if(S.parts==null || S.parts.Length!=5)S.parts=new[]{-1,-1,-1,-1,-1};
            if(S.offer==null)S.offer=new List<int>();
            for(int guard=0;guard<12 && (S.offer.Count>0 || S.salvageTickets>0);guard++){if(S.offer.Count==0)S.salvageTickets--;SalvageGrant();}   // 옛 저장 정리 (한 번에 열두 개까지)
            int extra=Math.Max(0,S.salvageTickets)+(S.offer.Count>0?1:0);
            if(extra>0)S.cash+=extra*Math.Max(10,Math.Round(ShopBase*Parts.RarPrice[0]*LegacySalvageRefundRate/10)*10);
            S.offer.Clear();S.salvageTickets=0;
        }
        public void QueueSalvage() {S.salvageTickets++;}
        void SalvageRunReward() {while(S.salvageTickets>0){S.salvageTickets--;SalvageGrant();}}
        /// <summary>인양품 후보 셋 중 제일 좋은 등급 하나를 부품 장비로 받는다</summary>
        void SalvageGrant()
        {
            if(S.offer.Count==0)RollOffer();
            if(S.offer.Count==0)return;
            int best=S.offer[0];foreach(var id in S.offer)if(Parts.Defs[id].rar>Parts.Defs[best].rar)best=id;
            var item=GearCreate(GearPartFirst+Parts.Defs[best].slot,Parts.Defs[best].rar);
            item.template=best;GearGot(item);Audit("gear_offer");S.offer.Clear();
        }
    }
}
