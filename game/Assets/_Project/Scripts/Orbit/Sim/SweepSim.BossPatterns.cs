using System;
using System.Collections.Generic;
namespace SalvageRun.Orbit.Sim {
 public enum BossPatternKind { None, Teleport, Dash, AbsorbAttack, AbsorbShield, Targets, Charge, Launchers, Cables, Projectiles, Replica,
    StationCore, MoonVault, Sandstorm, OreSeam, GreatSpot, IceRing, EngineJump,
    Thunder, CometFall, IceFall, SolarBurst, RiftTear }
 public sealed class BossPatternTarget { public double flight,radius,resolvedAt,launchTime; public double x,y,startX,startY,endX,endY,startRot,hp=1,hit; public bool done,absorbed; public Junk junk; }
 // A short relocation in the current orbit doesn't consume a turn in the attack deck.
 public sealed class OrbitWarp {
  public double foldAt,angle,x,y;
  public bool landed;
 }
 public sealed class BossPatternState {
  public readonly SignatureState signature = new SignatureState();
  public BossReplicaState replica;
  public BossPatternTarget patrolShot;
  public double patrolUnit, patrolLift;
  public OrbitWarp orbitWarp;
  public double wakeX, wakeY;
  public int projectileSequence;
  public bool hasReplicaPosition;
  public ulong replicaUsedPositions;
  public double replicaLastPixelX,replicaLastPixelY;
  public BossPatternKind kind; public double t,duration,cooldown=3.4,fromX,fromY,toX,toY,impactX,impactY,shield,impactFlash,shieldMax;
  public int relayHealBudget,relayHealApplied,relayHealed;public bool relayFramed;
  public double armorHitAt=-10;
  public int phase,serial,encounterTurn,hitsTaken,step,absorbed,successes,failures; // 0 idle, 1 warning, 2 response, 3 outcome
  public double lastFuelDamage,fuelDamageAt=-999;
  public double chargeDamage,chargeRequired,chargeHeat,chargeFocus,returnX,returnY; public int chargeLastHp;
  public bool success,impacted; public readonly List<BossPatternTarget> targets=new List<BossPatternTarget>();
 }
 public sealed partial class SweepSim {
  public BossPatternState Boss = new BossPatternState();
  public bool BossPatternsEnabled=true;
  public const double BossHitFuelFraction=.10;
  // In the outer campaign the telegraphed signature is the big hit.
  // Ordinary projectiles and endless encounters retain their original cost.
  public double BossImpactFraction => (!M.endless && IsOuterSignature
   ? .15 + .015 * (BossRank - 7) : BossHitFuelFraction) * Factor(KeepsakeEffect.Impact);
  void BossDamagePlayer(double x,double y,double portion=1) {
   if(R==null||R.over)return;
   double available=Math.Max(0,R.fuel);
   Boss.lastFuelDamage=Math.Min(available,Math.Max(0,R.max)*BossImpactFraction*portion);
   R.fuel=available-Boss.lastFuelDamage;
   R.lostToBoss+=Boss.lastFuelDamage;
   Boss.fuelDamageAt=R.t;Boss.hitsTaken++;
   Boss.impactFlash=BossImpactDuration;Boss.impactX=x;Boss.impactY=y;
   // Fuel depletion is handled by the normal run loop, including pending shots and contact feedback.
  }
  // Shared by simulation and rendering so the faster rush still damages on visible contact.
  public const double ChargeRushStart=.18,ChargeContactAt=.40,ChargeRecoilStart=.50,ChargeRecoilEnd=1.00,ChargeSettleEnd=.24,ChargeCameraReturn=.42;
  public double BossImpactAt => (Boss.kind==BossPatternKind.Charge || Boss.kind==BossPatternKind.Sandstorm)?ChargeContactAt:.85;
  public double BossImpactDuration => Boss.kind==BossPatternKind.Charge?.65:Boss.kind==BossPatternKind.AbsorbAttack?.9:.65;
  public bool BossFocusActive => BossPatternsEnabled&&Boss.phase>0&&R!=null&&!R.over&&GateJunk!=null&&(SignatureActive||Boss.kind==BossPatternKind.AbsorbAttack||Boss.kind==BossPatternKind.Charge||Boss.kind==BossPatternKind.Projectiles||Boss.kind==BossPatternKind.Targets);
  double BossFocusReturnDelay => SignatureActive?(Boss.success?StunSeconds:1.20):Boss.kind==BossPatternKind.Targets?(Boss.success?.25:.9):Boss.kind==BossPatternKind.Projectiles?.65:Boss.kind==BossPatternKind.Charge?(Boss.success?ChargeSettleEnd:ChargeRecoilEnd):(Boss.success?.30:1.5);
  public double BossFocus {
   get {
    if(!BossFocusActive)return 0;
    double returnDuration=Boss.kind==BossPatternKind.Targets?.6:Boss.kind==BossPatternKind.Charge?ChargeCameraReturn:.8;
    double p=Boss.phase==1?Math.Min(1,Boss.t/BossEntrySeconds):Boss.phase==3?1-Math.Max(0,Math.Min(1,(Boss.t-BossFocusReturnDelay)/returnDuration)):1;
    return p*p*(3-2*p);
   }
  }
  double bossPX,bossPY; bool bossHeld;
  public bool BossResponding => Boss!=null && Boss.phase==2 && Boss.kind>=BossPatternKind.AbsorbAttack && GateJunk!=null;
  public void BossPointer(double x,double y,bool held,bool pressed) { bossPX=x;bossPY=y;bossHeld=held; }
  static BossPatternKind[] CommonPatterns(int zone) {
   switch(zone) {
    case 0:return new[]{BossPatternKind.Charge};
    case 1:return new[]{BossPatternKind.Teleport,BossPatternKind.Charge};
    case 2:return new[]{BossPatternKind.Targets,BossPatternKind.Teleport};
    case 3:return new[]{BossPatternKind.AbsorbAttack,BossPatternKind.Charge};
    case 4:return new[]{BossPatternKind.Replica,BossPatternKind.Teleport};
    case 5:return new[]{BossPatternKind.Targets,BossPatternKind.AbsorbAttack};
    case 6:return new[]{BossPatternKind.Replica,BossPatternKind.Targets};
    case 7:return new[]{BossPatternKind.Charge,BossPatternKind.Teleport,BossPatternKind.AbsorbAttack};
    case 8:return new[]{BossPatternKind.Teleport,BossPatternKind.Replica};
    case 9:return new[]{BossPatternKind.AbsorbAttack,BossPatternKind.Targets,BossPatternKind.Charge};
    case 10:return new[]{BossPatternKind.Replica,BossPatternKind.Teleport,BossPatternKind.Targets};
    default:return new[]{BossPatternKind.Charge,BossPatternKind.Teleport,BossPatternKind.AbsorbAttack,BossPatternKind.Replica,BossPatternKind.Targets};
   }
  }
  // The signature opens, then recurs between the existing common attacks.
  public static BossPatternKind[] BossDeck(int zone) {
   var shared=CommonPatterns(zone);
   var deck=new BossPatternKind[shared.Length+1];
   deck[0]=SignatureFor(zone);
   shared.CopyTo(deck,1);
   return deck;
  }
  public static BossPatternKind BossPatternAt(int zone,int turn) {
   if(turn<=0||turn%2==0)return SignatureFor(zone);
   var shared=CommonPatterns(zone);
   return shared[(turn/2)%shared.Length];
  }
  static readonly double[] BossRecoveryByZone={7.0,6.9,6.8,6.25,5.4,5.8,6.1,6.0,5.9,5.7,5.4,5.1};
  public double BossRecoverySeconds => BossRecoveryByZone[Math.Min(11,BossRank)]
   + (!M.endless && BossRank>=9 ? .45 : 0);
  public int BossRelayCount => BossRank==2?2:3;
  public int BossAbsorbCount => BossRank==3?4:6;
  public int BossChargeDamageRequired => Math.Max(4, (int)Math.Ceiling(GateMax * (.065 + .002 * BossRank)));
  // Accurate sustained fire can interrupt even with a starter weapon. Shots drain the attack charge against armor.
  public const double BossFocusFireSeconds = 4.0;
  public double ChargeProgress => Boss.chargeDamage<=0 ? 0 :
   Math.Min(1,Math.Max(Boss.chargeDamage/Math.Max(1,Boss.chargeRequired),Boss.chargeFocus/BossFocusFireSeconds));
  public int BossReplicaHp => BossRank<6?3:4;
  public string BossInstruction {
   get { if(SignatureActive)return SignatureHint; switch(Boss.kind) {
    case BossPatternKind.Replica:return Loc.T("복제 · 지직거리는 복제체를 부수면 추가 공격 저지");
    case BossPatternKind.Projectiles:return Loc.T("탄두 발사 · 날아오는 탄두를 사격해 파괴");
    case BossPatternKind.Teleport:return Loc.T("공간 이동 · 순간이동하며 발사한 미사일을 사격해 파괴");
    case BossPatternKind.Dash:return Loc.T("추진 이동 · 정지 후 공격 기회");
    case BossPatternKind.AbsorbAttack:return Loc.T("잔해 흡수 · 보라색 잔해를 사격해 흡수 저지");
    case BossPatternKind.AbsorbShield:return Loc.T("장갑 흡수 · 보라색 잔해를 사격해 흡수 저지");
    case BossPatternKind.Targets:return Loc.T("에너지 중계 · 중계기를 모두 파괴해 보스 회복 저지");
    case BossPatternKind.Charge:return Loc.T("돌진 준비 · 붉어진 보스를 공격해 저지");
    case BossPatternKind.Launchers:return Loc.T("발사 장치 · 붉은 발사구에 집중 사격");
    case BossPatternKind.Cables:return Loc.T("전력 연결 · 붉은 연결부를 사격해 절단");
    default:return "";
   } }
  }
  public void DebugStartBossPattern(BossPatternKind kind) { BeginBossPattern(kind); }
  void BeginBossPattern(BossPatternKind kind) {
   var g=GateJunk;if(g==null||R.over)return;
   EndPatrolShot();
   ClearSignature();
   ClearBossProjectiles();
   Boss.replica = null;
   Boss.kind = kind;
   Boss.phase = 1;
   Boss.t = 0;
   Boss.duration = kind == BossPatternKind.Charge ? 5.5 : kind == BossPatternKind.Cables ? 7 : 6;
   Boss.success = Boss.impacted = false;
   Boss.targets.Clear();
   Boss.step = Boss.absorbed = 0;
   Boss.serial++;
   Boss.chargeDamage = Boss.chargeHeat = Boss.chargeFocus = 0;
   Boss.chargeLastHp = g.hp;
   // Fixed encounter targets let purchased weapon upgrades make interruption easier.
   Boss.chargeRequired=BossChargeDamageRequired;
   Boss.fromX=Boss.returnX=g.x;Boss.fromY=Boss.returnY=g.y;
   Boss.toX=g.x>EX+30?EX-75:EX+155;Boss.toY=EY+15;
   if(SignatureActive){BeginSignature();return;}
   if(kind==BossPatternKind.Targets){Boss.toX=EX;Boss.toY=EY+10;BeginBossRelays(g);return;}
   if(kind==BossPatternKind.Replica){BeginBossReplica(g);return;}
   if (kind == BossPatternKind.Teleport)
   {
    // Stay on this lane. Only the warp itself owns the boss position.
    double angle = g.a + Math.PI * .87;
    Boss.toX = EX + Math.Cos(angle) * g.rr;
    Boss.toY = EY + Math.Sin(angle) * g.rr * Tilt;
    Boss.targets.Add(new BossPatternTarget());
   }
   // Fixed combat-safe band, never behind the lower-left broadcast or the HUD.
   if(kind>=BossPatternKind.AbsorbAttack) {
    Boss.toX=EX+65;Boss.toY=EY+10;
    if(BossFocusActive)Boss.toX=EX;
    int n=kind==BossPatternKind.Projectiles?2:kind==BossPatternKind.Charge?0:kind==BossPatternKind.AbsorbAttack?BossAbsorbCount:kind==BossPatternKind.AbsorbShield?6:3;
    for(int i=0;i<n;i++) {
     double a=(i/(double)n)*Math.PI*2;
     var q=new BossPatternTarget{x=EX+85+Math.Cos(a)*110,y=EY+25+Math.Sin(a)*65};
     if(kind==BossPatternKind.Projectiles){Boss.targets.Add(q);continue;}
     if(kind==BossPatternKind.Launchers){q.x=Boss.toX-52+i*52;q.y=Boss.toY+(i==1?-32:12);}
     if(kind==BossPatternKind.Cables){q.x=EX-60+i*125;q.y=EY+100;}
     if(kind==BossPatternKind.AbsorbAttack){
      // Keep nearby debris where it actually is. Only fill a sparse field with small, fading chips.
      q.x=Boss.toX+Math.Cos(a)*170;q.y=Boss.toY+Math.Sin(a)*105;
      Junk carrier=null;double nearest=double.MaxValue;
      foreach(var d in R.junk){
       if(d.dead||d.sig!=0||d.k==Fuel||d.k==Tank||d.att!=Att.None||d.hp>2||FindBossTarget(d)!=null)continue;
       double dx=d.x-Boss.toX,dy=d.y-Boss.toY;
       // Leave room for the HUD and broadcast after the 12% focus zoom, including sprite edges.
       if(dx*dx+dy*dy<85*85||dx*dx+dy*dy>250*250||d.x<EX-150||d.y<EY-95||d.y>EY+110||d.y>EY+40&&d.x<EX-90)continue;
       double dd=(d.x-q.x)*(d.x-q.x)+(d.y-q.y)*(d.y-q.y);if(dd<nearest){nearest=dd;carrier=d;}
      }
      if(carrier==null){
       carrier=Spawn(Chip,0,-1,Att.None,false);carrier.x=q.x;carrier.y=q.y;carrier.fade=0;
       // Summoned feed is brittle scrap, not a late-zone tank. Two basic beam hits can break it.
       carrier.hp=carrier.max=Math.Min(carrier.max,2);
      }
      q.junk=carrier;q.x=q.startX=carrier.x;q.y=q.startY=carrier.y;q.startRot=carrier.rot;
      carrier.free=true;carrier.vx=carrier.vy=0;carrier.capT=0;
      Boss.targets.Add(q);continue;
     }
     if(kind==BossPatternKind.AbsorbShield) {
      Junk best=null;double dist=double.MaxValue;foreach(var d in R.junk){if(d.dead||d.sig!=0||d.k==Fuel||FindBossTarget(d)!=null)continue;double dd=(d.x-q.x)*(d.x-q.x)+(d.y-q.y)*(d.y-q.y);if(dd<dist){best=d;dist=dd;}}
      if(best==null){best=Spawn(Chip,0,-1,Att.None,false);}
      best.x=q.x;best.y=q.y;best.free=true;best.vx=best.vy=0;best.capT=0;q.junk=best;
     }
     q.startX=q.x;q.startY=q.y;Boss.targets.Add(q);
    }
   }

  }

