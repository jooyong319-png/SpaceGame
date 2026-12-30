using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;
namespace SalvageRun.Orbit {
 public partial class SweepGame {
 
  Texture2D bossPatternTex;SpriteRenderer bossPatternLayer;Color32[] bossPixels;int bpW=960,bpH=540,bpSerial=-1,bpPhase=-1,bpDone=-1,bpHits;
  BossPatternState bpHitState;
  static readonly Color32 BPInk=new Color32(13,23,34,255), BPSteel=new Color32(62,89,107,255), BPLight=new Color32(162,207,219,255), BPHot=new Color32(255,67,79,255), BPGold=new Color32(255,204,99,255), BPIce=new Color32(73,213,227,255), BPOk=new Color32(125,255,187,255), BPWhite=new Color32(245,255,241,255);
  void ReadBossPointer(){
   var m=Mouse.current;bool ok=!ignoringSkipPress&&m!=null&&hud!=null&&!hud.Blocking&&!hud.settingsOpen&&hud.launchT<=0&&!BgPause&&timeScale>0&&!sim.R.over;
   if(!ok){sim.BossPointer(0,0,false,false);return;}var p=m.position.ReadValue();var a=WorldToPx(ScreenToWorld(p));
   bool inside=ViewRect.Contains(p)&&!hud.overSkill&&!hud.overAuto&&!hud.overVolley&&!hud.FlightSettingsAt(p);
   sim.BossPointer(a.x,a.y,inside&&m.leftButton.isPressed,inside&&m.leftButton.wasPressedThisFrame);
  }
  Vector2Int BPos(double x,double y){var p=cam.WorldToViewportPoint(PxToWorld(x,y));return new Vector2Int(Mathf.RoundToInt(p.x*bpW),Mathf.RoundToInt(p.y*bpH));}
  void BPixel(int x,int y,Color32 c){if(x>=0&&x<bpW&&y>=0&&y<bpH)bossPixels[y*bpW+x]=c;}
  void BRect(int x,int y,int w,int h,Color32 c){for(int j=Math.Max(0,y);j<Math.Min(bpH,y+h);j++)for(int i=Math.Max(0,x);i<Math.Min(bpW,x+w);i++)bossPixels[j*bpW+i]=c;}
  void BLine(int x,int y,int x2,int y2,Color32 c,int width=1){int dx=Math.Abs(x2-x),sx=x<x2?1:-1,dy=-Math.Abs(y2-y),sy=y<y2?1:-1,e=dx+dy;for(int n=0;n<1800;n++){BRect(x-width/2,y-width/2,width,width,c);if(x==x2&&y==y2)break;int e2=e*2;if(e2>=dy){e+=dy;x+=sx;}if(e2<=dx){e+=dx;y+=sy;}}}
  void BDisc(int x,int y,int r,Color32 c){for(int yy=-r;yy<=r;yy++){int xx=(int)Math.Sqrt(r*r-yy*yy);BRect(x-xx,y+yy,xx*2+1,1,c);}}
  void BRing(int x,int y,int r,Color32 c,int width=1,double fraction=1,double offset=0){int n=Math.Max(24,r*5);for(int i=0;i<n*fraction;i++){double a=offset+i*Math.PI*2/n;BRect(x+(int)Math.Round(Math.Cos(a)*r),y+(int)Math.Round(Math.Sin(a)*r),width,width,c);}}
  void BPlate(int x,int y,int r,Color32 edge){
   BRect(x-r+4,y-r,r*2-7,r*2+1,BPInk);BRect(x-r,y-r+4,r*2+1,r*2-7,BPInk);
   BLine(x-r+4,y+r,x+r-4,y+r,edge);BLine(x-r+4,y-r,x+r-4,y-r,BPS());
   BLine(x-r,y-r+4,x-r,y+r-4,edge);BLine(x+r,y-r+4,x+r,y+r-4,BPS());
   BLine(x-r,y+r-4,x-r+4,y+r,edge);BLine(x+r-4,y+r,x+r,y+r-4,edge);
   BLine(x-r,y-r+4,x-r+4,y-r,BPS());BLine(x+r-4,y-r,x+r,y-r+4,BPS());
   BRect(x-r+4,y+r-5,2,2,BPLight);BRect(x+r-5,y-r+4,2,2,BPSteel);
  }
  void BInterrupt(int x,int y,double hp,bool ready,bool active,double t){
   Color32 hot=sim.Boss.kind==BossPatternKind.AbsorbShield?BPAbsorb:BPHot;
   Color32 c=ready&&active?hot:BPLight;int r=22;
   BRing(x,y,r+2,BPInk,3);BRing(x,y,r,c,2);BRing(x,y,r-5,c,1,Math.Max(0,hp),Math.PI/2);
   for(int i=0;i<4;i++){double a=i*Math.PI/2;int px=x+(int)(Math.Cos(a)*r),py=y+(int)(Math.Sin(a)*r);BRect(px-2,py-2,5,5,ready&&active?BPWhite:BPSteel);}
   if(ready&&active){BLine(x-5,y,x+5,y,hot);BLine(x,y-5,x,y+5,hot);}
  }
  Color32 BPS()=>BPSteel;
  void BSparks(int x,int y,double age,Color32 color,int n=12){for(int i=0;i<n;i++){double a=i*2.39996,dist=5+age*(15+i%4*10);int sx=x+(int)(Math.Cos(a)*dist),sy=y+(int)(Math.Sin(a)*dist);BLine(sx,sy,sx+(int)(Math.Cos(a)*3),sy+(int)(Math.Sin(a)*3),color);}}
  void AlignBossOverlay(){if(bossPatternLayer!=null)bossPatternLayer.transform.position=new Vector3(cam.transform.position.x,cam.transform.position.y,0);}
  void ApplyBossImpactCamera(){
   // Camera kick includes the world, impact overlay and foreground boss, with a damped recovery.
   if(sim==null||sim.Boss==null||cam==null)return;
   var kick=CockpitKick;if(kick==Vector2.zero)return;
   float unit=cam.orthographicSize*2/540f;
   var centre=bossFrameWeight>0?bossFramedCenter:new Vector3(hud!=null?-hud.CockpitDx*2f*OrthoBase/600f:0,camBase,-10);
   cam.transform.position=centre+new Vector3(-kick.x*unit,-kick.y*unit,0);
  }

