using System;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using SalvageRun.Orbit.Sim;
static class VoyageChecks
{
    static int count;
    static void Check(bool ok,string name){count++;if(!ok)throw new Exception(name);}
    static void End(SweepSim s){typeof(SweepSim).GetMethod("EndRun",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(s,null);}
    static void Travel(SweepSim s){for(int i=0;i<20 && s.R.legNext>=0;i++)s.Tick(.05,480,300,false,false);}
    static void BreakAll(SweepSim s){for(int i=0;i<3 && s.R.legNext<0;i++)s.DebugBreakGate();}
    public static void Run()
    {
        bool voyage=SweepSim.VoyageStart,shield=SweepSim.GateBillShield;count=0;
        try
        {
            SweepSim.VoyageStart=true;SweepSim.GateBillShield=true;
            var s=new SweepSim(null,null,8);s.S.bill=SweepSim.Bills.Length;s.S.debt=1;s.StartRun();var r=s.R;
            Check(s.Rank==0,"Earth start");double fuel=r.fuel,t=r.t;
            BreakAll(s);int keys=s.S.keys;Check(r.legNext==1 && s.Frontier==1,"gate opens next planet immediately");
            Travel(s);Check(ReferenceEquals(r,s.R) && s.Rank==1 && r.fuel==fuel && r.t==t,"transition preserves run and pauses fuel/time");
            Check(r.reachRank==1 && s.S.keys>=keys,"arrival recorded");
            for(int rank=1;rank<SweepSim.LastRank;rank++) {BreakAll(s);Travel(s);Check(s.Rank==rank+1,"route order "+rank);}
            Check(s.CampaignWorkComplete && r.reachRank==SweepSim.LastRank,"final planet completes without gauge");
            End(s);s.M.cleanReady=false;s.S.debt=1;s.StartRun();Check(s.Rank==0 && !s.R.clean,"repeat starts Earth");keys=s.S.keys;int tickets=s.S.salvageTickets;
            int hp=s.GateJunk.max;BreakAll(s);Travel(s);
            Check(s.S.keys==keys && s.S.salvageTickets==tickets,"repeat gate and arrival grant no duplicate physical reward");
            Check(hp==SweepSim.CampaignGateHp[0],"repeat gate has full HP");
            s=new SweepSim(null,null,9);s.StartRun();Check(!s.GateReady,"earth gate locked before installment 1");   // 🧾 11-19 지구 관문만 할부 1차 잠금
            End(s);s.S.bill=1;s.StartRun();Check(s.GateReady,"earth gate open after installment 1");
            s.S.planets=SweepSim.AllPlanets;s.S.runs=3;s.S.lv[SweepSim.NodeAt("c_pow")]=5;s.S.voyageVersion=0;s.S.cash=123;s.S.gateDown=1;s.S.gateDownAt=SweepSim.LastRank;
            var opts=new JsonSerializerOptions{IncludeFields=true};var loaded=new SweepSim(JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(s.S,opts),opts),s.M,9);
            Check(loaded.S.planets==SweepSim.AllPlanets && loaded.Lv("c_pow")==5 && loaded.S.cash==123,"legacy progress preserved");
            Check(loaded.S.voyageArrivalMask==SweepSim.AllPlanets && loaded.CampaignWorkComplete,"legacy arrival migration idempotent");
            int mask=loaded.S.voyageArrivalMask;loaded=new SweepSim(loaded.S,loaded.M,9);Check(loaded.S.voyageArrivalMask==mask,"reload no rewards");
            s=new SweepSim(null,null,7);s.S.cash=1e8;s.S.planets=SweepSim.AllPlanets;int node=SweepSim.NodeAt("c_pow");s.S.lv[node]=1;
            Check(s.BuyTile(node) && s.S.lv[node]==2,"core upgrade buys one level");
            s=new SweepSim(null,null,7);s.M.cleanReady=true;s.StartRun();Check(s.R.clean && s.Rank==0,"victory voyage starts Earth");
            for(int i=0;i<6000 && !s.R.over;i++)s.Tick(.05,480,300,false,false);
            Check(s.M.won && s.R.reachRank==SweepSim.LastRank,"victory voyage always finishes won="+s.M.won+" over="+s.R.over+" reach="+s.R.reachRank+" rank="+s.Rank+" t="+s.R.t.ToString("0.0")+" fuel="+s.R.fuel.ToString("0.0")+" clean="+s.R.clean);
            Console.WriteLine($"Voyage checks: {count} passed");
        }
        finally {SweepSim.VoyageStart=voyage;SweepSim.GateBillShield=shield;}
    }
}
