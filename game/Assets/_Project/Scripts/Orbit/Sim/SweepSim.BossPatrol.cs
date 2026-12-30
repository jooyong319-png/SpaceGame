using System;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // Launch is a fraction of the movement interval. Cost is a fraction of a normal boss hit.
        public readonly struct PatrolAttack
        {
            public readonly double launch, flight, cost;
            public readonly string ko, en;
            public PatrolAttack(double launch, double flight, double cost, string ko, string en)
            {
                this.launch = launch; this.flight = flight; this.cost = cost;
                this.ko = ko; this.en = en;
            }
        }

        public const double PatrolWindup = .84;
        static readonly PatrolAttack[] PatrolAttacks = {
            new PatrolAttack(0,   StationFlight, StationCost,"미사일", "Missile"),
            new PatrolAttack(.22, 3.06, .30, "월면 기뢰", "Lunar mine"),
            new PatrolAttack(.40, 2.82, .30, "작살", "Harpoon"),
            new PatrolAttack(.24, 2.83, .30, "굴착탄", "Drill round"),
            new PatrolAttack(.34, 2.56, .40, "소용돌이", "Cyclone"),
            new PatrolAttack(.31, 2.73, .40, "얼음 고리", "Ice ring"),
            new PatrolAttack(.23, 2.91, .40, "추진탄", "Booster pod"),
            new PatrolAttack(.32, 2.66, .40, "전격탄", "Arc charge"),
            new PatrolAttack(.39, 2.51, .50, "운석", "Meteor"),
            new PatrolAttack(.34, 2.65, .50, "얼음 파편", "Ice shard"),
            new PatrolAttack(.29, 2.56, .50, "태양 불꽃", "Solar flare"),
            new PatrolAttack(.26, 2.60, .50, "균열 조각", "Rift shard")
        };
        public PatrolAttack Patrol => PatrolAttacks[BossRank];
        public bool PatrolVisible => Boss.patrolShot != null && BossCruising &&
            R.t >= Boss.patrolShot.launchTime - PatrolWindup;

        void AimPatrolShot(BossPatternTarget shot, double cx, double cy, double unit)
        {
            double dx = (shot.startX-cx)/unit, dy = (shot.startY-cy)/unit;
            // Shorten the long diagonal from the edge. A near-centre launch uses the
            // side opposite the ship's current heading, leaving the hull visible.
            int side = Math.Abs(dx)<76 ? (Boss.wakeX<0 ? -1 : 1) : (dx<0 ? 1 : -1);
            double x = side * (Math.Abs(dx)>220 ? 118 : 182);
            double y = dy < 0 ? 54 : -62;
            switch (SignatureFor(BossRank))
            {
                case BossPatternKind.MoonVault: y=66; break;
                case BossPatternKind.Sandstorm: y=72; x*=.82; break;
                case BossPatternKind.GreatSpot: y=25; break;
                case BossPatternKind.IceFall: y=78; x*=.77; break;
                case BossPatternKind.CometFall: y=64; break;
            }
            shot.endX = cx+x*unit;
            shot.endY = cy+y*unit;
            // Available headroom for the lob, fixed at launch even under camera shake.
            Boss.patrolLift = Math.Clamp(dy+132,0,85);
        }

        // Used both for the hitbox and to sample the wake along the actual flight path.
        public void PatrolPoint(BossPatternTarget q, double t, out double x, out double y)
        {
            double u=t, v=t, ox=0, oy=0;
            double sign=q.endX>q.startX?1:-1;
            double arch=4*t*(1-t);
            switch(SignatureFor(BossRank))
            {
                case BossPatternKind.MoonVault:
                    oy=-arch*Boss.patrolLift; v=t*t;
                    break;
                case BossPatternKind.Sandstorm:
                    // Drop out of the elevator first, then pull the cable taut.
                    u=t*t; v=1-(1-t)*(1-t); oy=24*arch;
                    break;
                case BossPatternKind.OreSeam:
                    oy=14*Math.Sin(t*6*Math.PI)*arch; u=.62*t+.38*t*t;
                    break;
                case BossPatternKind.GreatSpot:
                    ox=sign*56*Math.Sin(2*Math.PI*t)*arch;
                    oy=-65*Math.Cos(2*Math.PI*t)*arch;
                    break;
                case BossPatternKind.IceRing:
                    u=t*(1.68-.68*t);
                    oy=arch*(q.startY<q.endY?71:-71);
                    break;
                case BossPatternKind.EngineJump:
                    // Shed the pod into the wake. Ignite after the carrier clears it.
                    u=v=.16*t+.84*Math.Pow(Math.Max(0,(t-.18)/.82),1.35);
                    oy=22*arch;
                    break;
                case BossPatternKind.Thunder:
                    oy=46*arch*(2/Math.PI)*Math.Asin(Math.Sin(t*4*Math.PI));
                    break;
                case BossPatternKind.CometFall:
                    u=.34*t+.66*t*t; v=t*t;
                    oy=-Math.Min(36,Boss.patrolLift)*arch;
                    break;
                case BossPatternKind.IceFall:
                    u=t*(1.46-.46*t); v=t*t;
                    break;
                case BossPatternKind.SolarBurst:
                    u=1-(1-t)*(1-t); oy=arch*(q.startY<q.endY?-48:48);
                    break;
                case BossPatternKind.RiftTear:
                    oy=58*arch*Math.Sin(2*Math.PI*t);
                    ox=sign*25*arch*Math.Sin(4*Math.PI*t);
                    break;
            }
            x=q.startX+(q.endX-q.startX)*u+ox*Boss.patrolUnit;
            y=q.startY+(q.endY-q.startY)*v+oy*Boss.patrolUnit;
        }
    }
}
