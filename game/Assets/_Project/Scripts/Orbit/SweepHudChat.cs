using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 💬 12-04 시청자 채팅 — 팁은 시청자 말투 · 스토리는 괴담처럼(핵심은 관리자가 지움) · NPC 는 지시만 · 사건 때 폭주
    //    🌀 목성부터 가끔 화면이 치지직 → 「#0」이 괴담을 도배 → 관리자 삭제 · 강퇴 (사장님 12-04)
    //    규칙(Sim) 안 건드림 · 화면 전용 · 간격 · 줄 수 · 조건은 임시값
    public partial class SweepHud
    {
        public void Donation(double value) => ChatAdd(Loc.T("후원 보너스 +") + KNum.Fmt(value), Loc.T("궤도 방송"), true);
        struct ChatLine { public string who, text; public float t, gap, delAfter, delAt; public bool named, gold, sys, ghost; }
        readonly List<ChatLine> chat = new List<ChatLine>();
        readonly Queue<ChatLine> chatQ = new Queue<ChatLine>();   // 쏟아질 줄 (폭주 · 괴담 · 침입)
        float chatNext = 3f, chatStoryNext = 25f, chatQNext, chatBurstUntil, chatDonNext = 8f, chatChainAt, intrudeNext = 40f, glitchAt = -10, glitchUntil = -10;
        double chatCashMark = -1; float viewers = 640;
        bool lowBurstDone; int chatRunNo = -1;
        readonly HashSet<string> missionShown = new HashSet<string>();
        const int ChatMax = 10;
        int ChatLines => Time.unscaledTime < chatBurstUntil ? 10 : 6;   // 임시값: 평소 6줄 · 폭주 10줄
        static readonly string[] ChatBoom = { "터졌다", "아아아", "F", "방송 사고 ㅋㅋㅋ", "잘 가", "또?", "ㅠㅠ", "다음 번호 가자", "관문 무슨 일이야", "아 거의 다 왔는데" };
        static readonly string[] ChatClear = { "깼다!!", "미쳤다", "다음 행성 가자", "ㅋㅋㅋㅋ", "와", "레전드", "후원 간다", "클립 땄다", "이게 되네", "!!!!!" };
        static readonly string[] ChatRec = { "신기록", "여기 처음 봄", "레전드 회차", "역대급", "#1 은 못 왔던 곳" };
        static readonly string[] ChatLast = { "제발", "깬다 깬다", "손 떨림", "여기서 터지면 끝", "후원 간다", "집중", "가즈아", "숨 참음" };
        static readonly string[] ChatLow = { "깬다 깬다", "조금만", "거의 다 됨", "한 대만 더" };
        static readonly string[] ChatChain = { "연쇄 미쳤다", "ㅋㅋㅋ 이게 다 터지네", "와 연쇄", "시원하다" };
        static readonly string[] ChatNicks = { "궤도덕후", "고철왕", "야간근무", "먼지구름", "토성까지", "위성이", "연쇄장인", "케슬러싫어", "청소광", "빔빔" };
        static readonly string[] ChatIdle = { "오늘 몇 번째 청소부임?", "브금 좋다", "궤도 청소 보면 잠 잘 옴", "출근 도장 찍었다", "ㅋㅋ 오늘도 성실", "잔해 소리 중독됨" };
        static readonly string[] ChatRun = { "쓸어 담는다", "오 연쇄", "깔끔하다", "저거 금고 아님?", "드론 일 잘하네", "ㅋㅋㅋ" };
        static readonly string[] ChatScared = { "ㄷㄷ", "소름", "괴담 ㄴㄴ", "이거 진짜임?", "무섭다", "그만해" };
        static readonly string[] ChatCensor = { "왜 지움?", "관리자 일함 ㅋㅋ", "방금 뭐였음", "캡처한 사람?" };
        static readonly string[] GhostLines = { "보고 있지", "캡슐 열지 마", "번호 세지 마", "관문 안에 우리 있어", "나도 청소부였어", "다음은 너야", "기록 이식 받지 마", "케슬러는 시청률만 봐", "원본은 #0", "여기서 멈춰" };

        // 괴담 — 조건(원본 영상 수 · 도달 행성) · 말하는 사람 · 줄들 · 지워질 줄 · 강퇴 · 한 번씩만 (M.flags "chat:N")
        struct ChatStory { public int tapes, zone, del; public bool kick; public string teller; public string[] lines; }
        static readonly ChatStory[] ChatStories =
        {
            new ChatStory { tapes = 0, zone = 1, teller = "심야라디오", del = 2, lines = new[] { "그거 앎? 관문은 원래 정거장이었대", "사람 살던 데", "케슬러 화물선이 일부러 들이받았다는 썰" } },
            new ChatStory { tapes = 1, zone = 0, teller = "익명", del = -1, lines = new[] { "방송 사고 난 회차는 다시보기가 안 됨", "지워짐", "#1 회차 캡처 가진 사람 있음?" } },
            new ChatStory { tapes = 1, zone = 1, teller = "케슬러퇴사자", del = 1, kick = true, lines = new[] { "나 케슬러 다녔었는데", "창고에 빈 캡슐이 수천 개 있음", "번호 다 붙어서" } },
            new ChatStory { tapes = 0, zone = 2, teller = "궤도덕후", del = 1, lines = new[] { "화성 관문 일련번호 읽어 봤는데", "KSL-0001", "케슬러 첫 발사 번호랑 같음" } },
            new ChatStory { tapes = 2, zone = 0, teller = "야간근무", del = 1, lines = new[] { "#2 마지막 화면 다시 봤는데", "관문 안에서 누가 손 흔들었음", "진짜로" } },
            new ChatStory { tapes = 2, zone = 3, teller = "심야라디오", del = 2, lines = new[] { "기록 이식 말인데", "기록만 옮기는 거 아니래", "기억도 같이" } },
            new ChatStory { tapes = 0, zone = 4, teller = "케슬러퇴사자", del = 2, lines = new[] { "관문은 치우라고 있는 게 아님", "방송하라고 있는 거", "시청률 떨어지면 하나 더 만듦" } },
            new ChatStory { tapes = 3, zone = 0, teller = "익명", del = 1, kick = true, lines = new[] { "청소부 원본 아직 살아 있다는 썰", "캡슐 맨 끝 번호 #0", "걔가 가끔 채팅 침" } },
            new ChatStory { tapes = 4, zone = 0, teller = "야간근무", del = 1, lines = new[] { "서 PD 원래 청소부였대", "몇 번이었는지는 아무도 모름" } },
            new ChatStory { tapes = 0, zone = 6, teller = "익명", del = 0, kick = true, lines = new[] { "원본 영상 다 모이면 다음 방송에서 다 나온다", "그래서 지우는 거임", "…" } },
        };

        public void TestChatFill() { ChatAdd(Loc.T("블랙홀은 크게 모아서 터뜨려야 이득이던데요")); ChatAdd(Loc.T("그거 앎? 관문은 원래 정거장이었대"), Loc.T("심야라디오")); var c = new ChatLine { who = Loc.T("심야라디오"), text = Loc.T("케슬러 화물선이 일부러 들이받았다는 썰"), t = Time.unscaledTime - 5, delAt = Time.unscaledTime - 1 }; chat.Add(c); ChatAdd(Loc.T("왜 지움?")); ChatAdd(Loc.T("남은 출동 ") + 2 + Loc.T(" · 화력 괜찮나?")); }   // 촬영용
        public void TestIntrude() { Intrude(); }   // 촬영용

        void ChatAdd(string text, string who = null, bool gold = false)
        {
            // Ordinary remarks should not repeat while the previous one is still readable.
            if (!gold) for (int i = chat.Count - 1; i >= 0; i--)
                if (Time.unscaledTime - chat[i].t < 35 && chat[i].text == text) return;
            bool named = who != null;
            if (who == null) who = Loc.T(ChatNicks[Random.Range(0, ChatNicks.Length)]);
            chat.Add(new ChatLine { who = who, text = text, t = Time.unscaledTime, named = named, gold = gold, delAt = -1 });
            while (chat.Count > ChatMax) chat.RemoveAt(0);
            viewers += Random.Range(2f, 9f);
        }

        void ChatQueue(string text, string who = null, float gap = 0.1f, float delAfter = 0, bool sys = false, bool ghost = false, bool named = false)
        {
            chatQ.Enqueue(new ChatLine { text = text, who = who, gap = gap, delAfter = delAfter, sys = sys, ghost = ghost, named = named });
        }

        /// <summary>채팅 폭주 — n 줄을 gap 초마다 쏟는다 · 그동안 칸이 10줄로</summary>
        void ChatBurst(string[] pool, int n, float gap = 0.1f)
        {
            int previous = -1;
            for (int i = 0; i < n; i++) { int pick = Random.Range(0, pool.Length); if (pick == previous && pool.Length > 1) pick = (pick + 1) % pool.Length; previous = pick; ChatQueue(Loc.T(pool[pick]), null, Mathf.Max(.22f, gap * Random.Range(.8f, 1.4f))); }
            chatBurstUntil = Mathf.Max(chatBurstUntil, Time.unscaledTime + n * Mathf.Max(.22f, gap) + 3f);
            viewers *= 1.12f;
        }

        /// <summary>매 프레임 (연출 중에도) — 줄 쏟기 · 삭제 예약 · 시청자 수</summary>
        void ChatPump()
        {
            if (sim == null) return;
            if (settingsOpen || newsOpen || DlgOn || lobby) return; // Do not consume unseen dialogue behind a reading screen.
            float now = Time.unscaledTime;
            if (chatQ.Count > 0 && now >= chatQNext)
            {
                var q = chatQ.Dequeue();
                q.t = now; q.delAt = q.delAfter > 0 ? now + q.delAfter : -1;
                if (q.who == null && !q.sys) q.who = Loc.T(ChatNicks[Random.Range(0, ChatNicks.Length)]);
                chat.Add(q); while (chat.Count > ChatMax) chat.RemoveAt(0);
                viewers += Random.Range(2f, 9f);
                chatQNext = now + (chatQ.Count > 0 ? chatQ.Peek().gap : 0.1f);
            }
            float target = 600 + 450 * sim.Frontier + 90 * sim.M.clone;   // 임시값: 시청자 = 행성 · 번호
            target = sim.Lv("z8_donate") > 0 ? (float)sim.AudienceIndex : target * (float)sim.AudienceMultiplier;
            if (LastRun) target *= 2.2f;
            viewers = Mathf.Lerp(viewers, target, Time.unscaledDeltaTime * 0.6f) + Random.Range(-1.5f, 1.5f);
        }

        bool LastRun => !sim.R.over && sim.GateUp && !sim.M.endless && sim.S.gateRuns <= 1;

        /// <summary>사건 — 0 출동 · 1 관문 파괴 · 2 기록 갱신 · 3 방송 사고</summary>
        public void ChatEvent(int kind)
        {
            float now = Time.unscaledTime;
            if (kind == 0)
            {
                lowBurstDone = false; chatCashMark = sim.S.cash; chatRunNo = sim.S.runs;
                if (LastRun) { ShowLower(Loc.T("마지막 출동"), Loc.T("남은 출동 1"), false); ChatAdd(Loc.T("이번에 못 깨면 끝이야."), Loc.T("고 영감")); ChatBurst(ChatLast, 6, 0.15f); }
                else ChatAdd(Loc.T(new[] { "출동!", "가즈아", "오늘은 멀리 가자" }[Random.Range(0, 3)]));
            }
            else if (kind == 1) ChatBurst(ChatClear, 14, 0.09f);   // 관문 붕괴 카드가 이미 크게 떠서 자막은 빼고 채팅만
            else if (kind == 2) { ShowLower(Loc.T("역대 최고 기록"), SweepSim.Orbits[SweepSim.OrbitOrder[Mathf.Clamp(sim.Frontier, 0, SweepSim.OrbitOrder.Length - 1)]].name + Loc.T(" 첫 도착"), true); ChatBurst(ChatRec, 8, 0.12f); }
            else if (kind == 3) ChatBurst(ChatBoom, 12, 0.08f);
            chatNext = now + 4f;
        }

        /// <summary>괴담 한 편 — 한 사람이 몇 줄 · 핵심 줄은 관리자가 지움 · 가끔 강퇴 · 다른 시청자가 받음</summary>
        void TellStory(ChatStory st)
        {
            string teller = Loc.T(st.teller);
            for (int i = 0; i < st.lines.Length; i++) ChatQueue(Loc.T(st.lines[i]), teller, i == 0 ? 0.1f : 1.6f, i == st.del ? 1.8f : 0);
            if (st.kick) ChatQueue(teller + Loc.T(" 님이 강퇴되었습니다."), null, 1.4f, 0, true);
            int n = Random.Range(2, 4);
            for (int i = 0; i < n; i++) ChatQueue(Loc.T(st.del >= 0 && i == 0 ? ChatCensor[Random.Range(0, ChatCensor.Length)] : ChatScared[Random.Range(0, ChatScared.Length)]), null, 0.8f);
        }

        /// <summary>🌀 침입 — 화면이 점점 치지직 · 「#0」 이 괴담 도배 · 관리자가 한꺼번에 지우고 강퇴</summary>
        void Intrude()
        {
            float now = Time.unscaledTime; int n = Random.Range(8, 12); float gap = 0.32f, total = 1.2f + n * gap;
            glitchAt = now; glitchUntil = now + total + 1.2f;
            ChatQueue("…", "#0", 1.2f, total - 1.2f + 0.6f, false, true);
            for (int i = 1; i < n; i++) ChatQueue(Corrupt(Loc.T(GhostLines[Random.Range(0, GhostLines.Length)])), "#0", gap * Random.Range(0.5f, 1.5f), total - (1.2f + i * gap) + 0.6f, false, true);
            ChatQueue(Loc.T("#0 님이 강퇴되었습니다."), null, 0.9f, 0, true);
            ChatQueue(Loc.T("관리자: 방송과 무관한 채팅은 삭제됩니다."), null, 0.6f, 0, true);
            ChatQueue(Loc.T(ChatCensor[Random.Range(0, ChatCensor.Length)]), null, 0.9f);
            ChatQueue(Loc.T(ChatScared[Random.Range(0, ChatScared.Length)]), null, 0.6f);
            chatBurstUntil = Mathf.Max(chatBurstUntil, now + total + 4f);
        }

        static string Corrupt(string s)
        {
            var a = s.ToCharArray(); string junk = "#%&@?";
            for (int i = 0; i < a.Length; i++) if (a[i] != ' ' && Random.value < 0.22f) a[i] = junk[Random.Range(0, junk.Length)];
            return new string(a);
        }

        void ChatTick()
        {
            if (sim == null || lobby || CastOn || sim.M.won || settingsOpen || newsOpen || DlgOn || PlayerPrefs.GetInt("orbit.chat", 1) == 0) return;
            float now = Time.unscaledTime; var S = sim.S;
            int zone = Mathf.Max(sim.M.bestZone, sim.Frontier);
            if (zone >= 4 && now > intrudeNext && chatQ.Count == 0) { intrudeNext = now + Mathf.Max(35f, Random.Range(80f, 120f) - zone * 7f); Intrude(); return; }   // 임시값: 목성부터 · 멀수록 자주
            if (!sim.R.over)
            {
                if (chatRunNo != S.runs) ChatEvent(0);
                string mk = sim.M.clone + ":" + sim.Frontier;   // 관문 등장 — 그 행성 첫 출동에 한 번 (서 PD 는 지시만)
                if (sim.HasGate && sim.GateJunk != null && S.gateRuns >= (sim.Frontier == 0 ? SweepSim.GateRunsFirst : SweepSim.GateRunsN) && !missionShown.Contains(mk))
                { missionShown.Add(mk); ShowLower(Loc.T("이번 주 미션"), Loc.T("관문 파괴"), false); ChatAdd(Loc.T("기한은 출동 ") + S.gateRuns + Loc.T("번입니다."), Loc.T("서 PD")); }
                if (!lowBurstDone && sim.GateJunk != null && sim.GateLeft < 0.15f) { lowBurstDone = true; ChatBurst(ChatLow, 6, 0.12f); }
                if (sim.R.chain >= 20 && now - chatChainAt > 8f) { chatChainAt = now; ChatBurst(ChatChain, 4, 0.12f); }
                if (now >= chatDonNext) { chatDonNext = now + Random.Range(7f, 11f) / (1 + (float)sim.DonationRate); double got = S.cash - chatCashMark; chatCashMark = S.cash; if (got > 0) ChatAdd(Loc.T("님 후원 ₩") + KNum.Fmt(System.Math.Max(1, System.Math.Round(got * 0.25))), Loc.T(ChatNicks[Random.Range(0, ChatNicks.Length)]), true); }
            }
            if (now < chatNext || chatQ.Count > 0) return;
            chatNext = now + (LastRun ? Random.Range(0.8f, 1.5f) : Random.Range(4.5f, 7.5f));   // 임시값 · 마지막 출동은 빠르게
            if (LastRun) { ChatAdd(Loc.T(ChatLast[Random.Range(0, ChatLast.Length)])); return; }
            if (now > chatStoryNext)
            {   // 괴담 (조건 맞는 것 중 처음 · 한 번만)
                for (int i = 0; i < ChatStories.Length; i++)
                {
                    var st = ChatStories[i]; string flag = "chat:" + i;
                    if (sim.M.tapes < st.tapes || zone < st.zone || sim.M.flags.Contains(flag)) continue;
                    sim.M.flags.Add(flag); TellStory(st); chatStoryNext = now + 45f;
                    return;
                }
            }
            if (!sim.R.over)
            {
                if (sim.HasGate && sim.GateJunk != null && S.gateRuns <= 2 && Random.value < 0.4f) { ChatAdd(Loc.T("관문 아직 남았는데…")); return; }
                ChatAdd(Loc.T(ChatRun[Random.Range(0, ChatRun.Length)])); return;
            }
            if (flow == 3 && now >= chatSkillNext && chatQ.Count == 0)
            {
                chatSkillNext = now + 24;
                ChatAdd(ContextualSkillChat());
                return;
            }
            if (S.runs == 0 && flow == 2) { ChatAdd(Loc.T("첫 출동 가 보자")); return; }
            if (sim.GateUp && S.gateRuns <= 2 && Random.value < 0.6f) { ChatAdd(Loc.T("남은 출동 ") + S.gateRuns + Loc.T(" · 화력 괜찮나?")); return; }
            if (Random.value < 0.55f) { ChatAdd(ContextualSkillChat()); return; }
            ChatAdd(Loc.T(ChatIdle[Random.Range(0, ChatIdle.Length)]));
        }

        float chatSkillNext, chatPurchaseNext;
        string ContextualSkillChat()
        {
            int major = System.Array.FindIndex(SweepSim.Nodes, n => n.id == SweepSim.PlanetBigOneId(sim.Frontier));
            if (major >= 0 && sim.S.lv[major] == 0 && sim.State(major) == NodeSt.Poor)
                return sim.NodeName(major) + UiText("까지 모아 보는 것도 괜찮겠네", " might be worth saving for.");
            if (major >= 0 && sim.S.lv[major] == 0 && sim.State(major) == NodeSt.Can)
                return sim.NodeName(major) + UiText(" 열렸네 다음 판 달라지겠다", " is available. That could change the next run.");
            if (sim.AutoUnlocked && game.autoMode) return UiText("이젠 알아서 도네 다음엔 뭘 달아줄까", "It's working on its own now. What should we fit next?");
            if (sim.GateUp) return UiText("관문 피해는 다음 출동에도 이어지더라", "Gate damage carries over to the next run.");
            if (sim.Lv("c_pow") == 0) return UiText("단단한 잔해엔 주포 위력이 도움 되겠네", "More primary damage would help with the tough debris.");
            if (sim.Lv("b_n") > 0) return UiText("블랙홀 모이는 거 보는 맛이 있네", "Watching that black hole gather debris is satisfying.");
            if (sim.Lv("d_n") > 0) return UiText("드론이 옆에서 같이 치워주는구나", "The drones are cleaning alongside us.");
            return UiText("누르고 있어도 계속 쏘네 손가락 좀 쉬자", "Holding fire works too. Give your clicking finger a rest.");
        }
        void ChatSkillPurchased(int stat)
        {
            if (Time.unscaledTime < chatPurchaseNext || chatQ.Count > 0 || PlayerPrefs.GetInt("orbit.chat", 1) == 0) return;
            chatPurchaseNext = Time.unscaledTime + 12;
            string id = SweepSim.Nodes[stat].id;
            string text = id == "c_fuel" ? UiText("이번엔 좀 더 오래 돌겠네", "A little more time out there now.")
                : id == "c_pow" ? UiText("오 화력 올렸다 다음 판 기대됨", "Oh, more firepower. Next run should be good.")
                : id == "c_rad" ? (sim.Ship == SweepSim.HarpoonShip ? UiText("튕기는 횟수 늘었네 다음 판에 보자", "More bounces now. Watch the next run.") : UiText("이제 붙어 있는 잔해를 같이 맞히겠네", "That should catch more clustered debris."))
                : id == "d_n" ? UiText("드론 늘었다 옆에서 같이 치워주겠네", "More drones to clean up alongside us.")
                : id == "w_laser" ? UiText("쏘다 보면 레이저도 터지는 거네", "So the laser can trigger while firing.")
                : id == "b_n" ? UiText("맞히다 보면 블랙홀 뜨는 거구나", "Hits can open a black hole now.")
                : id == "n_seed" ? UiText("별은 출동하고 12초 뒤에 뜬대", "The first star appears 12 seconds into the run.")
                : id == "e_val" ? UiText("같은 잔해도 이제 더 쳐주네ㅋㅋ", "Same debris, better payout now lol")
                : SweepSim.Nodes[stat].branch == "eco" ? UiText("돈 버는 쪽으로 가는구나ㅋㅋ", "Going for the money build lol")
                : UiText("방금 찍은 거 다음 판에 써보자", "Let's see that upgrade in the next run.");
            ChatQueue(text, null, .65f); chatQNext = Mathf.Max(chatQNext, Time.unscaledTime + .65f);
        }
        // Shared stationary anchor across flight, cockpit and skill-map broadcasts.
        Rect DockChatRect => new Rect(ox + 12, RefH - 148 - 72, 290, 148);
        bool PlanetChatReserved => PlayerPrefs.GetInt("orbit.chat", 1) != 0;
        bool ChatVisible()
        {
            if (lobby || CastOn && castPhase > 1 || sim.M.won || settingsOpen || newsOpen || DlgOn || PlayerPrefs.GetInt("orbit.chat", 1) == 0) return false;
            return !sim.R.over || flow == 2 || flow == 3 && sim.S.main >= 0;
        }
        void ChatDraw()
        {
            if (!ChatVisible() || Event.current.type != EventType.Repaint) return;
            bool run = !sim.R.over;
            // Keep mission targets, results and reading surfaces free of chat overlays.
            int lines = run ? 1 : 6;
            float baseA = run ? 0.8f : 0.95f, w = 290, lh = 20, hh = 18;
            var box = DockChatRect;
            float now = Time.unscaledTime; bool glitch = now < glitchUntil;
            CastBox(box, new Color(0.02f, 0.03f, 0.05f, run ? 0.55f : 0.45f));   // 출동 중엔 밝은 행성 위라 바탕 조금 진하게
            CastBox(new Rect(box.x, box.y, 1, box.height), glitch && Random.value < 0.5f ? SweepGame.Red : new Color(0.3f, 0.36f, 0.48f, 0.5f * baseA));
            var st = new GUIStyle(label) { fontSize = 12, clipping = TextClipping.Clip, wordWrap = false };
            // 머리 — ■ LIVE · 시청자 수 (평소 방송 표시는 이것뿐 · 사장님 「최소」)
            bool blink = LastRun && Mathf.FloorToInt(now * 3) % 2 == 0;
            CastBox(new Rect(box.x + 8, box.y + 7, 6, 6), blink ? Color.white : SweepGame.Red);
            Lbl(new Rect(box.x + 18, box.y + 1, 120, 18), "<size=11><color=#ff5a4d><b>LIVE</b></color>  <color=#8a90a0>" + Loc.T("시청자") + " " + Mathf.RoundToInt(Mathf.Max(0, viewers)).ToString("N0") + "</color></size>", st);
            CastBox(new Rect(box.x + 6, box.y + hh, w - 12, 1), new Color(0.3f, 0.36f, 0.48f, 0.35f * baseA));
            // Stack from the newest message, giving long remarks two readable lines.
            st.wordWrap = true;
            float bottom = box.yMax - 4;
            int first = Mathf.Max(0, chat.Count - lines);
            for (int i = chat.Count - 1; i >= first; i--)
            {
                var c = chat[i]; float age = now - c.t;
                float a = baseA * Mathf.Clamp01(age / .22f) * (run ? Mathf.Clamp01((24f - age) / 3f) : Mathf.Lerp(1, .65f, Mathf.Clamp01((age - 24) / 30)));
                if (i < chat.Count - 2) a *= .88f;
                if (a <= 0.01f) continue;
                bool deleted = c.delAt > 0 && now >= c.delAt;
                string line;
                if (c.sys) line = "<color=#6b7385>" + c.text + "</color>";
                else if (deleted) line = "<color=#4e5566>" + c.who + "  " + Loc.T("관리자에 의해 삭제된 메시지입니다") + "</color>";
                else if (c.gold) line = "<color=#f2c14e>" + c.who + " " + c.text + "</color>";
                else
                {
                    string col = c.ghost ? "#ff5a4d" : c.named ? "#f2c14e" : "#6fd3ff";
                    string body = c.text;
                    line = "<color=" + col + ">" + c.who + "</color>  " + (c.ghost ? "<color=#d9d2c4>" + body + "</color>" : body);
                }
                float rowHeight = Mathf.Max(lh, st.CalcHeight(new GUIContent(line), w - 20) + 2);
                float y = bottom - rowHeight;
                if (y < box.y + hh + 4) break;
                bottom = y;
                if (c.gold) CastBox(new Rect(box.x + 2, y + 1, w - 4, rowHeight - 2), new Color(.95f, .76f, .31f, .12f * a));
                float jx = c.ghost && !deleted && !reduceMotion && flashLv == 0 ? Mathf.Sin(Mathf.Floor(now * 8)) : 0;
                GUI.color = new Color(1, 1, 1, a);
                Lbl(new Rect(box.x + 8 + jx, y, w - 20, rowHeight), line, st);
                GUI.color = Color.white;
            }
        }

        // 📺 방송 자막 (연출 밖) — 관문 등장 · 마지막 출동 · 기록
        string lowK, lowText; bool lowGold; float lowAt = -10;
        void ShowLower(string kicker, string text, bool gold) { lowK = kicker; lowText = text; lowGold = gold; lowAt = Time.unscaledTime; }

        void LiveDraw()
        {
            if (lobby || CastOn || sim.M.won || Event.current.type != EventType.Repaint) return;
            float now = Time.unscaledTime;
            if (LastRun && (reduceMotion || Mathf.FloorToInt(now * 2.5f) % 2 == 0)) Frame(new Rect(1, 1, vw - 2, RefH - 2), SweepGame.Red, 2);   // 마지막 출동 — 빨간 테
            float age = now - lowAt;
            if (age >= 0 && age < 3.4f)
            {
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01((3.4f - age) / 0.4f));
                LowerThird(lowK, lowText, lowGold, age, sim.R.over ? 250 : 72);   // 출동 중엔 왼쪽 위 (아래는 대화 창) · 조종실은 왼쪽 위쪽 (아래는 채팅)
                GUI.color = Color.white;
            }
            GlitchDraw(now);
        }

        /// <summary>🌀 치지직 — 침입 동안 점점 세졌다 사라짐 (가로 노이즈 줄 · 색 어긋남 · 잠깐 잡음)</summary>
        void GlitchDraw(float now)
        {
            if (now >= glitchUntil || now < glitchAt) return;
            float k = Mathf.Clamp01((now - glitchAt) / 1.6f) * Mathf.Clamp01((glitchUntil - now) / 0.8f);   // 점점 → 빠짐
            if (settingsOpen || newsOpen || DlgOn || lobby) return;
            if (sim.R.over || reduceMotion || flashLv > 0)
            {
                if (ChatVisible()) { var r = DockChatRect; CastBox(new Rect(r.x, r.y, r.width, 1), new Color(.65f, .29f, .25f, .35f * k)); }
                return;
            }
            int seed = Mathf.FloorToInt(now * 8);
            var rnd = new System.Random(seed);
            int bars = 1 + Mathf.RoundToInt(4 * k);
            for (int i = 0; i < bars; i++)
            {
                float y = 85 + (float)rnd.NextDouble() * (RefH - 180), h = 1 + (float)rnd.NextDouble() * 2 * k, x = (float)rnd.NextDouble() * vw * 0.6f, w = vw * (0.1f + (float)rnd.NextDouble() * 0.35f);
                float g = 0.5f + (float)rnd.NextDouble() * 0.5f;
                if (new Rect(x, y, w, h + 2).Overlaps(DockChatRect)) continue;
                CastBox(new Rect(x, y, w, h), new Color(g, g, g, .06f * k));
                if (rnd.NextDouble() < 0.5) { CastBox(new Rect(x + 4, y + h, w * 0.6f, 1), new Color(1f, 0.3f, 0.3f, 0.10f * k)); CastBox(new Rect(x - 4, y - 1, w * 0.6f, 1), new Color(0.3f, 0.9f, 1f, 0.10f * k)); }
            }

        }
    }
}
