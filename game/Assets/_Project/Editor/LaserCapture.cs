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
    // 🔫 11-15 충전 레이저 촬영 — 충전 중 · 빔 터짐 · 빔 끝무렵 (처음 단계 · 전용 칸 산 단계). Builds/laser-1115/<LZCAP_OUT 또는 after>
    //    배치 모드: Unity.exe -batchmode -projectPath game -executeMethod SalvageRun.EditorTools.LaserCapture.Run (끝나면 Exit)
    //    저장은 SweepGame.NoSave 로 막고 PlayerPrefs 를 떠 두었다가 되돌린다 (OrbCapture 와 같은 백업 키)
    [InitializeOnLoad]
    public static class LaserCapture
    {
        const string Active = "salvage.laser.capture", NoSaveKey = "salvage.nosave", BackupKey = "salvage.map.backup.", SizeKey = "salvage.map.gamesize";
        static readonly string[] Keys = { "sweep.state", "sweep.meta", "sweep.state.good", "sweep.meta.good", "sweep.state.broken", "sweep.meta.broken", "orbit.lastTile", "orbit.auto" };
        static int step; static double next;
        const float Slow = 0.1f;   // 슬로모션 — 게임 0.1초 = 실제 1초
        static string Output
        {
            get { var sub = Environment.GetEnvironmentVariable("LZCAP_OUT"); if (string.IsNullOrEmpty(sub)) sub = "after"; return Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/laser-1115/" + sub)); }
        }

        static LaserCapture()
        {
            if (SessionState.GetBool(Active, false)) EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnMode;
        }

        [MenuItem("Tools/Salvage/충전 레이저 촬영 (저장 안 건드림)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[레이저 촬영] Play 중에는 시작하지 않음"); return; }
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
            Debug.Log("[레이저 촬영] 저장 되돌림 · 결과 " + Output);
        }

        static void Shot(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(Output, name + ".png")); }

        /// <summary>tier 1 = 형태만 · 2 = 전용 둘째 칸까지</summary>
        static void Setup(SweepGame g, int tier, int rad)
        {
            Loc.SetLang(false);
            var s = new SweepSim(null, null, 113); g.sim = s;
            int rank = 3; for (int i = 0; i <= rank; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.orbit = SweepSim.OrbitOrder[rank];
            s.S.bill = 3; s.S.billDue = 9; s.S.runs = 12; s.S.hired = true; s.S.cash = 1e6;
            void L(string id, int v) { int at = SweepSim.NodeAt(id); if (at >= 0) s.S.lv[at] = Math.Min(SweepSim.Nodes[at].max, v); }
            L("w_hub", 1); L("t_main", 1); L("f_laser", 1); L("c_pow", 1); L("c_rad", rad); L("o_wide", 4);
            if (tier >= 2) { L("fl_a", 1); L("fl_b", 1); }
            foreach (string key in new[] { "dlg:bay", "dlg:shop", "dlg:stock", "dlg:fuel", "dlg:gate", "tour:done", "g:yoon0", "dlg:pro1", "dlg:pro2", "dlg:voy1", "dlg:voy2", "dlg:voy3", "dlg:news", "dlg:tour1" }) s.M.flags.Add(key);
            s.Preview();
            var h = g.hud; h.DlgReset();
            h.lobby = false; h.settingsOpen = false; h.newsOpen = false; h.loanOpen = false; h.lottoOpen = false;
            foreach (string field in new[] { "tutId", "dlgId" }) { var fi = typeof(SweepHud).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic); if (fi != null) fi.SetValue(h, null); }
            h.GoFlow(2);
        }
        static void Hold(SweepSim s) { if (s.R != null) { s.R.fuel = s.R.max = 999; } }
        static void Aim(SweepSim s) { SweepGame.TestAim = true; SweepGame.TestHold = true; SweepGame.TestNoFire = false; SweepGame.TestPx = new Vector2((float)(SweepSim.EX - 120 * s.RadK), (float)(SweepSim.EY - 40 * s.RadK)); }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
            var g = UnityEngine.Object.FindFirstObjectByType<SweepGame>(); if (g == null || g.hud == null) return;
            try
            {
                double wait = 0.5; var s = g.sim;
                switch (step)
                {
                    case 0: Setup(g, 1, 0); wait = 1.2; break;
                    case 1: g.hud.Go(); g.autoMode = false; SweepGame.TestAim = true; SweepGame.TestNoFire = true; SweepGame.TestPx = new Vector2(480, 200); wait = 3.0; break;
                    case 2: Hold(s); s.R.lzCharge = 0; s.R.lzBeam = 0; Aim(s); Time.timeScale = Slow; wait = SweepSim.LzChargeT * 0.6 / Slow; break;
                    case 3: Shot("01-charge"); wait = (SweepSim.LzChargeT * 0.4 + 0.08) / Slow; break;   // 충전 60% → 빔이 막 터진 때
                    case 4: Shot("02-beam"); wait = SweepSim.LzBeamT * 0.6 / Slow; break;
                    case 5: Shot("03-beam-late"); Time.timeScale = 1; wait = 1.0; break;
                    case 6: Hold(s); SweepGame.TestNoFire = true; Setup(g, 2, 4); wait = 1.2; break;
                    case 7: g.hud.Go(); wait = 3.0; break;
                    case 8: Hold(s); s.R.lzCharge = 0; s.R.lzBeam = 0; Aim(s); Time.timeScale = Slow; wait = (SweepSim.LzChargeT + 0.08) / Slow; break;
                    case 9: Shot("04-beam-upgraded"); Time.timeScale = 1; wait = 0.8; break;
                    default:
                        File.WriteAllText(Path.Combine(Output, "laser-capture.txt"), "LzHalfW " + s.LzHalfW.ToString("0.0") + " charge " + SweepSim.LzChargeT + " beam " + SweepSim.LzBeamT + " ortho " + g.OrthoBase.ToString("0.00") + "\nSave disabled (SweepGame.NoSave) · PlayerPrefs restored on exit.\n");
                        Finish(0); return;
                }
                step++; next = EditorApplication.timeSinceStartup + wait;
            }
            catch (Exception ex) { File.WriteAllText(Path.Combine(Output, "failure.txt"), ex.ToString()); Finish(1); }
        }
        static void Finish(int code)
        {
            SweepGame.TestAim = false; SweepGame.TestHold = false; SweepGame.TestNoFire = false; Time.timeScale = 1;
            SessionState.SetBool(Active, false); EditorApplication.update -= Tick;
            if (Application.isBatchMode) { Restore(); EditorApplication.Exit(code); return; }
            EditorApplication.ExitPlaymode();
        }
    }
}
#endif
