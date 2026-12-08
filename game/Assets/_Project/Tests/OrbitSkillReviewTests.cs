using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class OrbitSkillReviewTests
    {
        static int Index(string id) => Array.FindIndex(SweepSim.Nodes, n => n.id == id);
        static object Call(SweepSim sim, string method, params object[] args) => typeof(SweepSim).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(sim, args);
        static SweepSim New() { var sim = new SweepSim(null, null, 101); sim.PickMain(0); return sim; }

        [Test]
        public void AimTrailDamagesItsSegmentWithoutEmittingDroneGrabEvents()
        {
            var sim=New();sim.S.lv[Index("z0_trail")]=1;sim.StartRun();sim.R.junk.Clear();sim.Events.Clear();
            var near=new Junk{k=SweepSim.Chip,x=425,y=240,hp=100,max=100,fade=1};
            var far=new Junk{k=SweepSim.Chip,x=425,y=260,hp=100,max=100,fade=1};
            sim.R.junk.Add(near);sim.R.junk.Add(far);sim.R.t=1;
            sim.R.oldAx=400;sim.R.oldAy=240;sim.R.ax=450;sim.R.ay=240;
            Call(sim,"AimTrail",.01d);
            Assert.That(near.hp,Is.LessThan(100));Assert.That(far.hp,Is.EqualTo(100));
            Assert.That(sim.Events.Any(e=>e.kind==SwEv.Beam),Is.False);
            Assert.That(sim.R.trailT,Is.EqualTo(.29).Within(.001));
            sim.R.oldAx=450;sim.Events.Clear();Call(sim,"AimTrail",.3d);int hp=near.hp;
            sim.R.t=2;Call(sim,"AimTrail",.05d);Assert.That(near.hp,Is.EqualTo(hp));Assert.That(sim.R.trailT,Is.LessThanOrEqualTo(0));
        }

        [Test]
        public void EchoMarksOriginalLocationThenDamagesOnlyThatLocation()
        {
            var sim=New();sim.S.lv[Index("g_echo")]=1;sim.StartRun();sim.R.junk.Clear();sim.Events.Clear();
            var target=new Junk {k=SweepSim.Chip,x=420,y=240,hp=1000,max=1000,fade=1};
            var away=new Junk {k=SweepSim.Chip,x=700,y=400,hp=1000,max=1000,fade=1};
            sim.R.junk.Add(target);sim.R.junk.Add(away);
            Call(sim,"ScheduleBeamEcho",420d,240d,20d,100d);
            Assert.That(target.hp,Is.EqualTo(1000));Assert.That(sim.R.pend.Single().t,Is.EqualTo(.2));
            var mark=sim.Events.Single(e=>e.kind==SwEv.BeamEcho);Assert.That(mark.k,Is.EqualTo(1));
            sim.R.ax=700;sim.R.ay=400;sim.Events.Clear();
            Call(sim,"BeamEchoStrike",420d,240d,20d,100d);
            Assert.That(target.hp,Is.LessThan(1000));Assert.That(away.hp,Is.EqualTo(1000));
            var hit=sim.Events.Single(e=>e.kind==SwEv.BeamEcho);Assert.That(hit.k,Is.Zero);Assert.That(hit.x,Is.EqualTo(420));Assert.That(hit.y,Is.EqualTo(240));
        }
        [TestCase(450)] [TestCase(540)] [TestCase(720)]
        public void EffectStrokesUseRenderGridPixels(int height)
        {
            const BindingFlags f=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public;
            var go=new GameObject("Pixel effects test");go.SetActive(false);Sprite sprite=null;
            try {
                var game=go.AddComponent<SweepGame>();game.PixH=height;game.OrthoBase=6;
                sprite=(Sprite)typeof(SweepGame).GetMethod("Square",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
                typeof(SweepGame).GetField("square",f).SetValue(game,sprite);
                typeof(SweepGame).GetMethod("PixelStroke",f).Invoke(game,new object[]{new Vector3(.123f,.456f),new Vector3(1.123f,.456f),Color.white,.2f,2,118});
                var list=(System.Collections.IList)typeof(SweepGame).GetField("fx",f).GetValue(game);var stroke=list[0];
                Assert.That((float)stroke.GetType().GetField("size").GetValue(stroke),Is.EqualTo(24f/height).Within(.00001));
                Assert.That(sprite.texture.filterMode,Is.EqualTo(FilterMode.Point));
            } finally {UnityEngine.Object.DestroyImmediate(go);if(sprite!=null){UnityEngine.Object.DestroyImmediate(sprite.texture);UnityEngine.Object.DestroyImmediate(sprite);}}
        }

        [TestCase("w_chain_a", 102)] [TestCase("w_frz_a", 105)] [TestCase("w_clus_a", 106)]
        public void SupportAwakeningWorksWithoutRetiredEquipmentSlots(string skill, int effect)
        {
            var sim = New(); sim.S.lv[Index(skill)] = 1;
            sim.S.weapon = 0; sim.S.weapon2 = 0; sim.StartRun();
            Assert.That(sim.AwkOwned, Is.True);
            sim.R.awkG = 0; Call(sim, "MainHitMod", new Junk { sig = SweepSim.GateSig });
            Assert.That(sim.AwkGauge, Is.GreaterThan(0));
            sim.R.awkG = 1; sim.Events.Clear(); Call(sim, "MainShotAfter");
            Assert.That(sim.Events.Any(e => e.kind == SwEv.Awake && e.k == effect), Is.True);
            Assert.That(sim.AwkGauge, Is.LessThan(1));
        }
        [Test]
        public void CombinedAwakeningsKeepFrostAtTheOriginalAim()
        {
            var sim = New(); sim.StartRun(); sim.R.ax = 421; sim.R.ay = 237;
            sim.S.lv[Index("w_chain_a")] = sim.S.lv[Index("w_frz_a")] = sim.S.lv[Index("w_clus_a")] = 1;
            sim.Events.Clear(); Call(sim, "Awaken");
            var frost = sim.Events.Single(e => e.kind == SwEv.Laser && (e.k & 32) != 0);
            var effect = sim.Events.Single(e => e.kind == SwEv.Awake && e.k == 105);
            Assert.That(frost.x2, Is.EqualTo(effect.x).And.EqualTo(421));
            Assert.That(frost.y2, Is.EqualTo(effect.y).And.EqualTo(237));
            Assert.That(sim.R.ax, Is.EqualTo(421)); Assert.That(sim.R.ay, Is.EqualTo(237));
        }
        [TestCase(SwEv.Rail, 0, 0, true)]
        [TestCase(SwEv.Rail, 0, 100, false)]
        [TestCase(SwEv.Vac, 0, 0, false)]
        [TestCase(SwEv.Laser, 16, 0, false)]
        [TestCase(SwEv.Laser, 64, 0, true)]
        [TestCase(SwEv.Shell, 1, 0, false)]
        [TestCase(SwEv.Bolt, 0, 100, false)]
        public void WorldSpaceEffectsAreNotMovedToTheMuzzle(SwEv kind, int flags, int offset, bool expected)
        {
            Assert.That(SweepGame.UsesMuzzleOrigin(new SwEvent { kind = kind, k = flags, x = 480 + offset, y = 520 }, 480, 520), Is.EqualTo(expected));
        }
        [Test]
        public void DenseOrbitalSalvosRetainAllScheduledImpacts()
        {
            var go = new GameObject("Orbital salvo test"); go.SetActive(false);
            try {
                var game = go.AddComponent<SweepGame>(); game.sim = New(); game.sim.StartRun();
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var orb = typeof(SweepGame).GetMethod("OrbFx", flags);
                for (int i = 0; i < 30; i++) orb.Invoke(game, new object[] { new SwEvent { v = 40, x2 = .4 }, new Vector3(i, 0, 0) });
                var shots = (System.Collections.IList)typeof(SweepGame).GetField("skyShots", flags).GetValue(game);
                Assert.That(shots.Count, Is.EqualTo(30));
                Assert.That((Vector3)shots[0].GetType().GetField("at").GetValue(shots[0]), Is.EqualTo(Vector3.zero));
            } finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void ClickingCannotBypassFireCooldown()
        {
            var sim = New(); sim.StartRun(); sim.R.t = 10; sim.R.next = .4;
            for (int i = 0; i < 10; i++) sim.PressFire();
            Assert.That(sim.R.next, Is.EqualTo(.4));
        }
        [Test]
        public void FuelUpgradesDoNotApplyRetroactivePlanetBonuses()
        {
            var sim = New(); double previous = 0;
            for (int zone = 0; zone < 12; zone++)
            {
                sim.S.planets |= 1 << SweepSim.OrbitOrder[zone]; sim.S.lv[Index("c_fuel")] = 0;
                double plain = sim.FuelMax;
                if (zone > 0) Assert.That(plain - previous, Is.EqualTo(5).Within(.001));
                previous = plain; sim.S.lv[Index("c_fuel")] = 1;
                Assert.That(sim.FuelMax / plain, Is.EqualTo(1.05).Within(.001));
            }
        }
        [Test]
        public void SupplyPodsShareTheRunRecoveryCap()
        {
            var sim = New(); sim.S.lv[Index("c_find")] = 3; sim.StartRun();
            sim.R.fuel = 1; sim.R.fuelGot = sim.R.max * .25;
            foreach (var pod in sim.R.pods)
            {
                sim.R.t = pod.t; Call(sim, "Supply", 0.0);
                sim.R.ax = pod.x; sim.R.ay = pod.y; Call(sim, "Supply", 0.0);
            }
            Assert.That(sim.R.fuel, Is.EqualTo(1));
        }
        [Test]
        public void NewReadoutsMatchCombatAndNeverUseCurrentOwnedLevelForPreview()
        {
            var sim = New();
            Assert.That(sim.SkillReadout("d_n", 3), Does.Contain("10"));
            Assert.That(sim.SkillReadout("c_crit", 3), Does.Contain("40%"));
            Assert.That(sim.SkillReadout("d_fix", 3), Does.Contain("15%"));
            sim.S.lv[Index("c_fuel")] = 2;
            sim.S.lv[Index("d_fix")] = 3;
            Assert.That(sim.SkillReadout("d_fix", 3), Does.Contain(sim.FuelMax.ToString("0.#")));
            Assert.That(sim.SkillReadout("e_val", 3), Does.Contain("1.5"));
            Assert.That(sim.SkillReadout("w_laser", 1), Does.Contain("21.6%"));
            Assert.That(sim.SkillReadout("w_laser", 0), Does.Contain("0%"));
            sim.S.lv[Index("d_n")] = 3; Assert.That(sim.DroneCount, Is.EqualTo(10));
            sim.S.lv[Index("c_crit")] = 3; Assert.That(sim.Crit, Is.EqualTo(.4));
            double plain = sim.ValMult; sim.S.lv[Index("e_val")] = 3;
            Assert.That(sim.ValMult / plain, Is.EqualTo(1.5).Within(.001));
        }
        [TestCase("w_chain_u")] [TestCase("w_frz_u")] [TestCase("w_clus_u")]
        public void SupportUpgradeHasThreeIndependentPurchases(string id)
        {
            int index = Index(id);
            Assert.That(SweepSim.Tiles(index), Is.EqualTo(3));
            for (int stage = 1; stage <= 3; stage++) Assert.That(SweepSim.TileLv(index, stage), Is.EqualTo(stage));
        }
    }
}
