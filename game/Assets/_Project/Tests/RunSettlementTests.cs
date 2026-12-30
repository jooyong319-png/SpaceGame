using System.Linq;
using NUnit.Framework;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    internal static class HomeFlightTestDriver
    {
        internal static void Finish(SweepSim sim)
        {
            // The final flight ends on its own clock, regardless of fuel.
            Assert.That(sim.HomeFlight, Is.True);
            const double dt = .05;
            for (int i = 0; i <= SweepSim.HomeDuration / dt && !sim.R.over; i++)
                sim.Tick(dt, 480, 310, false, false);
            Assert.That(sim.R.over, Is.True);
            Assert.That(sim.R.t, Is.EqualTo(SweepSim.HomeDuration).Within(dt + 1e-6));
        }
    }

    public class RunSettlementTests
    {
        static SweepSim Pilot(SweepState state = null, SweepMeta meta = null)
        {
            return new SweepSim(state ?? new SweepState { main = 0 }, meta ?? new SweepMeta(), 4);
        }

        static void Finish(SweepSim sim)
        {
            Assert.That(sim.R.over, Is.False);
            sim.R.fuel = 0;
            for (int i = 0; i < 80 && !sim.R.over; i++)
                sim.Tick(.05, 480, 300, false, false);
            Assert.That(sim.R.over, Is.True);
        }

        [Test]
        public void LegacyShopRefundOccursOnceAndKeepsEquippedParts()
        {
            var sim = Pilot();
            int shop = System.Array.FindIndex(SweepSim.Nodes, node => node.id == "e_shop");
            Assert.That(shop, Is.GreaterThanOrEqualTo(0));
            double refund = sim.Cost(shop);
            Assert.That(refund, Is.GreaterThan(0));
            sim.S.lv[shop] = 1;
            sim.S.cash = 123;
            sim.S.parts = new[] { 0, -1, -1, -1, -1 };

            for (int load = 0; load < 2; load++)
            {
                sim = Pilot(sim.S);
                Assert.That(sim.S.cash, Is.EqualTo(123 + refund));
                Assert.That(sim.S.lv[shop], Is.Zero);
                Assert.That(sim.S.parts, Is.EqualTo(new[] { 0, -1, -1, -1, -1 }));
            }
        }

        [Test]
        public void PreparationAndBossAttemptsCountDownSeparately()
        {
            var sim = Pilot();
            for (int remaining = 2; remaining >= 0; remaining--)
            {
                sim.StartRun();
                Assert.That(sim.GateJunk, Is.Null);
                Finish(sim);
                Assert.That(sim.S.gateWait, Is.EqualTo(remaining));
                Assert.That(sim.S.gateRuns, Is.EqualTo(2));
            }

            sim.StartRun();
            sim.GateJunk.hp = 1;
            Finish(sim);
            Assert.That(sim.S.gateFrac, Is.EqualTo(.02).Within(1e-8));
            Assert.That(sim.S.gateRuns, Is.EqualTo(1));
            Assert.That(sim.S.dead, Is.False);
            sim.StartRun();
            sim.Events.Clear();
            Finish(sim);
            sim.Tick(.05, 480, 300, false, false);
            Assert.That(sim.S.dead, Is.True);
            Assert.That(sim.M.totalRuns, Is.EqualTo(5));
            var events = sim.Events.Select(e => e.kind)
                .Where(kind => kind == SwEv.GameOver || kind == SwEv.RunEnd);
            CollectionAssert.AreEqual(new[] { SwEv.GameOver, SwEv.RunEnd }, events);
        }

        [TestCase(1)]
        [TestCase(3)] // Belt ID 5
        [TestCase(4)] // Jupiter ID 3
        [TestCase(11)]
        public void LastPreparationOnEarlierOrbitReturnsToBossWithoutLosingAttempt(int zone)
        {
            int frontier = SweepSim.OrbitOrder[zone];
            int mask = SweepSim.OrbitOrder.Take(zone + 1).Aggregate(0, (m, id) => m | (1 << id));
            var sim = Pilot(new SweepState { main = 0, planets = mask, orbit = frontier, gateWait = 1 });
            sim.SetOrbit(0);
            Assert.That(sim.S.orbit, Is.Zero);
            sim.StartRun();
            var prep = sim.R;
            Assert.That(prep.launchOrbit, Is.Zero);
            Assert.That(sim.GateJunk, Is.Null);
            Finish(sim);
            Assert.That(sim.CompletedRun, Is.SameAs(prep));
            Assert.That(sim.CompletedRun.launchOrbit, Is.Zero);
            Assert.That(sim.S.gateRuns, Is.EqualTo(2));
            Assert.That(sim.GateUp, Is.True);
            Assert.That(sim.S.orbit, Is.EqualTo(frontier));
            sim.SetOrbit(0);
            Assert.That(sim.S.orbit, Is.EqualTo(frontier));
            sim.StartRun();
            Assert.That(sim.R.launchOrbit, Is.EqualTo(frontier));
            Assert.That(sim.GateJunk, Is.Not.Null);
            Finish(sim);
            Assert.That(sim.S.gateRuns, Is.EqualTo(1));
            Assert.That(sim.S.dead, Is.False);
        }

        [Test]
        public void OldSaveOnPreviousOrbitMustFightTheFrontierOnLastAttempt()
        {
            var sim = Pilot(new SweepState { main = 0, planets = 3, orbit = 0, gateWait = 0, gateRuns = 1, gateFrac = .4 });
            Assert.That(sim.S.orbit, Is.EqualTo(1));
            sim.SetOrbit(0);
            Assert.That(sim.S.orbit, Is.EqualTo(1));
            sim.S.orbit = 0; // Even a stale launch selection cannot bypass the forced destination.
            sim.StartRun();
            Assert.That(sim.R.launchOrbit, Is.EqualTo(1));
            Assert.That(sim.GateJunk.hp, Is.EqualTo(62));
            Assert.That(sim.DebugBreakGate(), Is.True);
            Finish(sim);
            Assert.That(sim.S.dead, Is.False);
            Assert.That(sim.Frontier, Is.EqualTo(2));
            Assert.That(sim.GateUp, Is.False);
            sim.SetOrbit(0);
            Assert.That(sim.S.orbit, Is.Zero);
        }

        [Test]
        public void VictoryOnLastAttemptStartsFreshCountdownAfterRecordingIncome()
        {
            var sim = Pilot(new SweepState { main = 0, runs = 4, gateWait = 0, gateRuns = 1, cash = 50 });
            sim.StartRun();
            var battle = sim.R;
            Assert.That(sim.DebugBreakGate(), Is.True);
            Finish(sim);
            Assert.That(sim.S.dead, Is.False);
            Assert.That(sim.S.gateWait, Is.EqualTo(sim.PreparationRuns));
            Assert.That(sim.S.gateRuns, Is.EqualTo(sim.BossAttemptRuns));
            Assert.That(sim.CompletedRun, Is.SameAs(battle));
            Assert.That(sim.R, Is.Not.SameAs(battle));
            Assert.That(battle.payout, Is.EqualTo(sim.S.cash - 50).Within(1e-8));
            Assert.That(sim.Events.Any(e => e.kind == SwEv.GameOver), Is.False);
            sim.StartRun();
            Assert.That(sim.CompletedRun, Is.Null);
        }

        [Test]
        public void RecentIncomeDropsOldestEntryAndExcludesOpeningBalance()
        {
            var state = new SweepState { main = 0, runs = 6, cash = 100 };
            state.runEarn.AddRange(new double[] { 1, 2, 3, 4, 5, 6 });
            var sim = Pilot(state);
            sim.StartRun();
            sim.S.cash += 17;
            Finish(sim);
            CollectionAssert.AreEqual(new double[] { 2, 3, 4, 5, 6, 17 }, state.runEarn);
            Assert.That(state.earnedAll, Is.EqualTo(17));
            Assert.That(sim.CompletedRun.firstGrant, Is.Zero);
        }

        [Test]
        public void EndlessRunOnlyAdvancesDepth()
        {
            var sim = Pilot(meta: new SweepMeta { endless = true, depth = 6, bestDepth = 6 });
            int wait = sim.S.gateWait;
            sim.StartRun();
            Finish(sim);
            Assert.That(sim.M.depth, Is.EqualTo(7));
            Assert.That(sim.M.bestDepth, Is.EqualTo(7));
            Assert.That(sim.S.gateWait, Is.EqualTo(wait));
            Assert.That(sim.CompletedRun.firstGrant, Is.Zero);
            Assert.That(sim.M.cleanReady, Is.False);
        }

        [TestCase(50)]
        [TestCase(100)]
        public void MilestoneIsAnAwardForClearingTheGateOnly(int floor)
        {
            var sim = Pilot(new SweepState { main=0, planets=4095, orbit=SweepSim.Mobius },
                new SweepMeta { endless=true, depth=floor-1, bestDepth=floor-1 });
            sim.StartRun();
            Finish(sim);
            Assert.That(sim.CompletedRun.FloorMilestone, Is.False);
            Assert.That(sim.CompletedRun.newFloorRecord, Is.True);
            Assert.That(sim.M.depth, Is.EqualTo(floor));
            sim.StartRun();
            Finish(sim);
            Assert.That(sim.CompletedRun.clearedFloor, Is.Zero);
            Assert.That(sim.CompletedRun.newFloorRecord, Is.False);
            sim = Pilot(sim.S,sim.M);
            sim.StartRun();
            Assert.That(sim.DebugBreakGate(), Is.True);
            Finish(sim);
            Assert.That(sim.CompletedRun.FloorMilestone, Is.True);
            Assert.That(sim.CompletedRun.clearedFloor, Is.EqualTo(floor));
            sim = Pilot(sim.S,sim.M);
            Assert.That(sim.CompletedRun?.FloorMilestone ?? false, Is.False);
            sim.M.bestDepth += 5;
            sim.StartRun();
            Finish(sim);
            Assert.That(sim.CompletedRun.FloorMilestone || sim.CompletedRun.newFloorRecord, Is.False);
        }

        [Test]
        public void FinalCleanupRecordsVictoryWithoutRegularSettlement()
        {
            var sim = Pilot(meta: new SweepMeta { cleanReady = true });
            sim.StartRun();
            sim.Events.Clear();
            HomeFlightTestDriver.Finish(sim);
            Assert.That(sim.M.won, Is.True);
            Assert.That(sim.M.cleanReady, Is.False);
            Assert.That(sim.M.history.Single().won, Is.True);
            Assert.That(sim.M.legend, Is.EqualTo(1));
            Assert.That(sim.S.runEarn, Is.Empty);
            Assert.That(sim.Events.Count(e => e.kind == SwEv.Won), Is.EqualTo(1));
            Assert.That(sim.Events.Any(e => e.kind == SwEv.RunEnd), Is.False);
        }
    }
}
