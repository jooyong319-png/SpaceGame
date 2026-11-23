using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using SalvageRun.Orbit.Sim;

// 🧪 11-21 리팩토링 5단계 — 장비 경계 시험 (GearChecks 에 없는 것만 · 게임 코드는 안 건드림)
//    보관함 가득 자동 분해 · 강화 (돈 + 재료 · 실패 없음) · 강화 이전 조건 · 분해 재료 · 한 번에 분해 · 옛 저장 정리 · 잠금 · 주포 칸 · 같은 보조 · 셋 중 하나 · 난수 (11-23 재련 · 합성 · 돌파 삭제)
static class GearEdgeChecks
{
    static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };

    /// <summary>새 회사 + 첫 순위부터 rank 까지 행성 열림 (rank 2 = 화성 · 정비 열림 · 보조 2칸 / rank 5 = 목성 · 보조 3칸)</summary>
    internal static SweepSim Open(int seed, int rank, double cash = 1e6)
    {
        var s = new SweepSim(null, null, seed); s.S.planets = GearKit.Planets(rank); s.S.cash = cash; return s;
    }
    internal static GearItem Give(SweepSim s, int kind, int rarity, int level = 1) { var g = s.GearCreate(kind, rarity, level); s.GearReceive(g); return g; }
    static bool Equipped(SweepSim s, GearItem g) => Array.IndexOf(s.S.gearEquipped, g.id) >= 0;
    internal static void RunToEnd(SweepSim s) { s.StartRun(); int n = 0; while (!s.R.over && n++ < 200000) s.Tick(.1, 600, 360, true, false); }

    public static void Run(Action<string> fail)
    {
        Storage(fail); Enhance(fail); Carry(fail); Scrap(fail); Bulk(fail); LegacyLoad(fail);
        Locked(fail); MainSlot(fail); SubDup(fail); SubMove(fail); Choices(fail); Randomness(fail);
    }

    // ── 보관함 100 · 가득 차면 제일 약한 안 낀 · 안 잠근 장비를 자동 분해 (재료)
    static void Storage(Action<string> fail)
    {
        var s = Open(801, 2);
        var part = Give(s, 13, 0); var spare = Give(s, 13, 1);
        if (!s.GearEquip(part.id, 4)) fail("가득: 부품 장착 준비");
        while (s.GearStoredCount < SweepSim.GearCapacity - 1) Give(s, 14, 0);
        var last = Give(s, 14, 0);
        if (s.GearStoredCount != SweepSim.GearCapacity || s.S.gearMat != 0 || !s.S.gear.Contains(last)) fail("가득: 100번째는 보관함 · 재료 그대로");
        var over = Give(s, 15, 2);
        if (s.GearStoredCount != SweepSim.GearCapacity || !s.S.gear.Contains(over) || s.S.gearMat != SweepSim.GearMatByRarity[0] || s.S.gearInbox.Count != 0) fail("가득: 101번째는 제일 약한 일반 하나가 재료로 · 새것은 보관함");
        if (!s.S.gear.Contains(spare)) fail("가득: 희귀가 일반보다 먼저 분해됨");
        foreach (var g in s.S.gear) if (g.rarity == 0 && !Equipped(s, g)) g.locked = true;
        int mat0 = s.S.gearMat; var over2 = Give(s, 15, 0);
        if (s.GearStoredCount != SweepSim.GearCapacity || s.S.gear.Contains(spare) || s.S.gearMat != mat0 + SweepSim.GearMatByRarity[1] || !s.S.gear.Contains(over2)) fail("가득: 잠근 것은 건너뛰고 다음 약한 것 (희귀) 분해");
        foreach (var g in s.S.gear) if (!Equipped(s, g)) g.locked = true;
        int before = s.S.gear.Count; mat0 = s.S.gearMat; var over3 = Give(s, 16, 0);
        if (s.S.gear.Count != before || s.S.gear.Contains(over3) || s.S.gearMat != mat0 + SweepSim.GearMatByRarity[0]) fail("가득: 다 잠겼으면 새 장비가 재료로 (칸 수 그대로)");
        foreach (var g in s.S.gear) g.locked = false;
        mat0 = s.S.gearMat; var drawn = s.GearDraw();
        if (drawn == null || s.GearStoredCount != SweepSim.GearCapacity || s.S.gearMat <= mat0 && !s.S.gear.Contains(drawn)) fail("가득: 상자 장비도 같은 규칙");
        if (s.GearUnequip(4) || s.GearAt(4)?.id != part.id) fail("가득: 장착 해제 막힘 (101칸 금지)");
        var sp2 = s.S.gear.Find(g => !Equipped(s, g) && g.kind == 13) ?? Give(s, 13, 1);
        if (!s.GearEquip(sp2.id, 4) || s.GearAt(4) != sp2 || s.GearStoredCount != SweepSim.GearCapacity) fail("가득: 같은 칸 맞바꾸기는 됨 (칸 수 그대로)");
        var victim = s.S.gear.Find(g => !Equipped(s, g)); double cash0 = s.S.cash; mat0 = s.S.gearMat; int got = s.GearSalvage(victim.id);
        if (got <= 0 || s.GearStoredCount != SweepSim.GearCapacity - 1 || s.S.cash != cash0 || s.S.gearMat != mat0 + got) fail("가득: 분해로 한 칸 빔 · 돈 그대로 재료만");
        var ids = s.S.gear.Select(g => g.id).ToList();
        if (ids.Distinct().Count() != ids.Count || ids.Max() >= s.S.gearNextId) fail("가득: 고유 번호 겹침");
    }

    // ── 강화 +0 → +10 — 누르면 오름 (실패 없음) · 돈 + 재료 · 위력은 안 떨어짐 · 돌파 없음 (주포 · 보조 · 부품 · 모든 등급)
    static void Enhance(Action<string> fail)
    {
        foreach (int kind in new[] { 0, 3, 5, 6, 12, 13, 17 })
            for (int rar = 0; rar <= 3; rar++)
            {
                string nm = SweepSim.GearNames[kind] + " 등급 " + rar;
                var s = Open(810 + kind, 2, 1e9);
                var g = Give(s, kind, rar, 5);
                double prev = s.GearBase(g); int matSum = 0; var keep = JsonSerializer.Serialize(g.lines, Json);
                for (int e0 = 0; e0 < 10; e0++)
                {
                    int need = s.GearEnhanceMat(g); matSum += need; double price = s.GearEnhancePrice(g);
                    if (need != SweepSim.GearEnhMatBase + SweepSim.GearEnhMatStep * e0 || !(price > 0)) fail($"강화 {nm}: +{e0} 재료 {need} · 돈 {price}");
                    s.S.gearMat = need - 1; s.S.cash = 1e9;
                    if (s.GearEnhanceBlock(g) != 3 || s.GearEnhance(g.id) || g.enhance != e0 || s.S.cash != 1e9 || s.S.gearMat != need - 1) fail($"강화 {nm}: +{e0} 재료 모자란데 됨");
                    s.S.gearMat = need; s.S.cash = price - 1;
                    if (s.GearEnhanceBlock(g) != 2 || s.GearEnhance(g.id) || g.enhance != e0 || s.S.gearMat != need) fail($"강화 {nm}: +{e0} 돈 모자란데 됨");
                    s.S.cash = price;
                    if (s.GearEnhanceBlock(g) != 0 || !s.GearEnhance(g.id)) { fail($"강화 {nm}: +{e0} 못 함"); break; }
                    if (g.enhance != e0 + 1 || Math.Abs(s.S.cash) > 1e-6 || s.S.gearMat != 0) fail($"강화 {nm}: +{e0} → +{g.enhance} · 남은 돈 {s.S.cash} · 남은 재료 {s.S.gearMat}");
                    double b = s.GearBase(g); if (b <= prev) fail($"강화 {nm}: 강화로 위력 안 오름 +{e0}"); prev = b;
                }
                if (g.enhance != 10 || matSum != 55) { fail($"강화 {nm}: +10 못 감 · 재료 합 {matSum}"); continue; }
                if (JsonSerializer.Serialize(g.lines, Json) != keep || g.rarity != rar) fail($"강화 {nm}: 효과 줄 · 등급이 바뀜");
                s.S.cash = 1e9; s.S.gearMat = 999;
                if (s.GearEnhance(g.id) || s.GearEnhancePrice(g) != 0 || s.GearEnhanceMat(g) != 0 || s.GearEnhanceBlock(g) != 1 || g.enhance != 10) fail($"강화 {nm}: +10 에서 또 강화");
            }
        var o = Open(819, 2, 1e9); var old = Give(o, 6, 1, 5); double b0 = o.GearBase(old); old.breakPower = 1.6;
        if (Math.Abs(o.GearBase(old) - b0 * 1.6) > 1e-9) fail("강화: 옛 저장의 돌파 위력은 그대로 반영");
        var cl = Open(818, 0, 1e9); cl.S.gearMat = 99; var it = Give(cl, 13, 0);
        if (cl.GearEnhanceBlock(it) != 4 || cl.GearEnhance(it.id)) fail("강화: 정비 열리기 전엔 못 함");
    }

    // ── 같은 칸 교체 때 강화 이전 — 옛 단계 − 2 가 새 장비보다 높을 때만 (옛 장비는 +0)
    static void Carry(Action<string> fail)
    {
        // 옛 강화 · 새 강화 · 이전 켬 → 기대 옛 · 기대 새
        int[][] cases = { new[] { 7, 0, 1, 0, 5 }, new[] { 7, 5, 1, 7, 5 }, new[] { 7, 4, 1, 0, 5 }, new[] { 2, 0, 1, 2, 0 }, new[] { 3, 0, 1, 0, 1 },
                          new[] { 10, 0, 1, 0, 8 }, new[] { 10, 9, 1, 10, 9 }, new[] { 7, 0, 0, 7, 0 }, new[] { 0, 0, 1, 0, 0 }, new[] { 10, 7, 1, 0, 8 } };
        foreach (int slot in new[] { 0, 1, 2, 4, 8 })
            foreach (var c in cases)
            {
                var s = Open(820 + slot, 2);
                int kind = slot == 0 ? 3 : slot <= 3 ? 7 : slot + 9;
                var oldItem = Give(s, kind, 1); if (!s.GearEquip(oldItem.id, slot, false)) { fail($"강화 이전: 칸 {slot} 준비"); continue; }
                oldItem.enhance = c[0];
                var newItem = Give(s, kind, 1); newItem.enhance = c[1];
                string tag = $"강화 이전 칸 {slot} 옛 +{c[0]} 새 +{c[1]} {(c[2] == 1 ? "켬" : "끔")}";
                if (!s.GearEquip(newItem.id, slot, c[2] == 1) || s.GearAt(slot) != newItem || Equipped(s, oldItem)) { fail(tag + ": 교체 실패"); continue; }
                if (oldItem.enhance != c[3] || newItem.enhance != c[4]) fail($"{tag}: 결과 옛 +{oldItem.enhance} 새 +{newItem.enhance} (기대 +{c[3]} · +{c[4]})");
                if (!s.GearEquip(newItem.id, slot) || newItem.enhance != c[4]) fail(tag + ": 같은 장비 다시 끼우기가 강화를 바꿈");
            }
        var d = Open(829, 2);
        var a = Give(d, 7, 1); var b = Give(d, 8, 1); d.GearEquip(a.id, 1, false); a.enhance = 9;
        if (!d.GearEquip(b.id, 2) || b.enhance != 0 || a.enhance != 9) fail("강화 이전: 다른 칸으로는 이전 없음");
    }

    // ── 분해 = 재료 (돈 아님) — 등급별 재료 · 잠금 · 낀 것 거절 · 함께 고른 것도 그대로
    static void Scrap(Action<string> fail)
    {
        var s = Open(840, 14, 1e6);
        int[] want = { 1, 3, 8, 20 };
        for (int r = 0; r <= 3; r++)
        {
            var g = Give(s, SweepSim.GearPartFirst + r, r, 7); double cash0 = s.S.cash; int mat0 = s.S.gearMat;
            if (s.GearMatOf(g) != want[r] || SweepSim.GearMatByRarity[r] != want[r]) fail($"분해 재료: 등급 {r} 기대 {want[r]} 실제 {s.GearMatOf(g)}");
            if (s.GearSalvage(g.id) != want[r] || s.S.gearMat != mat0 + want[r] || s.S.cash != cash0 || s.GearById(g.id) != null) fail($"분해 재료: 등급 {r} · 돈은 그대로 · 재료만");
        }
        var a = Give(s, 14, 1); var b = Give(s, 14, 0); a.locked = true;
        int count = s.S.gear.Count; int mat1 = s.S.gearMat;
        if (s.GearSalvage(b.id, a.id) != 0 || s.S.gear.Count != count || s.S.gearMat != mat1) fail("분해: 잠근 것이 섞이면 전부 그대로");
        if (s.GearSalvage() != 0 || s.GearSalvage(b.id, b.id) != 0 || s.GearSalvage(987654) != 0) fail("분해: 빈 목록 · 같은 번호 두 번 · 없는 번호");
        int cheap = s.GearSalvage(b.id);
        if (cheap != 1 || s.GearById(b.id) != null) fail("분해: 잠금 아닌 것은 됨");
        double box = s.GearBoxPrice; if (!(box > 0) || Math.Abs(box - s.GearCashBase * 0.55) > 1e-9) fail("상자 값 = 1개짜리만");
    }

    // ── 안 쓰는 것 한 번에 분해 — 안 끼고 안 잠그고 같은 칸에 낀 것보다 약한 것만
    static void Bulk(Action<string> fail)
    {
        var s = Open(845, 5, 1e6); var starter = s.GearMain;   // 새 회사 첫 주포 = 낀 자리를 내주면 약한 보관함 주포
        var main = Give(s, 0, 2, 6); var weakMain = Give(s, 0, 0, 1); var strongMain = Give(s, 0, 3, 12);
        var sub = Give(s, 6, 1, 4); var weakSub = Give(s, 6, 0, 1); var strongSub = Give(s, 6, 3, 12); var otherSub = Give(s, 7, 0, 1);
        var part = Give(s, 13, 1, 4); var weakPart = Give(s, 13, 0, 1); var strongPart = Give(s, 13, 3, 12); var otherPart = Give(s, 14, 0, 1);
        s.GearEquip(main.id, 0); s.GearEquip(sub.id, 1); s.GearEquip(part.id, 4);
        var lockedWeak = Give(s, 13, 0, 1); lockedWeak.locked = true;
        var list = s.GearBulkList(); var ids = list.Select(g => g.id).ToHashSet();
        if (!ids.SetEquals(new[] { starter.id, weakMain.id, weakSub.id, weakPart.id })) fail("한 번에 분해: 대상 = " + string.Join(",", list.Select(g => g.kind + "/" + g.rarity)) + " (기대 첫 주포 · 약한 주포 · 약한 같은 보조 · 약한 같은 부품)");
        if (ids.Contains(strongMain.id) || ids.Contains(strongSub.id) || ids.Contains(strongPart.id)) fail("한 번에 분해: 더 센 것은 안 나옴");
        if (ids.Contains(otherSub.id) || ids.Contains(otherPart.id)) fail("한 번에 분해: 낀 게 없는 칸 종류는 비교 대상 없음 · 안 나옴");
        if (ids.Contains(lockedWeak.id) || ids.Contains(main.id) || ids.Contains(sub.id) || ids.Contains(part.id)) fail("한 번에 분해: 잠금 · 낀 것은 안 나옴");
        int mat = s.GearBulkMat(list); int mat0 = s.S.gearMat; double cash0 = s.S.cash; int cnt = s.S.gear.Count;
        if (mat != 4 * 1) fail("한 번에 분해: 재료 합 " + mat);
        int got = s.GearSalvageBulk();
        if (got != mat || s.S.gearMat != mat0 + mat || s.S.cash != cash0 || s.S.gear.Count != cnt - 4 || s.GearById(weakMain.id) != null || s.GearById(strongMain.id) == null || s.GearById(lockedWeak.id) == null) fail("한 번에 분해: 결과");
        if (s.GearBulkList().Count != 0 || s.GearSalvageBulk() != 0) fail("한 번에 분해: 또 누르면 할 게 없음");
        var e = Open(846, 0, 1e6); Give(e, 13, 0);
        if (e.GearSalvageBulk() != 0) fail("한 번에 분해: 정비 열리기 전엔 못 함");
    }

    // ── 옛 저장 — 대기함 장비는 불러올 때 같은 규칙으로 정리 · 끝내지 못한 재련은 비움
    static void LegacyLoad(Action<string> fail)
    {
        var s = Open(850, 2);
        for (int i = 0; i < 5; i++) Give(s, 14, 0);
        var st = JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(s.S, Json), Json);
        st.gearInbox.Add(new GearItem { id = 9001, kind = 13, level = 1 }); st.gearInbox.Add(new GearItem { id = 9002, kind = 15, level = 1, rarity = 1 });
        st.gearReforgeId = st.gear[1].id; st.gearReforgeLine = 0; st.gearReforgeValue = 0.1; st.gearFusionFails[0] = 3; st.gearNextId = 1;
        int n = st.gear.Count; double cashBefore = st.cash, reforgePrice = s.GearCashBase * 0.35 * (1 + st.gear[1].rarity);
        var b = new SweepSim(st, s.M, 850);
        if (b.S.gearInbox.Count != 0 || b.S.gear.Count != n + 2 || b.GearById(9001) == null || b.GearById(9002) == null || b.S.gearNextId <= 9002) fail("옛 저장: 대기함 장비가 보관함으로");
        if (b.S.gearReforgeId != 0 || b.S.gearReforgeValue != 0) fail("옛 저장: 끝내지 못한 재련 비움");
        if (Math.Abs(b.S.cash - cashBefore - reforgePrice) > 1e-6) fail("옛 저장: 선불 재련 값 환급");
        if (b.S.gearFusionFails[0] != 3) fail("옛 저장: 합성 누적 필드는 남김 (안 씀)");
        var full = Open(851, 2);
        while (full.GearStoredCount < SweepSim.GearCapacity) Give(full, 14, 0);
        var st2 = JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(full.S, Json), Json);
        st2.gearInbox.Add(new GearItem { id = 9100, kind = 15, level = 1, rarity = 2 }); st2.gearInbox.Add(new GearItem { id = 9101, kind = 15, level = 1, rarity = 2 });
        var c = new SweepSim(st2, full.M, 851);
        if (c.S.gearInbox.Count != 0 || c.GearStoredCount != SweepSim.GearCapacity || c.GearById(9100) == null || c.GearById(9101) == null || c.S.gearMat != 2 * SweepSim.GearMatByRarity[0]) fail("옛 저장: 가득 찬 보관함 + 대기함 = 제일 약한 것 자동 분해 (재료 " + c.S.gearMat + ")");
        var rt = new SweepSim(JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(c.S, Json), Json), c.M, 851);
        if (rt.S.gearMat != c.S.gearMat || rt.S.gear.Count != c.S.gear.Count) fail("저장 · 불러오기: 재료 · 장비 수 그대로");
    }

    // ── 잠금 · 장착 장비는 분해 불가
    static void Locked(Action<string> fail)
    {
        var s = Open(860, 2);
        var a = Give(s, 14, 0); var b = Give(s, 14, 0); var c = Give(s, 14, 0); var d = Give(s, 14, 0);
        s.GearLock(a.id, true);
        int count = s.S.gear.Count; double cash = s.S.cash;
        if (s.GearSalvage(a.id) != 0 || s.GearSalvage(b.id, a.id) != 0 || s.S.gear.Count != count || s.S.cash != cash || s.GearById(b.id) == null) fail("잠금: 분해 (함께 고른 것도 그대로)");
        if (!s.GearEquip(a.id, 5) || s.GearAt(5) != a) fail("잠금: 장착은 됨");
        s.GearLock(a.id, false);
        if (s.GearSalvage(a.id) != 0 || s.GearAt(5) != a) fail("장착: 분해");
        var main = s.GearMain;
        if (s.GearSalvage(main.id) != 0 || s.GearMain != main) fail("장착 주포 분해");
        s.GearUnequip(5);
        if (s.GearSalvage(a.id) <= 0 || s.GearById(a.id) != null) fail("잠금 풀고 장착 빼면 분해 됨");
    }

    // ── 주포 칸은 비울 수 없다 · 칸마다 맞는 종류만
    static void MainSlot(Action<string> fail)
    {
        var s = Open(870, 5);
        var main = s.GearMain;
        if (main == null || s.GearUnequip(0) || s.GearMain != main) fail("주포 칸 비우기");
        var sub = Give(s, 6, 1); var part = Give(s, 13, 0); var main2 = Give(s, 2, 0);
        if (s.GearEquip(sub.id, 0) || s.GearEquip(part.id, 0) || s.GearMain != main) fail("주포 칸에 보조 · 부품");
        for (int slot = 1; slot <= 8; slot++) if (s.GearFits(main2, slot) || s.GearEquip(main2.id, slot)) fail("주포를 칸 " + slot + "에");
        for (int slot = 5; slot <= 8; slot++) if (s.GearEquip(part.id, slot)) fail("엔진을 칸 " + slot + "에");
        for (int slot = 4; slot <= 8; slot++) if (s.GearEquip(sub.id, slot)) fail("보조를 부품 칸 " + slot + "에");
        foreach (int slot in new[] { -1, 9, 99 }) if (s.GearUnequip(slot) || s.GearEquip(part.id, slot)) fail("없는 칸 " + slot);
        if (!s.GearEquip(main2.id, 0) || s.GearMain != main2 || Equipped(s, main)) fail("주포 교체");
        if (s.GearUnequip(0) || s.GearMain != main2) fail("교체 뒤 주포 칸 비우기");

        var st = JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(s.S, Json), Json); st.gearEquipped[0] = 0;
        var b = new SweepSim(st, s.M, 870);
        if (b.GearMain == null || b.GearMain.kind >= SweepSim.GearMainCount) fail("불러올 때 빈 주포 칸을 가진 주포로 채움");
        var st2 = JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(s.S, Json), Json); st2.gearEquipped[0] = 0; st2.gear.RemoveAll(x => x.kind < SweepSim.GearMainCount);
        var c = new SweepSim(st2, s.M, 870);
        var ids = c.S.gear.Select(x => x.id).ToList();
        if (c.GearMain == null || c.GearMain.kind != 0 || ids.Distinct().Count() != ids.Count) fail("불러올 때 주포가 하나도 없으면 기본 작살 (번호 안 겹침)");
    }

    // ── 같은 보조 종류 두 개 금지 (7종 모두)
    static void SubDup(Action<string> fail)
    {
        for (int k = 0; k < 7; k++)
        {
            var s = Open(880 + k, 5);
            int kind = SweepSim.GearSubFirst + k; string nm = SweepSim.GearNames[kind];
            var a = Give(s, kind, 1); var b = Give(s, kind, 2); var other = Give(s, SweepSim.GearSubFirst + (k + 1) % 7, 1);
            if (!s.GearEquip(a.id, 1)) { fail("같은 보조: 준비 " + nm); continue; }
            for (int slot = 2; slot <= 3; slot++) if (s.GearFits(b, slot) || s.GearEquip(b.id, slot)) fail($"같은 보조 둘: {nm} 칸 {slot}");
            if (!s.GearEquip(b.id, 1) || s.GearAt(1) != b) fail("같은 보조: 같은 칸 교체는 됨 " + nm);
            if (!s.GearEquip(other.id, 2) || s.GearEquip(a.id, 3)) fail("같은 보조: 다른 종류는 되고 같은 건 안 됨 " + nm);
            var kinds = Enumerable.Range(1, 3).Select(x => s.GearAt(x)?.kind ?? -1).Where(x => x >= 0).ToList();
            if (kinds.Distinct().Count() != kinds.Count) fail("같은 보조: 칸에 겹침 " + nm);
        }
    }

    // ── 11-21 낀 보조를 다른 빈 보조 칸으로 옮기기 — 자기 자신은 같은 종류로 안 셈 · 원래 칸은 빈다 · 다른 같은 종류는 여전히 막힘
    static void SubMove(Action<string> fail)
    {
        for (int k = 0; k < 7; k++)
        {
            var s = Open(890 + k, 5);
            int kind = SweepSim.GearSubFirst + k; string nm = SweepSim.GearNames[kind];
            var a = Give(s, kind, 1); var b = Give(s, kind, 2);
            if (!s.GearEquip(a.id, 1) || s.WeaponMax < 3) { fail("보조 옮기기: 준비 " + nm); continue; }
            if (!s.GearFits(a, 2) || !s.GearEquip(a.id, 2) || s.GearAt(2) != a || s.GearAt(1) != null) fail($"보조 옮기기: {nm} 칸 1 → 2 (칸 1 {s.GearAt(1)?.id} · 칸 2 {s.GearAt(2)?.id})");
            if (!s.GearEquip(a.id, 3) || s.GearAt(3) != a || s.GearAt(2) != null || s.GearAt(1) != null) fail($"보조 옮기기: {nm} 칸 2 → 3");
            if (s.S.gearEquipped.Count(x => x == a.id) != 1) fail("보조 옮기기: 두 칸에 끼임 " + nm);
            if (s.GearFits(b, 1) || s.GearEquip(b.id, 1) || s.GearAt(1) != null) fail("보조 옮기기: 다른 같은 종류는 여전히 막힘 " + nm);
        }
        {   // 11-21 찬 칸으로 옮기기 = 맞바꾸기 · 보관함 가득이어도 100칸을 넘지 않음
            var s = Open(899, 5);
            var a = Give(s, SweepSim.GearSubFirst, 1); var c = Give(s, SweepSim.GearSubFirst + 1, 1);
            if (!s.GearEquip(a.id, 1) || !s.GearEquip(c.id, 2)) fail("보조 맞바꾸기: 준비");
            a.enhance = 9; c.enhance = 0;
            while (s.GearStoredCount < SweepSim.GearCapacity) Give(s, 14, 0);
            if (!s.GearEquip(a.id, 2) || s.GearAt(2) != a || s.GearAt(1) != c) fail($"보조 맞바꾸기: 칸 1 {s.GearAt(1)?.id} · 칸 2 {s.GearAt(2)?.id}");
            if (s.GearStoredCount != SweepSim.GearCapacity) fail("보조 맞바꾸기: 보관함 " + s.GearStoredCount);
            if (a.enhance != 9 || c.enhance != 0) fail("보조 맞바꾸기: 둘 다 끼워져 있으니 강화 이전 없음");
        }
    }

    // ── 칸 열림 셋 중 하나 — 셋 다 다른 보조 · 낀 종류 없음 · 고르면 빈 칸에 · 다 차면 다시 안 열림
    static void Choices(Action<string> fail)
    {
        int bad = 0;
        for (int seed = 0; seed < 210; seed++)
        {
            int rank = seed % 3 == 0 ? 1 : seed % 3 == 1 ? 2 : 5;
            var s = Open(9000 + seed, rank);
            var used = new HashSet<int>();
            for (int slot = 1; slot < s.WeaponMax; slot++)
            {
                int k = (seed * 3 + slot * 2) % 7; while (used.Contains(SweepSim.GearSubFirst + k)) k = (k + 1) % 7;
                var g = Give(s, SweepSim.GearSubFirst + k, 1); s.GearEquip(g.id, slot); used.Add(g.kind);
            }
            if (!s.GearOpenChoice()) { fail($"셋 중 하나: 안 열림 (순위 {rank})"); continue; }
            var ch = s.S.gearChoices;
            if (ch.Count != 3 || ch.Select(c => c.kind).Distinct().Count() != 3 || ch.Any(c => c.kind < SweepSim.GearSubFirst || c.kind >= SweepSim.GearPartFirst || used.Contains(c.kind) || c.rarity != 1)) { bad++; if (bad <= 3) fail($"셋 중 하나: 씨앗 {seed} 후보 {string.Join(",", ch.Select(c => c.kind))} 낀 것 {string.Join(",", used)}"); }
            int pick = ch[seed % 3].id;
            if (!s.GearChoose(pick) || s.S.gearChoices.Count != 0 || s.GearAt(s.WeaponMax)?.id != pick) fail($"셋 중 하나: 고른 것이 빈 칸 {s.WeaponMax} 에");
            var kinds = Enumerable.Range(1, 3).Select(x => s.GearAt(x)?.kind ?? -1).Where(x => x >= 0).ToList();
            if (kinds.Distinct().Count() != kinds.Count) fail("셋 중 하나: 고른 뒤 같은 보조 겹침");
            if (s.GearOpenChoice() || s.S.gearChoices.Count != 0) fail("셋 중 하나: 칸이 다 찼는데 또 열림");
        }
    }

    // ── 난수 — 같은 씨앗 같은 뽑기 · 저장해도 이어짐 · 뽑기를 더 해도 전투는 그대로
    static string DrawLog(SweepSim s)
    {
        var all = new List<GearItem>();
        for (int n = 0; n < 27; n++) { var got = s.GearDraw(); if (got == null) return "뽑기 실패"; all.Add(got); }
        return JsonSerializer.Serialize(all, Json) + $"|{s.S.gearNoRare},{s.S.gearNoHero},{s.S.gearNoLegend},{s.S.gearDraws}";
    }
    static void Randomness(Action<string> fail)
    {
        string a = DrawLog(Open(41, 2, 1e7)), b = DrawLog(Open(41, 2, 1e7));
        if (a == "뽑기 실패" || a != b) fail("난수: 같은 씨앗인데 뽑기 결과가 다름");
        int differ = 0; for (int seed = 42; seed < 46; seed++) if (DrawLog(Open(seed, 2, 1e7)) != a) differ++;
        if (differ == 0) fail("난수: 씨앗이 달라도 뽑기 결과가 같음");

        var x = Open(43, 2, 1e7); for (int i = 0; i < 10; i++) x.GearDraw(); string cont = DrawLog(x);
        var y = Open(43, 2, 1e7); for (int i = 0; i < 10; i++) y.GearDraw();
        var z = new SweepSim(JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(y.S, Json), Json), y.M, 777);
        if (DrawLog(z) != cont) fail("난수: 저장 · 불러오기 뒤 뽑기가 이어지지 않음 (생성자 씨앗과 무관해야)");

        var A = Open(77, 2, 5000); var B = Open(77, 2, 5000);
        for (int i = 0; i < 4; i++) if (A.GearDraw() == null) { fail("난수 분리: 준비"); return; }
        var spare = A.S.gear.Where(g => !Equipped(A, g)).ToList();
        A.S.cash = 1e6; A.S.gearMat = 99; if (spare.Count > 0) A.GearEnhance(spare[0].id);
        A.S.cash = B.S.cash = 5000;
        for (int run = 1; run <= 2; run++)
        {
            RunToEnd(A); RunToEnd(B);
            string ra = $"{A.R.Earned:R}/{A.R.broke}/{A.R.dmgDone:R}/{A.R.t:R}/{A.R.chainBest}/{A.S.cash:R}/{A.S.planets}", rb = $"{B.R.Earned:R}/{B.R.broke}/{B.R.dmgDone:R}/{B.R.t:R}/{B.R.chainBest}/{B.S.cash:R}/{B.S.planets}";
            if (ra != rb) fail($"난수 분리: 뽑기 · 강화를 더 한 회사의 {run}판 전투가 다름 {ra} ≠ {rb}");
        }
    }
}
