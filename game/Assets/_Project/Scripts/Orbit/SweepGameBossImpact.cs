using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;
namespace SalvageRun.Orbit {
 public partial class SweepGame {
  readonly SpriteRenderer[] bossPlates=new SpriteRenderer[4];
  readonly Sprite[] bossPlateSprites=new Sprite[4];
  readonly SpriteRenderer[] bossPlateEdges=new SpriteRenderer[4],bossPlateInk=new SpriteRenderer[4];
  readonly Sprite[] bossEdgeSprites=new Sprite[4],bossInkSprites=new Sprite[4];
  Sprite bossPlateSource; Color32[] bossContactPixels; Texture2D bossContactAtlas;
  Material bossChargeMaterial,bossPlateMaterial;
  readonly Vector2Int[] bossChargeTrail=new Vector2Int[7];
  int rushSoundSerial=-1,rushSoundPhase=-1; bool rushSoundPlayed;
  float BossChargePulse(BossPatternState b){
   // Integrate the rising beat rate: 0.8 Hz at the start, 2.5 Hz at full charge.
   double t=b.phase==1?0:b.phase==3?b.duration:b.t;
   double cycles=.8*t+.85*t*t/Math.Max(.01,b.duration);
   return (float)(.5+.5*Math.Sin(cycles*Math.PI*2));
  }
  float BossChargeClock(BossPatternState b)=>b.phase==1?(float)b.t:b.phase==3?1.2f+(float)(b.chargeHeat*b.duration+b.t):1.2f+(float)b.t;
  double ImpactLength => sim.BossImpactDuration;
  bool ChargeRigActive => sim.BossPatternsEnabled&&sim.Boss.kind==BossPatternKind.Charge&&sim.Boss.phase>0&&(sim.Boss.phase!=3||sim.Boss.t<(sim.Boss.success?SweepSim.ChargeSettleEnd:SweepSim.ChargeRecoilEnd));
  void HideBossPlates(){for(int i=0;i<4;i++){if(bossPlates[i]!=null)bossPlates[i].enabled=false;if(bossPlateEdges[i]!=null)bossPlateEdges[i].enabled=false;if(bossPlateInk[i]!=null)bossPlateInk[i].enabled=false;}}
  void EnsureBossPlates(Sprite s){
   if(bossPlateSource==s)return;bossPlateSource=s;
   for(int i=0;i<4;i++){
    if(bossPlateSprites[i]!=null)Destroy(bossPlateSprites[i]);
    var r=s.rect;float w=r.width*.5f,h=r.height*.5f;
    bossPlateSprites[i]=Sprite.Create(s.texture,new Rect(r.x+(i%2)*w,r.y+(i/2)*h,w,h),new Vector2(.5f,.5f),s.pixelsPerUnit,0,SpriteMeshType.FullRect);
    if(bossPlates[i]==null){bossPlates[i]=Make(bossPlateSprites[i],Vector3.zero,1,Color.white,189);bossPlateMaterial=bossPlates[i].sharedMaterial;}
    bossPlates[i].sprite=bossPlateSprites[i];
   }
   int frontier=Mathf.Clamp(sim.BossRank,0,10);
   EnsureBossOutlineParts(s,Resources.Load<Sprite>("gate_ol/gate_"+frontier+"_olw"),bossPlateEdges,bossEdgeSprites,187);
   EnsureBossOutlineParts(s,Resources.Load<Sprite>("gate_ol/gate_"+frontier+"_olk"),bossPlateInk,bossInkSprites,188);
  }
  void EnsureBossOutlineParts(Sprite body,Sprite mask,SpriteRenderer[] views,Sprite[] pieces,int order){
   for(int i=0;i<4;i++){
    if(pieces[i]!=null)Destroy(pieces[i]);
    if(mask==null){if(views[i]!=null)views[i].sprite=null;continue;}
    var r=mask.rect;float w=r.width*.5f,h=r.height*.5f;
    // The original outline has 8px padding. Keep each mask's pivot on its body quadrant.
    float padX=(r.width-body.rect.width)*.5f,padY=(r.height-body.rect.height)*.5f;
    var pivot=new Vector2(.5f+(i%2==0?1:-1)*padX/(2*w),.5f+(i/2==0?1:-1)*padY/(2*h));
    pieces[i]=Sprite.Create(mask.texture,new Rect(r.x+(i%2)*w,r.y+(i/2)*h,w,h),pivot,body.pixelsPerUnit,0,SpriteMeshType.FullRect);
    if(views[i]==null)views[i]=Make(pieces[i],Vector3.zero,1,Color.white,order);
    views[i].sprite=pieces[i];
   }
  }
  void PoseBossOutline(SpriteRenderer edge,SpriteRenderer body,Color colour){
   if(edge==null||edge.sprite==null)return;
   edge.enabled=true;edge.color=colour;edge.transform.SetPositionAndRotation(body.transform.position,body.transform.rotation);
   edge.transform.localScale=body.transform.localScale;
  }
  void DrawBossChargeRig(Junk g,BossPatternState b){
   var sprite=GatePx(sim.BossRank);if(sprite==null)return;EnsureBossPlates(sprite);
   float baseSize=GateVisHalf*2,sz=baseSize,angle=(float)g.rot*Mathf.Rad2Deg,tilt=0,compress=0;
   Vector3 origin=PxToWorld(g.x,g.y),p=origin;
   bool calm=hud!=null&&hud.reduceMotion;
   float chargeClock=BossChargeClock(b);
   if(b.phase<3||b.success){
    float settle=b.success?1-Mathf.SmoothStep(0,1,(float)(b.t/SweepSim.ChargeSettleEnd)):1;
    float build=b.phase==1?0:b.success?(float)b.chargeHeat*settle:(float)Math.Min(1,b.t/b.duration);
    float ignition=b.phase==1?Mathf.SmoothStep(0,1,(float)b.t/1.2f):settle;
    compress=ignition*.04f+build*.13f;tilt=build*6;sz*=1-build*.07f;
    // Brace progressively; no four static rays or large glowing ball over the hull.
    p+=new Vector3(0,build*.03f,0);
    if(!calm){
     // Start a sparse one-pixel tremor during the warning; increase its rate as energy gathers.
     // The early floor survives pixel rounding, while interruption still settles fully to zero.
     float onset=Mathf.SmoothStep(0,1,Mathf.Clamp01((chargeClock-.35f)/.75f));
     float pressure=(.62f+.38f*Mathf.SmoothStep(0,1,build))*onset*settle,unit=cam.orthographicSize*2/bpH;
     float beat=Mathf.Floor(chargeClock*6+chargeClock*chargeClock*.67f);
     p+=new Vector3(Mathf.Round(Mathf.Sin(beat*2.39f)*pressure*1.15f),Mathf.Round(Mathf.Sin(beat*1.73f+.8f)*pressure*.9f),0)*unit;
    }
   }else{
    float t=(float)b.t;
    // Brief brace, fast depth rush, 100 ms contact hold, then a crisp recoil.
    float rushAt=(float)SweepSim.ChargeRushStart,contactAt=(float)SweepSim.ChargeContactAt;
    float coil=Mathf.Clamp01(t/(rushAt-.04f)),lunge=Mathf.Clamp01((t-rushAt)/(contactAt-rushAt)),depth=lunge*lunge*lunge;
    float ret=Mathf.Clamp01((t-(float)SweepSim.ChargeRecoilStart)/(float)(SweepSim.ChargeRecoilEnd-SweepSim.ChargeRecoilStart)),ease=1-Mathf.Pow(1-ret,3);
    float peak=calm?baseSize*1.3f:cam.orthographicSize*5.1f;
    float rushSize=Mathf.Lerp(baseSize*.86f,peak,depth);
    sz=t<rushAt?Mathf.Lerp(baseSize*.93f,baseSize*.86f,coil):Mathf.Lerp(rushSize,baseSize,ease);
    compress=Mathf.Lerp(.17f,.24f,coil)*(1-ease);tilt=Mathf.Lerp(6,24,coil)*(1-lunge)*(1-ease);
    angle=Mathf.LerpAngle(angle,0,coil)*(1-ease)+(float)g.rot*Mathf.Rad2Deg*ease;
    // Contact the lower-right armour, not the empty centre of the ring.
    float cameraX=hud!=null?-hud.CockpitDx*2f*OrthoBase/600f:0;
    Vector3 contactCentre=bossFrameWeight>0?bossFramedCenter:new Vector3(cameraX,camBase,0);
    Vector3 contact=new Vector3(contactCentre.x-peak*.18f,contactCentre.y+peak*.18f,0);
    Vector3 withdrawn=origin+new Vector3(.12f,.24f,0);
    p=t<rushAt?Vector3.Lerp(origin+new Vector3(0,.03f,0),withdrawn,coil):Vector3.Lerp(withdrawn,contact,depth);
    p=Vector3.Lerp(p,origin,ease);
    if(ret>0&&!calm)p+=new Vector3(Mathf.Sin(ret*Mathf.PI)*.8f,-Mathf.Sin(ret*Mathf.PI)*.35f,0);
   }
   Quaternion spin=Quaternion.Euler(tilt,0,angle);
   bool powering=b.phase<3||b.phase==3&&b.t<(b.success?SweepSim.ChargeSettleEnd:SweepSim.ChargeRushStart);
   Material chargeSurface=null;
   if(powering){
    float heat=b.phase==1?.35f:.35f+.65f*(b.phase==3?(b.success?(float)b.chargeHeat:1):(float)Math.Min(1,b.t/b.duration));
    float ignition=b.phase==1?(float)Math.Min(1,b.t/1.2):b.phase==3?(b.success?1-Mathf.SmoothStep(0,1,(float)(b.t/SweepSim.ChargeSettleEnd)):1-Mathf.Clamp01((float)((b.t-(SweepSim.ChargeRushStart-.06))/.06))):1;
    float pulse=calm||b.success?.5f:BossChargePulse(b);
    float hit=Mathf.Clamp01((float)(LateShip?LateHit(g):g.hit)/.12f);
    if(sim.BossRank>0)chargeSurface=HullSurface(sprite,HullEffect.Charge,ignition,heat,pulse,0,hit);
    if(chargeSurface==null){
     if(bossChargeMaterial==null)bossChargeMaterial=LoadSurface("vfx/BossChargeSurface");
     chargeSurface=bossChargeMaterial;
    }
    if(chargeSurface!=null&&chargeSurface==bossChargeMaterial){
     var r=sprite.rect;
     chargeSurface.SetVector("_GateRect",new Vector4(r.x/sprite.texture.width,r.y/sprite.texture.height,r.width/sprite.texture.width,r.height/sprite.texture.height));
     chargeSurface.SetVector("_Charge",new Vector4(heat,chargeClock,ignition,pulse));
     chargeSurface.SetFloat("_Agitation",calm?.25f:1);
     chargeSurface.SetFloat("_Hit",hit);
    }
   }
   Color outline=GateOutlineColor(g);outline.a=(float)g.fade;
   for(int i=0;i<4;i++){
    var v=bossPlates[i];v.enabled=true;
    v.sharedMaterial=chargeSurface!=null?chargeSurface:bossPlateMaterial;
    Vector3 local=new Vector3((i%2==0?-1:1)*sz*.25f*(1-compress),(i/2==0?-1:1)*sz*.25f*(1-compress),0);
    v.transform.position=p+spin*local;
    v.transform.rotation=spin*Quaternion.Euler(0,0,(i%2==i/2?1:-1)*compress*7);
    v.transform.localScale=Vector3.one*sz/(sprite.rect.width/sprite.pixelsPerUnit);
    v.color=b.phase==3&&!b.success&&b.t>=SweepSim.ChargeContactAt&&b.t<SweepSim.ChargeContactAt+.05?new Color(1,.88f,.72f):Color.white;
    PoseBossOutline(bossPlateEdges[i],v,outline);
    PoseBossOutline(bossPlateInk[i],v,new Color(0,0,0,outline.a));
   }
   if(b.phase<3||b.success)DrawBossChargeInflow(p,sz,b,calm);
   if(b.phase==3&&!b.success&&b.t>SweepSim.ChargeRushStart&&b.t<SweepSim.ChargeContactAt&&!calm){
    float speed=(float)((b.t-SweepSim.ChargeRushStart)/(SweepSim.ChargeContactAt-SweepSim.ChargeRushStart));int cx=bpW/2,cy=bpH/2;
    for(int i=0;i<22;i++){double a=i*2.39996;float travel=(float)((b.t*2+i*.079)%1);float r=100+travel*500;int x=cx+(int)(Math.Cos(a)*r),y=cy+(int)(Math.Sin(a)*r*.65);int l=8+(int)(speed*speed*85);BLine(x,y,x+(int)(Math.Cos(a)*l),y+(int)(Math.Sin(a)*l*.65),new Color32(184,205,215,(byte)(80+speed*80)));}
   }
   if(rushSoundSerial!=b.serial){rushSoundSerial=b.serial;rushSoundPhase=-1;rushSoundPlayed=false;}
   if(b.phase!=rushSoundPhase){rushSoundPhase=b.phase;if(b.phase==1)OrbitSfx.Play("boss_coil",.92f);if(b.phase==3&&!b.success)OrbitSfx.Play("boss_windup",.65f);}
   if(b.phase==3&&!b.success&&b.t>=SweepSim.ChargeRushStart&&!rushSoundPlayed){rushSoundPlayed=true;OrbitSfx.Play("boss_charge_rush",.9f);}
  }
  void DrawBossChargeInflow(Vector3 origin,float size,BossPatternState b,bool calm){
   float release=b.phase==3?1-Mathf.SmoothStep(0,1,(float)(b.t/SweepSim.ChargeSettleEnd)):1;
   float ignition=b.phase==1?Mathf.SmoothStep(0,1,(float)b.t/1.2f):release;
   if(ignition<=0)return;
   float build=b.phase==1?0:b.phase==3?(float)b.chargeHeat:(float)Math.Min(1,b.t/b.duration);
   float clock=BossChargeClock(b),time=calm?clock*.65f:clock;
   var centre=cam.WorldToViewportPoint(origin);
   int cx=Mathf.RoundToInt(centre.x*bpW),cy=Mathf.RoundToInt(centre.y*bpH);
   float radius=size*.5f/(cam.orthographicSize*2)*bpH;
   int count=calm?5:8;
   // Long, tapered streaks remain legible over both the planet and red hull at native resolution.
   // Each streak travels inward and disappears; there is no central light ball or target UI.
   for(int i=0;i<count;i++){
    double travel=time*.50+time*time*.035+i*.618034;
    int lap=(int)Math.Floor(travel);float head=(float)(travel-lap);
    // Unity SmoothStep interpolates values; normalise the tail interval before smoothing it.
    float tailFade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.94f,1,head));
    float alpha=Mathf.Clamp01(head/.10f)*tailFade*ignition*(.90f+.10f*build)*(calm?.7f:1);
    if(alpha<.025f)continue;
    double angle=i*2.39996+Math.Sin(lap*1.7+i)*.22;
    float outer=radius*(1.80f+(i%3)*.12f),end=radius*(.06f+(i%3)*.02f);
    for(int j=0;j<bossChargeTrail.Length;j++){
     float u=Mathf.Max(0,head-j*.052f),ease=u*u;
     float r=Mathf.Lerp(outer,end,ease);double a=angle+(1-u)*.70;
     bossChargeTrail[j]=new Vector2Int(cx+Mathf.RoundToInt((float)Math.Cos(a)*r),cy+Mathf.RoundToInt((float)Math.Sin(a)*r*.9f));
    }
    // Paint the whole dark edge first, then colour, then the bright core: no dark joints.
    for(int pass=0;pass<3;pass++)for(int j=bossChargeTrail.Length-1;j>0;j--){
     var from=bossChargeTrail[j];var to=bossChargeTrail[j-1];float taper=1-j*.10f;
     Color32 colour;int width;
     if(pass==0){colour=new Color32(38,16,24,(byte)(220*alpha*taper));width=j<=2?4:3;}
     else if(pass==1){colour=new Color32(255,139,64,(byte)(245*alpha*taper));width=j<=2?3:2;}
     else{colour=new Color32(255,248,215,(byte)(255*alpha*taper));width=j<=2?2:1;}
     BLine(from.x,from.y,to.x,to.y,colour,width);
     }
    var tip=bossChargeTrail[0];BRect(tip.x-1,tip.y-1,2,2,new Color32(255,253,233,(byte)(255*alpha)));
   }
  }
  void BBlend(int x,int y,Color32 c){
   if(x<0||y<0||x>=bpW||y>=bpH||c.a==0)return;int i=y*bpW+x;var d=bossPixels[i];float a=c.a/255f,b=d.a/255f,alpha=a+b*(1-a);if(alpha<=0)return;
   bossPixels[i]=new Color32((byte)((c.r*a+d.r*b*(1-a))/alpha),(byte)((c.g*a+d.g*b*(1-a))/alpha),(byte)((c.b*a+d.b*b*(1-a))/alpha),(byte)(alpha*255));
  }
  void BossContactBurst(int x,int y,double seconds,int mirror=1){
   if(seconds<0||seconds>=.75)return;
   if(bossContactAtlas==null){bossContactAtlas=Resources.Load<Texture2D>("boss_impact/contact");if(bossContactAtlas!=null)bossContactPixels=bossContactAtlas.GetPixels32();}
   if(bossContactPixels==null)return;
   int f=Math.Min(11,(int)(seconds*16)),sx=(f%4)*70,sy=bossContactAtlas.height-(f/4+1)*65;
   for(int yy=0;yy<65;yy++)for(int xx=0;xx<70;xx++){var c=bossContactPixels[(sy+yy)*bossContactAtlas.width+sx+xx];BBlend(x+(xx-41)*mirror,y+yy-39,c);}
  }
  void DrawCockpitContact(double age,float fade,Vector2Int? beamHit=null,float size=1,int seed=0){
   var origin=beamHit??new Vector2Int(bpW/2+12,bpH/2-8);
   int cx=origin.x,cy=origin.y;
   GlassStrike(cx,cy,(float)age,fade,size);
   if(!beamHit.HasValue) {
    BossContactBurst(cx,cy,age);BossContactBurst(cx-74,cy+32,age-.035,-1);BossContactBurst(cx+66,cy-20,age-.07);
    if(age<.09){int radius=(int)(12+age*650);BRing(cx,cy,radius,new Color32(255,226,174,170),2);}
   }
   // Branching fractures with fixed paths: grow rapidly, then dim without boiling frame noise.
   for(int k=0;k<7;k++){
    double a=k*2.39996+.12+seed*.62;float extent=(float)Math.Min(1,age/.11)*size;
    int px=cx,py=cy;
    for(int j=1;j<=4;j++){
     float len=j*(28+k%3*9)*extent;double bend=a+Math.Sin(k*7+j*3)*.16;
     int nx=cx+(int)(Math.Cos(bend)*len),ny=cy+(int)(Math.Sin(bend)*len*.68);
     byte alpha=(byte)(Math.Max(0,fade)*(j==1?190:140));BLine(px,py,nx,ny,new Color32(166,205,222,alpha));
     if(j==2||j==3)BLine(nx,ny,nx+(int)(Math.Cos(a+.65)*18*extent),ny+(int)(Math.Sin(a+.65)*12*extent),new Color32(132,173,194,(byte)(alpha*.65)));
     px=nx;py=ny;
    }
   }
   // Broken grey protection fragments, independent of the world depth, settle toward the screen bottom.
   var shards=beamHit??new Vector2Int(bpW/2,bpH/2);
   for(int i=0;i<14;i++){double a=i*2.3999;double speed=35+i%5*18;int x=shards.x+(int)(Math.Cos(a)*speed*age),y=shards.y+(int)(Math.Sin(a)*speed*age-140*age*age);BLine(x,y,x+3+i%3,y+(i%2==0?2:-3),new Color32(180,208,216,(byte)(170*fade)));}
  }
  public Vector2 BossCockpitKick {
   get {
    if(sim==null||sim.Boss==null||sim.R.over||hud!=null&&hud.reduceMotion)return Vector2.zero;
    var b=sim.Boss;if(b.impactFlash<=0)return Vector2.zero;
    float age=(float)(ImpactLength-b.impactFlash);
    float impulse=Mathf.Exp(-age*8),vibration=Mathf.Exp(-age*4.7f);
    return new Vector2((-11*Mathf.Cos(age*39)*impulse+2.5f*Mathf.Sin(age*93)*vibration),(8*Mathf.Cos(age*44)*impulse+1.7f*Mathf.Sin(age*81)*vibration))*ShakeMul;
   }
  }
 }
}
