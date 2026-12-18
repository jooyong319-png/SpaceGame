using UnityEngine;
using SalvageRun.Orbit.Sim;
namespace SalvageRun.Orbit {
 public partial class SweepGame {
  Sprite teleportSource;SpriteRenderer teleportBody,teleportEdge,teleportInk;
  int teleportSoundSerial=-1;bool teleportFoldPlayed,teleportSnapPlayed;
  bool TeleportRigActive => sim.BossPatternsEnabled&&!sim.R.over&&sim.GateJunk!=null&&sim.Boss.kind==BossPatternKind.Teleport&&(sim.Boss.phase==1||sim.Boss.phase==2&&sim.Boss.t<.7);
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
   float t=(float)b.t,unit=cam.orthographicSize*2/bpH,arrival=t-(float)SweepSim.BossTeleportAt;
   bool arriving=b.phase==2&&arrival>=0;
   float scale=GateVisHalf*2/(teleportSource.rect.width/teleportSource.pixelsPerUnit),squeeze=1,energy=0;
   if(b.phase==1){energy=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.8f,1.2f,t));squeeze=1-.06f*energy;}
   else if(!arriving){float p=Mathf.Clamp01(t/.16f);squeeze=Mathf.Lerp(.94f,.04f,p*p);energy=1;if(t>=.16f)squeeze=0;}
   else {energy=1-Mathf.Clamp01(arrival/.24f);squeeze=arrival<.10f?Mathf.Lerp(.25f,1.08f,1-Mathf.Pow(1-Mathf.Clamp01(arrival/.10f),3)):Mathf.Lerp(1.08f,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.10f,.24f,arrival)));}
   if(squeeze>.02f){
    teleportBody.enabled=true;teleportBody.transform.SetPositionAndRotation(PxToWorld(g.x,g.y),Quaternion.Euler(0,0,(float)g.rot*Mathf.Rad2Deg));
    teleportBody.transform.localScale=Vector3.one*scale*squeeze;teleportBody.color=Color.Lerp(Color.white,new Color(.62f,1f,1f),energy*.38f);
    var warp=HullSurface(teleportSource,HullEffect.Teleport,energy,energy,arriving?1:0);
    if(warp!=null)teleportBody.sharedMaterial=warp;
    PoseBossOutline(teleportEdge,teleportBody,Color.Lerp(GateOutlineColor(g),new Color(.34f,.91f,1f),energy));PoseBossOutline(teleportInk,teleportBody,new Color(.025f,.035f,.05f));
   }
   if(b.phase==1&&t>.94f||b.phase==2&&(!arriving||arrival<.18f)){
    var p=BPos(g.x,g.y);float radius=GateVisHalf/unit,u=arriving?Mathf.Clamp01(arrival/.18f):b.phase==1?Mathf.Clamp01((t-.94f)/.26f):Mathf.Clamp01(t/.16f);
    for(int j=0;j<10;j++){
     float a=j*Mathf.PI/5+.16f,dist=arriving?radius*(.35f+u*.95f):radius*(1.18f-u*.7f);
     int x=p.x+Mathf.RoundToInt(Mathf.Cos(a)*dist),y=p.y+Mathf.RoundToInt(Mathf.Sin(a)*dist),len=arriving?2+Mathf.RoundToInt((1-u)*7):3;
     BLine(x,y,x+Mathf.RoundToInt(Mathf.Cos(a)*len),y+Mathf.RoundToInt(Mathf.Sin(a)*len),new Color32(117,234,255,(byte)(arriving?200*(1-u):145)));
    }
   }
   if(teleportSoundSerial!=b.serial){teleportSoundSerial=b.serial;teleportFoldPlayed=teleportSnapPlayed=false;}
   if(b.phase==2&&!teleportFoldPlayed){teleportFoldPlayed=true;OrbitSfx.Play("boss_teleport_fold",.5f);}
   if(arriving&&!teleportSnapPlayed){teleportSnapPlayed=true;OrbitSfx.Play("boss_teleport_snap",.55f);}
  }
 }
}
