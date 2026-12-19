using System;

namespace SalvageRun.Orbit.Sim
{
    public sealed class SignatureState
    {
        public double unit, progress, ready, aimX, aimY, angle, resolvedTime;
        public double counterAt {get;private set;} = double.NegativeInfinity;
        double counterX,counterY;

        public void ConfirmHit(SweepRun run)
        {
            counterAt=run.t;counterX=run.ax;counterY=run.ay;
        }
        public bool JustHit(SweepRun run,double x,double y)
        {
            double dx=x-counterX,dy=y-counterY,limit=24*unit;
            return run.t-counterAt<.115 && dx*dx+dy*dy<limit*limit;
        }
        public void ResetHit() => counterAt=double.NegativeInfinity;
        public bool dragging, framed;
        public int direction, last;
    }

    public sealed partial class SweepSim
    {
        static readonly BossPatternKind[] Signatures = {
            BossPatternKind.StationCore, BossPatternKind.MoonVault, BossPatternKind.Sandstorm,
            BossPatternKind.OreSeam, BossPatternKind.GreatSpot, BossPatternKind.IceRing,
            BossPatternKind.EngineJump, BossPatternKind.Thunder, BossPatternKind.CometFall,
            BossPatternKind.IceFall, BossPatternKind.SolarBurst, BossPatternKind.RiftTear
        };
        static readonly double[] SignatureTimes = {5.5,5.7,5.4,7,6,5.5,7,FlightHazard.LightningCharge+FlightHazard.LightningTravel,4.4,2.35,4.8,4.6};
        public const int CoreHits=3;
        public const double StunSeconds=2.4;
        public const double StunMultiplier=1.85;
        public double StaggerPower => BossRank>=9 ? 3.25 : BossRank>=7 ? 2.55 : StunMultiplier;
        public static BossPatternKind SignatureFor(int zone) => Signatures[Math.Max(0,Math.Min(zone,Signatures.Length-1))];
        public bool SignatureActive => Boss.phase>0 && Boss.kind>=BossPatternKind.StationCore;
        public bool IsOuterSignature => SignatureActive && Boss.kind>=BossPatternKind.Thunder;
        public bool BossStunned => SignatureActive && Boss.phase==3 && Boss.success && Boss.t<StunSeconds && !R.over;
        // The objective can still be damaged. Ordinary movement never raises this shield.
        public bool SignatureArmor => BossPatternsEnabled && (Boss.phase==1 || Boss.phase==2) &&
            (SignatureActive || Boss.kind==BossPatternKind.Charge || Boss.kind==BossPatternKind.Targets);
        public const double EngineTransit=.40;
        public const int EngineStops=3;
        public int EngineIndex => Math.Min(Boss.step,EngineStops-1);
        public bool EngineVisible => Boss.phase==2 && Boss.t>=Boss.signature.ready;
        public const double MoonCycle=1.9;
        public double MoonOpening {
            get {
                if (Boss.phase!=2) return 0;
                double t=Boss.t%MoonCycle;
                return Math.Max(0,Math.Min(1,Math.Min((t-.26)/.31,(1.68-t)/.31)));
            }
        }
        public bool MoonExposed => MoonOpening>=.8;
        public bool MoonLocking => Boss.phase==2 && Boss.duration-Boss.t<MoonCycle*.5 && !MoonExposed;
        public double RingPhase(int i) => Boss.signature.angle+i*Math.PI*2/3+Boss.t*.70;
        public double RingSize => 88+Math.Min(1,Boss.t/Boss.duration)*60;
        public string SignatureHint
        {
            get {
                if(Boss.kind==BossPatternKind.IceFall) {
                    foreach(var h in R.hazards)
                        if(h.Active && h.fragment)
                            return h.IceIncoming(R.t)
                                ? (Loc.En?"Brace for impact":"파편 충돌 임박")
                                : (Loc.En?"Shoot the remaining shards":"남은 얼음 파편 요격");
                }
                return SignatureInstruction(Boss.kind);
            }
        }

        // Report the exact next part, independent of gun cooldown. Preview and hit testing
        // use the same distances, including overlapping neighbours at either end of a seam.
        public bool NextSeamPoint(int index) => Boss.step==0 ? index==0 || index==Boss.targets.Count-1 :
            index==(Boss.signature.direction>0 ? Boss.step : Boss.targets.Count-1-Boss.step);

        public bool CanCounterAt(double x,double y)
        {
            if(!SignatureActive || Boss.phase!=2 || AutoControlling || R.over || R.fuel<=0)return false;
            if(IsOuterSignature)return HazardAt(x,y)!=null;
            if(Boss.kind==BossPatternKind.MoonVault && !MoonExposed)return false;
            return SignaturePoint(x,y,true)>=0;
        }

