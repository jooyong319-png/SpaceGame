using System;
using System.Reflection;
using System.Text.Json;
using SalvageRun.Orbit.Sim;
static class SalvageChecks
{
    static int count;
    static void Check(bool ok,string name) {count++;if(!ok)throw new Exception(name);}
    static SweepSim Reload(SweepSim s) {var o=new JsonSerializerOptions{IncludeFields=true};return new SweepSim(JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(s.S,o),o),s.M,7);}
    static void End(SweepSim s) {typeof(SweepSim).GetMethod("EndRun",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(s,null);}
    public static void Run()
    {
        count=0;var s=new SweepSim(null,null,7);
        Check(SweepSim.TileZone(SweepSim.NodeAt("q_auto"),1)==3,"early Auto retained");
        s.QueueSalvage();s.QueueSalvage();int id=s.S.offer[0],slot=Parts.Defs[id].slot;
        Check(s.PickOffer(0) && s.S.parts[slot]==id,"choice equips immediately");
        Check(s.S.offer.Count>0 && s.S.salvageTickets==0,"legacy reward queue preserved");
        double cash=s.S.cash;Check(s.PickOffer(-1) && s.S.cash>cash && s.S.offer.Count==0,"skip gives cash not materials");
        s.S.partOwned=new bool[Parts.Defs.Length];s.S.partOwned[id]=true;s.S.partTune=new int[Parts.Defs.Length];s.S.partTune[id]=5;s.S.materials=123;
        s=Reload(s);Check(s.S.parts[slot]==id,"equipped legacy part retained");
        Check(Math.Abs(s.Part("dmg")-Parts.Sum(s.S.parts,"dmg"))<1e-9,"retired tune bonus removed");
        Check(s.S.materials==123 && s.S.partTune[id]==5,"retired save data preserved");
        s.QueueSalvage();s.StartRun();Check(!s.PickOffer(0),"no equip during sortie");End(s);
        s=new SweepSim(null,null,7);s.S.regionalRecoveryMask=4095;
        for(int i=0;i<3;i++){s.StartRun();s.R.broke=0;End(s);}
        Check(s.S.materials==0 && s.S.offer.Count==0,"no material or every-three-run reward");
        s=new SweepSim(null,null,7);s.S.cash=s.BillAmount;Check(s.PayBill(),"bill payable");
        Check(s.S.keys==0 && s.S.offer.Count==0,"bill gives no physical reward");
        s.StartRun();s.R.broke=1;s.R.lgBroke[0]=1;End(s);Check(s.S.keys==1 && s.S.offer.Count>0,"regional first reward retained");
        s.PickOffer(-1);s.StartRun();s.R.broke=1;End(s);Check(s.S.keys==1 && s.S.offer.Count==0,"regional reward only once");
        s=new SweepSim(null,null,7);s.S.planets|=1<<SweepSim.OrbitOrder[3];s.S.orbit=SweepSim.OrbitOrder[3];s.S.regionalRecoveryMask=4095;
        s.S.expeditionWork[3]=SweepSim.ExpeditionQuota[3]/3.0-1;s.StartRun();s.R.broke=2;cash=s.S.cash;End(s);
        Check(s.ExpeditionStage(3)>=1 && s.S.cash>cash,"regional work and cash retained");
        Check(s.S.materials==0 && s.S.offer.Count==0,"milestone has no inventory management reward");
        Console.WriteLine($"Simplification checks: {count} passed");
    }
}
