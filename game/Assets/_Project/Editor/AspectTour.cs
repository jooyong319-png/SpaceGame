#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.EditorTools
{
    /// <summary>
    /// 📐 화면 비율 검사 (09-29 사장님 「화면 비율에 따라 깨지는 거 있는지」) — 게임 창 크기를 비율별로 바꿔 가며
    /// 조종실 · 트리 · 가게 · 출동 · 결산을 찍어 Builds/aspect/ 에 남긴다. 저장(sweep.*)은 돌려놓는다.
    /// RunOne(16:9 하나)은 칸 설명 · 발사 장면 · 격납고(6hangar) · 레이저선 정비고(7tree_laser) · 레이저선 출동(8run_laser) · VFX 세 장(9vfx_break · 9vfx_gate · 9vfx_blast)까지 (11-25) · V1a 넷 · 궤도 포격(9w_orb · 11-27).
    /// 11-27 V1a 주포 네 장 — 배를 바꿔 출동해 쏘는 중 (9v1a_beam · 9v1a_scatter · 9v1a_harpoon 욘두 화살이 2~3번 꺾인 순간 · 9v1a_tesla 구체가 나는 중) · 끝나면 배 되돌림.
    /// 게임 창 크기 바꾸기는 유니티 속 기능(GameViewSizes)을 꺼내 쓴다 — 유니티 판이 바뀌면 이름이 달라질 수 있다.
    /// </summary>
    public static class AspectTour
    {
        public static readonly (int w, int h, string name)[] Sizes =
        {
            (1920, 1080, "16x9"), (2560, 1440, "16x9_qhd"), (1366, 768, "1366x768"), (1280, 720, "720p"),
            (1920, 1200, "16x10"), (2560, 1600, "16x10_hi"), (1280, 800, "deck"),
            (2160, 1440, "3x2"), (1600, 1200, "4x3"), (1280, 1024, "5x4"),
            (2560, 1080, "21x9"), (3440, 1440, "21x9_uw"), (3840, 1080, "32x9"),
        };
        public static string OutDir => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(Application.dataPath)), "Builds", "aspect");
        static int f, si, step, f0, oldIndex = -1, oldScreen; static bool running;

        [MenuItem("SalvageRun/화면 비율 검사 (7가지)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying || running) return;
            System.IO.Directory.CreateDirectory(OutDir);
            PlayerPrefs.SetString("sweep.backup.state", PlayerPrefs.GetString("sweep.state", ""));
            PlayerPrefs.SetString("sweep.backup.meta", PlayerPrefs.GetString("sweep.meta", ""));
            PlayerPrefs.Save();
            oldIndex = SelectedIndex(); oldScreen = PlayerPrefs.GetInt("orbit.screen", 0);
            f = 0; si = 0; step = 0; running = true; burst = null; SweepGame.TestVfxLog = new List<Vector3>();
            EditorApplication.update -= Step; EditorApplication.update += Step;
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("SalvageRun/화면 검사 (16:9 하나)")]
        public static void RunOne() { if (EditorApplication.isPlaying || running) return; Run(); si = Sizes.Length - 1; one = true; PlayerPrefs.DeleteKey("sweep.state"); PlayerPrefs.Save(); }   // 11-25 전후 사진용 — 첫 크기(16:9)만 · 새 회사(진행 저장은 끝나면 돌려놓음)
        public static void RunOneBatch() { batchExit = true; RunOne(); }   // 11-27 배치 모드 촬영(tools/aspect-shots.ps1) — 다 찍으면 유니티를 끈다
        static bool batchExit;
        static bool one;
        static (int w, int h, string name) Cur => one ? Sizes[0] : Sizes[si];

        // ── 게임 창 크기 (유니티 속 기능)
        static Assembly Ed => typeof(Editor).Assembly;
        static object Group()
        {
            var sizes = Ed.GetType("UnityEditor.GameViewSizes");
            var inst = typeof(ScriptableSingleton<>).MakeGenericType(sizes).GetProperty("instance").GetValue(null);
            return sizes.GetMethod("GetGroup").Invoke(inst, new object[] { (int)GameViewSizeGroupType.Standalone });
        }
        static EditorWindow GameView() => EditorWindow.GetWindow(Ed.GetType("UnityEditor.GameView"));
        static int SelectedIndex() { var gv = GameView(); return (int)gv.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(gv); }
        static void Select(int i) { var gv = GameView(); gv.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(gv, i); gv.Repaint(); }
        static int FindOrAdd(int w, int h)
        {
            var g = Group(); var gt = g.GetType();
            int n = (int)gt.GetMethod("GetTotalCount").Invoke(g, null);
            for (int i = 0; i < n; i++)
            {
                var s = gt.GetMethod("GetGameViewSize").Invoke(g, new object[] { i }); var st = s.GetType();
                if ((int)st.GetProperty("width").GetValue(s) == w && (int)st.GetProperty("height").GetValue(s) == h && st.GetProperty("sizeType").GetValue(s).ToString() == "FixedResolution") return i;
            }
            var sizeT = Ed.GetType("UnityEditor.GameViewSize"); var typeT = Ed.GetType("UnityEditor.GameViewSizeType");
            var ns = Activator.CreateInstance(sizeT, Enum.Parse(typeT, "FixedResolution"), w, h, "검사 " + w + "x" + h);
            gt.GetMethod("AddCustomSize").Invoke(g, new[] { ns });
            return n;
        }

        static void Next() { step++; f0 = Time.frameCount; }
        static bool Wait(int n) => Time.frameCount - f0 >= n;
        static void Shot(string what) { if (what.StartsWith("9")) { burst = what; burstN = 0; burstT0 = Time.time; burstLast = -1f; burstLog = new System.Text.StringBuilder(); if (SweepGame.TestVfxLog == null) SweepGame.TestVfxLog = new List<Vector3>(); SweepGame.TestVfxLog.RemoveAll(q => q.z < Time.time - 0.5f); System.IO.Directory.CreateDirectory(GifDir); Cap(); return; } ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(OutDir, Cur.name + "_" + what + ".png"), 1); }   // 11-27 이펙트 장면은 GIF 용 연속 촬영
        static string GifDir => System.IO.Path.Combine(OutDir, "gif"); static string burst; static int burstN; static float burstT0, burstLast; static System.Text.StringBuilder burstLog;
        static void Cap() { ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(GifDir, burst + "_" + burstN.ToString("00") + ".png"), 1); var ic = System.Globalization.CultureInfo.InvariantCulture; burstLog.Append((Time.time - burstT0).ToString("0.000", ic)); if (SweepGame.TestVfxLog != null) { foreach (var q in SweepGame.TestVfxLog) burstLog.Append(" " + q.x.ToString("0", ic) + "," + ((Camera.main != null ? Camera.main.pixelHeight : 1080) - q.y).ToString("0", ic)); SweepGame.TestVfxLog.Clear(); } burstLog.AppendLine(); burstLast = Time.time; burstN++; }
        /// <summary>연속 촬영 중이면 true — 1.5초 동안 0.05초마다 한 장 · 그동안 촬영 차례는 멈춤</summary>
        static bool Burst(SweepGame g)
        {
            if (burst == null) return false;
            if (!g.sim.R.over && g.sim.R.fuel < 5) g.sim.R.fuel = 20;
            if (Time.time - burstT0 < 1.5f && burstN < 40) { if (Time.time - burstLast >= 0.05f) Cap(); return true; }
            System.IO.File.WriteAllText(System.IO.Path.Combine(GifDir, burst + ".txt"), burstLog.ToString()); burst = null; f0 = Time.frameCount; return true;
        }

        static void Step()
        {
            if (!EditorApplication.isPlaying) { if (f > 99000) Done(); return; }
            f++;
            var g = UnityEngine.Object.FindFirstObjectByType<SweepGame>();
            if (g == null || g.sim == null || f < 60) return;
            if (Burst(g)) return;
            try
            {
                switch (step)
                {
                    case 0: Select(FindOrAdd(Cur.w, Cur.h)); g.hud.lobby = true; Next(); break;
                    case 1: if (Wait(40)) { Shot("0lobby"); Next(); } break;
                    case 2: if (Wait(3)) { g.hud.lobby = false; g.sim.M.careerOpen = false; g.hud.flow = 2; g.sim.S.overdue = false;
                            foreach (var id in new[] { "e_shop" }) { int i = Array.FindIndex(SweepSim.Nodes, x => x.id == id); g.sim.S.lv[i] = Math.Max(1, g.sim.S.lv[i]); }
                            foreach (var fl in new[] { "dlg:shop", "dlg:pro", "g:yoon0" }) if (!g.sim.M.flags.Contains(fl)) g.sim.M.flags.Add(fl);   // 첫 대화가 화면을 덮지 않게
                            g.sim.RollShop(); Next(); } break;
                    case 3: if (Wait(40)) { Shot("1cockpit"); PlayerPrefs.SetInt("orbit.screen", 1); g.hud.TestSettings(); step = 15; f0 = Time.frameCount; } break;   // 설정 창(창 모드 줄까지)을 찍고 4로
                    case 15: if (Wait(30)) { Shot("1settings"); g.hud.settingsOpen = false; PlayerPrefs.SetInt("orbit.screen", oldScreen); step = 4; f0 = Time.frameCount; } break;
                    case 4: if (Wait(3)) { g.hud.flow = 3; Next(); } break;
                    case 5: if (Wait(40)) { Shot("2tree"); if (one) { g.hud.TestTip = g.hud.TileOf("c_pow"); step = 20; f0 = Time.frameCount; } else Next(); } break;   // RunOne 만 — 칸 설명 창 · 발사 장면 두 장 더
                    case 20: if (Wait(30)) { Shot("2tree_tip"); OpenFor(g, "w_vac"); g.hud.TestTip = g.hud.TileOf("w_vac"); step = 21; f0 = Time.frameCount; } break;
                    case 21: if (Wait(40)) { Shot("2tree_wprev"); g.hud.TestTip = -1; UndoOpen(g); step = 120; f0 = Time.frameCount; } break;
                    // 🎆 11-27 V6 — UI 연출 (상태 · 돈 · 신용은 안 바꾸고 연출만 부른다)
                    case 120: if (Wait(10)) { g.hud.TestBuyFx(g.hud.TileOf("c_pow")); uiT0 = Time.unscaledTime; step = 121; f0 = Time.frameCount; } break;
                    case 121: if (g.hud.TestUiFxAt > uiT0 && Time.unscaledTime - g.hud.TestUiFxAt >= 0.01f || Wait(120)) { Shot("9v6_buy"); step = 6; f0 = Time.frameCount; } break;
                    case 6: if (Wait(3)) { g.hud.flow = 5; Next(); } break;
                    case 7: if (Wait(40)) { Shot("3shop"); Next(); } break;
                    case 8: Next(); break;                                            // 11-25 증권 방 없음
                    case 9: Next(); break;
                    case 10: if (Wait(3)) { g.hud.flow = 2; Next(); } break;
                    case 11: if (Wait(10)) { g.sim.S.overdue = false; g.hud.Go(); if (one) { step = 122; f0 = Time.frameCount; } else Next(); } break;
                    case 122: if (Time.unscaledTime - g.hud.TestUiFxAt >= 0.01f || Wait(60)) { Shot("9v6_launch"); step = 12; f0 = Time.frameCount; break; } g.hud.TestDlgClose(); break;   // 출발 순간 (창 아래쪽 분사)
                    case 12: if (!g.sim.R.over && g.sim.R.fuel < 5) g.sim.R.fuel = 20; if (Wait(150)) { Shot("4run"); if (one) { step = 40; f0 = Time.frameCount; } else { g.sim.R.fuel = 0; Next(); } } break;   // RunOne 만 — VFX 세 장 (찍는 프레임엔 상태를 안 바꾼다)
                    case 40: g.hud.TestDlgClose(); if (!g.sim.R.over && g.sim.R.fuel < 5) g.sim.R.fuel = 20; if (Wait(5)) { g.TestVfx(0); step = 41; f0 = Time.frameCount; } break;
                    case 41: g.hud.TestDlgClose(); if (!g.sim.R.over && g.sim.R.fuel < 5) g.sim.R.fuel = 20; if (g.TestVfxAge >= 0.01f || Wait(120)) { Shot("9vfx_break"); step = 42; f0 = Time.frameCount; } break;   // 부서짐 3장째 · 대사 창은 닫고
                    case 42: g.hud.TestDlgClose(); if (!g.sim.R.over && g.sim.R.fuel < 5) g.sim.R.fuel = 20; if (Wait(40)) { g.TestVfx(1); step = 43; f0 = Time.frameCount; } break;
                    case 43: g.hud.TestDlgClose(); if (!g.sim.R.over && g.sim.R.fuel < 5) g.sim.R.fuel = 20; if (g.TestVfxAge >= 0.01f || Wait(120)) { Shot("9vfx_gate"); step = 44; f0 = Time.frameCount; } break;   // 관문 붕괴 섬광 뒤 3~4장째
                    case 44: g.hud.TestDlgClose(); if (!g.sim.R.over && g.sim.R.fuel < 5) g.sim.R.fuel = 20; if (Wait(60)) { g.TestVfx(2); step = 45; f0 = Time.frameCount; } break;
                    case 45: g.hud.TestDlgClose(); if (!g.sim.R.over && g.sim.R.fuel < 5) g.sim.R.fuel = 20; if (g.TestVfxAge >= 0.01f || Wait(120)) { Debug.Log("[비율 검사] VFX 최다 동시 " + SweepGame.VfxPeak); Shot("9vfx_blast"); step = 80; f0 = Time.frameCount; } break;   // 폭발 터진 뒤 0.1초 (2장째)
                    // 🎆 11-27 V3 — 방어막 맞음 · 연쇄 큰 번쩍 · 블랙홀(빨아들이는 중 · 붕괴) · 풀린 관문 맞고 HP 줄 깨짐 (찍는 프레임엔 상태를 안 바꾼다 · 관문 풀림은 끝나면 되돌림)
                    case 80: g.hud.TestDlgClose(); V3Fuel(g); if (Wait(30)) { g.TestV3(1); step = 81; f0 = Time.frameCount; } break;
                    case 81: if (Time.time - g.TestV3At >= 0.01f || Wait(120)) { Shot("9v3_shield"); step = 82; f0 = Time.frameCount; break; } g.hud.TestDlgClose(); V3Fuel(g); break;
                    case 82: g.hud.TestDlgClose(); V3Fuel(g); if (Wait(30)) { g.TestV3(0); step = 83; f0 = Time.frameCount; } break;
                    case 83: if (Time.time - g.TestV3At >= 0.01f || Wait(120)) { Shot("9v3_chain"); step = 84; f0 = Time.frameCount; break; } g.hud.TestDlgClose(); V3Fuel(g); break;
                    case 84: g.hud.TestDlgClose(); V3Fuel(g); if (Wait(40)) { var r = g.sim.R; Junk best = null; double bd = double.MaxValue; foreach (var d in r.junk) { if (d.dead || d.sig == SweepSim.GateSig) continue; double q = (d.x - 480) * (d.x - 480) + (d.y - 230) * (d.y - 230); if (q < bd) { bd = q; best = d; } } g.sim.DebugHole(best != null ? best.x : 480, best != null ? best.y : 230); g.TestBhAt = -1; step = 85; f0 = Time.frameCount; } break;
                    case 85: if (Wait(50)) { Shot("9v3_bh"); step = 86; f0 = Time.frameCount; break; } g.hud.TestDlgClose(); V3Fuel(g); break;   // 열린 뒤 약 0.8초 — 빨아들이는 중
                    case 86: g.hud.TestDlgClose(); V3Fuel(g); if (Wait(3)) { g.sim.DebugRelease(); step = 87; f0 = Time.frameCount; } break;
                    case 87: if (g.TestBhAt >= 0 && Time.time - g.TestBhAt >= 0.01f || Wait(120)) { Shot("9v3_collapse"); step = 88; f0 = Time.frameCount; break; } g.hud.TestDlgClose(); V3Fuel(g); break;
                    case 88: g.hud.TestDlgClose(); V3Fuel(g); if (Wait(20)) { oldClean = g.sim.M.cleanReady; g.sim.M.cleanReady = true; step = 89; f0 = Time.frameCount; } break;   // 관문을 잠깐 풀어 둔다
                    case 89: g.hud.TestDlgClose(); V3Fuel(g); if (Wait(60)) { g.TestV3(2); step = 90; f0 = Time.frameCount; } break;
                    case 90: if (Time.time - g.TestV3At >= 0.01f || Wait(120)) { Shot("9v3_gate"); step = 91; f0 = Time.frameCount; break; } g.hud.TestDlgClose(); V3Fuel(g); break;
                    case 91: if (Wait(3)) { g.sim.M.cleanReady = oldClean; step = 100; f0 = Time.frameCount; } break;
                    // 🎆 11-27 V4 — 전탄 착탄 비 · 드론 꼬리 · 운석 · 보급 셔틀 분사 · 금고 · 연료통 · 주머니 · 기폭 (화면 사건 · 드론은 이번 판에만 넣는다)
                    case 100: g.hud.TestDlgClose(); V3Fuel(g); if (Wait(30)) { g.TestV4(0); step = 101; f0 = Time.frameCount; } break;
                    case 101: if (Time.time - g.TestV4At >= 0.01f || Wait(120)) { Shot("9v4_volley"); step = 102; f0 = Time.frameCount; break; } g.hud.TestDlgClose(); V3Fuel(g); break;
                    case 102: g.hud.TestDlgClose(); V3Fuel(g); if (Wait(30)) { g.sim.DebugDrones(4); step = 103; f0 = Time.frameCount; } break;
                    case 103: if (Wait(70)) { Shot("9v4_drone"); step = 104; f0 = Time.frameCount; break; } g.hud.TestDlgClose(); V3Fuel(g); break;   // 날기 시작하고 약 1초
                    case 104: g.hud.TestDlgClose(); V3Fuel(g); if (Wait(10)) { v4T0 = Time.time; g.TestV4(2); step = 105; f0 = Time.frameCount; } break;
                    case 105: if (g.TestV4At > v4T0 + 0.1f && Time.time - g.TestV4At >= 0.01f || Wait(150)) { Shot("9v4_meteor"); step = 106; f0 = Time.frameCount; break; } g.hud.TestDlgClose(); V3Fuel(g); break;
                    case 106: g.hud.TestDlgClose(); V3Fuel(g); if (Wait(40)) { g.hud.ActGo(0); step = 107; f0 = Time.frameCount; } break;   // 보급 셔틀이 연료통을 놓고 빠지는 장면만 (sim 사건은 안 냄)
                    case 107: if (Wait(30)) { Shot("9v4_convoy"); step = 108; f0 = Time.frameCount; break; } g.hud.TestDlgClose(); V3Fuel(g); break;
                    case 108: g.hud.TestDlgClose(); V3Fuel(g); if (Wait(40)) { g.TestV4(1); step = 109; f0 = Time.frameCount; } break;
                    case 109: if (Time.time - g.TestV4At >= 0.01f || Wait(120)) { Shot("9v4_pop"); step = 110; f0 = Time.frameCount; break; } g.hud.TestDlgClose(); V3Fuel(g); break;
                    // 🎆 11-27 V5 — 보조 무기 넷씩 이번 판에만 사서 쏘는 중 (조준은 가까운 잔해 · 찍는 프레임엔 상태를 안 바꾼다 · 끝나면 ShipUndo)
                    case 110: if (Wait(5)) { ShipSave(g); foreach (var id in new[] { "w_hub", "w_slot2", "w_laser", "w_chain", "w_vac", "w_mine" }) LvSet(g, id, 1); step = 111; f0 = Time.frameCount; } break;
                    case 111: if (V5Aim(g, 150)) { Shot("9v5_a"); step = 112; f0 = Time.frameCount; } break;
                    case 112: if (Wait(5)) { ShipUndo(g); ShipSave(g); foreach (var id in new[] { "w_hub", "w_slot2", "w_frz", "w_clus", "w_mag", "w_rail" }) LvSet(g, id, 1); step = 113; f0 = Time.frameCount; } break;
                    case 113: if (V5Aim(g, 150)) { Shot("9v5_b"); step = 114; f0 = Time.frameCount; } break;
                    case 114: if (Wait(5)) { SweepGame.TestAim = false; ShipUndo(g); step = 46; f0 = Time.frameCount; } break;
                    case 46: if (Wait(5)) { g.sim.R.fuel = 0; step = 13; f0 = Time.frameCount; } break;
                    case 13: if (g.sim.R.over && Wait(60)) { Shot("5result"); if (one) { step = 123; f0 = Time.frameCount; } else Next(); } break;
                    case 123: if (Wait(5)) { g.hud.TestDlgClose(); g.hud.flow = 2; uiT0 = Time.unscaledTime; g.hud.UiFxRef("vfx_ui_stamp", new Vector2(480 + Mathf.Max(0, (g.hud.TestVw - 960) / 2), 112), 128 * 1.5f); step = 124; f0 = Time.frameCount; } break;   // 납부 도장 — 연출만 (납부 상태는 그대로)
                    case 124: if (g.hud.TestUiFxAt > uiT0 && Time.unscaledTime - g.hud.TestUiFxAt >= 0.01f || Wait(120)) { Shot("9v6_stamp"); step = 30; f0 = Time.frameCount; break; } g.hud.TestDlgClose(); break;   // RunOne 만 — 격납고 · 레이저선 정비고 · 레이저선 출동 세 장 더
                    case 30: if (Wait(3)) { ShipSave(g); g.sim.M.credit = Math.Max(g.sim.M.credit, 120); g.sim.M.careerOpen = true; g.hud.TestHangar(0, SweepSim.LaserShip); step = 31; f0 = Time.frameCount; } break;
                    case 31: if (Wait(40)) { Shot("6hangar"); step = 125; f0 = Time.frameCount; } break;
                    case 125: if (Wait(5)) { uiT0 = Time.unscaledTime; g.hud.testShipFx = true; step = 126; f0 = Time.frameCount; } break;   // 배 구매 연출만 (신용 · 가진 배는 그대로)
                    case 126: if (g.hud.TestUiFxAt > uiT0 && Time.unscaledTime - g.hud.TestUiFxAt >= 0.01f || Wait(120)) { Shot("9v6_ship"); step = 36; f0 = Time.frameCount; } break;   // 찍는 프레임엔 화면을 안 바꾼다 (같은 프레임에 바꾸면 바뀐 화면이 찍혔다)
                    case 36: if (Wait(5)) { g.sim.M.careerOpen = false; g.sim.M.shipsOwned |= 1 << SweepSim.LaserShip; g.sim.M.ship = SweepSim.LaserShip;
                            foreach (var (id, lv) in new[] { ("c_pow", 99), ("fl_a", 3), ("fl_b", 3), ("fl_c", 1) }) LvSet(g, id, lv);
                            g.hud.flow = 3; step = 32; f0 = Time.frameCount; } break;
                    case 32: if (Wait(20)) g.hud.TestTreeFocus(new Vector2(0, -6.5f)); if (Wait(70)) { Debug.Log("[비율 검사] 레이저선 전용 칸 화면 안: " + string.Join(" ", Array.ConvertAll(new[] { "fl_a", "fl_b", "fl_c", "fl_x", "c_pow" }, id => id + "=" + g.hud.TestTileSeen(id)))); Shot("7tree_laser"); step = 37; f0 = Time.frameCount; } break;
                    case 37: if (Wait(5)) { foreach (var fl in new[] { "dlg:fuel", "dlg:gate" }) if (!g.sim.M.flags.Contains(fl)) g.sim.M.flags.Add(fl); g.hud.TestDlgClose(); g.hud.flow = 2; step = 33; f0 = Time.frameCount; } break;
                    case 33: if (Wait(10)) { g.hud.TestDlgClose(); g.sim.S.overdue = false; g.hud.Go(); step = 34; f0 = Time.frameCount; } break;
                    case 34:
                        g.hud.TestDlgClose();                                             // 대사 창이 포탑을 가리지 않게
                        if (!g.sim.R.over)
                        {
                            if (g.sim.R.fuel < 5) g.sim.R.fuel = 20;
                            Junk best = null; double bd = double.MaxValue; foreach (var d in g.sim.R.junk) { if (d.dead) continue; double q = (d.x - 480) * (d.x - 480) + (d.y - 250) * (d.y - 250); if (q < bd) { bd = q; best = d; } }
                            if (best != null) SweepGame.TestPx = new Vector2((float)best.x, (float)best.y); SweepGame.TestAim = Wait(90);   // 출발 연출이 끝난 뒤부터 누른 셈
                        }
                        if (Wait(150) && g.sim.LzBeaming && g.sim.LzBeamLeft > 0.8f && g.sim.LzBeamLeft < 0.95f || Wait(900)) { Debug.Log("[비율 검사] 레이저 빔 " + g.sim.LzBeaming + " 남은 " + g.sim.LzBeamLeft.ToString("0.00") + " 반폭 " + g.sim.LzHalfW.ToString("0.0")); Shot("8run_laser"); step = 38; f0 = Time.frameCount; }   // 충전이 다 찬 직후 (빔이 막 나간 때)
                        break;
                    case 38: if (Wait(5)) { SweepGame.TestAim = false; g.sim.R.fuel = 0; step = 35; f0 = Time.frameCount; } break;
                    case 35: if (g.sim.R.over && Wait(30)) { ShipUndo(g); g.hud.TestHangar(0, -1); v1a = 0; step = 50; f0 = Time.frameCount; } break;
                    // 🎆 11-27 V1a — 낡은 청소선 · 산탄선 · 작살선 · 전격선 차례로 (찍는 프레임엔 조준 · 연료를 안 건드린다)
                    case 50: if (Wait(5)) { ShipSave(g); int s = V1aShip[v1a]; g.sim.M.shipsOwned |= 1 << s; g.sim.M.ship = s; g.sim.M.careerOpen = false; g.hud.TestDlgClose(); g.hud.flow = 2; step = 51; f0 = Time.frameCount; } break;
                    case 51: if (Wait(10)) { g.hud.TestDlgClose(); g.sim.S.overdue = false; g.hud.Go(); step = 52; f0 = Time.frameCount; } break;
                    case 52:
                    {
                        var r = g.sim.R; bool shoot = false;
                        if (!r.over && Wait(150))
                        {
                            double since = r.t - r.lastShot; int s = V1aShip[v1a];
                            shoot = s == 2 ? g.TestHarpBends >= 2 : s == 3 ? r.orbs.Count > 0 && since > 0.15 : s == 1 ? since > 0.12 && since < 0.2
                                : s == 4 ? r.missiles.Count > 0 && since > 0.12 : s == 5 ? since > 0.04 && since < 0.09 : s == 6 ? since > 0.15 && since < 0.3
                                : s == SweepSim.LaserShip ? !g.sim.LzBeaming && g.sim.LzCharge > 0.45 && g.sim.LzCharge < 0.85 : since > 0.03 && since < 0.1;   // 11-27 V1b 미사일 나는 중 · 서리 포탄 나는 중 · 분열탄 포탄 나는 중 · 레이저 충전 중   // 작살 2~3번 꺾임 · 구체 나는 중 · 산탄 알이 닿은 때 · 빔 막 쏜 때
                        }
                        if (shoot || Wait(900)) { Debug.Log("[비율 검사] V1a " + V1aName[v1a] + (shoot ? "" : " (시간 끝)") + " 꺾임 " + g.TestHarpBends); Shot((v1a < 4 ? "9v1a_" : "9v1b_") + V1aName[v1a]); step = 53; f0 = Time.frameCount; break; }
                        g.hud.TestDlgClose();                                             // 대사 창이 포탑을 가리지 않게
                        if (!r.over)
                        {
                            if (r.fuel < 5) r.fuel = 20;
                            Junk best = null; double bd = double.MaxValue; foreach (var d in r.junk) { if (d.dead) continue; double q = (d.x - 480) * (d.x - 480) + (d.y - 250) * (d.y - 250); if (q < bd) { bd = q; best = d; } }
                            if (best != null) SweepGame.TestPx = new Vector2((float)best.x, (float)best.y); SweepGame.TestAim = Wait(90);
                        }
                        break;
                    }
                    case 53: if (Wait(5)) { SweepGame.TestAim = false; g.sim.R.fuel = 0; step = 54; f0 = Time.frameCount; } break;
                    case 54: if (g.sim.R.over && Wait(30)) { ShipUndo(g); v1a++; step = v1a < V1aShip.Length ? 50 : 60; f0 = Time.frameCount; } break;
                    // ☄ 11-27 궤도 포격 — 가진 상태로 출동 · 조준점 근처 잔해에 한 발 · 철갑탄이 떨어지는 순간 (찍는 프레임엔 상태를 안 바꾼다 · 끝나면 ShipUndo 로 되돌림)
                    case 60: if (Wait(5)) { ShipSave(g); LvSet(g, "w_hub", 1); LvSet(g, "w_orb", 1); g.sim.M.careerOpen = false; g.hud.TestDlgClose(); g.hud.flow = 2; orbT0 = -1; step = 61; f0 = Time.frameCount; } break;
                    case 61: if (Wait(10)) { g.hud.TestDlgClose(); g.sim.S.overdue = false; g.hud.Go(); step = 62; f0 = Time.frameCount; } break;
                    case 62:
                    {
                        var r = g.sim.R;
                        bool shoot = !r.over && orbT0 >= 0 && r.t - orbT0 >= SweepSim.OrbDelay - 0.075;   // 철갑탄이 과녁 위 절반쯤 내려온 때 (낙하 0.2초 중 64% · 화면 위 끝에서 떨어진다)
                        if (shoot || Wait(900)) { Debug.Log("[비율 검사] 궤도 포격" + (shoot ? "" : " (시간 끝)") + " 범위 " + g.sim.OrbR.ToString("0")); Shot("9w_orb"); step = 65; f0 = Time.frameCount; break; }
                        g.hud.TestDlgClose();                                             // 대사 창이 과녁을 가리지 않게
                        if (!r.over)
                        {
                            if (r.fuel < 5) r.fuel = 20;
                            if (orbT0 < 0 && Wait(150))
                            {
                                Junk best = null; double bd = double.MaxValue; foreach (var d in r.junk) { if (d.dead) continue; double q = (d.x - 480) * (d.x - 480) + (d.y - 250) * (d.y - 250); if (q < bd) { bd = q; best = d; } }
                                double tx = best != null ? best.x : 480, ty = best != null ? best.y : 250;
                                g.sim.DebugFireW(9, tx, ty); orbT0 = r.t;
                            }
                        }
                        break;
                    }
                    case 65:
                    {   // 착탄 직후 0.07초 — 섬광 · 팔각 범위 · 폭발 (찍는 프레임엔 상태를 안 바꾼다)
                        var r = g.sim.R;
                        if (r.over || r.t - orbT0 >= SweepSim.OrbDelay + 0.07 || Wait(300)) { Shot("9w_orb_hit"); step = 63; f0 = Time.frameCount; break; }
                        g.hud.TestDlgClose(); if (r.fuel < 5) r.fuel = 20;
                        break;
                    }
                    case 63: if (Wait(5)) { g.sim.R.fuel = 0; step = 64; f0 = Time.frameCount; } break;
                    case 64: if (g.sim.R.over && Wait(30)) { ShipUndo(g); v2 = 0; step = 70; f0 = Time.frameCount; } break;
                    // ✨ 11-27 V2 각성 — 배마다 전용 각성 칸(_x)을 산 상태로 출동 · 게이지를 채워 터지는 순간 (첫 배는 켜짐 9v2_on 도) · 찍는 프레임엔 상태를 안 바꾼다 · 끝나면 ShipUndo
                    case 70: if (Wait(5)) { ShipSave(g); int s = V2Ship[v2]; g.sim.M.shipsOwned |= 1 << s; g.sim.M.ship = s; LvSet(g, SweepSim.FormKey[s] + "_x", 1); g.sim.M.careerOpen = false; g.hud.TestDlgClose(); g.hud.flow = 2; step = 71; f0 = Time.frameCount; } break;
                    case 71: if (Wait(10)) { g.hud.TestDlgClose(); g.sim.S.overdue = false; g.hud.Go(); g.TestAwkAt = -1; g.TestAwkOnAt = -1; v2Filled = false; v2On = v2 > 0; step = 72; f0 = Time.frameCount; } break;
                    case 72:
                    {
                        var r = g.sim.R;
                        if (!v2On && g.TestAwkOnAt >= 0 && Time.time - g.TestAwkOnAt >= 0.01f) { Shot("9v2_on"); v2On = true; break; }   // 켜짐 — 포탑에서 위로
                        bool shoot = v2On && g.TestAwkAt >= 0 && Time.time - g.TestAwkAt >= 0.01f;   // 각성 그림 한가운데쯤
                        if (shoot || Wait(1200)) { Debug.Log("[비율 검사] V2 " + V2Name[v2] + (shoot ? "" : " (시간 끝)")); Shot("9v2_" + V2Name[v2]); step = 73; f0 = Time.frameCount; break; }
                        g.hud.TestDlgClose();
                        if (!r.over)
                        {
                            if (r.fuel < 5) r.fuel = 20;
                            if (!v2Filled && Wait(150)) { r.awkG = 1; v2Filled = true; }        // 다음 주포 한 발에 각성
                            Junk best = null; double bd = double.MaxValue; foreach (var d in r.junk) { if (d.dead) continue; double q = (d.x - 480) * (d.x - 480) + (d.y - 250) * (d.y - 250); if (q < bd) { bd = q; best = d; } }
                            if (best != null) SweepGame.TestPx = new Vector2((float)best.x, (float)best.y); SweepGame.TestAim = Wait(90);
                        }
                        break;
                    }
                    case 73: if (Wait(5)) { SweepGame.TestAim = false; g.sim.R.fuel = 0; step = 74; f0 = Time.frameCount; } break;
                    case 74: if (g.sim.R.over && Wait(30)) { ShipUndo(g); v2++; step = v2 < V2Ship.Length ? 70 : 14; f0 = Time.frameCount; } break;
                    case 14: if (Wait(3)) { g.hud.flow = 2; si++; if (si >= Sizes.Length) { f = 99001; EditorApplication.ExitPlaymode(); return; } step = 0; } break;
                }
            }
            catch (Exception e) { Debug.LogWarning("[비율 검사] " + e.Message); f = 99001; EditorApplication.ExitPlaymode(); }
        }
        static readonly int[] V1aShip = { 0, 1, 2, 3, 4, 5, 6, SweepSim.LaserShip }; static readonly string[] V1aName = { "beam", "scatter", "harpoon", "tesla", "missile", "frost", "cluster", "laser" }; static int v1a; static double orbT0 = -1; static bool oldClean; static float v4T0, uiT0;
        /// <summary>V5 — 가까운 잔해를 누르고 쏜다 · n 프레임 뒤 보조 무기 그림이 막(0.1초 안) 나온 프레임에 true (찍는 프레임엔 아무것도 안 바꾼다)</summary>
        static bool V5Aim(SweepGame g, int n)
        {
            var r = g.sim.R; if (r.over) return true;
            if (Wait(n) && Time.time - g.TestV5At < 0.1f || Wait(900)) return true;
            g.hud.TestDlgClose(); V3Fuel(g);
            Junk best = null; double bd = double.MaxValue; foreach (var d in r.junk) { if (d.dead || d.sig == SweepSim.GateSig) continue; double q = (d.x - 480) * (d.x - 480) + (d.y - 250) * (d.y - 250); if (q < bd) { bd = q; best = d; } }
            if (best != null) SweepGame.TestPx = new Vector2((float)best.x, (float)best.y); SweepGame.TestAim = true;
            return false;
        }
        static void V3Fuel(SweepGame g) { if (!g.sim.R.over && g.sim.R.fuel < 5) g.sim.R.fuel = 20; } static readonly int[] V2Ship = { 2, 3, 4, 5, 6, 7 }; static readonly string[] V2Name = { "harpoon", "tesla", "missile", "frost", "cluster", "laser" }; static int v2; static bool v2Filled, v2On;   // 🎆 11-27 V1a 사진 차례   // 11-27 V1b 넷 (9v1b_*)
        static readonly List<(int i, int lv)> openedLv = new List<(int, int)>();
        /// <summary>촬영용 — 이 칸의 앞 칸을 다 산 것으로 잠깐 바꿔 칸이 보이게 (UndoOpen 으로 되돌림)</summary>
        static void OpenFor(SweepGame g, string id)
        {
            int ni = Array.FindIndex(SweepSim.Nodes, x => x.id == id); if (ni < 0) return;
            foreach (var p in SweepSim.Nodes[ni].par) Open(g, Array.FindIndex(SweepSim.Nodes, x => x.id == p));
        }
        static void Open(SweepGame g, int i)
        {
            if (i < 0) return;
            foreach (var p in SweepSim.Nodes[i].par) Open(g, Array.FindIndex(SweepSim.Nodes, x => x.id == p));
            if (g.sim.S.lv[i] >= SweepSim.Nodes[i].max) return;
            openedLv.Add((i, g.sim.S.lv[i])); g.sim.S.lv[i] = SweepSim.Nodes[i].max;
        }
        static readonly List<(int i, int lv)> shipLv = new List<(int, int)>(); static int oldShip, oldOwned; static double oldCredit;
        /// <summary>촬영용 — 배 · 신용 · 칸을 잠깐 바꾸기 전에 기억 (ShipUndo 로 되돌림 · 저장은 Done 이 원래대로)</summary>
        static void ShipSave(SweepGame g) { oldShip = g.sim.M.ship; oldOwned = g.sim.M.shipsOwned; oldCredit = g.sim.M.credit; shipLv.Clear(); }
        static void LvSet(SweepGame g, string id, int lv) { int i = Array.FindIndex(SweepSim.Nodes, x => x.id == id); if (i < 0) return; shipLv.Add((i, g.sim.S.lv[i])); g.sim.S.lv[i] = Math.Min(lv, SweepSim.Nodes[i].max); }
        static void ShipUndo(SweepGame g) { for (int k = shipLv.Count - 1; k >= 0; k--) g.sim.S.lv[shipLv[k].i] = shipLv[k].lv; shipLv.Clear(); g.sim.M.ship = oldShip; g.sim.M.shipsOwned = oldOwned; g.sim.M.credit = oldCredit; g.sim.M.careerOpen = false; }
        static void UndoOpen(SweepGame g) { for (int k = openedLv.Count - 1; k >= 0; k--) g.sim.S.lv[openedLv[k].i] = openedLv[k].lv; openedLv.Clear(); }
        static void Done()
        {
            EditorApplication.update -= Step; running = false; SweepGame.TestVfxLog = null; one = false; SweepGame.TestAim = false;
            PlayerPrefs.SetString("sweep.state", PlayerPrefs.GetString("sweep.backup.state", ""));
            PlayerPrefs.SetString("sweep.meta", PlayerPrefs.GetString("sweep.backup.meta", ""));
            PlayerPrefs.SetInt("orbit.screen", oldScreen);
            PlayerPrefs.Save();
            try { if (oldIndex >= 0) Select(oldIndex); } catch { }
            Debug.Log("[비율 검사] 끝 — " + OutDir);
            if (batchExit) { batchExit = false; EditorApplication.Exit(0); }
        }
    }
}
#endif
