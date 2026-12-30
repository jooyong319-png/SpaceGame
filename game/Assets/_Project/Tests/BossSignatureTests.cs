using System;
using System.Linq;
using NUnit.Framework;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class BossSignatureTests
    {
        static SweepSim EndlessPilot(int seed, bool extraAttempt = false)
        {
            var sim = new SweepSim(new SweepState { main = 0, planets = 4095, orbit = 11 },
                new SweepMeta { bestZone = 11, won = true }, seed);
            if (extraAttempt) sim.S.lv[Array.FindIndex(SweepSim.Nodes, n => n.id == "boss_runs")] = 1;
            sim.M.history.Add(new PastCompany { company = sim.M.clone, won = true });
            sim.EnterEndless();
            return sim;
        }

        static void Land(SweepSim s)
        {
            s.R.fuel = 0;
            s.ManualFire = true;
            for (int n = 0; !s.R.over && n < 600; n++) Frame(s);
            Assert.That(s.R.over, Is.True);
        }

        static SweepSim Reload(SweepSim s, int seed)
        {
            var state = UnityEngine.JsonUtility.FromJson<SweepState>(UnityEngine.JsonUtility.ToJson(s.S));
            var meta = UnityEngine.JsonUtility.FromJson<SweepMeta>(UnityEngine.JsonUtility.ToJson(s.M));
            SweepSaveValidation.Validate(state, meta);
            return new SweepSim(state, meta, seed);
        }

        [TestCase(false)] [TestCase(true)]
        public void EndlessRetryKeepsBossAndExactHullThenStartsANewSeason(bool extraAttempt)
        {
            var s = EndlessPilot(29, extraAttempt);
            for (int floor = 1; floor <= 4; floor++)
            {
                s.SetOrbit(0);
                s.SetEndlessLook(0);
                Assert.That(s.DisplayOrbit, Is.Zero);
                s.StartRun();
                Assert.That(s.R.launchOrbit, Is.EqualTo(SweepSim.Mobius));
                Assert.That(s.R.launchGate, Is.Null);
                Land(s);
            }
            Assert.That(s.S.orbit, Is.EqualTo(s.MaxOrbit));
            Assert.That(s.M.depth, Is.EqualTo(5));
            int id = s.BossRank;
            int left = 0;
            for (int tries = extraAttempt ? 3 : 2; tries > 0; tries--)
            {
                s = Reload(s, 77 + tries);
                Assert.That(s.S.gateRuns, Is.EqualTo(tries));
                Assert.That(s.BossRank, Is.EqualTo(id));
                Assert.That(s.S.dead, Is.False);
                s.SetOrbit(0);
                s.StartRun();
                Assert.That(s.R.launchOrbit, Is.EqualTo(s.MaxOrbit));
                var gate = s.R.launchGate;
                Assert.That(gate, Is.Not.Null);
                Assert.That(gate.max, Is.EqualTo(93_750));
                if (left > 0) Assert.That(gate.hp, Is.EqualTo(left));
                gate.hp = left = 123;
                Land(s);
                Assert.That(s.M.depth, Is.EqualTo(5));
            }
            Assert.That(s.S.dead, Is.True);
            Assert.That(s.Events.Count(ev => ev.kind == SwEv.GameOver), Is.EqualTo(1));
            s = Reload(s, 94);
            Assert.That(s.S.dead, Is.True);
            Assert.That(s.BossRank, Is.EqualTo(id));
            s.NextClone();
            Assert.That(s.M.endless || s.M.won || s.S.dead, Is.False);
            Assert.That(s.M.depth, Is.Zero);
            Assert.That(s.M.bestDepth, Is.EqualTo(5));
            Assert.That(s.M.history.Count, Is.EqualTo(1));
            Assert.That(s.M.history[0].won, Is.True);
            Assert.That(s.Frontier, Is.Zero);
            Assert.That(s.M.seasonStart, Is.EqualTo(s.M.clone));
        }

        [Test]
        public void MobiusIsCosmeticOnlyAndKeepsTheSameFloorAcrossReloads()
        {
            var s = EndlessPilot(13);
            var control = EndlessPilot(13);
            Assert.That(s.DisplayOrbit, Is.EqualTo(SweepSim.Mobius));
            Assert.That(Array.IndexOf(SweepSim.OrbitOrder,SweepSim.Mobius), Is.EqualTo(-1));
            Assert.That(SweepSim.PlanetMulOf(SweepSim.Mobius), Is.EqualTo(SweepSim.PlanetMulOf(11)));
            Assert.That(s.Frontier, Is.EqualTo(11));
            var preview = s.R;
            for (int i=0; i<SweepSim.Orbits.Length; i++)
            {
                s.SetEndlessLook(i);
                Assert.That(s.DisplayOrbit, Is.EqualTo(i));
                Assert.That(s.S.orbit, Is.EqualTo(SweepSim.Mobius));
                Assert.That(s.R, Is.SameAs(preview));
                Assert.That(s.Rank, Is.EqualTo(11));
                Assert.That(s.HpMul, Is.EqualTo(control.HpMul));
                Assert.That(s.ValMult, Is.EqualTo(control.ValMult));
            }
            // Selecting a skin must not advance the RNG or move spawns.
            s.SetEndlessLook(4);
            s.StartRun(); control.StartRun();
            Assert.That(s.R.junk[0].x,Is.EqualTo(control.R.junk[0].x));
            Assert.That(s.R.junk[0].y,Is.EqualTo(control.R.junk[0].y));
            s.SetEndlessLook(2);
            Assert.That(s.DisplayOrbit,Is.EqualTo(4));
            Land(s);
            s = Reload(s,22);
            Assert.That(s.DisplayOrbit,Is.EqualTo(4));
            Assert.That(s.M.depth,Is.EqualTo(2));
            Assert.That(s.LaunchOrbit,Is.EqualTo(SweepSim.Mobius));
            s.S.version=55; s.S.orbit=0; s.S.endlessLook=0;
            s = Reload(s,23);
            Assert.That(s.DisplayOrbit,Is.EqualTo(SweepSim.Mobius));
            Assert.That(s.M.depth,Is.EqualTo(2));
        }

        [Test]
        public void EndlessCheckpointsNeverRepeatOrTriggerCleanup()
        {
            var s = EndlessPilot(55);
            int previous = -1, max = 0;
            for (int floor = 1; floor <= 60; floor++)
            {
                Assert.That(s.M.depth, Is.EqualTo(floor));
                Assert.That(s.GateUp, Is.EqualTo(floor % 5 == 0));
                int picked=s.BossRank;
                s.SetEndlessLook(floor%13);
                Assert.That(s.DisplayOrbit, Is.EqualTo(floor%13));
                Assert.That(s.BossRank, Is.EqualTo(picked));
                Assert.That(s.LaunchOrbit, Is.EqualTo(SweepSim.Mobius));
                s.StartRun();
                if (floor % 5 == 0)
                {
                    Assert.That(s.BossRank, Is.Not.EqualTo(previous));
                    previous = s.BossRank;
                    Assert.That(s.GateName, Is.EqualTo(SweepSim.GateNames[previous]));
                    Assert.That(s.R.launchGate.max, Is.GreaterThan(max));
                    max = s.R.launchGate.max;
                    Assert.That(s.DebugBreakGate(), Is.True);
                }
                else Assert.That(s.R.launchGate, Is.Null);
                Land(s);
                Assert.That(s.M.cleanReady || s.M.won || s.S.dead, Is.False);
                Assert.That(s.M.pendingEpisode, Is.Zero);
            }
            Assert.That(s.M.depth, Is.EqualTo(61));
            Assert.That(s.M.bestDepth, Is.EqualTo(61));
        }

        [Test]
        public void OldEndlessSaveGetsOneDrawAndEveryBossUsesItsOwnOpening()
        {
            var s = EndlessPilot(4);
            s.M.depth = 10;
            s.S.gateWait = 3;
            s.S.gateRuns = 0;
            s = Reload(s, 19);
            Assert.That(s.S.endlessBoss, Is.InRange(1, SweepSim.GateNames.Length));
            Assert.That(s.S.gateRuns, Is.EqualTo(2));
            for (int z = 0; z < SweepSim.GateNames.Length; z++)
            {
                s.S.endlessBoss = z + 1;
                s = Reload(s, 11 + z);
                s.ManualFire = true;
                s.StartRun();
                for (int frame = 0; frame < 360 && s.Boss.phase != 2; frame++) Frame(s);
                Assert.That(s.Boss.kind, Is.EqualTo(SweepSim.SignatureFor(z)));
                Assert.That(s.Boss.phase, Is.EqualTo(2));
                Assert.That(s.Frontier, Is.EqualTo(11));
                Assert.That(s.BossImpactFraction, Is.EqualTo(.10).Within(1e-6));
            }
        }

        [Test]
        public void BlackBoxGoesToOrdinaryDebrisInsteadOfTheBoss()
        {
            // This seed previously selected the Earth boss as the black box host.
            var s = new SweepSim(new SweepState {
                main = 0, planets = 1, runs = 3, gateWait = 0, gateRuns = 2
            }, new SweepMeta { totalRuns = 3 }, 160);
            s.Preview();
            s.StartRun();

            Assert.That(s.GateJunk, Is.Not.Null);
            Assert.That(s.GateJunk.att, Is.EqualTo(Att.None));
            Assert.That(s.R.junk.Count(d => d.att == Att.BBox), Is.EqualTo(1));
        }

        static SweepSim Launch(int z,int hull=0,int wide=0)
        {
            int mask=0;
            for(int i=0;i<=z;i++) mask|=1<<SweepSim.OrbitOrder[i];
            var s=new SweepSim(new SweepState{planets=mask,orbit=SweepSim.OrbitOrder[z],main=hull,
                gateWait=0,gateRuns=2,runs=28,runAvg=10000},new SweepMeta(),100+z+hull*20+wide);
            s.S.lv[Array.FindIndex(SweepSim.Nodes,n=>n.id=="o_wide")]=wide;
            s.ManualFire=true;
            s.StartRun();
            s.R.ev1T=s.R.ev2T=-1;
            s.R.fuel=s.R.max=70;
            for(int i=0;i<360 && s.Boss.phase!=2;i++)Frame(s);
            Assert.AreEqual(SweepSim.SignatureFor(z),s.Boss.kind);
            Assert.AreEqual(2,s.Boss.phase);
            Assert.IsNotEmpty(s.SignatureHint);
            return s;
        }

        static void Frame(SweepSim s,double x=480,double y=270,bool fire=false)
        {
            s.BossPointer(x,y,fire,fire&&!s.FireHeld);
            s.FireHeld=s.MouseHeld=fire;
            s.Tick(1.0/60,x,y,true,false);
        }
        static void Shoot(SweepSim s,int index)
        {
            var t=s.Boss.targets[index];Frame(s,t.x,t.y,true);
        }
        static void Solve(SweepSim s,int zone)
        {
            var b=s.Boss;
            if(b.t<.48){Frame(s);return;}
            if(zone>=7){
                var h=s.R.hazards.FirstOrDefault(o=>o.CanAim(s.R.t));
                if(h==null)Frame(s);else Frame(s,h.x,h.y,true);
                return;
            }
            int target=zone==3?8-b.step:zone==5?2-b.step:zone==6 || zone==1?b.step:0;
            Shoot(s,target);
        }

        static SweepSim AfterStationCore(int hull=0, int wide=0)
        {
            var s=Launch(0,hull,wide);
            Assert.IsNull(s.Boss.patrolShot);
            for(int i=0;i<490 && s.Boss.phase==2;i++)Solve(s,0);
            Assert.IsTrue(s.BossStunned);
            for(int i=0;i<220 && s.Boss.phase!=0;i++)Frame(s);
            Assert.IsTrue(s.StationPassActive);
            return s;
        }

        [TestCase(0,0)]
        [TestCase(1,0)]
        [TestCase(2,0)]
        [TestCase(0,20)]
        [TestCase(1,20)]
        [TestCase(2,20)]
        public void StationShotCanBeDestroyedInFlight(int hull,int wide)
        {
            var s=AfterStationCore(hull,wide);
            var shot=s.Boss.patrolShot;
            var gate=s.GateJunk;
            double start=s.R.t, angle=gate.a;
            for(int i=0;i<200 && shot.junk==null;i++)Frame(s);
            Assert.AreEqual(SweepSim.StationLaunchTime,s.R.t-start,.02);
            Assert.Greater(gate.a-angle,.65);
            Assert.AreEqual(gate.x,shot.startX,.001);
            Assert.AreEqual(gate.y,shot.startY,.001);
            Assert.AreEqual(1,shot.junk.hp);
            for(int i=0;i<60;i++)Frame(s);
            Assert.AreEqual(shot.x,shot.junk.x);
            Assert.AreEqual(shot.y,shot.junk.y);
            Frame(s,shot.x,shot.y,true);
            for(int i=0;i<310 && s.Boss.phase==0;i++)Frame(s);
            Assert.IsTrue(shot.done);
            Assert.IsFalse(shot.absorbed);
            Assert.AreEqual(0,s.R.lostToBoss);
            Assert.AreEqual(0,s.Boss.hitsTaken);
            Assert.AreEqual(7,s.R.t-start,.02);
            Assert.IsNull(s.Boss.patrolShot);
            Assert.AreEqual(BossPatternKind.Charge,s.Boss.kind);
        }

        [Test]
        public void StationMissCostsThreePercentOnceAndLeavesTimeBeforeCharge()
        {
            var s=AfterStationCore();
            var shot=s.Boss.patrolShot;
            for(int i=0;i<420 && !shot.absorbed;i++)Frame(s);
            Assert.IsTrue(shot.absorbed);
            Assert.AreEqual(SweepSim.StationFlight,shot.resolvedAt-shot.launchTime,.02);
            Assert.Greater(s.Boss.cooldown,1.8);
            for(int i=0;i<140 && s.Boss.phase==0;i++)Frame(s);
            Assert.AreEqual(1,s.Boss.hitsTaken);
            Assert.AreEqual(s.R.max*.03,s.R.lostToBoss,1e-6);
            Assert.IsFalse(s.R.junk.Any(d=>d.bossProjectile&&!d.dead));
            Assert.AreEqual(BossPatternKind.Charge,s.Boss.kind);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void StationWarpDoesNotConsumeAnAttackOrLaunchAnotherShell(bool intercept)
        {
            var s=AfterStationCore();
            var b=s.Boss;
            var gate=s.GateJunk;
            var shell=b.patrolShot;
            int serial=b.serial,turn=b.encounterTurn;
            bool preview=false,hidden=false,landed=false;
            double start=s.R.t;
            for(int i=0;i<435 && b.phase==0;i++)
            {
                if(intercept && !shell.done && shell.flight>.35)Frame(s,shell.x,shell.y,true);
                else Frame(s);
                if(b.phase!=0)break;
                Assert.AreEqual(serial,b.serial);
                Assert.AreEqual(turn,b.encounterTurn);
                Assert.IsFalse(s.R.junk.Any(d=>d.bossProjectile&&!d.dead&&d!=shell.junk));
                if(!s.OrbitWarpVisible)continue;
                Assert.IsTrue(intercept?shell.done:shell.absorbed);
                Assert.GreaterOrEqual(s.R.t-shell.resolvedAt,.32);
                if(s.OrbitWarpTime<0)preview=true;
                if(s.OrbitWarpHidden)
                {
                    hidden=true;
                    Assert.IsTrue(preview);
                    Assert.IsFalse(s.GateReady);
                    int hp=gate.hp;
                    s.DebugHit(gate,1);
                    Assert.AreEqual(hp,gate.hp);
                }
                if(b.orbitWarp.landed && !landed)
                {
                    Assert.IsTrue(hidden);
                    Assert.IsTrue(s.GateReady);
                    Assert.AreEqual(b.orbitWarp.x,gate.x,.01);
                    Assert.AreEqual(b.orbitWarp.y,gate.y,.01);
                    landed=true;
                }
            }
            Assert.IsTrue(landed);
            Assert.IsNull(b.orbitWarp);
            Assert.AreEqual(7,s.R.t-start,.02);
            Assert.AreEqual(BossPatternKind.Charge,b.kind);
            Assert.AreEqual(intercept?0:1,b.hitsTaken);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void StationShotClearsOnDefeatOrDisable(bool defeat)
        {
            var s=AfterStationCore();
            for(int i=0;i<150;i++)Frame(s);
            var projectile=s.Boss.patrolShot.junk;
            Assert.IsFalse(projectile.dead);
            if(defeat)s.GateJunk.dead=true;
            else s.BossPatternsEnabled=false;
            for(int i=0;i<180 && !s.R.over;i++)Frame(s);
            Assert.IsNull(s.Boss.patrolShot);
            Assert.IsTrue(projectile.dead);
            Assert.AreEqual(0,s.R.lostToBoss);
        }

        [TestCase(0)]
        [TestCase(20)]
        public void TravelRespectsFreezeAndOriginalAttackClock(int wide)
        {
            for(int z=1;z<12;z++)
            {
                var s=Launch(z,0,wide);
                var b=s.Boss;
                for(int i=0;i<680 && b.phase!=0;i++)Frame(s);
                Assert.IsTrue(s.BossCruising,b.kind.ToString());
                var gate=s.GateJunk;
                double start=s.R.t, gap=b.cooldown, fuelLost=s.R.lostToBoss;
                int serial=b.serial;
                bool accelerated=false;
                for(int f=0;f<450 && b.phase==0;f++)
                {
                    if(f==70)gate.frz=.65;
                    double x=gate.x,y=gate.y;
                    var shot=b.patrolShot;
                    if(shot?.junk!=null && shot.flight>=.42 && !shot.done)Frame(s,shot.x,shot.y,true);
                    else Frame(s);
                    if(gate.frz>0)
                    {
                        Assert.AreEqual(x,gate.x);
                        Assert.AreEqual(y,gate.y);
                    }
                    double speed=Math.Sqrt(b.wakeX*b.wakeX+b.wakeY*b.wakeY);
                    Assert.LessOrEqual(speed,240.001,b.kind.ToString());
                    accelerated |= speed>48;
                }
                Assert.IsTrue(accelerated,SweepSim.SignatureFor(z).ToString());
                Assert.AreEqual(gap,s.R.t-start,.02);
                Assert.AreEqual(fuelLost,s.R.lostToBoss);
                Assert.AreEqual(serial+1,b.serial);
                Assert.AreEqual(SweepSim.BossPatternAt(z,1),b.kind);
                Assert.IsFalse(s.BossCruising);
            }
        }

        static SweepSim PostSignature(int z,int hull=0,int wide=0)
        {
            var s=Launch(z,hull,wide);
            Assert.IsNull(s.Boss.patrolShot);
            for(int i=0;i<680 && s.Boss.phase!=0;i++)Frame(s);
            Assert.IsTrue(s.BossCruising);
            Assert.IsNotNull(s.Boss.patrolShot);
            return s;
        }

        [TestCase(0,0)]
        [TestCase(1,0)]
        [TestCase(2,0)]
        [TestCase(0,20)]
        [TestCase(1,20)]
        [TestCase(2,20)]
        public void EveryPatrolShotCanBeInterceptedWhileMoving(int hull,int wide)
        {
            for(int z=1;z<12;z++){
                var s=PostSignature(z,hull,wide);
                var b=s.Boss;
                var q=b.patrolShot;
                string label=b.kind.ToString();
                double loss=s.R.lostToBoss;
                int hits=b.hitsTaken;
                for(int n=0;n<190 && q.junk==null;n++)Frame(s);
                Assert.IsNotNull(q.junk,label);
                Assert.AreEqual(s.GateJunk.x,q.startX,1e-6,label);
                Assert.AreEqual(s.GateJunk.y,q.startY,1e-6,label);
                Assert.AreEqual(1,q.junk.hp,label);
                for(int n=0;n<135 && q.flight<.46;n++){
                    Frame(s);
                    Assert.AreEqual(q.x,q.junk.x,label);
                    Assert.AreEqual(q.y,q.junk.y,label);
                    Assert.AreEqual(q.radius,q.junk.bossProjectileRadius,label);
                }
                Frame(s,q.x,q.y,true);
                for(int n=0;n<350 && b.phase==0;n++)Frame(s);
                Assert.IsTrue(q.done && q.junk.dead && !q.absorbed,label);
                Assert.AreEqual(hits,b.hitsTaken,label);
                Assert.AreEqual(loss,s.R.lostToBoss,label);
                Assert.IsNull(b.patrolShot,label);
                Assert.AreEqual(SweepSim.BossPatternAt(z,1),b.kind,label);
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void PatrolRoundReachesTheGlassBeforeFuelIsLost(int fps)
        {
            for(int z=0;z<12;z++){
                var s=z==0?AfterStationCore():PostSignature(z);
                var q=s.Boss.patrolShot;
                string label=s.Patrol.ko;
                double loss=s.R.lostToBoss, last=0, halfway=0;
                for(int i=0;i<fps*7 && !q.absorbed;i++){
                    s.Tick(1.0/fps,480,270,false,false);
                    if(q.junk==null || q.absorbed)continue;
                    double px=q.radius/s.DeliveryUnit;
                    Assert.AreEqual(q.radius,q.junk.bossProjectileRadius,label);
                    Assert.GreaterOrEqual(px,last-1e-6,label);
                    Assert.AreEqual(loss,s.R.lostToBoss,label);
                    if(q.flight<=.5)halfway=px;
                    last=px;
                }
                Assert.IsTrue(q.absorbed,label);
                Assert.That(halfway,Is.InRange(18d,25d),label);
                Assert.GreaterOrEqual(last,90d,label);
                Assert.Greater(s.R.lostToBoss,loss,label);
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void PatrolCostsFuelOnceAtContactAndClearsBeforeNextAttack(int fps)
        {
            for(int z=1;z<12;z++){
                var s=PostSignature(z);
                var b=s.Boss;
                var q=b.patrolShot;
                string label=b.kind.ToString();
                int hits=b.hitsTaken;
                double loss=s.R.lostToBoss;
                bool warned=false;
                for(int n=0;n<fps*8 && b.phase==0;n++){
                    s.Tick(1.0/fps,480,270,false,false);
                    if(s.PatrolVisible && q.junk==null)warned=true;
                    if(!q.absorbed)Assert.AreEqual(loss,s.R.lostToBoss,label);
                }
                Assert.IsTrue(warned && q.absorbed && !q.done,label);
                Assert.AreEqual(s.Patrol.flight,q.resolvedAt-q.launchTime,1.01/fps,label);
                Assert.Greater(s.R.t-q.resolvedAt,.75,label);
                Assert.AreEqual(hits+1,b.hitsTaken,label);
                Assert.AreEqual(loss+s.R.max*(z<4?.03:z<8?.04:.05),s.R.lostToBoss,1e-6,label);
                Assert.IsTrue(q.junk.dead,label);
                Assert.IsNull(b.patrolShot,label);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PatrolStopsWhenTheBossLeaves(bool defeat)
        {
            for(int z=1;z<12;z++){
                var s=PostSignature(z);
                var q=s.Boss.patrolShot;
                double loss=s.R.lostToBoss;
                for(int i=0;i<190 && q.junk==null;i++)Frame(s);
                Assert.IsNotNull(q.junk);
                if(defeat)s.GateJunk.dead=true;
                else s.BossPatternsEnabled=false;
                for(int i=0;i<240 && !s.R.over;i++)Frame(s);
                Assert.IsNull(s.Boss.patrolShot);
                Assert.IsTrue(q.junk.dead);
                Assert.AreEqual(loss,s.R.lostToBoss);
            }
        }

        [Test]
        public void AutoLeavesPatrolRoundsForManualInterception()
        {
            for(int z=1;z<12;z++){
                var s=PostSignature(z);
                var q=s.Boss.patrolShot;
                for(int i=0;i<190 && q.junk==null;i++)Frame(s);
                s.AutoControlling=true;
                s.DebugHit(q.junk,100);
                Assert.IsFalse(q.done || q.junk.dead);
                s.AutoControlling=false;
                s.DebugHit(q.junk,1);
                Assert.IsTrue(q.done && q.junk.dead);
            }
        }

        [Test]
        public void NextPassAfterACommonAttackGetsOneFreshRound()
        {
            for(int z=1;z<12;z++){
                var s=PostSignature(z);
                var b=s.Boss;
                var original=b.patrolShot;
                int serial=b.serial;
                for(int f=0;f<1500 && (b.serial==serial||b.phase!=0);f++)Frame(s);
                Assert.AreEqual(serial+1,b.serial);
                Assert.IsTrue(original.junk.dead);
                var next=b.patrolShot;
                Assert.NotNull(next,b.kind.ToString());
                Assert.AreNotSame(original,next);
                for(int f=0;f<190 && next.junk==null;f++)Frame(s);
                Assert.NotNull(next.junk);
                Assert.AreEqual(1,s.R.junk.Count(d=>d.bossProjectile&&!d.dead));
            }
        }

        [TestCase(0,0)]
        [TestCase(1,0)]
        [TestCase(2,0)]
        [TestCase(0,20)]
        [TestCase(1,20)]
        [TestCase(2,20)]
        public void ManualCountersStunThenRestoreOrbitAndStartCommonPattern(int hull,int wide)
        {
            for(int z=0;z<12;z++) {
                var s=Launch(z,hull,wide);var b=s.Boss;
                string label=b.kind.ToString();
                for(int f=0;f<490 && b.phase==2;f++)Solve(s,z);
                Assert.IsTrue(s.BossStunned,label);
                Assert.AreEqual(z>=9?65:z>=7?51:37,s.GateDamage(s.GateJunk,20),label);
                Assert.AreEqual(0,b.hitsTaken,label);
                Assert.AreEqual(0,s.R.lostToBoss,label);
                for(int f=0;f<220 && b.phase!=0;f++)Frame(s);
                Assert.AreEqual(0,b.phase,label);
                Assert.IsFalse(s.BossStunned,label);
                Assert.AreEqual(z==0,s.StationPassActive,label);
                Assert.AreEqual(10,s.GateDamage(s.GateJunk,10),label);
                Assert.IsEmpty(s.R.hazards,label);
                Assert.IsFalse(s.R.junk.Any(j=>j.charged),label);
                var g=s.GateJunk;
                Assert.AreEqual(b.returnX,g.x,3,label);
                Assert.AreEqual(b.returnY,g.y,3,label);
                for(int f=0;f<460 && b.phase==0;f++)Frame(s);
                Assert.AreEqual(SweepSim.BossDeck(z)[1],b.kind,label);
                Assert.AreEqual(SweepSim.SignatureFor(z),SweepSim.BossPatternAt(z,2),label);
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void UnattendedFireCannotCounterAndPenaltyIsAppliedOnce(int hull)
        {
            for(int z=0;z<12;z++){
                var s=Launch(z,hull,20);var b=s.Boss;string label=b.kind.ToString();
                s.AutoControlling=true;
                for(int f=0;f<620 && b.phase!=0;f++){
                    if(b.phase==2)Solve(s,z);else Frame(s);
                }
                Assert.AreEqual(1,b.failures,label);
                Assert.IsFalse(s.BossStunned,label);
                Assert.AreEqual(z==1?0:1,b.hitsTaken,label);
                double fraction = new[] { .10, 0, .10, .10, .10, .10, .10, .15, .165, .18, .195, .21 }[z];
                Assert.AreEqual(70*fraction,s.R.lostToBoss,.00001,label);
                if(z==1)Assert.AreEqual(Math.Ceiling(s.GateJunk.max*.12),b.shield);
            }
        }

        [Test]
        public void StationCoreCountsSeparateDirectHitsAndNeverStrayShots()
        {
            var s=Launch(0);
            Assert.AreEqual(1,s.Boss.targets.Count);
            var core=s.Boss.targets[0];
            s.R.next=0;
            Frame(s,core.x+50*s.Boss.signature.unit,core.y,true);
            Assert.AreEqual(0,s.Boss.step);
            s.R.next=0;Shoot(s,0);
            s.R.next=0;Shoot(s,0);
            Assert.AreEqual(1,s.Boss.step);
            for(int i=0;i<14;i++)Frame(s);
            s.R.next=0;Shoot(s,0);
            Assert.AreEqual(2,s.Boss.step);
            Assert.IsFalse(s.BossStunned);
            for(int i=0;i<14;i++)Frame(s);
            s.R.next=0;Shoot(s,0);
            Assert.IsTrue(s.BossStunned);
            Assert.AreEqual(0,s.Boss.hitsTaken);
        }

        [TestCase(0,30)]
        [TestCase(0,60)]
        [TestCase(0,144)]
        [TestCase(2,30)]
        [TestCase(3,60)]
        [TestCase(4,120)]
        [TestCase(5,30)]
        [TestCase(6,60)]
        public void IncomingAttackCostsFuelOnlyOnceAtGlassContact(int zone,int fps)
        {
            var s=Launch(zone);
            var b=s.Boss;
            double dt=1.0/fps;
            for(int i=0;i<fps*8 && b.phase==2;i++)s.Tick(dt,0,0,false,false);
            Assert.AreEqual(3,b.phase);
            Assert.IsFalse(b.success);
            while(b.t+dt<s.BossImpactAt)s.Tick(dt,0,0,false,false);
            Assert.AreEqual(0,b.hitsTaken);
            Assert.AreEqual(0,s.R.lostToBoss);
            s.Tick(dt,0,0,false,false);
            Assert.AreEqual(1,b.hitsTaken);
            Assert.AreEqual(s.R.t,b.fuelDamageAt,.00001);
            Assert.AreEqual(7,s.R.lostToBoss,.00001);
            for(int i=0;i<fps*2;i++)s.Tick(dt,0,0,false,false);
            Assert.AreEqual(1,b.hitsTaken);
            Assert.AreEqual(7,s.R.lostToBoss,.00001);
        }

        [Test]
        public void ClosedVentsAndPrematureEngineShotsDoNotAdvance()
        {
            var s=Launch(1);
            Shoot(s,0);Assert.AreEqual(0,s.Boss.step);Assert.IsTrue(s.SignatureArmor);
            var u=Launch(6);
            Shoot(u,1);Assert.AreEqual(0,u.Boss.step);
            u.R.next=0;Shoot(u,u.EngineIndex);Assert.AreEqual(1,u.Boss.step);
            u.R.next=0;Shoot(u,u.EngineIndex);Assert.AreEqual(1,u.Boss.step);
        }

        [Test]
        public void VentsCanBreakRightFirstButNeverTwiceOnOneSide()
        {
            var s=Launch(1);
            for(int i=0;i<60 && !s.MoonExposed;i++)Frame(s);
            Assert.IsTrue(s.MoonExposed);
            Shoot(s,1);
            s.R.next=0;Shoot(s,1);
            Assert.AreEqual(1,s.Boss.step);
            s.R.next=0;Shoot(s,0);
            Assert.IsTrue(s.BossStunned);
        }

        [Test]
        public void EngineIsOnTheMovingShipAndOnlyVulnerableAtStops()
        {
            var s=Launch(6);
            var b=s.Boss;
            for(int j=0;j<SweepSim.EngineStops;j++){
                var pt=b.targets[j];
                for(int i=0;i<40 && !s.EngineVisible;i++)Frame(s);
                Assert.IsTrue(s.EngineVisible);
                Assert.AreEqual(pt.x,s.GateJunk.x,.01);
                Assert.AreEqual(pt.y,s.GateJunk.y,.01);
                s.R.next=0;Shoot(s,j);
                Assert.AreEqual(j+1,b.step);
                if(j==SweepSim.EngineStops-1)break;
                var next=b.targets[j+1];
                for(int i=0;i<12;i++) {
                    Assert.IsFalse(s.EngineVisible);
                    s.R.next=0;Shoot(s,j+1);
                    Assert.AreEqual(j+1,b.step);
                }
                Assert.That(Math.Abs(s.GateJunk.x-next.x),Is.InRange(1,Math.Abs(pt.x-next.x)-1));
            }
            Assert.IsTrue(s.BossStunned);
        }

        [Test]
        public void CometFliesOutFromProbeAndTurnsBackBeforeContact()
        {
            var s=Launch(8);
            var h=s.R.hazards.Single();
            double CenterDistance()=>Math.Abs(h.x-s.GateJunk.x)/s.Boss.signature.unit;
            Assert.Less(CenterDistance(),50);
            for(int i=0;i<126;i++)Frame(s);
            Assert.Greater(CenterDistance(),250);
            for(int i=0;i<130;i++)Frame(s);
            Assert.Less(CenterDistance(),116);
            Assert.AreEqual(0,s.R.lostToBoss);
            for(int i=0;i<24;i++)Frame(s);
            Assert.AreEqual(1,s.Boss.hitsTaken);
            Assert.AreEqual(70*.165,s.R.lostToBoss,.001);
        }

        [Test]
        public void NoProgressFromCenterOfSeamAndFastSwipeWorksEitherWay()
        {
            foreach(int start in new[]{0,8}){
                var s=Launch(3);
                Shoot(s,4);Assert.AreEqual(0,s.Boss.step);
                Frame(s);
                for(int i=start;i>=0 && i<=8;i+=start==0?2:-2)Shoot(s,i);
                Assert.IsTrue(s.BossStunned);
            }
        }

        [Test]
        public void SightOnlyConfirmsActiveTargetsAndValidDirectHits()
        {
            var moon=Launch(1);
            var vent=moon.Boss.targets[1];
            Assert.IsFalse(moon.CanCounterAt(vent.x,vent.y));
            Shoot(moon,1);
            Assert.IsTrue(double.IsNegativeInfinity(moon.Boss.signature.counterAt));
            for(int i=0;i<60 && !moon.MoonExposed;i++)Frame(moon);
            Assert.IsTrue(moon.CanCounterAt(vent.x,vent.y));
            moon.AutoControlling=true;
            Assert.IsFalse(moon.CanCounterAt(vent.x,vent.y));
            moon.AutoControlling=false;
            moon.R.next=0;Shoot(moon,1);
            Assert.IsFalse(moon.CanCounterAt(vent.x,vent.y));
            Assert.AreEqual(moon.R.t,moon.Boss.signature.counterAt,1e-6);
            for(int i=0;i<320 && !moon.MoonLocking;i++)Frame(moon);
            Assert.IsTrue(moon.MoonLocking);
            Assert.IsFalse(moon.MoonExposed);
            var u=Launch(6);
            var next=u.Boss.targets[1];
            Assert.IsFalse(u.CanCounterAt(next.x,next.y));
            Shoot(u,0);
            Assert.IsFalse(u.CanCounterAt(next.x,next.y));
            for(int i=0;i<32 && !u.EngineVisible;i++)Frame(u);
            Assert.IsTrue(u.CanCounterAt(next.x,next.y));
        }

        [TestCase(0,1)]
        [TestCase(8,-1)]
        public void EitherEndOfTheSeamCanBePickedInsideTheOverlap(int start,int dir)
        {
            var s=Launch(3);var b=s.Boss;
            var end=b.targets[start];var next=b.targets[start+dir];
            double x=(end.x+next.x)/2,y=(end.y+next.y)/2;
            Assert.IsTrue(s.CanCounterAt(x,y));
            Assert.IsFalse(s.CanCounterAt(b.targets[4].x,b.targets[4].y));
            Frame(s,x,y,true);
            Assert.AreEqual(dir,b.signature.direction);
            Assert.That(b.step,Is.InRange(1,2));
            Frame(s);
            int index=start+dir*b.step;
            Assert.IsTrue(s.CanCounterAt(b.targets[index].x,b.targets[index].y));
            Assert.IsFalse(s.CanCounterAt(end.x,end.y));
            for(int j=index;j>=0 && j<=8;j+=dir)Shoot(s,j);
            Assert.IsTrue(s.BossStunned);
            Assert.IsFalse(s.CanCounterAt(end.x,end.y));
        }

        [Test]
        public void IncomingIceAndSealedRiftsCannotLightTheManualSight()
        {
            var s=Launch(9);
            for(int i=0;i<380 && !s.R.hazards.Any(q=>q.IceIncoming(s.R.t));i++)Frame(s);
            var h=s.R.hazards.First(q=>q.IceIncoming(s.R.t));
            Assert.AreEqual(0,s.Boss.hitsTaken);
            Assert.IsFalse(s.CanCounterAt(h.x,h.y));
            Assert.That(s.SignatureHint,Is.Not.EqualTo(SweepSim.SignatureInstruction(BossPatternKind.IceFall)));
            var r=Launch(11);
            var a=r.R.hazards[0];var b=r.R.hazards[1];
            Assert.IsTrue(r.CanCounterAt(a.x,a.y));
            Frame(r,a.x,a.y,true);
            Assert.IsFalse(r.CanCounterAt(a.x,a.y));
            Assert.IsTrue(r.CanCounterAt(b.x,b.y));
            for(int i=0;i<104;i++)Frame(r);
            Assert.IsTrue(r.CanCounterAt(a.x,a.y));
        }

        [Test]
        public void IceFragmentsStayAtTheBreakPointWhileOtherCrystalsKeepOrbiting()
        {
            var s=Launch(5);
            var target=s.Boss.targets[0];var remaining=s.Boss.targets[1];
            Shoot(s,0);
            Assert.IsTrue(target.done);
            double x=target.endX,y=target.endY,previousX=remaining.x;
            Assert.AreEqual(target.x,x,2*s.Boss.signature.unit);
            Assert.AreEqual(target.y,y,2*s.Boss.signature.unit);
            for(int i=0;i<18;i++)Frame(s);
            Assert.AreEqual(x,target.endX);Assert.AreEqual(y,target.endY);
            Assert.AreNotEqual(previousX,remaining.x);
            Assert.IsFalse(s.CanCounterAt(x,y));
        }

        [Test]
        public void ConfirmationStaysAtTheLastManualHitAndExpires()
        {
            foreach(int z in new[]{0,1,6,9,11}) {
                var s=Launch(z);
                for(int i=0;i<42 && z==1 && !s.MoonExposed;i++)Frame(s);
                double x=z<7?s.Boss.targets[0].x:s.R.hazards[0].x;
                double y=z<7?s.Boss.targets[0].y:s.R.hazards[0].y;
                Assert.IsTrue(s.CanCounterAt(x,y));
                Frame(s,x,y,true);
                var sig=s.Boss.signature;
                Assert.IsTrue(sig.JustHit(s.R,x,y),z.ToString());
                Assert.IsFalse(sig.JustHit(s.R,x+40*sig.unit,y));
                for(int j=0;j<8;j++)Frame(s,x,y);
                Assert.IsFalse(sig.JustHit(s.R,x,y));
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void ManualOverrideRestoresAllTwelveCounterWindows(int hull)
        {
            for(int z=0;z<12;z++) {
                var s=Launch(z,hull,20);
                s.S.lv[Array.FindIndex(SweepSim.Nodes,n=>n.id=="auto_pilot")]=1;
                s.SetAutoInput(true,false);
                Assert.IsTrue(s.AutoControlling);
                for(int j=0;j<31;j++)Frame(s);
                Assert.IsFalse(s.CanCounterAt(s.GateJunk.x,s.GateJunk.y));
                s.SetAutoInput(true,true);
                Assert.IsFalse(s.AutoControlling);
                for(int j=0;j<470 && s.Boss.phase==2;j++)Solve(s,z);
                Assert.IsTrue(s.BossStunned,s.Boss.kind.ToString());
                s.SetAutoInput(true,false);
                Assert.IsTrue(s.AutoControlling);
                Assert.AreEqual(0,s.R.lostToBoss);
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void IceLossIsProportionalAndOnlyAppliedAfterTheLastInterceptFrame(int survivors)
        {
            var s=Launch(9);
            var mass=s.R.hazards[0];
            for(int i=3;i>survivors;i--) {
                s.R.next=0;
                Frame(s,mass.x,mass.y,true);
                Frame(s);
            }
            for(int i=0;i<160 && mass.Active;i++)Frame(s);
            Assert.AreEqual(survivors,s.R.hazards.Count(h=>h.fragment && h.Active));
            for(int i=0;i<190 && !s.R.hazards.Any(h=>h.IceIncoming(s.R.t));i++)Frame(s);
            Assert.AreEqual(0,s.R.lostToBoss);
            for(int i=0;i<60;i++)Frame(s);
            Assert.AreEqual(1,s.Boss.hitsTaken);
            Assert.AreEqual(70*.18*survivors/3.0,s.R.lostToBoss,1e-6);
        }

        [Test]
        public void LateSolarCounterNeverSelectsAnUnlitFlare()
        {
            var s=Launch(10);
            var first=s.R.hazards[0];var second=s.R.hazards[1];var third=s.R.hazards[2];
            Assert.IsTrue(s.CanCounterAt(first.x,first.y));
            Assert.IsFalse(s.CanCounterAt(second.x,second.y));
            Frame(s,first.x,first.y,true);
            Assert.IsFalse(s.CanCounterAt(second.x,second.y));
            for(int j=0;j<71;j++)Frame(s);
            Assert.IsFalse(s.R.hazards.Contains(first));
            Assert.IsTrue(s.CanCounterAt(second.x,second.y));
            Assert.IsFalse(s.CanCounterAt(third.x,third.y));
            Frame(s,second.x,second.y,true);
            for(int j=0;j<71;j++)Frame(s);
            Assert.IsTrue(s.CanCounterAt(third.x,third.y));
            Frame(s,third.x,third.y,true);
            Frame(s);
            Assert.IsTrue(s.BossStunned);
        }

        [Test]
        public void GreatSpotRegrowsAndBreakingTheBossCancelsPendingContact()
        {
            var s=Launch(4);
            for(int i=0;i<65;i++)Shoot(s,0);
            double built=s.Boss.signature.progress;
            for(int i=0;i<30;i++)Frame(s);
            Assert.That(s.Boss.signature.progress,Is.InRange(.1,built-.05));
            for(int z=0;z<12;z++){
                s=Launch(z);s.DebugBreakGate();
                Assert.IsFalse(s.SignatureActive);
                Assert.IsEmpty(s.R.hazards);
                Assert.IsFalse(s.R.junk.Any(j=>j.charged));
                Assert.AreEqual(0,s.R.lostToBoss);
            }
        }
    }
}
