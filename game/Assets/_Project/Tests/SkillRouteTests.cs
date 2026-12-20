using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class SkillRouteTests
    {
        static int Ix(string id) => Array.FindIndex(SweepSim.Nodes,n=>n.id==id);
        [TestCase(3, 0)] [TestCase(4, 1)] [TestCase(6, 1)]
        [TestCase(7, 2)] [TestCase(8, 2)] [TestCase(9, 3)]
        public void DensityTilesAreIndependentOfOrbitWidth(int zone, int available)
        {
            int mask = SweepSim.OrbitOrder.Take(zone + 1).Aggregate(0, (m, id) => m | (1 << id));
            var s = new SweepSim(new SweepState { main = 0, planets = mask, orbit = SweepSim.OrbitOrder[zone], cash = 1e15 },
                new SweepMeta { bestZone = zone }, 3);
            int ix = Ix("o_density");
            int baseline = s.JunkTarget;
            double width = s.Bo, value = s.JunkCapMul;
            for (int level = 1; level <= available; level++)
            {
                double cost = s.TileCost(ix);
                Assert.That(cost, Is.EqualTo(new double[] { 1_850_000, 140_000_000, 1_800_000_000 }[level-1]));
                s.S.cash = cost - 1;
                Assert.That(s.BuyTile(ix), Is.False);
                s.S.cash = cost;
                Assert.That(s.BuyTile(ix), Is.True);
                Assert.That(s.S.lv[ix], Is.EqualTo(level));
                Assert.That(s.JunkTarget, Is.EqualTo(Math.Round(baseline * (1 + .2 * level))));
                Assert.That(s.JunkCapMul, Is.EqualTo(value));
                Assert.That(s.Bo, Is.EqualTo(width));
            }
            s.S.cash = 1e15;
            Assert.That(s.BuyTile(ix), Is.False);
        }

        [Test]
        public void DensitySurvivesReloadAndFeedsPreviewLaunchAndRefill()
        {
            var s = Full();
            s.S.orbit = SweepSim.OrbitOrder[11];
            s.S.gateWait = 2;
            s.S.lv[Ix("o_wide")] = SweepSim.WideMax;
            Assert.That(s.JunkTarget, Is.EqualTo(200));
            for (int i = 1; i <= 3; i++)
            {
                Assert.That(s.BuyTile(Ix("o_density")), Is.True);
                Assert.That(s.SkillReadout("o_density", i), Does.Contain((200 + 40 * i).ToString()));
            }
            s = new SweepSim(JsonUtility.FromJson<SweepState>(JsonUtility.ToJson(s.S)), s.M, 14);
            s.Preview();
            Assert.That(s.R.junk.Count, Is.EqualTo(320));
            s.StartRun();
            Assert.That(s.R.junk.Count, Is.EqualTo(320));
            s.R.junk.Clear();
            s.R.refill = 0;
            s.Tick(.025, 480, 310, false, false);
            Assert.That(s.R.junk.Count, Is.EqualTo(4));
        }

        [TestCase(0)] [TestCase(1)]
        public void PriorCatalogKeepsItsLevelsAndGetsNoFreeDensity(int ledgerVersion)
        {
            const int last = 339; // v51 before the density purchase was added.
            Assert.That(Ix("o_density"), Is.EqualTo(last));
            var saved = new SweepState { version = 51, skillLedgerVersion = ledgerVersion, main = 0, planets = 4095, lv = new int[last], skillPaid = new double[last] };
            saved.lv[Ix("o_wide")] = 20;
            saved.lv[Ix("auto_hazard")] = 1;
            // Only saves with a payment ledger contain historical purchase amounts.
            if (ledgerVersion != 0) saved.skillPaid[Ix("auto_hazard")] = 95000000;
            var meta = new SweepMeta { bestZone = 11 };
            SweepSaveValidation.Validate(saved, meta);
            var s = new SweepSim(saved, meta, 3);
            SweepSaveValidation.Validate(s.S, s.M);
            Assert.That(s.S.version, Is.EqualTo(SweepState.CurrentVersion));
            Assert.That(s.Lv("o_wide"), Is.EqualTo(20));
            Assert.That(s.Lv("auto_hazard"), Is.EqualTo(1));
            Assert.That(s.S.skillPaid[Ix("auto_hazard")], Is.EqualTo(95000000));
            Assert.That(s.Lv("o_density"), Is.Zero);
            Assert.That(s.S.skillPaid[last], Is.Zero);
        }

        static SweepSim Full(int ship=0) => new SweepSim(new SweepState { main=ship, planets=4095, cash=1e15 },new SweepMeta { bestZone=11 },3);
        [Test]
        public void BeamAppearanceFollowsPowerAndRefundableSpecialization()
        {
            var s = Full();
            Assert.That(s.MainTier, Is.EqualTo(1));
            for (int power = 1; power <= 3; ++power)
            {
                Assert.That(s.BuyTile(Ix("c_pow")), Is.True);
                Assert.That(s.MainTier, Is.EqualTo(power == 1 ? 1 : 2));
            }
            int route = SweepSim.SkillRoute(Ix("g_curtain"));
            s.MarkResearchSeen(route);
            foreach (string id in new[] { "g_echo", "g_pierce", "g_curtain" })
            {
                Assert.That(s.BuyTile(Ix(id)), Is.True, id);
                Assert.That(s.MainTier, Is.EqualTo(id == "g_curtain" ? 3 : 2));
            }
            Assert.That(s.AwkOwned, Is.False);
            s = new SweepSim(JsonUtility.FromJson<SweepState>(JsonUtility.ToJson(s.S)), s.M, 3);
            Assert.That(s.MainTier, Is.EqualTo(3));
            Assert.That(s.ResetSkillRoute(route), Is.True);
            Assert.That(s.MainTier, Is.EqualTo(2));
        }

        [TestCase(1, 78.5f)]
        [TestCase(2, 81f)]
        [TestCase(3, 81.5f)]
        public void BeamArtHasNativePixelsAndSwivelAtTheHub(int tier, float reach)
        {
            var gun = Resources.Load<Sprite>("ship/tur2/beam_tier" + tier);
            Assert.That(gun, Is.Not.Null);
            Assert.That(gun.texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(gun.texture.mipmapCount, Is.EqualTo(1));
            Assert.That(gun.pivot.x, Is.EqualTo(gun.rect.width * .5f).Within(.01f));
            Assert.That(gun.rect.height - gun.pivot.y, Is.EqualTo(reach).Within(.01f));
        }

        [TestCase(1, "b_binary", "b_white", 5_000_000_000d, 12_000_000_000d)]
        [TestCase(2, "n_hyper", "n_sun", 9_600_000_000d, 18_000_000_000d)]
        public void AwakeningTwinsHaveTheSamePriceAndRefundWhatWasPaid(
            int route, string first, string other, double price, double oldPrice)
        {
            var s = Full();
            s.MarkResearchSeen(route);
            foreach (var step in s.RouteSteps(route))
            {
                if (SweepSim.RouteBranchSlot(step.stat) >= 0) continue;
                Assert.That(s.BuyTile(step.stat), Is.True);
            }

            double prerequisites = s.RouteRefund(route);
            int choice = Ix(first), alternative = Ix(other);
            Assert.That(s.TileCost(choice), Is.EqualTo(price));
            Assert.That(s.TileCost(alternative), Is.EqualTo(price));
            s.S.cash = price - 1;
            Assert.That(s.BuyTile(choice), Is.False);
            s.S.cash = price;
            Assert.That(s.BuyTile(choice), Is.True);
            Assert.That(s.RouteRefund(route), Is.EqualTo(prerequisites + price));
            s.S.cash = price;
            Assert.That(s.BuyTile(alternative), Is.False);

            // An existing pilot who paid the previous price retains that payment on reset.
            s.S.skillPaid[choice] = oldPrice;
            s = new SweepSim(JsonUtility.FromJson<SweepState>(JsonUtility.ToJson(s.S)), s.M, 3);
            Assert.That(s.ResetSkillRoute(route), Is.True);
            Assert.That(s.S.cash, Is.EqualTo(price + prerequisites + oldPrice));
            Assert.That(s.ResetSkillRoute(route), Is.False);
        }

        [TestCase(0)] [TestCase(1)]
        public void RouteRefundPreservesOlderPaymentsAlongsideRepricedUpgrades(int ledgerVersion)
        {
            var s = Full();
            int orb = Ix("w_chain"), up = Ix("w_chain_u"), route = SweepSim.SkillRoute(orb);
            s.S.cash = 360_000_000;
            s.S.lv[orb] = s.S.lv[up] = 1;
            s.S.skillLedgerVersion = ledgerVersion;
            if (ledgerVersion != 0)
            {
                s.S.skillPaid[orb] = 2_400_000;
                s.S.skillPaid[up] = 4_800_000;
            }
            s = new SweepSim(JsonUtility.FromJson<SweepState>(JsonUtility.ToJson(s.S)), s.M, 3);
            Assert.That(s.RouteRefund(route), Is.EqualTo(7_200_000));
            Assert.That(s.TileCost(up), Is.EqualTo(360_000_000));
            Assert.That(s.BuyTile(up), Is.True);
            Assert.That(s.S.cash, Is.Zero);
            s = new SweepSim(JsonUtility.FromJson<SweepState>(JsonUtility.ToJson(s.S)), s.M, 3);
            Assert.That(s.RouteRefund(route), Is.EqualTo(367_200_000));
            Assert.That(s.ResetSkillRoute(route), Is.True);
            Assert.That(s.ResetSkillRoute(route), Is.False);
            Assert.That(s.S.cash, Is.EqualTo(367_200_000));
        }

        [Test]
        public void ActiveSkillPricesIncreaseAtEachLevel()
        {
            var s = Full();
            for (int i = 0; i < SweepSim.NodeCount; i++)
            {
                var node = SweepSim.Nodes[i];
                if (SweepSim.Retired(i) || node.id.StartsWith("p_")) continue;
                double previous = 0;
                for (int level = 0; level < node.max; level++)
                {
                    double price = s.StageCost(i, level, level + 1);
                    Assert.That(price, Is.GreaterThan(previous), node.id);
                    previous = price;
                }
            }
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void EveryActiveSkillHasExactlyOneVisibleHome(int ship)
        {
            var s=Full(ship);
            for(int i=0;i<SweepSim.NodeCount;i++)
            {
                var id=SweepSim.Nodes[i].id;if(SweepSim.Retired(i)||s.OtherShipNode(i)||id.StartsWith("p_"))continue;
                int count=Array.IndexOf(SweepSim.CommonSkills,id)>=0?1:0;
                for(int r=0;r<SweepSim.SkillRoutes.Length;r++)count+=s.RouteStats(r).Contains(i)?1:0;
                Assert.That(count,Is.EqualTo(1),id);
            }
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void ResetRefundsActualPurchasesAndPreservesOtherRoutesAndCommonSkills(int ship)
        {
            var s=Full(ship);s.BuyTile(Ix("c_pow"));s.BuyTile(Ix("e_val"));s.BuyTile(Ix("auto_pilot"));s.BuyTile(Ix("w_laser"));
            int[] before=(int[])s.S.lv.Clone();double original=s.S.cash;
            foreach(var step in s.RouteSteps(0).Where(step=>!s.RouteBranchBlocked(step.stat)))Assert.That(s.BuyTile(step.stat),Is.True);
            double refund=s.RouteRefund(0);Assert.That(refund,Is.EqualTo(original-s.S.cash));
            string json=JsonUtility.ToJson(s.S);s=new SweepSim(JsonUtility.FromJson<SweepState>(json),s.M,3);
            Assert.That(s.ResetSkillRoute(0),Is.True);Assert.That(s.S.cash,Is.EqualTo(original));
            Assert.That(s.S.lv,Is.EqualTo(before));Assert.That(s.AutoUnlocked,Is.True);
            Assert.That(s.ResetSkillRoute(0),Is.False);Assert.That(s.S.cash,Is.EqualTo(original));
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void EveryRoutePurchasesInVisibleOrderAndRefundsFully(int ship)
        {
            var s=Full(ship);
            for(int route=0;route<SweepSim.SkillRoutes.Length;route++)
            {
                var steps=s.RouteSteps(route);double original=s.S.cash;
                Assert.That(steps.Select(x=>x.key).Distinct().Count(),Is.EqualTo(steps.Count));
                Assert.That(steps.Count,Is.EqualTo(s.RouteStats(route).Sum(i=>SweepSim.Tiles(i))));
                Assert.That(steps.Count,Is.LessThanOrEqualTo(SweepSim.RouteBranches.ContainsKey(route)?13:9));
                for(int j=0;j<steps.Count;j++)
                {
                    var step=steps[j];
                    if(s.RouteBranchBlocked(step.stat)){Assert.That(s.BuyTile(step.stat),Is.False);continue;}
                    if(SweepSim.RouteBranchSlot(step.stat)<0)Assert.That(s.PreviousRouteStep(step.stat,step.level),Is.SameAs(j==0?null:steps[j-1]));
                    Assert.That(s.BuyTile(step.stat),Is.True,SweepSim.Nodes[step.stat].id);
                    Assert.That(s.S.lv[step.stat],Is.EqualTo(step.level));
                }
                if(steps.Count>0){Assert.That(s.ResetSkillRoute(route),Is.True);Assert.That(s.S.cash,Is.EqualTo(original));}
            }
        }
        [Test]
        public void CannotBuyOrRefundDuringSortie()
        {
            var s=Full();s.BuyTile(Ix("b_n"));double cash=s.S.cash;s.StartRun();
            Assert.That(s.ResetSkillRoute(1),Is.False);Assert.That(s.BuyTile(Ix("b_pr")),Is.False);Assert.That(s.S.cash,Is.EqualTo(cash));
        }
        [Test]
        public void RoutesRemainIndependentAfterReset()
        {
            var s=Full(1);s.BuyTile(Ix("fm_c"));s.BuyTile(Ix("w_laser"));s.BuyTile(Ix("w_mine"));s.BuyTile(Ix("v_volley"));
            Assert.That(s.ResetSkillRoute(3),Is.True);
            Assert.That(s.State(Ix("w_mine_u")),Is.EqualTo(NodeSt.Can));Assert.That(s.State(Ix("v_volley")),Is.EqualTo(NodeSt.Can));
            Assert.That(s.Lv("fm_c"),Is.EqualTo(1));Assert.That(s.State(Ix("fm_x")),Is.EqualTo(NodeSt.Hidden));
        }
        [Test]
        public void AutoRequiresPurchaseEvenWithLateProgress()
        {
            var sim = Full();
            int auto = Ix("auto_pilot");
            Assert.That(sim.AutoUnlocked, Is.False);
            double price = sim.TileCost(auto);
            Assert.That(price, Is.EqualTo(900_000));
            sim.S.cash = price - 1;
            Assert.That(sim.BuyTile(auto), Is.False);
            Assert.That(sim.AutoUnlocked, Is.False);
            sim.S.cash = price;
            Assert.That(sim.BuyTile(auto), Is.True);
            Assert.That(sim.AutoUnlocked, Is.True);
            Assert.That(sim.S.cash, Is.Zero);
            sim.S.cash = price;
            Assert.That(sim.BuyTile(auto), Is.False);
            Assert.That(sim.S.cash, Is.EqualTo(price));
        }
        [Test]
        public void RetiredDamageUpgradesRefundOnlyOnceOnMigration()
        {
            var old=new SweepState { version=46, main=1, planets=4095, lv=new int[285] };
            old.lv[Ix("fm_b")]=3;old.lv[Ix("z11_output")]=2;old.lv[Ix("d_n")]=2;
            var s=new SweepSim(old,new SweepMeta(),3);double cash=s.S.cash;Assert.That(cash,Is.GreaterThan(0));
            Assert.That(s.Lv("fm_b"),Is.Zero);Assert.That(s.OutputK,Is.EqualTo(1));Assert.That(s.Lv("d_n"),Is.EqualTo(2));
            SweepSaveValidation.Validate(s.S,s.M);
            s=new SweepSim(JsonUtility.FromJson<SweepState>(JsonUtility.ToJson(s.S)),s.M,3);
            Assert.That(s.S.cash,Is.EqualTo(cash));Assert.That(s.ResetSkillRoute(0),Is.True);Assert.That(s.RouteRefund(0),Is.Zero);
        }
        [Test]
        public void NewCloneCanPurchaseWithoutReusingOldRefundLedger()
        {
            var s=Full();s.BuyTile(Ix("auto_pilot"));s.NextClone();s.PickMain(0);s.S.cash=100;
            Assert.That(s.AutoUnlocked,Is.False);Assert.That(s.BuyTile(Ix("c_pow")),Is.True);
            Assert.That(s.S.skillPaid[Ix("auto_pilot")],Is.Zero);
        }
        [Test]
        public void SalvageValueIsARealUtilityAndNotPartOfAnyRoute()
        {
            var s=Full();double before=s.ValMult;Assert.That(s.BuyTile(Ix("e_val")),Is.True);
            Assert.That(s.ValMult,Is.GreaterThan(before));Assert.That(SweepSim.SkillRoute(Ix("e_val")),Is.EqualTo(-1));
            Assert.That(s.NodeName(Ix("e_val")),Is.EqualTo("고철 가치"));
        }
        [Test]
        public void MetadataOnlyLayoutIncludesAllPurchaseStagesWithoutGraphOptimization()
        {
            var s=Full();var map=new PlanetSkillLayout(s,metadataOnly:true);
            Assert.That(map.byStat.ContainsKey(Ix("auto_pilot")),Is.True);
            Assert.That(map.stages.Count(n=>n.stat==Ix("o_wide")),Is.EqualTo(20));
            Assert.That(map.byStat.ContainsKey(Ix("z11_output")),Is.False);
        }
    }
}
