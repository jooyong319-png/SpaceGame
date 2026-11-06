using System;

namespace SalvageRun.Orbit.Sim
{
    /// <summary>
    /// 🎰 11-06 결산 쇼다운 (사장님 「끝나고 나온 돈을 주식에 걸고 그 자리에서 청산될지 몇 배 불려줄지 보여주고 바로 지급」 · GPT 세션 01a1afd7 · wiki/plan-showdown-1106.md)
    /// 판이 끝나면 이번 판 고철의 절반(과감한 결산이면 75%)을 그 자리 시세로 팔아 건다 → 청산(0) 또는 ×배수 돈 즉시.
    /// 나머지는 고철로 남는다. 판마다 한 번 · 다시 걸기 없음. 분포는 고정(차트와 무관) · 숫자는 임시(사장님 몫).
    /// </summary>
    public partial class SweepSim
    {
        // 원금 포함 배수 · 확률 (합 1) — 기대 0.975 (11-06 임시)
        public static readonly double[] SdMul = { 0, 1.5, 2, 3, 5, 10 };
        public static readonly double[] SdOdds = { 0.52, 0.28, 0.12, 0.055, 0.02, 0.005 };
        public int SdForce = -1;
        readonly Random sdRng = new Random(7177);                          // 게임 난수와 따로

        SweepRun SR => LastRun;                                             // 결산이 읽는 판 (관문을 깨면 R 은 다음 행성 미리보기로 바뀐다)
        public double SdFrac => 1;                                          // 11-06 사장님 「이번 판 번 걸 다 써야 해」
        public double SdTopMul => Lv("l_jack") > 0 ? 15 : 10;               // 잭팟 — 최고 배수 ×15 (11-06 GPT: 기대값이 1을 크게 넘지 않게)
        public double SdRefund => 0;                                        // 11-06 사장님 「청산은 무조건 100%」
        public double SdPriceK => 1 + 0.01 * Lv("l_luck");                  // 시세 감각 — 걸 때 판매가 +1% (단계마다)
        public int LottoOff(string id) => 0;                                 // 🎟 복권 칸 id 를 쇼다운이 물려받음 · 옛 복권 효과는 꺼짐
        public bool SdNoImpact => false;                                    // 11-06 GPT — 판매 조건은 거래소와 같게 (수수료 면제는 StockFee 로)

        /// <summary>이번 판에 건다면 팔 고철 양 (종류별)</summary>
        double SdQty(int i) => SR != null && i < SR.haul.Length && Mk != null && i < Mk.M.st.Count ? Math.Min(Mk.M.st[i].shares, SR.haul[i] * SdFrac) : 0;   // 번 것 전부 (소수까지)
        public double SdQtyTotal { get { double q = 0; if (SR == null) return 0; for (int i = 0; i < SR.haul.Length; i++) q += SdQty(i); return q; } }
        public double SdHaulTotal { get { double q = 0; if (SR == null) return 0; for (int i = 0; i < SR.haul.Length; i++) q += SR.haul[i]; return q; } }

        /// <summary>건다면 걸리는 돈 (판매 견적)</summary>
        public double SdQuote()
        {
            if (Mk == null || SR == null) return 0; double m = 0;
            for (int i = 0; i < SR.haul.Length && i < Mk.M.st.Count; i++) { double q = SdQty(i); if (q <= 0) continue; var st = Mk.M.st[i]; m += SdNoImpact ? q * st.price : Market.SellGot(st.price, q, StockFee, ScrapRef); }
            return Math.Floor(m * SdPriceK);
        }
        public bool SdCan => SR != null && SR.over && !S.inRun && !SR.clean && SR.sdState == 0 && Mk != null && SdQuote() >= 1;

        /// <summary>고철로 받기 — 아무것도 안 바뀐다 (이미 창고에 있다)</summary>
        public void SdTake() { if (SR != null && SR.sdState == 0) SR.sdState = 1; }

        /// <summary>건다 — 팔고 · 뽑고 · 바로 지급. 연출(오르는 차트)은 화면이 SR.sdMul · sdPeak 로 그린다</summary>
        public void SdBet()
        {
            if (!SdCan) return;
            double stake = 0;
            for (int i = 0; i < SR.haul.Length && i < Mk.M.st.Count; i++)
            {
                double q = SdQty(i); if (q <= 0) continue; var st = Mk.M.st[i];
                if (SdNoImpact) { stake += q * st.price; st.cost *= 1 - q / st.shares; st.shares -= q; }
                else stake += Mk.Sell(i, q / st.shares, StockFee, ScrapRef);
                SR.sdSold[i] = q;
            }
            stake = Math.Floor(stake * SdPriceK);
            double u = sdRng.NextDouble(), acc = 0; int k = 0;
            double[] odds = SdOdds;   // 11-06 GPT — 분포는 고정 (행운 표식 뺌)
            for (k = 0; k < odds.Length - 1; k++) { acc += odds[k]; if (u < acc) break; }
            if (SdForce >= 0) { k = SdForce; SdForce = -1; }   // 에디터 캡처용
            double mul = k == SdMul.Length - 1 ? SdTopMul : k == 1 && Lv("l_again") > 0 ? 1.6 : k == 4 && Lv("l_more") > 0 ? 6 : SdMul[k];   // 큰손 — ×5 → ×6   // 단골 — ×1.5 → ×1.6
            double pay = Math.Floor(stake * mul);
            if (mul <= 0) { pay = Math.Floor(stake * SdRefund); S.sdLoseRun++; S.sdRebound = Lv("l_wild") > 0; }
            else S.sdLoseRun = 0;
            // 오르는 길 — 청산이면 대부분 낮은 곳에서 터진다 (GPT: 높이 갔다 터지는 건 드물게 · 놓친 느낌 피로)
            double v = sdRng.NextDouble();
            SR.sdPeak = mul > 0 ? mul : 1 + (v < 0.8 ? 0.6 * v : 0.5 + 1.5 * (v - 0.8) / 0.2);
            SR.sdState = 2; SR.sdStake = stake; SR.sdMul = mul; SR.sdPay = pay;
            S.cash += pay; M.sdBets++; if (mul >= 5) M.sdBig++;
            Eco("쇼다운", "x" + mul, stake, 0, 0, pay);
        }
        /// <summary>재기 추진력 — 청산 다음 판 화력 ×1.1</summary>
        public double SdReboundK => S.sdRebound && R != null && !R.over ? 1.1 : 1;
    }
}
