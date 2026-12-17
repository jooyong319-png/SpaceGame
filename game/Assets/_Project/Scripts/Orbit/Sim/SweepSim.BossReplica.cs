using System;
namespace SalvageRun.Orbit.Sim {
 public sealed class BossReplicaState {
  public Junk body; public double x,y,anchorX,anchorY,unit,bornAt,endedAt=-1; public bool destroyed,expired; public int shots;
 }
 public sealed partial class SweepSim {
  public const double ReplicaFirstShot=2.2,ReplicaShotSpacing=2.1,ReplicaLifetime=5.8;
  const double ReplicaSpeed = .059;
  void ReplicaOrbitPoint(double angle,double radius,double frozen,double time,out double x,out double y){
   double a=angle+ReplicaSpeed*Math.Max(0,time-frozen);
   radius=RadiusAfterOrbitPull(radius,Big,time);
   x=EX+Math.Cos(a)*radius;y=EY+Math.Sin(a)*radius*Tilt;
  }
  bool ReplicaOrbitClear(Junk boss,double angle,double radius,double unit,double cx,double cy){
   // Includes rotated bodies, hit flash, perspective and a visible gap.
   double clearance=Math.Max(200,JR(boss)/unit*5.9+100)+8;
   double startX=EX+Math.Cos(angle)*radius,startY=EY+Math.Sin(angle)*radius*Tilt;
   double frozen=Math.Max(boss.frz,Lv("z5_prison")>0?Math.Max(0,R.prisonUntil-R.t):0);
   // Check formation, attack and dissolve, including one frozen body.
   for(int step=0;step<=30;step++){
    double t=step*.25;
    ReplicaOrbitPoint(angle,radius,0,t,out double x,out double y);
    ReplicaOrbitPoint(boss.a,boss.rr,frozen,t,out double bx,out double by);
    double px=480+(x-cx)/unit,py=270-(y-cy)/unit;
    if(px<120||px>840||py<180||py>355||px<442&&py<284)return false;
    bool Near(double ax,double ay,double gx,double gy){double dx=(ax-gx)/unit,dy=(ay-gy)/unit;return dx*dx+dy*dy<clearance*clearance;}
    if(Near(x,y,bx,by)||Near(startX,startY,bx,by)||Near(x,y,boss.x,boss.y))return false;
   }
   return true;
  }
  bool PickReplicaOrbit(Junk boss,double unit,double cx,double cy,out double angle,out double radius){
   angle=radius=0;int chosen=-1;var orbit=Orbits[S.orbit];
   // Prefer the boss's own orbit; a tight post-teleport orbit can use a nearby lane.
   double band=Bo-orbit.bi;
   var lanes=new[]{boss.rr,orbit.bi+band*.5,orbit.bi+band*.25,orbit.bi+band*.75,Bo,orbit.bi,260*unit,300*unit};
   for(int pass=0;pass<2&&chosen<0;pass++){
    if(pass==1)Boss.replicaUsedPositions=0;
    for(int lane=0;lane<lanes.Length&&chosen<0;lane++){
     double r=lanes[lane];if(r<1||lane>0&&Math.Abs(r-boss.rr)<1)continue;int valid=0;
     for(int i=0;i<64;i++){
      if((Boss.replicaUsedPositions&(1UL<<i))!=0)continue;
      double a=i*Math.PI*2/64;
      if(!ReplicaOrbitClear(boss,a,r,unit,cx,cy))continue;
      double px=480+(EX+Math.Cos(a)*r-cx)/unit,py=270-(EY+Math.Sin(a)*r*Tilt-cy)/unit;
      double dx=px-Boss.replicaLastPixelX,dy=py-Boss.replicaLastPixelY;
      if(Boss.hasReplicaPosition&&dx*dx+dy*dy<16*16)continue;
      if(rng.Next(++valid)==0){chosen=i;angle=a;radius=r;}
     }
    }
   }
   if(chosen<0)return false;
   Boss.replicaUsedPositions|=1UL<<chosen;Boss.hasReplicaPosition=true;
   Boss.replicaLastPixelX=480+(EX+Math.Cos(angle)*radius-cx)/unit;
   Boss.replicaLastPixelY=270-(EY+Math.Sin(angle)*radius*Tilt-cy)/unit;
   return true;
  }
  void BeginBossReplica(Junk boss){
   Boss.toX=boss.x;Boss.toY=boss.y;Boss.duration=ReplicaLifetime;
   double unit=MountViewHalf*100/540,cx=bossCameraHalf>0?bossCameraX:EX,cy=bossCameraHalf>0?bossCameraY:EY+ViewHalf*5;
   if(!PickReplicaOrbit(boss,unit,cx,cy,out double angle,out double radius)){
    Boss.kind=BossPatternKind.None;Boss.phase=0;Boss.cooldown=1.2;return;
   }
   int hp=BossReplicaHp;
   var d=new Junk{id=++R.idc,k=Big,hp=hp,max=hp,bossClone=true,bossCloneRadius=49*unit,a=angle,rr=radius,ws=boss.ws,rot=boss.rot,vr=boss.vr*.5,free=false,fade=1};
   Place(d);
   R.junk.Add(d);Boss.replica=new BossReplicaState{body=d,x=d.x,y=d.y,anchorX=d.x,anchorY=d.y,unit=unit,bornAt=R.t};
  }
  void DestroyBossReplica(Junk d){
   if(d.dead)return;d.dead=true;d.hp=0;
   var c=Boss.replica;if(c==null||c.body!=d)return;
   c.destroyed=true;c.endedAt=R.t;
  }
  void TickBossReplica(double dt){
   var c=Boss.replica;if(c==null){BossResolve(true);return;}
   if(c.body.dead&&!c.destroyed&&!c.expired){c.destroyed=true;c.endedAt=R.t;}
   if(!c.destroyed&&!c.expired){
    if(Boss.t>=ReplicaLifetime){c.expired=true;c.endedAt=R.t;c.body.dead=true;}
    else if(c.shots<2&&Boss.t>=ReplicaFirstShot+c.shots*ReplicaShotSpacing){
     Boss.targets.Add(new BossPatternTarget{startX=c.x,startY=c.y,launchTime=Boss.t});c.shots++;
    }
   }
   TickBossProjectiles(dt,false);if(R.over)return;
   if((c.destroyed||c.expired)&&R.t-c.endedAt>=.5&&Boss.targets.TrueForAll(q=>q.done||q.absorbed))BossResolve(Boss.absorbed==0);
  }
 }
}
