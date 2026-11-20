using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 💰 돈 — 대출 · 무한 궤도 · 증권 · 즉석 복권 · 로또 · 1면 · 부품 가게 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ── 대출 (연체 대신) — 언제든 받을 수 있다. 받은 돈 × 배수를 판 수입에서 조금씩 갚는다
        public static double LoanMult = 3;
        /// <summary>새 대출의 갚을 빚 배수 = LoanMult 그대로 · 직접 갚을 때 배수 1 (11-07 금니 2.7 · 상환 할인 1.25 임시안은 11-08 「전으로」에서 거둠)</summary>
        public double LoanMultNow => LoanMult;                               // 💳 11-08 「전으로」 — 금니 · 상환 조절은 다시 자동 상환 몫을 줄인다 (CutRate)
        public double RepayK => 1;
        // ∞ 11-08 사장님 「무한 궤도는 끝나는 게 없다 · 청구서라도 계속」 — 3판마다 케슬러 유지비 · 층마다 ×1.1 · 못 내면 그 층에서 끝 (값 임시)
        public const int EndEvery = 3; public const double EndGrow = 1.1;   // 11-08 사장님 「1.3배는 과하다 · 1.1배로」
        public double EndBillAmount => Math.Ceiling(Math.Max(10, S.endBill) * Math.Pow(EndGrow, Math.Max(0, M.depth - S.endD0)));
        void EndBillStart() { S.endBill = Math.Max(10, S.runAvg) * EndEvery; S.endD0 = M.depth; S.endDue = EndEvery; S.endFail = false; }
        public void EnterEndless()
        {
            Mark("endless");                                                    // 📍 진행 기록
            M.won = false; M.endless = true; if (M.depth < 1) M.depth = 1; if (M.bestDepth < M.depth) M.bestDepth = M.depth;
            EndBillStart();
            S.orbit = MaxOrbit; RollContract(); Preview();
            AddNews(null, Loc.T("무한 궤도 개장 — 청소선, 끝없는 궤도로"), Loc.T("빚은 끝났다. 이제 누가 더 깊이 내려가는지만 남았다."));
        }
        void CheckClean() { if (!M.endless && S.bill >= Bills.Length && S.debt <= 0.5 && CampaignWorkComplete) {   // ∞ 무한 궤도엔 청산이 없다 (09-25 헤드리스 테스트가 잡음 — 다음 판이 청산 출동이 되어 엔딩이 또 떴다)
            S.debt = 0; M.cleanReady = true; } }   // 청구서도 빚도 다 갚아야 청산 출동
        // 💳 11-07 사장님 — 대출은 회사마다 딱 3번(그날 밤 한도 없앰 · 아래 줄) · 한 번에 지금 청구서 금액 그대로 (빌려 바로 납부) · 자동 차감 없이 직접 갚기 · 마지막 할부(완납)엔 대출 없음
        public const int LoanLimit = 3;                                         // 💳 11-19 사장님 「대출도 3번까지」 (wiki/plan-bills-1119.md) — 회사마다 · 전 11-07 밤 한도 없앰(999)
        public int LoansLeft => Math.Max(0, LoanLimit - S.loanN);
        /// <summary>🧾 11-19 이 회사에서 받은 대출 수 (대출 n/3)</summary>
        public int LoansUsed => Math.Min(LoanLimit, S.loanN);
        /// <summary>🧾 11-19 대출금 잔액 — 판 벌이에서 CutRate 만큼 떼어 갚는다 (기한에 남은 할부를 대출이 대신 갚음 · 대출 × LoanMult)</summary>
        public double DebtLeft => Math.Max(0, S.debt);
        // 🎓 11-08 사장님 「첫 판(첫 회사)은 무조건 청산」 (GPT 안 「연수 계약」) — 첫 회사는 파산 없음 · 못 내도 출동 · 못 낸 채 출동할 때마다 청구서 −20% · (마지막 장 대출은 바로 아래 LoanCap 이 다시 막는다)
        public double LoanCap => M.cleanReady || S.bill >= Bills.Length - 1 || LoansLeft <= 0 ? 0 :   // 💳 11-08 사장님 「대출 전으로」 — 마지막 할부(완납)엔 대출이 안 된다
             Math.Max(0, Math.Floor(BillLeft * (1 + 0.2 * Up(7))));   // 🧾 11-19 한도 = 지금 할부 남은 금액 (같은 할부에 거듭 빌리는 건 3번 한도가 막는다 · 전: − 남은 원금 → 일부 납부 뒤 남은 금액이 원금만큼 모자라 파산)
        /// <summary>📒 10-17 사장님 「경제 밸런스 설계안」 디버그 로그 — 판과 판 사이에 나간 돈 (저장 안 함 · playlog 가 쓰고 비운다)</summary>
        public class RunSpend { public double bill, route, skill, loan, repay, shop, luck, stockBuy, stockSell; public readonly List<string> bought = new List<string>(); public int lastOrbit = -1, orbitRun; }
        public readonly RunSpend Spend = new RunSpend();

        public bool TakeLoan(double amt)
        {
            amt = Math.Min(Math.Ceiling(amt), LoanCap);
            if (amt <= 0) return false;
            S.loanN++;
            Spend.loan += amt;
            S.cash += amt; S.debt += amt * LoanMultNow; M.loans++; LogLoan(0, amt); Audit("loan", amt);
            return true;
        }
        void LogLoan(int kind, double amt)
        {
            if (S.loanLog == null) S.loanLog = new List<LoanRec>();
            S.loanLog.Add(new LoanRec { kind = kind, amt = amt, run = S.runs });
            if (S.loanLog.Count > 30) S.loanLog.RemoveAt(0);
        }
        // 🚫 11-07 사장님 「주식 · 복권이 게임성을 망친다」 → 주식 끔 · 11-09 「꺼 둔 기능 코드 덜어내기」로 코드째 뺐다 (wiki/plan-remove-stocks.md · 되살리려면 git 03c3029)
        // 주식 칸 여덟은 저장 칸 번호가 밀리지 않게 자리만 남기고 늘 Retired
        public static readonly HashSet<string> StockNodes = new HashSet<string> { "a_open", "a_auto", "a_read", "a_ins", "a_big", "q_insider", "q_front", "x_eco_route" };
        /// <summary>옛 저장 — 들고 있던 주식 · 걸어 둔 레버리지는 수수료 없이 돈으로 (게임을 켤 때 한 번)</summary>
        public void CloseStocks() => Market.LegacyRefund(S);

        // 🎟 즉석 복권 · 🎱 궤도 로또 (09-23 사장님 「복권 두 가지 다」) — 게임 안 돈만
        readonly Random luck = new Random();                              // 게임 난수와 따로 — 봇 영향 없음
        // 🎟 10-06 개편 (사장님 「상품 개수를 늘리고 1등을 판 벌이 기준으로」 · 시안 Kd11dtfKUykpWiS1P8TLdz)
        //    창 9칸(3×3) · 같은 그림 3개 = 당첨 · 1~8등 · 상품은 판 벌이(평균 판 수입) 기준.
        //    장수 제한 없음 — 한 판 안에서 살수록 표값 ×1.3 (출동하면 원래대로). 돈 기대값 ≈ 표값의 0.73 + 물건.
        public static readonly string[] ScratchSym = { Loc.T("황금 금고"), Loc.T("금고"), Loc.T("부품"), Loc.T("오르브"), Loc.T("로켓"), Loc.T("위성"), Loc.T("연료통"), Loc.T("고철") };   // 1등 → 8등
        public static readonly double[] ScratchOdds = { 0.002, 0.008, 0.02, 0.025, 0.035, 0.045, 0.065, 0.10 };   // 등수마다 당첨 확률 · 🎟 11-08 사장님 「당첨 확률 30%까지」 합 27.2% → 30% (전: 0.001, 0.006, 0.015, 0.02, 0.03, 0.04, 0.06, 0.10)
        public static readonly double[] ScratchK = { 3, 1, 0, 0.5, 0.25, 0, 0, 0.1 };   // 🎟 11-08 사장님 「복권 코어 빼고 돈으로」 — 4등 코어 1 → 오르브 판 벌이 × 2                              // 돈 상품 = 판 벌이 × K
        public const int ScratchCells = 9;
        public static string RankName(int n) => Loc.En ? n + (n == 1 ? "st" : n == 2 ? "nd" : n == 3 ? "rd" : "th") : n + "등";   // 🌐 1등 · 1st
        public double ScratchBase => Math.Max(10, Math.Round(ShopBase * 0.15 / 10) * 10);   // 첫 장 = 판 벌이의 15%
        public const double ScratchGrow = 1.3;                                    // 장마다 오르는 배수 (10-06 사장님 「표값 내려가는 건 빼자」)
        public const int ScratchStar = 8;                                         // ★ 와일드 별 — 칸 번호 (등수 그림 0~7 뒤)
        int ScratchPaidN => S.scratchRun == S.runs ? S.scratchN : 0;               // 이번 판에 돈 내고 산 장수
        int ScratchFreeUsed => S.scratchRun == S.runs ? S.scratchFree : 0;
        static double RoundPrice(double v) => v < 100 ? Math.Round(v) : Math.Round(v / 10) * 10;   // 작은 값은 1 단위 — 10 단위면 초반 ×1.3 이 안 보였다
        public double ScratchPrice => Math.Max(10, RoundPrice(ScratchBase * Math.Pow(ScratchGrow, ScratchPaidN)));
        public int ScratchLeft => S.freeTix + (Lv("l_free") > 0 ? Math.Max(0, 2 - ScratchFreeUsed) : 0);   // 공짜로 긁을 수 있는 장수 (돈 내고는 제한 없음)
        public double ScratchCost => ScratchLeft > 0 ? 0 : ScratchPrice;
        public double ScratchMoney(int tier) => Math.Round(ShopBase * ScratchK[tier] * (Lv("l_jack") > 0 && tier <= 1 ? 2 : 1));   // 잭팟 — 1 · 2등만 ×3
        int scratchWin = -1;                                                     // 긁어서 다 보이면 받는다
        public void DebugScratchWin(int w) => scratchWin = w;                     // 시험용 — 이 등수로 받기
        public string ScratchText;                                               // 받은 것 한 줄 (화면에 띄운다)
        /// <summary>한 장 산다 — 돌려주는 값 = 9칸의 그림 (등수 번호 0~7 · null = 못 삼). win = 당첨 등수 (0 = 1등 · -1 꽝)</summary>
        // 🎟 10-16 사장님 「계속 공짜로 넘길 수 있게 · 원하는 미리보기 칸이 나오면 사는 거야 · 자유를 주는 거」
        // 다음 표를 미리 만들어 두고(등수 · 9칸이 이미 정해짐) 칸 하나(투시경이면 둘)를 보여 준다. 사면 바로 그 표 (10-18 넘기기 단추 뺌)
        int[] nextCells, nextPeek; int nextWin = -1;
        public int[] NextCells { get { if (nextCells == null) RollNext(); return nextCells; } }
        public int[] NextPeek { get { if (nextCells == null) RollNext(); return nextPeek; } }
        void RollNext()
        {
            nextCells = MakeTicket(out nextWin);
            int n = Lv("l_more") > 0 ? 2 : 1; var idx = new List<int>();
            while (idx.Count < n) { int c = luck.Next(ScratchCells); if (!idx.Contains(c)) idx.Add(c); }
            nextPeek = idx.ToArray();
        }
        public int[] ScratchBuy(out int win, bool paid = false)
        {
            win = -1;
            if (!paid && ScratchLeft <= 0 || S.cash < ScratchCost) return null;   // 🎟 11-07 밤 사장님 「구매 단추는 왼쪽 아래로 따로」 — paid 일 때만 돈 내고 산다           // 🎟 11-07 사장님 「공짜 복권만 · 계속 누르다 유료를 눌러 버림」 — 돈 내고는 못 산다
            double cost = ScratchCost;
            if (S.scratchRun != S.runs) { S.scratchRun = S.runs; S.scratchN = 0; S.scratchFree = 0; }
            if (S.freeTix > 0) S.freeTix--;                                    // 공짜 표부터 — 값은 안 오른다
            else if (Lv("l_free") > 0 && S.scratchFree < 2) S.scratchFree++;
            else S.scratchN++;
            S.cash -= cost; Spend.luck += cost;
            Audit("scratch_ticket", -cost, cost == 0 ? "free" : "paid");
            if (nextCells == null) RollNext();
            var cells0 = nextCells; win = nextWin; scratchWin = win; nextCells = null;   // 보던 표를 그대로 산다 · 다음 표는 새로
            return cells0;
        }
        int[] MakeTicket(out int win)
        {
            win = -1;
            double u = luck.NextDouble() / (1 + 0.3 * Lv("l_luck")), acc = 0;    // 행운의 긁개 — 단계마다 +30% (10-06 · 등수가 늘어 +50% 는 과했다)
            for (int k = 0; k < ScratchOdds.Length; k++) { acc += ScratchOdds[k]; if (u < acc) { win = k; break; } }
            // 9칸 — 당첨 그림 셋 + 나머지는 같은 그림이 둘까지만 (다른 셋이 생기지 않게)
            // ★ 와일드 별 — 있으면 당첨 셋 중 하나가 별이 되고, 나머지는 한 장씩만 (둘 + 별이 뜻밖의 당첨이 되지 않게)
            bool star = Lv("l_wild") > 0 && luck.NextDouble() < 0.08;
            int cap = star ? 1 : 2;
            var cells = new List<int>(); var cnt = new int[ScratchSym.Length];
            if (win >= 0) { cells.Add(win); cells.Add(win); cells.Add(star ? ScratchStar : win); cnt[win] = 99; }
            else if (star) cells.Add(ScratchStar);
            while (cells.Count < ScratchCells) { int c = luck.Next(ScratchSym.Length); if (cnt[c] >= cap) continue; cnt[c]++; cells.Add(c); }
            for (int i = cells.Count - 1; i > 0; i--) { int j = luck.Next(i + 1); (cells[i], cells[j]) = (cells[j], cells[i]); }
            return cells.ToArray();
        }
        /// <summary>다 긁으면 받는다 — 돌려주는 값 = 받은 돈 (돈 아닌 것은 ScratchText 로)</summary>
        public double ScratchClaim()
        {
            int w = scratchWin; scratchWin = -1; ScratchText = null;
            if (w < 0)
            {
                Audit("scratch_result", 0, "miss");   // ↺ 다시 긁기 — 꽝이면 25% 로 공짜 표
                if (Lv("l_again") > 0 && luck.NextDouble() < 0.25) { S.freeTix++; ScratchText = Loc.T("꽝 · 다시 긁기! 공짜 표 1장"); }
                return 0;
            }
            double got = ScratchMoney(w), R0 = ShopBase;
            string head = RankName(w + 1) + " · " + ScratchSym[w] + Loc.T(" 셋");   // 10-22 긴 줄표 빼기 (게임 문구 규칙)
            switch (w)
            {
                case 0: ScratchText = head + " · +" + Math.Round(got) + " · " + FreePart(); break;
                case 2: ScratchText = head + " · " + FreePart(); break;
                case 5: if (S.nDmg < 30) { S.nDmg = 30; ScratchText = head + Loc.T(" · 다음 판 화력 +30%"); } else { got = Math.Round(R0 * 0.3); ScratchText = head + Loc.T(" · 이미 걸려 있어 오르브로 +") + got; } break;   // 겹치지 않는다
                case 6: if (S.nFuel < 10) { S.nFuel = 10; ScratchText = head + Loc.T(" · 다음 판 연료 +10초"); } else { got = Math.Round(R0 * 0.3); ScratchText = head + Loc.T(" · 이미 걸려 있어 오르브로 +") + got; } break;
                default: ScratchText = head + " · +" + Math.Round(got); break;
            }
            if (w <= 1 && Lv("l_jack") > 0) ScratchText += Loc.T(" · 잭팟!");
            got = Math.Round(got); S.cash += got; Audit("scratch_result", got, "rank=" + (w + 1));
            return got;
        }
        string FreePart()
        {   // 가게 진열대 부품 하나 (없으면 일반 · 희귀 중 하나) — 제 칸에 끼운다
            if (S.gearV > 0) { GearReward(0, GearPartFirst + (int)(((long)gearStartSeed + S.runs * 7L) % 5), "gear_scratch"); return Loc.T("부품") + Loc.T(" 무료"); }
            var pick = new List<int>();
            if (S.shop != null) for (int q = 0; q < S.shop.Count; q++) { int id = S.shop[q]; if (id >= 0 && id < Parts.Defs.Length && !ShopSold(q)) pick.Add(id); }   // 11-15 산 칸은 빼고
            bool shelf = pick.Count > 0;
            if (!shelf) for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].rar <= 1 && PartUseful(i) && (S.parts == null || Array.IndexOf(S.parts, i) < 0)) pick.Add(i);
            if (pick.Count == 0) return Loc.T("부품") + Loc.T(" 무료");
            int got = pick[luck.Next(pick.Count)];
            if (shelf) { int k = S.shop.IndexOf(got); S.shopDone |= 1 << k; }   // 11-15 진열 칸은 그대로 두고 「장착됨」
            if (S.parts == null || S.parts.Length != 5) S.parts = new[] { -1, -1, -1, -1, -1 };
            int slot = Parts.Defs[got].slot, old = S.parts[slot];
            if (old >= 0 && Parts.Defs[old].rar >= Parts.Defs[got].rar)
            {   // 10-31 끼고 있던 더 좋은 부품을 말없이 덮어쓰던 것 — 돈으로 준다
                double sv = ScrapValue(got); S.cash += sv;
                return Parts.Defs[got].name + Loc.T(" · 더 좋은 부품 보유 · 오르브로 +") + Math.Round(sv);
            }
            if (old >= 0) S.cash += ScrapValue(old);                            // 빠진 부품은 고철 값 (PickOffer 와 같게)
            S.parts[slot] = got;
            return Parts.Defs[got].name + Loc.T(" 무료");
        }

        public double LottoPrice => Math.Max(20, Math.Round(BillAmount * 0.03));
        public bool LottoBuy(int a, int b, int c)
        {
            if (S.lotto.Count >= 3 || S.cash < LottoPrice || a == b || b == c || a == c) return false;
            S.cash -= LottoPrice; Spend.luck += LottoPrice; Audit("legacy_ticket",-LottoPrice);
            S.lotto.Add(new LottoTicket { a = a, b = b, c = c, round = S.lottoRound, price = LottoPrice });
            return true;
        }
        /// <summary>출동이 끝날 때 — 궤도 로또는 09-24 뺐다 · 옛 저장에 남은 표만 값을 돌려준다 (11-09 추첨 코드 삭제)</summary>
        void LottoDraw()
        {
            if (S.lotto.Count == 0) return;
            foreach (var t in S.lotto) { S.cash += t.price; Audit("legacy_ticket_refund",t.price); }
            S.lotto.Clear();
        }

        public bool LoanAndPay()
        {
            if (S.cash >= BillAmount) return PayBill();
            double need = BillAmount - S.cash;
            if (need > LoanCap) return false;
            TakeLoan(need);
            return PayBill();
        }
        public bool RepayDebt()
        {
            double p = Math.Min(S.cash, Math.Ceiling(S.debt / RepayK));   // 상환 할인 — 낸 돈 × RepayK 만큼 빚이 준다
            if (p <= 0) return false;
            S.cash -= p; S.debt = Math.Max(0, S.debt - p * RepayK); LogLoan(2, p * RepayK); Spend.repay += p; Audit("debt_payment", -p);
            CheckClean();
            return true;
        }
        // 🔩 부품 가게 — 진열 셋, 출동이 끝날 때마다 새로. 값은 지금 청구서에 맞춰 오른다

        // 🎁 10-10 스테이지 보상 — 청구서 한 장 = 스테이지 하나. 부품 셋(서로 다른 칸) 중 하나 · 등급은 카드마다 따로 굴린다
        public static readonly double[][] OfferOdds =
        {   //            일반   희귀   영웅    전설
            new[] { 0.70, 0.25, 0.045, 0.005 },   // 청구서 1~3장
            new[] { 0.50, 0.35, 0.12,  0.03 },    // 4~6
            new[] { 0.35, 0.40, 0.20,  0.05 },    // 7~9
            new[] { 0.25, 0.40, 0.27,  0.08 },    // 10~12
        };
        public int OfferTier => Math.Min(OfferOdds.Length - 1, Math.Max(0, (LegacyBill(RouteBill) - 1) / 3) + (S.gateStage ? GateTierUp : 0));   // 관문을 깬 스테이지는 한 구간 위
        public static double[] GateOdds = { 0.20, 0.40, 0.30, 0.10 };   // 🔧 11-15 관문 첫 돌파 부품 전용 등급 확률 (일반 · 희귀 · 영웅 · 전설) — 사장님 「부품 두 개 연달아 → 하나로」 로 도착 부품을 없애 부품 수가 반 · 봇 bal 20 완납 116 → 140분 (한 구간 위 줄 · 두 구간 위도 비슷) · 이 줄 = 121분 · 파산 2/20 · {0.1,0.4,0.35,0.15} = 105분 · null 이면 OfferOdds 한 구간 위
        public static double[] GearOfferOdds = { 0.40, 0.42, 0.15, 0.03 };   // 11-20 장비 규칙 인양품 등급 확률 (일반 · 희귀 · 영웅 · 전설 · 전설은 GearLegendFrom 행성부터)
        public static int GateOddsFrom = 0;   // 🔧 11-15 지구 관문부터 (화성부터 = 형태별 bal 10 미사일 197 · 레이저 198분 · 달부터 = 전기 9/10 완주 · 지구부터 = 작살 150 · 전기 126 · 미사일 135 · 레이저 164분)
        public static int GateTierUp = 1;   // 관문을 깬 스테이지는 한 구간 위 (GateOdds 가 없을 때)
        public bool OfferGold; public int OfferTierShown, OfferFam = -1;
        public void DebugRollOffer() => RollOffer();                            // 시험용                                                  // 화면용 — 관문 스테이지 보상이었나
        /// <summary>11-07 사장님 「주무기 관련 아이템이 내가 낀 무기가 아닌 게 많이 나온다」 — 무기 · 배 전용 효과는 지금 쓸 수 있을 때만 진열</summary>
        public bool WeaponOn(int w) => S.weapon == w || S.weapon2 == w;
        public bool PartUseful(int id)
        {
            if (id < 0 || id >= Parts.Defs.Length || Parts.Retired(id)) return false;   // 🔩 11-13 은퇴 부품은 진열 · 보상 · 공짜에 안 나옴
            foreach (var k in Parts.Defs[id].k)
                switch (k)
                {
                    case "charge": if (Ship != LaserShip) return false; break;                 // 레이저선
                    case "holo": if (!WeaponOn(5)) return false; break;                        // 홀로 포대
                    case "whip": if (!WeaponOn(2)) return false; break;                        // 전자 채찍
                    case "shockp": if (!WeaponOn(2) && !WeaponOn(8)) return false; break;     // 채찍 · 레일건
                    case "frost": if (Ship != 5) return false; break;                          // 냉동선 서리 원
                    case "drone": if (!DronesOn) return false; break;
                    case "wproc": if (OwnedWeapons == 0) return false; break;                  // 🔩 11-13 전기 부적 — 보조 무기가 있을 때만
                    case "vgain": case "vfocus": if (!VolleyOn) return false; break;           // 🔩 전탄을 열기 전엔 진열 안 함
                    case "hole": if (Lv("b_n") <= 0) return false; break;                     // 블랙홀
                    case "blast": case "spread": if (!WeaponOn(1) && !WeaponOn(4) && Ship != 4 && Ship != 6) return false; break;   // 궤도 포격 · 기뢰 · 미사일선 · 분열탄선
                    case "fee0": case "div": return false;                                    // 주식을 끄면 증권사 배지는 안 나옴
                }
            return true;
        }
        void RollOffer()
        {
            if (S.offer == null) S.offer = new List<int>();
            S.offer.Clear(); OfferGold = S.gateStage; OfferTierShown = OfferTier;
            var odds = S.gearV > 0 ? GearOfferOdds : S.gateStage && GateOdds != null && Frontier >= GateOddsFrom ? GateOdds : OfferOdds[OfferTier]; var slots = new List<int>();   // 11-20 장비 규칙은 GearOfferOdds (전 관문 인양품 전설 10% × 셋 → 6분에 전설 부품)   // 🔧 11-15 GateOddsFrom 앞 관문은 예전 줄
            var fp = FamPoints(); int top = -1; for (int f = 0; f < FamCount; f++) if (fp[f] > 0 && (top < 0 || fp[f] > fp[top])) top = f;   // 🧬 한 장은 지금 가장 많이 모은 계열
            OfferFam = top;
            for (int k = 0; k < 3; k++)
            {
                double u = Rnd(), acc = 0; int rar = 0;
                for (int r = 0; r < 4; r++) { acc += odds[r]; if (u < acc) { rar = r; break; } rar = r; }
                if (k == 0 && (odds == GateOdds || odds == GearOfferOdds && OfferGold) && rar < 1) rar = 1;
                if (S.gearV > 0 && rar == 3 && Frontier < GearLegendFrom) rar = 2;   // 🔧 11-15 GPT 「부품 수를 등급 운으로 메우면 불운한 진행이 길어짐」 — 관문 부품 첫 장은 희귀 이상
                for (int down = rar; down >= 0 && S.offer.Count == k; down--)
                {   // 그 등급에 남은 칸이 없으면 한 등급 아래로
                    var pool = new List<int>();
                    for (int pass = 0; pass < 2 && pool.Count == 0; pass++)
                        for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].rar == down && !slots.Contains(Parts.Defs[i].slot) && (S.parts == null || Array.IndexOf(S.parts, i) < 0) && PartUseful(i) && (pass == 1 || k != 0 || top < 0 || PartFam(i) == top)) pool.Add(i);
                    if (pool.Count > 0) { int id = pool[rng.Next(pool.Count)]; S.offer.Add(id); slots.Add(Parts.Defs[id].slot); }
                }
            }
            S.gateStage = false;
        }
        public double ScrapValue(int id) => id < 0 || id >= Parts.Defs.Length ? 0 : Math.Max(10, Math.Round(ShopBase * Parts.RarPrice[Parts.Defs[id].rar] * 0.25 / 10) * 10);   // 빠진 부품 · 건너뛰기 = 판 벌이 × 등급 값의 ¼
        /// <summary>k = 0~2 고르기 · -1 건너뛰기(셋 중 제일 싼 것의 고철 값)</summary>
        public bool PickOffer(int k)
        {
            if(!R.over)return false;
            if (S.offer == null || S.offer.Count == 0) return false;
            if (k < 0 || k >= S.offer.Count) { double best = double.MaxValue; foreach (var id in S.offer) best = Math.Min(best, ScrapValue(id)); S.cash += best; S.offer.Clear(); OpenSalvage(); return true; }
            int got = S.offer[k];
            if (S.gearV > 0)
            {
                var item = GearCreate(GearPartFirst + Parts.Defs[got].slot, Parts.Defs[got].rar);
                item.template = got; GearReceive(item); Audit("gear_offer"); S.offer.Clear(); OpenSalvage(); return true;
            }
            if (S.parts == null || S.parts.Length != 5) S.parts = new[] { -1, -1, -1, -1, -1 };
            int slot = Parts.Defs[got].slot, old = S.parts[slot];
            if (old >= 0) S.cash += ScrapValue(old);
            S.parts[slot] = got; S.offer.Clear(); OpenSalvage();
            return true;
        }
        /// <summary>★ 1면 조작 — 옛 저장에 남은 고르기만 (11-09 증권 속보는 뺐다 · 신문 기사로만 나간다)</summary>
        public void PickFront(int k)
        {
            int id = k == 0 ? S.front1 : S.front2; S.front1 = S.front2 = -1;
            if (id < 0) return;
            S.frontPick = id;                                                 // 📰 내일 1면 확정 — 다음 출동을 시작할 때 발행
        }
        void PublishFront()
        {
            int id = S.frontPick; S.frontPick = -1;
            if (id < 0 || id >= Market.NewsBook.Length) return;
            var nd = Market.NewsBook[id]; string h = nd.head.Replace(Loc.T("[소문] "), "");
            AddNews(null, Loc.T("오늘 1면 · ") + h, Loc.T("궤도일보 1면. (편집장은 청소선에서 온 제보라고만 했다)"));
        }
        // 🔩 가게 v2 (09-24 사장님 24번 「너무 비싸기만 하다 · 판마다 바뀌고 · 돈으로 바꾸고 · 가격 다양하게」)
        public double ShopBase => Math.Max(80, Math.Round((S.runAvg > 0 ? S.runAvg : 0) / 10) * 10);   // 💰 09-26 사장님 「전설이 너무 싸」 — 청구서가 아니라 한 판 벌이에 묶는다
        // 🧳 11-15 가게 진열 · 값 · 사기는 SweepSim.Shop.cs 로 옮김 (보급 3 + 약한 칸 맞춤 부품 2)
        // 🗺 11-13 사장님 「맵은 정말 작은 상태로 시작 → 궤도 확장을 살 때마다 커지는 게 느껴지게 · 후반엔 오늘의 2.5배 넘게」
        //    띠 폭 배수 Widen = 0.5(새 게임) + 0.175 × 단계 (20단계 = 4.0) + 광역 궤도 0.5 → 지구 바깥 반지름 223 → 807 (오늘 296의 0.75 → 2.7배)
        //    단계마다 바깥 반지름이 같은 만큼(지구 +26) 커진다 — 초반 한 단계가 크게 보이고, 잔해 수는 넓이를 따라 는다 (JunkDens)
        public const int WideMax = 20;
        public const double WideStart = 0.5, WideStep = 0.175, MegaWide = 0.5;
        public static double WidenAt(int lv) => WideStart + WideStep * Math.Max(0, Math.Min(WideMax, lv));
        public static int WideLvFor(double widen) => Math.Max(0, Math.Min(WideMax, (int)Math.Ceiling((widen - WideStart) / WideStep - 1e-9)));   // 옛 저장 — 그 폭 이상이 되는 가장 낮은 단계
        public double Widen => MapLegacy ? 1 + 0.1 * Math.Min(6, Lv("o_wide")) + (Lv("o_mega") > 0 ? 0.5 : 0) : WidenAt(Lv("o_wide")) + (Lv("o_mega") > 0 ? MegaWide : 0);   // ◆ 광역 궤도 +0.5      // 🔴 정비소에서 산다 (사장님 09-23: "맵 크기도 여기서 늘리게")
        public double BoAt(double widen) { var o = Orbits[S.orbit]; return o.bi + (o.bo - o.bi) * widen; }
        public double Bo => BoAt(Widen);
        public double AreaAt(double widen) { var o = Orbits[S.orbit]; double b = BoAt(widen); return (b * b - o.bi * o.bi) / (o.bo * o.bo - o.bi * o.bi); }   // 오늘 기본 띠(폭 1) 넓이 대비
        /// <summary>🗺 맵 배율 — 카메라 크기 ÷ 폭 1 일 때 (1 미만은 1). 무기 범위는 √ 만큼(RadK) · 드론 거리 · 블랙홀 용량은 그대로(MapK) 키운다</summary>
        public double MapK { get { MapCalc(); return mapK; } }
        public double RadK => Math.Pow(MapK, RadPow) * SkRadK * (1 + GearCurrentLine("rad"));
        public const double RadPow = 0.3;   // 🗺 11-13 √ → 0.3제곱 · 최대 맵에서 잔해 · 범위가 화면에서 더 작게 (빽빽함 줄이기 · 판정 · 그림 같이)
        public static double GateSz = 1;   // 🗺 11-13 작은 맵(폭 1 미만)에선 관문도 카메라만큼 작게 · 지구를 덮지 않게
        /// <summary>🗺 잔해 판정 · 그림 배율 — Rad(d) 가 정적이라 sim 이 계산할 때마다 넣는다 (게임은 이 값으로 부드럽게 따라간다)</summary>
        public static double JunkK = 1;
        public static readonly int[] JunkDens = { 80, 82, 85, 88, 89, 90, 91, 93, 94, 96, 100, 104, 108, 112, 116 };   // 🪐 11-14 행성 15 (끼운 셋은 앞뒤 사이)   // 🗺 행성 순위별 — 오늘 기본 띠 넓이에 들어가는 잔해 수 (지구 새 게임 33개 · 끝 1000개)
        int mapKey = -1, mapN; double mapMul = 1, mapK = 1;
        void MapCalc()
        {
            int wl = Lv("o_wide"), mg = Lv("o_mega") > 0 ? 1 : 0, bill = Math.Min(15, LegacyBill(RouteBill));   /* 11-14 옛 12장 기준 — 벌이 곡선 그대로 · 11-19 할부 6장 뒤엔 행성 순위로 (RouteBill) */
            int key = ((S.orbit * 32 + wl) * 2 + mg) * 16 + bill;
            if (key != mapKey)
            {
                mapKey = key; var o = Orbits[S.orbit]; double w = Widen;
                if (MapLegacy) { int lraw = (int)(Math.Max(o.nMin, Math.Min(o.nMax, OldJunkByBill[Math.Min(8, bill)])) * AreaAt(w)), lcap = Math.Min(200, 50 + 15 * bill) + mg * 100; mapN = Math.Min(lraw, lcap); mapMul = Math.Max(1.0, (double)lraw / lcap) * (lcap + FormValK) / lcap; mapK = 1; JunkK = 1; return; }
                mapN = Math.Max(JunkMin, Math.Min(JunkCapMax, (int)Math.Round(JunkDens[Math.Min(JunkDens.Length - 1, Rank)] * AreaAt(w))));
                // 💰 벌이는 옛 규칙(11-12까지 · 폭 1~2.1 · 상한 50~300)에 묶는다 — 잔해가 옛보다 적으면 한 개 값 그대로, 많으면 (옛 수 ÷ 새 수)^0.75
                double wOld = Math.Max(1, Math.Min(1.6, w - mg * MegaWide)) + mg * MegaWide;
                int raw = (int)(Math.Max(o.nMin, Math.Min(o.nMax, OldJunkByBill[Math.Min(8, bill)])) * AreaAt(wOld));
                int cap = Math.Min(200, 50 + 15 * bill) + mg * 100, oldN = Math.Max(1, Math.Min(raw, cap));
                double oldMul = Math.Max(1.0, (double)raw / cap) * (cap + FormValK) / cap;
                mapMul = oldMul * Math.Min(1, Math.Pow((double)oldN / mapN, DensPow));
                mapK = Math.Max(1, ViewHalfAt(w) / ViewHalfAt(1));
            }
            JunkK = Math.Pow(mapK, RadPow); GateSz = MapLegacy ? 1 : Math.Pow(Math.Min(1, ViewHalfAt(Widen) / ViewHalfAt(1)), 2.5);
        }
        /// <summary>🔧 시험용 — 11-12까지 맵 규칙(폭 1 시작 · 잔해 50~300 · 범위 배율 없음)으로 봇 비교. 환경 변수 SWEEP_MAP_OLD=1 (게임에선 늘 꺼짐)</summary>
        public static bool MapLegacy = Environment.GetEnvironmentVariable("SWEEP_MAP_OLD") == "1";
        public static double DensPow = double.TryParse(Environment.GetEnvironmentVariable("SWEEP_DENS_POW"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double dp) ? dp : 1.5;                                  // 🗺 잔해가 늘어난 만큼 한 개 값을 깎는 세기 (0 = 안 깎음 · 1 = 화면 전체 값 그대로)
        public double BillAmount => BillLeft;                                    // 🧾 11-19 지금 할부의 남은 금액 (옛 이름 그대로 — 대출 · 화면이 쓴다)
        /// <summary>🧾 11-19 지금 할부의 전체 금액 (낸 것 빼기 전)</summary>
        public double BillFull => S.bill < Bills.Length ? Math.Round(Bills[S.bill].m * BillMul * BillK[S.bill]) * EcoK : 0;
        /// <summary>🧾 11-19 지금 할부의 남은 금액 — S.billAmount 는 k_eco 전 값 (-1 = 아직 안 냄)</summary>
        public double BillLeft => S.bill < Bills.Length ? (S.billAmount >= 0 ? S.billAmount * EcoK : BillFull) : 0;
        /// <summary>🧾 11-19 지금 할부에 이미 낸 금액</summary>
        public double BillPaid => Math.Max(0, BillFull - BillLeft);
        double EcoK => Lv("k_eco") > 0 ? 1.1 : 1;
        /// <summary>🧾 11-19 남은 금액을 정한다 (일부 납부 · 압류 딱지)</summary>
        void SetBillLeft(double left) { S.billAmount = Math.Max(0, left) / EcoK; }
        /// <summary>🧾 11-19 언제든 일부 납부 — 정비고(판과 판 사이)에서 원하는 만큼 · 남은 금액보다 많으면 남은 금액만 · 다 내면 그 할부 납부 완료</summary>
        public bool PayPart(double amount)
        {
            if (R == null || !R.over || S.bill >= Bills.Length || M.cleanReady) return false;
            double left = BillLeft, amt = Math.Min(Math.Floor(Math.Min(amount, S.cash)), Math.Ceiling(left));
            if (amt <= 0) return false;
            S.cash -= amt; Spend.bill += amt; Audit("bill_part", -amt);
            if (amt >= left - 0.5) { S.billAmount = -1; FinishBill(); return true; }
            SetBillLeft(left - amt);
            return true;
        }
        /// <summary>🧾 11-19 기한까지 남은 출동 판 수 (납부일이면 0)</summary>
        public int BillRunsLeft => S.bill >= Bills.Length || S.overdue ? 0 : Math.Max(0, S.billDue);
        /// <summary>🧾 11-19 최근 판 벌이 평균 (최근 6판 · 없으면 판 벌이 평균)</summary>
        public double RecentEarn { get { if (S.runEarn == null || S.runEarn.Count == 0) return Math.Max(0, S.runAvg); double t = 0; foreach (var e in S.runEarn) t += e; return t / S.runEarn.Count; } }
        /// <summary>🧾 11-19 「모자람 예상」 = 최근 판 벌이 평균 × 남은 판 − 남은 금액 (음수면 그만큼 모자람 · 가진 돈은 안 셈)</summary>
        public double BillForecast => S.bill >= Bills.Length || M.cleanReady ? 0 : RecentEarn * BillRunsLeft - BillLeft;
        /// <summary>🧾 11-19 가진 돈까지 센 예상 (음수면 모자람)</summary>
        public double BillForecastCash => S.bill >= Bills.Length || M.cleanReady ? 0 : S.cash + RecentEarn * BillRunsLeft - BillLeft;
        /// <summary>🧾 11-19 우주선 지분 — 낸 할부 수 (0~6)</summary>
        public int ShipShare => Math.Min(S.bill, Bills.Length);
        public static double[] BillK = { 1, 1, 1, 1, 1, 1 };   // 🧾 11-19 할부 6장 맞춤 배수 (봇 timeline 40 · bal 20) — 전 청구서 15장 배수는 git 11-18 판 (1.08932 … 118182)
        // 🧾 11-15 1장 BillK 1.30719 → 2.0 (연료비 300 → 459 · 사장님 「초반 답답한 느낌이 전혀 없음」 · 봇 지구 4판 → 5판 목표)
        public static double BotEarn = 1;                                    // 🤖 봇 전용 — 사장님만큼 연쇄를 못 터뜨리니 벌이를 곱해 준다 (게임에선 늘 1)
        // 11-18 B 1~3장 BillK 2 · 3.268 · 40.305 → 1.089 · 1.133 · 0.871 (459 · 7,500 · 37만 → 250 · 2,600 · 8,000) — 형태 전 빔(EarlyBeam) 벌이에 맞춤 · 3장 납부가 형태 해금 (봇 timeline 20: 1장 6.5 · 2장 12.4 · 3장 21.4분)
        // 11-18 F 15장 157576 → 118182 (×0.75 · 마지막 구매 뒤 완납까지 무구매 P50 6.9분 · 5분 넘는 씨앗 34/40 — 설계 §6.2 F 「마지막 9분 무구매 반복 5분 넘으면」 · 15장은 총시간 최후 조정 수단)
        // 11-18 D 4장 43 → 25.8 (250만 → 150만 · 케레스 36 → 30.5 · 목성 41.6 → 38.7 · 채찍 31 → 29.7 · 기뢰 37 → 32)
        // 11-18 C 4장 BillK 128.999 → 43 (789만 → 250만) — 소행성대 도착 뒤 봇이 4장 몫을 모으느라 7분 동안 아무것도 못 사 채찍 37 · 전탄 38 · 호송 35분으로 밀렸다 (40씨앗: 채찍 30 · 전탄 31 · 호송 28 · 케레스 34 · 목성 41 · 완납 113)
        public const double BillMul = 5.1;                                   // 🧾 09-26 사장님 기록(첫 청구서 5판에 400 · 판당 150) 기준 — 봇의 약 3배로 올림                                   // 🧾 09-26 사장님 「청구서 아직 쉬움」 — 청구서 전체 배수 (봇으로 맞춤)
        void ApplyPerm() { foreach (var kid in M.perm) if (NodeIx.TryGetValue(kid, out int ki) && S.lv[ki] < Nodes[ki].max) S.lv[ki] = Nodes[ki].max; if (S.lv[NodeIx["w_hub"]] < 1) S.lv[NodeIx["w_hub"]] = 1; GrantMainGun(); }   // ⚔ 무기고는 사지 않는다 — 처음부터 열려 있다 (09-26 사장님 「왜 필요한지 모르겠음」)
        public bool CanBankrupt => S.endFail || !M.cleanReady && S.bill < Bills.Length && (S.bill >= 1 || S.overdue);   // 🧾 11-19 할부 6장 — 1차를 낸 뒤부터 (전 청구서 3장 ≈ 21분)   // ∞ 유지비를 못 내면 파산으로 새 회사   // 10-31 첫 청구서도 — 대출까지 다 쓰고 납부일을 맞으면 갚기 · 파산 · 출동 다 막혔다
        public int Unread { get { int n = 0; foreach (var it in M.news) if (!it.read) n++; return n; } }
        public const int JunkCapMax = 1000, JunkMin = 24;                     // 🗺 11-13 화면 잔해 상한 1000 (전: 200 · 10-25 사장님 「맵에 너무 많아」 — 이제 맵이 작게 시작해 넓이만큼만 는다)
        public int JunkCap { get { MapCalc(); return mapN; } }                  // 🗺 이 맵에 떠 있을 잔해 수 = 행성 밀도 × 넓이 (지구 새 게임 33 · 지구 끝 772 · 먼 행성 끝 1000)
        static readonly int[] OldJunkByBill = { 90, 110, 130, 150, 175, 200, 230, 260, 260 };   // 11-12까지 잔해 수 — 이제 벌이 기준(MapCalc)에만 쓴다
        public int JunkTarget => JunkCap;
        public static double FormValK = 20;                                   // 🧹 10-26 무리가 상한을 넘어 들어오던 몫(40 · 평균 약 20개)을 값으로 — 상한 80 이면 ×1.25 · 200 이면 ×1.1 (봇 FORMVAL)
        public double JunkCapMul { get { MapCalc(); return R != null && R.clean ? 400.0 / mapN : mapMul; } }   // 🗺 11-13 한 개 값 — 옛 규칙 한 개 값 × 밀도 보정 (MapCalc)

    }
}
