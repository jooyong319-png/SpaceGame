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
        s.QueueSalvage();s.QueueSalvage();Check(s.S.salvageTickets==2 && s.S.offer.Count==0,"salvage is only queued (no pick window)");
        s.StartRun();Check(s.RunGot.Count==0,"run start clears the gained list");End(s);
        Check(s.S.salvageTickets==0 && s.S.offer.Count==0,"queued salvage is given at run end");
        var got=s.RunGot.FindAll(g=>g.kind>=SweepSim.GearPartFirst && g.template>=0);Check(got.Count>=2 && s.RunGot.Count>=3 && s.S.gear.Contains(got[0]),"two salvages become two part gears · plus the run drop");
        int id=got[0].template;
        bool Has(SweepSim q) {foreach(var g in q.S.gear) if(g.template==id && g.kind==SweepSim.GearPartFirst+Parts.Defs[id].slot) return true; return false;}   // 11-21 고른 부품은 장비로 받는다 (전: 바로 끼움)
        double p0=s.Part("dmg");s.S.partOwned=new bool[Parts.Defs.Length];s.S.partOwned[id]=true;s.S.partTune=new int[Parts.Defs.Length];s.S.partTune[id]=5;s.S.materials=123;
        s=Reload(s);Check(Has(s),"received part gear retained");
        Check(Math.Abs(s.Part("dmg")-p0)<1e-9,"retired tune bonus removed");
        Check(s.S.materials==123 && s.S.partTune[id]==5,"retired save data preserved");
        {   // 11-23 옛 저장에 남은 offer · 인양 대기표는 불러올 때 부품 장비로 바꿔 비운다
            var o=new SweepSim(null,null,7);o.DebugRollOffer();int offered=o.S.offer.Count;o.S.salvageTickets=2;
            int Parts0(SweepSim q){int n=0;foreach(var g in q.S.gear)if(g.kind>=SweepSim.GearPartFirst)n++;return n;}
            int before=Parts0(o);o=Reload(o);
            Check(offered==3 && o.S.offer.Count==0 && o.S.salvageTickets==0 && Parts0(o)==before+3,"legacy offer + tickets become part gears on load");
            var overflow=new SweepSim(null,null,7);overflow.S.salvageTickets=14;double oldCash=overflow.S.cash,each=Math.Max(10,Math.Round(overflow.ShopBase*Parts.RarPrice[0]*0.25/10)*10);int oldParts=Parts0(overflow);overflow=Reload(overflow);Check(overflow.S.salvageTickets==0 && Parts0(overflow)==oldParts+12 && Math.Abs(overflow.S.cash-oldCash-2*each)<1e-6,"legacy tickets beyond twelve refunded as scrap");
        }
        s=new SweepSim(null,null,7);s.S.regionalRecoveryMask=SweepSim.AllPlanets;
        for(int i=0;i<3;i++){s.StartRun();s.R.broke=0;End(s);}
        Check(s.S.materials==0 && s.S.offer.Count==0,"no material or every-three-run reward");
        s=new SweepSim(null,null,7);s.S.cash=s.BillAmount;Check(s.PayBill(),"bill payable");
        Check(s.S.keys==0 && s.S.offer.Count==0,"bill gives no physical reward");
        s.StartRun();s.R.broke=1;s.R.lgBroke[0]=1;End(s);Check(s.S.keys==0 && s.RunGot.Count==2,"earth first sortie reward retained (one salvage part + the run drop)");
        s.StartRun();s.R.broke=1;End(s);Check(s.S.keys==0 && s.RunGot.Count==1,"regional reward only once (just the run drop)");
        s.StartRun();Check(s.DebugBreakGate(),"earth gate breakable");for(int t=0;t<60 && !s.R.over;t++)s.Tick(0.05,600,360,true,false);if(!s.R.over)End(s);
        Check(s.S.keys==0 && s.RunGot.Count>=3 && (s.S.regionalRecoveryMask&2)!=0,"first gate = one salvage (core removed 11-23) (moon arrival gives none · 11-15)");
        Check(s.S.offer.Count==0 && s.S.salvageTickets==0,"only one salvage per gate");
        s=new SweepSim(null,null,7);s.S.planets|=1<<SweepSim.OrbitOrder[3];s.S.orbit=SweepSim.OrbitOrder[3];s.S.regionalRecoveryMask=SweepSim.AllPlanets;
        s.S.expeditionWork[3]=0;Check(!s.TileStageLocked(SweepSim.NodeAt("mg_link"),1),"arrival unlocks without work quota");
        s.StartRun();s.R.broke=2;End(s);Check(s.S.materials==0,"no retired material rewards");
        {   // 11-23 판 드롭 — 끝내면 최소 GearRunBase 개 · 관문 · 금고가 확률로 더 얹되 합쳐 GearDropMax 개까지
            double gg=SweepSim.GearGateDrop,gv=SweepSim.GearVaultDrop;
            var d=new SweepSim(null,null,11);d.S.regionalRecoveryMask=SweepSim.AllPlanets;
            d.StartRun();d.R.broke=1;End(d);Check(d.LastGearRunDrops.Count==SweepSim.GearRunBase,"run end always gives the base drop");
            var tryDrop=typeof(SweepSim).GetMethod("GearTryRunDrop",BindingFlags.Instance|BindingFlags.NonPublic);
            d.StartRun();for(int i=0;i<9;i++)tryDrop.Invoke(d,new object[]{1.0});End(d);
            Check(d.LastGearRunDrops.Count==SweepSim.GearDropMax && d.RunGot.Count>=SweepSim.GearDropMax,"gate/vault extras stop at GearDropMax");
            d.StartRun();for(int i=0;i<9;i++)tryDrop.Invoke(d,new object[]{0.0});End(d);Check(d.LastGearRunDrops.Count==SweepSim.GearRunBase,"no extras when the chance fails");
            SweepSim.GearGateDrop=gg;SweepSim.GearVaultDrop=gv;
        }
        Console.WriteLine($"Simplification checks: {count} passed");
    }
}
