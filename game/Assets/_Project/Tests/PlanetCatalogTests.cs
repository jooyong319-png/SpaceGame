using System;
using System.Linq;
using NUnit.Framework;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class PlanetCatalogTests
    {
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void EveryRemainingSkillCanBePurchasedWithoutInvisiblePrerequisites(int ship)
        {
            var sim = new SweepSim(new SweepState { main=ship, planets=4095, cash=1e18 }, new SweepMeta { bestZone=11 }, 3);
            for(int pass=0;pass<100;pass++)
            {
                int bought=0;
                for(int i=0;i<SweepSim.NodeCount;i++)
                    if(!SweepSim.Retired(i) && !sim.OtherShipNode(i) && !SweepSim.Nodes[i].id.StartsWith("p_") && sim.BuyTile(i)) bought++;
                if(bought==0) break;
            }
            for(int i=0;i<SweepSim.NodeCount;i++)
                if(!SweepSim.Retired(i) && !sim.OtherShipNode(i) && !SweepSim.Nodes[i].id.StartsWith("p_"))
                {
                    Assert.That(sim.S.lv[i], Is.EqualTo(SweepSim.Nodes[i].max), SweepSim.Nodes[i].id);
                    Assert.That(sim.ForkOf(i), Is.EqualTo(-1), "Removed alternatives must not look like a choice.");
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
            foreach(var pair in new[]{("d_n",2),("b_n",3),("n_seed",4),("w_mine",5),("w_frz",6),("w_rail",7),("w_orb",8),("w_clus",9)})
            {
                int i=Array.FindIndex(SweepSim.Nodes,n=>n.id==pair.Item1);
                Assert.That(SweepSim.Zone[i],Is.EqualTo(pair.Item2));double cost=sim.Cost(i);
                sim.BuyTile(Array.FindIndex(SweepSim.Nodes,n=>n.id=="c_pow"));Assert.That(sim.Cost(i),Is.EqualTo(cost));
            }
        }
    }
}
