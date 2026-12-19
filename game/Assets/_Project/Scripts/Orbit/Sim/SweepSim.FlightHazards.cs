using System;

namespace SalvageRun.Orbit.Sim
{
    public enum HazardKind { Lightning = 8, Comet, Ice, Solar, Rift }

    // A warning may stay on screen while it is not a valid aim target (dormant vent or sealed end).
    public sealed class FlightHazard
    {
        public HazardKind kind;
        public int slot, hits, maxHits, sequence;
        public Junk conductor;
        public bool fragment, missed, discharged, split;
        public double x, y, startX, startY, endX, endY, start, duration, finish = -1, hitAt = -10;
        public double opensAt, sealedUntil, tracking, wakeAngle;
        public const double SealTime=1.65, TraceTime=.75;
        public const double LightningCharge=5.15, LightningTravel=.36;
        // A broken circuit never reaches full charge. The screen strike starts on the damage tick.
        public double LightningReach(double time)
        {
            if(!Active)time=Math.Min(time,finish);
            if(time>=start+duration)return 1;
            const double onset=.52, leader=.67;
            double age=Math.Max(0,time-start);
            if(age<LightningCharge)
            {
                double progress=Math.Max(0,age-onset)/(LightningCharge-onset);
                return leader*progress*(1.3-.3*progress);
            }
            double stroke=(age-LightningCharge)/LightningTravel;
            return leader+(1-leader)*stroke*stroke;
        }
        // Last position of each visible ice piece, in viewport pixels (Y positive down).
        public int IceOffsetX(int part) => hits==1?0:(part-1)*12;
        public int IceOffsetY(int part) => hits==1?0:part==1?-12:7;

        // The three-second intercept window ends before the surviving ice hits the glass.
        public const double IceTravel=.45;
        public bool IceIncoming(double time) => fragment && time>=start+duration;

        public bool Active => finish < 0;
        public bool CanAim(double time) => Active && time>=opensAt && time>=sealedUntil && !IceIncoming(time);
        public double Progress(double time) => Math.Max(0,Math.Min(1,(time-start)/duration));
        public int Radius(double time)
        {
            double t=Progress(time);
            switch(kind)
            {
                case HazardKind.Comet: return 17+(int)(14*t*t+66*Math.Pow(t,12));
                case HazardKind.Ice: return fragment ? 14 : 28;
                case HazardKind.Rift: return 16;
                case HazardKind.Solar: return 18;
                default: return 16;
            }
        }
    }

    public sealed partial class SweepSim
    {
        double HazardUnit => Boss.signature.unit;
        public static string HazardHint(HazardKind kind)
        {
            switch (kind)
            {
                case HazardKind.Lightning: return Loc.En ? "Break the three nodes in order" : "빛나는 잔해를 1 → 2 → 3 순서로 파괴";
                case HazardKind.Comet: return Loc.En ? "Track the comet head" : "혜성 머리를 따라 계속 사격";
                case HazardKind.Ice: return Loc.En ? "Hit before it splits" : "갈라지기 전에 세 번 사격";
                case HazardKind.Solar: return Loc.En ? "Shoot the bright flares in turn" : "밝아진 불꽃부터 차례로 사격";
                default: return Loc.En ? "Hit both ends in quick succession" : "균열 양끝을 연달아 사격";
            }
        }

        void SpawnHazards()
        {
            var r=R;
            var kind=SignatureHazard;
            double u=HazardUnit, cy=Boss.toY+10.8*u;
            int side=Rnd()<.5 ? 1 : -1;
            double y=Rnd(-92,-62), x=Rnd(96,163)*side;
            FlightHazard Add(double sx,double sy,double ex,double ey,double time,int hits=1)
            {
                var h=new FlightHazard {
                    kind=kind, slot=r.hazards.Count, start=r.t, duration=time, hits=hits, maxHits=hits,
                    x=EX+sx*u, y=cy+sy*u, startX=EX+sx*u, startY=cy+sy*u,
                    endX=EX+ex*u, endY=cy+ey*u
                };
                r.hazards.Add(h);
                return h;
            }
            switch(kind)
            {
                case HazardKind.Lightning:
                    // Borrow existing salvage so there is one visible body at each electrical contact.
                    for(int i=0;i<3;i++)
                    {
                        var h=Add((i-1)*185*side,i==1?-113:14+y*.35,0,0,Boss.duration);
                        AttachConductor(h,cy,u);
                    }
                    // A new random permutation per wave, independent of screen side or orbit density.
                    int first=(int)(Rnd()*3)%3, step=Rnd()<.5?1:2;
                    for(int n=0;n<3;n++)
                    {
                        var point=r.hazards[(first+n*step)%3];
                        point.sequence=n+1;
                        point.opensAt=n==0?r.t:double.PositiveInfinity;
                    }
                    break;
                case HazardKind.Comet:
                    Add(side*38,-49,side*85,44,Boss.duration);
                    break;
                case HazardKind.Ice:
                    Add(side*42,-111,side*73,-91,Boss.duration,3);
                    break;
                case HazardKind.Solar:
                    // The three vents share one deadline, but only the brightest loop can be cut.
                    double tilt=Rnd(-.15,.15);
                    for(int i=0;i<3;i++)
                    {
                        double angle=(i-1)*1.26*side+tilt;
                        double sx=Math.Sin(angle)*124,sy=-Math.Cos(angle)*113-9;
                        var h=Add(sx,sy,sx*1.21,sy*1.18,Boss.duration);
                        h.opensAt=i==0?r.t:double.PositiveInfinity;
                    }
                    break;
                case HazardKind.Rift:
                    double center=x*.11, rise=Rnd(25,48)*side;
                    Add(center-100,-13-rise,center-135,-13-rise,Boss.duration);
                    Add(center+100,-13+rise,center+135,-13+rise,Boss.duration);
                    break;
            }
            r.hazardWaves++;

            Emit(SwEv.HazardAlert,0,0,0,(int)kind,TraitLabel((int)kind));
        }

