using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using SalvageRun.Orbit.Sim;

// 🧪 11-21 리팩토링 5단계 — 장비 경계 시험 (GearChecks 에 없는 것만 · 게임 코드는 안 건드림)
//    보관함 가득 · 강화 → 돌파 위력 · 강화 이전 조건 · 합성 누적/확정 · 분해 돈 고리 · 재련 · 잠금 · 주포 칸 · 같은 보조 · 셋 중 하나 · 난수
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
        Storage(fail); Breakthrough(fail); Carry(fail); Fusion(fail); Scrap(fail); Reforge(fail);
        Locked(fail); MainSlot(fail); SubDup(fail); SubMove(fail); Choices(fail); Randomness(fail);
    }

    // ── 보관함 100 · 대기함 · 포기
    static void Storage(Action<string> fail)
    {
        var s = Open(801, 2);
        var part = Give(s, 13, 0); var spare = Give(s, 13, 1);
        if (!s.GearEquip(part.id, 4)) fail("가득: 부품 장착 준비");
        while (s.GearStoredCount < SweepSim.GearCapacity - 1) Give(s, 14, 0);
        var last = Give(s, 14, 0);
        if (s.GearStoredCount != SweepSim.GearCapacity || s.S.gearInbox.Count != 0 || !s.S.gear.Contains(last)) fail("가득: 100번째는 보관함");
        var over = Give(s, 15, 0);
        if (s.GearStoredCount != SweepSim.GearCapacity || s.S.gearInbox.Count != 1 || s.S.gear.Contains(over)) fail("가득: 101번째는 대기함");
        var drawn = s.GearDraw(1);
        if (drawn == null || s.S.gearInbox.Count != 2 || s.GearStoredCount != SweepSim.GearCapacity) fail("가득: 상자 장비도 대기함");
        if (s.GearClaimInbox(over.id) || s.S.gearInbox.Count != 2) fail("가득: 대기함 꺼내기 막힘");
        if (s.GearUnequip(4) || s.GearAt(4)?.id != part.id) fail("가득: 장착 해제 막힘 (101칸 금지)");
        if (!s.GearEquip(spare.id, 4) || s.GearAt(4) != spare || s.GearStoredCount != SweepSim.GearCapacity || !s.S.gear.Contains(part)) fail("가득: 같은 칸 맞바꾸기는 됨 (칸 수 그대로)");
        double cash0 = s.S.cash, got = s.GearSalvage(last.id);
        if (got <= 0 || s.GearStoredCount != SweepSim.GearCapacity - 1 || Math.Abs(s.S.cash - (cash0 + got)) > 1e-9) fail("가득: 분해로 한 칸 빔");
        if (!s.GearClaimInbox(over.id) || s.GearStoredCount != SweepSim.GearCapacity || s.S.gearInbox.Count != 1 || s.GearById(over.id) != over) fail("가득: 빈 칸에 대기함 꺼내기");
        cash0 = s.S.cash; int waitId = s.S.gearInbox[0].id;
        if (!s.GearDiscardInbox(waitId) || s.S.gearInbox.Count != 0 || s.S.cash != cash0 || s.GearById(waitId) != null) fail("가득: 포기는 돈 없이 사라짐");
        if (s.GearDiscardInbox(waitId) || s.GearClaimInbox(waitId) || s.GearDiscardInbox(-1)) fail("가득: 없는 대기함 번호");
        var three = s.S.gear.Where(g => g.kind == 14 && g.rarity == 0 && !g.locked && !Equipped(s, g)).Take(3).Select(g => g.id).ToArray();
        if (s.GearFuse(three) == null || s.GearStoredCount != SweepSim.GearCapacity - 2 || s.S.gearInbox.Count != 0) fail("가득: 합성 3 → 1 (대기함 안 감)");
        var ids = s.S.gear.Concat(s.S.gearInbox).Select(g => g.id).ToList();
        if (ids.Distinct().Count() != ids.Count || ids.Max() >= s.S.gearNextId) fail("가득: 고유 번호 겹침");
    }

    // ── 강화 +10 → 돌파 → 위력이 안 떨어짐 (일반 → 희귀 → 영웅 → 전설 · 주포 · 보조 · 부품)
    static void Breakthrough(Action<string> fail)
    {
        foreach (int kind in new[] { 0, 3, 5, 6, 12, 13, 17 })
        {
            string nm = SweepSim.GearNames[kind];
            var s = Open(810 + kind, 2, 1e9);
            var g = Give(s, kind, 0, 5);
            double prev = s.GearBase(g);
            for (int r = 0; r < 3; r++)
            {
                var keep = JsonSerializer.Serialize(g.lines, Json);
                int tries = 0;
                while (g.enhance < 10 && tries++ < 500)
                {
                    int e0 = g.enhance; double c0 = s.S.cash, price = s.GearEnhancePrice(g);
                    var ok = s.GearEnhance(g.id);
                    if (ok == null) { fail($"돌파 {nm}: 돈 있는데 강화 못 함 +{e0}"); break; }
                    if (Math.Abs(c0 - price - s.S.cash) > 1e-6) fail($"돌파 {nm}: 강화 비용 +{e0}");
                    if (ok.Value ? g.enhance != e0 + 1 : g.enhance != e0) fail($"돌파 {nm}: 강화 결과 +{e0} → +{g.enhance}");
                    if (e0 == 0 && !ok.Value) fail($"돌파 {nm}: +0 → +1 은 100%");
                    double b = s.GearBase(g); if (b + 1e-12 < prev) fail($"돌파 {nm}: 강화로 위력 떨어짐"); prev = b;
                }
                if (g.enhance != 10) { fail($"돌파 {nm}: +10 못 감"); break; }
                if (JsonSerializer.Serialize(g.lines, Json) != keep) fail($"돌파 {nm}: 강화가 효과 줄 값을 바꿈");
                if (s.GearEnhance(g.id) != null || s.GearEnhancePrice(g) != 0) fail($"돌파 {nm}: +10 에서 또 강화");
                double before = s.GearBase(g), score = s.GearScore(g); int lines = g.lines.Count;
                if (!s.GearBreakthrough(g.id)) { fail($"돌파 {nm}: 등급 {r} 돌파 실패"); break; }
                if (g.rarity != r + 1 || g.enhance != 0 || g.lines.Count != lines + 1) fail($"돌파 {nm}: 등급 {r} → {g.rarity} · 강화 {g.enhance} · 줄 {lines} → {g.lines.Count}");
                if (Math.Abs(s.GearBase(g) - before) > before * 1e-9) fail($"돌파 {nm}: 위력 {before:0.###} → {s.GearBase(g):0.###}");
                if (s.GearScore(g) + 1e-9 < score) fail($"돌파 {nm}: 점수 떨어짐");
                if (g.lines.Select(l => l.key).Distinct().Count() != g.lines.Count) fail($"돌파 {nm}: 같은 효과 줄 중복");
                prev = s.GearBase(g);
            }
            if (s.GearBreakthrough(g.id) || g.rarity != 3 || s.GearBreakPrice(g) != 0) fail($"돌파 {nm}: 전설에서 또 돌파");
            var h = Give(s, kind, 1, 5); h.enhance = 9;
            if (s.GearBreakthrough(h.id) || h.rarity != 1 || s.GearBreakPrice(h) != 0) fail($"돌파 {nm}: +9 에서 돌파");
            h.enhance = 10; s.S.cash = s.GearBreakPrice(h) - 1;
            if (s.GearBreakthrough(h.id) || h.rarity != 1 || h.enhance != 10) fail($"돌파 {nm}: 돈 모자라도 돌파");
        }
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

    // ── 합성 — 실패 누적마다 +10%p · 확정 · 성공 때 초기화 · 거절이면 아무것도 안 바뀜
    static void Fusion(Action<string> fail)
    {
        var s = Open(830, 2);
        double[] baseC = { 0, 0, 0, .4, .7, 1 };
        for (int r = 0; r < 3; r++)
        {
            double prev = -1;
            for (int f = 0; f <= 12; f++)
            {
                s.S.gearFusionFails[r] = f;
                for (int n = 3; n <= 5; n++)
                {
                    double want = Math.Min(1, baseC[n] * SweepSim.GearFuseK[r] + .1 * f);
                    if (Math.Abs(s.GearFusionChance(r, n) - want) > 1e-12) fail($"합성 확률 등급 {r} {n}개 누적 {f}: {s.GearFusionChance(r, n)} (기대 {want})");
                }
                double c3 = s.GearFusionChance(r, 3);
                if (c3 + 1e-12 < prev) fail($"합성 확률 등급 {r}: 누적이 늘었는데 내려감");
                prev = c3;
            }
            if (prev != 1) fail($"합성 등급 {r}: 실패가 쌓여도 확정(100%)에 안 닿음");
            s.S.gearFusionFails[r] = 0;
        }
        if (s.GearFusionChance(3, 5) != 0 || s.GearFusionChance(0, 2) != 0 || s.GearFusionChance(0, 6) != 0) fail("합성 확률: 전설 · 2개 · 6개는 0");

        int succ = 0, miss = 0;
        for (int t = 0; t < 40; t++)
        {
            var ids = Enumerable.Range(0, 3).Select(_ => Give(s, 13, 0).id).ToArray();
            int before = s.S.gearFusionFails[0], count0 = s.S.gear.Count; double chance = s.GearFusionChance(0, 3);
            var res = s.GearFuse(ids);
            if (res == null) { fail("합성: 일반 3개 거절됨"); break; }
            if (s.S.gear.Count != count0 - 2 || ids.Any(id => s.GearById(id) != null)) fail("합성: 재료 3개 소모 · 결과 1개");
            if (res.rarity == 1) { succ++; if (s.S.gearFusionFails[0] != 0) fail("합성: 성공 뒤 누적 초기화"); }
            else if (res.rarity == 0) { miss++; if (s.S.gearFusionFails[0] != before + 1) fail("합성: 실패면 누적 +1"); if (chance >= 1) fail("합성: 확정인데 실패"); }
            else fail("합성: 결과 등급 " + res.rarity);
            if (res.kind != 13) fail("합성: 같은 칸 재료 → 같은 칸 결과");
        }
        if (succ == 0 || miss == 0) fail($"합성 40번: 성공 {succ} · 실패 {miss} (둘 다 나와야)");

        s.S.gearFusionFails[2] = 7;
        var heroes = Enumerable.Range(0, 5).Select(i => Give(s, 6 + i, 2).id).ToArray();
        var legend = s.GearFuse(heroes);
        if (legend == null || legend.rarity != 3 || legend.kind < SweepSim.GearSubFirst || legend.kind >= SweepSim.GearPartFirst || s.S.gearFusionFails[2] != 0 || legend.lines.Count != 3) fail("합성: 영웅 5개 누적 7 = 확정 전설 보조");
        s.S.gearFusionFails[0] = 6;
        var mains = Enumerable.Range(0, 3).Select(i => Give(s, i, 0).id).ToArray();
        var mainRes = s.GearFuse(mains);
        if (mainRes == null || mainRes.rarity != 1 || mainRes.kind >= SweepSim.GearMainCount) fail("합성: 일반 주포 3개 누적 6 = 확정 희귀 주포");

        void Refuse(string why, params int[] ids)
        {
            int count = s.S.gear.Count; string fails = string.Join(",", s.S.gearFusionFails); double cash = s.S.cash;
            if (s.GearFuse(ids) != null || s.S.gear.Count != count || string.Join(",", s.S.gearFusionFails) != fails || s.S.cash != cash) fail("합성 거절: " + why);
        }
        var c1 = Give(s, 14, 0); var c2 = Give(s, 14, 0); var c3b = Give(s, 14, 0); var r1 = Give(s, 14, 1);
        var l1 = Give(s, 14, 3); var l2 = Give(s, 14, 3); var l3 = Give(s, 14, 3);
        Refuse("등급 섞임", c1.id, c2.id, r1.id);
        Refuse("전설 재료", l1.id, l2.id, l3.id);
        Refuse("같은 번호 두 번", c1.id, c1.id, c2.id);
        Refuse("두 개", c1.id, c2.id);
        Refuse("여섯 개", Enumerable.Range(0, 6).Select(_ => Give(s, 14, 0).id).ToArray());
        Refuse("없는 번호", c1.id, c2.id, 987654);
        var inbox = s.GearCreate(14, 0); s.S.gearInbox.Add(inbox);
        Refuse("대기함 장비", c1.id, c2.id, inbox.id);
        Refuse("빈 목록");
    }

    // ── 분해 돈 < 뽑기 값 (모든 등급 · 레벨 · 판 벌이) — 돈 고리 금지
    static void Scrap(Action<string> fail)
    {
        foreach (double avg in new[] { 0, 120, 3.3e4, 7.7e9, 4e15 })
        {
            var s = Open(840, 14, 0); s.S.runAvg = avg;
            double cheapest = new[] { s.GearBoxPrice(1), s.GearBoxPrice(1, true), s.GearBoxPrice(5) / 5, s.GearBoxPrice(10) / 10 }.Min();
            for (int r = 0; r <= 3; r++)
                for (int level = 1; level <= 15; level++)
                {
                    var g = s.GearCreate(SweepSim.GearPartFirst + (level % 5), r, level);
                    double v = s.GearScrapValue(g);
                    if (g.level != level || !(v > 0) || v >= cheapest) fail($"분해 돈 고리: 등급 {r} 레벨 {level} 벌이 {avg:0.##e+0} 분해 {v:0.##} ≥ 뽑기 한 장 {cheapest:0.##}");
                }
        }
        var t = Open(841, 14, 1e7);
        double paid = 0, back = 0;
        for (int i = 0; i < 6; i++)
        {
            double price = t.GearBoxPrice(i % 2 == 0 ? 10 : 1); var got = t.GearDraw(i % 2 == 0 ? 10 : 1);
            if (got == null) { fail("분해 돈 고리: 상자 준비"); return; }
            paid += price;
            double want = got.Sum(g => t.GearScrapValue(g)), money = t.GearSalvage(got.Select(g => g.id).ToArray());
            if (Math.Abs(money - want) > 1e-6 * Math.Max(1, want)) fail("분해: 받은 돈 = 분해 값 합");
            back += money;
        }
        if (back >= paid) fail($"분해 돈 고리: 상자 {paid:0} 사서 분해 {back:0}");
    }

    // ── 재련 — 돈 · 기다리는 동안 막힘 · 저장 · 옛 값 / 새 값
    static void Reforge(Action<string> fail)
    {
        var s = Open(850, 2);
        var g = Give(s, 7, 2, 3);
        var mats = Enumerable.Range(0, 3).Select(_ => Give(s, 14, 0).id).ToArray();
        double price = s.GearReforgePrice(g), c0 = s.S.cash;
        if (s.GearReforgePreview(g.id, 5) != null || s.GearReforgePreview(g.id, -1) != null || s.GearReforgePreview(987654, 0) != null || s.S.cash != c0 || s.S.gearReforgeId != 0) fail("재련: 없는 줄 · 없는 장비 거절 (돈 그대로)");
        if (s.GearReforgeResolve(true)) fail("재련: 기다리는 게 없는데 확정");
        string key = g.lines[1].key; double old = g.lines[1].value, other = g.lines[0].value;
        var p = s.GearReforgePreview(g.id, 1);
        if (p == null || p.key != key || Math.Abs(c0 - price - s.S.cash) > 1e-6 || s.S.gearReforgeId != g.id || s.S.gearReforgeLine != 1) fail("재련: 미리보기 값 · 돈");
        if (p == null) return;
        if (g.lines[1].value != old) fail("재련: 미리보기만으로 값 바뀜");
        double c1 = s.S.cash;
        if (s.GearReforgePreview(g.id, 0) != null || s.S.cash != c1) fail("재련: 기다리는 중 또 재련");
        if (s.GearFuse(mats) != null || s.GearSalvage(mats[0]) != 0 || s.S.gear.Count(x => mats.Contains(x.id)) != 3) fail("재련: 기다리는 중 합성 · 분해 막힘");
        var b = new SweepSim(JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(s.S, Json), Json), s.M, 850);
        if (b.S.gearReforgeId != g.id || b.S.gearReforgeValue != p.value || b.S.gearReforgeLine != 1) fail("재련: 저장 · 불러오기 뒤에도 기다림");
        if (!b.GearReforgeResolve(false) || b.GearById(g.id).lines[1].value != old || b.S.gearReforgeId != 0) fail("재련: 불러온 뒤 옛 값 고르기");
        if (!s.GearReforgeResolve(true) || g.lines[1].value != p.value || g.lines[0].value != other || g.lines[1].key != key) fail("재련: 새 값 고르기 (다른 줄 그대로)");
        if (s.GearReforgeResolve(true)) fail("재련: 끝난 뒤 또 확정");
        for (int i = 0; i < 30; i++)
        {
            double was = g.lines[0].value; var q = s.GearReforgePreview(g.id, 0);
            if (q == null || q.key != g.lines[0].key) { fail("재련 반복: 미리보기"); break; }
            s.GearReforgeResolve(i % 2 == 0);
            if (g.lines.Count != 2 || g.lines.Select(l => l.key).Distinct().Count() != 2) fail("재련 반복: 줄 수 · 중복");
            if (i % 2 == 1 && g.lines[0].value != was) fail("재련 반복: 옛 값 유지");
            if (i % 2 == 0 && g.lines[0].value != q.value) fail("재련 반복: 새 값");
        }
        if (s.GearFuse(mats) == null) fail("재련 끝나면 합성 됨");
    }

    // ── 잠금 · 장착 장비는 분해 · 합성 재료 불가
    static void Locked(Action<string> fail)
    {
        var s = Open(860, 2);
        var a = Give(s, 14, 0); var b = Give(s, 14, 0); var c = Give(s, 14, 0); var d = Give(s, 14, 0);
        s.GearLock(a.id, true);
        int count = s.S.gear.Count; double cash = s.S.cash;
        if (s.GearSalvage(a.id) != 0 || s.GearSalvage(b.id, a.id) != 0 || s.S.gear.Count != count || s.S.cash != cash || s.GearById(b.id) == null) fail("잠금: 분해 (함께 고른 것도 그대로)");
        if (s.GearFuse(a.id, b.id, c.id) != null || s.S.gear.Count != count) fail("잠금: 합성 재료");
        if (!s.GearEquip(a.id, 5) || s.GearAt(5) != a) fail("잠금: 장착은 됨");
        s.GearLock(a.id, false);
        if (s.GearSalvage(a.id) != 0 || s.GearFuse(a.id, b.id, c.id) != null || s.GearAt(5) != a) fail("장착: 분해 · 합성 재료");
        var main = s.GearMain;
        if (s.GearSalvage(main.id) != 0 || s.GearMain != main) fail("장착 주포 분해");
        s.GearUnequip(5);
        if (s.GearSalvage(a.id) <= 0 || s.GearById(a.id) != null) fail("잠금 풀고 장착 빼면 분해 됨");
        if (s.GearFuse(b.id, c.id, d.id) == null) fail("잠금 아닌 재료 합성 됨");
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
        foreach (int n in new[] { 10, 5, 1, 1, 10 }) { var got = s.GearDraw(n); if (got == null) return "뽑기 실패"; all.AddRange(got); }
        return JsonSerializer.Serialize(all, Json) + $"|{s.S.gearNoRare},{s.S.gearNoHero},{s.S.gearNoLegend},{s.S.gearDraws}";
    }
    static void Randomness(Action<string> fail)
    {
        string a = DrawLog(Open(41, 2, 1e7)), b = DrawLog(Open(41, 2, 1e7));
        if (a == "뽑기 실패" || a != b) fail("난수: 같은 씨앗인데 뽑기 결과가 다름");
        int differ = 0; for (int seed = 42; seed < 46; seed++) if (DrawLog(Open(seed, 2, 1e7)) != a) differ++;
        if (differ == 0) fail("난수: 씨앗이 달라도 뽑기 결과가 같음");

        var x = Open(43, 2, 1e7); x.GearDraw(10); string cont = DrawLog(x);
        var y = Open(43, 2, 1e7); y.GearDraw(10);
        var z = new SweepSim(JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(y.S, Json), Json), y.M, 777);
        if (DrawLog(z) != cont) fail("난수: 저장 · 불러오기 뒤 뽑기가 이어지지 않음 (생성자 씨앗과 무관해야)");

        var A = Open(77, 2, 5000); var B = Open(77, 2, 5000);
        if (A.GearDraw(10) == null || A.GearDraw(1) == null) { fail("난수 분리: 준비"); return; }
        var spare = A.S.gear.Where(g => !Equipped(A, g)).ToList();
        A.S.cash = 1e6; if (spare.Count > 0) A.GearEnhance(spare[0].id);
        A.S.cash = B.S.cash = 5000;
        for (int run = 1; run <= 2; run++)
        {
            RunToEnd(A); RunToEnd(B);
            string ra = $"{A.R.Earned:R}/{A.R.broke}/{A.R.dmgDone:R}/{A.R.t:R}/{A.R.chainBest}/{A.S.cash:R}/{A.S.planets}", rb = $"{B.R.Earned:R}/{B.R.broke}/{B.R.dmgDone:R}/{B.R.t:R}/{B.R.chainBest}/{B.S.cash:R}/{B.S.planets}";
            if (ra != rb) fail($"난수 분리: 뽑기 · 강화를 더 한 회사의 {run}판 전투가 다름 {ra} ≠ {rb}");
        }
    }
}
