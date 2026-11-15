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
        public int LoansLeft => 999;                                            // 💳 11-07 밤 사장님 「대출 3번 한도는 없애고 창문에 붙는 건 유지」
        // 🎓 11-08 사장님 「첫 판(첫 회사)은 무조건 청산」 (GPT 안 「연수 계약」) — 첫 회사는 파산 없음 · 못 내도 출동 · 못 낸 채 출동할 때마다 청구서 −20% · (마지막 장 대출은 바로 아래 LoanCap 이 다시 막는다)
        public double LoanCap => M.cleanReady || S.bill >= Bills.Length - 1 ? 0 :   // 💳 11-08 사장님 「대출 전으로」 — 마지막 할부(완납)엔 대출이 안 된다
             Math.Max(0, Math.Floor(BillAmount * (1 + 0.2 * Up(7)) - S.debt / LoanMultNow));   // 한도 = 지금 청구서 금액 − 남은 원금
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
            var pick = new List<int>();
            if (S.shop != null) foreach (var id in S.shop) if (id >= 0 && id < Parts.Defs.Length) pick.Add(id);
            bool shelf = pick.Count > 0;
            if (!shelf) for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].rar <= 1 && PartUseful(i) && (S.parts == null || Array.IndexOf(S.parts, i) < 0)) pick.Add(i);
            if (pick.Count == 0) return Loc.T("부품") + Loc.T(" 무료");
            int got = pick[luck.Next(pick.Count)];
            if (shelf) { int k = S.shop.IndexOf(got); S.shop.RemoveAt(k); if (k == S.shopSale) S.shopSale = -1; else if (k < S.shopSale) S.shopSale--; }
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
        public bool ShopOpen => S.merchant;                                     // 🛒 10-17 사장님 「상인 오는 날만 열리게」 — 청구서 두 장마다 떠돌이 상인 · 출동하면 떠남 (10-10 「늘 열림」에서 바꿈)
        public const int MerchantEvery = 2;                                     // 청구서 몇 장마다 상인이 들르나
        public void MerchantArrive() { S.merchant = true; RollShop(); S.freeRoll = true; S.rolls = 0; Emit(SwEv.Pop, EX, EY - 140, 0, 3, Loc.T("떠돌이 상인 도착")); }

        // 🎁 10-10 스테이지 보상 — 청구서 한 장 = 스테이지 하나. 부품 셋(서로 다른 칸) 중 하나 · 등급은 카드마다 따로 굴린다
        public static readonly double[][] OfferOdds =
        {   //            일반   희귀   영웅    전설
            new[] { 0.70, 0.25, 0.045, 0.005 },   // 청구서 1~3장
            new[] { 0.50, 0.35, 0.12,  0.03 },    // 4~6
            new[] { 0.35, 0.40, 0.20,  0.05 },    // 7~9
            new[] { 0.25, 0.40, 0.27,  0.08 },    // 10~12
        };
        public int OfferTier => Math.Min(OfferOdds.Length - 1, Math.Max(0, (LegacyBill(S.bill) - 1) / 3) + (S.gateStage ? 1 : 0));   // 관문을 깬 스테이지는 한 구간 위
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
            var odds = OfferOdds[OfferTier]; var slots = new List<int>();
            var fp = FamPoints(); int top = -1; for (int f = 0; f < FamCount; f++) if (fp[f] > 0 && (top < 0 || fp[f] > fp[top])) top = f;   // 🧬 한 장은 지금 가장 많이 모은 계열
            OfferFam = top;
            for (int k = 0; k < 3; k++)
            {
                double u = Rnd(), acc = 0; int rar = 0;
                for (int r = 0; r < 4; r++) { acc += odds[r]; if (u < acc) { rar = r; break; } rar = r; }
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
        public double ShopBase => Math.Max(80, Math.Round((S.runAvg > 0 ? S.runAvg : BillAmount * 0.15) / 10) * 10);   // 💰 09-26 사장님 「전설이 너무 싸」 — 청구서가 아니라 한 판 벌이에 묶는다
        public const int Cons0 = 200;
        public static readonly string[] ConsName = { Loc.T("연료 캔"), Loc.T("복권 묶음"), Loc.T("과부하 탄창"), Loc.T("감정 할인권") };
        public static readonly string[] ConsDesc = { Loc.T("다음 판 연료 +10초"), Loc.T("공짜 즉석 복권 +3장"), Loc.T("다음 판 화력 +20%"), Loc.T("다음 판 모든 값 +15%") };
        static readonly double[] ConsPrice = { 0.12, 0.1, 0.22, 0.25 };   // 09-26 밤 절반으로
        public static readonly string[] ConsHelp = { Loc.T("다음 출동 한 판만 연료 +10초. 이후 사라짐"), Loc.T("공짜 즉석 복권 3장. 조종실 복권기에서 긁기 · 표값 없음"), Loc.T("다음 출동 한 판 동안 모든 무기 화력 +20%"), Loc.T("다음 출동 한 판 동안 부순 잔해 값 +15%") };   // 📖 가게 카드 자세히
        public static bool IsCons(int id) => id >= Cons0 && id < Cons0 + ConsName.Length;
        public double PartPrice(int id)
        {
            double b = ShopBase, p = id == Parts.Key ? b * 2.5 : IsCons(id) ? b * ConsPrice[id - Cons0] : b * Parts.RarPrice[Parts.Defs[id].rar];
            if (!IsCons(id) && id != Parts.Key) p = Math.Max(Parts.RarFloor[Parts.Defs[id].rar], p);   // 👑 등급 바닥 — 희귀 천왕성 · 영웅 카이퍼 · 전설 오르트쯤 열린다 (Parts.RarFloor)
            double jit = 1 + 0.15 * Math.Sin(id * 12.9898 + S.runs * 78.233);          // 판마다 조금씩 다른 값
            return Math.Max(10, Math.Round(p * jit * (1 - 0.05 * Up(8)) * (TierOf(FamPoints()[FamMoney]) >= 2 ? 0.85 : 1) / 10) * 10);   // 🧬 돈 2단계 상인 −15%
        }
        public double ShelfPrice(int k) => S.shop == null || k < 0 || k >= S.shop.Count ? 0 : Math.Max(10, Math.Round(PartPrice(S.shop[k]) * (k == S.shopSale ? 0.5 : 1) / 10) * 10);
        public double RerollPrice => S.freeRoll ? 0 : Math.Round(ShopBase * 0.15 * Math.Pow(2, S.rolls) * (Lv("e_shop") > 0 ? 0.5 : 1) / 10) * 10;   // 누를수록 두 배 · 출동하면 처음부터 (09-26)
        // 🛒 11-07 가게 진열 등급 — 청구서 단계마다 (일반 · 희귀 · 영웅 · 전설) · 값 임시 (사장님 플레이로 맞춤)
        public static readonly double[][] ShopOdds =
        {
            new[] { 0.80, 0.17, 0.03, 0.00 },   // 청구서 1~3장
            new[] { 0.55, 0.32, 0.11, 0.02 },   // 4~6
            new[] { 0.30, 0.40, 0.23, 0.07 },   // 7~9
            new[] { 0.15, 0.35, 0.35, 0.15 },   // 10~12
        };
        public int ShopTier => Math.Min(ShopOdds.Length - 1, Math.Max(0, LegacyBill(S.bill) / 3));   // 11-14 옛 12장 기준
        int ShopSpecialRar => ShopTier == 0 ? 1 : 2;                             // 상인 「이번만」 칸 — 초반엔 희귀 이상 · 그 뒤엔 영웅 이상
        public void RollShop()
        {
            if (S.shop == null) S.shop = new List<int>();
            S.shop.Clear();
            var used = new HashSet<int>(S.parts ?? new int[0]);
            bool key = false;
            for (int c = 0; c < 2; c++) { int ci; do ci = Cons0 + rng.Next(ConsName.Length); while (S.shop.Contains(ci)); S.shop.Add(ci); }   // 🧃 소모품 둘 (싸다)
            for (int n = 0; n < 4; n++)
            {
                if (!key && Rnd() < 0.18) { key = true; }   // 🔮 11-08 사장님 「가게에서 코어 빼자」 — 진열에 안 올린다 (Rnd 는 그대로 굴려 봇 난수 순서 유지)
                for (int t = 0; t < 30; t++)
                {
                    double u = Rnd(), acc = 0; int rar = 0; var so = ShopOdds[ShopTier]; for (int q = 0; q < 4; q++) { acc += so[q]; rar = q; if (u < acc) break; }   // 🛒 11-07 사장님 「초반엔 싼 물건 위주 · 후반엔 비싼 것 위주」 (전: 늘 62 · 25 · 9 · 4%)   // 일반 · 희귀 · 영웅 · 전설 — 처음부터 다 나온다, 막는 건 값 (09-26 사장님 「진열에는 나와도 됨」)
                    int id = rng.Next(Parts.Defs.Length);
                    if (Parts.Defs[id].rar != rar || used.Contains(id) || S.shop.Contains(id) || !PartUseful(id)) continue;
                    S.shop.Add(id); break;
                }
            }
            if (S.merchant)
            {   // 🧳 10-10 상인의 「이번만」 칸 — 진열에 영웅 이상이 하나도 없으면 하나를 바꿔 넣는다 (상인 오는 날만)
                int hi = -1; bool has = false;
                for (int k = 0; k < S.shop.Count; k++) { int id = S.shop[k]; if (id >= 0 && id < Parts.Defs.Length) { if (Parts.Defs[id].rar >= ShopSpecialRar) has = true; else hi = k; } }
                if (!has && hi >= 0) for (int t = 0; t < 60; t++) { int id = rng.Next(Parts.Defs.Length); if (Parts.Defs[id].rar >= ShopSpecialRar && !used.Contains(id) && !S.shop.Contains(id) && PartUseful(id)) { S.shop[hi] = id; break; } }
            }
            S.shopSale = S.shop.Count > 0 ? rng.Next(S.shop.Count) : -1;         // 오늘의 반값 한 칸
        }
        public bool BuyPart(int k)
        {
            if (!R.over || !ShopOpen || S.shop == null || k < 0 || k >= S.shop.Count) return false;
            int id = S.shop[k]; double p = ShelfPrice(k);
            if (S.cash < p) return false;
            S.cash -= p; Spend.shop += p; S.shop.RemoveAt(k); Audit("legacy_shop",-p,id.ToString());
            if (k == S.shopSale) S.shopSale = -1; else if (k < S.shopSale) S.shopSale--;
            if (id == Parts.Key) { S.keys++; return true; }
            if (IsCons(id))
            {
                switch (id - Cons0)
                {
                    case 0: S.nFuel += 10; break;
                    case 1: S.freeTix += 3; break;                                           // 🎟 공짜 표 셋 (09-27 — 전엔 살 수 있는 장수만 늘었다)
                    case 2: S.nDmg += 20; break;
                    case 3: S.nVal += 15; break;
                }
                return true;
            }
            if (S.parts == null || S.parts.Length != 5) S.parts = new[] { -1, -1, -1, -1, -1 };
            { int old = S.parts[Parts.Defs[id].slot]; if (old >= 0 && old != id) S.cash += ScrapValue(old); }   // 🔩 11-13 가게에서 바꿔 끼우면 빠진 부품 고철 값 (보상 고르기와 같은 규칙)
            S.parts[Parts.Defs[id].slot] = id;
            return true;
        }
        public bool RerollShop() { if (!R.over || !ShopOpen || S.cash < RerollPrice) return false; Spend.shop += RerollPrice; S.cash -= RerollPrice; if (!S.freeRoll) S.rolls++; S.freeRoll = false; RollShop(); return true; }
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
        public double RadK => Math.Pow(MapK, RadPow) * SkRadK;   // 🌳 11-13 빔 범위 뒤 단계 +2%씩
        public const double RadPow = 0.3;   // 🗺 11-13 √ → 0.3제곱 · 최대 맵에서 잔해 · 범위가 화면에서 더 작게 (빽빽함 줄이기 · 판정 · 그림 같이)
        public static double GateSz = 1;   // 🗺 11-13 작은 맵(폭 1 미만)에선 관문도 카메라만큼 작게 · 지구를 덮지 않게
        /// <summary>🗺 잔해 판정 · 그림 배율 — Rad(d) 가 정적이라 sim 이 계산할 때마다 넣는다 (게임은 이 값으로 부드럽게 따라간다)</summary>
        public static double JunkK = 1;
        public static readonly int[] JunkDens = { 80, 82, 85, 88, 89, 90, 91, 93, 94, 96, 100, 104, 108, 112, 116 };   // 🪐 11-14 행성 15 (끼운 셋은 앞뒤 사이)   // 🗺 행성 순위별 — 오늘 기본 띠 넓이에 들어가는 잔해 수 (지구 새 게임 33개 · 끝 1000개)
        int mapKey = -1, mapN; double mapMul = 1, mapK = 1;
        void MapCalc()
        {
            int wl = Lv("o_wide"), mg = Lv("o_mega") > 0 ? 1 : 0, bill = Math.Min(15, LegacyBill(S.bill));   /* 11-14 옛 12장 기준 — 벌이 곡선 그대로 */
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
        public double BillAmount => S.bill < Bills.Length ? (S.billAmount >= 0 ? S.billAmount : Math.Round(Bills[S.bill].m * BillMul * BillK[S.bill] * RegionValueK[S.bill])) * (Lv("k_eco") > 0 ? 1.1 : 1) : 0;
        public static double[] BillK = { 1.30719, 3.26797, 40.305, 128.999, 228.795, 300.195, 470.61, 605.535, 1330.35, 1638, 2140.95, 3058.65, 8823.15, 79657.2, 157576 };   // 🧾 11-15 3차 5~14장 ×1.05 · 완납 ×0.85 (파편 기뢰 · 포격 범위 ×0.85 뒤 봇 bal 20 완납 가운데 113분 · 늦은 회사가 완납 장에서 파산 → 128분 83~189 · 파산 3/20 · 형태별 bal 10 108~152분 · 파산 1~2 · 5~14장 ×1.2~1.3 은 서리 봇만 맞고 전기 · 레이저가 파산 5~6/10 · 전 217.9 · 285.9 · 448.2 · 576.7 · 1267 · 1560 · 2039 · 2913 · 8403 · 75864 · 185384)   // 🧾 11-15 9장부터 ×1.3 (잔해 체력 계단 · 무기 상향 뒤 봇 bal 20 완납 115분 · 타이탄~카이퍼 3판 안팎 → 123분 · 3.9판+ · 파산 0 · 전 974.8 · 1200 · 1568.6 · 2240.9 · 6464.2 · 58357 · 142603)   // 🧾 11-14 뒤 청구서 11~15 ×1.43 · 1.23 · 1.32 · 1.46 · 2.21 (해왕성 · 계면 · 성간이 4판 미만 → 행성마다 4.5판+ · 봇 bal 20 완납 가운데 119 → 129분 · 전 1098 · 1820.8 · 4900 · 40000 · 64646)   // 🪐 11-14 행성 15 — 끼운 셋(광구 임차료 · 빙하 시추 환경부담금 · 탄화수소 운송 면허료)은 앞뒤 청구서 사이(기하평균)에서 시작 · 지구~소행성대 4장은 그대로 · 뒤 행성은 들어올 때 이미 더 강해 판당 벌이 대비 0.4~1판치로 싸져서 케레스 ×1.3 · 목성 ×1.4 · 유로파 ×1.6 · 토성 ×1.5 · 타이탄 ×2.2 · 천왕성 ×2.35 · 해왕성 ×1.7 · 카이퍼 ×1.95 · 오르트 ×2.6 · 계면 ×3 · 완납 ×1.7 (봇 bal 20: 처음 넣었을 때 96분 → 119분 72~178 · 파산 0 · planet 8 행성마다 4~13판 · 성간만 3판) · 전(12장) 1.30719, 3.26797, 40.305, 128.999, 204.248, 384.468, 510.621, 653.595, 933.707, 1885.37, 13383.1, 38027.3   // 🧾 11-13 오후 11 · 12장 ×4 (계면 · 성간이 한두 판 만에 지나가서 · 관문 에이전트 측정 완납 125분 · 파산 0)   // 🧾 11-13 항해 · 칸 값 재조정에 맞춤 — 그 행성 판당 벌이 × 약 2.5판 (마지막 3판): 300 · 7500 · 37만 · 750만 · 7500만 · 5억 · 25억 · 125억 · 500억 · 1750억 · 4300억 · 2.4조 (봇 bal 20 20/20 · 119분 · 파산 0.1 · 전: 300 · 2250 · 2.8만 · 120만 · 144만 · 6300만 · 29억 · 350억 · 1560억 · 8000억 · 3.2조 · 14조 — 화성~토성은 0.1~0.6판치 · 오르트~완납은 16~47판치라 벽)   // 전 BillK 1.30719, 0.980392, 3.05011, 19.6078, 3.52941, 41.1765, 473.856, 1372.55, 2039.22, 5602.24, 14939.3, 30501.1   // 🧾 11-08 밤 사장님 「완납 14조 · 봇은 못하는 사람 기준(×1)」 — 사장님 기록 판 벌이 × 판 수 계단: 300 · 2250 · 2.8만 · 120만 · 144만 · 6300만 · 29억 · 350억 · 1560억 · 8000억 · 3.2조 · 14조 · 물가 없음 → 봇(×1) 첫 파산 25분 4장째 8/8 · 파산 2.3 · 엔딩 137분(88~193) · 사장님 봇(×3) 62분 · 파산 0.4 (전: 1.307, 0.6882, 14418, 19470, 4382, 18870, 141400, 220800, 373000, 1.038e+06, 3.081e+06, 2.156e+06)   // 🧾 11-08 사장님 「11 → 12 가는데 왜 줄어?」 — 완납 ×1000 → 11장의 1.5배 (32조 → 990조) · 사장님 봇: 파산 2.1 · 엔딩 166분 · 둘째 회사 엔딩 2/10   // 🧾 11-08 오후 사장님 「청구서 너무 싸다」 — 사장님 빌드 기록(첫 회사로 25분에 10장 · 파산 없음)에 맞춘 봇(EARNX=10 · 오늘 손 기록)으로 다시: 2장 ×3 · 3장 ×2000 · 4장 ×3000(벽) · 5장부터 ×1000 → 첫 파산 22분 4장째 9/10 · 파산 1.4 · 엔딩 207분(109~272) · 둘째 회사 엔딩 5/10 (전: 1.307, 0.2294, 7.209, 6.49, 4.382, 18.87, 141.4, 220.8, 373, 1038, 3081, 70)   // 🧱 11-08 사장님 「첫 회사는 무조건 파산 · 2판째엔 잘하면 엔딩 · 플레이 2시간 이상」 — 2장 ×0.1(제때) · 3~4장 그대로(첫 회사 벽 · 3장 대출 → 4장 파산) · 5~11장 ×0.3 · 완납 ×0.005(대출이 안 되는 장) · 봇 10/10 청산 · 첫 파산 21분 4장째 · 파산 2.2 · 187분 (전: 1.307, 2.294, 7.209, 6.49, 14.608, 62.906, 471.3, 736, 1243.3, 3459.5, 10270, 14000)   // 🧾 11-08 사장님 「1→4 더 완만하게 · 초반 더 쉽게」 — 판당 벌이 × (1 + 3t³) · 1~4장은 ×0.8 · 0.6 · 0.55 · 0.7 더 (임시) (전 1 + 3t²: 1.634, 3.927, 14.34, 10.89, 18.14, 80.1, 594.9, 896, 1431.5, 3723, 10270)   // 🧾 11-08 사장님 「4로 낮추자」 — 다시 1 → 4판치 (대출을 전으로 돌려서)   // 🧾 11-07 밤 사장님 「아직 쉬워 · 1 → 5 로」 — 판당 벌이 × (1 + 4t²) · 첫 장 1판치 → 열한째 5판치 (전 1 → 4: 1.634, 3.927, 14.34, 10.89, 18.14, 80.1, 594.9, 896, 1431.5, 3723, 10270)   // 🧾 11-07 사장님 「초반엔 1판으로 시작해 4판까지 · 완만하게」 → 판당 벌이 × (1 + 3t²) · 첫 장 ×1 → 열한째 ×4 (12장은 그대로) (전 4판치: 6.536, 15.25, 51.2, 34.31, 49.02, 183, 1144, 1451, 1961, 4342, 10270)   // 🧾 11-07 사장님 「더 빡세게 해야 증권을 쓴다」 → 빌드 기록(11-07) 판당 벌이 × 4 (12장은 그대로) (전: 0.8, 1.3, 3.3, 1, 1.2, 26, 245, 392, 523, 900, 2100, 14000)   // 🧾 10-17 사장님 빌드 기록(10-16) — 「판 벌이 × 약 3」 곡선 (전: 0.8, 0.45, 2, 1, 1.2, 1.3, 1.4, 5, 150, 900, 4000, 30000)   // 📈 09-26 사장님 「모든 청구서가 봇에게 간신히」 — 청구서마다 더 곱하는 수 (봇 「남긴 판」이 0~1 이 되게 맞춤)
        public static double BotEarn = 1;                                    // 🤖 봇 전용 — 사장님만큼 연쇄를 못 터뜨리니 벌이를 곱해 준다 (게임에선 늘 1)
        public const double BillMul = 5.1;                                   // 🧾 09-26 사장님 기록(첫 청구서 5판에 400 · 판당 150) 기준 — 봇의 약 3배로 올림                                   // 🧾 09-26 사장님 「청구서 아직 쉬움」 — 청구서 전체 배수 (봇으로 맞춤)
        void ApplyPerm() { foreach (var kid in M.perm) if (NodeIx.TryGetValue(kid, out int ki) && S.lv[ki] < Nodes[ki].max) S.lv[ki] = Nodes[ki].max; if (S.lv[NodeIx["w_hub"]] < 1) S.lv[NodeIx["w_hub"]] = 1; GrantMainGun(); }   // ⚔ 무기고는 사지 않는다 — 처음부터 열려 있다 (09-26 사장님 「왜 필요한지 모르겠음」)
        public bool CanBankrupt => S.endFail || !M.cleanReady && S.bill < Bills.Length && (S.bill >= 3 || S.overdue);   // ∞ 유지비를 못 내면 파산으로 새 회사   // 10-31 첫 청구서도 — 대출까지 다 쓰고 납부일을 맞으면 갚기 · 파산 · 출동 다 막혔다
        public int Unread { get { int n = 0; foreach (var it in M.news) if (!it.read) n++; return n; } }
        public const int JunkCapMax = 1000, JunkMin = 24;                     // 🗺 11-13 화면 잔해 상한 1000 (전: 200 · 10-25 사장님 「맵에 너무 많아」 — 이제 맵이 작게 시작해 넓이만큼만 는다)
        public int JunkCap { get { MapCalc(); return mapN; } }                  // 🗺 이 맵에 떠 있을 잔해 수 = 행성 밀도 × 넓이 (지구 새 게임 33 · 지구 끝 772 · 먼 행성 끝 1000)
        static readonly int[] OldJunkByBill = { 90, 110, 130, 150, 175, 200, 230, 260, 260 };   // 11-12까지 잔해 수 — 이제 벌이 기준(MapCalc)에만 쓴다
        public int JunkTarget => JunkCap;
        public static double FormValK = 20;                                   // 🧹 10-26 무리가 상한을 넘어 들어오던 몫(40 · 평균 약 20개)을 값으로 — 상한 80 이면 ×1.25 · 200 이면 ×1.1 (봇 FORMVAL)
        public double JunkCapMul { get { MapCalc(); return R != null && R.clean ? 400.0 / mapN : mapMul; } }   // 🗺 11-13 한 개 값 — 옛 규칙 한 개 값 × 밀도 보정 (MapCalc)

    }
}
