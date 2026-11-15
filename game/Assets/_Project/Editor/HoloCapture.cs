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
    // 🛰 11-15 홀로 포대 촬영 — 빈 곳에 선 포대 → 잔해 많은 곳으로 옮겨 감 → 쏨. Builds/holo-1115/
    //    배치 모드: Unity.exe -batchmode -projectPath game -executeMethod SalvageRun.EditorTools.HoloCapture.Run (끝나면 Exit)
    //    저장은 SweepGame.NoSave 로 막고 PlayerPrefs 를 떠 두었다가 되돌린다 (LaserCapture 와 같은 백업 키)
    [InitializeOnLoad]
    public static class HoloCapture
    {
        const string Active = "salvage.holo.capture", NoSaveKey = "salvage.nosave", BackupKey = "salvage.map.backup.", SizeKey = "salvage.map.gamesize";
        static readonly string[] Keys = { "sweep.state", "sweep.meta", "sweep.state.good", "sweep.meta.good", "sweep.state.broken", "sweep.meta.broken", "orbit.lastTile", "orbit.auto" };
        static int step, polls; static double next; static long move0; static Vector2 empty, spot; static string log = "";
        const float Slow = 0.1f;   // 슬로모션 — 게임 0.1초 = 실제 1초
        static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/holo-1115"));

        static HoloCapture()
        {
            if (SessionState.GetBool(Active, false)) EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnMode;
        }

        [MenuItem("Tools/Salvage/홀로 포대 촬영 (저장 안 건드림)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[홀로 촬영] Play 중에는 시작하지 않음"); return; }
            Directory.CreateDirectory(Output);
            foreach (var k in Keys)
            {
                SessionState.SetBool(BackupKey + k + ".has", PlayerPrefs.HasKey(k));
                SessionState.SetString(BackupKey + k, PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k, "") : "");
                if (k == "orbit.lastTile" || k == "orbit.auto") SessionState.SetInt(BackupKey + k + ".i", PlayerPrefs.GetInt(k, 0));
            }
            SessionState.SetBool(NoSaveKey, true); SessionState.SetBool(Active, true);
            SessionState.SetInt(SizeKey, AspectTour.SetSize(1280, 720));
            step = 0; next = 0; polls = 0; log = "";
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
            Debug.Log("[홀로 촬영] 저장 되돌림 · 결과 " + Output);
        }

        static void Shot(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(Output, name + ".png")); }

        static void Setup(SweepGame g)
        {
            Loc.SetLang(false);
            var s = new SweepSim(null, null, 113); g.sim = s;
            int rank = 3; for (int i = 0; i <= rank; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.orbit = SweepSim.OrbitOrder[rank];
            s.S.bill = 3; s.S.billDue = 9; s.S.runs = 12; s.S.hired = true; s.S.cash = 1e6;
            void L(string id, int v) { int at = SweepSim.NodeAt(id); if (at >= 0) s.S.lv[at] = Math.Min(SweepSim.Nodes[at].max, v); }
            L("w_hub", 1); L("w_holo", 1); L("c_rad", 2); L("c_pow", 1); L("o_wide", 4);
            foreach (string key in new[] { "dlg:bay", "dlg:shop", "dlg:stock", "dlg:fuel", "dlg:gate", "tour:done", "g:yoon0", "dlg:pro1", "dlg:pro2", "dlg:voy1", "dlg:voy2", "dlg:voy3", "dlg:news", "dlg:tour1" }) s.M.flags.Add(key);
            s.Preview();
            var h = g.hud; h.DlgReset();
            h.lobby = false; h.settingsOpen = false; h.newsOpen = false; h.loanOpen = false; h.lottoOpen = false;
            foreach (string field in new[] { "tutId", "dlgId" }) { var fi = typeof(SweepHud).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic); if (fi != null) fi.SetValue(h, null); }
            h.GoFlow(2);
        }
        static int CountNear(SweepSim s, Vector2 p, double rad) { int n = 0; foreach (var d in s.R.junk) if (!d.dead && (d.x - p.x) * (d.x - p.x) + (d.y - p.y) * (d.y - p.y) < rad * rad) n++; return n; }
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
        /// <summary>포대를 세울 빈 자리 — 화면 가장자리 몇 곳 중 잔해 덩어리에서 멀고 둘레가 가장 빈 곳 · 그 둘레 사거리 안 잔해는 치운다 (빈 곳에 선 장면)</summary>
        static Vector2 EmptySpot(SweepSim s, double range)
        {
            Vector2 best = new Vector2(80, 80); double bestScore = double.MaxValue;
            foreach (var p in new[] { new Vector2(150, 330), new Vector2(810, 330), new Vector2(200, 170), new Vector2(760, 170), new Vector2(200, 450), new Vector2(760, 450) })
            {
                double far = (p - spot).magnitude; if (far < range * 1.4) continue;
                double sc = CountNear(s, p, range) - far * 0.01; if (sc < bestScore) { bestScore = sc; best = p; }
            }
            int cleared = Clear(s, best, range);
            log += "empty " + best + " cleared " + cleared + " range " + range.ToString("0") + "\n";
            return best;
        }
        /// <summary>사거리 안 잔해를 치운다 — 궤도를 돌아 다시 들어오는 것도 (옮겨 가기 전까지 빈 곳으로 둔다)</summary>
        static int Clear(SweepSim s, Vector2 p, double range) { int n = 0; foreach (var d in s.R.junk) if (!d.dead && d.sig == 0 && (d.x - p.x) * (d.x - p.x) + (d.y - p.y) * (d.y - p.y) < (range + 40) * (range + 40)) { d.dead = true; n++; } return n; }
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
                    case 0: Setup(g); wait = 1.2; break;
                    case 1: g.hud.Go(); g.autoMode = false; SweepGame.TestAim = true; SweepGame.TestNoFire = true; SweepGame.TestPx = new Vector2(480, 200); wait = 3.0; break;
                    case 2:
                        {
                            Hold(s); spot = Cluster(s); SweepGame.TestPx = spot;   // 조준 = 잔해 덩어리 (옮겨 갈 곳은 이 둘레 빽빽한 자리)
                            double range = SweepSim.HoloRange * Math.Max(1, s.RadK);
                            empty = EmptySpot(s, range);
                            s.R.holos.Clear();
                            s.R.holos.Add(new Holo { x = empty.x, y = empty.y, t = 30, next = 0.05, mul = 1, tx = empty.x + 30, ty = empty.y });
                            move0 = SweepSim.DbgHoloMove; log += "spot " + spot + "\n";
                            Time.timeScale = Slow; wait = 0.15 / Slow; break;   // 게임 0.15초 — 빈 곳에 서서 쏠 게 없다 (0.3초에 옮겨 간다)
                        }
                    case 3: Clear(s, empty, SweepSim.HoloRange * Math.Max(1, s.RadK)); Shot("01-idle-empty"); wait = 0.02; break;
                    case 4:
                        if (SweepSim.DbgHoloMove == move0 && polls++ < 400) { Clear(s, empty, SweepSim.HoloRange * Math.Max(1, s.RadK)); next = EditorApplication.timeSinceStartup + 0.02; return; }   // 옮겨 갈 때까지 기다림
                        log += "moved after polls " + polls + " (DbgHoloMove " + move0 + " → " + SweepSim.DbgHoloMove + ")\n";
                        wait = 0.06 / Slow; break;
                    case 5: Shot("02-moved"); wait = 0.5 / Slow; break;    // 옮긴 직후 첫 발
                    case 6:
                        Shot("03-firing"); Time.timeScale = 1;
                        foreach (var h in s.R.holos) log += "holo at (" + h.x.ToString("0") + ", " + h.y.ToString("0") + ") target (" + h.tx.ToString("0") + ", " + h.ty.ToString("0") + ")\n";
                        wait = 0.8; break;
                    default:
                        File.WriteAllText(Path.Combine(Output, "holo-capture.txt"), log + "HoloIdleMove " + SweepSim.HoloIdleMove + " RadK " + s.RadK.ToString("0.00") + "\nSave disabled (SweepGame.NoSave) · PlayerPrefs restored on exit.\n");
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