        public static string SignatureInstruction(BossPatternKind kind)
        {
            switch(kind) {
                case BossPatternKind.StationCore: return Loc.En?"Shoot the core 3 times":"중앙 동력로를 세 번 사격";
                case BossPatternKind.MoonVault: return Loc.En?"Hit both glowing thrusters":"열릴 때 양쪽 분사구 사격";
                case BossPatternKind.Sandstorm: return Loc.En?"Shoot the red drill twice":"붉은 드릴 두 번 사격";
                case BossPatternKind.OreSeam: return Loc.En?"Drag from either gold tip":"금빛 끝에서 반대쪽까지 드래그";
                case BossPatternKind.GreatSpot: return Loc.En?"Keep firing into the eye":"소용돌이 중심에 집중 사격";
                case BossPatternKind.IceRing: return Loc.En?"Break two orbiting crystals":"회전하는 얼음 두 개 파괴";
                case BossPatternKind.EngineJump: return Loc.En?"Hit the engine at each stop":"멈출 때마다 추진기 사격";
                default: return kind>=BossPatternKind.Thunder ? HazardHint(HazardFor(kind)) : "";
            }
        }
        static HazardKind HazardFor(BossPatternKind kind) => (HazardKind)((int)HazardKind.Lightning+(int)kind-(int)BossPatternKind.Thunder);
        HazardKind SignatureHazard => HazardFor(Boss.kind);

        void ClearSignature()
        {
            foreach(var hazard in R.hazards) if(hazard.conductor!=null)hazard.conductor.charged=false;
            R.hazards.Clear();
            Boss.signature.dragging=false;
        }
        void BeginSignature()
        {
            var b=Boss;
            var state=b.signature;
            b.toX=EX;b.toY=EY+10;
            b.duration=SignatureTimes[Array.IndexOf(Signatures,b.kind)];
            state.ResetHit();
            state.progress=state.ready=state.resolvedTime=0;state.last=-1;state.direction=0;
            state.framed=false;
            state.unit=ViewHalf*100/540;
            state.angle=Rnd(0,Math.PI*2);
            void Point(double x,double y,double radius) {
                // Relative offsets on the native 960x540 plane. Capture the composed camera once.
                b.targets.Add(new BossPatternTarget{startX=x,startY=y,radius=radius});
            }
            switch(b.kind) {
                case BossPatternKind.StationCore:
                    Point(0,0,36);
                    break;
                case BossPatternKind.MoonVault:
                    Point(-58,32,28);Point(58,32,28);break;
                case BossPatternKind.Sandstorm: Point((rng.Next(2)==0?-1:1)*Rnd(106,188),Rnd(24,60),43);break;
                case BossPatternKind.OreSeam:
                    for(int i=0;i<9;i++)Point((i-4)*22,45+Math.Sin(state.angle+i*1.54)*8,17);
                    break;
                case BossPatternKind.GreatSpot: Point(0,0,38);break;
                case BossPatternKind.IceRing: for(int i=0;i<3;i++)Point(0,0,25);break;
                case BossPatternKind.EngineJump:
                    int side=rng.Next(2)==0?1:-1;
                    Point(side*Rnd(120,178),Rnd(-52,2),34);
                    Point(-side*Rnd(135,183),Rnd(6,55),34);
                    Point(side*Rnd(50,112),Rnd(42,80),34);
                    break;
            }
            PlaceSignature();
        }
        public void SetSignatureFrameView(double half)
        {
            if(!SignatureActive || Boss.phase!=1 || Boss.signature.framed || half<=0)return;
            Boss.signature.unit=half*100/540;Boss.signature.framed=true;
            PlaceSignature();
        }
        void PlaceSignature()
        {
            var b=Boss;double unit=b.signature.unit;
            for(int i=0;i<b.targets.Count;i++) {
                var p=b.targets[i];
                if(b.kind==BossPatternKind.IceRing) {
                    p.startX=Math.Cos(RingPhase(i))*RingSize;
                    p.startY=Math.Sin(RingPhase(i))*RingSize*.83;
                }
                p.x=b.toX+p.startX*unit;p.y=b.toY+p.startY*unit;
            }
        }
        // The camera keeps the centre. Move the actual body and its hitbox together.
        void ArriveAtFlank(Junk gate)
        {
            if(Boss.kind!=BossPatternKind.Sandstorm && Boss.kind!=BossPatternKind.EngineJump)return;
            var pos=Boss.targets[0];
            double u=Math.Max(0,Math.Min(1,(Boss.t/BossEntrySeconds-.44)/.56));
            u=u*u*(3-2*u);
            gate.x+=(pos.x-Boss.toX)*u;gate.y+=(pos.y-Boss.toY)*u;
        }

