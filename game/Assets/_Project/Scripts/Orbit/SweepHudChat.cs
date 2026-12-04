using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 💬 12-04 시청자 채팅 — 오른쪽 작은 칸 · 팁은 시청자 말투로 · 스토리를 조금씩 흘림 · 사건 때 몰아서 (사장님 「채팅창에서 스토리 · 이 스킬 좋다던데요」)
    //    규칙(Sim) 안 건드림 · 화면 전용 · 간격 · 줄 수는 임시값
    public partial class SweepHud
    {
        struct ChatLine { public string who, text; public float t; public bool named, gold; }
        readonly List<ChatLine> chat = new List<ChatLine>();
        readonly Queue<ChatLine> chatQ = new Queue<ChatLine>();   // 폭주 때 쏟아질 줄
        float chatNext = 3f, chatStoryNext = 20f, chatQNext, chatQGap = 0.1f, chatBurstUntil, chatDonNext = 8f, chatChainAt;
        double chatCashMark = -1; float viewers = 640;
        bool lastRunSaid, lowBurstDone; int chatRunNo = -1;
        readonly HashSet<string> missionShown = new HashSet<string>();
        const int ChatMax = 8;   // 폭주 때 8줄 · 평소 4줄 (임시값)
        int ChatLines => Time.unscaledTime < chatBurstUntil ? 8 : 4;
        static readonly string[] ChatBoom = { "터졌다", "아아아", "F", "방송 사고 ㅋㅋㅋ", "잘 가", "또?", "ㅠㅠ", "다음 번호 가자", "관문 무슨 일이야", "아 거의 다 왔는데" };
        static readonly string[] ChatClear = { "깼다!!", "미쳤다", "다음 행성 가자", "ㅋㅋㅋㅋ", "와", "레전드", "후원 간다", "클립 땄다", "이게 되네", "!!!!!" };
        static readonly string[] ChatRec = { "신기록", "여기 처음 봄", "레전드 회차", "역대급", "#1 은 못 왔던 곳" };
        static readonly string[] ChatLast = { "제발", "깬다 깬다", "손 떨림", "여기서 터지면 끝", "후원 간다", "집중", "가즈아", "숨 참음" };
        static readonly string[] ChatLow = { "깬다 깬다", "조금만", "거의 다 됨", "한 대만 더" };
        static readonly string[] ChatChain = { "연쇄 미쳤다", "ㅋㅋㅋ 이게 다 터지네", "와 연쇄", "시원하다" };
        static readonly string[] ChatNicks = { "궤도덕후", "고철왕", "야간근무", "먼지구름", "토성까지", "위성이", "연쇄장인", "케슬러싫어", "청소광", "빔빔" };

        // 스토리 — (번호 조건 · 행성 조건 · 누가 · 말) 한 번씩만 (M.flags "chat:N")
        struct ChatStory { public int tapes, zone; public string who, text; }
        static readonly ChatStory[] ChatStories =
        {
            new ChatStory { tapes = 0, zone = 1, text = "달 쪽 잔해 다 케슬러 로고 박혀 있지 않음?" },
            new ChatStory { tapes = 0, zone = 2, text = "저 관문 지난주엔 없었는데" },
            new ChatStory { tapes = 1, zone = 0, text = "#1 도 여기서 터졌던 거 기억함" },
            new ChatStory { tapes = 1, zone = 0, who = "서 PD", text = "방송 사고 원본은 제가 따로 챙겨 둡니다." },
            new ChatStory { tapes = 2, zone = 0, text = "청소부 번호 계속 올라가는 거 좀 무섭다" },
            new ChatStory { tapes = 2, zone = 3, text = "케슬러 발사일이랑 관문 생기는 날이 겹침" },
            new ChatStory { tapes = 0, zone = 4, text = "잔해 일부러 뿌리는 거 아님?" },
            new ChatStory { tapes = 3, zone = 0, who = "서 PD", text = "원본 세 개. 조금만 더 모으면 됩니다." },
            new ChatStory { tapes = 4, zone = 0, text = "복제 캡슐 대기열 몇 개 남았는지 아는 사람?" },
            new ChatStory { tapes = 0, zone = 6, who = "서 PD", text = "이번 회차 끝나면 할 얘기가 있어요." },
        };
        static readonly string[] ChatIdle = { "오늘 몇 번째 청소부임?", "브금 좋다", "궤도 청소 보면 잠 잘 옴", "출근 도장 찍었다", "ㅋㅋ 오늘도 성실", "잔해 소리 중독됨" };
        static readonly string[] ChatRun = { "쓸어 담는다", "오 연쇄", "깔끔하다", "저거 금고 아님?", "드론 일 잘하네", "ㅋㅋㅋ" };
        static readonly string[] ChatTips = { "블랙홀은 크게 모아서 터뜨려야 이득이던데요", "관문엔 주포가 제일 잘 먹힘", "드론은 작은 조각 담당", "연료 탱크 옆에서 터뜨려 봐", "부품 가게 특가 확인함?", "화력 먼저 찍는 게 국룰" };

        public void TestChatFill() { ChatAdd(Loc.T("블랙홀은 크게 모아서 터뜨려야 이득이던데요")); ChatAdd(Loc.T("저 관문 지난주엔 없었는데")); ChatAdd(Loc.T("방송 사고 원본은 제가 따로 챙겨 둡니다."), Loc.T("서 PD")); ChatAdd(Loc.T("남은 출동 ") + 2 + Loc.T(" · 화력 괜찮나?")); }   // 촬영용
        void ChatAdd(string text, string who = null, bool gold = false)
        {
            bool named = who != null;
            if (who == null) who = Loc.T(ChatNicks[Random.Range(0, ChatNicks.Length)]);
            chat.Add(new ChatLine { who = who, text = text, t = Time.unscaledTime, named = named, gold = gold });
            while (chat.Count > ChatMax) chat.RemoveAt(0);
            viewers += Random.Range(2f, 9f);
        }

        /// <summary>채팅 폭주 — n 줄을 gap 초마다 쏟는다 · 그동안 칸이 8줄로</summary>
        void ChatBurst(string[] pool, int n, float gap = 0.1f)
        {
            for (int i = 0; i < n; i++) chatQ.Enqueue(new ChatLine { text = Loc.T(pool[Random.Range(0, pool.Length)]) });
            chatQGap = gap; chatBurstUntil = Mathf.Max(chatBurstUntil, Time.unscaledTime + n * gap + 3f);
            viewers *= 1.12f;
        }

        /// <summary>매 프레임 (연출 중에도) — 폭주 줄 쏟기 · 시청자 수</summary>
        void ChatPump()
        {
            if (sim == null) return;
            float now = Time.unscaledTime;
            if (chatQ.Count > 0 && now >= chatQNext) { var q = chatQ.Dequeue(); ChatAdd(q.text); chatQNext = now + chatQGap * Random.Range(0.6f, 1.4f); }
            float target = 600 + 450 * sim.Frontier + 90 * sim.M.clone;   // 임시값: 시청자 = 행성 · 번호
            if (LastRun) target *= 2.2f;
            viewers = Mathf.Lerp(viewers, target, Time.unscaledDeltaTime * 0.6f) + Random.Range(-1.5f, 1.5f);
        }

        bool LastRun => !sim.R.over && sim.HasGate && !sim.M.endless && sim.S.gateRuns <= 1;

        /// <summary>사건 — 0 출동 · 1 관문 파괴 · 2 기록 갱신 · 3 방송 사고</summary>
        public void ChatEvent(int kind)
        {
            float now = Time.unscaledTime;
            if (kind == 0)
            {
                lastRunSaid = false; lowBurstDone = false; chatCashMark = sim.S.cash; chatRunNo = sim.S.runs;
                if (LastRun) { ShowLower(Loc.T("마지막 출동"), Loc.T("남은 출동 1"), false); ChatAdd(Loc.T("이번에 못 깨면 끝이야."), Loc.T("고 영감")); ChatBurst(ChatLast, 6, 0.15f); lastRunSaid = true; }
                else ChatAdd(Loc.T(new[] { "출동!", "가즈아", "오늘은 멀리 가자" }[Random.Range(0, 3)]));
            }
            else if (kind == 1) ChatBurst(ChatClear, 14, 0.09f);   // 관문 붕괴 카드가 이미 크게 떠서 자막은 빼고 채팅만 (지저분함 방지)
            else if (kind == 2) { ShowLower(Loc.T("역대 최고 기록"), SweepSim.Orbits[SweepSim.OrbitOrder[Mathf.Clamp(sim.Frontier, 0, SweepSim.OrbitOrder.Length - 1)]].name + Loc.T(" 첫 도착"), true); ChatBurst(ChatRec, 8, 0.12f); }
            else if (kind == 3) ChatBurst(ChatBoom, 12, 0.08f);
            chatNext = now + 4f;
        }

        void ChatTick()
        {
            if (sim == null || lobby || CastOn || sim.M.won) return;
            float now = Time.unscaledTime; var S = sim.S;
            if (!sim.R.over)
            {
                if (chatRunNo != S.runs) ChatEvent(0);
                // 관문 등장 — 그 행성 첫 출동에 한 번
                string mk = sim.M.clone + ":" + sim.Frontier;
                if (sim.HasGate && sim.GateJunk != null && S.gateRuns >= (sim.Frontier == 0 ? SweepSim.GateRunsFirst : SweepSim.GateRunsN) && !missionShown.Contains(mk))
                { missionShown.Add(mk); ShowLower(Loc.T("이번 주 미션"), Loc.T("관문 파괴"), false); ChatAdd(Loc.T("기한은 출동 ") + S.gateRuns + Loc.T("번입니다."), Loc.T("서 PD")); }
                // 관문 체력 얼마 안 남음 · 큰 연쇄 — 폭주
                if (!lowBurstDone && sim.GateJunk != null && sim.GateLeft < 0.15f) { lowBurstDone = true; ChatBurst(ChatLow, 6, 0.12f); }
                if (sim.R.chain >= 20 && now - chatChainAt > 8f) { chatChainAt = now; ChatBurst(ChatChain, 4, 0.12f); }
                // 후원 — 판에서 번 돈 일부를 금색 줄로 (돈 = 잔해 판매 + 후원)
                if (now >= chatDonNext) { chatDonNext = now + Random.Range(7f, 11f); double got = S.cash - chatCashMark; chatCashMark = S.cash; if (got > 0) ChatAdd(Loc.T("님 후원 ₩") + KNum.Fmt(System.Math.Max(1, System.Math.Round(got * 0.25))), Loc.T(ChatNicks[Random.Range(0, ChatNicks.Length)]), true); }
            }
            if (now < chatNext) return;
            chatNext = now + (LastRun ? Random.Range(0.8f, 1.5f) : Random.Range(4.5f, 7.5f));   // 임시값 · 마지막 출동은 빠르게
            if (LastRun) { ChatAdd(Loc.T(ChatLast[Random.Range(0, ChatLast.Length)])); return; }
            if (sim.R.over && now > chatStoryNext)
            {   // 스토리 한 줄 (조건 맞는 것 중 처음 · 한 번만)
                for (int i = 0; i < ChatStories.Length; i++)
                {
                    var st = ChatStories[i]; string flag = "chat:" + i;
                    if (sim.M.tapes < st.tapes || Mathf.Max(sim.M.bestZone, sim.Frontier) < st.zone || sim.M.flags.Contains(flag)) continue;
                    sim.M.flags.Add(flag); ChatAdd(Loc.T(st.text), st.who != null ? Loc.T(st.who) : null); chatStoryNext = now + 40f;
                    return;
                }
            }
            if (!sim.R.over)
            {
                if (sim.HasGate && sim.GateJunk != null && S.gateRuns <= 2 && Random.value < 0.4f) { ChatAdd(Loc.T("관문 아직 남았는데…")); return; }
                ChatAdd(Loc.T(ChatRun[Random.Range(0, ChatRun.Length)])); return;
            }
            // 조종실 · 트리 — 상황 팁 먼저
            if (S.runs == 0) { ChatAdd(Loc.T("첫 출동 가 보자")); return; }
            if (sim.HasGate && S.gateRuns <= 2 && Random.value < 0.6f) { ChatAdd(Loc.T("남은 출동 ") + S.gateRuns + Loc.T(" · 화력 괜찮나?")); return; }
            if (S.cash > 0 && S.cash >= sim.S.runAvg * 0.8f && Random.value < 0.4f) { ChatAdd(Loc.T("돈 남았는데 트리 안 찍음?")); return; }
            if (Random.value < 0.55f) { ChatAdd(Loc.T(ChatTips[Random.Range(0, ChatTips.Length)])); return; }
            ChatAdd(Loc.T(ChatIdle[Random.Range(0, ChatIdle.Length)]));
        }

        void ChatDraw()
        {
            if (lobby || CastOn && castPhase > 1 || sim.M.won || settingsOpen || Event.current.type != EventType.Repaint) return;
            bool run = !sim.R.over;
            int lines = ChatLines;
            float baseA = run ? 0.8f : 0.95f, w = 290, lh = 20, hh = 18;
            float bh = lh * lines + 10 + hh;
            var box = run ? new Rect(vw - w - 12, 232, w, bh) : flow == 2 ? new Rect(62, RefH - bh - 72, w, bh) : new Rect(vw - w - 12, RefH - bh - 64, w, bh);   // 조종실은 왼쪽 아래 콘솔 (오른쪽은 항로 홀로그램)
            CastBox(box, new Color(0.02f, 0.03f, 0.05f, run ? 0.55f : 0.45f));   // 출동 중엔 밝은 행성 위라 바탕 조금 진하게
            CastBox(new Rect(box.x, box.y, 1, box.height), new Color(0.3f, 0.36f, 0.48f, 0.5f * baseA));
            var st = new GUIStyle(label) { fontSize = 12, clipping = TextClipping.Clip, wordWrap = false };
            float now = Time.unscaledTime;
            // 머리 — ■ LIVE · 시청자 수 (평소 방송 표시는 이것뿐 · 사장님 「최소」)
            bool blink = LastRun && Mathf.FloorToInt(now * 3) % 2 == 0;
            CastBox(new Rect(box.x + 8, box.y + 7, 6, 6), blink ? Color.white : SweepGame.Red);
            Lbl(new Rect(box.x + 18, box.y + 1, 120, 18), "<size=11><color=#ff5a4d><b>LIVE</b></color>  <color=#8a90a0>" + Loc.T("시청자") + " " + Mathf.RoundToInt(Mathf.Max(0, viewers)).ToString("N0") + "</color></size>", st);
            CastBox(new Rect(box.x + 6, box.y + hh, w - 12, 1), new Color(0.3f, 0.36f, 0.48f, 0.35f * baseA));
            int first = Mathf.Max(0, chat.Count - lines);
            for (int i = first; i < chat.Count; i++)
            {
                var c = chat[i]; float age = now - c.t;
                float a = baseA * Mathf.Clamp01(age / 0.25f) * Mathf.Clamp01((22f - age) / 3f);   // 들어올 때 · 오래되면 흐려짐
                if (i < chat.Count - 2) a *= 0.7f;
                if (a <= 0.01f) continue;
                float y = box.y + hh + 4 + (lines - (chat.Count - first) + (i - first)) * lh;
                if (c.gold) CastBox(new Rect(box.x + 2, y + 1, w - 4, lh - 2), new Color(0.95f, 0.76f, 0.31f, 0.12f * a));   // 후원 줄
                string col = c.named || c.gold ? "#f2c14e" : "#6fd3ff", body = Fit(c.text, 12, w - 20 - st.CalcSize(new GUIContent(c.who + "  ")).x, st, 10);
                GUI.color = new Color(1, 1, 1, a);
                Lbl(new Rect(box.x + 8, y, w - 12, lh), c.gold ? "<color=#f2c14e>" + c.who + " " + body + "</color>" : "<color=" + col + ">" + c.who + "</color>  " + body, st);
                GUI.color = Color.white;
            }
        }

        // 📺 방송 자막 (연출 밖) — 관문 등장 · 마지막 출동 · 기록 · 관문 파괴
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
                LowerThird(lowK, lowText, lowGold, age, sim.R.over ? 330 : 72);   // 출동 중엔 왼쪽 위 (아래는 대화 창) · 조종실은 왼쪽 가운데
                GUI.color = Color.white;
            }
        }
    }
}
