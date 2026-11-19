using System;
using System.Collections.Generic;
using System.Text.Json;
using SalvageRun.Orbit.Sim;

static class GearChecks
{
    public static void Run(Action<string> fail)
    {
        var a = new SweepSim(null, null, 714);
        if (a.GearMain == null || a.GearMain.kind >= 6 || a.S.gearV != 1) fail("새 회사의 주포 장비");
        if (a.GearUnequip(0)) fail("주포 빈 칸 허용");
        var sub = a.GearCreate(6, 3); a.GearReceive(sub);
        if (a.GearEquip(sub.id, 1)) fail("달 전 보조 칸 장착");
        a.S.planets |= 1 << SweepSim.OrbitOrder[1];
        if (!a.GearEquip(sub.id, 1) || !a.WeaponOwned(1) || a.OwnedWeapons != 1) fail("장착 보조 발동");
        var dup = a.GearCreate(6, 2); a.GearReceive(dup);
        a.S.planets |= 1 << SweepSim.OrbitOrder[2];
        if (a.GearEquip(dup.id, 2)) fail("같은 보조 두 개 장착");
        if (!a.GearUnequip(1) || a.WeaponOwned(1)) fail("보관함 무기 발동");
        var engine = a.GearCreate(13, 0, 1); a.GearReceive(engine); a.GearEquip(engine.id, 4);
        double engineBase = a.Part("dmg"); engine.enhance = 10;
        if (engineBase <= 0 || a.Part("dmg") <= engineBase) fail("일반 부품 기본 위력·강화");
        a.S.cash = 1e9;
        double prior = a.S.cash; var state = a.GearEnhance(sub.id);
        if (!state.HasValue || a.S.cash >= prior) fail("강화 비용");
        sub.enhance = 10;
        if (a.GearBreakthrough(sub.id) || sub.rarity != 3 || sub.enhance != 10) fail("전설 돌파 제한");
        var rare = a.GearCreate(7, 1); a.GearReceive(rare); rare.enhance = 10;
        double beforeBreak = a.GearBase(rare);
        if (!a.GearBreakthrough(rare.id) || rare.rarity != 2 || rare.enhance != 0 || rare.lines.Count != 2 || a.GearBase(rare) + 1e-9 < beforeBreak) fail("돌파 결과·위력 유지");
        var preview = a.GearReforgePreview(rare.id, 0);
        if (preview == null) fail("재련 미리보기");
        double old = rare.lines[0].value;
        if (!a.GearReforgeResolve(false) || rare.lines[0].value != old) fail("재련 옛 값 유지");
        var inputs = new List<int>(); for (int i = 0; i < 5; i++) { var item = a.GearCreate(13, 0); a.GearReceive(item); inputs.Add(item.id); }
        if (a.GearFusionChance(0, 3) != .4 || a.GearFusionChance(0, 4) != .7 || a.GearFusionChance(0, 5) != 1) fail("합성 기본 확률");
        a.S.gearFusionFails[0] = 2;
        if (Math.Abs(a.GearFusionChance(0, 3) - .6) > 1e-9) fail("합성 실패 누적");
        a.S.gearFusionFails[0] = 0;
        var fused = a.GearFuse(inputs.ToArray());
        if (fused == null || fused.rarity != 1 || fused.kind != 13) fail("5개 확정 합성");
        a.GearLock(fused.id, true);
        if (a.GearSalvage(fused.id) != 0) fail("잠금 분해");
        a.GearLock(fused.id, false);
        if (a.GearSalvage(fused.id) <= 0) fail("분해 돈");
        var five = a.GearDraw(5);
        if (five == null || !five.Exists(x => x.rarity >= 1)) fail("5회 희귀 보장");
        var ten = a.GearDraw(10);
        if (ten == null || !ten.Exists(x => x.rarity >= 2)) fail("10회 영웅 보장");
        a.S.gearNoHero = 29;
        var heroPity = a.GearDraw(1);
        if (heroPity == null || heroPity[0].rarity < 2) fail("영웅 천장");
        a.S.gearNoLegend = 99;
        if (SweepSim.GearLegendFrom > a.Frontier) { var early = a.GearDraw(1); if (early == null || early[0].rarity == 3 || a.S.gearNoLegend < 99) fail("전설 개방 행성 전 · 천장은 쌓임"); }   // 11-20 무작위 전설은 GearLegendFrom 행성부터
        int legendFrom = SweepSim.GearLegendFrom; SweepSim.GearLegendFrom = 0;
        var pity = a.GearDraw(1);
        SweepSim.GearLegendFrom = legendFrom;
        if (pity == null || pity[0].rarity != 3) fail("전설 천장");
        a.MerchantArrive();
        if (a.GearDraw(1, true) == null || a.GearDraw(1, true) != null) fail("상인 특가 한 번");
        var json = JsonSerializer.Serialize(a.S, new JsonSerializerOptions { IncludeFields = true });
        var restored = JsonSerializer.Deserialize<SweepState>(json, new JsonSerializerOptions { IncludeFields = true });
        restored.gearNextId = 1; restored.gearInbox.Add(new GearItem { id = 900, kind = 13, level = 1 });
        var b = new SweepSim(restored, a.M, 714);
        if (b.S.gear.Count != a.S.gear.Count || b.GearMain?.id != a.GearMain?.id || b.S.gearV != 1 || b.S.gearNextId <= 900 || Math.Abs(b.GearBase(b.GearById(rare.id)) - a.GearBase(rare)) > 1e-9) fail("장비 저장 복원·돌파 위력·고유 번호");
        var oldState = new SweepState(); oldState.lv[SweepSim.NodeAt("w_orb")] = 1; oldState.lv[SweepSim.NodeAt("w_orb_u")] = 1;
        var migrated = new SweepSim(oldState, null, 515);
        int count = migrated.S.gear.Count; var again = new SweepSim(migrated.S, migrated.M, 515);
        if (migrated.S.gearV != 1 || !migrated.WeaponOwned(1) || migrated.GearSub(1)?.enhance != 2 || migrated.S.cash <= 0 || again.S.gear.Count != count) fail("옛 저장 강화·환급·중복 지급");
        var c = new SweepSim(null, null, 733); c.S.planets |= 1 << SweepSim.OrbitOrder[1] | 1 << SweepSim.OrbitOrder[2];
        var weak = c.GearCreate(7, 0, 1); var strong = c.GearCreate(7, 2, 9); c.GearReceive(weak); c.GearReceive(strong); c.GearEquip(weak.id, 1);
        weak.enhance = 7;
        if (!c.GearEquip(strong.id, 1) || weak.enhance != 0 || strong.enhance != 5) fail("교체 강화 이전");
        if (!c.GearEquip(weak.id, 1, false) || strong.enhance != 5 || weak.enhance != 0) fail("강화 이전 끄기");
        if (c.GearUpgradeOver(strong) <= 0 || c.GearUpgradeOver(weak) != 0 || !c.GearFits(strong, 1) || c.GearFits(strong, 2) || c.GearFits(strong, 0)) fail("더 셈 표시 · 넣을 수 있는 칸");
        if (SweepSim.GearLineText(7, new GearLine { key = "chain", value = 2 }) != SweepSim.GearLineName(7, "chain") + " +2" || !SweepSim.GearLineText(6, new GearLine { key = "dmg", value = .12 }).EndsWith("+12%")) fail("효과 줄 글");
        var unseen = c.GearCreate(15, 0); c.GearReceive(unseen);
        if (c.GearNewCount <= 0) fail("새것 수"); c.GearSeen(unseen.id); if (unseen.isNew) fail("새것 끄기");
        var waiting = c.GearCreate(14, 0); c.S.gearInbox.Add(waiting);
        if (!c.GearDiscardInbox(waiting.id) || c.GearDiscardInbox(waiting.id) || c.S.gearInbox.Contains(waiting)) fail("대기함 포기");
        var combatA = new SweepSim(null, null, 620); var combatB = new SweepSim(null, null, 620);
        combatA.S.planets |= 1 << SweepSim.OrbitOrder[1] | 1 << SweepSim.OrbitOrder[2]; combatB.S.planets = combatA.S.planets;
        combatA.S.cash = 1000; if (combatA.GearDraw(1) == null) fail("장비 난수 시험 준비"); combatA.StartRun(); combatB.StartRun();
        if (combatA.R.junk.Count != combatB.R.junk.Count || combatA.R.junk[0].x != combatB.R.junk[0].x) fail("장비 난수와 전투 난수 분리");
    }
}
