using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class EarthMoonSkillTests
    {
        static int I(string id) => Array.FindIndex(SweepSim.Nodes, n => n.id == id);
        static SweepSim New() => new SweepSim(new SweepState { main = 0, cash = 1e8 }, new SweepMeta(), 11);
        static void Land(SweepSim sim)
        {
            sim.R.fuel = 0;
            for (int frame=0; frame<60 && !sim.R.over; frame++) sim.Tick(.05,480,300,false,false);
            Assert.That(sim.R.over);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void FirstRunCoversOneUpgradeOnlyOnce(int ship)
        {
            var sim = new SweepSim(new SweepState {main=ship},new SweepMeta {bestZone=6},11);
            sim.StartRun(); Land(sim);
            Assert.That(sim.S.cash, Is.EqualTo(sim.TileCost(I("c_pow"))));
            Assert.That(sim.BuyTile(I("c_pow")));
            sim.StartRun(); Land(sim);
            Assert.That(sim.CompletedRun.firstGrant,Is.Zero);
            Assert.That(sim.S.cash, Is.Zero);
        }

        [TestCase(0, 1, 40)]
        [TestCase(11, 1, 29)]
        [TestCase(70, 1, 0)]
        [TestCase(0, 0, 0)]
        public void SecondSortieCoversOnlyTheMissingCostOfTheFirstChoice(int balance, int salvaged, int expected)
        {
            var sim = new SweepSim(new SweepState { main=0 }, new SweepMeta(), 11);
            sim.StartRun(); Land(sim);
            Assert.That(sim.BuyTile(I("c_pow")), Is.True);
            sim.S.cash = balance;
            sim.StartRun();
            sim.R.broke = salvaged;
            Land(sim);
            Assert.That(sim.CompletedRun.refitGrant, Is.EqualTo(expected));
            Assert.That(sim.CompletedRun.payout, Is.EqualTo(expected));
            Assert.That(sim.S.cash, Is.EqualTo(balance + expected));
            if (salvaged > 0) Assert.That(sim.State(I("c_rad")), Is.EqualTo(NodeSt.Can));
            sim.S.cash = 0;
            sim.StartRun();
            sim.R.broke = 1;
            Land(sim);
            Assert.That(sim.CompletedRun.refitGrant, Is.Zero);
        }

        [TestCase(6, 15, 30, 52)]
        [TestCase(7, 25, 49, 86)]
        public void SalvageHealthDoesNotChangeDronesOrPickups(int zone,int chip,int sat,int rocket)
        {
            int orbit = SweepSim.OrbitOrder[zone];
            var s = new SweepSim(new SweepState { main=0, orbit=orbit, planets=(1<<(zone+1))-1 },new SweepMeta(),42);
            Assert.AreEqual(zone,s.Rank);
            Assert.AreEqual(chip,s.BaseJunkHealth(SweepSim.Chip));
            Assert.AreEqual(sat,s.BaseJunkHealth(SweepSim.Sat));
            Assert.AreEqual(rocket,s.BaseJunkHealth(SweepSim.Rocket));
            Assert.AreEqual(1,s.BaseJunkHealth(SweepSim.Fuel));
            Assert.AreEqual(1,s.BaseJunkHealth(SweepSim.Tank));
            Assert.AreEqual(Math.Round(SweepSim.Types[SweepSim.Big].hp*s.HpMul),s.BaseJunkHealth(SweepSim.Big));
            Assert.AreEqual(Math.Ceiling(2*s.HpMul),s.DroneDmg);
        }

        [Test]
        public void EndlessKeepsItsExistingSalvageRatesAndHealth()
        {
            var state = new SweepState { main=0, orbit=SweepSim.OrbitOrder[11], planets=(1<<12)-1 };
            var s = new SweepSim(state, new SweepMeta { endless=true, bestZone=11, depth=3 }, 11);
            Assert.That(s.BaseJunkHealth(SweepSim.Rocket), Is.EqualTo(Math.Round(s.HpMul*7)));
            Assert.That(SweepSim.ProgressionIncomeScale(11, true), Is.EqualTo(.65));
            Assert.That(SweepSim.ProgressionIncomeScale(11), Is.EqualTo(.57));
            Assert.That(SweepSim.ProgressionIncomeScale(1, true), Is.EqualTo(1));
        }

        [Test]
        public void EarthArmorPaysOnceAndOnlyForLostHealth()
        {
            var sim = new SweepSim(new SweepState {main=0, runs=3, gateWait=0},new SweepMeta(),4);
            sim.StartRun();
            var gate = sim.GateJunk;
            gate.hp = gate.max/2;
            Land(sim);
            Assert.That(sim.CompletedRun.armorSalvage, Is.EqualTo(80));
            Assert.That(sim.S.gateRuns, Is.EqualTo(1));
            sim.StartRun();
            sim.GateJunk.hp = 1; Land(sim);
            Assert.That(sim.CompletedRun.armorSalvage, Is.Zero);
            Assert.That(sim.S.dead);
            sim.NextClone();
            Assert.That(sim.CompletedRun, Is.Null);
            Assert.That(sim.M.history.Count,Is.EqualTo(1));
        }

        [Test]
        public void GatePayoutSurvivesNewOrbitPreview()
        {
            var sim = new SweepSim(new SweepState {main=0, runs=3, gateWait=0, cash=20, runAvg=75},new SweepMeta(),4);
            sim.StartRun();
            var flight = sim.R;
            Assert.That(sim.DebugBreakGate(), Is.True);
            Land(sim);
            Assert.That(sim.Frontier,Is.EqualTo(1));
            Assert.That(sim.CompletedRun,Is.SameAs(flight));
            Assert.That(sim.CompletedRun.launchOrbit,Is.Zero);
            Assert.That(sim.CompletedRun.armorSalvage,Is.Zero);
            Assert.That(sim.CompletedRun.payout,Is.GreaterThanOrEqualTo(75));
            Assert.That(sim.S.runEarn.Last(),Is.EqualTo(sim.S.cash-20).Within(.001));
            Assert.That(sim.S.earnedAll,Is.EqualTo(sim.CompletedRun.payout).Within(.001));
        }

        [Test]
        public void CatalogIncludesRestoredUtilityAndPurchasedAuto()
        {
            var map = new PlanetSkillLayout(New());
            Assert.That(map.stages.Count(n => n.zone == 0 && SweepSim.Nodes[n.stat].id != "o_wide"), Is.EqualTo(7));
            Assert.That(map.stages.Single(n => SweepSim.Nodes[n.stat].id == "auto_pilot").zone, Is.EqualTo(SweepSim.AutoUnlockZone));
            var moon = map.stages.Where(n => n.zone == 1 && SweepSim.Nodes[n.stat].id != "o_wide").ToArray();
            Assert.That(moon.Length, Is.EqualTo(11));
            Assert.That(moon.Count(n => SweepSim.Nodes[n.stat].id.StartsWith("path_laser_")), Is.EqualTo(4));
            Assert.That(map.stages.Count(n => SweepSim.Nodes[n.stat].id == "o_wide"), Is.EqualTo(20));
        }
        [Test]
        public void EarthBranchesAreIndependentButThirdStagesRequireMoon()
        {
            var sim = New();
            foreach (string id in new[] { "c_pow", "c_rad", "c_fuel" }) Assert.That(sim.State(I(id)), Is.EqualTo(NodeSt.Can), id);
            foreach (string id in new[] { "c_pow", "c_fuel" })
            {
                Assert.That(sim.Buy(I(id)), Is.True); Assert.That(sim.Buy(I(id)), Is.True);
                Assert.That(sim.Buy(I(id)), Is.False);
            }
            sim.S.planets |= 1 << SweepSim.OrbitOrder[1];
            Assert.That(sim.Buy(I("c_pow")), Is.True); Assert.That(sim.Buy(I("c_fuel")), Is.True);
        }
        [Test]
        public void LaserUpgradesFollowVisibleOrderAndPowerPreservesWidth()
        {
            var sim = New(); sim.S.planets |= 1 << SweepSim.OrbitOrder[1];
            Assert.That(sim.Buy(I("moon_laser_width")), Is.False);
            Assert.That(sim.Buy(I("w_laser")), Is.True);
            double radius = sim.LaserR;
            Assert.That(sim.Buy(I("moon_laser_width")), Is.False);
            Assert.That(sim.Buy(I("moon_laser_power")), Is.True);
            Assert.That(sim.LaserR, Is.EqualTo(radius).Within(.0001));
            Assert.That(sim.Buy(I("moon_laser_width")), Is.True);
            Assert.That(sim.LaserR, Is.EqualTo(radius * 1.4).Within(.0001));
        }
        [Test]
        public void FuelStagesAddTwoSecondsWithoutMultiplyingByPlanet()
        {
            var sim = New(); double initial = sim.FuelMax;
            sim.S.lv[I("c_fuel")] = 2; Assert.That(sim.FuelMax - initial, Is.EqualTo(4));
            sim.S.planets = 4095; initial = sim.FuelMax;
            sim.S.lv[I("c_fuel")] = 3; Assert.That(sim.FuelMax - initial, Is.EqualTo(2));
        }
        [Test]
        public void LaserDamagesMiddleOfVisibleLineAndPowerUpgradeRaisesDamage()
        {
            var sim = New(); sim.S.lv[I("c_pow")] = 3; sim.StartRun(); sim.R.junk.Clear();
            double sx = sim.ShipX, sy = sim.ShipY; sim.R.ax = sx + 300; sim.R.ay = sy;
            var middle = new Junk { k = SweepSim.Sat, x = sx + 150, y = sy, hp = 100000, max = 100000, fade = 1 };
            var outside = new Junk { k = SweepSim.Sat, x = sx + 150, y = sy + 160, hp = 100000, max = 100000, fade = 1 };
            sim.R.junk.Add(middle); sim.R.junk.Add(outside);
            var fire = typeof(SweepSim).GetMethod("Laser", BindingFlags.NonPublic | BindingFlags.Instance);
            for (int i = 0; i < 50; i++) fire.Invoke(sim, null);
            int baseDamage = 100000 - middle.hp; Assert.That(baseDamage, Is.GreaterThan(0));
            Assert.That(outside.hp, Is.EqualTo(100000));
            Assert.That(sim.Events.Any(e => e.kind == SwEv.LaserContact), Is.True);
            Assert.That(sim.Events.Where(e => e.kind == SwEv.LaserContact).All(e => e.x == middle.x && e.y == middle.y), Is.True, "Contact sparks must be attached to damaged debris, not the aim point or missed debris.");
            sim.S.lv[I("moon_laser_power")] = 1; int before = middle.hp;
            for (int i = 0; i < 50; i++) fire.Invoke(sim, null);
            Assert.That(before - middle.hp, Is.GreaterThan(baseDamage * 1.2));
            var trace = sim.Events.Last(e => e.kind == SwEv.Laser);
            Assert.That(trace.x2, Is.EqualTo(sim.R.ax)); Assert.That(trace.k & 64, Is.Zero);
            Assert.That(trace.v, Is.EqualTo(sim.LaserR));
        }
        [Test]
        public void LegacySlotsRemainAndRemovedSkillsCannotActivate()
        {
            var old = new SweepState { version = 45, main = 0, lv = new int[283] };
            old.lv[I("c_pow")] = 2; old.lv[I("z0_trail")] = 1; old.lv[I("z1_reflect")] = 1;
            Assert.DoesNotThrow(() => SweepSaveValidation.Validate(old, new SweepMeta()));
            var sim = new SweepSim(old, new SweepMeta(), 3);
            Assert.That(sim.S.version, Is.EqualTo(new SweepState().version));
            Assert.DoesNotThrow(() => SweepSaveValidation.Validate(sim.S, sim.M));
            Assert.That(sim.S.lv.Length, Is.EqualTo(SweepSim.NodeCount));
            Assert.That(sim.Lv("c_pow"), Is.EqualTo(2));
            Assert.That(sim.Lv("z0_trail"), Is.Zero); Assert.That(sim.Lv("z1_reflect"), Is.Zero);
            Assert.That(sim.Lv("moon_laser_power"), Is.Zero);
        }
    }
}
