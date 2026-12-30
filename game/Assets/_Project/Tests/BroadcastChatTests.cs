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

        void ChainAt(double t, int tier, double bank)
        {
            Sim.R.t = t;
            Sim.R.tier = tier;
            Sim.R.chain = SweepSim.ChainMarks[tier];
            Sim.R.chainBank = bank;
            Pump();
        }

        int Hearts => ((IEnumerable)Get("chat")).Cast<object>()
            .Count(x => (bool)x.GetType().GetField("supporter").GetValue(x));

        [TestCase(false)]
        [TestCase(true)]
        public void ChainPledgeSurvivesAComboBreakAndDoesNotMintCash(bool english)
        {
            Loc.SetLang(english);
            LaunchEarth(5,5);
            double cash = Sim.S.cash;
            ChainAt(1,1,48);
            Assert.AreEqual(0,Get("supportTier"));
            ChainAt(2,2,500);
            Assert.AreEqual(2,Get("supportTier"));
            ChainAt(3,3,5100);
            Assert.That(Lines, Does.Contain(english ? "I’ll tip" : "내가 쏜다"));
            ChainAt(4,0,0);
            ChainAt(5,3,3400);
            int earlyTips=Hearts;
            Assert.AreEqual(2,earlyTips,"Two viewers joined the purple card");
            ChainAt(6,4,5500);
            Assert.AreEqual(4,Get("supportTier"));
            var lead = Get("supportLead");
            Assert.AreEqual("Chain",lead.GetType().GetField("viewer").GetValue(lead).ToString());
            Assert.That((string)lead.GetType().GetField("text").GetValue(lead),
                Does.Contain(english ? "pay up" : "약속"));
            for(int i=0;i<42;i++) ChainAt(6+i*.1,4,5500+i);
            Assert.AreEqual(6,Hearts-earlyTips,"Six more viewers joined the gold card");
            Assert.AreEqual(5541d,Get("supportAmount"));
            Assert.AreEqual(5541d,Sim.R.chainBank);
            Assert.AreEqual(cash,Sim.S.cash);
        }

        [Test]
        public void EndedChainFreezesTheExistingCardWithoutAnotherDeposit()
        {
            LaunchEarth(5,5);
            ChainAt(1,4,500);
            ChainAt(2,1,520); // Opening a black hole restarts the counter, not the bank.
            Assert.AreEqual(520d,Get("supportAmount"));
            double cash=Sim.S.cash;
            int messages=Hearts;
            Assert.IsTrue((bool)Call("ShowChainTip",237,553.75));
            Assert.AreEqual(237,Get("supportFinalChain"));
            Assert.AreEqual(messages,Hearts);
            ChainAt(3,2,880);
            Assert.AreEqual(553.75d,Get("supportAmount"));
            Assert.AreEqual(cash,Sim.S.cash);
            hud.ChatEvent(0);
            Assert.AreEqual(0,Get("supportFinalChain"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ChainReceiptSurvivesCounterResetAndUsesTheCreditedAmount(bool english)
        {
            Loc.SetLang(english);
            LaunchEarth(5,5);
            var r=Sim.R;
            r.chain=82;
            Sim.DebugKill(r.junk.First(d=>!d.dead));
            int peak=r.chain;
            r.chain=0;
            r.chainT=0;
            r.chainBank+=123;
            double amount=r.chainBank;
            Sim.Tick(1d/60,480,270,false,false);
            var receipt=Sim.Events.Single(e=>e.kind==SwEv.ChainPay);
            Assert.AreEqual(peak,receipt.k);
            Assert.AreEqual(amount,receipt.v);
            Assert.AreEqual(0,r.chainBankPeak);
            Assert.AreEqual(0d,r.chainBank);
            double cash=Sim.S.cash;
            Assert.IsTrue((bool)Call("ShowChainTip",receipt.k,receipt.v));
            Assert.That(Lines,Does.Contain(KNum.Fmt(amount)).And.Contain(peak.ToString()));
            Assert.AreEqual(1,Hearts);
            Assert.IsFalse((bool)Call("ShowChainTip",7,16d));
            r.t+=7;
            Assert.IsTrue((bool)Call("ShowChainTip",7,16d));
            Assert.That(Lines,Does.Contain(english ? "7 chain tip +16" : "7연쇄 후원 +16"));
            Assert.AreEqual(2,Hearts);
            Assert.AreEqual(cash,Sim.S.cash);
        }

        [Test]
        public void ChainNotesHitInOrderAndDoNotLeakIntoNewSorties()
        {
            LaunchEarth(5,5);
            Vector2 Kick() => (Vector2)Call("get_ChainKickPixels");
            var saved = SweepGame.ShakeMul;
            try
            {
                SweepGame.ShakeMul = 1;
                Call("BeginChainCue",1);
                Assert.AreEqual(Vector2.zero,Kick());
                Call("BeginChainCue",2);
                float first = Kick().magnitude;
                Assert.Greater(first,0);
                Sim.R.t = .17;
                Assert.AreEqual(Vector2.zero,Kick());
                Call("BeginChainCue",3);
                Sim.R.t += .16;
                Assert.Greater(Kick().magnitude,first);
                Sim.R.t += .16;
                Assert.AreEqual(Vector2.zero,Kick());
                Call("BeginChainCue",4);
                float gold = Kick().magnitude;
                Sim.R.t += .16;
                Assert.Less(Kick().x,0);
                Call("BeginChainCue",2);
                Assert.AreEqual(4,Get("chainCueTier"));
                Sim.R.t += .16;
                Assert.Greater(Kick().magnitude,gold);
                float peak = Kick().magnitude;
                SweepGame.ShakeMul = .4f;
                Assert.AreEqual(peak*.4f,Kick().magnitude,.001);
                hud.reduceMotion = true;
                Assert.AreEqual(Vector2.zero,Kick());
                hud.reduceMotion = false;
                Sim.R.t += .16;
                Assert.AreEqual(Vector2.zero,Kick());
                LaunchEarth(6,6);
                Assert.IsTrue(float.IsPositiveInfinity((float)Call("get_ChainAge")));
                Assert.AreEqual(Vector2.zero,Kick());
            }
            finally { SweepGame.ShakeMul = saved; }
        }

        [Test]
        public void HighMilestonesFireOnceAndEscalateEvenDuringTheGoldCooldown()
        {
            LaunchEarth(5,5);
            ChainAt(1,4,100);
            var r = Sim.R;
            var marks = new[]{500,750,1000,1500};
            for (int i=0; i<marks.Length; i++)
            {
                int tier = 5+i;
                r.t += .7;
                r.chain = marks[i]-2;
                Sim.Events.Clear();
                void Kill() => Sim.DebugKill(r.junk.First(d => !d.dead));
                Kill();
                Assert.IsFalse(Sim.Events.Any(e => e.kind==SwEv.Tier));
                Kill();
                Kill();
                var hit = Sim.Events.Single(e => e.kind==SwEv.Tier);
                Assert.AreEqual(tier,hit.k);
                Assert.AreEqual(marks[i],hit.v);
                double bank = r.chainBank, cash = Sim.S.cash;
                Call("BeginChainCue",tier);
                Pump();
                Assert.AreEqual(tier,Get("supportTier"));
                Assert.That((string)Get("cBigTxt"),Does.Contain("×"+marks[i]));
                Assert.AreEqual(0,Get("supportBeat"));
                Assert.IsTrue((bool)Call("get_SupportFireworksOn"));
                Call("BeginChainCue",tier-1);
                Assert.AreEqual(tier,Get("chainCueTier"));
                r.t += .32;
                Pump();
                Assert.AreEqual(1,Get("supportBeat"));
                Assert.AreEqual(bank,r.chainBank);
                Assert.AreEqual(cash,Sim.S.cash);
            }
            ChainAt(r.t+.1,0,0);
            ChainAt(r.t+.1,5,1234);
            Assert.AreEqual(8,Get("supportTier"));
        }

        [Test]
        public void EncoreRecoilChangesDirectionAndRespectsReducedMotion()
        {
            LaunchEarth(5,5);
            var saved = SweepGame.ShakeMul;
            try
            {
                SweepGame.ShakeMul = 1;
                Vector2 Kick() => (Vector2)Call("get_ChainKickPixels");
                Call("BeginChainCue",5);
                Assert.Less(Kick().x,0);
                Sim.R.t += .15;
                Assert.Greater(Kick().x,0);
                Call("BeginChainCue",6);
                Sim.R.t += .22;
                Assert.Greater(Kick().x,0);
                Call("BeginChainCue",7);
                Sim.R.t += .32;
                Assert.AreEqual(0,Kick().x);
                Assert.Less(Kick().y,0);
                Call("BeginChainCue",8);
                Sim.R.t += .95;
                Assert.AreEqual(Vector2.zero,Kick());
                Sim.R.t += .14;
                Assert.Greater(Kick().y,7);
                hud.reduceMotion=true;
                Assert.AreEqual(Vector2.zero,Kick());
                hud.reduceMotion=false;
                Sim.R.t += .16;
                Assert.AreEqual(Vector2.zero,Kick());
            }
            finally { SweepGame.ShakeMul = saved; }
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        public void OngoingChainKeepsRimAndLiveTotalAfterOneShotEffects(int tier)
        {
            LaunchEarth(5,5);
            float Edge() => (float)Call("ChainEdgeOpacity");
            ChainAt(1,tier,500);
            Call("BeginChainCue",tier);
            float entry = Edge();
            for (int i=1;i<=50;i++) ChainAt(1+i*.1,tier,500+i);
            int beats=(int)Get("supportBeat");
            ChainAt(17,tier,850);
            float held=Edge();
            Assert.That(held,Is.GreaterThan(0).And.LessThan(entry));
            Assert.AreEqual(tier,Get("chainEdgeTier"));
            Assert.IsTrue((bool)Call("get_SupportLive"));
            Assert.IsFalse((bool)Call("get_SupportIntro"));
            Assert.IsFalse((bool)Call("get_SupportFireworksOn"));
            Assert.AreEqual(Vector2.zero,Call("get_ChainKickPixels"));
            Assert.AreEqual(beats,Get("supportBeat"));
            Assert.AreEqual(850d,Get("supportAmount"));
            Sim.R.chainT=0;
            Sim.Tick(1d/60,480,270,false,false);
            var receipt=Sim.Events.Single(e=>e.kind==SwEv.ChainPay);
            Assert.IsTrue((bool)Call("ShowChainTip",receipt.k,receipt.v));
            Pump();
            Assert.AreEqual(SweepSim.ChainMarks[tier],Get("supportFinalChain"));
            Sim.R.t+=.25;
            Assert.That(Edge(),Is.GreaterThan(0).And.LessThan(held));
            Sim.R.t+=.4;
            Assert.AreEqual(0,Edge());
            Assert.IsTrue((bool)Call("get_SupportLive"),"Final tally stays legible");
            Sim.R.t+=1;
            Assert.IsFalse((bool)Call("get_SupportLive"));
        }

        [Test]
        public void BlackHoleReleasesHeldTierEvenWhenItsBankIsStillOpen()
        {
            LaunchEarth(5,5);
            ChainAt(1,7,400);
            Call("BeginChainCue",7);
            ChainAt(8,7,630);
            Assert.Greater((float)Call("ChainEdgeOpacity"),0);
            Sim.DebugHole(480,270);
            Pump();
            Sim.R.t+=.65;
            Pump();
            Assert.AreEqual(630d,Sim.R.chainBank);
            Assert.AreEqual(0,(float)Call("ChainEdgeOpacity"));
            Assert.IsFalse((bool)Call("get_SupportLive"));
            ChainAt(9,2,700);
            Call("BeginChainCue",2);
            Assert.Greater((float)Call("ChainEdgeOpacity"),0);
            Assert.AreEqual(2,Get("chainEdgeTier"));
            LaunchEarth(6,6);
            Assert.AreEqual(0,(float)Call("ChainEdgeOpacity"));
        }

        [Test]
        public void FireworksAreTiedToTheGoldCardAndRespectAccessibilitySettings()
        {
            bool Active() => (bool)Call("get_SupportFireworksOn");
            LaunchEarth(5,5);
            ChainAt(1,3,220);
            Assert.IsFalse(Active());
            ChainAt(2,4,930);
            Assert.IsTrue(Active());
            hud.reduceMotion=true;
            Assert.IsFalse(Active());
            hud.reduceMotion=false;
            Set("flashLv",1);
            Assert.IsFalse(Active());
            Assert.IsTrue((bool)Call("get_SupportLive"),"The gold card stays visible");
            Set("flashLv",0);
            hud.settingsOpen=true;
            Assert.IsFalse(Active());
            hud.settingsOpen=false;
            PlayerPrefs.SetInt("orbit.chat",2);
            Assert.IsFalse(Active());
            PlayerPrefs.SetInt("orbit.chat",1);
            ChainAt(6.3,4,1000);
            Assert.IsTrue(Active());
            ChainAt(6.5,4,1100);
            Assert.IsFalse(Active());
            Assert.IsTrue((bool)Call("get_SupportLive"));
        }

        [Test]
        public void SuddenKesslerSkipsUnseenWagerAndThrottlesRepeats()
        {
            LaunchEarth(5,5);
            ChainAt(2,4,101);
            var lead=Get("supportLead");
            Assert.AreEqual("Orbit",lead.GetType().GetField("viewer").GetValue(lead).ToString());
            ChainAt(2.5,4,108);
            for(int i=0;i<4;i++) Pump();
            Assert.AreEqual(1, Hearts, "The same simulation time must not replay a tip");
            ChainAt(7,0,0);
            ChainAt(8,4,360);
            Assert.AreEqual(1,Get("supportWave"));
            ChainAt(16,0,0);
            ChainAt(17,4,768);
            Assert.AreEqual(2,Get("supportWave"));
            hud.ChatEvent(0);
            Assert.AreEqual(0,Get("supportWave"));
            Assert.AreEqual(0,Hearts);
        }

        [TestCase(0)]
        [TestCase(2)]
        public void QuietBroadcastNeverShowsMoneyCardsOrSupporterLines(int mode)
        {
            PlayerPrefs.SetInt("orbit.chat",mode);
            LaunchEarth(4,5);
            ChainAt(1,3,123);
            ChainAt(4,4,771);
            ChainAt(7,4,991);
            ChainAt(8,8,1200);
            Call("BeginChainCue",8);
            ChainAt(18,8,1800);
            Assert.Greater((float)Call("ChainEdgeOpacity"),0,"The rim works without the chat card");
            Assert.IsFalse((bool)Call("get_SupportLive"));
            Assert.IsFalse((bool)Call("ShowChainTip",200,991d));
            Assert.AreEqual(0,Get("supportTier"));
            Assert.AreEqual(0,Hearts);
            Assert.That(Lines,Does.Not.Contain("쏜다"));
        }

        [Test]
        public void OverlayDoesNotCompeteWithFirstFlightOrBossTargets()
        {
            LaunchEarth();
            ChainAt(2,4,100);
            Assert.AreEqual(0,Get("supportTier"));
            Load(1,0);
            Sim.M.totalRuns=8;
            Sim.StartRun();
            hud.flow=0;
            hud.ChatEvent(0);
            Assert.NotNull(Sim.R.launchGate);
            Call("BeginChainCue",4);
            Call("BeginChainCue",8);
            Assert.IsTrue(float.IsPositiveInfinity((float)Call("get_ChainAge")));
            ChainAt(2,4,800);
            Assert.AreEqual(0,Get("supportTier"));
            Assert.IsFalse((bool)Call("ShowChainTip",200,800d));
            Sim.R.fuel=Sim.R.max*.009;
            hud.ChatEvent(1);
            Assert.That(Lines,Does.Contain("연료 봐"));
            Assert.AreEqual(1,Hearts);
        }

        [Test]
        public void BossTipsCelebrateOnlyConfirmedKillsAndNeverChangeSettlement()
        {
            int zones = SweepSim.OrbitOrder.Length;
            for (int i = 0; i <= zones; i++)
            {
                bool endless = i == zones;
                double expectedCash = 0, expectedPayout = 0;
                foreach (int mode in new[] { 0, 1, 2 })
                {
                    PlayerPrefs.SetInt("orbit.chat", mode);
                    Load(endless ? zones-1 : i, 0, 123.45);
                    Sim.M.totalRuns = 6;
                    Sim.S.runAvg = 731.85;
                    if (endless)
                    {
                        Sim.S.orbit = SweepSim.Mobius;
                        Sim.M.endless = true;
                        Sim.M.depth = 100;
                    }
                    Sim.StartRun();
                    hud.flow = 0;
                    hud.ChatEvent(0);
                    Pump();
                    Assert.NotNull(Sim.R.launchGate);
                    Assert.IsFalse((bool)Call("get_SupportFireworksOn"));
                    Assert.IsTrue(Sim.DebugBreakGate());
                    var cue = Sim.Events.Single(e => e.kind == SwEv.Act && e.v == 1);
                    hud.ChatEvent((int)cue.v);
                    Assert.AreEqual(mode == 1, Get("victorySupport"), $"gate {i}, chat {mode}");
                    Assert.AreEqual(mode == 1, Call("get_SupportFireworksOn"));
                    Assert.AreEqual(0d, Get("supportAmount"));
                    for (int f = 0; f < 100; f++)
                    {
                        Sim.Tick(1d/30, 480, 270, false, false);
                        if (f == 45) hud.ChatEvent(1); // A repeated event cannot restart the show.
                        Pump();
                    }
                    Assert.AreEqual(mode == 1 ? 6 : 0, Get("supportBeat"));
                    Assert.AreEqual(mode == 1 ? 6 : 0, Hearts);
                    Sim.R.fuel = 0;
                    for (int f = 0; f < 300 && Sim.CompletedRun == null; f++)
                        Sim.Tick(1d/30, 480, 270, false, false);
                    Assert.NotNull(Sim.CompletedRun);
                    Assert.IsFalse((bool)Call("get_SupportFireworksOn"));
                    if (mode == 0)
                    {
                        expectedCash = Sim.S.cash;
                        expectedPayout = Sim.CompletedRun.payout;
                    }
                    Assert.AreEqual(expectedCash, Sim.S.cash);
                    Assert.AreEqual(expectedPayout, Sim.CompletedRun.payout);
                }
            }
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
            foreach (var line in (IEnumerable)Get("chat"))
                Assert.AreEqual("야간근무", line.GetType().GetField("who").GetValue(line));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void JupiterGreetsAnExistingAutopilotWithoutPitchingItAgain(bool english)
        {
            Loc.SetLang(english);
            Load(4, 3);
            int index = System.Array.FindIndex(SweepSim.Nodes, n => n.id == "auto_pilot");
            string Greeting()
            {
                var entry = Call("ArrivalRemark", 4);
                return (string)entry.GetType().GetField("text").GetValue(entry);
            }
            string pitch = english ? "afford" : "살 돈";
            Assert.That(Greeting(), Does.Contain(pitch));
            Sim.S.lv[index] = 1;
            Assert.That(Greeting(), Does.Contain("AUTO").And.Not.Contain(pitch));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BothLanguagesHaveACompleteConversationAtEveryStoryStop(bool english)
        {
            Loc.SetLang(english);
            Load(1, 3);
            var topics = (System.Array)typeof(SweepHud).GetMethod("DockThreads", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            for (int i = 0; i < topics.Length; ++i)
            {
                Call("TellStory",i);
                var queue = (IEnumerable)Get("chatQ");
                var messages = queue.Cast<object>().ToArray();
                Assert.AreEqual(3, messages.Length);
                string Field(object item, string name) => (string)item.GetType().GetField(name).GetValue(item);
                foreach (object item in messages)
                {
                    var line = Field(item, "text");
                    Assert.IsNotEmpty(line);
                    Assert.AreEqual(!english, line.Any(c => c >= '가' && c <= '힣'), line);
                }
                Assert.AreEqual(Field(messages[0],"who"), Field(messages[1],"who"));
                Assert.AreNotEqual(Field(messages[0],"who"), Field(messages[2],"who"));
                Call("ClearConversation");
            }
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

        void PickFirstShip(bool boot)
        {
            game.sim = new SweepSim();
            Set("castPick",0);
            Call("ConfirmMainChoice");
            Call("EnterCockpit",boot);
        }

        [TestCase(0, false)]
        [TestCase(1, false)]
        [TestCase(2, true)]
        public void ProducerExplainsTheJobBeforeTheCoreHintAndFirstReturn(int mode, bool english)
        {
            Loc.SetLang(english);
            PlayerPrefs.SetInt("orbit.chat", mode);
            PickFirstShip(true);
            Call("TickReturn");
            Assert.IsNull(Get("radioId"), "Wait for the windows to open");
            hud.reduceMotion = true;
            Pump();
            Call("TickReturn");
            Assert.IsFalse((bool)Get("chatCore"));
            Assert.AreEqual("I01", Get("radioId"));
            Assert.That((string)Get("pilotLine"), Does.Contain(english ? "by hand" : "하나씩"));
            Call("AdvanceRadio");
            Call("TickReturn");
            Assert.IsTrue((bool)Get("answeringNow"));
            foreach (string id in new[]{"I02","I03"})
            {
                Call("AdvanceRadio");
                Pump();
                Call("TickReturn");
                Assert.AreEqual(id, Get("radioId"));
                Assert.AreEqual(1f, Get("radioShade"));
                Assert.IsFalse((bool)Get("chatCore"));
            }
            Call("AdvanceRadio");
            Pump();
            Call("TickReturn");
            Assert.IsNull(Get("radioId"));
            Assert.AreEqual(0f, Get("radioShade"));
            Assert.AreEqual(mode != 0, Get("chatCore"));
            Assert.IsTrue(Sim.M.flags.Contains("ship:needs-core"));
            Sim.S.runs = 1;
            Sim.S.pendingRadio = DockStory.AfterRun(Sim.S,Sim.M,0);
            Call("TickReturn");
            Assert.AreEqual("A01",Get("radioId"));
        }

        [Test]
        public void UnfinishedBriefingCanResumeButSkippingItIsRemembered()
        {
            void Reload() => game.sim = new SweepSim(
                JsonUtility.FromJson<SweepState>(JsonUtility.ToJson(Sim.S)),
                JsonUtility.FromJson<SweepMeta>(JsonUtility.ToJson(Sim.M)), 7);
            PickFirstShip(false);
            Call("TickReturn");
            Call("AdvanceRadio"); // reveal
            Assert.IsFalse((bool)Get("answeringNow"));
            Assert.IsFalse(DockStory.Seen(Sim.M, "I01"));
            Reload();
            Call("TickReturn");
            Assert.AreEqual("I01",Get("radioId"));
            Call("FinishReturn"); // Escape
            Assert.IsTrue(DockStory.Seen(Sim.M, "I01"));
            Reload();
            Call("TickReturn");
            Assert.IsNull(Get("radioId"));
        }

        [TestCase(false, 1, false)]
        [TestCase(true, 1, true)]
        [TestCase(true, 0, false)]
        [TestCase(false, 2, true)]
        public void FirstReturnExplainsTheActualPlantChoiceAfterTheMicReply(bool equip, int chat, bool english)
        {
            Loc.SetLang(english);
            PlayerPrefs.SetInt("orbit.chat",chat);
            Load(0,2);
            hud.flow=2;
            hud.reduceMotion=true;
            Sim.S.runs=Sim.M.totalRuns=1;
            Sim.S.pendingRadio=DockStory.AfterRun(Sim.S,Sim.M,0);
            int plant=SweepSim.FirstSortiePlantId;
            Sim.M.keepsakes|=1L<<plant;
            if(equip) Assert.IsTrue(Sim.EquipKeepsake(plant,true));
            Call("TickReturn");
            Assert.AreEqual("A01",Get("radioId"));
            Call("AdvanceRadio");
            Call("TickReturn");
            string before=Lines;
            Assert.AreEqual(chat==1,before.Contains(english ? "announcer" : "아나운서"));
            Call("AdvanceRadio");
            Call("TickReturn");
            Assert.AreEqual(equip?"G02":"G01",Get("radioId"));
            Assert.AreEqual(before,Lines);
            Assert.AreEqual(equip,Sim.Wearing(plant));
            Call("AdvanceRadio");
            Call("TickReturn");
            Assert.IsNull(Get("radioId"));
            Assert.AreEqual(before,Lines);
        }

        [Test]
        public void SkippingFirstReturnAlsoSkipsTheAwardTip()
        {
            Load(0,2);
            hud.flow=2;
            Sim.S.runs=Sim.M.totalRuns=1;
            Sim.M.keepsakes|=1L<<SweepSim.FirstSortiePlantId;
            Sim.S.pendingRadio=DockStory.AfterRun(Sim.S,Sim.M,0);
            Call("TickReturn");
            Assert.AreEqual("A01",Get("radioId"));
            Call("FinishReturn");
            Call("TickReturn");
            Assert.IsNull(Get("radioId"));
        }

        void CheckAdvice(string original, string expected)
        {
            hud.flow=2;
            hud.reduceMotion=true;
            Call("TickReturn");
            Assert.AreEqual(original,Get("radioId"));
            Call("AdvanceRadio");
            Call("TickReturn");
            Assert.AreEqual(expected,Get("radioId"));
            if(expected!=null) Call("AdvanceRadio");
            Call("TickReturn");
            Assert.IsNull(Get("radioId"));
            Assert.IsNull(Sim.S.pendingRadio);
            Assert.IsTrue(DockStory.Seen(Sim.M,original));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SecondReturnKeepsSeatStoryAndOnlyExplainsAnUnusedUpgradePanel(bool bought)
        {
            Load(0,1,500);
            Sim.M.totalRuns=Sim.S.runs=2;
            if(bought) Assert.IsTrue(Sim.BuyTile(System.Array.FindIndex(SweepSim.Nodes,n=>n.id=="c_pow")));
            Sim.S.pendingRadio=DockStory.AfterRun(Sim.S,Sim.M,0);
            CheckAdvice("D01",bought ? null : "G03");
        }

        [TestCase(2,0,"G04")]
        [TestCase(3,0,"G05")]
        [TestCase(2,1,null)]
        public void YoonUsesRemainingAttemptsOnlyWhenTheStationIsNext(int attempts,int wait,string advice)
        {
            Load(0,wait);
            Sim.S.gateRuns=attempts;
            Sim.M.totalRuns=Sim.S.runs=3;
            Sim.S.pendingRadio=DockStory.AfterRun(Sim.S,Sim.M,0);
            CheckAdvice("A02",advice);
        }

        [TestCase(false,false,false,"G06")]
        [TestCase(true,false,false,"G08")]
        [TestCase(false,true,true,"G07")]
        [TestCase(true,false,true,"G07")]
        public void JupiterAdviceFollowsTapeAndRespectsBadgeAndPower(bool purchased,bool badge,bool on,string advice)
        {
            Load(4,3,2000000);
            if(purchased) Assert.IsTrue(Sim.BuyTile(System.Array.FindIndex(SweepSim.Nodes,n=>n.id=="auto_pilot")));
            if(badge)
            {
                Sim.M.keepsakes|=1L<<SweepSim.AutoBadgeId;
                Assert.IsTrue(Sim.EquipKeepsake(SweepSim.AutoBadgeId,true));
            }
            game.autoMode=on;
            Sim.M.pendingEpisode=4;
            CheckAdvice("A09",advice);
            Assert.AreEqual(on,game.autoMode);
            Assert.AreEqual(0,Sim.M.pendingEpisode);
        }

        [Test]
        public void JupiterChatWaitsForThePilotToDismissBothSpeakers()
        {
            Load(4,3);
            Sim.M.flags.Remove("chat:arrival:4");
            hud.flow=2;
            hud.reduceMotion=true;
            Sim.M.pendingEpisode=4;
            foreach (string page in new[] {"A09","G06"})
            {
                Call("TickReturn");
                Assert.AreEqual(page, Get("radioId"));
                Set("radioT",1f);
                Set("intrudeNext",-1f);
                Set("storyAfter",-1f);
                Pump();
                Assert.IsFalse(Sim.M.flags.Contains("chat:arrival:4"));
                Assert.AreEqual(0,((ICollection)Get("chatQ")).Count);
                Call("AdvanceRadio");
            }
            Pump();
            Assert.IsTrue(Sim.M.flags.Contains("chat:arrival:4"));
        }

        [Test]
        public void ProducerOnlyCallsOnTheFirstCoreAndNeverWaitsForAClick()
        {
            Load(0,0);
            PlayerPrefs.SetInt("orbit.chat",0);
            hud.flow=0;
            Sim.StartRun();
            Sim.DebugStartBossPattern(BossPatternKind.StationCore);
            bool Calling() => (bool)typeof(SweepHud).GetProperty("FirstCoreCall",Flags).GetValue(hud);
            Assert.IsTrue(Calling());
            Assert.IsFalse(hud.Blocking);
            Assert.IsNull(Get("radioId"));
            Sim.Boss.step=1;
            Assert.That((string)Call("CoreCall",false),Does.Contain("1/3"));
            Sim.DebugStartBossPattern(BossPatternKind.StationCore);
            Assert.IsFalse(Calling());
            Sim.Boss.serial=1;
            Sim.S.gateRuns=1;
            Assert.IsFalse(Calling());
        }

        [Test]
        public void TapeNoteBelongsToTheFirstLossOnly()
        {
            Load(0,0);
            Set("castPhase",6);
            bool Note() => (bool)typeof(SweepHud).GetProperty("FirstTapeHandoff",Flags).GetValue(hud);
            Assert.IsFalse(Note());
            Sim.S.dead=Sim.S.tapesSettled=true;
            Assert.IsTrue(Note());
            Sim.M.lastFail=0;
            Assert.IsFalse(Note());
        }

        [TestCase("A19", "A19b", "A19c")]
        [TestCase("A21", "A21b", null)]
        public void StoryRepliesWaitForTheWholeCall(string id, string second, string last)
        {
            Load(8, 2);
            hud.flow = 2;
            hud.reduceMotion = true;
            Call("StartRadio", id);
            void Advance() { Call("AdvanceRadio"); Call("TickReturn"); }
            Call("TickReturn");
            Advance();
            Assert.IsTrue((bool)Get("answeringNow"));
            Assert.IsFalse((bool)Get("radioReply"));
            Advance();
            Assert.AreEqual(second, Get("radioId"));
            Assert.IsFalse((bool)Get("answeringNow"));
            Advance();
            if (last != null)
            {
                Assert.IsFalse((bool)Get("radioReply"));
                Advance();
                Assert.AreEqual(last, Get("radioId"));
            }
            Assert.AreEqual(id, Get("radioCall"));
            Assert.IsTrue((bool)Get("radioReply"));
            Assert.AreEqual(id == "A21" ? 1 : 0, ((ICollection)Get("reactions")).Count);
            Advance();
            Assert.IsNull(Get("radioCall"));
            Assert.IsNull(Get("radioId"));
        }

        [TestCase(1, 0)]
        [TestCase(1, 5)]
        [TestCase(2, 1)]
        public void ReadyShipsAndLaterPilotsDontGetPreflight(int clone, int total)
        {
            Load(0,3);
            Sim.S.runs = 0;
            Sim.M.clone = clone;
            Sim.M.totalRuns = total;
            hud.flow = 2;
            Call("TickReturn");
            Assert.IsNull(Get("radioId"));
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

        [TestCase(false)]
        [TestCase(true)]
        public void SavedArticlesFollowTheCurrentLanguageWithoutEditingTheSave(bool savedInEnglish)
        {
            Loc.SetLang(savedInEnglish);
            var samples = new List<NewsItem>();
            foreach (var story in SweepSim.Stories)
                samples.Add(new NewsItem { id=story.id, head=story.head, body=story.body });
            for (int z=0;z<SweepSim.OrbitOrder.Length;z++)
            {
                string name=SweepSim.Orbits[SweepSim.OrbitOrder[z]].name;
                samples.Add(new NewsItem {id="rec",head=name+(savedInEnglish?" · Broadcast log":" · 방송 기록"),body=SweepSim.ArrivalStory(z)});
                samples.Add(new NewsItem {id="rec",head=name+Loc.T(" 궤도 방송 시작"),body=SweepSim.ArrivalStory(z)});
                if(z+1<SweepSim.OrbitOrder.Length)
                    samples.Add(new NewsItem {id="rec",head=SweepSim.GateNames[z]+Loc.T(" 붕괴 — 민간 청소선이 해냈다"),body=SweepSim.ArrivalStory(z)});
            }
            samples.Add(new NewsItem {id="rec",head=Loc.T("민간 청소선, 잔해 ")+"200"+Loc.T("개 연쇄 파괴"),body=Loc.T("폭발이 폭발을 불렀다. 궤도일보 관측팀은 「케슬러 연쇄를 일부러 일으킨 첫 사례」라고 적었다.")});
            samples.Add(new NewsItem {id="rec",head=Loc.T("중력 폭탄 하나에 잔해 ")+"83"+Loc.T("개 — 제조사 「그렇게 쓰라고 만든 게 아닌데」"),body="83"});
            samples.Add(new NewsItem {id="rec",head=Loc.T("잔해 ")+"122"+Loc.T("개를 한 점에 — 「작은 블랙홀을 봤다」"),body=Loc.T("지상 관측소에서도 한 점으로 빨려 드는 빛이 보였다고 한다.")});
            var originals=samples.Select(item=>JsonUtility.ToJson(item)).ToArray();
            foreach(bool en in new[]{!savedInEnglish,savedInEnglish})
            {
                Loc.SetLang(en);
                for (int i=0;i<samples.Count;i++)
                {
                    var article=SweepSim.NewsCopy(samples[i]);
                    foreach(var line in new[]{article.head,article.body})
                    {
                        Assert.IsNotEmpty(line);
                        Assert.AreEqual(!en,line.Any(c=>c>='가'&&c<='힣'),line);
                    }
                    Assert.AreEqual(originals[i],JsonUtility.ToJson(samples[i]));
                }
                var reports=samples.Select(SweepSim.NewsCopy).ToList();
                if (en)
                {
                    Assert.IsTrue(reports.Any(r=>r.head=="Live from the Moon"));
                    Assert.IsTrue(reports.Any(r=>r.head=="Live from Mars"));
                    Assert.IsTrue(reports.Any(r=>r.body.Contains("The way to the Moon is open.")));
                }
                foreach (string count in new[]{"200","83","122"})
                    Assert.IsTrue(reports.Any(r=>r.head.Contains(count)),count);
            }
        }

        [TestCase("s5","A single line blacked out in the Kessler minutes","한 줄만","redacted")]
        [TestCase("s6","Notice · cast number inquiries suspended","번호","numbers")]
        public void SwitchingLanguageNeverRevealsACensoredHeadline(string id,string oldTitle,string korean,string englishTitle)
        {
            var item=new NewsItem{id=id,head=oldTitle,body=""};
            Loc.SetLang(false);
            Assert.That(SweepSim.NewsCopy(item).head,Does.Contain(korean));
            Loc.SetLang(true);
            Assert.That(SweepSim.NewsCopy(item).head,Does.Contain(englishTitle));
            Assert.AreEqual(oldTitle,item.head);
        }
    }
}
