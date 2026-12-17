using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;
namespace SalvageRun.Orbit {
 public partial class SweepGame {
  readonly SpriteRenderer[] absorbPieces=new SpriteRenderer[6];
  static readonly Color32 BPAbsorb=new Color32(183,126,255,255);
  Material absorbSurface,absorbDefault;
  int absorbSerial=-1,absorbPhase=-1,absorbBeat=-1;bool absorbThrown;
  bool AbsorbAttackActive => sim.BossPatternsEnabled&&sim.Boss.kind==BossPatternKind.AbsorbAttack&&sim.Boss.phase>0&&!sim.R.over;
  BossPatternTarget AbsorbCarrier(Junk d){
   if(!AbsorbAttackActive||sim.Boss.phase>=3||d.sig!=0)return null;
   foreach(var q in sim.Boss.targets)if(q.junk==d&&!q.done&&!q.absorbed)return q;
   return null;
  }
  void PoseAbsorbCarrier(Junk d,SpriteRenderer v){
   var q=AbsorbCarrier(d);
   if(q==null){if(absorbSurface!=null&&v.sharedMaterial==absorbSurface)v.sharedMaterial=absorbDefault;return;}
   if(absorbSurface==null){var shader=Resources.Load<Shader>("vfx/BossDebrisSurface");if(shader!=null){absorbDefault=v.sharedMaterial;absorbSurface=new Material(shader);}}
   if(absorbSurface!=null)v.sharedMaterial=absorbSurface;
   var b=sim.Boss;float build=b.phase==1?0:(float)(b.t/b.duration);
   float ignition=b.phase==1?Mathf.SmoothStep(0,1,(float)b.t/.8f):1;
   // The real sprite stays at its normal world size. Violet pull light preserves its metal texture.
   if(d.hit<=0)v.color=Color.Lerp(v.color,new Color(.82f,.46f+build*.12f,1,1),(.44f+.22f*build)*ignition);
   v.sortingOrder=182;
   if(b.phase==1){
    float pixel=cam.orthographicSize*2/bpH,beat=Mathf.Floor((float)b.t*9+d.id*.23f);
    if(hud==null||!hud.reduceMotion)v.transform.position+=new Vector3(Mathf.Round(Mathf.Sin(beat*2.4f)*.9f),Mathf.Round(Mathf.Cos(beat*1.8f)*.7f),0)*pixel*ignition;
    v.transform.rotation*=Quaternion.Euler(0,0,Mathf.Sin((float)b.t*8+d.id)*5*ignition);
   }
  }
  void HideAbsorbPieces(){foreach(var v in absorbPieces)if(v!=null)v.enabled=false;HideAbsorbExplosion();}
  Sprite AbsorbSprite(Junk d){
   var s=d.sp>=0?SpeciesPx(d.sp):null;if(s==null)s=JunkPx(d.k,d.id);
   return s!=null?s:junkArt[d.id%junkArt.Length];
  }
  float AbsorbSize(Junk d)=> (float)SweepSim.Types[d.k].r*JunkVis*2.6f/PxPerUnit*KindVis[d.k]*1.3f*DepthAt(d.y);
  void DrawBossAbsorption(Junk gate,BossPatternState b){
   var gp=BPos(gate.x,gate.y);bool calm=hud!=null&&hud.reduceMotion;
   if(absorbSerial!=b.serial){absorbSerial=b.serial;absorbPhase=-1;absorbBeat=-1;absorbThrown=false;PrepareAbsorbFragments(b);}
   if(absorbPhase!=b.phase){absorbPhase=b.phase;
    if(b.phase==1)OrbitSfx.Play("boss_absorb",.88f);
    if(b.phase==3&&!b.success)OrbitSfx.Play("boss_scrap_pack",.7f);
   }
   if(b.phase<3){
    float power=b.phase==1?Mathf.Clamp01((float)b.t/1.2f):1;
    int beat=(int)(b.t*1.3);if(b.phase==2&&beat!=absorbBeat){absorbBeat=beat;OrbitSfx.PlayPitch("clank",.14f,.65f+(float)b.t*.05f);}
    for(int i=0;i<b.targets.Count;i++){
     var q=b.targets[i];var p=BPos(q.x,q.y);
     if(q.done){
      // The pull trail stops with the carrier. Only a short, outward metal fracture remains.
      if(q.hit>0){float age=.45f-(float)q.hit;BSparks(p.x,p.y,age*2,BPLight,7);BSparks(p.x,p.y,age,BPAbsorb,4);}
      continue;
     }
     if(q.junk==null||q.absorbed)continue;
     float dx=gp.x-p.x,dy=gp.y-p.y,len=Mathf.Max(1,Mathf.Sqrt(dx*dx+dy*dy));dx/=len;dy/=len;
     float size=AbsorbSize(q.junk)/(cam.orthographicSize*2)*bpH;
     // Sparse, short intake streaks point from each actual scrap to the mouth. No target rings.
     for(int k=0;k<(b.phase==1?2:3);k++){
      float u=(float)((b.t*(b.phase==1?.38:.68)+k/3.0+i*.17)%1);
      float dist=size*.45f+u*Mathf.Max(5,len-size*.5f-12);
      float arc=Mathf.Sin(u*Mathf.PI)*(i%2==0?5:-5);
      int x=Mathf.RoundToInt(p.x+dx*dist-dy*arc),y=Mathf.RoundToInt(p.y+dy*dist+dx*arc);
      float fade=Mathf.Sin(u*Mathf.PI)*power;int tail=b.phase==1?3:5+(int)(b.t/b.duration*7);
      var colour=new Color32(183,126,255,(byte)(210*fade));
      BLine(x,y,x-(int)(dx*tail),y-(int)(dy*tail),new Color32(26,17,43,(byte)(220*fade)),3);
      BLine(x,y,x-(int)(dx*tail),y-(int)(dy*tail),colour);
      BPixel(x,y,new Color32(238,220,255,(byte)(250*fade)));
     }
    }
    return;
   }
   if(b.success){
    // Broken feed collapses outward; retain the usual destruction FX from the actual shots.
    if(b.t<.32)BSparks(gp.x,gp.y,b.t*2,BPLight,9);
    return;
   }
   float time=(float)b.t;
   if(time>=.36f&&!absorbThrown){absorbThrown=true;OrbitSfx.Play("boss_rush",.8f);}
   // The impact flag is shared with damage and hit-stop: intact scrap never survives contact.
   if(b.impacted){DrawAbsorbExplosion(b,calm);return;}
   float pack=Mathf.SmoothStep(0,1,Mathf.Clamp01(time/.30f));
   float rush=Mathf.Clamp01((time-.36f)/.49f),depth=Mathf.Pow(rush,3.3f);
   float zoom=1+depth*(calm?1.1f:9f);
   float unit=cam.orthographicSize*2/bpH;
   var contact=new Vector2(bpW*.5f+12,bpH*.5f-8);
   var centre=Vector2.Lerp(new Vector2(gp.x,gp.y)+new Vector2(0,pack*6),contact,depth);
   for(int i=0;i<b.targets.Count&&i<absorbPieces.Length;i++){
    var q=b.targets[i];if(!q.absorbed||q.junk==null)continue;
    var d=q.junk;var sprite=AbsorbSprite(d);
    if(absorbPieces[i]==null)absorbPieces[i]=Make(sprite,Vector3.zero,1,Color.white,184+i);
    var v=absorbPieces[i];v.enabled=true;v.sprite=sprite;
    float angle=i*2.39996f,spread=Mathf.Lerp(16,8,pack)*zoom;
    Vector2 offset=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)*.75f)*spread;
    var screen=centre+offset;
    v.transform.position=new Vector3(cam.transform.position.x+(Mathf.Round(screen.x)-bpW*.5f)*unit,cam.transform.position.y+(Mathf.Round(screen.y)-bpH*.5f)*unit,0);
    float size=AbsorbSize(d)*zoom;
    v.transform.localScale=Vector3.one*size/Mathf.Max(.01f,sprite.bounds.size.x);
    v.transform.rotation=Quaternion.Euler(0,0,(float)d.rot*Mathf.Rad2Deg+pack*25+depth*45);
    v.color=Color.Lerp(new Color(.81f,.60f,1),Color.white,rush);
   }
   if(time<.36){
    // Tiny metal sparks between the compressed pieces; never replace them with an energy ball.
    for(int k=0;k<5;k++){double a=k*2.39996+time*2;int x=gp.x+(int)(Math.Cos(a)*(8+pack*4)),y=gp.y+6+(int)(Math.Sin(a)*9);BLine(x,y,x+3,y+2,BPAbsorb);}
   }else if(time<.85&&!calm){
    for(int i=0;i<14;i++){double a=i*2.39996;float r=70+(float)((time*2+i*.13)%1)*380;int x=(int)(contact.x+Math.Cos(a)*r),y=(int)(contact.y+Math.Sin(a)*r*.65);int length=5+(int)(depth*65);BLine(x,y,x+(int)(Math.Cos(a)*length),y+(int)(Math.Sin(a)*length*.65),new Color32(177,199,210,(byte)(70+rush*90)));}
   }
  }
 }
}
