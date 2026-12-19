using System;
using System.Linq;
using System.Reflection;
using SalvageRun.Orbit.Sim;
#if !PURE_SIM_CHECKS
using NUnit.Framework;
#endif

public class SkillBranchTests
{
    static int Ix(string id)=>Array.FindIndex(SweepSim.Nodes,n=>n.id==id);
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Own(SweepSim s,string id,int level=1)=>s.S.lv[Ix(id)]=level;
    static object Call(SweepSim s,string name,params object[] args)=>typeof(SweepSim).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(s,args);
    static SweepSim Fixture(params string[] ids)
    {
        var s=new SweepSim(new SweepState{main=0,cash=1e14},new SweepMeta(),1210);
        Own(s,"c_pow",3);foreach(var id in ids)Own(s,id);s.StartRun();
        s.R.junk.Clear();s.R.pend.Clear();s.R.mines.Clear();s.R.drones.Clear();s.Events.Clear();s.R.ax=600;s.R.ay=300;s.ManualFire=true;
        return s;
    }
    static Junk Junk(SweepSim s,double x,double y,int kind=SweepSim.Sat)
    {
        var d=new Junk{id=90000+s.R.junk.Count,k=kind,x=x,y=y,hp=10000,max=10000,fade=1,free=true};s.R.junk.Add(d);return d;
    }
#if !PURE_SIM_CHECKS
    [Test]
#endif
    public void BranchPurchasesAndMigration()
    {
        foreach(int ship in new[]{0,1,2})foreach(var pair in SweepSim.RouteBranches)foreach(int side in new[]{0,pair.Value.Length/2})
        {
            var s=new SweepSim(new SweepState{main=ship,planets=4095,cash=1e14},new SweepMeta(),9);double cash=s.S.cash;
            Check(!s.BuyTile(Ix(pair.Value[side])),"Missing prerequisite accepted");
            if(pair.Value.Length==2)
            {
                var trunk=s.RouteSteps(pair.Key).Where(x=>SweepSim.RouteBranchSlot(x.stat)<0).ToArray();
                foreach(var step in trunk)Check(s.BuyTile(step.stat),"Trunk purchase");
                Check(s.BuyTile(Ix(pair.Value[side]))&&!s.BuyTile(Ix(pair.Value[1-side])),"Choose one awakening");
                Check(s.ResetSkillRoute(pair.Key)&&s.S.cash==cash,"Awakening refund");
                continue;
            }
            Check(!s.BuyTile(Ix(pair.Value[side+1])),"Missing upgrade prerequisite");
            var core=s.RouteSteps(pair.Key).Where(x=>SweepSim.RouteBranchSlot(x.stat)<0).ToArray();
            foreach(var step in core.Take(2))Check(s.BuyTile(step.stat),"Core purchase");
            Check(!s.BuyTile(Ix(pair.Value[side+1])),"Branch upgrade before root");
            Check(s.BuyTile(Ix(pair.Value[side]))&&s.BuyTile(Ix(pair.Value[side+1])),"Branch purchase");
            int other=side==0?2:0;
            Check(s.BuyTile(Ix(pair.Value[other]))!=SweepSim.ExclusiveRouteBranches(pair.Key),"Branch compatibility");
            foreach(var step in core.Skip(2))Check(s.BuyTile(step.stat),"Branch blocked common trunk");
            Check(s.ResetSkillRoute(pair.Key)&&s.S.cash==cash,"Exact branch refund");
            Check(s.RouteStats(pair.Key).All(i=>s.S.lv[i]==0&&s.S.skillPaid[i]==0),"Reset missed branch");
        }
        var old=new SweepState{main=0,version=48,lv=new int[309],skillPaid=new double[309],skillLedgerVersion=1,cash=500};
        old.lv[Ix("laser_pair")]=1;old.skillPaid[Ix("laser_pair")]=123;
        SweepSaveValidation.Validate(old,new SweepMeta());var loaded=new SweepSim(old,new SweepMeta(),3);
        Check(loaded.S.version==SweepState.CurrentVersion&&loaded.S.lv.Length==SweepSim.NodeCount&&loaded.Lv("laser_pair")==1&&loaded.S.skillPaid[Ix("laser_pair")]==123,"v48 migration");
        Check(loaded.ResetSkillRoute(3)&&loaded.S.cash==623,"Historic payment refund changed");
    }
#if !PURE_SIM_CHECKS
    [Test]
#endif
    public void DroneAndLaserBranchesChangeActualAttacks()
    {
        var s=Fixture("d_n","path_drone_focus");var giant=Junk(s,600,300,SweepSim.Big);var small=Junk(s,550,300);
        var a=new Drone{x=550,y=300};var b=new Drone{x=550,y=300};s.R.drones.Add(a);s.R.drones.Add(b);
        Check(Call(s,"BranchDroneTarget",a,small)==giant&&Call(s,"BranchDroneTarget",b,small)==giant,"Focus drones did not converge");
        Own(s,"path_drone_focus",0);Own(s,"path_drone_spread");Own(s,"d_grade",2);a.branchTarget=b.branchTarget=null;
        var ta=Call(s,"BranchDroneTarget",a,small);var tb=Call(s,"BranchDroneTarget",b,small);Check(ta!=null&&tb!=null&&ta!=tb,"Distributed drones share target");
        s=Fixture("w_laser","path_laser_focus");var target=Junk(s,600,300);double first=(double)Call(s,"FocusedLaserDamage"),last=first;
        for(int i=0;i<20;i++)last=(double)Call(s,"FocusedLaserDamage");Check(first==1&&last==2,"Focus laser cap");
        Own(s,"path_laser_focus_up");Check((double)Call(s,"FocusedLaserDamage")==2.6,"Focus damage upgrade");
        s.R.t+=2.1;Check((double)Call(s,"FocusedLaserDamage")==1.3,"Focus timeout retains purchased base damage");
        target.dead=true;Junk(s,600,300);Check((double)Call(s,"FocusedLaserDamage")==1.3,"Focus new target retains purchased base damage");
        s=Fixture("w_laser","path_laser_sweep");s.DebugFireW(1,600,300);
        Check(s.R.pend.Count==3&&s.R.pend.Select(x=>(x.x,x.y)).Distinct().Count()==3,"Sweep geometry");
        Check(s.R.pend.All(x=>x.laserSweep&&x.powerScale==.45),"Sweep power");
        foreach(var pulse in s.R.pend.ToArray())Call(s,"SweepLaserPulse",pulse);
        Check(s.Events.Count(e=>e.kind==SwEv.Laser)==3,"Sweep render events missing");
    }
#if !PURE_SIM_CHECKS
    [Test]
#endif
    public void MineBranchesAttachAndChainOnce()
    {
        var s=Fixture("w_mine","path_mine_stick","path_mine_stick_up");var d=Junk(s,600,300);s.DebugFireW(4,600,300);s.R.mines[0].t=0;
        Call(s,"Mines",.1);Check(s.R.mines[0].attached==d&&s.R.pend.Count==0,"Mine failed to attach");
        d.x=630;Call(s,"Mines",.4);Check(s.R.mines[0].x==630&&s.R.pend.Count==0,"Mine not following target");
        Call(s,"Mines",.7);Check(s.R.mines.Count==0&&s.R.pend.Count==1&&s.R.pend[0].powerScale==1.5,"Attachment explosion");
        s=Fixture("w_mine","path_mine_chain");Junk(s,600,300);
        foreach(double x in new[]{600.0,670,740}){s.DebugFireW(4,x,300);s.R.mines.Last().t=0;}
        Call(s,"Mines",.01);Check(s.R.pend.Count==1,"Chain exploded all at once");
        for(int i=0;i<10;i++)Call(s,"Mines",.05);
        Check(s.R.mines.Count==0&&s.R.pend.Count==3,"Chain missed or duplicated a mine");
        for(int i=0;i<10;i++)Call(s,"Mines",.05);Check(s.R.pend.Count==3,"Chain repeat");
    }
#if !PURE_SIM_CHECKS
    [Test]
#endif
    public void ColdAndSalvoBranchesUseTheirOwnRules()
    {
        var s=Fixture("w_frz","path_frost_hold","path_frost_spread");var d=Junk(s,600,300);d.frz=3.8;
        Check((double)Call(s,"ExtendedFreeze",d,1.0)==4,"Freeze cap");Own(s,"path_frost_hold_up");Check((double)Call(s,"ExtendedFreeze",d,1.0)==4.8,"Freeze upgraded extension");
        var near=Junk(s,640,300);var far=Junk(s,690,300);Call(s,"SpreadFreeze",d);Check(near.frz==.6&&far.frz==0,"Freeze spread geometry");
        s=Fixture("w_laser","w_mine","v_volley","path_salvo_focus");Junk(s,610,300);var outside=Junk(s,300,300);
        object[] args={0.0,0.0};Check((bool)Call(s,"PickBranchedSalvo",args)&&(double)args[0]==610,"Salvo focus");
        Own(s,"path_salvo_focus",0);Own(s,"path_salvo_spread");args=new object[]{0.0,0.0};Check((bool)Call(s,"PickBranchedSalvo",args),"Salvo pick 1");double x=(double)args[0];
        args=new object[]{0.0,0.0};Check((bool)Call(s,"PickBranchedSalvo",args)&&x!=(double)args[0],"Salvo repeats target prematurely");
    }
}
