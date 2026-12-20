using System;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public const int FrostLanceLimit = 6;
        public const double FrostLanceFlight = .18, FrostLanceAfter = .24;
        public double FrostSearchRadius => FrostR * 2.5;

        bool LanceTarget(Junk d) => !d.dead && !d.charged && !d.fuelDrop && !d.cargoCache
            && !BossObjective(d) && (d.sig != GateSig || GateReady);

        readonly Junk[] icefallTargets = new Junk[FrostLanceLimit];
        readonly double[] icefallDistances = new double[FrostLanceLimit];

        int LockIcefallTargets(double x, double y, double radius)
        {
            int count = 0;
            foreach (var d in R.junk)
            {
                if (!LanceTarget(d)) continue;
                double dx = x-d.x, dy = y-d.y, distance = dx*dx + dy*dy, edge = radius + JR(d);
                if (distance > edge*edge) continue;
                int next = count;
                // Stable for ties, even at the cutoff.
                while (next > 0 && icefallDistances[next-1] > distance)
                {
                    if (next < FrostLanceLimit)
                    {
                        icefallDistances[next] = icefallDistances[next-1];
                        icefallTargets[next] = icefallTargets[next-1];
                    }
                    next--;
                }
                if (next == FrostLanceLimit) continue;
                icefallDistances[next] = distance;
                icefallTargets[next] = d;
                count = Math.Min(FrostLanceLimit, count+1);
            }
            return count;
        }

        void CastFrostLances(double x, double y)
        {
            var r = R;
            double radius = FrostSearchRadius;
            Emit(SwEv.Awake, x, y, radius, 105);
            var tip = LaunchSide(5, x, y);
            Emit(SwEv.Laser, tip.x, tip.y, radius, 32 | 64 | 2, null, x, y);

            // Snapshot before Hit can spawn more junk. Only allocate the six committed lances.
            int count = LockIcefallTargets(x, y, radius);
            if (count == 0) return;
            int level = Lv("w_frz_u");
            bool crit = Rnd() < Crit;
            double power = Pow * UpgradeDamageScale(level) * FrostK * (1+.1*level) * (crit ? CritX : 1);
            int previous = dmgCat;
            dmgCat = 5;
            for (int i=0; i<count; i++)
            {
                var d = icefallTargets[i];
                icefallTargets[i] = null;
                var lance = new FrostLance {
                    target = d, x = d.x, y = d.y, slot = i,
                    started = r.t, arrival = r.t + .44 + .06*i
                };
                r.frostLances.Add(lance);
                double strength = power * (d.sig == GateSig ? 1+.2*level : 1);
                // Split the round-off once. The final upgrade must still matter at low base power.
                int total = Math.Max(2, (int)Math.Round(strength*1.35));
                int primer = (total+1)/2;
                lance.damage = total-primer;
                Hit(d, primer, 0, false);
                if (!d.dead) d.frz = ExtendedFreeze(d, FrostDuration);
            }
            dmgCat = previous;
            if (crit) Emit(SwEv.Crit,x,y-24);
            OnHit(1);
        }

        void TickFrostLances()
        {
            var r = R;
            for (int i=r.frostLances.Count-1; i>=0; i--)
            {
                var lance = r.frostLances[i];
                var d = lance.target;
                if (lance.landed)
                {
                    if (r.t-lance.arrival >= FrostLanceAfter) r.frostLances.RemoveAt(i);
                    continue;
                }
                if (!d.dead) { lance.x=d.x; lance.y=d.y; }
                if (r.t < lance.arrival) continue;
                lance.landed = true;
                Emit(SwEv.Shatter,lance.x,lance.y,0,3);
                if (!LanceTarget(d) || !r.junk.Contains(d)) continue;
                // Resolve against the current shield. Never fill the gauge from its own spears.
                int previous = dmgCat;
                bool wasAwake = awakening;
                dmgCat = 5;
                awakening = true;
                Hit(d, lance.damage, 0, false);
                awakening = wasAwake;
                dmgCat = previous;
            }
        }
    }
}
