using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 💰 돈 — 대출 · 무한 궤도 · 증권 · 즉석 복권 · 로또 · 1면 · 부품 가게 (09-28 나눔)
    public sealed partial class SweepSim
    {
        public double RepayK => 1;
        public double DebtLeft => Math.Max(0, S.debt);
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
        }
        void CheckClean() { if (!M.endless && S.bill >= Bills.Length && S.debt <= 0.5 && CampaignWorkComplete) {   // ∞ 무한 궤도엔 청산이 없다 (09-25 헤드리스 테스트가 잡음 — 다음 판이 청산 출동이 되어 엔딩이 또 떴다)
            S.debt = 0; M.cleanReady = true; } }   // 청구서도 빚도 다 갚아야 청산 출동
        /// <summary>📒 10-17 사장님 「경제 밸런스 설계안」 디버그 로그 — 판과 판 사이에 나간 돈 (저장 안 함 · playlog 가 쓰고 비운다)</summary>
        public class RunSpend { public double bill, route, skill, loan, repay, shop, luck, stockBuy, stockSell; public readonly List<string> bought = new List<string>(); public int lastOrbit = -1, orbitRun; }
        public readonly RunSpend Spend = new RunSpend();

        // 주식과 복권 매매는 꺼 두고 옛 저장의 정산만 처리한다.
        // 주식 칸 여덟은 저장 칸 번호가 밀리지 않게 자리만 남기고 늘 Retired
        public static readonly HashSet<string> StockNodes = new HashSet<string> { "a_open", "a_auto", "a_read", "a_ins", "a_big", "q_insider", "q_front", "x_eco_route" };
        /// <summary>옛 저장 — 들고 있던 주식 · 걸어 둔 레버리지는 수수료 없이 돈으로 (게임을 켤 때 한 번)</summary>
        public void CloseStocks() => Market.LegacyRefund(S);

        public bool RepayDebt()
        {
            double p = Math.Min(S.cash, Math.Ceiling(S.debt / RepayK));   // 상환 할인 — 낸 돈 × RepayK 만큼 빚이 준다
            if (p <= 0) return false;
            S.cash -= p; S.debt = Math.Max(0, S.debt - p * RepayK); Spend.repay += p; Audit("debt_payment", -p);
            CheckClean();
            return true;
        }

        // 🎁 인양품 — 부품 셋(서로 다른 칸) 중 하나 · 등급은 카드마다 따로 굴린다 · 고르면 장비로 받는다
        public static double[] GearOfferOdds = { 0.40, 0.42, 0.15, 0.03 };   // 11-20 장비 규칙 인양품 등급 확률 (일반 · 희귀 · 영웅 · 전설 · 전설은 GearLegendFrom 행성부터)
        public bool OfferGold; public int OfferFam = -1;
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
                }
            return true;
        }
        void RollOffer()
        {
            if (S.offer == null) S.offer = new List<int>();
            S.offer.Clear(); OfferGold = S.gateStage;
            var odds = GearOfferOdds; var slots = new List<int>();   // 11-20 장비 규칙 인양품 등급 확률
            var fp = FamPoints(); int top = -1; for (int f = 0; f < FamCount; f++) if (fp[f] > 0 && (top < 0 || fp[f] > fp[top])) top = f;   // 🧬 한 장은 지금 가장 많이 모은 계열
            OfferFam = top;
            for (int k = 0; k < 3; k++)
            {
                double u = Rnd(), acc = 0; int rar = 0;
                for (int r = 0; r < 4; r++) { acc += odds[r]; if (u < acc) { rar = r; break; } rar = r; }
                if (k == 0 && OfferGold && rar < 1) rar = 1;                                        // 관문을 깬 인양품 첫 장은 희귀 이상
                if (rar == 3 && Frontier < GearLegendFrom) rar = 2;                                  // 전설은 GearLegendFrom 행성부터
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
            var item = GearCreate(GearPartFirst + Parts.Defs[got].slot, Parts.Defs[got].rar);   // 고른 부품은 장비로 받는다
            item.template = got; GearReceive(item); Audit("gear_offer"); S.offer.Clear(); OpenSalvage(); return true;
        }
        // 🔩 가게 v2 (09-24 사장님 24번 「너무 비싸기만 하다 · 판마다 바뀌고 · 돈으로 바꾸고 · 가격 다양하게」)
        public double ShopBase => Math.Max(80, Math.Round((S.runAvg > 0 ? S.runAvg : 0) / 10) * 10);   // 💰 09-26 사장님 「전설이 너무 싸」 — 청구서가 아니라 한 판 벌이에 묶는다
        // 🧳 11-15 가게 진열 · 값 · 사기는 SweepSim.Shop.cs 로 옮김 (보급 3 + 약한 칸 맞춤 부품 2)
        // 🗺 11-13 사장님 「맵은 정말 작은 상태로 시작 → 궤도 확장을 살 때마다 커지는 게 느껴지게 · 후반엔 오늘의 2.5배 넘게」
        // 궤도 확장 단계에 따라 띠 폭을 0.5에서 4.0까지 넓힌다.
        //    단계마다 바깥 반지름이 같은 만큼(지구 +26) 커진다 — 초반 한 단계가 크게 보이고, 잔해 수는 넓이를 따라 는다 (JunkDens)
        public const int WideMax = 20;
        public const double WideStart = 0.5, WideStep = 0.175, MegaWide = 0.5;
        public static double WidenAt(int lv) => WideStart + WideStep * Math.Max(0, Math.Min(WideMax, lv));
        public static int WideLvFor(double widen) => Math.Max(0, Math.Min(WideMax, (int)Math.Ceiling((widen - WideStart) / WideStep - 1e-9)));   // 옛 저장 — 그 폭 이상이 되는 가장 낮은 단계
        public double Widen => MapLegacy ? 1 + 0.1 * Math.Min(6, Lv("o_wide")) + (Lv("o_mega") > 0 ? 0.5 : 0) : WidenAt(Lv("o_wide")) + (Lv("o_mega") > 0 ? MegaWide : 0);   // 옛 저장은 기존 폭을 유지하고 새 저장은 단계별 폭을 사용한다.
        public double BoAt(double widen) { var o = Orbits[S.orbit]; return o.bi + (o.bo - o.bi) * widen; }
        public double Bo => BoAt(Widen);
        public double AreaAt(double widen) { var o = Orbits[S.orbit]; double b = BoAt(widen); return (b * b - o.bi * o.bi) / (o.bo * o.bo - o.bi * o.bi); }   // 오늘 기본 띠(폭 1) 넓이 대비
        /// <summary>🗺 맵 배율 — 카메라 크기 ÷ 폭 1 일 때 (1 미만은 1). 무기 범위는 √ 만큼(RadK) · 드론 거리 · 블랙홀 용량은 그대로(MapK) 키운다</summary>
        public double MapK { get { MapCalc(); return mapK; } }
        public double RadK => Math.Pow(MapK, RadPow) * SkRadK * (1 + GearCurrentLine("rad"));
        public const double RadPow = 0.3;   // 넓은 맵에서 잔해와 판정 반경은 화면상 조금 작아진다.
        public static double GateSz = 1;   // 🗺 11-13 작은 맵(폭 1 미만)에선 관문도 카메라만큼 작게 · 지구를 덮지 않게
        /// <summary>🗺 잔해 판정 · 그림 배율 — Rad(d) 가 정적이라 sim 이 계산할 때마다 넣는다 (게임은 이 값으로 부드럽게 따라간다)</summary>
        public static double JunkK = 1;
        public static readonly int[] JunkDens = { 80, 82, 85, 88, 89, 90, 91, 93, 94, 96, 100, 104, 108, 112, 116 };   // 행성 순위별 기본 잔해 밀도. 끼워 넣은 행성은 앞뒤 값 사이에 둔다.
        int mapKey = -1, mapN; double mapMul = 1, mapK = 1;
        void MapCalc()
        {
            int wl = Lv("o_wide"), mg = Lv("o_mega") > 0 ? 1 : 0, bill = Math.Min(15, LegacyBill(RouteBill));   /* 옛 청구서 기준의 밀도 계산은 RouteBill로 이어 간다. */
            int key = ((S.orbit * 32 + wl) * 2 + mg) * 16 + bill;
            if (key != mapKey)
            {
                mapKey = key; double w = Widen;
                if (MapLegacy) { mapMul = OldJunk(w, bill, mg, out int lraw, out int lcap); mapN = Math.Min(lraw, lcap); mapK = 1; JunkK = 1; return; }
                mapN = Math.Max(JunkMin, Math.Min(JunkCapMax, (int)Math.Round(JunkDens[Math.Min(JunkDens.Length - 1, Rank)] * AreaAt(w))));
                // 💰 벌이는 옛 규칙(11-12까지 · 폭 1~2.1 · 상한 50~300)에 묶는다 — 잔해가 옛보다 적으면 한 개 값 그대로, 많으면 (옛 수 ÷ 새 수)^0.75
                double wOld = Math.Max(1, Math.Min(1.6, w - mg * MegaWide)) + mg * MegaWide;
                double oldMul = OldJunk(wOld, bill, mg, out int raw, out int cap); int oldN = Math.Max(1, Math.Min(raw, cap));
                mapMul = oldMul * Math.Min(1, Math.Pow((double)oldN / mapN, DensPow));
                mapK = Math.Max(1, ViewHalfAt(w) / ViewHalfAt(1));
            }
            JunkK = Math.Pow(mapK, RadPow); GateSz = MapLegacy ? 1 : Math.Pow(Math.Min(1, ViewHalfAt(Widen) / ViewHalfAt(1)), 2.5);
        }
        /// <summary>11-12까지 잔해 규칙 — 폭 w 에서 옛 잔해 수(raw) · 상한(cap) · 돌려주는 값은 한 개 값 배수 (옛 맵 · 새 맵 벌이 기준 두 곳)</summary>
        double OldJunk(double w, int bill, int mg, out int raw, out int cap)
        {
            var o = Orbits[S.orbit];
            raw = (int)(Math.Max(o.nMin, Math.Min(o.nMax, OldJunkByBill[Math.Min(8, bill)])) * AreaAt(w));
            cap = Math.Min(200, 50 + 15 * bill) + mg * 100;
            return Math.Max(1.0, (double)raw / cap) * (cap + FormValK) / cap;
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
            if (R == null || !R.over || S.bill >= Bills.Length || M.cleanReady || double.IsNaN(amount) || double.IsInfinity(amount)) return false;   // 11-21 NaN · 무한대 거절
            double left = BillLeft, amt = Math.Min(Math.Floor(Math.Min(amount, S.cash)), Math.Ceiling(left));
            if (!(amt > 0)) return false;
            S.cash -= amt; Spend.bill += amt; Audit("bill_part", -amt);
            if (amt >= left - 0.5) { S.billAmount = -1; FinishBill(); return true; }
            SetBillLeft(left - amt);
            return true;
        }
        /// <summary>🧾 11-19 최근 판 벌이 평균 (최근 6판 · 없으면 판 벌이 평균)</summary>
        public double RecentEarn { get { if (S.runEarn == null || S.runEarn.Count == 0) return Math.Max(0, S.runAvg); double t = 0; foreach (var e in S.runEarn) t += e; return t / S.runEarn.Count; } }
        public static double[] BillK = { 1, 1, 1, 1, 1, 1 };   // 현재 할부 여섯 장의 금액 배수.
        public static double BotEarn = 1;                                    // 🤖 봇 전용 — 사장님만큼 연쇄를 못 터뜨리니 벌이를 곱해 준다 (게임에선 늘 1)
        public const double BillMul = 5.1;                                   // 청구서 금액의 공통 배수.
        void ApplyPerm() { foreach (var kid in M.perm) if (NodeIx.TryGetValue(kid, out int ki) && S.lv[ki] < Nodes[ki].max) S.lv[ki] = Nodes[ki].max; if (S.lv[NodeIx["w_hub"]] < 1) S.lv[NodeIx["w_hub"]] = 1; GrantMainGun(); }   // ⚔ 무기고는 사지 않는다 — 처음부터 열려 있다 (09-26 사장님 「왜 필요한지 모르겠음」)
        public bool CanBankrupt => R.over && !M.won && !M.careerOpen;   // 첫 할부 납부 뒤 파산할 수 있고 무한 궤도 유지비 실패도 포함한다.
        public const int JunkCapMax = 1000, JunkMin = 24;                     // 맵이 넓어져도 화면 잔해는 1000개를 넘지 않는다.
        public int JunkCap { get { MapCalc(); return mapN; } }                  // 🗺 이 맵에 떠 있을 잔해 수 = 행성 밀도 × 넓이 (지구 새 게임 33 · 지구 끝 772 · 먼 행성 끝 1000)
        static readonly int[] OldJunkByBill = { 90, 110, 130, 150, 175, 200, 230, 260, 260 };   // 11-12까지 잔해 수 — 이제 벌이 기준(MapCalc)에만 쓴다
        public int JunkTarget => JunkCap;
        public static double FormValK = 20;                                   // 🧹 10-26 무리가 상한을 넘어 들어오던 몫(40 · 평균 약 20개)을 값으로 — 상한 80 이면 ×1.25 · 200 이면 ×1.1 (봇 FORMVAL)
        public double JunkCapMul { get { MapCalc(); return R != null && R.clean ? 400.0 / mapN : mapMul; } }   // 🗺 11-13 한 개 값 — 옛 규칙 한 개 값 × 밀도 보정 (MapCalc)

    }
}
