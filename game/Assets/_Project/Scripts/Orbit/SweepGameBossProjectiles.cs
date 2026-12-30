using UnityEngine;
using SalvageRun.Orbit.Sim;
namespace SalvageRun.Orbit {
 public partial class SweepGame {
  Sprite projectileArt; readonly SpriteRenderer[] projectileViews=new SpriteRenderer[2],projectileBursts=new SpriteRenderer[2],projectileFragments=new SpriteRenderer[16];
  readonly SpriteRenderer[] projectileEdges=new SpriteRenderer[16],projectileInks=new SpriteRenderer[16];
  readonly Sprite[] projectileCuts=new Sprite[8];
  int projectileSerial=-1; readonly bool[] projectileLaunched=new bool[2]; readonly double[] projectileLastHit=new double[2];
  void HideBossProjectiles(){
   foreach(var v in projectileViews)if(v!=null)v.enabled=false;
   foreach(var v in projectileBursts)if(v!=null)v.enabled=false;
   foreach(var v in projectileFragments)if(v!=null)v.enabled=false;
   foreach(var v in projectileEdges)if(v!=null)v.enabled=false;
   foreach(var v in projectileInks)if(v!=null)v.enabled=false;
  }
  void EnsureBossProjectiles(){
   if(projectileArt!=null)return;
   projectileArt=Resources.Load<Sprite>("boss_projectile");if(projectileArt==null)return;
   var preload=VBlast;preload=VGate;
   for(int j=0;j<8;j++){
    float angle=j*Mathf.PI/4;var r=projectileArt.rect;
    var cut=new Rect(r.x+58+Mathf.Round(Mathf.Cos(angle)*34),r.y+58+Mathf.Round(Mathf.Sin(angle)*34),12,12);
    projectileCuts[j]=Sprite.Create(projectileArt.texture,cut,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
   }
   for(int i=0;i<2;i++){
    for(int j=0;j<8;j++)projectileFragments[i*8+j]=Make(projectileCuts[j],Vector3.zero,1,Color.white,193);
   }
   HideBossProjectiles();
  }
  // The standalone fan pattern has no per-missile launch ray. Allocate its
  // sprite outlines only if that pattern is actually used.
  void EnsureFanSprites(){
   if(projectileViews[0]!=null)return;
   // A cached alpha silhouette, shifted by native screen pixels, keeps the rim thin at every size.
   var rect=projectileArt.rect;int mw=(int)rect.width,mh=(int)rect.height;
   var pixels=projectileArt.texture.GetPixels((int)rect.x,(int)rect.y,mw,mh);
   for(int k=0;k<pixels.Length;k++)pixels[k]=new Color(1,1,1,pixels[k].a);
   var mask=new Texture2D(mw,mh,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
   mask.SetPixels(pixels);mask.Apply(false,true);
   var silhouette=Sprite.Create(mask,new Rect(0,0,mw,mh),new Vector2(projectileArt.pivot.x/mw,projectileArt.pivot.y/mh),projectileArt.pixelsPerUnit,0,SpriteMeshType.FullRect);
   for(int i=0;i<2;i++){
    projectileViews[i]=Make(projectileArt,Vector3.zero,1,Color.white,185+i);
    for(int j=0;j<8;j++){
     projectileInks[i*8+j]=Make(silhouette,Vector3.zero,1,new Color(.055f,.035f,.025f,1),183);
     projectileEdges[i*8+j]=Make(silhouette,Vector3.zero,1,new Color(1f,.24f,.27f,1),184);
    }
   }
   HideBossProjectiles();
  }
  void DrawFanSprite(int i,BossPatternTarget q,float unit,Vector2Int p,float radius){
     var v=projectileViews[i];v.enabled=true;v.transform.position=PxToWorld(q.x,q.y);
     v.transform.localScale=Vector3.one*(float)(q.radius/50/52*projectileArt.pixelsPerUnit);
     v.color=q.junk.hit>0?new Color(1.8f,1.65f,1.25f):Color.white;
     int edgeIndex=0;
     for(int yy=-1;yy<=1;yy++)for(int xx=-1;xx<=1;xx++){
      if(xx==0&&yy==0)continue;
      var ink=projectileInks[i*8+edgeIndex];var edge=projectileEdges[i*8+edgeIndex++];
      ink.enabled=edge.enabled=true;ink.transform.localScale=edge.transform.localScale=v.transform.localScale;
      ink.transform.position=v.transform.position+new Vector3(xx*unit*2,yy*unit*2,0);
      edge.transform.position=v.transform.position+new Vector3(xx*unit,yy*unit,0);
     }
     // Sparse backward embers show travel without a target ring or an opaque glow.
     for(int j=0;j<7;j++){
      float a=j*2.39996f+(float)i,travel=(float)((sim.R.t*1.1+j*.17)%1),rr=radius*(.82f+travel*.65f);
      int x=p.x+(int)(Mathf.Cos(a)*rr),y=p.y+(int)(Mathf.Sin(a)*rr*.85f);
      BLine(x,y,x+(int)(Mathf.Cos(a)*3),y+(int)(Mathf.Sin(a)*3),new Color32(255,75,70,(byte)(170*(1-travel))));
     }
  }
  void DrawMissileCracks(Vector2Int p,float radius,double hp){
      int r=Mathf.Max(6,(int)(radius*.72f));
      BLine(p.x-r,p.y+r/3,p.x-r/3,p.y+r/6,BPGold);
      BLine(p.x-r/3,p.y+r/6,p.x-r/2,p.y-r/5,BPGold);
      BLine(p.x-r/2,p.y-r/5,p.x+r/5,p.y-r/2,BPGold);
      if(hp<.4){BLine(p.x+r/4,p.y+r/2,p.x+r/2,p.y-r/5,BPGold);BLine(p.x+r/2,p.y-r/5,p.x+r,p.y-r/4,BPGold);}
  }
  BossPatternTarget stationViewShot;
  bool stationWarned,stationBroken;
  void DrawStationPass(Junk gate,BossPatternState b){
   var shot=b.patrolShot;
   if(stationViewShot!=shot){
    stationViewShot=shot;stationWarned=stationBroken=false;projectileSerial=-1;
   }
   float age=(float)sim.StationAge,boost=(float)sim.StationBoost;
   float r=GateVisHalf*bpH/(2*cam.orthographicSize);
   var centre=BPos(gate.x,gate.y);
   if(boost>.03f){
    float a=(float)gate.a;
    var back=new Vector2(Mathf.Sin(a),Mathf.Cos(a)*(float)SweepSim.Tilt).normalized;
    var across=new Vector2(-back.y,back.x);
    for(int side=-1;side<=1;side+=2){
     var root=(Vector2)centre+(back*.81f+across*(side*.34f))*r;
     float pulse=GentleHazards?0:Mathf.Sin(age*27+side)*3;
     float len=(32+pulse)*boost;
     void Flame(float from,float to,Color32 c,int width){
      var start=Vector2Int.RoundToInt(root+back*from);
      var end=Vector2Int.RoundToInt(root+back*to);
      BLine(start.x,start.y,end.x,end.y,c,width);
     }
     Flame(0,len,new Color32(39,125,224,200),4);
     Flame(0,len*.72f,BPIce,3);
     Flame(0,len*.36f,BPWhite,2);
     if(!GentleHazards){
      float trail=len*(1.13f+Mathf.Repeat(age*4+side*.27f,1)*.55f);
      Flame(trail,trail+len*.18f,new Color32(81,214,255,166),1);
     }
    }
   }
   if(age>=1&&shot.junk==null){
    if(!stationWarned){stationWarned=true;OrbitSfx.PlayPitch("peril_tick",.6f,1.12f);}
    float heat=Mathf.InverseLerp(1,(float)SweepSim.StationLaunchTime,age);
    int x=centre.x,y=centre.y,size=3+Mathf.RoundToInt(heat*9);
    for(int j=0;j<7;j++){
     float a=j*2.39996f,dist=Mathf.Repeat(j*.42f-heat*1.7f,1);
     var ray=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
     var inn=centre+Vector2Int.RoundToInt(ray*(size+dist*r));
     var tip=inn+Vector2Int.RoundToInt(ray*(3+heat*9));
     BLine(inn.x,inn.y,tip.x,tip.y,dist<.5f?BPGold:BPHot,dist<.5f?2:1);
    }
    BDisc(x,y,size+5,new Color32(255,62,26,95));
    BDisc(x,y,size,BPHot);BDisc(x,y,size*2/3,BPGold);BDisc(x,y,size/3,BPWhite);
    ReflectAttack(centre,36,heat*.7f);
    return;
   }
   if(shot.junk==null)return;
   if(shot.absorbed)IceDamageRim(sim.R.t-shot.resolvedAt,b.lastFuelDamage);
   DrawBossProjectiles(b,shot);
   if(shot.done&&!stationBroken){stationBroken=true;OrbitSfx.PlayPitch("break",.62f,1.17f);}
   if(b.hitsTaken>bpHits){
    OrbitSfx.Play("boss_contact",.76f,0,0);
    if(!GentleHazards){shake=Mathf.Max(shake,.18f);hitStop=Mathf.Max(hitStop,.035f);}
    bpHits=b.hitsTaken;
   }
  }
  // Project from the launch ray, not from the boss's current position: the
  // teleporter can be elsewhere, and each replica missile has a separate ray.
  void DrawMissileHull(BossPatternTarget shot,Vector2Int pos,int radius,bool station){
    float elapsed=station?(float)(sim.R.t-shot.launchTime):(float)(shot.flight*SweepSim.BossProjectileFlight);
    float age=station?(float)sim.StationAge:elapsed;
    float hit=Mathf.Clamp01((float)shot.junk.hit/.12f);
    float heading=Mathf.Atan2((float)(shot.startY-shot.endY),(float)(shot.endX-shot.startX));
    float flight=(float)shot.flight;
    var axis=new ShotAxis(pos,radius,heading,flight);
    // The exhaust comes from the rear nozzle. Its projected length disappears
    // behind the shell as the missile turns towards the glass.
    float plume=GentleHazards?1.4f:1.4f+.23f*Mathf.Sin(age*28);
    var throat=axis.Point(-.97f);
    StrokeShot(throat,axis.Point(-.97f-plume),new Color32(255,65,18,184),5);
    StrokeShot(throat,axis.Point(-.97f-plume*.65f),BPGold,3);
    StrokeShot(throat,axis.Point(-.97f-plume*.35f),BPWhite);
    if(elapsed>=0 && elapsed<.22){
     var source=BPos(shot.startX,shot.startY);
     BSparks(source.x,source.y,elapsed*3,station?BPGold:BPIce);
    }
    DrawPatrolHead(0,pos,radius,heading,age,new Color32(255,122,38,255),flight,hit);
    ReflectAttack(pos,24+radius,.44f+.27f*hit);
  }
  void DrawBossProjectiles(BossPatternState b,BossPatternTarget single=null){
   bool projected=single!=null || b.kind==BossPatternKind.Teleport || b.kind==BossPatternKind.Replica;
   EnsureBossProjectiles();
   if(!projected && projectileArt==null)return;
   if(!projected)EnsureFanSprites();
   if(projectileSerial!=b.serial){projectileSerial=b.serial;for(int i=0;i<2;i++){projectileLaunched[i]=false;projectileLastHit[i]=0;}}
   float unit=cam.orthographicSize*2/bpH;
   int count=single==null?Mathf.Min(2,b.targets.Count):1;
   // Replicas fire in sequence. Paint the later, farther round first.
   for(int pass=0;pass<count;pass++){
    int i=b.kind==BossPatternKind.Replica?count-1-pass:pass;
    var q=single??b.targets[i];var d=q.junk;if(d==null)continue;
    var p=BPos(q.x,q.y);float radius=(float)q.radius/50/unit;
    if(!q.done&&!q.absorbed&&!d.dead){
     if(!projectileLaunched[i]){
      projectileLaunched[i]=true;
      OrbitSfx.PlayPitch("boss_shell_launch",.8f,i==0?1:.92f);
      if(i==0 && autoMode && single==null)Note(Loc.En ? "Boss missile · Aim manually" : "보스 미사일 · 직접 조준하세요", BPHot);
     }
     if(single==null && d.hit>projectileLastHit[i]+.001)OrbitSfx.PlayPitch("clank",.45f,1.4f);
     projectileLastHit[i]=d.hit;
     if(projected)DrawMissileHull(q,p,RoundPx(radius),single!=null);
     else DrawFanSprite(i,q,unit,p,radius);
     if(single==null && q.hp<.99)DrawMissileCracks(p,radius,q.hp);
     continue;
    }
    float age=(float)(sim.R.t-q.resolvedAt);if(age<0||age>.75f)continue;
    bool contact=q.absorbed;
    if(projected)PatrolFlash(0,p,RoundPx(radius),age/(contact?.39f:.28f),new Color32(255,123,34,255));
    var sheet=contact?VGate:VBlast;
    if(sheet!=null){int frame=1+Mathf.FloorToInt(age*(contact?22:24));if(frame<sheet.f.Length){
     var sprite=sheet.f[frame];if(projectileBursts[i]==null)projectileBursts[i]=Make(sprite,Vector3.zero,1,Color.white,194);
     var v=projectileBursts[i];v.enabled=true;v.sprite=sprite;v.transform.position=AbsorbScreenPoint(p.x,p.y,unit);
     v.transform.localScale=Vector3.one*unit*sprite.pixelsPerUnit;v.color=Color.white;
    }}
    for(int j=0;projectileArt!=null && j<8;j++){
     float angle=j*2.39996f+i,speed=contact?180:95,dist=radius*.45f+age*speed*(.8f+j%3*.18f);
     var v=projectileFragments[i*8+j];v.enabled=true;
     v.transform.position=AbsorbScreenPoint(p.x+Mathf.Cos(angle)*dist,p.y+Mathf.Sin(angle)*dist-65*age*age,unit);
     v.transform.rotation=Quaternion.Euler(0,0,j*47+age*(j%2==0?160:-160));
     v.transform.localScale=Vector3.one*unit*v.sprite.pixelsPerUnit;
     v.color=new Color(1,.9f,.75f,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.7f,age)));
    }
    if(contact){
     // Local cockpit fractures stay at the struck screen position, not at the gun mount.
     GlassStrike(p.x,p.y,(float)age,(float)(1-age/.75),.70f);
     var ink=new Color32(171,194,209,(byte)(100*(1-age/.75f)));
     for(int j=0;j<5;j++){
      float a=j*1.2566f+i;int len=(int)(Mathf.Min(1,age*20)*(68+j%2*22));
      int mx=p.x+(int)(Mathf.Cos(a)*len*.6f),my=p.y+(int)(Mathf.Sin(a)*len*.6f);
      BLine(p.x,p.y,mx,my,ink);BLine(mx,my,mx+(int)(Mathf.Cos(a+.35f)*len*.5f),my+(int)(Mathf.Sin(a+.35f)*len*.5f),ink);
     }
    }else if(age<.22f)BSparks(p.x,p.y,age*3,BPGold,12);
   }
  }
 }
}

