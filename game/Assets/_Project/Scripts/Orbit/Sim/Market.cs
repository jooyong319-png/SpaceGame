using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    /// <summary>
    /// 📈 궤도 증권 — 실시간으로 움직이는 종목 여덟 (09-23 사장님 「진짜 주식처럼 · 종목도 좀 있고 · 뉴스에 따라 움직이게」).
    /// 봉 하나 = 6초. 판 중이든 조종실이든 늘 돈다. 게임 규칙의 난수와 따로 굴러서 봇의 속도 계산을 흔들지 않는다.
    /// 🗞 증권 속보가 먼저 뜨고, 주가는 뒤따라 몇 봉에 걸쳐 움직인다 (소문은 가끔 틀린다). 내 게임의 일(행성 허가 · 파산 …)도 속보가 된다.
    /// 사고팔 땐 금액으로 — 주는 소수로 쌓인다.
    /// </summary>
    [Serializable]
    public class StockCandle { public float o, h, l, c; }

    [Serializable]
    public class StockState
    {
        public double price = 100, shares, cost;                          // cost = 들고 있는 주식에 들인 돈 (평균 매수가 = cost / shares)
        public float co, ch, cl;                                          // 서고 있는 봉
        public float push; public int pushLeft;
        public double sold;                                               // 판매로 내린 몫 (로그) — 개미의 기도는 이만큼 바닥을 낮춰 본다 (11-04 GPT 「팔고 기다렸다 다시 팔기」)                           // 뉴스 여파 — 봉마다 더해지는 기울기 · 남은 봉
        public List<StockCandle> hist = new List<StockCandle>();
    }

    [Serializable]
    public class MarketNews { public string head, body; public int dir; public bool rumor; public float t; }

    [Serializable]
    public class MarketState
    {
        public List<StockState> st = new List<StockState>();
        public List<MarketNews> news = new List<MarketNews>();            // 최근 속보 (창에 보인다)
        public float candleT, newsT = 20, clock;
        public int seed = 1, sel;
        public bool scrapEra;                                              // ♻ 11-04 고철 시장 (옛 주식 저장과 구별)
        public float takeProfit = 0.2f, stopLoss = 0.15f;                 // 자동 매도 기준 (칸을 사야 쓴다)
        public int nextNews = -1; public float nextNewsT;                 // 다음 속보 (내부자 정보가 미리 본다)
    }

    public struct StockDef { public string id, name, sector, desc; public double mu, vol, div; public int orbit; }   // orbit = 이 행성 항로가 열려야 상장 (0 = 처음부터)
    public struct NewsDef { public string head, body; public string[] up, down; public float size; public bool rumor; }

    public class Market
    {
        public const float CandleSec = 6f;
        public static double FloorK = 0.3, RevertK = 0.02, PriceFloor = 0.35, ImpactK = 0.06;   // ♻ 11-04 임시 값 — 사장님 플레이로 맞춘다 · 바닥 시세 · 많이 사고팔 때 움직임
        public const int Keep = 240;                                    // 1분 봉 24개 (증권 방 09-24)
        public static readonly StockDef[] Defs =
        {
            // ♻ 11-04 사장님 — 주식을 없애고 행성마다 고철 하나. 번호 = 행성 번호(Orbits) · 그 행성 항로가 열리면 공개 · vol 은 임시 값
            new StockDef { id = "earth", name = Loc.T("지구 고철"), sector = Loc.T("지구"), desc = Loc.T("지구"), mu = 0, vol = 0.020, div = 0, orbit = 0 },
            new StockDef { id = "moon", name = Loc.T("달 고철"), sector = Loc.T("달"), desc = Loc.T("달"), mu = 0, vol = 0.024, div = 0, orbit = 1 },
            new StockDef { id = "mars", name = Loc.T("화성 고철"), sector = Loc.T("화성"), desc = Loc.T("화성"), mu = 0, vol = 0.034, div = 0, orbit = 2 },
            new StockDef { id = "jup", name = Loc.T("목성 고철"), sector = Loc.T("목성"), desc = Loc.T("목성"), mu = 0, vol = 0.042, div = 0, orbit = 3 },
            new StockDef { id = "sat", name = Loc.T("토성 고철"), sector = Loc.T("관광"), desc = Loc.T("관광"), mu = 0, vol = 0.038, div = 0, orbit = 4 },
            new StockDef { id = "belt", name = Loc.T("소행성 고철"), sector = Loc.T("소행성대"), desc = Loc.T("소행성대"), mu = 0, vol = 0.030, div = 0, orbit = 5 },
            new StockDef { id = "ura", name = Loc.T("천왕성 고철"), sector = Loc.T("천왕성"), desc = Loc.T("천왕성"), mu = 0, vol = 0.036, div = 0, orbit = 6 },
            new StockDef { id = "nep", name = Loc.T("해왕성 고철"), sector = Loc.T("해왕성"), desc = Loc.T("해왕성"), mu = 0, vol = 0.040, div = 0, orbit = 7 },
            new StockDef { id = "kui", name = Loc.T("카이퍼 고철"), sector = Loc.T("카이퍼 벨트"), desc = Loc.T("카이퍼 벨트"), mu = 0, vol = 0.044, div = 0, orbit = 8 },
            new StockDef { id = "oort", name = Loc.T("오르트 고철"), sector = Loc.T("오르트 구름"), desc = Loc.T("오르트 구름"), mu = 0, vol = 0.046, div = 0, orbit = 9 },
            new StockDef { id = "helio", name = Loc.T("태양권 고철"), sector = Loc.T("태양권 계면"), desc = Loc.T("태양권 계면"), mu = 0, vol = 0.050, div = 0, orbit = 10 },
            new StockDef { id = "inter", name = Loc.T("성간 고철"), sector = Loc.T("성간 공간"), desc = Loc.T("성간 공간"), mu = 0, vol = 0.055, div = 0, orbit = 11 },
        };
        // 🗞 증권 속보 — up / down 은 종목 id 또는 업종 이름. size = 몇 봉에 걸쳐 오를 · 내릴 총 크기
        public static readonly NewsDef[] NewsBook =
        {   // ♻ 11-04 옛 회사 뉴스 → 행성 고철 이야기 · 바깥 행성 뉴스 추가 (긴 줄표 없음)
            new NewsDef { head = Loc.T("화성 모래 폭풍 장기화, 제련 설비 멈춰"), body = Loc.T("화성 적도 일대의 모래 폭풍이 한 달째. 제련소 굴뚝이 멈췄다."), down = new[] { "mars" }, size = 0.22f },
            new NewsDef { head = Loc.T("화성 제련소, 신형 용광로 가동"), body = Loc.T("고철을 두 배 빠르게 녹이는 용광로가 불을 붙였다."), up = new[] { "mars" }, size = 0.2f },
            new NewsDef { head = Loc.T("달 기지 확장 승인"), body = Loc.T("달 뒷면 기지를 넓히느라 고철 자재가 대량으로 필요하다."), up = new[] { "moon", "mars" }, size = 0.16f },
            new NewsDef { head = Loc.T("달 기지 누수 사고"), body = Loc.T("달 기지 3구역에서 공기가 샜다. 다친 사람은 없다."), down = new[] { "moon" }, size = 0.15f },
            new NewsDef { head = Loc.T("목성 폭풍 속 회수선 실종"), body = Loc.T("목성 대적점 근처에서 고철 회수선 두 척과 연락이 끊겼다."), down = new[] { "jup" }, size = 0.3f },
            new NewsDef { head = Loc.T("목성 수소 공장, 고철 대량 주문"), body = Loc.T("새 수소 공장을 짓느라 목성 고철을 몽땅 사들인다."), up = new[] { "jup" }, size = 0.35f },
            new NewsDef { head = Loc.T("토성 고리 관광 예약 폭주"), body = Loc.T("관광선을 새로 짓느라 토성 고철이 귀해졌다."), up = new[] { "sat" }, size = 0.28f },
            new NewsDef { head = Loc.T("토성 관광선 충돌, 운항 중단"), body = Loc.T("고리 파편에 관광선이 긁혔다. 당분간 운항을 쉰다."), down = new[] { "sat", "moon" }, size = 0.3f },
            new NewsDef { head = Loc.T("지구 연료값 급등"), body = Loc.T("궤도 연료 값이 한 주 만에 40% 뛰었다."), up = new[] { "earth" }, down = new[] { "mars", "sat" }, size = 0.16f },
            new NewsDef { head = Loc.T("연료 과잉 생산, 값 폭락"), body = Loc.T("정유 궤도 공장이 너무 많이 만들었다."), up = new[] { "mars" }, down = new[] { "earth" }, size = 0.14f },
            new NewsDef { head = Loc.T("지구 궤도 청소 할당제 시행"), body = Loc.T("청소 할당이 늘어 지구 고철이 시장에 쏟아진다."), down = new[] { "earth" }, size = 0.12f },
            new NewsDef { head = Loc.T("지구 고철 재활용 의무화"), body = Loc.T("새 법으로 지구 고철을 다시 쓰는 공장이 늘었다."), up = new[] { "earth" }, size = 0.14f },
            new NewsDef { head = Loc.T("화성 조선소, 주문 사상 최대"), body = Loc.T("주문이 밀려 3년 치 일감이 쌓였다. 화성 고철이 모자란다."), up = new[] { "mars" }, size = 0.2f },
            new NewsDef { head = Loc.T("궤도 파편 경보, 충돌 사고 급증"), body = Loc.T("충돌 사고가 잇따르며 부서진 달 고철이 쏟아진다."), up = new[] { "mars" }, down = new[] { "moon" }, size = 0.14f },
            new NewsDef { head = Loc.T("달 공장, 압축 고철 수요 급증"), body = Loc.T("달 공장이 압축 고철로 벽을 쌓기 시작했다."), up = new[] { "moon" }, size = 0.16f },
            new NewsDef { head = Loc.T("무사고 100일, 궤도 공장 쉬지 않고 가동"), body = Loc.T("석 달 넘게 큰 충돌이 없었다. 지구 · 달 공장이 고철을 찾는다."), up = new[] { "moon", "earth" }, size = 0.14f },
            new NewsDef { head = Loc.T("화성 조선소, 선체 결함 리콜"), body = Loc.T("지난해 만든 청소선 절반에서 용접 결함이 나왔다."), down = new[] { "mars" }, size = 0.2f },
            new NewsDef { head = Loc.T("화성 조선소 노동자 파업"), body = Loc.T("조선소가 멈췄다. 임금 협상은 난항."), down = new[] { "mars" }, size = 0.15f },
            new NewsDef { head = Loc.T("[소문] 화성 금맥 발견?"), body = Loc.T("확인되지 않은 소문. 화성 제련소가 금맥을 찾았다는 이야기가 돈다."), up = new[] { "mars" }, size = 0.3f, rumor = true },
            new NewsDef { head = Loc.T("[소문] 목성 회수 회사 부도 임박?"), body = Loc.T("확인되지 않은 소문. 목성 고철 회수 회사가 돈이 말랐다는 말이 돈다."), down = new[] { "jup" }, size = 0.35f, rumor = true },
            new NewsDef { head = Loc.T("[소문] 달 기지 새 광산?"), body = Loc.T("확인되지 않은 소문. 달 뒷면에서 새 광맥이 나왔다고 한다."), up = new[] { "moon" }, size = 0.25f, rumor = true },
            new NewsDef { head = Loc.T("소행성 광업, 백금 광맥 채굴 시작"), body = Loc.T("소행성대 깊은 곳에서 백금 덩어리가 줄줄이 나왔다."), up = new[] { "belt" }, size = 0.22f },
            new NewsDef { head = Loc.T("소행성 채굴선 충돌, 광구 폐쇄"), body = Loc.T("채굴선 두 척이 암석 사이에서 부딪혔다. 광구가 닫혔다."), down = new[] { "belt", "moon" }, size = 0.24f },
            new NewsDef { head = Loc.T("[소문] 소행성대 희토류 독점?"), body = Loc.T("확인되지 않은 소문. 소행성 광업이 희토류 광구를 통째로 샀다는 말."), up = new[] { "belt" }, size = 0.3f, rumor = true },
            new NewsDef { head = Loc.T("해왕성 탐사, 외계 신호 해독"), body = Loc.T("해왕성 너머에서 잡힌 신호의 첫 줄을 풀었다. 탐사선을 더 짓는다."), up = new[] { "nep" }, size = 0.35f },
            new NewsDef { head = Loc.T("해왕성 탐사선 통신 두절"), body = Loc.T("해왕성 궤도를 지나던 탐사선과 연락이 끊겼다."), down = new[] { "nep" }, size = 0.32f },
            new NewsDef { head = Loc.T("[소문] 해왕성 탐사권 독점 계약?"), body = Loc.T("확인되지 않은 소문. 탐사권을 한 회사가 혼자 따냈다는 이야기."), up = new[] { "nep" }, size = 0.35f, rumor = true },
            new NewsDef { head = Loc.T("[소문] 토성 관광 정부 지원금?"), body = Loc.T("확인되지 않은 소문. 관광 업계에 지원금이 풀린다는 말."), up = new[] { "sat" }, size = 0.3f, rumor = true },
            new NewsDef { head = Loc.T("천왕성 창고 냉각기 고장"), body = Loc.T("쌓아 둔 얼음 고철이 녹아 버렸다. 천왕성 고철이 귀해졌다."), up = new[] { "ura" }, size = 0.25f },
            new NewsDef { head = Loc.T("천왕성 궤도 대청소 시작"), body = Loc.T("대규모 청소로 천왕성 고철이 시장에 쏟아진다."), down = new[] { "ura" }, size = 0.25f },
            new NewsDef { head = Loc.T("카이퍼 벨트 얼음 광산 개장"), body = Loc.T("새 광산이 버팀목으로 쓸 카이퍼 고철을 찾는다."), up = new[] { "kui" }, size = 0.3f },
            new NewsDef { head = Loc.T("[소문] 오르트 고철에 희귀 금속?"), body = Loc.T("확인되지 않은 소문. 오르트 고철에서 희귀 금속이 나왔다는 말."), up = new[] { "oort" }, size = 0.35f, rumor = true },
            new NewsDef { head = Loc.T("태양풍 폭풍, 태양권 회수선 대피"), body = Loc.T("회수선이 모두 물러났다. 태양권 고철이 끊겼다."), up = new[] { "helio" }, size = 0.3f },
            new NewsDef { head = Loc.T("성간 화물선 도착, 고철 대량 하역"), body = Loc.T("성간 공간에서 온 화물선이 고철을 잔뜩 내렸다."), down = new[] { "inter" }, size = 0.3f },
        };

        public MarketState M;
        readonly Random rng;

        public Market(MarketState m)
        {
            M = m ?? new MarketState();
            if (M.seed == 0) M.seed = 1;
            rng = new Random(M.seed * 7919 + (int)M.clock);
            if (M.st.Count > Defs.Length) M.st.Clear();
            if (M.st.Count < Defs.Length)
            {   // 모자란 종목만 뒤에 붙인다 — 새 종목이 늘어도 옛 저장의 보유 주식은 그대로 (10-02)
                for (int i = M.st.Count; i < Defs.Length; i++)
                {
                    var s = new StockState { price = 0.8 + rng.NextDouble() * 0.4 };   // ♻ 시세 1 = 잔해 값 그대로 (벌이 곡선 유지)
                    // 지난 봉 40개를 미리 — 처음 열어도 차트가 있다
                    for (int k = 0; k < 120; k++) { StartCandle(s); for (int j = 0; j < 12; j++) Wiggle(i, s, CandleSec / 12); Close(s); }
                    M.st.Add(s);
                }
            }
            foreach (var s in M.st) if (s.co <= 0) StartCandle(s);
            if (M.nextNews < 0) RollNews();
        }

        double N() { double u1 = 1 - rng.NextDouble(), u2 = rng.NextDouble(); return Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2); }
        static void StartCandle(StockState s) { s.co = s.ch = s.cl = (float)s.price; }

        bool HitsHeld(string[] keys) { if (keys == null) return false; for (int i = 0; i < M.st.Count; i++) if (M.st[i].shares > 0 && Hits(i, keys)) return true; return false; }

        void Wiggle(int i, StockState s, double dt, double extra = 0)
        {
            var d = Defs[i]; double k = dt / CandleSec;
            double drift = d.mu + (s.pushLeft > 0 ? s.push : 0) - RevertK * Math.Log(Math.Max(0.01, s.price)) + (extra > 0 && s.price < extra * Math.Exp(-s.sold) ? FloorK * Math.Log(extra * Math.Exp(-s.sold) / s.price) : 0);   // extra = 개미의 기도 바닥 (판매 하락분은 빼고)
            s.sold *= Math.Max(0, 1 - RevertK * k);   // ♻ 1 쪽으로 돌아온다 (고철은 오르기만 하면 안 된다)
            s.price *= Math.Exp(drift * k - 0.5 * d.vol * d.vol * k + d.vol * Math.Sqrt(k) * N());
            s.price = Math.Max(PriceFloor, s.price);
            s.ch = Math.Max(s.ch, (float)s.price); s.cl = Math.Min(s.cl, (float)s.price);
        }

        static void Close(StockState s)
        {
            s.hist.Add(new StockCandle { o = s.co, h = s.ch, l = s.cl, c = (float)s.price });
            if (s.hist.Count > Keep) s.hist.RemoveAt(0);
            if (s.pushLeft > 0) s.pushLeft--;
            StartCandle(s);
        }

        /// <summary>상장된 종목인가 — 시뮬레이션이 정한다 (항로가 열려야 상장). 상장 전 종목의 속보는 고르지 않는다</summary>
        public Func<int, bool> Listed = _ => true;
        bool NewsOk(int k) { var nd = NewsBook[k]; for (int i = 0; i < Defs.Length; i++) if (!Listed(i) && (Hits(i, nd.up) || Hits(i, nd.down))) return false; return true; }
        void RollNews() { int k = rng.Next(NewsBook.Length); for (int t = 0; t < 20 && !NewsOk(k); t++) k = rng.Next(NewsBook.Length); M.nextNews = k; M.nextNewsT = 1e9f; M.newsT = 0; }   // 다음 속보는 정해 두고, 언제 터질지는 출동이 시작될 때 정한다 (ArmNews)
        /// <summary>📰 출동마다 속보 하나 — 출동 5~14초 사이에 터진다 (09-26 사장님 「미리 알아도 출발한 뒤엔 못 사서 의미가 없다」 → 출발 전에 사 두게)</summary>
        public void ArmNews(double t) { if (M.nextNews < 0) RollNews(); M.newsT = 0; M.nextNewsT = (float)t; }

        static string Alias(string k) => k == "kes" || k == "fuel" ? "earth" : k == "ins" ? "moon" : k == "ship" ? "mars" : k == "deep" ? "nep" : k;   // ♻ 옛 종목 이름 → 고철
        bool Hits(int i, string[] keys) { if (keys == null) return false; foreach (var k0 in keys) { var k = Alias(k0); if (k == Defs[i].id || k == Defs[i].sector) return true; } return false; }

        /// <summary>속보를 낸다 — 주가는 뒤따라 3~5봉에 걸쳐 움직인다. 소문은 40% 로 틀린다 (반대로 움직인다)</summary>
        public void Publish(string head, string body, string[] up, string[] down, float size, bool rumor)
        {
            bool wrong = rumor && rng.NextDouble() < 0.4;
            int n = 3 + rng.Next(3);
            for (int i = 0; i < M.st.Count; i++)
            {
                int dir = Hits(i, up) ? 1 : Hits(i, down) ? -1 : 0;
                if (dir == 0) continue;
                if (wrong) dir = -dir;
                var s = M.st[i];
                s.push = dir * size / n * (0.7f + (float)rng.NextDouble() * 0.6f); s.pushLeft = n;
            }
            M.news.Add(new MarketNews { head = head, body = body, dir = up != null ? 1 : -1, rumor = rumor, t = M.clock });
            if (M.news.Count > 8) M.news.RemoveAt(0);
            OnNews?.Invoke(head, body);
        }
        public event Action<string, string> OnNews;

        /// <summary>내 게임에서 일어난 일 → 속보 (행성 허가 · 파산 · 큰 연쇄 …)</summary>
        public void GameEvent(string head, string body, string[] up, string[] down, float size) => Publish(head, body, up, down, size, false);

        /// <summary>시간이 흐른다. 돌려주는 값 = 배당 · 자동 매도로 들어온 돈</summary>
        public int LuckN;   // 행운의 부적이 막은 수 (알림용)
        public double Update(double dt, double holdDrift, double luck, double fee, double divBonus)
        {
            double got = 0;
            M.clock += (float)dt; M.candleT += (float)dt; M.newsT += (float)dt;
            for (int i = 0; i < M.st.Count; i++) Wiggle(i, M.st[i], dt, M.st[i].shares > 0 ? holdDrift : 0);
            if (M.newsT >= M.nextNewsT)
            {
                var nd = NewsBook[M.nextNews];
                if (luck > 0 && HitsHeld(nd.down) && rng.NextDouble() < luck)          // 🍀 행운의 부적 — 내 종목 악재를 피해 간다 (내 종목을 안 때리는 다른 속보로). 호재로 바꾸면 10분에 ×2 까지 나와서 약하게 (09-24 점검)
                {
                    var good = new List<int>();
                    for (int k = 0; k < NewsBook.Length; k++) if (!HitsHeld(NewsBook[k].down)) good.Add(k);
                    if (good.Count > 0) { nd = NewsBook[good[rng.Next(good.Count)]]; LuckN++; }
                }
                Publish(nd.head, nd.body, nd.up, nd.down, nd.size, nd.rumor); RollNews();
            }
            if (M.candleT >= CandleSec)
            {
                M.candleT -= CandleSec;
                for (int i = 0; i < M.st.Count; i++)
                {
                    var s = M.st[i];
                    double div = Defs[i].div + (s.shares > 0 ? divBonus : 0);
                    if (s.shares > 0 && div > 0) got += s.shares * s.price * div;   // 배당 — 들고 있으면 봉마다
                    Close(s);
                }
            }
            return got;
        }

        /// <summary>내부자 정보 — 다음 속보와 남은 시간 (단계가 낮으면 제목만 흐릿하게)</summary>
        public NewsDef NextNews => NewsBook[Math.Max(0, M.nextNews)];
        public float NextNewsIn => M.nextNewsT - M.newsT;

        public double Buy(int i, double money, double fee, double refMoney = 0)
        {
            if (money <= 0) return 0;
            var s = M.st[i];
            s.shares += BuyQty(s.price, money, fee, refMoney); s.cost += money;   // 11-04 사는 동안 오른 평균값으로 (크게 사서 바로 팔기 이득 막음)
            if (refMoney > 0) { s.price *= Math.Exp(ImpactK * money / refMoney); s.sold = Math.Max(0, s.sold - ImpactK * money / refMoney); }   // ♻ 많이 사면 오른다
            return money;
        }
        public double Sell(int i, double frac, double fee, double refMoney = 0)
        {
            var s = M.st[i];
            if (s.shares <= 0) return 0;
            frac = Math.Min(1, Math.Max(0, frac));
            double sh = s.shares * frac, got = SellGot(s.price, sh, fee, refMoney);   // 11-04 파는 동안 내린 평균값으로 (한 번에 다 팔기도 하락을 겪음)
            s.cost *= 1 - frac; s.shares -= sh;
            if (refMoney > 0) { double p0 = s.price; s.price = Math.Max(PriceFloor, s.price * Math.Exp(-ImpactK * sh * s.price / refMoney)); s.sold += Math.Log(p0 / s.price); }   // ♻ 많이 팔면 내린다 · 다음 출동 동안 RevertK 로 회복
            if (s.shares < 1e-9) { s.shares = 0; s.cost = 0; }
            return got;
        }
        /// <summary>주식을 거저 준다 — 금액만큼 지금 값으로 (사은품 · 공로주 · 10-02). 평균가 계산에는 받은 값으로 들어간다</summary>
        static double AvgK(double x) => x < 1e-9 ? 1 : (1 - Math.Exp(-x)) / x;   // 시세가 exp 로 움직이는 동안의 평균 배수
        /// <summary>판매 금액 · 구매 수량 — 거래소 견적과 실제 거래가 같은 계산 (refMoney 0 = 시세 안 움직임)</summary>
        public static double SellGot(double price, double qty, double fee, double refMoney) { double x = refMoney > 0 ? ImpactK * qty * price / refMoney : 0; return qty * Math.Max(PriceFloor, price * AvgK(x)) * (1 - fee); }
        public static double BuyQty(double price, double money, double fee, double refMoney) { double x = refMoney > 0 ? ImpactK * money / refMoney : 0; return money * (1 - fee) / Math.Max(0.01, price) * AvgK(x); }
        public static double PriceAfter(double price, double trade, double refMoney, bool buy) => refMoney <= 0 ? price : Math.Max(PriceFloor, price * Math.Exp((buy ? 1 : -1) * ImpactK * trade / refMoney));
        public void AddScrap(int i, double qty) { if (qty > 0) M.st[i].shares += qty; }
        public void Gift(int i, double money) { if (money <= 0) return; var s = M.st[i]; s.shares += money / s.price; s.cost += money; }
        public double Value(int i) => M.st[i].shares * M.st[i].price;
        public double TotalValue() { double v = 0; for (int i = 0; i < M.st.Count; i++) v += Value(i); return v; }
        public double Change(int i, int candles)
        {
            var s = M.st[i]; if (s.hist.Count == 0) return 0;
            var b = s.hist[Math.Max(0, s.hist.Count - candles)].o;
            return s.price / b - 1;
        }
    }
}
