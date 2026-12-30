using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class KeepsakeTests
    {
        static SweepSim Pilot(SweepMeta m=null) => new SweepSim(new SweepState{ main=0 },m,213);
        static SweepSim Reload(SweepSim sim)
        {
            var s=JsonUtility.FromJson<SweepState>(JsonUtility.ToJson(sim.S));
            var m=JsonUtility.FromJson<SweepMeta>(JsonUtility.ToJson(sim.M));
            SweepSaveValidation.Validate(s,m);
            return new SweepSim(s,m,23);
        }
        static void Land(SweepSim s)
        {
            s.R.fuel=0;
            s.ManualFire=true;
            for(int i=0;i<600&&!s.R.over;i++)s.Tick(.05,480,310,false,false);
            Assert.IsTrue(s.R.over);
        }
        static SweepSim AtGate(int zone,SweepMeta meta=null)
        {
            int mask=SweepSim.OrbitOrder.Take(zone+1).Aggregate(0,(m,i)=>m|1<<i);
            return new SweepSim(new SweepState{main=0,planets=mask,orbit=SweepSim.OrbitOrder[zone],gateWait=0,gateRuns=1},
                meta??new SweepMeta{bestZone=zone},213);
        }

        [Test]
        public void ChallengeBadgesUseOneBossSortieAndSurviveReload()
        {
            var s=AtGate(1);
            s.StartRun();
            s.R.lostToBoss=1;
            s.Boss.successes=3;
            Assert.IsTrue(s.DebugBreakGate());
            Land(s);
            foreach(int id in new[]{18,28,29})
            {
                Assert.IsTrue(s.NewKeepsake(id),"badge "+id);
                Assert.IsFalse(s.Wearing(id));
                Assert.IsTrue(s.EquipKeepsake(id,true));
            }
            var next=Reload(s);
            foreach(int id in new[]{18,28,29})Assert.IsTrue(next.Wearing(id));
            var clean=AtGate(0);
            clean.StartRun();
            clean.Boss.successes=2;
            Assert.IsTrue(clean.DebugBreakGate());
            Land(clean);
            foreach(int id in new[]{18,28,29})Assert.IsFalse(clean.OwnsKeepsake(id));
        }

        [Test]
        public void FirstFlightGrantsOnlyThePlantAndCockpitCannotSell()
        {
            var sim=Pilot();
            sim.StartRun();
            Land(sim);
            Assert.AreEqual(0,sim.TapeBalance);
            Assert.IsTrue(sim.NewKeepsake(16));
            Assert.IsFalse(sim.Wearing(16));
            Assert.IsTrue(sim.EquipKeepsake(16,true));
            sim.M.earnedTapes=20;
            Assert.IsFalse(sim.BuyKeepsake(1));
            Assert.IsFalse(sim.BuyKeepsake(16));
            sim.StartRun();
            Assert.IsFalse(sim.BuyKeepsake(0));
            Land(sim);
            sim=Reload(sim);
            Assert.AreEqual(20,sim.TapeBalance);
            Assert.IsTrue(sim.Wearing(16));
        }

        [Test]
        public void FirstLossAllowsOnePurchaseAndLaterEarthLossPaysLess()
        {
            var s=AtGate(0);
            s.StartRun(); Land(s);
            Assert.IsTrue(s.S.dead && s.TapeShopOpen);
            Assert.AreEqual(4,s.TapeBalance);
            s=Reload(s);
            Assert.AreEqual(4,s.TapeBalance);
            Assert.IsFalse(s.BuyKeepsake(0));
            Assert.IsFalse(s.BuyKeepsake(16));
            Assert.IsTrue(s.BuyKeepsake(1));
            Assert.IsFalse(s.BuyKeepsake(1));
            Assert.IsTrue(s.Wearing(1));
            Assert.IsTrue(s.WearCollection());
            s=Reload(s);
            Assert.AreEqual(0,s.TapeBalance);
            Assert.IsFalse(s.HasNewKeepsakes);
            Assert.IsTrue(s.EquipKeepsake(1,false));
            Assert.AreEqual(0,s.KeepsakeBonus(KeepsakeEffect.Value));
            s.NextClone();
            Assert.IsTrue(s.PickMain(0));
            Assert.AreEqual(0,s.TapeBalance);
            Assert.IsFalse(s.TapeShopOpen);
            Assert.IsTrue(s.Wearing(16));
            Assert.IsTrue(s.OwnsKeepsake(1));
            s.S.gateWait=0;s.S.gateRuns=1;
            s.StartRun(); Land(s);
            Assert.AreEqual(1,s.TapeBalance);
        }

        [TestCase(1,4)] [TestCase(2,4)] [TestCase(3,5)] [TestCase(4,6)] [TestCase(5,7)]
        [TestCase(6,8)] [TestCase(7,9)] [TestCase(8,10)] [TestCase(9,10)] [TestCase(10,11)] [TestCase(11,11)]
        public void UsesThisAttemptNotLifetimeRecords(int zone,int reward)
        {
            var s=AtGate(zone,new SweepMeta{bestZone=11,totalRuns=900,bestDepth=251,earnedTapes=3});
            s.S.gateRuns=2;
            s.StartRun();Land(s);
            Assert.AreEqual(3,s.TapeBalance);
            Assert.IsFalse(s.TapeShopOpen);
            s.StartRun();Land(s);
            Assert.AreEqual(reward,s.S.tapeReward);
            Assert.AreEqual(reward+3,Reload(s).TapeBalance);
            Assert.IsTrue(s.TapeShopOpen);
            Assert.IsTrue(s.BuyKeepsake(0));
            Assert.IsFalse(s.BuyKeepsake(0));
            s.NextClone();
            s.PickMain(0);
            Assert.IsFalse(s.BuyKeepsake(1));
            Assert.AreEqual(reward-3,Reload(s).TapeBalance);
        }

        [TestCase(false,3)]
        [TestCase(true,2)]
        public void EndingAloneCanBuyThreeSmallOrTwoPremiumItems(bool premium,int count)
        {
            var s=AtGate(11);
            s.M.cleanReady=true;
            s.StartRun();HomeFlightTestDriver.Finish(s);
            Assert.IsTrue(s.SignOff());
            int[] items=Enumerable.Range(0,SweepSim.Keepsakes.Length)
                .Where(i=>SweepSim.Keepsakes[i].price==(premium?6:4)).ToArray();
            Assert.GreaterOrEqual(items.Length,count);
            for(int i=0;i<count;i++) Assert.IsTrue(s.BuyKeepsake(items[i]));
            Assert.AreEqual(0,s.TapeBalance);
            Assert.IsFalse(s.BuyKeepsake(9));
            s.NextClone();s.M.won=false;s.PickMain(0);
            s=Reload(s);
            Assert.AreEqual(0,s.TapeBalance);
            Assert.AreEqual(count,s.WornCount);
            Assert.IsFalse(s.TapeShopOpen);
        }

        [Test]
        public void SeasonRewardAndEndlessSettlementAreSeparate()
        {
            var s=AtGate(11);
            s.M.cleanReady=true;
            s.StartRun();HomeFlightTestDriver.Finish(s);
            s=Reload(s);
            Assert.IsTrue(s.M.awaitingSignOff);
            Assert.IsFalse(s.TapeShopOpen);
            Assert.AreEqual(0,s.TapeBalance);
            Assert.IsTrue(s.SignOff());
            Assert.IsFalse(s.SignOff());
            Assert.IsTrue(s.NewKeepsake(31));
            s=Reload(s);
            Assert.AreEqual(12,s.TapeBalance);
            Assert.IsTrue(s.BuyKeepsake(1));
            Assert.IsFalse(s.BuyKeepsake(1));
            s.EnterEndless();
            Assert.IsFalse(s.TapeShopOpen);
            Assert.IsFalse(s.BuyKeepsake(2));
            Assert.AreEqual(8,s.TapeBalance);
            s.M.bestDepth=201;
            s.M.depth=25;
            s=Reload(s);
            s.S.gateRuns=1;
            s.StartRun();Land(s);
            Assert.IsTrue(s.TapeShopOpen);
            Assert.AreEqual(10,s.S.tapeReward);
            Assert.AreEqual(18,Reload(s).TapeBalance);
            Assert.IsTrue(s.BuyKeepsake(2));
            s.NextClone();
            Assert.AreEqual(14,s.TapeBalance);
            Assert.IsFalse(s.TapeShopOpen);
        }

        [Test]
        public void LegacyWalletIsFrozenOnceWithoutReactivatingSortieIncome()
        {
            var s=new SweepSim(new SweepState{main=0,version=52},
                new SweepMeta{totalRuns=9,bestZone=2,tapes=1,keepsakes=2,spentTapes=2},22);
            Assert.AreEqual(4,s.TapeBalance);
            s.StartRun(); Land(s);
            Assert.AreEqual(10,s.M.totalRuns);
            Assert.AreEqual(4,Reload(s).TapeBalance);
            Assert.IsTrue(s.OwnsKeepsake(1));
            Assert.IsFalse(s.BuyKeepsake(4));
        }

        [Test]
        public void PreviousCollectionDoesNotGrantAuto()
        {
            var s=Reload(Pilot(new SweepMeta{keepsakes=0xffffffffL,wornKeepsakes=0xffffffffL}));
            Assert.AreEqual(32,s.WornCount);
            Assert.IsFalse(s.OwnsKeepsake(SweepSim.AutoBadgeId));
            Assert.IsFalse(s.AutoUnlocked);
        }

        [Test]
        public void BadgeBoughtAtSettlementWorksFromFirstSortieWithoutBuyingAuto()
        {
            const int badge=SweepSim.AutoBadgeId;
            var s=AtGate(6);
            s.StartRun(); Land(s);
            Assert.AreEqual(8,s.TapeBalance);
            Assert.IsTrue(s.BuyKeepsake(badge));
            Assert.IsFalse(s.BuyKeepsake(badge));
            s=Reload(s);
            Assert.AreEqual(0,s.TapeBalance);
            s.NextClone();
            Assert.IsTrue(s.PickMain(0));
            s=Reload(s);
            int pilot=Array.FindIndex(SweepSim.Nodes,n=>n.id=="auto_pilot");
            int speed=Array.FindIndex(SweepSim.Nodes,n=>n.id=="auto_speed");
            Assert.IsTrue(s.AutoFromBadge);
            Assert.AreEqual(1,s.Lv("auto_pilot"));
            Assert.AreEqual(NodeSt.Max,s.State(pilot));
            Assert.AreEqual(0,s.S.lv[pilot]);
            Assert.AreEqual(0,s.S.skillPaid[pilot]);
            Assert.AreEqual(NodeSt.Locked,s.State(speed));
            Assert.AreEqual(0,s.Lv("auto_speed"));
            Assert.IsFalse(s.M.flags.Contains("auto:unlocked"));
            s.StartRun(); s.SetAutoInput(true,false);
            Assert.IsTrue(s.AutoControlling);
            Assert.IsFalse(s.EquipKeepsake(badge,false));
            Land(s);
            Assert.IsTrue(s.EquipKeepsake(badge,false));
            s=Reload(s);
            Assert.IsFalse(s.AutoUnlocked);
            Assert.AreEqual(NodeSt.Locked,s.State(pilot));
            Assert.IsTrue(s.WearCollection());
            Assert.IsTrue(s.AutoUnlocked);
        }

        [Test]
        public void BadgeAndPaidAutoAreIndependentAndKeepUpgradeRequirements()
        {
            const int badge=SweepSim.AutoBadgeId;
            long bit=1L<<badge;
            var s=AtGate(5,new SweepMeta{bestZone=5,keepsakes=bit,wornKeepsakes=bit});
            int pilot=Array.FindIndex(SweepSim.Nodes,n=>n.id=="auto_pilot");
            int speed=Array.FindIndex(SweepSim.Nodes,n=>n.id=="auto_speed");
            s.S.cash=3_000_000;
            Assert.IsFalse(s.BuyTile(pilot));
            Assert.AreEqual(3_000_000,s.S.cash);
            Assert.IsTrue(s.BuyTile(speed));
            Assert.IsTrue(s.EquipKeepsake(badge,false));
            Assert.IsFalse(s.AutoUnlocked);
            Assert.AreEqual(1,s.Lv("auto_speed"));
            Assert.IsTrue(s.BuyTile(pilot));
            Assert.IsTrue(s.EquipKeepsake(badge,true));
            s=Reload(s);
            Assert.IsFalse(s.AutoFromBadge);
            Assert.IsTrue(s.EquipKeepsake(badge,false));
            Assert.IsTrue(s.AutoUnlocked);
            Assert.AreEqual(900_000,s.S.skillPaid[pilot]);
            Assert.AreEqual(400_000,s.S.cash);
        }

        [Test]
        public void AllKeepsakesStackAndCannotBeChangedDuringFlight()
        {
            var m=new SweepMeta{keepsakes=(1L<<SweepSim.Keepsakes.Length)-1};
            var s=Pilot(m);
            int baseJunk=s.JunkTarget;
            Assert.IsTrue(s.WearCollection());
            s=Reload(s);
            Assert.AreEqual(33,s.WornCount);
            Assert.IsTrue(s.AutoFromBadge);
            Assert.AreEqual(.09,s.Crit,.00001);
            Assert.AreEqual(3.8,s.CritX,.00001);
            Assert.AreEqual(1.18,s.KeepsakePower,.00001);
            Assert.AreEqual(.95,s.BaseBurnFactor,.00001);
            Assert.AreEqual(1.1,s.AutoAimFactor,.00001);
            Assert.AreEqual(1.07,s.MainRateFactor,.00001);
            Assert.AreEqual(.05,s.DoubleShotChance,.00001);
            Assert.AreEqual(baseJunk+(baseJunk*25+50)/100,s.JunkTarget);
            Assert.IsFalse(s.EquipKeepsake(SweepSim.Keepsakes.Length,true));
            Assert.IsFalse(s.BuyKeepsake(-1));
            Assert.IsTrue(s.EquipKeepsake(15,false));
            Assert.AreEqual(.06,s.Crit,.00001);
            Assert.IsTrue(s.EquipKeepsake(15,true));
            s.StartRun();
            Assert.IsFalse(s.EquipKeepsake(0,false));
            Assert.AreEqual(21,s.R.max);
            var d=s.R.junk.First(j=>j.sig==0 && !j.dead);
            d.hp=d.max=1000; d.att=Att.None;
            s.DebugHit(d,100);
            Assert.AreEqual(882,d.hp);
            for(int i=0;i<SweepSim.Keepsakes.Length;i++)Assert.IsTrue(s.Wearing(i));
        }

        [TestCase(10,14)] [TestCase(25,15)] [TestCase(50,20)] [TestCase(75,12)] [TestCase(100,13)]
        public void CheckpointRewardRequiresVictoryNotArrival(int floor,int id)
        {
            var sim=new SweepSim(new SweepState{main=0,orbit=11,planets=4095},
                new SweepMeta{endless=true,bestZone=11,depth=floor,bestDepth=floor},217);
            Assert.IsFalse(sim.OwnsKeepsake(id));
            Assert.IsFalse(sim.BuyKeepsake(id));
            Assert.Greater(sim.DroneDmg,0);
            sim.StartRun();
            Assert.That(sim.R.junk.All(d=>d.max>0));
            Land(sim);
            int before=sim.TapeBalance;
            sim=Reload(sim);
            Assert.IsFalse(sim.OwnsKeepsake(id));
            sim.StartRun();
            Assert.IsTrue(sim.DebugBreakGate());
            Land(sim);
            Assert.AreEqual(before,sim.TapeBalance);
            Assert.IsFalse(sim.TapeShopOpen);
            Assert.IsTrue(sim.NewKeepsake(id));
            Assert.IsFalse(sim.Wearing(id));
            Assert.IsTrue(sim.EquipKeepsake(id,true));
            Assert.IsTrue(Reload(sim).Wearing(id));
        }

        [Test]
        public void PreviousEndlessRecordsGrantMissingRewardsOnceAndKeepEquippedItems()
        {
            var at75=Pilot(new SweepMeta{bestDepth=76});
            Assert.IsTrue(at75.NewKeepsake(12));
            Assert.IsFalse(at75.OwnsKeepsake(13));

            const long astronaut=1L<<12;
            var at100=Pilot(new SweepMeta{bestDepth=101,keepsakes=astronaut,wornKeepsakes=astronaut});
            Assert.IsTrue(at100.Wearing(12));
            Assert.IsFalse(at100.NewKeepsake(12));
            Assert.IsTrue(at100.NewKeepsake(13));
            Assert.IsFalse(at100.Wearing(13));
            Assert.IsTrue(at100.EquipKeepsake(13,true));
            var restored=Reload(at100);
            Assert.IsTrue(restored.Wearing(12) && restored.Wearing(13));
            Assert.IsFalse(restored.NewKeepsake(13));
            Assert.AreEqual(100,restored.BestClearedFloor);
        }

        [TestCase(true)] [TestCase(false)]
        public void NoDamageRequiresAnActualCleanFight(bool hit)
        {
            var s=Pilot();
            s.S.gateWait=0;s.StartRun();
            s.R.lostToBoss=hit?1:0;
            Assert.IsTrue(s.DebugBreakGate());
            Land(s);
            Assert.AreEqual(!hit,s.OwnsKeepsake(22));
            Assert.IsTrue(s.OwnsKeepsake(24));
            Assert.IsFalse(s.BuyKeepsake(13));
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void RobotOnlyRequiresSkillsPurchasableTogether(int ship)
        {
            var s=new SweepSim(new SweepState{main=ship,planets=4095,cash=1e15},new SweepMeta{bestZone=11},3);
            foreach(string id in SweepSim.CommonSkills)
            {
                int i=Array.FindIndex(SweepSim.Nodes,n=>n.id==id);
                if(s.OtherShipNode(i)||SweepSim.Retired(i))continue;
                while(s.S.lv[i]<SweepSim.Nodes[i].max)Assert.IsTrue(s.BuyTile(i),id);
            }
            int skipped=0;
            for(int route=0;route<SweepSim.SkillRoutes.Length;route++)
                foreach(var step in s.RouteSteps(route))
                {
                    if(s.RouteBranchBlocked(step.stat)){skipped++;continue;}
                    Assert.IsFalse(s.OwnsKeepsake(17));
                    Assert.IsTrue(s.BuyTile(step.stat),SweepSim.Nodes[step.stat].id);
                }
            Assert.Greater(skipped,0);
            Assert.IsTrue(s.OwnsKeepsake(17));
            Assert.IsTrue(s.EquipKeepsake(17,true));
            Assert.IsTrue(s.ResetSkillRoute(0));
            s.NextClone();
            Assert.IsTrue(Reload(s).Wearing(17));
        }

        [Test]
        public void LegacyMetaRestoresProvableAwardsWithoutEquipping()
        {
            var s=Pilot(new SweepMeta{bestZone=11,legend=1,totalRuns=102,broken=1000000,lastFail=3,bestChain=55});
            Assert.AreEqual(0,s.WornCount);
            foreach(int id in new[]{16,18,19,21,23,24,25,26,27,28,29,30,31})Assert.IsTrue(s.OwnsKeepsake(id),id.ToString());
            Assert.IsFalse(s.OwnsKeepsake(22));
            Assert.AreEqual(s.TapeBalance,Reload(s).TapeBalance);
            Assert.AreEqual(13,SweepSim.Keepsakes.Count(k=>!k.Award));
            Assert.AreEqual(20,SweepSim.Keepsakes.Count(k=>k.Award));
        }
    }
}
