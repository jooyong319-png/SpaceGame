using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    /// <summary>
    /// 옛 주식 저장의 종목과 기사 데이터를 환급 계산에만 사용한다.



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

    /// <summary>옛 저장 환급에 필요한 종목 데이터만 남긴다.</summary>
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
        /// <summary>옛 저장의 주식과 레버리지를 저장 시세로 환급하고, 비워서 중복 환급을 막는다.</summary>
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
