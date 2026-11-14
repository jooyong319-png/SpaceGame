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
    // ☄ 11-15 궤도 포격 이펙트 촬영 — 여러 발 예고 · 낙하 · 착탄 · 큰 맵. Builds/orbfx-1115/<ORBCAP_OUT 또는 after>
    //    배치 모드: Unity.exe -batchmode -projectPath game -executeMethod SalvageRun.EditorTools.OrbCapture.Run (끝나면 Exit)
    //    저장은 SweepGame.NoSave 로 막고 PlayerPrefs 를 떠 두었다가 되돌린다 (ManualCapture 와 같은 백업 키)
    [InitializeOnLoad]
    public static class OrbCapture
    {
        const string Active = "salvage.orb.capture", NoSaveKey = "salvage.nosave", BackupKey = "salvage.map.backup.", SizeKey = "salvage.map.gamesize";
        static readonly string[] Keys = { "sweep.state", "sweep.meta", "sweep.state.good", "sweep.meta.good", "sweep.state.broken", "sweep.meta.broken", "orbit.lastTile", "orbit.auto" };
        static int step; static double next; static Vector2 spot;
        const float Slow = 0.1f;   // 슬로모션 — 게임 0.1초 = 실제 1초
        static string Output
        {
            get { var sub = Environment.GetEnvironmentVariable("ORBCAP_OUT"); if (string.IsNullOrEmpty(sub)) sub = "after"; return Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/orbfx-1115/" + sub)); }
        }

        static OrbCapture()
        {
            if (SessionState.GetBool(Active, false)) EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnMode;
        }

        [MenuItem("Tools/Salvage/궤도 포격 촬영 (저장 안 건드림)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[궤도 포격 촬영] Play 중에는 시작하지 않음"); return; }
            Directory.CreateDirectory(Output);
            foreach (var k in Keys)
            {
                SessionState.SetBool(BackupKey + k + ".has", PlayerPrefs.HasKey(k));
                SessionState.SetString(BackupKey + k, PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k, "") : "");
                if (k == "orbit.lastTile" || k == "orbit.auto") SessionState.SetInt(BackupKey + k + ".i", PlayerPrefs.GetInt(k, 0));
            }
            SessionState.SetBool(NoSaveKey, true); SessionState.SetBool(Active, true);
            SessionState.SetInt(SizeKey, AspectTour.SetSize(1280, 720));
            step = 0; next = 0;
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
            Debug.Log("[궤도 포격 촬영] 저장 되돌림 · 결과 " + Output);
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
            L("w_hub", 1); L("c_rad", 2); L("c_pow", 1); L("o_wide", wide);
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
                if (a.dead || a.sig != 0) continue; int n = 0;
                foreach (var b in s.R.junk) if (!b.dead && (a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y) < r2) n++;
                if (n > bn) { bn = n; bx = a.x; by = a.y; }
            }
            return new Vector2((float)bx, (float)by);
        }
        /// <summary>한 일제 사격 — 실제 무기처럼 큰 한 발 + 작은 넷 (We orb 3 단계 모양) · 늦게 오는 한 발</summary>
        static void Volley(SweepGame g, SweepSim s, float spread)
        {
            double R = s.OrbR, x = spot.x, y = spot.y, d = SweepSim.OrbDelay;
            g.TestOrbDrop(x, y, R, d);
            for (int k = 0; k < 4; k++) { double a = k * Math.PI / 2 + 0.25; g.TestOrbDrop(x + Math.Cos(a) * R * 1.3, y + Math.Sin(a) * R * 1.3 * SweepSim.Tilt, R * 0.5, d + 0.12 + k * 0.05 * spread); }
            g.TestOrbDrop(x - 60 * s.RadK, y + 30 * s.RadK, R * 0.8, d + 0.25 * spread);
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
                    case 2: Hold(s); spot = new Vector2((float)(SweepSim.EX - 150 * s.RadK), (float)(SweepSim.EY + 70 * s.RadK)); Volley(g, s, 0); Time.timeScale = Slow; wait = 0.25 / Slow; break;   // 게임 0.25초 — 과녁 예고
                    case 3: Shot("01-lock"); wait = 0.24 / Slow; break;
                    case 4: Shot("02-fall"); wait = 0.12 / Slow; break;   // 게임 0.49초 — 낙하
                    case 5: Shot("03-impact"); wait = 0.05 / Slow; break; // 게임 0.61초 — 큰 한 발 착탄 · 작은 넷은 떨어지는 중
                    case 6: Shot("04-after"); Time.timeScale = 1; wait = 1.5; break;   // 게임 0.66초 — 잔상
                    case 7: Hold(s); Setup(g, 20); wait = 1.2; break;
                    case 8: g.hud.Go(); wait = 3.5; break;
                    case 9: Hold(s); spot = new Vector2((float)(SweepSim.EX - 150 * s.RadK), (float)(SweepSim.EY + 70 * s.RadK)); Volley(g, s, 1); Time.timeScale = Slow; wait = 0.62 / Slow; break;
                    case 10: Shot("05-bigmap"); Time.timeScale = 1; wait = 0.8; break;
                    default:
                        File.WriteAllText(Path.Combine(Output, "orb-capture.txt"), "OrbR " + s.OrbR.ToString("0.0") + " RadK " + s.RadK.ToString("0.00") + " ortho " + g.OrthoBase.ToString("0.00") + "\nSave disabled (SweepGame.NoSave) · PlayerPrefs restored on exit.\n");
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
