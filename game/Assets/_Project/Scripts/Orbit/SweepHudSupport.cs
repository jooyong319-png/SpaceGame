using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        // A live reading of the chain bonus already credited by Break. No money or
        // gameplay RNG changes hands in the broadcast. Its clock stops with the run.
        int supportTier, supportSeen, supportBeat, supportWave;
        int supportFinalChain;
        double nextSmallTip;
        double supportAt, supportQuietUntil, supportEncoreAt, supportAmount, supportFrom, supportUntil;
        bool supportPledged, supportRecord, victorySupport, supportFollowing;
        Remark supportLead;
        const double FloodLength = 4.4;
        double SupportIntroLength => supportTier >= 4 ? FloodLength : supportTier == 3 ? 3.2 : 2.4;
        bool SupportLive => supportTier >= 2 && !sim.R.over && ChatMode == ChatFull &&
            (supportFollowing || sim.R.t < supportUntil);
        bool SupportIntro => SupportLive && sim.R.t - supportAt < SupportIntroLength;
        bool FullAudience => ChatMode == ChatFull && sim.M.totalRuns > 0 && !sim.R.over;

        void ClearSupport()
        {
            supportTier = supportSeen = supportBeat = supportWave = supportFinalChain = 0;
            nextSmallTip = 0;
            supportAt = supportQuietUntil = supportEncoreAt = supportAmount = supportFrom = supportUntil = 0;
            supportPledged = supportRecord = victorySupport = supportFollowing = false;
            applauseAt = 0;
        }

        // First viewer on each card. The same person who bet on 200 always pays up.
        Remark SupportHead(int level)
        {
            if (level == 5) return new Remark(Viewer.Beam, "500까지 갈 줄은 몰랐지 ㅋㅋ", "Didn't expect 500!");
            if (level == 6) return new Remark(Viewer.Night, "채팅창 터져요 잠깐만", "Chat's melting down!");
            if (level == 7) return new Remark(Viewer.Chain, "네 자리 찍는 거 처음 봐", "Four digits?! A first for me");
            if (level == 8) return new Remark(Viewer.Orbit, "나 이거 생방으로 봤다", "I was here. LIVE.");
            if (level == 2)
                return sim.S.runs % 2 == 0
                    ? new Remark(Viewer.Night, "야근 수당 좀 보탭니다", "Have some of my overtime pay")
                    : new Remark(Viewer.Dad, "애 깼는데 같이 보는 중", "Baby’s up. We’re both watching");
            if (level == 3)
                return supportWave % 2 == 0
                    ? new Remark(Viewer.Scrap, "아직도 안 끊겼어?", "Still going?!")
                    : new Remark(Viewer.Satellite, "저 위성도 가는 거야?", "There goes my satellite");
            if (supportPledged)
                return supportWave % 2 == 0
                    ? new Remark(Viewer.Chain, "진짜 하네 ㅋㅋ 약속은 지킨다", "Okay, you got me. I pay up!")
                    : new Remark(Viewer.Beam, "졌다 ㅋㅋ 여기요", "I lose! Here you go");
            return new Remark(Viewer.Orbit, "방금 지상에서도 보였어요", "We saw that from Earth!");
        }

        void StartSupport(int level, double now, bool victory = false)
        {
            victorySupport = victory;
            supportFrom = SupportLive && supportFinalChain == 0 ? supportAmount : 0;
            supportFinalChain = 0;
            // The route payout already has its own popup. Count viewers on a victory.
            supportAmount = victory ? 0 : sim.R.chainBank;
            supportTier = level;
            supportAt = now;
            supportUntil = now + SupportIntroLength;
            supportFollowing = !victory;
            supportQuietUntil = now + (level >= 4 ? 17 : 12);
            supportBeat = 0;
            supportLead = victory ? VictoryHead() : SupportHead(level);
            if (level >= 4)
            {
                supportWave++;
                supportEncoreAt = now + 13;
                supportPledged = false;
            }
            float t = Time.unscaledTime;
            chatNext = t + 5;
            chatBurstUntil = t + (float)(supportUntil - now) + .45f;
            if (victory)
            {
                OrbitSfx.PlayPitch("stream_tip", .81f, 1f);
                return;
            }
            if (level == 3)
            {
                Viewer bettor = supportWave % 2 == 0 ? Viewer.Chain : Viewer.Beam;
                Say(supportPledged ? new Remark(bettor,"아까 그 내기 아직 유효함","That bet still stands") :
                    supportWave % 2 == 0
                    ? new Remark(Viewer.Chain, "이번 판에 200 가면 내가 쏜다", "Hit 200 this run and I’ll tip")
                    : new Remark(Viewer.Beam, "200 또 가면 나도 쏜다", "Another 200? I’ll tip too"), force:true);
                supportPledged = true;
            }
            else if (level == 4)
                Say(new Remark(Viewer.Scrap, "와 200 뚫었다!!", "THAT’S 200!!"), force:true);
            else if (level >= 5)
                Say(level switch {
                    5 => new Remark(Viewer.Scrap,"500연쇄에 이만큼 쏜다고?","All those tips for 500?!"),
                    6 => new Remark(Viewer.Dust,"750 ㅋㅋ 화면 무지개 됨","750! Look at those colors"),
                    7 => new Remark(Viewer.Night,"1000 찍었다!!!","WE HIT 1000!!!"),
                    _ => new Remark(Viewer.Satellite,"1500연쇄 이건 저장해야 돼","1500! Somebody clip that!")
                }, force:true);
            else
                Say(new Remark(Viewer.Orbit,"30연쇄에 벌써 후원이 ㅋㅋ","Tips already at 30 lol"));
        }

        // ChainPay contains the final tally, including the last hit. The bank is
        // already cleared by the time it reaches the HUD. Never credit it again.
        internal bool ShowChainTip(int chain, double amount)
        {
            if (!FullAudience || sim.R.launchGate != null || BossArrivalActive || chain < 5 || amount < 1)
                return false;
            double now = sim.R.t;
            if (SupportLive && supportFinalChain == 0)
            {
                supportFollowing = false;
                supportFinalChain = chain;
                supportAmount = amount;
                supportUntil = System.Math.Max(supportUntil, now + 1.5);
                return true;
            }

            // Short chains can end every couple of seconds. Leave room for viewers
            // to talk and let the small HUD meter handle the extras.
            if (chain < 30 && now < nextSmallTip) return false;
            nextSmallTip = now + 6;
            string value = KNum.Fmt(amount);
            bool single = chain < 30;
            var sender = (Viewer)((chain + sim.S.runs) % ChatNicks.Length);
            PublishChat(new ChatLine {
                supporter = true, tipReceipt = true,
                who = single ? ViewerName(sender) : UiText("후원 합계", "Tip total"),
                text = single ? UiText($"{chain}연쇄 후원 +{value}", $"{chain} chain tip +{value}")
                    : UiText($"{value} · 최고 {chain}연쇄", $"{value} · Best ×{chain}")
            });
            return true;
        }

        Remark VictoryHead()
        {
            var r = sim.R;
            if (sim.M.endless)
                return new Remark(Viewer.Night, UiText($"{sim.M.depth}층 돌파! 아직 안 잔다", $"Floor {sim.M.depth}! Still awake"));
            if (sim.M.cleanReady)
                return new Remark(Viewer.Night,"첫날부터 쭉 보고 있었어요","Been here since day one.");
            if (r.max>0 && r.fuel <= r.max*.01)
                return new Remark(Viewer.Night,"와 연료 한 방울로 해냈다","On the last drop of fuel!");
            if (sim.S.gateRuns == 1)
                return new Remark(Viewer.Night,"마지막 기회라 숨 참고 봤다","Last try. I held my breath!");
            if (sim.BossRank == 0)
                return new Remark(Viewer.Night,"우리 집 위로 지나가던 건데!","That flew over my house!");
            return sim.BossRank % 2 == 0
                ? new Remark(Viewer.Night,"깨는 거 보고 퇴근합니다","That’s my cue to clock out")
                : new Remark(Viewer.Night,"야근하다가 소리 질렀다 ㅋㅋ","Just yelled at work lol");
        }

        Remark VictoryReply(int step) => step switch
        {
            0 => new Remark(Viewer.Chain,"막타 클립 땄다","Clipped that last hit!"),
            1 => new Remark(Viewer.Scrap,"오늘 수리비는 내가 낼게","Repairs are on me"),
            2 => new Remark(Viewer.Satellite,"터지는 거 여기서도 보임","I saw that from here!"),
            3 => new Remark(Viewer.Dad,"애 깰까 봐 소리 없이 만세","Silent cheers. Baby’s asleep"),
            4 => new Remark(Viewer.Tidy,"저 파편도 우리 거죠?","Do we keep the pieces?"),
            _ => sim.M.cleanReady
                ? new Remark(Viewer.Skeptic,"이제 진짜 끝인가?","Is that really it?")
                : new Remark(Viewer.Saturn,"딱 한 판만 더 보고 잔다","Okay, one more run")
        };

        // Stagger the replies, but never queue a second wave over the first one.
        static readonly double[] FloodBeats = { 2 * ChainBeat, .68, 1.08, 1.52, 2.10, 2.82 };
        Remark SupportReply(int step)
        {
            // Keep the same audience across consecutive milestones.
            if (supportTier == 5) return step switch {
                0 => new Remark(Viewer.Night,"500에 맞춰서 쐈다","Timed mine for 500"),
                1 => new Remark(Viewer.Dust,"하트 더 줘요","More hearts!"),
                2 => new Remark(Viewer.Dad,"우리 애도 하트 누름","The kid tapped one too"),
                _ => OrdinaryReply(step)
            };
            if (supportTier == 6) return step switch {
                0 => new Remark(Viewer.Chain,"야 천 개 가겠다","We might hit a thousand"),
                1 => new Remark(Viewer.Satellite,"내 채팅 어디 갔어","Where'd my message go?"),
                2 => new Remark(Viewer.Tidy,"여기서 끊기면 안 돼","Keep it going!"),
                3 => new Remark(Viewer.Dad,"온 가족이 보는 중","Whole family's watching"),
                4 => new Remark(Viewer.Night,"퇴근은 글렀네 ㅋㅋ","Still at work lol"),
                _ => new Remark(Viewer.Scrap,"손에 땀난다","My palms are sweating")
            };
            if (supportTier == 7) return step switch {
                0 => new Remark(Viewer.Scrap,"와 네 자리","Four digits!"),
                1 => new Remark(Viewer.Satellite,"방금 그 소리 또 듣고 싶다","Play that chime again!"),
                2 => new Remark(Viewer.Tidy,"기념으로 나도 한 장","One for the scrapbook"),
                3 => new Remark(Viewer.Skeptic,"아직도 부술 게 있어?","There's still stuff left?!"),
                4 => new Remark(Viewer.Dust,"저기 또 온다","Here comes more"),
                _ => new Remark(Viewer.Orbit,"카운터 계속 올라감 ㅋㅋ","Still counting lol")
            };
            if (supportTier == 8) return step switch {
                0 => new Remark(Viewer.Chain,"200에 내기 걸던 게 엊그젠데","I used to bet on 200"),
                1 => new Remark(Viewer.Night,"녹화 중이죠?","You're recording, right?"),
                2 => new Remark(Viewer.Scrap,"왕관 떴다 ㅋㅋ","THERE'S THE CROWN"),
                3 => new Remark(Viewer.Beam,"이건 다시 봐야지","Saving that replay"),
                4 => new Remark(Viewer.Dad,"애랑 같이 소리 질렀어요","We both screamed!"),
                _ => new Remark(Viewer.Skeptic,"인정. 전설이다","Okay. That's legendary.")
            };
            return OrdinaryReply(step);
        }

        static Remark OrdinaryReply(int step) => step switch
        {
            0 => new Remark(Viewer.Night, "퇴근 못 하겠네", "So much for clocking out"),
            1 => new Remark(Viewer.Satellite, "나도 얹는다", "Count me in!"),
            2 => new Remark(Viewer.Dust, "내 고철값도 받아요", "Have my scrap money too"),
            3 => new Remark(Viewer.Saturn, "토성 주민 일동", "Love from Saturn"),
            4 => new Remark(Viewer.Dad, "애가 박수 쳐요 ㅋㅋ", "The baby’s clapping lol"),
            _ => new Remark(Viewer.Skeptic, "수수료는 누가 내냐", "Who pays the fees?")
        };

        void SupportTick()
        {
            var r = sim.R;
            if (!FullAudience || r.launchGate != null || BossArrivalActive)
            {
                supportTier = 0;
                supportSeen = r.tier;
                supportPledged = supportFollowing = false;
                return;
            }
            double now = r.t;
            // The displayed counter can reset before its money is settled.
            // Release the old card once, without stretching the fireworks timer.
            if (supportFollowing && r.tier < supportTier)
            {
                supportFollowing = false;
                supportUntil = System.Math.Max(supportUntil,now + .55);
            }
            // The pledge is for this sortie. A black hole can reset the combo while
            // the viewer is still watching, so only a successful 200 spends it.
            if (r.tier > supportSeen)
            {
                bool play = r.tier switch
                {
                    >= 5 => r.tier > supportTier || now >= supportUntil,
                    4 => now >= supportEncoreAt,
                    3 => now >= supportEncoreAt && (supportTier == 2 || now >= supportQuietUntil),
                    2 => now >= supportQuietUntil,
                    _ => false
                };
                if (play)
                    StartSupport(r.tier, now);
                else if (r.tier == 4 && !SupportLive)
                    Say(new Remark(Viewer.Scrap, "또 200이야? ㅋㅋ", "Another 200 already?!"));
                else if (r.tier == 1 && now >= supportQuietUntil)
                {
                    Say(new Remark(Viewer.Chain, "열 개째! 안 끊긴다", "Ten! Keep it going"));
                    chatBurstUntil = Time.unscaledTime + 1.8f;
                }
            }
            supportSeen = r.tier;
            if (!SupportLive) return;
            double age = now - supportAt;
            if (supportFinalChain == 0)
                supportAmount = System.Math.Max(supportAmount, r.chainBank);
            if (!SupportIntro) return;
            if (supportTier == 3 && supportPledged && supportBeat < 2 && age >= (supportBeat == 0 ? .76 : 1.62))
            {
                SendTip(supportBeat++ == 0
                    ? new Remark(Viewer.Night, "캡처했다 ㅋㅋ", "Screenshotted lol")
                    : new Remark(Viewer.Dust, "난 미리 걸어 둠", "Here’s mine up front"));
            }
            if (supportTier >= 4) FloodTick();
        }

        void FloodTick()
        {
            if (!SupportLive || supportBeat >= FloodBeats.Length || sim.R.t-supportAt < FloodBeats[supportBeat]) return;
            int step = supportBeat++;
            SendTip(victorySupport ? VictoryReply(step) : SupportReply(step));
        }

        void SendTip(Remark note)
        {
            HeartLine(note);
            if (SupportFireworksOn)
                OrbitSfx.PlayPitch("stream_shell", supportBeat==6?.88f:.52f, supportBeat==6?.85f:1+.05f*supportBeat);
            // The first shell already has the last note of the chain fanfare.
            if (!victorySupport && supportTier == 4 && supportBeat == 1) return;
            if (supportTier >= 5 && sim.R.t - supportAt < ChainFanfare.For(supportTier).length) return;
            OrbitSfx.PlayPitch("stream_tip",.56f, supportBeat switch {
                1 => 1.125f, 2 => 1.25f, 3 => 1.5f, 4 => 1.67f, 5 => 1.875f, _ => 2f });
        }

        void HeartLine(Remark note) =>
            PublishChat(new ChatLine { who = note.Name, text = note.text, color = note.Color, supporter = true });

        // Other highlights get a single, non-monetary heart in the chat only.
        double applauseAt;
        void Applause(Remark note)
        {
            if (!FullAudience || SupportIntro || sim.R.t < applauseAt) return;
            applauseAt = sim.R.t + 9;
            HeartLine(note);
            chatBurstUntil = Time.unscaledTime + 2.3f;
        }

        internal void CheerAwakening(bool nova)
        {
            if (sim.R.launchGate != null) return;
            Applause(nova ? new Remark(Viewer.Dust, "ㅋㅋㅋ 내 화면 어디 감", "Where’d my screen go lol")
                : new Remark(Viewer.Skeptic, "청소하랬더니 우주를 접네", "You folded space to clean up?!"));
        }

        void CelebrateClear()
        {
            if (sim.M.endless && sim.M.depth > 0 && sim.M.depth % 100 == 0)
                Applause(new Remark(Viewer.Orbit, UiText($"{sim.M.depth}층 뚫었다!!", $"Floor {sim.M.depth} cleared!!")));
            else if (sim.R.max > 0 && sim.R.fuel <= sim.R.max * .01)
                Applause(new Remark(Viewer.Night,"연료 봐 ㅋㅋ 진짜 살았다","Look at the fuel! We made it!"));
        }
    }
}
