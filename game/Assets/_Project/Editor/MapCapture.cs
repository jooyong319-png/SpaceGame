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
    // 🗺 11-13 맵 크기 촬영 — 새 게임(아주 작은 맵) · 중간 확장 · 최대 확장(잔해 ~1000) 을 찍고 fps 를 적는다. Builds/map-1113
    //    열려 있는 에디터에서: 메뉴 「Tools/Salvage/맵 크기 촬영」 (또는 MapCapture.Run() 호출). Play 에 들어가 찍고 저절로 나온다.
    //    사장님 저장은 안 건드린다 — SweepGame.NoSave 로 저장을 막고, 들어가기 전에 PlayerPrefs 저장 키를 떠 두었다가 나온 뒤 되돌린다.
    //    배치 모드: Unity.exe -batchmode -projectPath game -executeMethod SalvageRun.EditorTools.MapCapture.Run (끝나면 Exit)
    [InitializeOnLoad]
    public static class MapCapture
    {
        const string Active = "salvage.map.capture", NoSaveKey = "salvage.nosave", BackupKey = "salvage.map.backup.", SizeKey = "salvage.map.gamesize";
        static readonly string[] Keys = { "sweep.state", "sweep.meta", "sweep.state.good", "sweep.meta.good", "sweep.state.broken", "sweep.meta.broken", "orbit.lastTile", "orbit.auto" };
        static int step; static double next; static int frame0; static double time0;
        static readonly System.Text.StringBuilder log = new System.Text.StringBuilder();
        static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/map-1113"));

        static MapCapture()
        {
            if (SessionState.GetBool(Active, false)) EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnMode;
        }

        [MenuItem("Tools/Salvage/맵 크기 촬영 (저장 안 건드림)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[맵 촬영] Play 중에는 시작하지 않음"); return; }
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
            Debug.Log("[맵 촬영] 저장 되돌림 · 결과 " + Output);
        }

        static void Shot(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(Output, name + ".png")); }

        /// <summary>새 sim — 폭 단계 · 행성 순위 · 청구서를 정하고 무기 몇 개를 산 상태로 출동</summary>
        static void Setup(SweepGame g, int wide, bool mega, int rank, int bill)
        {
            Loc.SetLang(false);
            var s = new SweepSim(null, null, 101); g.sim = s;
            for (int i = 0; i <= rank; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.orbit = SweepSim.OrbitOrder[rank];
            s.S.bill = bill; s.S.billDue = 9; s.S.runs = 12; s.S.hired = true; s.S.cash = 1e6;
            void L(string id, int v) { int at = SweepSim.NodeAt(id); if (at >= 0) s.S.lv[at] = Math.Min(SweepSim.Nodes[at].max, v); }
            L("o_wide", wide); L("o_mega", mega ? 1 : 0);
            if (rank > 0) { L("c_rad", 2 + rank / 2); L("c_pow", 3); L("d_n", 1 + rank / 3); L("b_n", 1); L("b_tank", 1); }   // 범위 · 드론 · 블랙홀이 보이게
            foreach (string key in new[] { "dlg:bay", "dlg:shop", "dlg:stock", "dlg:fuel", "dlg:gate", "tour:done", "g:yoon0", "dlg:pro1", "dlg:pro2" }) s.M.flags.Add(key);
            s.Preview();
            var h = g.hud; h.DlgReset();   // 💬 11-13 앞 판(03 연쇄)에서 밀린 대사가 남아 04 출동을 막고 조종실이 찍혔다
            h.lobby = false; h.settingsOpen = false; h.newsOpen = false; h.loanOpen = false; h.lottoOpen = false;
            foreach (string field in new[] { "tutId", "dlgId" }) { var fi = typeof(SweepHud).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic); if (fi != null) fi.SetValue(h, null); }
            h.GoFlow(2);
        }
        static void Aim(SweepGame g)
        {   // 🎯 띠 가운데 오른쪽을 겨누고 계속 쏜다 (자동 촬영)
            var o = SweepSim.Orbits[g.sim.S.orbit]; double mid = (o.bi + g.sim.Bo) / 2;
            SweepGame.TestAim = true; SweepGame.TestHold = false; SweepGame.TestNoFire = false;
            SweepGame.TestPx = new Vector2((float)(SweepSim.EX + mid * 0.7), (float)(SweepSim.EY + mid * SweepSim.Tilt * 0.5));
        }
        static void FpsBegin() { frame0 = Time.frameCount; time0 = EditorApplication.timeSinceStartup; }
        static void FpsEnd(SweepGame g, string name)
        {
            double dt = EditorApplication.timeSinceStartup - time0; double fps = dt > 0 ? (Time.frameCount - frame0) / dt : 0;
            var s = g.sim; int alive = 0; foreach (var d in s.R.junk) if (!d.dead) alive++;
            log.AppendLine(name + "\twiden=" + s.Widen.ToString("0.000") + "\tBo=" + s.Bo.ToString("0") + "\tview=" + s.ViewHalf.ToString("0.00") + "\tMapK=" + s.MapK.ToString("0.00")
                + "\ttarget=" + s.JunkTarget + "\talive=" + alive + "\tfps=" + fps.ToString("0.0") + "\tsimMs=" + SweepGame.PerfSim.ToString("0.00") + "\tdrawMs=" + SweepGame.PerfDraw.ToString("0.00") + "\tfx=" + SweepGame.PerfFxN + "\tinRun=" + (!s.R.over));   // 출동 화면이 아니면 inRun=False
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
                    case 0: Setup(g, 0, false, 0, 0); wait = 1.2; break;                                    // ① 새 게임 — 아주 작은 맵
                    case 1: g.hud.Go(); Aim(g); wait = 3.0; break;
                    case 2: FpsBegin(); wait = 2.0; break;
                    case 3: FpsEnd(g, "01-tiny"); Shot("01-tiny"); wait = 0.5; break;
                    case 4: SweepGame.TestAim = false; Setup(g, 10, false, 5, 6); wait = 1.2; break;        // ② 중간 — 10단계 · 소행성대 쪽
                    case 5: g.hud.Go(); Aim(g); g.TestWidenReveal(SweepSim.WidenAt(9)); wait = 0.35; break;
                    case 6: Shot("02-mid-reveal"); wait = 2.6; break;                                        // 한 단계 넓어지는 순간 (이전 크기에서 물러남)
                    case 7: FpsBegin(); wait = 2.0; break;
                    case 8: FpsEnd(g, "02-mid"); Shot("02-mid"); wait = 0.5; break;
                    case 9: SweepGame.TestAim = false; Setup(g, SweepSim.WideMax, true, 11, 11); wait = 1.2; break;   // ③ 최대 — 20단계 + 광역 · 성간 공간 · 잔해 ~1000
                    case 10: g.hud.Go(); Aim(g); wait = 3.5; break;
                    case 11: FpsBegin(); wait = 3.0; break;
                    case 12: FpsEnd(g, "03-max"); Shot("03-max"); wait = 0.5; break;
                    case 13: SweepGame.TestAim = false; Setup(g, SweepSim.WideMax, true, 0, 3); wait = 1.2; break;    // ④ 지구 최대 (같은 잔해 수 비교)
                    case 14: g.hud.Go(); Aim(g); wait = 3.5; break;
                    case 15: FpsBegin(); wait = 2.0; break;
                    case 16: FpsEnd(g, "04-earth-max"); Shot("04-earth-max"); wait = 0.8; break;
                    default:
                        File.WriteAllText(Path.Combine(Output, "map-capture.txt"), log.ToString() + "Save disabled (SweepGame.NoSave) · PlayerPrefs restored on exit.\n");
                        Finish(0); return;
                }
                step++; next = EditorApplication.timeSinceStartup + wait;
            }
            catch (Exception ex) { File.WriteAllText(Path.Combine(Output, "failure.txt"), ex.ToString()); Finish(1); }
        }
        static void Finish(int code)
        {
            SweepGame.TestAim = false; Time.timeScale = 1;
            SessionState.SetBool(Active, false); EditorApplication.update -= Tick;
            if (Application.isBatchMode) { EditorApplication.Exit(code); return; }
            EditorApplication.ExitPlaymode();                                        // 나온 뒤 OnMode 가 저장을 되돌린다
        }
    }
}
#endif
