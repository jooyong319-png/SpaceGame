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
            Set(h, "tutId", null); Set(h, "dlgId", null); Set(h, "hireOpen", false);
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
            foreach (string key in new[] { "b3", "st1118_form_buy", "st1118_drone_buy", "st1118_awake_buy", "st1118_small_target", "st1118_rover_bay", "st1118_form_tease", "st1118_form_condition", "st1118_one_run" }) s.M.flags.Add("dlg:" + key);   // 11-18 정비소 이야기 대사가 스킬 창을 덮지 않게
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
                case 22: SetupSkills(g, 2); foreach (var sid in SweepSim.StrangeNode) { int at = SweepSim.NodeAt(sid); if (at >= 0) g.sim.S.lv[at] = 1; } g.hud.TestSkillsGo("w_hub"); wait = 1.5; break;   // 11-18 특수 칸 셋 다 — 왼쪽 이름이 잘리지 않는지
                case 23: Shot("s70-strange"); wait = 0.3; break;
                default: return false;
            }
            return true;
        }
        /// <summary>🧾 11-20 우주선 할부 6장 (UX_OUT=bills…) — 스킬 창 윗줄 · 모자람 예상 · 납부 창 · 일부 납부 · 완납 도장 · 6차 완납 · 영어. 새 HUD 이름은 리플렉션 (전 코드에서도 같은 장면)</summary>
        static void SetupBills(SweepGame g, int bill, double leftK, int due, double earnK, double cashK, int loans, bool overdue, bool en = false)
        {
            SetupSkills(g, 1, en);
            var s = g.sim; var h = g.hud;
            s.S.bill = bill; s.S.billAmount = -1; s.S.overdue = overdue; s.S.billDue = overdue ? 0 : due;
            double full = s.BillFull; s.S.billAmount = Math.Round(full * leftK);
            s.S.runEarn.Clear(); for (int i = 0; i < 6; i++) s.S.runEarn.Add(Math.Round(full * earnK)); s.S.runAvg = full * earnK;
            s.S.cash = Math.Round(full * cashK); s.S.loanN = loans; s.S.debt = loans > 0 ? Math.Round(full * 0.4) : 0;
            foreach (string key in new[] { "b15", "ship1", "ship2", "ship3", "ship4", "ship5", "merch", "shop" }) s.M.flags.Add("dlg:" + key);
            s.Preview(); Clean(g); h.TestSkillsReset(); h.flow = 3; Set(h, "billFxT0", -99f); Set(h, "billOpen", false);
            log.AppendLine("bills: bill " + s.S.bill + " full " + full + " left " + s.BillLeft + " due " + s.BillRunsLeft + " fc " + s.BillForecastCash + " cash " + s.S.cash + " loans " + s.LoansUsed);
        }
        static bool Call(SweepHud h, string m, params object[] a) { var mi = typeof(SweepHud).GetMethod(m, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public); if (mi == null) { log.AppendLine("no method " + m); return false; } mi.Invoke(h, a); return true; }
        static void BillPay(SweepGame g, double amt) { if (!Call(g.hud, "TestBillPay", amt)) g.sim.PayPart(amt); log.AppendLine("pay " + amt + " -> bill " + g.sim.S.bill + " left " + g.sim.BillLeft); }
        static bool BillsTour(SweepGame g, ref double wait)
        {
            var h = g.hud;
            switch (step)
            {
                case 0: SetupBills(g, 2, 0.75, 8, 0.2, 0.3, 0, false); wait = 2.0; break;                // ① 평소 — 여유
                case 1: Shot("01-top"); wait = 0.3; break;
                case 2: SetupBills(g, 2, 0.75, 2, 0.1, 0.3, 1, false); wait = 1.2; break;                // ② 모자람 예상 — 남은 판 2
                case 3: Shot("02-short"); wait = 0.3; break;
                case 4: SetupBills(g, 2, 0.75, 0, 0.1, 0.3, 1, true); wait = 1.2; break;                 // ②b 납부일 — 대출로 완납
                case 5: Shot("02b-overdue"); wait = 0.3; break;
                case 6: SetupBills(g, 2, 0.75, 8, 0.2, 0.6, 1, false); Set(h, "billOpen", true); Call(h, "TestBillPick", 0.25); wait = 1.0; break;   // ③ 납부 창 · 25%
                case 7: Shot("03-paywin"); wait = 0.3; break;
                case 8: BillPay(g, Math.Round(g.sim.BillFull * 0.25)); wait = 0.35; break;             // ③b 일부 납부 순간
                case 9: Shot("03b-partial"); wait = 0.3; break;
                case 10: SetupBills(g, 2, 0.3, 8, 0.2, 0.6, 1, false); wait = 1.0; break;               // ④ 완납 도장
                case 11: BillPay(g, g.sim.BillLeft); wait = 1.6; break;
                case 12: Shot("04-stamp"); wait = 0.3; break;
                case 13: SetupBills(g, 5, 0.2, 6, 0.2, 0.5, 2, false); wait = 1.0; break;               // ⑤ 6차 완납 — 우주선은 내 것
                case 14: BillPay(g, g.sim.BillLeft); wait = 4.2; break;
                case 15: Shot("05-own"); wait = 0.3; break;
                case 16: SetupBills(g, 2, 0.75, 2, 0.1, 0.3, 1, false, true); wait = 1.5; break;        // ⑥ 영어
                case 17: Shot("06-en-short"); wait = 0.3; break;
                case 18: SetupBills(g, 2, 0.75, 8, 0.2, 0.6, 1, false, true); Set(h, "billOpen", true); Call(h, "TestBillPick", 0.25); wait = 1.0; break;
                case 19: Shot("06-en-paywin"); wait = 0.3; break;
                case 20: Set(h, "billOpen", false); Loc.SetLang(false); wait = 0.3; break;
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
        /// <summary>🌌 11-18 특수 무기 셋 (UX_OUT=strange) — 천왕성 판 · 계면까지 열림(특수 칸 3) · 장면마다 그 무기 하나만 가진다</summary>
        static void SetupStrange(SweepGame g)
        {
            Loc.SetLang(false);
            var s = new SweepSim(null, null, 151); g.sim = s;
            int rank = SweepSim.RankOf(SweepSim.OHelio); for (int i = 0; i <= rank; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.bill = rank + 1; s.S.billDue = 9; s.S.runs = 80; s.S.hired = true; s.S.cash = 1e9; s.S.orbit = SweepSim.OUranus; SweepSim.VoyageStart = false;
            foreach (var (id, v) in new[] { ("c_pow", 14), ("c_rad", 6), ("c_spd", 6), ("o_wide", 4), ("w_hub", 1) }) StrL(s, id, v);
            foreach (string key in Flags) s.M.flags.Add(key);
            for (int i = 0; i < SweepSim.PlanetCount; i++) s.M.flags.Add("hint_p" + i);
            s.Preview(); Clean(g); g.autoMode = true; g.hud.GoFlow(2);
            log.AppendLine("strange: zone " + s.ZoneOpen + " max " + s.StrangeMax + " orbit " + s.S.orbit);
        }
        static void StrL(SweepSim s, string id, int v) { int at = SweepSim.NodeAt(id); if (at >= 0) s.S.lv[at] = Math.Min(SweepSim.Nodes[at].max, v); else log.AppendLine("no node " + id); }
        static void StrangeOnly(SweepSim s, int k) { for (int q = 0; q < 3; q++) StrL(s, SweepSim.StrangeNode[q], q == k ? 1 : 0); }
        static bool StrangeTour(SweepGame g, ref double wait)
        {
            var s = g.sim; var h = g.hud;
            switch (step)
            {
                case 0: SetupStrange(g); gfWait = 0; wait = 1.5; break;
                case 1: Clean(g); h.Go(); if (s.R.over && ++gfWait < 8) { step--; wait = 0.5; break; } StrangeOnly(s, -1); Aim(SweepSim.EX + 60, SweepSim.EY - 40); wait = 2.5; break;
                case 2: s.R.fuel = s.R.max = 300; StrangeOnly(s, 0); s.DebugFireStrange(0); wait = 0.55; break;   // 🕳 웜홀 — 열리고 빨아들이는 중
                case 3: { var st = s.Strange; log.AppendLine("worm: on " + st.wOn + " suck " + st.suck.Count + " shots " + st.shots.Count); Shot("w1-worm-suck"); wait = 0.2; break; }
                case 4: { var st = s.Strange; log.AppendLine("worm2: suck " + st.suck.Count + " shots " + st.shots.Count + " eaten " + st.wEaten); Shot("w2-worm-shots"); wait = 4.5; break; }
                case 5: s.R.fuel = s.R.max = 300; StrangeOnly(s, 1); s.DebugFireStrange(1); g.autoMode = false; Aim(s.Strange.sX, s.Strange.sY); wait = 1.2; break;    // ⏸ 정지장 — 모이는 중
                case 6: { var st = s.Strange; log.AppendLine("stop: on " + st.sOn + " pool " + st.sPool.ToString("0") + " left " + st.sT.ToString("0.00")); Shot("w3-stop-hold"); gfWait = 0; wait = 0.05; break; }
                case 7: if (s.Strange.sOn && ++gfWait < 200) { step--; wait = 0.02; break; } wait = 0.06; break;
                case 8: { var sb = new System.Text.StringBuilder("pops:"); foreach (var pp in g.pops) sb.Append(" [" + pp.text + " a" + pp.age.ToString("0.00") + " y" + pp.px.y.ToString("0") + "]"); log.AppendLine(sb.ToString()); Shot("w4-stop-release"); wait = 2.0; break; }
                case 9: s.R.fuel = s.R.max = 300; StrangeOnly(s, 2); s.DebugFireStrange(2); Aim(s.Strange.nX + 30, s.Strange.nY); wait = 3.5; break;     // ✷ 초신성 — 부푸는 중
                case 10: { var st = s.Strange; log.AppendLine("nova: on " + st.nOn + " eat " + st.nEat + "/" + st.nCap + " stage " + st.nStage + " left " + st.nT.ToString("0.00")); Shot("w5-nova-grow"); gfWait = 0; wait = 0.05; break; }
                case 11: if (s.Strange.nOn && ++gfWait < 300) { step--; wait = 0.02; break; } wait = 0.05; break;
                case 12: Shot("w6-nova-burst"); wait = 0.25; break;
                case 13: Shot("w7-nova-ring"); g.autoMode = true; Aim(SweepSim.EX + 60, SweepSim.EY - 40); StrangeOnly(s, 0); s.S.lv[SweepSim.NodeAt(SweepSim.StrangeNode[1])] = 1; s.S.lv[SweepSim.NodeAt(SweepSim.StrangeNode[2])] = 1; wait = 6.0; break;   // 셋 다 가지고 제 시계대로
                case 14: Shot("w8-all-run"); s.R.fuel = 0.05; wait = 3.0; break;
                case 15: if (h.flow != 1) { log.AppendLine("forced OnRunEnd flow=" + h.flow); h.OnRunEnd(); } wait = 4.5; break;
                case 16: { double a = 0; for (int i = 13; i <= 15; i++) a += s.R.dmgBy[i]; log.AppendLine("dmg strange " + a.ToString("0") + " worm " + s.R.dmgBy[13].ToString("0") + " stop " + s.R.dmgBy[14].ToString("0") + " nova " + s.R.dmgBy[15].ToString("0")); Shot("w9-result"); wait = 0.3; break; }
                case 17: SweepGame.TestAim = false; s.S.offer.Clear(); s.S.salvageTickets = 0; Clean(g); h.TestSkillsReset(); h.flow = 3; wait = 1.5; break;
                case 18: Clean(g); h.TestSkillsGo("w_worm"); wait = 0.6; break;
                case 19: Shot("w10-skills-strange"); wait = 0.3; break;
                case 20: SweepSim.VoyageStart = true; wait = 0.1; break;
                default: return false;
            }
            return true;
        }
        /// <summary>🔴 11-18 집속 광선 (UX_OUT=laser) — 토성 판 · 관문 방어막(잡몹) → 청구서 갚아 관문 열림(고정) → 천공광 → 초신성이 관문 피해를 먹고 큼</summary>
        static void SetupLaser(SweepGame g)
        {
            Loc.SetLang(false);
            var s = new SweepSim(null, null, 161); g.sim = s;
            int rank = SweepSim.RankOf(SweepSim.OSaturn); for (int i = 0; i <= rank; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.bill = rank; s.S.billDue = 9; s.S.runs = 60; s.S.hired = true; s.S.cash = 1e9; s.S.orbit = SweepSim.OSaturn; SweepSim.VoyageStart = false;   // 청구서 한 장 모자라 관문은 방어막
            foreach (var (id, v) in new[] { ("c_pow", 4), ("c_rad", 4), ("c_spd", 4), ("o_wide", 4), ("f_laser", 1), ("fl_a", 2), ("fl_b", 2), ("fl_c", 1), ("fl_x", 1) }) StrL(s, id, v);
            foreach (string key in Flags) s.M.flags.Add(key);
            for (int i = 0; i < SweepSim.PlanetCount; i++) s.M.flags.Add("hint_p" + i);
            s.Preview(); Clean(g); g.autoMode = true; g.hud.GoFlow(2);
            log.AppendLine("laser: ship " + s.Ship + " zone " + s.ZoneOpen + " ready " + s.GateReady);
        }
        static void LzLog(SweepSim s, string tag) { var t = s.R.lzTarget; log.AppendLine(tag + ": beaming " + s.LzBeaming + " heat " + s.LzHeat.ToString("0.00") + " halfW " + s.LzHalfW.ToString("0.0") + " gate " + (t != null && t.sig == SweepSim.GateSig) + " awk " + s.R.lzAwkT.ToString("0.0") + " ready " + s.GateReady + " rank " + s.Rank + " side " + SweepGame.DbgLzSide + " drop " + SweepGame.DbgLzDrop + " kink " + SweepGame.DbgLzKink); }
        static void GateHeal(SweepSim s) { foreach (var d in s.R.junk) if (d.sig == SweepSim.GateSig && !d.dead) d.hp = d.max; }   // 촬영 중 관문이 깨져 다음 행성으로 가지 않게
        static bool LaserTour(SweepGame g, ref double wait)
        {
            var s = g.sim; var h = g.hud;
            switch (step)
            {
                case 0: SetupLaser(g); gfWait = 0; wait = 1.5; break;
                case 1: Clean(g); h.Go(); if (s.R.over && ++gfWait < 8) { step--; wait = 0.5; break; } StrangeOnly(s, -1); Aim(SweepSim.EX + 40, SweepSim.EY - 30); wait = 2.4; break;
                case 2: s.R.fuel = s.R.max = 300; LzLog(s, "melt"); Shot("L1-melt"); wait = 0.06; break;   // 잡몹 녹이는 중 (연달아 셋 — 표적 바뀔 때 꺾임)
                case 3: Shot("L1-melt-b"); wait = 0.06; break;
                case 4: Shot("L1-melt-c"); LzLog(s, "melt-c"); wait = 0.1; break;
                case 5: SweepSim.GateBillShield = false; s.R.fuel = s.R.max = 300; { var gj = s.GateJunk; if (gj != null) Aim(gj.x, gj.y); } gfWait = 0; wait = 0.1; break;   // 관문 열림 (촬영 중만 청구서 방어막 끔 · 청구서를 바꾸면 구역이 열려 다음 행성으로 넘어간다) → 자동 고정
                case 6: s.R.fuel = s.R.max = 300; GateHeal(s); if (++gfWait < 110) { step--; wait = 0.02; break; } wait = 0.02; break;
                case 7: LzLog(s, "gate"); Shot("L2-gate-lock"); wait = 0.05; break;
                case 8: s.R.lzAwkT = 3; s.R.lzHeat = SweepSim.LzHeatMax; GateHeal(s); gfWait = 0; wait = 0.02; break;   // ✨ 천공광
                case 9: GateHeal(s); s.R.fuel = s.R.max = 300; if (++gfWait < 25) { step--; wait = 0.02; break; } LzLog(s, "awk"); Shot("L3-awaken"); wait = 0.05; break;
                case 10: s.R.lzAwkT = 0; s.R.fuel = s.R.max = 300; GateHeal(s); { var gj = s.GateJunk; if (gj != null) Aim(gj.x, gj.y); } StrangeOnly(s, 2); { var gj = s.GateJunk; if (gj != null) gj.hp = gj.max = 8000; } gfWait = 0; wait = 0.2; break;   // 촬영용 관문 체력 (×999 층이라 한 입 단위가 너무 컸다)   // ✷ 초신성 — 관문 곁에서 관문 피해를 먹는다
                case 11: s.R.fuel = s.R.max = 300; GateHeal(s); if (gfWait == 0) s.DebugFireStrange(2); { var st = s.Strange; if (st.nOn && st.nStage < 3 && ++gfWait < 300) { step--; wait = 0.02; break; } } wait = 0.02; break;
                case 12: { var st = s.Strange; log.AppendLine("nova-gate: fed " + st.nGateFed.ToString("0") + " on " + st.nOn + " eat " + st.nEat + "/" + st.nCap + " stage " + st.nStage + " left " + st.nT.ToString("0.00")); Shot("L4-nova-gate"); wait = 0.45; break; }
                case 13: Shot("L5-nova-burst"); wait = 0.3; break;
                case 14: SweepSim.VoyageStart = true; SweepSim.GateBillShield = true; wait = 0.1; break;
                default: return false;
            }
            return true;
        }
        /// <summary>🎒 11-20 장비 화면 (UX_OUT=gear…) — 소행성대 다음 케레스까지 · 보조 칸 2 (셋째는 목성) · 주포 · 보조 · 부품 다섯 장착 + 보관함 스물몇 개. 새 HUD 이름은 리플렉션 (전 코드에서도 같은 장면)</summary>
        static GearItem gNew, gLeg, gBreak, gEnh; static readonly System.Collections.Generic.List<int> gFuse = new System.Collections.Generic.List<int>();
        static void SetupGear(SweepGame g, bool en = false)
        {
            Loc.SetLang(en);
            var s = new SweepSim(null, null, 170); g.sim = s;
            int rank = 4; for (int i = 0; i <= rank; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.orbit = SweepSim.OrbitOrder[rank]; s.S.hired = true; s.S.bill = 3; s.S.billDue = 6; s.S.runs = 30; s.S.runAvg = 2e5; s.S.cash = 3e6;
            foreach (var (id, v) in new[] { ("c_pow", 8), ("c_rad", 4), ("v_volley", 2), ("d_n", 2), ("o_wide", 3), ("c_spd", 3) }) StrL(s, id, v);
            foreach (string key in Flags) s.M.flags.Add(key);
            foreach (string key in new[] { "b3", "st1118_form_buy", "st1118_drone_buy", "st1118_awake_buy", "st1118_small_target", "st1118_rover_bay", "st1118_form_tease", "st1118_form_condition", "st1118_one_run", "merch", "shop" }) s.M.flags.Add("dlg:" + key);
            for (int i = 0; i < SweepSim.PlanetCount; i++) s.M.flags.Add("hint_p" + i);
            s.S.gear.Clear(); s.S.gearInbox.Clear(); s.S.gearChoices.Clear(); s.S.gearDrops.Clear(); for (int i = 0; i < 9; i++) s.S.gearEquipped[i] = 0; s.S.gearChoiceAt = 9;
            GearItem Mk(int kind, int rar, int lvl, int enh, int slot = -1) { var it = s.GearCreate(kind, rar, lvl); it.enhance = enh; it.isNew = false; s.GearReceive(it); if (slot >= 0 && !s.GearEquip(it.id, slot)) log.AppendLine("equip fail " + kind + " → " + slot); return it; }
            Mk(5, 1, 3, 4, 0); Mk(6, 2, 2, 3, 1); Mk(7, 1, 1, 0, 2);
            Mk(13, 1, 3, 2, 4); Mk(14, 0, 2, 0, 5); Mk(15, 1, 2, 1, 6); Mk(16, 0, 1, 0, 7); Mk(17, 2, 4, 5, 8);
            gNew = Mk(1, 2, 4, 7); gNew.isNew = true; Mk(0, 0, 1, 0); gLeg = Mk(3, 3, 5, 2); gLeg.isNew = true; Mk(2, 1, 3, 0);
            var v1 = Mk(8, 1, 4, 0); v1.isNew = true; Mk(9, 0, 2, 0); Mk(10, 1, 3, 1); gBreak = Mk(12, 2, 5, 10); Mk(6, 0, 1, 0); Mk(11, 3, 5, 0);
            var p1 = Mk(13, 2, 5, 3); p1.isNew = true; Mk(13, 0, 4, 0); Mk(17, 3, 5, 1); Mk(17, 1, 3, 0); var lk = Mk(17, 1, 4, 0); lk.locked = true; Mk(17, 0, 5, 0); Mk(17, 0, 2, 0);
            Mk(14, 1, 4, 0); Mk(15, 2, 4, 0); Mk(16, 1, 5, 0); Mk(16, 0, 3, 0);
            gEnh = Mk(10, 2, 4, 5);
            gFuse.Clear(); gFuse.Add(Mk(14, 1, 3, 0).id); gFuse.Add(Mk(14, 1, 4, 0).id); gFuse.Add(Mk(14, 1, 5, 0).id); gFuse.Add(Mk(14, 1, 2, 0).id);
            s.Preview(); Clean(g); g.hud.TestSkillsReset(); g.hud.flow = 3;
            log.AppendLine("gear: zone " + s.ZoneOpen + " wmax " + s.WeaponMax + " items " + s.S.gear.Count + " open " + s.GearWorkshopOpen + " main " + s.GearMain?.kind);
        }
        static void Quiet(SweepGame g) { foreach (string key in new[] { "voy1", "voy2", "voy3", "fuel", "gate", "bay", "chain", "news", "pro", "pro1", "pro2" }) g.sim.M.flags.Add("dlg:" + key); g.hud.DlgReset(); Set(g.hud, "dlgId", null); }
        static void StarterUp(SweepGame g, bool en)
        {
            Loc.SetLang(en); var s2 = new SweepSim(null, null, 171); g.sim = s2; s2.S.hired = true;
            foreach (string key in Flags) s2.M.flags.Add(key);
            foreach (string key in new[] { "b3", "st1118_form_buy", "st1118_drone_buy", "st1118_awake_buy", "st1118_small_target", "st1118_rover_bay", "st1118_form_tease", "st1118_form_condition", "st1118_one_run", "merch", "shop", "pro", "pro1", "pro2", "bay", "chain", "fuel", "gate", "news", "stock" }) s2.M.flags.Add("dlg:" + key);
            s2.Preview(); Clean(g); Set(g.hud, "starterMainUp", true); g.hud.GoFlow(2);
        }
        static bool GearTour(SweepGame g, ref double wait)
        {
            var h = g.hud; var s = g.sim;
            bool T(string m, params object[] a) => Call(h, m, a);
            switch (step)
            {
                case 0: SetupGear(g); wait = 2.0; break;
                case 1: Shot("01-skills"); wait = 0.3; break;
                case 2: Call(h, "SkSetTab", 1); wait = 0.6; break;
                case 3: Shot("02-skills-weapons"); wait = 0.3; break;
                case 4: s.MerchantArrive(); h.flow = 5; wait = 1.5; break;
                case 5: Shot("03-shop"); wait = 0.3; break;
                case 6: h.flow = 3; if (!T("TestGear", 0, 0, gNew.id)) return false; wait = 1.0; break;   // 아래는 장비 화면이 생긴 뒤만
                case 7: Shot("10-gear-main"); wait = 0.3; break;
                case 8: T("TestGear", 0, 1, 0); wait = 0.6; break;
                case 9: Shot("11-gear-sub"); wait = 0.3; break;
                case 10: T("TestGear", 0, 6, 0); wait = 0.6; break;
                case 11: Shot("12-gear-part"); wait = 0.3; break;
                case 12: T("TestGear", 0, 0, gLeg.id); wait = 0.6; break;
                case 13: Shot("13-gear-compare-legend"); wait = 0.3; break;
                case 14: T("TestGear", 0, 6, 0); T("TestGearMulti", 3); wait = 0.6; break;
                case 15: Shot("14-gear-multi"); wait = 0.3; break;
                case 16: T("TestGear", 1, 0, gEnh.id); wait = 0.6; break;
                case 17: Shot("20-enhance"); wait = 0.3; break;
                case 18: T("TestGearEnhanceFx", true); wait = 0.85; break;
                case 19: Shot("21-enhance-ok"); wait = 0.3; break;
                case 20: T("TestGearEnhanceFx", false); wait = 0.25; break;
                case 21: Shot("22a-fail-bounce"); wait = 0.2; break;
                case 22: Shot("22b-fail-word"); wait = 0.3; break;
                case 23: T("TestGear", 1, 0, gBreak.id); wait = 0.6; break;
                case 24: Shot("23-break"); wait = 0.3; break;
                case 25: T("TestGearBreak"); wait = 1.0; break;
                case 26: Shot("24-break-fx"); wait = 0.3; break;
                case 27: T("TestGear", 2, 0, gNew.id); T("TestGearReforgeLine", 0); wait = 0.6; break;
                case 28: Shot("30-reforge"); wait = 0.3; break;
                case 29: T("TestGearReforgeRoll"); wait = 0.6; break;
                case 30: Shot("31-reforge-spin"); wait = 1.5; break;
                case 31: Shot("32-reforge-pick"); wait = 0.4; break;
                case 32: T("TestGearReforgeKeep"); T("TestGear", 3, 0, 0); T("TestGearFuseAdd", gFuse.ToArray()); wait = 0.6; break;
                case 33: Shot("40-fuse"); wait = 0.3; break;
                case 34: T("TestGearFuse", true); wait = 1.1; break;
                case 35: Shot("41-fuse-suck"); wait = 1.7; break;
                case 36: Shot("42-fuse-ok"); wait = 0.3; break;
                case 37: T("TestGearFxEnd"); T("TestGear", 4, 0, 0); wait = 0.8; break;
                case 38: Shot("50-box"); wait = 0.3; break;
                case 39: T("TestGearDeal", new[] { 0, 1, 0, 2, 0, 1, 3, 0, 2, 1 }, true); wait = 0.5; break;
                case 40: Shot("51-box-shake"); wait = 2.4; break;
                case 41: Shot("52-box-deal"); wait = 0.3; break;
                case 42: T("TestGearOpenAll"); wait = 4.0; break;
                case 43: Shot("53-box-open-gold"); wait = 2.6; break;
                case 44: Shot("54-box-open-end"); wait = 0.3; break;
                case 45: T("TestGearFxEnd"); T("TestGearFill"); T("TestGear", 6, 0, 0); wait = 0.8; break;
                case 46: Shot("60-full"); wait = 0.3; break;
                case 47: T("TestGearClose"); SetupGear(g); T("TestGearChoice"); h.GoFlow(2); wait = 1.6; break;
                case 48: Shot("61-choice"); wait = 0.3; break;
                case 49: T("TestGearClose"); SetupGear(g); T("TestGearDrop"); h.GoFlow(2); wait = 2.2; break;
                case 50: Shot("62-drop"); wait = 0.3; break;
                case 51: T("TestGearClose"); SetupGear(g); wait = 1.2; break;
                case 52: Shot("70-skills"); wait = 0.3; break;
                case 53: Call(h, "SkSetTab", 1); wait = 0.6; break;
                case 54: Shot("71-skills-weapons"); wait = 0.3; break;
                case 55: g.sim.MerchantArrive(); h.flow = 5; wait = 1.2; break;
                case 56: Shot("72-shop"); wait = 0.3; break;
                case 57: SetupGear(g, true); T("TestGear", 0, 0, gNew.id); wait = 1.2; break;
                case 58: Shot("80-en-gear"); wait = 0.3; break;
                case 59: T("TestGear", 1, 0, gBreak.id); wait = 0.6; break;
                case 60: Shot("81-en-break"); wait = 0.3; break;
                case 61: T("TestGear", 4, 0, 0); wait = 0.6; break;
                case 62: Shot("82-en-box"); wait = 0.3; break;
                case 63: Loc.SetLang(false); SetupGear(g); T("TestGear", 0, 0, gLeg.id); wait = 1.2; break;
                case 64: Shot("90-carry-on"); wait = 0.5; break;   // 11-20 강화 옮기기 단추 켬
                case 65: T("TestGear", 0, 0, gLeg.id); Set(h, "gearCarry", false); wait = 0.8; break;
                case 66: Set(h, "gearCarry", false); Shot("91-carry-off"); wait = 0.5; break;   // 끔
                case 67: Set(h, "gearCarry", true); T("TestGear", 1, 0, gBreak.id); T("TestGearBreak"); wait = 1.5; break;
                case 68: T("TestGearFxEnd"); T("TestGear", 1, 0, gBreak.id); wait = 1.0; break;
                case 69: Shot("92-break-after-enh"); wait = 0.5; break;   // 돌파 뒤 강화 탭 위력
                case 70: T("TestGear", 0, 1, gBreak.id); wait = 1.0; break;
                case 71: Shot("93-break-after-list"); wait = 0.5; break;
                case 72: T("TestGearClose"); SetupGear(g); T("TestGearFill"); T("TestGear", 6, 0, 0); wait = 1.2; break;
                case 73: Shot("94-full-discard"); wait = 0.5; break;
                case 74: T("TestGearClose"); SetupGear(g); T("TestGear", 4, 0, 0); wait = 1.2; break;
                case 75: Shot("95-box-legend-hint"); wait = 0.5; break;
                case 76: Set(h, "starterMainUp", false); T("TestGearClose"); StarterUp(g, false); wait = 1.5; break;
                case 77: Shot("96-starter-main"); wait = 0.5; break;
                case 78: Set(h, "starterMainUp", false); T("TestGearClose"); SetupGear(g, true); T("TestGear", 4, 0, 0); wait = 1.2; break;
                case 79: Shot("97-en-box-legend"); wait = 0.5; break;
                case 80: T("TestGearClose"); StarterUp(g, true); wait = 1.5; break;
                case 81: Shot("98-en-starter-main"); wait = 0.5; break;
                case 82: Set(h, "starterMainUp", false); T("TestGearClose"); SetupGear(g); Quiet(g); { var s9 = g.sim; var dr = s9.GearCreate(12, 2, 4); dr.isNew = true; s9.GearReceive(dr); s9.LastGearRunDrops.Clear(); s9.LastGearRunDrops.Add(dr); } h.OnRunEnd(); wait = 4.5; break;
                case 83: Shot("99-result-drop"); wait = 0.5; break;
                case 84: Set(h, "starterMainUp", false); SetupBills(g, 5, 1.0, 3, 0.2, 0.1, 0, false); Quiet(g); h.GoFlow(2); wait = 2.0; break;
                case 85: Shot("100-bill6-short"); wait = 0.5; break;
                case 86: Loc.SetLang(false); wait = 0.2; break;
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
                if (SessionState.GetString(SubKey, "shots").StartsWith("laser"))
                {
                    if (!LaserTour(g, ref wait)) { File.WriteAllText(Path.Combine(Output, "complete.txt"), log + "Ux capture done. Save disabled.\n"); Finish(0); return; }
                    step++; next = EditorApplication.timeSinceStartup + wait; return;
                }
                if (SessionState.GetString(SubKey, "shots").StartsWith("strange"))
                {
                    if (!StrangeTour(g, ref wait)) { File.WriteAllText(Path.Combine(Output, "complete.txt"), log + "Ux capture done. Save disabled.\n"); Finish(0); return; }
                    step++; next = EditorApplication.timeSinceStartup + wait; return;
                }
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
                if (SessionState.GetString(SubKey, "shots").StartsWith("gear"))
                {
                    if (!GearTour(g, ref wait)) { File.WriteAllText(Path.Combine(Output, "complete.txt"), log + "Ux capture done. Save disabled.\n"); Finish(0); return; }
                    step++; next = EditorApplication.timeSinceStartup + wait; return;
                }
                if (SessionState.GetString(SubKey, "shots").StartsWith("bills"))
                {
                    if (!BillsTour(g, ref wait)) { File.WriteAllText(Path.Combine(Output, "complete.txt"), log + "Ux capture done. Save disabled.\n"); Finish(0); return; }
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