  BossPatternTarget FindBossTarget(Junk body, bool activeOnly = false)
  {
   if (body!=null && Boss.patrolShot?.junk==body) return Boss.patrolShot;
   foreach (var target in Boss.targets)
    if (target.junk == body && (!activeOnly || !target.done)) return target;
   return null;
  }

  // Includes ordinary debris temporarily used as a boss absorption target.
  internal bool BossObjective(Junk body) => body.BossConstruct || body.sig!=GateSig && BossOwnsMotion(body);
  bool AutoIgnores(Junk body) => AutoControlling && (BossObjective(body) || body.sig==GateSig && Lv("auto_boss")==0);

  bool BossOwnsMotion(Junk body)
  {
   if (body.bossProjectile && body==Boss.patrolShot?.junk) return true;
   if (!BossPatternsEnabled || Boss.phase == 0) return false;
   if (body.sig == GateSig)
    return Boss.kind == BossPatternKind.Teleport
     ? Boss.phase == 1 || Boss.phase == 2 && Boss.t < BossTeleportAt
     : Boss.kind != BossPatternKind.Replica;
   if (Boss.kind == BossPatternKind.AbsorbAttack && Boss.phase >= 3) return false;
   return FindBossTarget(body, activeOnly: true) != null;
  }

  int BossInterceptDamage(Junk d,int dmg) {
   if(d.sig!=GateSig||!BossPatternsEnabled)return dmg;
   if(SignatureArmor) {
    if(Boss.phase==2 && Boss.kind==BossPatternKind.Charge && !AutoControlling && dmgCat<=0)
     Boss.chargeDamage+=Math.Max(0,dmg);
    if(R.t-Boss.armorHitAt>.11) {
     Boss.armorHitAt=R.t;
     Emit(SwEv.GateFx,d.x,d.y,0,0);
    }
    return 0;
   }
   if(OrbitWarpHidden || Boss.kind==BossPatternKind.Teleport&&Boss.phase==2&&Boss.t<BossTeleportAt)return 0;
   if(Boss.shield>0){int spent=(int)Math.Min(dmg,Math.Ceiling(Boss.shield));Boss.shield=Math.Max(0,Boss.shield-spent);return dmg-spent;}
   return dmg;
  }
  void BossResolve(bool success) {
   if(SignatureActive)Boss.signature.resolvedTime=Boss.t;
   if(Boss.kind==BossPatternKind.Charge)Boss.chargeHeat=Math.Min(1,Boss.t/Boss.duration);
   Boss.success=success;Boss.phase=3;Boss.t=0;Boss.impacted=false;
   if(success)Boss.successes++;else Boss.failures++;
   var g=GateJunk;if(g!=null){Boss.fromX=g.x;Boss.fromY=g.y;}
   if(Boss.kind==BossPatternKind.Targets){ResolveBossRelays(g);return;}
   if(!BossHasProjectiles){Boss.impactX=ShipX;Boss.impactY=ShipY;}
   foreach(var q in Boss.targets)if(q.junk!=null&&!q.junk.dead){
    q.junk.capT=1;q.junk.free=true;
    if(Boss.kind==BossPatternKind.AbsorbAttack&&g!=null){double dx=q.junk.x-g.x,dy=q.junk.y-g.y,len=Math.Max(1,Math.Sqrt(dx*dx+dy*dy));q.junk.vx=dx/len*75;q.junk.vy=dy/len*75;}
   }
   if(SignatureActive){
    if(!success && Boss.kind==BossPatternKind.MoonVault && g!=null)
     Boss.shield=Boss.shieldMax=Math.Ceiling(g.max*.12);
    return;
   }
   if(!success&&Boss.kind==BossPatternKind.AbsorbShield&&g!=null)Boss.shield=Boss.shieldMax=Math.Min(g.max*.2,Math.Max(3,g.max*.12));
   if(success&&g!=null&&Boss.kind>=BossPatternKind.AbsorbAttack&&Boss.kind!=BossPatternKind.Charge&&!BossHasProjectiles){Hit(g,Math.Max(1,(int)(g.max*.06)),0,false);}
  }

