using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🧳 11-15 떠돌이 상인 개선 (사장님 「지금은 전혀 쓸모가 없달까?」 → 시안 승인 「해봐」 · 설계 shop-plan.md)
    //    11-20 장비 개편 뒤 — 상인은 장비 상자를 판다 (SweepSim.Gear.cs GearDraw merchant). 옛 진열대(보급 · 맞춤 부품)는 늘 비어 있고
    //    옛 저장에 실어 둔 보급(nGate · nVolley · nFuel · nDmg · nVal · freeTix)만 다음 판에 먹는다. 청구서마다 · 납부한 다음 판이 끝나면 도착 · 정비 화면 두 번 머묾.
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

        // ── 옛 진열 번호 (옛 저장 보급 · 그림 이름용)
        public const int Cons0 = 200;
        public const int ConsFuel = 200, ConsTix = 201, ConsDmg = 202, ConsVal = 203, ConsGate = 204, ConsVolley = 205;   // 201 · 203 은 진열 안 함 (옛 저장 진열만)
        public static readonly string[] ConsName = { Loc.T("연료 캔"), Loc.T("복권 묶음"), Loc.T("과부하 탄창"), Loc.T("감정 할인권"), Loc.T("관문 폭약"), Loc.T("전탄 배터리") };   // 부품 「전탄 축전기」와 이름이 겹쳐 배터리로
        public static bool IsCons(int id) => id >= Cons0 && id < Cons0 + ConsName.Length;

        /// <summary>장비 규칙에서 옛 진열대는 늘 비어 있다 (상인은 장비 상자를 판다 · GearDraw merchant) — 옛 저장에 남은 진열만 비운다</summary>
        public void RollShop()
        {
            if (S.shop == null) S.shop = new List<int>();
            S.shop.Clear(); S.shopDone = 0;
        }
    }
}
