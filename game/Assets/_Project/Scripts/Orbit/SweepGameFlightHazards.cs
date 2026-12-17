using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        static readonly Color32 HazardOrange = new Color32(255,157,57,255);
        static readonly Color32 HazardIce = new Color32(125,241,255,255);
        static readonly Color32 HazardVoid = new Color32(193,121,255,255);
        static readonly Color32 HazardBlue = new Color32(62,163,255,255);
        static readonly Color32 Ion = new Color32(152,244,255,255);
        static readonly Color32 SolarGold = new Color32(255,222,85,255);
        static readonly Color32 Ember = new Color32(255,77,31,255);
        static readonly Color32 VioletInk = new Color32(39,18,79,255);
        static readonly Color32 GlassInk = new Color32(16,43,84,255);

        static Color32 HazardColor(HazardKind kind)
        {
            switch (kind)
            {
                case HazardKind.Lightning: return HazardBlue;
                case HazardKind.Ice: return HazardIce;
                case HazardKind.Solar: return SolarGold;
                case HazardKind.Rift: return HazardVoid;
                default: return HazardOrange;
            }
        }

        static Color32 FadeInk(Color32 color,double strength)
        {
            color.a=(byte)(255*Math.Max(0,Math.Min(1,strength)));
            return color;
        }
        // Hash local coordinates and held frames only, without advancing gameplay or scene randomness.
        static int Fleck(int n,int seed=0)
        {
            unchecked {
                uint h=(uint)n*374761393u+(uint)seed*668265263u;
                h=(h^(h>>13))*1274126177u;
                return (int)((h^(h>>16))&0xffff);
            }
        }
        static int RoundPx(double x) => (int)Math.Round(x);
        bool GentleHazards => hud!=null && hud.reduceMotion;

        // Animate around the existing aim point. Input and the damage clock never wait for rendering.
        double Formed(double elapsed,double duration)
        {
            if(GentleHazards)return 1;
            double u=Math.Max(0,Math.Min(1,elapsed/duration));
            return u*u*(3-2*u);
        }

        // Use the existing pixel overlay, never scale a low-resolution explosion.
        void DrawFlightHazards(SweepRun run)
        {
            DrawSectorEmitter(sim.Boss,BPos(sim.GateJunk.x,sim.GateJunk.y));
            int frame=(int)(run.t*15);
            bool impact=false;
            var first=run.hazards[0];
            if(first.kind==HazardKind.Lightning)
            {
                DrawCircuitStorm(run,frame);
                return;
            }
            if(first.kind==HazardKind.Ice)IceDamageRim(run.t-run.hazardHitAt,run.hazardLoss);
            if(first.kind==HazardKind.Rift) {
                DrawFault(run,frame);
                DrawSealTransfer(run);
            }
            foreach(var h in run.hazards)
            {
                var p=BPos(h.x,h.y);
                double t=h.Progress(run.t),age=run.t-h.finish;
                int x=p.x,y=p.y,r=h.Radius(run.t);
                if(h.IceIncoming(run.t) && (h.Active || h.missed))
                {
                    DrawIncomingIce(h,x,y,run.t);
                    continue;
                }
                if(!h.Active)
                {
                    if(h.missed && !impact)
                    {
                        DrawHazardImpact(h,x,y,age,frame);
                        impact=true;
                    }
                    if(!h.missed && h.kind==HazardKind.Comet)DrawComet(h,x,y,h.Radius(h.finish),age,frame);
                    else if(!h.missed && h.kind==HazardKind.Solar)DrawFlare(h,x,y,t,frame);
                    else if(!h.split && !h.discharged && h.kind!=HazardKind.Solar && age<.56 &&
                        (h.kind!=HazardKind.Rift || h.missed || h.hitAt>=h.finish))ShatterHazard(h,x,y,age);
                    continue;
                }

                switch(h.kind)
                {
                    case HazardKind.Comet: DrawComet(h,x,y,r,0,frame);break;
                    case HazardKind.Ice: DrawIce(h,x,y,t,run.t);break;
                    case HazardKind.Solar: DrawFlare(h,x,y,t,frame);break;
                    case HazardKind.Rift: SealNode(h,x,y,run.t,frame);break;
                }
                if(h.CanAim(run.t))DrawHazardLock(h,x,y,r,run.t);
            }
        }

        // Point inward only at parts that can actually be intercepted. The single clock
        // lives under the boss HP. A local bar is reserved for a separate action or window.
        void DrawHazardLock(FlightHazard h,int x,int y,int r,double time)
        {
            if(h.fragment && time-h.start<.11)return;
            var ink=HazardColor(h.kind);
            bool follow=false;
            double meter=-1;
            if(h.kind==HazardKind.Rift) {
                var other=sim.R.hazards[1-h.slot];
                follow=other.sealedUntil>time;
                if(follow){
                    double end=Math.Min(other.sealedUntil,h.start+h.duration);
                    meter=(end-time)/Math.Max(.001,end-other.hitAt);
                    ink=SolarGold;
                }
            }
            if(h.kind==HazardKind.Comet){
                meter=h.tracking/FlightHazard.TraceTime;
                if(GentleHazards)r=Math.Min(r,46);
            }
            if(h.kind==HazardKind.Ice&&!h.fragment)r=12+6*h.hits;
            int reach=r+(h.kind==HazardKind.Lightning?10:5);
            for(int side=-1;side<=1;side+=2) {
                int a=x+side*reach,b=a+side*6;
                for(int sign=-1;sign<=1;sign+=2) {
                    BLine(a,y,b,y+sign*6,BPInk,6);
                    BLine(a,y,b,y+sign*6,ink,3);
                }
                BRect(a-1,y-1,3,3,BPWhite);
            }
            if(meter<0)return;
            int w=follow?34:44,py=y-r-9;
            Color32 fill=follow?(meter<.26?Ember:SolarGold):BPOk;
            BRect(x-w/2-1,py-1,w+2,6,BPInk);
            BRect(x-w/2,py,w,4,BPSteel);
            int length=Math.Min(w,(int)Math.Ceiling(w*meter));
            if(length>0)BRect(x-w/2,py,length,4,fill);
        }

        // Coordinates along the wake and across it, in native viewport pixels.
        void DrawComet(FlightHazard h,int x,int y,int radius,double age,int frame)
        {
            double angle=h.wakeAngle;
            int r=GentleHazards?Math.Min(46,radius):radius;
            double ux=Math.Cos(angle),uy=Math.Sin(angle);
            double ignite=h.Active?Formed(sim.R.t-h.start,.52):1;
            double wake=h.Active?1:Math.Max(0,1-age/.24);
            r=RoundPx(r*(.57+.43*ignite));
            int tail=RoundPx((95+r*3)*(.08+.92*ignite));
            if(ignite<1)
            {
                // An incandescent fleck catches fire before the long wake forms.
                double glint=(1-ignite)*(.58+Math.Sin(ignite*Math.PI));
                int w=RoundPx(29*glint);
                BLine(x-w,y,x+w,y,SolarGold,2);
                BLine(x,y-w/2,x,y+w/2,BPWhite);
            }
            for(int i=0;i<49*wake;i++)
            {
                int id=Fleck(i);
                double offset=(id%97-48)/48.0;
                double reach=tail*(.55+.45*(1-Math.Abs(offset)))*(1+.11*Math.Sin(frame*.47+i));
                double start=(id%12)/100.0;
                int px=x-RoundPx(uy*offset*r),py=y+RoundPx(ux*offset*r);
                for(int j=1;j<=11;j++)
                {
                    double s=j/11.0, a=reach*(s+start);
                    double b=r*(offset*(1-s*.84)+.14*Math.Sin(8*s-frame*.7+i));
                    int ex=x+RoundPx(a*ux-uy*b),ey=y+RoundPx(a*uy+ux*b);
                    double heat=1-s*.86-Math.Abs(offset)*.68;
                    if(heat<=-.05)break;
                    Color32 ink=heat>.63?BPWhite:heat>.36?SolarGold:heat>.14?HazardOrange:Ember;
                    BLine(px,py,ex,ey,FadeInk(ink,wake*Math.Min(1,.24+heat*2)),Math.Max(1,(int)(r*(1-s)*.24)));
                    px=ex;py=ey;
                }
            }
            for(int i=0;i<38*ignite*wake;i++)
            {
                int id=Fleck(i,78);
                double a=(id%177+frame*(7+i%6))%(tail+42),b=(id%83-41)*.034*(r+a*.075);
                int px=x+RoundPx(ux*a-uy*b),py=y+RoundPx(uy*a+ux*b);
                BLine(px,py,px+RoundPx(ux*6),py+RoundPx(uy*6),i%3==0?SolarGold:Ember,i%2+1);
            }
            if(!h.Active)
            {
                BreakComet(x,y,r,ux,uy,age,(int)(h.finish*15));
                return;
            }
            double cracks=h.tracking/FlightHazard.TraceTime;
            if(cracks>0 && !GentleHazards) {
                double time=sim.R.t-h.start;
                for(int i=-1;i<=1;i+=2){
                    var rim=new Vector2Int(x+RoundPx(i*uy*r*.75),y-RoundPx(i*ux*r*.75));
                    MetalSparks(rim,angle-i*.85,(time+(i+1)*.069)%.34,SolarGold,22+i,3+RoundPx(cracks*8),31+r);
                }
            }
            CometCore(x,y,r,ux,uy,frame,sim.R.t-h.hitAt<.07,cracks);
        }

        // A continuous height field in object space keeps the pits fixed as the comet rotates.
        static double RockField(double x,double y)
        {
            int u=(int)Math.Floor(x),v=(int)Math.Floor(y);
            double fx=x-u,fy=y-v;
            fx=fx*fx*(3-2*fx);fy=fy*fy*(3-2*fy);
            double top=Fleck(u,v)*(1-fx)+Fleck(u+1,v)*fx;
            double bottom=Fleck(u,v+1)*(1-fx)+Fleck(u+1,v+1)*fx;
            return (top*(1-fy)+bottom*fy)/65536-.5;
        }

        static readonly Color32[] Basalt={
            new Color32(21,16,34,255),new Color32(40,28,45,255),new Color32(66,42,55,255),
            new Color32(103,57,59,255),new Color32(150,76,61,255),new Color32(205,102,60,255),
            new Color32(247,151,77,255),new Color32(255,216,125,255)
        };
        static readonly Vector3[] Pits={
            new Vector3(-.35f,.28f,.29f),new Vector3(.28f,.36f,.16f),new Vector3(.46f,-.12f,.23f),
            new Vector3(-.24f,-.5f,.19f),new Vector3(-.62f,-.12f,.1f),new Vector3(.02f,.02f,.14f)
        };
        // Crack the original rock into the same basalt pieces the player saw while tracking.
        static readonly Vector2[] CometCells={
            new Vector2(-.49f,.45f),new Vector2(.23f,.58f),new Vector2(.61f,-.07f),
            new Vector2(.18f,-.59f),new Vector2(-.56f,-.36f),new Vector2(-.04f,.02f)
        };
        readonly Vector2[] cometOffsets=new Vector2[CometCells.Length];

        void BreakComet(int x,int y,int radius,double ux,double uy,double age,int frame)
        {
            const double life=.64;
            double t=age/life;
            if(t>=1)return;
            double motion=GentleHazards?.37:1;
            double drift=age*126*motion;
            double separation=(1-Math.Pow(1-t,3))*motion;
            for(int i=0;i<CometCells.Length;i++)
            {
                var rest=CometCells[i];
                double spin=frame*.032;
                double cellX=rest.x*Math.Cos(spin)+rest.y*Math.Sin(spin);
                double cellY=rest.y*Math.Cos(spin)-rest.x*Math.Sin(spin);
                double along=drift*(.70+(Fleck(i,34)%76)*.01);
                double lateral=(uy*cellX-ux*cellY)*separation*(78+radius*.85);
                cometOffsets[i]=new Vector2(
                    (float)(-ux*along+uy*lateral+cellX*separation*radius*.64),
                    (float)(-uy*along-ux*lateral+cellY*separation*radius*.64-43*t*t*motion));
            }
            for(int i=0;i<52;i++)
            {
                int hash=Fleck(i,71);
                double a=i*2.4;
                double d=separation*(radius+hash%94);
                double vx=Math.Cos(a),vy=Math.Sin(a);
                int px=x+RoundPx(vx*d-ux*drift),py=y+RoundPx(vy*d-uy*drift-t*t*(hash%75));
                double len=(1-t)*(4+hash%14);
                BLine(px,py,px+RoundPx((vx-ux*.65)*len),py+RoundPx((vy-uy*.65)*len),
                    FadeInk(i%3==0?SolarGold:Ember,1-t*t),i%3==0?2:1);
            }
            CometCore(x,y,radius,ux,uy,frame,false,1,t);
        }

        // The cells rotate with the rock. Their shared borders heat up as the lock builds.
        static int CometCell(double u,double v,out double edge)
        {
            double best=100,second=100;
            int slot=0;
            for(int k=0;k<CometCells.Length;k++)
            {
                double x=u-CometCells[k].x,y=v-CometCells[k].y;
                double d=x*x+y*y;
                if(d<best){second=best;best=d;slot=k;}
                else if(d<second)second=d;
            }
            edge=second-best;
            return slot;
        }

        void CometCore(int x,int y,int r,double ux,double uy,int frame,bool hit,double cracks=0,double split=-1)
        {
            double spin=frame*.032,co=Math.Cos(spin),si=Math.Sin(spin);
            int extent=r+3;
            for(int j=-extent;j<=extent;j++)
            for(int i=-extent;i<=extent;i++)
            {
                double d2=(i*i+j*j)/(double)(r*r);
                if(d2>1.16)continue;
                double u=(i*co-j*si)/r,v=(j*co+i*si)/r;
                double rock=RockField(u*4.7,v*4.7),grit=RockField(u*19,v*19);
                double d=Math.Sqrt(d2)+.18*rock+.058*grit;
                if(d>1.005)continue;
                double facing=-(i*ux+j*uy)/r;
                double key=.44+(.25*j-.19*i)/r+rock*.51+grit*.38;
                for(int k=0;k<Pits.Length;k++)
                {
                    var pit=Pits[k];
                    double a=u-pit.x,b=v-pit.y;
                    double f=(a*a+b*b)/(pit.z*pit.z)+grit*.25;
                    if(f>1.45)continue;
                    double slope=((b*co+a*si)-(a*co-b*si))/pit.z;
                    key+=f<.78?-.23-.24*slope:f<1.15?.16+.25*slope:-.1;
                    break;
                }
                Color32 c=Basalt[Math.Max(0,Math.Min(7,(int)(key*7)))];
                double seam=RockField(u*6.4+23,v*6.4)+rock*.43;
                if(rock<-.06 && Math.Abs(seam)<.058)c=Math.Abs(seam)<.018?HazardOrange:Ember;
                if(d>.71 && grit+d>.92)c=d>.85?HazardOrange:Ember;
                if(d>.84+grit*.10)c=d>.94?HazardOrange:Ember;
                if(d>.966)c=facing>.14?BPWhite:facing>-.67?SolarGold:HazardOrange;
                if(hit && d<.93)c=Color32.Lerp(c,BPWhite,.37f);
                if(cracks>0)
                {
                    int piece=CometCell(u+.1*grit,v+.07*rock,out double edge);
                    if(edge<.16*cracks && d<.985)
                        c=edge<.046*cracks?BPWhite:edge<.097*cracks?SolarGold:Ember;
                    if(split>=0)
                    {
                        var offset=cometOffsets[piece];
                        double scale=1-split*split;
                        int px=x+RoundPx(offset.x+i*scale),py=y+RoundPx(offset.y+j*scale);
                        BPixel(px,py,FadeInk(c,Math.Min(1,(1-split)*2.2)));
                        continue;
                    }
                }
                BPixel(x+i,y+j,c);
            }
        }


        // Scan-line rasterizer for frozen facets, crystal ridges and angular fragments.
        void Facet(Vector2Int a,Vector2Int b,Vector2Int c,Color32 ink)
        {
            if(a.y>b.y)(a,b)=(b,a);
            if(b.y>c.y)(b,c)=(c,b);
            if(a.y>b.y)(a,b)=(b,a);
            if(c.y==a.y)return;
            for(int y=a.y;y<=c.y;y++)
            {
                var p=y<b.y?a:b;var q=y<b.y?b:c;
                int l=a.x+(c.x-a.x)*(y-a.y)/(c.y-a.y);
                int r=p.x+(q.x-p.x)*(y-p.y)/Math.Max(1,q.y-p.y);
                BRect(Math.Min(l,r),y,Math.Abs(r-l)+1,1,ink);
            }
        }
        void Prism(int x,int y,int w,int len,double angle,bool violet,bool flash=false)
        {
            double ux=Math.Cos(angle),uy=Math.Sin(angle);
            Vector2Int At(double a,double b)=>new Vector2Int(x+RoundPx(ux*len*a-uy*w*b),y+RoundPx(uy*len*a+ux*w*b));
            Color32 edge=violet?HazardVoid:HazardIce,dark=violet?VioletInk:GlassInk;
            Color32 mid=violet?new Color32(119,55,214,255):new Color32(44,144,222,255);
            Color32 shade=violet?new Color32(70,31,153,255):new Color32(23,79,159,255);
            var tip=At(1,0);var left=At(.22,1);var tail=At(-1,0);var right=At(-.12,-1);
            var center=At(-.17,.09);
            BLine(tip.x,tip.y,left.x,left.y,dark,4);
            BLine(left.x,left.y,tail.x,tail.y,dark,4);
            BLine(tail.x,tail.y,right.x,right.y,dark,4);
            BLine(right.x,right.y,tip.x,tip.y,dark,4);
            Facet(tip,left,center,flash?BPWhite:uy+ux>0?edge:mid);
            Facet(left,tail,center,flash?edge:mid);
            Facet(tail,right,center,shade);
            Facet(right,tip,center,flash?BPWhite:dark);
            Facet(At(.47,-.28),right,center,mid);
            Facet(At(-.31,.52),At(-.74,.13),At(.21,.24),edge);
            BLine(tip.x,tip.y,left.x,left.y,BPWhite);
            BLine(tip.x,tip.y,right.x,right.y,edge,2);
            BLine(tip.x,tip.y,center.x,center.y,BPWhite);
            BLine(center.x,center.y,tail.x,tail.y,edge);
        }

        // Plasma follows a curved magnetic loop. On interruption it falls back to the limb
        // and a hot arc travels round the sun towards the next vent.
        void DrawFlare(FlightHazard h,int x,int y,double t,int frame)
        {
            var sun=BPos(sim.GateJunk.x,sim.GateJunk.y);
            double theta=Math.Atan2(y-sun.y,x-sun.x);
            double ux=Math.Cos(theta),uy=Math.Sin(theta);
            double distance=Math.Sqrt((x-sun.x)*(x-sun.x)+(y-sun.y)*(y-sun.y));
            double age=sim.R.t-h.finish;
            if(!h.Active)
            {
                if(age>.34)return;
                double fall=Formed(age,.34);
                for(int i=0;i<27;i++)
                {
                    double u=Math.Min(1,fall*(.86+(Fleck(i)%77)*.01));
                    double a=theta+(i%2==0?1:-1)*u*(.26+Fleck(i)%41*.01);
                    double d=distance-(distance-43)*u+Math.Sin(i*13)*12;
                    int px=sun.x+RoundPx(Math.Cos(a)*d),py=sun.y+RoundPx(Math.Sin(a)*d);
                    BLine(px,py,px+RoundPx(ux*6),py+RoundPx(uy*6),FadeInk(i%3==0?SolarGold:Ember,1-fall),2);
                }
                return;
            }
            if(!h.CanAim(sim.R.t))
            {
                if(double.IsPositiveInfinity(h.opensAt))return;
                double travel=Formed(sim.R.t-h.opensAt+.18,.18);
                foreach(var prev in sim.R.hazards)
                {
                    if(prev.slot!=h.slot-1)continue;
                    var old=BPos(prev.x,prev.y);
                    double a0=Math.Atan2(old.y-sun.y,old.x-sun.x);
                    double delta=Math.Atan2(Math.Sin(theta-a0),Math.Cos(theta-a0));
                    for(int i=0;i<=18;i++)
                    {
                        double a=a0+delta*travel*i/18;
                        int px=sun.x+RoundPx(Math.Cos(a)*49),py=sun.y+RoundPx(Math.Sin(a)*49);
                        BDisc(px,py,i==18?5:2,FadeInk(i==18?BPWhite:SolarGold,.22+.78*i/18));
                    }
                }
                return;
            }
            double grow=Formed(sim.R.t-h.opensAt,h.slot==0?.38:.21);
            double rise=(distance-46)*grow;
            for(int strand=0;strand<6;strand++)
            for(int dir=-1;dir<=1;dir+=2)
            {
                int lastX=0,lastY=0;
                for(int j=0;j<=30;j++)
                {
                    double u=j/30.0;
                    double along=46+rise*(1-(1-u)*(1-u));
                    double across=(13+grow*(12*Math.Sin(Math.PI*u)+4*Math.Sin(u*8-frame*.35+strand)))*dir*(1-u*u*u);
                    across+=(strand-2)*1.3+6*Math.Sin(u*5+frame*.21)*(1-u);
                    int px=sun.x+RoundPx(along*ux-across*uy),py=sun.y+RoundPx(along*uy+across*ux);
                    if(j>0)
                    {
                        var color=strand<3?new Color32(206,46,32,221):strand<5?HazardOrange:SolarGold;
                        BLine(lastX,lastY,px,py,color,strand<3?4:strand<5?2:1);
                    }
                    lastX=px;lastY=py;
                }
            }
            int tipX=sun.x+RoundPx((46+rise)*ux),tipY=sun.y+RoundPx((46+rise)*uy);
            if(grow<1)
            {
                BDisc(tipX,tipY,6,SolarGold);
                BDisc(tipX,tipY,3,BPWhite);
            }
            for(int i=0;i<30*grow;i++)
            {
                double f=((frame*3+Fleck(i))%52)/52.0;
                double a=theta+Math.Sin(i*27)*1.19;
                double d=12+f*(15+t*27);
                int px=x+RoundPx(Math.Cos(a)*d),py=y+RoundPx(Math.Sin(a)*d);
                BLine(px,py,px+RoundPx(Math.Cos(a)*5),py+RoundPx(Math.Sin(a)*5),
                    FadeInk(i%3==0?SolarGold:Ember,1-f),i%2+1);
            }
            // Curl the tip away from the stellar surface and let the hot core show through.
            for(int j=-22;j<=22;j++)
            for(int i=-22;i<=22;i++)
            {
                double along=i*ux+j*uy,across=j*ux-i*uy;
                double turbulence=RockField(i*.15-frame*.09*ux,j*.15-frame*.09*uy);
                double d=Math.Sqrt(along*along*.77+across*across)+5*turbulence;
                double heat=1-d/(5+grow*11);
                if(heat<0)continue;
                BPixel(x+i,y+j,heat<.18?Ember:heat<.38?HazardOrange:heat<.62?SolarGold:BPWhite);
            }
        }

        double SealedPortion(FlightHazard end,double time)
        {
            if(end.hitAt<end.start)return 0;
            double since=time-end.hitAt;
            if(since<FlightHazard.SealTime)return .74*Formed(since,.29);
            return .74*(1-Formed(since-FlightHazard.SealTime,.23));
        }

        // Closing one end shortens the actual fissure. Nothing is drawn over the repaired region.
        void DrawFault(SweepRun run,int frame)
        {
            if(run.hazards.Count!=2)return;
            var left=run.hazards[0];var right=run.hazards[1];
            double age=run.t-left.finish;
            if(!left.Active && (age>.16 || left.missed))return;
            double time=left.Active?run.t:left.finish;
            double birth=time-left.start;
            var a=BPos(left.x,left.y);var b=BPos(right.x,right.y);
            double cut=Formed(birth,.32);
            double start=Math.Max(.5*(1-cut),SealedPortion(left,time));
            double end=1-Math.Max(.5*(1-cut),SealedPortion(right,time));
            double close=left.Active?0:Formed(age,.16);
            if(!left.Active)
            {
                if(left.hitAt<right.hitAt)start+=(end-start)*close;
                else end-=(end-start)*close;
            }
            if(end<=start)return;
            int dx=b.x-a.x;
            int length=RoundPx((end-start)*dx);
            if(length<2)return;
            double open=Formed(birth-.13,.38)*(1-close)*Math.Sqrt(end-start);
            int lastTop=0,lastBottom=0;
            for(int i=0;i<=length;i++)
            {
                double u=i/(double)length,f=start+u*(end-start);
                int x=a.x+RoundPx(dx*start)+i;
                double taper=Math.Sin(u*Math.PI);
                int jag=Fleck(x/7,13)%7-3;
                int mid=a.y+RoundPx(f*(b.y-a.y)+(Math.Sin(f*15)*4+jag)*taper);
                int gap=RoundPx(open*taper*(11+left.Progress(time)*14+jag+3*Math.Sin(16*f-frame*.35)));
                int top=mid+gap,bottom=mid-gap;
                BRect(x,bottom,1,2*gap+1,new Color32(12,4,28,255));
                if(gap>5)BRect(x,bottom+2,1,3,VioletInk);
                if(i>0)
                {
                    BLine(x-1,lastTop,x,top,HazardVoid,3);
                    BLine(x-1,lastBottom,x,bottom,HazardVoid,2);
                    if((i+frame*2)%36<19)BPixel(x,top-1,BPWhite);
                }
                if(gap>9 && Fleck(i)%13==0)
                    BPixel(x,mid+Fleck(i,66)%(gap*2-8)-gap+4,HazardVoid);
                lastTop=top;lastBottom=bottom;
            }
            for(int i=0;i<38*(end-start);i++)
            {
                int hash=Fleck(i,80);
                double u=(hash%97+1)/100.0,f=start+(end-start)*u,s=1-(frame*2+hash%35)%35/35.0;
                int px=a.x+RoundPx(dx*f),py=a.y+RoundPx((b.y-a.y)*f)+(i%2==0?1:-1)*RoundPx(5+open*Math.Sin(u*Math.PI)*(14+s*32));
                BRect(px,py,2+hash%8,1+i%2,FadeInk(i%4==0?BPWhite:HazardVoid,1-s*.83));
            }
        }

        void DrawSealTransfer(SweepRun run)
        {
            if(run.hazards.Count!=2)return;
            foreach(var h in run.hazards) {
                if(!h.Active || run.t>=h.sealedUntil)continue;
                var dest=run.hazards[1-h.slot];
                var a=BPos(h.x,h.y);var b=BPos(dest.x,dest.y);
                double t=run.t-h.hitAt;
                float flow=Ramp(t,0,.42);
                float fade=1-Ramp(t,.33,.53);
                if(fade<=0)continue;
                for(int j=0;j<11;j++) {
                    double f=flow-.033*j;
                    if(f<=0 || f>.94)continue;
                    int px=a.x+RoundPx((b.x-a.x)*f);
                    int py=a.y+RoundPx((b.y-a.y)*f+Math.Sin(f*Math.PI)*18);
                    int direction=h.slot==0?1:-1;
                    Color32 ink=FadeInk(j<2?BPWhite:BPOk,(1-j*.075)*fade);
                    BLine(px,py,px-direction*5,py,ink,j<3?4:2);
                    if(j==0){
                        BLine(px,py,px-direction*8,py+7,ink,3);
                        BLine(px,py,px-direction*8,py-7,ink,3);
                    }
                }
            }
        }

        void SealNode(FlightHazard h,int x,int y,double time,int frame)
        {
            if(h.sealedUntil>time)
            {
                double t=(time-h.hitAt)/.26;
                int bar=6+RoundPx(8*(1-Ramp(t,0,1)));
                BLine(x-bar,y,x+bar,y,BPInk,7);
                BLine(x-bar,y,x+bar,y,BPOk,3);
                BLine(x,y-4,x,y+4,BPWhite,2);
                if(t<1)
                {
                    for(int i=0;i<10;i++)
                    {
                        double a=i*2.4;
                        int px=x+RoundPx(Math.Cos(a)*t*35),py=y+RoundPx(Math.Sin(a)*t*26);
                        BLine(px,py,px+RoundPx(Math.Cos(a)*6),py+RoundPx(Math.Sin(a)*6),
                            FadeInk(i%3==1?BPWhite:HazardVoid,1-t),2);
                    }
                }
                return;
            }
            var other=sim.R.hazards[1-h.slot];
            bool final=other.sealedUntil>time;
            double form=Formed(time-h.start-.12,.27);
            if(h.hitAt>=h.start)form=Formed(time-h.hitAt-FlightHazard.SealTime,.2);
            int w=4+RoundPx(8*form)+(final?3:0);
            int length=7+RoundPx(14*form)+(final?2:0);
            Prism(x,y,w,length,1.34+.12*Math.Sin(frame*.18),true,final && time-other.hitAt<.12);
            if(form<1)
            {
                int fringe=RoundPx((1-form)*22);
                BLine(x-fringe,y-3,x+fringe,y-3,HazardVoid,2);
                BLine(x-fringe/2,y+4,x+fringe/2,y+4,BPWhite);
            }
            BRect(x-3,y-3,7,7,final?SolarGold:BPWhite);
        }

        void ShatterHazard(FlightHazard h,int x,int y,double age)
        {
            double t=age/.56, spread=1-(1-t)*(1-t);
            var color=HazardColor(h.kind);
            bool glass=h.kind==HazardKind.Ice || h.kind==HazardKind.Rift;
            if(h.missed && (h.kind==HazardKind.Comet || h.opensAt>h.finish))return;
            for(int i=0;i<26;i++)
            {
                double a=i*2.4+h.slot;
                double d=5+spread*(24+Fleck(i,13)%57)*(h.fragment?.6:1);
                int px=x+RoundPx(Math.Cos(a)*d),py=y+RoundPx(Math.Sin(a)*d-t*t*13);
                if(glass && i%3==0 && t<.68)
                {
                    Prism(px,py,1+RoundPx(2*(1-t)),RoundPx(9*(1-t)),a+t*4,h.kind==HazardKind.Rift);
                    continue;
                }
                int l=2+RoundPx(9*(1-t));
                BLine(px,py,px+RoundPx(Math.Cos(a)*l),py+RoundPx(Math.Sin(a)*l),
                    FadeInk(i%3==1?BPWhite:color,1-t*t),1+i%2);
            }
            if(t<.2 && !h.missed)BDisc(x,y,RoundPx(10*(1-t*5)),FadeInk(BPWhite,FlashMul));
        }

        // Expand a single turbulent sheet from the impact, with the center burning out first.
        void CometFire(int x,int y,double t,bool gentle)
        {
            double scale=(67+t*230)*(gentle?.67:1);
            int radius=RoundPx(scale*1.22);
            double alpha=Math.Min(1,(.49-t)*4.4);
            double light=gentle?.55:Math.Min(1,FlashMul);
            for(int j=-radius;j<=radius;j++)
            for(int i=-radius;i<=radius;i++)
            {
                double u=i/scale,v=j/scale,d2=u*u+v*v;
                if(d2>1.42)continue;
                double d=Math.Sqrt(d2);
                double ripple=RockField(u*5,v*5-t*2.5);
                double grit=RockField(u*20+t*2.2,v*20);
                double edge=d+.58*ripple+.20*grit;
                if(edge>.98 || edge<t*2.25-.41)continue;
                double heat=.97-edge+grit*.17+Math.Min(0,edge-t*1.85)*1.4;
                Color32 c=heat<.07?new Color32(121,38,45,255):heat<.15?Ember:heat<.27?HazardOrange:
                    heat<.44 || light<.75?SolarGold:BPWhite;
                BPixel(x+i,y+j,FadeInk(c,alpha*(.62+.38*light)));
            }
        }

        void RiftSlip(double t,double power)
        {
            if(t>.73 || sim.R.hazards.Count!=2)return;
            var ends=sim.R.hazards;
            var a=BPos(ends[0].x,ends[0].y);
            var b=BPos(ends[1].x,ends[1].y);
            ReflectAttack(b,90,power*(1-t/.73),a);
            double slope=(b.y-a.y)/(double)Math.Max(1,b.x-a.x);
            int cx=(a.x+b.x)/2,cy=(a.y+b.y)/2;
            double fade=1-t/.73;
            int width=GentleHazards?210:Math.Min(bpW,175+RoundPx(t*2940));
            int height=RoundPx((GentleHazards?16:31)*fade);
            for(int x=Math.Max(0,cx-width);x<Math.Min(bpW,cx+width);x++)
            {
                double pinch=Math.Min(1,(width-Math.Abs(x-cx))/86.0);
                int y=cy+RoundPx((x-cx)*slope+12*RockField(x*.017,4.8));
                int gap=Math.Max(0,RoundPx(height*pinch*(1+RockField(x*.042,4.4))));
                BRect(x,y-gap,1,2*gap,FadeInk(VioletInk,fade*.95));
                BRect(x,y+gap,1,4,FadeInk(HazardVoid,fade*power));
                BRect(x,y-gap,1,2,FadeInk(new Color32(234,179,255,255),fade*power));
                if(Fleck(x)%12==0)BPixel(x,y,FadeInk(BPWhite,fade));
            }
            for(int i=0;i<54;i++)
            {
                int hash=Fleck(i,13);
                int dir=i%2==0?-1:1;
                int x=cx+hash%(width*2)-width;
                int y=cy+RoundPx((x-cx)*slope+dir*(18+(hash%65)*(1-fade)));
                int len=RoundPx((9+hash%58)*fade);
                BRect(x,y,len,1+hash%3,FadeInk(HazardVoid,power*fade));
                BRect(x+dir*7,y+3,len/2,1,FadeInk(BPWhite,power*fade));
            }
        }

        void DrawHazardImpact(FlightHazard h,int x,int y,double age,int frame)
        {
            if(age>=.8)return;
            double t=age/.8, fade=(1-t)*(1-t);
            bool gentle=GentleHazards;
            double power=(gentle?.46:1)*Math.Min(1,FlashMul);
            Vector2Int contact=h.kind==HazardKind.Solar?FlareGlass(0):new Vector2Int(x,y);
            if(h.kind==HazardKind.Rift && sim.R.hazards.Count==2) {
                var a=sim.R.hazards[0];var b=sim.R.hazards[1];
                contact=BPos((a.x+b.x)/2,(a.y+b.y)/2);
            }
            // Paint the wash before drawing cracks. BRect overwrites the overlay pixels.
            if(t<.26 && h.kind==HazardKind.Comet)
                BRect(0,0,bpW,bpH,FadeInk(HazardOrange,power*.18*(1-t/.26)));
            if(age<.56 && h.kind!=HazardKind.Solar)DrawCockpitContact(age,(float)fade,contact);
            switch(h.kind)
            {
                case HazardKind.Comet:
                    ReflectAttack(contact,110,fade);
                    if(t<.49)CometFire(x,y,t,gentle);
                    // Heat front and perspective shards fan out from the actual contact point.
                    for(int i=0;i<108;i++)
                    {
                        int seed=Fleck(i,31);
                        double a=i*2.4,d=(.09+1-fade)*(120+seed%535)*(gentle?.53:1);
                        int px=x+RoundPx(Math.Cos(a)*d),py=y+RoundPx(Math.Sin(a)*d);
                        int len=RoundPx((16+seed%43)*fade);
                        if(len<=0)continue;
                        BLine(px,py,px+RoundPx(Math.Cos(a)*len),py+RoundPx(Math.Sin(a)*len),
                            FadeInk(i%3==0?SolarGold:Ember,Math.Sqrt(fade)),1+seed%4);
                        if(i%4==0 && t<.56)
                        {
                            CometCore(px,py,Math.Max(3,len/5),-Math.Cos(a),-Math.Sin(a),frame+i,false);
                        }
                    }
                    break;
                case HazardKind.Rift:
                    RiftSlip(t,power);
                    break;
                case HazardKind.Solar:
                    if(t<.87)
                    {
                        var sun=FlareGlass(0);
                        double glare=power*Math.Max(0,1-t/.49);
                        if(glare>0)BRect(0,0,bpW,bpH,FadeInk(HazardOrange,.10*glare));
                        for(int j=-1;j<=1;j++)FlareScars(FlareGlass(j),j,age,(float)(1-t/.87));
                        if(glare<=0)break;
                        for(int i=0;i<70;i++)
                        {
                            double a=i*2.4,d=(58+t*(390+Fleck(i,62)%700))*(gentle?.64:1);
                            int px=sun.x+RoundPx(d*Math.Cos(a)),py=sun.y+RoundPx(d*Math.Sin(a));
                            int length=RoundPx((5+Fleck(i)%38)*fade);
                            BLine(px,py,px+RoundPx(Math.Cos(a)*length),py+RoundPx(Math.Sin(a)*length),
                                FadeInk(i%2==0?SolarGold:Ember,glare),i%3==0?2:1);
                        }
                    }
                    break;
            }
        }
    }
}