  public void DrawBossPatterns(){
   reflectionCount=0;
   if(bossPatternLayer==null){bossPatternTex=new Texture2D(bpW,bpH,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};bossPixels=new Color32[bpW*bpH];var sp=Sprite.Create(bossPatternTex,new Rect(0,0,bpW,bpH),new Vector2(.5f,.5f),100);bossPatternLayer=Make(sp,Vector3.zero,1,Color.white,190);}
   // Shield graphics already follow the hull. A surviving shield must
   // never leave the previous attack's targets hanging in the middle of the lane.
   var b=sim.Boss;var g=sim.GateJunk;bool slow=sim.BossHasProjectiles;bool on=!sim.R.over&&g!=null&&sim.BossPatternsEnabled&&(b.phase>0||b.impactFlash>0||sim.StationPassActive||sim.PatrolVisible);
   if(bpHitState!=b){bpHitState=b;bpHits=0;bpSerial=bpPhase=bpDone=projectileSerial=-1;}
   if(signatureShade!=null)signatureShade.enabled=false;
   HideVortexScrap();HideOreRocks();
   HideBossPlates();HideAbsorbPieces();HideBossProjectiles();HideBossTeleport();HideBossReplica();
   if(!on||b.kind!=BossPatternKind.AbsorbAttack||b.phase==0)absorbSerial=-1;
   bossPatternLayer.enabled=on;
   if(!on){
    if(sim.R.WarningActive)DrawDisturbance();
    else if(g!=null && !sim.R.over && sim.BossCruising)DrawBossWake(g,b);
    bpHits=b.hitsTaken;bpSerial=bpPhase=bpDone=-1;rushSoundSerial=replicaSoundSerial=teleportSoundSerial=projectileSerial=signalSoundSerial=-1;
    return;
   }
   Array.Clear(bossPixels,0,bossPixels.Length);
   if(sim.PatrolVisible){
    if(sim.R.WarningActive)DrawDisturbance(true);
    DrawBossWake(g,b,true);
    DrawPatrolShot(g,b);
    UploadPatternOverlay();
    return;
   }
   if(sim.StationPassActive){
    DrawStationPass(g,b);
    if(sim.OrbitWarpVisible)DrawBossTeleport(g,b);
    UploadPatternOverlay();
    return;
   }
   if(sim.SignatureActive) {
    DrawSignature(g,b);
    return;
   }
   var gp=BPos(g.x,g.y);var ship=BPos(sim.ShipX,sim.ShipY);int gx=gp.x,gy=gp.y;
   bool movement=b.kind==BossPatternKind.Teleport||b.kind==BossPatternKind.Dash;
   if(b.phase>0&&!movement&&!slow&&b.kind!=BossPatternKind.Charge&&b.kind!=BossPatternKind.AbsorbAttack) { for(int i=0;i<bossPixels.Length;i++)bossPixels[i]=new Color32(3,10,18,48); }
   if (b.phase>0 && b.phase<=2)
   {
    Color32 alert=b.kind==BossPatternKind.Teleport?BPIce:b.kind==BossPatternKind.Targets?BPGold:
        b.kind==BossPatternKind.AbsorbAttack?new Color32(202,131,255,255):BPHot;
    int advance=GentleHazards?4:(int)(b.t*42)%14;
    for(int side=0;side<2;side++)
    for(int y=0;y<2;y++)
    for(int i=0;i<3;i++)
    {
     int x=13+advance+14*i;
     x=side==0?x:bpW-1-x;
     int h=y==0?85:bpH-75;
     alert.a=(byte)(215-i*48);
     BLine(x,h-5,x+(side==0?4:-4),h,alert,2);
     BLine(x,h+5,x+(side==0?4:-4),h,alert,2);
    }
   }
   if (bpSerial != b.serial)
   {
    bpSerial=b.serial; bpDone=0;
    OrbitSfx.Play("peril", .94f,.3f,0);
   }
   int done=b.targets.FindAll(q=>q.done).Count;
   if(done>bpDone&&b.kind!=BossPatternKind.Targets){OrbitSfx.PlayPitch("break",.5f,1+done*.08f);bpDone=done;}
   if(b.phase!=bpPhase)
   {
    bpPhase=b.phase;
    if(b.phase==3 && b.success && b.kind!=BossPatternKind.Targets) OrbitSfx.Play("boss_signal_clear",.76f,.12f,0);
   }
   if(b.hitsTaken>bpHits){OrbitSfx.Play(b.kind==BossPatternKind.AbsorbAttack?"boss_scrap_burst":"boss_contact",1f,0,0);if(hud==null||!hud.reduceMotion){shake=Mathf.Max(shake,.30f);hitStop=Mathf.Max(hitStop,b.kind==BossPatternKind.Charge||b.kind==BossPatternKind.AbsorbAttack||b.kind==BossPatternKind.Targets?.085f:.065f);}}bpHits=b.hitsTaken;
   if(movement&&b.kind!=BossPatternKind.Teleport&&b.phase<3&&(b.kind!=BossPatternKind.Teleport||b.phase==1||b.t<SweepSim.BossTeleportAt+.4)){
    var to=BPos(b.toX,b.toY);var from=BPos(b.fromX,b.fromY);
    if(b.kind==BossPatternKind.Teleport){
     BRing(to.x,to.y,28,BPIce);for(int i=0;i<4;i++){double a=i*Math.PI/2+b.t*1.5;BRect(to.x+(int)(Math.Cos(a)*32)-2,to.y+(int)(Math.Sin(a)*32)-2,4,4,BPLight);}
     int radius=(int)(b.phase==1?38-18*Math.Min(1,b.t/1.2):10+Math.Min(1,b.t/.4)*30);BRing(gx,gy,radius,BPIce,2);
     for(int j=-20;j<=20;j+=5)if(((int)(b.t*12)+j)%3==0)BLine(gx-22,gy+j,gx+22,gy+j,new Color32(95,236,242,150));
    }else{
     for(int i=0;i<8;i++){float f=i/8f;int x=(int)Mathf.Lerp(from.x,to.x,f),y=(int)Mathf.Lerp(from.y,to.y,f);BLine(x-4,y-3,x+2,y,BPGold);BLine(x+2,y,x-4,y+3,BPGold);}
     if(b.phase==2)for(int i=1;i<=5;i++){int x=gx+(from.x-to.x)*i/28,y=gy+(from.y-to.y)*i/28;BLine(x-8,y-6,x-2,y-6,BPGold);BLine(x-12,y+7,x-3,y+7,BPHot);}
    }
   }
   if(!movement&&!slow&&b.phase<3&&b.kind!=BossPatternKind.AbsorbAttack&&b.kind!=BossPatternKind.Targets){
    for(int i=0;i<b.targets.Count;i++){
     var q=b.targets[i];var p=BPos(q.x,q.y);int x=p.x,y=p.y;bool active=(b.kind!=BossPatternKind.Targets&&b.kind!=BossPatternKind.Launchers)||i==b.step;
     if(q.done){
      if(b.kind==BossPatternKind.Cables){
       int mx=(gx+x)/2,my=(gy+y)/2;float dx=x-gx,dy=y-gy,len=Mathf.Max(1,Mathf.Sqrt(dx*dx+dy*dy));int ux=(int)(dx/len*7),uy=(int)(dy/len*7);
       BLine(gx,gy,mx-ux,my-uy,BPSteel,2);BLine(mx+ux,my+uy,x,y,BPSteel,2);BPlate(x,y,14,BPSteel);x=mx;y=my;
      }else if(b.kind==BossPatternKind.Launchers){BPlate(x+3,y-2,17,BPSteel);BLine(x-12,y-9,x+13,y+7,BPInk,3);}
      if(q.hit>0){BRing(x,y,(int)(15+(1-q.hit/.35)*20),BPOk);BSparks(x,y,.35-q.hit,BPOk);}continue;
     }
     Color32 accent=b.kind==BossPatternKind.AbsorbShield?BPAbsorb:b.phase==1?BPGold:active?BPHot:BPSteel;
     if(b.kind==BossPatternKind.Cables){
      BLine(gx,gy,x,y,BPInk,5);BLine(gx,gy,x,y,BPSteel,3);BLine(gx,gy,x,y,BPIce);
      for(int k=0;k<3;k++){double f=(b.t*.38+k/3.0)%1;BRect((int)(x+(gx-x)*f)-2,(int)(y+(gy-y)*f)-1,4,3,BPWhite);}
      BPlate(x,y,14,BPIce);BRect(x-5,y-7,10,14,BPSteel);BRect(x-3,y-4,6,8,BPIce);
      int mx=(x+gx)/2,my=(y+gy)/2;BPlate(mx,my,9,BPLight);BInterrupt(mx,my,q.hp,b.phase==2,true,b.t);
     }else if(b.kind==BossPatternKind.Charge){
      // Charge uses hull damage and creates no separate point targets.
     }else if(b.kind==BossPatternKind.Launchers){
      BPlate(x,y,19,accent);BRect(x-11,y-10,22,22,BPSteel);
      for(int j=0;j<3;j++){BRect(x-8+j*6,y-7,4,16,BPInk);BRect(x-7+j*6,y-3,2,9,active?BPGold:BPLight);}
      BRect(x-16,y+13,(int)(32*q.hp),2,accent);
      if(active){BLine(x-5,y+29,x,y+23,BPGold,2);BLine(x,y+23,x+5,y+29,BPGold,2);}
     }else{
      BLine(x-21,y+8,x-21,y+16,accent,2);BLine(x-21,y+16,x-12,y+16,accent,2);
      BLine(x+21,y-8,x+21,y-16,accent,2);BLine(x+21,y-16,x+12,y-16,accent,2);
      for(int k=0;k<3;k++){double f=(b.t*.5+k/3.0)%1;BPixel((int)(x+(gx-x)*f),(int)(y+(gy-y)*f),BPAbsorb);}

     }
     if(b.kind!=BossPatternKind.Cables&&b.kind!=BossPatternKind.Targets&&b.kind!=BossPatternKind.Charge)BInterrupt(x,y,q.hp,b.phase==2,active,b.t);
     if(q.hit>0&&b.phase==2){
      if(b.kind==BossPatternKind.Cables){x=(x+gx)/2;y=(y+gy)/2;}
      BSparks(x,y,q.hit,BPWhite,6);
      double travel=(sim.R.t*12)%1;int bx=(int)(ship.x+(x-ship.x)*travel),by=(int)(ship.y+(y-ship.y)*travel);
      BLine(bx,by,bx+(int)((x-ship.x)*.035),by+(int)((y-ship.y)*.035),BPGold,2);
     }
    }
   }
   if(b.phase==3&&!slow&&b.kind!=BossPatternKind.Targets){
    if(b.success){if(b.kind!=BossPatternKind.Charge&&b.kind!=BossPatternKind.AbsorbAttack&&b.t<.7){BRing(gx,gy,25+(int)(b.t*65),BPOk,1);BSparks(gx,gy,b.t,BPGold,16);} }
    else if(b.t<.85){
     var start=BPos(b.fromX,b.fromY);var end=new Vector2Int(bpW/2,bpH/2);double f=Math.Pow(b.t/.85,1.4);
     int x=(int)(start.x+(end.x-start.x)*f),y=(int)(start.y+(end.y-start.y)*f);
     if(b.kind==BossPatternKind.Charge||b.kind==BossPatternKind.AbsorbAttack){ /* actual sprites rendered below */ }
     else if(b.kind==BossPatternKind.Cables||b.kind==BossPatternKind.Targets){
      int px=start.x,py=start.y;for(int k=1;k<=9;k++){double t=k/9.0;int ex=(int)(start.x+(x-start.x)*t),ey=(int)(start.y+(y-start.y)*t)+(k==9?0:(k%2==0?8:-8));BLine(px,py,ex,ey,BPHot,3);BLine(px,py,ex,ey,BPWhite);px=ex;py=ey;}
     }else if(b.kind==BossPatternKind.Launchers){
      for(int m=-1;m<=1;m++){int mx=x+(int)(m*35*(1-f)),my=y+(int)(m*18*(1-f));BLine(mx,my+14,mx,my,BPHot,3);int mr=3+(int)(f*f*22);BRect(mx-mr,my-mr*2,mr*2+1,mr*4,BPLight);BLine(mx-3,my-5,mx,my-9,BPGold,2);BLine(mx,my-9,mx+3,my-5,BPGold,2);BRect(mx-2,my+7,5,5,BPGold);}
     }else if(b.kind==BossPatternKind.AbsorbAttack||b.kind==BossPatternKind.AbsorbShield){
      for(int m=-1;m<=1;m++){int mx=x+m*13,my=y+m*7;BPlate(mx,my,8+(int)(f*f*30),BPGold);BRect(mx-5,my-4,8,8,BPSteel);BLine(mx-3,my+4,mx+4,my-3,BPLight);BLine(mx,my+15,mx+2,my+8,BPHot,2);}
     }else{
      for(int k=6;k>=1;k--){double tail=Math.Max(0,f-k*.025);BDisc((int)(start.x+(end.x-start.x)*tail),(int)(start.y+(end.y-start.y)*tail),Math.Max(1,8-k),k<3?BPHot:BPSteel);}
      BDisc(x,y,15,BPInk);BDisc(x,y,12,BPHot);BDisc(x-1,y+1,8,BPGold);BDisc(x-2,y+2,4,BPWhite);
     }
    }
   }
   if(b.kind==BossPatternKind.Targets)DrawBossSignals(g,b);
   if(TeleportRigActive)DrawBossTeleport(g,b);
   if(b.kind==BossPatternKind.Replica)DrawBossReplica(g,b);
   if(ChargeRigActive)DrawBossChargeRig(g,b);
   if(AbsorbAttackActive)DrawBossAbsorption(g,b);
   if(slow)DrawBossProjectiles(b);
   if(b.impactFlash>0){
    double age=ImpactLength-b.impactFlash;int cx=bpW/2,cy=bpH/2;float fade=(float)(b.impactFlash/ImpactLength);
    Color32 edge=new Color32(165,39,45,(byte)(150*fade));int ew=14+(int)(35*fade);
    BRect(0,0,bpW,ew,edge);BRect(0,bpH-ew,bpW,ew,edge);BRect(0,0,ew,bpH,edge);BRect(bpW-ew,0,ew,bpH,edge);
    if(b.kind==BossPatternKind.Charge||b.kind==BossPatternKind.AbsorbAttack||b.kind==BossPatternKind.Targets)DrawCockpitContact(age,fade);
    else if(!slow)BSparks(cx,cy,age*6,BPGold,32);
    if((hud==null||!hud.reduceMotion)&&age<.08){for(int j=0;j<3;j++){int y=80+j*171;BRect(0,y,bpW,1,new Color32(199,223,239,(byte)(70*fade)));}}

   }
   // The overlay is exactly the same native pixel grid as the existing world render.
   UploadPatternOverlay();
  }
  static readonly Color32[] stormInk={
   new Color32(255,174,67,255),new Color32(122,235,255,255),new Color32(255,116,57,255),new Color32(255,201,87,255),
   new Color32(255,116,101,255),new Color32(135,255,234,255),new Color32(137,181,255,255),new Color32(183,142,255,255),
   new Color32(255,152,80,255),new Color32(104,221,255,255),new Color32(255,211,75,255),new Color32(242,121,247,255)};
  void DrawDisturbance(bool composite=false){
   var r=sim.R;
   int z=sim.WeatherZone;
   float remaining=Mathf.Clamp01((float)((r.deadline-r.t)/r.warningLength));
   float phase=GentleHazards?0:(float)r.t*3;
   Color32 tone=remaining<.23f?BPHot:stormInk[z];
   if(!composite){bossPatternLayer.enabled=true;Array.Clear(bossPixels,0,bossPixels.Length);}
   var a=r.unstable;var b=r.linkedThreat;
   if(b!=null&&!a.dead&&!b.dead){
    var v=BPos(a.x,a.y);var w=BPos(b.x,b.y);
    BLine(v.x,v.y,w.x,w.y,new Color32(tone.r,tone.g,tone.b,138),1);
    for(int i=0;i<5;i++){
     float f=Mathf.Repeat(i*.2f+phase*.11f,1);
     int x=(int)Mathf.Lerp(v.x,w.x,f),y=(int)Mathf.Lerp(v.y,w.y,f);
     BRect(x-1,y-1,3,3,BPWhite);
    }
   }
   for(int k=0;k<2;k++){
    var q=k==0?a:b;if(q==null||q.dead)continue;
    var pt=BPos(q.x,q.y);int x=pt.x,y=pt.y;
    int d=14+Mathf.RoundToInt(6*remaining);
    for(int j=0;j<4;j++){
     int dx=(j&1)==0?1:-1,dy=j<2?1:-1,px=x+dx*d,py=y+dy*d;
     BLine(px,py,px-7*dx,py,BPInk,4);BLine(px,py,px,py-7*dy,BPInk,4);
     BLine(px,py,px-7*dx,py,tone,2);BLine(px,py,px,py-7*dy,tone,2);
    }
    BRect(x-14,y-d-8,29,5,BPInk);BRect(x-13,y-d-7,Mathf.CeilToInt(27*remaining),3,tone);
    for(int j=0;j<6;j++){
     float f=Mathf.Repeat(j/6f+phase*.42f,1),ang=j*2.4f;
     if(z==4||z==11)ang+=phase;
     if(z==2||z==8)ang=(z==2?2.93f:1.04f)+.14f*(j%3);
     float dist=21+(1-f)*(z==2||z==8?51:20);
     int ux=(int)(dist*Mathf.Cos(ang)),uy=(int)(dist*Mathf.Sin(ang));
     BLine(x+ux,y+uy,x+ux*9/10,y+uy*9/10,j%3==0?BPWhite:tone,2);
    }
   }
   if(!composite)UploadPatternOverlay();
  }

  void UploadPatternOverlay(){
   bossPatternTex.SetPixels32(bossPixels);bossPatternTex.Apply(false,false);
   bossPatternLayer.transform.position=new Vector3(cam.transform.position.x,cam.transform.position.y,0);
   bossPatternLayer.transform.rotation=Quaternion.identity;
   bossPatternLayer.transform.localScale=Vector3.one*(cam.orthographicSize*2/(bpH/100f));
  }
 }
}

