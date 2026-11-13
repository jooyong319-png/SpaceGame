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
    // 🖱 11-13 손 조작 촬영 — ① 전탄 준비 커서 원 · ② 착탄 순간 · ③ 표식 붙은 잔해와 드론 몰림. Builds/manual-1113
    //    열려 있는 에디터에서: 메뉴 「Tools/Salvage/손 조작 촬영」 (또는 ManualCapture.Run()). Play 에 들어가 찍고 저절로 나온다.
    //    사장님 저장은 안 건드린다 — SweepGame.NoSave 로 저장을 막고, 들어가기 전에 PlayerPrefs 저장 키를 떠 두었다가 나온 뒤 되돌린다 (MapCapture 와 같은 방식).
    //    배치 모드: Unity.exe -batchmode -projectPath game -executeMethod SalvageRun.EditorTools.ManualCapture.Run (끝나면 Exit)
    [InitializeOnLoad]
    public static class ManualCapture
    {
        const string Active = "salvage.manual.capture", NoSaveKey = "salvage.nosave", BackupKey = "salvage.map.backup.", SizeKey = "salvage.map.gamesize";   // 💾 백업 키는 MapCapture 와 같은 것 — 두 촬영기의 되돌리기가 둘 다 불려도 같은 저장으로 되돌린다
        static readonly string[] Keys = { "sweep.state", "sweep.meta", "sweep.state.good", "sweep.meta.good", "sweep.state.broken", "sweep.meta.broken", "orbit.lastTile", "orbit.auto" };
        static int step; static double next; static Vector2 spot;
        static readonly System.Text.StringBuilder log = new System.Text.StringBuilder();
        static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/manual-1113"));

        static ManualCapture()
        {
            if (SessionState.GetBool(Active, false)) EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnMode;
        }

        [MenuItem("Tools/Salvage/손 조작 촬영 (저장 안 건드림)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[손 조작 촬영] Play 중에는 시작하지 않음"); return; }
            Directory.CreateDirectory(Output);
            foreach (var k in Keys)
            {   // 💾 사장님 저장 떠 두기 — 없던 키는 「없음」으로 적어 둔다
                SessionState.SetBool(BackupKey + k + ".has", PlayerPrefs.HasKey(k));
                SessionState.SetString(BackupKey + k, PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k, "") : "");
                if (k == "orbit.lastTile" || k == "orbit.auto") SessionState.SetInt(BackupKey + k + ".i", PlayerPrefs.GetInt(k, 0));
            }
            SessionState.SetBool(NoSaveKey, true); SessionState.SetBool(Active, true);
            SessionState.SetInt(SizeKey, AspectTour.SetSize(1280, 720));
            step = 0; next = 0; log.Length = 0;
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
            {   // 💾 되돌리기 — 촬영 중 무엇이 써졌든 들어가기 전 그대로
                bool has = SessionState.GetBool(BackupKey + k + ".has", false);
                if (!has) { PlayerPrefs.DeleteKey(k); continue; }
                if (k == "orbit.lastTile" || k == "orbit.auto") PlayerPrefs.SetInt(k, SessionState.GetInt(BackupKey + k + ".i", 0));
                else PlayerPrefs.SetString(k, SessionState.GetString(BackupKey + k, ""));
            }
            PlayerPrefs.Save();
            SessionState.SetBool(NoSaveKey, false);
            int old = SessionState.GetInt(SizeKey, -1); if (old >= 0) AspectTour.SetSize(1280, 720, old);
            Debug.Log("[손 조작 촬영] 저장 되돌림 · 결과 " + Output);
        }

        static void Shot(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(Output, name + ".png")); log.AppendLine(name); }

        /// <summary>새 sim — 소행성대 쪽 · 보조 무기 둘 · 전탄 3단계 · 드론 · 자동 조종(AUTO 켬)으로 출동</summary>
        static void Setup(SweepGame g)
        {
            Loc.SetLang(false);
            var s = new SweepSim(null, null, 113); g.sim = s;
            int rank = 3; for (int i = 0; i <= rank; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.orbit = SweepSim.OrbitOrder[rank];
            s.S.bill = 3; s.S.billDue = 9; s.S.runs = 12; s.S.hired = true; s.S.cash = 1e6;
            void L(string id, int v) { int at = SweepSim.NodeAt(id); if (at >= 0) s.S.lv[at] = Math.Min(SweepSim.Nodes[at].max, v); }
            L("w_hub", 1); L("w_orb", 1); L("w_whip", 1); L("v_volley", 3); L("d_n", 3); L("q_auto", 1); L("c_rad", 2); L("c_pow", 3); L("o_wide", 4);
            foreach (string key in new[] { "dlg:bay", "dlg:shop", "dlg:stock", "dlg:fuel", "dlg:gate", "tour:done", "g:yoon0", "dlg:pro1", "dlg:pro2" }) s.M.flags.Add(key);
            s.Preview();
            var h = g.hud; h.DlgReset();
            h.lobby = false; h.settingsOpen = false; h.newsOpen = false; h.loanOpen = false; h.lottoOpen = false;
            foreach (string field in new[] { "tutId", "dlgId" }) { var fi = typeof(SweepHud).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic); if (fi != null) fi.SetValue(h, null); }
            h.GoFlow(2);
        }
        static void Aim(SweepGame g, double x, double y)
        {   // 🎯 AUTO 대신 정한 자리를 겨누고 계속 쏜다 (자동 촬영 · 마우스 없이)
            SweepGame.TestAim = true; SweepGame.TestHold = false; SweepGame.TestNoFire = false;
            SweepGame.TestPx = new Vector2((float)x, (float)y);
        }
        /// <summary>잔해가 가장 많이 뭉친 자리 (착탄 원 반경 안 개수)</summary>
        static Vector2 Cluster(SweepSim s)
        {
            double r2 = s.VolleyR * s.VolleyR * 0.5, bx = SweepSim.EX, by = SweepSim.EY; int bn = -1;
            foreach (var a in s.R.junk)
            {
                if (a.dead || a.sig != 0) continue; int n = 0;
                foreach (var b in s.R.junk) if (!b.dead && (a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y) < r2) n++;
                if (n > bn) { bn = n; bx = a.x; by = a.y; }
            }
            return new Vector2((float)bx, (float)by);
        }
        /// <summary>표식 붙일 잔해 — 체력이 가장 큰 것 (관문이 나와 있으면 관문)</summary>
        static Junk Sturdy(SweepSim s)
        {
            Junk best = null;
            foreach (var j in s.R.junk) { if (j.dead || j.fade < 0.5 || j.sig == SweepSim.GateSig && !s.GateReady) continue; if (best == null || j.max > best.max) best = j; }
            return best;
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
            var g = UnityEngine.Object.FindFirstObjectByType<SweepGame>(); if (g == null || g.hud == null) return;
            try
            {
                double wait = 0.5; var s = g.sim;
                switch (step)
                {
                    case 0: Setup(g); wait = 1.2; break;
                    case 1: g.hud.Go(); g.autoMode = true; Aim(g, SweepSim.EX + 160, SweepSim.EY + 40); wait = 3.0; break;
                    case 2:
                        s.R.fuel = s.R.max = 90; spot = Cluster(s); s.R.volley = 1;              // ① 전탄 준비 — 커서 자리에 점선 원
                        SweepHud.ManualTestCursor = true; SweepHud.ManualTestPx = spot; wait = 0.6; break;
                    case 3: Shot("01-volley-ready"); wait = 0.2; break;
                    case 4: SweepHud.ManualTestCursor = false; s.FireVolley(spot.x, spot.y); wait = 0.18; break;   // ② 착탄 순간
                    case 5: Shot("02-volley-impact"); wait = 1.6; break;
                    case 6:
                    {   // ③ 표식 — 단단한 잔해에 꺾쇠 · 드론이 몰린다
                        var j = Sturdy(s); if (j != null) { j.hp = j.max = Math.Max(j.max, 400); s.MarkAt(j.x, j.y); }
                        log.AppendLine("mark " + (s.MarkJ != null ? s.MarkJ.k + " hp " + s.MarkJ.hp : "none"));
                        wait = 1.8; break;
                    }
                    case 7: Shot("03-mark-drones"); wait = 0.8; break;
                    default:
                        File.WriteAllText(Path.Combine(Output, "manual-capture.txt"), log.ToString() + "Save disabled (SweepGame.NoSave) · PlayerPrefs restored on exit.\n");
                        Finish(0); return;
                }
                step++; next = EditorApplication.timeSinceStartup + wait;
            }
            catch (Exception ex) { File.WriteAllText(Path.Combine(Output, "failure.txt"), ex.ToString()); Finish(1); }
        }
        static void Finish(int code)
        {
            SweepGame.TestAim = false; SweepHud.ManualTestCursor = false; Time.timeScale = 1;
            SessionState.SetBool(Active, false); EditorApplication.update -= Tick;
            if (Application.isBatchMode) { Restore(); EditorApplication.Exit(code); return; }   // 배치는 편집 모드로 안 돌아온다 — 나가기 전에 되돌림
            EditorApplication.ExitPlaymode();                                        // 나온 뒤 OnMode 가 저장을 되돌린다
        }
    }
}
#endif
