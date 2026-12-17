using System;
namespace SalvageRun.Orbit.Sim {
 public sealed partial class SweepSim {
  public const double RelayRadiusPixels=24,RelayTransferAt=.20,RelayTransferDuration=.65,RelayHealFraction=.05;
  static readonly double[,] RelayPositions={{220,340},{370,360},{610,360},{790,330},{800,230},{680,155},{490,155},{370,245},{200,250}};
  void BeginBossRelays(Junk boss){
   Boss.duration=6;Boss.relayHealBudget=Boss.relayHealApplied=Boss.relayHealed=0;Boss.relayFramed=false;
   double unit=MountViewHalf*100/540,cx=bossCameraHalf>0?bossCameraX:EX,cy=bossCameraHalf>0?bossCameraY:EY+ViewHalf*5;
   double bx=480+(Boss.toX-cx)/unit,by=270-(Boss.toY-cy)/unit;
   int start=rng.Next(RelayPositions.GetLength(0));
   for(int k=0;k<RelayPositions.GetLength(0)&&Boss.targets.Count<BossRelayCount;k++){
    int slot=(start+k*4)%RelayPositions.GetLength(0);double px=RelayPositions[slot,0],py=RelayPositions[slot,1];
    if(Math.Pow(px-bx,2)+Math.Pow(py-by,2)<Math.Pow(Math.Max(115,JR(boss)/unit*3+35),2))continue;
    double x=cx+(px-480)*unit,y=cy-(py-270)*unit;
    if(Boss.targets.Exists(q=>Math.Pow((q.x-x)/unit,2)+Math.Pow((q.y-y)/unit,2)<145*145))continue;
    const int hp=2;
    var d=new Junk{id=++R.idc,k=Chip,hp=hp,max=hp,bossRelay=true,bossRelayRadius=RelayRadiusPixels*unit,free=true,fade=1,x=x,y=y};
    R.junk.Add(d);Boss.targets.Add(new BossPatternTarget{junk=d,x=x,y=y,startX=x,startY=y,endX=px,endY=py,radius=d.bossRelayRadius});
   }
  }
  // Called once when the renderer captures its final composition, before the first reveal.
  // Afterwards the relays are world-anchored; camera entry/return never retargets them.
  public void SetBossRelayFrameView(double half,double cx,double cy){
   if(Boss.kind!=BossPatternKind.Targets||Boss.phase!=1||Boss.relayFramed||half<=0)return;
   Boss.relayFramed=true;double unit=half*100/540;
   foreach(var q in Boss.targets){
    q.x=q.startX=q.junk.x=cx+(q.endX-480)*unit;
    q.y=q.startY=q.junk.y=cy-(q.endY-270)*unit;
    q.radius=q.junk.bossRelayRadius=RelayRadiusPixels*unit;
   }
  }
  void DestroyBossRelay(Junk d){
   if(d.dead||Boss.kind!=BossPatternKind.Targets||Boss.phase!=2)return;
   d.dead=true;d.hp=0;var q=FindBossTarget(d);if(q==null)return;
   q.done=true;q.hp=0;q.hit=.25;q.resolvedAt=R.t;Boss.step++;
  }
  void TickBossRelays(){
   foreach(var q in Boss.targets){
    if(q.done)continue;
    if(q.junk.dead){q.done=true;q.hp=0;q.resolvedAt=R.t;Boss.step++;}
    else q.hp=q.junk.hp/(double)Math.Max(1,q.junk.max);
   }
   if(Boss.targets.TrueForAll(q=>q.done))BossResolve(true);
   else if(Boss.t>=Boss.duration)BossResolve(false);
  }
  void ResolveBossRelays(Junk boss){
   int remaining=0;
   foreach(var q in Boss.targets)if(!q.done){remaining++;q.absorbed=true;q.resolvedAt=R.t;q.junk.dead=true;}
   if(!Boss.success&&boss!=null)Boss.relayHealBudget=Math.Max(1,(int)Math.Ceiling(boss.max*RelayHealFraction))*remaining;
  }
  void TickRelayRecovery(Junk boss){
   if(Boss.success||boss==null)return;
   double progress=Math.Max(0,Math.Min(1,(Boss.t-RelayTransferAt)/RelayTransferDuration));
   int amount=(int)Math.Floor(Boss.relayHealBudget*progress),delta=Math.Max(0,amount-Boss.relayHealApplied);
   Boss.relayHealApplied=amount;
   int healed=Math.Min(Math.Max(0,boss.max-boss.hp),delta);boss.hp+=healed;Boss.relayHealed+=healed;
  }
 }
}
