using System.Linq;
using NUnit.Framework;
using SalvageRun.Orbit.Sim;
using UnityEngine;

namespace SalvageRun.Tests
{
    public class BroadcastEpisodeTests
    {
        static SweepSim AtGate(int rank, SweepMeta meta = null)
        {
            var order = SweepSim.OrbitOrder;
            return new SweepSim(new SweepState
            {
                main = 0, orbit = order[rank], runs = 4, gateWait = 0, gateRuns = 2,
                planets = order.Take(rank+1).Aggregate(0,(mask,id) => mask | (1 << id))
            }, meta ?? new SweepMeta { bestZone = rank }, 14);
        }

        static void ReturnToDock(SweepSim sim)
        {
            sim.R.fuel = 0;
            for (int i = 0; i < 100 && !sim.R.over; i++) sim.Tick(.05,480,300,false,false);
            Assert.That(sim.R.over, Is.True);
        }

        static SweepSim Reload(SweepSim sim)
        {
            return new SweepSim(JsonUtility.FromJson<SweepState>(JsonUtility.ToJson(sim.S)),
                JsonUtility.FromJson<SweepMeta>(JsonUtility.ToJson(sim.M)), 14);
        }

        [Test]
        public void FirstClearQueuesLaunchSiteOnlyAfterLanding([NUnit.Framework.Range(0,11)] int rank)
        {
            var sim = AtGate(rank);
            sim.StartRun();
            Assert.That(sim.DebugBreakGate(), Is.True);
            Assert.That(sim.M.pendingEpisode, Is.Zero);
            ReturnToDock(sim);
            Assert.That(sim.M.pendingEpisode, Is.EqualTo(rank+1));
            var loaded = Reload(sim);
            Assert.That(loaded.M.pendingEpisode, Is.EqualTo(rank+1));
            Assert.That(loaded.M.cleanReady, Is.EqualTo(rank == 11));
            Assert.That(loaded.M.won, Is.False);
        }

        [TestCase("s5",9)]
        [TestCase("s6",4)]
        public void EarlyScoopHidesTheTwistButCountsOnce(string id,int rank)
        {
            var early = AtGate(rank);
            early.AddNews(id);
            early.AddNews(id);
            var censored = early.M.news.Single(n => n.id == id);
            var late = AtGate(rank+1);
            late.M.flags.Add("broadcast:gate:"+rank);
            late.AddNews(id);
            var complete = late.M.news.Single(n => n.id == id);
            Assert.That(censored.head, Is.Not.EqualTo(complete.head));
            Assert.That(complete.head, Is.EqualTo(SweepSim.Stories.Single(s => s.id == id).head));
            Assert.That(censored.kind, Is.EqualTo("scoop"));
            Assert.That(censored.body, Is.EqualTo(complete.body));
        }

        [Test]
        public void AnotherSweeperDoesNotReplaySeenOrSkippedEpisode()
        {
            var sim = AtGate(4);
            sim.M.flags.Add("broadcast:gate:4");
            sim.StartRun();
            Assert.That(sim.DebugBreakGate(), Is.True);
            ReturnToDock(sim);
            Assert.That(Reload(sim).M.pendingEpisode, Is.Zero);
        }

        [Test]
        public void FailedAttemptsAndGameOverNeverRevealNextChapter()
        {
            var sim = AtGate(0);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                sim.StartRun();
                ReturnToDock(sim);
                Assert.That(sim.M.pendingEpisode, Is.Zero);
                Assert.That(sim.S.dead, Is.EqualTo(attempt == 1));
            }
        }

        [Test]
        public void CleanupAwardsWinOnceBeforeSignOffAndSurvivesReload()
        {
            var sim = AtGate(11);
            sim.M.cleanReady = true;
            sim.StartRun();
            Assert.That(sim.R.clean, Is.True);
            ReturnToDock(sim);
            var loaded = Reload(sim);
            Assert.That(loaded.M.won && loaded.M.awaitingSignOff, Is.True);
            Assert.That(loaded.M.pendingEpisode, Is.Zero);
            Assert.That(loaded.M.cleanReady, Is.False);
            Assert.That(loaded.M.history.Count(h => h.won), Is.EqualTo(1));
            loaded.M.awaitingSignOff = false;
            loaded = Reload(loaded);
            Assert.That(loaded.M.awaitingSignOff, Is.False);
            Assert.That(loaded.M.history.Count(h => h.won), Is.EqualTo(1));
            Assert.That(loaded.M.legend, Is.EqualTo(1));
        }

        [Test]
        public void FinishedSaveFromBeforeBroadcastEpisodesDoesNotRequireSignOff()
        {
            var old = JsonUtility.FromJson<SweepMeta>("{\"won\":true}");
            Assert.That(old.won, Is.True);
            Assert.That(old.pendingEpisode, Is.Zero);
            Assert.That(old.awaitingSignOff, Is.False);
        }
    }
}