        void AttachConductor(FlightHazard h,double centerY,double unit)
        {
            Junk best=null;
            double distance=double.MaxValue;
            foreach(var d in R.junk)
            {
                if(d.dead || d.charged || d.free || d.fade<.8 || d.sig!=0 || d.BossConstruct ||
                    d.att!=Att.None || d.k==Fuel || d.k==Tank || Types[d.k].big || d.cargoCache)continue;
                double sx=(d.x-EX)/unit,sy=(d.y-centerY)/unit;
                if(Math.Abs(sx)>330 || sy< -142 || sy>38 || (Math.Abs(sx)<82 && sy> -82) ||
                    (sx< -132 && sy< -106))continue;
                double dx=(d.x-h.x)/unit,dy=(d.y-h.y)/unit;
                double score=dx*dx+dy*dy+(d.k==Chip?1800:0);
                if(score>110*110 || score>=distance)continue;
                bool close=false;
                foreach(var other in R.hazards)
                    if(other!=h && Math.Abs(d.x-other.x)<92*unit){close=true;break;}
                if(!close){best=d;distance=score;}
            }
            // A nearly empty orbit still has a playable chain.
            if(best==null)
            {
                double dx=h.x-EX,dy=(h.y-EY)/Tilt;
                best=Spawn(Sat,(Math.Atan2(dy,dx)+Math.PI*2)%(Math.PI*2),Math.Sqrt(dx*dx+dy*dy),Att.None,false);
                best.fade=1;
            }
            best.charged=true;
            h.conductor=best;
            h.x=h.startX=h.endX=best.x;
            h.y=h.startY=h.endY=best.y;
        }

        void SplitIce(FlightHazard h)
        {
            h.split=true;
            double u=HazardUnit;
            // Every early hit removes one lobe from the ice mass and one potential impact.
            for(int i=0;i<h.hits;i++)
            {
                int slot=(h.maxHits-h.hits+i)%3;
                double dx=(slot-1)*112*u,dy=(slot==1?-56:72)*u;
                double sx=h.x+h.IceOffsetX(slot)*u,sy=h.y+h.IceOffsetY(slot)*u;
                R.hazards.Add(new FlightHazard {
                    kind=HazardKind.Ice, fragment=true,slot=slot,start=R.t,duration=3,hits=1,maxHits=1,
                    x=sx,y=sy,startX=sx,startY=sy,endX=h.x+dx,endY=h.y+dy
                });
            }
            Emit(SwEv.HazardPulse,h.x,h.y,h.hits,(int)h.kind,Loc.En?"Break the shards":"얼음 파편 파괴");
        }

