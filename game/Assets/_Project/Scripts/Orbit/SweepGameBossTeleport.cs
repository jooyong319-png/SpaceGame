using UnityEngine;
using SalvageRun.Orbit.Sim;
namespace SalvageRun.Orbit {
 public partial class SweepGame {
  Sprite teleportSource;SpriteRenderer teleportBody,teleportEdge,teleportInk;
  int teleportSoundSerial=-1;bool teleportFoldPlayed,teleportSnapPlayed;
  void DrawBossWake(Junk gate,BossPatternState b,bool composite=false){
   var back=new Vector2((float)b.wakeX,(float)b.wakeY);
   float thrust=Mathf.InverseLerp(44,145,back.magnitude);
   if(thrust<.07f)return;
   int z=sim.BossRank;
   float length=thrust*(z==9||z==8?55:z==6?43:26)*(GentleHazards?.55f:1);
   var colour=SignatureInk[z];
   back.Normalize();
   var side=new Vector2(-back.y,back.x);
   var centre=BPos(gate.x,gate.y);
   float radius=GateVisHalf*bpH/(2*cam.orthographicSize);
   if(!composite){bossPatternLayer.enabled=true;System.Array.Clear(bossPixels,0,bossPixels.Length);}
   int jets=z==6||z==1?2:z==8||z==9?5:3;
   for(int i=0;i<jets;i++){
    float spread=i/(jets-1f)-.5f;
    float trail=length*(1.1f-Mathf.Abs(spread)*.69f);
    if(!GentleHazards)trail*=1+.1f*Mathf.Sin(i*4+(float)sim.R.t*25);
    var at=(Vector2)centre+radius*(back*.78f+side*spread*.68f);
    var start=Vector2Int.RoundToInt(at);
    var end=Vector2Int.RoundToInt(at+back*trail);
    var core=Vector2Int.RoundToInt(at+back*(trail*.42f));
    BLine(start.x,start.y,end.x,end.y,FadeInk(colour,.48+thrust*.28),jets>3?1:2);
    BLine(start.x,start.y,core.x,core.y,Color32.Lerp(colour,BPWhite,.66f),1);
   }
   if(!composite)UploadPatternOverlay();
  }
  bool TeleportRigActive => sim.BossPatternsEnabled&&!sim.R.over&&sim.GateJunk!=null&&
   (sim.OrbitWarpVisible || sim.Boss.kind==BossPatternKind.Teleport&&(sim.Boss.phase==1||sim.Boss.phase==2&&sim.Boss.t<.7));
  void HideBossTeleport(){if(teleportBody!=null)teleportBody.enabled=false;if(teleportEdge!=null)teleportEdge.enabled=false;if(teleportInk!=null)teleportInk.enabled=false;}
  void EnsureBossTeleport(){
   var s=GatePx(sim.BossRank);if(s==null||s==teleportSource)return;teleportSource=s;
   if(teleportBody==null)teleportBody=Make(s,Vector3.zero,1,Color.white,180);else teleportBody.sprite=s;
   var edge=Resources.Load<Sprite>("gate_ol/gate_"+Mathf.Clamp(sim.BossRank,0,10)+"_olw");
   var ink=Resources.Load<Sprite>("gate_ol/gate_"+Mathf.Clamp(sim.BossRank,0,10)+"_olk");
   if(teleportEdge==null&&edge!=null)teleportEdge=Make(edge,Vector3.zero,1,Color.white,178);else if(teleportEdge!=null)teleportEdge.sprite=edge;
   if(teleportInk==null&&ink!=null)teleportInk=Make(ink,Vector3.zero,1,Color.black,179);else if(teleportInk!=null)teleportInk.sprite=ink;
  }
  void DrawBossTeleport(Junk g,BossPatternState b){
   EnsureBossTeleport();if(teleportSource==null)return;
   bool transit=sim.OrbitWarpVisible;
   float t=transit?(float)sim.OrbitWarpTime:(float)b.t;
   bool priming=transit?t<0:b.phase==1;
   if(transit && priming)t+=(float)SweepSim.BossEntrySeconds;
   float unit=cam.orthographicSize*2/bpH,arrival=t-(float)SweepSim.BossTeleportAt;
   bool arriving=!priming&&arrival>=0;
   if(transit&&!arriving){
    // Light the landing point before the hull folds. Keep the centre open for the shot.
    var dst=BPos(b.orbitWarp.x,b.orbitWarp.y);
    float u=Mathf.InverseLerp(-.36f,(float)SweepSim.BossTeleportAt,(float)sim.OrbitWarpTime);
    for(int j=0;j<8;j++){
     float a=j*Mathf.PI/4+u*.65f;
     var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
     var p=dst+Vector2Int.RoundToInt(dir*(GateVisHalf/unit*(.92f-.7f*u)));
     var tail=p+Vector2Int.RoundToInt(dir*(5+u*7));
     BLine(p.x,p.y,tail.x,tail.y,new Color32(67,212,255,(byte)(110+145*u)),2);
     BRect(p.x-1,p.y-1,2,2,BPWhite);
    }
   }
   float scale=GateVisHalf*2/(teleportSource.rect.width/teleportSource.pixelsPerUnit),squeeze=1,energy=0;
   if(priming){energy=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.8f,1.2f,t));squeeze=1-.06f*energy;}
   else if(!arriving){float p=Mathf.Clamp01(t/.16f);squeeze=Mathf.Lerp(.94f,.04f,p*p);energy=1;if(t>=.16f)squeeze=0;}
   else {energy=1-Mathf.Clamp01(arrival/.24f);squeeze=arrival<.10f?Mathf.Lerp(.25f,1.08f,1-Mathf.Pow(1-Mathf.Clamp01(arrival/.10f),3)):Mathf.Lerp(1.08f,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.10f,.24f,arrival)));}
   if(squeeze>.02f){
    teleportBody.enabled=true;teleportBody.transform.SetPositionAndRotation(PxToWorld(g.x,g.y),Quaternion.Euler(0,0,(float)g.rot*Mathf.Rad2Deg));
    teleportBody.transform.localScale=Vector3.one*scale*squeeze;teleportBody.color=Color.Lerp(Color.white,new Color(.62f,1f,1f),energy*.38f);
    var warp=HullSurface(teleportSource,HullEffect.Teleport,energy,energy,arriving?1:0);
    if(warp!=null)teleportBody.sharedMaterial=warp;
    PoseBossOutline(teleportEdge,teleportBody,Color.Lerp(GateOutlineColor(g),new Color(.34f,.91f,1f),energy));PoseBossOutline(teleportInk,teleportBody,new Color(.025f,.035f,.05f));
   }
   if(priming?t>.94f:!arriving||arrival<.18f){
    var p=BPos(g.x,g.y);float radius=GateVisHalf/unit,u=arriving?Mathf.Clamp01(arrival/.18f):priming?Mathf.Clamp01((t-.94f)/.26f):Mathf.Clamp01(t/.16f);
    for(int j=0;j<10;j++){
     float a=j*Mathf.PI/5+.16f,dist=arriving?radius*(.35f+u*.95f):radius*(1.18f-u*.7f);
     int x=p.x+Mathf.RoundToInt(Mathf.Cos(a)*dist),y=p.y+Mathf.RoundToInt(Mathf.Sin(a)*dist),len=arriving?2+Mathf.RoundToInt((1-u)*7):3;
     BLine(x,y,x+Mathf.RoundToInt(Mathf.Cos(a)*len),y+Mathf.RoundToInt(Mathf.Sin(a)*len),new Color32(117,234,255,(byte)(arriving?200*(1-u):145)));
    }
   }
   if(teleportSoundSerial!=b.serial){teleportSoundSerial=b.serial;teleportFoldPlayed=teleportSnapPlayed=false;}
   if(!priming&&!teleportFoldPlayed){teleportFoldPlayed=true;OrbitSfx.Play("boss_teleport_fold",.5f);}
   if(arriving&&!teleportSnapPlayed){teleportSnapPlayed=true;OrbitSfx.Play("boss_teleport_snap",.55f);}
  }
 }
}