  public const double BossEntrySeconds = 1.2;

  void BossPatternTick(double dt, bool aim)
  {
   if (!BossPatternsEnabled) { if (SignatureActive || Boss.patrolShot!=null) CancelBossPattern(); return; }
   var gate = GateJunk;
   if (gate == null)
   {
    CancelBossPattern();
    return;
   }

   Boss.impactFlash = Math.Max(0, Boss.impactFlash - dt);
   if (Boss.phase == 0)
   {
    Boss.cooldown -= dt;
    if (Boss.patrolShot!=null) TickPatrolShot(gate);
    if (Boss.cooldown <= 0)
    {
     BeginBossPattern(BossPatternAt(BossRank, Boss.encounterTurn));
     if (Boss.phase > 0) Boss.encounterTurn++;
    }
    return;
   }

   Boss.t += dt;
   if(Boss.kind==BossPatternKind.StationCore) {
    // Integrate the spin into the ring itself so the closing plates retain their angle.
    double speed=Boss.phase==1?.18:Boss.phase==2?.18+.061*Boss.t:
        (Boss.success?.065:.50)*Math.Max(0,1-Boss.t/.68);
    gate.rot+=speed*dt;
   }
   UpdateBossTargets(dt);
   switch (Boss.phase)
   {
    case 1: TickBossEntry(gate); break;
    case 2: TickActivePattern(gate, dt, aim); break;
    case 3: TickBossRecovery(gate, dt); break;
   }
  }

