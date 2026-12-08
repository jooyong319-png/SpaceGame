using System;
using System.IO;
using System.Linq;
using SalvageRun.Orbit.Sim;
static partial class Program {
 static void ReviewAuto(string path) {
  SweepSim.BotEarn=1;Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
  using var output=new StreamWriter(path);output.WriteLine("mode\tseed\tseconds\tearned\tbroken\tactive_holes_at_end");
  foreach(int seed in new[]{3,7,11,19,23})foreach(bool auto in new[]{false,true}){
   var state=new SweepState{main=0,gateWait=5,orbit=SweepSim.OrbitOrder[4]};for(int z=0;z<=4;z++)state.planets|=1<<SweepSim.OrbitOrder[z];
   var sim=new SweepSim(state,new SweepMeta{bestZone=4},seed);
   foreach(string id in new[]{"c_pow","c_rad","c_fuel"})sim.S.lv[Array.FindIndex(SweepSim.Nodes,n=>n.id==id)]=2;
   foreach(string id in new[]{"w_laser","d_n","b_n"})sim.S.lv[Array.FindIndex(SweepSim.Nodes,n=>n.id==id)]=1;
   sim.StartRun();var run=sim.R;var aim=new SweepAutoAim();var rng=new Random(seed);sim.ManualFire=true;
   double x=480,y=300,tx=x,ty=y,next=0;
   while(!sim.R.over&&run.t<120){
    bool active=true;
    if(auto)active=aim.Tick(sim,Dt,ref x,ref y);
    else {next-=Dt;if(next<=0){Densest(sim,rng,ref tx,ref ty);next=.5;}double d=Math.Sqrt((tx-x)*(tx-x)+(ty-y)*(ty-y)),k=d<.001?1:Math.Min(1,380*Dt/d);x+=(tx-x)*k;y+=(ty-y)*k;}
    sim.FireHeld=active;sim.Tick(Dt,x,y,active,false);sim.Events.Clear();
   }
   output.WriteLine($"{(auto?"auto":"idealized_manual")}\t{seed}\t{run.t:F2}\t{run.Earned:F0}\t{run.broke}\t{run.shots}");
  }
 }
 static void ReviewFeel(string path) {
  SweepSim.BotEarn=1; Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
  using var output=new StreamWriter(path);output.WriteLine("skill\tseed\tlevel\tseconds\tearned\tbroken\tactive_holes_at_end\tprocs\tfirst_proc_seconds");
  foreach(var id in new[]{"c_pow","c_rad","c_fuel","e_val","w_laser","d_n","b_n","n_seed"})foreach(int seed in new[]{3,7,11})foreach(int level in new[]{0,1}){
   int ix=Array.FindIndex(SweepSim.Nodes,n=>n.id==id),zone=SweepSim.Zone[ix];
   var state=new SweepState{main=0,gateWait=5};for(int z=0;z<=zone;z++)state.planets|=1<<SweepSim.OrbitOrder[z];state.orbit=SweepSim.OrbitOrder[zone];
   var sim=new SweepSim(state,new SweepMeta(),seed);
   foreach(var core in new[]{"c_pow","c_rad","c_fuel"})sim.S.lv[Array.FindIndex(SweepSim.Nodes,n=>n.id==core)]=Math.Min(zone,2);
   sim.S.lv[ix]=level;sim.StartRun();var run=sim.R;sim.ManualFire=true;sim.FireHeld=true;
   double x=480,y=300,tx=x,ty=y,next=0,first=-1;int procs=0;var rng=new Random(seed);
   while(!sim.R.over&&run.t<120){
    next-=Dt;if(next<=0){Densest(sim,rng,ref tx,ref ty);next=.5;}
    double d=Math.Sqrt((tx-x)*(tx-x)+(ty-y)*(ty-y)),k=d<.001?1:Math.Min(1,380*Dt/d);x+=(tx-x)*k;y+=(ty-y)*k;
    sim.Tick(Dt,x,y,true,false);
    while(sim.Events.Count>0){var e=sim.Events.Dequeue();bool match=id=="b_n"?e.kind==SwEv.SkillReady&&e.v==1:id=="n_seed"?e.kind==SwEv.Nova&&e.k==0:id=="d_n"?e.kind==SwEv.Beam:e.kind==SwEv.Proc&&e.v==1;
     if(match){procs++;if(first<0)first=run.t;}}
   }
   output.WriteLine($"{id}\t{seed}\t{level}\t{run.t:F2}\t{run.Earned:F0}\t{run.broke}\t{run.shots}\t{procs}\t{first:F2}");
  }
  Console.WriteLine(path);
 }
}
