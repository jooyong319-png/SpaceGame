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

        // 「누구|대사」 — *별표 사이*는 말하는 사람 색으로
        static Dictionary<string, string[]> scenes; static bool scenesEn;   // 🌐 만든 때의 언어 — 바뀌면 다시 만든다 (09-28 사장님 「대사 안 바뀌는데?」)
        static Dictionary<string, string[]> Scenes
        {
            get
            {
                if (scenes != null && scenesEn == Loc.En) return scenes;
                scenesEn = Loc.En;
                scenes = new Dictionary<string, string[]>
                {
                    { "pro", new[] { Loc.T("yoon|케슬러 금융 윤 대리, 네 청소선 할부 담당이다."), Loc.T("yoon|청구서는 열다섯 장이고 대출로 빌린 돈은 따로 갚아야 한다.") } },
                    { "pro2", new[] { Loc.T("yoon|사은품은 공짜 복권 세 장이다."), Loc.T("yoon|출동하면 자동으로 쏘고 V를 누르면 직접 쏠 수 있다."), Loc.T("yoon|첫 청구서는 연료비다."), Loc.T("yoon|출동은 지구에서 시작한다."), Loc.T("yoon|출동 전에 정비고부터 둘러보면 된다.") } },   // 🎓 11-04 끝나면 정비고 → 증권 튜토리얼로 이어진다
                    { "re1", new[] { Loc.T("yoon|같은 배와 같은 조건으로 도장만 새로 받는다.") } },          // ✍ 파산 뒤 새 회사 — 계약서 앞
                    { "re2", new[] { Loc.T("yoon|사은품은 이번에도 공짜 복권 세 장이다.") } },   // 계약서 뒤
                    // 🧭 10-19 사장님 소감 6 · 7 · 9 — 첫 출동 뒤 정비고 → 증권 → 출동 안내 · 정비고 첫 설명 · 상인 온 날 가게부터
                    { "tour1", new[] { Loc.T("yoon|번 오르브는 정비고에서 쓰면 된다."), Loc.T("yoon|다음 청구서에 낼 몫은 남겨 둬야 한다.") } },
                    { "bay", new[] { Loc.T("go|정비고에서 주포와 보조 무기를 키운다."), Loc.T("go|카드를 고르고 구매를 누르면 된다."), Loc.T("go|궤도 포격은 화성에서 구매가 열린다."), Loc.T("go|전자 채찍은 소행성대에서 구매가 열린다."), Loc.T("go|기뢰는 케레스에서 구매가 열린다.") } },
                    { "merch", new[] { Loc.T("go|떠돌이 상인은 두 판 동안 머문다.") } },
                    { "shop", new[] { Loc.T("go|고물상에서 배에 맞는 부품을 고르면 된다."), Loc.T("go|관문 폭약은 다음 출동의 관문 피해를 높인다."), Loc.T("go|보급품은 다음 출동에 자동으로 쓰인다.") } },
                    { "news", new[] { Loc.T("anc|궤도일보 서 기자입니다."), Loc.T("anc|조종실 오른쪽 위 모니터에서 지난 기사를 볼 수 있습니다.") } },
                    { "fuel", new[] { Loc.T("yoon|주포를 쏘거나 기다리는 동안 연료가 줄어든다."), Loc.T("yoon|전탄 발사에는 추가 연료가 들지 않는다.") } },
                    { "ev0", new[] { Loc.T("anc|연료 보급선의 연료통을 부수면 연료가 찹니다.") } },
                    { "ev1", new[] { Loc.T("anc|충돌 사고의 파편이 흩어지기 전에 모인 곳을 쏘면 됩니다.") } },
                    { "ev2", new[] { Loc.T("anc|파편 폭풍에서는 화물선이 지나가는 길을 겨누면 됩니다.") } },
                    { "ev3", new[] { Loc.T("anc|금고 호송대가 지나가기 전에 금고를 부수면 됩니다.") } },
                    { "ev4", new[] { Loc.T("anc|대충돌로 나온 폭탄 위성이 터지면 주변 잔해도 부서집니다.") } },
                    { "ev4b", new[] { Loc.T("anc|대충돌로 나온 파편이 모인 곳을 쏘면 연쇄가 붙습니다.") } },
                    { "gate", new[] { Loc.T("yoon|관문을 부수면 다음 행성으로 간다."), Loc.T("yoon|방어막은 표시된 청구서를 내면 풀린다."), Loc.T("yoon|관문은 직접 겨눠야 잘 부서진다."), Loc.T("yoon|첫 돌파 보상은 코어 두 개와 인양권이다.") } },
                    { "chain", new[] { Loc.T("yoon|부서진 조각이 옆 잔해를 부수면 연쇄다."), Loc.T("yoon|연쇄가 길수록 잔해 값에 배수가 붙는다.") } },
                    { "b1", new[] { Loc.T("yoon|연료비는 끝났고 다음은 첫 할부금이다.") } },
                    { "voy1", new[] { Loc.T("yoon|관문을 무너뜨려 {P} 항로가 열렸다.") } },   // 🚀 11-13 첫 관문 붕괴 · 처음 한 번 ({P} = 가장 먼 열린 행성)
                    { "voy2", new[] { Loc.T("go|드론 두 대는 예약만 했고 아직은 네 손으로 벌 차례다.") } },        // 첫 행성 도착 · 처음 한 번
                    { "voy3", new[] { Loc.T("yoon|먼 행성일수록 잔해 값과 관문 체력이 오른다.") } },   // 둘째 행성 도착 · 처음 한 번
                    { "b2", new[] { Loc.T("yoon|첫 할부금 다음은 궤도 사용료다.") } },
                    { "b3", new[] { Loc.T("yoon|궤도 사용료 납부로 주포 형태 개조가 허가됐다.") } },
                    { "b4", new[] { Loc.T("anc|케레스 광구의 담보권자도 케슬러 금융입니다.") } },
                    { "b6", new[] { Loc.T("yoon|대표님, 앞으로는 제가 그렇게 부르겠습니다.") } },
                    { "b8", new[] { Loc.T("yoon|저희 그룹은 쓰레기를 만들 때도 치울 때도 돈을 법니다.") } },
                    { "b10", new[] { Loc.T("anc|대표님 회사의 법인세 납부도 기사에 남깁니다.") } },
                    { "b11", new[] { Loc.T("anc|케슬러가 취재를 막아도 확인한 기록은 남깁니다.") } },
                    { "b12", new[] { Loc.T("yoon|조용히 갚으라는 상부의 말을 전달합니다.") } },
                    { "b13", new[] { Loc.T("go|발사 기록 칩은 찾았으니 공개 여부는 네가 정하면 된다.") } },
                    { "b14", new[] { Loc.T("yoon|대표님, 이번 귀환 요청은 제 개인적인 부탁입니다.") } },
                    { "b15", new[] { Loc.T("yoon|청소선 소유자는 이제 주식회사 궤도 청소부입니다."), Loc.T("go|이제 이 배가 잘되면 네 덕이다.") } },
                    { "b5", new[] { Loc.T("yoon|광구 임차료까지 받았으니 다음은 보험료다.") } },
                    { "b7", new[] { Loc.T("anc|발사와 보험과 금융이 같은 건물에 있습니다.") } },
                    { "b9", new[] { Loc.T("yoon|운송 면허료 납부를 확인했습니다.") } },
                    { "st1118_earth", new[] { Loc.T("go|오늘은 작은 조각 열 개부터 주우면 된다.") } },
                    { "st1118_moon_vault", new[] { Loc.T("go|이번엔 금고 하나에 조준을 모으면 된다.") } },
                    { "st1118_mars", new[] { Loc.T("go|화성부터 궤도 포격을 살 수 있지만 주포 형태는 청구서 세 장 뒤다.") } },
                    { "st1118_rover", new[] { Loc.T("anc|저 탐사차에도 케슬러 발사 상표가 보입니다.") } },
                    { "st1118_form_buy", new[] { Loc.T("go|이제 네 손에 맞춘 주포로 벌 차례다.") } },
                    { "st1118_belt", new[] { Loc.T("go|전자 채찍도 열렸으니 보조 무기 자리를 살펴보면 된다.") } },
                    { "st1118_ore", new[] { Loc.T("anc|광석에 붙은 담보 번호도 영상에 남겼습니다.") } },
                    { "st1118_drone_buy", new[] { Loc.T("go|예약했던 드론이 왔으니 작은 조각부터 맡기면 된다.") } },
                    { "st1118_orb_proc", new[] { Loc.T("go|포격이 떨어진 자리에 일감이 한꺼번에 줄었다.") } },
                    { "st1118_blackhole", new[] { Loc.T("go|블랙홀이 열린 자리부터 지켜보면 된다.") } },
                    { "st1118_whip_proc", new[] { Loc.T("go|채찍이 닿은 무리 쪽으로 조준을 이어 가면 된다.") } },
                    { "st1118_volley", new[] { Loc.T("yoon|전탄 발사에는 추가 연료가 들지 않는다.") } },
                    { "st1118_ceres", new[] { Loc.T("go|케레스에 닿았으니 기뢰도 고를 수 있다.") } },
                    { "st1118_supply", new[] { Loc.T("go|저 보급 기지에서 연료부터 챙기면 된다.") } },
                    { "st1118_mine_proc", new[] { Loc.T("go|기뢰가 터진 자리까지 네 일터가 넓어졌다.") } },
                    { "st1118_jupiter", new[] { Loc.T("anc|추심선이 잔해를 버리는 영상도 확보했습니다.") } },
                    { "st1118_awake_buy", new[] { Loc.T("go|각성 장치는 달았으니 이제 게이지가 찰 차례다.") } },
                    { "st1118_awake_proc", new[] { Loc.T("go|방금 그 한 번이 네 주포의 각성이다.") } },
                    { "st1118_europa", new[] { Loc.T("anc|얼음 속 금고에도 담보 번호가 남아 있습니다.") } },
                    { "st1118_saturn", new[] { Loc.T("go|고리까지 왔으니 네 장비가 맡을 일이 더 많아졌다.") } },
                    { "st1118_titan", new[] { Loc.T("go|저 구름 안의 연료도 누군가의 청구서가 된다.") } },
                    { "st1118_uranus", new[] { Loc.T("anc|금고에 든 것은 돈보다 담보 서류가 많았습니다.") } },
                    { "st1118_neptune", new[] { Loc.T("yoon|이 거리에서도 계약을 지키고 계십니다.") } },
                    { "st1118_kuiper", new[] { Loc.T("anc|회의록에는 쓰레기가 늘수록 대출도 는다고 적혀 있습니다.") } },
                    { "st1118_oort", new[] { Loc.T("anc|추심선 선장도 회사의 투기 지시를 증언했습니다.") } },
                    { "st1118_heliopause", new[] { Loc.T("go|여기까지 고친 배니 마지막까지 손을 놓지 않으면 된다.") } },
                    { "st1118_pressure", new[] { Loc.T("go|압력이 뒤집힌 지금이 전탄을 쓸 때다.") } },
                    { "st1118_interstellar", new[] { Loc.T("go|이제 청구서 한 장과 남은 대출을 확인할 차례다.") } },
                    { "st1118_calibrated", new[] { Loc.T("go|방금 맞춘 조준으로 마지막 일감을 정리하면 된다.") } },
                    { "st1118_loan_left", new[] { Loc.T("yoon|청구서는 끝났고 대출 잔액만 남았습니다.") } },
                    { "st1118_clean_launch", new[] { Loc.T("yoon|이번 출동은 채권자의 지시가 아닙니다.") } },
                    { "st1118_first_shield", new[] { Loc.T("yoon|연료비를 냈으니 이제 첫 관문의 방어막이 풀렸다.") } },
                    { "st1118_form_tease", new[] { Loc.T("yoon|궤도 사용료 납부 뒤 주포 형태 개조 허가가 나온다.") } },
                    { "st1118_form_condition", new[] { Loc.T("go|주포 형태는 화성과 청구서 세 장이 조건이다.") } },
                    { "st1118_one_run", new[] { Loc.T("go|지금은 궤도 사용료만 보고 한 판씩 채우면 된다.") } },
                    { "st1118_gate00", new[] { Loc.T("yoon|저 폐우주정거장이 달로 가는 길을 막고 있다.") } },
                    { "st1118_gate01", new[] { Loc.T("go|저 착륙선도 처음엔 누군가의 새 배였다.") } },
                    { "st1118_gate02", new[] { Loc.T("go|저 엘리베이터를 치우면 광맥으로 가는 길이다.") } },
                    { "st1118_gate03", new[] { Loc.T("anc|저 채굴기에도 같은 금융사의 담보 번호가 있습니다.") } },
                    { "st1118_gate04", new[] { Loc.T("go|돈 받던 거점도 멈추면 우리가 치울 고철이다.") } },
                    { "st1118_gate05", new[] { Loc.T("anc|두 동강 난 화물선에도 청구서는 한 장 더 붙었습니다.") } },
                    { "st1118_gate06", new[] { Loc.T("go|얼음 파던 배가 이제는 길을 막은 얼음 신세다.") } },
                    { "st1118_gate07", new[] { Loc.T("yoon|대표님 앞을 막은 것은 저 얼음 요새입니다.") } },
                    { "st1118_gate08", new[] { Loc.T("anc|연료를 팔던 플랫폼이 마지막까지 통행을 막습니다.") } },
                    { "st1118_gate09", new[] { Loc.T("go|저 모선 너머도 네가 벌어 놓은 항로다.") } },
                    { "st1118_gate10", new[] { Loc.T("yoon|폭풍 관측소 세 곳이 길을 막고 있습니다.") } },
                    { "st1118_gate11", new[] { Loc.T("anc|저 탐사선 너머에서도 기록을 계속 받겠습니다.") } },
                    { "st1118_gate12", new[] { Loc.T("go|저 기지의 매듭은 계약서보다 눈에 잘 보인다.") } },
                    { "st1118_gate13", new[] { Loc.T("yoon|보이저 너머에는 더 이상 관문이 없습니다.") } },
                    { "st1118_collection", new[] { Loc.T("yoon|압류 딱지가 붙은 잔해를 부수면 빚이 줄어든다.") } },
                    { "st1118_clean_return", new[] { Loc.T("anc|궤도 청소부가 자기 배로 마지막 청산 작업을 마쳤습니다."), Loc.T("yoon|다음에는 금융 창구 밖에서 뵙겠습니다.") } },
                    { "st1118_small_target", new[] { Loc.T("go|안 깨지는 로켓은 두고 작은 조각으로 연료비부터 벌면 된다.") } },
                    { "st1118_rover_bay", new[] { Loc.T("go|만든 지 일 년도 안 된 물건이 벌써 고철이다.") } },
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
            if (id.Length > 1 && id[0] == 'b' && int.TryParse(id.Substring(1), out int billScene) && billScene < SweepSim.Bills.Length && sim.S.bill != billScene) return;
            if (id == "st1118_loan_left" && (sim.S.bill < SweepSim.Bills.Length || sim.S.debt <= 0)) return;
            if (id == "b15" && !StoryPaidOff) id = sim.S.debt > 0 ? "st1118_loan_left" : null;
            if (id == "b3" && (!StoryFormsOpen || sim.FormChosen)) return;
            if (id == null || !Scenes.ContainsKey(id)) return;
            string f = "dlg:" + id;
            if (!force && sim.M.flags.Contains(f)) return;
            if (!sim.M.flags.Contains(f)) sim.M.flags.Add(f);
            if (id == "voy1") dlgPlanet = SweepSim.Orbits[SweepSim.OrbitOrder[Mathf.Clamp(sim.Frontier, 0, SweepSim.OrbitOrder.Length - 1)]].name;
            dlgId = id; dlgI = 0; dlgShown = 0; dlgAge = 0; dlgLog = false; dlgFullT = 0;
            OrbitSfx.Play("tick", 0.6f, 0.02f, 0f);
        }
        void DlgEnd() { var was = dlgId; dlgId = null; dlgLog = false; dlgGap = was == "pro" || was == "re1" ? 0f : 0.8f; if (was == "pro2") TutChainBegin(); sim.CheckStoryNews(); game.Save(); }   // 10-25 사장님 「대화가 한번에 몰아서 따따딱」 — 다음 장면은 한숨 쉬고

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
            StoryTick();
            if (dlgLastFlow != flow) { if (flow == 2 && (dlgLastFlow <= 1)) dlgWindow = true; else if (flow != 2) dlgWindow = false; dlgLastFlow = flow; }
            if (dlgGap > 0) { dlgGap -= Time.unscaledDeltaTime; return; }
            if (dlgId != null || tutId != null || lobby || !sim.R.over || sim.M.careerOpen || settingsOpen || lottoOpen || loanOpen) return;   // 10-19 Y1 설정 창 위에 대사가 겹쳐 떴다
            if (dlgPend != null)
            {
                dlgPendT -= Time.unscaledDeltaTime;
                if (dlgPendT <= 0 && (sim.M.won || flow == 2 && !OfferUp) && paidT <= 0) { var p = dlgPend; dlgPend = null; DlgStart(p); }   // 10-31 dlgWindow 를 뺌 — 정비고에서 납부하고 돌아오면 창이 안 열려 여기서 멈춰 뒤 대사 · 상인 인사까지 다 막혔다
                return;
            }
            if (sim.M.won) { if (StorySeen("st1118_clean_return")) sim.CheckStoryNews(); DlgStart("st1118_clean_return"); return; }
            if (StoryPaidOff && !StorySeen("b15")) { DlgStart("b15"); return; }
            sim.CheckStoryNews();   // 11-18 H 상태가 바뀐 뒤 공개 조건이 맞은 기사 (완납 대사 b15 전에는 안 부름 · 완납 기사가 대사를 앞서지 않게)
            if (StoryBay()) return;
            if (TutChain && sim.S.runs > 0) sim.M.flags.Remove("tour:chain");
            else if (TutChain && flow == 2 && tutId == null && !OfferUp) { if (sim.M.flags.Contains("dlg:bay")) sim.M.flags.Remove("tour:chain"); else GoFlow(3); return; }   // 🎓 11-04 이어 보기 도중 껐다 켜면 조종실로 돌아와 설명 없이 출동할 수 있었다
            if (HireTrigger()) return;                                          // ✍ 새 회사 — 할부 계약서부터 (10-02)
            if (DlgNow && dlgQueue.Count > 0) { var q = dlgQueue[0]; dlgQueue.RemoveAt(0); DlgStart(q); return; }
            if (DlgNow && sim.S.runs > 0) DlgStart("fuel");
            if (dlgId == null && DlgNow && sim.S.runs >= 2 && sim.HasGate) DlgStart("gate");   // 🛰 11-08 사장님 「관문 말하는 게 너무 늦어」 — 깰 수 있을 때(청구서 뒤)가 아니라 둘째 판 뒤에 (첫 판 뒤는 다른 설명이 많다)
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
        public void DlgReset() { storyLive.Clear(); storyRun = null; storyBayRun = -1; storyHardRocket = false; dlgQueue.Clear(); dlgPend = null; dlgId = null; dlgGap = 0; dlgLog = false; radioPending = false; radioT = 0; radioLine = null; }

        bool StoryPaidOff => sim.S.bill >= SweepSim.Bills.Length && sim.S.debt <= 0 && sim.CampaignWorkComplete;
        bool StoryFormsOpen => sim.ZoneOpen >= SweepSim.RankOf(SweepSim.OMars) && !sim.FormBillLocked(SweepSim.NodeAt("f_harpoon"));
        readonly List<string> storyLive = new List<string>();
        SweepRun storyRun;
        int storyBayRun = -1;
        bool storyHardRocket;
        bool StorySeen(string id) => sim.M.flags.Contains("dlg:" + id);
        void StoryObserve(string id, bool condition)
        {
            if (condition && !StorySeen(id) && !storyLive.Contains(id)) storyLive.Add(id);
        }
        bool StoryValid(string id)
        {
            if (id.StartsWith("st1118_gate")) return id == "st1118_gate" + sim.Rank.ToString("00") && sim.GateJunk != null;
            if (id == "voy2") return !sim.DronesOn;
            if (id == "st1118_interstellar") return sim.S.bill == SweepSim.Bills.Length - 1;
            if (id == "st1118_earth") return sim.S.bill == 0 && sim.R.broke < 10;
            if (id == "st1118_mars") return !StoryFormsOpen && !sim.FormChosen;
            if (id == "st1118_first_shield") return sim.Rank == 0 && sim.GateJunk != null && sim.GateReady;
            if (id == "st1118_pressure") return sim.R.revLeft > 0 && sim.VolleyReady;
            return true;
        }
        void StoryTick()
        {
            if (lobby || settingsOpen || sim.M.careerOpen || sim.M.endless) return;
            var r = sim.R;
            if (storyRun != r) { storyRun = r; storyLive.Clear(); storyHardRocket = false; }
            if (r.over) return;
            StoryObserve("st1118_clean_launch", r.clean);
            if (!r.clean)
            {
                string[] arrivals = { "st1118_earth", "voy2", "st1118_mars", "st1118_belt", "st1118_ceres", "st1118_jupiter", "st1118_europa", "st1118_saturn", "st1118_titan", "st1118_uranus", "st1118_neptune", "st1118_kuiper", "st1118_oort", "st1118_heliopause", "st1118_interstellar" };
                if (r.legNext < 0 && sim.Rank >= 0 && sim.Rank < arrivals.Length && (sim.M.company <= 1 || sim.Rank > 0)) StoryObserve(arrivals[sim.Rank], true);
                if (sim.GateJunk != null && sim.Rank >= 0 && sim.Rank < 14) StoryObserve("st1118_gate" + sim.Rank.ToString("00"), true);
                StoryObserve("st1118_first_shield", sim.M.company <= 1 && SweepSim.GateBillShield && sim.S.bill > 0 && sim.Rank == 0 && sim.GateJunk != null && sim.GateReady);
                foreach (var j in r.junk)
                {
                    if (j.dead || j.fade < 0.3) continue;
                    StoryObserve("st1118_moon_vault", j.sig == 2);
                    StoryObserve("st1118_rover", j.sig == 3);
                    StoryObserve("st1118_ore", j.sig == 4);
                    StoryObserve("st1118_supply", j.sig == 13);
                    StoryObserve("st1118_collection", j.att == Att.Tag && sim.S.debt > 0);
                    if (j.k == SweepSim.Rocket && j.hp > 0 && j.hp < j.max) storyHardRocket = true;
                }
                StoryObserve("st1118_orb_proc", r.dmgBy[1] > 0);
                StoryObserve("st1118_whip_proc", r.dmgBy[2] > 0);
                StoryObserve("st1118_mine_proc", r.dmgBy[4] > 0);
                StoryObserve("st1118_blackhole", r.holding);
                StoryObserve("st1118_volley", r.volleyT > 0);
                StoryObserve("st1118_awake_proc", r.awakenCount > 0);
                StoryObserve("st1118_pressure", r.revLeft > 0 && sim.VolleyReady);
                StoryObserve("st1118_calibrated", r.calDoneT >= 0);

            }
            if (guideT > 0 || dlgId != null || tutId != null) return;
            while (storyLive.Count > 0)
            {
                string id = storyLive[0]; storyLive.RemoveAt(0);
                if (StorySeen(id) || !StoryValid(id)) continue;
                sim.M.flags.Add("dlg:" + id);
                string line = Scenes[id][0];
                Guide(Who[DlgWhoOf(line)].name + ": " + DlgTextOf(line)); guideT = 3f;
                break;
            }
        }
        bool StoryBay()
        {
            if (flow != 3 || OfferUp || hireOpen || newsOpen || !sim.S.hired || !StorySeen("bay") || storyBayRun == sim.S.runs) return false;
            string id = null;
            if (sim.FormChosen && !StorySeen("st1118_form_buy")) id = "st1118_form_buy";
            else if (StoryFormsOpen && !sim.FormChosen && sim.S.bill >= 3 && !StorySeen("b3")) id = "b3";
            else if (sim.DronesOn && !StorySeen("st1118_drone_buy")) id = "st1118_drone_buy";
            else if (sim.AwkOwned && !StorySeen("st1118_awake_buy")) id = "st1118_awake_buy";
            else if (sim.M.company <= 1 && !StoryFormsOpen && !sim.FormChosen)
            {
                double minutes = (sim.M.playSeconds - sim.S.startedAt) / 60;
                if (sim.S.bill == 0 && storyHardRocket && !StorySeen("st1118_small_target")) id = "st1118_small_target";
                else if (StorySeen("st1118_rover") && !StorySeen("st1118_rover_bay")) id = "st1118_rover_bay";
                else if (sim.S.bill == 2 && !StorySeen("st1118_form_tease")) id = "st1118_form_tease";
                else if (minutes >= 18 && !StorySeen("st1118_form_condition")) id = "st1118_form_condition";
                else if (minutes >= 20 && sim.S.bill == 2 && !StorySeen("st1118_one_run")) id = "st1118_one_run";
            }
            if (id == null) return false;
            storyBayRun = sim.S.runs; DlgStart(id); return true;
        }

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
