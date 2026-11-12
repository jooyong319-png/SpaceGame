using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    [Serializable]
    public sealed class EconomyEntry
    {
        public int seq, company, run, orbit, bill;
        public double seconds, amount, cash;
        public string kind, detail;
    }
    public sealed partial class SweepSim
    {
        public void Audit(string kind, double amount = 0, string detail = "")
        {
            if (Trial) return;
            if (S.economy == null) S.economy = new List<EconomyEntry>();
            S.economy.Add(new EconomyEntry { seq = ++S.economySeq, company = M.company, run = S.runs,
                orbit = S.orbit, bill = S.bill, seconds = M.playSeconds, amount = amount,
                cash = S.cash, kind = kind, detail = detail });
        }
    }
}
