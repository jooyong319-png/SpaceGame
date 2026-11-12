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
    // 🚀 11-13 항해 연출 촬영 — 배치 모드용 (SALVAGE_UI_QA=1 · 저장 안 함). 지구 관문을 깨고 0.6초 이동 · 도착 띠 · 항로 띠를 느린 화면으로 찍는다
    //    "Unity.exe -batchmode -projectPath game -executeMethod SalvageRun.EditorTools.VoyageCapture.Run -logFile ..." (에디터가 열려 있으면 못 씀)
    [InitializeOnLoad]
    public static class VoyageCapture
    {
        const string Active = "salvage.voyage.capture";
        static int step; static double next; static int shot;
        static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/voyage-1113"));
        static VoyageCapture() { if (SessionState.GetBool(Active, false)) EditorApplication.update += Tick; }
        public static void Run()
        {
            if (!SweepGame.IsUiAudit) throw new Exception("Set SALVAGE_UI_QA=1 for isolated, non-saving capture");
            Directory.CreateDirectory(Output); SessionState.SetBool(Active, true);
            step = 0; next = 0; shot = 0; EditorApplication.update -= Tick; EditorApplication.update += Tick;
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            AspectTour.SetSize(1280, 720);
            EditorApplication.EnterPlaymode();
        }
        static void Shot(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(Output, (shot++).ToString("00") + "-" + name + ".png")); }
        static void Prepare(SweepGame g)
        {
            Loc.SetLang(false); g.sim = new SweepSim(null, null, 101);
            var s = g.sim; for (int i = 0; i <= 3; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.bill = 4; s.S.billDue = 9; s.S.runs = 12; s.S.hired = true; s.S.cash = 1e6;
            foreach (string key in new[] { "dlg:bay", "dlg:shop", "dlg:stock", "dlg:fuel", "dlg:gate", "tour:done", "g:yoon0", "dlg:pro1", "dlg:pro2" }) s.M.flags.Add(key);
            g.hud.lobby = false; g.hud.settingsOpen = false; g.hud.newsOpen = false; g.hud.loanOpen = false; g.hud.lottoOpen = false;
            foreach (string field in new[] { "tutId", "dlgId" }) typeof(SweepHud).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(g.hud, null);
            g.hud.GoFlow(2);
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
            var g = UnityEngine.Object.FindFirstObjectByType<SweepGame>(); if (g == null || g.hud == null) return;
            try
            {
                double wait = 0.5;
                switch (step)
                {
                    case 0: Prepare(g); wait = 1.5; break;
                    case 1: g.hud.Go(); wait = 2.5; break;                                   // 출발 줌이 끝날 때까지
                    case 2: Shot("earth"); wait = 0.3; break;
                    case 3: Time.timeScale = 0.12f; g.sim.DebugBreakGate(); wait = 0.25; break;   // 지구 관문 깨기 · 느린 화면
                    default:
                        if (step < 16) { Shot("leg" + (step - 4)); wait = 0.45; break; }   // 이동 0.6초(게임 시간) ≈ 5초(실시간) · 도착 띠까지
                        if (step == 16) { Time.timeScale = 1; wait = 1.2; break; }
                        if (step == 17) { Shot("moon"); wait = 0.3; break; }
                        File.WriteAllText(Path.Combine(Output, "complete.txt"), "Voyage capture done. rank=" + g.sim.Rank + " frontier=" + g.sim.Frontier + " Save disabled.");
                        SessionState.SetBool(Active, false); EditorApplication.update -= Tick; Time.timeScale = 1; EditorApplication.Exit(0); return;
                }
                step++; next = EditorApplication.timeSinceStartup + wait;
            }
            catch (Exception ex) { File.WriteAllText(Path.Combine(Output, "failure.txt"), ex.ToString()); SessionState.SetBool(Active, false); EditorApplication.update -= Tick; Time.timeScale = 1; EditorApplication.Exit(1); }
        }
    }
}
#endif
