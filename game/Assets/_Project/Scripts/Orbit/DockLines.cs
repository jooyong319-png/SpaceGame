using System.Collections.Generic;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // Stable IDs are shared by the save, the radio and the broadcast feed.
    static class DockLines
    {
        static readonly Dictionary<string, (string speaker, string ko, string en)> Lines = new()
        {
            ["P01"] = ("윤 대리", "신입이시죠? 오늘부터 바로 출동하시면 돼요.", "First day? You can fly your first shift today."),
            ["A01"] = ("서 PD", "어, 잠깐만요. 마이크를 안 켰어요.\n‘다녀왔습니다’ 한 번만 더 해 주실래요?", "Oh, hang on. The mic was off.\nCould you say “I’m back” again?"),
            ["A02"] = ("고 영감", "서랍 안 열리지?\n밑을 살짝 들어 봐. 옳지.", "Drawer stuck?\nLift it a little. There you go."),
            ["A03"] = ("윤 대리", "지구 통과 확인했습니다!\n저 이제 명찰에 ‘수습’ 떼도 된대요!", "Earth’s clear. Confirmed.\nI can take “Trainee” off my badge!"),
            ["A04"] = ("고 영감", "멀미 나? 저기 창틀에 노란 별 있지.\n그거 하나만 보고 있어 봐.", "Queasy? See that yellow star?\nKeep your eyes on it."),
            ["A05"] = ("윤 대리", "저 착륙선에 저희 로고가…\n분실물 접수, 제가 하면 되죠?", "That’s our logo on the lander…\nDo I file a lost property report?"),
            ["A06"] = ("서 PD", "화면이 뿌옇죠? 안경 닦지 마세요.\n저 벌써 두 번 닦았어요.", "Blurry? It’s not your glasses.\nI’ve cleaned mine twice."),
            ["A07"] = ("고 영감", "저 시추기가 나보다 두 살 위야.\n쟤가 먼저 퇴근하네.", "That drill’s two years older than me.\nIt gets to clock out first."),
            ["A08"] = ("윤 대리", "광석 무게 재는 중이에요.\n한쪽 발만 좀 빼 주실래요?", "I’m weighing the ore.\nCould I have that foot off the scale?"),
            ["A09"] = ("서 PD", "주우신 테이프, 제가 맡아 둘게요.\n여기 두면 그 위에 야구 녹화해요.", "Let me keep that tape you found.\nThey’ll tape baseball over it here."),
            ["A10"] = ("고 영감", "내 스패너 못 봤냐?\n어, 됐다. 한 바퀴 돌고 왔네.", "Seen my wrench?\nNever mind. It came back around."),
            ["A11"] = ("서 PD", "저, 제가 내보낸 거 아니에요.\n저 지금 답장 쓰고 있었는데.", "Wait, I didn’t kick them out.\nI was still typing my reply."),
            ["A12"] = ("서 PD", "고리 보다가 아기가 잠들었대요.\n이번 광고는 소리 꺼 놨어요.", "A baby fell asleep watching the rings.\nI muted the ads this time."),
            ["A13"] = ("윤 대리", "방송실에 침대 여섯 대는 그렇다 쳐도…\n산소통이 왜 여섯 개지?", "Six beds for the studio, fine.\nBut six oxygen tanks?"),
            ["A14"] = ("서 PD", "화면 기울어진 거, 제가 돌렸어요.\n어라. 이번엔 그쪽이 누우셨네.", "I straightened out the picture.\nOh. Now you’re lying down."),
            ["A15"] = ("고 영감", "왼쪽 날개에 철판 댄 건 나다.\n하트는 나 아니야.", "I put that patch on the left wing.\nI didn’t draw the heart."),
            ["A16"] = ("서 PD", "번개 그치면 저 좀 불러 주세요. 잠깐 눈 좀 감을게요.", "Tell me when the lightning stops.\nI’ll shut my eyes for a bit."),
            ["A17"] = ("서 PD", "창틀에 그 별, 아직 붙어 있어요?\n저 거기 앉으면 멀미가 나서.", "Is that star still on the window?\nI get sick in that seat."),
            ["A18"] = ("고 영감", "얼음은 밖에 둬.\n하나 녹여 봤는데, 어우.", "Leave that ice outside.\nI thawed a piece. Ugh."),
            ["A19"] = ("서 PD", "여기서 치약 광고로 넘어갔잖아요.\n테이프엔 그 뒤가 있어요.", "It cut to the toothpaste ad here.\nThe tape keeps going."),
            ["A20"] = ("윤 대리", "택배 기사님이 전화하셨는데요.\n구름 어느 쪽이 현관이냐고요.", "It’s the delivery guy.\nWhich end of the cloud is the door?"),
            ["A21"] = ("윤 대리", "잔해 살포비랑 수거비는 따로 주세요.\n결재는 같은 분이 하세요.", "Separate bills for dumping and cleanup.\nSame person signs both."),
            ["A22"] = ("고 영감", "자네 목소리는 반밖에 안 들리는데\n치약 광고는 끝까지 다 들려.", "I can only hear half of what you say.\nI get every word of the toothpaste ad."),
            ["A23"] = ("서 PD", "야간근무 님이 첫 방송 보내 주셨어요.\n첫 인사가… 두 번 다 들리네요.", "NightShift sent us our first show.\nBoth hellos came through."),
            ["A24"] = ("윤 대리", "잠깐만요. 무전 끄지 마세요.\n여기 저 혼자라서요.", "Wait. Can you leave the radio on?\nIt’s just me in here."),
            ["A25"] = ("고 영감", "의자 한 칸만 더 올려 줄까?\n아니다. 이제 딱 맞네.", "Want the seat up one more notch?\nNo. It fits you just right."),
            ["A26"] = ("서 PD", "이번엔 잘 들었어요.\n…어서 와요. 고생 많았어요.", "I heard you this time.\n…Welcome back. You did well."),
            ["B01"] = ("고 영감", "아, 그거 밑을 살짝 들어야……\n……열었네?", "You’ve got to lift it a little…\n…Oh. You got it."),
            ["B02"] = ("서 PD", "방금 뭐라고 하셨어요?\n‘또’ 다녀오셨다고요?", "Sorry, what was that?\nYou’re back… again?"),
            ["B03"] = ("윤 대리", "어제도 출근하셨다고요?\n잠시만요. 입사일이 오늘인데.", "You clocked in yesterday?\nHang on. It says you started today."),
            ["B04"] = ("고 영감", "설탕 둘에 프림 하나. 맞지?\n뭘 그렇게 봐. 식는다.", "Two sugars, one cream. Right?\nWhat? Drink it while it’s hot."),
            ["B05"] = ("서 PD", "웃을 때 저렇게 숨 넘어가는 것도…\n아, 저 마이크 켜져 있었네요.", "Even that wheeze when you laugh…\nOh. My mic’s on."),
            ["B06"] = ("윤 대리", "위에 거 따라 쓰실 필요 없어요.\n그냥 쓰신 게 이거예요?", "No need to copy the one above.\nThat’s your own signature?"),
            ["B07"] = ("고 영감", "그 노래, 다음 소절이 뭐냐?\n꼭 거기서들 끊어.", "How does that next verse go?\nYou all stop at the same bit."),
            ["B08"] = ("서 PD", "잠깐, 제 대사잖아요.\n방금 고쳤는데 그걸 어떻게…", "Hey, that’s my line.\nI just rewrote it. How did you…?"),
            ["B09"] = ("윤 대리", "사물함 번호 제가 찾아 드릴게요.\n어? 열렸어요?", "I’ll look up your locker code.\nOh. It’s open?"),
            ["B10"] = ("고 영감", "거기 긁힌 거, 자네 오기 전부터야.\n미안하단 소리 좀 그만해.", "That scratch was there before you.\nYou can stop apologizing now."),
            ["B11"] = ("윤 대리", "네. 번호 말고 이름으로요.\n손등에 적어 놨어요.", "Right. Your name, not your number.\nI wrote it on the back of my hand."),
            ["B12"] = ("서 PD", "늘 하던 대로요?\n아직 리허설도 안 했는데.", "“Same as always”?\nWe haven’t even rehearsed yet."),
            ["C01"] = ("고 영감", "그거 고철 아냐. 내 스패너야.", "That’s my wrench in the scrap pile."),
            ["C02"] = ("윤 대리", "방금 입금된 거 보이세요?\n끝에 1원은… 그냥 가지세요.", "Did the money come through?\nThat extra credit… Keep it."),
            ["C03"] = ("서 PD", "다시보기 보실 거면 여기서 소리 줄여요. 저 좀 크게 웃거든요.", "Turn it down here if you watch the replay. I laugh pretty loud."),
            ["C04"] = ("고 영감", "어디서 자꾸 달그락…\n내 주머니구나.", "What’s that rattling…\nOh. My pocket."),
            ["C05"] = ("윤 대리", "도장 찍어 뒀어요.\n오늘은 안 뛰어오셔도 돼요.", "I punched you in.\nYou can walk today."),
            ["C06"] = ("서 PD", "오늘 방송은 여기서 자를게요. 뒤에 제가 하품을 너무 길게 해서.", "I’ll cut the show here. My yawn goes on forever after this."),
            ["C07"] = ("고 영감", "창문 닦아 놨다. 별 좀 늘었지?", "Washed the window. More stars now, huh?"),
            ["C08"] = ("윤 대리", "식비 영수증에 볼트가 찍혀 있는데요.\n고 영감님 옆에 계세요?", "There’s a bolt on this lunch receipt.\nIs Go there with you?"),
            ["C09"] = ("서 PD", "그, 고철 찌그러지는 소리 있잖아요.\n그것만 한 시간짜리로 올려 달래요.", "You know that crunch scrap makes?\nThey want an hour of just that."),
            ["C10"] = ("고 영감", "그 수건 깔고 앉아. 거기 밤에 차.", "Sit on that towel. Gets cold in there at night."),
            ["C11"] = ("윤 대리", "야근 신청서는 일단 써 놨어요.\n이거 같이 찢고 가면 좋겠다.", "I filled in the overtime form.\nI hope we get to tear it up."),
            ["C12"] = ("서 PD", "‘저걸 다 언제 치워’\n오늘 방송 제목, 이걸로 갈까요?", "“How Long Is This Gonna Take?”\nHow’s that for a title?"),
            ["C13"] = ("고 영감", "밥 먹었냐?\n아직이면 이리 와. 반 남겼어.", "Eaten?\nCome on over. Saved you half."),
            ["C14"] = ("윤 대리", "도시락은 맨 위 칸에 두세요.\n아래 칸은 밥도 얼어요.", "Top shelf for your lunch, okay?\nEven rice freezes on the bottom."),
            ["C15"] = ("서 PD", "손 한 번만 흔들어 달래요.\n엄마, 이제 그만 좀 써.", "Someone wants you to wave.\nMom, you can stop asking now."),
            ["C16"] = ("고 영감", "왼쪽 와이퍼는 갈았어.\n오른쪽은 내일 하자. 나 졸려.", "Left wiper’s done.\nOther one tomorrow. I need sleep."),
            ["C17"] = ("윤 대리", "네, 복귀 확인했어요.\n이제 저도 갈게요. 내일 봬요.", "Got you down as back.\nI’m heading home too. See you."),
            ["C18"] = ("서 PD", "저희 지금 시청자들이랑 회식해요.\n각자 냉장고 앞에서.", "We’re having dinner with the viewers.\nEach at our own fridge."),
            ["D01"] = ("고 영감", "의자 비닐은 일부러 뒀어.\n새 거 뜯는 맛은 주인이 봐야지.", "Left the plastic on your seat.\nYou get to peel it. Best part."),
            ["D02"] = ("윤 대리", "급여 통장 만드셨죠?\n저도 어제 그 창구에 앉아 있었어요.", "All set up for payroll?\nI sat at that teller’s desk yesterday."),
            ["D03"] = ("서 PD", "어, 시청자 한 분 늘었…\n아. 제 폰이네요.", "Hey, one more viewer…\nOh. That’s my phone."),
            ["D04"] = ("고 영감", "발은 닿아?\n페달을 이쪽으로 좀 당겨 줄까?", "Can you reach?\nWant me to bring the pedals closer?"),
            ["J01"] = ("#0", "왼쪽 팔걸이 아직도 흔들려?", "Still got that wobbly left armrest?"),
            ["J02"] = ("#0", "나도 거기 앉아 봤거든.", "I’ve sat there too."),
            ["J03"] = ("애아빠", "혹시 한 바퀴만 더 될까요 애가 방금 잠들어서요", "One more lap? Baby just fell asleep"),
            ["J04"] = ("애아빠", "근무 중에 누워서 주무시네요 ㅋㅋ", "Hey, someone’s asleep on the job lol"),
            ["J05"] = ("청소부", "서 PD님, 지금 이거 나가고 있어요?", "Seo, is this going out live?"),
            ["J06"] = ("야간근무", "ㅇㅇ", "yep"),
            ["E01"] = ("애아빠", "이젠 애가 혼자 자요 그동안 고마웠어요", "Kid sleeps fine alone now. Thanks!"),
            ["E02"] = ("야간근무", "나도 오늘은 칼퇴한다", "I’m clocking out on time today"),
            ["E03"] = ("청소부", "다녀왔습니다.", "I’m back."),
            ["E04"] = ("#0", "고마워.", "Thanks."),
            ["N01"] = ("궤도일보", "인류 최초, 궤도 청소율 100% 달성", "First in history! Orbital cleanup reaches 100%"),
            ["N02"] = ("궤도일보", "케슬러 그룹은 이를 기념해 금빛 소형 위성 10만 기를 쏘아 올린다고 밝혔다. 위성들은 지구 둘레에 거대한 숫자 0을 그릴 예정이다.", "To celebrate, Kessler will launch 100,000 golden satellites. In formation around Earth, they will spell out a giant zero."),
            ["N03"] = ("궤도일보", "행사가 끝난 뒤의 수거 업체도 이미 정해졌다.", "The cleanup contractor has already been selected."),
            ["L01"] = ("야간근무", "처음 것도 잘 들렸는데 ㅋㅋ", "Heard you just fine the first time lol"),
            ["L02"] = ("토성까지", "이번엔 진짜 달까지만 보고 잔다", "This time I’m going to bed at the Moon"),
            ["L03"] = ("궤도덕후", "어 저분 방금 퇴근하지 않음?", "Didn’t they just clock out?"),
            ["L04"] = ("윤 대리", "금색 위성은 행사팀으로 보내 주세요.\n내년에도 쓴대요.", "Gold ones go back to Events.\nThey need them next year."),
            ["P02"] = ("야간근무", "갑자기 아나운서 됨 ㅋㅋ", "Who gave you a radio voice lol"),

        };

        // A line break in a radio cue is an authored pause. A pilot reply stays
        // on the same channel even if the player has hidden viewer chat.
        static readonly Dictionary<string, (string ko, string en)> Pilot = new()
        {
            ["A01"] = ("다녀왔습니다!", "I’m back!"),
            ["A04"] = ("이거 한쪽이 자꾸 떠요.", "This corner keeps peeling up."),
            ["A12"] = ("한 바퀴만 더 돌죠.", "One more lap, then."),
            ["A17"] = ("이쯤이면 거기서도 보여요?", "Can you see it from there now?"),
            ["A19"] = ("처음부터 한 번만 더 틀어 주세요.", "From the top. Just once more."),
            ["A21"] = ("저는 치우기만 하는데요.", "I only pick it up."),
            ["A23"] = ("알아요. 초록불 켜져 있었잖아요.", "I know. The green light was on."),
            ["A24"] = ("그럼 저 밥 먹는 소리 날 텐데.", "You’ll hear me eating, though."),
            ["C08"] = ("방금 나가셨어요.", "He just stepped out."),
            ["C13"] = ("저도 반 남겼는데.", "I saved you half too."),
            ["C15"] = ("어머니, 저 보이세요?", "Hi, Mom! Can you see me?"),
        };

        public static string PilotReply(string id) =>
            Pilot.TryGetValue(id, out var reply) ? (Loc.En ? reply.en : reply.ko) : null;

        public static string Speaker(string id) => Lines[id].speaker;
        public static bool Has(string id) => id != null && Lines.ContainsKey(id);
        public static string Text(string id) => Loc.En ? Lines[id].en : Lines[id].ko;
    }
}
