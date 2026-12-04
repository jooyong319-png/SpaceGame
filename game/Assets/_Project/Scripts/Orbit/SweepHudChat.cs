using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 💬 12-04 시청자 채팅 — 오른쪽 작은 칸 · 팁은 시청자 말투로 · 스토리를 조금씩 흘림 · 사건 때 몰아서 (사장님 「채팅창에서 스토리 · 이 스킬 좋다던데요」)
    //    규칙(Sim) 안 건드림 · 화면 전용 · 간격 · 줄 수는 임시값
    public partial class SweepHud
    {
        struct ChatLine { public string who, text; public float t; public bool named; }
        readonly List<ChatLine> chat = new List<ChatLine>();
        float chatNext = 3f, chatStoryNext = 20f;
        const int ChatMax = 4;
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
        void ChatAdd(string text, string who = null)
        {
            bool named = who != null;
            if (who == null) who = Loc.T(ChatNicks[Random.Range(0, ChatNicks.Length)]);
            chat.Add(new ChatLine { who = who, text = text, t = Time.unscaledTime, named = named });
            while (chat.Count > ChatMax) chat.RemoveAt(0);
        }

        /// <summary>사건 — 0 출동 · 1 관문 파괴 · 2 기록 갱신</summary>
        public void ChatEvent(int kind)
        {
            string[] pool = kind == 0 ? new[] { "출동!", "가즈아", "오늘은 멀리 가자" } : kind == 1 ? new[] { "깼다!!", "미쳤다", "다음 행성 가자", "ㅋㅋㅋㅋ" } : new[] { "신기록", "여기 처음 봄", "레전드 회차" };
            int n = kind == 0 ? 1 : 3;
            for (int i = 0; i < n; i++) ChatAdd(Loc.T(pool[Random.Range(0, pool.Length)]));
            chatNext = Time.unscaledTime + 4f;
        }

        void ChatTick()
        {
            if (sim == null || lobby || CastOn || sim.M.won) return;
            float now = Time.unscaledTime;
            if (now < chatNext) return;
            chatNext = now + Random.Range(4.5f, 7.5f);   // 임시값
            var S = sim.S;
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
            if (chat.Count == 0 || lobby || CastOn || sim.M.won || settingsOpen || Event.current.type != EventType.Repaint) return;
            bool run = !sim.R.over;
            float baseA = run ? 0.8f : 0.95f, w = 290, lh = 20;
            float bh = lh * ChatMax + 10;
            var box = run ? new Rect(vw - w - 12, 232, w, bh) : flow == 2 ? new Rect(62, RefH - bh - 72, w, bh) : new Rect(vw - w - 12, RefH - bh - 64, w, bh);   // 조종실은 왼쪽 아래 콘솔 (오른쪽은 항로 홀로그램)
            CastBox(box, new Color(0.02f, 0.03f, 0.05f, run ? 0.55f : 0.45f));   // 출동 중엔 밝은 행성 위라 바탕 조금 진하게
            CastBox(new Rect(box.x, box.y, 1, box.height), new Color(0.3f, 0.36f, 0.48f, 0.5f * baseA));
            var st = new GUIStyle(label) { fontSize = 12, clipping = TextClipping.Clip, wordWrap = false };
            float now = Time.unscaledTime;
            for (int i = 0; i < chat.Count; i++)
            {
                var c = chat[i]; float age = now - c.t;
                float a = baseA * Mathf.Clamp01(age / 0.25f) * Mathf.Clamp01((22f - age) / 3f);   // 들어올 때 · 오래되면 흐려짐
                if (i < chat.Count - 2) a *= 0.7f;
                if (a <= 0.01f) continue;
                float y = box.y + 5 + (ChatMax - chat.Count + i) * lh;
                string col = c.named ? "#f2c14e" : "#6fd3ff", body = Fit(c.text, 12, w - 20 - st.CalcSize(new GUIContent(c.who + "  ")).x, st, 10);
                GUI.color = new Color(1, 1, 1, a);
                Lbl(new Rect(box.x + 8, y, w - 12, lh), "<color=" + col + ">" + c.who + "</color>  " + body, st);
                GUI.color = Color.white;
            }
        }
    }
}
