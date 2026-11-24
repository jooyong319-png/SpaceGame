using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 💰 돈 — 대출 · 무한 궤도 · 부품 가게 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ── 대출 (연체 대신) — 언제든 받을 수 있다. 받은 돈 × 배수를 판 수입에서 조금씩 갚는다
        public static double LoanMult = 3;
        public void EnterEndless()
        {
            M.won = false; M.endless = true; if (M.depth < 1) M.depth = 1; if (M.bestDepth < M.depth) M.bestDepth = M.depth;
            S.orbit = MaxOrbit; RollContract(); Preview();
            AddNews(null, Loc.T("무한 궤도 개장 — 청소선, 끝없는 궤도로"), Loc.T("빚은 끝났다. 이제 누가 더 깊이 내려가는지만 남았다."));
        }
        void CheckClean() { if (!M.endless && S.bill >= Bills.Length && S.debt <= 0.5) {   // ∞ 무한 궤도엔 청산이 없다 (09-25 헤드리스 테스트가 잡음 — 다음 판이 청산 출동이 되어 엔딩이 또 떴다)
            S.debt = 0; M.cleanReady = true; } }   // 청구서도 빚도 다 갚아야 청산 출동
        public double LoanCap => M.cleanReady || S.bill >= Bills.Length - 1 ? 0 :   // 마지막 할부(완납)엔 대출이 안 된다 — 빚으로 빚을 끝내면 끝없이 갚기만 한다
             Math.Max(0, Math.Floor(BillAmount * (1 + 0.2 * Up(7)) - S.debt / LoanMult));   // 한도 = 지금 청구서 금액 − 남은 원금
        public bool TakeLoan(double amt)
        {
            amt = Math.Min(Math.Ceiling(amt), LoanCap);
            if (amt <= 0) return false;
            S.cash += amt; S.debt += amt * LoanMult; M.loans++; LogLoan(0, amt);
            return true;
        }
        void LogLoan(int kind, double amt)
        {
            if (S.loanLog == null) S.loanLog = new List<LoanRec>();
            S.loanLog.Add(new LoanRec { kind = kind, amt = amt, run = S.runs });
            if (S.loanLog.Count > 30) S.loanLog.RemoveAt(0);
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
            double p = Math.Min(S.cash, S.debt);
            if (p <= 0) return false;
            S.cash -= p; S.debt -= p; LogLoan(2, p);
            CheckClean();
            return true;
        }
        // 🔩 부품 가게 — 진열 셋, 출동이 끝날 때마다 새로. 값은 지금 청구서에 맞춰 오른다
        public bool ShopOpen => Lv("e_shop") > 0;
        // 🔩 가게 v2 (09-24 사장님 24번 「너무 비싸기만 하다 · 판마다 바뀌고 · 돈으로 바꾸고 · 가격 다양하게」)
        public double ShopBase => Math.Max(80, Math.Round((S.runAvg > 0 ? S.runAvg : BillAmount * 0.15) / 10) * 10);   // 💰 09-26 사장님 「전설이 너무 싸」 — 청구서가 아니라 한 판 벌이에 묶는다
        public const int Cons0 = 200;
        public static readonly string[] ConsName = { Loc.T("연료 캔"), Loc.T("과부하 탄창"), Loc.T("감정 할인권") };
        public static readonly string[] ConsDesc = { Loc.T("다음 판 연료 +10초"), Loc.T("다음 판 화력 +20%"), Loc.T("다음 판 모든 값 +15%") };
        static readonly double[] ConsPrice = { 0.12, 0.22, 0.25 };   // 09-26 밤 절반으로
        public static readonly string[] ConsHelp = { Loc.T("다음 출동 한 판만 연료 +10초. 이후 사라짐"), Loc.T("다음 출동 한 판 동안 모든 무기 화력 +20%"), Loc.T("다음 출동 한 판 동안 부순 잔해 값 +15%") };   // 📖 가게 카드 자세히
        public static bool IsCons(int id) => id >= Cons0 && id < Cons0 + ConsName.Length;
        public double PartPrice(int id)
        {
            double b = ShopBase, p = id == Parts.Key ? b * 2.5 : IsCons(id) ? b * ConsPrice[id - Cons0] : b * Parts.RarPrice[Parts.Defs[id].rar];
            if (!IsCons(id) && id != Parts.Key) p = Math.Max(Parts.RarFloor[Parts.Defs[id].rar], p);   // 👑 등급 바닥 — 희귀 천왕성 · 영웅 카이퍼 · 전설 오르트쯤 열린다 (Parts.RarFloor)
            double jit = 1 + 0.15 * Math.Sin(id * 12.9898 + S.runs * 78.233);          // 판마다 조금씩 다른 값
            return Math.Max(10, Math.Round(p * jit * (1 - 0.05 * Up(8)) / 10) * 10);
        }
        public double ShelfPrice(int k) => S.shop == null || k < 0 || k >= S.shop.Count ? 0 : Math.Max(10, Math.Round(PartPrice(S.shop[k]) * (k == S.shopSale ? 0.5 : 1) / 10) * 10);
        public double RerollPrice => S.freeRoll ? 0 : Math.Round(ShopBase * 0.15 * Math.Pow(2, S.rolls) / 10) * 10;   // 누를수록 두 배 · 출동하면 처음부터 (09-26)
        public void RollShop()
        {
            if (S.shop == null) S.shop = new List<int>();
            S.shop.Clear();
            var used = new HashSet<int>(S.parts ?? new int[0]);
            bool key = false;
            for (int c = 0; c < 2; c++) { int ci; do ci = Cons0 + rng.Next(ConsName.Length); while (S.shop.Contains(ci)); S.shop.Add(ci); }   // 🧃 소모품 둘 (싸다)
            for (int n = 0; n < 4; n++)
            {
                if (!key && Rnd() < 0.18) { S.shop.Add(Parts.Key); key = true; continue; }
                for (int t = 0; t < 30; t++)
                {
                    double u = Rnd(); int rar = u < 0.62 ? 0 : u < 0.87 ? 1 : u < 0.96 ? 2 : 3;   // 일반 · 희귀 · 영웅 · 전설 — 처음부터 다 나온다, 막는 건 값 (09-26 사장님 「진열에는 나와도 됨」)
                    int id = rng.Next(Parts.Defs.Length);
                    if (Parts.Defs[id].rar != rar || used.Contains(id) || S.shop.Contains(id)) continue;
                    S.shop.Add(id); break;
                }
            }
            S.shopSale = S.shop.Count > 0 ? rng.Next(S.shop.Count) : -1;         // 오늘의 반값 한 칸
        }
        public bool BuyPart(int k)
        {
            if (!R.over || !ShopOpen || S.shop == null || k < 0 || k >= S.shop.Count) return false;
            int id = S.shop[k]; double p = ShelfPrice(k);
            if (S.cash < p) return false;
            S.cash -= p; S.shop.RemoveAt(k);
            if (k == S.shopSale) S.shopSale = -1; else if (k < S.shopSale) S.shopSale--;
            if (id == Parts.Key) { S.keys++; return true; }
            if (IsCons(id))
            {
                switch (id - Cons0)
                {
                    case 0: S.nFuel += 10; break;
                    case 1: S.nDmg += 20; break;
                    case 2: S.nVal += 15; break;
                }
                return true;
            }
            if (S.parts == null || S.parts.Length != 5) S.parts = new[] { -1, -1, -1, -1, -1 };
            S.parts[Parts.Defs[id].slot] = id;
            return true;
        }
        public bool RerollShop() { if (!R.over || !ShopOpen || S.cash < RerollPrice) return false; S.cash -= RerollPrice; if (!S.freeRoll) S.rolls++; S.freeRoll = false; RollShop(); return true; }
        public int TotalLv { get { int n = 0; foreach (var l in S.lv) n += l; return n; } }
        // 🗺 11-13 사장님 「맵은 정말 작은 상태로 시작 → 궤도 확장을 살 때마다 커지는 게 느껴지게」 (gear-era faaa40d6 맵 부분)
        //    띠 폭 배수 Widen = 0.5(새 게임) + 0.175 × 단계 (20단계 = 4.0) + 광역 궤도 0.5 · 단계마다 바깥 반지름이 같은 만큼 커진다
        public const int WideMax = 20;
        public const double WideStart = 0.5, WideStep = 0.175, MegaWide = 0.5;
        public static readonly int[] WideSteps = { 0, 1, 3, 6, 9 };   // 궤도 확장 칸 다섯(1~2 · 3~5 · 6~9 · 10~14 · 15~20 단계)이 열리는 행성 순위
        public static double WidenAt(int lv) => WideStart + WideStep * Math.Max(0, Math.Min(WideMax, lv));
        public static int WideLvFor(double widen) => Math.Max(0, Math.Min(WideMax, (int)Math.Ceiling((widen - WideStart) / WideStep - 1e-9)));   // 옛 저장 — 그 폭 이상이 되는 가장 낮은 단계
        public double Widen => WidenAt(Lv("o_wide")) + (Lv("o_mega") > 0 ? MegaWide : 0);   // ◆ 광역 궤도 +0.5      // 🔴 정비소에서 산다 (사장님 09-23: "맵 크기도 여기서 늘리게")
        public double BoAt(double widen) { var o = Orbits[S.orbit]; return o.bi + (o.bo - o.bi) * widen; }
        public double Bo => BoAt(Widen);
        public double AreaAt(double widen) { var o = Orbits[S.orbit]; double b = BoAt(widen); return (b * b - o.bi * o.bi) / (o.bo * o.bo - o.bi * o.bi); }   // 폭 1 띠 넓이 대비
        /// <summary>🗺 맵 배율 — 카메라 크기 ÷ 폭 1 일 때 (1 미만은 1). 무기 범위 · 잔해는 RadK(0.3제곱) · 드론 거리 · 블랙홀 용량은 MapK 그대로</summary>
        public double MapK { get { MapCalc(); return mapK; } }
        public double RadK => Math.Pow(MapK, RadPow);
        public const double RadPow = 0.3;   // 🗺 11-13 √ → 0.3제곱 · 큰 맵에서 잔해 · 범위가 화면에서 덜 빽빽하게 (판정 · 그림 같이)
        /// <summary>🗺 잔해 판정 · 그림 배율 (= RadK) · 관문 크기 — 작은 맵(폭 1 미만)에선 관문도 카메라만큼 작게 (지구를 덮지 않게)</summary>
        public double JunkK { get { MapCalc(); return junkK; } }
        public double GateSz { get { MapCalc(); return gateSz; } }
        double JR(Junk d) => Types[d.k].r * junkK * (d.sig == GateSig ? gateSz : 1);   // 판정 반지름 — 맵 배율 · 관문 크기를 넣은 값 (MapCalc 는 Tick · 출동 때 돈다)
        public static readonly int[] JunkDens = { 80, 82, 85, 88, 90, 93, 96, 100, 104, 108, 112, 116 };   // 🗺 행성 순위별 — 폭 1 띠 넓이에 들어가는 잔해 수 (넓이 비례 · 상한은 JunkCapAt)
        public const double DensPow = 1.5;                                    // 🗺 잔해가 옛 규칙보다 많아지면 한 개 값을 깎는 세기 (1 = 화면 전체 값 그대로)
        int mapKey = -1, mapN; double mapMul = 1, mapK = 1, junkK = 1, gateSz = 1;
        void MapCalc()
        {
            int wl = Lv("o_wide"), mg = Lv("o_mega") > 0 ? 1 : 0, bill = Math.Min(15, S.bill);
            int key = ((S.orbit * 32 + wl) * 2 + mg) * 16 + bill;
            if (key == mapKey) return;
            mapKey = key; var o = Orbits[S.orbit]; double w = Widen;
            int cap = JunkCapAt(bill, mg > 0);
            mapN = Math.Max(JunkMin, Math.Min(cap, (int)Math.Round(JunkDens[Math.Min(JunkDens.Length - 1, Rank)] * AreaAt(w))));
            // 💰 판 벌이는 옛 규칙(폭 1~1.6 · 상한 없음)에 묶는다 — 잔해가 적으면 줄어든 만큼 한 개 값을 올리고(12edbfb3), 옛 상한보다 많으면 (옛 수 ÷ 새 수)^1.5
            double wOld = Math.Max(1, Math.Min(1.6, w - mg * MegaWide)) + mg * MegaWide;
            int raw = (int)(Math.Max(o.nMin, Math.Min(o.nMax, OldJunkByBill[Math.Min(8, bill)])) * AreaAt(wOld)), oldN = Math.Max(1, Math.Min(raw, cap));
            mapMul = (double)raw / mapN * (mapN > oldN ? Math.Pow((double)oldN / mapN, DensPow - 1) : 1);
            double vk = ViewHalfAt(w) / ViewHalfAt(1);
            mapK = Math.Max(1, vk); junkK = Math.Pow(mapK, RadPow); gateSz = Math.Pow(Math.Min(1, vk), 2.5);
        }
        public double BillAmount => S.bill < Bills.Length ? (S.billAmount >= 0 ? S.billAmount : Math.Round(Bills[S.bill].m * BillMul * BillK[S.bill])) * (Lv("k_eco") > 0 ? 1.1 : 1) : 0;
        public static double[] BillK = { 0.8, 0.45, 2, 1, 1.2, 1.3, 1.4, 5, 150, 900, 4000, 30000 };   // 📈 09-26 사장님 「모든 청구서가 봇에게 간신히」 — 청구서마다 더 곱하는 수 (봇 「남긴 판」이 0~1 이 되게 맞춤)
        public static double BotEarn = 1;                                    // 🤖 봇 전용 — 사장님만큼 연쇄를 못 터뜨리니 벌이를 곱해 준다 (게임에선 늘 1)
        public const double BillMul = 5.1;                                   // 🧾 09-26 사장님 기록(첫 청구서 5판에 400 · 판당 150) 기준 — 봇의 약 3배로 올림                                   // 🧾 09-26 사장님 「청구서 아직 쉬움」 — 청구서 전체 배수 (봇으로 맞춤)
        void ApplyPerm() { foreach (var kid in M.perm) if (NodeIx.TryGetValue(kid, out int ki) && S.lv[ki] < Nodes[ki].max) S.lv[ki] = Nodes[ki].max; if (S.lv[NodeIx["w_hub"]] < 1) S.lv[NodeIx["w_hub"]] = 1; }   // ⚔ 무기고는 사지 않는다 — 처음부터 열려 있다 (09-26 사장님 「왜 필요한지 모르겠음」)
        public int BankruptKeys => 2 + S.bill / 2;                                // 청구서 7장째 = 열쇠 5
        public bool CanBankrupt => !M.cleanReady && S.bill < Bills.Length && (S.bill >= 3 || S.overdue && S.bill >= 1);
        public int CareerCost(int i) => M.career[i] < Careers[i].cost.Length ? Careers[i].cost[M.career[i]] : -1;
        public int Unread { get { int n = 0; foreach (var it in M.news) if (!it.read) n++; return n; } }
        public Contract? CurContract => ContractsOn && S.contract >= 0 && S.contract < Contracts.Length ? Contracts[S.contract] : (Contract?)null;
        public const int JunkCapMax = 200, JunkMin = 24;                      // 🧹 10-25 사장님 「맵에 너무 많아」 → 화면 잔해 상한 (바깥 궤도 · 궤도 확장 최대면 630개 넘게 떠 있었다)
        public static int JunkCapAt(int bill, bool mega) => Math.Min(JunkCapMax, 50 + 15 * bill) + (mega ? 100 : 0);   // 11-07 사장님 「초반 쓰레기 더 줄이자」 — 첫 청구서 50 · 한 장마다 +15 · 최대 200 · ◆ 광역 궤도 +100
        static readonly int[] OldJunkByBill = { 90, 110, 130, 150, 175, 200, 230, 260, 260 };   // 옛 잔해 수 — 이제 벌이 기준(MapCalc)에만 쓴다
        public int JunkCap { get { MapCalc(); return mapN; } }                  // 🗺 이 맵에 떠 있을 잔해 수 = 행성 밀도 × 넓이 (상한 JunkCapAt)
        public int JunkTarget => JunkCap;
        public double JunkCapMul { get { MapCalc(); return R != null && R.clean ? 400.0 / mapN : mapMul; } }   // 줄어든 만큼 한 개 값을 올려 판 벌이는 그대로 (청산 출동은 옛 400개 몫)

    }
}
