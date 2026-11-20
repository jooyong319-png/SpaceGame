using System;
using System.Collections.Generic;
using SalvageRun.Orbit.Sim;

// 🧳 떠돌이 상인 — 도착 시점 · 머무는 화면 · 상인 상자 · 실어 둔 보급 · 옛 저장 이관
//    11-21 장비 규칙으로 다시 씀: 옛 진열대(보급 셋 · 맞춤 부품 · 등급 상한 · 바닥값)는 없어져 ②의 진열 · ③ · ④는 뺐다. 상인은 장비 상자 한 번(GearDraw merchant)
static class ShopChecks
{
    static void EndRun(SweepSim sim) { var R = sim.R; long t = 0; R.fuel = 0; while (!R.over && ++t < 20000) { sim.Tick(0.05, 480, 300, false, false); while (sim.Events.Count > 0) sim.Events.Dequeue(); } }
    static int Planets(int rank) { int p = 0; for (int k = 0; k <= rank; k++) p |= 1 << SweepSim.OrbitOrder[k]; return p; }

    public static void Run(Action<string> fail)
    {
        // ① 납부 직후엔 안 오고, 다음 판이 끝나면 도착 · 정비 화면 두 번 · 두 번째 출동 때 떠남 · 진열대는 늘 빔
        {
            var sim = new SweepSim(null, null, 5); sim.S.cash = 1e6;
            sim.MerchantDue();
            if (sim.ShopOpen) fail("① 납부 직후 바로 열림");
            sim.StartRun(); EndRun(sim);
            if (!sim.ShopOpen || sim.S.merchantStay != SweepSim.MerchantStayN) fail($"① 판 끝에 도착 안 함 (열림 {sim.ShopOpen} · 머묾 {sim.S.merchantStay})");
            sim.StartRun();
            if (!sim.ShopOpen) fail("① 첫 출동에 떠남 (두 번 머물러야)");
            EndRun(sim);
            if (!sim.ShopOpen || sim.S.shop.Count != 0) fail($"① 두 번째 정비 화면 (열림 {sim.ShopOpen} · 옛 진열 {sim.S.shop.Count})");
            sim.StartRun();
            if (sim.ShopOpen) fail("① 두 번째 출동에도 남음");
            EndRun(sim);
            if (sim.ShopOpen) fail("① 떠난 뒤 다시 열림");
        }
        // ② 상인 상자 — 화성(작업장)부터 · 상인이 와 있을 때 한 번 · 다시 오면 또 한 번 · 상자 하나 = 장비 하나
        {
            var sim = new SweepSim(new SweepState { planets = Planets(2), cash = 1e9 }, null, 6);
            if (sim.GearDraw(1, true) != null) fail("② 상인 없는데 상인 상자");
            sim.MerchantArrive();
            int n0 = sim.S.gear.Count + sim.S.gearInbox.Count; double c0 = sim.S.cash, price = sim.GearBoxPrice(1, true);
            var got = sim.GearDraw(1, true);
            if (got == null || got.Count != 1 || sim.S.gear.Count + sim.S.gearInbox.Count != n0 + 1 || Math.Abs(c0 - sim.S.cash - price) > 1e-6) fail($"② 상인 상자 (받음 {got?.Count} · 값 {c0 - sim.S.cash} / {price})");
            if (sim.GearDraw(1, true) != null) fail("② 같은 방문에 상인 상자 두 번");
            if (sim.GearBoxPrice(5, true) > 0) fail("② 상인은 한 개 상자만");
            sim.MerchantArrive(); if (sim.GearDraw(1, true) == null) fail("② 다시 온 상인 상자를 못 삼");
            var early = new SweepSim(new SweepState { planets = Planets(1), cash = 1e9 }, null, 7); early.MerchantArrive();
            if (early.GearDraw(1, true) != null) fail("② 화성 전(작업장 닫힘)에 상인 상자");
        }
        // ③ 실어 둔 보급(옛 저장) — 관문 폭약 · 전탄 배터리는 다음 판에만
        {
            var sim = new SweepSim(new SweepState { nGate = SweepSim.GateBombPct, nVolley = 1 }, null, 8);
            sim.S.lv[SweepSim.NodeAt("v_volley")] = 3;
            sim.StartRun();
            if (sim.R.consGate != SweepSim.GateBombPct || sim.S.nGate != 0 || sim.S.nVolley != 0) fail($"③ 관문 폭약 · 전탄 배터리가 판으로 안 옮겨짐 {sim.R.consGate}");
            if (sim.VolleyOn && sim.R.volley < 0.99) fail($"③ 전탄 배터리 — 시작 게이지 {sim.R.volley}");
            EndRun(sim); sim.StartRun();
            if (sim.R.consGate != 0) fail("③ 관문 폭약이 다음 판에도 남음");
            EndRun(sim);
        }
        // ⑤ 옛 저장 — 상인이 와 있던 저장(새로고침 · 반값 · 복권 묶음 진열) · 사 둔 감정 할인권은 다음 판에
        {
            var old = new SweepState { shopV = 0, merchant = true, merchantStay = 0, shopSale = 1, freeRoll = true, rolls = 2, nVal = 15, bill = 2, runs = 9, cash = 5000, shopDone = 5 };
            old.shop = new List<int> { SweepSim.ConsTix, SweepSim.ConsVal, 0, 1, 2, 3 };
            var sim = new SweepSim(old, null, 10);
            if (sim.S.shopV != 1) fail("⑤ 가게 판 표시 안 바뀜");
            if (!sim.ShopOpen || sim.S.merchantStay != 1) fail($"⑤ 와 있던 상인 머묾 {sim.S.merchantStay} (기대 1)");
            if (sim.S.shopSale != -1 || sim.S.freeRoll || sim.S.rolls != 0 || sim.S.shopDone != 0) fail("⑤ 새로고침 · 반값 · 산 칸 상태가 남음");
            if (sim.S.shop.Count != 0) fail($"⑤ 옛 진열이 남음 ({sim.S.shop.Count})");
            if (sim.S.nVal != 15) fail("⑤ 사 둔 감정 할인권이 사라짐");
            sim.StartRun(); if (sim.R.consVal != 15) fail("⑤ 감정 할인권이 다음 판에 안 먹음");
            if (sim.ShopOpen) fail("⑤ 옛 상인이 출동 뒤에도 남음");
            var none = new SweepState { shopV = 0, merchant = false, shop = new List<int> { 0, 1 } };
            var s2 = new SweepSim(none, null, 11);
            if (s2.ShopOpen || s2.S.shop.Count != 0) fail("⑤ 상인 없던 옛 저장에 진열이 남음");
        }
        // ⑥ 다시 불러오기 — 상자를 산 직후 · 출동 직후 저장을 다시 불러도 상인 상태가 겹치거나 사라지지 않음 (11-15 GPT)
        {
            var sim = new SweepSim(new SweepState { planets = Planets(2), cash = 1e9 }, null, 12); sim.MerchantArrive();
            if (sim.GearDraw(1, true) == null) fail("⑥ 상인 상자 못 삼");
            var re = new SweepSim(sim.S, sim.M, 12);
            if (!re.S.gearMerchantUsed || re.GearDraw(1, true) != null) fail("⑥ 산 직후 다시 불러오니 상인 상자를 또 삼");
            if (!re.ShopOpen || re.S.merchantStay != SweepSim.MerchantStayN) fail($"⑥ 다시 불러오니 머묾 {re.S.merchantStay}");
            re.StartRun(); var again = new SweepSim(re.S, re.M, 13);
            if (again.S.merchantStay != SweepSim.MerchantStayN - 1) fail($"⑥ 출동 직후 다시 불러오기 — 머묾 {again.S.merchantStay}");
        }
        Console.WriteLine("   납부 다음 판 끝 도착 · 두 화면 머묾 · 상인 상자 한 번 · 실어 둔 보급 · 옛 저장 · 다시 불러오기");
    }
}
