using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        // The emitter lives on the rotating hull. The hazard stays in the gameplay plane.
        void DrawSectorEmitter(BossPatternState b,Vector2Int c)
        {
            float k=Ramp(SectorPose(b),.39,1);
            if(k<=0)return;
            var run=sim.R;
            int frame=(int)(run.t*(GentleHazards?6:17));
            if(b.phase==3) {
                if(!b.success)return;
                if(b.kind==BossPatternKind.IceFall||b.kind==BossPatternKind.RiftTear){
                    for(int i=0;i<24;i++){
                        double a=i*2.4;
                        double f=Ramp(b.t,0,.52);
                        if(f>=1)break;
                        double r=20+f*(39+Fleck(i)%83);
                        Prism(c.x+RoundPx(Math.Cos(a)*r),c.y+RoundPx(Math.Sin(a)*r),
                            1+RoundPx(5*(1-f)),2+RoundPx(13*(1-f)),a+f,b.kind==BossPatternKind.RiftTear);
                    }
                } else CoreBurst(c.x,c.y,(float)b.t,46);
                Shards(c.x,c.y,b.t,SignatureColor,53);return;
            }
            var first=run.hazards.Count==0?null:run.hazards[0];
            double power=first==null?0:first.Progress(run.t);
            switch(b.kind){
                case BossPatternKind.Thunder:
                    foreach(var point in run.hazards)
                        if(point.Active && point.sequence==b.step+1){first=point;break;}
                    DrawStormMast(c,k,power,frame,first);
                    break;
                case BossPatternKind.CometFall:
                    DrawCometLauncher(c,k,first);
                    break;
                case BossPatternKind.IceFall:
                    DrawIceTower(c,k,first);
                    break;
                case BossPatternKind.SolarBurst:
                    DrawMirrorFocus(c,k,power,frame);
                    break;
                case BossPatternKind.RiftTear:
                    DrawTidalRip(c,k,power,frame);
                    break;
            }
        }

        void DrawCometLauncher(Vector2Int c,float k,FlightHazard comet)
        {
            double t=sim.R.t,age=comet==null?0:t-comet.start;
            float charge=k*(1-Ramp(age,.13,.57));
            for(int j=0;j<4;j++) {
                double a=j*Math.PI/2+Math.PI*.25-t*Math.PI*(GentleHazards?6:18)/180;
                double dx=Math.Cos(a),dy=Math.Sin(a);
                Vector2Int Pin(double dist,double w=0)=>c+
                    new Vector2Int(RoundPx((dx*dist-dy*w)*k),RoundPx((dy*dist+dx*w)*k));
                var hot=Pin(63);var cold=Pin(22);
                BLine(hot.x,hot.y,cold.x,cold.y,FadeInk(Carbon,k),6);
                BLine(hot.x,hot.y,cold.x,cold.y,FadeInk(Ember,charge),3);
                for(int i=0;i<5;i++) {
                    double dist=62-i*8;
                    double lit=(t*2.6+j*.25-i*.22)%1;
                    var a0=Pin(dist,-5);var a1=Pin(dist,5);
                    BLine(a0.x,a0.y,a1.x,a1.y,charge<.15?Rust:lit<.25?BPWhite:lit<.51?SolarGold:Ember,2);
                }
                if(age>.01 && age<.45)Jet(hot,a,4,RoundPx(Math.Sin(Math.PI*age/.45)*32),Ember,3*j);
            }
            if(charge<=0)return;
            if(comet!=null) {
                double a=Math.Atan2(.91,comet.startX<SweepSim.EX?-1:1);
                Jet(c,a,11,RoundPx(71*charge),Ember,1);
                if(!GentleHazards)MetalSparks(c,a,age,SolarGold,29,21,94);
            }
            int r=RoundPx(17*charge);
            BDisc(c.x,c.y,r,HazardOrange);BDisc(c.x,c.y,r*2/3,BPWhite);
        }

        void DrawIceTower(Vector2Int c,float k,FlightHazard first)
        {
            // Cold streams rise from the two pylons. They stop when the mass breaks free.
            if(first!=null && (first.fragment || first.split))return;
            var peak=first==null?c+new Vector2Int(0,67):BPos(first.x,first.y);
            double age=first==null?0:sim.R.t-first.start;
            float grow=Ramp(age,0,.25);
            if(first!=null)peak=Vector2Int.RoundToInt(Vector2.Lerp(c+new Vector2Int(0,67),peak,grow));
            for(int side=-1;side<=1;side+=2) {
                int x=c.x+RoundPx(side*46*k),y=c.y+RoundPx(5*k);
                int height=RoundPx(k*(30+6*Math.Sin(sim.R.t*4+side)));
                for(int n=0;n<3;n++) {
                    int len=height-9*Math.Abs(n-1);
                    if(len>1)Prism(x+(n-1)*8,y+len/2,4,len/2,1.57+.15*(1-n),false);
                }
                var prev=new Vector2Int(x,y+height);
                for(int i=1;i<=15;i++){
                    double u=i/15d;
                    int px=x+RoundPx((peak.x-x)*u+side*24*Math.Sin(u*Math.PI));
                    int py=y+height+RoundPx((peak.y-y-height)*u);
                    var tint=FadeInk(i%2==0?BPIce:HazardBlue,.57*k);
                    BLine(prev.x,prev.y,px,py,tint,2);
                    prev=new Vector2Int(px,py);
                }
                for(int i=0;i<11;i++) {
                    double u=(i/11.0+sim.R.t*.85)%1;
                    int px=x+RoundPx((peak.x-x)*u+side*24*Math.Sin(u*Math.PI));
                    int py=y+height+RoundPx((peak.y-y-height)*u);
                    if(i%3==0)Prism(px,py,2,6,1.57+side*u,false);
                    else BLine(px,py,px-side*3,py+3,FadeInk(BPWhite,k),2);
                }
            }
        }

        Vector2Int FlareGlass(int j) => new Vector2Int(bpW/2+j*155,bpH/2+(j==0?61:-55));
        void DrawMirrorFocus(Vector2Int c,float k,double power,int frame)
        {
            // gate_10 rotates counterclockwise. Seven highlights travel down the dish
            // supports toward the feed, then bloom outward in three separate prominences.
            double angle=sim.R.t*Math.PI*(GentleHazards?5:17)/180+.75;
            double dx=Math.Cos(angle),dy=Math.Sin(angle);
            int x=c.x+RoundPx(dx*55*k),y=c.y+RoundPx(dy*55*k);
            for(int i=-3;i<=3;i++){
                int u=x+RoundPx(i*8*dy*k),v=y-RoundPx(i*8*dx*k);
                BLine(u,v,c.x,c.y,FadeInk(SolarGold,k*.56));
                double a=(sim.R.t*2+i*.117)%1;if(a<0)a++;
                BRect(RoundPx(u+(c.x-u)*a),RoundPx(v+(c.y-v)*a),2,2,BPWhite);
            }
            float heat=Ramp(power,.57,.92);
            int r=RoundPx(k*(4+11*heat+heat*Math.Sin(frame*.52)));
            BDisc(c.x,c.y,r+1,Ember);BDisc(c.x,c.y,r,SolarGold);BDisc(c.x,c.y,r/2,BPWhite);
            if(power<.84)return;
            double f=Math.Pow((power-.84)/.16,1.65);
            for(int j=-1;j<=1;j++)SolarStream(c,FlareGlass(j),j,f,frame);
        }

        void SolarStream(Vector2Int c,Vector2Int end,int slot,double depth,int frame)
        {
            double angle=Math.Atan2(end.y-c.y,end.x-c.x);
            double dx=Math.Cos(angle),dy=Math.Sin(angle);
            double bend=slot==0?32:slot*51;
            Vector2Int At(double u,double off) {
                double arc=Math.Sin(u*Math.PI)*bend*(GentleHazards?.38:1)+off;
                return new Vector2Int(c.x+RoundPx((end.x-c.x)*u-arc*dy),
                    c.y+RoundPx((end.y-c.y)*u+arc*dx));
            }
            for(int layer=0;layer<3;layer++){
                var prev=c;
                for(int i=1;i<=18;i++) {
                    double f=i/18d,u=f*depth;
                    double wave=Math.Sin(16*u-.69*frame+slot)*5*u;
                    var next=At(u,wave);
                    double w=1+u*(GentleHazards?6:13);
                    Color32 color=layer==0?Ember:layer==1?HazardOrange:SolarGold;
                    BLine(prev.x,prev.y,next.x,next.y,color,1+RoundPx(w*(2.1-.82*layer)));
                    if(layer==2) {
                        var rim=At(u,wave+Math.Sin(17*u+frame*.36)*w*.72);
                        BRect(rim.x,rim.y,2,2,BPWhite);
                    }
                    prev=next;
                }
            }
            if(depth<.04)return;
            var p=At(depth,0);
            ReflectAttack(p,38+depth*45,.83*depth,c);
            int radius=RoundPx(3+depth*(GentleHazards?12:28));
            int size=radius+4;
            for(int j=-size;j<=size;j++)for(int i=-size;i<=size;i++) {
                double d=(i*i+j*j)/(double)(radius*radius);
                if(d>1.45)continue;
                double edge=d+.53*RockField(i*.14+slot,j*.14-frame*.16);
                if(edge>1.02)continue;
                BPixel(p.x+i,p.y+j,edge<.22?BPWhite:edge<.53?SolarGold:edge<.83?HazardOrange:Ember);
            }
            if(!GentleHazards)MetalSparks(p,angle,depth*.24,HazardOrange,slot+6,11,39);
        }
        void FlareScars(Vector2Int p,int slot,double age,float fade)
        {
            ReflectAttack(p,105,.96*fade);
            DrawCockpitContact(age,fade,p,.52f,slot+3);
            // A boiling sheet of plasma spreads along the glass and cools to orange
            // filaments. Offset each burn so they never look like three identical stamps.
            int seed=slot+43;
            double alpha=fade*Math.Min(1,FlashMul)*(GentleHazards?.68:1);
            double size=(GentleHazards?30:54)*(1+.11*slot)*(.34+.66*Ramp(age,0,.17));
            int range=RoundPx(size*1.36);
            for(int y=-range;y<=range;y++)
            for(int x=-range;x<=range;x++) {
                double u=x/size,v=y/size;
                double d2=u*u+v*v*1.31;
                if(d2>1.87)continue;
                double plume=RockField(4*u+seed,4*v-age*2.75);
                double stria=RockField(12*u+seed,8*v-age);
                double edge=Math.Sqrt(d2)+plume*.59+stria*.28;
                if(edge>1)continue;
                double heat=1-edge+plume*.31-age*2.27;
                if(heat<-.2 && Math.Abs(stria+plume*.35)>.06)continue;
                var color=heat>.55?BPWhite:heat>.31?SolarGold:heat>.12?HazardOrange:heat>-.15?Ember:Rust;
                BPixel(p.x+x,p.y+y,FadeInk(color,alpha));
            }
            for(int i=0;i<17;i++) {
                int hash=Fleck(i,seed);
                double a=hash*.027;
                double r=(19+hash%57)*Ramp(age,0,.2);
                int x=p.x+RoundPx(r*Math.Cos(a)),y=p.y+RoundPx(r*.8*Math.Sin(a));
                int length=RoundPx(fade*(7+hash%12));
                BLine(x,y,x+RoundPx(length*Math.Cos(a)),y+RoundPx(length*Math.Sin(a)),FadeInk(HazardOrange,fade),2);
                if(hash%3==0) {
                    int drop=RoundPx(age*age*(78+hash%153));
                    BLine(x,y,x,y-drop,FadeInk(Ember,fade*.86),2);
                    BRect(x-1,y-drop,3,3,FadeInk(SolarGold,fade));
                }
            }
        }

        void DrawTidalRip(Vector2Int c,float k,double power,int frame)
        {
            var ends=sim.R.hazards;
            double t=sim.R.t;
            float gap=k*(46+(float)power*19);
            double angle=Math.Cos(t*2)*Math.PI/15;
            // Claws wired to the cut sides of the hull. Never paint the far end
            // as sealed after its actual grace period ends.
            for(int j=0;j<2;j++){
                int side=j==0?-1:1;
                var h=ends.Count==2?ends[j]:null;
                bool shut=h!=null && h.sealedUntil>t;
                var color=shut?BPOk:HazardVoid;
                Vector2Int At(double x,double y) {
                    double a=(x*k+gap*.35)*side,b=(y*k+gap)*side;
                    return c+new Vector2Int(RoundPx(a*Math.Cos(angle)-b*Math.Sin(angle)),
                        RoundPx(b*Math.Cos(angle)+a*Math.Sin(angle)));
                }
                for(int n=-2;n<=2;n++){
                    var root=At(n*11,10);
                    var tip=At(n*11+5,-6);
                    BLine(root.x,root.y,tip.x,tip.y,BPInk,9);
                    BLine(root.x,root.y,tip.x,tip.y,VioletInk,6);
                    BLine(root.x,root.y,tip.x,tip.y,(n+2)==frame/2%5?BPWhite:color,2);
                    BRect(tip.x-2,tip.y-2,4,4,color);
                }
                if(h==null || shut)continue;
                var p=BPos(h.x,h.y);
                var arm=At(31,3);
                double pull=Formed(t-h.start,.31);
                for(int i=0;i<19;i++){
                    double u=(t*.82+i*.618)%1*pull;
                    int x=arm.x+RoundPx((p.x-arm.x)*u+side*14*Math.Sin(Math.PI*u));
                    int y=arm.y+RoundPx((p.y-arm.y)*u+side*6*Math.Sin(14*u));
                    int w=RoundPx((3+Fleck(i)%11)*(1+power*.76));
                    BRect(x-w/2,y,w,2,FadeInk(i%4==0?BPLight:color,k*(.31+u*.67)));
                    if(i%4==0)BPixel(x,y+2,BPWhite);
                }
            }
            if(power<.70||ends.Count!=2)return;
            double cut=(power-.70)/.30;
            var left=BPos(ends[0].x,ends[0].y);var right=BPos(ends[1].x,ends[1].y);
            double from=SealedPortion(ends[0],t),to=1-SealedPortion(ends[1],t);
            for(int i=0;i<29;i++){
                double f=from+(to-from)*((t*.95+i*.618)%1);
                int x=RoundPx(left.x+(right.x-left.x)*f),y=RoundPx(left.y+(right.y-left.y)*f);
                int side=i%2==0?-1:1;
                int len=RoundPx(cut*(29+Fleck(i,frame/4)%66));
                BLine(x,y,x+side*8,y+side*len,FadeInk(HazardVoid,cut*.78),2);
            }
        }
    }
}
