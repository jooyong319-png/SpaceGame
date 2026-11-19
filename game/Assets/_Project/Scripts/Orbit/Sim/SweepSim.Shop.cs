using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🧳 11-15 떠돌이 상인 개선 (사장님 「지금은 전혀 쓸모가 없달까?」 → 시안 승인 「해봐」 · 설계 shop-plan.md)
    //    보급 3 (관문 폭약 · 전탄 배터리 · 연료 캔 — 다음 출동 한 판 · 종류마다 1개) + 약한 칸 맞춤 부품 2.
    //    청구서 2장마다 · 납부한 다음 판이 끝나면 도착 · 정비 화면 두 번 머묾 (지갑에 한 판 벌이가 있을 때 열리게).
    //    뺀 것: 새로고침 · 오늘의 반값 · 영웅 보장 칸 · 복권 묶음 · 감정 할인권 · 등급 바닥값 (저장 필드 shopSale · freeRoll · rolls 는 남기고 안 씀)
    public sealed partial class SweepSim
    {
        public bool ShopOpen => S.merchant;                                     // 🛒 10-17 사장님 「상인 오는 날만 열리게」
        public const int MerchantEvery = 1;                                     // 할부 몇 장마다 상인이 들르나 (11-19 할부 6장 — 낼 때마다 · 전 청구서 2장마다)
        public const int MerchantStayN = 2;                                     // 11-15 정비 화면 두 번 머묾 (임시 · 사장님 빌드로 맞춤)
        public int MerchantStayMax => MerchantStayN + (Lv("e_shop") > 0 ? 1 : 0);   // 🧳 부품 거래 칸 — 하루 더 머묾 · 사면 바로 들름
        public const int GateBombPct = 50;                                      // 11-15 관문 폭약 +50% (GPT 「×2 는 관문이 너무 쉬워질 위험」 · 임시)

        /// <summary>청구서를 낸 직후 — 바로 오지 않고 다음 판이 끝날 때 도착 (11-15 「지갑이 빈 순간에만 열림」 고침)</summary>
        public void MerchantDue() { if (!S.merchant) S.merchantDue = true; }
        public void MerchantArrive()
        {
            S.merchant = true; S.merchantDue = false; S.merchantStay = MerchantStayMax;
            S.gearMerchantUsed = false;
            RollShop();
            Emit(SwEv.Pop, EX, EY - 140, 0, 3, Loc.T("떠돌이 상인 도착"));
        }
        /// <summary>출동할 때 — 머무는 화면 하나 줄고 0 이면 떠남 · 보급을 이번 판으로 옮긴다</summary>
        void ShopRunStart()
        {
            if (S.merchant && --S.merchantStay <= 0) { S.merchant = false; S.merchantStay = 0; }
        }
        void ShopConsume(SweepRun r)
        {
            r.consGate = S.nGate;
            if (S.nVolley > 0 && VolleyOn) r.volley = 0.9999;                  // 🔋 전탄 배터리 — 첫 공격에 가득 (봇 · 자동은 바로 쏘고 손 조작은 준비 알림)
            S.nGate = S.nVolley = 0;
        }
        /// <summary>판이 끝날 때 — 최전선 관문 남은 체력 기록 · 예약된 상인 도착 · 머무는 중이면 진열 새로</summary>
        void ShopRunEnd(SweepRun r)
        {
            S.shopGateLeft = !r.clean && !M.endless && Rank == Frontier && GateReady ? Math.Max(0, Math.Min(1, GateLeft)) : -1;
            if (S.merchant) RollShop();
            else if (S.merchantDue && !r.clean) MerchantArrive();
        }
        /// <summary>옛 저장 (shopV 0) — 새로고침 · 반값 상태 정리 · 와 있던 상인은 화면 한 번 더 · 진열은 새 규칙으로. 사 둔 소모품(nFuel · nDmg · nVal · freeTix)은 그대로 다음 판에</summary>
        void ShopMigrate()
        {
            if (S.shopV < 1)
            {
                S.shopV = 1; S.shopSale = -1; S.freeRoll = false; S.rolls = 0; S.shopDone = 0;
                if (S.merchant) { S.merchantStay = 1; RollShop(); } else if (S.shop != null) S.shop.Clear();
                Audit("shop_migrate", 0, "merchant=" + S.merchant);
            }
            if (S.merchant && S.merchantStay <= 0) S.merchantStay = 1;
            if (ShopOpen && (S.shop == null || S.shop.Count == 0)) RollShop();
        }

        // ── 진열
        public const int Cons0 = 200;
        public const int ConsFuel = 200, ConsTix = 201, ConsDmg = 202, ConsVal = 203, ConsGate = 204, ConsVolley = 205;   // 201 · 203 은 진열 안 함 (옛 저장 진열만)
        public static readonly string[] ConsName = { Loc.T("연료 캔"), Loc.T("복권 묶음"), Loc.T("과부하 탄창"), Loc.T("감정 할인권"), Loc.T("관문 폭약"), Loc.T("전탄 배터리") };   // 부품 「전탄 축전기」와 이름이 겹쳐 배터리로
        public static readonly string[] ConsDesc = { Loc.T("연료 +10초"), Loc.T("공짜 즉석 복권 +3장"), Loc.T("화력 +30%"), Loc.T("잔해 값 +15%"), Loc.T("관문 피해 +50%"), Loc.T("전탄 가득 충전") };
        public static readonly string[] ConsSub = { "", "", "", "", "", Loc.T("출동 즉시 발사 가능") };
        static readonly double[] ConsPrice = { 0.10, 0.1, 0.15, 0.25, 0.25, 0.12 };   // 11-15 판 벌이 배수 · 연료 0.12 → 0.10 · 과부하 0.22 → 0.15 (+20% → +30%) · 관문 0.25 · 전탄 0.12 (설계안 · 임시 → 봇 측정)
        public static bool IsCons(int id) => id >= Cons0 && id < Cons0 + ConsName.Length;
        /// <summary>이미 실어 둔 보급 — 종류마다 1개 (복권 표는 겹쳐도 됨)</summary>
        public bool ConsLoaded(int id) => id == ConsFuel ? S.nFuel >= 10 : id == ConsDmg ? S.nDmg >= 30 : id == ConsVal ? S.nVal >= 15 : id == ConsGate ? S.nGate > 0 : id == ConsVolley && S.nVolley > 0;
        public bool ShopSold(int k) => k >= 0 && k < 31 && (S.shopDone & (1 << k)) != 0;
        /// <summary>관문 폭약을 올릴 때 — 깨지 않은 관문이 있고 청구서 방어막이 없을 때 (최전선 기준)</summary>
        public bool ShopGateOn => !M.endless && Frontier + 1 < OrbitOrder.Length && (GateHold == null || !GateHold(this))   /* 🧾 11-19 청구서 방어막 없음 · 시험 잠금만 */;
        public string ShopGateName => Frontier >= 0 && Frontier < GateNames.Length ? GateNames[Frontier] : "";
        public double ShopGateHp => CampaignGateHp[Math.Max(0, Math.Min(Frontier, CampaignGateHp.Length - 1))];

        public double PartPrice(int id)
        {   // 11-15 등급 바닥값 삭제 (Parts.RarFloor 안 씀) — 전설은 값이 아니라 진열 등급 상한(ShopRarCap)으로 늦춘다 (사장님 09-27 「전설은 끝 무렵」)
            double b = ShopBase, p = id == Parts.Key ? b * 2.5 : IsCons(id) ? b * ConsPrice[id - Cons0] : b * Parts.RarPrice[Parts.Defs[id].rar];
            double jit = IsCons(id) ? 1 : 1 + 0.15 * Math.Sin(id * 12.9898 + S.runs * 78.233);   // 부품만 판마다 조금씩 다른 값 · 보급은 고정
            return Math.Max(10, Math.Round(p * jit * (1 - 0.05 * Up(8)) * (TierOf(FamPoints()[FamMoney]) >= 2 ? 0.85 : 1) / 10) * 10);   // 🧬 돈 2단계 상인 −15%
        }
        public double ShelfPrice(int k) => S.shop == null || k < 0 || k >= S.shop.Count ? 0 : PartPrice(S.shop[k]);
        // 🛒 11-07 진열 등급 확률 (청구서 단계마다) — 11-15 부터는 상한(ShopRarCap)과 「지금 낀 것보다 위」 안에서만
        public static readonly double[][] ShopOdds =
        {
            new[] { 0.80, 0.17, 0.03, 0.00 },   // 청구서 1~3장
            new[] { 0.55, 0.32, 0.11, 0.02 },   // 4~6
            new[] { 0.30, 0.40, 0.23, 0.07 },   // 7~9
            new[] { 0.15, 0.35, 0.35, 0.15 },   // 10~12
        };
        public int ShopTier => Math.Min(ShopOdds.Length - 1, Math.Max(0, LegacyBill(RouteBill) / 3));   // 11-14 옛 12장 기준 · 11-19 행성 순위로 (RouteBill)
        /// <summary>11-15 진열 등급 상한 — 희귀 3장 · 영웅 6장 · 전설 10장부터 (옛 12장 기준 · 임시) · 11-18 H 전설은 지금 12장부터 (옛 기준 10 = 지금 13장이라 12장 방문엔 잠겼다 · 설계 §4E 92분)</summary>
        public int ShopRarCap { get { if (M.endless) return 3; int b = LegacyBill(RouteBill); return b >= 10 || RouteBill >= 12 ? 3 : b >= 6 ? 2 : b >= 3 ? 1 : 0; } }
        /// <summary>진열 순서 = 보급 (관문 · 전탄 · 연료) 다음 맞춤 부품. 가게 전용 난수라 판 결과(봇 씨앗)를 안 바꾼다</summary>
        public void RollShop()
        {
            if (S.gearV > 0) { if (S.shop == null) S.shop = new List<int>(); S.shop.Clear(); return; }
            if (S.shop == null) S.shop = new List<int>();
            S.shop.Clear(); S.shopDone = 0; S.shopSale = -1;
            var sr = new Random(S.runs * 7919 + S.bill * 104729 + M.company * 31 + 17);
            {   // 11-18 H 보급 세 칸 순서 — 최전선 관문을 2판 넘게 못 깼으면 관문 폭약 먼저 · 형태 전 화성까지는 연료 캔 먼저 · 전탄이 안 열렸으면 배터리 빼고 다른 보급
                bool stuck = ShopGateOn && S.gateFails > 2, early = !FormChosen && ZoneOpen <= RankOf(OMars);
                var want = new List<int>();
                if (stuck) want.Add(ConsGate);
                if (early) want.Add(ConsFuel);
                if (ShopGateOn) want.Add(ConsGate);
                if (VolleyOn) want.Add(ConsVolley);
                want.Add(ConsDmg); want.Add(ConsFuel);
                foreach (int c in want) if (S.shop.Count < 3 && !S.shop.Contains(c)) S.shop.Add(c);
            }
            // 약한 칸 — 빈 칸 · 낮은 등급 칸 먼저 (같으면 무작위) · 지금보다 높은 등급만 · 없으면 비워 둔다
            if (S.parts == null || S.parts.Length != 5) S.parts = new[] { -1, -1, -1, -1, -1 };
            int cap = ShopRarCap; var so = ShopOdds[ShopTier];
            var order = new List<int> { 0, 1, 2, 3, 4 }; var key = new double[5];
            for (int i = 0; i < 5; i++) { int cur = S.parts[i]; key[i] = (cur >= 0 && cur < Parts.Defs.Length ? Parts.Defs[cur].rar + 1 : 0) + sr.NextDouble() * 0.5; }
            order.Sort((a, b) => key[a].CompareTo(key[b]));
            int added = 0;
            foreach (int slot in order)
            {
                if (added >= 2) break;
                int cur = S.parts[slot], lo = cur >= 0 && cur < Parts.Defs.Length ? Parts.Defs[cur].rar + 1 : 0;
                if (lo > cap) continue;
                double sum = 0; for (int q = lo; q <= cap; q++) sum += so[q];
                int want = lo; if (sum > 0) { double u = sr.NextDouble() * sum, acc = 0; for (int q = lo; q <= cap; q++) { acc += so[q]; want = q; if (u < acc) break; } }
                int got = -1;
                for (int d = 0; d <= cap - lo && got < 0; d++)
                    foreach (int rar in new[] { want - d, want + d })
                    {
                        if (rar < lo || rar > cap || got >= 0) continue;
                        var pool = new List<int>();
                        for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].slot == slot && Parts.Defs[i].rar == rar && PartUseful(i) && Array.IndexOf(S.parts, i) < 0 && !S.shop.Contains(i)) pool.Add(i);
                        if (pool.Count > 0) got = pool[sr.Next(pool.Count)];
                    }
                if (got >= 0) { S.shop.Add(got); added++; }
            }
        }
        public bool BuyPart(int k)
        {
            if (R == null || !R.over || !ShopOpen || S.shop == null || k < 0 || k >= S.shop.Count || ShopSold(k)) return false;
            int id = S.shop[k]; if (IsCons(id) && ConsLoaded(id)) return false;
            if (id == ConsVolley && !VolleyOn) return false;   // 11-18 H 전탄이 안 열린 회사엔 배터리 안 팖 (옛 저장 진열)
            double p = ShelfPrice(k);
            if (S.cash < p) return false;
            S.cash -= p; Spend.shop += p; S.shopDone |= 1 << k; Audit("legacy_shop", -p, id.ToString());
            if (id == Parts.Key) { S.keys++; return true; }
            if (IsCons(id))
            {
                switch (id)
                {
                    case ConsFuel: S.nFuel = Math.Max(S.nFuel, 10); break;
                    case ConsTix: S.freeTix += 3; break;                                         // 🎟 옛 저장 진열만
                    case ConsDmg: S.nDmg = Math.Max(S.nDmg, 30); break;
                    case ConsVal: S.nVal = Math.Max(S.nVal, 15); break;                          // 옛 저장 진열만
                    case ConsGate: S.nGate = GateBombPct; break;
                    case ConsVolley: S.nVolley = 1; break;
                }
                return true;
            }
            if (S.parts == null || S.parts.Length != 5) S.parts = new[] { -1, -1, -1, -1, -1 };
            { int old = S.parts[Parts.Defs[id].slot]; if (old >= 0 && old != id) S.cash += ScrapValue(old); }   // 🔩 11-13 바꿔 끼우면 빠진 부품 고철 값 (보상 고르기와 같은 규칙)
            S.parts[Parts.Defs[id].slot] = id;
            return true;
        }
    }
}
