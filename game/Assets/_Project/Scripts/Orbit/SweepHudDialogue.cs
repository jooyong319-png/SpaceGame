using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 💬 대화창 — 누르면 다음 대사 (09-26 사장님 「일반 게임 대화처럼 · 스토리 풀자 · 증권 · 가게도 알려주고」)
    // 시안 https://claude.ai/artifact/2x4Megbd3ccyXoJjXrgzZ8 — 초상화 + 이름표 + 한 글자씩. 출동 중엔 안 뜬다 (출동 중 말은 무전 그대로)
    // 이야기: 케슬러 그룹이 싸구려 위성을 쏘아 쓰레기를 만들고, 치우는 청소선에 돈도 빌려준다 → 완납 때 내부 문서 → 엔딩 호외
    public partial class SweepHud
    {
        class DlgWho { public string name, sub, hex; public string[] path; public Texture2D[] tex; }
        static readonly Dictionary<string, DlgWho> Who = new Dictionary<string, DlgWho>
        {
            { "yoon", new DlgWho { name = Loc.T("윤 대리"), sub = Loc.T("케슬러 금융"), hex = "#ffdf95", path = new[] { "news/yoon" } } },
            { "go",   new DlgWho { name = Loc.T("고 영감"), sub = Loc.T("고물상 · 부품 가게"), hex = "#ffb36b", path = new[] { "news/go" } } },
            { "han",  new DlgWho { name = Loc.T("한 주임"), sub = Loc.T("궤도 증권"), hex = "#9ff0bf", path = new[] { "news/han" } } },
            { "anc",  new DlgWho { name = Loc.T("서 기자"), sub = Loc.T("궤도일보"), hex = "#ff8a7a", path = new[] { "news/anchor_b0", "news/anchor_b1" } } },
        };

        /// <summary>11-14 장 수를 우리말 수로 (15 → 열다섯) · 청구서 장 수가 바뀌어도 대사가 맞게</summary>
        static string KoCount(int n)
        {
            string[] one = { "", "한", "두", "세", "네", "다섯", "여섯", "일곱", "여덟", "아홉" }, ten = { "", "열", "스물", "서른" };
            return n <= 0 || n >= 40 ? n.ToString() : ten[n / 10] + one[n % 10];
        }
        // 「누구|대사」 — *별표 사이*는 말하는 사람 색으로
        static Dictionary<string, string[]> scenes; static bool scenesEn;   // 🌐 만든 때의 언어 — 바뀌면 다시 만든다 (09-28 사장님 「대사 안 바뀌는데?」)
        static Dictionary<string, string[]> Scenes
        {
            get
            {
                if (scenes != null && scenesEn == Loc.En) return scenes;
                scenesEn = Loc.En;
                string Y(int k) => "yoon|" + RadioLines[k];
                scenes = new Dictionary<string, string[]>
                {
                    { "pro", new[] {
                        Loc.T("yoon|케슬러 금융 윤 대리야. 이 청소선, 할부로 산 거 알지?"),
                        Loc.T("yoon|지구 궤도가 쓰레기로 꽉 찼어. 위성 하나가 부서지면 그 파편이 또 다른 걸 부수고… 업계에선 그걸 *케슬러 현상*이라고 불러."),
                        Loc.T("yoon|…이름이 우리 회사랑 같은 건 우연이야. 아마도."),
                        Loc.T("yoon|청구서는 *") + (Loc.En ? SweepSim.Bills.Length.ToString() : KoCount(SweepSim.Bills.Length)) + Loc.T(" 장*. 대출로 낸 건 빚이 따로 남아. 그건 직접 갚아야 해."),   // 11-14 장 수는 청구서 표에서 (12 → 15)
                        Loc.T("yoon|그럼 계약서부터. 여기 도장.") } },
                    { "pro2", new[] {                                             // ✍ 계약서에 서명한 뒤 (10-02)
                        Loc.T("yoon|그건 사은품. *공짜 복권* 세 장. 운 좋으면 청구서 낼 때 보탬이 될지도."),
                        Loc.T("yoon|가운데 노란 단추가 *출동*. 나가면 배가 알아서 쏴. 직접 쏘려면 *V*로 AUTO를 끄고 왼쪽 단추."),
                        Loc.T("yoon|첫 청구서는 연료비. ") + SweepSim.Bills[0].due + Loc.T("번 출동 안에. …기대는 안 할게."),
                        Loc.T("yoon|출동은 늘 *지구*에서 시작이야. 바깥으로 갈수록 값이 커지고, 관문이 막고 있어."),
                        Loc.T("yoon|나가기 전에 *정비고*부터 둘러봐. 데려다줄게.") } },   // 🎓 11-04 끝나면 정비고 → 증권 튜토리얼로 이어진다
                    { "re1", new[] { Loc.T("yoon|또 왔네. 같은 배, 같은 조건. 도장만 찍어.") } },          // ✍ 파산 뒤 새 회사 — 계약서 앞
                    { "re2", new[] { Loc.T("yoon|사은품도 그대로. 공짜 복권 세 장. 망해도 또 줘. 그게 영업이거든.") } },   // 계약서 뒤
                    // 🧭 10-19 사장님 소감 6 · 7 · 9 — 첫 출동 뒤 정비고 → 증권 → 출동 안내 · 정비고 첫 설명 · 상인 온 날 가게부터
                    { "tour1", new[] {
                        Loc.T("yoon|첫 출동 수고했어. 번 오르브는 *정비고*에서 스킬로 바꿔. 청구서 낼 오르브는 남겨 두고."),
                        Loc.T("yoon|결과 화면에서 *[정비고로]*. 다 찍었으면 조종실로 돌아와 다시 출동.") } },
                    { "bay", new[] {
                        Loc.T("go|여기가 정비고다. 배를 키우는 *스킬 칸*이 다 여기 있지."),
                        Loc.T("go|노란 틀이 붙은 칸이 *지금 살 수 있는 칸*. 마우스를 올리면 *칸 옆에 설명*이 뜨고, *누르면 바로 산다*."),
                        Loc.T("go|같은 칸을 또 사면 단계가 오른다. 칸은 살수록 조금씩 비싸지고."),
                        Loc.T("go|보조 무기는 *행성에 닿을 때마다 하나씩* 열려. 주포는 늘 자라고."),
                        Loc.T("go|다 봤으면 조종실로 돌아가서 다시 *출동*해.") } },
                    { "merch", new[] {
                        Loc.T("go|떠돌이 상인이 왔다! 오늘은 좋은 물건이 하나는 꼭 끼어 있어."),
                        Loc.T("go|*새로고침 한 번은 공짜*. 다음 출동하면 떠나니까 지금 골라.") } },
                    { "shop", new[] {
                        Loc.T("go|어서 와. 고물상 고 영감이다. 궤도에서 주운 것 중에 쓸 만한 건 다 여기 있지."),
                        Loc.T("go|네 배엔 칸이 다섯이야. *사출기 · 레이더 · 부적 · 선체 · 엔진*. 칸마다 하나씩만 끼운다."),
                        Loc.T("go|카드에 손 올려 봐. 어디에 끼우는지 왼쪽 배 그림에서 깜빡일 거다."),
                        Loc.T("go|빨간 띠 붙은 건 오늘만 반값이야. 출동하면 *상인이 떠나니까* 그 전에 골라."),
                        Loc.T("go|청구서 두 장 낼 때마다 *떠돌이 상인*이 물건을 풀고 가. 그날은 좋은 물건이 하나는 꼭 끼어 있고, 새로고침 한 번은 공짜다."),
                        Loc.T("go|「다음 출동 한 번용」은 칸에 안 끼워. 사 두면 *다음 출동 때 저절로* 쓰이고 끝이야. 복권 묶음, 연료 캔 같은 것."),
                        Loc.T("go|…근데 요즘 주워 오는 것마다 *케슬러 발사* 딱지가 붙어 있어. 새것 같은데 벌써 고물이야. 이상하지?") } },
                    { "news", new[] {
                        Loc.T("anc|궤도일보 서 기자입니다. 아, 대표님이시죠? 저희 신문 늘 봐 주셔서 감사해요."),
                        Loc.T("anc|대표님이 한 일은 전부 기사가 돼요. 조종실 오른쪽 위 모니터를 누르면 지난 기사를 볼 수 있어요."),
                        Loc.T("anc|「*내일 1면 고르기*」를 누르면 다음 출동 때 어느 기사가 1면에 실릴지 정하실 수 있어요. 1면 소식은 시세를 더 크게 흔들어요."),
                        Loc.T("anc|…사실 제보 하나를 받았는데요. 케슬러 발사 위성이 *수명보다 훨씬 일찍* 부서진대요. 확인되면 꼭 1면에 싣고 싶어요.") } },
                    { "fuel", new[] {
                        Loc.T("yoon|아, 하나 알려 줄게. 청소선은 *쏠 때마다 연료*를 먹어."),
                        Loc.T("yoon|*AUTO*는 쉬지 않고 쏴. 직접 쏘면 필요할 때만 쏘니 연료가 덜 닳아. 가만히 있어도 조금씩은 닳지만."),
                        Loc.T("yoon|그러니까 *맞힐 수 있는 잔해*를 골라서 쏴. 같은 연료로 더 많이 부수는 게 실력이야.") } },
                    { "ev0", new[] { Loc.T("anc|방금 지나간 건 *연료 보급선*이에요."), Loc.T("anc|연료통을 부수면 연료가 차요. 판이 그만큼 길어지죠.") } },
                    { "ev1", new[] { Loc.T("anc|오른쪽 위 *충돌 사고* 보셨죠? 위성끼리 부딪쳐 파편 서른 개가 한꺼번에 쏟아져요."), Loc.T("anc|흩어지기 전에 뭉친 데를 치면 한 방에 여럿. *연쇄*가 붙어요.") } },
                    { "ev2", new[] { Loc.T("anc|*파편 폭풍*은 큰 화물선이 화면을 가로지르며 고철을 쏟아 내는 거예요."), Loc.T("anc|큰 무기로 *화물선이 지나가는 길을 겨눠 쏴 보세요*. 쏟아지는 잔해를 한꺼번에 맞힐 수 있어요.") } },
                    { "ev3", new[] { Loc.T("anc|*금고 호송대*가 지나갔어요. 금고 위성 여러 대가 줄지어 지나가요."), Loc.T("anc|놓치기 전에 부수면 큰돈이에요. 금고는 값이 여러 배거든요.") } },
                    { "ev4", new[] { Loc.T("anc|방금 건 *대충돌*이에요! 파편 예순 개에 폭탄 달린 위성까지."), Loc.T("anc|폭탄 위성이 터지면 주변이 한꺼번에 날아가요. 연쇄 대박 기회예요.") } },
                    { "ev4b", new[] { Loc.T("anc|방금 건 *대충돌*이에요! 파편 예순 개가 한꺼번에 쏟아져요."), Loc.T("anc|흩어지기 전에 뭉친 데를 치면 *연쇄* 대박 기회예요.") } },
                    { "gate", new[] {
                        Loc.T("yoon|궤도에 떠 있는 커다란 거 봤어? 저게 *관문*이야. 저게 버티는 동안은 다음 행성으로 못 가."),
                        Loc.T("yoon|맨 앞 관문엔 *방어막*이 있어. 위에 적힌 청구서를 내면 풀려. 그 전엔 쳐도 안 깎여. 지나온 관문엔 없어."),
                        Loc.T("yoon|*직접 겨눠서* 쳐야 깎여. 연쇄나 폭발, 드론으로는 조금밖에 안 들어가."),
                        Loc.T("yoon|대신 *이번 출동 안에* 부숴야 해. 못 부수면 다음 출동엔 체력이 다시 가득 차. 치다 보면 비싼 파편도 떨어지고."),
                        Loc.T("yoon|부수면 바로 다음 행성으로 넘어가. 처음 깨면 그 행성은 *계속 열려 있고*, 코어 하나랑 보너스도 줘.") } },
                    { "chain", new[] {
                        Loc.T("yoon|연쇄 봤어? 부서진 조각이 옆 잔해를 또 부수는 거야."),
                        Loc.T("yoon|연쇄가 길수록 값에 *배수*가 붙어. 30 · 80 · 200을 넘을 때 화면이 번쩍이는 게 그거야."),
                        Loc.T("yoon|*옆에 다른 잔해가 있는 걸* 노려. 연쇄가 붙으면 한 방이 수십 방 값을 한다.") } },
                    { "b1", new[] { Y(1),
                        Loc.T("yoon|첫 청구서를 제때 갚는 사람, 생각보다 적어."),
                        Loc.T("yoon|다음은 *할부금 1차*. 이제부터가 진짜 빚이야.") } },
                    { "voy1", new[] { Loc.T("yoon|관문이 무너졌네. 이제 *{P}*까지 열렸어. 다음 출동부터는 거기까지 쭉 가도 돼.") } },   // 🚀 11-13 첫 관문 붕괴 · 처음 한 번 ({P} = 가장 먼 열린 행성)
                    { "voy2", new[] { Loc.T("go|새 행성에 닿았다고? 정비고 가 봐. 새 칸이 열려 있을 거다.") } },        // 첫 행성 도착 · 처음 한 번
                    { "voy3", new[] { Loc.T("yoon|행성이 멀수록 잔해 값이 몇 배씩 뛰어. 대신 관문도 단단해지고.") } },   // 둘째 행성 도착 · 처음 한 번
                    { "voy1", new[] { Loc.T("yoon|관문이 무너졌네. 이제 *{P}*까지 열렸어. 다음 출동부터는 거기까지 쭉 가도 돼.") } },   // 🚀 11-13 첫 관문 붕괴 · 처음 한 번 ({P} = 가장 먼 열린 행성)
                    { "voy2", new[] { Loc.T("go|새 행성에 닿았다고? 정비고 가 봐. 새 칸이 열려 있을 거다.") } },        // 첫 행성 도착 · 처음 한 번
                    { "voy3", new[] { Loc.T("yoon|행성이 멀수록 잔해 값이 몇 배씩 뛰어. 대신 관문도 단단해지고.") } },   // 둘째 행성 도착 · 처음 한 번
                    { "b2", new[] { Y(2),
                        Loc.T("yoon|…요즘 청소선이 부쩍 늘었어. 궤도가 그만큼 더러워졌다는 거지.") } },
                    { "b3", new[] { Y(3),
                        Loc.T("go|어이, 청소부. 오늘 주운 고물 좀 봐라."),
                        Loc.T("go|전부 *케슬러 발사* 딱지야. 만든 지 1년도 안 된 위성이 벌써 고철이라니."),
                        Loc.T("go|…튼튼하게 만들 생각이 없는 거지. 부서져야 또 쏘니까.") } },
                    { "b4", new[] { Y(4),
                        Loc.T("anc|궤도일보 서 기자예요. 대표님, 잠깐 통화 되세요?"),
                        Loc.T("anc|케슬러 발사 위성이 *설계 수명의 절반*도 못 버틴다는 제보가 또 들어왔어요."),
                        Loc.T("anc|증거가 없어서 아직 기사로는 못 써요. 궤도에서 이상한 걸 보시면 꼭 알려 주세요.") } },
                    { "b6", new[] { Y(6),
                        Loc.T("yoon|여섯 장째 갚는 분한테 반말하기가 좀 그러네요."),   // 11-14 청구서 15장 — 보험료가 여섯째
                        Loc.T("yoon|앞으로는 *대표님*이라고 부를게요.") } },
                    { "b8", new[] { Y(8),
                        Loc.T("yoon|그리고 대표님. 이건 제 혼잣말인데요."),
                        Loc.T("yoon|이번 분기에 케슬러 발사가 위성을 *두 배로* 쏜대요. 싸구려 부품으로."),
                        Loc.T("yoon|쓰레기가 늘면 청소선이 더 필요하고, 청소선이 늘면 대출도 늘죠. …저희 그룹은 *양쪽에서* 다 벌어요."),
                        Loc.T("yoon|못 들은 걸로 해 주세요. 저는 창구 직원일 뿐이니까.") } },
                    { "b10", new[] { Y(10),
                        Loc.T("han|대표님, 한 주임이에요! 케슬러 금융 소식 들으셨어요?"),
                        Loc.T("han|청소선 대출이 늘 때마다 오른대요. *쓰레기가 많을수록 돈 버는 회사*라니, 웃기죠?"),
                        Loc.T("han|…웃으면 안 되나? 헤헤.") } },
                    { "b11", new[] { Y(11),
                        Loc.T("anc|대표님, 서 기자예요. 케슬러 쪽에서 취재를 막고 있어요."),
                        Loc.T("anc|*발사 기록*만 있으면 되는데… 쉽지 않네요. 그래도 끝까지 파 볼게요.") } },
                    { "b12", new[] { Y(12),
                        Loc.T("yoon|그리고… 위에서 대표님을 *주시하고* 있어요. 조용히 갚기만 하시면 아무 일 없을 거예요."),
                        Loc.T("yoon|…라고 전하라더군요. 전 전했습니다.") } },
                    { "b13", new[] { Y(13),
                        Loc.T("go|청소부! 이거 봐라. 심우주에서 건진 *발사 기록 칩*이다."),
                        Loc.T("go|케슬러 발사가 일부러 약하게 만든 설계도가 통째로 들어 있어."),
                        Loc.T("go|이걸 누구한테 줄지는 네가 정해라. 난 고물상이지 기자가 아니거든.") } },
                    { "b14", new[] { Y(14),
                        Loc.T("yoon|대표님이 칩을 가지고 계신 거, 알고 있어요."),
                        Loc.T("yoon|…걱정 마세요. 저도 이제 *어느 편인지* 정했으니까.") } },
                    { "b15", new[] { Y(15),
                        Loc.T("yoon|이건 창구 직원 말고, 제 이름으로 드리는 거예요. *케슬러 발사 내부 문서*."),
                        Loc.T("yoon|고 영감님 칩이랑 같이 보면… 1면에 실을지는 대표님이 정하세요."),
                        Loc.T("anc|궤도일보 호외입니다! *케슬러 그룹, 궤도 사업 전면 철수!*"),
                        Loc.T("yoon|…저도 오늘부로 그만둬요. 다음엔 창구 말고, 궤도에서 봬요.") } },
                };
                return scenes;
            }
        }

        readonly List<string> dlgQueue = new List<string>();                   // 조종실로 돌아오면 차례로
        public void SawEvent(int k)
        {   // ⚡ 11-08 사장님 「대충돌 대사도 너무 늦게」 — 출동 뒤 조종실 대사 대신, 처음 일어난 그 순간 출동 화면 위 안내 띠로 바로 (한 번만)
            string id = "ev" + k; if (k == 4 && !sim.DetOn) id = "ev4b";   // 🗣 11-04 폭탄 위성은 「기폭 장치」 칸을 사야 나온다
            if (sim.M.flags.Contains("dlg:" + id)) return;
            sim.M.flags.Add("dlg:" + id); dlgQueue.Remove(id);
            string tip = id == "ev0" ? Loc.T("연료 보급선 · 연료통을 부수면 연료 충전")
                : id == "ev1" ? Loc.T("충돌 사고 · 파편 30개 · 흩어지기 전에 뭉친 곳을 쏘면 연쇄")
                : id == "ev2" ? Loc.T("파편 폭풍 · 화물선이 지나가는 길을 겨눠 쏘기")
                : id == "ev3" ? Loc.T("금고 호송대 · 놓치기 전에 금고를 부수면 큰돈")
                : id == "ev4" ? Loc.T("대충돌 · 파편 60개 + 폭탄 위성 · 폭탄 위성을 쏘면 주변이 한꺼번에")
                : Loc.T("대충돌 · 파편 60개 · 뭉친 곳을 쏘면 연쇄 대박");
            Guide(tip);
        }
        public void SawChain() { if (!sim.M.flags.Contains("dlg:chain") && !dlgQueue.Contains("chain")) dlgQueue.Add("chain"); }
        string dlgId, dlgPend; int dlgI; float dlgShown, dlgFullT, dlgAge, dlgPendT, dlgGap; bool dlgLog;
        Rect dlgSkipR, dlgLogR; GUIStyle dlgText; static Texture2D dlgShade;
        public bool DlgOn => dlgId != null;
        /// <summary>11-04 사장님 「NPC 대사 나올 때 사운드」 — 글자가 찍힐 때 짧은 소리 · 윤 대리 기준으로 고 영감은 낮게 · 한 주임은 높게</summary>
        static float TalkPitch(string who) => who == "go" ? 0.74f : who == "han" ? 1.22f : who == "anc" ? 1.1f : 1f;
        static void TalkBlip(string who, float gap = 0.085f) => OrbitSfx.PlayAt("talk", 0.32f, TalkPitch(who) * Random.Range(0.97f, 1.03f), gap);
        public void TestDlg(string id) => DlgStart(id, true);          // 에디터 시험용
        public void TestDlgEnd() { if (dlgId != null) DlgEnd(); }       // 에디터 시험용 — 대화 닫기 (안내 탭 캡처)
        public void TestDlgLog(bool on) { if (dlgId != null) dlgLog = on; }   // 에디터 시험용 — 「기록」 창
        public void TestDlgLine(int i) { if (dlgId != null) { dlgI = Mathf.Clamp(i, 0, Scenes[dlgId].Length - 1); dlgShown = 9999; } }   // 에디터 시험용 — 그 줄을 다 보인 채로
        public int TestDlgCount => dlgId != null ? Scenes[dlgId].Length : 0;

        void DlgStart(string id, bool force = false)
        {
            if (!Scenes.ContainsKey(id)) return;
            string f = "dlg:" + id;
            if (!force && sim.M.flags.Contains(f)) return;
            if (!sim.M.flags.Contains(f)) sim.M.flags.Add(f);
            if (id == "voy1") dlgPlanet = SweepSim.Orbits[SweepSim.OrbitOrder[Mathf.Clamp(sim.Frontier, 0, SweepSim.OrbitOrder.Length - 1)]].name;
            dlgId = id; dlgI = 0; dlgShown = 0; dlgAge = 0; dlgLog = false; dlgFullT = 0;
            OrbitSfx.Play("tick", 0.6f, 0.02f, 0f);
        }
        void DlgEnd() { var was = dlgId; dlgId = null; dlgLog = false; dlgGap = was == "pro" || was == "re1" ? 0f : 0.8f; if (was == "pro2") TutChainBegin(); game.Save(); }   // 10-25 사장님 「대화가 한번에 몰아서 따따딱」 — 다음 장면은 한숨 쉬고

        static string DlgWhoOf(string ln) { int p = ln.IndexOf('|'); return p < 0 ? "yoon" : ln.Substring(0, p); }
        static string dlgPlanet;                                                // voy1 의 {P} = 가장 먼 열린 행성 이름
        static string DlgTextOf(string ln) { int p = ln.IndexOf('|'); string s = p < 0 ? ln : ln.Substring(p + 1); return dlgPlanet != null && s.Contains("{P}") ? s.Replace("{P}", dlgPlanet) : s; }
        static int DlgLen(string t) { int n = 0; foreach (char ch in t) if (ch != '*') n++; return n; }
        // 10-10 낱말 단위 줄바꿈 — 상자가 알아서 줄을 바꾸면 한국어가 낱말 가운데서 끊긴다(「새 / 로고침」). 다 보인 문장으로 미리 줄을 정하고(빈칸 → 줄바꿈, 글자 수 그대로) 한 글자씩 드러낸다
        GUIStyle dlgMeasure; string dlgWrapSrc; float dlgWrapW; string dlgWrapOut;
        string DlgWrap(string t, float w)
        {
            if (t == dlgWrapSrc && w == dlgWrapW) return dlgWrapOut;
            if (dlgMeasure == null) dlgMeasure = new GUIStyle(dlgText) { wordWrap = false, richText = false };
            var sb = new System.Text.StringBuilder(); string line = "";
            foreach (var word in t.Split(' '))
            {
                string wp = word.Replace("*", ""), tp = line.Length == 0 ? wp : line + " " + wp;
                if (line.Length > 0 && dlgMeasure.CalcSize(new GUIContent(tp)).x > w) { sb.Append('\n').Append(word); line = wp; }
                else { if (sb.Length > 0) sb.Append(' '); sb.Append(word); line = tp; }
            }
            dlgWrapSrc = t; dlgWrapW = w; dlgWrapOut = sb.ToString();
            return dlgWrapOut;
        }
        static string revT, revHex, revOut; static int revN = -1;           // 바로 전 결과 — 글자 수가 그대로면 GUI 이벤트마다 다시 만들지 않는다 (11-09 GPT)
        static string DlgReveal(string t, string hex, int n)
        {   // 한 글자씩 — *강조*는 색 태그로 바꾸고, 열린 채로 끊기면 닫아 준다
            if (n == revN && string.Equals(t, revT) && string.Equals(hex, revHex)) return revOut;
            revT = t; revHex = hex; revN = n; revOut = DlgRevealBuild(t, hex, n); return revOut;
        }
        static string DlgRevealBuild(string t, string hex, int n)
        {
            var sb = new System.Text.StringBuilder(); bool open = false; int k = 0;
            foreach (char ch in t)
            {
                if (ch == '*') { sb.Append(open ? "</color>" : "<color=" + hex + ">"); open = !open; continue; }
                if (k >= n) break;
                sb.Append(ch); k++;
            }
            if (open) sb.Append("</color>");
            return sb.ToString();
        }

        // 언제 뜨나 — 방에 처음 들어갈 때 한 번 · 청구서를 갚고 조종실로 돌아왔을 때 (출동 중 · 로비 · 결산 화면엔 안 뜬다)
        // 🗨 10-10 사장님 「조종실을 지나갈 때마다 NPC 가 말한다」 — 밀린 대사는 출동에서 돌아와 조종실에 왔을 때만 (방을 오가는 길엔 안 나옴)
        bool dlgWindow, merchGreeted; int dlgLastFlow = -1;
        // 💬 10-25 사장님 「조종실을 안 들르고 계속 출동하면 대사가 쌓였다가 한꺼번에」 → 출동 뒤 대사(사건 · 연쇄 · 연료 · 관문)는 그 판 결산 화면에서 바로 (결산 숫자가 다 오른 뒤 · 증서 · 상환 명세서 · 뉴스가 닫힌 뒤)
        // 💬 11-07 사장님 「출동 끝나고 나오는 대사가 늦게 · 틈을 두고 나와 방해」 → 결산 숫자를 기다리지 않고 결과 화면이 뜨자마자
        bool DlgNow => !OfferUp && !hireOpen && openT < 0 && (flow == 2 && dlgWindow || flow == 1 && !RpMiniOn && !newsOpen && !loanOpen && !lottoOpen);
        /// <summary>🧭 첫 출동 안내 — 1 = 정비고 탭 깜빡 · 2 = 증권 탭 깜빡 · 0 = 없음</summary>
        int TourStage => sim.M.flags.Contains("tour:bay") && !sim.M.flags.Contains("dlg:bay") ? 1 : sim.M.flags.Contains("tour:stock") && !sim.M.flags.Contains("tour:done") ? 2 : 0;
        void DlgTriggers()
        {
            if (dlgLastFlow != flow) { if (flow == 2 && (dlgLastFlow <= 1)) dlgWindow = true; else if (flow != 2) dlgWindow = false; dlgLastFlow = flow; }
            if (dlgGap > 0) { dlgGap -= Time.unscaledDeltaTime; return; }
            if (dlgId != null || tutId != null || lobby || !sim.R.over || sim.M.careerOpen || settingsOpen || lottoOpen || loanOpen) return;   // 10-19 Y1 설정 창 위에 대사가 겹쳐 떴다
            if (dlgPend != null)
            {
                dlgPendT -= Time.unscaledDeltaTime;
                if (dlgPendT <= 0 && (sim.M.won || flow == 2 && !OfferUp) && paidT <= 0) { var p = dlgPend; dlgPend = null; DlgStart(p, true); }   // 10-31 dlgWindow 를 뺌 — 정비고에서 납부하고 돌아오면 창이 안 열려 여기서 멈춰 뒤 대사 · 상인 인사까지 다 막혔다
                return;
            }
            if (sim.M.won) return;
            if (TutChain && sim.S.runs > 0) sim.M.flags.Remove("tour:chain");
            else if (TutChain && flow == 2 && tutId == null && !OfferUp) { if (sim.M.flags.Contains("dlg:bay")) sim.M.flags.Remove("tour:chain"); else GoFlow(3); return; }   // 🎓 11-04 이어 보기 도중 껐다 켜면 조종실로 돌아와 설명 없이 출동할 수 있었다
            if (HireTrigger()) return;                                          // ✍ 새 회사 — 할부 계약서부터 (10-02)
            if (DlgNow && dlgQueue.Count > 0) { var q = dlgQueue[0]; dlgQueue.RemoveAt(0); DlgStart(q); return; }
            if (DlgNow && sim.S.runs > 0) DlgStart("fuel");
            if (dlgId == null && DlgNow && sim.S.runs >= 2 && sim.HasGate) DlgStart("gate");   // 🛰 11-08 사장님 「관문 말하는 게 너무 늦어」 — 깰 수 있을 때(청구서 뒤)가 아니라 둘째 판 뒤에 (첫 판 뒤는 다른 설명이 많다)
            if (dlgId == null && DlgNow && sim.Frontier >= 1) DlgStart("voy1");                          // 🚀 11-13 첫 관문을 깬 뒤 · 처음 한 번 (플래그 dlg:voy1)
            if (dlgId == null && DlgNow && (sim.S.voyageArrivalMask & 2) != 0) DlgStart("voy2");          // 첫 행성 도착
            if (dlgId == null && DlgNow && (sim.S.voyageArrivalMask & 4) != 0) DlgStart("voy3");          // 둘째 행성 도착
            if (dlgId == null && DlgNow && sim.Frontier >= 1) DlgStart("voy1");                          // 🚀 11-13 첫 관문을 깬 뒤 · 처음 한 번 (플래그 dlg:voy1)
            if (dlgId == null && DlgNow && (sim.S.voyageArrivalMask & 2) != 0) DlgStart("voy2");          // 첫 행성 도착
            if (dlgId == null && DlgNow && (sim.S.voyageArrivalMask & 4) != 0) DlgStart("voy3");          // 둘째 행성 도착
            if (dlgId == null && flow == 2 && dlgWindow && sim.S.runs > 0 && sim.M.company <= 1 && !sim.M.flags.Contains("tour:bay") && !sim.M.flags.Contains("dlg:bay")) { sim.M.flags.Add("tour:bay"); DlgStart("tour1"); }   // 첫 회사만 (오래 한 저장에 「첫 출동 수고했어」가 떴다)   // 🧭 첫 출동 뒤 — 정비고부터
            if (dlgId != null) return;
            if (newsOpen && !sim.M.flags.Contains("dlg:news")) DlgStart("news");   // 10-31 정비고에서 신문을 열면 아래 flow 3 에 걸려 영영 안 나왔다
            else if (flow == 3) { if (!sim.M.flags.Contains("dlg:bay")) TutStart("bay"); }   // 🎓 11-04 대사 5줄 → 직접 해 보는 튜토리얼   // 🧭 정비고 첫 설명 (10-19 소감 7)
            else if (flow == 5 && sim.S.merchant && sim.ShopOpen) DlgStart("shop");
        }
        /// <summary>10-31 새 게임 — 지난 회사에서 밀린 대사 · 무전이 새 회사로 넘어오지 않게</summary>
        public void DlgReset() { dlgQueue.Clear(); dlgPend = null; dlgId = null; dlgGap = 0; dlgLog = false; radioPending = false; radioT = 0; radioLine = null; }

        bool DlgUpdate(Keyboard kb)
        {
            if (dlgId == null) return false;
            float dt = Time.unscaledDeltaTime; dlgAge += dt;
            var lines = Scenes[dlgId];
            string t = DlgTextOf(lines[dlgI]);
            if (dlgShown < DlgLen(t)) { dlgShown += dt * 32; var vis = t.Replace("*", ""); int ci = Mathf.Clamp(Mathf.FloorToInt(dlgShown), 0, vis.Length - 1); if (!char.IsWhiteSpace(vis[ci])) TalkBlip(DlgWhoOf(lines[dlgI])); } else dlgFullT += dt;
            if (dlgAge < 0.6f) return true;                                    // 방에 들어온 그 클릭이 첫 줄을 넘기지 않게 (10-25 0.25 → 0.6 · 쏘던 연타가 이어졌다)
            bool adv = false;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame && !kb.altKey.isPressed) adv = true;
                if (kb.escapeKey.wasPressedThisFrame && dlgLog) dlgLog = false;
            }
            var ms = Mouse.current;
            if (ms != null)
            {
                var mp = ms.position.ReadValue(); var gp = new Vector2(mp.x / scale, (Screen.height - mp.y) / scale - oy);
                if (ms.leftButton.wasPressedThisFrame)
                {   // 10-25 「누르고 있으면 빨리」 뺐다 — 쏘던 손 그대로 대사가 몰아서 넘어갔다 · 한 번 누를 때 한 줄
                    if (dlgSkipR.Contains(gp)) { OrbitSfx.Play("tick", 0.5f); DlgEnd(); return true; }
                    if (dlgLogR.Contains(gp)) { dlgLog = !dlgLog; OrbitSfx.Play("tick", 0.4f); return true; }
                    adv = true;
                }
            }
            if (adv) DlgAdvance();
            return true;
        }

        void DlgAdvance()
        {
            if (dlgId == null) return;
            if (dlgLog) { dlgLog = false; return; }
            var lines = Scenes[dlgId];
            int total = DlgLen(DlgTextOf(lines[dlgI]));
            if (dlgShown < total) { dlgShown = total; dlgFullT = 0; return; }
            if (dlgFullT < 0.35f) return;                                      // 다 보인 줄은 잠깐은 머문다 — 두 번 빨리 눌러 한 줄을 못 읽고 지나갔다
            dlgI++; dlgShown = 0; dlgFullT = 0;
            if (dlgI >= lines.Length) DlgEnd();
            else OrbitSfx.Play("tick", 0.35f, 0.02f, 0f);
        }

        static Texture2D DlgFace(DlgWho w, int i)
        {
            if (w.tex == null) { w.tex = new Texture2D[w.path.Length]; for (int k = 0; k < w.path.Length; k++) w.tex[k] = Resources.Load<Texture2D>(w.path[k]); }
            return w.tex[Mathf.Clamp(i, 0, w.tex.Length - 1)] ?? w.tex[0];
        }

        void DlgDraw()
        {
            if (dlgId == null) return;
            var lines = Scenes[dlgId];
            string ln = lines[dlgI], t = DlgTextOf(ln); var w = Who[DlgWhoOf(ln)];
            ColorUtility.TryParseHtmlString(w.hex, out var c);
            int total = DlgLen(t); bool talking = dlgShown < total;
            if (dlgText == null) dlgText =new GUIStyle(label) { fontSize = 18, wordWrap = true, richText = true, alignment = TextAnchor.UpperLeft };
            dlgText.normal.textColor = new Color(0.91f, 0.93f, 0.95f);

            // 뒤를 조금 어둡게 — 아래로 갈수록 진하게
            if (dlgShade == null)   // 10-26 띠 12개를 1px 겹쳐 그려 겹친 줄이 가로줄로 보였다 → 한 장 그러데이션
            {
                dlgShade = new Texture2D(1, 64, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 64; y++) dlgShade.SetPixel(0, y, new Color(1, 1, 1, 0.22f + 0.55f * (1 - y / 63f)));
                dlgShade.Apply();
            }
            GUI.color = new Color(0.02f, 0.03f, 0.05f, 1); GUI.DrawTexture(new Rect(0, 0, vw, RefH), dlgShade);
            float bw = Mathf.Min(900, vw - 40), bh = 132, bx = vw / 2 - bw / 2, by = RefH - bh - 16;
            var box = new Rect(bx, by, bw, bh);
            if (Event.current.type == EventType.Repaint) ScreenOverlay.CalmHere(box);   // 🖥 11-09 대사창 안쪽은 CRT 줄을 약하게

            // 초상화 — 상자 위 왼쪽에 걸쳐 선다 · 말하는 동안 살짝 들썩 (서 기자는 입도 움직인다)
            var face = DlgFace(w, talking ? Mathf.FloorToInt(Time.unscaledTime * 7) % 2 : 0);
            float bob = talking && !reduceMotion ? (Mathf.FloorToInt(Time.unscaledTime * 6) % 2) * 2 : 0;
            if (face != null) { GUI.color = Color.white; GUI.DrawTexture(new Rect(bx + 16, by - 124 - bob, 128, 128), face); }

            GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.96f); GUI.DrawTexture(box, white); Frame(box, c, 2); GUI.color = Color.white;

            // 이름표
            string nm = "<size=15><b><color=#11151d>" + w.name + "</color></b></size>  <size=11><color=#2a2f3a>" + w.sub + "</color></size>";
            float nw = label.CalcSize(new GUIContent(nm)).x + 26;
            var nr = new Rect(bx + 164, by - 26, nw, 26);
            GUI.color = c; GUI.DrawTexture(nr, white); GUI.color = Color.white;
            Lbl(new Rect(nr.x + 13, nr.y + 3, nw, 22), nm, label);

            // 대사
            Lbl(new Rect(bx + 24, by + 18, bw - 64, bh - 40), DlgReveal(DlgWrap(t, bw - 70), w.hex, Mathf.FloorToInt(dlgShown)), dlgText);
            Lbl(new Rect(bx + 24, by + bh - 24, 120, 18), "<size=11><color=#5f6878>" + (dlgI + 1) + " / " + lines.Length + "</color></size>", label);
            if (!talking && (reduceMotion || Mathf.FloorToInt(Time.unscaledTime * 2.2f) % 2 == 0))
                Lbl(new Rect(box.xMax - 40, by + bh - 30, 24, 24), "<size=16><color=" + w.hex + ">▼</color></size>", center);

            // 기록 · 건너뛰기
            dlgLogR = new Rect(box.xMax - 190, by + bh - 28, 60, 22); dlgSkipR = new Rect(box.xMax - 130, by + bh - 28, 90, 22);   // 11-01 창 위에 떠서 뒤 판에 걸쳤다 — 창 안 아래 줄로
            Lbl(dlgLogR, "<size=11><color=#8a93a3>" + (dlgLog ? Loc.T("기록 닫기") : Loc.T("기록")) + "</color></size>", center);   // 11-09 두 줄 그리려고 매번 배열을 만들던 것 → 바로 두 번
            Lbl(dlgSkipR, "<size=11><color=#8a93a3>" + Loc.T("건너뛰기 ▸▸") + "</color></size>", center);
            if (dlgLog)
            {
                var lr = new Rect(bx + 152, 60, Mathf.Min(720, bw - 152), by - 110);   // 10-26 가운데(vw/2-360)였을 때 왼쪽 아래 모서리가 초상화 얼굴을 덮었다 — 초상화 오른쪽부터
                GUI.color = new Color(0.03f, 0.04f, 0.06f, 0.97f); GUI.DrawTexture(lr, white); Frame(lr, new Color(0.3f, 0.34f, 0.42f), 1); GUI.color = Color.white;
                Lbl(new Rect(lr.x + 18, lr.y + 10, 400, 20), Loc.T("<size=12><color=#8a93a3>기록 · 이 장면에서 지나간 대사 · 누르면 닫힘</color></size>"), label);
                var sb = new System.Text.StringBuilder();
                for (int i = Mathf.Max(0, dlgI - 7); i <= dlgI; i++) { var ww = Who[DlgWhoOf(lines[i])]; sb.Append("<color=" + ww.hex + ">" + ww.name + "</color>  " + DlgTextOf(lines[i]).Replace("*", "") + "\n\n"); }
                var ls = Re(ref stDlgLog, dlgText); ls.fontSize = 14;
                Lbl(new Rect(lr.x + 18, lr.y + 36, lr.width - 36, lr.height - 46), sb.ToString(), ls);
            }
        }
    }
}
