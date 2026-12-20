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
        float chatNext, chatStoryNext, chatQNext, chatBurstUntil, chatChainAt, intrudeNext;
        float glitchAt = -10, glitchUntil = -10, viewers = 24, reactionAt, chatPurchaseNext;
        int chatImpacts, chatStops, chatFailures, chatSerial, chatClone = -1, chatRunNo = -1, chatScreen = -1;
        int chatChain, chatIdleNo, chatSuggestedStat = -1;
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

        // 괴담 — 조건(원본 영상 수 · 도달 행성) · 말하는 사람 · 줄들 · 지워질 줄 · 강퇴 · 한 번씩만 (M.flags "chat:N")
        // Short threads are tied to the current orbit. Never catch up a backlog of old rumours.
        readonly struct DockThread
        {
            public readonly int zone;
            public readonly Viewer author;
            public readonly string a,b,c;
            public DockThread(int zone, Viewer author, string a, string b, string c)
            { this.zone=zone; this.author=author; this.a=a; this.b=b; this.c=c; }
        }

        static DockThread[] DockThreads() => new[] {
            new DockThread(1,Viewer.Night,UiText("정거장 부수는 거 다시 봄","Rewatched the station break"),
                UiText("착륙선에도 그 로고 있던데","Same logo on the lander"),UiText("우리 방송국 거?","Our broadcaster’s?")),
            new DockThread(0,Viewer.Orbit,UiText("어제 다시보기 보는데","Watching yesterday’s replay"),
                UiText("거기서 왜 광고로 넘어감","Why cut to ads right there?"),UiText("나 치약 광고 이제 따라 부름","I sing along to the toothpaste ad now")),
            new DockThread(2,Viewer.Satellite,UiText("시추기에 드론 낀 거 봄?","See the drone stuck in the drill?"),
                UiText("그냥 한 대 더 사면 안 됨?","Can’t we buy another one?"),UiText("쟤도 같이 퇴근해야지","Hey, it gets to go home too")),
            new DockThread(3,Viewer.Orbit,UiText("방금 채굴기 안에 뭐 있었어","Something inside that rig"),
                UiText("검은색 네모난 거","A little black box"),UiText("비디오테이프 아냐?","Was that a video tape?")),
            new DockThread(5,Viewer.Dad,UiText("제가 먼저 잠들었네요","I fell asleep first"),
                UiText("저 몇 바퀴 잤어요?","How many laps was I out?"),UiText("세 바퀴요 ㅋㅋ","Three lol")),
            new DockThread(6,Viewer.Orbit,UiText("화면 돌리니까","They rotated the feed"),
                UiText("우리 집이 기울어 보임","Now my room looks crooked"),UiText("모니터 돌려 ㅋㅋ","Rotate your monitor lol")),
            new DockThread(9,Viewer.Skeptic,UiText("오르트 구름도 배송되나?","Do they deliver this far?"),
                UiText("택배 주소에 뭐라고 적냐","What do you put for the address?"),UiText("구름 앞에 놔 주세요","Leave it by the cloud")),
            new DockThread(8,Viewer.Night,UiText("잠깐 이거 나한테도 있음","Wait, I have that one"),
                UiText("내 거엔 광고 나오는데","Mine cuts to an ad"),UiText("끝나고 좀 보내 줘요","Can you send it after the show?")),
            new DockThread(7,Viewer.Night,UiText("서 PD님 괜찮아요?","Are you okay, Seo?"),
                UiText("아까부터 말씀이 없네","You’ve gone quiet"),UiText("나도 소리만 듣는 중","I’m just listening too")),
            new DockThread(10,Viewer.Night,UiText("저 야근한 날만 녹화했어요","I only recorded the nights I worked"),
                UiText("용량 좀 될 텐데","It’s a big folder"),UiText("근데 왜 하루도 안 빠졌어","Then how come you have every day?"))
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
            viewers = sim.M.totalRuns==0 ? 3 : 24 + 12 * chatClone;
            chatStoryNext = Time.unscaledTime + 28; intrudeNext = Time.unscaledTime + 90;
            if (!FocusChat && newClone && chatClone > sim.M.seasonStart + 1 && sim.S.runs == 0)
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
                chatImpacts = chatStops = chatFailures = chatSerial = chatChain = 0;
                chatChainAt = now - 20; lastBreakComment = 0;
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
                            Say(new Remark(Viewer.Orbit, "잔해에 대고 좌클릭 꾹 눌러요!", "Hold left click on debris!"));
                    }
                    chatNext = now + 6;
                    return;
                }
                firstFlight = null;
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
                React(new Remark(Viewer.Skeptic, "잠깐 뿌리는 데도 돈을 줘?", "Wait, they pay someone to dump it too?"),.16f);
            else if (id=="A12")
                Say(new Remark(Viewer.Saturn,"쉿 아빠도 주무심","Shh. Dad’s asleep too"));
            else if (id=="A23")
                React(new Remark(Viewer.Night,"그거 지우지 마세요 제 첫 채팅도 있어요","Keep that one. My first chat is in there"),.16f);
            else if (id=="C15")
                Say(new Remark(Viewer.Satellite,"어머님 저도 손 흔들었어요 ㅋㅋ","Hi Mom, I waved too lol"));
            else if (id=="A25")
            {
                Post("J05",Loc.T("청소부"),"73dfff");
                React(new Remark(Viewer.Night,DockLines.Text("J06")),1.25f);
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
                        new Remark(Viewer.Orbit, "노란 함선 강화 눌러 봐", "Try that yellow Upgrades key."), force:true);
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
            // TickReturn starts the radio later in the same frame. Let the previous
            // orbit's exchange finish before viewers greet the next one.
            if (flow == 2 && (sim.M.pendingEpisode != 0 || !string.IsNullOrEmpty(sim.S.pendingRadio)
                || radioT > 0 && (!radioReply || radioId is "A01" or "A17" or "A21" or "A23" or "A24" or "A25"))) return;
            if (!FocusChat && flow == 2 && (StoryActive || ModalUp || ChatArrival(zone) || StartStory(zone, now))) return;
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
                Say(new Remark(Viewer.Beam, "아까 깎은 거 그대로네. 해볼 만한데?", "The damage stuck. We can do this."));
            else if (sim.S.runs == 0 || sim.M.cleanReady)
                Say(new Remark(Viewer.Night, "일단 소리 잘 들려요", "Audio's coming through fine."));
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
                    if (!FocusChat) ChatAdd(UiText("오ㅋㅋ 잘한다", "Oh nice lol"), UiText("고철장수", "ScrapDealer"));
                    chatNext = now + 4;
                    return;
                }
                // Flight time excludes the launch and pauses. Even an off-target press counts.
                if (r.presses > 0 || r.heldT > 0 || sim.MouseHeld || sim.AutoControlling)
                    fireReminderPending = false;
                if (fireReminderPending && r.t >= 3)
                {
                    fireReminderPending = false;
                    Say(new Remark(Viewer.Night, "형 마우스 왼쪽 꾹!!", "Hold the left mouse button!!"));
                    chatNext = now + 4;
                    return;
                }
            }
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

        bool ChatArrival(int zone)
        {
            if (zone == chatArrivalZone || chatQ.Count > 0 || reactions.Count > 0 || Time.unscaledTime < reactionAt) return false;
            if (zone == 4) intrudeNext = Time.unscaledTime+.5f;

            chatArrivalZone = zone;
            string flag = "chat:arrival:" + zone;
            if (sim.M.flags.Contains(flag) || zone == 0 && sim.M.clone > sim.M.seasonStart) return false;
            sim.M.flags.Add(flag);
            string[] lines = Loc.En ? new[] {
                "First broadcast. I'll stay a while.", "Anyone here since Earth?",
                "Mars! Are we getting drones?", "That wreck has the same logo as the broadcaster.",
                "Jupiter! Is Auto on the shopping list?", "Saturn! Can I sleep now?",
                "Why is the picture sideways?", "I’m turning my screen down a bit.",
                "What’s that on the ice?", "Can we still hear the radio?",
                "Another replay’s gone", "I watched your first Earth run. I'll stay until the end."
            } : new[] {
                "첫 방송이네. 나 좀 보고 갈게", "지구부터 보고 있던 사람 손", "화성이다! 이제 드론도 살 수 있나?",
                "저 잔해에도 방송국 로고 붙어 있네", "목성이다. 이제 AUTO 살 수 있나?",
                "토성 왔다… 나 이제 자도 돼?", "어 화면 왜 누웠어 ㅋㅋ", "나 화면 밝기 좀 낮출게",
                "얼음에 뭐 묻은 거야", "여기서도 무전 되나?", "다시보기 하나 더 없어짐",
                "나 지구 첫 방송부터 봤어 마지막까지 볼게"
            };
            string greeting = zone == 2 && sim.DronesOn ? UiText("화성까지 왔네 드론도 든든하고", "Mars! Good to have those drones.") :
                zone == 4 && sim.AutoUnlocked ? UiText("목성 도착! Auto도 준비됐네", "Jupiter! Auto is ready.") : lines[Mathf.Clamp(zone, 0, 11)];
            Say(new Remark(zone == 5 ? Viewer.Saturn : zone == 2 ? Viewer.Satellite :
                zone == 4 ? Viewer.Night : Viewer.Orbit, greeting));
            if (zone == 0 && sim.M.legend > 0)
                React(new Remark(Viewer.Saturn,DockLines.Text("L02")),1.7f);
            if (zone == 1) React(new Remark(Viewer.Night, "손 ㅋㅋ", "Me!"), 1.65f);
            if (zone == 5 && !DockStory.Seen(sim.M,"A12"))
            {
                ChatQueue(DockLines.Text("J03"),UiText("애아빠","BabyDad"),1.85f,color:"ffc571");
                DockStory.Remember(sim.M,"J03");
            }
            if (zone == 10) React(new Remark(Viewer.Night, "내가 갖고 있어요", "I’ve got a copy"), 1.7f);
            if (zone == 11) React(new Remark(Viewer.Saturn, "나 아직 안 잤다", "Still awake, by the way."), 2f);
            storyAfter = Time.unscaledTime + (zone==4 ? 1 : 4);
            chatNext = Time.unscaledTime + 15; game.Save(); return true;
        }

    }
}
