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
        public void AutoRemainsUnlockedForNextCloneButNotForNewPlayers()
        {
            var meta = new SweepMeta { bestZone = SweepSim.AutoUnlockZone - 1 };
            Assert.That(new SweepSim(null, meta, 3).AutoUnlocked, Is.False);
            meta.bestZone++;
            var nextClone = new SweepSim(new SweepState { main = 0 }, meta, 3);
            Assert.That(nextClone.AutoUnlocked, Is.True);
            Assert.That(new SweepSim(), Has.Property("AutoUnlocked").False);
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
                game.sim = new SweepSim(new SweepState { main = 0, gateWait = 0 }, meta, 3); game.sim.StartRun();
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
