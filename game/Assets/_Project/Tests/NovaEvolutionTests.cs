using System;
using System.Linq;
using NUnit.Framework;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class NovaEvolutionTests
    {
        const double X = 650, Y = 310;
        static int Ix(string id) => Array.FindIndex(SweepSim.Nodes, n => n.id == id);

        [TestCase(52)]
        [TestCase(53)]
        public void OldLedgerSurvivesBothNewSlots(int version)
        {
            var state = new SweepState { version=version, main=0, lv=new int[340], skillPaid=new double[340], skillLedgerVersion=1 };
            state.lv[Ix("n_seed")] = 1; state.skillPaid[Ix("n_seed")] = 71;
            var m = new SweepMeta();
            SweepSaveValidation.Validate(state,m);
            var sim = new SweepSim(state,m,17);
            Assert.That(sim.Lv("n_seed"), Is.EqualTo(1));
            Assert.That(sim.S.skillPaid[Ix("n_seed")], Is.EqualTo(71));
            Assert.That(sim.S.skillPaid.Length, Is.EqualTo(SweepSim.NodeCount));
            Assert.That(sim.Lv("n_hyper") + sim.Lv("n_sun"), Is.Zero);
            SweepSaveValidation.Validate(sim.S,m);
        }

        static SweepSim Flight(string id,bool boss=false)
        {
            var s=new SweepSim(new SweepState {main=0, gateWait=boss?0:2, runs=21, gateRuns=2},new SweepMeta(),19);
            foreach (var key in new[]{"n_seed","n_twin",id})s.S.lv[Ix(key)]=1;
            s.StartRun();
            s.R.junk.RemoveAll(d=>d.sig!=SweepSim.GateSig);
            s.R.refill=-10000; s.R.formT=s.R.ev1T=s.R.ev2T=s.R.novaCd=900;
            s.R.fuel=s.R.max=120;
            s.ManualFire=true;s.FireHeld=false;
            return s;
        }
        static Junk Add(SweepSim s,double dx,double dy,int hp=1)
        {
            var d = new Junk {id=++s.R.idc,x=X+dx,y=Y+dy,free=true,hp=hp,max=hp,k=SweepSim.Chip,fade=1};
            s.R.junk.Add(d); return d;
        }
        static void Step(SweepSim s,int count)
        {
            for(int i=0;i<count;i++)s.Tick(.05,X,Y,false,false);
        }
        static NovaStar Star(SweepSim s,int lane=0,double life=.02)
        {
            var star=new NovaStar {x=X,y=Y,t=life,lane=lane,eatR=s.NovaEatR,radius=8};
            s.R.novas.Add(star); return star;
        }

        [Test]
        public void TwinsCountEachDestructionOnceAndDoNotChargeOnBlast()
        {
            var s=Flight("n_hyper"); var v=s.R.stellar;
            Star(s,0,6); Star(s,1,6);
            for(int i=0;i<30;i++){Add(s,0,0);s.DebugStrike(X,Y);}
            Assert.That(v.absorbed,Is.EqualTo(30));
            Step(s,10);Assert.IsFalse(v.pending);
            Star(s,0,6); Star(s,1,6);
            for(int i=0;i<30;i++){Add(s,0,0);s.DebugStrike(X,Y);}
            Assert.That(v.absorbed,Is.EqualTo(60));
            var far=Add(s,-410,0,100000);
            var charged=Add(s,-290,0,3); charged.charged=true;
            Step(s,10);Assert.IsTrue(v.pending);Assert.IsFalse(far.dead);
            Step(s,21);Assert.IsTrue(far.dead);Assert.IsFalse(charged.dead);
            Assert.That(v.blasts,Is.EqualTo(1));Assert.That(v.absorbed,Is.Zero);
            Assert.That(v.Threshold,Is.EqualTo(180));
        }

        [Test]
        public void BurstThresholdAndTwoPerFlightCap()
        {
            var s=Flight("n_hyper");var v=s.R.stellar;
            v.absorbed=59; Star(s); Step(s,2);Assert.IsFalse(v.pending);
            v.absorbed=60;Star(s);Step(s,66);
            v.absorbed=180;Star(s);Step(s,2);Assert.IsFalse(v.pending);
            Assert.That(v.absorbed,Is.EqualTo(180));
            Step(s,(int)(SweepSim.HyperCooldown/.05));
            v.absorbed=179;Star(s);Step(s,2);Assert.IsFalse(v.pending);
            v.absorbed=180;Star(s);Step(s,66);
            Assert.That(v.blasts,Is.EqualTo(2));
            var far=Add(s,-400,0);v.absorbed=200;Star(s);Step(s,35);
            Assert.IsFalse(far.dead);Assert.That(v.blasts,Is.EqualTo(2));
        }

        [Test]
        public void ARealInterruptSurvivesTheFlash()
        {
            var s=Flight("n_hyper",true);
            s.DebugStartBossPattern(BossPatternKind.Projectiles);
            Junk Target() => s.Boss.targets.Select(q=>q.junk).FirstOrDefault(d=>d!=null && !d.dead);
            for(int i=0;i<190 && (s.Boss.phase!=2 || Target()==null);i++) Step(s,1);
            var d=Target(); Assert.IsNotNull(d); int hp=d.hp;
            s.R.stellar.pending=true; s.R.stellar.hyperAt=s.R.t;
            Step(s,1);
            Assert.IsFalse(d.dead); Assert.That(d.hp,Is.EqualTo(hp));
            Assert.That(s.R.stellar.blasts,Is.EqualTo(1));
        }

        [Test]
        public void HypernovaRespectsBossArmorAndHealthCap()
        {
            var s=Flight("n_hyper",true); var gate=s.GateJunk;
            Assert.IsNotNull(gate);int before=gate.hp;
            s.R.stellar.absorbed=60;Star(s);Step(s,21);
            Assert.That(before-gate.hp,Is.InRange(1,Math.Max(1,gate.max/20)));
            s.DebugStartBossPattern(BossPatternKind.Charge);
            s.R.stellar.pending=true;s.R.stellar.hyperAt=s.R.t;
            before=gate.hp;Step(s,1);
            Assert.That(gate.hp,Is.EqualTo(before));
        }

        [Test]
        public void RepeatedSolarHitsOnlyTripleScrapOnceEvenIfAnotherWeaponFinishes()
        {
            double Scrap(double offset)
            {
                var s=Flight("n_sun");
                Star(s); Step(s,1);
                var d=Add(s,offset,0,5000);
                Step(s,23); // Two heat pulses before the first flare.
                Assert.That(d.solarHeated, Is.EqualTo(offset == 4));
                Assert.IsFalse(d.dead);
                s.DebugKill(d);
                return s.R.Earned;
            }
            double baseline=Scrap(-380);
            Assert.That(baseline,Is.Positive);
            Assert.That(Scrap(4),Is.EqualTo(3*baseline).Within(.0001));
        }

        [Test]
        public void SolarArcHitsItsSectorOnceAndLeavesTwinActive()
        {
            var s=Flight("n_sun");var v=s.R.stellar;
            Star(s);Step(s,1);Assert.IsTrue(v.Sun);
            var near=Add(s,4,0); Step(s,13);
            Assert.IsTrue(near.dead);Assert.That(v.solarFood,Is.Positive);
            var front=Add(s,86,0,200);Step(s,10);
            var back=Add(s,-86,0,200);Step(s,14);
            Assert.That(front.hp,Is.LessThan(200));Assert.That(back.hp,Is.EqualTo(200));
            Assert.IsTrue(front.solarHeated);Assert.IsFalse(back.solarHeated);
            int hp=front.hp;Step(s,7);Assert.That(front.hp,Is.EqualTo(hp));
            s.R.novaCd=0;Step(s,1);
            Assert.That(s.R.novas.Count,Is.EqualTo(1));
            Assert.That(s.R.novas[0].lane,Is.EqualTo(1));
            Step(s,132);Assert.IsTrue(v.Sun);Assert.That(v.birth,Is.LessThan(.1));
            s.R.over=true;s.StartRun(); Assert.IsFalse(s.R.stellar.Sun);
        }
    }
}
