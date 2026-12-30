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
        public bool ModalUp => exitEndlessAsk || lockerOpen || diaryOpen || settingsOpen || newsOpen || forkCompare >= 0 || wipeAsk || OpeningOn || CastOn;
        public bool Blocking => sim != null && (ModalUp || zoomInT > 0 || BossArrivalActive || sim.R.over || sim.HomeQuiet || sim.M.won || bayOpen);

        // 결산
        public bool newsOpen, manualFire = true;
        public float launchT; const float LaunchLen = 1.3f;
        int prevBestChain, prevBestPack, runNewsFrom, runStartZone;
        SweepRun last;
        double shown;
        int newsSel = -1; public int endStage;
        Vector2 newsScroll;
        // 알림
        string banner; int bannerKind; float bannerT;
        float[] branchFlash = new float[4];
        float breakingT, tickT; int tickI; string breakingHead;
        readonly float[] nodePulse = new float[SweepSim.NodeCount];

        GUIStyle big, label, dim, small, cost, head, title, btn, btnOff, btnC, btnOffC, bigBtn, pop, paperHead, paperBody, paperSmall, center, chainSt;
        Texture2D texInk, white, texDim, texCard, texCard2, texRed, texAmber, texBar, texPaper, texDisc, texRing;

        public void Banner(string s, int kind, float time) { banner = s.Replace("⚠", "!!"); bannerKind = kind; bannerT = time; }
        public void OnNews(string head, bool scoop) { breakingT = 6f; breakingHead = (scoop ? Loc.T("특종 — ") : "") + head; }

        public void OnWon()
        {
            endStage = 0; newsOpen = false;
            ClearConversation();
        }

        public void OnRunEnd()
        {
            last = sim.CompletedRun ?? sim.R; flow = 1;
            // In-flight instructions expire at settlement, even if the player skips the report.
            if (!sim.S.dead) { chat.Clear(); reactions.Clear(); chatBurstUntil = 0; chatScreen = -1; }
            resultAt = Time.unscaledTime;
            actT = 0; lowAt = -10; // the result header takes over the broadcast
            resultBeat = -1;
            CountUpgrades(out resultCheapest, out resultOptions);
            bannerT = 0; banner = null;          // 판 중 예고가 조종실까지 남지 않게
            sim.M.flags.Remove("hint_seen_now");
            if (!sim.M.flags.Contains("hint_claw")) sim.M.flags.Add("hint_claw");
            if (sim.DronesOn && !sim.M.flags.Contains("hint_drone")) sim.M.flags.Add("hint_drone");
            if (sim.BombsOn && !sim.M.flags.Contains("hint_bomb")) sim.M.flags.Add("hint_bomb");
            if (sim.S.orbit > 0 && !sim.M.flags.Contains("hint_p" + sim.S.orbit)) sim.M.flags.Add("hint_p" + sim.S.orbit);
            ClearRadio();
        }

        public void Go()
        {
            if (ModalUp || !sim.R.over || sim.M.won || sim.RecapReady || sim.S.main < 0 || CoreRequired || CoreRevealing) return;
            showDockReport = false; navigationAt=berthAt=-10;
            ClearRadio();
            bayOpen = false; flow = 0; lobby = false; charmKick = 1.2f;
            routeBrowse = -1;                                                  // 🧭 다이얼로 안 열린 「?」 행성을 보다 나가도 돌아오면 실제로 간 행성을 보인다 (09-29)
            prevBestChain = sim.M.bestChain; prevBestPack = sim.M.bestPack; runNewsFrom = sim.M.news.Count;
            runStartZone = sim.Frontier;
            sim.StartRun();
            zoomInT = reduceMotion ? 0 : ZoomLen; zoomOutT = 0;               // 🪟 11-10 조종실 창으로 줌 인
            BeginLaunch();
            ChatEvent(ChatCue.Launch);
            OrbitSfx.Play("launch", 1f); game.shake = 0.18f;
        }

        static Texture2D Tex(Color c) { var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave }; t.SetPixel(0, 0, c); t.Apply(); return t; }

        static Texture2D HudGlyph(string title, int width, params int[] rows)
        {
            var tex = new Texture2D(width,rows.Length,TextureFormat.RGBA32,false) {
                name = title, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (int y=0; y<rows.Length; y++)
                for (int x=0; x<width; x++)
                    tex.SetPixel(x,rows.Length-1-y,(rows[y] & (1 << (width-1-x))) != 0 ? Color.white : Color.clear);
            tex.Apply(false,true);
            return tex;
        }

        void Styles()
        {
            if (big != null && white != null) return;
            chatTextStyle = null;
            var font = Resources.Load<Font>("Galmuri11");
            GUIStyle S(int size, Color c, TextAnchor a = TextAnchor.UpperLeft)
            { var s = new GUIStyle(GUI.skin.label) { font = font, fontSize = size, alignment = a, richText = true, wordWrap = false, padding = new RectOffset() }; s.normal.textColor = c; return s; }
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
            if (game != null && (game.SaveBlocked || game.SaveFailed)) return;
            // Destructive confirmation takes priority over startup/ending transitions.
            if (exitEndlessAsk)
            {
                if (!sim.CanExitEndless || Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    exitEndlessAsk = false;
                return;
            }
            if (wipeAsk)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) wipeAsk = false;
                return;
            }
            if (lockerOpen) { LockerInput(); return; }
            if (diaryOpen) { DiaryInput(); return; }
            if (ReadyAward()>=0) return;
            CastTick(); ChatPump();
            if (CastOn) return;
            ChatTick();
            if (game != null && game.LoadNote != null && !lobby) { Guide(game.LoadNote); game.LoadNote = null; }   // 💾 저장을 되살렸으면 알린다 (09-29)
            double a = sim.S.cash;
            shown = a < shown ? a : shown + (a - shown) * (1 - Mathf.Exp(-Time.deltaTime * 7f));
            if (a - shown < 1) shown = a;
            float dt = Time.deltaTime;
            bannerT -= dt; breakingT -= dt; tickT -= dt;
            for (int i = 0; i < 4; i++) branchFlash[i] = Mathf.Max(0, branchFlash[i] - dt);
            for (int i = 0; i < nodePulse.Length; i++) nodePulse[i] = Mathf.Max(0, nodePulse[i] - dt * 3);
            if (tickT <= 0) { tickT = 8f; tickI++; }
            if (launchT > 0 && !BossArrivalActive) { launchT -= dt; if (launchT <= 0) OrbitSfx.Play("tick", 0.7f); }
            SkillPanelTick();
            var kb = Keyboard.current;
            if (OpeningOn || EndingFilm) return;
            if (settingsOpen) { if (kb != null && kb.escapeKey.wasPressedThisFrame) settingsOpen = false; return; }
            if (CoreRevealing && kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
            { FinishCoreReveal(); return; }
            if (forkCompare >= 0) { if (kb != null && kb.escapeKey.wasPressedThisFrame) forkCompare = -1; return; }
            if (wipeAsk)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame) wipeAsk = false;
                return;
            }
            if (!newsOpen) RoomGoTick();                                       // 신문 뒤에서 예약된 방 이동은 기다린다
            TickStandby();
            TickReturn();
            if(Talking)
            {
                if(kb!=null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))AdvanceRadioInput();
                else if(kb!=null && kb.escapeKey.wasPressedThisFrame)FinishReturn();
                return;
            }
            if (CockpitBooting && BriefingDue)
            {
                if (kb != null && kb.spaceKey.wasPressedThisFrame) bootAt = -10;
                return;
            }
            if (newsOpen) { if (kb != null && kb.escapeKey.wasPressedThisFrame) newsOpen = false; return; }
            if (lobby && sim.R.over && !sim.M.won)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame) { settingsOpen = false; wipeAsk = false; }
                else if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame && !kb.altKey.isPressed) && !settingsOpen && !wipeAsk) LobbyContinue();   // 09-27 Alt+Enter 가 출발로 먹었다
                return;
            }
            if (Time.unscaledTime>=radioClickAfter && kb != null && kb.spaceKey.wasPressedThisFrame && sim.R.over && !sim.M.won && !newsOpen && zoomOutT <= 0)
            {
                if (flow == 2 && CoreRequired) { bootAt = -10; GoFlow(3); }
                else if (flow == 2) Go(); else GoFlow(2);
            }
            if (sim.R.over && zoomOutT <= 0) NavKeys(kb);                 // ← → 조종실 양옆 방
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { if (settingsOpen) settingsOpen = false; else if (newsOpen) newsOpen = false; else if (flow == 3 && sim.R.over) GoFlow(2); else if (bayOpen) bayOpen = false; else settingsOpen = true; }
        }

        // Consume only a fresh press. Mouse-up from the previous button must not advance a scene.
        bool TakeSkipClick()
        {
            var e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || GUIUtility.hotControl != 0
                || !new Rect(0, 0, vw, RefH).Contains(e.mousePosition)) return false;
            if (!CastOn && SettingsButtonRect().Contains(e.mousePosition)) return false;
            e.Use();
            OrbitSfx.Play("tick", .48f);
            return true;
        }

        void SkipHint()
        {
            if (Event.current.type != EventType.Repaint) return;
            var r = new Rect(vw - 172, RefH - 44, 148, 28);
            CastBox(r, new Color(.016f, .032f, .054f, .88f));
            var ink = new Color(.68f, .8f, .87f);
            Frame(new Rect(r.x + 12, r.y + 6, 11, 16), ink, 1);
            CastBox(new Rect(r.x + 13, r.y + 7, 4, 6), CastGold);
            Lbl(new Rect(r.x + 28, r.y, 114, 28), UiText("클릭해서 넘기기", "Click to skip"), center);
        }

        void OnGUI()
        {
            if (sim == null) return;
            Styles();
            float asp = Screen.width / (float)Mathf.Max(1, Screen.height);
            if (asp < MinAspect) { scale = Screen.width / (RefH * MinAspect); vw = RefH * MinAspect; oy = (Screen.height / scale - RefH) / 2; }   // 📐 09-29 16:9보다 좁으면(16:10 · 4:3 · 5:4) 16:9 폭이 다 들어가게 줄이고 위아래는 띠 — 16:10 에서 증권 왼쪽 탭이 판 밑에 깔리고 설정 단추가 「시세 멈춤」을 덮었다
            else { scale = Screen.height / RefH; vw = Screen.width / scale; oy = 0; }
            ox = Mathf.Max(0, (vw - 960) / 2);
            var contactKick=game.BossCockpitKick*(game.ViewRect.height/540f);
            // GUI Y grows downward; world/screen Y grows upward. Match the camera's physical impulse.
            GUI.matrix = Matrix4x4.TRS(new Vector3(contactKick.x, oy * scale-contactKick.y, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            if (game.SaveBlocked || game.SaveFailed) { ProtectedSavePanel(); return; }
            if (exitEndlessAsk) { ExitEndlessDialog(); return; }
            if (lockerOpen) { DrawLocker(); return; }
            if (diaryOpen) { DrawDiary(); return; }
            int award=ReadyAward();
            if(award>=0)
            {
                if(Event.current.type==EventType.Repaint)
                {
                    if(CastOn)ClonePanel();
                    else DrawHudLayers();
                }
                AwardCard(award);
                return;
            }
            if(Talking && TakeSkipClick()){AdvanceRadioInput();return;}
            if (!Talking && Time.unscaledTime<radioClickAfter && flow==2 && !ModalUp &&
                Event.current.type==EventType.MouseDown) { Event.current.Use(); return; }
            if (CastOn)
            {
                if (CanSkipCast && TakeSkipClick()) { SkipCast(); return; }
                if (castPhase == 12 || castPhase == 13) { flow = 2; if (Event.current.type == EventType.Repaint) { GUI.enabled = false; Strip(); GUI.enabled = true; } }   // 주포 고르기 뒤는 조종실
                if (Event.current.type == EventType.Repaint || castPhase == 6 || castPhase == 12 || castPhase == 13)
                { if (castPhase == 13) PickConfirmed(); else ClonePanel(); if (castPhase <= 1 && !FirstAccident) ChatDraw(); }   // 폭발 순간엔 채팅 폭주가 보이게
                if (CanSkipCast) SkipHint();
                return;
            }
            if (OpeningOn) { Opening(); return; }
            bool canSkip = (BossArrivalActive ? ArrivalAge >= IdentifyAt : CockpitBooting) && !ModalUp;
            if (canSkip && TakeSkipClick())
            {
                if (BossArrivalActive) SkipBossArrival();
                else bootAt = -10;
                return;
            }
            var ev = Event.current; var inputType = ev.type;
            bool maskTopModal = (settingsOpen || wipeAsk || forkCompare >= 0) && (ev.isMouse || ev.isKey || inputType == EventType.ScrollWheel);
            try
            {
                if (maskTopModal) ev.type = EventType.Ignore;
                DrawHudLayers();
                if (forkCompare >= 0)
                {
                    if (!settingsOpen && maskTopModal && ev.type == EventType.Ignore) ev.type = inputType;
                    ForkComparison();
                }
                if (wipeAsk)
                {
                    if (maskTopModal && !settingsOpen && ev.type == EventType.Ignore) ev.type = inputType;
                    WipeConfirm();
                }
            }
            finally { if (maskTopModal && ev.type == EventType.Ignore) ev.type = inputType; }
            if (canSkip) SkipHint();
            if (!wipeAsk && !EndingFilm && (settingsOpen || !sim.HomeQuiet && zoomInT<=0 && zoomOutT<=0)) VolumeButton();
        }

        void DrawHudLayers()
        {
            if (oy > 0.5f && Event.current.type == EventType.Repaint) { GUI.color = new Color(0.01f, 0.012f, 0.02f); GUI.DrawTexture(new Rect(-4, -oy - 4, vw + 8, oy + 4), white); GUI.DrawTexture(new Rect(-4, RefH, vw + 8, oy + 4), white); GUI.color = Color.white; }
            if (BossArrivalActive)
            {
                ZoomInCockpit();
                DrawBossArrival();
                return;
            }
            if (sim.HomeQuiet) { HomeFinalShot(); return; }
            DrawSupportFireworks();
            Effects();
            if (lobby && sim.R.over && !sim.M.won)
            {   // 🚪 로비 — 켜면 여기부터
                if (flow == 0 || flow == 1) flow = 2;
                GUI.enabled = !settingsOpen; Lobby(); GUI.enabled = true;
                return;
            }
            if (!sim.R.over)
            {
                Storm(); WindowEdge();
                if (launchT>0) Launch();
                if (zoomInT<=.20f)
                {
                    Pops(); Notices(); DrawEncoreTitle(); RunHud(); VolleyGauge(); AwkGaugeDraw(); FlightWarning();
                }
                if (sim.HomeFlight) HomeSweepLight();
                ZoomInCockpit();
            }
            if (sim.M.won) { Ending(); return; }
            else if (sim.R.over)
            {
                if (flow == 0) flow = 2;                                // 켜자마자 · 파산 뒤 = 조종실
                GUI.enabled = !newsOpen && !settingsOpen && !sim.RecapReady;             // 모달 뒤 버튼 막음 — 뉴스 닫기가 뒤 전광판에 먹혀 다시 열렸다 (09-24 27번)
                var deckMatrix=GUI.matrix;
                RadioGesture();
                if (flow == 1) FlowResult(); else Strip();
                GUI.matrix=deckMatrix;                    // 정비고 · 가게 ← 조종실 (좌우로 밀린다)
                GUI.enabled = true;
                if (CockpitBooting) { CockpitBoot(); return; }
            }
            if (newsOpen) News();
            BuyFxDraw();                                               // ✨ 칸 · 부품 연출 (어느 화면이든)                                            // 💸 빚 갚기 연출
            if (!sim.M.won && sim.R.over && flow != 2 && flow != 3) Ticker();
            ActCard();
            GuideBar();
            if(zoomInT<=0&&zoomOutT<=0){
                LiveDraw(); ChatDraw();
            }
            if (sim.R.over && !sim.M.won) RadioBox();
            if (!sim.R.over) { MoonVentGuides(); BossSight(); }                                            // 📺 자막 · 마지막 출동 테 · 💬 시청자 채팅 (대화 창 아래)
            Opening();
        }

        SweepRun cardRun; bool cardOk; float cardFlash;
        // 🧭 안내 띠 — 새 방이 생기거나 처음 들어갈 때 한 번 (09-24 사장님 32번 「사면 자연스럽게 이용하게」)
        string guideMsg; float guideT;
        public void Guide(string msg) { guideMsg = msg; guideT = 6f; OrbitSfx.Play("supply", 0.6f); }
        void GuideBar()
        {
            if (guideT <= 0 || guideMsg == null) return;
            guideT -= UiDt;
            float a = Mathf.Clamp01(guideT / 0.5f) * Mathf.Clamp01((6f - guideT) / 0.25f);
            var r = new Rect(vw / 2 - 300, 64, 600, 36);
            GUI.color = new Color(0.06f, 0.08f, 0.05f, 0.94f * a); GUI.DrawTexture(r, white);
            Frame(r, new Color(0.44f, 0.81f, 0.59f, a * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 6))), 2);
            GUI.color = new Color(1, 1, 1, a); Lbl(r, "<size=14><color=#bff4d0>" + guideMsg + "</color></size>", center);
            GUI.color = Color.white;
        }

        // 🚀 전탄 게이지 — 화면 아래 가운데 (무기 둘부터). 차오르면 빨개지고, 퍼붓는 동안은 빛난다
        public static bool VolleyReq; public bool overVolley;
        // 🚀 전탄 발사 단추 — 계기판 가운데 아래. 차면 빛나며 기다리고, 누르거나 Space (09-26 사장님 「스킬처럼 수동으로」 · 시안 https://claude.ai/artifact/1hpRaMr1i8S6ABeTV4XSEP)
        /// <summary>✨ 11-08 각성 게이지 (a4a9fe48) — 고른 배의 전용 각성 칸이 있으면 · 전탄 게이지 위 (없으면 그 자리) · 둥근 빛 대신 사각 테</summary>
        void AwkGaugeDraw()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!sim.AwkOwned || sim.R == null) return;
            float k = Mathf.Clamp01((float)sim.AwkGauge);
            double wait = sim.AwakeningWait;
            bool full = k >= 1 && wait <= 0;
            var r = new Rect(vw / 2 - 90, sim.VolleyOn ? RefH - 60 : RefH - 36, 180, sim.VolleyOn ? 20 : 30);
            float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8);
            if (full) EdgeGlow(r, new Color(0.75f, 0.55f, 1f), reduceMotion ? 0.55f : 0.35f + 0.4f * p);
            GUI.color = full ? new Color(0.45f, 0.3f, 0.8f) : new Color(0.08f, 0.06f, 0.12f, 0.92f); GUI.DrawTexture(r, white);
            Frame(r, full ? new Color(0.85f, 0.75f, 1f) : new Color(0.32f, 0.26f, 0.5f), full ? 2 : 1);
            GUI.color = new Color(0.75f, 0.6f, 1f); GUI.DrawTexture(new Rect(r.x + 6, r.yMax - 6, (r.width - 12) * k, 3), white); GUI.color = Color.white;
            string status = full ? Loc.T("각성 · 다음 사격")
                : wait > 0 ? UiText("뇌운 핵 · ", "Storm · ") + (Mathf.Ceil((float)wait * 10) / 10).ToString("0.0") + UiText("초", "s")
                : Loc.T("각성 ") + Mathf.FloorToInt(k * 100) + "%";
            Lbl(new Rect(r.x, r.y + 1, r.width, r.height - 4), "<size=12><b><color=" + (full ? "#ffffff>" : "#b9a6e8>") + status + "</color></b></size>", center);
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
            if (ready) EdgeGlow(r, new Color(1f, 0.6f, 0.25f), reduceMotion ? 0.55f : 0.35f + 0.4f * p);   // 둥근 빛 대신 사각 테 · 꺾쇠 (11-22)
            GUI.color = ready ? new Color(0.95f, 0.45f + 0.15f * p, 0.18f) : firing ? new Color(0.35f, 0.28f, 0.14f) : new Color(0.1f, 0.085f, 0.06f, 0.92f); GUI.DrawTexture(r, white);
            Frame(r, ready ? new Color(1f, 0.87f, 0.58f) : new Color(0.35f, 0.29f, 0.17f), ready ? 2 : 1);
            GUI.color = new Color(0.23f, 0.17f, 0.06f); GUI.DrawTexture(new Rect(r.x + 6, r.yMax - 7, r.width - 12, 4), white);
            GUI.color = firing ? Color.white : ready ? new Color(1f, 0.96f, 0.84f) : SweepGame.Amber; GUI.DrawTexture(new Rect(r.x + 6, r.yMax - 7, (r.width - 12) * k, 4), white);
            GUI.color = Color.white;
            string t = firing ? Loc.T("<color=#ffffff>발사 중!</color>") : ready ? Loc.T("<color=#2a1400>전탄 발사 · Space</color>") : Loc.T("<color=#8a7a5a>전탄 ") + Mathf.FloorToInt(k * 100) + "%</color>";
            Lbl(new Rect(r.x, r.y + 2, r.width, 20), "<size=13><b>" + t + "</b></size>", center);
            if (Bt(r, GUIContent.none, GUIStyle.none) && ready) VolleyReq = true;
        }

    }
}
