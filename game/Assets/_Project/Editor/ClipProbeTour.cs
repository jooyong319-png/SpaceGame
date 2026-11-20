#if UNITY_EDITOR
using System.Collections.Generic;
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.EditorTools
{
    /// <summary>
    /// 🔍 글자 잘림 검사 한 바퀴 (09-28 리팩토링) — 한국어 · 영어로 모든 화면을 돌며 SweepHud.Probe 가 찾은
    /// 「칸보다 넓거나 높아 잘리는 글자」를 Builds/clip_probe.txt 에 남긴다. 저장(sweep.*)과 언어 설정은 돌려놓는다.
    /// 로비 · 설정 · 조종실 · 트리 칸 설명 전부 · 가게 카드 · 증권 · 격납고 배 전부 · 영구 강화 · 복권 · 대출 · 신문 · 1면 · 대사 전 장면 · 엔딩.
    /// </summary>
    [InitializeOnLoad]
    public static class ClipProbeTour
    {
        const string Active = "salvage.clipprobe.active", Finished = "salvage.clipprobe.finished", Batch = "salvage.clipprobe.batch", OldLanguage = "salvage.clipprobe.oldlang";
        static int f, oldLang, step, lastFrame; static List<System.Action<SweepGame>> acts; static bool built, batch;
        public static string OutPath => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(Application.dataPath)), "Builds", "clip_probe.txt");
        public static bool Running { get; private set; }

        const string Hold = "probe.hold.";
        static readonly string[] Keys = { "sweep.state", "sweep.meta", "sweep.state.good", "sweep.meta.good", "orbit.lastTile" };

        static ClipProbeTour()
        {
            if (!SessionState.GetBool(Active, false)) return;
            oldLang = SessionState.GetInt(OldLanguage, -1);
            batch = SessionState.GetBool(Batch, false);
            Running = true;
            EditorApplication.update -= Step; EditorApplication.update += Step;
        }

        [MenuItem("SalvageRun/글자 잘림 검사 (한 · 영 전 화면)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying || Running) { Debug.Log("[잘림 검사] 플레이 중이라 건너뜀"); return; }
            // 11-01 검사가 넣는 시험 값(legend 12 · bestDepth 56789)이 사장님 저장에 남았다 — 중간에 끊긴 뒤 다시 돌면 더러운 값을 백업으로 덮었다. 전용 키는 비어 있을 때만 받는다
            if (PlayerPrefs.HasKey(Hold + "sweep.meta")) Debug.LogWarning("[잘림 검사] 지난 검사가 끊겼다 — 그때 백업을 그대로 쓴다");
            else foreach (var k in Keys) PlayerPrefs.SetString(Hold + k, PlayerPrefs.GetString(k, ""));
            oldLang = PlayerPrefs.GetInt(LocBoot.Key, -1);
            SessionState.SetInt(OldLanguage, oldLang);
            PlayerPrefs.SetInt(LocBoot.Key, 0); PlayerPrefs.Save();
            f = 0; step = -1; built = false; acts = null; Running = true;
            SessionState.SetBool(Active, true); SessionState.SetBool(Finished, false);
            if (System.IO.File.Exists(OutPath)) System.IO.File.Delete(OutPath);
            EditorApplication.update -= Step; EditorApplication.update += Step;
            EditorApplication.EnterPlaymode();
        }

        public static void RunBatch()
        {
            batch = true;
            SessionState.SetBool(Batch, true);
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            AspectTour.SetSize(1280, 720);
            Run();
            if (!Running) { SessionState.SetBool(Batch, false); EditorApplication.Exit(1); }
        }

        static void Field(SweepHud h, string name, object value)
        {
            var field = typeof(SweepHud).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null) throw new MissingFieldException(typeof(SweepHud).Name, name);
            field.SetValue(h, value);
        }

        static void Node(SweepSim s, string id, int value)
        {
            int at = SweepSim.NodeAt(id);
            if (at >= 0) s.S.lv[at] = Math.Min(SweepSim.Nodes[at].max, value);
        }

        static readonly string[] ProbeFlags = { "dlg:bay", "dlg:shop", "dlg:stock", "dlg:fuel", "dlg:gate", "tour:done", "g:yoon0", "dlg:pro1", "dlg:pro2", "dlg:b3", "dlg:st1118_form_buy", "dlg:st1118_drone_buy", "dlg:st1118_awake_buy", "dlg:st1118_small_target", "dlg:st1118_rover_bay", "dlg:st1118_form_tease", "dlg:st1118_form_condition", "dlg:st1118_one_run", "dlg:merch" };
        static void NewScreen(SweepGame g, int seed)
        {
            g.sim = new SweepSim(null, null, seed);
            foreach (string flag in ProbeFlags) g.sim.M.flags.Add(flag);
            for (int i = 0; i < SweepSim.PlanetCount; i++) g.sim.M.flags.Add("hint_p" + i);
            var h = g.hud; h.TestGearClose(); h.DlgReset(); h.lobby = false; h.settingsOpen = false; h.newsOpen = false; h.loanOpen = false; h.lottoOpen = false; h.billOpen = false;
            Field(h, "tutId", null); Field(h, "dlgId", null); Field(h, "hireOpen", false); Field(h, "starterMainUp", false);
        }

        static GearItem gearNew, gearLeg, gearBreak, gearEnh;
        static readonly List<int> fuseIds = new List<int>();
        static void GearScene(SweepGame g)
        {
            NewScreen(g, 170); var s = g.sim;
            for (int i = 0; i <= 4; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.orbit = SweepSim.OrbitOrder[4]; s.S.hired = true; s.S.bill = 3; s.S.billDue = 6; s.S.runs = 30; s.S.runAvg = 2e5; s.S.cash = 3e6;
            foreach (var (id, v) in new[] { ("c_pow", 8), ("c_rad", 4), ("v_volley", 2), ("d_n", 2), ("o_wide", 3), ("c_spd", 3) }) Node(s, id, v);
            s.S.gear.Clear(); s.S.gearInbox.Clear(); s.S.gearChoices.Clear(); s.S.gearDrops.Clear(); for (int i = 0; i < 9; i++) s.S.gearEquipped[i] = 0; s.S.gearChoiceAt = 9;
            GearItem Mk(int kind, int rar, int lvl, int enh, int slot = -1) { var it = s.GearCreate(kind, rar, lvl); it.enhance = enh; it.isNew = false; s.GearReceive(it); if (slot >= 0) s.GearEquip(it.id, slot); return it; }
            Mk(5, 1, 3, 4, 0); Mk(6, 2, 2, 3, 1); Mk(7, 1, 1, 0, 2);
            Mk(13, 1, 3, 2, 4); Mk(14, 0, 2, 0, 5); Mk(15, 1, 2, 1, 6); Mk(16, 0, 1, 0, 7); Mk(17, 2, 4, 5, 8);
            gearNew = Mk(1, 2, 4, 7); gearNew.isNew = true; Mk(0, 0, 1, 0); gearLeg = Mk(3, 3, 5, 2); gearLeg.isNew = true; Mk(2, 1, 3, 0);
            var v1 = Mk(8, 1, 4, 0); v1.isNew = true; Mk(9, 0, 2, 0); Mk(10, 1, 3, 1); gearBreak = Mk(12, 2, 5, 10); Mk(6, 0, 1, 0); Mk(11, 3, 5, 0);
            var p1 = Mk(13, 2, 5, 3); p1.isNew = true; Mk(13, 0, 4, 0); Mk(17, 3, 5, 1); Mk(17, 1, 3, 0); var locked = Mk(17, 1, 4, 0); locked.locked = true; Mk(17, 0, 5, 0); Mk(17, 0, 2, 0);
            Mk(14, 1, 4, 0); Mk(15, 2, 4, 0); Mk(16, 1, 5, 0); Mk(16, 0, 3, 0); gearEnh = Mk(10, 2, 4, 5);
            fuseIds.Clear(); fuseIds.Add(Mk(14, 1, 3, 0).id); fuseIds.Add(Mk(14, 1, 4, 0).id); fuseIds.Add(Mk(14, 1, 5, 0).id); fuseIds.Add(Mk(14, 1, 2, 0).id);
            s.Preview(); g.hud.TestSkillsReset(); g.hud.flow = 3;
        }

        static void StarterScene(SweepGame g)
        {
            NewScreen(g, 171); g.sim.S.hired = true; g.sim.Preview(); g.hud.GoFlow(2); Field(g.hud, "starterMainUp", true);
        }

        static void BillsScene(SweepGame g, int bill, double leftK, int due, double earnK, double cashK, int loans, bool overdue, bool cockpit = false)
        {
            NewScreen(g, 121); var s = g.sim; var h = g.hud;
            for (int i = 0; i <= 3; i++) s.S.planets |= 1 << SweepSim.OrbitOrder[i];
            s.S.orbit = SweepSim.OrbitOrder[3]; s.S.hired = true; s.S.runs = 16;
            foreach (var (id, v) in new[] { ("c_pow", 9), ("c_rad", 6), ("c_spd", 2), ("c_fuel", 7), ("o_wide", 3), ("e_val", 4), ("e_vault", 1), ("f_missile", 1), ("w_hub", 1), ("w_orb", 1), ("d_n", 1), ("c_find", 1) }) Node(s, id, v);
            s.S.parts[0] = 0; s.S.parts[2] = 1; s.S.bill = bill; s.S.billAmount = -1; s.S.overdue = overdue; s.S.billDue = overdue ? 0 : due;
            double full = s.BillFull; s.S.billAmount = Math.Round(full * leftK);
            s.S.runEarn.Clear(); for (int i = 0; i < 6; i++) s.S.runEarn.Add(Math.Round(full * earnK)); s.S.runAvg = full * earnK;
            s.S.cash = Math.Round(full * cashK); s.S.loanN = loans; s.S.debt = loans > 0 ? Math.Round(full * 0.4) : 0;
            foreach (string key in new[] { "b15", "ship1", "ship2", "ship3", "ship4", "ship5" }) s.M.flags.Add("dlg:" + key);
            s.Preview(); h.TestSkillsReset(); h.flow = cockpit ? 2 : 3; Field(h, "billFxT0", -99f);
        }

        static void AddNewScreens()
        {
            acts.Add(GearScene);
            for (int tab = 0; tab < 7; tab++) { int t = tab; acts.Add(g => g.hud.TestGear(0, t, t == 0 ? gearNew.id : 0)); }
            acts.Add(g => g.hud.TestGear(0, 0, gearLeg.id));
            acts.Add(g => { g.hud.TestGear(0, 6, 0); g.hud.TestGearMulti(3); });
            acts.Add(g => g.hud.TestGear(1, 0, gearEnh.id));
            acts.Add(g => g.hud.TestGear(1, 0, gearBreak.id));
            acts.Add(g => { g.hud.TestGear(2, 0, gearNew.id); g.hud.TestGearReforgeLine(0); g.hud.TestGearReforgeRoll(); });
            for (int i = 0; i < 35; i++) acts.Add(g => { });
            acts.Add(g => { g.hud.TestGearReforgeKeep(); g.hud.TestGear(3, 0, 0); g.hud.TestGearFuseAdd(fuseIds.ToArray()); });
            acts.Add(g => g.hud.TestGearFuse(true));
            acts.Add(g => { g.hud.TestGearFxEnd(); g.hud.TestGear(4, 0, 0); });
            acts.Add(g => { g.sim.MerchantArrive(); g.hud.TestGear(4, 0, 0); });
            foreach (int n in new[] { 1, 5, 10 }) { int count = n; acts.Add(g => { g.hud.TestGearClose(); int[] rars = new int[count]; for (int i = 0; i < count; i++) rars[i] = i % 4; g.hud.TestGearDeal(rars, true); }); for (int i = 0; i < 42; i++) acts.Add(g => { }); acts.Add(g => g.hud.TestGearOpenAll()); for (int i = 0; i < 150; i++) acts.Add(g => { }); }
            acts.Add(g => { g.hud.TestGearFxEnd(); g.hud.TestGearFill(); g.hud.TestGear(6, 0, 0); });
            acts.Add(g => { g.hud.TestGearClose(); StarterScene(g); });
            acts.Add(g => { g.hud.TestGearClose(); GearScene(g); g.hud.TestGearChoice(); g.hud.GoFlow(2); });
            acts.Add(g => { g.hud.TestGearClose(); GearScene(g); var s = g.sim; var drop = s.GearCreate(12, 2, 4); drop.isNew = true; s.GearReceive(drop); s.LastGearRunDrops.Clear(); s.LastGearRunDrops.Add(drop); g.hud.OnRunEnd(); });
            for (int i = 0; i < 40; i++) acts.Add(g => { });
            acts.Add(g => { g.hud.TestGearClose(); GearScene(g); g.hud.TestGearFill(); g.hud.TestGear(6, 0, 0); });
            acts.Add(g => { g.hud.TestGearClose(); BillsScene(g, 2, 0.75, 8, 0.2, 0.3, 0, false); });
            acts.Add(g => BillsScene(g, 2, 0.75, 2, 0.1, 0.3, 1, false));
            acts.Add(g => { BillsScene(g, 2, 0.75, 8, 0.2, 0.6, 1, false); g.hud.billOpen = true; g.hud.TestBillPick(0.25); });
            acts.Add(g => { g.hud.TestBillPay(Math.Round(g.sim.BillFull * 0.25)); });
            acts.Add(g => { BillsScene(g, 2, 0.75, 0, 0.1, 0.3, 1, true); g.hud.billOpen = true; });
            acts.Add(g => { BillsScene(g, 5, 0.2, 6, 0.2, 0.5, 2, false); g.hud.billOpen = true; });
            acts.Add(g => { BillsScene(g, 2, 0.3, 8, 0.2, 0.6, 1, false); g.hud.TestBillPay(g.sim.BillLeft); });
            for (int i = 0; i < 35; i++) acts.Add(g => { });
            acts.Add(g => { BillsScene(g, 5, 0.2, 6, 0.2, 0.5, 2, false); g.hud.TestBillPay(g.sim.BillLeft); });
            for (int i = 0; i < 100; i++) acts.Add(g => { });
            acts.Add(g => BillsScene(g, 5, 0.75, 2, 0.1, 0.3, 1, false, true));
        }

        static void Close(SweepGame g)
        {
            var h = g.hud; h.settingsOpen = false; h.newsOpen = false; h.loanOpen = false; h.TestOpen("front", false); h.TestBuyAsk(-1);
            h.TestTip = -1; h.testShopTip = -1; g.sim.M.careerOpen = false; h.lobby = false; foreach (var tf in new[] { "dlg:bay", "dlg:stock", "tour:done" }) if (!g.sim.M.flags.Contains(tf)) g.sim.M.flags.Add(tf);   // 11-04 첫 입장 튜토리얼이 뜨면 검사 화면을 가린다
        }

        static void Build()
        {
            acts = new List<System.Action<SweepGame>>();
            string[] scenes = { "pro", "pro2", "re1", "re2", "shop", "news", "fuel", "ev0", "ev1", "ev2", "ev3", "ev4", "ev4b", "gate", "chain", "b1", "b2", "b3", "b4", "b5", "b6", "b7", "b8", "b9", "b10", "b11", "b12" };
            for (int lang = 0; lang < 2; lang++)
            {
                int L = lang;
                acts.Add(g => { LocBoot.Apply(L); Close(g); g.hud.lobby = true; });
                acts.Add(g => { g.hud.lobby = true; g.hud.TestSettings(); });
                acts.Add(g =>
                {
                    Close(g); g.hud.flow = 2; g.sim.S.overdue = false;
                    foreach (var id in new[] { "e_shop", "a_open" }) { int i = SweepSim.NodeAt(id); g.sim.S.lv[i] = 1; }
                    g.sim.MerchantArrive();                                       // 🧳 10-10 가게는 상인이 와 있을 때만
                });
                acts.Add(g => { Close(g); g.hud.flow = 2; g.hud.TestSettings(); });
                acts.Add(g => { Close(g); g.hud.flow = 3; });
                for (int k = 0; k < 400; k++) { int kk = k; acts.Add(g => { g.hud.flow = 3; g.hud.TestTip = kk < g.hud.TileCount ? kk : -1; }); }
                // 🛠 10-10 배마다 바뀌는 세 칸(위력 · 범위 · 증폭) 설명 — 검사는 타고 있는 배 하나로만 돌았다
                for (int sh = 0; sh < SweepSim.Ships.Length; sh++)
                    foreach (var nid in new[] { "c_pow", "c_rad", "c_spd" })
                    {
                        int ss = sh; string id = nid;
                        acts.Add(g => { foreach (var pid in new[] { "c_pow", "c_rad" }) { int pi = SweepSim.NodeAt(pid); if (g.sim.S.lv[pi] < 1) g.sim.S.lv[pi] = 1; } g.sim.M.shipsOwned |= 1 << ss; g.sim.M.ship = ss; g.hud.flow = 3; g.hud.TestTip = g.hud.TileOf(id); });   // 앞 칸을 사 둬야 범위 · 증폭 칸이 보인다
                        acts.Add(g => { });
                    }
                acts.Add(g => { g.sim.M.ship = 0; g.hud.TestTip = -1; });
                acts.Add(g => { Close(g); g.sim.S.merchant = true; g.hud.flow = 2; }); acts.Add(g => { });   // 🧳 조종실 상인 띠
                acts.Add(g => { Close(g); g.sim.S.merchant = false; g.hud.flow = 2; }); acts.Add(g => { });   // 🛒 10-10 밤 평소 가게(상인 없는 날) — 조종실 탭 · 가게 머리
                acts.Add(g => { Close(g); g.sim.S.merchant = false; g.hud.flow = 5; }); acts.Add(g => { });
                acts.Add(g => { Close(g); g.sim.S.merchant = true; g.hud.flow = 5; });
                for (int k = 0; k < 6; k++) { int kk = k; acts.Add(g => { g.hud.flow = 5; g.hud.testShopTip = kk; }); }
                acts.Add(g => { g.hud.testShopTip = -1; g.hud.TestBuyAsk(0); });
                for (int s = 0; s < SweepSim.Ships.Length; s++) { int ss = s; acts.Add(g => { Close(g); g.sim.M.careerOpen = true; g.hud.TestHangar(0, ss); }); }
                acts.Add(g => { g.sim.M.careerOpen = true; g.hud.TestHangar(1, 0); });
                acts.Add(g => { Close(g); g.hud.flow = 2; g.hud.TestLotto(3); }); acts.Add(g => { });   // 🎟 10-16 미리보기 · 넘기기 화면
                acts.Add(g => { Close(g); g.hud.flow = 2; g.hud.TestLotto(0); });
                acts.Add(g => g.hud.TestLotto(1));
                acts.Add(g => g.hud.TestLotto(2));
                foreach (int rk in new[] { 0, 3, 7, -1 }) { int rr = rk; acts.Add(g => g.hud.TestLottoWin(rr, 9)); acts.Add(g => { }); }   // 🎟 10-10 TestLotto 는 돈이 모자라면 안 사져 긁은 · 당첨 장면을 못 봤다
                acts.Add(g => { Close(g); g.hud.flow = 2; g.hud.loanOpen = true; });
                acts.Add(g => { Close(g); g.hud.flow = 2; g.hud.newsOpen = true; });
                acts.Add(g => { Close(g); g.hud.flow = 2; g.hud.TestOpen("front", true); });
                // 🧭 10-10 검사가 한 번도 안 쓰던 화면 — 항로 다이얼 12칸(행성 다 연 채로) · 파산 경고 · 유리창 · 할부 계약서(서명 전 · 서명)
                for (int q = 0; q < SweepSim.OrbitOrder.Length; q++) { int qq = q; acts.Add(g => { Close(g); g.hud.flow = 2; int pl = 0; for (int i = 1; i < SweepSim.OrbitOrder.Length; i++) pl |= 1 << SweepSim.OrbitOrder[i]; g.sim.S.planets = pl; g.sim.S.orbit = SweepSim.OrbitOrder[qq]; g.hud.TestRoute(-1); }); }   // 열린 행성은 다이얼을 넘기면 궤도가 바로 바뀐다 — 칸만 옮기면 지금 궤도로 돌아갔다
                acts.Add(g => { g.sim.S.planets = 0; g.sim.S.orbit = SweepSim.OrbitOrder[0]; g.sim.S.overdue = true; g.hud.TestOpen("bank", false); }); acts.Add(g => { });   // 파산 경고 · 유리창은 파산할 수 있을 때(납부일)만 그려진다
                acts.Add(g => { g.sim.S.overdue = true; g.hud.TestOpen("bank", true); }); acts.Add(g => { });
                acts.Add(g => { g.sim.S.overdue = true; g.hud.TestOpen("bank", false); g.hud.TestOpen("glass", true); }); acts.Add(g => { });
                acts.Add(g => { g.hud.TestOpen("glass", false); g.sim.S.overdue = false; g.hud.TestHire(false); }); acts.Add(g => { });
                acts.Add(g => g.hud.TestSign()); acts.Add(g => { });
                acts.Add(g => g.hud.TestHireClose());
                foreach (var sc in scenes)
                {
                    string id = sc; acts.Add(g => { Close(g); g.hud.flow = 2; g.hud.TestDlg(id); });
                    for (int i = 0; i < 12; i++) { int ii = i; acts.Add(g => g.hud.TestDlgLine(ii)); }
                }
                for (int e = 0; e < 4; e++) { int ee = e; acts.Add(g => { Close(g); g.hud.TestEnd(ee); }); }
                acts.Add(g => g.hud.TestEnd(-1));
                // 📻 무전 — 모든 줄을 다 찍힌 채로
                for (int q = 0; q < 16; q++) { int qq = q; acts.Add(g => { Close(g); g.hud.flow = 2; g.hud.TestRadio(qq); }); }
                // 🚀 출동 — 위 줄 · 계기 · 행성 이벤트 안내 전부 · 그다음 결산
                acts.Add(g => { Close(g); g.hud.flow = 2; g.sim.S.overdue = false; g.hud.Go(); });
                for (int q = 0; q < 30; q++) acts.Add(g => { if (!g.sim.R.over && g.sim.R.fuel < 8) g.sim.R.fuel = 20; });
                for (int e = 0; e < SweepSim.EventNames.Length; e++) { int ee = e; acts.Add(g => { if (!g.sim.R.over) { g.sim.R.fuel = 20; g.hud.Banner("⚠ " + SweepSim.EventNames[ee] + " — " + SweepSim.EventHint[ee], ee % 2, 2.2f); } }); }
                // 🛰 10-10 관문 이름표 — 관문 11개 × 방어막 · 열림 (사장님이 직접 찾은 잘림을 검사가 못 잡았다 → 상자 밖 검사 ProbeIn)
                for (int z = 0; z < SweepSim.GateNames.Length; z++)
                    for (int rdy = 0; rdy < 2; rdy++)
                    {
                        int zz = z, rr = rdy;
                        acts.Add(g => { if (g.sim.R.over) return; g.sim.R.fuel = 20; int pl = 0; for (int i = 1; i <= zz; i++) pl |= 1 << SweepSim.OrbitOrder[i]; g.sim.S.planets = pl; g.sim.M.cleanReady = rr == 1; });
                        acts.Add(g => { });
                    }
                acts.Add(g => { g.sim.S.planets = 0; g.sim.M.cleanReady = false; });
                // 📍 사건 예고 띠 · 발생 표적 이름표 — 띠가 다 펼쳐질 때까지 기다린다
                for (int e = 0; e < SweepSim.EventNames.Length; e++)
                {
                    int ee = e;
                    acts.Add(g => { if (g.sim.R.over) return; g.sim.R.fuel = 20; g.hud.EventWarn(ee, 480, 200, 60, SweepSim.EventNames[ee] + "\n" + SweepSim.EventHint[ee]); });
                    for (int q = 0; q < 10; q++) acts.Add(g => { if (!g.sim.R.over) g.sim.R.fuel = 20; });
                    acts.Add(g => { if (!g.sim.R.over) g.hud.EventGo(ee, 480, 200, 60, SweepSim.EventNames[ee]); });
                    for (int q = 0; q < 4; q++) acts.Add(g => { if (!g.sim.R.over) g.sim.R.fuel = 20; });
                }
                acts.Add(g => { g.sim.R.fuel = 0; });
                for (int q = 0; q < 40; q++) acts.Add(g => { });            // 결산 화면이 뜨는 동안
                // 🔢 10-08 극단 상태 — 큰 돈 · 큰 빚 · 납부일 · 마지막 청구서 · 모든 종목 보유 (숫자가 길어질 때 잘림)
                acts.Add(g =>
                {
                    Close(g); var S = g.sim.S;
                    S.cash = 987654321012; S.debt = 123456789012; S.overdue = true; S.bill = SweepSim.Bills.Length - 1; S.hired = true;
                    g.hud.flow = 2;
                });
                foreach (int fl in new[] { 2, 3, 5 }) { int ff = fl; acts.Add(g => { Close(g); g.hud.flow = ff; }); acts.Add(g => { }); }
                acts.Add(g => { Close(g); g.hud.flow = 2; g.hud.loanOpen = true; });
                acts.Add(g => { Close(g); g.hud.flow = 2; g.hud.TestLotto(0); });
                // ∞ 10-10 무한 궤도 — 깊은 층 · 큰 돈(영어가 Qi 위 자릿수를 다 늘어놓았다)
                acts.Add(g => { Close(g); var M = g.sim.M; M.endless = true; M.depth = 1234; M.bestDepth = 56789; M.legend = 12; g.sim.S.cash = 5.85e75; g.hud.flow = 2; }); acts.Add(g => { });
                acts.Add(g => { Close(g); g.hud.flow = 3; }); acts.Add(g => { });
                acts.Add(g => { g.sim.M.endless = false; g.sim.S.cash = 987654321012; Close(g); g.hud.flow = 2; });
                // 🧾 10-09 많이 부순 판의 결산 — 종류별 아이콘 줄 · 피해 목록 13종 · 빚 상환 줄 (사장님 「자원을 많이 먹으면 글이 넘친다」)
                acts.Add(g =>
                {
                    Close(g); var R = g.sim.R;
                    R.cChip = 123456; R.cSat = 23456; R.cFuel = 3456; R.cVault = 456; R.cTank = 5678; R.cBig = 789;
                    R.broke = R.cChip + R.cSat + R.cFuel + R.cVault + R.cTank + R.cBig; R.chainBest = 12345;
                    R.earnClaw = 9.87e11; R.earnDrone = 1.2e11; R.earnBlast = 3.4e11; R.bonus = 5e10; R.interest = 2e9; R.cut = 7.6e10;
                    for (int i = 0; i < R.dmgBy.Length; i++) R.dmgBy[i] = 1e12 / (i + 1);
                    g.sim.S.overdue = false; g.hud.OnRunEnd();
                });
                for (int q = 0; q < 40; q++) acts.Add(g => { g.hud.flow = 1; });
                foreach (bool gold in new[] { false, true }) { bool gg = gold; acts.Add(g => { Close(g); g.sim.S.offer.Clear(); g.hud.flow = 2; g.sim.S.bill = 9; g.hud.TestOffer(gg); }); for (int q = 0; q < 4; q++) acts.Add(g => { }); }   // 🎁 10-10 스테이지 보상
                acts.Add(g => g.sim.S.offer.Clear());
                acts.Add(g => { Close(g); g.sim.S.overdue = false; g.hud.flow = 2; });
                AddNewScreens();
            }
        }

        static void Step()
        {
            if (!EditorApplication.isPlaying) { if (SessionState.GetBool(Finished, false)) Done(); return; }
            f++;
            var g = UnityEngine.Object.FindFirstObjectByType<SweepGame>();
            if (g == null || g.sim == null || f < 80) return;
            if (!built) { Build(); built = true; SweepHud.ProbeHits.Clear(); SweepHud.Probe = true; step = 0; lastFrame = Time.frameCount; acts[0](g); return; }
            if (Time.frameCount - lastFrame < 3) return;              // 그릴 틈을 준다
            step++; lastFrame = Time.frameCount;
            if (step < acts.Count) { try { acts[step](g); } catch (System.Exception ex) { SweepHud.ProbeHits.Add("!! " + step + " " + ex.Message); } return; }
            var lines = new List<string> { "# 글자 잘림 검사 " + System.DateTime.Now.ToString("MM-dd HH:mm") + " · " + SweepHud.ProbeHits.Count + "곳" };
            lines.AddRange(SweepHud.ProbeHits);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(OutPath));
            System.IO.File.WriteAllLines(OutPath, lines);
            SweepHud.Probe = false;
            SessionState.SetBool(Finished, true);
            f = 99001; EditorApplication.ExitPlaymode();
        }

        static void Done()
        {
            EditorApplication.update -= Step;
            foreach (var k in Keys) { PlayerPrefs.SetString(k, PlayerPrefs.GetString(Hold + k, "")); PlayerPrefs.DeleteKey(Hold + k); }
            if (oldLang < 0) PlayerPrefs.DeleteKey(LocBoot.Key); else PlayerPrefs.SetInt(LocBoot.Key, oldLang);
            PlayerPrefs.Save();
            SessionState.SetBool(Active, false); SessionState.SetBool(Finished, false); SessionState.SetBool(Batch, false);
            Running = false;
            Debug.Log("[잘림 검사] 끝 — " + SweepHud.ProbeHits.Count + "곳 · " + OutPath);
            if (batch) { batch = false; EditorApplication.Exit(0); }
        }
    }
}
#endif
