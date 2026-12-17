using UnityEngine;
using SalvageRun.Orbit.Sim;
namespace SalvageRun.Orbit {
 public partial class SweepGame {
  readonly SpriteRenderer[] absorbBurstViews=new SpriteRenderer[3],absorbShards=new SpriteRenderer[24];
  readonly Sprite[] absorbShardSprites=new Sprite[24],absorbShardSources=new Sprite[6];
  void HideAbsorbExplosion(){
   foreach(var v in absorbBurstViews)if(v!=null)v.enabled=false;
   foreach(var v in absorbShards)if(v!=null)v.enabled=false;
  }
  void PrepareAbsorbFragments(BossPatternState b){
   // Cache cropped metal pieces during the warning, before the collision frame.
   var preload=VGate;preload=VBlast;
   for(int i=0;i<b.targets.Count&&i<6;i++){
    var d=b.targets[i].junk;if(d==null)continue;var source=AbsorbSprite(d);
    if(source==absorbShardSources[i])continue;absorbShardSources[i]=source;
    var r=source.rect;float w=Mathf.Min(12,r.width*.30f),h=Mathf.Min(10,r.height*.30f);
    for(int j=0;j<4;j++){
     int k=i*4+j;if(absorbShardSprites[k]!=null)Destroy(absorbShardSprites[k]);
     float x=r.x+r.width*(j%2==0?.28f:.72f)-w*.5f,y=r.y+r.height*(j/2==0?.28f:.72f)-h*.5f;
     var rect=new Rect(Mathf.Floor(x),Mathf.Floor(y),Mathf.Floor(w),Mathf.Floor(h));
     var sprite=Sprite.Create(source.texture,rect,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
     absorbShardSprites[k]=sprite;
     if(absorbShards[k]==null)absorbShards[k]=Make(sprite,Vector3.zero,1,Color.white,192);
     absorbShards[k].sprite=sprite;absorbShards[k].enabled=false;
    }
   }
  }
  Vector3 AbsorbScreenPoint(float x,float y,float unit)=>new Vector3(cam.transform.position.x+(Mathf.Round(x)-bpW*.5f)*unit,cam.transform.position.y+(Mathf.Round(y)-bpH*.5f)*unit,0);
  void DrawAbsorbExplosion(BossPatternState b,bool calm){
   if(b.impactFlash<=0)return;
   float age=(float)(ImpactLength-b.impactFlash),unit=cam.orthographicSize*2/bpH;
   float cx=bpW*.5f+12,cy=bpH*.5f-8;
   // One native-resolution blast and two small secondary bursts share the same damage clock.
   // No intact scrap crosses the viewport after impact; all moving debris is now small cut metal.
   for(int i=0;i<3;i++){
    var sheet=i==0?VGate:VBlast;if(sheet==null)continue;
    float delay=i==0?0:i==1?.025f:.065f,clock=age-delay;if(clock<0)continue;
    int frame=1+Mathf.FloorToInt(clock*(i==0?18:20));if(frame>=sheet.f.Length)continue;
    var sprite=sheet.f[frame];
    if(absorbBurstViews[i]==null)absorbBurstViews[i]=Make(sprite,Vector3.zero,1,Color.white,194+i);
    var v=absorbBurstViews[i];v.enabled=true;v.sprite=sprite;
    v.transform.position=AbsorbScreenPoint(cx+(i==1?-67:i==2?58:0),cy+(i==1?29:i==2?-24:0),unit);
    v.transform.rotation=Quaternion.Euler(0,0,i==1?90:i==2?-90:0);
    // One source pixel is one world-render pixel, independent of zoom and screen resolution.
    v.transform.localScale=Vector3.one*unit*sprite.pixelsPerUnit;
    v.color=new Color(1,1,1,calm?.75f:1);
   }
   for(int i=0;i<b.targets.Count&&i<6;i++){
    if(!b.targets[i].absorbed)continue;
    for(int j=0;j<4;j++){
     int k=i*4+j;var v=absorbShards[k];if(v==null)continue;
     float angle=k*2.39996f+.31f,speed=190+k%5*38;
     // Break across the incoming mass, then scatter outward; do not shrink every shard to one point.
     float distance=52+k%4*18+(1-Mathf.Exp(-age*2.2f))*speed*.60f;
     if(calm)distance*=.7f;
     float x=cx+Mathf.Cos(angle)*distance,y=cy+Mathf.Sin(angle)*distance*.73f-130*age*age;
     v.enabled=true;v.transform.position=AbsorbScreenPoint(x,y,unit);
     v.transform.rotation=Quaternion.Euler(0,0,k*37+(calm?50:160)*(k%2==0?1:-1)*age);
     v.transform.localScale=Vector3.one*unit*v.sprite.pixelsPerUnit;
     float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.88f,age));
     v.color=Color.Lerp(new Color(1,.82f,.58f,fade),new Color(.76f,.84f,.92f,fade),Mathf.Clamp01(age*5));
    }
   }
  }
 }
}
