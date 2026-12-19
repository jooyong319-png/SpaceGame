using System;
using System.Linq;
using NUnit.Framework;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class GravityEvolutionTests
    {
        static int Id(string name)=>Array.FindIndex(SweepSim.Nodes,n=>n.id==name);
        const double X=480,Y=265;
        static SweepSim Begin(string pick)
        {
            var s=new SweepSim(new SweepState{main=0,gateWait=3,runs=22},new SweepMeta(),913);
            s.S.lv[Id("b_n")]=1;
            if(pick!=null)s.S.lv[Id(pick)]=1;
            s.StartRun();s.ManualFire=true;s.FireHeld=false;
            s.R.junk.Clear();s.R.refill=-10000;
            s.R.ev1T=s.R.ev2T=s.R.formT=500;s.R.max=s.R.fuel=95;
            return s;
        }
        static Junk Add(SweepSim s,double x,double y)
        {
            var d=new Junk{id=++s.R.idc,k=SweepSim.Chip,x=x,y=y,fade=1,free=true,hp=50000,max=50000};
            s.R.junk.Add(d);
            return d;
        }
        static void Run(SweepSim s,int n)
        {
            for(int i=0;i<n;i++)s.Tick(.05,X,Y,false,false);
        }

        [Test]
        public void PriorNovaBuildKeepsLedgerAndChosenAwakening()
        {
            var state=new SweepState{main=0,version=54,planets=4095,skillLedgerVersion=1,lv=new int[342],skillPaid=new double[342]};
            state.lv[Id("n_sun")]=1;state.skillPaid[Id("n_sun")]=18e9;
            var meta=new SweepMeta();
            SweepSaveValidation.Validate(state,meta);
            var s=new SweepSim(state,meta,38);
            Assert.AreEqual(1,s.Lv("n_sun"));
            Assert.AreEqual(18e9,s.S.skillPaid[Id("n_sun")]);
            Assert.AreEqual(0,s.Lv("b_binary")+s.Lv("b_white"));
            SweepSaveValidation.Validate(s.S,meta);
        }
        [Test]
        public void WellsCollectBothGroupsAndFollowTheOriginalAim()
        {
            var s=Begin("b_binary");
            var left=Add(s,X-103,Y);var right=Add(s,X+103,Y);
            s.DebugOpenHole(X,Y);
            var g=s.R.gravity;
            Assert.IsTrue(g.Binary);Assert.Greater(Math.Abs(g.ax-g.bx),150);
            s.Tick(.05,X+240,Y+100,false,false);
            Assert.IsTrue(left.dead && right.dead);
            Assert.AreEqual(2,s.R.packed.Count);
            Run(s,53);
            Assert.IsTrue(s.R.holding); Assert.Less(Math.Abs(g.ax-g.bx),56);
            Run(s,10);
            Assert.IsFalse(s.R.holding);Assert.AreEqual(2,s.R.packBest);
            Assert.AreEqual(0,s.R.packed.Count);
            Assert.AreEqual(X,s.R.hx,.01);
            Assert.AreEqual(65*s.BlastK*1.25,g.radius,.01);
            Assert.AreEqual(0,g.count);
        }
        [TestCase("b_binary")]
        [TestCase("b_white")]
        public void AwakeningRespectsShieldedBossAndLiveIntercept(string pick)
        {
            var s=new SweepSim(new SweepState{main=0,runs=21,gateWait=0,gateRuns=2},new SweepMeta(),91);
            foreach(var id in new[]{"b_n","b_after",pick})s.S.lv[Id(id)]=1;
            s.StartRun();s.ManualFire=true;s.FireHeld=false;
            s.R.junk.RemoveAll(d=>d.sig!=SweepSim.GateSig);
            s.R.refill=-10000;
            var gate=s.GateJunk;
            s.DebugStartBossPattern(BossPatternKind.Charge);
            int hp=gate.hp;
            s.DebugOpenHole(gate.x,gate.y);
            s.DebugRelease();
            Assert.AreEqual(hp,gate.hp);
            s.DebugStartBossPattern(BossPatternKind.Projectiles);
            Junk Incoming()=>s.Boss.targets.Select(a=>a.junk).FirstOrDefault(d=>d!=null && !d.dead);
            for(int i=0;i<190 && (s.Boss.phase!=2 || Incoming()==null || s.R.t<1.4);i++) Run(s,1);
            var shot=Incoming();
            Assert.NotNull(shot);
            hp=shot.hp;
            s.DebugOpenHole(shot.x,shot.y);
            Assert.IsTrue(s.R.holding);
            s.DebugRelease();
            Assert.IsFalse(shot.dead);
            Assert.AreEqual(hp,shot.hp);
        }

        [TestCase(null,1.0)]
        [TestCase("b_white",1.0)]
        [TestCase("b_binary",1.45)]
        public void BlastScalingAndEmptyWells(string pick,double scale)
        {
            var s=Begin(pick);
            s.DebugOpenHole(X,Y);
            var d=Add(s,X+15,Y);
            s.DebugRelease();
            Assert.AreEqual(Math.Round(s.BlackHoleBurstDamage(0)*scale),d.max-d.hp);
            Assert.AreEqual(0,s.R.gravity.count);
        }
        [Test]
        public void EjectedFragmentsPierceOnlyOnceAndIgnoreBossObjects()
        {
            var s=Begin("b_white");var r=s.R;
            s.DebugOpenHole(X,Y);
            var scrap=Add(s,X,Y);
            Run(s,1);
            Assert.AreEqual(1,r.packed.Count);
            s.DebugRelease();var g=r.gravity;Assert.AreEqual(1,g.count);
            var shot=g.shots[0]; Assert.AreEqual(scrap.id,shot.id);
            Junk Along(double dist)=>Add(s,X+shot.dx*dist,Y+shot.dy*dist);
            var near=Along(80);var far=Along(214);
            var protectedTarget=Along(145);protectedTarget.bossProjectile=true;
            var outside=Add(s,X-shot.dx*95,Y-shot.dy*95);
            Run(s,4); Assert.Less(near.hp,near.max); Assert.AreEqual(far.max,far.hp);
            int hp=near.hp;
            s.DebugOpenHole(111,111); Assert.IsFalse(r.holding);
            Run(s,21);
            Assert.AreEqual(hp,near.hp); Assert.Less(far.hp,far.max);
            Assert.AreEqual(outside.max,outside.hp);
            Assert.AreEqual(protectedTarget.max,protectedTarget.hp);
            Assert.AreEqual(0,g.count);
            Run(s,4);s.DebugOpenHole(111,111);Assert.IsTrue(r.holding);
        }
        [Test]
        public void OverfilledWhiteHoleFinishesOnceAndDoesNotLeakToTheNextFlight()
        {
            var s=Begin("b_white"); s.DebugOpenHole(X,Y);
            for(int i=0;i<s.Cap+4;i++)Add(s,X,Y);
            Run(s,1);
            Assert.AreEqual(s.Cap,s.R.packed.Count); Assert.IsTrue(s.R.holding);
            s.DebugRelease();
            Assert.AreEqual(24,s.R.gravity.count);
            Assert.AreEqual(24,s.R.gravity.shots.Select(j=>j.id).Distinct().Count());
            s.R.over=true;s.StartRun();
            Assert.AreEqual(0,s.R.gravity.count);
            Assert.IsFalse(s.R.holding);
        }
    }
}
