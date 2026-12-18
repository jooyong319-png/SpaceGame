using System;
using System.Linq;
using NUnit.Framework;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class PlanetCatalogTests
    {
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void EveryRemainingSkillIsReachableAcrossBothBranchChoices(int ship)
        {
            // Reverse the purchase order on the second run so both sides of
            // each exclusive branch have to work, including their upgrades.
            var purchased = new bool[SweepSim.NodeCount];
            var order = Enumerable.Range(0, SweepSim.NodeCount).ToArray();
            for (int pass = 0; pass < 2; pass++)
            {
                var sim = new SweepSim(new SweepState { main = ship, planets = 4095, cash = 1e18 }, new SweepMeta { bestZone = 11 }, 3);
                bool Visible(int i) => !SweepSim.Retired(i) && !sim.OtherShipNode(i) && !SweepSim.Nodes[i].id.StartsWith("p_");
                for (int round = 0; round < SweepSim.NodeCount; round++)
                {
                    int bought = 0;
                    foreach (int i in order)
                        if (Visible(i) && sim.BuyTile(i)) bought++;
                    if (bought == 0) break;
                }

                foreach (int i in order.Where(Visible))
                {
                    string id = SweepSim.Nodes[i].id;
                    Assert.That(sim.ForkOf(i), Is.EqualTo(-1), id);
                    if (sim.RouteBranchBlocked(i))
                    {
                        Assert.That(sim.S.lv[i], Is.Zero, id);
                        Assert.That(sim.BuyTile(i), Is.False, id);
                    }
                    else
                    {
                        Assert.That(sim.S.lv[i], Is.EqualTo(SweepSim.Nodes[i].max), id);
                        purchased[i] = true;
                    }
                    if (pass == 1) Assert.That(purchased[i], Is.True, id);
                }
                Array.Reverse(order);
            }
        }
        [Test]
        public void RetiredSaveLevelsStayInertAndCannotBePurchased()
        {
            var state=new SweepState { main=0,planets=4095,cash=1e18 };
            for(int i=0;i<SweepSim.NodeCount;i++) if(SweepSim.Retired(i)) state.lv[i]=SweepSim.Nodes[i].max;
            var sim=new SweepSim(state,new SweepMeta { bestZone=11 },3);
            for(int i=0;i<SweepSim.NodeCount;i++) if(SweepSim.Retired(i))
            { Assert.That(sim.Lv(SweepSim.Nodes[i].id),Is.Zero); Assert.That(sim.BuyTile(i),Is.False); }
        }
        [Test]
        public void EveryPlanetHasAnArchivedStoryWithoutChatAndReloadDoesNotDuplicateIt()
        {
            for(int z=0;z<12;z++)
            {
                var state=new SweepState { main=0 };for(int p=0;p<=z;p++)state.planets|=1<<SweepSim.OrbitOrder[p];
                var meta=new SweepMeta();var sim=new SweepSim(state,meta,3);
                Assert.That(meta.news.Any(n=>n.body==SweepSim.ArrivalStory(z)),Is.True);
                int count=meta.news.Count;new SweepSim(state,meta,3);Assert.That(meta.news.Count,Is.EqualTo(count));
            }
        }
        [Test]
        public void CoreSystemsArriveInOrderAndPricesStayFixedAfterOtherPurchases()
        {
            var sim=new SweepSim(new SweepState { main=0,planets=4095,cash=1e18 },new SweepMeta(),3);
            foreach(var pair in new[]{("d_n",2),("b_n",3),("n_seed",4),("w_mine",5),("w_chain",5),("w_frz",6),("w_rail",7),("w_orb",8),("w_clus",9)})
            {
                int i=Array.FindIndex(SweepSim.Nodes,n=>n.id==pair.Item1);
                Assert.That(SweepSim.Zone[i],Is.EqualTo(pair.Item2));double cost=sim.Cost(i);
                sim.BuyTile(Array.FindIndex(SweepSim.Nodes,n=>n.id=="c_pow"));Assert.That(sim.Cost(i),Is.EqualTo(cost));
            }
        }
    }
}
