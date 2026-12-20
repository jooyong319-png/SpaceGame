using System;
using System.Linq;
using NUnit.Framework;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class AutoThreatTests
    {
        static readonly string[] Inherited = { "auto_speed", "auto_scan", "auto_cluster", "auto_boss", "auto_volley" };
        static int Ix(string id) => Array.FindIndex(SweepSim.Nodes,n=>n.id==id);
        static SweepSim New(int zone=7,int ship=0,bool boss=false)
        {
            int mask=0;
            for(int i=0;i<=zone;i++)mask|=1<<SweepSim.OrbitOrder[i];
            return new SweepSim(new SweepState{planets=mask,orbit=SweepSim.OrbitOrder[zone],main=ship,
                cash=1e10,gateWait=boss?0:2,runs=24,runAvg=10000},new SweepMeta(),92);
        }
        static void Buy(SweepSim s,params string[] ids)
        {
            foreach(string id in ids)Assert.IsTrue(s.BuyTile(Ix(id)),id+" "+s.State(Ix(id)));
        }
        static void Wait(SweepSim s,int frames)
        {
            for(int i=0;i<frames;i++)s.Tick(1.0/60,0,0,false,false);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OldAutoKeepsOnlyItsOriginalFeatures(bool owned)
        {
            var state=new SweepState{main=0,version=50,lv=new int[331],skillLedgerVersion=1,skillPaid=new double[331],cash=400};
            if(owned){state.lv[Ix("auto_pilot")]=1;state.skillPaid[Ix("auto_pilot")]=1200000;}
            var meta=new SweepMeta();
            SweepSaveValidation.Validate(state,meta);
            var s=new SweepSim(state,meta,22);
            SweepSaveValidation.Validate(s.S,s.M);
            Assert.That(s.S.cash,Is.EqualTo(400));
            foreach(string id in Inherited)Assert.That(s.Lv(id),Is.EqualTo(owned?1:0),id);
            foreach(string id in new[]{"auto_value","auto_fuel","auto_hazard"})Assert.That(s.Lv(id),Is.Zero,id);
            Assert.That(s.S.skillPaid.Sum(),Is.EqualTo(owned?1200000:0));
            var current=New();
            Buy(current,"auto_pilot");
            Assert.That(new SweepSim(current.S,current.M,33).Lv("auto_boss"),Is.Zero);
        }

        [Test]
        public void AutoHasPlanetAndParentGatesAndSurvivesRouteReset()
        {
            Assert.IsFalse(New(3).BuyTile(Ix("auto_pilot")));
            var j=New(4);Buy(j,"auto_pilot");
            Assert.IsFalse(j.BuyTile(Ix("auto_speed")));
            var s=New(5);Buy(s,"auto_pilot","auto_speed","auto_scan");
            Assert.IsFalse(s.BuyTile(Ix("auto_boss")));
            var u=New(6);Buy(u,"auto_pilot","auto_speed","auto_scan","auto_fuel");
            Assert.IsFalse(u.BuyTile(Ix("auto_hazard")));
            var n=New();
            foreach(string id in Inherited.Concat(new[]{"auto_value","auto_fuel","auto_hazard"}))
                Assert.IsFalse(n.BuyTile(Ix(id)),id);
            Buy(n,"auto_pilot","auto_speed","auto_scan","auto_fuel","auto_hazard","w_laser");
            Assert.IsTrue(n.ResetSkillRoute(SweepSim.SkillRoute(Ix("w_laser"))));
            Assert.AreEqual(1,n.Lv("auto_hazard"));
            Assert.AreEqual(0,n.Lv("auto_boss"));
            Buy(n,"auto_cluster","auto_value","auto_boss","auto_volley");
        }

        [Test]
        public void BasicTargetsNearbyDebrisAndUpgradesChangeDecisionAndSpeed()
        {
            var s=New();Buy(s,"auto_pilot");s.StartRun();s.R.junk.Clear();
            var near=new Junk{x=50,y=0,k=SweepSim.Chip,hp=10,fade=1};
            var vault=new Junk{x=200,y=0,k=SweepSim.Vault,hp=10,fade=1};
            var fuel=new Junk{x=400,y=0,k=SweepSim.Fuel,hp=1,fade=1};
            s.R.junk.Add(near);s.R.junk.Add(fuel);
            for(int i=0;i<4;i++)s.R.junk.Add(new Junk{x=190+i,y=0,hp=10,fade=1});
            s.R.junk.Add(vault);
            var pilot=new SweepAutoAim();double x=0,y=0;
            pilot.Tick(s,.1,ref x,ref y);Assert.AreSame(near,pilot.Target);Assert.That(x,Is.EqualTo(29).Within(.001));
            s.S.lv[Ix("auto_speed")]=s.S.lv[Ix("auto_scan")]=s.S.lv[Ix("auto_cluster")]=1;
            x=0;pilot.Reset();pilot.Tick(s,.1,ref x,ref y);
            Assert.AreNotSame(near,pilot.Target);Assert.That(x,Is.EqualTo(38).Within(.001));
            s.S.lv[Ix("auto_value")]=1;pilot.Tick(s,.61,ref x,ref y);Assert.AreSame(vault,pilot.Target);
            s.S.lv[Ix("auto_fuel")]=1;s.R.fuel=s.R.max*.29;pilot.Tick(s,.61,ref x,ref y);
            Assert.AreSame(fuel,pilot.Target);
        }

        [Test]
        public void AutoSalvoRequiresBothTheUpgradeAndEnabledAuto()
        {
            var s=New();Buy(s,"auto_pilot","auto_speed","auto_scan","auto_boss");
            s.SetAutoInput(true,false);
            Assert.IsTrue(s.VolleyManual);
            Buy(s,"auto_volley");
            s.SetAutoInput(false,false);
            Assert.IsTrue(s.VolleyManual);
            s.SetAutoInput(true,false);
            Assert.IsFalse(s.VolleyManual);
            Assert.IsFalse(s.VolleyOn);
            s.S.lv[Ix("v_volley")]=s.S.lv[Ix("w_laser")]=s.S.lv[Ix("w_frz")]=1;
            s.StartRun();s.R.volley=.999;s.R.next=0;
            var j=s.R.junk.First();
            s.Tick(.02,j.x,j.y,true,false);
            Assert.That(s.R.volleyT,Is.GreaterThan(0));
            Wait(s,90);
            Assert.LessOrEqual(s.R.volleyT,0,"A launched salvo continues when the cursor leaves");
        }

        [Test]
        public void NormalFlightsAndCleanupDoNotSpawnBossWaves()
        {
            for(int z=0;z<12;z++)
            {
                var s=New(z);s.StartRun();s.R.fuel=1000;
                Wait(s,65*60);
                Assert.IsEmpty(s.R.hazards);
                Assert.AreEqual(0,s.R.hazardWaves,"zone "+z);
                Assert.AreEqual(0,s.R.lostToBoss);
            }
            var clean=New(11);clean.M.cleanReady=true;clean.StartRun();Wait(clean,630);
            Assert.AreEqual(0,clean.R.hazardWaves);
            Assert.AreEqual(0,clean.R.weatherCount);
        }

        [Test]
        public void SalvageAutoPicksDroppedCargoThenVaultAndKeepsFuelPriority()
        {
            var s=New();Buy(s,"auto_pilot","auto_speed","auto_scan","auto_fuel","auto_hazard");
            s.StartRun();s.R.junk.Clear();
            var box=new Junk{x=400,hp=1,fade=1,cargoCache=true};
            var vault=new Junk{x=300,hp=1,fade=1,k=SweepSim.Vault};
            var fuel=new Junk{x=200,hp=1,fade=1,k=SweepSim.Fuel};
            s.R.junk.AddRange(new[]{new Junk{x=10,hp=1,fade=1},fuel,vault,box});
            var pilot=new SweepAutoAim();double x=0,y=0;
            pilot.Tick(s,.1,ref x,ref y);Assert.AreSame(box,pilot.Target);
            box.dead=true;pilot.Tick(s,.61,ref x,ref y);Assert.AreSame(vault,pilot.Target);
            s.R.fuel=s.R.max*.1;
            pilot.Tick(s,.61,ref x,ref y);Assert.AreSame(fuel,pilot.Target);
        }

        [Test]
        public void HelmetReducesTheDisplayedAndAppliedImpactOnOuterBosses()
        {
            var s=New(7,0,true);
            s.M.keepsakes |= 1L << 4;
            Assert.IsTrue(s.EquipKeepsake(4,true));
            s.StartRun();
            s.DebugStartBossPattern(BossPatternKind.Thunder);
            Assert.That(s.BossImpactFraction,Is.EqualTo(.135).Within(.00001));
            Wait(s,420);
            Assert.That(s.R.lostToBoss,Is.EqualTo(s.R.max*.135).Within(.00001));
            s.DebugStartBossPattern(BossPatternKind.Charge);
            Assert.That(s.BossImpactFraction,Is.EqualTo(.09).Within(.00001));
        }

        [TestCase(7,0,.15)]
        [TestCase(8,1,.165)]
        [TestCase(9,2,.18)]
        [TestCase(10,0,.195)]
        [TestCase(11,2,.21)]
        public void SalvageAutoCannotSolveBossAttacks(int zone,int ship,double loss)
        {
            var s=Encounter(zone,ship,20);
            foreach(string id in new[]{"auto_pilot","auto_speed","auto_scan","auto_fuel","auto_hazard"})
                s.S.lv[Ix(id)]=1;
            s.SetAutoInput(true,false);
            var pilot=new SweepAutoAim();double x=480,y=310;
            for(int i=0;i<420;i++)
            {
                bool aim=pilot.Tick(s,1.0/60,ref x,ref y);
                s.FireHeld=aim;
                s.Tick(1.0/60,x,y,aim,false);
            }
            Assert.AreEqual(1,s.Events.Count(e=>e.kind==SwEv.HazardImpact));
            Assert.AreEqual(s.R.max*loss,s.R.lostToBoss,.0001);
            Assert.AreEqual(1,s.Boss.hitsTaken);
            Assert.IsFalse(s.Events.Any(e=>e.kind==SwEv.HazardBreak));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void BasicAutoDoesNotInterceptButManualFireCan(int ship)
        {
            var s=Encounter(7,ship);
            var h=s.R.hazards[0];s.AutoControlling=true;s.FireHeld=true;
            s.R.next=0;
            s.Tick(.05,h.x,h.y,true,false);Assert.IsTrue(h.Active);
            s.AutoControlling=false;s.FireHeld=s.MouseHeld=true;
            for(int i=0;i<45 && h.Active;i++)s.Tick(1.0/60,h.x,h.y,true,false);
            Assert.IsFalse(h.Active);Assert.IsFalse(h.missed);
        }

        [Test]
        public void AManualMissileCanFinishItsFlightAfterReleasingControl()
        {
            var s=New(7,SweepSim.MissileShip,true);
            Buy(s,"auto_pilot","auto_speed","auto_scan","auto_fuel","auto_hazard");
            s.StartRun();s.DebugStartBossPattern(BossPatternKind.Targets);
            for(int i=0;i<140 && s.Boss.phase!=2;i++)Wait(s,1);
            var relay=s.Boss.targets.First(q=>q.junk!=null).junk;
            s.SetAutoInput(true,true);s.MouseHeld=s.FireHeld=true;s.R.next=0;
            s.Tick(.02,relay.x,relay.y,true,false);
            Assert.IsTrue(s.R.missiles.Any(m=>m.tg==relay));
            s.SetAutoInput(true,false);s.MouseHeld=false;
            Wait(s,75);
            Assert.Less(relay.hp,relay.max);
        }


        // Keep the cursor on the playfield so the weapon cooldown continues between shots.
        static void AimIdle(SweepSim s,int frames)
        {
            s.FireHeld=s.MouseHeld=false;
            for(int i=0;i<frames;i++)s.Tick(1.0/60,0,0,true,false);
        }
        static SweepSim Encounter(int zone,int ship=0,int wide=0)
        {
            var s=New(zone,ship,true);
            s.S.lv[Ix("o_wide")]=wide;
            s.StartRun();s.ManualFire=true;
            s.DebugStartBossPattern(SweepSim.SignatureFor(zone));
            for(int f=0;f<100 && s.Boss.phase==1;f++)AimIdle(s,1);
            Assert.AreEqual(2,s.Boss.phase);
            s.R.next=0;
            return s;
        }
        static void Shoot(SweepSim s,FlightHazard h,int frames=1)
        {
            s.FireHeld=s.MouseHeld=true;
            for(int i=0;i<frames;i++)s.Tick(1.0/60,h.x,h.y,true,false);
            s.FireHeld=s.MouseHeld=false;
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void OnlyTheNextOfThreeConductorsBreaks(int ship)
        {
            var s=Encounter(7,ship);
            var chain=s.R.hazards.OrderBy(h=>h.sequence).ToArray();
            CollectionAssert.AreEqual(new[]{1,2,3},chain.Select(h=>h.sequence));
            Assert.AreEqual(3,chain.Select(h=>h.conductor).Distinct().Count());
            AimIdle(s,25);
            for(int i=0;i<3;i++)
            {
                Assert.AreEqual(1,chain.Count(h=>h.CanAim(s.R.t)));
                if(i<2){
                    s.R.next=0;Shoot(s,chain[i+1]);
                    Assert.IsFalse(chain[i+1].conductor.dead);
                    Assert.AreEqual(i,s.Boss.step);
                }
                s.R.next=0;Shoot(s,chain[i]);
                Assert.IsTrue(chain[i].conductor.dead);
                Assert.AreEqual(2-i,chain.Count(h=>h.Active));
                AimIdle(s,10);
            }
            Assert.IsTrue(s.BossStunned);
            Assert.IsTrue(chain.All(h=>!h.conductor.charged));
            AimIdle(s,240);
            Assert.IsFalse(s.Events.Any(e=>e.kind==SwEv.HazardImpact));
        }

        [Test]
        public void LightningOrderVariesAndPartialBreakStillHitsOnce()
        {
            var orders=new System.Collections.Generic.HashSet<string>();
            for(int seed=0;seed<12;seed++)
            {
                var s=new SweepSim(New(7,0,true).S,new SweepMeta(),seed);
                s.StartRun();s.ManualFire=true;
                s.DebugStartBossPattern(SweepSim.SignatureFor(7));
                for(int f=0;f<100 && s.Boss.phase==1;f++)AimIdle(s,1);
                orders.Add(string.Join("",s.R.hazards.Select(h=>h.sequence)));
                AimIdle(s,25);
                s.R.next=0;Shoot(s,s.R.hazards.Single(h=>h.sequence==1));
                AimIdle(s,360);
                Assert.AreEqual(1,s.Boss.hitsTaken);
                Assert.AreEqual(1,s.Events.Count(e=>e.kind==SwEv.HazardImpact));
            }
            Assert.Greater(orders.Count,2);
        }

        [Test]
        public void FarmingWeatherOnlyUsesOrdinaryDebrisAndNeverGrantsBossHits()
        {
            for(int z=0;z<12;z++)
            {
                var s=New(z);s.StartRun();s.ManualFire=true;
                s.R.disturbanceAt=.05;
                AimIdle(s,10);
                Assert.IsTrue(s.R.WarningActive,"zone "+z);
                Assert.IsTrue(s.R.junk.Contains(s.R.unstable));
                Assert.IsFalse(s.R.unstable.BossConstruct);
                var r=s.R;
                if(z%2==0) {
                    s.DebugKill(r.unstable);
                    if(r.linkedThreat!=null)s.DebugKill(r.linkedThreat);
                    AimIdle(s,1);
                    Assert.IsTrue(r.weatherStopped);
                    Assert.AreEqual(0,r.lostToHazards);
                } else {
                    AimIdle(s,420);
                    Assert.IsFalse(r.weatherStopped);
                    Assert.That(r.lostToHazards,Is.InRange(.4,1.1));
                }
                Assert.IsFalse(r.WarningActive);
                Assert.AreEqual(0,s.Boss.hitsTaken);
                Assert.AreEqual(0,r.lostToBoss);
                var b=New(z,0,true);b.StartRun();b.R.disturbanceAt=0;
                AimIdle(b,30);Assert.AreEqual(0,b.R.weatherCount);
            }
        }

        [TestCase(10.0,false)]
        [TestCase(10.0,true)]
        [TestCase(.9,false)]
        public void FarmFeedbackTracksActualFuelLossAndExpires(double fuel,bool stop)
        {
            var s=New();s.StartRun();s.ManualFire=true;
            var r=s.R;
            r.disturbanceAt=.05;
            AimIdle(s,10);
            Assert.IsTrue(r.WarningActive);
            Assert.IsFalse(r.WeatherResultVisible);
            r.fuel=fuel;
            r.deadline=r.t;
            if(stop)s.DebugKill(r.unstable);
            AimIdle(s,1);
            Assert.IsTrue(r.WeatherResultVisible);
            Assert.AreEqual(stop,r.weatherStopped);
            Assert.AreEqual(!stop && fuel>1,r.WeatherHit);
            Assert.AreEqual(stop?0:-r.weatherFuel,r.lostToHazards,1e-6);
            Assert.AreEqual(0,r.lostToBoss);
            if(fuel<=1)Assert.AreEqual(0,r.weatherFuel);
            r.t=r.weatherEnd+1.6;
            Assert.IsFalse(r.WeatherResultVisible);
            Assert.IsFalse(r.WeatherHit);
        }

        [TestCase(1.0/30)]
        [TestCase(1.0/60)]
        [TestCase(1.0/144)]
        public void LightningDamagesExactlyOnceOnFirstContact(double dt)
        {
            var s=Encounter(7);
            var center=s.R.hazards.Single(h=>h.sequence==1);
            double deadline=center.start+FlightHazard.LightningCharge+FlightHazard.LightningTravel;
            double previous=0;
            while(s.R.t+dt<deadline)
            {
                s.Tick(dt,0,0,false,false);
                double reach=center.LightningReach(s.R.t);
                Assert.That(reach,Is.InRange(previous,1.0));
                Assert.Less(reach,1);
                previous=reach;
                Assert.IsTrue(center.CanAim(s.R.t));
                Assert.AreEqual(0,s.R.hazardLoss);
            }
            Assert.Greater(previous,.85);
            Assert.IsFalse(s.Events.Any(e=>e.kind==SwEv.HazardImpact));
            double fuel=s.R.fuel;
            s.Tick(dt,0,0,false,false);
            Assert.AreEqual(1,center.LightningReach(s.R.t));
            Assert.AreEqual(s.R.t,s.R.hazardHitAt);
            Assert.That(fuel-s.R.fuel,Is.EqualTo(s.R.max*.15+SweepSim.FuelIdle*dt).Within(.000001));
            Assert.IsTrue(s.R.hazards.All(h=>h.missed && !h.Active && !h.conductor.charged));
            Wait(s,75);
            Assert.AreEqual(1,s.Events.Count(e=>e.kind==SwEv.HazardImpact));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void ALastMomentThirdShotCancelsLightningInFlight(int ship)
        {
            var s=Encounter(7,ship);
            var chain=s.R.hazards.OrderBy(h=>h.sequence).ToArray();
            for(int i=0;i<2;i++){AimIdle(s,25);s.R.next=0;Shoot(s,chain[i]);}
            var center=chain[2];
            while(s.R.t-center.start<FlightHazard.LightningCharge+FlightHazard.LightningTravel-.062)AimIdle(s,1);
            Assert.Greater(center.LightningReach(s.R.t),.85);
            s.R.next=0;Shoot(s,center);
            Assert.IsTrue(s.R.hazards.All(h=>!h.Active && !h.missed));
            Wait(s,100);
            Assert.Less(center.LightningReach(s.R.t),1);
            Assert.AreEqual(0,s.R.hazardLoss);
            Assert.IsFalse(s.Events.Any(e=>e.kind==SwEv.HazardImpact));
        }

        [Test]
        public void CometLosesFractureProgressWhenTheCursorLeaves()
        {
            var s=Encounter(8);
            var h=s.R.hazards.Single();
            AimIdle(s,24);Shoot(s,h,26);
            Assert.That(h.tracking,Is.GreaterThan(.32));
            AimIdle(s,24);
            Assert.AreEqual(0,h.tracking);
            Assert.IsTrue(h.Active);
            Shoot(s,h,55);
            Assert.IsFalse(h.Active);
            Assert.IsFalse(h.missed);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void EarlyIceShotsReduceTheNumberOfFragmentsAndFuelPenalty(int shots)
        {
            var s=Encounter(9);
            var h=s.R.hazards.Single();
            AimIdle(s,24);
            for(int i=0;i<shots;i++){Shoot(s,h);AimIdle(s,31);}
            while(s.R.t-h.start<2.55)AimIdle(s,1);
            var shards=s.R.hazards.Where(q=>q.Active && q.fragment).ToArray();
            Assert.AreEqual(3-shots,shards.Length);
            Assert.AreEqual(shards.Length,shards.Select(q=>q.startX).Distinct().Count());
            double unit=s.ViewHalf*100/540;
            foreach(var shard in shards)
            {
                Assert.That(shard.slot,Is.GreaterThanOrEqualTo(shots));
                Assert.That((shard.startX-h.x)/unit,Is.EqualTo(h.IceOffsetX(shard.slot)).Within(.001));
                Assert.That((shard.startY-h.y)/unit,Is.EqualTo(h.IceOffsetY(shard.slot)).Within(.001));
            }
            AimIdle(s,180);
            Assert.AreEqual(0,s.R.hazardLoss);
            Assert.IsTrue(shards.All(q=>q.Active && !q.CanAim(s.R.t)));
            AimIdle(s,32);
            Assert.AreEqual(s.R.max*.18*(3-shots)/3,s.R.hazardLoss,.0001);
            Assert.AreEqual(shots==3?0:1,s.Events.Count(e=>e.kind==SwEv.HazardImpact));
        }

        [TestCase(0,0)]
        [TestCase(1,9)]
        [TestCase(2,20)]
        public void OnlySurvivingIceHitsTheGlassAfterTheOriginalWindow(int ship,int wide)
        {
            var s=Encounter(9,ship,wide);
            AimIdle(s,160);
            var shards=s.R.hazards.Where(q=>q.fragment).ToArray();
            Assert.AreEqual(3,shards.Length);
            var last=shards[2];
            Assert.AreEqual(3,last.duration);
            double deadline=last.start+last.duration;
            while(s.R.t<deadline-.06)AimIdle(s,1);
            Assert.IsTrue(shards.All(q=>q.CanAim(s.R.t)));
            Shoot(s,shards[0]);
            Assert.IsFalse(shards[0].Active);
            while(s.R.t<deadline+.04)AimIdle(s,1);
            Assert.IsFalse(last.CanAim(s.R.t));
            Assert.AreEqual(last.endX,last.x,.001);
            Assert.AreEqual(last.endY,last.y,.001);
            Assert.AreEqual(1,s.Events.Count(e=>e.kind==SwEv.HazardPulse && e.v==0));
            s.R.next=0;
            Shoot(s,last);
            Assert.IsTrue(last.Active);
            while(s.R.t<deadline+FlightHazard.IceTravel-.02)AimIdle(s,1);
            Assert.AreEqual(0,s.R.hazardLoss);
            Assert.IsFalse(s.Events.Any(e=>e.kind==SwEv.HazardImpact));
            double before=s.R.fuel;
            AimIdle(s,2);
            Assert.IsTrue(last.missed);
            Assert.AreEqual(s.R.max*.18*2/3,before-s.R.fuel-1.0/60,.0001);
            Assert.AreEqual(deadline+FlightHazard.IceTravel,last.finish,.017);
            AimIdle(s,60);
            Assert.AreEqual(s.R.max*.18*2/3,s.Events.Single(e=>e.kind==SwEv.HazardImpact).v,.0001);
        }

        [Test]
        public void OnlyTheBrightVentCanBeHit()
        {
            var s=Encounter(10);
            var vents=s.R.hazards.ToArray();
            AimIdle(s,25);Shoot(s,vents[1]);
            Assert.IsTrue(vents[1].Active);
            foreach(var h in vents)
            {
                AimIdle(s,32);
                Assert.AreSame(h,vents.Single(q=>q.CanAim(s.R.t)));
                Shoot(s,h);
                Assert.IsFalse(h.Active);
            }
            Assert.AreEqual(3,s.Events.Count(e=>e.kind==SwEv.HazardBreak));
        }

        [Test]
        public void EitherRiftEndCanBeSealedFirstButOneEndAloneReopens()
        {
            var s=Encounter(11);
            var ends=s.R.hazards.ToArray();
            AimIdle(s,25);Shoot(s,ends[1]);
            Assert.IsFalse(ends[1].CanAim(s.R.t));
            Assert.IsTrue(ends[0].CanAim(s.R.t));
            AimIdle(s,104);
            Assert.IsTrue(ends.All(q=>q.CanAim(s.R.t)));
            Shoot(s,ends[0]);AimIdle(s,34);Shoot(s,ends[1]);
            Assert.IsTrue(ends.All(q=>!q.Active && !q.missed));
            Assert.AreEqual(1,s.Events.Count(e=>e.kind==SwEv.HazardBreak));
        }

        [TestCase(BossPatternKind.Teleport)]
        [TestCase(BossPatternKind.Projectiles)]
        [TestCase(BossPatternKind.Replica)]
        [TestCase(BossPatternKind.Targets)]
        [TestCase(BossPatternKind.AbsorbAttack)]
        public void BossObjectivesNeverBecomeAutoTargetsOrTakeAutomaticSplash(BossPatternKind kind)
        {
            var s=New(8,0,true);
            Buy(s,"auto_pilot","auto_speed","auto_scan","auto_fuel","auto_hazard");
            s.S.lv[Ix("c_rad")]=2;
            s.StartRun();s.AutoControlling=true;s.DebugStartBossPattern(kind);
            Junk Objective() => kind==BossPatternKind.Replica ? s.Boss.replica?.body :
                s.Boss.targets.Select(q=>q.junk).FirstOrDefault(d=>d!=null && !d.dead);
            for(int i=0;i<175 && (s.Boss.phase!=2 || Objective()==null);i++)Wait(s,1);
            var target=Objective();
            Assert.IsNotNull(target,kind.ToString());
            var pilot=new SweepAutoAim();double x=target.x,y=target.y;
            pilot.Tick(s,.1,ref x,ref y);
            Assert.AreNotSame(target,pilot.Target);Assert.AreNotSame(s.GateJunk,pilot.Target);
            s.S.lv[Ix("auto_boss")]=1;pilot.Tick(s,.1,ref x,ref y);
            Assert.AreSame(s.GateJunk,pilot.Target);
            int hp=target.hp;
            s.R.junk.Add(new Junk{x=target.x,y=target.y,hp=100,max=100,fade=1,k=SweepSim.Chip});
            s.R.next=0;s.Tick(.01,target.x,target.y,true,false);
            Assert.That(target.hp,Is.EqualTo(hp));Assert.IsFalse(target.dead);
            s.AutoControlling=false;s.MouseHeld=s.FireHeld=true;s.R.next=0;
            s.Tick(.01,target.x,target.y,true,false);
            Assert.IsTrue(target.hp<hp || target.dead,kind.ToString());
        }
    }
}
