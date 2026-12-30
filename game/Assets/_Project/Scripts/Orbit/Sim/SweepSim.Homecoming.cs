using System;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // A flight clock separate from fuel. Nothing the player equips can extend the ending.
        public const double HomeDuration = 36, EarthArrival = 20, SweepAt = 28, ClearAt = 32;
        public const double HomeHalf = 8.6;
        const double HomeUnits = HomeHalf * 100 / 540;
        const double HomeFocusY = EY - 45 * HomeUnits;
        public int HomeRank => R.t<=0 ? OrbitOrder.Length-1 : Math.Max(0, OrbitOrder.Length - 2 - (int)(R.t / HomeLeg));
        public static double HomeLeg => EarthArrival / (OrbitOrder.Length - 2);
        public double HomeFront => Math.Max(0, Math.Min(1, (R.t - SweepAt) / (ClearAt - SweepAt)));
        public bool HomeFlight => R.clean && !R.over;
        public bool HomeQuiet => HomeFlight && R.t >= ClearAt;
        public int HomeRemaining => R.junk.Count - R.packed.Count;
        bool LastGateCleared => !R.clean && !M.endless && M.cleanReady && R.launchGate != null && R.launchGate.dead;

        void HomeSpawn(bool initial)
        {
            bool belt = R.t >= EarthArrival - 1;
            var d = Spawn(-1, -1, -1, Rnd() < .032 ? Att.Gold : Att.None, false);
            d.hp = d.max = Math.Max(1, d.max / 2);
            d.fade = initial ? 1 : 0;
            if (belt)
            {
                double x = Rnd(-460,460);
                d.x = EX + x * HomeUnits;
                d.y = EY + (x*x / 2450 - 14 + Rnd(-73,73)) * HomeUnits;
            }
            else PlaceIncoming(d, initial);
        }

        void PlaceIncoming(Junk d, bool initial)
        {
            double angle = Rnd(0, Math.PI*2);
            double distance = initial ? Rnd(.2,1) : Rnd(.14,.53);
            d.x = EX + Math.Cos(angle)*distance*425*HomeUnits;
            d.y = HomeFocusY + Math.Sin(angle)*distance*187*HomeUnits;
        }

        void FlyHome(Junk d, double dt)
        {
            if (d.frz > 0) return;
            double x = (d.x - EX) / HomeUnits;
            double y = (d.y - HomeFocusY) / HomeUnits;
            if (R.t < EarthArrival - 1)
            {
                // Project out from the vanishing point. Return missed pieces to the far plane.
                double rate = .48 + .077 * (d.id % 5);
                d.x += x * HomeUnits * dt * rate;
                d.y += y * HomeUnits * dt * rate;
                if (Math.Abs(x) > 495 || y < -213 || y > 315)
                {
                    PlaceIncoming(d, false);
                    d.fade = 0;
                }
                return;
            }

            // Drift in a shallow band that follows the curvature of Earth.
            double lane = (d.id*37 % 145)-72;
            double target = 31 + lane + x*x/2450;
            d.y += (target - y)*Math.Min(1,dt*1.7)*HomeUnits;
            d.x += ((d.id%2==0 ? 1 : -1)*(9+d.id%11) - x*.072)*dt*HomeUnits;
        }

        void AdvanceHomeFlight(double dt)
        {
            var r = R;
            if (r.t < SweepAt)
            {
                bool approach = r.t >= EarthArrival - 1;
                int target = approach ? 320 : 146;
                r.refill = Math.Min(10, r.refill + dt*(approach ? 81 : 36));
                for (int n = Alive(); n < target && r.refill >= 1; n++, r.refill--)
                    HomeSpawn(false);
                return;
            }

            // Two fronts close on the last gap at the centre. Use the normal break events,
            // chain and rewards. Kill can append children, so only visit the original batch.
            double edge = 500 * (1 - HomeFront) * HomeUnits;
            for (int i=r.junk.Count-1; i>=0; --i)
            {
                var d = r.junk[i];
                if (!d.dead && Math.Abs(d.x-EX) >= edge) Kill(d,2,1);
            }
            r.RemoveSpentDebris();
        }

        bool HomeClock()
        {
            if (!HomeFlight) return false;
            R.fuel = R.max;
            R.chainT = 1.6;
            if (R.t < ClearAt) return false;
            // Cash in pieces already inside the black hole before the last wave.
            if (R.holding) Release(finishing:true);
            if (R.junk.Count > 0) AdvanceHomeFlight(0);
            R.pend.Clear();
            if (R.t >= HomeDuration) EndRun();
            return true;
        }
    }
}
