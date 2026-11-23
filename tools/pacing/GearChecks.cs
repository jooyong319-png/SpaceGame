using System;
using System.Collections.Generic;
using System.Text.Json;
using SalvageRun.Orbit.Sim;

static class GearChecks
{
    public static void Run(Action<string> fail)
    {
        var a = new SweepSim(null, null, 714);
        var power = new SweepSim(null, null, 715); var main = power.GearMain;
        double basePower = power.GearMainPower, baseRadius = power.ClawR, baseCrit = power.Crit;
        foreach (var id in new[] { "c_pow", "c_rad", "c_spd", "c_crit", "c_double", "m2_pow", "m2_rate", "m2_lens", "k_claw", "i_claw", "c_final" })
        {
            power.S.lv[SweepSim.NodeAt(id)] = 9;
            if (power.Lv(id) != 0 || power.Deep(id) != 0) fail("은퇴 주포 단계가 옛 저장에서 적용됨: " + id);
        }
        if (power.GearMainPower != basePower || power.ClawR != baseRadius || power.Crit != baseCrit) fail("옛 주포 단계가 장비 화력을 바꿈");
        main.level++;
        if (power.GearMainPower <= basePower) fail("주포 장비 레벨이 위력을 높이지 않음");
        double levelPower = power.GearMainPower; main.enhance++;
        if (power.GearMainPower <= levelPower) fail("주포 장비 강화가 위력을 높이지 않음");
        main.lines.Add(new GearLine { key = "dmg", value = .2 });
        if (power.GearMainPower <= levelPower * (1 + SweepSim.GearEnhanceK)) fail("주포 장비 피해 옵션이 위력을 높이지 않음");
        main.lines.Add(new GearLine { key = "rad", value = .2 }); main.lines.Add(new GearLine { key = "crit", value = .1 });
        if (power.ClawR <= baseRadius || power.Crit <= baseCrit) fail("주포 장비 범위와 치명 옵션이 적용되지 않음");
        if (a.GearMain == null || a.GearMain.kind >= 6 || a.S.gearV != 1) fail("새 회사의 주포 장비");
        if (a.GearUnequip(0)) fail("주포 빈 칸 허용");
        var third = new SweepSim(null, null, 29); third.S.runs = 2; third.StartRun();
        while (!third.R.over) third.Tick(.1, 600, 360, true, false);
        if (third.LastGearRunDrops.Count < 1 || third.LastGearRunDrops.Count > SweepSim.GearDropMax || third.LastGearRunDrops[0].rarity > 1 || third.LastGearRunDrops[0].kind != third.GearMain.kind && third.LastGearRunDrops[0].kind < SweepSim.GearPartFirst) fail("3번째 판 주포·부품 드롭 보장");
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
        a.S.cash = 1e9; a.S.gearMat = 0;
        if (a.GearEnhance(sub.id) || sub.enhance != 0) fail("재료 없이 강화");
        a.S.gearMat = 5; double prior = a.S.cash;
        if (!a.GearEnhance(sub.id) || sub.enhance != 1 || a.S.cash >= prior || a.S.gearMat != 4) fail("강화 비용 (돈 + 재료 1) · 실패 없음");
        sub.enhance = 10;
        if (a.GearEnhance(sub.id) || sub.rarity != 3 || sub.enhance != 10 || a.GearEnhancePrice(sub) != 0) fail("+10 에서 강화 막힘 · 돌파 없음");
        var rare = a.GearCreate(7, 1); a.GearReceive(rare); rare.enhance = 10; rare.breakPower = 1.5;
        double oldPower = a.GearBase(rare);
        var fused = a.GearCreate(13, 1); a.GearReceive(fused);
        a.GearLock(fused.id, true);
        if (a.GearSalvage(fused.id) != 0) fail("잠금 분해");
        a.GearLock(fused.id, false); a.S.gearMat = 0; double cashBefore = a.S.cash;
        if (a.GearSalvage(fused.id) != SweepSim.GearMatByRarity[1] || a.S.gearMat != 3 || a.S.cash != cashBefore) fail("분해 재료 (돈 아님)");
        a.S.gearNoHero = 29;
        var heroPity = a.GearDraw();
        if (heroPity == null || heroPity.rarity < 2) fail("영웅 천장");
        a.S.gearNoLegend = 99;
        if (SweepSim.GearLegendFrom > a.Frontier) { var early = a.GearDraw(); if (early == null || early.rarity == 3 || a.S.gearNoLegend < 99) fail("전설 개방 행성 전 · 천장은 쌓임"); }   // 11-20 무작위 전설은 GearLegendFrom 행성부터
        int legendFrom = SweepSim.GearLegendFrom; SweepSim.GearLegendFrom = 0;
        var pity = a.GearDraw();
        SweepSim.GearLegendFrom = legendFrom;
        if (pity == null || pity.rarity != 3) fail("전설 천장");
        var json = JsonSerializer.Serialize(a.S, new JsonSerializerOptions { IncludeFields = true });
        var restored = JsonSerializer.Deserialize<SweepState>(json, new JsonSerializerOptions { IncludeFields = true });
        restored.gearNextId = 1; restored.gearInbox.Add(new GearItem { id = 900, kind = 13, level = 1 });   // 옛 대기함 장비는 불러올 때 보관함으로
        var b = new SweepSim(restored, a.M, 714);
        if (b.S.gear.Count != a.S.gear.Count + 1 || b.S.gearInbox.Count != 0 || b.GearMain?.id != a.GearMain?.id || b.S.gearV != 1 || b.S.gearNextId <= 900 || Math.Abs(b.GearBase(b.GearById(rare.id)) - oldPower) > 1e-9) fail("장비 저장 복원·옛 돌파 위력·대기함 정리·고유 번호");
        var oldState = new SweepState(); oldState.planets |= 1 << SweepSim.OrbitOrder[1]; oldState.lv[SweepSim.NodeAt("w_orb")] = 1; oldState.lv[SweepSim.NodeAt("w_orb_u")] = 1;
        var migrated = new SweepSim(oldState, null, 515);
        int count = migrated.S.gear.Count; var again = new SweepSim(migrated.S, migrated.M, 515);
        if (migrated.S.gearV != 1 || !migrated.WeaponOwned(1) || migrated.GearSub(1)?.enhance != 2 || migrated.S.cash <= 0 || again.S.gear.Count != count) fail("옛 저장 강화·환급·중복 지급");
        var crowdedState = new SweepState(); crowdedState.planets |= 1 << SweepSim.OrbitOrder[1];
        for (int i = 1; i <= SweepSim.GearCapacity; i++) crowdedState.gear.Add(new GearItem { id = i, kind = 13, level = 1 });
        crowdedState.gearNextId = SweepSim.GearCapacity + 1;
        for (int i = 0; i < 4; i++) crowdedState.lv[SweepSim.NodeAt(SweepSim.WeaponNode[SweepSim.GearSubWeapon[i]])] = 1;
        var crowded = new SweepSim(crowdedState, null, 515);
        if (crowded.WeaponMax != 1 || crowded.GearAt(1)?.kind != 6 || crowded.GearAt(2) != null || crowded.GearStoredCount != SweepSim.GearCapacity || crowded.S.gearInbox.Count != 0 || crowded.S.gearMat != 3) fail("옛 보조 현재 칸·가득 찬 보관함은 약한 것 자동 분해");
        var formState = new SweepState(); formState.cash = 50;
        formState.lv[SweepSim.NodeAt("f_frost")] = 1; formState.lv[SweepSim.NodeAt("ff_a")] = 3;
        formState.lv[SweepSim.NodeAt("ff_b")] = 1; formState.lv[SweepSim.NodeAt("ff_c")] = 1; formState.lv[SweepSim.NodeAt("ff_x")] = 1;
        var formMoved = new SweepSim(formState, null, 515);
        double cappedCash = 50 + formMoved.BillFull;
        if (formMoved.GearMain?.kind != 3 || formMoved.GearMain.rarity != 3 || formMoved.GearMain.enhance != 8) fail("옛 주포 형태·강화·각성 이전");
        if (Math.Abs(formMoved.S.cash - cappedCash) > 1e-6) fail("옛 스킬 환급 상한");
        var formAgain = new SweepSim(formMoved.S, formMoved.M, 515);
        if (formAgain.S.cash != formMoved.S.cash || formAgain.GearMain?.rarity != 3 || formAgain.GearMain.enhance != 8) fail("주포 이전 재불러오기");
        var c = new SweepSim(null, null, 733); c.S.planets |= 1 << SweepSim.OrbitOrder[1] | 1 << SweepSim.OrbitOrder[2];
        var weak = c.GearCreate(7, 0, 1); var strong = c.GearCreate(7, 2, 9); c.GearReceive(weak); c.GearReceive(strong); c.GearEquip(weak.id, 1);
        weak.enhance = 7;
        if (!c.GearEquip(strong.id, 1) || weak.enhance != 0 || strong.enhance != 5) fail("교체 강화 이전");
        if (!c.GearEquip(weak.id, 1, false) || strong.enhance != 5 || weak.enhance != 0) fail("강화 이전 끄기");
        weak.enhance = 7; strong.enhance = 9;
        if (!c.GearEquip(strong.id, 1) || weak.enhance != 7 || strong.enhance != 9) fail("새 장비 단계가 높을 때 강화 이전 없음");
        if (!c.GearEquip(weak.id, 1, false)) fail("보조 선택 준비");
        if (!c.GearOpenChoice() || c.S.gearChoices.Exists(x => x.kind == weak.kind)) fail("새 보조 후보에서 장착 종류 제외");
        var blocker = c.GearCreate(6, 0); c.GearReceive(blocker); c.GearEquip(blocker.id, 2);
        int choiceId = c.S.gearChoices[0].id;
        if (!c.GearChoose(choiceId) || c.S.gearChoices.Count != 0 || c.GearById(choiceId) == null || c.GearAt(1)?.id == choiceId || c.GearAt(2)?.id == choiceId) fail("빈 보조 칸 없으면 보관함에 넣고 선택 종료");
        var fullChoice = new SweepSim(null, null, 735); fullChoice.S.planets |= 1 << SweepSim.OrbitOrder[1];
        while (fullChoice.GearStoredCount < SweepSim.GearCapacity) fullChoice.GearReceive(fullChoice.GearCreate(13, 0));
        if (!fullChoice.GearOpenChoice()) fail("가득 찬 보관함 보조 선택 열림");
        int fullId = fullChoice.S.gearChoices[0].id;
        if (!fullChoice.GearChoose(fullId) || fullChoice.GearAt(1)?.id != fullId || fullChoice.GearStoredCount != SweepSim.GearCapacity || fullChoice.S.gearInbox.Count != 0 || fullChoice.S.gearChoices.Count != 0 || fullChoice.GearUnequip(1)) fail("가득 찬 보관함 보조 직접 장착");
        if (c.GearUpgradeOver(strong) <= 0 || c.GearUpgradeOver(weak) != 0 || !c.GearFits(strong, 1) || c.GearFits(strong, 2) || c.GearFits(strong, 0)) fail("더 셈 표시 · 넣을 수 있는 칸");
        int lateCount = c.S.gear.Count;
        c.GearLateMainSupply(SweepSim.OKuiper);
        if (c.S.gear.Count != lateCount + 1 || c.S.gear[lateCount].kind != c.GearMain.kind || c.S.gear[lateCount].rarity < 2) fail("카이퍼 주포 보급");
        c.GearLateMainSupply(SweepSim.OOort);
        if (c.S.gear.Count != lateCount + 2 || c.S.gear[lateCount + 1].kind != c.GearMain.kind || c.S.gear[lateCount + 1].rarity < 2) fail("오르트 주포 보급");
        var supplyBot = new SweepSim(null, null, 734);
        supplyBot.GearChooseStarterMain(Program.BotStarterKind);
        var oldMain = supplyBot.GearMain;
        oldMain.rarity = 2; oldMain.breakPower = 4;
        var suppliedLegend = supplyBot.GearCreate(Program.BotForm - 2, 3, 9);
        supplyBot.GearReceive(suppliedLegend);
        PacingPolicy.GearManage(supplyBot);
        if (supplyBot.GearMain?.id != suppliedLegend.id) fail("봇 전설 주포 장착");
        string priorForm = Environment.GetEnvironmentVariable("FORM");
        try
        {
            for (int form = 2; form <= 7; form++)
            {
                Environment.SetEnvironmentVariable("FORM", form.ToString());
                var starter = new SweepSim(null, null, 730 + form); starter.GearChooseStarterMain(Program.BotStarterKind);
                if (starter.GearMain?.kind != (form <= 4 ? form - 2 : 0)) fail("봇 첫 주포 " + form);
                Program.ShopHook = sim => { if (sim.GearMain?.kind != (form <= 4 ? form - 2 : 0)) fail("봇 첫 출동 전 주포 " + form); return true; };
                try { Program.RunQuiet(730 + form); } finally { Program.ShopHook = null; }
                if (form <= 4) continue;
                var target = starter.GearCreate(form - 2, 0, 1); starter.GearReceive(target);
                PacingPolicy.GearManage(starter);
                if (starter.GearMain?.id != target.id) fail("봇 목표 주포 첫 획득 장착 " + form);
            }
        }
        finally { Environment.SetEnvironmentVariable("FORM", priorForm); }
        var formSim = new SweepSim(null, null, 734);
        for (int rank = 1; rank <= 8; rank++) formSim.S.planets |= 1 << SweepSim.OrbitOrder[rank];
        var laserMain = formSim.GearCreate(5, 0, 1); formSim.GearReceive(laserMain);
        if (formSim.GearUpgradeOver(laserMain) >= 0) fail("주포 형태 배수로 더 셈 비교");
        if (SweepSim.GearLineText(7, new GearLine { key = "chain", value = 2 }) != SweepSim.GearLineName(7, "chain") + " +2" || !SweepSim.GearLineText(6, new GearLine { key = "dmg", value = .12 }).EndsWith("+12%")) fail("효과 줄 글");
        var unseen = c.GearCreate(15, 0); c.GearReceive(unseen);
        if (c.GearNewCount <= 0) fail("새것 수"); c.GearSeen(unseen.id); if (unseen.isNew) fail("새것 끄기");
        var combatA = new SweepSim(null, null, 620); var combatB = new SweepSim(null, null, 620);
        combatA.S.planets |= 1 << SweepSim.OrbitOrder[1] | 1 << SweepSim.OrbitOrder[2]; combatB.S.planets = combatA.S.planets;
        combatA.S.cash = 1000; if (combatA.GearDraw() == null) fail("장비 난수 시험 준비"); combatA.StartRun(); combatB.StartRun();
        if (combatA.R.junk.Count != combatB.R.junk.Count || combatA.R.junk[0].x != combatB.R.junk[0].x) fail("장비 난수와 전투 난수 분리");
    }
}
