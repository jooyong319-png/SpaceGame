using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        static readonly Color32 Alloy=new Color32(107,138,158,255),Rust=new Color32(147,67,31,255),Carbon=new Color32(43,37,48,255);

        float MoonLift(BossPatternState b) => b.phase==3&&b.success?1-Ramp(b.t,.12,.43):(float)sim.MoonOpening;
        void DrawMoonVault(BossPatternState b,Vector2Int c)
        {
            float k=Ramp(SectorPose(b),.78,1);
            float lift=MoonLift(b);
            if(k<=0)return;
            bool shield=b.phase==3&&!b.success;
            int w=RoundPx(13*lift*k);
            int time=(int)(sim.R.t*19);
            // Recessed piston and telescopic collars in the split of the original lander.
            if(w>0){
                for(int j=0;j<25;j++){
                    int y=c.y+66-4*j;
                    BRect(c.x-w,y,2*w,4,BPInk);
                    BRect(c.x-w,y+1,2*w,2,j%4==0?BPSteel:Carbon);
                    if(j%4==0)BRect(c.x-1,y+1,3,2,BPGold);
                }
                for(int i=-1;i<=1;i+=2){
                    int end=c.x+i*(w+11);
                    for(int j=0;j<2;j++){
                        int y=c.y+38-j*49;
                        BLine(c.x,y,end,y,Carbon,10);BLine(c.x,y+1,end,y+1,Alloy,5);
                        BLine(c.x,y+2,end,y+2,BPLight);
                        BLine(end,y-7,end,y+7,BPInk,9);
                        BLine(end,y-6,end,y+6,Rust,6);
                        BLine(end-i*2,y-5,end-i*2,y+5,BPGold,2);
                        BRect(end-1,y-1,3,3,Carbon);
                    }
                }
            }
            for(int i=0;i<2;i++){
                var q=b.targets[i];
                var p=BPos(q.x,q.y);
                int side=i==0?-1:1;
                int x=c.x+side*(45+w),y=c.y-32;
                if(k>=.999f && b.phase==2 && sim.MoonExposed){x=p.x;y=p.y;}
                var root=new Vector2Int(x,y);
                bool burning=!q.done && sim.MoonExposed;
                if(burning){
                    double vibration=GentleHazards?0:Math.Sin(time*1.81+i)*.044;
                    Jet(root,-Math.PI*.5+vibration,13,74+(int)(b.t*5),ReactorHeat,i);
                }
                float hot=q.done?0:lift;
                int spread=RoundPx(13*hot*k);
                for(int row=-14;row<=17;row++){
                    int r=RoundPx(k*(row>9?18-(row-9)/2:row<0?15-row/3:15));
                    if(r<2)continue;
                    int gap=Math.Min(r-1,spread);
                    bool band=row==9 || row==10 || row==-10 || row==-11;
                    BRect(x-r-1,y+row,2*r+2,1,BPInk);
                    if(gap>0)BRect(x-gap,y+row,2*gap,1,burning?ReactorHeat:Rust);
                    if(gap>1&&burning&&row<8)
                        BRect(x-gap+2,y+row,2*gap-4,1,row<3?BPWhite:ReactorGlow);
                    for(int s=-1;s<=1;s+=2){
                        int u=x+s*gap;
                        int width=r-gap;
                        Color32 metal=band?Carbon:row>=12?Alloy:q.done?Carbon:s>0?BPSteel:Alloy;
                        BRect(s<0?x-r:u,y+row,width,1,metal);
                        BRect(u-(s<0?2:0),y+row,2,1,q.done?BPInk:burning?BPGold:BPLight);
                        if(!band&&width>5)BPixel(x+(r-2)*s,y+row,q.done?Rust:BPLight);
                    }
                }
                if(q.done){
                    double age=sim.R.t-q.resolvedAt;
                    for(int j=-RoundPx(7*k);j<RoundPx(7*k);j++){
                        int half=Math.Max(1,RoundPx(k*9)-Math.Abs(j)+Fleck(j+8,i)%3);
                        BRect(x-half,y+j,half*2,1,BPInk);
                        if(j%3==0)BRect(x-half,y+j,4,1,age<.45?ReactorHeat:Rust);
                    }
                    if(age<.5)MetalSparks(p,-Math.PI/2,age,ReactorHeat,i,22,66);
                    else if(!GentleHazards)MetalSparks(root,-Math.PI/2,age%.9,BPGold,i,4,20);
                    CoreBurst(p.x,p.y,(float)age,32);
                }else if(burning){
                    BRect(x-11,y-14,23,6,ReactorGlow);
                    BRect(x-7,y-18,14,19,BPWhite);
                    BRect(x-24,y,49,1,FadeInk(ReactorGlow,.85));
                }else if((shield || sim.MoonLocking) && k>.86){
                    double press=shield?1:Ramp(b.t-b.duration,-.46,-.02);
                    int gap=RoundPx((1-press)*12);
                    BRect(x-13,y-6,26,13,Carbon);
                    BRect(x-12,y-4,12-gap,9,BPLight);
                    BRect(x+gap,y-4,12-gap,9,Alloy);
                }else if(b.phase==2){
                    // The lights preheat in sequence. Only the exposed throat accepts hits.
                    double prep=b.t%SweepSim.MoonCycle;
                    double charge=prep<.5?prep/.5:prep>1.7?(prep-1.7)*.9:0;
                    for(int j=0;j<3;j++){
                        BRect(x-11+j*8,y+3,6,4,Carbon);
                        BRect(x-10+j*8,y+4,4,2,charge>(j+1)*.23?BPGold:Alloy);
                    }
                    if(q.hit>0)MetalSparks(root,-1.1,.14-q.hit,BPLight,i,6,28);
                }
            }
            if(shield && b.t<.62){
                float f=Ramp(b.t,.06,.62);
                int y=RoundPx(73-126*f);
                int r=RoundPx(Math.Sqrt(Math.Max(0,66*66-(y-10)*(y-10))));
                if(!GentleHazards && r>0) {
                    BRect(c.x-r,c.y+y,2*r,3,FadeInk(BPLight,.64*FlashMul));
                    BRect(c.x-r,c.y+y+3,2*r,1,FadeInk(BPWhite,.85*FlashMul));
                }
            }
        }

        void DrawDrill(BossPatternState b,Vector2Int c)
        {
            if(b.phase==3&&b.success) {
                for(int i=-1;i<=1;i+=2) {
                    var piece=c+new Vector2Int(i*14,14);
                    MetalSparks(piece,i==1?.48:Math.PI-.48,b.t,ReactorHeat,i,26,110);
                    for(int j=0;j<5 && b.t<.51;j++){
                        double throwProgress=1-Math.Pow(1-b.t/.51,2);
                        int x=piece.x+i*RoundPx(throwProgress*(35+Fleck(j,i)%73));
                        int y=piece.y+RoundPx(throwProgress*(Fleck(j)%76-24)-b.t*b.t*272);
                        int r=RoundPx((1-throwProgress)*11+2);
                        BLine(x-r,y,x+r,y+i*r,Carbon,5);
                        BLine(x-r,y+1,x+r,y+i*r+1,j%2==0?Rust:BPGold,2);
                    }
                }
                CoreBurst(c.x,c.y,(float)b.t,38);
                return;
            }
            float f=Dive(b);
            if(b.phase==3&&b.t>sim.BossImpactAt+.09)return;
            var tip=drillCentre;
            if(f>.01)ReflectAttack(tip,53+f*45,f);
            double t=sim.R.t;
            double pressure=b.phase==1?0:b.phase==2?b.t/b.duration:1;
            double cycle=b.phase==2?b.t:b.phase==3?b.duration+b.t:0;
            double spinClock=cycle*(15+7*cycle/b.duration);
            for(int i=0;i<(GentleHazards?32:64);i++) {
                double v=(i*.618+cycle*(.48+.22*cycle/b.duration))%1;
                int s=i%2==0?-1:1;
                int u=tip.x+s*RoundPx(37+v*(122+pressure*80));
                int y=tip.y+RoundPx((Fleck(i)%124-61)*(1-v*.36)+v*v*104);
                int len=RoundPx((6+22*pressure+f*62)*(1-v*.54));
                BLine(u,y,u+s*len,y+RoundPx(len*v),FadeInk(i%5==0?BPGold:i%3==0?ReactorHeat:Rust,(1-v)*SectorPose(b)),1+i%4);
            }
            // Follow the original ribs rather than drawing a second cone on the hull.
            float scale=(1+f*(GentleHazards?.35f:1.18f))*Ramp(SectorPose(b),.6,1);
            if(scale<=.01f)return;
            for(int j=0;j<=10;j++) {
                int y=tip.y+RoundPx((21-j*5)*scale);
                int x=tip.x+RoundPx((4-j*.66)*scale);
                int r=RoundPx((22-j*1.72)*scale);
                int skew=RoundPx(4*scale);
                double spin=.5-.46*Math.Sin(spinClock*(GentleHazards?.48:1)+j*.70);
                int offset=RoundPx(1.5*r*spin);
                int sx=x-r+offset,sy=y-skew+RoundPx(1.5*skew*spin);
                BLine(x-r,y-skew,x+r,y+skew,b.step==0?new Color32(255,61,21,255):BPGold,RoundPx(2*scale));
                BLine(sx,sy,sx+r/2,sy+skew/2,ReactorGlow,RoundPx(2*scale)+1);
                BRect(x-r-1,y-skew,3,2,BPGold);
                BRect(x+r-1,y+skew,3,2,ReactorGlow);
            }
            for(int i=-1;i<=1;i+=2){
                var side=tip+new Vector2Int(i*RoundPx(25*scale),RoundPx((20+i*4)*scale));
                Jet(side,i==1?.37:Math.PI-.37,5,RoundPx((32+23*pressure)*scale),ReactorHeat,i);
            }
            var q=b.targets[0];
            if(b.step>0) {
                MetalSparks(tip,-.31,t-q.resolvedAt,ReactorGlow,4,18,73);
                int x=tip.x+6,y=tip.y;
                for(int j=0;j<6;j++) {
                    int u=x+Fleck(j,16)%11-6,v=y+4;
                    BLine(x,y,u,v,BPInk,4); BLine(x+1,y,u+1,v,ReactorHeat,2);
                    x=u;y=v;
                }
            }
            if(pressure>.74) {
                for(int i=-1;i<=1;i+=2){
                    var collar=tip+new Vector2Int(i*22,20+i*5);
                    MetalSparks(collar,i==1?.45:Math.PI-.45,cycle%.37,BPGold,i,9,74);
                }
            }
        }

    }
}