  void CancelBossPattern()
  {
   EndPatrolShot();
   if(SignatureActive)ClearSignature();
   ClearBossProjectiles();
   if (Boss.kind == BossPatternKind.AbsorbAttack)
    foreach (var target in Boss.targets)
     if (target.junk != null && !target.junk.dead) target.junk.capT = 1;
   Boss.phase = 0;
   Boss.kind = BossPatternKind.None;
   Boss.targets.Clear();
  }

  void UpdateBossTargets(double dt)
  {
   if (Boss.kind == BossPatternKind.Replica && Boss.replica != null)
   {
    var copy = Boss.replica;
    copy.x = copy.body.x;
    copy.y = copy.body.y;
   }
   bool fadingIn = Boss.kind == BossPatternKind.AbsorbAttack && Boss.phase < 3;
   foreach (var target in Boss.targets)
   {
    target.hit = Math.Max(0, target.hit - dt);
    if (fadingIn && target.junk != null && !target.junk.dead)
     target.junk.fade = Math.Min(1, target.junk.fade + dt * 2);
   }
  }

  void MoveBossToTarget(Junk gate, double progress)
  {
   double p = progress * progress * (3 - 2 * progress);
   gate.x = Boss.fromX + (Boss.toX - Boss.fromX) * p;
   gate.y = Boss.fromY + (Boss.toY - Boss.fromY) * p;
  }

