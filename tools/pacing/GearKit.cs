using System;
using SalvageRun.Orbit.Sim;

// 🧪 11-21 시험용 장비 끼우기 — 옛 규칙(형태 칸 f_* · 보조 무기 칸 w_* · S.parts)을 직접 찍던 시험을 장비 규칙으로 옮길 때 쓴다.
//    형태 전용 칸 · 무기 칸 레벨은 장비 등급 · 강화에서 나온다 (SweepSim.Gear.cs GearNodeLevel):
//      형태  _a = min(3, 강화/3 + 희귀 이상 1) · _b 영웅 이상 · _c 강화 6 이상 · _x 전설
//      무기  본칸 = 끼움 · _u 강화 2 이상 · _a 영웅 이상 · _e min(3, 강화/3) · _x 전설
static class GearKit
{
    /// <summary>주포를 형태 ship(2 작살 ~ 7 레이저)으로 바꿔 낀다</summary>
    public static GearItem Form(SweepSim s, int ship, int rarity = 0, int enhance = 0)
    {
        var item = s.GearCreate(ship - 2, rarity); item.enhance = enhance; item.isNew = false;
        s.S.gear.Add(item); if (!s.GearEquip(item.id, 0, false)) throw new InvalidOperationException("주포 장비 못 낌 " + ship);
        return item;
    }
    /// <summary>형태 전용 칸 · 각성까지 다 찬 주포 (전설 · 강화 10)</summary>
    public static GearItem FormFull(SweepSim s, int ship) => Form(s, ship, 3, 10);
    /// <summary>보조 무기 칸 id(w_orb …) 를 빈 무기 칸에 낀다 — 무기 칸 수(WeaponMax)는 열린 행성 순위를 따른다</summary>
    public static GearItem Weapon(SweepSim s, string node, int rarity = 1, int enhance = 0)
    {
        int w = Array.IndexOf(SweepSim.WeaponNode, node), k = Array.IndexOf(SweepSim.GearSubWeapon, w);
        if (k < 0) throw new ArgumentException("장비가 없는 무기 " + node);
        var item = s.GearCreate(SweepSim.GearSubFirst + k, rarity); item.enhance = enhance; item.isNew = false;
        s.S.gear.Add(item);
        for (int slot = 1; slot <= s.WeaponMax; slot++) if (s.GearAt(slot) == null && s.GearEquip(item.id, slot, false)) return item;
        throw new InvalidOperationException($"무기 칸이 없음 {node} (칸 {s.WeaponMax})");
    }
    /// <summary>옛 부품 정의(Parts.Defs id)를 그 효과 그대로 부품 장비로 낀다 (변환과 같은 규칙) · -1 이면 그 칸을 비운다</summary>
    public static GearItem Part(SweepSim s, int slot, int id)
    {
        if (id < 0) { s.GearUnequip(slot + 4); return null; }
        var d = Parts.Defs[id];
        var item = s.GearCreate(SweepSim.GearPartFirst + d.slot, d.rar); item.template = id; item.lines.Clear(); item.isNew = false;
        for (int j = 0; j < d.k.Length; j++) if (d.k[j] != Parts.RetireKey) item.lines.Add(new GearLine { key = d.k[j], value = d.v[j] });
        s.S.gear.Add(item); s.GearEquip(item.id, d.slot + 4, false);
        return item;
    }
    public static GearItem Part(SweepSim s, int id) => Part(s, Parts.Defs[id].slot, id);
    /// <summary>S.lv 에 옛 칸(형태 · 전용 · 보조 무기 · 강화)과 S.parts 를 찍어 둔 저장을 실제 옛 저장처럼 장비로 다시 변환해 불러온다 (GearMigrate · 옮긴 칸 값 절반 환급 포함)</summary>
    public static SweepSim Convert(SweepSim s, int seed)
    {
        var S = s.S; S.gearV = 0; S.gear.Clear(); S.gearInbox.Clear(); S.gearChoices.Clear(); S.gearDrops.Clear(); S.gearEquipped = new int[9]; S.gearChoiceAt = -1;
        return new SweepSim(S, s.M, seed);
    }
    /// <summary>첫 순위부터 rank 까지 행성 비트</summary>
    public static int Planets(int rank) { int p = 0; for (int k = 0; k <= rank; k++) p |= 1 << SweepSim.OrbitOrder[k]; return p; }
}
