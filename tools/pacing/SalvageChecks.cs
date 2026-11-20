using System;
using System.Reflection;
using System.Text.Json;
using SalvageRun.Orbit.Sim;
static class SalvageChecks
{
    static int count;
    static void Check(bool ok,string name) {count++;if(!ok)throw new Exception(name);}
    internal static SweepSim Reload(SweepSim s) {var o=new JsonSerializerOptions{IncludeFields=true};return new SweepSim(JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(s.S,o),o),s.M,7);}
    internal static void End(SweepSim s) {typeof(SweepSim).GetMethod("EndRun",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(s,null);}
    public static void Run()
    {
        count=0;var s=new SweepSim(null,null,7);
        Check(SweepSim.TileZone(SweepSim.NodeAt("q_auto"),1)==3,"early Auto retained");
        s.QueueSalvage();s.QueueSalvage();int id=s.S.offer[0],slot=Parts.Defs[id].slot;
        bool Has(SweepSim q) {foreach(var g in q.S.gear) if(g.template==id && g.kind==SweepSim.GearPartFirst+slot) return true; return false;}   // 11-21 고른 부품은 장비로 받는다 (전: 바로 끼움)
        Check(s.PickOffer(0) && Has(s),"choice gives the part as gear");
        Check(s.S.offer.Count>0 && s.S.salvageTickets==0,"legacy reward queue preserved");
        double cash=s.S.cash;Check(s.PickOffer(-1) && s.S.cash>cash && s.S.offer.Count==0,"skip gives cash not materials");
        double p0=s.Part("dmg");s.S.partOwned=new bool[Parts.Defs.Length];s.S.partOwned[id]=true;s.S.partTune=new int[Parts.Defs.Length];s.S.partTune[id]=5;s.S.materials=123;
        s=Reload(s);Check(Has(s),"received part gear retained");
        Check(Math.Abs(s.Part("dmg")-p0)<1e-9,"retired tune bonus removed");
        Check(s.S.materials==123 && s.S.partTune[id]==5,"retired save data preserved");
        s.QueueSalvage();s.StartRun();Check(!s.PickOffer(0),"no equip during sortie");End(s);
        s=new SweepSim(null,null,7);s.S.regionalRecoveryMask=SweepSim.AllPlanets;
        for(int i=0;i<3;i++){s.StartRun();s.R.broke=0;End(s);}
        Check(s.S.materials==0 && s.S.offer.Count==0,"no material or every-three-run reward");
        s=new SweepSim(null,null,7);s.S.cash=s.BillAmount;Check(s.PayBill(),"bill payable");
        Check(s.S.keys==0 && s.S.offer.Count==0,"bill gives no physical reward");
        s.StartRun();s.R.broke=1;s.R.lgBroke[0]=1;End(s);Check(s.S.keys==1 && s.S.offer.Count>0,"earth first sortie reward retained");
        s.PickOffer(-1);s.StartRun();s.R.broke=1;End(s);Check(s.S.keys==1 && s.S.offer.Count==0,"regional reward only once");
        s.StartRun();Check(s.DebugBreakGate(),"earth gate breakable");for(int t=0;t<60 && !s.R.over;t++)s.Tick(0.05,600,360,true,false);if(!s.R.over)End(s);
        Check(s.S.keys==1+SweepSim.GateCores && s.S.offer.Count>0 && (s.S.regionalRecoveryMask&2)!=0,"first gate = core +2 · one salvage (moon arrival gives none · 11-15)");
        s.PickOffer(-1);Check(s.S.offer.Count==0 && s.S.salvageTickets==0,"only one salvage per gate");
        s=new SweepSim(null,null,7);s.S.planets|=1<<SweepSim.OrbitOrder[3];s.S.orbit=SweepSim.OrbitOrder[3];s.S.regionalRecoveryMask=SweepSim.AllPlanets;
        s.S.expeditionWork[3]=0;Check(!s.TileStageLocked(SweepSim.NodeAt("mg_link"),1),"arrival unlocks without work quota");
        s.StartRun();s.R.broke=2;End(s);Check(s.S.materials==0,"no retired material rewards");
        Console.WriteLine($"Simplification checks: {count} passed");
    }
}
