using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit {
    public partial class SweepGame {
        // Called only after LateHold has released the visual event. Delayed bolts, shells,
        // harpoons and orbital shots instead register at their actual visual impact helpers.
        void AttackEventLight(SwEvent e,Vector3 at) {
            var end=PxToWorld(e.x2,e.y2);float u=EffectPixel;
            float area=Mathf.Max(u*32,(float)e.v/PxPerUnit+u*16);
            switch(e.kind) {
                case SwEv.Laser:
                    if((e.k&32)!=0)SurfaceFlash(end,area,LightFrost,.85f,.25f);
                    break;
                case SwEv.Beam:
                    AddSurfaceLight(at,end,u*23,e.k==1?new Color(.25f,1,.65f):LightElectric,.65f,.12f);break;
                case SwEv.Ring:
                    if(e.k==4)SurfaceFlash(at,u*42,LightFire,1.2f,.2f);
                    break; // Electric rings use ElectricAreaFx, including awakenings.
                case SwEv.Blast:
                    if (e.tesla != TeslaCast.None && HasTeslaSurface()) break;
                    if (e.cluster != ClusterPart.None && UseClusterSurface(e.clusterAwake)) break; // BurstCluster lights actual hits.
                    if(e.k==3 && OrbShotAt(at))break; // ShotImpact owns the falling projectile's timing.
                    SurfaceFlash(at,area,e.k==5?LightGravity:e.k==6?new Color(.55f,.45f,1):LightFire,1.25f,.25f);break;
                case SwEv.Release: SurfaceFlash(at,u*65,e.k==SweepSim.WhiteWell?LightFrost:LightGravity,1.15f,.3f);break;
                case SwEv.Eclipse: SurfaceFlash(at,area,LightGravity,1.5f,.32f);break;
                case SwEv.Shatter: SurfaceFlash(at,u*28,LightFrost,.8f,.16f);break;
                case SwEv.TrailHit: SurfaceFlash(at,u*22,LightGold,.65f,.12f);break;
                case SwEv.BeamEcho: SurfaceFlash(at,area,LightGold,.85f,.18f);break;
                case SwEv.BeamCurtain: AddSurfaceLight(PxToWorld(0,e.y),PxToWorld(e.v,e.y),u*30,LightGold,1.1f,.3f);break;
                case SwEv.PierceTrace: AddSurfaceLight(at,end,u*23,LightElectric,.9f,.16f);break;
                case SwEv.ReflectedLaser: AddSurfaceLight(at,end,u*25,LightFire,1,.16f,.05f);break;
                case SwEv.LinkedPulse: AddSurfaceLight(at,end,u*23,e.k==0?new Color(.25f,1,.55f):LightFire,.8f,.16f);break;
                case SwEv.ChainBloom: SurfaceFlash(at,u*35,LightFire,.9f,.18f);break;
                case SwEv.HoleCore: AddSurfaceLight(at,end,u*26,LightGravity,.8f,.18f);break;
                case SwEv.WeaponB:
                    if(e.k==2 || e.k==7)break; // Bolt/Rail renderer already handles these.
                    if(e.k==4 || e.k==6){SurfaceFlash(at,u*32,LightFire,.8f,.2f,e.k==6?.65f:0);break;}
                    AddSurfaceLight(at,end,u*26,e.k==5?LightFrost:e.k==3?LightGravity:LightFire,.85f,.18f,e.k==1?.025f:0);break;
                case SwEv.VerticalSweep: AddSurfaceLight(PxToWorld(e.x,e.y-e.v*1.4),PxToWorld(e.x,e.y+e.v*1.4),u*26,LightElectric,.8f,.18f);break;
                case SwEv.OrbAfter: SurfaceFlash(at,area,LightFire,.9f,.2f);break;
                case SwEv.TraitFx:
                    if(e.k==6)SurfaceFlash(at,u*36,LightFrost,.8f,.18f);
                    break;
            }
        }
    }
}
