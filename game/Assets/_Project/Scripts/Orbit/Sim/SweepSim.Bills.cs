using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🧾 청구서 · 파산 · 경력 · 항로 · 의뢰 · 궤도일보 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ───────────────────────── 청구서 · 파산 · 경력
        public bool PayBill()
        {
            if (!R.over || S.bill >= Bills.Length || S.cash < BillAmount) return false;
            Spend.bill += BillAmount;
            double paidAmount = BillAmount; S.cash -= paidAmount; Audit("bill_paid", -paidAmount);
            FinishBill();
            return true;
        }

        void FinishBill()
        {
            var b = Bills[S.bill];
            S.creditPending += b.credit;
            S.bill++; Audit("bill_finished");                                              // Physical rewards come from regional salvage.
            S.overdue = false; S.overRuns = 0; S.billAmount = -1;
            S.billDue = S.bill < Bills.Length ? Bills[S.bill].due + Lv("e_talk") : 0;
            string nid = S.bill < BillNews.Length ? BillNews[S.bill] : null;
            if (nid != null) AddNews(nid);
            Emit(SwEv.BillPaid, 0, 0, S.bill, 0, b.t + Loc.T(" 납부 완료 · ") + b.perk);
            if (S.bill % MerchantEvery == 0) MerchantDue();                   // 🧳 청구서 두 장마다 상인 · 11-15 다음 판이 끝나면 도착 (SweepSim.Shop.cs)
            CheckClean();
        }

        /// <summary>📍 11-09 진행 기록 — 이 일이 처음이면 총 플레이 분 · 회사 · 판을 남긴다 (회사 기록 history 와 같은 시계 M.playSeconds)</summary>
        public void Mark(string key)
        {
            if (M.milestones == null) M.milestones = new List<Milestone>();
            foreach (var m in M.milestones) if (m.key == key) return;
            M.milestones.Add(new Milestone { key = key, minutes = M.playSeconds / 60, company = M.company, run = S.runs });
        }
        public bool Bankrupt()
        {
            if (!R.over || !CanBankrupt) return false;
            if (S.endFail) { M.endless = false; M.depth = 0; }                   // ∞ 무한 궤도 끝 — 최고 층(bestDepth)은 남긴다
            M.history.Add(new PastCompany { company = M.company, bill = S.bill, runs = S.runs, minutes = (M.playSeconds - S.startedAt) / 60 });
            Mark("first_bankrupt");
            M.credit += S.creditPending * CreditK;
            M.bankrupt++;
            AddNews(M.bankrupt == 1 ? "bankrupt1" : M.bankrupt == 2 ? "bankrupt2" : null, Loc.T("궤도 청소부 (") + M.company + Loc.T("대), 출동 ") + S.runs + Loc.T("번 만에 파산"), S.bill <= 0 ? Loc.T("청구서를 한 장도 못 갚고 문을 닫았다. 빚은 날아갔고, 조종사의 경력은 남았다.") : Loc.T("청구서 ") + S.bill + Loc.T("장을 갚고 문을 닫았다. 빚은 날아갔고, 조종사의 경력은 남았다."));   // 10-11 0장이면 「청구서 0장을 갚고」가 됐다
            M.company++;
            double carry = Lv("x_bh_eco") > 0 ? Math.Floor(S.cash * 0.1) : 0; int keepPart = -1;
            if (Lv("x_bh_eco") > 0 && S.parts != null) foreach (var pid in S.parts) if (pid >= 0 && (keepPart < 0 || Parts.Defs[pid].rar > Parts.Defs[keepPart].rar)) keepPart = pid;
            scratchWin = -1; ScratchText = null;   // 11-01 안 긁은 복권 당첨을 새 회사로 들고 갔다
            Audit("bankrupt"); var pendingEconomy = S.economy; int pendingSequence = S.economySeq;
            S = new SweepState { economy=pendingEconomy, economySeq=pendingSequence, startedAt = M.playSeconds, layout = 2 };   // layout 2 — 빠뜨리면 다음에 켤 때 밀린 옛 저장으로 알고 칸을 옮겼다 (09-25 테스트 짜다 발견)
            if (carry > 0) S.cash += carry;
            S.keys += Up(11); S.cash += 60 * Up(3); S.billDue += Up(6); S.startUp = new[] { Up(3), Up(11), Up(6) }; ApplyPerm();   // 🛠 영구 강화 — 예비 열쇠 · 시작 돈 · 첫 기한 (열쇠 이월 · 파산 열쇠는 09-26 §7 로 뺐다)
            if (keepPart >= 0) S.parts[Parts.Defs[keepPart].slot] = keepPart;   // ◆ 파산 보험 — 돈 10% · 제일 좋은 부품 하나
            InitSalvage();
            InitExpedition(false);
            M.careerOpen = true;
            Preview();
            if (M.company == 2) AddNews("company2");
            Emit(SwEv.Bankrupt, 0, 0, M.company, 0, Loc.T("주식회사 궤도 청소부 (") + (M.company - 1) + Loc.T("대) · 파산 · 신용 ") + M.credit);
            return true;
        }


        public void CloseCareer() { M.careerOpen = false; }

        public void SetOrbit(int i) { if (R.over && i >= 0 && i < Orbits.Length && Open(i) && i != S.orbit) { S.orbit = i; RollContract(); Preview(); } }

        public void RollContract() => S.contract = -1;                         // 의뢰는 09-26 없앴다 (사장님 「의미 없다」) · 11-09 코드째 삭제 — 「의뢰 없음」만 남김


        // ───────────────────────── 뉴스 — 궤도일보 (§11)
        public struct Story { public string id, kind, head, body; }
        public static readonly Story[] Stories =
        {
            new Story { id = "first_run", kind = "us", head = Loc.T("폐업한 청소선이 새 주인을 맞았다."), body = Loc.T("폐업한 궤도 청소부의 배와 할부 계약서가 새 주인에게 넘어갔다.") },
            new Story { id = "bill1", kind = "us", head = Loc.T("청소업체가 중고 드론 두 대를 예약했다."), body = Loc.T("드론은 아직 인도되지 않았고 회수 작업은 조종사가 맡는다.") },
            new Story { id = "run6", kind = "world", head = Loc.T("저궤도 쓰레기, 작년보다 40% 늘어"), body = Loc.T("우주청은 원인을 「불명」이라고 밝혔다. 한편 올해 발사 횟수 1위는 케슬러 발사로, 2위와의 차이는 세 배가 넘는다. 케슬러 발사 측은 「우연의 일치」라고 답했다.") },
            new Story { id = "bill2", kind = "us", head = Loc.T("중력 장치의 민간 판매가 예고됐다."), body = Loc.T("재고는 케슬러 금융 담보 창고에 있으며 장착 뒤 공격 중 자동으로 발동한다.") },
            new Story { id = "bill3", kind = "us", head = Loc.T("화성 청소선에 주포 형태 개조가 허가됐다."), body = Loc.T("궤도 사용료를 낸 화성 청소선에 주포 형태 개조가 허가됐다.") },
            new Story { id = "overdue1", kind = "us", head = Loc.T("케슬러 금융, 연체 업체에 추심선 파견"), body = Loc.T("케슬러 금융은 기한을 넘긴 청소업체 궤도에 추심선을 보낸다고 밝혔다. 「압류 딱지가 붙은 잔해는 채권자 소유」라는 설명이다. 업계에서는 「딱지 붙은 걸 부수면 빚이 준다」는 말이 돈다.") },
            new Story { id = "bankrupt1", kind = "us", head = Loc.T("회사는 문을 닫아도 경력은 남았다."), body = Loc.T("회사는 문을 닫았지만 조종사의 경력은 남았습니다.") },
            new Story { id = "company2", kind = "us", head = Loc.T("궤도 청소부가 같은 이름으로 돌아왔다."), body = Loc.T("궤도 청소부가 같은 이름과 더 익숙한 조종사로 다시 문을 열었습니다.") },
            new Story { id = "bill4", kind = "us", head = Loc.T("광구 임차료 다음은 보험료다."), body = Loc.T("케레스 임차료 뒤에는 케슬러 보험의 보험료가 기다린다.") },
            new Story { id = "bill5", kind = "world", head = Loc.T("청소선 조종사, 인기 직업 7위"), body = Loc.T("「빚만 없으면 1위」라는 댓글이 가장 많은 추천을 받았다.") },
            new Story { id = "bill6", kind = "us", head = Loc.T("먼 궤도 금고에도 담보 번호가 남았다."), body = Loc.T("먼 궤도의 금고 위성에도 소유자 대신 담보 번호가 적혀 있다.") },
            new Story { id = "bankrupt2", kind = "us", head = Loc.T("같은 청소선이 다시 경매에 나왔다."), body = Loc.T("같은 배가 또 경매에 나왔고 금융사는 논평을 거부했습니다.") },
            new Story { id = "bill7", kind = "us", head = Loc.T("청소업체가 법인세를 냈다."), body = Loc.T("조종사 한 명짜리 회사가 법인세를 냈다.") },
            new Story { id = "bill12", kind = "us", head = Loc.T("케슬러 금융이 금리 인상 방침을 밝혔다."), body = Loc.T("케슬러 금융이 할부 금리 인상 방침을 발표했다.") },
            new Story { id = "bill_done", kind = "us", head = Loc.T("청소선이 조종사의 소유가 됐다."), body = Loc.T("열다섯 청구서와 대출을 모두 갚은 청소선이 조종사의 소유가 됐다.") },   // 11-14 같은 id(bill12) 둘이라 완납 기사가 안 나왔다
            new Story { id = "bill9", kind = "us", head = Loc.T("외행성 청소선에 면허세가 고지됐다."), body = Loc.T("이미 외행성을 누비는 청소선에도 외행성 면허세 고지서가 도착했다.") },
            // 🪐 11-14 새 청구서 셋 — 케슬러가 행성마다 허가 · 면허를 따로 떼어 판다
            new Story { id = "bill_ceres", kind = "us", head = Loc.T("케레스 광구에도 담보권이 설정됐다."), body = Loc.T("케레스 광구의 담보권자는 케슬러 금융이다.") },
            new Story { id = "bill_europa", kind = "us", head = Loc.T("유로파 빙하 시추에 환경부담금이 붙는다."), body = Loc.T("유로파의 다음 청구 항목은 빙하 시추 환경부담금이다.") },
            new Story { id = "bill_titan", kind = "us", head = Loc.T("타이탄 메탄 운송에도 면허료가 붙는다."), body = Loc.T("타이탄에서 메탄을 옮기려면 운송 면허료를 내야 한다.") },
            new Story { id = "clean", kind = "extra", head = Loc.T("궤도 청소부가 청산 출동을 마쳤다."), body = Loc.T("청소율 100%를 기록한 뒤 케슬러 금융은 청소선 할부 사업 철수 검토를 밝혔다.") },
            new Story { id = "s1", kind = "scoop", head = Loc.T("추심선, 궤도에 잔해 버리는 모습 포착"), body = Loc.T("한 청소선의 블랙박스에 찍힌 영상이다. 붉은 추심선이 중궤도를 지나며 폐연료 탱크 수십 개를 떨어뜨린다. 버린 자리는 다음 날 「청소 구역」으로 지정됐다.") },
            new Story { id = "s2", kind = "scoop", head = Loc.T("케슬러 발사 · 금융 · 보험, 등기 주소가 같다"), body = Loc.T("세 회사는 같은 건물 12층, 13층, 14층을 쓴다. 엘리베이터는 하나다.") },
            new Story { id = "s3", kind = "scoop", head = Loc.T("궤도 청소부 (0대) 사장 인터뷰"), body = Loc.T("「할부는 끝까지 갚아라. 그래야 배가 네 것이 된다. 나는 못 했다.」 첫 번째 궤도 청소부 사장이 처음으로 입을 열었다.") },
            new Story { id = "s4", kind = "scoop", head = Loc.T("금고 위성 속은 비어 있었다, 담보 서류만"), body = Loc.T("금고 위성 수백 기가 대출 담보로 궤도에 「보관」 중이다. 부서진 금고 안에서 나온 건 금이 아니라 서류 뭉치였다.") },
            new Story { id = "s5", kind = "scoop", head = Loc.T("내부 문서: 「쓰레기 1% 늘 때 대출 3% 는다」"), body = Loc.T("케슬러 그룹 전략 회의록이 새어 나왔다. 궤도가 더러울수록 청소선이 팔리고, 청소선이 팔릴수록 대출이 나간다.") },
            new Story { id = "s6", kind = "scoop", head = Loc.T("추심선 선장 익명 인터뷰, 「우린 치우러 가는 게 아니다」"), body = Loc.T("「딱지를 붙이고, 가끔은 떨어뜨리고 온다. 회사가 그러라고 한다.」 그는 이번 달을 끝으로 그만둔다고 했다.") },
        };
        /// <summary>🪐 11-14 n장째를 갚은 뒤 기사 (기사 id 는 옛 저장의 「본 기사」 표시 그대로) — 다음 청구서를 예고하는 순서</summary>
        public static readonly string[] BillNews = { null, "bill1", "bill2", "bill3", "bill_ceres", "bill4", "bill_europa", "bill5", "bill_titan", "bill6", "bill7", "bill9", "bill12", null, null, "bill_done" };
        public static readonly string[] World =
        {
            Loc.T("우주 정거장 화장실 고장 3주째"), Loc.T("달 기지 김치 반입 허가"), Loc.T("궤도 위 고양이 사진 위성, 알고 보니 쓰레기"), Loc.T("화성 이주 신청자, 올해도 0명"),
            Loc.T("인공위성 이름 짓기 대회 1등: 「위성이」"), Loc.T("청소선 뒤 따라다니는 드론 떼, 관광 상품으로"), Loc.T("우주청, 「쓰레기 줍기 캠페인」 포스터 공개, 인쇄는 케슬러 인쇄"),
            Loc.T("위성 인터넷 끊김, 원인은 조각 하나"), Loc.T("지구 사진 대회 대상: 「쓰레기 없는 부분만 찍었다」"), Loc.T("우주 택배 파업 이틀째"),
        };

        public bool StoryReady(string id)
        {
            switch (id)
            {
                case "bill1": return S.bill >= 1 && !DronesOn;
                case "bill3": return S.bill >= 3 && (S.planets & (1 << OMars)) != 0;
                case "bill_done": return S.bill >= Bills.Length && S.debt <= 0 && CampaignWorkComplete && (M.cleanReady || M.won);
                case "clean": return M.won && M.flags.Contains("n:bill_done");
                case "overdue1": return R != null && R.collector;
                case "bankrupt1": return M.bankrupt >= 1;
                case "bankrupt2": return M.bankrupt >= 2;
                case "company2": return M.bankrupt >= 1 && M.company >= 2;
                case "s1": return (S.planets & (1 << OJupiter)) != 0;
                case "s2": return S.bill >= 7;
                case "s3": return S.bill >= 9;
                case "s4": return (S.planets & (1 << OUranus)) != 0;
                case "s5": return (S.planets & (1 << OKuiper)) != 0;
                case "s6": return (S.planets & (1 << OOort)) != 0;
                default: return true;
            }
        }

        public void CheckStoryNews()                                         // 상태 갱신과 완납 대사 뒤 호출한다.
        {
            for (int i = 1; i < BillNews.Length && i <= S.bill; i++)
                if (BillNews[i] != null) AddNews(BillNews[i]);
            foreach (var id in new[] { "overdue1", "s1", "s2", "s3", "s4", "s5", "s6", "bill_done", "clean" })
                AddNews(id);
        }

        public void AddNews(string id, string head = null, string body = null)
        {
            if (id != null)
            {
                if (!StoryReady(id) || M.flags.Contains("n:" + id)) return;
                M.flags.Add("n:" + id);
                foreach (var st in Stories)
                    if (st.id == id) { head = st.head; body = st.body; Push(id, st.kind, head, body); return; }
                return;
            }
            if (head != null) Push("rec", "us", head, body ?? "");
        }

        void Push(string id, string kind, string head, string body)
        {
            M.news.Add(new NewsItem { id = id, kind = kind, head = head, body = body, run = S != null ? S.runs : 0, company = M.company });
            Emit(SwEv.News, 0, 0, 0, kind == "scoop" ? 1 : 0, head);
        }

        void Record(string flag, string head, string body)
        {
            if (M.flags.Contains(flag)) return;
            M.flags.Add(flag);
            Push("rec", "us", head, body);
        }

    }
}
