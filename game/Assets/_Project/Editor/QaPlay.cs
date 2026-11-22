#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using SalvageRun.Orbit;

namespace SalvageRun.EditorTools
{
    // 🧪 GPT 시험 플레이 — 배치 모드로 켜 두고 QA_DIR/cmd.txt 의 행동을 차례로 한다 (SALVAGE_UI_QA=1 · 저장 안 함)
    //    행동: click x y (1280x720 화면 픽셀 · 위에서부터) · drag x1 y1 x2 y2 · move x y · key space|enter|escape|q|v · wait 초 · waitrun [초] · shot 이름 · quit
    //    shot 이 끝나면 QA_DIR/done.txt 에 이름과 상태 한 줄을 쓴다
    [InitializeOnLoad]
    public static class QaPlay
    {
        const string Active = "salvage.qa.play", DirKey = "salvage.qa.dir";
        static readonly Queue<string> q = new Queue<string>();
        static double waitUntil, untilEnd; static Func<bool> until;
        static Mouse mouse; static Keyboard kb; static Vector2 lastPos;
        static int mouseUpAt = -1, keyUpAt = -1, doneAt = -1; static string doneName; static bool paused; static string seqName; static int seqLeft, seqI; static float seqGap; static double seqNext;
        static void Seq(params (EventType t, Vector2 p)[] ev) { foreach (var e in ev) QaInput.Pending.Enqueue(new KeyValuePair<EventType, Vector2>(e.t, e.p)); }
        static string D => SessionState.GetString(DirKey, "");
        static double Now => EditorApplication.timeSinceStartup;
        static QaPlay() { if (SessionState.GetBool(Active, false)) EditorApplication.update += Tick; }
        public static void Run()
        {
            if (!SweepGame.IsUiAudit) throw new Exception("Set SALVAGE_UI_QA=1");
            string d = Environment.GetEnvironmentVariable("QA_DIR"); if (string.IsNullOrEmpty(d)) throw new Exception("Set QA_DIR");
            Directory.CreateDirectory(d); SessionState.SetString(DirKey, d); SessionState.SetBool(Active, true);
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            AspectTour.SetSize(1280, 720);
            EditorApplication.EnterPlaymode();
        }
        static void Log(string s) { try { File.AppendAllText(Path.Combine(D, "qa.log"), DateTime.Now.ToString("HH:mm:ss ") + s + "\n"); } catch { } }
        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            var g = UnityEngine.Object.FindFirstObjectByType<SweepGame>(); if (g == null || g.sim == null) return;
            if (mouse == null)
            {
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                mouse = InputSystem.AddDevice<Mouse>(); kb = InputSystem.AddDevice<Keyboard>();
                if (g.GetComponent<QaInput>() == null) g.gameObject.AddComponent<QaInput>();
                File.WriteAllText(Path.Combine(D, "ready.txt"), Screen.width + "x" + Screen.height); Log("ready " + Screen.width + "x" + Screen.height);
            }
            int f = Time.frameCount;
            if (mouseUpAt >= 0 && f >= mouseUpAt) { InputSystem.QueueStateEvent(mouse, new MouseState { position = lastPos }); mouseUpAt = -1; }
            if (keyUpAt >= 0 && f >= keyUpAt) { InputSystem.QueueStateEvent(kb, new KeyboardState()); keyUpAt = -1; }
            if (doneAt >= 0 && f >= doneAt && File.Exists(Path.Combine(D, doneName + ".png")))
            {
                var s = g.sim; var h = g.hud;
                string st = doneName + "\tflow=" + h.flow + " over=" + s.R.over + " runs=" + s.S.runs + " cash=" + Math.Round(s.S.cash) + " bill=" + s.S.bill + " due=" + s.S.billDue + " gear=" + s.S.gear.Count + " company=" + s.M.company + " lv=" + System.Linq.Enumerable.Sum(s.S.lv);
                File.WriteAllText(Path.Combine(D, "done.txt"), st); Log("done " + st); doneAt = -1; Time.timeScale = 0; paused = true;   // GPT 가 고르는 동안 게임 시간 멈춤
            }
            if (seqLeft > 0)
            {
                if (Now >= seqNext) { ScreenCapture.CaptureScreenshot(Path.Combine(D, seqName + "_" + seqI.ToString("000") + ".png")); seqI++; seqLeft--; seqNext = Now + seqGap; }
                if (seqLeft == 0) { doneName = seqName + "_" + (seqI - 1).ToString("000"); doneAt = f + 3; }
                return;
            }
            if (doneAt >= 0 || Now < waitUntil) return;
            if (until != null) { if (!until() && Now < untilEnd) return; until = null; }
            if (q.Count == 0)
            {
                string cf = Path.Combine(D, "cmd.txt");
                if (File.Exists(cf)) { try { foreach (var l in File.ReadAllLines(cf)) if (l.Trim().Length > 0) q.Enqueue(l.Trim()); File.Delete(cf); } catch (IOException) { } }
                return;
            }
            string line = q.Dequeue(); Log("> " + line);
            if (paused) { Time.timeScale = 1; paused = false; }
            var a = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            float F(int i, float def) => a.Length > i && float.TryParse(a[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : def;
            switch (a[0].ToLowerInvariant())
            {
                case "click":
                {
                    float x = F(1, 0) * Screen.width / 1280f, y = F(2, 0) * Screen.height / 720f;
                    lastPos = new Vector2(x, Screen.height - y);
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = lastPos }.WithButton(MouseButton.Left));
                    var sp = new Vector2(x, y); Seq((EventType.MouseMove, sp), (EventType.MouseDown, sp), (EventType.MouseUp, sp));
                    mouseUpAt = f + 2; waitUntil = Now + 0.6; break;
                }
                case "drag":
                {
                    var p1 = new Vector2(F(1, 0) * Screen.width / 1280f, F(2, 0) * Screen.height / 720f); var p2 = new Vector2(F(3, 0) * Screen.width / 1280f, F(4, 0) * Screen.height / 720f);
                    var l = new List<(EventType, Vector2)> { (EventType.MouseMove, p1), (EventType.MouseDown, p1) };
                    for (int i = 1; i <= 12; i++) l.Add((EventType.MouseDrag, Vector2.Lerp(p1, p2, i / 12f)));
                    l.Add((EventType.MouseUp, p2)); Seq(l.ToArray()); waitUntil = Now + 1.0; break;
                }
                case "move":
                {
                    lastPos = new Vector2(F(1, 0) * Screen.width / 1280f, Screen.height - F(2, 0) * Screen.height / 720f);
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = lastPos }); waitUntil = Now + 0.2; break;
                }
                case "key":
                {
                    string k = a.Length > 1 ? a[1].ToLowerInvariant() : "space";
                    Key key = k == "enter" ? Key.Enter : k == "escape" || k == "esc" ? Key.Escape : k == "q" ? Key.Q : k == "v" ? Key.V : Key.Space;
                    InputSystem.QueueStateEvent(kb, new KeyboardState(key)); keyUpAt = f + 2; waitUntil = Now + 0.5; break;
                }
                case "wait": waitUntil = Now + Mathf.Clamp(F(1, 1), 0, 120); break;
                case "waitrun": until = () => g.sim.R.over; untilEnd = Now + Mathf.Clamp(F(1, 240), 1, 600); break;
                case "shot":
                {
                    doneName = a.Length > 1 ? a[1] : "shot"; string p = Path.Combine(D, doneName + ".png");
                    if (File.Exists(p)) File.Delete(p);
                    ScreenCapture.CaptureScreenshot(p); doneAt = f + 3; break;
                }
                case "setup":   // 시험용 — UxCapture 장면 그대로 (setup skills0)
                {
                    var mi = typeof(UxCapture).GetMethod("SetupSkills", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                    if (mi != null) mi.Invoke(null, new object[] { g, 0, false }); Log("setup " + (mi != null)); waitUntil = Now + 1.5; break;
                }
                case "gear":   // 시험용 — 장비 장면 (UxCapture.SetupGear)
                {
                    var mi = typeof(UxCapture).GetMethod("SetupGear", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                    if (mi != null) mi.Invoke(null, new object[] { g, false }); Log("gear " + (mi != null)); waitUntil = Now + 1.5; break;
                }
                case "hud":   // 시험용 — HUD 의 Test* 함수 부르기 (hud TestGearOpenAll · hud TestGearDeal10)
                {
                    string nm = a.Length > 1 ? a[1] : "";
                    if (nm == "TestGearDeal10") { var mi = typeof(SweepHud).GetMethod("TestGearDeal"); mi?.Invoke(g.hud, new object[] { new[] { 0, 1, 0, 2, 0, 1, 3, 0, 2, 1 }, true }); }
                    else if (nm == "TestGearDeal1h") { var mi = typeof(SweepHud).GetMethod("TestGearDeal"); mi?.Invoke(g.hud, new object[] { new[] { 2 }, true }); }
                    else if (nm == "TestGearDeal1") { var mi = typeof(SweepHud).GetMethod("TestGearDeal"); mi?.Invoke(g.hud, new object[] { new[] { 3 }, true }); }
                    else typeof(SweepHud).GetMethod(nm)?.Invoke(g.hud, null);
                    Log("hud " + nm); break;
                }
                case "bills":   // 시험용 — UxCapture.SetupBills (bills 2 = 1~5차 완납 장면 · bills 5 = 6차 완납 장면)
                {
                    var mi = typeof(UxCapture).GetMethod("SetupBills", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                    int b = (int)F(1, 5);
                    object[] args = b == 5 ? new object[] { g, 5, 0.2, 6, 0.2, 0.5, 2, false, false } : new object[] { g, 2, 0.3, 8, 0.2, 0.6, 1, false, false };
                    mi?.Invoke(null, args); Log("bills " + b + " " + (mi != null)); waitUntil = Now + 1.0; break;
                }
                case "billpay":   // 남은 할부 전부 납부 (UxCapture.BillPay)
                {
                    var mi = typeof(UxCapture).GetMethod("BillPay", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                    mi?.Invoke(null, new object[] { g, g.sim.BillLeft }); Log("billpay " + (mi != null)); break;
                }
                case "run":   // 시험용 — UxCapture.SetupMid 후 출동 (궤도 · 지구 보기)
                {
                    var mi = typeof(UxCapture).GetMethod("SetupMid", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                    mi?.Invoke(null, new object[] { g }); g.hud.Go(); g.autoMode = true; Log("run " + (mi != null)); waitUntil = Now + 2.0; break;
                }
                case "seq":   // 연속 촬영 — seq 이름 장수 간격초
                {
                    seqName = a.Length > 1 ? a[1] : "seq"; seqLeft = (int)F(2, 30); seqGap = F(3, 0.05f); seqI = 0; seqNext = Now; break;
                }
                case "quit": SessionState.SetBool(Active, false); EditorApplication.Exit(0); break;
                default: Log("? " + line); break;
            }
        }
    }
}
#endif
