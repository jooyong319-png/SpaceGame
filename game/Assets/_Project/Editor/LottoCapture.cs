#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.EditorTools
{
    // 🎟 11-13 복권 창 촬영 — 배치 모드용 (SALVAGE_UI_QA=1 · 저장 안 함). 공짜 표 전부 까기 결과 · 꽝 뒤 표 돌려받기
    [InitializeOnLoad]
    public static class LottoCapture
    {
        const string Active = "salvage.lotto.capture";
        static int step; static double next;
        static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/lotto-1113"));
        static LottoCapture() { if (SessionState.GetBool(Active, false)) EditorApplication.update += Tick; }
        public static void Run()
        {
            if (!SweepGame.IsUiAudit) throw new Exception("Set SALVAGE_UI_QA=1 for isolated, non-saving capture");
            Directory.CreateDirectory(Output); SessionState.SetBool(Active, true);
            step = 0; next = 0; EditorApplication.update -= Tick; EditorApplication.update += Tick;
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            AspectTour.SetSize(1280, 720);
            EditorApplication.EnterPlaymode();
        }
        static void Prepare(SweepGame g, int tix)
        {
            Loc.SetLang(false); g.sim = new SweepSim(null, null, 101);
            var s = g.sim; s.S.planets = 15; s.S.bill = 3; s.S.runs = 20; s.S.hired = true; s.S.cash = 1e6; s.S.freeTix = tix;
            foreach (string key in new[] { "dlg:bay", "dlg:shop", "dlg:stock", "dlg:fuel", "dlg:gate", "tour:done" }) s.M.flags.Add(key);
            g.hud.lobby = false; g.hud.settingsOpen = false; g.hud.newsOpen = false; g.hud.loanOpen = false;
            foreach (string field in new[] { "tutId", "dlgId" }) typeof(SweepHud).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(g.hud, null);
            g.hud.GoFlow(2); g.hud.lottoOpen = true;
        }
        static void Shot(string n) { ScreenCapture.CaptureScreenshot(Path.Combine(Output, n + ".png")); }
        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
            var g = UnityEngine.Object.FindFirstObjectByType<SweepGame>(); if (g == null || g.hud == null) return;
            try
            {
                double wait = 1.5;
                var hud = g.hud; var t = typeof(SweepHud);
                switch (step)
                {
                    case 0: Prepare(g, 6); break;
                    case 1: Shot("01-free-6"); wait = 0.5; break;                                                     // 공짜 표 전부 · 6장 단추
                    case 2: t.GetMethod("ScratchAll", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(hud, null); wait = 0.6; break;
                    case 3: Shot("02-all-banner"); wait = 3.5; break;
                    case 4: Shot("03-all-result"); wait = 0.5; break;
                    case 5: Prepare(g, 2); t.GetField("scBackT", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(hud, Time.unscaledTime); wait = 0.35; break;   // 돌려받기 연출만 (꽝은 운이라 시간만 맞춤)
                    case 6: Shot("04-ticket-back"); wait = 0.4; break;
                    case 7: Shot("05-ticket-back-plus"); wait = 0.3; break;
                    default:
                        File.WriteAllText(Path.Combine(Output, "complete.txt"), "Lotto capture done. Save disabled.");
                        SessionState.SetBool(Active, false); EditorApplication.update -= Tick; EditorApplication.Exit(0); return;
                }
                step++; next = EditorApplication.timeSinceStartup + wait;
            }
            catch (Exception ex) { File.WriteAllText(Path.Combine(Output, "failure.txt"), ex.ToString()); SessionState.SetBool(Active, false); EditorApplication.update -= Tick; EditorApplication.Exit(1); }
        }
    }
}
#endif
