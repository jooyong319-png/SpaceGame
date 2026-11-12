using System;
using System.Globalization;
using System.IO;
using System.Linq;
using SalvageRun.Orbit.Sim;

static class RegionTrace
{
    public static void Write(int seed, SweepSim s, SweepRun run, double workBefore, int purchasesBefore, int auditBefore)
    {
        string path=Environment.GetEnvironmentVariable("REGION_TRACE"); if(string.IsNullOrEmpty(path)) return;
        if(!File.Exists(path)) File.AppendAllText(path,"seed\tpolicy\tcompany\trun\trank\tregion\tseconds\tclean\tpurchases\tnoAffordable\tworkBefore\tworkAfter\tquota\tearned\tcash\tbill\tdue\tgateStart\tgateEnd\tsalvage\ttunes\tcrafts\n");
        int rank=Array.IndexOf(SweepSim.OrbitOrder,run.startOrbit);
        var events=s.S.economy.Skip(auditBefore).ToArray();
        object[] row={seed,PacingPolicy.Mode,s.M.company,s.S.runs,rank,SweepSim.Orbits[run.startOrbit].name,
            run.t,run.clean?1:0,s.Spend.bought.Count-purchasesBefore,run.affordableStart==0?1:0,
            workBefore,s.S.expeditionWork[rank],SweepSim.ExpeditionQuota[rank],run.Earned,s.S.cash,s.S.bill,s.S.billDue,
            run.gateStartHp,run.gateEndHp,events.Count(e=>e.kind=="salvage"),events.Count(e=>e.kind=="tune"),events.Count(e=>e.kind=="craft")};
        File.AppendAllText(path,string.Join("\t",row.Select(v=>Convert.ToString(v,CultureInfo.InvariantCulture)))+"\n");
    }
}
