using System;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        // Damage and the camera impulse are resolved by the simulation once per wave.
        // Each visible contact is drawn at the very same glass coordinate as its approach.
        void DrawSectorContact(BossPatternState b,double age,float fade)
        {
            var centre=new Vector2Int(bpW/2,bpH/2);
            var ink=SignatureColor;
            if(b.kind!=BossPatternKind.IceRing) {
                int thickness=GentleHazards?5:6+RoundPx(18*fade*fade);
                var edge=FadeInk(ink,.38*fade*FlashMul);
                BRect(0,0,bpW,thickness,edge);BRect(0,bpH-thickness,bpW,thickness,edge);
                BRect(0,thickness,thickness,bpH-2*thickness,edge);
                BRect(bpW-thickness,thickness,thickness,bpH-2*thickness,edge);
            }
            switch(b.kind) {
                case BossPatternKind.StationCore:
                    var hit=StationGlassPoint(b);
                    DrawCockpitContact(age,fade,hit);
                    DrawStationScorch(hit,(float)age,fade);
                    break;
                case BossPatternKind.Sandstorm:
                    ReflectAttack(centre,109,fade);
                    DrawCockpitContact(age,fade,centre);
                    DrillContact(centre,age,fade);
                    break;
                case BossPatternKind.OreSeam:
                    for(int i=0;i<3;i++){
                        var p=OreGlass(i);
                        ReflectAttack(p,93,fade);
                        DrawCockpitContact(age,fade,p,i==1?.76f:.46f,i+1);
                        if(age<.085) {
                            // Expand into the pane until it breaks. Never shrink back into orbit.
                            int r=(i==1?71:54)+RoundPx(age*138);
                            if(GentleHazards)r=35;
                            OreBoulder(p,r,i,1);
                        }
                        if(age<.31)CoreBurst(p.x,p.y,(float)age,24);
                        MetalSparks(p,(i-1)*1.4-1.57,age,BPGold,i,19,128);
                        if(age<.43) {
                            for(int j=0;j<13;j++){
                                double a=j*2.4+i*.4;
                                int d=RoundPx(Math.Sqrt(age/.43)*(35+Fleck(j,i)%92));
                                int x=p.x+RoundPx(Math.Cos(a)*d),y=p.y+RoundPx(Math.Sin(a)*d-age*age*218);
                                int r=RoundPx((1-age/.43)*(5+Fleck(j,i)%9));
                                if(r>=2) {
                                    var point=new Vector2Int(x,y);
                                    var offset=new Vector2Int(RoundPx(r*Math.Cos(a)),RoundPx(r*Math.Sin(a)));
                                    var side=new Vector2Int(offset.y/2,-offset.x/2);
                                    Facet(point+offset,point-offset,point+side,FadeInk(j%4==0?BPGold:BPSteel,fade));
                                    Facet(point+offset,point-offset,point-side,FadeInk(Carbon,fade));
                                }
                            }
                        }
                    }
                    break;
                case BossPatternKind.GreatSpot:
                    ReflectAttack(centre,109,fade);
                    DrawCockpitContact(age,fade,centre);
                    for(int j=-1;j<=1;j++) {
                        double t=age-Math.Abs(j)*.05;
                        int x=centre.x+j*45,y=centre.y+j*31;
                        CoreBurst(x,y,(float)t,j==0?73:49);
                        MetalSparks(new Vector2Int(x,y),1.55+j*2.12,t,ReactorHeat,j,31,206);
                    }
                    break;
                case BossPatternKind.IceRing:
                    IceDamageRim(age,b.lastFuelDamage);
                    for(int i=0;i<b.targets.Count;i++)if(!b.targets[i].done){
                        var p=IceImpact(i);
                        ReflectAttack(p,93,fade);
                        IceGlassCracks(p.x,p.y,i,age);
                        if(age<.53)IceScatter(p.x,p.y,GentleHazards?32:62,i,age);
                    }
                    break;
                case BossPatternKind.EngineJump:
                    for(int j=-1;j<=1;j++){
                        var p=EngineGlass(j);
                        ReflectAttack(p,93,fade);
                        DrawCockpitContact(age,fade,p,.63f,j+3);
                        PlasmaContact(p,j,age,fade,ink);
                    }
                    break;
            }
        }

        void DrillContact(Vector2Int tip,double age,float fade)
        {
            if(age>.46)return;
            // Six short scoring marks spiral outwards, with two opposing fans of filings.
            double t=Ramp(age,0,.18);
            for(int i=0;i<6;i++){
                var prev=tip;
                double a=i*1.047;
                for(int step=1;step<=8;step++) {
                    double d=t*step*(i%2==0?6:4);
                    double theta=a+.105*step;
                    var next=tip+new Vector2Int(RoundPx(d*Math.Cos(theta)),RoundPx(d*Math.Sin(theta)));
                    BLine(prev.x,prev.y,next.x,next.y,FadeInk(Rust,fade),6);
                    BLine(prev.x,prev.y,next.x,next.y,FadeInk(BPGold,fade),3);
                    if(age<.15)BLine(prev.x,prev.y,next.x,next.y,FadeInk(BPWhite,fade));
                    prev=next;
                }
                if(!GentleHazards)MetalSparks(prev,a+.97,age-.024*i,ReactorHeat,i,12,143);
            }
            for(int j=-1;j<=1;j+=2)
                MetalSparks(tip,j>0?.21:Math.PI+.21,age,ReactorGlow,28+j,26,GentleHazards?79:198);
            if(age<.14){
                int width=RoundPx((GentleHazards?51:98)*(1-age/.14));
                BLine(tip.x-width,tip.y-6,tip.x+width,tip.y+6,FadeInk(BPWhite,FlashMul),3);
            }
        }

        void PlasmaContact(Vector2Int p,int seed,double age,float fade,Color32 ink)
        {
            if(age>.44)return;
            for(int i=0;i<6;i++) {
                double angle=i*1.047+.4*seed;
                double range=(18+Fleck(i,seed)%48)*Math.Min(1,.27+age*4);
                var arc=p+new Vector2Int(RoundPx(range*Math.Cos(angle)),RoundPx(range*Math.Sin(angle)));
                BrokenWire(p,arc,seed*16+i,ink,fade);
            }
            if(age<.18){
                int w=RoundPx((1-age/.18)*55);
                BRect(p.x-w,p.y-2,2*w,5,FadeInk(ink,fade));
                BRect(p.x-w/2,p.y-1,w,3,FadeInk(BPWhite,fade));
            }
            MetalSparks(p,1.53-seed,age,ink,23+seed,18,117);
        }
    }
}
