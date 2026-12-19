using System;
namespace SalvageRun.Orbit.Sim {
 public sealed partial class SweepSim {
  public const double BossProjectileFlight=3.8, BossProjectileSpacing=.85;
  public const double BossTeleportAt=.28;
  // Native 960x540 viewport offsets: keep the full 60px shell clear of HUD and chat.
  static readonly double[,] BossProjectileDestinations={
   {250,-95},{-290,-95},{80,40},{-120,-95},{300,35},{25,-95}
  };
  void SetBossProjectileDestination(BossPatternTarget q,double unit){
   double cx=bossCameraHalf>0?bossCameraX:EX,cy=bossCameraHalf>0?bossCameraY:EY+ViewHalf*5;
   int count=BossProjectileDestinations.GetLength(0);
   for(int attempt=0;attempt<count;attempt++){
    int slot=Boss.projectileSequence;Boss.projectileSequence=(slot+1)%count;
    q.endX=cx+BossProjectileDestinations[slot,0]*unit;
    q.endY=cy+BossProjectileDestinations[slot,1]*unit;
    double dx=(q.endX-q.startX)/unit,dy=(q.endY-q.startY)/unit;
    // Skip nearby destinations so the shot visibly separates from its source.
    if(dx*dx+dy*dy>=140*140)break;
   }
  }
  public bool BossHasProjectiles => Boss.kind==BossPatternKind.Projectiles||Boss.kind==BossPatternKind.Teleport||Boss.kind==BossPatternKind.Replica;
  void ClearBossProjectiles(){
   if(R!=null)foreach(var d in R.junk)if(d.BossConstruct)d.dead=true;
  }
  Junk AimedBossConstruct(double x,double y,double padding=0){
   if(AutoControlling)return null;
   Junk best=null;double nearest=double.MaxValue;
   foreach(var d in R.junk){if(!d.BossConstruct || !PrimaryEligible(d))continue;double dx=d.x-x,dy=d.y-y,dd=dx*dx+dy*dy;
    if(dd<=Math.Pow(JR(d)+padding,2)&&dd<nearest){best=d;nearest=dd;}}
   return best;
  }
  void DestroyBossProjectile(Junk d){
   if(d.dead)return;d.hp=0;d.dead=true;
   var q=FindBossTarget(d);if(q==null)return;
   q.done=true;q.hp=0;q.hit=.12;q.resolvedAt=R.t;
  }
  void TickBossProjectiles(double dt,bool resolve=true){
   // Positions and collision radii use the same camera/pixel conversion as the renderer.
   double unit=MountViewHalf*100/540;
   int resolved=0;
   for(int i=0;i<Boss.targets.Count;i++){
    var q=Boss.targets[i];
    if(q.done||q.absorbed){resolved++;continue;}
    bool teleport=Boss.kind==BossPatternKind.Teleport;
    double age=Boss.t-(Boss.kind==BossPatternKind.Replica?q.launchTime:teleport?BossTeleportAt:.25+i*BossProjectileSpacing);if(age<0)continue;
    if(q.junk==null){
     const int hp=2;
     q.junk=new Junk{id=++R.idc,k=Chip,hp=hp,max=hp,bossProjectile=true,free=true,fade=1};R.junk.Add(q.junk);
     if(teleport){q.startX=GateJunk.x;q.startY=GateJunk.y;}
     if(teleport||Boss.kind==BossPatternKind.Replica)SetBossProjectileDestination(q,unit);
    }
    var d=q.junk;if(d.dead){q.done=true;q.resolvedAt=R.t;resolved++;continue;}
    double p=Math.Min(1,age/BossProjectileFlight);q.flight=p;
    // Straight fan-out; no homing to the cursor. Size gives an approaching-camera cue.
    double side=i==0?-1:1;
    q.x=d.x=Boss.toX+side*(24+135*p)*unit;
    q.y=d.y=Boss.toY+(i==0?5:24)*p*unit;
    if(teleport||Boss.kind==BossPatternKind.Replica){
     // Each launch picks a different viewport destination once. No cursor tracking,
     // and camera shake cannot steer a missile that is already in flight.
     q.x=d.x=q.startX+(q.endX-q.startX)*p;
     q.y=d.y=q.startY+(q.endY-q.startY)*p;
    }
    q.radius=d.bossProjectileRadius=(17+43*p*p)*unit;
    q.hp=d.hp/(double)d.max;d.hit=Math.Max(0,d.hit-dt);
    if(p>=1){
     q.absorbed=true;q.resolvedAt=R.t;d.dead=true;resolved++;
     Boss.absorbed++;BossDamagePlayer(q.x,q.y);
    }
   }
   if(resolve&&resolved==Boss.targets.Count)BossResolve(Boss.absorbed==0);
  }
 }
}
