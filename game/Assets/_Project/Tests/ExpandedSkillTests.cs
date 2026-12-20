using SalvageRun.Orbit.Sim;
using System.Reflection;
using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
public class ExpandedSkillTests
{
 [TestCase(1,"laser_cycle")]
 [TestCase(6,"cluster_cycle")]
 [TestCase(7,"rail_cycle")]
 public void CycleReadoutUsesActualChanceAtCurrentWeaponLevel(int weapon,string id)
 {
     var sim=Fixture(SweepSim.WeaponNode[weapon]);
     for(int i=0;i<=1;i++)
     {
         Own(sim,id,i);
         Assert.That(sim.SkillReadout(id,i),Does.Contain((100*sim.ProcChance(weapon)).ToString("0.#")+"%"));
     }
 }
 static int checks;
 static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static int Ix(string id)=>Array.FindIndex(SweepSim.Nodes,n=>n.id==id);
 static void Own(SweepSim s,string id,int n=1)=>s.S.lv[Ix(id)]=n;
 static void Call(SweepSim s,string m,params object[] a)=>typeof(SweepSim).GetMethod(m,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(s,a);
 static SweepSim Fixture(params string[] skills){var s=new SweepSim(new SweepState{main=0},new SweepMeta(),1210);Own(s,"c_pow",3);foreach(var id in skills)Own(s,id);s.StartRun();s.R.junk.Clear();s.R.pend.Clear();s.R.mines.Clear();s.Events.Clear();s.R.ax=600;s.R.ay=300;return s;}
 static Junk Add(SweepSim s,double x,double y){var j=new Junk{id=90000+s.R.junk.Count,k=SweepSim.Sat,x=x,y=y,hp=100000,max=100000,fade=1,free=true};s.R.junk.Add(j);return j;}
 [Test]
 public void CatalogMigrationAndMechanics()
 {
  for(int ship=0;ship<3;ship++){
   var s=new SweepSim(new SweepState{main=ship,planets=4095,cash=1e15},new SweepMeta(),3);int count=0;
   for(int i=0;i<SweepSim.NodeCount;i++){string id=SweepSim.Nodes[i].id;if(SweepSim.Retired(i)||s.OtherShipNode(i)||id.StartsWith("p_"))continue;Check((Array.IndexOf(SweepSim.CommonSkills,id)>=0?1:0)+Enumerable.Range(0,SweepSim.SkillRoutes.Length).Count(r=>s.RouteStats(r).Contains(i))==1,"No unique home: "+id);}
   for(int r=0;r<SweepSim.SkillRoutes.Length;r++){
    var steps=s.RouteSteps(r);count+=steps.Count;Check(steps.Count<=(SweepSim.RouteBranches.ContainsKey(r)?13:9),"Overflow");Check(steps.Count==steps.Select(x=>x.key).Distinct().Count(),"Duplicate stage");Check(steps.Count==s.RouteStats(r).Sum(i=>SweepSim.Tiles(i)),"Missing stage");double cash=s.S.cash;
    for(int k=0;k<steps.Count;k++){var st=steps[k];if(s.RouteBranchBlocked(st.stat)){Check(!s.BuyTile(st.stat),"Exclusive branch");continue;}if(k+1<steps.Count&&steps[k+1].stat!=st.stat&&SweepSim.RouteBranchSlot(steps[k+1].stat)<0)Check(!s.BuyTile(steps[k+1].stat),"Skipped prerequisite");Check(s.BuyTile(st.stat),"Cannot buy discovered route: "+SweepSim.Nodes[st.stat].id);Check(s.S.lv[st.stat]==st.level,"Wrong stage");}
    Check(s.ResetSkillRoute(r)&&s.S.cash==cash,"Refund");Check(!s.ResetSkillRoute(r),"Duplicate refund");
   }
   Debug.Log($"PASS ship {ship}: {count} steps, unique homes, ordered discovered-route purchases and exact refunds");
   for(int i=0;i<SweepSim.NodeCount;i++)if(!SweepSim.Retired(i)&&!s.OtherShipNode(i)&&!SweepSim.Nodes[i].id.StartsWith("p_"))s.S.lv[i]=SweepSim.Nodes[i].max;
   s.StartRun();s.R.fuel=s.R.max=1000;
   for(int i=0;i<3600&&!s.R.over;i++)s.Tick(1.0/30,480+Math.Sin(i*.03)*240,300+Math.Cos(i*.02)*130,true,false);
   Check(!double.IsNaN(s.S.cash)&&!double.IsInfinity(s.S.cash)&&s.R.dmgBy.All(v=>!double.IsNaN(v)&&!double.IsInfinity(v)),"Nonfinite combat");Check(!s.ResetSkillRoute(0),"Refund during combat");Debug.Log($"PASS full catalog combat ship {ship}: {s.R.t:0.0}s");
  }
  var old=new SweepState{version=47,lv=new int[286],skillPaid=new double[286],skillLedgerVersion=1,cash=12345};old.lv[Ix("d_n")]=2;old.skillPaid[Ix("d_n")]=999;old.lv[Ix("d_king")]=1;old.skillPaid[Ix("d_king")]=50;
  var meta=new SweepMeta();SweepSaveValidation.Validate(old,meta);var migrated=new SweepSim(old,meta,3);
  Check(migrated.S.lv.Length==SweepSim.NodeCount&&migrated.S.version==SweepState.CurrentVersion&&migrated.Lv("d_n")==2&&migrated.S.skillPaid[Ix("d_n")]==999,"Migration lost active purchases");Check(migrated.Lv("d_king")==0&&migrated.S.cash==12395,"Retired migration");
  var restored=JsonUtility.FromJson<SweepState>(JsonUtility.ToJson(migrated.S));SweepSaveValidation.Validate(restored,meta);var reload=new SweepSim(restored,meta,3);Check(reload.S.cash==12395,"Repeated migration refund");Check(reload.ResetSkillRoute(0)&&reload.S.cash==13394,"Historic refund repriced");
  var a=Fixture("w_laser");Own(a,"w_laser_u",3);Add(a,600,300);Add(a,600,410);a.DebugFireW(1,600,300);
  var b=Fixture("w_laser","laser_pair");Own(b,"w_laser_u",3);Add(b,600,300);var second=Add(b,600,410);b.DebugFireW(1,600,300);Debug.Log($"LASER base={a.Events.Count(e=>e.kind==SwEv.Laser)} pair={b.Events.Count(e=>e.kind==SwEv.Laser)} hp={second.hp} pow={b.Pow}");Check(b.Events.Count(e=>e.kind==SwEv.Laser)==a.Events.Count(e=>e.kind==SwEv.Laser)+1&&second.hp<second.max,"Pair laser");
  foreach(var p in new[]{(1,"w_laser","laser_cycle"),(6,"w_clus","cluster_cycle"),(7,"w_rail","rail_cycle")}){var s=Fixture(p.Item2);double before=s.ProcChance(p.Item1);Own(s,p.Item3);Check(Math.Abs(s.ProcChance(p.Item1)/before-1.35)<1e-9,"Proc modifier");}
  a=Fixture("w_frz");var frozen=Add(a,600,300);a.DebugFireW(5,600,300);double hold=frozen.frz;b=Fixture("w_frz","frost_hold","frost_brittle");frozen=Add(b,600,300);b.DebugFireW(5,600,300);Check(Math.Abs(frozen.frz-hold-.8)<1e-9&&Math.Abs(b.FrzMul-2.7)<1e-9,"Freeze");
  a=Fixture("w_mine");for(int i=0;i<8;i++)a.DebugFireW(4,600+i*10,300);b=Fixture("w_mine","mine_stock","mine_fuse");for(int i=0;i<8;i++)b.DebugFireW(4,600+i*10,300);Check(a.R.mines.Count==3&&b.R.mines.Count==5&&b.R.mines.All(m=>m.t==.2),"Mines");
  a=Fixture("w_orb");a.DebugFireW(8,600,300);b=Fixture("w_orb","orb_fast","orb_radius");b.DebugFireW(8,600,300);Check(Math.Abs(b.R.pend[0].t/a.R.pend[0].t-.7)<1e-9&&Math.Abs(b.R.pend[0].R/a.R.pend[0].R-1.25)<1e-9,"Orb geometry/timing");
  b=Fixture("w_clus","cluster_target","cluster_radius");for(int i=0;i<4;i++)Add(b,570+i*20,300+i*5);b.DebugFireW(6,600,300);Check(b.R.pend.Skip(1).Take(4).Select(x=>(x.x,x.y)).Distinct().Count()==4,"Cluster target distribution");Check(Math.Abs(b.R.pend[1].R-20)<1e-9,"Fragment radius");
  b=Fixture("w_rail","rail_finish");Add(b,200,100);Add(b,350,100);Call(b,"RailLine",100.0,100.0,1.0,0.0,300.0,false,1.0,0);Check(b.R.pend.Count==1&&b.R.pend[0].x==350&&b.R.pend[0].y==100,"Rail blast position");
  b=Fixture("v_volley","salvo_opening");Check(b.R.volley==0,"Charge without weapons");
  a=Fixture("v_volley","w_laser","w_mine");
  Check(a.R.volley==.2,"Base charge");
  b=Fixture("v_volley","w_laser","w_mine","salvo_opening","salvo_duration");
  Check(b.R.volley==.5,"Opening charge");
  double gain=b.VolleyGain;Own(b,"salvo_charge",2);Check(b.VolleyGain==gain*1.5,"Salvo gain");b.R.volley=1;Check(b.FireVolley()&&Math.Abs(b.R.volleyT-.9)<1e-9,"Salvo duration");
  b=Fixture("n_seed","nova_early");Check(b.R.novaCd==3,"Early star");b=Fixture("b_n","bh_ready","bh_pull");b.R.t=5;Call(b,"HoleRoll");Check(b.R.holding&&b.PullF==1.4,"Black hole");
  Debug.Log($"PASS {checks} assertions: catalog, saves, refunds, combat and new mechanics");
 }
}