  void TickBossEntry(Junk gate)
  {
   if (Boss.kind >= BossPatternKind.AbsorbAttack && Boss.kind != BossPatternKind.Replica)
    MoveBossToTarget(gate, Math.Min(1, Boss.t / BossEntrySeconds));
   if(SignatureActive)ArriveAtFlank(gate);
   if (Boss.t < BossEntrySeconds) return;
   Boss.phase = 2;
   Boss.t = 0;
   Boss.chargeLastHp = gate.hp;
   if(SignatureActive)StartSignatureResponse(gate);
  }

  void TickActivePattern(Junk gate, double dt, bool aim)
  {
   if(SignatureActive){TickSignature(gate,dt,aim);return;}
   switch (Boss.kind)
   {
    case BossPatternKind.Targets: TickBossRelays(); break;
    case BossPatternKind.Replica: TickBossReplica(dt); break;
    case BossPatternKind.Projectiles: TickBossProjectiles(dt); break;
    case BossPatternKind.Teleport:
     if (Boss.t >= BossTeleportAt && Boss.t - dt < BossTeleportAt)
     {
      gate.a = Math.Atan2((Boss.toY - EY) / Tilt, Boss.toX - EX);
      Place(gate);
     }
     TickBossProjectiles(dt);
     break;
    case BossPatternKind.Dash:
     MoveBossToTarget(gate, Math.Min(1, Boss.t / .7));
     if (Boss.t > 1) BossResolve(true);
     break;
    case BossPatternKind.Charge:
     if (!AutoControlling)
     {
      Boss.chargeDamage += Math.Max(0, Boss.chargeLastHp - gate.hp);
      if (aim && (!ManualFire || FireHeld) && R.fuel > 0)
      {
       double dx = R.ax - gate.x, dy = R.ay - gate.y, radius = JR(gate);
       if (dx*dx + dy*dy <= radius*radius) Boss.chargeFocus += dt;
      }
     }
     Boss.chargeLastHp = gate.hp;
     if (ChargeProgress >= 1) BossResolve(true);
     else if (Boss.t >= Boss.duration) BossResolve(false);
     break;
    case BossPatternKind.AbsorbAttack: TickAbsorbAttack(gate); break;
    default: TickInterruptTargets(gate, dt); break;
   }
  }

