using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        Vector2Int drillCentre;
        bool SectorRigActive => sim.BossPatternsEnabled && sim.SignatureActive &&
            sim.Boss.kind!=BossPatternKind.StationCore && GatePx(sim.BossRank)!=null;
        static float Ramp(double t,double start,double end) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp((float)start,(float)end,(float)t));
        static float SectorPose(BossPatternState b) =>
            b.phase==1?Ramp(b.t,.23,SweepSim.BossEntrySeconds):
            b.phase!=3?1:1-Ramp(b.t,b.success?.29:1.02,b.success?.91:1.62);
        float Dive(BossPatternState b)
        {
            if(b.phase!=3||b.success)return 0;
            double t=sim.BossImpactAt;
            return (float)Incoming(b)*(1-Ramp(b.t,t+.06,t+.47));
        }
        // Keep the exact same hull, outline, depth and rotation on both handoff frames.
        // Splitting in sprite space keeps the exposed machinery attached to the parent.
        void PoseSectorHull(Junk gate,BossPatternState b)
        {
            var sprite=GatePx(sim.BossRank);
            EnsureBossPlates(sprite);
            float k=SectorPose(b),unit=cam.orthographicSize*2/bpH;
            float age=(float)b.t;
            float charge=b.phase==1?0:Mathf.Clamp01((float)((b.phase==2?b.t:b.signature.resolvedTime)/b.duration));
            float burst=b.phase==3&&b.success?Mathf.Sin(Mathf.Clamp01(age/.48f)*Mathf.PI):0;
            float kick=GentleHazards?0:burst;
            float normal=GateVisHalf*2/unit,angle=(float)gate.rot*Mathf.Rad2Deg;
            float width=164,tilt=0,splitX=0,splitY=0,travel=0;
            float clock=(float)sim.R.t;
            // Resolve the shortest turn once per transition. Crossing 180 degrees as the
            // camera returns must not flip a rotating body to the other side of the orbit.
            float startClock=clock-(b.phase==1 ? age : b.phase==3 ? age : 0);
            float rotationRate=0;
            var pivot=PxToWorld(gate.x,gate.y);
            switch(b.kind) {
                case BossPatternKind.MoonVault:
                    width=198;splitX=MoonLift(b)*13+kick*11;break;
                case BossPatternKind.Sandstorm:
                    travel=Dive(b);width=185+charge*30;tilt=-132+(float)Math.Sin(clock*3)*3;break;
                case BossPatternKind.OreSeam:
                    width=294;splitY=kick*7;
                    if(b.phase==3 && !b.success && !GentleHazards)
                        pivot.y+=unit*14*Ramp(age,.04,.22)*(1-Ramp(age,.22,.72));
                    break;
                case BossPatternKind.GreatSpot:
                    width=193;tilt=-28;splitX=58+charge*12+kick*24;break;
                case BossPatternKind.IceRing:
                    width=169;rotationRate=GentleHazards?6:21;splitY=kick*9;splitX=kick*9;break;
                case BossPatternKind.EngineJump:
                    width=178;tilt=EngineTurn(b)-20;
                    break;
                case BossPatternKind.Thunder: width=193;tilt=6*Mathf.Sin(clock*2);break;
                case BossPatternKind.CometFall: width=164;rotationRate=GentleHazards?-6:-18;break;
                case BossPatternKind.IceFall: width=182;splitY=kick*12;break;
                case BossPatternKind.SolarBurst: width=204;rotationRate=GentleHazards?5:17;break;
                case BossPatternKind.RiftTear: width=213;splitY=46+charge*19;tilt=12*Mathf.Cos(clock*2);break;
            }
            if(travel>0){
                pivot=Vector3.Lerp(pivot,new Vector3(cam.transform.position.x,cam.transform.position.y,0),travel);
                width*=1+travel*(GentleHazards?.35f:1.18f);
            }
            width=Mathf.Lerp(normal,width,k)*(1-.10f*kick);
            float roll=Mathf.LerpAngle(angle,tilt,k)+kick*11;
            if(rotationRate!=0)
                roll=Mathf.LerpAngle(angle,startClock*rotationRate,k)+(clock-startClock)*rotationRate*k;
            var spin=Quaternion.Euler(0,0,roll);
            if(b.kind==BossPatternKind.Sandstorm) {
                // The bit in gate_2 is at (87, 20) from the upper left, not the sprite pivot.
                // Keep that metal under the pointer all the way through the dive.
                float align=b.success?1-Ramp(age,0,.36):k;
                float pixel=width*unit/128f;
                var bit=spin*new Vector3(23,44,0)*pixel;
                // Move the apex, not the centre of the drill, to the glass at contact.
                pivot-=bit*align+spin*new Vector3(20,17,0)*(pixel*travel);
                var centre=cam.WorldToViewportPoint(pivot+bit);
                drillCentre=new Vector2Int(RoundPx(centre.x*bpW),RoundPx(centre.y*bpH));
            }
            if(b.kind==BossPatternKind.EngineJump) {
                // Anchor the two exhausts of gate_6 at the hittable point. The
                // counter stays put as the fuselage turns around its own nozzle.
                float align=b.phase==3 ? 1-Ramp(age,b.success?0:.42,b.success?.39:.91) : k;
                pivot-=spin*new Vector3(41,3,0)*(width*unit/128f*align);
            }
            Color edge=GateOutlineColor(gate);
            float struck=Mathf.Clamp01((float)gate.hit/.14f);
            Color tint=Color.Lerp(Color.white,SignatureColor,k*charge*charge*.34f);
            tint=Color.Lerp(tint,new Color(.49f,1f,.86f),burst*.8f);
            if(b.kind==BossPatternKind.MoonVault && b.phase==3&&!b.success)
                tint=Color.Lerp(tint,new Color(.67f,.87f,1),k);
            float shear=0;
            if(b.kind==BossPatternKind.RiftTear) {
                // The final gate is the same probe as the heliopause, displaced into
                // two planes. Shear the two halves only while the rift is present.
                float seal=0;
                foreach(var end in sim.R.hazards)
                    if(end.sealedUntil>sim.R.t)seal+=Ramp(sim.R.t-end.hitAt,0,.23);
                shear=k*(12+charge*14+(GentleHazards?0:Mathf.Sin(clock*4)*3))*(1-Mathf.Clamp01(seal*.47f));
                tint=Color.Lerp(tint,new Color(.52f,.45f,1),k*(1-.58f*burst));
            }
            var surface=SectorSurface(sprite,b,k,charge,roll);
            for(int i=0;i<4;i++){
                var v=bossPlates[i];v.enabled=true;v.sharedMaterial=surface!=null?surface:bossPlateMaterial;
                v.color=Color.Lerp(tint,new Color(1,.55f,.43f),struck*.55f);
                float a=i%2==0?-1:1,d=i/2==0?-1:1;
                var local=new Vector3(a*(width*.25f+splitX*k)+d*shear,d*(width*.25f+splitY*k),0);
                v.transform.SetPositionAndRotation(pivot+spin*local*unit,spin);
                v.transform.localScale=Vector3.one*(width*unit/(sprite.rect.width/sprite.pixelsPerUnit));
                PoseBossOutline(bossPlateEdges[i],v,edge);
                PoseBossOutline(bossPlateInk[i],v,new Color(0,0,0,edge.a));
            }
        }

        // Tapered exhaust with an incandescent spine, an unsteady sheath and detached cinders.
        void Jet(Vector2Int root,double angle,int width,int length,Color32 ink,int seed)
        {
            if(length<3||width<1)return;
            double dx=Math.Cos(angle),dy=Math.Sin(angle);
            int frame=(int)(sim.R.t*26);
            for(int i=-width;i<=width;i++){
                double u=(double)Math.Abs(i)/width;
                int x=root.x-RoundPx(i*dy),y=root.y+RoundPx(i*dx);
                double l=length*(1-u*.84)*(.65+.35*(Fleck(i+width+seed,frame)%12)/11);
                BLine(x,y,x+RoundPx(dx*l),y+RoundPx(dy*l),FadeInk(ink,.95-u*.48));
                if(u<.59)BLine(x,y,x+RoundPx(dx*l*.58),y+RoundPx(dy*l*.58),u<.24?BPWhite:ReactorGlow);
            }
            for(int i=0;i<14;i++){
                double f=(sim.R.t*1.87+i*.381)%1;
                double d=length*(.35+f),s=(Fleck(i,seed)%31-15)*.07*width*(.66+f);
                int x=root.x+RoundPx(d*dx-s*dy),y=root.y+RoundPx(d*dy+s*dx);
                BLine(x,y,x+RoundPx(6*dx),y+RoundPx(6*dy),FadeInk(ink,1-f),1+i%2);
            }
        }
    }
}
