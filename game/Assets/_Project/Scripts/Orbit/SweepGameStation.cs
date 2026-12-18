using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        static readonly Color32 ReactorHeat=new Color32(254,95,22,255);
        static readonly Color32 ReactorAsh=new Color32(74,34,39,255);
        static readonly Color32 ReactorGlow=new Color32(255,241,168,255);
        bool StationRigActive => sim.BossPatternsEnabled && sim.SignatureActive &&
            sim.Boss.kind==BossPatternKind.StationCore && GatePx(sim.BossRank)!=null;
        const float StationLaserTravel=.19f;
        Material stationThermal;
        static readonly int StationRectId=Shader.PropertyToID("_StationRect");
        static readonly int ThermalId=Shader.PropertyToID("_Thermal");
        static readonly int ResponseId=Shader.PropertyToID("_Response");
        static readonly int EarthLightId=Shader.PropertyToID("_EarthLight");

        // The closed station and its four moving plates share the original sprite coordinates.
        Material StationSurface(Sprite sprite,Vector3 pivot,Quaternion spin,Vector4 thermal=default,Vector4 response=default)
        {
            if(stationThermal==null)stationThermal=LoadSurface("vfx/StationThermal");
            if(stationThermal==null)return null;
            var r=sprite.rect;
            var light=Quaternion.Inverse(spin)*(-pivot/Mathf.Max(1,pivot.magnitude));
            stationThermal.SetVector(EarthLightId,light);
            stationThermal.SetVector(StationRectId,new Vector4(r.x,r.y,r.width,r.height));
            stationThermal.SetVector(ThermalId,thermal);
            stationThermal.SetVector(ResponseId,response);
            return stationThermal;
        }

        int ventSoundSerial=-1,ventBeat;
        BossPatternState ventBoss;

        // Four pieces of the original ring travel on mechanical guides around one fixed aim point.
        void DrawStation(Junk gate,BossPatternState b,Vector2Int center)
        {
            var sprite=GatePx(sim.BossRank);
            EnsureBossPlates(sprite);
            float now=(float)b.t;
            bool release=b.phase==3, broken=release && b.success;
            float age=release?now:0;
            float enter=b.phase==1?Mathf.Clamp01(now/(float)SweepSim.BossEntrySeconds):1;
            float open=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.96f,enter));
            float contact=(float)sim.BossImpactAt;
            float shut=release?Mathf.SmoothStep(0,1,Mathf.InverseLerp(
                broken?.39f:contact+.14f,broken?.95f:contact+.56f,age)):0;
            open*=1-shut;
            float time=b.phase==1?0:release?(broken?(float)b.signature.resolvedTime:(float)b.duration+age):now;
            float power=Mathf.Clamp01(time/(float)b.duration);
            float struck=release?0:Mathf.Clamp01((float)b.targets[0].hit/.19f);
            float zoom=GateVisHalf*2,unit=cam.orthographicSize*2/bpH;
            float pop=broken?Mathf.Sin(Mathf.Clamp01(age/.56f)*Mathf.PI):0;
            float size=Mathf.Lerp(zoom,unit*149,open);
            float spread=open*(20+power*3+struck*3+pop*(GentleHazards?4:13));
            if(release && !broken && !GentleHazards) {
                float recoil=Mathf.InverseLerp(contact-.19f,contact-.10f,age)*(1-Mathf.InverseLerp(contact-.10f,contact+.18f,age));
                size-=unit*12*recoil;
                spread-=4*recoil;
            }
            float angle=(float)gate.rot*Mathf.Rad2Deg;
            var pivot=PxToWorld(gate.x,gate.y);
            var spin=Quaternion.Euler(0,0,angle);
            if(!GentleHazards) {
                float tick=Mathf.Floor(time*23);
                float jitter=power*power*open*1.6f;
                pivot+=new Vector3(Mathf.Round(Mathf.Cos(tick*5.6f)*jitter),Mathf.Round(Mathf.Sin(tick*3.7f)*jitter),0)*unit;
            }
            // Follow the coil sound and the actual muzzle ignition, including hit stop.
            float cycles=time*(.78f+time*.11f);
            float ignition=age-(contact-StationLaserTravel);
            float discharge=release&&!broken?Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.36f,0,ignition)):0;
            float cool=broken?Mathf.Clamp01(age/.42f):Mathf.InverseLerp(.025f,.75f,ignition);
            float hit=Mathf.Max(struck*.6f,Mathf.Clamp01((float)gate.hit/.12f));
            var thermal=new Vector4(power,open,cycles,discharge);
            var response=new Vector4(cool,hit,GentleHazards?0:Mathf.Clamp01(FlashMul),broken?1:0);
            var surface=StationSurface(sprite,pivot,spin,thermal,response);
            Color edge=GateOutlineColor(gate);
            for(int i=0;i<4;i++) {
                var plate=bossPlates[i];plate.enabled=true;
                plate.sharedMaterial=surface!=null?surface:bossPlateMaterial;
                var dir=new Vector3(i%2==0?-1:1,i/2==0?-1:1,0);
                plate.transform.SetPositionAndRotation(pivot+spin*dir*(size*.25f+spread*unit),spin);
                plate.transform.localScale=Vector3.one*size/(sprite.rect.width/sprite.pixelsPerUnit);
                plate.color=Color.white;
                PoseBossOutline(bossPlateEdges[i],plate,edge);
                PoseBossOutline(bossPlateInk[i],plate,new Color(0,0,0,edge.a));
            }

            if(ventBoss!=b || ventSoundSerial!=b.serial) {
                ventBoss=b;ventSoundSerial=b.serial;ventBeat=0;
            }
            if(enter>.46f && ventBeat==0){OrbitSfx.PlayPitch("boss_lock",.64f,.78f);ventBeat=1;}
            if(!release && b.phase==2) {
                int beat=2+(int)cycles;
                if(beat>ventBeat) {
                    ventBeat=beat;
                    OrbitSfx.PlayPitch("boss_coil",.33f+power*.19f,.8f+power*.64f);
                }
            }
            if(open>.05f) {
                for(int j=0;j<4;j++) {
                    float a=angle*Mathf.Deg2Rad+j*Mathf.PI*.5f;
                    StationGuide(center,a,open,spread,time,broken,age);
                }
            }
            if(!release && open>.1f) {
                DrawReactor(center,open,time,power,b.step,struck);
            } else if(broken) {
                CoreBurst(center.x,center.y,age,43);
                if(ventBeat>=0){ventBeat=-1;if(!GentleHazards)hitStop=Mathf.Max(hitStop,.045f);}
                for(int j=0;j<4;j++) {
                    float lag=.065f+j*.077f;
                    float a=angle*Mathf.Deg2Rad+j*Mathf.PI*.5f+Mathf.PI*.25f;
                    int x=center.x+RoundPx(Math.Cos(a)*(53+spread));
                    int y=center.y+RoundPx(Math.Sin(a)*(53+spread));
                    CoreBurst(x,y,age-lag,22);
                    if(age>lag && age<lag+.22f) {
                        int length=RoundPx(14*(1-(age-lag)/.22f));
                        BLine(x-length,y,x+length,y,ReactorGlow,2);
                    }
                    if(age>lag && ventBeat==-1-j) {
                        ventBeat--;
                        OrbitSfx.PlayPitch("boss_scrap_burst",.38f,1.12f-.09f*j);
                    }
                }
            } else if(release) {
                if(open>.1f)DrawReactor(center,open,time,1,b.step,0);
                DrawStationLaser(center,b,age);
            }
        }

        void StationGuide(Vector2Int c,float angle,float open,float spread,float time,bool broken,float age)
        {
            float dx=Mathf.Cos(angle),dy=Mathf.Sin(angle);
            Vector2Int Pos(float along,float off)=>new Vector2Int(c.x+RoundPx(dx*along-dy*off),c.y+RoundPx(dy*along+dx*off));
            void Line(float a,float b,float h,float k,Color32 ink,int width) {
                var u=Pos(a,b);var v=Pos(h,k);BLine(u.x,u.y,v.x,v.y,FadeInk(ink,open),width);
            }
            float end=53+spread;
            float span=spread+3;
            // Two dark rails bridge each opened joint. Hot, moving coils feed the central chamber.
            for(int k=0;k<2;k++) {
                float d=end-7+k*14;
                Line(d,-span,d,span,BPInk,7);
                Line(d,-span,d,span,Alloy,4);
                Line(d+1,-span,d+1,span,BPSteel,2);
                for(int i=-1;i<=1;i+=2)Line(d,i*(span-6),d,i*span,Carbon,6);
            }
            float root=(broken?34:17)*open;
            Line(root,0,end+4,0,BPInk,14);
            Line(root,0,end,0,BPSteel,10);
            Line(root,-3,end,-3,Alloy,2);
            Line(root,0,end,0,ReactorAsh,5);
            float travel=(time*1.74f)%1;
            if(!broken)Line(root,0,end-1,0,ReactorHeat,3);
            for(int j=0;j<3;j++){
                float d=broken?root+age*205:end-((travel+j)/3)*(end-root);
                if(d<end-2)Line(d,-3,d,3,broken?BPWhite:BPGold,3);
                if(broken)break;
            }
        }

        void DrawReactor(Vector2Int c,float open,float time,float power,int hits,float struck)
        {
            int x=c.x,y=c.y;
            int r=RoundPx(open*(32+power*3-struck*3));
            if(r<3)return;
            // A recessed furnace with an iron rim and six separated ceramic heat shields.
            BDisc(x,y,r+3,BPInk);BDisc(x,y,r,ReactorAsh);
            int inner=RoundPx(r*.72);
            float phase=time*(GentleHazards?-.3f:-1.25f);
            for(int i=0;i<6;i++){
                // Each hit knocks out a facing pair. A cooling gap is visible
                // even while the shot itself covers the fracture at the centre.
                bool failed=i%3<hits;
                double a=phase+i*Math.PI/3;
                int radius=r+(failed?RoundPx(3+struck*4):0);
                for(int j=0;j<=18;j++) {
                    double t=a+j*.046;
                    double dx=Math.Cos(t),dy=Math.Sin(t);
                    int u=x+RoundPx(dx*radius),v=y+RoundPx(dy*radius);
                    int d=inner+(j==0 || j==18?3:0)+(failed?3:0);
                    BLine(u,v,x+RoundPx(dx*d),y+RoundPx(dy*d),j%6==0?Carbon:failed?ReactorAsh:BPSteel,2);
                    BRect(u-1,v-1,2,2,failed?Rust:dy>.1?BPLight:Alloy);
                    BRect(x+RoundPx(dx*(inner+1)),y+RoundPx(dy*(inner+1)),2,2,failed?Carbon:ReactorHeat);
                    if(!failed && j>5 && j<12)
                        BRect(x+RoundPx(dx*(radius-3)),y+RoundPx(dy*(radius-3)),2,2,BPGold);
                    if(failed && i%3==hits-1 && j==8 && struck>0 && !GentleHazards)
                        MetalSparks(new Vector2Int(u,v),t,(1-struck)*.34,ReactorHeat,11+i,9,49);
                }
            }
            if(inner<2)return;
            int tick=(int)(time*12);
            double beat=Math.Sin(time*(7+time*1.12))*.07;
            for(int j=-inner;j<=inner;j++)for(int i=-inner;i<=inner;i++){
                int sq=i*i+j*j;
                if(sq>inner*inner)continue;
                int n=Fleck((i+50)/3,(j+50)/3);
                double v=1.0-sq/(double)(inner*inner)+beat+power*.19+struck*.55;
                v+=(n%11)*.017+(Fleck(n,tick/2)%7)*.029;
                var shade=v<.24?ReactorAsh:v<.51?Rust:v<.72?ReactorHeat:v<1.03?BPGold:v<1.21?ReactorGlow:BPWhite;
                BPixel(x+i,y+j,shade);
            }
            // Fractures persist between hits so looking at the core is enough to read the damage.
            for(int i=0;i<hits;i++) {
                int px=x,py=y;
                for(int j=1;j<=6;j++) {
                    double a=i*2.76+.49+Math.Sin(j*48.3+i)*.36;
                    int u=x+RoundPx(Math.Cos(a)*j*r/6),v=y+RoundPx(Math.Sin(a)*j*r/6);
                    BLine(px,py,u,v,ReactorAsh,3);BLine(px+1,py,u+1,v,ReactorHeat);
                    if(j==4)BLine(u,v,u+5,v-5,ReactorAsh,2);
                    px=u;py=v;
                }
            }
            if(struck>0)Shards(x,y,(1-struck)*.19,BPGold,28);
            if(GentleHazards)return;
            for(int i=0;i<38;i++) {
                double t=(time*(.78+power*.6)+i*.618)%1;
                double a=i*2.39996+t*.31;
                double d=r+(1-t)*(58+Fleck(i)%78);
                double len=3+10*t;
                int u=x+RoundPx(Math.Cos(a)*d),v=y+RoundPx(Math.Sin(a)*d);
                BLine(u,v,u+RoundPx(Math.Cos(a)*len),v+RoundPx(Math.Sin(a)*len),FadeInk(ReactorHeat,t*.9),1+i%2);
                BPixel(u,v,ReactorGlow);
            }
        }

        void CoreBurst(int x,int y,float age,int size)
        {
            if(age<0 || age>.58f)return;
            float u=age/.58f;
            for(int j=0;j<10;j++) {
                double a=j*2.4+x*.91;
                double d=size*(.08+u*.84)*(.68+Fleck(j,x)%8*.14);
                int px=x+RoundPx(Math.Cos(a)*d),py=y+RoundPx(Math.Sin(a)*d+u*11);
                int r=Math.Max(1,RoundPx((1-u)*size*(.26+.08*(j%4))));
                for(int row=-r;row<=r;row++) {
                    int w=RoundPx(Math.Sqrt(r*r-row*row));
                    int a0=Fleck((row+100)/3,j)%4, a1=Fleck(j,(row+100)/2)%4;
                    BRect(px-w-a0-1,py+row,2*w+a0+a1+2,1,FadeInk(Carbon,1-u));
                    if(w<2)continue;
                    BRect(px-w-a0,py+row,2*w+a0+a1,1,FadeInk(u<.35?ReactorHeat:Rust,1-u));
                    int m=RoundPx(w*(1-u*2.6))-a1;
                    if(m>0)BRect(px-m-a0,py+row,m*2+a0,1,u<.19?BPWhite:BPGold);
                }
            }
            Shards(x,y,age,ReactorGlow,size);
        }

        // The camera looks along the firing axis. Offset the strike on the glass so
        // both the hot muzzle and the approaching beam remain legible in projection.
        Vector2Int StationGlassPoint(BossPatternState b)
        {
            int side=(b.serial&2)==0?1:-1;
            return new Vector2Int(bpW/2+side*158,bpH/2-99);
        }

        void DrawStationLaser(Vector2Int c,BossPatternState b,float age)
        {
            float contact=(float)sim.BossImpactAt;
            const float travel=StationLaserTravel;
            float since=age-contact;
            if(since>.4f)return;
            float ignition=since+travel;
            if(ignition>=0 && ventBeat>=0) {
                ventBeat=-1;
                OrbitSfx.PlayPitch("station_laser",.91f,1);
            }
            float pulse=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.40f,since));
            float flash=GentleHazards?.35f:FlashMul;
            float pre=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.32f,0,ignition));
            // A short horizontal glint on the lens precedes the discharge.
            float glint=pre*(1-Mathf.InverseLerp(.03f,.23f,ignition));
            int width=RoundPx(glint*(GentleHazards?49:126));
            for(int i=-width;i<=width;i++) {
                float k=1-Mathf.Abs(i)/(width+1f);
                BBlend(c.x+i,c.y,FadeInk(ReactorGlow,k*glint*flash));
                if(k>.48f) {
                    BBlend(c.x+i,c.y+1,FadeInk(ReactorHeat,k*glint*flash));
                    BBlend(c.x+i,c.y-1,FadeInk(ReactorHeat,k*glint*flash));
                }
            }
            if(ignition<0)return;

            Vector2Int hit=StationGlassPoint(b);
            Vector2 axis=new Vector2(hit.x-c.x,hit.y-c.y);
            float distance=axis.magnitude;
            Vector2 u=axis/distance,v=new Vector2(-u.y,u.x);
            float depth=Mathf.Clamp01(ignition/travel);
            float reach=depth*(.5f+.5f*depth);
            float thickness=(.58f+.42f*depth)*pulse;
            if(!GentleHazards)thickness*=1+.046f*Mathf.Sin(ignition*54);
            // Vary width along the beam, never the size of a pixel.
            Vector2Int Ray(float along,float across) => new Vector2Int(
                c.x+RoundPx(u.x*along+v.x*across),c.y+RoundPx(u.y*along+v.y*across));
            float length=distance*reach;
            ReflectAttack(Ray(length,0),70,1.24*pulse,c);
            int frame=(int)(ignition*24);
            for(int layer=0;layer<6;layer++) {
                float size=layer==0?2.22f:layer==1?1.67f:layer==2?1.26f:layer==3?1:layer==4?.76f:.52f;
                Color32 colour=layer==0?FadeInk(BPHot,.09*flash):layer==1?FadeInk(ReactorHeat,.23*flash):
                    layer==2?new Color32(241,49,21,236):layer==3?ReactorHeat:layer==4?BPGold:BPWhite;
                colour=SignalFade(colour,Mathf.Min(1,pulse*2));
                for(int j=0;j<=Mathf.CeilToInt(length);j++) {
                    float along=Mathf.Min(j,length);
                    float f=along/distance;
                    float end=Mathf.Clamp01((length-along)/(layer<2?33:14));
                    float r=(8+16*f)*thickness*(.25f+.75f*end);
                    float ripple=layer<4?(Fleck(j/6,frame)%6-2)*(layer<2?1.4f:.38f):0;
                    float radius=Mathf.Max(0,r*size+ripple*thickness);
                    var l=Ray(along,-radius);var h=Ray(along,radius);
                    BLine(l.x,l.y,h.x,h.y,layer<2?SignalFade(colour,end):colour,2);
                }
            }
            // Long bright filaments run from the narrow emitter toward the cockpit.
            for(int i=0;i<29;i++) {
                float q=(i*.618034f+ignition*(2.5f+.36f*(i%4)))%1;
                if(q>reach)continue;
                float offset=(i%2==0?-1:1)*(1.18f+(Fleck(i)%17)*.055f);
                float tail=Mathf.Max(0,q-.10f-.045f*(i%4));
                var tip=Ray(q*distance,offset*(8+16*q)*thickness);
                var end=Ray(tail*distance,offset*(8+16*tail)*thickness);
                BLine(end.x,end.y,tip.x,tip.y,SignalFade(i%3==0?BPWhite:BPGold,.87f*pulse),1+i%2);
            }
        }

        void DrawStationScorch(Vector2Int hit,float age,float fade)
        {
            // The white-hot point stays pinned to the same crack, even during hit stop.
            float heat=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.11f,.48f,age));
            float kick=Mathf.Max(0,1-age/.15f)*(GentleHazards?.18f:FlashMul);
            int x=hit.x,y=hit.y;
            if(heat>0) {
                // A fractured, tapered highlight stays on the glass and never expands into a disc.
                int bright=RoundPx(heat*(21+kick*9));
                for(int j=-bright;j<=bright;j++) {
                    float w=1-Mathf.Abs(j)/(bright+1f);
                    int half=RoundPx(w*w*bright*1.35f);
                    int left=half+Fleck(j+85)%10,right=half+Fleck(j+44)%10;
                    BRect(x-left,y+j,left+right,1,FadeInk(ReactorHeat,heat));
                    BRect(x-half,y+j,half*2,1,FadeInk(BPWhite,heat));
                }
                for(int i=0;i<14;i++){
                    float angle=i*2.39996f;
                    float dx=Mathf.Cos(angle),dy=Mathf.Sin(angle);
                    float size=(20+Fleck(i,3)%46)*(heat*.76f+kick*.92f);
                    if(i==0 || i==4)size*=1.45f;
                    for(int j=0;j<3;j++) {
                        int length=RoundPx(size*(1-j*.22f));
                        BLine(x,y,x+RoundPx(dx*length),y+RoundPx(dy*length),
                            FadeInk(j==0?ReactorHeat:j==1?ReactorGlow:BPWhite,heat),1+j*2);
                    }
                }
                int gleam=RoundPx(heat*(59+kick*84));
                BLine(x-gleam,y,x+gleam,y,FadeInk(ReactorGlow,heat*FlashMul),2);
            }
            for(int i=0;i<67;i++) {
                float elapsed=age-(i%5)*.039f;
                if(elapsed<0 || elapsed>.41f)continue;
                float p=elapsed/.41f;
                float dr=GentleHazards?.45f:1;
                float d=(40+Fleck(i,54)%25+(2-p)*p*(36+Fleck(i)%136))*dr;
                float a=i*2.39996f;
                float dx=Mathf.Cos(a),dy=Mathf.Sin(a)*.77f;
                int px=x+RoundPx(dx*d),py=y+RoundPx(dy*d-57*p*p);
                float len=(1-p)*(7+Fleck(i,3)%20)*dr;
                BLine(px,py,px-RoundPx(dx*len),py-RoundPx(dy*len),
                    SignalFade(i%3==1?ReactorHeat:BPGold,fade*(1-p)),1+i%3);
                BRect(px,py,2,2,SignalFade(BPWhite,fade));
            }
        }
    }
}
