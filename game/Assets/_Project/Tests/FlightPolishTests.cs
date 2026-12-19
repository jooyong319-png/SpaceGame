using System;
using System.Linq;
using NUnit.Framework;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class FlightPolishTests
    {
        static SweepSim Launch(int zone, bool fight=true, int seed=92)
        {
            int mask=0;
            for (int i=0;i<=zone;i++) mask|=1<<SweepSim.OrbitOrder[i];
            var sim=new SweepSim(new SweepState {planets=mask,orbit=SweepSim.OrbitOrder[zone],main=0,
                gateWait=fight ? 0 : 2,gateRuns=2,runs=28,runAvg=10000},new SweepMeta(),seed);
            sim.ManualFire=true;
            sim.StartRun();
            sim.R.ev1T=sim.R.ev2T=-1;
            sim.R.fuel=sim.R.max=65;
            return sim;
        }

        static void Wait(SweepSim s,int frames)
        {
            for(int i=0;i<frames;i++)s.Tick(1.0/60,480,270,false,false);
        }

        [Test]
        public void AllTwelveBossesOrbitAndTelegraphInTheFirstFourSeconds()
        {
            for(int i=0;i<12;i++)
            {
                var sim=Launch(i);
                var gate=sim.GateJunk;
                Assert.NotNull(gate,"zone "+i);
                double a=gate.a;
                Wait(sim,180);
                Assert.That(gate.a-a,Is.GreaterThan(.4),"zone "+i);
                Wait(sim,60);
                Assert.AreEqual(1,sim.Boss.phase,"zone "+i);
                Assert.AreEqual(SweepSim.BossDeck(i)[0],sim.Boss.kind,"zone "+i);
                Assert.AreEqual(0,sim.R.hazardWaves);
            }
        }

        [Test]
        public void TeleportReturnsToSameLaneWhileMissileIsStillInFlight()
        {
            var sim=Launch(1);
            var g=sim.GateJunk;
            double lane=g.rr;
            sim.DebugStartBossPattern(BossPatternKind.Teleport);
            Wait(sim,101);
            Assert.IsTrue(sim.R.junk.Any(d=>!d.dead && d.bossProjectile));
            double a=g.a;
            Wait(sim,99);
            Assert.That(g.a-a,Is.GreaterThan(.2));
            Assert.That(g.rr,Is.EqualTo(lane).Within(.1));
            Assert.That(g.x,Is.EqualTo(SweepSim.EX+Math.Cos(g.a)*lane).Within(.1));
        }

        [Test]
        public void ManualChargeInterruptAndAutoPenaltyMatchWarning()
        {
            var sim=Launch(0);
            sim.DebugStartBossPattern(BossPatternKind.Charge);
            Wait(sim,80);
            var gate=sim.GateJunk;
            sim.DebugHit(gate,3);Wait(sim,1);
            Assert.AreEqual(2,sim.Boss.phase);
            sim.DebugHit(gate,sim.BossChargeDamageRequired);Wait(sim,1);
            Assert.True(sim.Boss.success);
            Assert.That(sim.R.lostToBoss,Is.Zero);

            var other=Launch(0);
            other.DebugStartBossPattern(BossPatternKind.Charge);
            other.S.lv[Array.FindIndex(SweepSim.Nodes,n=>n.id=="auto_pilot")]=1;
            other.SetAutoInput(true,false);
            Wait(other,80);
            other.DebugHit(other.GateJunk,other.BossChargeDamageRequired);
            Wait(other,392);
            Assert.That(other.R.autoSeconds,Is.GreaterThan(7));
            Assert.AreEqual(1,other.Boss.hitsTaken);
            Assert.That(other.R.lostToBoss,Is.EqualTo(other.R.max*.10).Within(.001));
        }

        [Test]
        public void ExpandedJupiterReplicaStaysInsideFlightBand()
        {
            foreach (int wide in new[]{10,20})
            {
                var sim=Launch(4,true,61);
                sim.S.lv[Array.FindIndex(SweepSim.Nodes,n=>n.id=="o_wide")]=wide;
                sim.StartRun();
                sim.DebugStartBossPattern(BossPatternKind.Replica);
                var clone=sim.Boss.replica;
                Assert.NotNull(clone);
                for(int f=0;f<420;f++)
                {
                    Wait(sim,1);
                    if (clone.body.dead) break;
                    double unit=sim.ViewHalf*100/540;
                    double x=480+(clone.x-SweepSim.EX)/unit;
                    double y=270-(clone.y-SweepSim.EY-sim.ViewHalf*5)/unit;
                    Assert.That(x,Is.InRange(110.0,850.0));
                    Assert.That(y,Is.InRange(174.0,363.0));
                    Assert.IsTrue(x>432||y>274);
                }
            }
        }

        [Test]
        public void LateChargeAllowsSustainedAimedFireButNoFreeDamageOrIdleCredit()
        {
            var sim=Launch(11);
            sim.DebugStartBossPattern(BossPatternKind.Charge);
            Wait(sim,80);
            var g=sim.GateJunk;
            sim.FireHeld=true;
            for(int f=0;f<20;f++) sim.Tick(1.0/60,0,0,true,false);
            Assert.Zero(sim.Boss.chargeFocus);
            sim.FireHeld=false;
            for(int f=0;f<20;f++) sim.Tick(1.0/60,g.x,g.y,true,false);
            Assert.Zero(sim.Boss.chargeFocus);
            sim.FireHeld=true;
            for(int f=0;f<250 && sim.Boss.phase==2;f++) sim.Tick(1.0/60,g.x,g.y,true,false);
            Assert.True(sim.Boss.success);
            Assert.That(sim.Boss.chargeFocus, Is.GreaterThanOrEqualTo(SweepSim.BossFocusFireSeconds));
            Assert.That(g.max-g.hp,Is.LessThan(sim.BossChargeDamageRequired));
        }

        [Test]
        public void TankSeparatesAtShuttleBayAndCachePaysOnce()
        {
            var sim=Launch(0,false);
            var r=sim.R;
            r.ev1=0;r.ev1T=.01;r.ev2=3;r.ev2T=.05;
            Wait(sim,1);
            var tank=r.junk.Single(j=>j.fuelDrop);
            Assert.That(tank.x,Is.EqualTo(sim.DeliveryX).Within(2));
            Assert.That(tank.y,Is.EqualTo(sim.DeliveryY).Within(3));
            Wait(sim,30);
            Assert.That(tank.y,Is.GreaterThan(sim.DeliveryY+8));
            var box=r.junk.Single(j=>j.cargoCache);
            int id=r.junk.Max(d=>d.id);
            sim.DebugKill(box);sim.DebugKill(box);
            Assert.AreEqual(1,r.crackedCaches.Count);
            Wait(sim,2);
            Assert.AreEqual(3,r.junk.Count(d=>d.id>id && d.k==SweepSim.Vault && d.free));
            Assert.AreEqual(0,r.crackedCaches.Count);
        }

        [Test]
        public void LaserIsAnchoredAtRackEvenWithBossZoom()
        {
            var sim=Launch(1);
            sim.S.lv[Array.FindIndex(SweepSim.Nodes,n=>n.id=="w_laser")]=1;
            sim.SetBossCameraView(4,500,340);
            sim.DebugFireW(1,480,250);
            var beam=sim.Events.Last(e=>e.kind==SwEv.Laser);
            sim.LaserOrigin(480,250,out var sx,out var sy);
            Assert.That(beam.x,Is.EqualTo(sx).Within(.001));
            Assert.That(beam.y,Is.EqualTo(sy).Within(.001));
            Assert.That(beam.x,Is.LessThan(sim.ShipX-20));
        }

        [Test]
        public void WinRetainsOriginalBossAndElapsedTimeEvenWhenPreviewReplacesRun()
        {
            var sim=Launch(0);
            Wait(sim,100);
            Assert.True(sim.DebugBreakGate());
            sim.R.fuel=0;
            Wait(sim,136);
            Assert.NotNull(sim.CompletedRun);
            Assert.AreNotSame(sim.R,sim.CompletedRun);
            Assert.AreEqual(SweepSim.OrbitOrder[0],sim.CompletedRun.launchOrbit);
            Assert.AreEqual(SweepSim.GateHp[0],sim.CompletedRun.launchGate.max);
            Assert.LessOrEqual(sim.CompletedRun.launchGate.hp,0);
            Assert.Greater(sim.CompletedRun.t,1.5);
        }
    }
}
