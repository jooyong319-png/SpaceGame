using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        // Irregular ice has a translucent body, three planes and a frost line on each fracture.
        void IceLobe(int x,int y,int r,int seed,double angle,double burst=-1)
        {
            double co=Math.Cos(angle),si=Math.Sin(angle);
            for(int j=-r-3;j<=r+3;j++)
            for(int i=-r-3;i<=r+3;i++)
            {
                double a=(i*co+j*si)/r,b=(j*co-i*si)/r;
                double d=Math.Max(Math.Max(Math.Abs(a*.94+b*.22),Math.Abs(b)*1.13),
                        Math.Max(Math.Abs(a*.65-b*.89),Math.Abs(a*.76+b*.8)));
                double grit=RockField(a*4.7+seed,b*4.7);
                d+=grit*.18+Math.Max(0,b-a-.45)*.14;
                if(d>1.06) {
                    if(r<=24 && d<1.19)BPixel(x+i,y+j,BPInk);
                    continue;
                }
                double l=(j-i)/(double)r;
                double ridge=a+b*.35+grit*.20;
                Color32 c=ridge>0?new Color32(36,140,206,255):new Color32(47,86,169,255);
                if(b<a*.37-.4)c=new Color32(21,61,129,255);
                if(l>.12 && d<.74)c=new Color32(72,192,233,255);
                if(l>.46 || b>.65)c=HazardIce;
                if(l>.90)c=BPWhite;
                if(d>.71)c=l>-.12?HazardIce:HazardBlue;
                if(Math.Abs(ridge)<.075 || (Math.Abs(b+.54*a-.23+grit*.28)<.065 && a<.15))
                    c=l>-.15?BPWhite:Ion;
                if(d>.88)c=l>-.25?BPWhite:HazardIce;
                if(d>.99)c=GlassInk;
                if(r>25)
                {
                    // The same planes resolve into narrower seams as the ice draws near.
                    double vein=b+.49*a+grit*.27;
                    double cut=a-b*.88+.19+grit*.16;
                    double fault=Math.Min(Math.Abs(vein+.37),Math.Min(Math.Abs(cut),Math.Abs(ridge)));
                    if(d<.98)
                    {
                        if(d>.88 && d<1-3.0/r)c=l>0?HazardIce:HazardBlue;
                        if(d<.76 && vein<.04 && l>-.38 && cut<.25)c=HazardBlue;
                        if((a>.04 && a+.83*b>.22 && b<.45) || vein<-.65)
                            c=cut>.1?new Color32(28,79,142,255):new Color32(50,148,199,255);
                        if(Math.Abs(vein-.18)*r<2.2 && a<.28)c=Ion;
                        if(Math.Abs(i-j*.43+r*(r/52.0-1.3))<2 && b>-.5)c=BPWhite;
                        if(fault*r<1.45)c=Ion;
                        if(fault*r<.85)c=BPWhite;
                        if(Fleck(RoundPx(a*70),RoundPx(b*70))%173==0)c=HazardIce;
                    }
                    if(burst>=0)
                    {
                        // Open the visible seams on impact, then carry the separated faces outwards.
                        double gap=.015+.44*burst;
                        if(fault<gap || d<burst*.73 || d>1.03-burst*.21)continue;
                        if(fault-gap<.034)c=BPWhite;
                        double spread=r*burst;
                        int dx=RoundPx(spread*((cut>0?.38:-.38)+(ridge>0?.25:-.25)));
                        int dy=RoundPx(spread*((vein>-.37?.54:-.54)-(cut>0?.14:-.14)));
                        BPixel(x+i+dx,y+j+dy,FadeInk(c,1-burst));
                        continue;
                    }
                }
                BPixel(x+i,y+j,c);
            }
        }

        void DrawIce(FlightHazard h,int x,int y,double t,double time)
        {
            double age=time-h.start;
            if(h.fragment)
            {
                double rush=GentleHazards?0:Math.Pow(t,11);
                if(age<.42) {
                    var start=BPos(h.startX,h.startY);
                    double angle=Math.Atan2(h.startY-h.endY,h.endX-h.startX);
                    MetalSparks(start,angle,age,HazardIce,31+h.slot,10,59);
                }
                double a=3.81-h.slot*2.12+.32+t*1.8;
                int size=16+h.slot+RoundPx(rush*4);
                for(int i=0;i<6;i++)
                {
                    double trail=(age*2.1+i/6.0)%1;
                    int dx=(1-h.slot)*RoundPx(32*trail);
                    int dy=(h.slot==1?-1:1)*RoundPx(trail*19);
                    BRect(x+dx+i-3,y+dy+Fleck(i)%13-6,2,2,FadeInk(HazardIce,1-trail));
                }
                if(!GentleHazards && age<1.6) {
                    // A short wake follows only the shards which survived the first volley.
                    double strength=1-Ramp(age,.33,1.60);
                    var start=BPos(h.startX,h.startY);
                    double scale=Math.Min(.28,strength*.36);
                    for(int side=-1;side<=1;side+=2) {
                        int endX=x+RoundPx((start.x-x)*scale),endY=y+RoundPx((start.y-y)*scale);
                        BLine(x+side*4,y,endX+side*2,endY,FadeInk(Ion,.71*strength),2);
                    }
                }
                IceLobe(x,y,size,h.slot,a);
                if(rush>.1)BSparks(x,y,rush*.82,Ion,7);
                return;
            }
            double crack=Formed(age,.48);
            for(int i=2;i>=3-h.hits;i--)
            {
                double a=3.81-i*2.12+t*.32;
                double freeze=Formed(age-i*.055,.39);
                int px=x+h.IceOffsetX(i)+RoundPx(Math.Cos(a)*(1-freeze)*17);
                int py=y-h.IceOffsetY(i)+RoundPx(Math.Sin(a)*(1-freeze)*17);
                IceLobe(px,py,RoundPx((16+i)*(.28+freeze*.72)),i,a+(1-freeze)*.7);
            }
            if(h.hits>1 && crack>.5)
            {
                // Fractures follow the three faces that can actually break away.
                for(int i=3-h.hits;i<3;i++)
                {
                    double a=i*2.094+.53;
                    int px=x,py=y;
                    for(int j=1;j<=6;j++)
                    {
                        int d=RoundPx(j*(2.5+t*1.05));
                        int ex=x+RoundPx(Math.Cos(a)*d)+Fleck(i,j)%5-2;
                        int ey=y+RoundPx(Math.Sin(a)*d)+Fleck(i+4,j)%5-2;
                        BLine(px,py,ex,ey,GlassInk,3);
                        BLine(px,py,ex,ey,t>.7?BPWhite:Ion);
                        px=ex;py=ey;
                    }
                }
            }
            if(time-h.hitAt<.28)
            {
                double u=(time-h.hitAt)/.28;
                int removed=2-h.hits;
                for(int i=0;i<13;i++)
                {
                    double a=3.81-removed*2.12+Math.Sin(i*7)*1.08;
                    double dist=10+(1-(1-u)*(1-u))*(19+Fleck(i)%35);
                    int px=x+RoundPx(Math.Cos(a)*dist),py=y+RoundPx(Math.Sin(a)*dist);
                    Prism(px,py,1+RoundPx(2*(1-u)),2+RoundPx(5*(1-u)),a+u*3,false);
                }
            }
            for(int i=0;i<11;i++)
            {
                double a=i*2.4+time*.6;
                int d=30+Fleck(i)%11+RoundPx((1-Formed(age,.55))*39);
                int px=x+RoundPx(Math.Cos(a)*d),py=y+RoundPx(Math.Sin(a)*d);
                BRect(px,py,2,2,HazardIce);
                if((i+(int)(time*7))%6==0){BLine(px-3,py,px+3,py,BPWhite);BLine(px,py-3,px,py+3,BPWhite);}
            }
        }

        // After the lock expires, project each survivor from its final position toward
        // the viewer. Keep the three impact sites separate, even for a one-sided spawn.
        void DrawIncomingIce(FlightHazard h,int x,int y,double time)
        {
            int slot=h.slot;
            double u=Math.Min(1,Math.Max(0,(time-h.start-h.duration)/FlightHazard.IceTravel));
            double depth=u/(3-2*u);
            int near=GentleHazards?16+slot:20+slot;
            int size=near+RoundPx(depth*(GentleHazards?23:70+slot*5));
            double turn=GentleHazards?0:(slot==1?-.58:.47)*u;
            double angle=3.81-slot*2.12+.32+1.8+turn;
            if(!GentleHazards)
            {
                int dx=bpW/2-x,dy=bpH/2-y;
                x+=RoundPx(depth*(dx*.68+(slot-1)*176));
                y+=RoundPx(depth*(dy*.78+(slot==1?64:slot==0?38:-52)));
            }
            if(h.Active)
            {
                if(!GentleHazards)IceWake(x,y,size,u,slot);
                ReflectAttack(new Vector2Int(x,y),size+38,.65+depth*.24);
                IceLobe(x,y,size,slot,angle);
                return;
            }

            double age=time-h.finish;
            if(age<.135)IceLobe(x,y,size,slot,angle,age/.135);
            if(age<.55)IceScatter(x,y,size,slot,age);
            ReflectAttack(new Vector2Int(x,y),92,1-Ramp(age,0,.24));
            IceGlassCracks(x,y,slot,age);
        }

        // A single cockpit impulse per wave. The overlay stays on the glass as the world rebounds.
        public Vector2 CockpitKick
        {
            get
            {
                if(sim?.R==null || sim.R.over || GentleHazards)return Vector2.zero;
                double age=sim.R.t-sim.R.hazardHitAt;
                if(age<0 || age>=.33 || sim.R.hazardLoss<=0)return BossCockpitKick;
                float t=(float)age;
                float strength=Mathf.Min(1,.64f+.24f*(float)sim.R.hazardLoss)*(sim.Boss.kind==BossPatternKind.IceFall?1:.72f);
                float push=strength*ShakeMul*Mathf.Exp(-9*t)*Mathf.Clamp01((.33f-t)*18);
                return new Vector2(6*Mathf.Cos(46*t),-12*Mathf.Cos(38*t))*push;
            }
        }

        void IceDamageRim(double age,double loss)
        {
            if(age<0 || age>=.48 || loss<=0)return;
            double weight=Math.Min(1,.69+.22*loss)*(GentleHazards?.5:1)*FlashMul;
            double pulse=weight*Math.Pow(1-age/.48,1.7);
            // Match the viewport's curved falloff in four quadrants. Leave the aiming area clear.
            const int step=3;
            for(int y=0;y<bpH/2;y+=step)
            {
                double v=Math.Min(1,(bpH/2-y)/(bpH*.45));
                double vv=v*v;
                for(int x=0;x<bpW/2;x+=step)
                {
                    double u=1-x/(bpW*.5);
                    double uu=u*u;
                    double rim=.93*uu*uu*uu+.66*vv*vv*vv+.36*uu*vv-.12;
                    if(rim<=0)break;
                    var red=FadeInk(new Color32(224,29,39,255),.77*pulse*Math.Min(1,rim));
                    BRect(x,y,step,step,red);
                    BRect(bpW-x-step,y,step,step,red);
                    BRect(x,bpH-y-step,step,step,red);
                    BRect(bpW-x-step,bpH-y-step,step,step,red);
                }
            }
        }

        // The marks belong to the window. Their paths stay fixed as the ice falls away.
        void IceGlassCracks(int x,int y,int slot,double age)
        {
            if(age>=.79)return;
            double fade=Math.Min(1,(.79-age)/.47)*(GentleHazards?.6:1);
            double progress=GentleHazards?1:Math.Min(1,.23+age*7.8);
            for(int k=0;k<6;k++)
            {
                int seed=Fleck(k,37+slot);
                double angle=k*1.047+slot*1.7+(seed%69)*.011;
                double reach=(53+seed%78)*(GentleHazards?.61:1);
                int px=x,py=y;
                for(int j=1;j<=6;j++)
                {
                    double n=Math.Min(1,progress*6-(j-1));
                    if(n<=0)break;
                    double bend=angle+(Fleck(j,seed)%29-14)*.012;
                    double d=reach*j/6;
                    int nx=px+RoundPx((x+Math.Cos(bend)*d-px)*n);
                    int ny=py+RoundPx((y+Math.Sin(bend)*d*.84-py)*n);
                    double opacity=fade*(1.05-j*.091);
                    BLine(px,py,nx,ny,FadeInk(BPInk,opacity),j<3?4:3);
                    BLine(px,py,nx,ny,FadeInk(j<3?BPWhite:Ion,opacity),j<3?2:1);
                    if((j==2 || j==4) && n>=1)
                    {
                        double branch=bend+(seed%2==0?.81:-.69);
                        int tx=nx+RoundPx(Math.Cos(branch)*d*.59);
                        int ty=ny+RoundPx(Math.Sin(branch)*d*.52);
                        BLine(nx,ny,tx,ty,FadeInk(BPLight,opacity*.9));
                    }
                    px=nx;py=ny;
                }
            }
        }

        void IceWake(int x,int y,int radius,double u,int slot)
        {
            for(int i=0;i<18;i++)
            {
                int key=Fleck(i,slot+41);
                double angle=key*.041;
                double dx=Math.Cos(angle),dy=Math.Sin(angle);
                double f=(u*1.9+key%103*.01)%1;
                double d=radius*(.96+.62*f);
                double trail=d+u*(6+key%21);
                BLine(x+RoundPx(dx*d),y+RoundPx(dy*d),x+RoundPx(dx*trail),y+RoundPx(dy*trail),
                    FadeInk(i%3==0?BPWhite:HazardIce,(1-f)*u),i%4==0?2:1);
            }
        }

        void IceScatter(int x,int y,int radius,int slot,double age)
        {
            double t=age/.55;
            double launch=1-(1-t)*(1-t)*(1-t);
            double fade=1-t*t;
            for(int i=0;i<49;i++)
            {
                int seed=Fleck(i,slot+39);
                double angle=i*2.4+slot+(seed%43)*.027;
                double dx=Math.Cos(angle),dy=Math.Sin(angle);
                double dist=(.17+seed%66*.01+launch*(.67+seed%131*.012))*radius;
                int px=x+RoundPx(dx*dist),py=y+RoundPx(dy*dist-t*t*radius*.68);
                if(i<15 && t<.79)
                {
                    double size=(1-t/.79)*radius*(.10+seed%25*.01);
                    if(size>3)
                    {
                        double spin=angle+(i%2==0?1:-1)*t*(2+seed%6);
                        int sx=RoundPx(Math.Cos(spin)*size),sy=RoundPx(Math.Sin(spin)*size);
                        var tip=new Vector2Int(px+sx,py+sy);
                        var basePt=new Vector2Int(px-sx,py-sy);
                        var edge=new Vector2Int(px-sy/2,py+sx/2);
                        Facet(tip,basePt,edge,FadeInk(i%3==0?Ion:HazardIce,fade));
                        Facet(tip,basePt,new Vector2Int(px+sy/3,py-sx/3),FadeInk(HazardBlue,fade));
                        BLine(edge.x,edge.y,tip.x,tip.y,FadeInk(BPWhite,fade));
                        continue;
                    }
                }
                double len=1+radius*(.03+seed%19*.01)*(1-launch);
                BLine(px,py,px+RoundPx(dx*len),py+RoundPx(dy*len),
                    FadeInk(i%4==0?BPWhite:HazardIce,fade),i%4==0?2:1);
            }
        }
    }
}
