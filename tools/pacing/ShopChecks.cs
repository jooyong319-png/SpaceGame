using System;
using System.Collections.Generic;
using SalvageRun.Orbit.Sim;

// 🧳 11-15 떠돌이 상인 개선 — 도착 시점 · 머무는 화면 · 보급 셋 · 약한 칸 맞춤 부품 · 바닥값 삭제 · 옛 저장 이관
static class ShopChecks
{
    static void EndRun(SweepSim sim) { var R = sim.R; long t = 0; R.fuel = 0; while (!R.over && ++t < 20000) { sim.Tick(0.05, 480, 300, false, false); while (sim.Events.Count > 0) sim.Events.Dequeue(); } }
    static void L(SweepSim s, string id, int v) { int at = SweepSim.NodeAt(id); if (at >= 0) s.S.lv[at] = Math.Min(SweepSim.Nodes[at].max, v); }

    public static void Run(Action<string> fail)
    {
        // ① 납부 직후엔 안 오고, 다음 판이 끝나면 도착 · 정비 화면 두 번 · 두 번째 출동 때 떠남
        {
            var sim = new SweepSim(null, null, 5); sim.S.cash = 1e6;
            sim.MerchantDue();
            if (sim.ShopOpen) fail("① 납부 직후 바로 열림");
            sim.StartRun(); EndRun(sim);
            if (!sim.ShopOpen || sim.S.merchantStay != SweepSim.MerchantStayN) fail($"① 판 끝에 도착 안 함 (열림 {sim.ShopOpen} · 머묾 {sim.S.merchantStay})");
            sim.StartRun();
            if (!sim.ShopOpen) fail("① 첫 출동에 떠남 (두 번 머물러야)");
            EndRun(sim);
            if (!sim.ShopOpen || sim.S.shop.Count < 2) fail("① 두 번째 정비 화면에 진열 없음");
            sim.StartRun();
            if (sim.ShopOpen) fail("① 두 번째 출동에도 남음");
            EndRun(sim);
            if (sim.ShopOpen) fail("① 떠난 뒤 다시 열림");
        }
        // ② 보급 — 관문 도전 중이면 관문 폭약 · 전탄을 열면 전탄 축전지 · 연료 캔 · 종류마다 하나 · 다음 판에만
        {
            var sim = new SweepSim(null, null, 6); sim.S.cash = 1e9; sim.S.bill = 1;
            L(sim, "w_hub", 1); L(sim, "w_orb", 1); L(sim, "w_whip", 1); L(sim, "v_volley", 3);
            sim.MerchantArrive();
            var sh = sim.S.shop;
            if (!sim.ShopGateOn || !sh.Contains(SweepSim.ConsGate) || sh[0] != SweepSim.ConsFuel) fail($"② 관문 폭약 없음 · 형태 전 첫 칸은 연료 캔 (관문 {sim.ShopGateOn} · 첫 칸 {sh[0]})");   // 11-18 H 형태 전 화성까지는 연료 캔 먼저
            if (sim.VolleyOn && !sh.Contains(SweepSim.ConsVolley)) fail("② 전탄 축전지 없음");
            if (!sh.Contains(SweepSim.ConsFuel)) fail("② 연료 캔 없음");
            if (sh.Contains(SweepSim.ConsTix) || sh.Contains(SweepSim.ConsVal)) fail("② 뺀 상품(복권 묶음 · 감정 할인권)이 진열됨");
            double p = sim.ShelfPrice(sh.IndexOf(SweepSim.ConsGate)), b = sim.ShopBase;
            if (Math.Abs(p - Math.Round(b * 0.25 / 10) * 10) > Math.Max(20, b * 0.02)) fail($"② 관문 폭약 값 {p} (판 벌이 {b} × 0.25)");
            for (int k = 0; k < sh.Count; k++) if (SweepSim.IsCons(sh[k]) && !sim.BuyPart(k)) fail($"② 보급 {sh[k]} 못 삼");
            if (sim.BuyPart(0)) fail("② 같은 보급 두 번");
            if (sim.S.nGate != SweepSim.GateBombPct) fail($"② 관문 폭약 실림 {sim.S.nGate}");
            sim.StartRun();
            if (sim.R.consGate != SweepSim.GateBombPct || sim.S.nGate != 0) fail($"② 관문 폭약이 판으로 안 옮겨짐 {sim.R.consGate}");
            if (sim.VolleyOn && sim.R.volley < 0.99) fail($"② 전탄 축전지 — 시작 게이지 {sim.R.volley}");
            EndRun(sim);
            sim.StartRun();
            if (sim.R.consGate != 0) fail("② 관문 폭약이 다음 판에도 남음");
            EndRun(sim);
            // 관문 방어막(청구서 미납)이면 관문 폭약 대신 과부하 탄창
            var s2 = new SweepSim(null, null, 7); SweepSim.GateHold = _ => true; s2.MerchantArrive(); SweepSim.GateHold = null;   // 🧾 11-19 잠긴 관문은 시험 훅으로
            if (s2.S.shop.Contains(SweepSim.ConsGate) || !s2.S.shop.Contains(SweepSim.ConsDmg)) fail("② 방어막인데 관문 폭약 진열");
        }
        // ③ 맞춤 부품 — 약한 칸 · 지금보다 높은 등급만 · 상한 안 · 둘까지 · 다 차면 비움
        {
            var sim = new SweepSim(null, null, 8); sim.S.cash = 1e12; for (int r = 0; r <= 8; r++) sim.S.planets |= 1 << SweepSim.OrbitOrder[r];   // 옛 6장 → 영웅까지 · 11-19 최전선 행성 순위 8 (RouteBill)
            int cap = sim.ShopRarCap; if (cap != 2) fail($"③ 상한 {cap} (기대 2)");
            int Find(int slot, int rar) { for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].slot == slot && Parts.Defs[i].rar == rar && sim.PartUseful(i)) return i; return -1; }
            for (int s = 0; s < 5; s++) sim.S.parts[s] = Find(s, 1);
            sim.S.parts[3] = Find(3, 0);                                           // 레이더만 일반 → 가장 약한 칸
            int shown = 0, bad = 0, radar = 0;
            for (int t = 0; t < 200; t++)
            {
                sim.S.runs++; sim.MerchantArrive(); int n = 0;
                foreach (int id in sim.S.shop)
                {
                    if (id < 0 || id >= Parts.Defs.Length) continue; n++; shown++;
                    var d = Parts.Defs[id]; int cur = sim.S.parts[d.slot];
                    if (d.rar <= Parts.Defs[cur].rar || d.rar > cap) bad++;
                    if (d.slot == 3) radar++;
                }
                if (n > 2) fail($"③ 부품 {n}장 (둘까지)");
            }
            if (bad > 0) fail($"③ 지금보다 낮거나 상한 넘는 부품 {bad}/{shown}");
            if (radar < 190) fail($"③ 가장 약한 칸(레이더) 겨냥 {radar}/200");
            for (int s = 0; s < 5; s++) { int e = Find(s, 2); if (e >= 0) sim.S.parts[s] = e; }
            sim.MerchantArrive(); int left = 0; foreach (int id in sim.S.shop) if (id >= 0 && id < Parts.Defs.Length && Parts.Defs[id].rar <= Parts.Defs[sim.S.parts[Parts.Defs[id].slot]].rar) left++;
            if (left > 0) fail("③ 다 찬 칸에 낮은 부품 억지 진열");
            Console.WriteLine($"   맞춤 부품 {shown}장 · 레이더 겨냥 {radar}/200");
        }
        // ④ 바닥값 삭제 — 판 벌이가 작아도 전설 = 판 벌이 × 2 근처
        {
            var sim = new SweepSim(null, null, 9); sim.S.runAvg = 20000;
            int leg = -1; for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].rar == 3 && sim.PartUseful(i)) { leg = i; break; }
            double pr = leg >= 0 ? sim.PartPrice(leg) : 0;
            if (leg >= 0 && !(pr < 20000 * 2 * 1.2)) fail($"④ 전설 값 {pr} (바닥값이 남음)");
        }
        // ⑤ 옛 저장 — 상인이 와 있던 저장(새로고침 · 반값 · 복권 묶음 진열) · 사 둔 감정 할인권은 다음 판에
        {
            var old = new SweepState { shopV = 0, merchant = true, merchantStay = 0, shopSale = 1, freeRoll = true, rolls = 2, nVal = 15, bill = 2, runs = 9, cash = 5000 };
            old.shop = new List<int> { SweepSim.ConsTix, SweepSim.ConsVal, 0, 1, 2, 3 };
            var sim = new SweepSim(old, null, 10);
            if (sim.S.shopV != 1) fail("⑤ 가게 판 표시 안 바뀜");
            if (!sim.ShopOpen || sim.S.merchantStay != 1) fail($"⑤ 와 있던 상인 머묾 {sim.S.merchantStay} (기대 1)");
            if (sim.S.shopSale != -1 || sim.S.freeRoll || sim.S.rolls != 0) fail("⑤ 새로고침 · 반값 상태가 남음");
            if (sim.S.shop.Contains(SweepSim.ConsTix) || sim.S.shop.Contains(SweepSim.ConsVal)) fail("⑤ 옛 진열이 그대로");
            if (sim.S.nVal != 15) fail("⑤ 사 둔 감정 할인권이 사라짐");
            sim.StartRun(); if (sim.R.consVal != 15) fail("⑤ 감정 할인권이 다음 판에 안 먹음");
            if (sim.ShopOpen) fail("⑤ 옛 상인이 출동 뒤에도 남음");
            var none = new SweepState { shopV = 0, merchant = false, shop = new List<int> { 0, 1 } };
            var s2 = new SweepSim(none, null, 11);
            if (s2.ShopOpen || s2.S.shop.Count != 0) fail("⑤ 상인 없던 옛 저장에 진열이 남음");
        }
        // ⑥ 다시 불러오기 — 산 직후 · 출동 직후 저장을 다시 불러도 보급이 겹치거나 사라지지 않음 (11-15 GPT)
        {
            var sim = new SweepSim(null, null, 12); sim.S.cash = 1e9; sim.S.bill = 1; sim.MerchantArrive();
            int k = sim.S.shop.IndexOf(SweepSim.ConsGate); if (k < 0 || !sim.BuyPart(k)) fail("⑥ 관문 폭약 못 삼");
            var re = new SweepSim(sim.S, sim.M, 12);
            if (re.S.nGate != SweepSim.GateBombPct || !re.ShopSold(k) || re.BuyPart(k)) fail("⑥ 산 직후 다시 불러오니 보급 상태가 바뀜");
            if (!re.ShopOpen || re.S.merchantStay != SweepSim.MerchantStayN) fail($"⑥ 다시 불러오니 머묾 {re.S.merchantStay}");
            re.StartRun(); var again = new SweepSim(re.S, re.M, 13);
            if (again.S.nGate != 0 || again.S.merchantStay != SweepSim.MerchantStayN - 1) fail($"⑥ 출동 직후 다시 불러오기 — 폭약 {again.S.nGate} · 머묾 {again.S.merchantStay}");
        }
        Console.WriteLine("   납부 다음 판 끝 도착 · 두 화면 머묾 · 보급 셋 · 맞춤 부품 · 바닥값 삭제 · 옛 저장");
    }
}
