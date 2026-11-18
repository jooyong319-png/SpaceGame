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
    // 👀 11-14 직관성 점검 촬영 — 배치 모드용 (SALVAGE_UI_QA=1 · 저장 안 함 · 끝나면 Exit). Builds/ux-1114/<UX_OUT 또는 shots>
    //    출동 중 HUD(연료 · 전탄 · 각성 · AUTO) · 결산 · 무기고(보조 무기 셋) · 정비고 전체(줌 아웃) · 관문 방어막
    //    Unity.exe -batchmode -projectPath game -executeMethod SalvageRun.EditorTools.UxCapture.Run
    [InitializeOnLoad]
    public static class UxCapture
    {
        const string Active = "salvage.ux.capture", SubKey = "salvage.ux.sub";
        static int step; static double next;
        static readonly System.Text.StringBuilder log = new System.Text.StringBuilder();
        static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/ux-1114/" + SessionState.GetString(SubKey, "shots")));
        static UxCapture() { if (SessionState.GetBool(Active, false)) EditorApplication.update += Tick; }
        public static void Run()
        {
            if (!SweepGame.IsUiAudit) throw new Exception("Set SALVAGE_UI_QA=1 for isolated, non-saving capture");
            string sub = Environment.GetEnvironmentVariable("UX_OUT"); SessionState.SetString(SubKey, string.IsNullOrEmpty(sub) ? "shots" : sub);
            Directory.CreateDirectory(Output); SessionState.SetBool(Active, true);
            step = 0; next = 0; EditorApplication.update -= Tick; EditorApplication.update += Tick;
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            AspectTour.SetSize(1280, 720);
            EditorApplication.EnterPlaymode();
        }
        static void Shot(string n) { ScreenCapture.CaptureScreenshot(Path.Combine(Output, n + ".png")); log.AppendLine(n); }
        static void Set(SweepHud h, string field, object v) { var fi = typeof(SweepHud).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public); if (fi != null) fi.SetValue(h, v); else log.AppendLine("no field " + field); }
        static void Clean(SweepGame g)
        {
            var h = g.hud; h.DlgReset();
            h.lobby = false; h.settingsOpen = false; h.newsOpen = false; h.loanOpen = false; h.lottoOpen = false;
            Set(h, "tutId", null); Set(h, "dlgId", null);
        }
        static readonly string[] Flags = { "dlg:bay", "dlg:shop", "dlg:stock", "dlg:fuel", "dlg:gate", "tour:done", "g:yoon0", "dlg:pro1", "dlg:pro2" };
        /// <summary>중반 회사 — 소행성대까지 · 보조 무기 셋 · 전탄 · 작살 각성 · AUTO</summary>
        static void SetupMid(SweepGame g)
        {
            Loc.SetLang(false);
            var s = new SweepSim(null, null, 114); g.sim = s;
            int rank = 3; for (int i = 0; i <= rank; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.orbit = SweepSim.OrbitOrder[rank];
            s.S.bill = 3; s.S.billDue = 9; s.S.runs = 12; s.S.hired = true; s.S.cash = 1e6;
            void L(string id, int v) { int at = SweepSim.NodeAt(id); if (at >= 0) s.S.lv[at] = Math.Min(SweepSim.Nodes[at].max, v); else log.AppendLine("no node " + id); }
            L("w_hub", 1); L("w_orb", 1); L("w_whip", 1); L("w_holo", 1); L("v_volley", 3); L("d_n", 3); L("q_auto", 1); L("c_rad", 2); L("c_pow", 3); L("o_wide", 4);
            L("f_harpoon", 1); L("fh_a", 1); L("fh_b", 1); L("fh_x", 1);
            foreach (string key in Flags) s.M.flags.Add(key);
            s.Preview(); Clean(g); g.hud.GoFlow(2);
            log.AppendLine("mid: weapons " + s.OwnedWeapons + " volley " + s.VolleyOn + " awk " + s.AwkOwned);
        }
        /// <summary>🧳 11-15 가게 촬영 — 최전선 관문 도전 중(지난 판 62%) · 엔진 · 사출기 · 선체는 일반 · 레이더 · 부적은 희귀</summary>
        static void ShopSetup(SweepSim s)
        {
            s.S.bill = Math.Max(s.S.bill, s.Frontier + 1); s.S.billDue = 9; s.S.shopGateLeft = 0.62; s.S.runAvg = 2.4e5;
            for (int slot = 0; slot < 5; slot++) { int want = slot < 3 ? 0 : 1; for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].slot == slot && Parts.Defs[i].rar == want && s.PartUseful(i)) { s.S.parts[slot] = i; break; } }
        }
        /// <summary>첫 회사 첫 청구서 전 — 지구 관문에 방어막</summary>
        static void SetupShield(SweepGame g)
        {
            Loc.SetLang(false);
            var s = new SweepSim(null, null, 115); g.sim = s;
            s.S.bill = 0; s.S.runs = 3; s.S.hired = true; s.S.cash = 5000;
            foreach (string key in Flags) s.M.flags.Add(key);
            s.M.flags.Add("hint_claw");
            s.Preview(); Clean(g); g.autoMode = false; g.hud.GoFlow(2);
        }
        /// <summary>🌌 11-14 무한 궤도 — 완납 뒤 · 주어진 층 (구역은 층에서 계산 · UX_OUT=endless)</summary>
        static void SetupEndless(SweepGame g, int depth)
        {
            Loc.SetLang(false);
            var s = new SweepSim(null, null, 116); g.sim = s;
            s.S.planets = (1 << SweepSim.PlanetCount) - 1; s.S.orbit = SweepSim.OrbitOrder[SweepSim.OrbitOrder.Length - 1];
            s.S.bill = SweepSim.Bills.Length; s.S.runs = 240; s.S.hired = true; s.S.cash = 1e15; s.S.runAvg = 1e12;
            void L(string id, int v) { int at = SweepSim.NodeAt(id); if (at >= 0) s.S.lv[at] = Math.Min(SweepSim.Nodes[at].max, v); else log.AppendLine("no node " + id); }
            L("w_hub", 1); L("w_orb", 1); L("w_whip", 1); L("w_holo", 1); L("v_volley", 3); L("d_n", 3); L("q_auto", 1); L("c_rad", 2); L("c_pow", 3); L("o_wide", 4);
            L("f_harpoon", 1); L("fh_a", 1); L("fh_b", 1); L("fh_x", 1);
            foreach (string key in Flags) s.M.flags.Add(key);
            for (int i = 0; i < SweepSim.PlanetCount; i++) s.M.flags.Add("hint_p" + i);
            s.M.won = true; s.EnterEndless(); s.M.depth = s.M.bestDepth = depth;
            s.Preview(); Clean(g); g.hud.GoFlow(2);
            log.AppendLine("endless: depth " + depth + " · " + s.EndSectorLabel + " · " + s.EndFeeName + " · art " + s.ViewPlanet + " · orbit " + s.S.orbit);
        }
        /// <summary>🌌 무한 궤도 구역 둘 — 구역 2 (6층 · 도착 띠 → 7층 특성) · 구역 3 (11층 · 도착 띠 → 12층 대적점)</summary>
        static bool EndlessTour(SweepGame g, ref double wait)
        {
            var s = g.sim; var h = g.hud;
            switch (step)
            {
                case 0: SetupEndless(g, 6); wait = 2.0; break;
                case 1: Shot("e0-sector2-cockpit"); wait = 0.3; break;
                case 2: h.Go(); g.autoMode = true; Aim(SweepSim.EX + 160, SweepSim.EY + 40); wait = 1.1; break;
                case 3: log.AppendLine("run: trait " + s.Trait + " t " + s.R.t.ToString("0.0") + " over " + s.R.over); Shot("e1-sector2-arrive"); wait = 0.3; break;
                case 4: s.R.fuel = s.R.max = 90; wait = 6.5; break;
                case 5: log.AppendLine("run: trait " + SweepSim.TraitName[s.Trait]); Shot("e2-sector2-run"); wait = 0.3; break;
                case 6: SetupEndless(g, 11); wait = 1.5; break;
                case 7: Shot("e3-sector3-cockpit"); wait = 0.3; break;
                case 8: h.Go(); g.autoMode = true; Aim(SweepSim.EX + 160, SweepSim.EY + 40); wait = 1.1; break;
                case 9: Shot("e4-sector3-arrive"); wait = 0.3; break;
                case 10: SetupEndless(g, 12); wait = 1.0; break;
                case 11: h.Go(); g.autoMode = true; Aim(SweepSim.EX + 160, SweepSim.EY + 40); wait = 1.0; break;
                case 12: s.R.fuel = s.R.max = 90; wait = 6.5; break;
                case 13: log.AppendLine("run: trait " + SweepSim.TraitName[s.Trait] + " spot " + s.SpotOn); Shot("e5-sector3-run"); wait = 0.3; break;
                case 14: s.R.fuel = 0.05; wait = 3.0; break;
                case 15: if (h.flow != 1) { log.AppendLine("forced OnRunEnd flow=" + h.flow + " over=" + s.R.over); h.OnRunEnd(); } wait = 4.5; break;
                case 16: Shot("e6-sector3-result"); wait = 0.3; break;
                default: return false;
            }
            return true;
        }
        /// <summary>🃏 11-18 스킬 창 A안 — 시점 셋 (UX_OUT=skills…) · 0 첫 5분 · 1 25분(소행성대 · 형태 고름) · 2 70분(천왕성 · 각성)</summary>
        static void SetupSkills(SweepGame g, int stage, bool en = false)
        {
            Loc.SetLang(en);
            var s = new SweepSim(null, null, 120 + stage); g.sim = s;
            void L(string id, int v) { int at = SweepSim.NodeAt(id); if (at >= 0) s.S.lv[at] = Math.Min(SweepSim.Nodes[at].max, v); else log.AppendLine("no node " + id); }
            int rank = stage == 0 ? 0 : stage == 1 ? 3 : 9;
            for (int i = 0; i <= rank; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.orbit = SweepSim.OrbitOrder[rank]; s.S.hired = true;
            if (stage == 0) { s.S.bill = 0; s.S.billDue = 4; s.S.runs = 2; s.S.cash = 130; s.S.runAvg = 60; L("c_pow", 1); }
            else if (stage == 1)
            {
                s.S.bill = 3; s.S.billDue = 3; s.S.runs = 16; s.S.runAvg = 4e4;
                foreach (var (id, v) in new[] { ("c_pow", 9), ("c_rad", 6), ("c_spd", 2), ("c_fuel", 7), ("o_wide", 3), ("e_val", 4), ("e_vault", 1), ("f_missile", 1), ("w_hub", 1), ("w_orb", 1), ("d_n", 1), ("c_find", 1) }) L(id, v);
                s.S.cash = Math.Round(s.TileCost(SweepSim.NodeAt("c_crit")) * 1.15);   // 치명타까지는 되고 비싼 칸은 돈 부족
                s.S.parts[0] = 0; s.S.parts[2] = 1;
            }
            else
            {
                s.S.bill = 9; s.S.billDue = 2; s.S.runs = 70; s.S.runAvg = 1.2e8; s.S.keys = 2;
                foreach (var (id, v) in new[] { ("c_pow", 26), ("c_rad", 16), ("c_spd", 20), ("c_crit", 8), ("c_double", 4), ("m2_pow", 10), ("m2_rate", 6), ("m2_lens", 5), ("c_fuel", 16), ("o_wide", 12), ("m2_fuel", 4), ("c_find", 4),
                    ("f_laser", 1), ("fl_a", 3), ("fl_b", 3), ("fl_c", 1), ("m3_gate", 2), ("m3_heat", 2), ("w_hub", 1), ("w_orb", 1), ("w_orb_u", 2), ("w_orb_a", 1), ("w_whip", 1), ("w_whip_u", 1), ("w_mine", 1),
                    ("d_n", 6), ("d_spd", 4), ("d_mag", 5), ("d_reach", 4), ("b_tank", 3), ("b_det", 2), ("b_n", 3), ("b_br", 4), ("e_val", 10), ("e_vault", 4), ("e_talk", 2), ("e_att", 3), ("e_convoy", 2), ("v_volley", 2), ("z_belt", 3), ("z_jup", 3), ("z_sat", 2), ("c_magnet", 2), ("c_over", 1) }) L(id, v);
                s.S.cash = Math.Round(s.TileCost(SweepSim.NodeAt("m3_gate")) * 1.2);
                for (int k = 0; k < 5; k++) s.S.parts[k] = k;
            }
            foreach (string key in Flags) s.M.flags.Add(key);
            for (int i = 0; i < SweepSim.PlanetCount; i++) s.M.flags.Add("hint_p" + i);
            try { PlayerPrefs.DeleteKey("orbit.cardTab"); } catch { }
            s.Preview(); Clean(g); g.hud.TestSkillsReset(); g.hud.flow = 3;
            log.AppendLine("skills " + stage + ": zone " + s.ZoneOpen + " cash " + s.S.cash + " form " + s.FormShip + " cards " + SweepSim.Cards.Count);
        }
        static bool SkillsTour(SweepGame g, ref double wait)
        {
            var h = g.hud;
            switch (step)
            {
                case 0: SetupSkills(g, 0); wait = 2.0; break;
                case 1: Shot("s05-main"); wait = 0.3; break;
                case 2: h.TestSkillsGo("c_fuel"); wait = 0.6; break;
                case 3: Shot("s05-voyage"); wait = 0.3; break;
                case 4: SetupSkills(g, 1); wait = 1.5; break;
                case 5: Shot("s25-main"); wait = 0.3; break;
                case 6: h.TestSkillsGo("w_orb"); wait = 0.6; break;
                case 7: Shot("s25-weapons"); wait = 0.3; break;
                case 8: h.TestSkillsGo("m2_pow"); wait = 0.4; break;
                case 9: h.TestSkillsBuy(); wait = 0.12; break;
                case 10: Shot("s25-buyfx"); wait = 0.3; break;
                case 11: SetupSkills(g, 2); wait = 1.5; break;
                case 12: Shot("s70-main"); wait = 0.3; break;
                case 13: h.TestSkillsGo("mg_push"); wait = 0.6; break;
                case 14: Shot("s70-app"); wait = 0.3; break;
                case 15: h.TestSkillsGo("b_pr"); wait = 0.6; break;
                case 16: Shot("s70-gravity"); wait = 0.3; break;
                case 17: h.TestSkillsAll(true); wait = 0.6; break;
                case 18: Shot("s70-all"); wait = 0.3; break;
                case 19: h.TestSkillsAll(false); SetupSkills(g, 1, true); wait = 1.5; break;
                case 20: Shot("s25-en"); wait = 0.3; break;
                case 21: Loc.SetLang(false); wait = 0.3; break;
                default: return false;
            }
            return true;
        }
        /// <summary>🧱 11-18 G 관문 균열 · 지나온 관문 (UX_OUT=g-fin) — 토성(7)이 최전선 · 못 깬 판 4 (균열 2) · 지구부터 관문을 차례로 깨며 유로파(6, 지나온 관문) → 토성(균열)</summary>
        static int gfWait;
        static void SetupGateCrack(SweepGame g)
        {
            Loc.SetLang(false);
            var s = new SweepSim(null, null, 131); g.sim = s;
            int rank = 7; for (int i = 0; i <= rank; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.orbit = SweepSim.OrbitOrder[0]; s.S.bill = rank + 1; s.S.billDue = 9; s.S.runs = 60; s.S.hired = true; s.S.cash = 1e6; s.S.gateFails = 4;
            foreach (string key in Flags) s.M.flags.Add(key);
            for (int i = 0; i < SweepSim.PlanetCount; i++) s.M.flags.Add("hint_p" + i);
            s.Preview(); Clean(g); g.autoMode = false; g.hud.GoFlow(2);
            log.AppendLine("gate: frontier " + s.Frontier + " fails " + s.S.gateFails);
        }
        static bool GateTour(SweepGame g, ref double wait)
        {
            var s = g.sim; var h = g.hud;
            switch (step)
            {
                case 0: SetupGateCrack(g); gfWait = 0; wait = 1.5; break;
                case 1: Clean(g); h.Go(); log.AppendLine("go: over " + s.R.over + " modal " + h.ModalUp + " flow " + h.flow); if (s.R.over && ++gfWait < 8) { step--; wait = 0.5; break; } SweepGame.TestAim = true; SweepGame.TestNoFire = true; SweepGame.TestPx = new Vector2((float)SweepSim.EX, (float)SweepSim.EY - 200); gfWait = 0; wait = 2.5; break;
                case 2:   // 관문을 하나씩 깨며 유로파까지 (최전선 아님 · 지나온 관문)
                    s.R.fuel = s.R.max = 900;
                    if (s.Rank < 6) { if (s.DebugBreakGate()) gfWait = 0; if (++gfWait < 80) { step--; } wait = 0.6; break; }
                    wait = 2.5; break;
                case 3: log.AppendLine("passed: rank " + s.Rank + " ready " + s.GateReady + " max " + s.GateMax); Shot("g1-gate-passed"); wait = 0.3; break;
                case 4: s.R.fuel = s.R.max = 900; s.DebugBreakGate(); gfWait = 0; wait = 0.6; break;
                case 5: s.R.fuel = s.R.max = 900; if (s.Rank < 7 && ++gfWait < 80) { if (s.GateJunk != null && s.Rank == 6) s.DebugBreakGate(); step--; wait = 0.6; break; } wait = 3.0; break;
                case 6: log.AppendLine("crack: rank " + s.Rank + " frontier " + s.Frontier + " fails " + s.S.gateFails + " ready " + s.GateReady); Shot("g2-gate-crack"); wait = 0.3; break;
                case 7: SweepGame.TestAim = false; SweepGame.TestNoFire = false; SetupSkills(g, 2); wait = 1.5; break;
                case 8: Clean(g); h.TestSkillsGo("mg_push"); wait = 0.6; break;
                case 9: Clean(g); wait = 0.3; break;
                case 10: Shot("g3-skills-group"); wait = 0.3; break;
                case 11: Clean(g); h.TestSkillsGo("w_orb_u"); wait = 0.6; break;
                case 12: Shot("g4-skills-weapon"); wait = 0.3; break;
                case 13: Clean(g); h.TestSkillsAll(true); wait = 0.6; break;
                case 14: Shot("g5-skills-all"); wait = 0.3; break;
                case 15: h.TestSkillsAll(false); wait = 0.3; break;
                default: return false;
            }
            return true;
        }
        /// <summary>🎬 11-18 G 장치 연출 (UX_OUT=fx-fin) — 블랙홀 고요 · 회수 총액 · 호송 총액 · 자석 · 기뢰 울타리</summary>
        static void SetupFx(SweepGame g)
        {
            Loc.SetLang(false);
            var s = new SweepSim(null, null, 141); g.sim = s;
            int rank = 3; for (int i = 0; i <= rank; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.bill = 3; s.S.billDue = 9; s.S.runs = 30; s.S.hired = true; s.S.cash = 1e5; s.S.orbit = SweepSim.OrbitOrder[rank]; SweepSim.VoyageStart = false;   // 항해 없이 그 행성에서 (관문 방어막 그대로)
            void L(string id, int v) { int at = SweepSim.NodeAt(id); if (at >= 0) s.S.lv[at] = Math.Min(SweepSim.Nodes[at].max, v); }
            foreach (var (id, v) in new[] { ("c_pow", 10), ("c_rad", 6), ("b_n", 4), ("b_pr", 4), ("b_cap", 4), ("w_hub", 1), ("w_mag", 1), ("w_mine", 1), ("w_mine_u", 2), ("w_mine_a", 1), ("e_convoy", 2), ("f_missile", 1) }) L(id, v);
            foreach (string key in Flags) s.M.flags.Add(key);
            for (int i = 0; i < SweepSim.PlanetCount; i++) s.M.flags.Add("hint_p" + i);
            s.Preview(); Clean(g); g.autoMode = true; g.hud.GoFlow(2);
        }
        static bool FxTour(SweepGame g, ref double wait)
        {
            var s = g.sim; var h = g.hud;
            switch (step)
            {
                case 0: SetupFx(g); gfWait = 0; wait = 1.5; break;
                case 1: Clean(g); h.Go(); if (s.R.over && ++gfWait < 8) { step--; wait = 0.5; break; } Aim(SweepSim.EX + 120, SweepSim.EY - 60); wait = 2.5; break;
                case 2: s.R.fuel = s.R.max = 300; if (!s.R.holding) { s.R.holeCd = 0; s.DebugHole(SweepSim.EX - 150, SweepSim.EY - 40); } if (!s.R.holding && ++gfWait < 20) { step--; wait = 0.2; break; } wait = 1.2; break;
                case 3: Shot("f1-hole-pull"); log.AppendLine("hole: holding " + s.R.holding); gfWait = 0; wait = 0.3; break;
                case 4: s.R.fuel = s.R.max = 300; if (s.R.holding && s.HoleDurNow - s.R.holdT > 0.1 && ++gfWait < 200) { step--; wait = 0.02; break; } wait = 0.01; break;
                case 5: Shot("f2-hole-quiet"); log.AppendLine("quiet: holding " + s.R.holding + " left " + (s.HoleDurNow - s.R.holdT).ToString("0.00")); wait = 0.75; break;
                case 6: Shot("f3-hole-total"); wait = 0.3; break;
                case 7: s.R.fuel = s.R.max = 300; s.DebugEvent(3); wait = 1.6; break;
                case 8: { int n = 0; foreach (var d in s.R.junk.ToArray()) if (!d.dead && d.convoy && d.k == SweepSim.Vault && n < 3) { s.DebugKill(d); n++; } log.AppendLine("convoy killed " + n); wait = 0.5; break; }
                case 9: Shot("f4-convoy-each"); wait = 1.1; break;
                case 10: Shot("f5-convoy-total"); log.AppendLine("convoy pops " + g.DbgConvoyPops + " notes " + g.DbgConvoyNotes); wait = 0.3; break;
                case 11: s.R.fuel = s.R.max = 300; wait = 2.0; break;
                case 12: Shot("f6-run-mag-mine"); wait = 1.3; break;
                case 13: Shot("f7-run-mag-mine"); wait = 0.3; break;
                case 14: SweepSim.VoyageStart = true; wait = 0.1; break;
                default: return false;
            }
            return true;
        }
        static void Aim(double x, double y) { SweepGame.TestAim = true; SweepGame.TestHold = false; SweepGame.TestNoFire = false; SweepGame.TestPx = new Vector2((float)x, (float)y); }
        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
            var g = UnityEngine.Object.FindFirstObjectByType<SweepGame>(); if (g == null || g.hud == null) return;
            try
            {
                double wait = 0.5; var s = g.sim; var h = g.hud;
                if (SessionState.GetString(SubKey, "shots").StartsWith("fx-fin"))
                {
                    if (!FxTour(g, ref wait)) { File.WriteAllText(Path.Combine(Output, "complete.txt"), log + "Ux capture done. Save disabled.\n"); Finish(0); return; }
                    step++; next = EditorApplication.timeSinceStartup + wait; return;
                }
                if (SessionState.GetString(SubKey, "shots").StartsWith("g-fin"))
                {
                    if (!GateTour(g, ref wait)) { File.WriteAllText(Path.Combine(Output, "complete.txt"), log + "Ux capture done. Save disabled.\n"); Finish(0); return; }
                    step++; next = EditorApplication.timeSinceStartup + wait; return;
                }
                if (SessionState.GetString(SubKey, "shots").StartsWith("skills"))
                {
                    if (!SkillsTour(g, ref wait)) { File.WriteAllText(Path.Combine(Output, "complete.txt"), log + "Ux capture done. Save disabled.\n"); Finish(0); return; }
                    step++; next = EditorApplication.timeSinceStartup + wait; return;
                }
                if (SessionState.GetString(SubKey, "shots") == "endless")
                {
                    if (!EndlessTour(g, ref wait)) { File.WriteAllText(Path.Combine(Output, "complete.txt"), log + "Ux capture done. Save disabled.\n"); Finish(0); return; }
                    step++; next = EditorApplication.timeSinceStartup + wait; return;
                }
                switch (step)
                {
                    case 0: SetupMid(g); wait = 2.0; break;
                    case 1: Shot("00-cockpit"); wait = 0.3; break;                                            // ⓪ 조종실 — 청구서 판
                    case 2: h.Go(); g.autoMode = true; Aim(SweepSim.EX + 160, SweepSim.EY + 40); wait = 3.0; break;
                    case 3: s.R.fuel = s.R.max = 90; s.R.volley = 0.6; s.R.awkG = 0.45; s.R.chain = 45; s.R.chainT = 30; wait = 0.5; break;   // ① 출동 중 HUD — 게이지 차는 중
                    case 4: Shot("01-run-hud"); wait = 0.3; break;
                    case 5: s.R.volley = 1; s.R.fuel = 14; s.R.chainT = 30; wait = 0.5; break;                                 // ② 전탄 준비 · 연료 얼마 안 남음
                    case 6: Shot("02-run-ready"); wait = 0.3; break;
                    case 7: s.R.fuel = 0.05; wait = 3.0; break;                                               // ③ 결산 — 연료가 다해 판이 끝난다
                    case 8: if (h.flow != 1) { log.AppendLine("forced OnRunEnd flow=" + h.flow + " over=" + s.R.over); h.OnRunEnd(); } Shot("03-result-early"); wait = 4.5; break;
                    case 9: Shot("04-result"); wait = 0.3; break;
                    case 10: SweepGame.TestAim = false; s.S.offer.Clear(); s.S.salvageTickets = 0; Clean(g); h.flow = 3; wait = 1.5; break;   // ④ 무기고 — 정비고 들어선 첫 화면
                    case 11: Shot("05-armory"); wait = 0.3; break;
                    case 12: Set(h, "userZ", 0.6f); Set(h, "pan", Vector2.zero); wait = 0.8; break;           // ⑤ 정비고 전체 (줌 아웃)
                    case 13: Shot("06-tree-all"); wait = 0.3; break;
                    case 14: h.TestOffer(false); wait = 1.5; break;                                           // ⑧ 회수 부품 고르기 — 빈 칸 다섯
                    case 15: Shot("08-offer"); wait = 0.3; break;
                    case 16: s.S.offer.Clear(); s.S.salvageTickets = 0; ShopSetup(s); s.MerchantArrive(); h.flow = 5; wait = 1.5; break;   // ⑨ 떠돌이 상인 — 관문 도전 중 · 칸 셋은 일반 (11-15)
                    case 17: Shot("09-shop"); wait = 0.3; break;
                    case 18: SetupShield(g); wait = 1.2; break;                                               // ⑥ 관문 방어막
                    case 19: h.Go(); Aim(SweepSim.EX + 160, SweepSim.EY + 40); wait = 4.0; break;
                    case 20: log.AppendLine("shield: gateReady " + s.GateReady + " hasGate " + s.HasGate + " over " + s.R.over); Shot("07-gate-shield"); wait = 0.3; break;
                    case 21: SetupMid(g); wait = 1.5; break;                                                  // ⑩ 복권 창 — 공짜 표 여럿
                    case 22: s.S.freeTix = 3; h.lottoOpen = true; wait = 1.2; break;
                    case 23: Shot("10-lotto"); wait = 0.3; break;
                    case 24:   // 11-15 밤 단계 칸 눈금 확인 — 여러 번 사는 칸을 몇 번 산 상태 · 100% 로 c_pow 쪽
                        SetupMid(g); s = g.sim; h.lottoOpen = false;
                        foreach (var (id, v) in new[] { ("c_pow", 6), ("c_rad", 3), ("c_spd", 4), ("o_wide", 4), ("e_val", 4) }) { int at = SweepSim.NodeAt(id); if (at >= 0) s.S.lv[at] = Math.Min(SweepSim.Nodes[at].max, v); }
                        s.Preview(); Clean(g); h.flow = 3; wait = 1.5; break;
                    case 25: h.testZoom = 1f; h.testFocusK = h.TileOf("c_pow") + 3; h.testFocusDx = 0; wait = 0.8; break;
                    case 26: Shot("11-tree-steps"); h.testZoom = -1; h.testFocusK = -1; wait = 0.3; break;
                    case 27: h.testZoom = 1f; h.TestHoverNode("w_whip"); wait = 1.3; break;                  // 11-15 밤 스킬 미리보기 — 칸 위에 마우스 · 오른쪽 판
                    case 28: Shot("12-wprev-whip"); h.TestHoverNode("w_mine"); wait = 1.1; break;
                    case 29: Shot("13-wprev-mine"); h.testZoom = -1; h.testFocusK = -1; wait = 0.3; break;
                    default:
                        File.WriteAllText(Path.Combine(Output, "complete.txt"), log + "Ux capture done. Save disabled.\n");
                        Finish(0); return;
                }
                step++; next = EditorApplication.timeSinceStartup + wait;
            }
            catch (Exception ex) { File.WriteAllText(Path.Combine(Output, "failure.txt"), log + ex.ToString()); Finish(1); }
        }
        static void Finish(int code)
        {
            SweepGame.TestAim = false; Time.timeScale = 1;
            SessionState.SetBool(Active, false); EditorApplication.update -= Tick;
            if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode();
        }
    }
}
#endif
