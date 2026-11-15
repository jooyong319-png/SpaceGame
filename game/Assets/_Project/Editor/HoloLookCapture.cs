#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.EditorTools
{
    // 🛰 11-15 홀로 포대 외형 촬영 — 등장 · 사격 · 사라짐 · 큰 맵. Builds/holo-look-1115/<HOLOLOOK_OUT 또는 after>
    //    배치 모드: Unity.exe -batchmode -projectPath game -executeMethod SalvageRun.EditorTools.HoloLookCapture.Run (끝나면 Exit)
    //    저장은 SweepGame.NoSave 로 막고 PlayerPrefs 를 떠 두었다가 되돌린다 (HoloCapture 와 같은 백업 키)
    [InitializeOnLoad]
    public static class HoloLookCapture
    {
        const string Active = "salvage.hololook.capture", NoSaveKey = "salvage.nosave", BackupKey = "salvage.map.backup.", SizeKey = "salvage.map.gamesize";
        static readonly string[] Keys = { "sweep.state", "sweep.meta", "sweep.state.good", "sweep.meta.good", "sweep.state.broken", "sweep.meta.broken", "orbit.lastTile", "orbit.auto" };
        static int step; static double next; static Vector2 spot; static string log = "";
        const float Slow = 0.1f;   // 슬로모션 — 게임 0.1초 = 실제 1초
        static string Output
        {
            get { var sub = Environment.GetEnvironmentVariable("HOLOLOOK_OUT"); if (string.IsNullOrEmpty(sub)) sub = "after"; return Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/holo-look-1115/" + sub)); }
        }

        static HoloLookCapture()
        {
            if (SessionState.GetBool(Active, false)) EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnMode;
        }

        [MenuItem("Tools/Salvage/홀로 포대 외형 촬영 (저장 안 건드림)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[홀로 외형 촬영] Play 중에는 시작하지 않음"); return; }
            Directory.CreateDirectory(Output);
            foreach (var k in Keys)
            {
                SessionState.SetBool(BackupKey + k + ".has", PlayerPrefs.HasKey(k));
                SessionState.SetString(BackupKey + k, PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k, "") : "");
                if (k == "orbit.lastTile" || k == "orbit.auto") SessionState.SetInt(BackupKey + k + ".i", PlayerPrefs.GetInt(k, 0));
            }
            SessionState.SetBool(NoSaveKey, true); SessionState.SetBool(Active, true);
            SessionState.SetInt(SizeKey, AspectTour.SetSize(1280, 720));
            step = 0; next = 0; log = "";
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void OnMode(PlayModeStateChange m)
        {
            if (m != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(NoSaveKey, false)) return;
            Restore();
        }
        static void Restore()
        {
            foreach (var k in Keys)
            {
                bool has = SessionState.GetBool(BackupKey + k + ".has", false);
                if (!has) { PlayerPrefs.DeleteKey(k); continue; }
                if (k == "orbit.lastTile" || k == "orbit.auto") PlayerPrefs.SetInt(k, SessionState.GetInt(BackupKey + k + ".i", 0));
                else PlayerPrefs.SetString(k, SessionState.GetString(BackupKey + k, ""));
            }
            PlayerPrefs.Save();
            SessionState.SetBool(NoSaveKey, false);
            int old = SessionState.GetInt(SizeKey, -1); if (old >= 0) AspectTour.SetSize(1280, 720, old);
            Debug.Log("[홀로 외형 촬영] 저장 되돌림 · 결과 " + Output);
        }

        static void Shot(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(Output, name + ".png")); }

        static void Setup(SweepGame g, int wide)
        {
            Loc.SetLang(false);
            var s = new SweepSim(null, null, 113); g.sim = s;
            int rank = 3; for (int i = 0; i <= rank; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.orbit = SweepSim.OrbitOrder[rank];
            s.S.bill = 3; s.S.billDue = 9; s.S.runs = 12; s.S.hired = true; s.S.cash = 1e6;
            void L(string id, int v) { int at = SweepSim.NodeAt(id); if (at >= 0) s.S.lv[at] = Math.Min(SweepSim.Nodes[at].max, v); }
            L("w_hub", 1); L("w_holo", 1); L("c_rad", 2); L("c_pow", 1); L("o_wide", wide);
            foreach (string key in new[] { "dlg:bay", "dlg:shop", "dlg:stock", "dlg:fuel", "dlg:gate", "tour:done", "g:yoon0", "dlg:pro1", "dlg:pro2", "dlg:voy1", "dlg:voy2", "dlg:voy3", "dlg:news", "dlg:tour1" }) s.M.flags.Add(key);
            s.Preview();
            var h = g.hud; h.DlgReset();
            h.lobby = false; h.settingsOpen = false; h.newsOpen = false; h.loanOpen = false; h.lottoOpen = false;
            foreach (string field in new[] { "tutId", "dlgId" }) { var fi = typeof(SweepHud).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic); if (fi != null) fi.SetValue(h, null); }
            h.GoFlow(2);
        }
        static Vector2 Cluster(SweepSim s)
        {
            double r2 = 90 * 90 * s.RadK * s.RadK, bx = SweepSim.EX, by = SweepSim.EY; int bn = -1;
            foreach (var a in s.R.junk)
            {
                if (a.dead || a.sig != 0) continue; int n = 0; bool nearGate = false;
                foreach (var b in s.R.junk) { if (b.dead) continue; double dd = (a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y); if (dd < r2) n++; if (b.sig != 0 && dd < r2 * 4) nearGate = true; }
                if (nearGate) continue;   // 관문 · 생성기와 겹치지 않는 덩어리 (포대가 잘 보이게)
                if (n > bn) { bn = n; bx = a.x; by = a.y; }
            }
            return new Vector2((float)bx, (float)by);
        }
        /// <summary>잔해 덩어리 양옆에 포대 2대 — 실제 HoloSpawn 처럼 덩어리에서 조금 떨어져 선다</summary>
        static void Place(SweepSim s)
        {
            spot = Cluster(s); SweepGame.TestPx = spot; s.R.holos.Clear();
            double k = Math.Max(1, s.RadK);
            s.R.holos.Add(new Holo { x = spot.x - 70 * k, y = spot.y - 30 * k, t = 30, next = 0.12, mul = 1, tx = spot.x, ty = spot.y });
            s.R.holos.Add(new Holo { x = spot.x + 75 * k, y = spot.y + 25 * k, t = 30, next = 0.2, mul = 1, tx = spot.x, ty = spot.y });
            log += "spot " + spot + " RadK " + s.RadK.ToString("0.00") + "\n";
        }
        static void Hold(SweepSim s) { if (s.R != null) { s.R.fuel = s.R.max = 999; } }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
            var g = UnityEngine.Object.FindFirstObjectByType<SweepGame>(); if (g == null || g.hud == null) return;
            try
            {
                double wait = 0.5; var s = g.sim;
                switch (step)
                {
                    case 0: Setup(g, 4); wait = 1.2; break;
                    case 1: g.hud.Go(); g.autoMode = false; SweepGame.TestAim = true; SweepGame.TestNoFire = true; SweepGame.TestPx = new Vector2(480, 200); wait = 3.0; break;
                    case 2: Hold(s); Place(s); Time.timeScale = Slow; wait = 0.07 / Slow; break;
                    case 3: Shot("01-appear"); wait = 0.35 / Slow; break;      // 게임 0.07초 — 투사되며 켜짐
                    case 4: Shot("02-stand"); wait = 0.3 / Slow; break;        // 게임 0.42초 — 서서 쏘는 중
                    case 5: Shot("03-fire-a"); wait = 0.06 / Slow; break;
                    case 6: Shot("03-fire-b"); wait = 0.06 / Slow; break;
                    case 7: Shot("03-fire-c"); foreach (var h in s.R.holos) h.t = 0.01; wait = 0.05 / Slow; break;   // 다음 틱에 사라진다
                    case 8: Shot("04-vanish-a"); wait = 0.1 / Slow; break;
                    case 9: Shot("04-vanish-b"); Time.timeScale = 1; wait = 0.5; break;
                    case 10: Hold(s); Setup(g, 20); wait = 1.2; break;
                    case 11: g.hud.Go(); wait = 3.5; break;
                    case 12: Hold(s); Place(s); Time.timeScale = Slow; wait = 0.6 / Slow; break;
                    case 13: Shot("05-bigmap"); Time.timeScale = 1; wait = 0.8; break;
                    default:
                        File.WriteAllText(Path.Combine(Output, "hololook-capture.txt"), log + "ortho " + g.OrthoBase.ToString("0.00") + " JunkVis " + g.JunkVis.ToString("0.00") + "\nSave disabled (SweepGame.NoSave) · PlayerPrefs restored on exit.\n");
                        Finish(0); return;
                }
                step++; next = EditorApplication.timeSinceStartup + wait;
            }
            catch (Exception ex) { File.WriteAllText(Path.Combine(Output, "failure.txt"), ex.ToString()); Finish(1); }
        }
        static void Finish(int code)
        {
            SweepGame.TestAim = false; SweepGame.TestNoFire = false; Time.timeScale = 1;
            SessionState.SetBool(Active, false); EditorApplication.update -= Tick;
            if (Application.isBatchMode) { Restore(); EditorApplication.Exit(code); return; }
            EditorApplication.ExitPlaymode();
        }
    }
}
#endif
