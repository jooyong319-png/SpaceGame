using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        struct ChatLine
        {
            public string who, text, color;
            public float t, gap, delAfter, delAt;
            public bool gold, sys, ghost, story, commissioning, tactical, suggestion;
            public string display;
            public bool displayDeleted;
            public float displayHeight;
            public GUIStyle displayStyle;
        }

        struct Reaction
        {
            public Remark line;
            public float due, expires;
            public int purchase;
        }

        readonly List<ChatLine> chat = new List<ChatLine>(12);
        readonly Queue<ChatLine> chatQ = new Queue<ChatLine>(); // Stories pause outside the cockpit.
        readonly Queue<Reaction> reactions = new Queue<Reaction>();
        readonly Queue<(string text, float time)> recentChat = new Queue<(string, float)>();
        readonly List<ChatLine> heldLines = new List<ChatLine>(5);
        float storyPaused = -1, storyAfter, storyAt;
        string storyFlag;
        bool chatFollowup;
        readonly HashSet<int> chatSuggested = new HashSet<int>();
        float chatNext, chatStoryNext, chatQNext, chatBurstUntil, chatChainAt, intrudeNext;
        float glitchAt = -10, glitchUntil = -10, viewers = 24, reactionAt, chatPurchaseNext;
        int chatImpacts, chatStops, chatFailures, chatSerial, chatClone = -1, chatRunNo = -1, chatScreen = -1;
        int chatChain, chatIdleNo, chatSuggestedStat = -1;
        bool nearEmpty, lowBurstDone, chatMoonShield, chatEnglish, chatWasOff, chatCore, chatSkillPending;
        bool chatFirstDrone, chatFirstHole, chatFirstStar, droneNamed, laserDebut;
        int chatArrivalZone = -1;
        const int LaserDamageCategory = 1; // SweepSim.WCat
        int lastBreakComment;
        const int ChatMax = 10;
        readonly System.Random chatRandom = new System.Random();
        float ChatWait(float min, float max) => Mathf.Lerp(min, max, (float)chatRandom.NextDouble());

        internal static class ChatCue
        {
            public const int Launch = 0, GateCleared = 1, NewRecord = 2, Crash = 3;
        }

        // 괴담 — 조건(원본 영상 수 · 도달 행성) · 말하는 사람 · 줄들 · 지워질 줄 · 강퇴 · 한 번씩만 (M.flags "chat:N")
        struct ChatStory { public int tapes, zone, del; public bool kick; public string teller; public string[] lines; }
        static readonly ChatStory[] ChatStories =
        {
            new ChatStory { tapes = 0, zone = 1, teller = "심야라디오", del = 2, lines = new[] { "그거 앎? 관문은 원래 정거장이었대", "사람 살던 데", "케슬러 화물선이 일부러 들이받았다는 썰" } },
            new ChatStory { tapes = 1, zone = 0, teller = "익명", del = -1, lines = new[] { "방송 사고 난 회차는 다시보기가 안 됨", "지워짐", "#1 회차 캡처 가진 사람 있음?" } },
            new ChatStory { tapes = 1, zone = 6, teller = "케슬러퇴사자", del = 1, kick = true, lines = new[] { "나 케슬러 다녔었는데", "창고에 빈 캡슐이 수천 개 있음", "번호 다 붙어서" } },
            new ChatStory { tapes = 0, zone = 3, teller = "궤도덕후", del = 1, lines = new[] { "화성 관문 일련번호 읽어 봤는데", "KSL-0001", "케슬러 첫 발사 번호랑 같음" } },
            new ChatStory { tapes = 2, zone = 0, teller = "야간근무", del = 1, lines = new[] { "#2 마지막 화면 다시 봤는데", "관문 안에서 누가 손 흔들었음", "진짜로" } },
            new ChatStory { tapes = 2, zone = 3, teller = "심야라디오", del = 2, lines = new[] { "기록 이식 말인데", "기록만 옮기는 거 아니래", "기억도 같이" } },
            new ChatStory { tapes = 0, zone = 10, teller = "케슬러퇴사자", del = 2, lines = new[] { "관문은 치우라고 있는 게 아님", "방송하라고 있는 거", "시청률 떨어지면 하나 더 만듦" } },
            new ChatStory { tapes = 3, zone = 5, teller = "익명", del = 1, kick = true, lines = new[] { "청소부 원본 아직 살아 있다는 썰", "캡슐 맨 끝 번호 #0", "걔가 가끔 채팅 침" } },
            new ChatStory { tapes = 4, zone = 0, teller = "야간근무", del = 1, lines = new[] { "서 PD가 늘 한발 빨라", "경보 울리기 전에 먼저 숨을 참더라" } },
            new ChatStory { tapes = 0, zone = 6, teller = "익명", del = 0, kick = true, lines = new[] { "원본 영상 다 모이면 다음 방송에서 다 나온다", "그래서 지우는 거임", "…" } },
        };

        public void TestChatFill() { ChatAdd(Loc.T("블랙홀은 크게 모아서 터뜨려야 이득이던데요")); ChatAdd(Loc.T("그거 앎? 관문은 원래 정거장이었대"), Loc.T("심야라디오")); var c = new ChatLine { who = Loc.T("심야라디오"), text = Loc.T("케슬러 화물선이 일부러 들이받았다는 썰"), t = Time.unscaledTime - 5, delAt = Time.unscaledTime - 1 }; chat.Add(c); ChatAdd(Loc.T("왜 지움?")); ChatAdd(Loc.T("남은 출동 ") + 2 + Loc.T(" · 화력 괜찮나?")); }   // 촬영용
        public void TestIntrude() { Intrude(); }   // 촬영용

        public void Donation(double value)
        {
            if (!PlanetChatReserved) return;
            ChatAdd(Loc.T("후원 보너스 +") + KNum.Fmt(value), Loc.T("궤도 방송"), true);
        }

        void ChatAdd(string text, string who = null, bool gold = false)
        {
            if (who == null) Say(new Remark((Viewer)chatRandom.Next(ChatNicks.Length), text));
            else PublishChat(new ChatLine { who = who, text = text, gold = gold, color = "ffd486" });
        }

        bool Say(Remark line, bool tactical = false, bool force = false, bool suggestion = false)
        {
            if (string.IsNullOrEmpty(line.text) || !PlanetChatReserved) return false;
            float now = Time.unscaledTime;
            while (recentChat.Count > 0 && now - recentChat.Peek().time > 75) recentChat.Dequeue();
            if (!force)
                foreach (var prev in recentChat) if (prev.text == line.text) return false;
            if (recentChat.Count >= 36) recentChat.Dequeue();
            recentChat.Enqueue((line.text, now));
            PublishChat(new ChatLine { who = line.Name, color = line.Color, text = line.text,
                tactical = tactical, commissioning = CoreRequired, suggestion = suggestion });
            return true;
        }

        void PublishChat(ChatLine line)
        {
            if (!line.sys && line.who == null)
            {
                int speaker = chatRandom.Next(ChatNicks.Length);
                line.who = Loc.T(ChatNicks[speaker]);
                line.color = ViewerColors[speaker];
            }
            line.t = Time.unscaledTime;
            if (line.delAfter > 0) line.delAt = line.t + line.delAfter;
            chat.Add(line);
            while (chat.Count > ChatMax)
            {
                int old = chat.FindIndex(c => !c.suggestion && !c.tactical && !c.commissioning);
                chat.RemoveAt(old < 0 ? 0 : old);
            }
            viewers += ChatWait(1, 4);
        }

        void ChatQueue(string text, string who = null, float gap = .1f, float delAfter = 0,
            bool sys = false, bool ghost = false, string color = "9dd4ff")
        {
            if (chatQ.Count == 0) { storyAt = Time.unscaledTime; chatQNext = storyAt + gap; }
            chatQ.Enqueue(new ChatLine { text = text, who = who, gap = gap, delAfter = delAfter, sys = sys,
                story = true, ghost = ghost, color = ghost ? "ff8a80" : color });
        }

        void React(Remark line, float delay = .3f, int purchase = -1)
        {
            if (!PlanetChatReserved || reactions.Count >= 3 || string.IsNullOrEmpty(line.text)) return;
            float due = Time.unscaledTime + delay;
            reactions.Enqueue(new Reaction { line = line, due = due, expires = due + 3f, purchase = purchase });
        }

        void ChatPump()
        {
            if (!PlanetChatReserved)
            {
                if (!chatWasOff) { ClearConversation(); chatWasOff = true; }
                return;
            }
            if (!ChatVisible()) { PauseStory(Time.unscaledTime); return; }
            if (chatWasOff || chatEnglish != Loc.En || chatClone != sim.M.clone) ResetBroadcast();
            float now = Time.unscaledTime;
            if (chatSuggestedStat >= 0 && !SuggestionAvailable())
            {
                EndSuggestion(true);
                chatNext = now + 1.15f;
            }
            if (chatScreen != flow)
            {
                if (CoreRequired) chatCore = false;
                chatScreen = flow;
                if (flow == 2) storyAfter = now + 1.3f;
                if (flow != 3) EndSuggestion(true);
                chatSkillPending = flow == 3;
                chatNext = now + (chatSkillPending ? 1.15f : 4.5f);
            }
            if (StoryActive)
            {
                if (FocusChat || !sim.R.over || flow != 2 || CastOn || ModalUp || CoreRequired || CoreRevealing)
                    PauseStory(now);
                else ResumeStory(now);
            }
            PumpMessages(now);
            float target = 24 + 70 * sim.Frontier * sim.Frontier + 12 * sim.M.clone;
            target = sim.Lv("z8_donate") > 0 ? (float)sim.AudienceIndex : target * (float)sim.AudienceMultiplier;
            if (LastRun) target *= 2.2f;
            if (now < chatBurstUntil) target *= 1.3f;
            viewers = Mathf.Lerp(viewers, target, 1 - Mathf.Exp(-Time.unscaledDeltaTime * .65f));
        }

        void ClearConversation()
        {
            chat.Clear(); chatQ.Clear(); reactions.Clear(); recentChat.Clear();
            chatSuggested.Clear(); EndSuggestion();
            chatSuggestedStat = -1; chatScreen = -1; chatRunNo = -1; chatArrivalZone = -1;
            chatQNext = reactionAt = chatPurchaseNext = chatBurstUntil = 0;
            heldLines.Clear(); storyPaused = -1; storyAfter = 0; storyFlag = null;
            chatIdleNo = 0;
            cheerBanner = paintedSkillChat = chatAction = Rect.zero;
            chatSerial = chatImpacts = chatFailures = chatStops = 0;
            glitchUntil = -10; chatCore = chatMoonShield = droneNamed = laserDebut = false;
        }

        void ResetBroadcast()
        {
            bool newClone = chatClone != sim.M.clone;
            ClearConversation();
            chatEnglish = Loc.En; chatWasOff = false; chatClone = sim.M.clone;
            viewers = 24 + 12 * chatClone;
            chatStoryNext = Time.unscaledTime + 28; intrudeNext = Time.unscaledTime + 90;
            if (!FocusChat && newClone && chatClone > 2 && sim.S.runs == 0)
                Say(new Remark(Viewer.Night, "다시 켜졌다. 나 아직 여기 있어", "Back on air. I'm still here."));
        }

        void PumpMessages(float now)
        {
            while (reactions.Count > 0)
            {
                var item = reactions.Peek();
                if (now < item.due || now < reactionAt) return;
                reactions.Dequeue();
                if (now > item.expires || item.purchase >= 0 && sim.S.lv[item.purchase] == 0) continue;
                if (!Say(item.line)) continue;
                if (item.purchase >= 0 && !FocusChat)
                {
                    string id = SweepSim.Nodes[item.purchase].id;
                    if (id == "d_n" && sim.Lv(id) == 1) droneNamed = true;
                    if (id == "w_laser") laserDebut = true;
                }
                reactionAt = now + .88f;
                if (storyPaused < 0) chatQNext = Mathf.Max(chatQNext, now + 2.2f);
                return;
            }
            if (!StoryActive || storyPaused >= 0 || now < chatQNext) return;
            if (chatQ.Count == 0) { FinishStory(now); return; }
            var next = chatQ.Dequeue();
            if (next.ghost)
            {
                if (next.text == "…") OrbitSfx.PlayPitch("lock",.28f,1.26f);
                else OrbitSfx.PlayPitch("talk",.46f,.63f);
                // Let the final clue set the cut, even after a slow frame or a delayed reaction.
                if (chatQ.Count > 0 && chatQ.Peek().sys)
                {
                    for (int i=0; i<chat.Count; ++i)
                    {
                        var line = chat[i];
                        if (!line.ghost || !line.story) continue;
                        line.delAt = now+next.delAfter; chat[i] = line;
                    }
                    glitchUntil = now+next.delAfter+.65f;
                }
            }
            if (next.sys) OrbitSfx.PlayPitch("tick",.68f,.62f);
            PublishChat(next);
            chatQNext = now + (chatQ.Count > 0 ? chatQ.Peek().gap : 1.5f);
            chatNext = chatQNext + 6;
            if (chatQ.Count == 0 && storyFlag == null) FinishStory(now);
        }

        bool LastRun => !sim.R.over && sim.GateUp && sim.GateJunk != null && sim.S.gateRuns <= 1;

        public void ChatEvent(int kind)
        {
            if (kind == ChatCue.NewRecord)
                ShowLower(Loc.T("역대 최고 기록"), SweepSim.Orbits[sim.MaxOrbit].name + Loc.T(" 첫 도착"), true);
            if (!PlanetChatReserved) return;
            if (chatClone != sim.M.clone || chatWasOff || chatEnglish != Loc.En) ResetBroadcast();
            float now = Time.unscaledTime;
            if (kind == ChatCue.Launch)
            {
                PauseStory(now);
                chat.Clear(); reactions.Clear(); chatSuggested.Clear(); EndSuggestion();
                chatBurstUntil = reactionAt = 0;
                lowBurstDone = nearEmpty = chatMoonShield = false;
                chatFirstDrone = chatFirstHole = chatFirstStar = false;
                chatImpacts = chatStops = chatFailures = chatSerial = chatChain = 0;
                chatChainAt = now - 20; lastBreakComment = 0;
                chatRunNo = sim.S.runs;
                if (FocusChat) return;
                if (sim.R.clean) Say(new Remark(Viewer.Orbit, "여기까지 생방으로 다 봤다", "Stayed live for the whole trip."));
                else if (LastRun) Say(new Remark(Viewer.Night, "나 숨 참고 보는 중", "Holding my breath here."), force:true);
                else if (sim.R.launchGate != null)
                    Say(new Remark(Viewer.Night, "다들 왔냐 보스 뜬다", "Everyone here? Boss is up."));
                else if (sim.S.runs == 1)
                    Say(new Remark(Viewer.Saturn, "나 토성 가는 거 보고 잔다", "I'll stay till we see Saturn."));
                else if (sim.S.gateWait == 1 && !sim.M.endless)
                    Say(new Remark(Viewer.Scrap, "이거 끝나면 보스다", "Boss after this one."));
                else if (sim.AutoUnlocked && game.autoMode)
                    Say(new Remark(Viewer.Night, "자동 켰네. 커피 좀 가져올게", "Auto's on. Coffee break."));
            }
            else if (kind == ChatCue.GateCleared || kind == ChatCue.Crash)
            {
                reactions.Clear(); chat.Clear(); reactionAt = 0;
                if (FocusChat) return;
                bool clear = kind == ChatCue.GateCleared;
                chatBurstUntil = now + 3.7f;
                Say(clear ? new Remark(Viewer.Orbit, "깼다아아", "WE DID IT!") :
                    sim.S.gateFrac <= .15 ? new Remark(Viewer.Beam, "아 저만큼 남았는데", "That close...") :
                    new Remark(Viewer.Night, "잠깐 화면 왜 이래", "Wait, what's happening?"), force:true);
                if (clear)
                    React(sim.S.gateRuns == 1 ? new Remark(Viewer.Night, "와 막판에 이걸 해내네", "On the very last try!") :
                        new Remark(Viewer.Chain, "방금 거 클립 땄다", "Clipped it!"), .78f);
                else React(new Remark(Viewer.Saturn, "다들 화면 끊겼어?", "Did it cut out for you too?"), .7f);
            }
            else if (!FocusChat && kind == ChatCue.NewRecord) React(new Remark(Viewer.Orbit, "여기까지 온 건 처음이지?", "New territory, right?"));
            chatNext = now + 6;
        }

        // The cockpit thread has its own clock. Visiting the tree or flying a sortie
        // freezes both delivery and censorship, even if flight chat gets cleared.
        bool StoryActive => chatQ.Count > 0 || storyFlag != null;

        void PauseStory(float now)
        {
            if (!StoryActive || storyPaused >= 0) return;
            storyPaused = now;
            foreach (var c in chat) if (c.story) heldLines.Add(c);
            chat.RemoveAll(c => c.story);
        }

        void ResumeStory(float now)
        {
            if (storyPaused < 0) return;
            float gap = now - storyPaused;
            storyAt += gap; chatQNext += gap;
            if (glitchUntil > storyPaused) { glitchAt += gap; glitchUntil += gap; }
            foreach (var held in heldLines)
            {
                var c = held;
                c.t += gap;
                if (c.delAt > 0) c.delAt += gap;
                chat.Add(c);
            }
            if (chat.Count > ChatMax) chat.RemoveRange(0, chat.Count - ChatMax);
            heldLines.Clear();
            storyPaused = -1;
        }

        void FinishStory(float now)
        {
            for (int i = 0; i < chat.Count; i++)
            {
                var c = chat[i];
                if (!c.story) continue;
                c.story = false; chat[i] = c;
            }
            storyAfter = now + 8;
            chatNext = now + 7;
            if (storyFlag == null) return;
            sim.M.flags.Add(storyFlag);
            storyFlag = null;
            game.Save();
        }

        void StoryAnswer(Remark reply, float gap)
        {
            ChatQueue(reply.text, reply.Name, gap, color:reply.Color);
        }

        static Remark Witness(int index)
        {
            switch (index)
            {
                case 0: return new Remark(Viewer.Night, "잠깐, 화물선 얘기만 지웠어", "Wait, they only deleted the bit about the freighter.");
                case 1: return new Remark(Viewer.Orbit, "나 첫 방송 녹화해 놨어", "I recorded the first broadcast.");
                case 2: return new Remark(Viewer.Skeptic, "캡슐에 번호가 왜 필요해?", "Why would the pods need numbers?");
                case 3: return new Remark(Viewer.Scrap, "0001 맞지? 나도 봤어", "0001, right? I saw it too.");
                case 4: return new Remark(Viewer.Dust, "나도 그 장면에서 멈춰 봤어", "I paused it on that frame too.");
                case 5: return new Remark(Viewer.Night, "그래서 지난번 길을 기억했구나", "So that's how you knew the way.");
                case 6: return new Remark(Viewer.Skeptic, "그래서 광고 끝나면 꼭 관문이…", "So that's why every ad break ends with a gate…");
                case 7: return new Remark(Viewer.Orbit, "맨 끝 캡슐? 다음에 잘 봐야겠다", "Last pod? I'll look next time.");
                case 8: return new Remark(Viewer.Satellite, "어떻게 미리 알지?", "How does she know?");
                default: return new Remark(Viewer.Night, "지워도 돼. 이번엔 나도 저장했어", "Go ahead. I saved a copy this time.");
            }
        }

        void TellStory(int index)
        {
            var st = ChatStories[index];
            storyFlag = "chat:" + index;
            string name = Loc.T(st.teller);
            int viewer = System.Array.IndexOf(ChatNicks, st.teller);
            string ink = viewer < 0 ? "ffd486" : ViewerColors[viewer];
            for (int i = 0; i < st.lines.Length; i++)
                ChatQueue(Loc.T(st.lines[i]), name, i == 0 ? .25f : 2.25f, i == st.del ? 3.6f : 0, color:ink);
            float reply = st.del == st.lines.Length - 1 ? 4.15f : 2.1f;
            if (st.kick) ChatQueue(name + Loc.T(" 님이 강퇴되었습니다."), null, reply, sys:true);
            StoryAnswer(Witness(index), st.kick ? 1.35f : reply);
        }

        void Intrude()
        {
            int zone = sim.Frontier;
            glitchAt = Time.unscaledTime; glitchUntil = glitchAt + 9f;
            string first, second;
            Remark reply;
            if (zone >= 10)
            {
                first = UiText("아직 보고 있구나", "You're still here.");
                second = UiText("마지막엔 내 목소리도 남겨 줘", "Keep my voice in the last recording.");
                reply = new Remark(Viewer.Night, "응. 끝까지 녹화할게", "I will. Right to the end.");
            }
            else if (zone >= 8)
            {
                first = UiText("지워진 방송들", "The missing broadcasts…");
                second = UiText("이어 보면 우리가 보여", "Play them together. You'll see us.");
                reply = new Remark(Viewer.Orbit, "다들 가진 영상 올려 봐", "Everyone, share your clips.");
            }
            else if (zone >= 6)
            {
                first = UiText("캡슐 맨 끝을 봐", "Look at the last pod.");
                second = UiText("거기가 내 자리야", "That's my seat.");
                reply = new Remark(Viewer.Satellite, "맨 끝은 비어 있던데…", "But the last one was empty…");
            }
            else
            {
                first = Loc.T("보고 있지"); second = Loc.T("나도 청소부였어");
                reply = new Remark(Viewer.Night, "0번? 방송은 1번부터였잖아", "Zero? The broadcasts started at one.");
            }
            ChatQueue("…", "#0", .65f, 7.3f, ghost:true);
            ChatQueue(first, "#0", 1.8f, 5.5f, ghost:true);
            ChatQueue(second, "#0", 2.1f, 3.4f, ghost:true);
            ChatQueue(Loc.T("#0 님이 강퇴되었습니다."), null, 4f, sys:true);
            StoryAnswer(reply, 1.5f);
        }

        bool StartStory(int zone, float now)
        {
            if (now < storyAfter || reactions.Count > 0 || now < reactionAt || sim.M.cleanReady || sim.M.endless) return false;
            if (TryIntrusion(zone, now)) return true;
            if (now < chatStoryNext) return false;
            for (int i = 0; i < ChatStories.Length; i++)
            {
                var st = ChatStories[i];
                if (sim.M.tapes < st.tapes || zone < st.zone || sim.M.flags.Contains("chat:" + i)) continue;
                TellStory(i);
                chatStoryNext = now + 115;
                return true;
            }
            return false;
        }

        void ChatTick()
        {
            if (CastOn || !ChatVisible()) return;
            float now = Time.unscaledTime;
            int zone = sim.Frontier;
            if (!sim.R.over)
            {
                if (chatRunNo != sim.S.runs) ChatEvent(ChatCue.Launch);
                if (sim.S.gateNext > 0 || sim.M.cleanReady || sim.R.clean) return;
                var boss = sim.GateJunk;
                if (boss != null) ReactToBoss(boss, now);
                else FlightChat(now);
                return;
            }
            if (CoreRevealing) return;
            if (CoreRequired)
            {
                if (!chatCore || CurrentCheer() < 0)
                {
                    chatCore = true;
                    chat.RemoveAll(c => c.commissioning);
                    Say(flow == 3 ? new Remark(Viewer.Beam, "가운데 회색 칩, 저거 공짜네?", "That grey chip in the middle is free?") :
                        new Remark(Viewer.Orbit, "왼쪽 함선 강화에 코어 있던데", "Core's in Upgrades on the left."), force:true);
                    chatNext = now + 12;
                }
                return;
            }
            if (chatCore)
            {
                chatCore = false;
                if (!FocusChat) Say(new Remark(Viewer.Chain, "오 켜졌다 쫙 퍼지는 거 봐", "Whoa, the whole board lit up!"));
                chatNext = now + 6;
            }
            if (!FocusChat && flow == 2 && (StoryActive || ModalUp || ChatArrival(zone) || StartStory(zone, now))) return;
            if (now < chatNext || reactions.Count > 0) return;
            if (flow == 3)
            {
                // Leave the current recommendation in place while the player compares prices.
                if (chatSuggestedStat >= 0) return;
                if (chatSkillPending) chatSuggested.Clear();
                if (chatSuggested.Count < (FocusChat ? 1 : 2) && (chatSkillPending || !FocusChat))
                    SuggestUpgrade();
                chatSkillPending = false;
                chatNext = now + 15;
                return;
            }
            if (FocusChat || chatQ.Count > 0 || flow != 2) return;
            chatNext = now + ChatWait(13, 21);
            if (sim.GateUp && sim.S.gateRuns == 1 && sim.S.gateFrac < .3)
                Say(new Remark(Viewer.Beam, "아까 깎은 거 그대로네. 해볼 만한데?", "The damage stuck. We can do this."));
            else if (sim.S.runs == 0 || sim.M.cleanReady)
                Say(new Remark(Viewer.Night, "일단 소리 잘 들려요", "Audio's coming through fine."));
            else
                Say(DockRemark(chatIdleNo++));
        }

        void FlightChat(float now)
        {
            var r = sim.R;
            if (FocusChat) return;
            if (laserDebut && r.dmgBy[LaserDamageCategory] > 0 && r.fuel > 1)
            {
                laserDebut = false;
                Say(new Remark(Viewer.Beam, "방금 쭉 그은 거 봤지? 저거야", "There! See that laser?"));
                chatNext = now + 6;
                return;
            }
            if (r.chain >= 12 && r.chain >= chatChain + 12 && now - chatChainAt >= 16 && r.fuel > 2)
            {
                chatChain = r.chain; chatChainAt = now;
                Say(new Remark(Viewer.Chain, r.chain + UiText("연쇄 ㅋㅋ 어디까지 가", " in a row, still going!")));
                if (r.chain >= 25) chatBurstUntil = now + 2.8f;
                chatNext = now + 5;
                return;
            }
            if (now < chatNext || r.fuel < 3 || reactions.Count > 0) return;
            if (!chatFirstStar && r.novas.Count > 0)
            {
                chatFirstStar = true;
                Say(new Remark(Viewer.Dust, "저기 별 하나 생겼다", "A little star just popped up."));
            }
            else if (!chatFirstHole && r.holding)
            {
                chatFirstHole = true;
                Say(new Remark(Viewer.Dust, "잔해 빨려가는 거 봐 ㅋㅋ", "Look at that pile getting sucked in!"));
            }
            else if (!chatFirstDrone && r.dmgBy[SweepSim.DroneCat] > 0)
            {
                chatFirstDrone = true;
                Say(droneNamed ? new Remark(Viewer.Satellite, "콩이들 옆에서 일한다 ㅋㅋ", "The Beans are on it!") :
                    new Remark(Viewer.Satellite, "옆에서 드론이 쏘는 거 봐", "Watch the drones on the side."));
            }
            else if (r.broke >= 20 && lastBreakComment == 0 && sim.S.runs % 3 == 1)
            {
                lastBreakComment = r.broke;
                Say(new Remark(Viewer.Scrap, UiText($"벌써 {r.broke}개 부쉈어?", $"{r.broke} pieces already?")));
            }
            else return;
            chatNext = now + 13;
        }

        void ReactToBoss(Junk boss, float now)
        {
            var b = sim.Boss;
            if (b.phase == 1 || b.phase == 2)
            {
                if (chatSerial != b.serial)
                {
                    chatSerial = b.serial;
                    chat.RemoveAll(c => c.tactical);
                    reactions.Clear();
                    chatFollowup = false;
                    Say(PatternRemark(b.kind), tactical:true, force:true);
                }
                if (!chatFollowup && b.phase == 2)
                {
                    var followup = PatternFollowup();
                    if (!string.IsNullOrEmpty(followup.text))
                    {
                        chatFollowup = true;
                        chat.RemoveAll(c => c.tactical);
                        Say(followup, tactical:true, force:true);
                    }
                }
            }
            if (b.failures > chatFailures || b.successes > chatStops)
            {
                bool success = b.successes > chatStops;
                chatStops = b.successes; chatFailures = b.failures;
                chat.RemoveAll(c => c.tactical);
                if (b.kind == BossPatternKind.MoonVault)
                {
                    chatMoonShield = !success;
                    if (success)
                        Say(new Remark(Viewer.Beam, "둘 다 꺼졌다! 지금 본체!", "Both out! Hit the hull!"), tactical:true, force:true);
                    else
                        Say(new Remark(Viewer.Satellite, "아 회색 줄이 보호막이네", "Oh, the grey bar is a shield."));
                }
                else if (success && sim.BossStunned)
                    Say(new Remark(Viewer.Beam, "멈췄다 본체 쏴!", "Stunned! Hit the hull!"), tactical:true, force:true);
                else if (success && b.kind == BossPatternKind.Targets)
                    Say(new Remark(Viewer.Chain, "선 다 끊겼다. 회복 막았네", "Links down. No heal!"));
                else if (!success && b.kind == BossPatternKind.Targets && b.relayHealApplied > 0)
                    Say(new Remark(Viewer.Orbit, "저 선 타고 체력 찼어", "Those links healed it."));
            }
            if ((b.phase == 0 || b.phase == 3 && !sim.BossStunned) && chatSerial > 0)
            {
                chatSerial = 0;
                chat.RemoveAll(c => c.tactical);
            }
            if (b.hitsTaken > chatImpacts)
            {
                chatImpacts = b.hitsTaken;
                if (b.lastFuelDamage > 0)
                    Say(new Remark(Viewer.Night, UiText($"방금 연료 {b.lastFuelDamage:0.#}초 날아감", $"That cost {b.lastFuelDamage:0.#}s of fuel.")));
            }
            if (FocusChat || b.phase == 1 || b.phase == 2 || sim.BossStunned) return;
            double hp = SweepSim.HullFraction(boss);
            if (!lowBurstDone && hp <= .15 && b.shield <= 0)
            {
                lowBurstDone = true;
                int pct = Mathf.Max(1, Mathf.CeilToInt((float)hp * 100));
                Say(new Remark(Viewer.Chain, UiText($"{pct}% 남았다 쭉 밀어", $"{pct}% left, keep firing!")));
                chatBurstUntil = now + 3;
            }
            else if (!nearEmpty && sim.R.fuel < 4 && LastRun)
            {
                nearEmpty = true;
                Say(new Remark(Viewer.Night, "아 연료 제발", "Come on, just a little more fuel…"));
            }
        }

        bool TryIntrusion(int zone, float now)
        {
            if (zone < 4 || !sim.R.over || flow != 2 || now <= intrudeNext || StoryActive) return false;
            // On a new playthrough, reserve #0's first words for the Jupiter scene.
            if (zone == 4 && sim.M.flags.Contains("broadcast:gate:3") && !sim.M.flags.Contains("broadcast:gate:4")) return false;
            string flag = "chat:intrusion:" + zone;
            if (sim.M.flags.Contains(flag)) return false;
            // Each pair of neighbouring planets shares one revelation.
            int pairedZone = zone % 2 == 0 ? zone + 1 : zone - 1;
            if (sim.M.flags.Contains("chat:intrusion:"+pairedZone)) return false;
            storyFlag = flag;
            intrudeNext = now + 180f;
            Intrude();
            return true;
        }

        bool ChatArrival(int zone)
        {
            if (zone == chatArrivalZone || chatQ.Count > 0 || reactions.Count > 0) return false;
            chatArrivalZone = zone;
            string flag = "chat:arrival:" + zone;
            if (sim.M.flags.Contains(flag) || zone == 0 && sim.M.clone > 1) return false;
            sim.M.flags.Add(flag);
            string[] lines = Loc.En ? new[] {
                "First broadcast. I'll stay a while.", "Anyone here since Earth?",
                "Mars! Are we getting drones?", "That wreck has the same logo as the broadcaster.",
                "Jupiter! Is Auto on the shopping list?", "Saturn! Can I sleep now?",
                "That old recording... wasn't it this ship?", "Still watching. Even through the storm.",
                "I saved the clip before it vanished.", "Those lost broadcasts connect after all.",
                "We all have copies now. They can't erase everything.", "I watched your first Earth run. I'll stay until the end."
            } : new[] {
                "첫 방송이네. 나 좀 보고 갈게", "지구부터 보고 있던 사람 손", "화성이다! 이제 드론도 살 수 있나?",
                "저 잔해에도 방송국 로고 붙어 있네", "목성이다. 이제 AUTO 살 수 있나?",
                "토성 왔다… 나 이제 자도 돼?", "저 옛날 영상 우리 배 아니었어?", "폭풍이어도 보고 있음",
                "지워지기 전에 영상 저장했다", "없어진 방송들이 이어지는 거였네", "이젠 우리도 다 갖고 있어 못 지워",
                "나 지구 첫 방송부터 봤어 마지막까지 볼게"
            };
            string greeting = zone == 2 && sim.DronesOn ? UiText("화성까지 왔네 드론도 든든하고", "Mars! Good to have those drones.") :
                zone == 4 && sim.AutoUnlocked ? UiText("목성 도착! Auto도 준비됐네", "Jupiter! Auto is ready.") : lines[Mathf.Clamp(zone, 0, 11)];
            Say(new Remark(zone == 5 ? Viewer.Saturn : zone == 2 ? Viewer.Satellite :
                zone == 4 ? Viewer.Night : Viewer.Orbit, greeting));
            if (zone == 0 && sim.M.clone == 1)
                React(new Remark(Viewer.Scrap,"이번 청소부는 어디까지 가려나", "Wonder how far this one will get."),1.55f);
            if (zone == 1) React(new Remark(Viewer.Night, "손 ㅋㅋ", "Me!"), 1.65f);
            if (zone == 5) React(new Remark(Viewer.Night, "여기까지 와 놓고 자게?", "Sleep? After coming this far?"), 2f);
            if (zone == 11) React(new Remark(Viewer.Saturn, "나 아직 안 잤다", "Still awake, by the way."), 2f);
            storyAfter = Time.unscaledTime + 4;
            chatNext = Time.unscaledTime + 15; game.Save(); return true;
        }

    }
}