        void StartSignatureResponse(Junk gate)
        {
            PlaceSignature();
            if(IsOuterSignature)SpawnHazards();
        }
        int SignaturePoint(double x,double y,bool nextOnly=false)
        {
            if(!SignatureActive || Boss.phase!=2 || AutoControlling || IsOuterSignature)return -1;
            for(int i=0;i<Boss.targets.Count;i++){
                if(Boss.kind==BossPatternKind.EngineJump && (i!=EngineIndex || !EngineVisible))continue;
                if(nextOnly && Boss.kind==BossPatternKind.OreSeam && !NextSeamPoint(i))continue;
                var q=Boss.targets[i];
                double dx=q.x-x,dy=q.y-y,r=q.radius*Boss.signature.unit;
                if(!q.done && dx*dx+dy*dy<=r*r)return i;
            }
            return -1;
        }
        // The three hulls share the same direct shot event. Secondary procs cannot solve a pattern.
        bool InterceptSignature()
        {
            int i=SignaturePoint(R.ax,R.ay);
            if(i<0)return false;
            var b=Boss;var q=b.targets[i];
            if(Ship==HarpoonShip) {
                if(HarpoonLog.Count>=32)HarpoonLog.RemoveAt(0);
                HarpoonLog.Add(new[]{ShipX,ShipY,q.x,q.y});
            }
            Emit(SwEv.Strike,R.ax,R.ay,Ship==HarpoonShip?1:q.radius*b.signature.unit,1,"intercept");
            if(b.kind==BossPatternKind.OreSeam)return true;
            if(b.kind==BossPatternKind.StationCore) {
                // A twin shot is one impact. Every starting hull can break the core by holding fire.
                if(b.t<b.signature.ready)return true;
                b.signature.ready=b.t+.15;
                q.hit=.19;q.resolvedAt=R.t;
                b.signature.ConfirmHit(R);
                b.step++;
                if(b.step>=CoreHits){q.done=true;BossResolve(true);}
                return true;
            }
            q.hit=.14;
            if(b.kind==BossPatternKind.GreatSpot){b.signature.ConfirmHit(R);return true;}
            if(b.kind==BossPatternKind.MoonVault && !MoonExposed)return true;
            int needed=1;
            switch(b.kind) {
                case BossPatternKind.MoonVault:
                case BossPatternKind.IceRing: needed=2;break;
                case BossPatternKind.Sandstorm:
                    if(b.t<b.signature.ready)return true;
                    b.signature.ready=b.t+.18;needed=2;break;
                case BossPatternKind.EngineJump:
                    b.signature.ready=b.t+EngineTransit;needed=EngineStops;break;
            }
            b.step++;
            q.done=b.kind!=BossPatternKind.Sandstorm || b.step==needed;
            if(b.kind==BossPatternKind.IceRing) {
                // Record the point of fracture independently of the continuing orbit.
                q.endX=q.x;q.endY=q.y;
            }
            q.resolvedAt=R.t;b.signature.last=i;b.signature.ConfirmHit(R);
            if(b.step==needed)BossResolve(true);
            return true;
        }

        void TraceOre(bool firing)
        {
            var b=Boss;var s=b.signature;
            if(!firing){s.dragging=false;return;}
            double x=R.ax,y=R.ay;
            if(!s.dragging){s.aimX=x;s.aimY=y;}
            s.dragging=true;
            int end=b.targets.Count-1;
            if(b.step==0) {
                int start=SignaturePoint(x,y,true);
                if(start==0 || start==end)s.direction=start==0?1:-1;
            }
            // A fast swipe may cross several adjacent veins in the same rendered frame.
            while(s.direction!=0 && b.step<=end) {
                int i=s.direction>0?b.step:end-b.step;
                var q=b.targets[i];
                double radius=q.radius*s.unit;
                if(SegmentDistance2(q.x,q.y,s.aimX,s.aimY,x,y)>radius*radius)break;
                q.done=true;q.hit=.24;q.resolvedAt=R.t;b.step++;s.last=i;s.ConfirmHit(R);
            }
            s.aimX=x;s.aimY=y;
            if(b.step<=end)return;
            double bonus=Math.Max(1,Math.Round(Math.Min(IncomeBonusBase,ReviewedRunIncome[Rank])*.05));
            Pay(null,0,bonus,b.toX,b.toY-64*s.unit,true);
            BossResolve(true);
        }

        void TickSignature(Junk gate,double dt,bool aim)
        {
            var b=Boss;var s=b.signature;
            if(IsOuterSignature) {
                HazardTick(dt,aim);
                if(b.phase==2 && !R.hazards.Exists(h=>h.Active))BossResolve(!b.impacted);
                return;
            }
            bool firing=aim && !AutoControlling && (!ManualFire||FireHeld) && R.fuel>0;
            switch(b.kind) {
                case BossPatternKind.EngineJump:
                    if(b.step>0) {
                        var from=b.targets[b.step-1];var to=b.targets[b.step];
                        double u=1-Math.Max(0,Math.Min(1,(s.ready-b.t)/EngineTransit));
                        u=u*u*(3-2*u);
                        gate.x=from.x+(to.x-from.x)*u;
                        gate.y=from.y+(to.y-from.y)*u;
                    }
                    break;
                case BossPatternKind.IceRing: PlaceSignature();break;
                case BossPatternKind.OreSeam: TraceOre(firing);break;
                case BossPatternKind.GreatSpot:
                    bool driving=firing && SignaturePoint(R.ax,R.ay)==0;
                    s.progress=Math.Min(1,Math.Max(0,s.progress+dt*(driving?.46:-.21)));
                    if(s.progress>=1){b.step=1;BossResolve(true);}
                    break;
            }
            if(b.phase==2 && b.t>=b.duration)BossResolve(false);
        }
    }
}
