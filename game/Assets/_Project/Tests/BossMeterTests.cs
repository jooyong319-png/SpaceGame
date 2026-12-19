using System;
using NUnit.Framework;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class BossMeterTests
    {
        [Test]
        public void TwelveBossesKeepTheirOwnRowsAndPreviousDamageOnRetry()
        {
            int[] rows = { 6, 8, 10, 13, 23, 29, 49, 78, 122, 227, 271, 293 };
            Assert.AreEqual(rows.Length, SweepSim.OrbitOrder.Length);
            int planets = 0;
            for (int z=0; z<rows.Length; z++)
            {
                int orbit = SweepSim.OrbitOrder[z];
                planets |= 1 << orbit;
                for (int ship=0; ship<3; ship++)
                {
                    var state = new SweepState {
                        main = ship, orbit = orbit, planets = planets, runs = 15, gateWait = 0, gateRuns = 1,
                        gateLines = 30, gateLinesV = 4, gateFrac = .57
                    };
                    var sim = new SweepSim(state, new SweepMeta { bestZone = z }, 5);
                    sim.StartRun();
                    Assert.AreEqual(rows[z], sim.GateLines, $"zone {z}, ship {ship}");
                    Assert.AreEqual(rows[z], state.gateLines);
                    Assert.AreEqual(SweepSim.GateHp[z], sim.GateJunk.max);
                    Assert.AreEqual((int)Math.Round(sim.GateJunk.max * .57), sim.GateJunk.hp);
                    Assert.AreEqual(1, state.gateRuns);
                    Assert.AreEqual(.57, state.gateFrac);
                }
            }
        }

        [Test]
        public void HealthDeterminesRowsWithoutACap()
        {
            Assert.AreEqual(1,SweepSim.RowsForHealth(0));
            Assert.AreEqual(100,SweepSim.RowsForHealth(30000));
            Assert.AreEqual(101,SweepSim.RowsForHealth(30001));
            Assert.AreEqual(159,SweepSim.RowsForHealth(75000));
            Assert.AreEqual(1000,SweepSim.RowsForHealth(3000000));
            var m = new SweepHud.BossMeter();
            m.Step(75000,75000,159,0,0,.02f,false);
            Assert.AreEqual(159,m.rows);
            Assert.AreEqual(16,m.Notches);
            Assert.AreEqual(1,m.fill);
            Assert.AreEqual(9,m.Step(70754,75000,159,0,0,.02f,false));
            Assert.IsTrue(m.MilestoneNow);
            Assert.AreEqual(150,m.rows);
        }

        [Test]
        public void HundredRowsAndExactBoundariesDoNotDrift()
        {
            var m = new SweepHud.BossMeter();
            for (int i=100; i>=0; i--)
            {
                int lost = m.Step(i*300,30000,100,0,0,.016f,false);
                Assert.AreEqual(i==100 ? 0 : 1,lost);
                Assert.AreEqual(i,m.rows);
                Assert.AreEqual(i==0 ? 0f : 1f,m.fill);
                Assert.AreEqual(10,m.Notches);
                Assert.AreEqual(i>0 && i<100 && (i%10==0 || i==1),m.MilestoneNow);
            }
        }

        [Test]
        public void ShieldStaysOnOneTrackAndNeverCostsAHullRow()
        {
            var m = new SweepHud.BossMeter();
            m.Step(145,200,6,0,0,.016f,false);
            float hull = m.fill;
            Assert.AreEqual(5,m.rows);
            m.Step(145,200,6,24,24,.016f,false);
            Assert.AreEqual(1,m.fill);
            m.Step(145,200,6,6,24,.016f,false);
            Assert.IsTrue(m.shielded);
            Assert.AreEqual(.25f,m.fill);
            Assert.AreEqual(5,m.rows);
            Assert.AreEqual(0,m.Step(145,200,6,0,24,.016f,false));
            Assert.IsFalse(m.shielded);
            Assert.AreEqual(hull,m.fill);
            Assert.AreEqual(hull,m.trail);
            Assert.AreEqual(1,m.broken);
        }

        [Test]
        public void BurstAndHealingAndNewRunDoNotShareAnimations()
        {
            var m = new SweepHud.BossMeter();
            m.Step(75000,75000,100,0,0,.02f,false);
            Assert.AreEqual(22,m.Step(58125,75000,100,0,0,.02f,false));
            Assert.IsTrue(m.MilestoneNow);
            Assert.AreEqual(.5f,m.fill);
            Assert.AreEqual(0,m.Step(62000,75000,100,0,0,.02f,false));
            Assert.AreEqual(1,m.restored);
            Assert.AreEqual(0,m.pop);
            Assert.AreEqual(0,m.milestone);
            m.Clear();
            Assert.AreEqual(0,m.Step(45,90,5,0,0,.02f,true));
            Assert.AreEqual(3,m.rows);
            Assert.AreEqual(5,m.Notches);
            Assert.AreEqual(0,m.restored);
            Assert.AreEqual(1,m.entry);
            Assert.AreEqual(m.fill,m.trail);
        }

        [Test]
        public void ContinuousFireCantLeaveTheTrailAtFullWidth()
        {
            var m = new SweepHud.BossMeter();
            for (int hp=200; hp>180; hp--)
                m.Step(hp,200,6,0,0,1f/60,false);
            Assert.Less(m.trail,1);
            Assert.GreaterOrEqual(m.trail,m.fill);
            for (int i=0; i<60; i++) m.Step(181,200,6,0,0,1f/60,false);
            Assert.AreEqual(m.fill,m.trail);
        }
    }
}
