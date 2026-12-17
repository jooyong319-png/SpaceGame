using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        int episode = -1, episodeCue;
        float episodeAt;
        SweepMeta episodeOwner;
        bool EpisodePlaying => episode >= 0 && sim != null && sim.M == episodeOwner && !sim.M.won;
        // Numbering follows OrbitOrder (the belt is fourth). Each cut owns its audio,
        // subtitle and visual reveal time, including when chat and motion are disabled.
        const float EarthDesk=2.18f, RecordStart=3.18f, DustLift=1.88f, LogoFound=3.32f;
        const float PlateFound=1.62f, SerialRead=2.95f, LaunchMatch=4.38f;
        const float TapeSlot=1.97f, TapePlays=3.55f, EarlierShip=4.56f;
        const float CallIn=2.03f, FirstContact=3.88f, SignalCut=6.04f;
        const float CargoHold=2.06f, CargoOpens=3.22f, Consignee=4.8f;
        const float SecondDock=2.02f, ThirdDock=3.93f, DockHistory=5.28f;
        const float UndoEdit=1.9f, CrashContact=3.4f, NextPod=4.6f, CutProof=5.87f;
        const float GateApproved=2.21f, Dispatch=3.11f, DebrisRelease=3.94f, RatingSpike=5.42f;
        const float TapeErased=1.64f, BackupOne=2.83f, AllCopies=4.96f, SavedVoice=5.96f;
        const float VaultDoors=1.73f, LastSeat=3.68f, NextShift=5.68f;

        float EpisodeDuration => episode switch
        {
            0 => 5.95f, 1 => 6.82f, 2 => 7.62f, 3 => 7.92f, 4 => 8.27f, 5 => 7.94f,
            6 => 8.12f, 7 => SeoDuration, 8 => 8.69f, 9 => 8.54f, 10 => 8.72f, _ => 9.12f
        };

        internal float BroadcastLevel => EpisodePlaying ? EpisodeMix(Time.unscaledTime-episodeAt) :
            FirstAccident && castPhase <= 3 ? .18f : sim.M.awaitingSignOff ? .35f : 1f;

        float EpisodeMix(float t) => episode switch
        {
            0 => .72f,
            4 => t < CallIn ? .4f : t < SignalCut ? .08f : 0,
            7 => SeoMusic(t),
            8 => t < CrashContact ? .26f : t < NextPod ? 0 : .16f,
            10 => t < TapeErased ? .32f : t < BackupOne ? 0 : .5f,
            11 => t < LastSeat ? .26f : .1f,
            _ => .44f
        };

        // The save that records the victory also holds this cut until it is watched or skipped.
        bool TickEpisode()
        {
            if (EpisodePlaying) return true;
            if (lobby || !sim.R.over || sim.S.dead || sim.M.won || CastOn || settingsOpen || wipeAsk || newsOpen) return false;
            int rank = sim.M.pendingEpisode-1;
            if (rank < 0 || rank >= SweepSim.OrbitOrder.Length) return false;
            episode = rank;
            episodeOwner = sim.M;
            episodeAt = Time.unscaledTime;
            episodeCue = 0;
            PauseStory(episodeAt);
            if (episode == 4) OrbitSfx.PlayPitch("lock",.48f,.82f);
            else OrbitSfx.PlayPitch(episode == 0 ? "buy" : "pick",.46f,episode == 0 ? .97f : .74f);
            return true;
        }

        void FinishEpisode()
        {
            if (!EpisodePlaying) return;
            string flag = "broadcast:gate:"+episode;
            if (!sim.M.flags.Contains(flag)) sim.M.flags.Add(flag);
            // The first contact is now part of the main story even with viewer chat disabled.
            if (episode == 4 && !sim.M.flags.Contains("chat:intrusion:4")) sim.M.flags.Add("chat:intrusion:4");
            sim.M.pendingEpisode = 0;
            episode = -1; episodeOwner = null;
            resultAt = Time.unscaledTime;
            resultBeat = -1;
            game.Save();
        }

        void EpisodeSound(float age)
        {
            void Cue(int beat,float at,string id,float gain,float pitch)
            {
                if (episodeCue >= beat || age < at) return;
                episodeCue = beat;
                if (age-at < .32f) OrbitSfx.PlayPitch(id,gain,pitch);
            }
            switch (episode)
            {
                case 0:
                    Cue(1,.54f,"launch",.36f,1.18f);
                    Cue(2,EarthDesk,"tick",.46f,.94f);
                    Cue(3,RecordStart,"pick",.42f,1.1f);
                    break;
                case 1:
                    Cue(1,.67f,"clank",.4f,.76f);
                    Cue(2,DustLift,"whoosh",.42f,.64f);
                    Cue(3,LogoFound,"talk",.46f,.8f);
                    break;
                case 2:
                    Cue(1,PlateFound,"clank",.4f,1.15f);
                    Cue(2,SerialRead,"pick",.35f,.8f);
                    Cue(3,LaunchMatch,"clank",.52f,.7f);
                    break;
                case 3:
                    Cue(1,.85f,"grab",.4f,.93f);
                    Cue(2,TapeSlot,"clank",.43f,.96f);
                    Cue(3,TapePlays,"boss_static",.36f,.78f);
                    Cue(4,EarlierShip,"talk",.34f,.74f);
                    break;
                case 4:
                    Cue(1,CallIn,"boss_static",.43f,.79f);
                    Cue(2,CallIn+.46f,"talk",.4f,.7f);
                    Cue(3,FirstContact,"talk",.52f,.58f);
                    Cue(4,SignalCut,"boss_static",.44f,.76f);
                    break;
                case 5:
                    Cue(1,.57f,"whoosh",.32f,.6f);
                    Cue(2,CargoHold,"clank",.38f,.72f);
                    Cue(3,CargoOpens,"lock",.46f,.88f);
                    Cue(4,Consignee,"pick",.38f,.74f);
                    break;
                case 6:
                    Cue(1,.55f,"clank",.4f,.91f);
                    Cue(2,SecondDock,"clank",.4f,.91f);
                    Cue(3,ThirdDock,"clank",.4f,.91f);
                    Cue(4,DockHistory,"talk",.4f,.8f);
                    break;
                case 7:
                    Cue(1,SeoFirstLine,"talk",.42f,1.04f);
                    Cue(2,SeoCut,"boss_static",.48f,.78f);
                    Cue(3,SeoTape,"lock",.32f,1.3f);
                    Cue(4,SeoPilotLine,"talk",.35f,1.04f);
                    Cue(5,SeoLive,"clank",.34f,.7f);
                    Cue(6,SeoReply,"talk",.42f,1.04f);
                    if (ChatMode == ChatFull) Cue(7,SeoQuestion,"pick",.22f,.82f);
                    Cue(8,SeoLastLine,"talk",.26f,.9f);
                    break;
                case 8:
                    Cue(1,UndoEdit,"boss_static",.43f,.79f);
                    Cue(2,CrashContact,"collide",.5f,.88f);
                    Cue(3,NextPod,"pick",.32f,.68f);
                    Cue(4,CutProof,"tick",.42f,.7f);
                    break;
                case 9:
                    Cue(1,GateApproved,"clank",.52f,.77f);
                    Cue(2,Dispatch,"boss_static",.24f,1);
                    Cue(3,DebrisRelease,"whoosh",.43f,.74f);
                    Cue(4,RatingSpike,"coin",.33f,.9f);
                    break;
                case 10:
                    Cue(1,TapeErased,"boss_static",.4f,.74f);
                    Cue(2,BackupOne,"pick",.32f,.76f);
                    Cue(3,BackupOne+1.25f,"pick",.32f,.95f);
                    Cue(4,AllCopies,"pick",.32f,1.14f);
                    Cue(5,SavedVoice,"talk",.52f,.58f);
                    break;
                case 11:
                    Cue(1,VaultDoors,"lock",.45f,.76f);
                    for (int i=0;i<StandbyPods;i++) Cue(i+2,VaultDoors+.45f+.22f*i,"tick",.46f,.85f+.08f*i);
                    Cue(StandbyPods+2,LastSeat,"talk",.48f,.58f);
                    Cue(StandbyPods+3,NextShift,"heart",.39f,.8f);
                    break;
            }
        }

        void DrawEpisode()
        {
            var e = Event.current;
            float age = Time.unscaledTime-episodeAt;
            if (age >= .28f && (e.type == EventType.MouseDown && e.button == 0 ||
                e.type == EventType.KeyDown && !e.alt && (e.keyCode == KeyCode.Space || e.keyCode == KeyCode.Return || e.keyCode == KeyCode.Escape)))
            {
                e.Use();
                FinishEpisode();
                return;
            }
            if (e.type != EventType.Repaint) return;
            if (age >= EpisodeDuration) { CastFill(AirDark); FinishEpisode(); return; }
            EpisodeSound(age);
            float cx = Mathf.Round(vw*.5f);
            CastFill(AirDark);
            AirBadge(1);
            ReportText(new Rect(184,20,374,22),ReachedOrbit(episode)+"   /   "+
                UiText("관문 격파","Gate cleared"),14,"aec6d8");
            ReportText(new Rect(vw-278,20,248,22),episode == 0 ? "ON AIR" : episode == 4 ? "SIGNAL  //  00" :
                "KSL    /    "+(episode+1).ToString("00")+"    "+UiText("회수 영상","RECOVERED"),13,
                episode==4 ? "ff8679" : "83e4d2",cost);
            var viewport = new Rect(cx-458,63,916,322);
            CastBox(viewport,new Color(.015f,.036f,.068f));
            GUI.BeginGroup(viewport);
            try
            {
                EpisodeStars(reduceMotion ? 0 : age);
                EpisodeScene(episode,age);
            }
            finally { GUI.EndGroup(); }
            Frame(viewport,new Color(.19f,.31f,.38f),1);
            Brackets(viewport,episode == 4 ? SweepGame.Red : CloneTeal,14,2);
            EpisodeCaption(age,out var titleLine,out var clue,out var lineAt);
            float a = Mathf.SmoothStep(0,1,(age-.24f)/.28f);
            GUI.color = new Color(1,1,1,a);
            ReportText(new Rect(cx-445,411,890,45),"<b>"+titleLine+"</b>",28,"ffda88",center);
            GUI.color = new Color(1,1,1,Mathf.SmoothStep(0,1,(age-lineAt)/.28f));
            ReportText(new Rect(cx-461,464,922,36),clue,19,"d8ebf8",center);
            GUI.color = Color.white;
            CastBox(new Rect(cx-170,530,340,2),new Color(.1f,.19f,.25f));
            CastBox(new Rect(cx-170,530,Mathf.Round(340*age/EpisodeDuration),2),CloneTeal);
            if (age > .28f) SkipHint();
            FadeBroadcast(Mathf.Max(1-Mathf.SmoothStep(0,1,age/.28f),Mathf.SmoothStep(0,1,(age-EpisodeDuration+.35f)/.35f)));
        }

        // Captions remain a complete story when the viewer feed is hidden.
        void EpisodeCaption(float age,out string title,out string text,out float at)
        {
            switch (episode)
            {
                case 0:
                    if (age < RecordStart)
                    {
                        at = .35f;
                        title = UiText("첫 관문 돌파!","First gate cleared!");
                        text = UiText("달이 보인다. 방송은 계속된다.","The Moon is in sight. We’re still on air.");
                    }
                    else
                    {
                        at = RecordStart;
                        title = UiText("첫 방송을 보던 밤","The night of the first broadcast");
                        text = UiText("야간근무가 첫 방송을 녹화하기 시작했다.","NightShift started recording our first broadcast.");
                    }
                    break;
                case 1:
                    if (age < LogoFound)
                    {
                        at = .43f;
                        title = UiText("달 착륙선","The lunar lander");
                        text = UiText("먼지 밑에 뭔가 새겨져 있다.","There’s a mark under the dust.");
                    }
                    else
                    {
                        at = LogoFound;
                        title = UiText("윤 대리","Yoon");
                        text = UiText("잠깐. 저거 우리 방송국 로고잖아.","Wait. That’s our station’s logo.");
                    }
                    break;
                case 2:
                    if (age < SerialRead)
                    {
                        at = .43f;
                        title = UiText("화성 시추기","The Mars drill");
                        text = UiText("부서진 시추기에서 명판 하나를 떼어 냈다.","A metal plate came loose from the wreck.");
                    }
                    else if (age < LaunchMatch)
                    {
                        at = SerialRead;
                        title = UiText("KSL-0001","KSL-0001");
                        text = UiText("발사 기록을 조회한다.","Searching the launch archive.");
                    }
                    else
                    {
                        at = LaunchMatch;
                        title = UiText("맨 처음 쏘아 올린 것","The first launch");
                        text = UiText("시추기 번호가 케슬러의 첫 발사 기록과 일치한다.","The serial matches Kessler’s very first launch.");
                    }
                    break;
                case 3:
                    if (age < TapeSlot+.35f)
                    {
                        at = .48f;
                        title = UiText("소행성대 채굴기","The asteroid miner");
                        text = UiText("바위 틈에 녹화 테이프가 끼어 있다.","A tape is wedged in the rock.");
                    }
                    else if (age < EarlierShip)
                    {
                        at = TapeSlot+.35f;
                        title = UiText("지워진 방송","An erased broadcast");
                        text = UiText("재생 버튼을 눌렀다.","I pressed play.");
                    }
                    else
                    {
                        at = EarlierShip;
                        title = UiText("저건 내 배인데","That’s my ship");
                        text = UiText("내가 방송을 시작하기도 전에 누군가 이 배를 몰았다.","Someone flew this ship before my first broadcast.");
                    }
                    break;
                case 4:
                    if (age < CallIn)
                    {
                        at = .4f;
                        title = UiText("겹쳐지는 항로","Overlapping routes");
                        text = UiText("누군가 나보다 먼저 이 길을 지나갔다.","Someone flew this route before me.");
                    }
                    else if (age < FirstContact)
                    {
                        at = CallIn+.44f;
                        title = UiText("시청자 한 명","One viewer left");
                        text = ChatMode == ChatFull
                            ? UiText("채팅창에 이름 대신 번호 하나가 떴다.","A number appeared where a name should be.")
                            : UiText("“보고 있지?”   —   #0","“Still watching?”   —   #0");
                    }
                    else if (age < SignalCut)
                    {
                        at = FirstContact;
                        title = UiText("먼저 떠난 청소부","The sweeper before me");
                        text = ChatMode == ChatFull
                            ? UiText("그 사람도 이 조종석에 앉아 있었다.","They sat in this very seat.")
                            : UiText("“나도 청소부였어.”   —   #0","“I was a sweeper too.”   —   #0");
                    }
                    else
                    {
                        at = SignalCut;
                        title = UiText("끊긴 신호","Signal lost");
                        text = UiText("답을 쓰기도 전에 방송국이 #0을 내보냈다.","The station kicked #0 before I could reply.");
                    }
                    break;
                case 5:
                    if (age < CargoHold+.22f)
                    {
                        at = .45f;
                        title = UiText("토성의 고리","Saturn’s rings");
                        text = UiText("얼음 사이로 화물선 한 척이 지나간다.","A freighter slips between the ice floes.");
                    }
                    else if (age < Consignee)
                    {
                        at = CargoHold+.22f;
                        title = UiText("미신고 화물","Unlisted cargo");
                        text = UiText("화물칸 안쪽에서 규칙적인 신호가 잡힌다.","There’s a steady pulse inside the hold.");
                    }
                    else
                    {
                        at = Consignee;
                        title = UiText("수취인   케슬러 방송부","Consigned to Kessler Broadcasting");
                        text = UiText("화물칸을 가득 채운 건 내가 깨어났던 것과 똑같은 캡슐이다.","The hold is full of pods just like the one I woke up in.");
                    }
                    break;
                case 6:
                    if (age < SecondDock+.18f)
                    {
                        at = .42f;
                        title = UiText("천왕성 입항 기록","Uranus docking log");
                        text = UiText("왼쪽 날개에 덧댄 철판까지 내 배와 똑같다.","Even the patch on the left wing matches my ship.");
                    }
                    else if (age < DockHistory)
                    {
                        at = SecondDock+.18f;
                        title = UiText("같은 배가 다시 들어왔다","The same ship docked again");
                        text = UiText("탑승 기록을 한 번 더 돌려 봤다.","I ran the crew log again.");
                    }
                    else
                    {
                        at = DockHistory;
                        title = UiText("배는 한 척인데","One ship");
                        text = UiText("돌아올 때마다 청소부의 번호가 바뀌었다.","Each time it returned, the sweeper had a different number.");
                    }
                    break;
                case 7:
                    SeoDialogue(age,out title,out text,out at);
                    return;
                case 8:
                    if (age < UndoEdit+.14f)
                    {
                        at = .45f;
                        title = UiText("카이퍼 벨트에서 건진 원본","The unedited recording");
                        text = UiText("다시보기에는 없던 몇 초가 남아 있다.","A few seconds are missing from the replay.");
                    }
                    else if (age < CrashContact+.22f)
                    {
                        at = UndoEdit+.14f;
                        title = UiText("삭제 구간 재생","Playing the missing frames");
                        text = UiText("관문이 조종석을 향해 다가온다.","The gate is coming straight at the cockpit.");
                    }
                    else if (age < CutProof)
                    {
                        at = CrashContact+.22f;
                        title = age < NextPod ? UiText("송출 중단","Off air") : UiText("송출 재개","Back on air");
                        text = UiText("화면이 다시 켜졌을 때…","When the feed came back…");
                    }
                    else
                    {
                        at = CutProof;
                        title = UiText("그들이 잘라낸 순간","What they cut");
                        text = UiText("방송국은 충돌 장면을 잘라내고, 다음 청소부를 내보냈다.","The station cut the crash and put the next sweeper on air.");
                    }
                    break;
                case 9:
                    if (age < GateApproved)
                    {
                        at = .4f;
                        title = UiText("케슬러 편성실","Kessler control room");
                        text = UiText("시청률이 떨어지자 편성실로 지시가 내려왔다.","Ratings fell. An order came in.");
                    }
                    else if (age < RatingSpike)
                    {
                        at = GateApproved;
                        title = UiText("추가 관문 배치 승인","New gate approved");
                        text = UiText("“청소할 게 부족하잖아.”","“Give them something to clean.”");
                    }
                    else
                    {
                        at = RatingSpike;
                        title = UiText("시청률은 다시 올랐다","Ratings went back up");
                        text = UiText("케슬러가 잔해를 뿌리고, 우리가 치우는 모습을 생중계했다.","Kessler scattered the debris, then broadcast us cleaning it up.");
                    }
                    break;
                case 10:
                    if (age < TapeErased)
                    {
                        at = .39f;
                        title = UiText("송출 기록 삭제 중","Erasing broadcast history");
                        text = UiText("케슬러가 첫 방송부터 차례로 원본을 지우기 시작했다.","Kessler started erasing the tapes, beginning with our first show.");
                    }
                    else if (age < BackupOne+.04f)
                    {
                        at = TapeErased;
                        title = UiText("원본 없음","No original found");
                        text = UiText("…","…");
                    }
                    else if (age < SavedVoice)
                    {
                        at = BackupOne+.04f;
                        title = UiText("그날 녹화를 켠 사람들","The viewers who hit record");
                        text = UiText("시청자들이 각자 저장해 둔 영상을 보내왔다.","Viewers sent in the copies they’d kept.");
                    }
                    else
                    {
                        at = SavedVoice;
                        title = UiText("이번 방송은 지울 수 없다","Too many copies to erase");
                        text = UiText("첫 출동부터 #0의 목소리까지, 전부 남아 있었다.","From my first flight to #0’s voice, they saved it all.");
                    }
                    break;
                case 11:
                    if (age < VaultDoors+.35f)
                    {
                        at = .42f;
                        title = UiText("마지막 관문 너머","Beyond the last gate");
                        text = UiText("관문은 모두 사라졌다. 그런데 누군가 아직 출동을 기다리고 있다.","The gates are gone. Someone is still waiting to launch.");
                    }
                    else if (age < LastSeat)
                    {
                        at = VaultDoors+.35f;
                        title = UiText("다음 출연자 대기 중","Next sweeper on standby");
                        text = UiText("유리 너머로 잠든 청소부들이 보인다.","Behind the glass, the other sweepers are asleep.");
                    }
                    else if (age < NextShift)
                    {
                        at = LastSeat;
                        title = UiText("맨 끝의 빈자리","The empty pod at the end");
                        text = UiText("“저기가 내 자리야.”   —   #0","“That was my place.”   —   #0");
                    }
                    else
                    {
                        at = NextShift;
                        title = UiText("마지막 청소","One last cleanup");
                        text = UiText("다음 청소부가 눈을 뜨기 전에, 내 손으로 방송을 끝내자.","One last flight. I’ll end the broadcast before the next sweeper wakes.");
                    }
                    break;
                default:
                    title = text = ""; at = 0; break;
            }
        }
    }
}
