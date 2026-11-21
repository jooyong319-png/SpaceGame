using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using SalvageRun.Orbit.Sim;

// 🧪 11-21 리팩토링 5단계 — 저장 왕복 시험
//    장비 · 할부 상태 저장 → 불러오기 → 모든 필드 같음 · 두 번 불러와도 중복 없음 · 가짜 극단 옛 저장(돈 0 · 보조 7종 다 삼 · 부품 다 낌) 변환
static class SaveRoundChecks
{
    static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };
    static readonly string[] BillFields = { "bill", "billAmount", "billDue", "overdue", "overRuns", "loanN", "debt", "loanLog", "cash", "billV", "creditPending", "parts" };
    static readonly FieldInfo[] Fields = typeof(SweepState).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => f.Name.StartsWith("gear") || BillFields.Contains(f.Name)).ToArray();

    static string Field(SweepState s, FieldInfo f) => JsonSerializer.Serialize(f.GetValue(s), f.FieldType, Json);
    /// <summary>장비 · 할부 필드 중 다른 것 이름 (같으면 null)</summary>
    static string Diff(SweepState a, SweepState b)
    {
        var bad = Fields.Where(f => Field(a, f) != Field(b, f)).Select(f => f.Name).ToList();
        return bad.Count == 0 ? null : string.Join(",", bad);
    }
    static SweepState Clone(SweepState s) => JsonSerializer.Deserialize<SweepState>(JsonSerializer.Serialize(s, Json), Json);
    static SweepSim Reload(SweepSim sim, int seed) => new SweepSim(Clone(sim.S), JsonSerializer.Deserialize<SweepMeta>(JsonSerializer.Serialize(sim.M, Json), Json), seed);
    static List<int> AllIds(SweepState s) => s.gear.Concat(s.gearInbox).Concat(s.gearChoices).Concat(s.gearDrops).Select(g => g.id).ToList();

    public static void Run(Action<string> fail)
    {
        RichRoundTrip(fail, false); RichRoundTrip(fail, true);
        foreach (int rank in new[] { 0, 1, 5, 14 }) ExtremeOld(fail, rank, false);
        ExtremeOld(fail, 14, true);
        KeepDue(fail); ScratchPending(fail);
    }

    // 🎟 11-21 사고 안 긁은 복권 — 저장에 남고 켤 때 받음
    static void ScratchPending(Action<string> fail)
    {
        var sim = new SweepSim(null, null, 931); sim.S.cash = 1e6;
        if (sim.S.scratchPend != -2) fail("복권 대기: 새 회사 기본값 " + sim.S.scratchPend);
        if (sim.ScratchBuy(out int win, true) == null || sim.S.scratchPend != win) fail("복권 대기: 산 표 등수 저장 " + sim.S.scratchPend + " / " + win);
        sim.S.scratchPend = -2; var none = Reload(sim, 931);
        sim.S.scratchPend = 3; var got = Reload(sim, 931);
        if (got.S.scratchPend != -2 || none.S.scratchPend != -2) fail("복권 대기: 켜면 비워짐");
        if (Math.Abs(got.S.cash - none.S.cash - none.ScratchMoney(3)) > 1e-6) fail($"복권 대기: 켤 때 상금 {got.S.cash - none.S.cash} / {none.ScratchMoney(3)}");
        sim.ScratchClaim(); if (sim.S.scratchPend != -2) fail("복권 대기: 긁으면 비워짐");
    }

    // ── 11-21 이미 저장된 회사의 진행 중 기한은 그대로 (둘째 회사 · 기한 5 · 3 · 1 · 연체) — 새 회사 만들 때만 Bills[0].due
    static void KeepDue(Action<string> fail)
    {
        foreach (int due in new[] { 5, 3, 1, 0 })
        {
            var s = new SweepSim(null, null, 980 + due); s.M.company = 2; s.S.billDue = due; s.S.overdue = due == 0;
            var b = Reload(s, 990);
            if (b.S.billDue != due || b.S.overdue != (due == 0) || b.S.bill != 0) fail($"둘째 회사 저장 기한 {due} → {b.S.billDue} · 연체 {b.S.overdue}");
        }
    }

    // ── 장비 · 할부를 다 채운 저장
    static void RichRoundTrip(Action<string> fail, bool overdue)
    {
        string tag = overdue ? "저장 왕복(연체)" : "저장 왕복";
        var s = GearEdgeChecks.Open(960, 5, 1e7);
        var main = GearEdgeChecks.Give(s, 5, 2, 6); main.enhance = 10; s.GearBreakthrough(main.id); main.enhance = 4; s.GearEquip(main.id, 0, false);
        int[] subs = { 6, 9, 12 }; for (int i = 0; i < 3; i++) { var g = GearEdgeChecks.Give(s, subs[i], i + 1, 4 + i); g.enhance = 3 * i; s.GearEquip(g.id, i + 1, false); }
        for (int p = 0; p < 5; p++) { var g = GearEdgeChecks.Give(s, SweepSim.GearPartFirst + p, p % 4, 2 + p); g.enhance = p; s.GearEquip(g.id, p + 4, false); }
        s.GearDraw(10);
        var locked = GearEdgeChecks.Give(s, 8, 2, 7); s.GearLock(locked.id, true); locked.isNew = false;
        GearEdgeChecks.Give(s, 15, 3, 15).isNew = true;
        s.S.gearInbox.Add(s.GearCreate(16, 1, 3)); s.S.gearInbox.Add(s.GearCreate(1, 0, 2));
        for (int i = 0; i < 3; i++) s.S.gearChoices.Add(s.GearCreate(7 + i, 1));
        s.S.gearDrops.Add(s.GearCreate(14, 2, 9));
        s.S.gearFusionFails = new[] { 2, 1, 3 }; s.S.gearNoRare = 4; s.S.gearNoHero = 17; s.S.gearNoLegend = 63; s.S.gearDropMiss = 5; s.S.gearMerchantUsed = true; s.S.gearChoiceAt = 2;
        var reforge = s.S.gear.First(g => g.lines.Count >= 2 && Array.IndexOf(s.S.gearEquipped, g.id) < 0);
        if (s.GearReforgePreview(reforge.id, 1) == null) fail(tag + ": 재련 준비");
        s.S.bill = 3; s.S.billAmount = -1; s.PayPart(Math.Floor(s.BillFull * .37)); s.S.billDue = overdue ? 0 : 7; s.S.overdue = overdue; s.S.overRuns = overdue ? 2 : 0;
        s.TakeLoan(12345); s.TakeLoan(678); s.S.creditPending = 41.5; s.S.cash = 123456.789;

        var b = Reload(s, 999);
        string d = Diff(s.S, b.S);
        if (d != null) fail($"{tag}: 불러온 뒤 다른 필드 {d}");
        if (b.BillLeft != s.BillLeft || b.BillPaid != s.BillPaid || b.LoansLeft != s.LoansLeft || b.DebtLeft != s.DebtLeft || b.BillRunsLeft != s.BillRunsLeft || b.CanBankrupt != s.CanBankrupt) fail(tag + ": 할부 계산 값");
        if (b.GearMain?.id != main.id || Math.Abs(b.GearBase(b.GearMain) - s.GearBase(main)) > 1e-12 || b.GearStoredCount != s.GearStoredCount || b.GearNewCount != s.GearNewCount || b.WeaponMax != s.WeaponMax) fail(tag + ": 장비 계산 값");
        if (string.Join(",", b.GearInventorySorted().Select(g => g.id)) != string.Join(",", s.GearInventorySorted().Select(g => g.id))) fail(tag + ": 보관함 정렬 순서");
        for (int slot = 0; slot < 9; slot++) if (b.GearAt(slot)?.id != s.GearAt(slot)?.id || Math.Abs(b.GearScore(b.GearAt(slot)) - s.GearScore(s.GearAt(slot))) > 1e-12) fail($"{tag}: 칸 {slot}");
        if (Math.Abs(b.Part("dmg") - s.Part("dmg")) > 1e-12 || Math.Abs(b.GearMainPower - s.GearMainPower) > 1e-12) fail(tag + ": 부품 · 주포 위력");

        var c = Reload(b, 555);
        if ((d = Diff(b.S, c.S)) != null) fail($"{tag}: 두 번째 불러오기 다른 필드 {d}");
        if (JsonSerializer.Serialize(b.S, Json) != JsonSerializer.Serialize(c.S, Json)) fail(tag + ": 두 번째 불러오기에서 저장 글 전체가 바뀜");
        var ids = AllIds(c.S);
        if (ids.Distinct().Count() != ids.Count || ids.Max() >= c.S.gearNextId) fail(tag + ": 고유 번호 겹침 · 다음 번호");
        var fresh = c.GearCreate(13, 0);
        if (ids.Contains(fresh.id)) fail(tag + ": 불러온 뒤 새 장비 번호가 겹침");
        if (!c.GearReforgeResolve(false) || c.GearById(reforge.id).lines[1].value != reforge.lines[1].value) fail(tag + ": 불러온 뒤 재련 옛 값");
    }

    // ── 가짜 극단 옛 저장 (gearV 0) — 돈 0 · 보조 7종(+분열탄) 다 삼 · 전용 칸 끝까지 · 레이저 각성 · 부품 다섯 다 낌
    static SweepState Extreme(int rank, bool oldBills)
    {
        var st = new SweepState(); st.cash = 0; st.planets = GearKit.Planets(rank); st.gearV = 0;
        void Max(string id) { int i = SweepSim.NodeAt(id); if (i >= 0) st.lv[i] = SweepSim.Nodes[i].max; }
        foreach (var node in SweepSim.WeaponNode) if (node != null) foreach (var suf in new[] { "", "_u", "_a", "_e", "_x", "_p", "_q" }) Max(node + suf);
        Max("f_laser"); foreach (var suf in new[] { "_a", "_b", "_c", "_x" }) Max("fl" + suf);
        for (int slot = 0; slot < 5; slot++)
        {
            int best = -1;
            for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].slot == slot && !Parts.Retired(i) && (best < 0 || Parts.Defs[i].rar > Parts.Defs[best].rar)) best = i;
            st.parts[slot] = best;
        }
        if (oldBills) { st.billV = 0; st.bill = SweepSim.OldBillCount - 1; st.billAmount = -1; }
        return st;
    }
    static void ExtremeOld(Action<string> fail, int rank, bool oldBills)
    {
        string tag = $"극단 옛 저장 순위 {rank}{(oldBills ? " · 옛 청구서 14장" : "")}";
        var st = Extreme(rank, oldBills); var before = Clone(st);
        SweepSim sim;
        try { sim = new SweepSim(st, null, 515); } catch (Exception e) { fail($"{tag}: 예외 {e.GetType().Name} {e.Message}"); return; }
        var failures = new List<string>();
        RealSaveChecks.CheckGear(before, sim, failures);
        foreach (var f in failures) fail($"{tag}: {f}");
        if (sim.S.gearV != 1 || sim.GearMain == null || sim.GearMain.kind != 5 || sim.GearMain.rarity != 3) fail(tag + ": 레이저 전설 주포");
        var subs = sim.S.gear.Concat(sim.S.gearInbox).Where(g => g.kind >= SweepSim.GearSubFirst && g.kind < SweepSim.GearPartFirst).Select(g => g.kind).ToList();
        if (subs.Count != 7 || subs.Distinct().Count() != 7) fail($"{tag}: 보조 7종 하나씩 (있음 {subs.Count})");
        var eq = Enumerable.Range(1, 3).Select(x => sim.GearAt(x)?.kind ?? -1).Where(x => x >= 0).ToList();
        if (eq.Count != Math.Min(7, sim.WeaponMax) || eq.Distinct().Count() != eq.Count) fail($"{tag}: 낀 보조 {eq.Count} (칸 {sim.WeaponMax})");
        for (int p = 0; p < 5; p++) if (sim.GearAt(p + 4)?.template != before.parts[p] || sim.S.parts[p] != before.parts[p]) fail($"{tag}: 부품 칸 {p}");
        double refund = sim.S.cash - before.cash;
        if (!(sim.S.cash >= 0) || double.IsInfinity(sim.S.cash) || refund > Math.Max(0, sim.BillFull) + 1e-6) fail($"{tag}: 환급 {refund} (상한 {sim.BillFull})");
        for (int i = 0; i < SweepSim.NodeCount; i++) if (SweepSim.GearMovedNode(SweepSim.Nodes[i].id) && sim.S.lv[i] != 0) { fail($"{tag}: 옮긴 칸 {SweepSim.Nodes[i].id} 레벨 남음"); break; }
        var ids = AllIds(sim.S);
        if (ids.Distinct().Count() != ids.Count || ids.Max() >= sim.S.gearNextId) fail(tag + ": 고유 번호");
        if (oldBills && (sim.S.billV != 1 || sim.S.bill < 0 || sim.S.bill > SweepSim.Bills.Length)) fail($"{tag}: 할부 변환 {sim.S.bill}");

        var again = Reload(sim, 516); var third = Reload(again, 517);
        string d = Diff(sim.S, again.S) ?? Diff(again.S, third.S);
        if (d != null) fail($"{tag}: 다시 불러오기에서 바뀐 필드 {d}");
        if (again.S.cash != sim.S.cash || third.S.cash != sim.S.cash || third.S.gear.Count != sim.S.gear.Count || third.M.news.Count(n => n.head.StartsWith("장비 변환 환급")) > 1) fail(tag + ": 다시 불러오기 중복 지급");
    }
}
