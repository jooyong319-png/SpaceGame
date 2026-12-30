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
            public bool gold, sys, ghost, story, commissioning, tactical, suggestion, supporter, tipReceipt;
            public string display;
            public bool displayDeleted;
            public float displayHeight,displayWidth;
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
        float chatNext, chatStoryNext, chatQNext, chatBurstUntil, intrudeNext;
        float glitchAt = -10, glitchUntil = -10, viewers = 24, reactionAt, chatPurchaseNext;
        int chatImpacts, chatStops, chatFailures, chatSerial, chatClone = -1, chatRunNo = -1, chatScreen = -1;
        int chatIdleNo, chatSuggestedStat = -1;
        bool nearEmpty, lowBurstDone, chatMoonShield, chatEnglish, chatWasOff, chatCore, chatSkillPending;
        bool chatFirstDrone, chatFirstHole, chatFirstStar, droneNamed, laserDebut;
        SweepRun firstFlight;
        bool fireReminderPending, firstBreakPending;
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

        // Keep the order stable. Each thread's index is stored as chat:N in the save.
        readonly struct DockThread
        {
            public readonly int zone;
            public readonly Viewer author;
            public readonly string a,b,c;
            public DockThread(int zone, Viewer author, string a, string b, string c)
            { this.zone=zone; this.author=author; this.a=a; this.b=b; this.c=c; }
        }

        static DockThread[] DockThreads() => new[] {
            new DockThread(1,Viewer.Night,UiText("정거장 터지는 거 다시 봤는데", "Rewatched the station blowing up"),
                UiText("저 착륙선이랑 로고가 똑같음", "Same logo as that lander"),UiText("둘 다 케슬러 거야?", "Kessler owns both?")),
            new DockThread(0,Viewer.Orbit,UiText("어제 방송 다시 봤는데", "Watched the replay"),
                UiText("왜 부딪히기 직전에 광고가 나와?", "An ad right before impact?"),UiText("그 치약 광고 이젠 다 외움", "I know that jingle by heart")),
            new DockThread(2,Viewer.Satellite,UiText("아까 드론이 시추기에 꼈잖아", "Drone stuck in a drill"),
                UiText("직접 꺼내러 간 거 봤어?", "They went back for it?"),UiText("걔도 같이 퇴근해야지 ㅋㅋ", "It gets to go home too")),
            new DockThread(3,Viewer.Orbit,UiText("채굴기 안에서 뭐 돌아가는 소리 들림", "Something’s whirring in that rig"),
                UiText("근데 저거 전원 꺼져 있잖아", "But the power’s off"),UiText("테이프 감기는 소리 같은데?", "Sounds like a tape rewinding")),
            new DockThread(5,Viewer.Dad,UiText("애 재우다 제가 잠들었네요", "I dozed off too"),
                UiText("저 몇 바퀴나 잤어요?", "How many laps?"),UiText("세 바퀴요 ㅋㅋ 애는 잘 자요?", "Three lol. Baby still out?")),
            new DockThread(6,Viewer.Orbit,UiText("화면은 이제 똑바른데", "The picture’s straight now"),
                UiText("왜 우리 집이 기울어 보이냐", "Why’s my room tilted?"),UiText("너도 고개 좀 펴 ㅋㅋ", "Straighten your neck too lol")),
            new DockThread(9,Viewer.Skeptic,UiText("오르트 구름까지 택배가 와?", "They deliver here?"),
                UiText("배송 요청에 뭐라고 쓰냐", "What do I tell them?"),UiText("구름 앞에 놓고 문자 주세요", "Leave it by the cloud")),
            new DockThread(8,Viewer.Night,UiText("정거장 때 저도 녹화했어요", "I taped the crash"),
                UiText("제 것도 거기서 광고 나와요", "Mine cuts to an ad too"),UiText("저도 그거 보내 주세요", "Can I get a copy?")),
            new DockThread(7,Viewer.Night,UiText("서 PD님 괜찮아요?","Are you okay, Seo?"),
                UiText("번개 친 뒤로 말씀이 없네", "You went quiet after that lightning"),UiText("나도 눈부셔서 소리만 듣는 중", "Too bright for me too. Just listening")),
            new DockThread(10,Viewer.Night,UiText("녹화는 제가 야근할 때만 했어요", "I only tape on night shifts"),
                UiText("지금 보니 첫 방송부터 다 있네", "Got every episode"),UiText("…하루도 안 쉬셨어요?", "…No days off?"))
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
            if (who == null) Say(new Remark((Viewer)chatRandom.Next((int)Viewer.Dad), text));
            else PublishChat(new ChatLine { who = who, text = text, gold = gold, color = "ffd486" });
        }

        bool Say(Remark line, bool tactical = false, bool force = false, bool suggestion = false)
        {
            if (string.IsNullOrEmpty(line.text) || !PlanetChatReserved) return false;
            // Seo and Yoon make up two of the three launch-day viewers. Only NightShift writes in.
            if (sim.M.clone == 1 && sim.M.totalRuns == 0 && sim.S.runs <= 1)
                line = new Remark(Viewer.Night, line.text);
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
                int speaker = chatRandom.Next((int)Viewer.Dad);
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
            if (sim.M.totalRuns > 0) viewers += ChatWait(1, 4);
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
            float target = sim.M.totalRuns==0 ? 3 : 24 + 70 * sim.Frontier * sim.Frontier + 12 * sim.M.clone;
            target = sim.Lv("z8_donate") > 0 ? (float)sim.AudienceIndex : target * (float)sim.AudienceMultiplier;
            if (LastRun) target *= 2.2f;
            if (SupportLive && supportTier >= 4) target *= 1.6f + .12f * supportBeat;
            else if (now < chatBurstUntil) target *= 1.3f;
            viewers = Mathf.Lerp(viewers, target, 1 - Mathf.Exp(-Time.unscaledDeltaTime * .65f));
        }

        void ClearConversation()
        {
            ClearSupport();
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
            viewers = sim.M.totalRuns==0 ? 3 : 24 + 12 * chatClone;
            chatStoryNext = Time.unscaledTime + 28; intrudeNext = Time.unscaledTime + 90;
            if (!FocusChat && newClone && chatClone > sim.M.seasonStart + 1 && sim.S.runs == 0)
                Say(new Remark(Viewer.Night, "어 방송 돌아왔다. 나 아직 여기 있어", "We’re back. I’m still here"));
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
            if (next.sys)
            {
                // A fast launch may interrupt the viewer reaction, but Seo already saw the kick.
                if (storyFlag=="chat:intrusion:4") DockStory.Remember(sim.M,"J02");
                OrbitSfx.PlayPitch("tick",.68f,.62f);
            }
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
                ClearSupport();
                chatImpacts = chatStops = chatFailures = chatSerial = lastBreakComment = 0;
                chatRunNo = sim.S.runs;
                // Rebuilding the feed after a settings change must not restart the lesson.
                if (sim.M.clone == 1 && sim.M.totalRuns == 0 && sim.S.runs == 1 &&
                    !sim.R.clean && sim.R.launchGate == null)
                {
                    if (firstFlight != sim.R)
                    {
                        firstFlight = sim.R;
                        fireReminderPending = firstBreakPending = firstFlight.t == 0;
                        if (fireReminderPending)
                            Say(new Remark(Viewer.Orbit, "잔해에 마우스 대고 좌클릭 꾹!", "Aim at the junk and hold left click!"));
                    }
                    chatNext = now + 6;
                    return;
                }
                firstFlight = null;
                if (FocusChat) return;
                if (sim.R.clean) { homeLine = 0; Say(new Remark(Viewer.Orbit, "이제 집에 가는 거야?", "Are we going home?")); }
                else if (LastRun) Say(new Remark(Viewer.Night, "나 숨 참고 보는 중", "Holding my breath here."), force:true);
                else if (sim.R.launchGate != null)
                    Say(new Remark(Viewer.Night, "다들 자리로 ㅋㅋ 보스 뜬다", "Get back here, boss is up!"));
                else if (sim.S.runs == 1)
                    Say(new Remark(Viewer.Saturn, "오늘은 진짜 토성까지만 보고 잔다", "I swear I’m going to bed when we hit Saturn"));
                else if (sim.S.gateWait == 1 && !sim.M.endless)
                    Say(new Remark(Viewer.Scrap, "이번에 벌고 다음 판에 보스다", "One last scrap run, then the boss"));
                else if (sim.AutoUnlocked && game.autoMode)
                    Say(new Remark(Viewer.Night, "AUTO 켰네 커피 타 와야지", "AUTO’s on. Coffee time"));
            }
            else if (kind == ChatCue.GateCleared || kind == ChatCue.Crash)
            {
                if (kind == ChatCue.GateCleared && victorySupport) return;
                reactions.Clear(); chat.Clear(); reactionAt = 0;
                if (FocusChat) return;
                bool clear = kind == ChatCue.GateCleared;
                bool celebrate = clear && FullAudience && sim.R.launchGate?.dead == true;
                if (clear && !celebrate) { applauseAt = 0; CelebrateClear(); }
                chatBurstUntil = now + 3.7f;
                Say(clear ? new Remark(Viewer.Orbit, "깼다아아", "WE DID IT!") :
                    sim.S.gateFrac <= .15 ? new Remark(Viewer.Beam, "아 저만큼 남았는데", "That close...") :
                    new Remark(Viewer.Night, "잠깐 화면 왜 이래", "Wait, what's happening?"), force:true);
                if (celebrate)
                    StartSupport(4,sim.R.t, victory:true);
                else if (clear)
                    React(sim.S.gateRuns == 1 ? new Remark(Viewer.Night, "와 마지막 기회였는데 잡았다", "Got it on the last try!") :
                        new Remark(Viewer.Chain, "방금 거 클립 땄다", "Got that on tape!"), .78f);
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

        void ReturnChat(string id)
        {
            void Post(string line,string who,string ink,float erase = 0)
            {
                PublishChat(new ChatLine { who=who, text=DockLines.Text(line), color=ink, delAfter=erase });
                chatNext = Time.unscaledTime+6;
            }
            if (id=="A01")
                Post(sim.M.legend>0?"L01":"P02", Loc.T("야간근무"),"c6a6ff");
            else if (id=="D01" && sim.M.legend>0)
                Post("L03",Loc.T("궤도덕후"),"73dfff",3.8f);
            else if (id=="A14")
                Post("J04",UiText("애아빠","BabyDad"),"ffc571");
            else if (id=="A21")
                React(new Remark(Viewer.Skeptic, "잠깐 잔해를 뿌려도 돈을 준다고?", "Wait, they pay people to dump it too?"),.16f);
            else if (id=="A12")
                Say(new Remark(Viewer.Saturn,"쉿 아빠도 주무시나 봄 ㅋㅋ", "Shh, I think Dad’s out too"));
            else if (id=="A23")
                React(new Remark(Viewer.Night,"그거 지우지 마세요 제 첫 채팅도 거기 있어요", "Keep that tape! My first chat’s on it too"),.16f);
            else if (id=="C15")
                Say(new Remark(Viewer.Satellite,"어머님 저도 손 흔들었어요 ㅋㅋ","Hi Mom, I waved too lol"));
            else if (id=="A25")
            {
                // Wait for the CCTV to show the sleepers before the pilot notices the feed.
                labReply=true;
                chatNext=Time.unscaledTime+6;
            }
        }

        void TellStory(int index)
        {
            var thread = DockThreads()[index];
            storyFlag = "chat:" + index;
            StoryAnswer(new Remark(thread.author,thread.a),.18f);
            StoryAnswer(new Remark(thread.author,thread.b),1.75f);
            var listener = thread.author == Viewer.Orbit ? Viewer.Night : Viewer.Orbit;
            StoryAnswer(new Remark(listener,thread.c),1.85f);
        }

        void Intrude()
        {
            glitchAt = Time.unscaledTime; glitchUntil = glitchAt + 6.2f;
            ChatQueue("…", "#0", .25f, 5.7f, ghost:true);
            ChatQueue(DockLines.Text("J01"), "#0", .82f, 4.9f, ghost:true);
            ChatQueue(DockLines.Text("J02"), "#0", 2.15f, 2.65f, ghost:true);
            ChatQueue(Loc.T("#0 님이 강퇴되었습니다."), null, 2.96f, sys:true);
            StoryAnswer(new Remark(Viewer.Night, "저 사람 누구야?", "Who was that?"), 1.25f);
        }

        bool StartStory(int zone, float now)
        {
            if (now < storyAfter || reactions.Count > 0 || now < reactionAt || sim.M.cleanReady || sim.M.endless) return false;
            if (TryIntrusion(zone, now)) return true;
            // Ordinary threads can wait until both sides of the radio are finished.
            if (radioT > 0 || now < chatStoryNext) return false;
            chatStoryNext = now + 20;
            var threads = DockThreads();
            for (int i = 0; i < threads.Length; i++)
            {
                if (zone != threads[i].zone || sim.M.flags.Contains("chat:" + i)) continue;
                if (zone == 0 && sim.M.clone <= sim.M.seasonStart) continue;
                if (zone == 2 && !sim.DronesOn) continue;
                if (zone == 5 && !DockStory.Seen(sim.M,"A12")) continue;
                if (zone == 6 && !DockStory.Seen(sim.M,"A14")) continue;
                if (zone == 9 && !sim.M.flags.Contains("broadcast:gate:8")) continue;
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
                // The route is already open, but the flight clock continues until settlement.
                if (victorySupport) { FloodTick(); return; }
                if (sim.R.clean) { HomeChat(); return; }
                if (sim.S.gateNext > 0 || sim.M.cleanReady) return;
                SupportTick();
                var boss = sim.GateJunk;
                if (boss != null) ReactToBoss(boss, now);
                else FlightChat(now);
                return;
            }
            if (CoreRevealing) return;
            if (CoreRequired)
            {
                if (flow == 2 && BriefingDue) return;
                if (!chatCore || CurrentCheer() < 0)
                {
                    chatCore = true;
                    chat.RemoveAll(c => c.commissioning);
                    Say(flow == 3 ? new Remark(Viewer.Beam, "가운데 회색 칩은 공짜래요", "The gray chip in the middle is free") :
                        new Remark(Viewer.Orbit, "아래에 노란 함선 강화 눌러 봐요", "Try the yellow Upgrades button below"), force:true);
                    chatNext = now + 12;
                }
                return;
            }
            if (chatCore)
            {
                chatCore = false;
                if (!FocusChat) Say(new Remark(Viewer.Chain, "와 불 들어온다 ㅋㅋ", "Whoa, look at it light up"));
                chatNext = now + 6;
            }
            // TickReturn starts the radio later in the same frame. Let the previous
            // orbit's exchange finish before viewers greet the next one.
            if (flow == 2 && (sim.M.pendingEpisode != 0 || !string.IsNullOrEmpty(sim.S.pendingRadio)
                || radioT > 0 && (!radioReply || radioCall is "A01" or "A09" or "A17" or "A19" or "A21" or "A23" or "A24" or "A25"
                    or "G06" or "G07" or "G08"))) return;
            // The final cleanup uses the same orbit as its boss. Don't greet it a second time.
            if (flow==2 && sim.M.cleanReady && (labAge<LabLastLight+.6f || labReply)) return;
            if (!FocusChat && flow == 2 && (StoryActive || ModalUp ||
                !sim.M.endless && !sim.M.cleanReady && (ChatArrival(zone) || StartStory(zone, now)))) return;
            if (flow == 2 && radioT > 0) return;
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
                Say(new Remark(Viewer.Beam, "보스 체력 얼마 안 남았네 이번에 잡자", "Boss is still low. We’ve got this!"));
            else if (sim.M.cleanReady)
                Say(new Remark(Viewer.Night, "마지막 출동도 녹화 켜 놨어요", "Recording the last run too"));
            else if (sim.S.runs == 0)
                Say(new Remark(Viewer.Night, "마이크 잘 들려요", "Mic sounds good"));
            else
                Say(DockRemark(chatIdleNo++));
        }

        void FlightChat(float now)
        {
            var r = sim.R;
            if (r == firstFlight && firstBreakPending)
            {
                if (r.broke > 0)
                {
                    firstBreakPending = fireReminderPending = false;
                    if (!FocusChat) Say(new Remark(Viewer.Night, "오 첫 고철이다 ㅋㅋ 잘한다", "First scrap! Nice shot"), force:true);
                    chatNext = now + 4;
                    return;
                }
                // Flight time excludes the launch and pauses. Even an off-target press counts.
                if (r.presses > 0 || r.heldT > 0 || sim.MouseHeld || sim.AutoControlling)
                    fireReminderPending = false;
                if (fireReminderPending && r.t >= 3)
                {
                    fireReminderPending = false;
                    Say(new Remark(Viewer.Night, "마우스 왼쪽 누르고 있으면 계속 나가요", "Hold the left mouse button to keep firing"));
                    chatNext = now + 4;
                    return;
                }
            }
            if (FocusChat || SupportIntro) return;
            if (!supportRecord && prevBestChain >= 30 && r.chainBest > prevBestChain)
            {
                supportRecord = true;
                Applause(new Remark(Viewer.Chain, UiText($"기록 깼다! {r.chainBest}연쇄", $"New record! {r.chainBest} in a row")));
                return;
            }
            if (laserDebut && r.dmgBy[LaserDamageCategory] > 0 && r.fuel > 1)
            {
                laserDebut = false;
                Say(new Remark(Viewer.Beam, "방금 길게 나간 게 레이저구나", "Oh, that long beam’s the laser!"));
                chatNext = now + 6;
                return;
            }
            if (now < chatNext || r.fuel < 3 || reactions.Count > 0) return;
            if (!chatFirstStar && r.novas.Count > 0)
            {
                chatFirstStar = true;
                Say(new Remark(Viewer.Dust, "조준점 옆에 별 떴다 ㅋㅋ", "There’s a star by the sights!"));
            }
            else if (!chatFirstHole && r.holding)
            {
                chatFirstHole = true;
                Say(new Remark(Viewer.Dust, "블랙홀이 고철 다 먹네 ㅋㅋ", "That black hole’s eating everything lol"));
            }
            else if (!chatFirstDrone && r.dmgBy[SweepSim.DroneCat] > 0)
            {
                chatFirstDrone = true;
                Say(droneNamed ? new Remark(Viewer.Satellite, "콩이들 벌써 일하네 ㅋㅋ", "The Beans are earning their keep") :
                    new Remark(Viewer.Satellite, "저 작은 드론도 잔해 부수네", "Those little drones hit debris too"));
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
                    if (FirstCoreCall)
                        Say(new Remark(Viewer.Beam,"저거 충전 끝나면 레이저 온다!", "That laser’s charging up!"),force:true);
                    else Say(PatternRemark(b.kind), tactical:true, force:true);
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
                if (success && b.hitsTaken == 0 && b.failures == 0 && chatStops == 0)
                    Applause(new Remark(Viewer.Saturn, "저걸 다 막네 ㅋㅋ", "You stopped all of that?!"));
                chatStops = b.successes; chatFailures = b.failures;
                chat.RemoveAll(c => c.tactical);
                if (b.kind == BossPatternKind.MoonVault)
                {
                    chatMoonShield = !success;
                    if (success)
                        Say(new Remark(Viewer.Beam, "둘 다 꺼졌다! 본체 쏴!", "Both out! Hit the hull!"), tactical:true, force:true);
                    else
                        Say(new Remark(Viewer.Satellite, "회색 줄 생겼다 저게 보호막이구나", "That gray bar’s the shield"));
                }
                else if (success && sim.BossStunned)
                    Say(new Remark(Viewer.Beam, "멈췄다 본체 쏴!", "Stunned! Hit the hull!"), tactical:true, force:true);
                else if (success && b.kind == BossPatternKind.Targets)
                    Say(new Remark(Viewer.Chain, "중계기 다 깼다 회복 막았어", "All relays down! No healing!"));
                else if (!success && b.kind == BossPatternKind.Targets && b.relayHealApplied > 0)
                    Say(new Remark(Viewer.Orbit, "남은 중계기로 보스가 회복했어", "The surviving relays healed the boss"));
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
                Say(new Remark(Viewer.Chain, UiText($"보스 체력 {pct}%! 조금만 더", $"Boss at {pct}%! Almost there")));
                chatBurstUntil = now + 3;
            }
            else if (!nearEmpty && sim.R.fuel < 4 && LastRun)
            {
                nearEmpty = true;
                Say(new Remark(Viewer.Night, "연료야 조금만 더 버텨라", "Come on, just a little more fuel…"));
            }
        }

        bool TryIntrusion(int zone, float now)
        {
            if (zone != 4 || !sim.R.over || flow != 2 || now <= intrudeNext || StoryActive) return false;
            if (DockStory.Seen(sim.M,"J02") || sim.M.flags.Contains("chat:intrusion:4") || sim.M.flags.Contains("broadcast:gate:4")) return false;
            // The intercepted chat takes over the glass. Fade the radio before
            // the alert starts moving into the middle of the cockpit.
            if (radioT > 0)
            {
                if (!radioReply || radioT > RadioHold-3.8f) return false;
                radioT = Mathf.Min(radioT,.32f);
            }
            storyFlag = "chat:intrusion:4";
            Intrude();
            return true;
        }

        Remark ArrivalRemark(int zone) => zone switch
        {
            0 when sim.M.legend > 0 => new Remark(Viewer.Night, "어제 끝까지 봤는데 또 첫 방송이야?", "I saw the finale yesterday. Another premiere?"),
            0 => new Remark(Viewer.Night, "야근 중인데 한 판만 보고 갈게요", "On the night shift. Just here for one run"),
            1 => new Remark(Viewer.Orbit, "지구 때부터 보던 사람 손", "Who’s been here since Earth?"),
            2 when sim.DronesOn => new Remark(Viewer.Satellite, "드론들도 화성까지 따라왔네 ㅋㅋ", "The drones made it to Mars too"),
            2 => new Remark(Viewer.Satellite, "화성 왔으니 드론도 써 보자", "Mars! Can we try the drones?"),
            3 => new Remark(Viewer.Orbit, "저 채굴기에도 케슬러 로고 있네", "Another Kessler logo on that mining rig"),
            4 when sim.AutoUnlocked => new Remark(Viewer.Night, "목성까지 왔다 AUTO 있으니 든든하네", "Jupiter already. Good thing we’ve got AUTO"),
            4 => new Remark(Viewer.Night, "목성 왔다 AUTO 살 돈 되나?", "Jupiter! Can we afford AUTO?"),
            5 => new Remark(Viewer.Saturn, "토성 고리까지만 보고 자려 했는데…", "I was gonna go to bed once we saw the rings…"),
            6 => new Remark(Viewer.Orbit, "천왕성이 누운 거야 카메라가 누운 거야", "Is Uranus sideways or is it the camera?"),
            7 => new Remark(Viewer.Orbit, "해왕성 번개에 내 방까지 환해짐", "That lightning lit up my whole room"),
            8 => new Remark(Viewer.Scrap, "저 얼음도 고철값 쳐 주나요?", "Do they pay for that ice too?"),
            9 => new Remark(Viewer.Orbit, "저 멀리서도 무전이 잡히네", "We still get a signal this far out?"),
            10 => new Remark(Viewer.Orbit, "다시보기 새로고침할 때마다 하나씩 사라짐", "Every time I refresh, another replay’s gone"),
            11 => new Remark(Viewer.Night, "지구에서 한 판만 본다던 사람입니다", "Remember me? Just here for one run"),
            _ => default
        };

        bool ChatArrival(int zone)
        {
            if (zone == chatArrivalZone || chatQ.Count > 0 || reactions.Count > 0 || Time.unscaledTime < reactionAt) return false;
            if (zone == 4) intrudeNext = Time.unscaledTime+.5f;

            chatArrivalZone = zone;
            string flag = "chat:arrival:" + zone;
            if (sim.M.flags.Contains(flag) || zone == 0 && sim.M.clone > sim.M.seasonStart) return false;
            sim.M.flags.Add(flag);
            Say(ArrivalRemark(zone));
            if (zone == 0 && sim.M.legend > 0)
                React(new Remark(Viewer.Saturn,DockLines.Text("L02")),1.7f);
            if (zone == 1) React(new Remark(Viewer.Night, "저요 ㅋㅋ", "Me lol"), 1.65f);
            if (zone == 5 && !DockStory.Seen(sim.M,"A12"))
            {
                ChatQueue(DockLines.Text("J03"),UiText("애아빠","BabyDad"),1.85f,color:"ffc571");
                DockStory.Remember(sim.M,"J03");
            }
            if (zone == 10) React(new Remark(Viewer.Night, "지워진 방송 제가 녹화해 뒀어요", "I saved those episodes"), 1.7f);
            if (zone == 11) React(new Remark(Viewer.Saturn, "나 아직도 안 잤다 ㅋㅋ", "I’m still awake btw"), 2f);
            storyAfter = Time.unscaledTime + (zone==4 ? 1 : 4);
            chatNext = Time.unscaledTime + 15; game.Save(); return true;
        }

    }
}
