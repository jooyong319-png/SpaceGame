using System.Collections.Generic;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // Stable IDs are shared by the save, the radio and the broadcast feed.
    static class DockLines
    {
        public const string Briefing = "I01";
        public static string NextPage(string id) => id switch
        {
            Briefing => "I02",
            "I02" => "I03",
            "A19" => "A19b",
            "A19b" => "A19c",
            "A21" => "A21b",
            _ => null
        };

        static readonly Dictionary<string, (string speaker, string ko, string en)> Lines = new()
        {
            ["P01"] = ("윤 대리", "신입이시죠? 오늘부터 바로 출동하시면 돼요.", "New here? You’re on the roster today."),
            [Briefing] = ("서 PD", "창밖에 지구를 빙빙 도는 것들 보이시죠?\n저게 다 우리가 치울 우주 쓰레기예요.", "See all that stuff circling Earth out there?\nThat’s the space junk we’re here to clean up."),
            ["I02"] = ("서 PD", "아뇨. 잔해 위에 마우스 커서를 올리고\n왼쪽 버튼을 꾹 누르면 주포가 계속 발사돼요.", "No. Aim at the debris with your mouse.\nHold the left button down to keep firing."),
            ["I03"] = ("서 PD", "함선이 고철을 모으면 본부에서 바로 입금해 드려요.\n돌아오면 그 돈으로 함선을 강화해 보세요.", "Your ship collects the scrap. HQ pays you for it.\nBack here, spend that money on ship upgrades."),
            ["G01"] = ("고 영감", "첫 출동 업적 보상으로 내 화분 받았지?\n왼쪽 아래 장식함에서 장착하면 연료가 1초 더 가.", "Got my plant for your first sortie?\nEquip it in Items at bottom left for 1s more fuel."),
            ["G02"] = ("고 영감", "내 화분 벌써 달았네? 연료가 1초 더 갈 거야.\n장식함에서 ‘업적 보상’을 눌러 봐. 더 있거든.", "My plant’s up already! That’s 1s more fuel.\nOpen Items and check Achievements for more."),
            ["G03"] = ("고 영감", "의자만 새 거면 뭐 해. ‘함선 강화’도 열어 봐.\n칸에 마우스를 대면 설명이 떠. 살 때만 눌러.", "Nice seat. How about the rest of the ship?\nOpen Upgrades. Hover to look, click to buy."),
            ["G04"] = ("윤 대리", "정거장이 떨어져요! 출동은 두 번뿐이에요.\n그 안에 못 부수면… 저희가 깔려요.", "The station’s falling! We’ve got two sorties.\nIf we don’t break it up in time, it’ll crush us."),
            ["G05"] = ("윤 대리", "정거장이 떨어져요! 출동은 세 번뿐이에요.\n그 안에 못 부수면… 저희가 깔려요.", "The station’s falling! We’ve got three sorties.\nIf we don’t break it up in time, it’ll crush us."),
            ["G06"] = ("고 영감", "손목 아프지? ‘함선 강화’에서 AUTO 사 봐.\n알아서 쏴 줘. 네가 쏠 땐 왼쪽 버튼을 꾹 누르고.", "Wrist sore? Buy AUTO in Upgrades. It fires for you.\nHold the left mouse button to take over."),
            ["G07"] = ("고 영감", "AUTO가 엉뚱한 놈을 노리면 왼쪽 버튼을 꾹 눌러.\n네가 조준하다가 손을 떼면 다시 맡아 줄 거야.", "AUTO aiming at the wrong target?\nHold left click to aim. Let go to hand it back."),
            ["G08"] = ("고 영감", "손목 좀 쉬어. 출동 중에 A를 누르면 AUTO가 쏴.\n직접 쏘고 싶을 땐 왼쪽 버튼만 꾹 누르면 돼.", "Rest that wrist. Press A in flight to turn on AUTO.\nHold the left mouse button to take over."),
            ["A01"] = ("서 PD", "어, 잠깐만요. 마이크를 안 켰어요.\n‘다녀왔습니다’ 한 번만 더 해 주실래요?", "Hang on. I forgot to turn the mic on.\nCould you say “I’m back” once more?"),
            ["A02"] = ("고 영감", "공구 서랍이 안 열려? 그냥 당기면 걸려.\n밑을 살짝 들고 당겨 봐. 옳지.", "Tool drawer stuck? It catches on the frame.\nLift it a bit as you pull. There you go."),
            ["A03"] = ("윤 대리", "지구 궤도에 있던 정거장, 드디어 치웠네요!\n저도 이제 명찰에서 ‘수습’ 떼도 된대요!", "You cleared the old station out of Earth orbit!\nI get to take “Trainee” off my badge!"),
            ["A04"] = ("고 영감", "멀미 나면 창틀에 붙은 노란 별을 봐.\n가만있는 걸 보고 있으면 좀 나아져.", "Feeling sick? See the star on the window frame?\nIt helps to look at something that stays put."),
            ["A05"] = ("윤 대리", "달 착륙선에 묻은 먼지를 털어 봤는데요.\n저희 회사 로고가 나왔어요. 분실물로 접수할까요?", "I brushed the dust off that lunar lander.\nThat’s our logo. Should I call Lost and Found?"),
            ["A06"] = ("서 PD", "화성에 모래바람이 불어서 화면이 뿌옇대요.\n전 그것도 모르고 안경만 두 번 닦았어요.", "Turns out that haze is a dust storm on Mars.\nI’ve cleaned my glasses twice already."),
            ["A07"] = ("고 영감", "방금 부순 궤도 엘리베이터 말이야.\n나보다 두 살 많은데, 나보다 먼저 퇴근하네.", "That space elevator you just took apart?\nTwo years older than me and off work first."),
            ["A08"] = ("윤 대리", "가져오신 광석이 생각보다 무겁네요.\n저기, 저울에서 한쪽 발만 좀 빼 주실래요?", "That ore weighs more than I expected.\nCould you take your foot off the scale?"),
            ["A09"] = ("서 PD", "채굴기에서 나온 테이프는 제가 맡아 둘게요.\n방송국에 두면 그 위에 야구를 녹화하거든요.", "I’ll keep that tape from the mining rig safe.\nAt the studio they’d tape a ball game over it."),
            ["A10"] = ("고 영감", "아까 배 밖에서 놓친 스패너 못 봤냐?\n어, 저기 온다. 벌써 목성을 한 바퀴 돌았네.", "Seen the wrench I dropped outside the ship?\nThere it is. All the way around Jupiter already."),
            ["A11"] = ("서 PD", "아까 채팅에서 쫓겨난 #0 님 말이에요.\n제가 내보낸 게 아니에요. 저도 답장 쓰고 있었는데…", "About #0 getting kicked out of chat…\nIt wasn’t me. I was typing a reply myself."),
            ["A12"] = ("서 PD", "아까 그 아기, 토성 고리 보다가 잠들었대요.\n깰까 봐 이번 광고는 소리 꺼 놨어요.", "The baby fell asleep watching Saturn’s rings.\nI muted the ads so we won’t wake the kid."),
            ["A13"] = ("윤 대리", "방송실에 침대 여섯 대는 야근용이라 쳐요.\n그런데 침대마다 산소통이 하나씩 있네요?", "Six studio beds, sure. We work late.\nBut why does each bed have an oxygen tank?"),
            ["A14"] = ("서 PD", "천왕성이 똑바로 보이게 화면을 돌렸어요.\n어라. 이번엔 청소부님이 옆으로 누우셨네.", "I turned the picture so Uranus is upright.\nOh. Now you’re lying on your side."),
            ["A15"] = ("고 영감", "왼쪽 날개에 덧댄 철판 봤지? 그건 내가 했어.\n거기 하트 그려 놓은 건 나 아니야.", "I patched that hole in your left wing.\nWhoever drew the heart on it, it wasn’t me."),
            ["A16"] = ("서 PD", "번개가 칠 때마다 화면이 하얗게 돼서요.\n잠깐 눈 좀 감을게요. 그치면 불러 주세요.", "Every flash of lightning whites out my screen.\nI’ll close my eyes. Tell me when it stops."),
            ["A17"] = ("서 PD", "창틀에 노란 별 스티커, 아직 붙어 있어요?\n저도 그 자리에 앉으면 멀미가 났거든요.", "Is that yellow star still on the window frame?\nI used to get sick in that seat too."),
            ["A18"] = ("고 영감", "주워 온 얼음은 배 안에 들이지 마.\n하나 녹여 봤는데 아직도 정비고에서 냄새가 나.", "Leave that ice outside the ship.\nI melted a piece. The hangar still reeks."),
            ["A19"] = ("서 PD", "채굴기에서 건진 테이프예요. 정거장이 떨어지죠?\n여기서 두 손으로 얼굴을 가리셨다가…", "Here’s the tape from the rig. See the station fall?\nYou cover your face with both hands, and then…"),
            ["A19b"] = ("서 PD", "네. 그런데 방송국 다시보기엔 그 장면이 없어요.\n그 자리에 치약 광고가 나가거든요.", "Yes. That part’s missing from the studio replay.\nThere’s a toothpaste ad there instead."),
            ["A19c"] = ("서 PD", "…제가요.", "…I did."),
            ["A20"] = ("윤 대리", "오르트 구름까지 택배가 왔대요.\n기사님이 구름 어느 쪽이 현관이냐고 물으시는데…", "The courier made it to the Oort Cloud.\nHe wants to know which side the front door’s on."),
            ["A21"] = ("윤 대리", "잔해 뿌린 비용이랑 치운 비용은 따로 청구하세요.\n어차피 결재는 같은 분이 하시지만요.", "Bill us separately for dumping and cleanup.\nThe same person signs off on both, though."),
            ["A21b"] = ("윤 대리", "아, 죄송해요. 옆 채널에 할 얘기를 그만…\n…청소부님? 듣고 계세요?", "Oh, sorry. That was meant for the other channel…\n…Are you still there?"),
            ["A22"] = ("고 영감", "너무 멀리 왔나 봐. 자네 무전은 자꾸 끊기는데\n희한하게 그 치약 광고는 한 글자도 안 끊겨.", "You’re so far out your voice keeps cutting out.\nI can still hear every word of that toothpaste ad."),
            ["A23"] = ("서 PD", "야간근무 님이 첫 방송 녹화본을 보내 주셨어요.\n‘다녀왔습니다’가… 두 번 다 또렷하게 들려요.", "NightShift sent a recording of our first show.\nI can hear you say “I’m back.” Both times."),
            ["A24"] = ("윤 대리", "저기, 저녁 드시는 동안 무전 켜 두시면 안 돼요?\n오늘은 사무실에 저 혼자라서요.", "Could you leave the radio on over dinner?\nI’m the only one left in the office tonight."),
            ["A25"] = ("고 영감", "어? 관문 너머에서 LIVE가 들어오는데?\n잠깐만. 네 화면에 띄워 볼게.", "Huh? A live feed from beyond the gate?\nHang on. I’ll put it on your screen."),
            ["A26"] = ("서 PD", "이번엔 잘 들었어요.\n…어서 와요. 고생 많았어요.", "I heard you this time.\n…Welcome back. Nice work out there."),
            ["B01"] = ("고 영감", "공구 서랍은 밑을 들어야…\n어라? 여는 법을 벌써 아네?", "You have to lift that tool drawer…\nHuh. How’d you know to do that?"),
            ["B02"] = ("서 PD", "잠깐만요. 오늘 첫 출동이셨잖아요.\n근데 방금 ‘또 다녀왔습니다’라고 하셨어요?", "Hang on. That was your first flight.\nDid you just say “I’m back again”?"),
            ["B03"] = ("윤 대리", "어제도 여기서 일하셨다고요? 잠시만요.\n인사 기록엔 오늘이 첫 출근이라고 돼 있는데…", "You worked here yesterday? Let me check.\nYour file says today’s your first day…"),
            ["B04"] = ("고 영감", "커피 타 놨다. 설탕 둘에 프림 하나, 맞지?\n뭘 그렇게 봐. 식기 전에 마셔.", "Here’s your coffee. Two sugars, one cream?\nWhat’s that look for? Drink it while it’s hot."),
            ["B05"] = ("서 PD", "웃다가 꼭 저렇게 숨이 넘어가는 것까지 똑같…\n아, 죄송해요. 제 마이크가 켜져 있었네요.", "Even that little wheeze when you laugh is just…\nOh, sorry. I didn’t know my mic was on."),
            ["B06"] = ("윤 대리", "출근부에 바로 위 서명을 베끼시면 안 돼요.\n네? 원래 이렇게 쓰신다고요?", "You can’t copy the signature above yours…\nSorry, that’s your usual signature?"),
            ["B07"] = ("고 영감", "방금 흥얼거리던 노래, 그다음은 뭐냐?\n다들 꼭 그 대목에서 노래를 멈추더라.", "What comes next in that tune you were humming?\nEveryone stops at the same line."),
            ["B08"] = ("서 PD", "방금 하신 말, 제 오프닝 대사인데요.\n생방송 직전에 고친 건데 어떻게 아셨어요?", "That’s my opening line. How did you know it?\nI rewrote it just before we went live."),
            ["B09"] = ("윤 대리", "사물함 비밀번호 적어 둔 쪽지가 어디…\n어? 벌써 여셨어요? 제가 알려 드렸던가요?", "Where did I put your locker combination…\nOh, you got it open. Did I tell you already?"),
            ["B10"] = ("고 영감", "조종석 유리에 난 흠집은 원래 있던 거야.\n자네 오기 전부터 그랬다니까. 그만 미안해해.", "That scratch on the glass was already there.\nLong before you got here. Quit saying sorry."),
            ["B11"] = ("윤 대리", "네, 사원 번호 말고 이름으로 불러 드릴게요.\n잊어버릴까 봐 손등에 적어 놨어요.", "Of course. Your name, not your employee number.\nI wrote it on my hand so I won’t forget."),
            ["B12"] = ("서 PD", "카메라 보고 늘 하던 대로 인사하시면 되냐고요?\n우리 아직 리허설도 한 번 안 했는데요.", "Your usual greeting for the camera?\nWe haven’t even had our first rehearsal yet."),
            ["C01"] = ("고 영감", "잠깐, 그거 고철 더미에서 좀 빼 봐.\n내가 며칠째 찾던 스패너잖아.", "Hang on. Pull that out of the scrap pile.\nI’ve been looking for that wrench for days."),
            ["C02"] = ("윤 대리", "방금 입금된 거 보이세요?\n끝에 1원은… 그냥 가지세요.", "Did your pay come through?\nThat extra credit… you can keep it."),
            ["C03"] = ("서 PD", "다시보기 보실 거면 여기서 소리 줄여요. 저 좀 크게 웃거든요.", "Watching the replay? Turn it down here.\nI laugh pretty loud."),
            ["C04"] = ("고 영감", "시동 끌 때마다 어디서 달그락거리길래…\n아이고, 내 주머니에 나사가 들었네.", "Heard a rattle every time you cut the engine…\nAh. Loose screw in my pocket."),
            ["C05"] = ("윤 대리", "출근부에 도장 미리 찍어 놨어요.\n오늘은 천천히 오세요. 뛰다가 또 넘어지실라.", "I stamped your time card for you.\nWalk today, okay? I saw you trip last time."),
            ["C06"] = ("서 PD", "오늘 방송은 여기서 자를게요. 뒤에 제가 하품을 너무 길게 해서.", "I’ll end the replay here.\nMy yawn after this goes on forever."),
            ["C07"] = ("고 영감", "창문에 붙은 먼지 좀 닦아 놨다.\n어때, 어제보다 별이 좀 늘었지?", "I wiped the dust off your window.\nA few more stars than yesterday, huh?"),
            ["C08"] = ("윤 대리", "점심값 영수증에 볼트 한 봉지가 찍혀 있네요.\n혹시 고 영감님 아직 옆에 계세요?", "There’s a bag of bolts on your lunch receipt.\nIs Go still there with you?"),
            ["C09"] = ("서 PD", "그, 고철 찌그러지는 소리 있잖아요.\n그것만 한 시간짜리로 올려 달래요.", "You know the crunch when scrap buckles?\nThey want an hour of just that."),
            ["C10"] = ("고 영감", "밤엔 조종석이 차가워서 오래 못 앉아 있어.\n의자에 수건 한 장 놔뒀으니까 깔고 앉아.", "That seat gets cold at night.\nI left you a towel to sit on."),
            ["C11"] = ("윤 대리", "혹시 몰라서 야근 신청서 두 장 써 놨어요.\n오늘은 일찍 끝내고 같이 찢어 버리죠.", "I filled out overtime forms for us, just in case.\nLet’s finish early and tear them up together."),
            ["C12"] = ("서 PD", "아까 창밖 보면서 ‘저걸 다 언제 치워’ 하셨죠?\n그거 오늘 방송 제목으로 써도 돼요?", "You said “How long is this gonna take?”\nMind if I use that as today’s title?"),
            ["C13"] = ("고 영감", "밥 먹었냐?\n아직이면 이리 와. 반 남겼어.", "Eaten yet?\nCome on over. Saved you half."),
            ["C14"] = ("윤 대리", "도시락은 맨 위 칸에 두세요.\n아래 칸은 밥도 얼어요.", "Top shelf for your lunch, okay?\nEven the rice freezes down below."),
            ["C15"] = ("서 PD", "채팅에서 자꾸 손 한 번만 흔들어 달래요.\n…엄마, 이제 그만 좀 써. 다들 보잖아.", "Someone in chat keeps asking you to wave.\n…Mom, stop. Everyone can see that."),
            ["C16"] = ("고 영감", "왼쪽 와이퍼는 갈았어.\n오른쪽은 내일 하자. 나 졸려.", "Left wiper’s done.\nI’ll do the other one tomorrow. I’m beat."),
            ["C17"] = ("윤 대리", "네, 복귀 확인했어요.\n이제 저도 갈게요. 내일 봬요.", "Okay, you’re back. I’ve logged it.\nI’m off too. See you tomorrow."),
            ["C18"] = ("서 PD", "저희 지금 시청자들이랑 회식해요.\n각자 냉장고 앞에서.", "We’re having dinner with the viewers.\nEveryone’s standing at their own fridge."),
            ["D01"] = ("고 영감", "의자에 씌운 비닐은 일부러 안 벗겼어.\n오른쪽 귀퉁이 잡고 쭉 당겨 봐. 그 맛에 새 거 쓰지.", "I left the plastic on your seat for you.\nPull the right corner. Best part of a new seat."),
            ["D02"] = ("윤 대리", "급여 통장 만들러 가셨을 때 저 못 보셨어요?\n어제는 제가 은행 창구도 맡았거든요.", "Did you see me when you opened your account?\nI was covering the bank counter yesterday."),
            ["D03"] = ("서 PD", "어, 시청자가 한 분 더 들어오셨…\n아. 방송 잘 나오나 보려고 제가 폰으로 켰네요.", "Oh, we’ve got another viewer…\nAh. I opened the stream on my phone to check it."),
            ["D04"] = ("고 영감", "의자 끝에 걸터앉아야 페달에 발이 닿지?\n등 좀 기대 봐. 페달을 이쪽으로 당겨 줄 테니.", "Perching on the edge to reach the pedals?\nSit back. I’ll bring them a little closer."),
            ["J01"] = ("#0", "왼쪽 팔걸이 아직도 흔들려?", "Left armrest still wobble?"),
            ["J02"] = ("#0", "나도 거기 앉아 봤거든.", "I’ve sat there too."),
            ["J03"] = ("애아빠", "한 바퀴만 더 돌아 주실래요? 애가 이제 막 잠들어서요", "One more lap, please? The baby just fell asleep"),
            ["J04"] = ("애아빠", "근무 중에 누워서 주무시네요 ㅋㅋ", "Hey, someone’s asleep on the job lol"),
            ["J05"] = ("청소부", "서 PD님, 지금 이거 나가고 있어요?", "Seo, are we live right now?"),
            ["J06"] = ("야간근무", "ㅇㅇ", "yep"),
            ["E01"] = ("애아빠", "이젠 방송 꺼도 잘 자요. 고마웠어요", "Baby sleeps fine now. Thank you."),
            ["E02"] = ("야간근무", "나도 오늘은 칼퇴한다", "I’m clocking out on time today"),
            ["E03"] = ("청소부", "다녀왔습니다.", "I’m back."),
            ["E04"] = ("#0", "고마워.", "Thanks."),
            ["N01"] = ("궤도일보", "인류 최초, 궤도 청소율 100% 달성", "A first for Earth! Orbit is 100% clean"),
            ["N02"] = ("궤도일보", "케슬러 그룹은 이를 기념해 금빛 소형 위성 10만 기를 쏘아 올린다고 밝혔다. 위성들은 지구 둘레에 거대한 숫자 0을 그릴 예정이다.", "To celebrate, Kessler will launch 100,000 gold satellites. They’ll form a giant zero around Earth."),
            ["N03"] = ("궤도일보", "행사가 끝난 뒤의 수거 업체도 이미 정해졌다.", "The cleanup contract has already been awarded."),
            ["L01"] = ("야간근무", "저 첫 인사도 다 들었어요 ㅋㅋ", "Heard you the first time too lol"),
            ["L02"] = ("토성까지", "이번엔 진짜 달까지만 보고 잔다", "I swear I’m going to bed after the Moon this time"),
            ["L03"] = ("궤도덕후", "어 저분 방금 퇴근하지 않음?", "Didn’t they just clock out?"),
            ["L04"] = ("윤 대리", "금색 위성은 행사팀으로 보내 주세요.\n내년에도 쓴대요.", "Please send the gold ones back to Events.\nThey’re using them again next year."),
            ["P02"] = ("야간근무", "갑자기 아나운서 됨 ㅋㅋ", "Where’d that announcer voice come from lol"),

        };

        // A line break in a radio cue is an authored pause. A pilot reply stays
        // on the same channel even if the player has hidden viewer chat.
        static readonly Dictionary<string, (string ko, string en)> Pilot = new()
        {
            [Briefing] = ("저걸 제가 하나씩 주워 와야 돼요?", "Do I have to pick it all up by hand?"),
            ["A01"] = ("다녀왔습니다!", "I’m back!"),
            ["A04"] = ("아, 이 별이요? 한쪽이 자꾸 떨어지는데요.", "This star? One tip keeps peeling up."),
            ["A12"] = ("한 바퀴만 더 돌죠.", "Let’s go around one more time."),
            ["A17"] = ("카메라 좀 돌려 볼게요. 이제 거기서도 보여요?", "I’ll turn the camera. See it now?"),
            ["A19"] = ("잠깐만요. 손을 내리니까…\n윤 대리님이 제 사원증 사진을 찍고 있네요?", "Wait. I lower my hands and…\nYoon’s taking my ID photo?"),
            ["A19b"] = ("그 광고는 누가 넣었어요?", "Who put the ad there?"),
            ["A21"] = ("저요? 저는 치우는 일만 하는데요.", "Me? I only do the cleanup."),
            ["A21b"] = ("…저, 월급은 내일 들어오는 거죠?", "…I still get paid tomorrow, right?"),
            ["A23"] = ("알아요. 그때 마이크에 초록불이 켜져 있었거든요.", "I know. The green light on my mic was on."),
            ["A24"] = ("저 국수 먹는데… 후루룩 소리 나도 괜찮아요?", "I’m having noodles. Mind if I slurp?"),
            ["C08"] = ("방금 나가셨어요.", "He just stepped out."),
            ["C13"] = ("저도 반 남겼는데.", "I saved you half of mine too."),
            ["C15"] = ("어머니, 저 보이세요?", "Hi, Mom! Can you see me?"),
        };

        public static string PilotReply(string id) =>
            Pilot.TryGetValue(id, out var reply) ? (Loc.En ? reply.en : reply.ko) : null;

        public static string Speaker(string id) => Lines[id].speaker;
        public static bool Has(string id) => id != null && Lines.ContainsKey(id);
        public static string Text(string id) => Loc.En ? Lines[id].en : Lines[id].ko;
    }
}
