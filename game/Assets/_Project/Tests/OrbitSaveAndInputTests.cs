using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class OrbitSaveAndInputTests : InputTestFixture
    {
        const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        static bool Load(string state, string meta, out SweepSim sim)
        {
            object[] args = { state, meta, null };
            bool ok = (bool)typeof(SweepGame).GetMethod("TryLoad", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
            sim = (SweepSim)args[2]; return ok;
        }

        [Test]
        public void SavePairRoundTripsAndRejectsIncompleteOrCorruptProgress()
        {
            var state = new SweepState { cash = 1234 };
            var meta = new SweepMeta { bestZone = 3 };
            string js = JsonUtility.ToJson(state), jm = JsonUtility.ToJson(meta);
            Assert.That(Load(js, jm, out var restored), Is.True);
            Assert.That(restored.S.cash, Is.EqualTo(1234));
            Assert.That(restored.M.bestZone, Is.EqualTo(3));
            Assert.That(Load(js, "", out _), Is.False);
            Assert.That(Load("", jm, out _), Is.True);   // 12-03 진행 저장만 없음 = 기록은 두고 새로 시작 (손상 아님)
            Assert.That(Load("{}", jm, out _), Is.False);
            Assert.That(Load(js, "{}", out _), Is.False);
            Assert.That(Load(js, "{\"clone\":1}", out _), Is.False);
            Assert.That(Load(js, "{\"clone\":1,\"news\":[],\"flags\":[]}", out _), Is.False);
            Assert.That(Load(js, "{\"clone\":1,\"news\":[],\"history\":[]}", out _), Is.False);
            Assert.That(Load(js, "{\"clone\":1,\"flags\":[],\"history\":[]}", out _), Is.False);
            state.cash = -1;
            Assert.That(Load(JsonUtility.ToJson(state), jm, out _), Is.False);
            state.cash = 1234; state.version = 999;
            Assert.That(Load(JsonUtility.ToJson(state), jm, out _), Is.False);
            Assert.That(Load("", "", out _), Is.True);
        }

        [TestCase(false)] [TestCase(true)]
        public void SkillPanelClosesToCockpitWithoutMovingCameraOrLosingMap(bool reduced)
        {
            var go = new GameObject("Skill panel navigation"); go.SetActive(false);
            try
            {
                var game = go.AddComponent<SweepGame>();
                game.sim = new SweepSim(new SweepState { main=0, planets=7 }, new SweepMeta(), 3);
                var hud=go.AddComponent<SweepHud>();hud.game=game;game.hud=hud;hud.flow=2;hud.reduceMotion=reduced;
                hud.GoFlow(3);
                hud.GetType().GetMethod("EnsurePlanetMap",PrivateInstance).Invoke(hud,null);
                var mapField=hud.GetType().GetField("planetView",PrivateInstance);
                var map=mapField.GetValue(hud);string before=JsonUtility.ToJson(map);
                Assert.That(hud.CockpitDx,Is.Zero);
                hud.GoFlow(2);hud.GoFlow(2);
                if(!reduced){Assert.That(hud.flow,Is.EqualTo(3));hud.GetType().GetField("skillPanelAt",PrivateInstance).SetValue(hud,Time.unscaledTime-1);hud.GetType().GetMethod("SkillPanelTick",PrivateInstance).Invoke(hud,null);}
                Assert.That(hud.flow,Is.EqualTo(2));Assert.That(hud.CockpitDx,Is.Zero);
                hud.GoFlow(3);hud.GetType().GetMethod("EnsurePlanetMap",PrivateInstance).Invoke(hud,null);
                Assert.That(JsonUtility.ToJson(mapField.GetValue(hud)),Is.EqualTo(before));
                Assert.That(game.sim.S.runs,Is.Zero);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [TestCase(0f)]
        [TestCase(53.33333f)]
        [TestCase(220f)]
        public void CockpitInstrumentsStayInTheirOwnPanel(float offset)
        {
            var go = new GameObject("Cockpit instrument layout"); go.SetActive(false);
            try
            {
                var hud = go.AddComponent<SweepHud>();
                typeof(SweepHud).GetField("ox", PrivateInstance).SetValue(hud, offset);
                Rect Slot(string name) => (Rect)typeof(SweepHud).GetProperty(name, PrivateInstance).GetValue(hud);
                var slots = new[] { "ShipScreen", "PressScreen", "ChatScreen", "CollectionKey",
                    "ReportKey", "UpgradeKey", "LaunchKey", "RouteScreen" };
                for (int i = 0; i < slots.Length; ++i)
                {
                    Rect r = Slot(slots[i]);
                    Assert.That(r.xMin, Is.GreaterThanOrEqualTo(offset), slots[i]);
                    Assert.That(r.xMax, Is.LessThanOrEqualTo(offset+960), slots[i]);
                    Assert.That(r.yMin, Is.GreaterThan(0), slots[i]);
                    Assert.That(r.yMax, Is.LessThan(600), slots[i]);
                    for (int j = 0; j < i; ++j)
                        Assert.IsFalse(r.Overlaps(Slot(slots[j])), slots[i]+" / "+slots[j]);
                }
                Assert.That(Slot("UpgradeKey").yMax, Is.LessThan(Slot("LaunchKey").yMin));
                Assert.That(Slot("LaunchKey").center.x, Is.EqualTo(offset+480).Within(.01f));
                Assert.That(Slot("RouteScreen").xMin, Is.GreaterThanOrEqualTo(offset+680));
                Assert.That(Slot("RouteScreen").xMax, Is.LessThanOrEqualTo(offset+870));
                Assert.That(Slot("ChatScreen").xMax, Is.LessThanOrEqualTo(offset+275));
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [TestCase("settingsOpen")]
        [TestCase("newsOpen")]
        [TestCase("forkCompare")]
        [TestCase("wipeAsk")]
        [TestCase("lockerOpen")]
        public void ModalBlocksLaunchAndRoomKeys(string modal)
        {
            var go = new GameObject("Orbit modal test"); go.SetActive(false);
            Keyboard keyboard = null;
            bool oldCast = SweepHud.CastReq, oldVolley = SweepHud.VolleyReq;
            try
            {
                var game = go.AddComponent<SweepGame>(); game.sim = new SweepSim(null, null, 19);
                game.sim.M.flags.Add("dlg:news");
                var hud = go.AddComponent<SweepHud>(); game.hud = hud; hud.game = game; hud.lobby = false;
                hud.flow = 2;
                var field = hud.GetType().GetField(modal, PrivateInstance | BindingFlags.Public);
                field.SetValue(hud, modal == "forkCompare" ? (object)0 : true);
                keyboard = InputSystem.AddDevice<Keyboard>(); keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space, Key.LeftArrow, Key.Q)); InputSystem.Update();
                hud.GetType().GetMethod("Update", PrivateInstance).Invoke(hud, null);
                hud.Go();
                Assert.That(game.sim.S.runs, Is.Zero);
                Assert.That(game.sim.R.over, Is.True);
                Assert.That(hud.flow, Is.EqualTo(2));
                Assert.That(hud.Blocking, Is.True);
                game.sim.StartRun(); SweepHud.CastReq = SweepHud.VolleyReq = true;
                game.GetType().GetMethod("ReadAim", PrivateInstance).Invoke(game, null);
                Assert.That(game.sim.FireHeld, Is.False);
                Assert.That(SweepHud.CastReq || SweepHud.VolleyReq, Is.False);
                Assert.That(game.GetType().GetField("castPending", PrivateInstance).GetValue(game), Is.EqualTo(false));
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                SweepHud.CastReq = oldCast; SweepHud.VolleyReq = oldVolley;
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EscapeCancelsWipeWithoutChangingLobbyOrEndingProgress(bool ending)
        {
            var go = new GameObject("Orbit wipe cancel test"); go.SetActive(false);
            Keyboard keyboard = null;
            try
            {
                var game = go.AddComponent<SweepGame>(); game.sim = new SweepSim(null, null, 19);
                game.sim.S.cash = 1234; game.sim.M.won = ending;
                var hud = go.AddComponent<SweepHud>(); game.hud = hud; hud.game = game;
                hud.lobby = !ending; hud.wipeAsk = true;
                string state = JsonUtility.ToJson(game.sim.S), meta = JsonUtility.ToJson(game.sim.M);
                keyboard = InputSystem.AddDevice<Keyboard>(); keyboard.MakeCurrent();
                Press(keyboard.escapeKey);
                Assert.That(keyboard.escapeKey.wasPressedThisFrame, Is.True, "Synthetic Escape transition was not delivered");
                hud.GetType().GetMethod("Update", PrivateInstance).Invoke(hud, null);
                Assert.That(hud.wipeAsk, Is.False);
                Assert.That(hud.lobby, Is.EqualTo(!ending));
                Assert.That(JsonUtility.ToJson(game.sim.S), Is.EqualTo(state));
                Assert.That(JsonUtility.ToJson(game.sim.M), Is.EqualTo(meta));
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