        void HazardTick(double dt,bool aiming)
        {
            var r=R;

            double damage=0;
            bool launchIce=false;
            for(int i=r.hazards.Count-1;i>=0;i--)
            {
                var h=r.hazards[i];
                if(!h.Active){if(h.kind!=HazardKind.Lightning && r.t-h.finish>.85)r.hazards.RemoveAt(i);continue;}
                double t=h.Progress(r.t);
                if(h.fragment)t=1-(1-t)*(1-t);
                h.x=h.startX+(h.endX-h.startX)*t;
                h.y=h.startY+(h.endY-h.startY)*t;
                if(h.kind==HazardKind.Comet)
                {
                    // Sling the comet out of the probe, then swing back toward the glass.
                    // Keep its tail aligned to the derivative, even at the turning point.
                    double a=Math.PI*t,side=Math.Sign(h.startX-EX);
                    double dx=side*204*HazardUnit,dy=57*HazardUnit;
                    h.x+=dx*Math.Sin(a);
                    h.y-=dy*Math.Sin(2*a);
                    h.wakeAngle=Math.Atan2(h.endY-h.startY-2*Math.PI*dy*Math.Cos(2*a),
                        h.startX-h.endX-Math.PI*dx*Math.Cos(a));
                }
                if(h.kind==HazardKind.Comet && t<1)
                {
                    bool tracking=!AutoControlling && aiming && (!ManualFire || FireHeld) && h.hitAt>=h.start &&
                        HazardAt(r.ax,r.ay)==h;
                    h.tracking=Math.Max(0,h.tracking+dt*(tracking?1:-1.6));
                    if(h.tracking>=FlightHazard.TraceTime)FinishIntercept(h);
                }
                if(h.kind==HazardKind.Rift && h.sealedUntil>0 && r.t>=h.sealedUntil)
                {
                    h.sealedUntil=0;
                    Emit(SwEv.HazardPulse,h.x,h.y,0,(int)h.kind,Loc.En?"Reopened":"균열 재개방");
                }
                if(h.kind==HazardKind.Lightning)
                {
                    // The last stroke can still be cut until it touches the cockpit.
                    if(h.LightningReach(r.t)<1)
                    {
                        double release=h.start+FlightHazard.LightningCharge;
                        if(h.CanAim(r.t) && r.t>=release && r.t-dt<release)
                            Emit(SwEv.HazardPulse,h.x,h.y,0,(int)h.kind);
                        continue;
                    }
                }
                else if(t<1)continue;
                if(h.fragment && r.t<h.start+h.duration+FlightHazard.IceTravel)
                {
                    // One launch cue for the wave. The fragments leave the aim plane together.
                    if(h.IceIncoming(r.t) && !h.IceIncoming(r.t-dt))launchIce=true;
                    continue;
                }
                h.finish=r.t;
                if(h.conductor!=null)h.conductor.charged=false;
                if(h.kind==HazardKind.Ice && !h.fragment){SplitIce(h);continue;}
                h.missed=true;
                // A wave has one cockpit impact. Every surviving shard is one third of a full hit.
                damage=h.kind==HazardKind.Ice ? damage+1.0/3 : 1;
            }
            if(launchIce)Emit(SwEv.HazardPulse,EX,EY,0,(int)HazardKind.Ice);
            if(damage<=0 || Boss.impacted)return;
            Boss.impacted=true;
            BossDamagePlayer(ShipX,ShipY,Math.Min(1,damage));
            r.hazardHitAt=r.t; r.hazardLoss=Boss.lastFuelDamage;
            Emit(SwEv.HazardImpact,EX,EY-55*HazardUnit,r.hazardLoss,(int)SignatureHazard);
        }

        FlightHazard HazardAt(double x,double y)
        {
            if(!IsOuterSignature || Boss.phase!=2 || AutoControlling)return null;
            foreach(var h in R.hazards)
            {
                if(!h.CanAim(R.t))continue;
                double dx=h.x-x,dy=h.y-y,reach=(h.Radius(R.t)+6)*HazardUnit;
                if(dx*dx+dy*dy<=reach*reach)return h;
            }
            return null;
        }

        bool InterceptHazard()
        {
            var h=HazardAt(R.ax,R.ay);
            if(h==null)return false;
            h.hitAt=R.t;
            Boss.signature.ConfirmHit(R);
            if(Ship==HarpoonShip)
            {
                if(HarpoonLog.Count>=32)HarpoonLog.RemoveAt(0);
                HarpoonLog.Add(new[] { ShipX, ShipY, h.x, h.y });
            }
            Emit(SwEv.Strike,h.x,h.y,Ship==HarpoonShip?1:h.Radius(R.t)*HazardUnit,1,"intercept");
            switch(h.kind)
            {
                case HazardKind.Comet:
                    // Sustained tracking fractures the core. Rapid clicks alone do not.
                    return true;
                case HazardKind.Rift:
                    h.sealedUntil=R.t+FlightHazard.SealTime;
                    foreach(var end in R.hazards)
                    {
                        if(end==h)continue;
                        if(end.sealedUntil<=R.t)
                        {
                            Emit(SwEv.HazardPulse,h.x,h.y,1,(int)h.kind,Loc.En?"Other end!":"반대쪽 사격!");
                            return true;
                        }
                        end.finish=R.t;
                    }
                    break;
                case HazardKind.Lightning:
                    h.conductor.charged=false;
                    if(!h.conductor.dead)Kill(h.conductor,0,1,true);
                    Boss.step=h.sequence;
                    foreach(var q in R.hazards)
                        if(q.sequence==h.sequence+1)q.opensAt=R.t+.08;
                    break;
                case HazardKind.Ice:
                    if(--h.hits>0)
                    {
                        Emit(SwEv.HazardPulse,h.x,h.y,h.hits,(int)h.kind);
                        return true;
                    }
                    break;
                case HazardKind.Solar:
                    foreach(var vent in R.hazards)
                        if(vent.slot==h.slot+1)vent.opensAt=R.t+.18;
                    break;
            }
            FinishIntercept(h);
            return true;
        }

        void FinishIntercept(FlightHazard h)
        {
            h.finish=R.t;
            Emit(SwEv.HazardBreak,h.x,h.y,h.slot,(int)h.kind);
        }
    }
}
