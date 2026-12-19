using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🧾 청구서 · 파산 · 경력 · 항로 · 의뢰 · 궤도일보 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ───────────────────────── 청구서 · 파산 · 경력
        public void SetOrbit(int i) { if (R.over && !M.endless && !GateUp && !M.cleanReady && i >= 0 && i < Orbits.Length && Open(i) && i != S.orbit) { S.orbit = i; RollContract(); Preview(); } }

        public void ReadAll()
        {
            foreach (var news in M.news) news.read = true;
        }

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
            new Story { id = "first_run", kind = "us", head = Loc.T("우주 청소 생중계 「궤도 청소부」 새 시즌"), body = Loc.T("케슬러 방송이 지구 궤도 청소를 생중계한다. 신입 청소부는 첫날 시동을 거는 데만 십이 분이 걸렸다.") },
            new Story { id = "run6", kind = "world", head = Loc.T("저궤도 쓰레기, 작년보다 40% 늘어"), body = Loc.T("우주청은 원인을 「불명」이라고 밝혔다. 한편 올해 발사 횟수 1위는 케슬러 발사로, 2위와의 차이는 세 배가 넘는다.") },
            new Story { id = "clean", kind = "extra", head = Loc.T("궤도 청소율 100%"), body = Loc.T("마지막 잔해 수거가 끝났다. 케슬러 그룹은 기념 위성 10만 기를 발사할 예정이다. 행사 후 수거 업체도 이미 정해졌다.") },
            new Story { id = "s1", kind = "scoop", head = Loc.T("공지 · EP.1 다시보기 서비스 종료"), body = Loc.T("편성 사정으로 EP.1 다시보기를 종료합니다. 시청해 주셔서 감사합니다.") },
            new Story { id = "s2", kind = "scoop", head = Loc.T("케슬러 방송 · 발사 · 청소, 등기 주소가 같다"), body = Loc.T("세 회사는 같은 건물 12층, 13층, 14층을 쓴다. 엘리베이터는 하나다.") },
            new Story { id = "s3", kind = "scoop", head = Loc.T("공지 · 채팅 이용 규칙 변경"), body = Loc.T("방송과 무관한 내용, 출연자 번호에 관한 추측은 예고 없이 삭제됩니다.") },
            new Story { id = "s4", kind = "scoop", head = Loc.T("금칠이 벗겨진 기념 위성 발견"), body = Loc.T("발견된 위성에는 ‘영구 보존’이라는 글자가 새겨져 있었다. 고철 매입소는 각인 비용을 인정하지 않았다.") },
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
                {
                    if (st.id != id) continue;
                    // Salvage can grant these scoops well before their corresponding tapes.
                    // Keep the reward and its ID, but print the censored headline until then.
                    head = st.head;
                    if (id == "s5" && !M.flags.Contains("broadcast:gate:9"))
                        head = ReadoutText("케슬러 편성실 회의록, 한 줄만 검게 지워져", "A single line blacked out in the Kessler minutes");
                    if (id == "s6" && !M.flags.Contains("broadcast:gate:4"))
                        head = ReadoutText("공지 · 출연자 번호 관련 문의 중단", "Notice · cast number inquiries suspended");
                    Push(id, st.kind, head, st.body);
                    return;
                }
                return;
            }
            if (head != null) Push("rec", "us", head, body ?? "");
        }

        void Push(string id, string kind, string head, string body)
        {
            M.news.Add(new NewsItem { id = id, kind = kind, head = head, body = body, run = S != null ? S.runs : 0, company = M.clone });
            Emit(SwEv.News, 0, 0, 0, kind == "scoop" ? 1 : 0, head);
        }

        // A readable record exists even when the viewer has hidden live chat.
        public static string ArrivalStory(int zone)
        {
            string[] ko = {
                "낡은 청소선 한 척으로 첫 방송을 시작했다. 오늘은 지구 둘레의 잔해부터 조금씩 부순다.",
                "첫 방송을 보던 사람들이 다시 모였다. 한 시청자가 낡은 달 착륙선을 가리켰다. 저기, 먼지 밑에 뭐라고 적힌 거 아냐?",
                "화성 시추기는 올해로 사용 기한을 40년 넘겼다. 정비반은 나이를 묻지 말아 달라고 요청했다.",
                "채굴기에서 신호가 잡힌다. 모터가 멎은 지 오래인데, 뭔가 계속 돌아가는 소리가 난다.",
                "목성에 진입했다. 시청자가 왼쪽 팔걸이를 보여 달라고 했다. 카메라에 잡힌 적도 없는데.",
                "토성 고리를 도는 화면이 육아 게시판에 올라왔다. 제목은 ‘다섯 바퀴 안에 잡니다’.",
                "천왕성에 도착해 화면을 돌렸다. 시청자들이 나란히 고개를 기울인 사진을 보내왔다.",
                "해왕성에서 번개가 쳤다. 서 PD가 창틀의 노란 별이 잘 보이게 카메라를 조금만 돌려 달라고 했다.",
                "소행성대에서 건진 테이프를 틀어 봤다. 그날 다시보기보다 몇 초가 길다.",
                "오르트 구름에서 옆 채널의 무전이 섞여 들어왔다. 윤 대리가 송신 버튼을 확인했다.",
                "첫 방송을 다시 보려고 했는데 목록에서 사라졌다. 새로 고칠 때마다 영상이 하나씩 줄어든다.",
                "마지막 관문 앞이다. 다 끝나면 뭘 할 거냐고 서로 물었다. 둘 다 늦잠이라고 했다."
            };
            string[] en = {
                "One worn-out ship starts its first broadcast, breaking debris around Earth a little at a time.",
                "The first viewers are back. Someone points out the old lunar lander. Is that writing under the dust?",
                "The drill on Mars is forty years past its service life. Maintenance has asked us not to mention ages.",
                "A signal comes from the mining rig. Its motor stopped long ago, but something inside is still turning.",
                "A viewer wants to see the left armrest. It has never been on camera.",
                "Someone shared our rings footage on a parenting forum. “Asleep within five laps.”",
                "We rotated the feed at Uranus. Viewers sent pictures with their heads tilted.",
                "Lightning over Neptune. Producer Seo wanted a better view of the star on the window frame.",
                "The asteroid belt tape runs a few seconds longer than the replay.",
                "Another channel bled into the radio in the Oort Cloud. Yoon checked the transmit switch.",
                "I tried to watch the first broadcast again. It was gone. Each time I refresh, another recording disappears.",
                "At the last gate, we asked what we would do afterwards. Both of us said sleep in."
            };
            return (Loc.En ? en : ko)[Math.Max(0, Math.Min(11, zone))];
        }
        void RecordArrivalStory()
        {
            Record("story:arrival:" + Frontier, Orbits[OrbitOrder[Frontier]].name + ReadoutText(" · 방송 기록", " · Broadcast log"), ArrivalStory(Frontier));
        }

        void Record(string flag, string head, string body)
        {
            if (M.flags.Contains(flag)) return;
            M.flags.Add(flag);
            Push("rec", "us", head, body);
        }

    }
}