  double RecoveryDuration()
  {
   if(SignatureActive)return BossFocusReturnDelay+.8;
   switch (Boss.kind)
   {
    case BossPatternKind.Charge: return Boss.success ? .8 : 1.5;
    case BossPatternKind.Targets: return Boss.success ? 1 : 1.6;
    case BossPatternKind.Replica: return .9;
    default: return 2.5;
   }
  }

  void TickBossRecovery(Junk gate,double dt)
  {
   if (Boss.kind == BossPatternKind.Targets) TickRelayRecovery(gate);
   if (IsOuterSignature) HazardTick(dt,false);
   if (BossFocusActive)
   {
    double p = 1 - BossFocus;
    double sx=SignatureActive?Boss.fromX:Boss.toX, sy=SignatureActive?Boss.fromY:Boss.toY;
    gate.x = sx + (Boss.returnX - sx) * p;
    gate.y = sy + (Boss.returnY - sy) * p;
   }
   if (!IsOuterSignature && Boss.kind!=BossPatternKind.MoonVault && Boss.kind != BossPatternKind.Targets && !BossHasProjectiles &&
       !Boss.success && !Boss.impacted && Boss.t >= BossImpactAt)
   {
    Boss.impacted = true;
    BossDamagePlayer(ShipX, ShipY);
   }
   if (Boss.t < RecoveryDuration()) return;
   if(SignatureActive)ClearSignature();
   Boss.phase = 0;
   Boss.cooldown = BossRecoverySeconds;
   Boss.wakeX = Boss.wakeY = 0;
   // Leave the opening orbit and the player's entire stagger window untouched.
   if (BossRank==0 && (Boss.kind==BossPatternKind.StationCore || Boss.kind==BossPatternKind.Charge))
    Boss.patrolShot=new BossPatternTarget { launchTime=R.t+StationLaunchTime };
   else if(BossCruising)
    Boss.patrolShot=new BossPatternTarget { launchTime=R.t+Boss.cooldown*Patrol.launch };
   // Replicas already orbit during the pattern. Other patterns resume from their exit position.
   if (Boss.kind == BossPatternKind.Replica || Boss.kind == BossPatternKind.Teleport) return;
   double dx = gate.x - EX, dy = gate.y - EY;
   gate.a = Math.Atan2(dy / Tilt, dx);
   gate.rr = Math.Sqrt(dx * dx + dy * dy / (Tilt * Tilt));
  }

