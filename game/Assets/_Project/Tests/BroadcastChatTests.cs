using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;
using UnityEngine;

namespace SalvageRun.Tests
{
    // No scene boot, save I/O or timers. Inputs go through the HUD's real broadcast loop.
    public class BroadcastChatTests
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject root;
        SweepGame game;
        SweepHud hud;
        SweepSim Sim => game.sim;
        int prefs;
        bool had, english;
        object Get(string key) => typeof(SweepHud).GetField(key, Flags).GetValue(hud);
        void Set(string key, object value) => typeof(SweepHud).GetField(key, Flags).SetValue(hud, value);
        object Call(string key, params object[] args) => typeof(SweepHud).GetMethod(key, Flags).Invoke(hud, args);
        string Lines => string.Join("|", ((IEnumerable)Get("chat")).Cast<object>()
            .Select(x => (string)x.GetType().GetField("text").GetValue(x)));

        [SetUp]
        public void SetUp()
        {
            had = PlayerPrefs.HasKey("orbit.chat");
            prefs = PlayerPrefs.GetInt("orbit.chat");
            PlayerPrefs.SetInt("orbit.chat", 1);
            english = Loc.En; Loc.SetLang(false);
            root = new GameObject("Broadcast test");
            root.SetActive(false);
            game = root.AddComponent<SweepGame>();
            hud = root.AddComponent<SweepHud>();
            hud.game = game; game.hud = hud; hud.lobby = false;
        }

        [TearDown]
        public void Restore()
        {
            Object.DestroyImmediate(root);
            if (had) PlayerPrefs.SetInt("orbit.chat", prefs);
            else PlayerPrefs.DeleteKey("orbit.chat");
            Loc.SetLang(english);
        }

        void Load(int zone, int wait, double cash = 0)
        {
            int mask = SweepSim.OrbitOrder.Take(zone + 1).Aggregate(0, (m,id) => m | 1 << id);
            var state = new SweepState { main=0, orbit=SweepSim.OrbitOrder[zone], planets=mask,
                gateWait=wait, gateRuns=2, runs=6, cash=cash };
            var meta = new SweepMeta { bestZone = zone };
            meta.flags.Add("chat:arrival:" + zone);
            game.sim = new SweepSim(state, meta, 7);
            hud.flow = 3;
            Pump();
        }

        void Pump()
        {
            Call("ChatPump");
            Call("ChatTick");
        }

        void LaunchEarth(int runs=0, int total=0, int clone=1)
        {
            Load(0,3);
            Sim.S.runs=runs;
            Sim.M.totalRuns=total;
            Sim.M.clone=clone;
            Sim.StartRun();
            Sim.ManualFire=true;
            Sim.FireHeld=Sim.MouseHeld=false;
            hud.flow=0;
            hud.ChatEvent(0); // Launch
            Pump();
        }

