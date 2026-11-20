using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// rev17 — 위 띠 · 결산 · 정비소(청구서 카드 · 노드 그래프 트리 · 상세) · 경력 · 궤도일보 · 엔딩. 전부 OnGUI (960×600 기준).
    /// 🔴 청구서 카드가 맨 위 한가운데 (rev16: 못 봤다) · [출동 ▸] 이 가장 큰 단추 · 이야기는 뉴스로만 (§11).
    /// </summary>
    public partial class SweepHud : MonoBehaviour
    {
        public SweepGame game;
        SweepSim sim => game.sim;

        const float RefH = 600f;
        public const float MinAspect = 16f / 9f;                               // 📐 이보다 좁은 화면은 이 폭(1067)이 다 들어가게 — 960 판 + 양옆 탭 자리 (SweepGame.NarrowK 와 같이)
        float scale = 1f, vw = 960f, ox, oy;                                 // oy = 좁은 화면(4:3)에서 위 띠 높이 (화면 글자 좌표)
        public Vector2 CreditScreen = new Vector2(120, 580), TallyScreen = new Vector2(600, 60);
        public bool reduceMotion;
        public bool Blocking => sim != null && (zoomInT > 0 || sim.R.over || sim.M.careerOpen || sim.M.won || newsOpen || bayOpen || settingsOpen);
        bool WindowUp => loanOpen || lottoOpen || newsOpen || OfferUp || hireOpen || BillUp;   // 🥞 11-04 큰 창 — 무전 · 속보 · 안내 띠가 창 제목을 덮지 않게 창이 닫힐 때까지 기다린다
        public bool ModalUp => zoomInT > 0 || zoomOutT > 0 || settingsOpen || hireOpen || buyAsk >= 0 || branchAsk >= 0 || OfferUp || loanOpen || lottoOpen || newsOpen || DlgOn || tutId != null || BillUp || GearOverlayUp;   // 10-31 뒤의 Space · 방향키 · S 를 막는다 (설정 · 계약서 · 구매 확인 · 보상 고르기 중 출동 · 방 이동이 됐다)

        // 결산
        bool bankruptArmed; public bool newsOpen, manualFire = true;
        float dueNag; public bool loanOpen; public float launchT; const float LaunchLen = 1.3f;
        int prevBestChain, prevBestPack, runNewsFrom;
        SweepRun last;
        double shown;
        int newsSel = -1; public int endStage;
        Vector2 newsScroll;
        // 알림
        string banner; int bannerKind; float bannerT;
        string paidText; float paidT; int paidBill; float resultT;
        float[] branchFlash = new float[4];
        float breakingT, tickT; int tickI; string breakingHead;
        readonly float[] nodePulse = new float[SweepSim.NodeCount];

        GUIStyle big, label, dim, small, cost, head, title, btn, btnOff, btnC, btnOffC, bigBtn, pop, paperHead, paperBody, paperSmall, center, chainSt;
        Texture2D texInk, white, texDim, texCard, texCard2, texRed, texAmber, texBar, texPaper, texDisc, texRing, texVignette;

        public void Banner(string s, int kind, float time) { banner = s.Replace("⚠", "!!"); bannerKind = kind; bannerT = time; }
        public void OnNews(string head, bool scoop) { breakingT = 6f; breakingHead = (scoop ? Loc.T("특종 · ") : "") + head; }
        public void OnBillPaid(string text, int billNo) { paidText = text; paidT = 3f; paidBill = billNo; BillFxStart(billNo); if (billNo == 1) branchFlash[1] = 3f; if (billNo == 2) branchFlash[2] = 3f; }
        /// <summary>🚨 10-16 사장님 「납부일이면 브금 바뀌는 건 좋은데 화면도 위기처럼 빨갛게」 · 시안 YYfKJNRbyJJEF2p7QKqp4m A안 — 화면 네 변만 붉게, 1.4초마다 숨쉰다. 음악과 같은 조건</summary>
        void DueGlow()
        {
            if (lobby || sim.M.won || !sim.R.over || !sim.S.overdue || sim.M.cleanReady) return;
            float b = reduceMotion ? 0.6f : 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2 / 1.4f));
            float ex = vw * 0.22f, ey = (RefH + oy * 2) * 0.22f; GUI.color = new Color(1f, 0.16f, 0.12f, 0.55f * b); GUI.DrawTexture(new Rect(-ex, -oy - ey, vw + ex * 2, RefH + oy * 2 + ey * 2), texVignette); GUI.color = Color.white;   // 10-16 화면 가득 번졌다 — 그림을 키워 가장자리에만
        }
        public void OnWon() { endStage = 0; newsOpen = false; }

        public void OnRunEnd()
        {
            bankruptArmed = false; last = sim.LastRun ?? sim.R; resultT = 2.6f; flow = 1; postRun = true;   // 🧭 11-07 결과 → 증권 → 정비고 → 조종실
            if (last.cut >= 1) RepayFx(sim.S.debt + last.cut, sim.S.debt, 1.4f, true);   // 판 끝 자동 상환 — 작은 명세서로
            resultAt = Time.time; gained = last.Earned + last.bonus + last.interest; flyers.Clear(); flyT = 0;
            resultGearDrop = sim.LastGearRunDrops.Count > 0 ? sim.LastGearRunDrops[0] : null;
            if (resultGearDrop != null) gResultShown.Add(resultGearDrop.id);
            bannerT = 0; banner = null;          // 판 중 예고가 조종실까지 남지 않게
            sim.M.flags.Remove("hint_seen_now");
            if (!sim.M.flags.Contains("hint_claw")) sim.M.flags.Add("hint_claw");
            if (sim.DronesOn && !sim.M.flags.Contains("hint_drone")) sim.M.flags.Add("hint_drone");
            if (sim.BombsOn && !sim.M.flags.Contains("hint_bomb")) sim.M.flags.Add("hint_bomb");
            if (sim.S.orbit > 0 && !sim.M.flags.Contains("hint_p" + sim.S.orbit)) sim.M.flags.Add("hint_p" + sim.S.orbit);
        }

        public void Go()
        {
            if(!sim.R.over || sim.M.careerOpen || sim.M.won) return;
            if(sim.S.offer.Count>0 || sim.S.salvageTickets>0) { sim.OpenSalvage();GoFlow(3);return; }
            if(ModalUp) return;
            if(sim.S.runs>0 && sim.M.company<=1 && !sim.M.flags.Contains("dlg:bay")) { GoFlow(3);return; }
            if (openT >= 0) return;                                            // 🌱 오프닝 중엔 출동 안 함
            if (sim.M.company == 1 && sim.S.runs == 0 && sim.S.gear.Count == 1 && sim.GearMain?.rarity == 0 && !sim.M.flags.Contains("gear:starter")) { starterMainUp = true; return; }
            if (sim.S.endFail) { dueNag = 1.6f; OrbitSfx.Play("tick", 0.6f, 0.6f, 0.05f); return; }   // ∞ 유지비를 못 냈다 — 파산으로 새 회사
            if (sim.S.overdue && !sim.M.cleanReady) { dueNag = 1.6f; OrbitSfx.Play("tick", 0.6f, 0.6f, 0.05f); return; }   // 납부일 — 갚기 · 대출 · 파산 중 하나를 먼저
            bayOpen = false; flow = 0; lobby = false; charmKick = 1.2f;
            routeBrowse = -1;                                                  // 🧭 다이얼로 안 열린 「?」 행성을 보다 나가도 돌아오면 실제로 간 행성을 보인다 (09-29)
            prevBestChain = sim.M.bestChain; prevBestPack = sim.M.bestPack; runNewsFrom = sim.M.news.Count;
            bankruptArmed = false;
            sim.StartRun();
            zoomInT = reduceMotion ? 0 : ZoomLen; zoomOutT = 0;               // 🪟 조종실 창으로 줌 인
            launchT = LaunchLen; OrbitSfx.Play("launch", 1f); game.shake = 0.18f;   // 🚀 출발 — 창을 뚫고 나간다
        }

        static Texture2D Tex(Color c) { var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave }; t.SetPixel(0, 0, c); t.Apply(); return t; }

        void Styles()
        {
            if (big != null && white != null) return;
            var font = Resources.Load<Font>("Galmuri11");
            GUIStyle S(int size, Color c, TextAnchor a = TextAnchor.UpperLeft)
            { var s = new GUIStyle(GUI.skin.label) { font = font, fontSize = size, alignment = a, richText = true, wordWrap = false }; s.normal.textColor = s.hover.textColor = c; return s; }   // 10-25 hover 색이 기본(밝은 회색)이라 마우스를 올리면 증서 종이 위 종목 이름이 흰 글씨로 사라졌다
            var text = new Color(0.87f, 0.89f, 0.92f); var gray = new Color(0.51f, 0.56f, 0.64f);
            big = S(20, Color.white); label = S(14, text); dim = S(12, gray); small = S(11, gray); small.wordWrap = true;
            cost = S(13, SweepGame.Amber, TextAnchor.UpperRight); head = S(12, gray); title = S(34, SweepGame.Amber2, TextAnchor.MiddleCenter);
            pop = S(16, SweepGame.Amber, TextAnchor.MiddleCenter); center = S(13, text, TextAnchor.MiddleCenter); chainSt = S(30, SweepGame.Amber2, TextAnchor.MiddleCenter);
            var ink = new Color(0.11f, 0.1f, 0.09f);
            paperHead = S(24, ink); paperHead.wordWrap = true; paperBody = S(14, ink); paperBody.wordWrap = true; paperSmall = S(11, new Color(0.35f, 0.33f, 0.28f));
            white = Texture2D.whiteTexture;
            texDim = Tex(new Color(0.02f, 0.027f, 0.047f, 0.94f)); texCard = Tex(new Color(0.05f, 0.07f, 0.1f)); texCard2 = Tex(new Color(0.08f, 0.1f, 0.15f));
            texRed = Tex(SweepGame.Red); texAmber = Tex(SweepGame.Amber); texBar = Tex(new Color(0.08f, 0.11f, 0.16f)); texPaper = Tex(new Color(0.945f, 0.93f, 0.894f)); texInk = Tex(new Color(0.11f, 0.1f, 0.09f));
            texDisc = SweepGame.Ring(64, 0f).texture; texRing = SweepGame.Ring(64, 0.82f).texture;
            texVignette = new Texture2D(64, 64) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float dx = (x - 31.5f) / 32f, dy = (y - 31.5f) / 32f; float r = Mathf.Sqrt(dx * dx + dy * dy); texVignette.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((r - 0.55f) / 0.5f))); }
            texVignette.Apply();
            btn = new GUIStyle(GUI.skin.button) { font = font, fontSize = 13, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(8, 8, 4, 4), richText = true };
            btn.normal.background = Tex(new Color(0.08f, 0.11f, 0.16f)); btn.hover.background = Tex(new Color(0.12f, 0.16f, 0.22f)); btn.active.background = Tex(new Color(0.16f, 0.21f, 0.29f));
            btn.normal.textColor = btn.hover.textColor = btn.active.textColor = text;
            btnOff = new GUIStyle(btn); btnOff.hover.background = btnOff.active.background = btnOff.normal.background;
            btnC = new GUIStyle(btn) { alignment = TextAnchor.MiddleCenter }; btnOffC = new GUIStyle(btnOff) { alignment = TextAnchor.MiddleCenter };   // 창 단추 — 글자 가운데
            btnOff.normal.textColor = btnOff.hover.textColor = btnOff.active.textColor = gray;
            bigBtn = new GUIStyle(btn) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            bigBtn.normal.background = Tex(new Color(0.24f, 0.18f, 0.05f)); bigBtn.hover.background = Tex(new Color(0.34f, 0.25f, 0.07f));
            bigBtn.normal.textColor = bigBtn.hover.textColor = SweepGame.Amber2;
        }

        void Update()
        {
            if (sim == null) return;
            if (game != null && game.LoadNote != null && !lobby) { Guide(game.LoadNote); game.LoadNote = null; }   // 💾 저장을 되살렸으면 알린다 (09-29)
            double a = sim.S.cash;
            shown = a < shown ? a : shown + (a - shown) * (1 - Mathf.Exp(-Time.deltaTime * 7f));
            if (a - shown < 1) shown = a;
            float dt = Time.deltaTime;
            bannerT -= dt; paidT -= dt; breakingT -= dt; tickT -= dt; resultT -= dt;
            for (int i = 0; i < 4; i++) branchFlash[i] = Mathf.Max(0, branchFlash[i] - dt);
            for (int i = 0; i < nodePulse.Length; i++) nodePulse[i] = Mathf.Max(0, nodePulse[i] - dt * 3);
            if (tickT <= 0) { tickT = 8f; tickI++; }
            dueNag = Mathf.Max(0, dueNag - dt);
            if (launchT > 0) { launchT -= dt; if (launchT <= 0) OrbitSfx.Play("tick", 0.7f); }
            var kb = Keyboard.current;
            RoomGoTick();                                                      // 🧭 새 방을 사면 그 방으로
            DlgTriggers();                                                     // 💬 대화창 — 떠 있으면 입력을 다 가져간다
            if (DlgUpdate(kb)) return;
            if (lobby && sim.R.over && (!sim.M.won || endLobby))
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame) { settingsOpen = false; wipeAsk = false; }
                else if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame && !kb.altKey.isPressed) && !settingsOpen && !wipeAsk) LobbyContinue();   // 09-27 Alt+Enter 가 출발로 먹었다
                return;
            }
            if (!lobby && BillKeys(kb)) return;
            if (!lobby && GearKeys(kb)) return;                              // 11-20 장비 화면 · 깔린 카드 Esc                               // 🧾 11-20 납부 창 · 완납 연출
            PayHoldTick(kb);                                              // ⌨ 11-07 사장님 — Space 로 화면을 넘기지 않는다 · 출동 밖에선 꾹 눌러 청구서 납부
            if (sim.R.over && paidT < 2.4f) NavKeys(kb);                 // ← → 조종실 양옆 방
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { if (settingsOpen) settingsOpen = false; else if (buyAsk >= 0) buyAsk = -1; else if (branchAsk >= 0) branchAsk = -1; else if (lottoOpen) lottoOpen = false; else if (loanOpen) { loanOpen = false; pendLoan = 0; } else if (newsOpen) newsOpen = false; else bayOpen = false; }
        }

        /// <summary>10-31 OnGUI 시계 — 프레임당 Layout · Repaint 두 번에 마우스 이벤트마다 더 돌아 움직이면 빨라졌다. 그릴 때 한 번만 재고 지금 체감(×2)은 그대로 (사장님 결정)</summary>
        static float UiDt => Event.current.type == EventType.Repaint ? Time.unscaledDeltaTime * 2 : 0;

        public static double GuiMs; static double guiAcc; static int guiFrame; static readonly System.Diagnostics.Stopwatch guiSw = new System.Diagnostics.Stopwatch();   // ⏱ 11-07 「스킬 쪽 렉」 측정용 — OnGUI 한 프레임 합 (지수 평균)
        void OnGUI()
        {
            guiSw.Restart(); try { OnGUIBody(); } finally { if (Time.frameCount != guiFrame) { GuiMs = GuiMs * 0.9 + guiAcc * 0.1; guiAcc = 0; guiFrame = Time.frameCount; } guiAcc += guiSw.Elapsed.TotalMilliseconds; }   // 한 프레임의 모든 이벤트 합
        }
        void OnGUIBody()
        {
            if (sim == null) return;
            Styles();
            float asp = Screen.width / (float)Mathf.Max(1, Screen.height);
            if (asp < MinAspect) { scale = Screen.width / (RefH * MinAspect); vw = RefH * MinAspect; oy = (Screen.height / scale - RefH) / 2; }   // 📐 09-29 16:9보다 좁으면(16:10 · 4:3 · 5:4) 16:9 폭이 다 들어가게 줄이고 위아래는 띠 — 16:10 에서 증권 왼쪽 탭이 판 밑에 깔리고 설정 단추가 「시세 멈춤」을 덮었다
            else { scale = Screen.height / RefH; vw = Screen.width / scale; oy = 0; }
            ox = Mathf.Max(0, (vw - 960) / 2);
            ScreenOverlay.ScanK = sim.R != null && !sim.R.over ? 1f : flow == 3 ? 0.35f : flow == 2 ? 0.6f : 0.8f;
            GUI.matrix = Matrix4x4.TRS(new Vector3(0, oy * scale, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            if (oy > 0.5f && Event.current.type == EventType.Repaint) { GUI.color = new Color(0.01f, 0.012f, 0.02f); GUI.DrawTexture(new Rect(-4, -oy - 4, vw + 8, oy + 4), white); GUI.DrawTexture(new Rect(-4, RefH, vw + 8, oy + 4), white); GUI.color = Color.white; }
            if (dlgId != null && (Event.current.isMouse || Event.current.isKey || Event.current.type == EventType.ScrollWheel)) Event.current.Use();   // 대화 중엔 뒤 단추가 눌리지 않게
            var ev0 = Event.current; var heldEv = EventType.Ignore;
            if (settingsOpen && (ev0.isMouse || ev0.type == EventType.ScrollWheel)) { heldEv = ev0.type; ev0.type = EventType.Ignore; }
            else TutHoldBegin(ev0);   // 🎓 튜토리얼 — 강조 구역 밖 마우스는 튜토리얼 차례까지 숨긴다   // 10-31 설정창은 맨 나중에 그려 뒤 단추가 클릭을 먼저 받았다 (격납고 구매 · 전탄) — 설정 차례까지 마우스를 숨긴다
            if (!sim.R.over) Storm();   // 🥞 11-04 모래 폭풍은 세계 바로 위 · 띠와 글자를 덮지 않게
            Effects();
            if (lobby && sim.R.over && (!sim.M.won || endLobby))
            {   // 🚪 로비 — 켜면 여기부터
                if (flow == 0 || flow == 1) flow = 2;
                GUI.enabled = !settingsOpen; Lobby(); GUI.enabled = true;
                if (heldEv != EventType.Ignore) ev0.type = heldEv;
                VolumeButton();
                return;
            }
            if (!sim.R.over) { WindowEdge(); AimMarks(); ManualMarks(); if (launchT > 0) Launch(); Pops(); Notices(); RunHud(); VolleyGauge(); AwkGaugeDraw(); ShieldAimTag(); ZoomInCockpit(); }   // 🪟 창문 — 창틀 · 줌 인   // 09-27 출발 연출(날아가는 선체)이 위쪽 돈 · 청구서 줄을 덮던 것 — 먼저 그린다
            if (sim.M.won) Ending();
            else if (sim.M.careerOpen) Hangar();
            else if (sim.R.over)
            {
                if (flow == 0) flow = 2;                                // 켜자마자 · 파산 뒤 = 조종실
                GUI.enabled = !loanOpen && !lottoOpen && !newsOpen && !settingsOpen && !hireOpen && openT < 0 && !OfferUp && !BillUp && !GearOverlayUp;             // 모달 뒤 버튼 막음 — 뉴스 닫기가 뒤 전광판에 먹혀 다시 열렸다 (09-24 27번)
                if (flow == 1) FlowResult(); else Strip();   // 🪟 결산은 창틀 그대로 + 어두운 막                    // 정비고 ← 조종실 → 증권 (좌우로 밀린다)
                GUI.enabled = true;
                if (billOpen && !loanOpen) BillWin();                             // 🧾 11-20 할부 납부 창 (SweepHudBills.cs)
                if (loanOpen) LoanWin();
                if (lottoOpen) LottoWin();
                if (hireOpen) HireWin();
                OfferWin();                                                      // 🎁 스테이지 보상
                GearWatch(); GearOverlay(); GSaveWarning();                     // 11-20 새 장비 카드 · 상자 깔기 · 보조 칸 셋 중 하나 (SweepHudGacha.cs)
                FamWatch();                                                      // 🧬 계열 단계 알림
                BillFxDraw();                                                    // 🧾 11-20 완납 도장 · 6차 우주선
            }
            DueGlow();                                                         // 🚨 납부일 — 가장자리가 붉게 숨쉰다
            if (newsOpen) News();
            RepayOverlay();
            PayHoldBar();
            BuyFxDraw(); Opening();                                               // ✨ 칸 · 부품 · 1면 연출 (어느 화면이든)   // 📈 증권 연출 · 🎙 속보 앵커                                            // 💸 빚 갚기 연출
            if (!sim.M.won && sim.R.over && !(flow == 2 || flow == 4 || (flow == 3 && monTex != null))) Ticker();   // 정비고는 모니터 테 안 — 머리의 궤도일보 단추로 (10-07)          // 출동 중엔 계기판 위라 안 그림 — 속보는 앵커가 읽는다          // 조종실엔 궤도일보 모니터가 있다 — 아래 한 줄과 겹친다
            ActCard();
            GuideBar();
            BotWatchLabel();                                                   // 🤖 봇 관전 이름표
            if (sim.R.over && !sim.M.won) RadioBox();                      // 📻 윤 대리
            TutDraw();                                                         // 🎓 11-04 증권 · 정비고 첫 입장 튜토리얼
            DlgDraw();                                                         // 💬 맨 위
            if (heldEv != EventType.Ignore) ev0.type = heldEv;
            VolumeButton();
        }

        // 🧭 안내 띠 — 새 방이 생기거나 처음 들어갈 때 한 번 (09-24 사장님 32번 「사면 자연스럽게 이용하게」)
        string guideMsg; float guideT; int guideRoom = -1;   // 11-04 방 전용 안내는 그 방을 나가면 끝
        public void Guide(string msg) { guideMsg = msg; guideT = 6f; guideRoom = -1; OrbitSfx.Play("supply", 0.6f); }
        public float TestGuideT => guideT;   // 에디터 시험용 — 시계가 마우스에 안 빨라지는지
        void GuideBar()
        {
            if (guideT <= 0 || guideMsg == null) return;
            if (guideRoom >= 0 && (flow != guideRoom || sim.M.careerOpen || !sim.R.over)) { guideT = 0; return; }
            if (WindowUp) return;
            guideT -= UiDt;
            float a = Mathf.Clamp01(guideT / 0.5f) * Mathf.Clamp01((6f - guideT) / 0.25f);
            var r = flow == 3 && CardSkills && guideRoom != 4 ? new Rect(ox + 14, 552, 560, 36) : new Rect(vw / 2 - 300, guideRoom == 4 ? 544 : 64, 600, guideRoom == 4 ? 32 : 36);   // 🃏 11-18 카드 창은 64 자리에 탭 줄 · 머리 줄엔 위치 · 청구서 — 아래 줄 안내 글 자리로   // 11-04 증권에선 위 칸이 차트 머리와 매수 탭을 덮었다 · 보유 표 넷째 줄 아래로 (첫 방문에 다섯 종목은 드물다)
            GUI.color = new Color(0.06f, 0.08f, 0.05f, 0.94f * a); GUI.DrawTexture(r, white);
            Frame(r, new Color(0.44f, 0.81f, 0.59f, a * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 6))), 2);
            GUI.color = new Color(1, 1, 1, a); Lbl(r, Fit("<color=#bff4d0>" + guideMsg + "</color>", 14, r.width - 16, center, 10), center);   // 10-11 길면 글자를 줄인다
            GUI.color = Color.white;
        }

        // 🚀 전탄 게이지 — 화면 아래 가운데 (무기 둘부터). 차오르면 빨개지고, 퍼붓는 동안은 빛난다
        public static bool VolleyReq; public bool overVolley;
        // 🚀 전탄 발사 단추 — 계기판 가운데 아래. 차면 빛나며 기다리고, 우클릭 자리 · 단추는 마지막 커서 자리로 (11-13 · 09-26 사장님 「스킬처럼 수동으로」 · 시안 https://claude.ai/artifact/1hpRaMr1i8S6ABeTV4XSEP)
        /// <summary>✨ 11-08 각성 게이지 — 주포 특화 형태의 각성 칸이 있으면 (전탄 게이지 위 · 없으면 그 자리)</summary>
        void AwkGaugeDraw()
        {
            if (!sim.AwkOwned || sim.R == null) return;
            float k = Mathf.Clamp01((float)sim.AwkGauge); bool full = k >= 1;
            var r = new Rect(vw / 2 - 90, sim.VolleyOn ? RefH - 60 : RefH - 36, 180, sim.VolleyOn ? 20 : 30);
            float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8);
            if (full) { GUI.color = new Color(0.75f, 0.55f, 1f, 0.25f + 0.25f * p); GUI.DrawTexture(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), texDisc); }
            GUI.color = full ? new Color(0.45f, 0.3f, 0.8f) : new Color(0.08f, 0.06f, 0.12f, 0.92f); GUI.DrawTexture(r, white);
            Frame(r, full ? new Color(0.85f, 0.75f, 1f) : new Color(0.32f, 0.26f, 0.5f), full ? 2 : 1);
            GUI.color = new Color(0.2f, 0.15f, 0.32f); GUI.DrawTexture(new Rect(r.x + 6, r.yMax - 5, r.width - 12, 3), white);
            GUI.color = new Color(0.75f, 0.6f, 1f); GUI.DrawTexture(new Rect(r.x + 6, r.yMax - 5, (r.width - 12) * k, 3), white); GUI.color = Color.white;   // 11-14 줄이 글자를 그어 밑줄처럼 보였다 — 아래로 · 빈 자리도 보이게
            Lbl(new Rect(r.x, r.y - 1, r.width, r.height - 4), "<size=12><b><color=" + (full ? "#ffffff>" + Loc.T("각성 · 다음 사격") : "#b9a6e8>" + Loc.T("각성 ").TrimEnd()) + "</color></b></size>", center);   // 11-14 % 숫자 뺌 — 막대가 같은 말을 한다
        }
        void VolleyGauge()
        {
            overVolley = false;
            if (!sim.VolleyOn) return;
            var R = sim.R; bool firing = R.volleyT > 0, ready = sim.VolleyReady;
            float k = firing ? (float)(R.volleyT / 1.1) : Mathf.Clamp01((float)R.volley);
            var r = new Rect(vw / 2 - 90, RefH - 36, 180, 30);
            overVolley = r.Contains(Event.current.mousePosition);
            float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8);
            if (ready) { GUI.color = new Color(1f, 0.6f, 0.25f, 0.25f + 0.25f * p); GUI.DrawTexture(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), texDisc); }
            if (sim.RevOn || sim.RevWarn)
            {   // 🪐 11-10 태양권 계면 — 압력 반전: 예고 동안 깜빡 · 반전 동안 흰 테 + 「반전 ×1.6」
                bool on = sim.RevOn; if (on || p > 0.5f) { GUI.color = on ? Color.white : new Color(1f, 0.75f, 0.4f); Frame(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), GUI.color, 2); }
                GUI.color = Color.white; Lbl(new Rect(r.x, r.y - 22, r.width, 20), on ? Loc.T("<size=12><b><color=#ffffff>반전 · 전탄 ×1.6</color></b></size>") : Loc.T("<size=11><color=#ffc27a>반전 예고</color></size>"), center);
            }
            GUI.color = ready ? new Color(0.95f, 0.45f + 0.15f * p, 0.18f) : firing ? new Color(0.35f, 0.28f, 0.14f) : new Color(0.1f, 0.085f, 0.06f, 0.92f); GUI.DrawTexture(r, white);
            Frame(r, ready ? new Color(1f, 0.87f, 0.58f) : new Color(0.35f, 0.29f, 0.17f), ready ? 2 : 1);
            GUI.color = new Color(0.23f, 0.17f, 0.06f); GUI.DrawTexture(new Rect(r.x + 6, r.yMax - 7, r.width - 12, 4), white);
            GUI.color = firing ? Color.white : ready ? new Color(1f, 0.96f, 0.84f) : SweepGame.Amber; GUI.DrawTexture(new Rect(r.x + 6, r.yMax - 7, (r.width - 12) * k, 4), white);
            GUI.color = Color.white;
            string t = firing ? Loc.T("<color=#ffffff>발사 중!</color>") : ready ? Loc.T("<color=#2a1400>전탄 · 우클릭</color>") : Loc.T("<color=#8a7a5a>전탄 ").TrimEnd() + "</color>";   // 11-14 % 숫자 뺌
            Lbl(new Rect(r.x, r.y + 2, r.width, 20), "<size=13><b>" + t + "</b></size>", center);
            if (Bt(r, GUIContent.none, GUIStyle.none) && ready) VolleyReq = true;
        }

    }
}
