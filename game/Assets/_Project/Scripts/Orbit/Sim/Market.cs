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
        public float push; public int pushLeft;                           // 뉴스 여파 — 봉마다 더해지는 기울기 · 남은 봉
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
        public float takeProfit = 0.2f, stopLoss = 0.15f;                 // 자동 매도 기준 (칸을 사야 쓴다)
        public int nextNews = -1; public float nextNewsT;                 // 다음 속보 (내부자 정보가 미리 본다)
    }

    public struct StockDef { public string id, name, sector, desc; public double mu, vol, div; public int orbit; }   // orbit = 이 행성 항로가 열려야 상장 (0 = 처음부터)
    public struct NewsDef { public string head, body; public string[] up, down; public float size; public bool rumor; }

    public class Market
    {
        public const float CandleSec = 6f;
        public const int Keep = 240;                                    // 1분 봉 24개 (증권 방 09-24)
        public static readonly StockDef[] Defs =
        {
            new StockDef { id = "kes",   name = Loc.T("케슬러 금융"),   sector = Loc.T("금융"), desc = Loc.T("안정 · 배당"),     mu = 0.0010, vol = 0.016, div = 0.0012 },
            new StockDef { id = "ins",   name = Loc.T("궤도 보험"),     sector = Loc.T("금융"), desc = Loc.T("안정"),            mu = 0.0010, vol = 0.022, div = 0.0006 },
            new StockDef { id = "fuel",  name = Loc.T("지구 연료공사"), sector = Loc.T("연료"), desc = Loc.T("경기 민감"),     mu = 0.0012, vol = 0.032, div = 0 },
            new StockDef { id = "ship",  name = Loc.T("청소선 조선"),   sector = Loc.T("조선"), desc = Loc.T("성장주"),          mu = 0.0020, vol = 0.042, div = 0 },
            new StockDef { id = "moon",  name = Loc.T("달 기지 조합"),  sector = Loc.T("달"),   desc = Loc.T("무난"),            mu = 0.0015, vol = 0.034, div = 0 },
            new StockDef { id = "mars",  name = Loc.T("화성 제련소"),   sector = Loc.T("화성"), desc = Loc.T("변동 큼"),        mu = 0.0018, vol = 0.055, div = 0 },
            new StockDef { id = "jup",   name = Loc.T("목성 선박"),     sector = Loc.T("목성"), desc = Loc.T("대박 아니면 쪽박"), mu = 0.0008, vol = 0.085, div = 0 },
            new StockDef { id = "sat",   name = Loc.T("토성 고리 관광"), sector = Loc.T("관광"), desc = Loc.T("테마주"),          mu = 0.0012, vol = 0.07,  div = 0 },
            // 🛰 10-02 관문 공로주 — 먼 항로가 열리면 상장 (wiki/plan-stocks.md) · 뒤에 붙인다 (옛 저장의 보유 주식 순서가 그대로)
            new StockDef { id = "belt",  name = Loc.T("소행성 광업"),   sector = Loc.T("소행성대"), desc = Loc.T("광산주"),     mu = 0.0016, vol = 0.05,  div = 0, orbit = 5 },
            new StockDef { id = "deep",  name = Loc.T("심우주 탐사"),   sector = Loc.T("심우주"), desc = Loc.T("꿈의 주식"),     mu = 0.0014, vol = 0.075, div = 0, orbit = 6 },
        };
        // 🗞 증권 속보 — up / down 은 종목 id 또는 업종 이름. size = 몇 봉에 걸쳐 오를 · 내릴 총 크기
        public static readonly NewsDef[] NewsBook =
        {
            new NewsDef { head = Loc.T("화성 모래 폭풍 장기화 — 제련 설비 멈춰"), body = Loc.T("화성 적도 일대의 모래 폭풍이 한 달째. 제련소 굴뚝이 멈췄다."), down = new[] { "mars" }, size = 0.22f },
            new NewsDef { head = Loc.T("화성 제련소, 신형 용광로 가동"), body = Loc.T("고철을 두 배 빠르게 녹이는 용광로가 불을 붙였다."), up = new[] { "mars" }, size = 0.2f },
            new NewsDef { head = Loc.T("달 기지 확장 승인"), body = Loc.T("달 뒷면 기지 확장 계획이 의회를 통과했다."), up = new[] { "moon", "ship" }, size = 0.16f },
            new NewsDef { head = Loc.T("달 기지 누수 사고"), body = Loc.T("달 기지 3구역에서 공기가 샜다. 다친 사람은 없다."), down = new[] { "moon" }, size = 0.15f },
            new NewsDef { head = Loc.T("목성 폭풍 속 선박 실종"), body = Loc.T("목성 대적점 근처에서 화물선 두 척과 연락이 끊겼다."), down = new[] { "jup", "ins" }, size = 0.3f },
            new NewsDef { head = Loc.T("목성 선박, 초대형 계약 따내"), body = Loc.T("목성 수소 운송 10년 계약. 역대 최대 규모다."), up = new[] { "jup" }, size = 0.35f },
            new NewsDef { head = Loc.T("토성 고리 관광 예약 폭주"), body = Loc.T("고리 사이를 나는 관광선 표가 석 달 치 매진됐다."), up = new[] { "sat" }, size = 0.28f },
            new NewsDef { head = Loc.T("토성 관광선 충돌 — 운항 중단"), body = Loc.T("고리 파편에 관광선이 긁혔다. 당분간 운항을 쉰다."), down = new[] { "sat", "ins" }, size = 0.3f },
            new NewsDef { head = Loc.T("지구 연료값 급등"), body = Loc.T("궤도 연료 값이 한 주 만에 40% 뛰었다."), up = new[] { "fuel" }, down = new[] { "ship", "sat" }, size = 0.16f },
            new NewsDef { head = Loc.T("연료 과잉 생산 — 값 폭락"), body = Loc.T("정유 궤도 공장이 너무 많이 만들었다."), down = new[] { "fuel" }, up = new[] { "ship" }, size = 0.14f },
            new NewsDef { head = Loc.T("케슬러 금융, 금리 인상"), body = Loc.T("빌려준 오르브의 이자를 올렸다. 청소 업계는 한숨."), up = new[] { "kes" }, down = new[] { "ship" }, size = 0.1f },
            new NewsDef { head = Loc.T("케슬러 금융 회계 의혹"), body = Loc.T("장부에 이상한 구멍이 있다는 내부 제보가 나왔다."), down = new[] { "kes", "ins" }, size = 0.14f },
            new NewsDef { head = Loc.T("청소선 조선, 수주 잔고 사상 최대"), body = Loc.T("주문이 밀려 3년 치 일감이 쌓였다."), up = new[] { "ship" }, size = 0.2f },
            new NewsDef { head = Loc.T("궤도 파편 경보 — 보험 청구 급증"), body = Loc.T("충돌 사고가 잇따르며 보험금 청구가 쏟아진다."), down = new[] { "ins" }, up = new[] { "ship" }, size = 0.14f },
            new NewsDef { head = Loc.T("궤도 보험, 보험료 인상 승인"), body = Loc.T("파편 사고가 잦아지자 당국이 보험료 인상을 허락했다."), up = new[] { "ins" }, size = 0.16f },
            new NewsDef { head = Loc.T("무사고 100일 — 보험사 실적 호조"), body = Loc.T("석 달 넘게 큰 충돌이 없었다. 보험사 금고가 두둑하다."), up = new[] { "ins", "kes" }, size = 0.14f },
            new NewsDef { head = Loc.T("청소선 조선, 선체 결함 리콜"), body = Loc.T("지난해 만든 청소선 절반에서 용접 결함이 나왔다."), down = new[] { "ship" }, size = 0.2f },
            new NewsDef { head = Loc.T("조선소 노동자 파업"), body = Loc.T("청소선 조선 궤도 조선소가 멈췄다. 임금 협상은 난항."), down = new[] { "ship" }, size = 0.15f },
            new NewsDef { head = Loc.T("[소문] 화성 금맥 발견?"), body = Loc.T("확인되지 않은 소문. 화성 제련소가 금맥을 찾았다는 이야기가 돈다."), up = new[] { "mars" }, size = 0.3f, rumor = true },
            new NewsDef { head = Loc.T("[소문] 목성 선박 부도 임박?"), body = Loc.T("확인되지 않은 소문. 목성 선박이 돈이 말랐다는 말이 돈다."), down = new[] { "jup" }, size = 0.35f, rumor = true },
            new NewsDef { head = Loc.T("[소문] 달 기지 새 광산?"), body = Loc.T("확인되지 않은 소문. 달 뒷면에서 새 광맥이 나왔다고 한다."), up = new[] { "moon" }, size = 0.25f, rumor = true },
            new NewsDef { head = Loc.T("소행성 광업, 백금 광맥 채굴 시작"), body = Loc.T("소행성대 깊은 곳에서 백금 덩어리가 줄줄이 나왔다."), up = new[] { "belt" }, size = 0.22f },
            new NewsDef { head = Loc.T("소행성 채굴선 충돌 — 광구 폐쇄"), body = Loc.T("채굴선 두 척이 암석 사이에서 부딪혔다. 광구가 닫혔다."), down = new[] { "belt", "ins" }, size = 0.24f },
            new NewsDef { head = Loc.T("[소문] 소행성대 희토류 독점?"), body = Loc.T("확인되지 않은 소문. 소행성 광업이 희토류 광구를 통째로 샀다는 말."), up = new[] { "belt" }, size = 0.3f, rumor = true },
            new NewsDef { head = Loc.T("심우주 탐사, 외계 신호 해독"), body = Loc.T("천왕성 너머에서 잡힌 신호의 첫 줄을 풀었다고 밝혔다."), up = new[] { "deep" }, size = 0.35f },
            new NewsDef { head = Loc.T("심우주 탐사선 통신 두절"), body = Loc.T("해왕성 궤도를 지나던 탐사선과 연락이 끊겼다."), down = new[] { "deep" }, size = 0.32f },
            new NewsDef { head = Loc.T("[소문] 심우주 탐사, 외행성 독점 계약?"), body = Loc.T("확인되지 않은 소문. 외행성 탐사권을 혼자 따냈다는 이야기."), up = new[] { "deep" }, size = 0.35f, rumor = true },
            new NewsDef { head = Loc.T("[소문] 토성 관광 정부 지원금?"), body = Loc.T("확인되지 않은 소문. 관광 업계에 지원금이 풀린다는 말."), up = new[] { "sat" }, size = 0.3f, rumor = true },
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
                    var s = new StockState { price = 40 + rng.NextDouble() * 160 };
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
            double drift = d.mu + extra + (s.pushLeft > 0 ? s.push : 0);
            s.price *= Math.Exp(drift * k - 0.5 * d.vol * d.vol * k + d.vol * Math.Sqrt(k) * N());
            s.price = Math.Max(0.5, s.price);
            s.ch = Math.Max(s.ch, (float)s.price); s.cl = Math.Min(s.cl, (float)s.price);
        }

        /// <summary>📈 11-07 레버리지 — 그 종목 하나만 흐른다 (다른 종목 · 배당 · 속보는 멈춤). 봉이 닫히면 true</summary>
        public bool UpdateOne(int i, double dt, ref double candleT)
        {
            var s = M.st[i]; Wiggle(i, s, dt); candleT += dt;
            if (candleT < CandleSec) return false;
            candleT -= CandleSec; Close(s); return true;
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

        bool Hits(int i, string[] keys) { if (keys == null) return false; foreach (var k in keys) if (k == Defs[i].id || k == Defs[i].sector) return true; return false; }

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
                float pu = dir * size / n * (0.7f + (float)rng.NextDouble() * 0.6f);
                if (Frozen) deferred.Add((M.clock + frozenT, i, pu, n));     // ⏩ 출동 중 속보 — 값은 나중에 돌려 볼 때 그 시각에
                else { s.push = pu; s.pushLeft = n; }
            }
            var mn = new MarketNews { head = head, body = body, dir = up != null ? 1 : -1, rumor = rumor, t = M.clock };
            M.news.Add(mn);
            if (M.news.Count > 8) M.news.RemoveAt(0);
            if (Frozen) deferredNews.Add((M.clock + frozenT, mn)); else LastFired = mn;   // ⏩ 11-07 돌려 볼 때 「이 속보가 지금 반영」 연출용
            OnNews?.Invoke(head, body);
        }
        public event Action<string, string> OnNews;

        // ⏩ 11-07 사장님 「출동 중엔 장이 닫히고, 끝나고 증권에서 출동 시간만큼 빠르게 · 속보는 출동 중에 나오고 그걸 돌려 볼 때 반영」
        public bool Frozen; double frozenT; readonly List<(double at, int i, float push, int n)> deferred = new List<(double, int, float, int)>();
        readonly List<(double at, MarketNews n)> deferredNews = new List<(double, MarketNews)>(); public MarketNews LastFired;   // 마지막으로 값이 반영되기 시작한 속보
        /// <summary>출동 중 — 값은 그대로, 속보 시계만 흐른다</summary>
        public void NewsTick(double dt)
        {
            if (!Frozen) { Frozen = true; frozenT = 0; }
            frozenT += dt; M.newsT += (float)dt;
            if (M.newsT >= M.nextNewsT)
            {
                var nd = NewsBook[M.nextNews];
                if (NewsLuck > 0 && HitsHeld(nd.down) && rng.NextDouble() < NewsLuck)   // 🍀 행운의 부적 — 출동 중 속보에도 (11-07 빠져 있던 것)
                {
                    var good = new List<int>(); for (int k = 0; k < NewsBook.Length; k++) if (!HitsHeld(NewsBook[k].down)) good.Add(k);
                    if (good.Count > 0) nd = NewsBook[good[rng.Next(good.Count)]];
                }
                Publish(nd.head, nd.body, nd.up, nd.down, nd.size, nd.rumor); RollNews();
            }
        }
        public double NewsLuck;
        /// <summary>장이 닫혀 있으면 돌려 볼 때 그 시각에 · 열려 있으면 바로 — 값 한 번 올림 (★ 내부자 거래)</summary>
        public void Bump(int i, double mul) { if (Frozen) bumps.Add((M.clock + frozenT, i, mul)); else M.st[i].price *= mul; }
        readonly List<(double at, int i, double mul)> bumps = new List<(double, int, double)>();

        /// <summary>내 게임에서 일어난 일 → 속보 (행성 허가 · 파산 · 큰 연쇄 …)</summary>
        public void GameEvent(string head, string body, string[] up, string[] down, float size) => Publish(head, body, up, down, size, false);

        /// <summary>시간이 흐른다. 돌려주는 값 = 배당 · 자동 매도로 들어온 돈</summary>
        public double Update(double dt, double holdDrift, double luck, double fee, double divBonus)
        {
            double got = 0; Frozen = false;
            M.clock += (float)dt; M.candleT += (float)dt; M.newsT += (float)dt;
            for (int k = bumps.Count - 1; k >= 0; k--) if (bumps[k].at <= M.clock) { M.st[bumps[k].i].price *= bumps[k].mul; bumps.RemoveAt(k); }
            for (int k = deferred.Count - 1; k >= 0; k--) if (deferred[k].at <= M.clock) { var q = deferred[k]; M.st[q.i].push = q.push; M.st[q.i].pushLeft = q.n; deferred.RemoveAt(k); }   // ⏩ 출동 중 속보가 그 시각에 반영
            for (int k = 0; k < deferredNews.Count; k++) if (deferredNews[k].at <= M.clock) { LastFired = deferredNews[k].n; deferredNews.RemoveAt(k); k--; }
            for (int i = 0; i < M.st.Count; i++) Wiggle(i, M.st[i], dt, M.st[i].shares > 0 ? holdDrift : 0);
            if (M.newsT >= M.nextNewsT)
            {
                var nd = NewsBook[M.nextNews];
                if (luck > 0 && HitsHeld(nd.down) && rng.NextDouble() < luck)          // 🍀 행운의 부적 — 내 종목 악재를 피해 간다 (내 종목을 안 때리는 다른 속보로). 호재로 바꾸면 10분에 ×2 까지 나와서 약하게 (09-24 점검)
                {
                    var good = new List<int>();
                    for (int k = 0; k < NewsBook.Length; k++) if (!HitsHeld(NewsBook[k].down)) good.Add(k);
                    if (good.Count > 0) nd = NewsBook[good[rng.Next(good.Count)]];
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

        public double Buy(int i, double money, double fee)
        {
            if (money <= 0) return 0;
            var s = M.st[i];
            s.shares += money * (1 - fee) / s.price; s.cost += money;
            return money;
        }
        public double Sell(int i, double frac, double fee)
        {
            var s = M.st[i];
            if (s.shares <= 0) return 0;
            frac = Math.Min(1, Math.Max(0, frac));
            double sh = s.shares * frac, got = sh * s.price * (1 - fee);
            s.cost *= 1 - frac; s.shares -= sh;
            if (s.shares < 1e-9) { s.shares = 0; s.cost = 0; }
            return got;
        }
        /// <summary>주식을 거저 준다 — 금액만큼 지금 값으로 (사은품 · 공로주 · 10-02). 평균가 계산에는 받은 값으로 들어간다</summary>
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