        [Test]
        public void FirstFlightWaitsThreePlayableSecondsAndCheersOnlyOnce()
        {
            LaunchEarth();
            Assert.That(Lines, Does.Contain("좌클릭").And.Not.Contain("토성"));
            Sim.R.t=2.99; Pump();
            Assert.That(Lines, Does.Not.Contain("마우스 왼쪽"));
            Sim.R.t=3; Pump();
            Sim.R.t=6; Pump();
            Assert.AreEqual(1, Lines.Split('|').Count(line=>line.Contains("마우스 왼쪽")));
            Sim.R.broke=1; Pump();
            Sim.R.broke=3; Pump();
            Assert.AreEqual(1, Lines.Split('|').Count(line=>line.Contains("잘한다")));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AnyFireCancelsReminderEvenWithoutAHit(bool tap)
        {
            LaunchEarth();
            if(tap) Sim.PressFire();
            else Frame(0,0,true);
            Sim.MouseHeld=Sim.FireHeld=false;
            Sim.R.t=3.1; Pump();
            Assert.That(Lines, Does.Not.Contain("마우스 왼쪽"));
            Sim.R.broke=1; Pump();
            Assert.That(Lines, Does.Contain("잘한다"));
        }

        [TestCase(1,1,1)]
        [TestCase(0,5,2)]
        public void LaterFlightsAndClonesSkipTheFirstShotThread(int runs,int total,int clone)
        {
            LaunchEarth(runs,total,clone);
            Sim.R.t=4; Pump();
            Sim.R.broke=1; Pump();
            Assert.That(Lines, Does.Not.Contain("좌클릭").And.Not.Contain("마우스 왼쪽").And.Not.Contain("잘한다"));
        }

        [Test]
        public void FocusChatKeepsTheFirstControlsButSkipsSmallTalk()
        {
            PlayerPrefs.SetInt("orbit.chat",2);
            LaunchEarth();
            Sim.R.t=3; Pump();
            Assert.That(Lines, Does.Contain("좌클릭").And.Contain("마우스 왼쪽"));
            Sim.R.broke=1; Pump();
            Assert.That(Lines, Does.Not.Contain("잘한다"));
        }

        [Test]
        public void ChatOffAndMidFlightResetDoNotReplayOldInstructions()
        {
            PlayerPrefs.SetInt("orbit.chat",0);
            LaunchEarth();
            Sim.R.t=4; Pump();
            Sim.R.broke=1; Pump();
            Assert.IsEmpty(Lines);
            PlayerPrefs.SetInt("orbit.chat",1);
            Pump();
            Assert.That(Lines, Does.Not.Contain("좌클릭").And.Not.Contain("마우스 왼쪽").And.Not.Contain("잘한다"));
        }

        [TestCase(0, 50000, false)]
        [TestCase(1, 1799, false)]
        [TestCase(1, 1800, true)]
        public void SkillHintRespectsArrivalAndExactPrice(int zone, int cash, bool laser)
        {
            Load(zone, 2, cash);
            Set("chatNext", -1f);
            Pump();
            Assert.AreEqual(laser, Lines.Contains("레이저"));
            int i = (int)Get("chatSuggestedStat");
            if (i >= 0) Assert.AreEqual(NodeSt.Can, Sim.State(i));
            if (cash == 1800) Assert.AreEqual("w_laser", SweepSim.Nodes[i].id);
        }

        [Test]
        public void EmptyWalletHasNoSalesPitchOrStaleLaunchHint()
        {
            Load(1, 2);
            Set("chatNext", -1f); Pump();
            Assert.AreEqual("", Lines);
            Sim.S.cash = 2000; Call("SuggestUpgrade");
            Assert.IsNotEmpty(Lines);
            Sim.StartRun(); hud.flow = 0; hud.ChatEvent(0);
            Assert.IsFalse(Lines.Contains("레이저"));
            Assert.AreEqual(-1, Get("chatSuggestedStat"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void MoonCommentReflectsRealOutcomeAndExpiresAtSettlement(bool stop)
        {
            Load(1, 0);
            Sim.StartRun(); Sim.ManualFire = true;
            hud.flow = 0; hud.ChatEvent(0);
            for (int i = 0; i < 360 && Sim.Boss.phase != 2; i++) Frame();
            Assert.That(Lines, Does.Contain("양쪽").And.Not.Contain("본체"));
            for (int i = 0; i < 420 && Sim.Boss.phase == 2; i++)
            {
                if (!stop || Sim.Boss.t < .48) Frame();
                else
                {
                    var target = Sim.Boss.targets[Sim.Boss.step];
                    Frame(target.x, target.y, true);
                }
            }
            Assert.AreEqual(stop, Sim.BossStunned);
            Assert.AreEqual(!stop, Sim.Boss.shield > 0);
            Assert.That(Lines, Does.Not.Contain("한 발씩"));
            Assert.That(Lines, Does.Contain(stop ? "본체" : "보호막"));
            Assert.That(Lines, Does.Not.Contain(stop ? "보호막" : "본체"));
            Sim.R.fuel = 0;
            for (int i=0; i<120 && !Sim.R.over; i++) Sim.Tick(.05, 480, 270, false, false);
            hud.OnRunEnd();
            Assert.AreEqual("", Lines);
        }

        void Frame(double x=480, double y=270, bool fire=false)
        {
            Sim.FireHeld=Sim.MouseHeld=fire;
            Sim.Tick(1.0/60, x, y, true, false);
            Sim.Events.Clear();
            Pump();
        }

        [Test]
        public void RecommendationStaysPutAndOnlyNavigatesUntilFundsChange()
        {
            Load(1, 2, 1800);
            Set("chatNext", -1f); Pump();
            int key = (int)Get("chatSuggestedKey");
            Assert.GreaterOrEqual(key, 0);
            Call("BuildCircuit");
            Assert.IsFalse((bool)Call("LocateSuggestion"), "Cannot focus a hidden step");
            ((HashSet<int>)Get("circuitVisible")).Add(key);
            Assert.IsTrue((bool)Call("LocateSuggestion"));
            Assert.AreEqual(key, Get("chatFocusKey"));
            Assert.AreEqual(1800, Sim.S.cash);
            Assert.AreEqual(0, Sim.Lv("w_laser"));
            Set("chatNext", -1f); Pump();
            Assert.AreEqual(key, Get("chatSuggestedKey"));
            Sim.S.cash = 0; Pump();
            Assert.AreEqual(-1, Get("chatSuggestedStat"));
            Assert.AreEqual(-1, Get("chatFocusKey"));
            Assert.That(Lines, Does.Not.Contain("레이저"));
            Assert.IsFalse((bool)Call("LocateSuggestion"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AllActiveBossPatternsHaveLocalizedAdvice(bool en)
        {
            Loc.SetLang(en);
            Load(1, 0);
            var kinds = Enumerable.Range(0, 12).SelectMany(z => SweepSim.BossDeck(z)).Distinct().ToArray();
            Assert.AreEqual(17, kinds.Length);
            foreach (var kind in kinds)
            {
                var remark = Call("PatternRemark", kind);
                var message = (string)remark.GetType().GetField("text").GetValue(remark);
                Assert.IsNotEmpty(message, kind.ToString());
                Assert.AreEqual(!en, message.Any(c => c >= '가' && c <= '힣'), kind.ToString());
            }
        }

        [TestCase(0, "오른쪽")]
        [TestCase(1, "왼쪽")]
        public void MoonHintTracksTheRemainingThrusterAndClearsAfterStun(int first, string side)
        {
            Load(1, 0);
            Sim.StartRun(); Sim.ManualFire = true;
            hud.flow = 0; hud.ChatEvent(0);
            for (int i=0; i<360 && Sim.Boss.phase != 2; i++) Frame();
            for (int i=0; i<420 && Sim.Boss.phase == 2; i++)
            {
                if (Sim.Boss.t < .48) { Frame(); continue; }
                int step = Sim.Boss.step;
                if (step == 1)
                {
                    Assert.That(Lines, Does.Contain(side).And.Not.Contain("한 발씩"));
                    Assert.AreEqual(1, Lines.Split(new[] { side }, System.StringSplitOptions.None).Length - 1);
                }
                var target = Sim.Boss.targets[step == 0 ? first : 1-first];
                Frame(target.x, target.y, true);
            }
            Assert.That(Lines, Does.Contain("본체").And.Not.Contain(side));
            for (int i=0; i<360 && Sim.BossStunned; i++) Frame();
            Assert.That(Lines, Does.Not.Contain("본체"));
        }

        [Test]
        public void FocusKeepsInstructionsButSkipsStoriesAndSmallTalk()
        {
            PlayerPrefs.SetInt("orbit.chat", 2);
            Load(4, 0);
            hud.flow = 2; Set("chatNext",-1f); Set("intrudeNext",-1f); Pump();
            Assert.IsFalse(Sim.M.flags.Contains("chat:intrusion:4"));
            Assert.AreEqual("", Lines);
            Sim.StartRun(); hud.flow = 0; hud.ChatEvent(0);
            Assert.AreEqual("", Lines);
            Sim.DebugStartBossPattern(BossPatternKind.GreatSpot);
            Pump();
            Assert.That(Lines, Does.Contain("소용돌이"));
        }

        [Test]
        public void DisablingChatDiscardsPendingReactionsAndReleasesCircuit()
        {
            Load(1, 2, 1800);
            Call("SuggestUpgrade");
            hud.TestIntrude();
            Assert.IsNotEmpty(Lines);
            PlayerPrefs.SetInt("orbit.chat", 0);
            Pump();
            Assert.IsFalse((bool)Call("ChatVisible"));
            Assert.AreEqual("", Lines);
            Assert.AreEqual(0, ((ICollection)Get("chatQ")).Count);
            Assert.AreEqual(0, ((ICollection)Get("reactions")).Count);
            PlayerPrefs.SetInt("orbit.chat", 1);
            Pump();
            Assert.AreEqual("", Lines);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DrawerLineWaitsForTheDrawerEvenWithMotionReduced(bool instant)
        {
            Load(0,2);
            Call("StartRadio","B01");
            object clock = Get("timing");
            int Count(float age) => (int)clock.GetType().GetMethod("Count")
                .Invoke(clock,new object[]{"one\ntwo",age,instant});
            Assert.AreEqual(3,Count(1.15f));
            Assert.AreEqual(7,Count(2.9f));
            Assert.IsNull(Get("pilotLine"));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void PilotAnswersEvenWithoutSpectatorsAndResetsBetweenCalls(int mode)
        {
            Load(7,2);
            PlayerPrefs.SetInt("orbit.chat",mode);
            Call("StartRadio","A17");
            Assert.That((string)Get("pilotLine"),Does.Contain("거기서도"));
            Call("StartRadio","B01");
            Assert.IsNull(Get("pilotLine"));
            Call("StartRadio","A23");
            Assert.That((string)Get("pilotLine"),Does.Contain("초록불"));
            Call("ClearRadio");
            Assert.IsNull(Get("pilotLine"));
        }

        [Test]
        public void SpectatorsWaitForTheSecondGreeting()
        {
            Load(0,2);
            hud.flow=2;
            Call("StartRadio","A01");
            Call("AdvanceRadio"); // reveal both sentences, wait for the pilot
            Call("TickReturn");
            Assert.IsFalse((bool)Get("radioReply"));
            Assert.IsFalse((bool)Get("answeringNow"));
            Call("AdvanceRadio");
            Assert.IsTrue((bool)Get("answeringNow"));
            Call("AdvanceRadio");
            Call("TickReturn");
            Assert.IsTrue((bool)Get("radioReply"));
            Assert.That(Lines,Does.Contain("아나운서"));
            string after = Lines;
            Call("TickReturn");
            Assert.AreEqual(after,Lines);
        }

        [Test]
        public void KeepIdleChatterOutOfTheBabyConversation()
        {
            Load(5,2);
            hud.flow=2;
            Pump();
            Call("StartRadio","A12");
            Call("AdvanceRadio");
            Call("AdvanceRadio");
            Call("AdvanceRadio");
            Call("TickReturn");
            Set("chatNext",-1f);
            Set("chatStoryNext",-1f);
            Set("storyAfter",-1f);
            Pump();
            Assert.That(Lines, Does.Contain("아빠도"));
            Assert.AreEqual(0,Get("chatIdleNo"));
            Assert.AreEqual(0,((ICollection)Get("chatQ")).Count);
        }

        [Test]
        public void GhostsWaitForTheTapeLineThenTakeOverTheGlass()
        {
            Load(4,2);
            hud.flow=2;
            Pump();
            Call("StartRadio","A09");
            Set("intrudeNext",-1f);
            Set("radioReply",true);
            Set("radioT",5f);
            Assert.IsFalse((bool)Call("TryIntrusion",4,10f));
            Set("radioT",3f);
            Assert.IsTrue((bool)Call("TryIntrusion",4,10f));
            Assert.Less((float)Get("radioT"),.4f);
        }

        [Test]
        public void EnteringSkillsSuspendsCensorshipAndTheSpeakerComesBack()
        {
            Load(4, 2);
            hud.flow = 2; Pump();
            Set("intrudeNext",-1f); Set("storyAfter",-1f); Pump();
            for (int i=0;i<3;i++) { Set("chatQNext",-1f); Pump(); }
            Assert.That(Lines,Does.Contain("나도 거기 앉아 봤거든"));
            Assert.IsFalse(Sim.M.flags.Contains("chat:intrusion:4"));
            hud.flow = 3; Pump();
            Assert.That(Lines,Does.Not.Contain("거기 앉아"));
            Assert.AreEqual(3,((ICollection)Get("heldLines")).Count);
            Set("storyPaused",0f);
            hud.flow = 2; Pump();
            Assert.That(Lines,Does.Contain("왼쪽 팔걸이").And.Contain("나도 거기 앉아 봤거든"));
            Assert.AreEqual(0,((ICollection)Get("heldLines")).Count);
            Assert.IsFalse(Sim.M.flags.Contains("chat:intrusion:4"));
            Set("chatQNext",-1f); Pump(); Set("chatQNext",-1f); Pump();
            Assert.That(Lines,Does.Contain("강퇴").And.Contain("저 사람 누구야?"));
            Assert.IsTrue(DockStory.Seen(Sim.M,"J02"));
            Assert.IsFalse(Sim.M.flags.Contains("chat:intrusion:4"),"Give the witness time to finish before saving.");
        }

        [TestCase(false, null)]
        [TestCase(true, "A11")]
        public void SeoCanReactIfWeLaunchedBetweenRemovalAndTheWitnessReply(bool fullChat,string line)
        {
            Load(4,2); hud.flow=2; Pump();
            Set("intrudeNext",-1f); Set("storyAfter",-1f); Pump();
            for (int i=0;i<4;i++) { Set("chatQNext",-1f); Pump(); }
            Assert.That(Lines,Does.Contain("강퇴").And.Not.Contain("저 사람 누구야?"));
            Assert.IsFalse(Sim.M.flags.Contains("chat:intrusion:4"));
            Sim.M.pendingEpisode=5;
            Assert.AreEqual(line,DockStory.TakeReturn(Sim.S,Sim.M,fullChat));
        }

        [Test]
        public void LaunchRestoresTheWitnessAtTheDockAndDoesNotMarkItRead()
        {
            Load(1, 2);
            hud.flow = 2; Pump();
            Set("chatStoryNext",-1f); Set("storyAfter",-1f); Pump();
            Set("chatQNext",-1f); Pump();
            Assert.That(Lines,Does.Contain("정거장"));
            Sim.StartRun(); hud.flow=0; hud.ChatEvent(0);
            Assert.That(Lines,Does.Not.Contain("정거장"));
            Sim.R.over=true; hud.flow=2; Pump();
            Assert.That(Lines,Does.Contain("정거장"));
            Assert.IsFalse(Sim.M.flags.Contains("chat:0"));
            PlayerPrefs.SetInt("orbit.chat",0); Pump();
            Assert.IsNull(Get("storyFlag"));
            Assert.AreEqual(0,((ICollection)Get("heldLines")).Count);
            Assert.IsFalse(Sim.M.flags.Contains("chat:0"));
        }

        [Test]
        public void SeoRumourAndArrivalKeepThePilotIdentityForTheTape()
        {
            Load(7,2);
            hud.flow=2; Pump();
            Call("TellStory",8);
            for (int i=0;i<2;i++) { Set("chatQNext",-1f); Pump(); }
            Assert.That(Lines,Does.Contain("서 PD").And.Not.Contain("청소부"));
            Assert.That(SweepSim.ArrivalStory(7),Does.Contain("서 PD").And.Not.Contain("청소부"));
        }

        [TestCase(0)]
        [TestCase(3)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(8)]
        [TestCase(11)]
        public void ArmrestConversationOnlyOccursAtJupiter(int zone)
        {
            Load(zone,2); hud.flow=2; Pump();
            Set("intrudeNext",-1f);
            Assert.IsFalse((bool)Call("TryIntrusion",zone,10f));
        }

        [Test]
        public void ANewShipGetsAWelcomeWithoutACloneReveal()
        {
            Load(0,3);
            Set("castPhase",10); Set("castAt",-100f);
            Call("CastTick");
            Assert.AreEqual(12,Get("castPhase"));
            Assert.AreEqual(1,Sim.M.clone);
            Assert.IsFalse(Sim.M.news.Any(n=>n.body.Contains("복제")));
        }

        [Test]
        public void NextPlanetDoesNotReplayTheSameIntrusion()
        {
            Load(5,2); hud.flow=2; Pump();
            Sim.M.flags.Add("chat:intrusion:4");
            Set("intrudeNext",-1f);
            Assert.IsFalse((bool)Call("TryIntrusion",5,10f));
            Assert.IsFalse((bool)Call("TryIntrusion",6,10f));
        }

        [Test]
        public void FinalTransmissionReleasesSkillCardAndPendingReactions()
        {
            Load(1,2,2400);
            Call("SuggestUpgrade");
            Assert.GreaterOrEqual((int)Call("CurrentCheer"),0);
            Set("cheerBanner",new Rect(12,10,344,50));
            Sim.M.won=true; hud.OnWon();
            Assert.AreEqual(Rect.zero,(Rect)Get("cheerBanner"));
            Assert.AreEqual(-1,(int)Call("CurrentCheer"));
            Assert.IsFalse((bool)Call("ChatVisible"));
        }

        [Test]
        public void NextShiftDoesNotRecordTheWinningSweeperTwice()
        {
            Load(11,2);
            Sim.M.cleanReady = true;
            Sim.StartRun();
            typeof(SweepSim).GetMethod("EndRun",Flags).Invoke(Sim,null);
            Assert.IsTrue(Sim.M.won);
            var win = Sim.M.history.Single();
            int previous = Sim.M.lastFail;
            Sim.NextClone();
            Assert.AreSame(win, Sim.M.history.Single());
            Assert.IsTrue(win.won);
            Assert.AreEqual(previous,Sim.M.lastFail);
            Assert.AreEqual(win.company+1,Sim.M.clone);
            Assert.Less(Sim.S.main,0);
        }

        [Test]
        public void GhostThreadWaitsInSkillsAndCombat()
        {
            Load(4, 2);
            hud.TestIntrude(); Set("chatQNext", -1f);
            Pump();
            Assert.AreEqual("", Lines);
            Sim.StartRun(); hud.flow=0; hud.ChatEvent(0);
            Pump();
            Assert.That(Lines, Does.Not.Contain("…"));
            Assert.Greater(((ICollection)Get("chatQ")).Count,0);
        }
    }
}
