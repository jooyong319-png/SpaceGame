using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🧾 청구서 · 파산 · 경력 · 항로 · 의뢰 · 궤도일보 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ───────────────────────── 청구서 · 파산 · 경력
        public void SetOrbit(int i) { if (R.over && i >= 0 && i < Orbits.Length && Open(i) && i != S.orbit) { S.orbit = i; RollContract(); Preview(); } }

        public void RollContract()
        {
            if (!ContractsOn) { S.contract = -1; return; }
            var pool = new List<int>();
            for (int i = 0; i < Contracts.Length; i++)
                if (Contracts[i].orbit == S.orbit) pool.Add(i);                  // 압류 딱지 의뢰(orbit -1)는 추심선이 쉬어서 뺐다 — 딱지가 안 붙으니 못 이룬다
            int prev = S.contract;
            for (int t = 0; t < 6; t++) { S.contract = pool[rng.Next(pool.Count)]; if (S.contract != prev || pool.Count == 1) break; }
        }

        public bool Reroll() { if (!R.over || S.rerolled || !ContractsOn) return false; S.rerolled = true; RollContract(); return true; }

        public int ContractProgress(SweepRun r)
        {
            var c = CurContract; if (c == null) return 0;
            switch (c.Value.kind)
            {
                case 0: return r.cVault; case 1: return r.cFuel; case 2: return r.cChip; case 3: return r.cSat;
                case 4: return r.chainBest; case 5: return r.cTank; case 6: return r.packBest; case 7: return r.cBig; default: return r.cTag;
            }
        }

        // ───────────────────────── 뉴스 — 궤도일보 (§11)
        public struct Story { public string id, kind, head, body; }
        public static readonly Story[] Stories =   // 12-04 방송 세계관 · 청구서 · 파산 기사 삭제 · 특종(s1~s6)은 괴담과 이어지는 「방송국 공지」
        {
            new Story { id = "first_run", kind = "us", head = Loc.T("우주 청소 생중계 「궤도 청소부」 새 시즌"), body = Loc.T("케슬러 방송이 우주 잔해 청소를 생중계한다. 출연자는 복제 청소부. 첫 회차는 지구 저궤도에서 시작한다.") },
            new Story { id = "run6", kind = "world", head = Loc.T("저궤도 쓰레기, 작년보다 40% 늘어"), body = Loc.T("우주청은 원인을 「불명」이라고 밝혔다. 한편 올해 발사 횟수 1위는 케슬러 발사로, 2위와의 차이는 세 배가 넘는다.") },
            new Story { id = "clean", kind = "extra", head = Loc.T("궤도 청소율 100%"), body = Loc.T("지구 둘레에 쓰레기가 하나도 없다. 케슬러 방송은 다음 시즌 편성을 「검토 중」이라고만 밝혔다.") },
            new Story { id = "s1", kind = "scoop", head = Loc.T("공지 · EP.1 다시보기 서비스 종료"), body = Loc.T("편성 사정으로 EP.1 다시보기를 종료합니다. 시청해 주셔서 감사합니다.") },
            new Story { id = "s2", kind = "scoop", head = Loc.T("케슬러 방송 · 발사 · 청소, 등기 주소가 같다"), body = Loc.T("세 회사는 같은 건물 12층, 13층, 14층을 쓴다. 엘리베이터는 하나다.") },
            new Story { id = "s3", kind = "scoop", head = Loc.T("공지 · 채팅 이용 규칙 변경"), body = Loc.T("방송과 무관한 내용, 출연자 번호에 관한 추측은 예고 없이 삭제됩니다.") },
            new Story { id = "s4", kind = "scoop", head = Loc.T("금고 위성 속은 비어 있었다"), body = Loc.T("부서진 금고 안에서 나온 건 금이 아니라 번호가 찍힌 캡슐 설계도였다.") },
            new Story { id = "s5", kind = "scoop", head = Loc.T("내부 문서 「시청률 떨어지면 관문 하나」"), body = Loc.T("케슬러 방송 편성 회의록이 새어 나왔다. 회의록은 공개 한 시간 만에 지워졌다.") },
            new Story { id = "s6", kind = "scoop", head = Loc.T("공지 · 출연자 #0 관련 문의는 받지 않습니다"), body = Loc.T("문의 게시판은 당분간 닫습니다.") },
        };
        public static readonly string[] World =
        {
            Loc.T("우주 정거장 화장실 고장 3주째"), Loc.T("달 기지 김치 반입 허가"), Loc.T("궤도 위 고양이 사진 위성, 알고 보니 쓰레기"), Loc.T("화성 이주 신청자, 올해도 0명"),
            Loc.T("인공위성 이름 짓기 대회 1등: 「위성이」"), Loc.T("청소선 뒤 따라다니는 드론 떼, 관광 상품으로"), Loc.T("우주청, 「쓰레기 줍기 캠페인」 포스터 공개 — 인쇄는 케슬러 인쇄"),
            Loc.T("위성 인터넷 끊김, 원인은 조각 하나"), Loc.T("지구 사진 대회 대상: 「쓰레기 없는 부분만 찍었다」"), Loc.T("우주 택배 파업 이틀째"),
        };

        public void AddNews(string id, string head = null, string body = null)
        {
            if (id != null)
            {
                if (M.flags.Contains("n:" + id)) return;
                M.flags.Add("n:" + id);
                foreach (var st in Stories)
                    if (st.id == id) { head = st.head; body = st.body; Push(id, st.kind, head, body); return; }
                return;
            }
            if (head != null) Push("rec", "us", head, body ?? "");
        }

        void Push(string id, string kind, string head, string body)
        {
            M.news.Add(new NewsItem { id = id, kind = kind, head = head, body = body, run = S != null ? S.runs : 0, company = M.clone });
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
