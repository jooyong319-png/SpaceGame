using System;

namespace SalvageRun.Orbit.Sim
{
    /// <summary>🎰 11-07 사장님 「증권에 숏다운 — 배율을 골라 걸고, 위 선에 닿으면 벌고 아래 선에 닿으면 청산 · 끝날 때까지 아무것도 못 함 ·
    /// 정해진 시간 말고 진짜 증권 그래프가 자연스럽게 움직이게」.
    /// 고른 종목의 실제 시세로 결판 — 시작가 P0 · 배율 L · 그 종목 흔들림 vol (봉 하나):
    ///   아래 선 = P0 × (1 − a) → 건 금액 전부 잃음 (청산)        a = SdK × vol
    ///   위 선   = P0 × (1 + a(L−1)) → 건 금액 × L 받음 (이길 확률 약 1/L · 평균 본전)
    /// 걸려 있는 동안만 시장이 SdSpeed 배로 흐른다 (봉 약 1.2초 · 시간 제한 없음 — 선에 닿을 때까지).</summary>
    public partial class SweepSim
    {
        public static readonly int[] SdLev = { 2, 3, 5, 10 };
        public static double SdK = 2, SdSpeed = 4;                             // 임시 — 선 거리(흔들림 몇 배) · 시장 빠르기
        public static double SdA(int stock) => SdK * Math.Max(0.005, Market.Defs[stock].vol);
        /// <summary>11-07 사장님 「롱 숏 포지션」 — side 1 롱(오르면 이김) · -1 숏(내리면 이김). 선은 방향만 뒤집는다 (확률 약 1/L 그대로)</summary>
        /// 숏은 롱의 거울(비율) — 시세는 % 로 움직여서, 같은 금액 간격이면 ×10 숏 성공이 롱의 절반쯤(7% 대 13%)이었다
        public static double SdTgtOf(double p0, int stock, int lev, int side) { double m = 1 + SdA(stock) * (lev - 1); return side >= 0 ? p0 * m : p0 / m; }
        public static double SdLiqOf(double p0, int stock, int side) { double m = 1 - SdA(stock); return side >= 0 ? p0 * m : p0 / m; }
        public double SdTgt => SdTgtOf(S.sdP0, S.sdStock, S.sdLev, S.sdSide);
        public double SdLiq => SdLiqOf(S.sdP0, S.sdStock, S.sdSide);
        public bool SdCan(double stake) => R != null && R.over && Mk != null && !S.sdOn && stake >= 1 && stake <= S.cash;
        /// <summary>11-07 사장님 — 매수해 들고 있는 종목엔 레버리지를 못 건다 (장기 보유와 단기 도박을 떼어 둠)</summary>
        public bool SdHeld(int stock) => Mk != null && stock >= 0 && stock < Mk.M.st.Count && Mk.M.st[stock].shares > 0;
        /// <summary>지금 값으로 친 손익 (화면용) — 청산선이면 −건 금액, 위 선이면 +건 금액×(L−1)</summary>
        public double SdPnl { get { if (!S.sdOn || Mk == null) return 0; double r = Mk.M.st[S.sdStock].price / S.sdP0; if (S.sdSide < 0) r = 1 / r; return S.sdStake * (r - 1) / SdA(S.sdStock); } }   // 숏은 거울 비율로

        /// <summary>⏩ 11-07 사장님 「출동 끝나고 바로 레버리지 · 실제 주식으로 (출동 중 속보를 잘 본 사람이 유리하게 · 알려 줄 필요는 없음)」
        /// 돌려 보기 전에 건다 — 시장을 따로 빨리 돌리지 않고 돌려 보기(출동 중 실제 시세 · 속보)가 곧 결판. 들고 있는 종목도 됨</summary>
        public bool CatchBetStart(int stock, double stake, int lev, int side)
        {
            stake = Math.Floor(stake);
            if (!SdCan(stake) || stock < 0 || stock >= Mk.M.st.Count) return false;
            S.cash -= stake;
            S.sdOn = true; S.sdCatch = true; S.sdStock = stock; S.sdLev = lev; S.sdSide = side >= 0 ? 1 : -1; S.sdStake = stake; S.sdP0 = Mk.M.st[stock].price; S.sdLast = 0; S.sdClock = Mk.M.clock; S.sdCandleT = 0; S.sdCandles = 0; S.sdSpeed = 1;
            return true;
        }
        /// <summary>돌려 보기가 끝났는데 선에 안 닿았으면 — 그 자리 손익으로 정산 (S.sdLast = 2 · 받은 돈 S.sdLastPay)</summary>
        public void CatchBetSettle()
        {
            if (!S.sdOn || !S.sdCatch) return;
            double pay = Math.Max(0, Math.Floor(S.sdStake + SdPnl));
            S.sdOn = false; S.sdCatch = false; S.sdLast = 2; S.sdLastPay = pay; S.cash += pay;
        }

        public bool SdStart(int stock, double stake, int lev, int side = 1)
        {
            stake = Math.Floor(stake);
            if (!SdCan(stake) || stock < 0 || stock >= Mk.M.st.Count || SdHeld(stock)) return false;
            S.cash -= stake;
            S.sdOn = true; S.sdCatch = false; S.sdStock = stock; S.sdLev = lev; S.sdSide = side >= 0 ? 1 : -1; S.sdStake = stake; S.sdP0 = Mk.M.st[stock].price; S.sdLast = 0; S.sdClock = Mk.M.clock; S.sdCandleT = 0; S.sdCandles = 0;
            S.sdSpeed = SdSpeed * (lev - 1);                                   // 11-07 배율이 클수록 선이 멀어 오래 걸렸다(×10 평균 40초 · 길면 2분) → 평균 약 6~7초로 맞춤 (확률은 그대로)
            return true;
        }

        /// <summary>걸려 있는 동안 매 프레임 — 시장을 빨리 돌리고 선에 닿으면 끝 (S.sdLast = 1 익절 · −1 청산)</summary>
        public void SdTick(double dt)
        {
            if (!S.sdOn || Mk == null) return;
            double ct = S.sdCandleT; if (Mk.UpdateOne(S.sdStock, dt * S.sdSpeed, ref ct)) S.sdCandles++; S.sdCandleT = ct;   // 11-07 그 종목 하나만 빨리 · 다른 종목 · 배당은 멈춤
            SdCheck();
        }

        /// <summary>선에 닿았나 — 닿으면 결판 (S.sdLast = 1 익절 · −1 청산)</summary>
        public void SdCheck()
        {
            if (!S.sdOn || Mk == null) return;
            double p = Mk.M.st[S.sdStock].price;
            int sd = S.sdSide >= 0 ? 1 : -1;
            if ((p - SdTgt) * sd >= 0) { S.sdOn = false; S.sdCatch = false; S.sdLast = 1; S.sdLastPay = Math.Floor(S.sdStake * S.sdLev); S.cash += S.sdLastPay; }
            else if ((p - SdLiq) * sd <= 0) { S.sdOn = false; S.sdCatch = false; S.sdLast = -1; S.sdLastPay = 0; }
        }
    }
}
