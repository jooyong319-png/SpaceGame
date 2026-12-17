using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit {
 public partial class SweepGame {
  static readonly Color32 RelayMint=new Color32(101,232,173,255),RelayWire=new Color32(43,103,91,210);
  Texture2D relayArt;Color32[] relayPixels;int relayWidth,relayHeight;
  int signalSoundSerial=-1,relaySoundDone,relaySoundPhase=-1;double relayHitSoundAt;
  bool relayTransferSound;
  Color32 SignalFade(Color32 c,double alpha){c.a=(byte)(c.a*Math.Max(0,Math.Min(1,alpha)));return c;}
  void LoadRelayArt(){
   if(relayArt!=null)return;relayArt=Resources.Load<Texture2D>("boss_relay");if(relayArt==null)return;
   relayWidth=relayArt.width;relayHeight=relayArt.height;relayPixels=relayArt.GetPixels32();
  }
  void DrawRelayBody(int x,int y,double fade,double hit,double brokenAge=-1){
   if(relayPixels==null)return;
   for(int yy=0;yy<relayHeight;yy++)for(int xx=0;xx<relayWidth;xx++){
    var c=relayPixels[yy*relayWidth+xx];if(c.a==0)continue;
    int dx=xx-relayWidth/2,dy=yy-relayHeight/2;
    if(brokenAge>=0){dx+=(int)((xx<relayWidth/2?-1:1)*brokenAge*32);dy+=(int)((yy<relayHeight/2?-1:1)*brokenAge*27-brokenAge*brokenAge*48);}
    if(hit>0){float light=(float)Math.Min(.75,hit*6);c.r=(byte)Mathf.Lerp(c.r,245,light);c.g=(byte)Mathf.Lerp(c.g,255,light);c.b=(byte)Mathf.Lerp(c.b,241,light);}
    BBlend(x+dx,y+dy,SignalFade(c,fade));
   }
  }
  void RelayLink(int x,int y,int gx,int gy,double fade,double speed,double offset){
   BLine(x,y,gx,gy,SignalFade(BPInk,fade),3);BLine(x,y,gx,gy,SignalFade(RelayWire,fade));
   for(int k=0;k<4;k++){
    double p=(sim.R.t*speed+k*.25+offset)%1,tail=Math.Max(0,p-.055);
    int px=(int)(x+(gx-x)*p),py=(int)(y+(gy-y)*p),tx=(int)(x+(gx-x)*tail),ty=(int)(y+(gy-y)*tail);
    BLine(tx,ty,px,py,SignalFade(RelayMint,fade),2);BPixel(px,py,SignalFade(BPWhite,fade));
   }
  }
  void DrawBossSignals(Junk boss,BossPatternState b){
   if(b.phase==0)return;LoadRelayArt();
   if(signalSoundSerial!=b.serial){signalSoundSerial=b.serial;relaySoundDone=0;relaySoundPhase=-1;relayTransferSound=false;relayHitSoundAt=0;OrbitSfx.Play("boss_relay_open",.65f,0,0);}
   if(b.step>relaySoundDone){relaySoundDone=b.step;OrbitSfx.PlayPitch("boss_signal_break",.8f,1+b.step*.06f);}
   if(b.phase!=relaySoundPhase){relaySoundPhase=b.phase;if(b.phase==3&&b.success)OrbitSfx.Play("boss_signal_clear",.55f,0,0);}
   if(b.phase==3&&!b.success&&!relayTransferSound&&b.t>=SweepSim.RelayTransferAt){relayTransferSound=true;OrbitSfx.Play("boss_relay_heal",.8f,0,0);}
   var gp=BPos(boss.x,boss.y);
   double outcome=b.phase==3?Math.Max(0,1-b.t/1.1):1;
   // The beams terminate on the actual boss, with packets travelling from each physical relay.
   for(int i=0;i<b.targets.Count;i++){
    var q=b.targets[i];var p=BPos(q.x,q.y);double age=sim.R.t-q.resolvedAt;
    double reveal=b.phase==1?Math.Min(1,Math.Max(0,(b.t-i*.12)/.28)):1;
    if(q.done){
     if(age<.22){double t=age/.22;int sx=(int)(p.x+(gp.x-p.x)*t),sy=(int)(p.y+(gp.y-p.y)*t);BLine(sx,sy,gp.x,gp.y,SignalFade(RelayWire,1-t));}
    }else RelayLink(p.x,p.y,gp.x,gp.y,reveal*outcome,b.phase==3?2.8:.7,i*.16);
   }
   for(int i=0;i<b.targets.Count;i++){
    var q=b.targets[i];var p=BPos(q.x,q.y);double age=sim.R.t-q.resolvedAt;
    if(q.done){
     if(age<.6){DrawRelayBody(p.x,p.y,1-age/.6,age<.06?.15:0,age);BSparks(p.x,p.y,age*2,SignalFade(RelayMint,1-age/.5),10);}
     continue;
    }
    double reveal=b.phase==1?Math.Min(1,Math.Max(0,(b.t-i*.12)/.28)):1;
    double drain=b.phase==3?Math.Max(0,1-(b.t-.2)/.65):1;
    DrawRelayBody(p.x,p.y,reveal*drain,q.junk.hit);
    if(b.phase==1){
     int reach=18+(int)(16*(1-reveal));
     for(int side=-1;side<=1;side+=2){BLine(p.x+side*reach,p.y-13,p.x+side*reach,p.y+13,SignalFade(RelayMint,reveal));}
    }
    if(b.phase==2){
     BRect(p.x-20,p.y-29,40,5,BPInk);BRect(p.x-19,p.y-28,(int)(38*q.hp),3,RelayMint);
     BPixel(p.x-18,p.y-27,BPWhite);
     if(q.junk.hit>0){
      BSparks(p.x,p.y,.10,BPGold,6);
      if(sim.R.t>=relayHitSoundAt){relayHitSoundAt=sim.R.t+.14;OrbitSfx.Play("boss_signal_hit",.35f,0,0);}
     }
    }
    if(b.phase==3&&!b.success&&b.t<.85){
     // The core empties before the housing powers down.
     BRect(p.x-3,p.y-5,6,Math.Max(0,(int)(13*drain)),SignalFade(RelayMint,drain));
    }
   }
   if(b.phase<3){
    int cx=480,y=414;double left=b.phase==1?1:Math.Max(0,1-b.t/b.duration);
    BRect(cx-94,y-3,188,10,new Color32(8,17,26,225));
    BLine(cx-94,y-3,cx-94,y+6,BPSteel);BLine(cx+93,y-3,cx+93,y+6,BPSteel);
    for(int k=0;k<30;k++)BRect(cx-88+k*6,y,4,3,k<Math.Ceiling(left*30)?(left<.25?BPGold:RelayMint):BPSteel);
   }
   if(b.phase==3&&!b.success&&b.relayHealed>0&&b.t<1.3){
    double fade=Math.Min(1,(b.t-.2)*5)*Math.Max(0,(1.3-b.t)*3);
    for(int k=0;k<5;k++){
     double a=k*2.39996;int x=gp.x+(int)(Math.Cos(a)*58),y=gp.y+(int)(Math.Sin(a)*42+(b.t-.2)*12);
     var c=SignalFade(RelayMint,fade);BLine(x-3,y,x+3,y,c);BLine(x,y-3,x,y+3,c);
    }
   }
  }
 }
}
