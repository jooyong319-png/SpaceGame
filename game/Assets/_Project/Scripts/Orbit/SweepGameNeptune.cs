using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        // Two electrodes feed the antenna. Hold the rotation to the actual mount on gate_7.
        void DrawStormMast(Vector2Int c,float k,double power,int frame,FlightHazard first)
        {
            double tilt=Math.Sin(sim.R.t*2)*Math.PI/30;
            Vector2Int At(double x,double y)=>c+new Vector2Int(RoundPx((x*Math.Cos(tilt)-y*Math.Sin(tilt))*k),
                RoundPx((y*Math.Cos(tilt)+x*Math.Sin(tilt))*k));
            var mast=At(17,24);
            int tick=frame/2;
            for(int i=-1;i<=1;i+=2) {
                var p=At(46*i,-2);
                BLine(p.x-6,p.y,p.x+6,p.y,Ion,3);
                ForkArc(p.x,p.y,mast.x,mast.y,tick+i,.36+power*.43,false);
                int n=3+RoundPx(power*6);
                for(int j=0;j<n;j++){
                    var px=At(i*(5+j*5),-5+j*j*.04);
                    BRect(px.x-1,px.y,3,3,j==tick%n?BPWhite:HazardBlue);
                }
            }
            int r=RoundPx((6+power*6)*k);
            BDisc(mast.x,mast.y,r+2,GlassInk);
            BDisc(mast.x,mast.y,r,HazardBlue);BDisc(mast.x,mast.y,r/2,BPWhite);
            if(first==null)return;
            var dest=BPos(first.x,first.y);
            float reach=Ramp(sim.R.t-first.start,0,.2);
            var tip=Vector2Int.RoundToInt(Vector2.Lerp(mast,dest,reach));
            ForkArc(mast.x,mast.y,tip.x,tip.y,tick,.44+.42*power,power>.83);
        }

        void DrawCircuitStorm(SweepRun run,int frame)
        {
            var chain=run.hazards;
            if(chain.Count!=3)return;
            var center=chain[1];
            foreach(var node in chain)if(node.missed && node.sequence==sim.Boss.step+1)center=node;
            if(center.missed)
            {
                DrawLightningContact(center,run.t-center.finish);
                return;
            }
            DrawStormLinks(run,frame);
            foreach(var h in chain)
            {
                var p=BPos(h.x,h.y);
                if(h.Active)
                {
                    double arrival=Formed(run.t-h.start-.2*h.slot,.2);
                    if(arrival<1) {
                        for(int j=0;j<4;j++) {
                            double a=j*Math.PI*.5+h.slot+arrival*.9;
                            int x=p.x+RoundPx(Math.Cos(a)*(25-8*arrival));
                            int y=p.y+RoundPx(Math.Sin(a)*(25-8*arrival));
                            BLine(x,y,x+RoundPx(5*Math.Cos(a)),y+RoundPx(5*Math.Sin(a)),Ion,2);
                        }
                    }
                    bool next=h.CanAim(run.t);
                    if(next)
                    {
                        ChargedJunk(p.x,p.y,GentleHazards?frame/4:frame,h.slot,h.Progress(run.t));
                        TargetFlares(p,19,BPGold);
                    }
                    else BRing(p.x,p.y,15,BPSteel);
                    StormNumber(p.x,p.y+32,h.sequence,next);
                }
                else if(!h.discharged && run.t-h.finish<.56) {
                    ShatterHazard(h,p.x,p.y,run.t-h.finish);
                    MetalSparks(p,1.57,run.t-h.finish,Ion,h.slot+34,14,68);
                }
            }
        }

        static readonly string[] stormDigits={"","010110010010111","111001111100111","111001111001111"};
        void StormNumber(int x,int y,int number,bool current)
        {
            var hue=current?BPGold:BPSteel;
            int side=current?11:9;
            BPlate(x,y,side,hue);
            if(number<1 || number>3)return;
            int unit=current?3:2;
            for(int j=0;j<15;j++)if(stormDigits[number][j]=='1')
                BRect(x+(j%3-1)*unit-1,y+(2-j/3)*unit-1,unit,unit,current?BPWhite:BPLight);
        }

        // The same amber corner cuts always identify a hittable part.
        void TargetFlares(Vector2Int p,int radius,Color32 color)
        {
            int offset=radius+(GentleHazards?2:RoundPx(2+2*Math.Sin(sim.R.t*8)));
            for(int sx=-1;sx<=1;sx+=2)
            for(int sy=-1;sy<=1;sy+=2)
            {
                int x=p.x+sx*offset,y=p.y+sy*offset;
                BLine(x,y,x-8*sx,y,BPInk,5);
                BLine(x,y,x,y-8*sy,BPInk,5);
                BLine(x,y,x-8*sx,y,color,3);
                BLine(x,y,x,y-8*sy,color,3);
                BRect(x-1,y-1,3,3,BPWhite);
                if(GentleHazards)continue;
                double f=sim.R.t*1.6+(sx+sy*2)*.14;f-=Math.Floor(f);
                int a=p.x+sx*RoundPx(radius*(1.56-.76*f)),b=p.y+sy*RoundPx(5+4*f);
                BLine(a,b,a+sx*4,b,color,2);
                BPixel(a,b,BPWhite);
            }
        }

        // Keep the outline stable during the discharge. Each subdivision adds a smaller bend.
        readonly Vector2Int[] strikePath=new Vector2Int[65];
        void LightningPath(Vector2Int a,Vector2Int b,int seed,int segments,int width)
        {
            strikePath[0]=a;
            strikePath[segments]=b;
            for(int step=segments;step>1;step/=2)
            {
                for(int i=step/2;i<segments;i+=step)
                {
                    var p=strikePath[i-step/2];
                    var q=strikePath[i+step/2];
                    int n=Fleck(i,seed);
                    int x=(p.x+q.x)/2 + (n%201-100)*width/100;
                    int y=(p.y+q.y)/2 + ((n/199)%201-100)*width/260;
                    strikePath[i]=new Vector2Int(x,y);
                }
                width=Math.Max(1,width*2/3);
            }
        }

        void TraceLightning(int segments,Color32 color,int thickness,double alpha)
        {
            if(alpha<.01)return;
            var ink=FadeInk(color,alpha);
            for(int i=1;i<=segments;i++)
            {
                var a=strikePath[i-1];
                var b=strikePath[i];
                BLine(a.x,a.y,b.x,b.y,ink,thickness);
            }
        }

        // A short blue-white stroke across the glass, then a dim residual charge at the rim.
        void DrawLightningContact(FlightHazard center,double age)
        {
            if(age>=.32)return;
            int seed=center.conductor.id;
            var strike=BPos(center.x,center.y);
            GlassStrike(strike.x,strike.y,(float)age,(float)(1-age/.32),.82f);
            double flash=Math.Min(1,FlashMul)*(GentleHazards?.25:1);
            double decay=1-age/.32;
            double intensity=Math.Max(0,1-age/.165);
            double edge=decay*decay*flash;
            if(edge>.01)
            {
                double wash=.12*intensity*intensity*flash;
                if(wash>.005)BRect(0,0,bpW,bpH,FadeInk(HazardBlue,wash));
                for(int i=0;i<84;i++)
                {
                    double u=1-i/84.0;
                    var tint=FadeInk(HazardBlue,wash+edge*.42*u*u*u);
                    BRect(i,0,1,bpH,tint);
                    BRect(bpW-1-i,0,1,bpH,tint);
                }
            }
            if(intensity>0)
            {
                int dir=seed%2==0?1:-1;
                var source=BPos(center.x,center.y);
                double power=intensity*(.55+.45*flash);
                for(int i=0;i<3;i+=2)
                {
                    var relay=sim.R.hazards[i];
                    var p=BPos(relay.x,relay.y);
                    LightningPath(source,p,seed+i+33,32,32);
                    TraceLightning(32,HazardBlue,5,power*.8);
                    TraceLightning(32,BPWhite,2,power);
                    var exit=p+new Vector2Int(p.x<source.x?-94:57,-61);
                    LightningPath(p,exit,seed+3+i,16,23);
                    TraceLightning(16,Ion,1,power);
                }
                for(int i=0;i<2;i++)
                {
                    int sign=i==0?-1:1;
                    var end=new Vector2Int(source.x+dir*sign*(i==0?177:116),i==0?-3:bpH+3);
                    ReflectAttack(end,108,power,source);
                    LightningPath(source,end,seed+i,64,i==0?54:40);
                    TraceLightning(64,new Color32(88,106,255,255),15,power*.31);
                    TraceLightning(64,new Color32(97,138,255,255),9,power*.64);
                    TraceLightning(64,Ion,5,power);
                    TraceLightning(64,BPWhite,age<.065?3:1,1.7*power);
                    // Split from points on the actual stroke so the branches stay attached.
                    var first=strikePath[16];
                    var second=strikePath[34];
                    var last=strikePath[48];
                    for(int j=0;j<3;j++)
                    {
                        var origin=j==0?first:j==1?second:last;
                        int splitSide=j==1?-dir:dir;
                        int hash=Fleck(j+i*3,seed);
                        var tip=origin+new Vector2Int(splitSide*(44+hash%88),sign*(57+hash%56));
                        LightningPath(origin,tip,hash,16,22);
                        TraceLightning(16,HazardBlue,3,power*.7);
                        TraceLightning(16,Ion,1,power*1.5);
                        var fork=strikePath[8];
                        LightningPath(fork,fork+new Vector2Int(splitSide*(hash%35-9),sign*57),hash+7,8,10);
                        TraceLightning(8,HazardBlue,1,power);
                    }
                }
            }
            // A few residual sparks crawl along the glass without obscuring the playfield.
            for(int i=0;i<6;i++)
            {
                int hash=Fleck(i,seed+23);
                int x=i%2==0?0:bpW-1;
                int y=75+hash%(bpH-145);
                var start=new Vector2Int(x,y);
                var end=new Vector2Int(x,y+(i%3==0?-1:1)*(65+hash%118));
                LightningPath(start,end,hash,16,24);
                for(int j=1;j<16;j++)
                    strikePath[j].x=x+(x==0?1:-1)*Math.Abs(strikePath[j].x-x);
                TraceLightning(16,HazardBlue,3,decay*.6);
                TraceLightning(16,Ion,1,decay);
            }
        }

        void DrawStormLinks(SweepRun run,int frame)
        {
            var chain=run.hazards;
            if(chain.Count<3)return;
            FlightHazard last=null;
            for(int order=1;order<=3;order++)
            foreach(var h in chain)
            {
                if(h.sequence!=order || !h.Active)continue;
                if(last!=null)
                {
                    var a=BPos(last.x,last.y);
                    var b=BPos(h.x,h.y);
                    int seed=(GentleHazards?0:frame/2)+order*103;
                    ForkArc(a.x,a.y,b.x,b.y,seed,.34+.3*h.Progress(run.t),false);
                    if(!GentleHazards)
                    {
                        var p=Vector2Int.RoundToInt(Vector2.Lerp(a,b,(float)(run.t*1.36%1)));
                        BDisc(p.x,p.y,3,HazardBlue);
                        BDisc(p.x,p.y,1,BPWhite);
                    }
                }
                last=h;
            }
        }

        // Bright core, offset sheath, smaller side branches. Discharge travels down a real link.
        void ForkArc(int x,int y,int ex,int ey,int seed,double amp,bool hot)
        {
            int dx=ex-x,dy=ey-y;
            int segments=Math.Max(4,(Math.Abs(dx)+Math.Abs(dy))/10);
            for(int layer=0;layer<2;layer++)
            {
                int px=x,py=y;
                for(int i=1;i<=segments;i++)
                {
                    int noise=Fleck(i,seed);
                    int lift=i==segments?0:RoundPx(((noise%23)-11)*amp);
                    int a=x+dx*i/segments+(Math.Abs(dy)>Math.Abs(dx)?lift:0);
                    int b=y+dy*i/segments+(Math.Abs(dy)<=Math.Abs(dx)?lift:0);
                    if(layer==0 && noise%5==0)
                    {
                        int u=a+noise%31-15,v=b+noise%27-13;
                        BLine(a,b,u,v,HazardBlue);
                        BLine(u,v,u+noise%17-8,v+noise%21-10,Ion);
                    }
                    BLine(px,py,a,b,layer==0?new Color32(31,104,235,210):hot?BPWhite:Ion,layer==0?(hot?6:3):(hot?2:1));
                    px=a;py=b;
                }
            }
        }

        void ChargedJunk(int x,int y,int frame,int index,double t)
        {
            // A dark gap separates the electric rim from nearby blue salvage.
            for(int i=0;i<16;i++)
            {
                double a=index+i*Math.PI/8,b=a+Math.PI/8;
                int px=x+RoundPx(Math.Cos(a)*14),py=y+RoundPx(Math.Sin(a)*14);
                int ex=x+RoundPx(Math.Cos(b)*14),ey=y+RoundPx(Math.Sin(b)*14);
                BLine(px,py,ex,ey,GlassInk,5);
                BLine(px,py,ex,ey,(i+frame)%8<3?BPWhite:HazardBlue,2);
            }
            for(int i=0;i<5;i++)
            {
                double a=index+i*1.257+frame*.11,b=a+.7;
                int d=14+Fleck(i,index)%4;
                int sx=x+RoundPx(Math.Cos(a)*d),sy=y+RoundPx(Math.Sin(a)*d);
                int ex=x+RoundPx(Math.Cos(b)*(d+6)),ey=y+RoundPx(Math.Sin(b)*(d+6));
                ForkArc(sx,sy,ex,ey,index*55+i+frame/2,.38,t>.8);
            }
        }

    }
}
