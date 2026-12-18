using UnityEngine;
using SalvageRun.Orbit.Sim;
namespace SalvageRun.Orbit {
 public partial class SweepGame {
  const int ReplicaRows=14;
  readonly SpriteRenderer[] replicaRows=new SpriteRenderer[ReplicaRows],replicaEdges=new SpriteRenderer[ReplicaRows],replicaInk=new SpriteRenderer[ReplicaRows];
  readonly float[] replicaRowY=new float[ReplicaRows];Sprite replicaSource;
  int replicaSoundSerial=-1;bool replicaBreakPlayed;
  void HideBossReplica(){foreach(var v in replicaRows)if(v!=null)v.enabled=false;foreach(var v in replicaEdges)if(v!=null)v.enabled=false;foreach(var v in replicaInk)if(v!=null)v.enabled=false;}
  void EnsureReplicaRig(){
   var s=GatePx(sim.BossRank);if(s==null||s==replicaSource)return;replicaSource=s;
   var edge=Resources.Load<Sprite>("gate_ol/gate_"+Mathf.Clamp(sim.BossRank,0,10)+"_olw");
   var ink=Resources.Load<Sprite>("gate_ol/gate_"+Mathf.Clamp(sim.BossRank,0,10)+"_olk");var r=s.rect;
   Sprite Strip(Sprite mask,int y0,int y1,int row){
    if(mask==null)return null;var mr=mask.rect;float pad=(mr.height-r.height)*.5f;
    float bottom=pad+y0-(row==0?pad:0),top=pad+y1+(row==ReplicaRows-1?pad:0);
    return Sprite.Create(mask.texture,new Rect(mr.x,mr.y+bottom,mr.width,top-bottom),new Vector2(.5f,(pad+(y0+y1)*.5f-bottom)/(top-bottom)),s.pixelsPerUnit,0,SpriteMeshType.FullRect);
   }
   void Assign(SpriteRenderer[] views,int i,Sprite sprite,int order){
    if(views[i]==null){if(sprite!=null)views[i]=Make(sprite,Vector3.zero,1,Color.white,order);}
    else{if(views[i].sprite!=null)Destroy(views[i].sprite);views[i].sprite=sprite;views[i].enabled=false;}
   }
   for(int j=0;j<ReplicaRows;j++){
    int y0=Mathf.RoundToInt(r.height*j/ReplicaRows),y1=Mathf.RoundToInt(r.height*(j+1)/ReplicaRows);
    var slice=Sprite.Create(s.texture,new Rect(r.x,r.y+y0,r.width,y1-y0),new Vector2(.5f,.5f),s.pixelsPerUnit,0,SpriteMeshType.FullRect);
    replicaRowY[j]=((y0+y1)*.5f-r.height*.5f)/s.pixelsPerUnit;
    Assign(replicaRows,j,slice,180);Assign(replicaEdges,j,Strip(edge,y0,y1,j),178);Assign(replicaInk,j,Strip(ink,y0,y1,j),179);
   }
  }
  void DrawBossReplica(Junk g,BossPatternState b){
   var c=b.replica;if(c==null)return;EnsureReplicaRig();if(replicaSource==null)return;
   var d=c.body;float unit=cam.orthographicSize*2/bpH,t=(float)b.t;
   float ended=c.endedAt<0?-1:(float)(sim.R.t-c.endedAt);if(ended>.5f)return;
   bool forming=b.phase==1,breaking=c.destroyed||c.expired;
   float formed=forming?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,1f,t)):1;
   float dissolve=breaking?Mathf.Clamp01(ended/.38f):0;
   float clock=(float)(sim.R.t-c.bornAt),flicker=Mathf.Repeat(clock,1.18f)<.10f?1:0;
   float nextShot=(float)(SweepSim.ReplicaFirstShot+c.shots*SweepSim.ReplicaShotSpacing);
   float windup=!forming&&!breaking&&c.shots<2?Mathf.InverseLerp(nextShot-.35f,nextShot,t):0;
   float activity=forming?1-formed:breaking?1:flicker*.40f+windup*.65f;
   float scale=(float)d.bossCloneRadius*2/50/(replicaSource.rect.width/replicaSource.pixelsPerUnit);
   Vector3 origin=forming?Vector3.Lerp(PxToWorld(g.x,g.y),PxToWorld(c.x,c.y),formed):PxToWorld(c.x,c.y);
   if(forming){
    // Keep reassembling strips clear of the HUD and chat along the entire journey.
    var screen=cam.WorldToViewportPoint(origin);float safeX=screen.x*bpW,safeY=screen.y*bpH;
    safeX=Mathf.Clamp(safeX,120,840);
    float floor=Mathf.Lerp(285,185,Mathf.SmoothStep(0,1,Mathf.InverseLerp(440,470,safeX)));
    safeY=Mathf.Clamp(safeY,floor,350);
    origin=cam.ViewportToWorldPoint(new Vector3(safeX/bpW,safeY/bpH,screen.z));
   }
   var spin=Quaternion.Euler(0,0,(float)d.rot*Mathf.Rad2Deg);
   var copy=HullSurface(replicaSource,HullEffect.Replica,1-dissolve,windup,activity,formed);
   for(int j=0;j<ReplicaRows;j++){
    float rank=((j*5+3)%ReplicaRows)/(float)ReplicaRows;
    if(forming&&formed<rank*.72f||breaking&&dissolve>rank)continue;
    float offset=forming?Mathf.Round((j%2==0?1:-1)*9*(1-formed)*(1-formed)):breaking?Mathf.Round((j%2==0?1:-1)*(4+dissolve*24)*(1+j%3*.12f)):Mathf.Round(Mathf.Sin(j*8.31f+Mathf.Floor(clock*26)*2.17f)*activity*4);
    var v=replicaRows[j];v.enabled=true;v.transform.SetPositionAndRotation(origin+spin*new Vector3(0,replicaRowY[j]*scale,0)+new Vector3(offset*unit,0,0),spin);v.transform.localScale=Vector3.one*scale;
    if(copy!=null)v.sharedMaterial=copy;
    v.color=d.hit>0?new Color(.85f,1.25f,1.5f):new Color(.66f,.86f,1f,breaking?1-dissolve*.5f:.94f);
    var rim=new Color(.32f,.84f,1f,breaking?1-dissolve*.6f:1);
    PoseBossOutline(replicaEdges[j],v,rim);PoseBossOutline(replicaInk[j],v,new Color(.025f,.035f,.05f,rim.a));
   }
   var point=cam.WorldToViewportPoint(origin);int px=Mathf.RoundToInt(point.x*bpW),py=Mathf.RoundToInt(point.y*bpH);float radius=(float)d.bossCloneRadius/50/unit;
   if(activity>.1f||d.hit>0){
    for(int j=0;j<10;j++){
     int yy=(int)(py+(j-4.5f)*radius*.17f),side=j%2==0?-1:1,xx=px+side*(int)(radius*(.6f+.2f*((j*3)%5)/4f)+activity*(4+j%3*3)+dissolve*22);
     if(j%3==(int)(clock*18)%3)BLine(xx,yy,xx+side*(3+j%4),yy,new Color32(105,233,255,(byte)(180*(1-dissolve))));
    }
   }
   if(!forming&&!breaking){
    int y=py-(int)radius-10;BRect(px-27,y-1,54,5,BPInk);BRect(px-26,y,52,3,BPSteel);
    BRect(px-26,y,Mathf.CeilToInt(52f*d.hp/d.max),3,BPIce);BRect(px-26,y+2,Mathf.CeilToInt(52f*d.hp/d.max),1,BPLight);
   }
   if(replicaSoundSerial!=b.serial){replicaSoundSerial=b.serial;replicaBreakPlayed=false;OrbitSfx.Play("boss_replica_form",.5f);}
   if(c.destroyed&&!replicaBreakPlayed){replicaBreakPlayed=true;OrbitSfx.Play("boss_replica_break",.7f);}
  }
 }
}
