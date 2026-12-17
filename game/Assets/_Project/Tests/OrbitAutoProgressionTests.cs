using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class OrbitAutoProgressionTests
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        [Test]
        public void AutoIsNotGrantedByPastProgress()
        {
            var meta = new SweepMeta { bestZone = SweepSim.AutoUnlockZone - 1 };
            Assert.That(new SweepSim(null, meta, 3).AutoUnlocked, Is.False);
            meta.bestZone++;
            var nextClone = new SweepSim(new SweepState { main = 0 }, meta, 3);
            Assert.That(nextClone.AutoUnlocked, Is.False);
            Assert.That(new SweepSim(), Has.Property("AutoUnlocked").False);
        }

        [Test]
        public void AutoFindsOnlyLivingTargetAndStopsWhenEmpty()
        {
            var sim=new SweepSim(new SweepState {main=0,gateWait=5},new SweepMeta(),3);sim.StartRun();sim.R.junk.Clear();
            for(int i=0;i<500;i++)sim.R.junk.Add(new Junk {dead=true});
            var live=new Junk {x=400,y=200,hp=10,max=10,fade=1};sim.R.junk.Add(live);
            var aim=new SweepAutoAim();double x=390,y=200;
            Assert.That(aim.Tick(sim,.05,ref x,ref y),Is.True);Assert.That(aim.Target,Is.SameAs(live));
            live.dead=true;Assert.That(aim.Tick(sim,.05,ref x,ref y),Is.False);
        }
        [Test]
        public void AutoKeepsNearbyTargetAndResetsForNewRun()
        {
            var sim=new SweepSim(new SweepState {main=0,gateWait=5},new SweepMeta(),3);sim.StartRun();sim.R.junk.Clear();
            var first=new Junk {x=400,y=200,hp=10,max=10,fade=1};sim.R.junk.Add(first);
            var aim=new SweepAutoAim();double x=390,y=200;aim.Tick(sim,.05,ref x,ref y);
            sim.R.junk.Add(new Junk {x=399,y=200,hp=10,max=10,fade=1});
            aim.Tick(sim,.65,ref x,ref y);Assert.That(aim.Target,Is.SameAs(first));
            sim.R.over=true;sim.StartRun();sim.R.junk.Clear();Assert.That(aim.Tick(sim,.05,ref x,ref y),Is.False);
        }

        [Test]
        public void FirstBlackHoleProtectionRequiresSkillAndResetsEachRun()
        {
            var sim=new SweepSim(new SweepState {main=0,gateWait=5},new SweepMeta(),3);sim.StartRun();sim.R.t=8;
            var roll=typeof(SweepSim).GetMethod("HoleRoll",F);
            roll.Invoke(sim,null);Assert.That(sim.R.holeTriggered,Is.False);
            sim.S.lv[System.Array.FindIndex(SweepSim.Nodes,n=>n.id=="b_n")]=1;
            roll.Invoke(sim,null);Assert.That(sim.R.holeTriggered,Is.True);Assert.That(sim.R.holding,Is.True);
            sim.R.over=true;sim.StartRun();Assert.That(sim.R.holeTriggered,Is.False);
        }

        [TestCase(true, false)] [TestCase(false, false)] [TestCase(true, true)]
        public void AutoFiresWithoutHoldingMouseAndStopsForSettings(bool manualSetting, bool settings)
        {
            var go = new GameObject("Auto input test"); go.SetActive(false);
            Mouse mouse = null;
            bool had = PlayerPrefs.HasKey("orbit.auto"); int pref = PlayerPrefs.GetInt("orbit.auto");
            try
            {
                PlayerPrefs.SetInt("orbit.auto", 1);
                var game = go.AddComponent<SweepGame>();
                var meta = new SweepMeta { bestZone = SweepSim.AutoUnlockZone }; meta.flags.Add("auto:unlocked");
                game.sim = new SweepSim(new SweepState { main = 0, gateWait = 0 }, meta, 3); game.sim.S.lv[System.Array.FindIndex(SweepSim.Nodes,n=>n.id=="auto_pilot")]=1; game.sim.StartRun();
                game.sim.R.junk.Add(new Junk { x=300, y=200, hp=100, max=100, fade=1 });
                var hud = go.AddComponent<SweepHud>(); game.hud = hud; hud.game = game;
                hud.manualFire = manualSetting; hud.settingsOpen = settings; hud.lobby = false;
                typeof(SweepHud).GetField("castPhase", F).SetValue(hud, -2);
                mouse = InputSystem.AddDevice<Mouse>(); mouse.MakeCurrent();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(200, 200) }); InputSystem.Update();
                typeof(SweepGame).GetMethod("ReadAim", F).Invoke(game, null);
                Assert.That(game.sim.FireHeld, Is.EqualTo(!settings));
                Assert.That(game.autoMode, Is.True);
                Assert.That(game.sim.MouseHeld, Is.False);
                if (!settings) Assert.That(game.autoAiming, Is.True);
            }
            finally
            {
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                if (had) PlayerPrefs.SetInt("orbit.auto", pref); else PlayerPrefs.DeleteKey("orbit.auto");
                Object.DestroyImmediate(go);
            }
        }
    }
}