  void TickAbsorbAttack(Junk g)
  {
   int remaining=0;
   for(int i=0;i<Boss.targets.Count;i++){
    var q=Boss.targets[i];if(q.done||q.absorbed)continue;
    var d=q.junk;if(d==null||d.dead){q.done=true;q.hit=.45;continue;}
    // The normal weapon/damage path is the only way to destroy a carrier; hovering is not damage.
    q.hp=d.hp/(double)Math.Max(1,d.max);
    double p=Math.Min(1,Boss.t/Boss.duration),pull=.12*p+.88*p*p*p;
    double dx=q.startX-g.x,dy=q.startY-g.y,len=Math.Sqrt(dx*dx+dy*dy);
    double angle=Math.Atan2(dy,dx)+.58*p*p;
    double radius=len*(1-pull)+10*pull;
    q.x=d.x=g.x+Math.Cos(angle)*radius;q.y=d.y=g.y+Math.Sin(angle)*radius;
    d.rot=q.startRot+(.28*Boss.t+.9*p*p)*(i%2==0?1:-1);
    if(p>=1){q.absorbed=true;P53Removed(d);d.dead=true;Boss.absorbed++;}else remaining++;
   }
   if(remaining+Boss.absorbed<3)BossResolve(true);
   else if(Boss.t>=Boss.duration)BossResolve(Boss.absorbed<3);
  }

  void TickInterruptTargets(Junk gate, double dt)
  {
   bool cables = Boss.kind == BossPatternKind.Cables;
   bool ordered = Boss.kind == BossPatternKind.Launchers;
   double radius = cables ? 24 : 26;
   for (int i = 0; i < Boss.targets.Count; i++)
   {
    var target = Boss.targets[i];
    if (target.done) continue;
    var item = target.junk;
    if (item != null)
    {
     if (item.dead) { target.done = true; target.hit = .3; continue; }
     double p = Math.Min(1, Boss.t / Boss.duration);
     item.x = target.x = target.startX + (gate.x - target.startX) * p * .94;
     item.y = target.y = target.startY + (gate.y - target.startY) * p * .94;
    }

    double dx = (cables ? (gate.x + target.x) * .5 : target.x) - bossPX;
    double dy = (cables ? (gate.y + target.y) * .5 : target.y) - bossPY;
    if (bossHeld && (!ordered || i == Boss.step) && dx * dx + dy * dy < radius * radius)
    {
     target.hp -= dt / (cables || ordered ? .55 : .3);
     target.hit = .12;
    }
    if (target.hp > 0) continue;
    target.hp = 0;
    target.done = true;
    target.hit = .35;
    target.resolvedAt = R.t;
    Boss.step++;
    if (item != null && !item.dead) Hit(item, item.hp + 10, 0, false);
   }

   if (Boss.targets.TrueForAll(q => q.done)) { BossResolve(true); return; }
   if (Boss.t < Boss.duration) return;
   if (Boss.kind != BossPatternKind.AbsorbShield) { BossResolve(false); return; }

   foreach (var target in Boss.targets)
   {
    if (target.done || target.junk == null || target.junk.dead) continue;
    target.absorbed = true;
    target.junk.dead = true;
    Boss.absorbed++;
   }
   BossResolve(Boss.absorbed < 3);
  }
 }
}
