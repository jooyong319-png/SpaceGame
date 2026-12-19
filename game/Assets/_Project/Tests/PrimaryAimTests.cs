using System;
using System.Linq;
using NUnit.Framework;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class PrimaryAimTests
    {
        const double X = 640, Y = 285;
        static SweepSim Flight(int level, int wide = 0, int ship = 0)
        {
            var s = new SweepSim(new SweepState { main = ship, gateWait = 2, runs = 4 }, new SweepMeta(), 14);
            void Level(string id, int value) => s.S.lv[Array.FindIndex(SweepSim.Nodes, n => n.id == id)] = value;
            Level("c_rad", level);
            Level("o_wide", wide);
            s.StartRun();
            s.R.t = 6;
            s.R.next = 0;
            s.R.junk.Clear();
            s.ManualFire = s.FireHeld = s.MouseHeld = true;
            return s;
        }

        static Junk Chip(SweepSim s, double offset)
        {
            var d = new Junk { id = ++s.R.idc, k = SweepSim.Chip, x = X + offset, y = Y,
                free = true, fade = 1, hp = 100, max = 100 };
            s.R.junk.Add(d);
            return d;
        }

        [TestCase(0, 0)]
        [TestCase(1, 0)]
        [TestCase(2, 0)]
        [TestCase(0, 20)]
        [TestCase(1, 20)]
        [TestCase(2, 20)]
        public void TriggerAndDamageShareTheContactEdge(int level, int wide)
        {
            var s = Flight(level, wide);
            double radius = level == 0 ? SweepSim.PickR : s.ClawR;
            if (wide == 0) Assert.That(radius, Is.EqualTo(new[] { 30, 40, 60 }[level]).Within(.001));
            double contact = radius + SweepSim.Types[SweepSim.Chip].r * s.JunkK;
            var d = Chip(s, contact + .1);
            double fuel = s.R.fuel, lastShot = s.R.lastShot;
            s.Tick(.01, X, Y, true, false);
            Assert.That(s.R.fuel, Is.EqualTo(fuel - SweepSim.FuelIdle * s.BaseBurnFactor * .01).Within(.00001));
            Assert.That(s.R.lastShot, Is.EqualTo(lastShot));
            Assert.That(s.R.next, Is.LessThanOrEqualTo(0));
            Assert.That(d.hp, Is.EqualTo(100));
            d.x -= .2;
            s.Tick(.01, X, Y, true, false);
            Assert.That(s.R.next, Is.Positive);
            Assert.That(d.hp, Is.LessThan(100));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void ClickIgnoresEmptySpaceAndUnhittableDebris(int level)
        {
            var s = Flight(level);
            s.ManualFire = false;
            double fuel = s.R.fuel;
            var charged = Chip(s, 0);
            charged.charged = true;
            Chip(s, 3).fade = .1;
            Chip(s, 6).dead = true;
            Assert.IsFalse(s.ClickShot(X, Y));
            Assert.That(s.R.fuel, Is.EqualTo(fuel));
            Assert.That(s.R.clickCd, Is.Zero);
            var far = Chip(s, 22);
            var near = Chip(s, 10);
            Assert.IsTrue(s.ClickShot(X, Y));
            Assert.That(near.hp, Is.LessThan(100));
            Assert.That(far.hp < 100, Is.EqualTo(level > 0));
            Assert.That(charged.hp, Is.EqualTo(100));
            Assert.That(fuel - s.R.fuel, Is.EqualTo(SweepSim.ClickFuel * s.BaseBurnFactor).Within(.00001));
        }

        [Test]
        public void FirstImpactEndsAtTheOnlyScrapAndCancelsEmptyTwin()
        {
            var s = Flight(0);
            s.S.lv[Array.FindIndex(SweepSim.Nodes, n => n.id == "c_twin")] = 1;
            var d = Chip(s, 27);
            d.hp = 1;
            s.Events.Clear();
            s.Tick(.01, X, Y, true, false);
            Assert.IsTrue(d.dead);
            var shot = s.Events.Single(ev => ev.kind == SwEv.Strike);
            Assert.That(shot.shot, Is.Zero);
            Assert.That(shot.x, Is.EqualTo(d.x));
            Assert.That(shot.y, Is.EqualTo(d.y));
        }

        [TestCase(SweepSim.MissileShip)]
        [TestCase(SweepSim.HarpoonShip)]
        public void AlternateHullChecksInitialLockBeforeChargingFuel(int ship)
        {
            var s = Flight(0, 0, ship);
            s.ManualFire = false;
            double reach = ship == SweepSim.MissileShip ? s.LockR : s.HarpoonGrab + SweepSim.Types[SweepSim.Chip].r * s.JunkK;
            var d = Chip(s, reach + .1);
            Assert.IsFalse(s.ClickShot(X, Y));
            d.x -= .2;
            Assert.IsTrue(s.ClickShot(X, Y));
            Assert.IsTrue(ship == SweepSim.MissileShip ? s.R.missiles.Count > 0 : d.hp < 100);
        }
    }
}
