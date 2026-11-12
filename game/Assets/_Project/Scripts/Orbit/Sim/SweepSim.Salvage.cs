using System;
using System.Collections.Generic;
namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // Keep retired inventory data in saves for compatibility; it no longer affects gameplay.
        void InitSalvage()
        {
            if(S.parts==null || S.parts.Length!=5)S.parts=new[]{-1,-1,-1,-1,-1};
            if(S.offer==null)S.offer=new List<int>();
        }
        public void QueueSalvage() {S.salvageTickets++;OpenSalvage();}
        public void OpenSalvage()
        {
            if(S.salvageTickets<=0 || S.offer.Count>0)return;
            S.salvageTickets--;RollOffer();
        }
        void SalvageRunReward() {OpenSalvage();}
    }
}
