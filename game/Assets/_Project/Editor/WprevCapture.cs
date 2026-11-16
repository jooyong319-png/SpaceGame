#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.EditorTools
{
    // 🎬 11-15 스킬 미리보기 시트 촬영 — 정비고 칸 위 18장 그림(Resources/wprev)의 원본 프레임. Builds/wprev-1115/<장면>/NN.png (+ scenes.txt: 장면 · 가운데 · 화면 크기)
    //    HUD · CRT 줄 · 팝업 숫자를 끄고 장면만 찍는다. 자르기 · 이어 붙이기는 tools/wprev_sheet.py (효과 가운데로 확대)
    //    배치 모드: Unity.exe -batchmode -projectPath game -executeMethod SalvageRun.EditorTools.WprevCapture.Run (끝나면 Exit) · WPREV_ONLY=장면,장면 으로 일부만
    //    저장은 SweepGame.NoSave 로 막고 PlayerPrefs 를 떠 두었다가 되돌린다 (ManualCapture 와 같은 백업 키)
    [InitializeOnLoad]
    public static class WprevCapture
    {
        const string Active = "salvage.wprev.capture", NoSaveKey = "salvage.nosave", BackupKey = "salvage.map.backup.", SizeKey = "salvage.map.gamesize";
        static readonly string[] Keys = { "sweep.state", "sweep.meta", "sweep.state.good", "sweep.meta.good", "sweep.state.broken", "sweep.meta.broken", "orbit.lastTile", "orbit.auto" };
        static readonly string[] Ids = { "w_orb", "w_whip", "w_vac", "w_mine", "w_holo", "w_mag", "w_rail", "f_harpoon", "f_tesla", "f_missile", "f_frost", "f_clus", "f_laser", "b_n", "k_after", "o_mega" };
        const float Slow = 0.2f; const int Frames = 18;   // 슬로모션 — 게임 1초 = 실제 5초 · 12장/초로 재생될 장면을 1/12초 간격으로
        static bool pre; static int scene, phase, f; static double next; static Vector2 spot; static string[] only;
        static readonly StringBuilder log = new StringBuilder();
        static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/wprev-1115"));

        static WprevCapture()
        {
            if (SessionState.GetBool(Active, false)) EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnMode;
        }

        [MenuItem("Tools/Salvage/스킬 미리보기 촬영 (저장 안 건드림)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[스킬 미리보기 촬영] Play 중에는 시작하지 않음"); return; }
            Directory.CreateDirectory(Output);
            foreach (var k in Keys)
            {
                SessionState.SetBool(BackupKey + k + ".has", PlayerPrefs.HasKey(k));
                SessionState.SetString(BackupKey + k, PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k, "") : "");
                if (k == "orbit.lastTile" || k == "orbit.auto") SessionState.SetInt(BackupKey + k + ".i", PlayerPrefs.GetInt(k, 0));
            }
            var o = Environment.GetEnvironmentVariable("WPREV_ONLY"); only = string.IsNullOrEmpty(o) ? null : o.Split(',');
            SessionState.SetBool(NoSaveKey, true); SessionState.SetBool(Active, true);
            SessionState.SetInt(SizeKey, AspectTour.SetSize(1280, 720));
            scene = 0; phase = 0; f = 0; next = 0; log.Length = 0;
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
            Debug.Log("[스킬 미리보기 촬영] 저장 되돌림 · 결과 " + Output);
        }

        static bool Wanted(string id) { if (only == null) return true; foreach (var s in only) if (s == id) return true; return false; }

        static void Setup(SweepGame g, string id, int wide)
        {
            Loc.SetLang(false);
            var s = new SweepSim(null, null, 113); g.sim = s;
            int rank = 3; for (int i = 0; i <= rank; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.orbit = SweepSim.OrbitOrder[rank];
            s.S.bill = 3; s.S.billDue = 9; s.S.runs = 12; s.S.hired = true; s.S.cash = 1e6;
            void L(string nid, int v) { int at = SweepSim.NodeAt(nid); if (at >= 0) s.S.lv[at] = Math.Min(SweepSim.Nodes[at].max, v); }
            L("w_hub", 1); L("c_rad", 2); L("c_pow", 2); L("o_wide", wide);
            if (id.StartsWith("w_") || id.StartsWith("f_")) L(id, 3);
            if (id == "b_n" || id == "k_after") L("b_n", 1);
            if (id == "k_after") L("k_after", 1);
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
        static void Hold(SweepSim s) { if (s.R != null) { s.R.fuel = s.R.max = 999; } }

        /// <summary>쏘는 장 번호 — 12장/초 재생에서 빈 구간이 없게 여러 번 (11-16 미리보기 2차)</summary>
        /// <summary>안 찍고 먼저 흘려 보내는 장 수 — 나오기까지 걸리는 앞 구간 (홀로 0.7초 · 궤도 포격 낙하)</summary>
        static int Lead(string id) { return id == "w_holo" ? 8 : id == "w_orb" ? 12 : 0; }
        static bool FireAt(string id, int fr)
        {
            switch (id)
            {
                case "w_orb": return fr == 3;   // 낙하까지 14장 걸림 — 앞 구간에서 먼저 두 발(아래 Tick)
                case "w_vac": return fr % 2 == 0;
                case "w_holo": return fr == 1 || fr == 7 || fr == 13;
                case "f_laser": return fr == 0 || fr == 4 || fr == 8 || fr == 12;
                case "f_tesla": return fr == 1 || fr == 6 || fr == 11;
                case "f_frost": return fr == 1 || fr == 5 || fr == 9 || fr == 13;
                case "f_harpoon": return fr == 1 || fr == 7 || fr == 13;
            }
            return fr == 1 || fr == 9;
        }
        /// <summary>f 번째 장 직전 — 무기를 쏘는 때</summary>
        static void Act(SweepGame g, SweepSim s, string id, int fr)
        {
            Hold(s);
            if (id.StartsWith("w_")) { if (FireAt(id, fr) && !(id == "w_holo" && fr == 1)) s.DebugFireW(Array.IndexOf(SweepSim.WeaponNode, id)); return; }
            if (id.StartsWith("f_")) { if (FireAt(id, fr)) s.DebugStrike(spot.x, spot.y); return; }
            if (id == "b_n" || id == "k_after")
            {
                if (fr == 0) { SweepGame.TestHold = true; s.DebugHole(spot.x, spot.y); }
                if (id == "k_after" && fr == 5) s.R.holdT = 99;   // 붕괴 — 다음 틱에 터지고 0.4초 뒤 큰 고리(여파)
                if (fr == 12 && id == "b_n") SweepGame.TestHold = false;
            }
        }
        /// <summary>잔해가 적은 어두운 자리 — 효과가 배경에 안 묻히게 (셋 중 둘을 치운다)</summary>
        static void Thin(SweepSim s, string id)
        {
            if (id != "f_tesla" && id != "f_harpoon" && id != "f_frost" && id != "w_holo" && id != "o_mega") return;
            int m = id == "o_mega" ? 4 : id == "f_frost" ? 6 : 3, n = 0; foreach (var j in s.R.junk) { if (j.sig != 0) continue; if (n++ % m != 0) j.dead = true; }
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
            var g = UnityEngine.Object.FindFirstObjectByType<SweepGame>(); if (g == null || g.hud == null) return;
            try
            {
                while (scene < Ids.Length && !Wanted(Ids[scene])) scene++;
                if (scene >= Ids.Length)
                {
                    File.WriteAllText(Path.Combine(Output, "scenes.txt"), log.ToString());
                    Finish(0); return;
                }
                string id = Ids[scene]; double wait = 0.5; var s = g.sim;
                switch (phase)
                {
                    case 0: g.hud.enabled = true; ScreenOverlay.Off = false; Setup(g, id, id == "o_mega" ? 1 : 3); wait = 1.2; phase = 1; break;
                    case 1:
                        g.hud.Go(); g.autoMode = false; SweepGame.TestAim = true; SweepGame.TestHold = false; SweepGame.TestNoFire = true; SweepGame.TestPx = new Vector2(480, 200);
                        wait = 3.5; phase = 2; break;
                    case 2:
                    {
                        if (false && id == "w_holo" && !pre) { pre = true; Thin(s, id); Hold(s); spot = Cluster(s); SweepGame.TestPx = spot; s.DebugFireW(5); wait = 0.8; break; }   // 홀로 포대는 나오기까지 0.7초 — 미리 쏴 두고 시작
                        if (!pre) Thin(s, id);
                        Hold(s); spot = Cluster(s); SweepGame.TestPx = spot;
                        var sc = g.cam.WorldToScreenPoint(g.PxToWorld(spot.x, spot.y));
                        log.AppendLine(id + " " + (int)sc.x + " " + (Screen.height - (int)sc.y) + " " + Screen.width + " " + Screen.height);
                        Directory.CreateDirectory(Path.Combine(Output, id));
                        if (id == "o_mega") { Setup(g, id, 20); wait = 1.2; phase = 4; break; }   // 좁은 판에서 나가 넓은 판으로 새로 출동 — 첫 출동 확장 연출이 돈다
                        ScreenOverlay.Off = true; g.hud.enabled = false; Time.timeScale = Slow; f = -Lead(id); phase = 3; wait = 0.3; break;
                    }
                    case 4:
                        g.hud.Go(); g.autoMode = false; SweepGame.TestAim = true; SweepGame.TestNoFire = true;
                        Thin(g.sim, id);
                        ScreenOverlay.Off = true; g.hud.enabled = false; Time.timeScale = Slow; f = 0; phase = 3; wait = 0.1; break;
                    case 3:
                    {
                        if (f < 0) { Hold(s); if (f == -Lead(id) || id == "w_orb" && f == -5) s.DebugFireW(id == "w_holo" ? 5 : 1); f++; wait = (id == "o_mega" ? 1.0 / 20 : 1.0 / 12) / Slow; break; }   // 안 찍고 먼저 흘려 보낸다 — 홀로 포대 0.7초 · 궤도 포격 낙하 1.1초 (맵 넓어짐은 변화가 앞 1초에 끝나 20장/초 간격)
                        Act(g, s, id, f);
                        ScreenCapture.CaptureScreenshot(Path.Combine(Output, id, f.ToString("00") + ".png"));
                        f++; wait = (id == "o_mega" ? 1.0 / 20 : 1.0 / 12) / Slow;   // 맵 넓어짐은 변화가 앞 1초에 끝나 20장/초 간격으로 그 구간만
                        if (f >= Frames) { Time.timeScale = 1; SweepGame.TestHold = false; phase = 0; scene++; pre = false; wait = 0.8; }
                        break;
                    }
                }
                next = EditorApplication.timeSinceStartup + wait;
            }
            catch (Exception ex) { File.WriteAllText(Path.Combine(Output, "failure.txt"), ex.ToString()); Finish(1); }
        }
        static void Finish(int code)
        {
            SweepGame.TestAim = false; SweepGame.TestHold = false; SweepGame.TestNoFire = false; Time.timeScale = 1; ScreenOverlay.Off = false;
            SessionState.SetBool(Active, false); EditorApplication.update -= Tick;
            if (Application.isBatchMode) { Restore(); EditorApplication.Exit(code); return; }
            EditorApplication.ExitPlaymode();
        }
    }
}
#endif
