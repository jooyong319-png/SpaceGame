using System;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        static double OrbitRamp(double age,double start,double end){
          double p=Math.Clamp((age-start)/(end-start),0,1);
          return p*p*(3-2*p);
        }
        public double OrbitWarpTime => Boss.orbitWarp==null ? 0 : R.t-Boss.orbitWarp.foldAt;
        public bool OrbitWarpVisible => Boss.orbitWarp!=null && OrbitWarpTime<BossTeleportAt+.26;
        // Keep the shrinking hull hittable until it actually disappears.
        public bool OrbitWarpHidden => Boss.orbitWarp!=null && !Boss.orbitWarp.landed && OrbitWarpTime>=.16;
        OrbitWarp PickOrbitWarp(Junk gate){
          double unit=MountViewHalf*100/540;
          double cx=bossCameraHalf>0?bossCameraX:EX,cy=bossCameraHalf>0?bossCameraY:EY+ViewHalf*5;
          // Search outwards from the far side. Leave room for the hull and its next second of drift.
          double aim=gate.a+Math.PI*((Boss.encounterTurn&4)==0?.87:1.13);
          for(int n=0;n<32;n++){
            double angle=aim+(n%2==0?1:-1)*((n+1)/2)*(Math.PI/16);
            double x=EX+Math.Cos(angle)*gate.rr,y=EY+Math.Sin(angle)*gate.rr*Tilt;
            double dx=(x-gate.x)/unit,dy=(y-gate.y)/unit;
            if(dx*dx+dy*dy<165*165)continue;
            bool Clear(double a){
              double px=480+(EX+Math.Cos(a)*gate.rr-cx)/unit;
              double py=270+(EY+Math.Sin(a)*gate.rr*Tilt-cy)/unit;
              return px>=105 && px<=855 && py>=150 && py<=365 && (px>=418 || py<=284)
                  && (Math.Abs(px-480)>=110 || py<=302);
            }
            if(Clear(angle)&&Clear(angle+.17))
              return new OrbitWarp{foldAt=R.t+.36,angle=angle,x=x,y=y};
          }
          return null;
        }
        void TickStationWarp(Junk gate,BossPatternTarget shot){
          // Alternate a warp after the core and an uninterrupted pass after Charge.
          if(Boss.kind!=BossPatternKind.StationCore)return;
          var warp=Boss.orbitWarp;
          if(warp==null){
            if(StationAge<4.1 || R.t-shot.resolvedAt<.32 || Boss.cooldown<1.4)return;
            if(gate.frz>0 || Lv("z5_prison")>0 && R.t<R.prisonUntil)return;
            Boss.orbitWarp=PickOrbitWarp(gate);
            return;
          }
          if(warp.landed || OrbitWarpTime<BossTeleportAt)return;
          warp.landed=true;
          gate.a=warp.angle;
          Place(gate);
        }

        // Only the break after an attack belongs to the pilot. Preserve the opening,
        // every authored target, and the full stun and camera-return intervals.
        public bool BossCruising => BossPatternsEnabled && Boss.phase == 0 &&
            Boss.kind != BossPatternKind.None && BossRank > 0;

        void FlyBossLane(Junk gate, double dt, double oldX, double oldY, bool frozen)
        {
            Boss.wakeX = Boss.wakeY = 0;
            if (dt <= 0 || frozen)
            {
                gate.x = oldX;
                gate.y = oldY;
                return;
            }
            double duration = BossRecoverySeconds;
            double u = Math.Clamp(1 - (Boss.cooldown - dt) / duration, 0, 1);
            double Ramp(double start, double end) => OrbitRamp(u, start, end);
            double Burn(double a, double b, double c, double d) => Ramp(a,b) * (1 - Ramp(c,d));
            double envelope = Burn(0,.14,.84,1);
            double extra = 0, inward = 0, lift = 0;
            // Angular velocity is in radians per second. Radial excursions are fractions
            // of the original lane; lift is measured in native viewport pixels.
            switch (SignatureFor(BossRank))
            {
                case BossPatternKind.MoonVault:
                    // Two low-gravity hops. The second is shorter and lands more gently.
                    double hop = Burn(.01,.18,.24,.45), bounce = Burn(.46,.61,.66,.88);
                    lift = 85 * hop + 53 * bounce;
                    extra = .24 * hop + .15 * bounce;
                    break;
                case BossPatternKind.Sandstorm:
                    // Climb two elevator stops, coast along the rail, then descend.
                    lift = 51 * Burn(.04,.17,.65,.81) + 45 * Burn(.27,.41,.62,.78);
                    extra = -.14 * Burn(0,.06,.38,.46) + .33 * Burn(.38,.48,.59,.71);
                    break;
                case BossPatternKind.OreSeam:
                    // Short wind-up and two drill thrusts into the debris belt.
                    inward = .40 * Burn(.12,.23,.26,.43) + .48 * Burn(.52,.64,.68,.90);
                    extra = .33 * Burn(.30,.41,.47,.54) - .10 * inward;
                    break;
                case BossPatternKind.GreatSpot:
                    // Pick up speed inward through the eye and coast back out.
                    inward = .56 * Burn(.03,.54,.55,.96);
                    extra = 1.04 * inward;
                    break;
                case BossPatternKind.IceRing:
                    // Slide backwards on the inner ring, brake, then catch the outer lane.
                    extra = -.53 * Burn(0,.13,.54,.80) + .18 * Burn(.70,.86,.90,1);
                    inward = .25 * Burn(.04,.26,.60,.89);
                    break;
                case BossPatternKind.EngineJump:
                    // Long, quiet glides separated by two short engine burns.
                    extra = -.11 * envelope + .78 * Burn(.08,.15,.21,.30) + .69 * Burn(.54,.61,.69,.78);
                    inward = .18 * Burn(.10,.26,.56,.77);
                    break;
                case BossPatternKind.Thunder:
                    // Lightning changes direction at three distinct bends.
                    double zig = Burn(.04,.19,.20,.34) + Burn(.51,.65,.67,.82);
                    extra = .17 * envelope;
                    inward = .37 * zig;
                    lift = -42 * Burn(.26,.41,.44,.58);
                    break;
                case BossPatternKind.CometFall:
                    // Brief backswing before a single slingshot past the planet.
                    extra = -.34 * Burn(0,.09,.18,.32) + .64 * Burn(.31,.46,.58,.77);
                    inward = .39 * Burn(.19,.45,.48,.80);
                    break;
                case BossPatternKind.IceFall:
                    // A heavy comet follows a long descending arc, then rises upstream.
                    lift = -66 * Burn(.06,.39,.43,.73) + 26 * Burn(.57,.80,.83,.99);
                    extra = .22 * Burn(.05,.36,.51,.92);
                    break;
                case BossPatternKind.SolarBurst:
                    // Lean into two gusts, lose ground, and sail forward again.
                    double gust = Burn(.14,.23,.29,.39) + Burn(.59,.68,.75,.85);
                    extra = .23 * envelope - .77 * gust;
                    inward = .32 * envelope - .30 * gust;
                    break;
                case BossPatternKind.RiftTear:
                    // Cross the centre line twice in a tilted figure eight.
                    extra = .18 * envelope;
                    inward = .47 * envelope * Math.Pow(Math.Sin(2*Math.PI*u), 2);
                    lift = 44 * envelope * Math.Sin(4*Math.PI*u);
                    break;
            }
            gate.a += extra * dt;
            Place(gate);
            double unit = MountViewHalf * 100 / 540;
            gate.x += (EX - gate.x) * inward;
            gate.y += (EY - gate.y) * inward - lift * unit;

            // Ease out of the unmodified lane at both ends. Keep the central hull
            // clear of the health strip, chat and cannon during the manoeuvre.
            double cx = bossCameraHalf > 0 ? bossCameraX : EX;
            double cy = bossCameraHalf > 0 ? bossCameraY : EY + ViewHalf * 5;
            double x = 480 + (gate.x - cx) / unit, y = 270 + (gate.y - cy) / unit;
            double room = OrbitRamp(x,310,422);
            double bottom = 296 + 84 * room - 43 * (1 - OrbitRamp(Math.Abs(x-480),48,120));
            double top = 126 - 30 * OrbitRamp(Math.Abs(x-480),168,252);
            gate.y += (Math.Clamp(y,top,bottom) - y) * unit * envelope;
            // A thaw can resume halfway through a hop. Close the gap over several
            // frames instead of snapping to the current point of the curve.
            double dx = gate.x - oldX, dy = gate.y - oldY;
            double step = 240 * unit * dt;
            if (dx*dx + dy*dy > step*step)
            {
                double f = step / Math.Sqrt(dx*dx + dy*dy);
                gate.x = oldX + dx*f;
                gate.y = oldY + dy*f;
            }
            Boss.wakeX = (oldX - gate.x) / (dt * unit);
            Boss.wakeY = (gate.y - oldY) / (dt * unit);
        }
    }
}
