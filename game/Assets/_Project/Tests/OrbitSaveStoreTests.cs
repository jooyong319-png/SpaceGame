using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class OrbitSaveStoreTests
    {
        string root;
        [SetUp] public void CreateFolder() => root = Path.Combine(Application.temporaryCachePath, "orbit-tests-" + Guid.NewGuid().ToString("N"));
        [TearDown] public void CleanUp() { if (Directory.Exists(root)) Directory.Delete(root, true); }
        OrbitSaveStore Store(string name = "local") => new OrbitSaveStore(Path.Combine(root, name));

        [Test]
        public void TwoGenerationsPreserveProgressAcrossInterruptedWrites()
        {
            var store = Store();
            Assert.AreEqual(OrbitSaveStore.Result.Empty, store.Open(out _));
            var sim = new SweepSim();
            sim.S.gateWait = 0; sim.S.gateRuns = 1; sim.S.gateFrac = .43;
            sim.S.cash = 3456; sim.M.earnedTapes = 17; sim.M.spentTapes = 3;
            sim.M.keepsakes = sim.M.wornKeepsakes = 1;
            sim.S.tapesSettled = true; sim.M.bestDepth = 100;
            Assert.IsTrue(store.Write(sim), store.LastError);
            sim.S.cash = 6789;
            Assert.IsTrue(store.Write(sim), store.LastError);
            File.WriteAllText(Path.Combine(store.DirectoryPath,"progress.tmp"), "{");
            Assert.AreEqual(OrbitSaveStore.Result.Loaded, Store().Open(out var restored));
            Assert.AreEqual(6789, restored.S.cash);
            Assert.AreEqual(14, restored.TapeBalance);
            Assert.IsTrue(restored.S.tapesSettled);
            Assert.AreEqual(100, restored.M.bestDepth);
            Assert.AreEqual(1L, restored.M.wornKeepsakes);
            Assert.AreEqual(1, restored.S.gateRuns);
            Assert.AreEqual(.43, restored.S.gateFrac, .0001);
            File.WriteAllText(store.Primary, File.ReadAllText(store.Primary).Replace("6789","6788"));
            var recover = Store();
            Assert.AreEqual(OrbitSaveStore.Result.Recovered, recover.Open(out var previous));
            Assert.AreEqual(3456, previous.S.cash);
            Assert.IsTrue(recover.Write(previous), recover.LastError);
            Assert.AreEqual(1, Directory.GetFiles(store.DirectoryPath,"damaged-*.json").Length);
            File.Delete(store.Primary);
            Assert.AreEqual(OrbitSaveStore.Result.Recovered, Store().Open(out previous));
            Assert.AreEqual(3456, previous.S.cash);
        }

        [Test]
        public void FirstSaveInterruptedAfterFlushRecoversBeforeLegacyImport()
        {
            var store = Store();
            store.Open(out _);
            var sim = new SweepSim();
            sim.S.cash = 4567;
            sim.M.earnedTapes = 7;
            Assert.IsTrue(store.Write(sim));
            string staged = Path.Combine(store.DirectoryPath, "progress.tmp");
            File.Delete(store.Backup);
            File.Move(store.Primary, staged);
            var recover = new OrbitSaveStore(store.DirectoryPath, _ => throw new InvalidOperationException());
            Assert.AreEqual(OrbitSaveStore.Result.Recovered, recover.Open(out var loaded));
            Assert.AreEqual(4567, loaded.S.cash);
            Assert.AreEqual(7, loaded.TapeBalance);
            Assert.IsTrue(File.Exists(store.Primary));
            Assert.IsFalse(File.Exists(staged));
            Assert.IsTrue(recover.Write(loaded), recover.LastError);
            Assert.IsTrue(File.Exists(store.Backup));
            Assert.AreEqual(OrbitSaveStore.Result.Loaded, Store().Open(out _));
        }

        [Test]
        public void StagingNeverOverridesCommittedProgressOrImportsIncompleteData()
        {
            var store = Store();
            Directory.CreateDirectory(store.DirectoryPath);
            string staged = Path.Combine(store.DirectoryPath, "progress.tmp");
            File.WriteAllText(staged, "{");
            Assert.AreEqual(OrbitSaveStore.Result.Empty, store.Open(out _));
            var sim = new SweepSim();
            sim.S.cash = 101;
            Assert.IsTrue(store.Write(sim));
            sim.S.cash = 202;
            Assert.IsTrue(store.Write(sim));
            File.Copy(store.Backup, staged);
            Assert.AreEqual(OrbitSaveStore.Result.Loaded, Store().Open(out var loaded));
            Assert.AreEqual(202, loaded.S.cash);
            File.Delete(staged);
            File.Move(store.Primary, staged);
            Assert.AreEqual(OrbitSaveStore.Result.Recovered, Store().Open(out loaded));
            Assert.AreEqual(101, loaded.S.cash);
        }

        [TestCase("n_hyper", "b_binary")]
        [TestCase("n_sun", "b_white")]
        public void AwakeningChoicesAndFinalBroadcastSurviveFileReloads(string nova, string gravity)
        {
            var store = Store();
            store.Open(out _);
            var sim = new SweepSim(new SweepState { main=0, planets=4095, orbit=SweepSim.OrbitOrder[11],
                gateWait=0, gateRuns=1 }, new SweepMeta { bestZone=11, cleanReady=true }, 213);
            foreach (var id in new[] { "n_seed", "n_twin", nova, "b_n", gravity })
                sim.S.lv[Array.FindIndex(SweepSim.Nodes, n => n.id == id)] = 1;
            sim.StartRun();
            HomeFlightTestDriver.Finish(sim);
            Assert.IsTrue(sim.M.awaitingSignOff);
            Assert.IsTrue(store.Write(sim), store.LastError);
            store = Store();
            Assert.AreEqual(OrbitSaveStore.Result.Loaded, store.Open(out var ending));
            Assert.IsTrue(ending.M.awaitingSignOff);
            Assert.IsFalse(ending.TapeShopOpen);
            Assert.IsTrue(ending.SignOff());
            Assert.AreEqual(12, ending.TapeBalance);
            ending.M.diaryPage = 6;
            Assert.IsTrue(store.Write(ending), store.LastError);
            Assert.AreEqual(OrbitSaveStore.Result.Loaded, Store().Open(out var after));
            Assert.AreEqual(6, after.M.diaryPage);
            Assert.IsTrue(after.M.won);
            Assert.IsFalse(after.SignOff());
            Assert.AreEqual(12, after.TapeBalance);
            Assert.AreEqual(1, after.Lv(nova));
            Assert.AreEqual(1, after.Lv(gravity));
            Assert.AreEqual(1, after.Lv("b_binary") + after.Lv("b_white"));
            Assert.AreEqual(1, after.Lv("n_hyper") + after.Lv("n_sun"));
        }

        [Test]
        public void FutureVersionOrTwoDamagedFilesPreventWrites()
        {
            var store = Store();
            store.Open(out _);
            Assert.IsTrue(store.Write(new SweepSim()));
            const string newer = "{\"format\":2}";
            File.WriteAllText(store.Primary, newer);
            Assert.AreEqual(OrbitSaveStore.Result.Newer, store.Open(out _));
            Assert.IsFalse(store.Write(new SweepSim()));
            Assert.AreEqual(newer, File.ReadAllText(store.Primary));
            File.WriteAllText(store.Primary, "{}");
            File.WriteAllText(store.Backup, "truncated");
            Assert.AreEqual(OrbitSaveStore.Result.Damaged, store.Open(out _));
            Assert.IsFalse(store.Write(new SweepSim()));
            Assert.AreEqual("truncated", File.ReadAllText(store.Backup));
        }

        [Test]
        public void RestoresEndlessBossAtFloor100AndPaidUpgrades()
        {
            var store = Store();
            store.Open(out _);
            var sim = new SweepSim(new SweepState { main=0, planets=4095, orbit=SweepSim.Mobius, cash=1e10 },
                new SweepMeta { endless=true, depth=100, bestDepth=100, bestZone=11 });
            int stat = Array.FindIndex(SweepSim.Nodes, n => n.id=="c_pow");
            Assert.IsTrue(sim.BuyTile(stat));
            Assert.Greater(sim.S.skillPaid[stat],0);
            Assert.Greater(sim.S.endlessBoss,0);
            Assert.IsTrue(store.Write(sim), store.LastError);
            Assert.AreEqual(OrbitSaveStore.Result.Loaded,Store().Open(out var restored));
            Assert.AreEqual(sim.S.endlessBoss, restored.S.endlessBoss);
            Assert.AreEqual(100,restored.M.depth);
            Assert.AreEqual(sim.S.skillPaid[stat],restored.S.skillPaid[stat]);
            Assert.AreEqual(sim.S.lv[stat],restored.S.lv[stat]);
        }

        [TestCase("sweep.state")]
        [TestCase("sweep.meta")]
        [TestCase("")]
        public void LegacyPairImportedOnceAndResetSurvivesRecovery(string missing)
        {
            var sim = new SweepSim();
            sim.S.cash = 100;
            var map = new Dictionary<string,string> {
                ["sweep.state.good"] = JsonUtility.ToJson(sim.S),
                ["sweep.meta.good"] = JsonUtility.ToJson(sim.M)
            };
            sim.S.cash = 200;
            map["sweep.state"] = JsonUtility.ToJson(sim.S);
            map["sweep.meta"] = JsonUtility.ToJson(sim.M);
            map.Remove(missing);
            var store = new OrbitSaveStore(root, key => map.TryGetValue(key,out var value) ? value : "");
            Assert.AreEqual(missing=="" ? OrbitSaveStore.Result.Migrated : OrbitSaveStore.Result.Recovered, store.Open(out var progress));
            Assert.AreEqual(missing=="" ? 200 : 100, progress.S.cash);
            Assert.IsTrue(store.Write(progress), store.LastError);
            Assert.IsTrue(store.Write(new SweepSim(), true), store.LastError);
            File.Delete(store.Primary);
            Assert.AreEqual(OrbitSaveStore.Result.Recovered, store.Open(out progress));
            Assert.AreEqual(new SweepSim().S.cash,progress.S.cash);
        }

        [Test]
        public void LegacyCareerWithoutAnActiveRunStillImports()
        {
            var sim = new SweepSim();
            sim.M.bestDepth = 24;
            sim.M.earnedTapes = 19;
            var meta = JsonUtility.ToJson(sim.M);
            var store = new OrbitSaveStore(root, key => key == "sweep.meta" ? meta : "");
            Assert.AreEqual(OrbitSaveStore.Result.Migrated, store.Open(out var imported));
            Assert.AreEqual(24, imported.M.bestDepth);
            Assert.IsTrue(store.Write(imported), store.LastError);
            Assert.AreEqual(OrbitSaveStore.Result.Loaded, new OrbitSaveStore(root).Open(out var restored));
            Assert.AreEqual(19, restored.TapeBalance);
            Assert.AreEqual(OrbitSaveStore.Result.Damaged,
                new OrbitSaveStore(Path.Combine(root, "bad"), key => key == "sweep.meta" ? "{}" : "").Open(out _));
        }

        [Test]
        public void WriteFailureKeepsLastSaveAndOtherChannelsAreIndependent()
        {
            var store = Store("stove");
            store.Open(out _);
            var sim = new SweepSim();
            sim.S.cash = 1000;
            Assert.IsTrue(store.Write(sim));
            Assert.AreEqual(OrbitSaveStore.Result.Empty, Store("steam").Open(out _));
            var temp = Path.Combine(store.DirectoryPath, "progress.tmp");
            Directory.CreateDirectory(temp);
            sim.S.cash = 2000;
            Assert.IsFalse(store.Write(sim));
            Assert.AreEqual(OrbitSaveStore.Result.Loaded, Store("stove").Open(out var prior));
            Assert.AreEqual(1000,prior.S.cash);
            Directory.Delete(temp);
            Assert.IsTrue(store.Write(sim));
            Assert.AreEqual(OrbitSaveStore.Result.Loaded, Store("stove").Open(out prior));
            Assert.AreEqual(2000,prior.S.cash);
        }
    }
}
