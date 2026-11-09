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

    /// <summary>11-09 주식은 코드째 뺐다 — 옛 저장을 읽고 환급하는 데 쓰는 종목 · 기사 데이터만 남김 (시세 엔진은 git 03c3029)</summary>
    public static class Market
    {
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

        /// <summary>🚫 11-07 주식을 끈 뒤 옛 저장 — 들고 있던 주식 · 걸어 둔 레버리지를 수수료 없이 돈으로 (11-09 시세 엔진을 빼며 SweepSim.CloseStocks · Market.Sell · SdPnl 에서 옮김)
        /// 돈에 바로 더한다 · 값은 저장된 시세 그대로 · 종목마다 내림 · 다시 불러도 두 번 주지 않는다 (주식 0 · 레버리지 끔으로 저장)</summary>
        public static void LegacyRefund(SweepState S)
        {
            var st = S.market != null && S.market.st.Count <= Defs.Length ? S.market.st : null;   // 종목이 더 많은 저장은 예전에도 시장을 새로 만들며 비웠다
            if (S.sdOn)
            {
                double pnl = 0;
                if (st != null && S.sdStock >= 0 && S.sdStock < st.Count && S.sdP0 > 0) { double r = st[S.sdStock].price / S.sdP0; if (S.sdSide < 0) r = 1 / r; pnl = S.sdStake * (r - 1) / (LegacySdK * Math.Max(0.005, Defs[S.sdStock].vol)); }
                S.cash += Math.Max(0, Math.Floor(S.sdStake + pnl)); S.sdOn = false; S.sdCatch = false;
            }
            S.sdLast = 0;
            if (st != null) foreach (var x in st) if (x.shares > 0) { S.cash += Math.Floor(x.shares * x.price); x.shares = 0; x.cost = 0; }   // 예전처럼 종목마다 바로 더한다 (11-09 GPT — 합계를 한 번에 더하면 소수 끝자리가 다를 수 있다)
        }
        const double LegacySdK = 2;                                             // 옛 레버리지 선 거리 (SweepSim.SdK)
    }
}
