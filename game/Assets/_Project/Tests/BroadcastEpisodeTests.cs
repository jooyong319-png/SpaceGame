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

        [TestCase(false)]
        [TestCase(true)]
        public void QuietReturnsAcrossAllTwelveGatesSurviveReloadAndPlayOnce(bool chat)
        {
            var sim = AtGate(0);
            if(chat)sim.M.flags.Add("chat:intrusion:4");
            for (int z=0; z<12; z++)
            {
                Assert.AreEqual(z,sim.Frontier);
                sim.S.gateWait=0;
                sim.S.gateRuns=2;
                sim.StartRun();
                Assert.IsTrue(sim.DebugBreakGate());
                ReturnToDock(sim);
                sim=Reload(sim);
                var expected = z==4 && !chat ? null : "A"+(z*2+3).ToString("00");
                Assert.AreEqual(expected,DockStory.TakeReturn(sim.S,sim.M,chat));
                Assert.IsNull(DockStory.TakeReturn(sim.S,sim.M,chat));
                Assert.IsTrue(sim.M.flags.Contains("broadcast:gate:"+z));
            }
            Assert.IsTrue(sim.M.cleanReady);
            sim.StartRun(); ReturnToDock(sim);
            Assert.IsTrue(sim.M.awaitingSignOff && sim.M.won);
            Assert.AreEqual(1,sim.M.legend);
            sim.M.awaitingSignOff=false;
            sim.M.diaryPage=15;
            sim.NextClone(); sim.M.won=false; sim.PickMain(0);
            sim=Reload(sim);
            Assert.AreEqual(0,sim.Frontier);
            Assert.AreEqual(0,sim.M.flags.Count(f=>f.StartsWith("broadcast:") || f.StartsWith("dock:")));
            Assert.AreEqual(15,sim.M.diaryPage);
            sim.StartRun(); ReturnToDock(sim);
            Assert.AreEqual("A01",DockStory.TakeReturn(sim.S,sim.M,chat));
        }

        [Test]
        public void FirstTryClearsStillLeaveRoomForQuietConversations()
        {
            var sim = new SweepSim(new SweepState {main=0},new SweepMeta(),14);
            string[] quiet = { null, "C07", "C08", "C13", null, "C15", "C11", null, "C10", null, null, null };
            for (int rank=0; rank<12; rank++)
            {
                Assert.AreEqual(rank,sim.Frontier);
                if (rank==5) DockStory.Remember(sim.M,"J03");
                while (sim.S.gateWait > 0)
                {
                    sim.StartRun();
                    ReturnToDock(sim);
                    string id = DockStory.TakeReturn(sim.S,sim.M,true);
                    if (rank==0) continue;
                    if (sim.S.gateWait==2)
                        Assert.AreEqual("A"+(2*rank+2).ToString("00"),id,"First return at "+rank);
                    if (sim.S.gateWait==1) Assert.AreEqual(quiet[rank],id,"Preparation at "+rank);
                    if (sim.S.gateWait==0) Assert.IsNull(id,"Save the last return for boss prep");
                }
                sim.StartRun();
                Assert.IsTrue(sim.DebugBreakGate());
                ReturnToDock(sim);
                DockStory.TakeReturn(sim.S,sim.M,true);
            }
            Assert.IsTrue(sim.M.cleanReady);
        }

        [TestCase(1,"D02")]
        [TestCase(2,"D03")]
        [TestCase(3,"D04")]
        public void ReturnAfterTheFamiliarGestureIsAnOrdinaryConversation(int loss,string expected)
        {
            var sim=AtGate(0);
            sim.S.runs=2;
            sim.M.clone=sim.M.seasonStart+loss;
            Assert.AreEqual(expected,DockStory.AfterRun(sim.S,sim.M,0));
            DockStory.Remember(sim.M,expected);
            Assert.IsNull(DockStory.AfterRun(sim.S,sim.M,0));
        }

        [Test]
        public void NeverRepeatADrawerLineUntilThePlayerHasSeenTheAdvice()
        {
            var sim=AtGate(0);
            sim.NextClone();
            sim.S.runs=1;
            Assert.AreEqual("B02",DockStory.AfterRun(sim.S,sim.M,0));
            DockStory.Remember(sim.M,"A02");
            Assert.AreEqual("B01",DockStory.AfterRun(sim.S,sim.M,0));
        }

        [Test]
        public void GameOverRepeatsOnlyTheFirstShiftNotTheOldCockpitLines()
        {
            var sim=new SweepSim(new SweepState {main=0},new SweepMeta(),14);
            foreach(string opening in new[]{"A01","D01","A02"})
            {
                sim.StartRun(); ReturnToDock(sim);
                sim=Reload(sim);
                Assert.AreEqual(opening,DockStory.TakeReturn(sim.S,sim.M,true));
            }
            foreach(string after in new[]{"B01","B04","B06","B08","B09"})
            {
                sim.S.gateWait=0;
                sim.S.gateRuns=1;
                sim.StartRun(); ReturnToDock(sim);
                Assert.IsTrue(sim.S.dead);
                Assert.IsNull(DockStory.TakeReturn(sim.S,sim.M,true));
                sim.NextClone(); sim.PickMain(0);
                sim.StartRun(); ReturnToDock(sim);
                Assert.AreEqual(after,DockStory.TakeReturn(sim.S,sim.M,true));
                Assert.IsNull(DockStory.TakeReturn(sim.S,sim.M,true));
            }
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
