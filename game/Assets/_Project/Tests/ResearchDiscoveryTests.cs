using System;
using NUnit.Framework;
using UnityEngine;
using SalvageRun.Orbit.Sim;

public class ResearchDiscoveryTests
{
    static int Ix(string id)=>Array.FindIndex(SweepSim.Nodes,n=>n.id==id);
    static void Arrive(SweepSim sim,int zone){for(int i=0;i<=zone;i++)sim.S.planets|=1<<SweepSim.OrbitOrder[i];}
    [Test]
    public void EarthHidesAllRoutesEvenWhenRichThenMoonAndMarsRevealTheirEquipment()
    {
        var sim=new SweepSim(new SweepState{main=0,cash=1e15},new SweepMeta(),1);
        for(int route=0;route<SweepSim.SkillRoutes.Length;route++){Assert.That(sim.ResearchVisible(route),Is.False);Assert.That(sim.RouteAvailable(route),Is.Zero);}
        Assert.That(sim.BuyTile(Ix("w_laser")),Is.False);
        Assert.That(sim.BuyTile(Ix("c_pow")),Is.True);
        Arrive(sim,1);Assert.That(sim.ResearchVisible(3),Is.True);Assert.That(sim.ResearchVisible(0),Is.False);
        Assert.That(sim.ResearchSeen(3),Is.False);Assert.That(sim.Lv("w_laser"),Is.Zero);
        sim.S.cash=0;Assert.That(sim.BuyTile(Ix("w_laser")),Is.False);
        sim.S.cash=1e15;Assert.That(sim.BuyTile(Ix("w_laser")),Is.True);
        Arrive(sim,2);Assert.That(sim.ResearchVisible(0),Is.True);Assert.That(sim.ResearchVisible(1),Is.False);
    }
    [Test]
    public void SeenDiscoverySurvivesSaveAndRefundButNotANewCompany()
    {
        var sim=new SweepSim(new SweepState{main=0,cash=1e15},new SweepMeta(),1);Arrive(sim,1);
        Assert.That(sim.MarkResearchSeen(3),Is.True);Assert.That(sim.MarkResearchSeen(3),Is.False);
        var state=JsonUtility.FromJson<SweepState>(JsonUtility.ToJson(sim.S));
        var meta=JsonUtility.FromJson<SweepMeta>(JsonUtility.ToJson(sim.M));
        sim=new SweepSim(state,meta,1);Assert.That(sim.ResearchSeen(3),Is.True);
        Assert.That(sim.BuyTile(Ix("w_laser")),Is.True);Assert.That(sim.ResetSkillRoute(3),Is.True);
        Assert.That(sim.ResearchSeen(3),Is.True);Assert.That(sim.ResearchVisible(3),Is.True);
        meta.clone++;sim=new SweepSim(new SweepState{main=0},meta,1);Assert.That(sim.ResearchSeen(3),Is.False);Assert.That(sim.ResearchVisible(3),Is.False);
    }
    [Test]
    public void LegacyEarlyPurchasesStayVisibleAfterRefundAndReload()
    {
        var old=new SweepState{main=0,cash=500,skillLedgerVersion=1,skillPaid=new double[SweepSim.NodeCount]};old.lv[Ix("w_orb")]=1;old.skillPaid[Ix("w_orb")]=123;
        var sim=new SweepSim(old,new SweepMeta(),1);Assert.That(sim.ZoneOpen,Is.Zero);Assert.That(sim.ResearchVisible(5),Is.True);
        Assert.That(sim.ResetSkillRoute(5),Is.True);Assert.That(sim.S.cash,Is.EqualTo(623));
        sim=new SweepSim(JsonUtility.FromJson<SweepState>(JsonUtility.ToJson(sim.S)),JsonUtility.FromJson<SweepMeta>(JsonUtility.ToJson(sim.M)),1);
        Assert.That(sim.ResearchVisible(5),Is.True);Assert.That(sim.ResearchSeen(5),Is.True);
    }
    [Test]
    public void ArrivalUsesOrbitOrderAndAllRoutesEventuallyBecomeAvailable()
    {
        var sim=new SweepSim(new SweepState{main=0},new SweepMeta(),1);
        Arrive(sim,3);Assert.That(sim.Open(5),Is.True);Assert.That(sim.ResearchVisible(1),Is.True);Assert.That(sim.ResearchVisible(2),Is.False);
        Arrive(sim,11);for(int r=0;r<SweepSim.SkillRoutes.Length;r++)Assert.That(sim.ResearchVisible(r),Is.True);
    }
}
