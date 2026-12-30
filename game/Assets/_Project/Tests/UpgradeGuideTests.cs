using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;
using UnityEngine;

namespace SalvageRun.Tests
{
    public class UpgradeGuideTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject root;
        SweepHud hud;
        SweepSim sim;

        T Field<T>(string name) => (T)typeof(SweepHud).GetField(name, Hidden).GetValue(hud);
        object Call(string name, params object[] args) => typeof(SweepHud).GetMethod(name, Hidden).Invoke(hud, args);

        void Prepare(double money, int main = 0, int planets = 1)
        {
            root = new GameObject("Upgrade guide test");
            root.SetActive(false);
            var game = root.AddComponent<SweepGame>();
            hud = root.AddComponent<SweepHud>();
            hud.game = game;
            game.hud = hud;
            hud.lobby = false;
            sim = game.sim = new SweepSim(new SweepState { main = main, cash = money, planets = planets }, new SweepMeta(), 7);
        }

        [TearDown]
        public void Restore() => Object.DestroyImmediate(root);

        [TestCase(0, 0)]
        [TestCase(25, 1)]
        [TestCase(160, 4)]
        public void ReportCountsOnlyAffordableUpgrades(int money, int count)
        {
            Prepare(money);
            hud.OnRunEnd();
            Assert.AreEqual(count, Field<int>("resultOptions"));
            Assert.AreEqual(money, sim.S.cash);
        }

        [TestCase(0, 25)]
        [TestCase(24, 1)]
        public void ReportShowsTheShortfallWithoutNamingASkill(int cash, int missing)
        {
            Prepare(cash);
            hud.OnRunEnd();
            string label = (string)Call("ReportUpgradeLabel");
            StringAssert.Contains(missing.ToString(), label);
            StringAssert.DoesNotContain(sim.NodeName(Field<int>("resultCheapest")), label);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void FindNextVisitsEachAvailableNodeExactlyOnceAndNeverBuys(int ship)
        {
            Prepare(160, ship);
            hud.OnRunEnd();
            int count = Field<int>("resultOptions");
            Assert.Greater(count, 1);
            typeof(SweepHud).GetField("planetLayout", Hidden).SetValue(hud, PlanetSkillLayout.ForShip(sim));
            Call("BuildCircuit");
            Call("RefreshCircuitVisibility");
            var visited = new HashSet<int>();
            int first = -1;
            for (int i = 0; i <= count; i++)
            {
                object[] args = { 0 };
                int key = (int)Call("NextBoardChoice", args);
                Assert.AreEqual(count, args[0]);
                if (i == count) { Assert.AreEqual(first, key); break; }
                if (i == 0) first = key;
                Assert.IsTrue(visited.Add(key));
                Call("GuideToUpgrade", key);
                Assert.AreEqual(key, Field<int>("guideKey"));
                Assert.AreEqual(160, sim.S.cash);
            }
            Assert.AreEqual(count, visited.Count);
        }
    }
}
