using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    [Serializable]
    public class GearLine
    {
        public string key;
        public double value;
    }

    [Serializable]
    public class GearItem
    {
        public int id, kind, rarity, level, enhance, template = -1;
        public double breakPower = 1;
        public bool locked, isNew;
        public List<GearLine> lines = new List<GearLine>();
    }

    public sealed partial class SweepSim
    {
        public static bool GearEnabled = true;
        public static double[] GearFormK = { 2, 1, 0.7, 1, 0.55, 0.3 };   // 11-20 주포 장비 종류별 위력 (작살 · 전격 · 미사일 · 서리 · 분열 · 레이저) · 미사일과 분열의 후반 파산율 보정
        public static double GearPriceK = 1, GearLevelK = 0.08, GearEnhanceK = 0.06;   // 11-20 장비 돈 · 위력 손잡이 (봇 측정용)
        public static int GearDropMax = 1; public static double GearGateDrop = 0.08, GearVaultDrop = 0.02;   // 11-20 판 안 드롭 (관문 격파 · 금고 위성)
        public static int GearLegendFrom = 11;   // 11-20 무작위 등급(상자 · 보상 · 드롭)에서 전설은 최전선 행성 순위가 이만큼 된 뒤부터 (전엔 천장 게이지만 쌓임 · 후반 도파민)
        public static double GearHeroP = 0.045, GearLegendP = 0.005, GearRareP = 0.23;   // 11-20 상자 기본 확률 영웅 · 전설 · 희귀
        public static double GearBreakK = 1.5, GearBreakPow = 1, GearEnhRarK = 0.2;   // 11-20 돌파 = GearBreakK × A × (1+등급)^GearBreakPow · 강화 등급 배수 (1 + GearEnhRarK × 등급)
        public const int GearMainCount = 6, GearSubFirst = 6, GearPartFirst = 13, GearCapacity = 100;
        public static readonly int[] GearSubWeapon = { 1, 2, 3, 4, 5, 7, 8 };
        public static readonly string[] GearNames = { "작살", "전격", "미사일", "서리", "분열", "레이저", "포격", "채찍", "진공", "기뢰", "홀로", "자석", "레일건", "엔진", "사출기", "선체", "레이더", "부적" };   // 한국어 원문 · 화면은 GearName(kind) (언어 바꾸면 바로 따라감)
        public static string GearName(int kind) => kind >= 0 && kind < GearNames.Length ? Loc.T(GearNames[kind]) : "";
        static readonly string[][] GearMainPool = {
            new[] { "dmg", "rad", "gate", "crit", "rate", "chain" },
            new[] { "dmg", "rad", "gate", "crit", "rate", "chain" },
            new[] { "dmg", "rad", "gate", "crit", "rate", "shots" },
            new[] { "dmg", "rad", "gate", "crit", "rate", "cool" },
            new[] { "dmg", "rad", "gate", "crit", "rate", "shots" },
            new[] { "dmg", "rad", "gate", "crit", "rate", "charge" }
        };
        static readonly string[][] GearSubPool = {
            new[] { "proc", "dmg", "rad", "gate", "val", "shots" },
            new[] { "proc", "dmg", "rad", "gate", "val", "chain" },
            new[] { "proc", "dmg", "rad", "gate", "val", "pull" },
            new[] { "proc", "dmg", "rad", "gate", "val", "duration" },
            new[] { "proc", "dmg", "rad", "gate", "val", "turret" },
            new[] { "proc", "dmg", "rad", "gate", "val", "pull" },
            new[] { "proc", "dmg", "rad", "gate", "val", "pierce" }
        };
        static readonly string[][] GearPartPool = {
            new[] { "dmg", "fuel", "rate", "gate", "crit" },
            new[] { "rad", "crit", "dbl", "spread", "gate" },
            new[] { "fuel", "drone", "hole", "dmg", "rad" },
            new[] { "val", "vault", "gate", "fuel", "crit" },
            new[] { "wproc", "vgain", "crit", "val", "dmg" }
        };

        public GearItem GearById(int id)
        {
            if (id <= 0 || S.gear == null) return null;
            foreach (var item in S.gear) if (item.id == id) return item;
            return null;
        }
        public GearItem GearAt(int slot) => S.gearEquipped != null && slot >= 0 && slot < S.gearEquipped.Length ? GearById(S.gearEquipped[slot]) : null;
        public int GearStoredCount { get { int n = 0; foreach (var item in S.gear) if (Array.IndexOf(S.gearEquipped, item.id) < 0) n++; return n; } }
        public GearItem GearMain => GearAt(0);
        public bool GearWorkshopOpen => ZoneOpen >= 2;
        public GearItem GearSub(int weapon)
        {
            int k = Array.IndexOf(GearSubWeapon, weapon);
            if (k < 0) return null;
            for (int slot = 1; slot <= 3; slot++) { var item = GearAt(slot); if (item != null && item.kind == GearSubFirst + k) return item; }
            return null;
        }
        public static double GearLevelGrow = 1.15;   // 11-20 아이템 레벨마다 기본 위력 곱 (직선 GearLevelK 위에 · 늦은 행성 장비가 옛 스킬 창 각성 · 강화만큼 커지게)
        public double GearBase(GearItem item) => item == null ? 1 : (1 + GearLevelK * (item.level - 1)) * Math.Pow(GearLevelGrow, item.level - 1) * Math.Max(1, item.breakPower) * (1 + GearEnhanceK * item.enhance);
        public double GearMainDamage => GearLineSum(GearMain, "dmg");
        public double GearMainPower => GearMain == null ? 1 : GearBase(GearMain) * (1 + GearMainDamage) * (1 + (GearFormK[Math.Min(5, Math.Max(0, GearMain.kind))] - 1) * Math.Min(1, Math.Max(0, (ZoneOpen - 2) / 6.0)));   // 종류별 배수는 화성 뒤부터 서서히 (첫 회사 초반 파산을 건드리지 않게)
        public double GearScore(GearItem item)
        {
            if (item == null) return 0;
            double score = GearBase(item) + item.rarity * 0.16;
            foreach (var line in item.lines) score += line.value * (line.key == "val" || line.key == "vault" ? 0.5 : 1);
            return score;
        }
        double GearRand()
        {
            uint x = unchecked((uint)S.gearSeed + (uint)++S.gearDraws * 0x6d2b79f5u);
            x ^= x >> 16; x *= 0x7feb352d; x ^= x >> 15; x *= 0x846ca68b; x ^= x >> 16;
            return (x & 0xffffff) / 16777216.0;
        }
        int GearRandom(int n) => Math.Min(n - 1, (int)(GearRand() * n));
        string[] GearPool(int kind) => kind < 6 ? GearMainPool[kind] : kind < 13 ? GearSubPool[kind - 6] : GearPartPool[kind - 13];
        static double GearMin(string key) => key == "shots" || key == "chain" || key == "turret" || key == "pierce" || key == "duration" ? 1 : key == "crit" ? 0.02 : key == "fuel" ? 2 : key == "vault" ? 0.10 : key == "hole" ? 0.002 : key == "gate" || key == "pull" || key == "charge" || key == "cool" ? .08 : key == "dmg" ? .06 : key == "rad" ? .05 : key == "val" ? .03 : .04;
        static double GearMax(string key) => key == "shots" || key == "chain" || key == "pierce" ? 2 : key == "turret" ? 1 : key == "duration" ? 3 : key == "crit" ? 0.06 : key == "fuel" ? 6 : key == "vault" ? 0.30 : key == "hole" ? 0.008 : key == "gate" || key == "pull" ? 0.20 : key == "dmg" || key == "cool" ? 0.18 : key == "charge" ? .16 : key == "proc" ? .12 : key == "rad" ? 0.15 : key == "val" ? .09 : key == "rate" ? .10 : 0.15;
        GearLine GearRollLine(int kind, List<GearLine> existing, string force = null)
        {
            var pool = GearPool(kind); var available = new List<string>();
            foreach (var key in pool)
            {
                bool used = false; foreach (var line in existing) if (line.key == key) used = true;
                if (!used || key == force) available.Add(key);
            }
            if (available.Count == 0) return null;
            string chosen = force ?? available[GearRandom(available.Count)];
            double a = GearMin(chosen), b = kind < GearMainCount && chosen == "shots" ? 1 : GearMax(chosen), v = a + GearRand() * (b - a);
            if (kind >= GearPartFirst)
            {
                double scale = chosen == "vault" ? 5 : chosen == "val" ? 7 : chosen == "dmg" || chosen == "dbl" || chosen == "drone" ? 4 : chosen == "rad" || chosen == "gate" || chosen == "wproc" ? 2.5 : 1;
                v *= scale;
            }
            if (a >= 1) v = Math.Round(v); else v = Math.Round(v, 3);
            return new GearLine { key = chosen, value = v };
        }
        public GearItem GearCreate(int kind, int rarity, int level = 0)
        {
            if (kind < 0 || kind >= GearNames.Length || rarity < 0 || rarity > 3) return null;
            var item = new GearItem { id = S.gearNextId++, kind = kind, rarity = rarity, level = Math.Max(1, Math.Min(15, level > 0 ? level : Frontier + 1)), isNew = true };
            for (int n = 0; n < rarity; n++) { var line = GearRollLine(kind, item.lines); if (line != null) item.lines.Add(line); }
            if (kind >= GearPartFirst) item.template = GearPartTemplate(kind - GearPartFirst, rarity);
            return item;
        }
        int GearPartTemplate(int slot, int rarity)
        {
            var matches = new List<int>();
            for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].slot == slot && Parts.Defs[i].rar == rarity && !Parts.Retired(i)) matches.Add(i);
            return matches.Count == 0 ? -1 : matches[GearRandom(matches.Count)];
        }
        public void GearReceive(GearItem item)
        {
            if (item == null) return;
            if (GearStoredCount < GearCapacity) S.gear.Add(item); else S.gearInbox.Add(item);
        }
        public bool GearClaimInbox(int id)
        {
            if (GearStoredCount >= GearCapacity) return false;
            for (int i = 0; i < S.gearInbox.Count; i++) if (S.gearInbox[i].id == id) { S.gear.Add(S.gearInbox[i]); S.gearInbox.RemoveAt(i); return true; }
            return false;
        }
        public bool GearDiscardInbox(int id)
        {
            for (int i = 0; i < S.gearInbox.Count; i++) if (S.gearInbox[i].id == id) { S.gearInbox.RemoveAt(i); return true; }
            return false;
        }
        public List<GearItem> GearInventorySorted()
        {
            var list = new List<GearItem>(S.gear);
            list.Sort((a, b) => { int n = b.isNew.CompareTo(a.isNew); if (n != 0) return n; n = GearScore(b).CompareTo(GearScore(a)); if (n != 0) return n; n = b.rarity.CompareTo(a.rarity); return n != 0 ? n : b.level.CompareTo(a.level); });
            return list;
        }
        public bool GearEquip(int id, int slot, bool carryEnhance = true)
        {
            var item = GearById(id);
            if (item == null || slot < 0 || slot >= 9 || item.kind < 6 && slot != 0 || item.kind >= 6 && item.kind < 13 && (slot < 1 || slot > WeaponMax) || item.kind >= 13 && slot != item.kind - 9) return false;
            if (item.kind >= 6 && item.kind < 13) for (int s = 1; s <= 3; s++) if (s != slot && GearAt(s)?.kind == item.kind) return false;
            var old = GearAt(slot);
            if (carryEnhance && old != null && old != item && old.enhance > 0 && old.enhance - 2 > item.enhance)
            {
                item.enhance = Math.Max(item.enhance, Math.Max(0, old.enhance - 2));
                old.enhance = 0;
            }
            for (int s = 0; s < S.gearEquipped.Length; s++) if (S.gearEquipped[s] == id) S.gearEquipped[s] = 0;
            S.gearEquipped[slot] = id; item.isNew = false;
            if (item.kind >= 13) S.parts[item.kind - 13] = item.template;
            return true;
        }
        public bool GearUnequip(int slot)
        {
            if (slot <= 0 || slot >= 9 || GearAt(slot) == null || GearStoredCount >= GearCapacity) return false;
            S.gearEquipped[slot] = 0;
            if (slot >= 4) S.parts[slot - 4] = -1;
            return true;
        }
        public void GearLock(int id, bool locked) { var item = GearById(id); if (item != null) item.locked = locked; }
        public static string GearLineName(int kind, string key)
        {
            switch (key)
            {
                case "proc": return Loc.T("발동 확률");
                case "rate": return Loc.T("사격 속도");
                case "shots": return Loc.T("탄 수");
                case "charge": return Loc.T("충전");
                case "chain": return Loc.T("연쇄");
                case "cool": return Loc.T("냉각");
                case "pull": return Loc.T(kind == GearSubFirst + 5 ? "견인" : "흡입");
                case "duration": return Loc.T("지속");
                case "turret": return Loc.T("포대");
                case "pierce": return kind < GearPartFirst ? Loc.T("관통") : Parts.KeyName(key);
                case "rad": return Loc.T("범위");
            }
            return Parts.KeyName(key);
        }
        public static string GearLineText(int kind, GearLine line)   // 예: 피해 +12% · 탄 수 +1 · 연료 +3초
        {
            if (line == null) return "";
            string k = line.key; double v = line.value;
            if (k == "shots" || k == "chain" || k == "turret" || k == "pierce" && kind < GearPartFirst) return GearLineName(kind, k) + " +" + Math.Round(v);
            if (k == "fuel" || k == "duration") return GearLineName(kind, k) + " +" + Math.Round(v, 1) + Loc.T("초");
            return GearLineName(kind, k) + " +" + Math.Round(v * 100, v < 0.1 ? 1 : 0) + "%";
        }
        public void GearSeen(int id) { var item = GearById(id); if (item != null) item.isNew = false; }
        public int GearNewCount { get { int n = 0; foreach (var item in S.gear) if (item.isNew) n++; return n + S.gearInbox.Count; } }
        public static int GearSlotGroup(int kind) => kind < GearMainCount ? 0 : kind < GearPartFirst ? 1 : 2;   // 0 주포 · 1 보조 · 2 부품
        public bool GearFits(GearItem item, int slot)
        {
            if (item == null || slot < 0 || slot >= 9) return false;
            if (item.kind < GearSubFirst) return slot == 0;
            if (item.kind < GearPartFirst)
            {
                if (slot < 1 || slot > WeaponMax) return false;
                for (int s = 1; s <= 3; s++) if (s != slot && GearAt(s)?.kind == item.kind) return false;
                return true;
            }
            return slot == item.kind - 9;
        }
        public double GearUpgradeOver(GearItem item)
        {
            if (item == null || Array.IndexOf(S.gearEquipped, item.id) >= 0) return 0;
            if (item.kind < GearSubFirst)
            {
                if (GearMain == null) return 0;
                double form = Math.Min(1, Math.Max(0, (ZoneOpen - 2) / 6.0));
                double power = GearBase(item) * (1 + GearLineSum(item, "dmg")) * (1 + (GearFormK[item.kind] - 1) * form);
                return power - GearMainPower;
            }
            if (item.kind >= GearPartFirst) return GearScore(item) - GearScore(GearAt(item.kind - 9));
            var same = GearSub(GearSubWeapon[item.kind - GearSubFirst]);
            if (same != null) return GearScore(item) - GearScore(same);
            return 0;
        }
        public double GearCashBase => Math.Max(50, Math.Max(S.runAvg, ShopBase)) * GearPriceK;
        public double GearBoxPrice(int count, bool merchant = false) => merchant && count != 1 || count != 1 && count != 5 && count != 10 ? 0 : GearCashBase * (merchant ? 0.4 : count == 1 ? 0.55 : count == 5 ? 2.6 : 5);
        int GearRollRarity()
        {
            int rarity; double r = GearRand();
            rarity = r < GearLegendP ? 3 : r < GearLegendP + GearHeroP ? 2 : r < GearLegendP + GearHeroP + GearRareP ? 1 : 0;
            bool legendOk = Frontier >= GearLegendFrom; if (!legendOk && rarity == 3) rarity = 2;
            if (S.gearNoLegend >= 99 && legendOk) rarity = 3; else if (S.gearNoHero >= 29) rarity = Math.Max(2, rarity); else if (S.gearNoRare >= 10) rarity = Math.Max(1, rarity);
            S.gearNoLegend = rarity == 3 ? 0 : S.gearNoLegend + 1;
            S.gearNoHero = rarity >= 2 ? 0 : S.gearNoHero + 1;
            S.gearNoRare = rarity >= 1 ? 0 : S.gearNoRare + 1;
            S.gearDraws++;
            return rarity;
        }
        public List<GearItem> GearDraw(int count, bool merchant = false)
        {
            if (!GearWorkshopOpen || R == null || !R.over || GearBoxPrice(count, merchant) <= 0 || merchant && (!ShopOpen || S.gearMerchantUsed) || S.cash < GearBoxPrice(count, merchant)) return null;
            double price = GearBoxPrice(count, merchant); S.cash -= price; Spend.shop += price; Audit(merchant ? "gear_merchant" : "gear_box", -price, count.ToString());
            if (merchant) S.gearMerchantUsed = true;
            var result = new List<GearItem>();
            for (int i = 0; i < count; i++) { int kind = GearRandom(GearNames.Length); int rarity = GearRollRarity(); result.Add(GearCreate(kind, rarity)); }
            if (count >= 5) { bool ok = false; foreach (var item in result) if (item.rarity >= (count == 10 ? 2 : 1)) ok = true; if (!ok) { result[count - 1] = GearCreate(result[count - 1].kind, count == 10 ? 2 : 1); S.gearNoRare = 0; if (count == 10) S.gearNoHero = 0; } }
            foreach (var item in result) GearReceive(item);
            return result;
        }
        public static readonly double[] GearEnhanceOdds = { 1, .95, .90, .82, .74, .65, .55, .45, .35, .27 };
        public double GearEnhancePrice(GearItem item) => item == null || item.enhance >= 10 ? 0 : GearCashBase * (0.10 + 0.04 * item.enhance) * (1 + GearEnhRarK * item.rarity);
        public bool? GearEnhance(int id)
        {
            var item = GearById(id); double price = GearEnhancePrice(item);
            if (!GearWorkshopOpen || price <= 0 || S.cash < price) return null;
            S.cash -= price; Spend.shop += price; bool success = GearRand() < GearEnhanceOdds[item.enhance];
            if (success) item.enhance++;
            Audit("gear_enhance", -price, item.id.ToString());
            return success;
        }
        public double GearBreakPrice(GearItem item) => item == null || item.enhance < 10 || item.rarity >= 3 ? 0 : GearBreakK * GearCashBase * Math.Pow(1 + item.rarity, GearBreakPow);
        public bool GearBreakthrough(int id)
        {
            var item = GearById(id); double price = GearBreakPrice(item);
            if (!GearWorkshopOpen || price <= 0 || S.cash < price) return false;
            S.cash -= price; Spend.shop += price; item.breakPower = Math.Max(1, item.breakPower) * (1 + GearEnhanceK * item.enhance); item.rarity++; item.enhance = 0;
            var line = GearRollLine(item.kind, item.lines); if (line != null) item.lines.Add(line);
            return true;
        }
        public double GearReforgePrice(GearItem item) => item == null ? 0 : GearCashBase * 0.35 * (1 + item.rarity);
        public GearLine GearReforgePreview(int id, int line)
        {
            var item = GearById(id); if (!GearWorkshopOpen || item == null || line < 0 || line >= item.lines.Count || S.gearReforgeId != 0 || S.cash < GearReforgePrice(item)) return null;
            double price = GearReforgePrice(item); S.cash -= price; Spend.shop += price;
            S.gearReforgeId = id; S.gearReforgeLine = line; S.gearReforgeValue = GearRollLine(item.kind, item.lines, item.lines[line].key).value;
            return new GearLine { key = item.lines[line].key, value = S.gearReforgeValue };
        }
        public bool GearReforgeResolve(bool accept)
        {
            var item = GearById(S.gearReforgeId);
            if (item == null || S.gearReforgeLine < 0 || S.gearReforgeLine >= item.lines.Count) return false;
            if (accept) item.lines[S.gearReforgeLine].value = S.gearReforgeValue;
            S.gearReforgeId = 0; S.gearReforgeLine = 0; S.gearReforgeValue = 0;
            return true;
        }
        public static double[] GearFuseK = { 1, 0.8, 0.35 };   // 11-20 재료 등급별 합성 확률 배수 (일반 · 희귀 · 영웅 → 윗등급)
        public double GearFusionChance(int rarity, int count) => rarity >= 3 || count < 3 || count > 5 ? 0 : Math.Min(1, (count == 3 ? .4 : count == 4 ? .7 : 1) * GearFuseK[Math.Max(0, rarity)] + .1 * S.gearFusionFails[rarity]);
        public GearItem GearFuse(params int[] ids)
        {
            if (!GearWorkshopOpen || ids == null || ids.Length < 3 || ids.Length > 5 || S.gearReforgeId != 0) return null;
            var seen = new HashSet<int>(); int rarity = -1, kind = -1, group = -1; bool same = true;
            foreach (int id in ids)
            {
                var item = GearById(id);
                if (item == null || item.locked || !seen.Add(id) || Array.IndexOf(S.gearEquipped, id) >= 0 || item.rarity >= 3 || rarity >= 0 && item.rarity != rarity) return null;
                rarity = item.rarity; int itemGroup = item.kind < 6 ? 0 : item.kind < 13 ? 1 : item.kind - 11;
                if (group >= 0 && group != itemGroup) same = false; group = itemGroup; kind = item.kind;
            }
            bool success = GearRand() < GearFusionChance(rarity, ids.Length);
            foreach (int id in ids) S.gear.Remove(GearById(id));
            S.gearFusionFails[rarity] = success ? 0 : S.gearFusionFails[rarity] + 1;
            int resultKind = same ? group == 0 ? GearRandom(6) : group == 1 ? GearSubFirst + GearRandom(7) : group + 11 : GearRandom(GearNames.Length);
            var result = GearCreate(resultKind, rarity + (success ? 1 : 0)); GearReceive(result);
            Audit("gear_fuse", 0, rarity.ToString());
            return result;
        }
        public double GearScrapValue(GearItem item) => item == null ? 0 : GearCashBase * (0.05 + 0.04 * item.rarity) * (0.7 + 0.03 * item.level);
        public double GearSalvage(params int[] ids)
        {
            if (!GearWorkshopOpen || ids == null || S.gearReforgeId != 0) return 0;
            var seen = new HashSet<int>(); double money = 0;
            foreach (int id in ids)
            {
                var item = GearById(id);
                if (item == null || item.locked || Array.IndexOf(S.gearEquipped, id) >= 0 || !seen.Add(id)) return 0;
                money += GearScrapValue(item);
            }
            foreach (int id in ids) S.gear.Remove(GearById(id));
            S.cash += money; Audit("gear_salvage", money, ids.Length.ToString());
            return money;
        }
        public bool GearOpenChoice()
        {
            if (ZoneOpen < 1 || S.gearChoices.Count > 0 || S.gearChoiceAt >= WeaponMax || WeaponMax <= 0) return false;
            if (OwnedWeapons >= WeaponMax) { S.gearChoiceAt = WeaponMax; return false; }
            S.gearChoiceAt = WeaponMax;
            var used = new HashSet<int>();
            for (int slot = 1; slot <= 3; slot++)
            {
                var equipped = GearAt(slot);
                if (equipped != null && equipped.kind >= GearSubFirst && equipped.kind < GearPartFirst) used.Add(equipped.kind - GearSubFirst);
            }
            for (int n = 0; n < 3; n++) { int k; do { k = GearRandom(7); } while (!used.Add(k)); S.gearChoices.Add(GearCreate(GearSubFirst + k, 1)); }
            return true;
        }
        public bool GearChoose(int id)
        {
            GearItem chosen = null; foreach (var item in S.gearChoices) if (item.id == id) chosen = item;
            if (chosen == null) return false;
            int target = -1;
            for (int slot = 1; slot <= WeaponMax; slot++) if (GearAt(slot) == null && GearFits(chosen, slot)) { target = slot; break; }
            if (target < 0) return false;
            S.gear.Add(chosen);
            if (!GearEquip(id, target))
            {
                S.gear.Remove(chosen);
                return false;
            }
            S.gearChoices.Clear();
            Audit("gear_choice", 0, chosen.id.ToString());
            return true;
        }
        public void GearLateMainSupply(int orbit)
        {
            if (S.gearV <= 0 || orbit != OKuiper && orbit != OOort) return;
            int rarity = GearRand() < 0.35 ? 3 : 2;
            GearReceive(GearCreate(GearMain?.kind ?? GearRandom(GearMainCount), rarity));
            Audit("gear_supply");
        }
        public bool GearChooseStarterMain(int kind)
        {
            if (S.runs != 0 || kind < 0 || kind >= 6 || S.gear == null || S.gear.Count != 1 || GearMain == null || GearMain.rarity != 0) return false;
            S.gear.Remove(GearMain);
            var item = GearCreate(kind, 0, 1); GearReceive(item); GearEquip(item.id, 0);
            Audit("gear_starter");
            return true;
        }
        public void GearReward(int minRarity = 0, int forcedKind = -1, string source = null)
        {
            int rarity = Math.Max(minRarity, GearRollRarity());
            GearReceive(GearCreate(forcedKind >= 0 ? forcedKind : GearRandom(GearNames.Length), rarity));
            if (source != null) Audit(source);
        }
        void GearTryRunDrop(double chance)
        {
            if (S.gearV <= 0 || R == null || R.clean || M.endless || S.gearDrops.Count >= GearDropMax) return;   // 11-20 판마다 GearDropMax 개까지 (전: 항해 중 다시 깨는 지난 관문마다 굴려 판마다 여러 개 · 합성 재료가 넘침)
            if (GearRand() >= chance && S.gearDropMiss < 8) return;
            int kind = GearRandom(GearNames.Length);
            int rarity = S.gearDropMiss >= 8 ? Math.Max(2, GearRollRarity()) : GearRollRarity();
            if (M.company == 1 && S.runs == 3) { uint u = unchecked((uint)S.gearSeed); kind = (u & 1) == 0 ? GearMain?.kind ?? 0 : GearPartFirst + (int)(u % 5); rarity = Math.Min(1, rarity); }
            var item = GearCreate(kind, rarity);
            S.gearDrops.Add(item);
            S.gearDropMiss = 0;
        }
        void GearSettleRunDrops()
        {
            if (S.gearV <= 0) return;
            LastGearRunDrops.Clear();
            if (M.company == 1 && S.runs == 3 && S.gearDrops.Count == 0 && !R.clean && !M.endless)
            {
                int savedSeed = S.gearSeed; uint u = unchecked((uint)savedSeed);
                int kind = (u & 1) == 0 ? GearMain?.kind ?? 0 : GearPartFirst + (int)(u % 5);
                S.gearDrops.Add(GearCreate(kind, (u >> 3) % 4 == 0 ? 1 : 0));
                S.gearSeed = savedSeed;
            }
            if (S.gearDrops.Count == 0) S.gearDropMiss++; else foreach (var item in S.gearDrops) GearReceive(item);
            if (S.gearDrops.Count > 0) Audit("gear_drop", 0, S.gearDrops.Count.ToString());
            LastGearRunDrops.AddRange(S.gearDrops);
            S.gearDrops.Clear();
        }
        public readonly List<GearItem> LastGearRunDrops = new List<GearItem>();
        double GearLineSum(GearItem item, string key)
        {
            if (item == null) return 0;
            double sum = 0; foreach (var line in item.lines) if (line.key == key) sum += line.value;
            return sum;
        }
        public double GearCurrentLine(string key)
        {
            if (S.gearV <= 0) return 0;
            if (dmgCat <= 0) return GearLineSum(GearMain, key);
            return GearLineSum(GearSub(dmgCat), key);
        }
        public double GearWeaponLine(int weapon, string key) => S.gearV > 0 ? GearLineSum(GearSub(weapon), key) : 0;
        public double GearValueBonus
        {
            get
            {
                if (S.gearV <= 0) return 0;
                double sum = GearLineSum(GearMain, "val"); for (int slot = 1; slot <= 3; slot++) sum += GearLineSum(GearAt(slot), "val");
                return Math.Min(.35, sum);
            }
        }
        public double GearPart(string key)
        {
            double sum = 0;
            for (int slot = 4; slot < 9; slot++)
            {
                var item = GearAt(slot); sum += GearLineSum(item, key);
                if (item != null)
                {
                    double basis = GearBase(item);
                    if (slot == 4 && key == "dmg") sum += .06 * basis;
                    if (slot == 5 && key == "rad") sum += .05 * basis;
                    if (slot == 6 && key == "fuel") sum += 1.5 * basis;
                    if (slot == 7 && key == "val") sum += .06 * basis;
                    if (slot == 8 && key == "wproc") sum += .04 * basis;
                }
                if (item == null || item.rarity < 3) continue;
                if (slot == 4 && key == "rampage" || slot == 5 && key == "ricochet" || slot == 6 && key == "revive") sum += 1;
                if (slot == 7 && key == "vault") sum += .5;
                if (slot == 8 && key == "vgain") sum += .3;
            }
            return Math.Min(key == "dmg" ? .90 : key == "rad" ? .60 : key == "crit" ? .25 : key == "val" ? .90 : key == "gate" ? .75 : key == "vault" ? 2 : 99, sum);
        }
        double GearSubFactor(int weapon, string key)
        {
            var item = GearSub(weapon); return item == null ? 1 : (key == "dmg" ? GearBase(item) : 1) * (1 + GearLineSum(item, key));
        }
        public static bool GearMovedNode(string id)
        {
            if (IsForm(id) || FormOf(id) != null) return true;
            if (!id.StartsWith("w_")) return false;
            foreach (int w in GearSubWeapon) { string p = WeaponNode[w]; if (id == p || id.StartsWith(p + "_")) return true; }
            return false;
        }
        int GearNodeLevel(string id)
        {
            if (IsForm(id)) return GearMain != null && FormNode[GearMain.kind + 2] == id ? 1 : 0;
            if (FormOf(id) != null)
            {
                var item = GearMain; if (item == null || FormNode[item.kind + 2] != FormOf(id)) return 0;
                char suffix = id[id.Length - 1]; return suffix == 'x' ? item.rarity == 3 ? 1 : 0 : suffix == 'a' ? Math.Min(3, item.enhance / 3 + (item.rarity >= 1 ? 1 : 0)) : suffix == 'b' ? item.rarity >= 2 ? 1 : 0 : suffix == 'c' && item.enhance >= 6 ? 1 : 0;
            }
            foreach (int w in GearSubWeapon)
            {
                string p = WeaponNode[w]; if (id != p && !id.StartsWith(p + "_")) continue;
                var item = GearSub(w); if (item == null) return 0;
                if (id == p) return 1;
                string suffix = id.Substring(p.Length + 1);
                return suffix == "x" ? item.rarity == 3 ? 1 : 0 : suffix == "u" ? item.enhance >= 2 ? 1 : 0 : suffix == "a" ? item.rarity >= 2 ? 1 : 0 : suffix == "e" ? Math.Min(3, item.enhance / 3) : suffix == "p" ? GearLineSum(item, "dmg") > 0 ? 1 : 0 : suffix == "q" ? GearLineSum(item, "proc") > 0 ? 1 : 0 : 0;
            }
            return 0;
        }
        void GearMigrate()
        {
            if (!GearEnabled) return;
            if (S.gear == null) S.gear = new List<GearItem>(); if (S.gearInbox == null) S.gearInbox = new List<GearItem>(); if (S.gearChoices == null) S.gearChoices = new List<GearItem>(); if (S.gearDrops == null) S.gearDrops = new List<GearItem>();
            if (S.gearEquipped == null || S.gearEquipped.Length != 9) S.gearEquipped = new int[9]; if (S.gearFusionFails == null || S.gearFusionFails.Length != 3) S.gearFusionFails = new int[3];
            if (S.gearV > 0)
            {
                foreach (var item in S.gear) if (item.id >= S.gearNextId) S.gearNextId = item.id + 1;
                foreach (var item in S.gearInbox) if (item.id >= S.gearNextId) S.gearNextId = item.id + 1;
                foreach (var item in S.gearChoices) if (item.id >= S.gearNextId) S.gearNextId = item.id + 1;
                foreach (var item in S.gearDrops) if (item.id >= S.gearNextId) S.gearNextId = item.id + 1;
                if (GearMain == null) { GearItem fallback = null; foreach (var item in S.gear) if (item.kind < 6) { fallback = item; break; } if (fallback == null) { fallback = GearCreate(0, 0); GearReceive(fallback); } GearEquip(fallback.id, 0); }
                return;
            }
            S.gearSeed = unchecked(gearStartSeed + M.company * 7919);
            int oldShip = FormShip, oldRank = Math.Max(1, Frontier + 1);
            var main = GearCreate(Math.Max(0, oldShip - 2), oldShip >= 2 ? S.lv[NodeAt(FormKey[oldShip] + "_x")] > 0 ? 3 : S.lv[NodeAt(FormKey[oldShip] + "_b")] > 0 ? 2 : 1 : 0, oldRank);
            if (oldShip >= 2) main.enhance = Math.Min(10, S.lv[NodeAt(FormKey[oldShip] + "_a")] * 2 + S.lv[NodeAt(FormKey[oldShip] + "_c")] * 2);
            S.gear.Add(main); GearEquip(main.id, 0);
            int slot = 1;
            foreach (int w in GearSubWeapon)
            {
                string p = WeaponNode[w]; if (S.lv[NodeAt(p)] <= 0) continue;
                int kind = GearSubFirst + Array.IndexOf(GearSubWeapon, w), rarity = S.lv[NodeAt(p + "_x")] > 0 ? 3 : S.lv[NodeAt(p + "_a")] > 0 ? 2 : 1;
                var item = GearCreate(kind, rarity, oldRank); item.enhance = Math.Min(10, 2 * S.lv[NodeAt(p + "_u")] + 2 * S.lv[NodeAt(p + "_e")]);
                if (slot <= WeaponMax) { S.gear.Add(item); GearEquip(item.id, slot++); } else GearReceive(item);
            }
            for (int part = 0; part < 5; part++)
            {
                int id = S.parts[part]; if (id < 0 || id >= Parts.Defs.Length) continue;
                var item = GearCreate(GearPartFirst + part, Parts.Defs[id].rar, oldRank); item.template = id; item.lines.Clear();
                for (int j = 0; j < Parts.Defs[id].k.Length; j++) if (Parts.Defs[id].k[j] != Parts.RetireKey) item.lines.Add(new GearLine { key = Parts.Defs[id].k[j], value = Parts.Defs[id].v[j] });
                S.gear.Add(item); GearEquip(item.id, part + 4);
            }
            for (int i = 0; i < NodeCount; i++) if (GearMovedNode(Nodes[i].id) && S.lv[i] > 0)
            {
                int old = S.lv[i]; int keep = IsForm(Nodes[i].id) || IsWeaponNode(Nodes[i].id) ? 1 : 0;
                for (int level = keep; level < old; level++) S.cash += CostOf(i, level) * 0.5;
                S.lv[i] = 0;
            }
            S.gearV = 1;
            if (S.shop != null) S.shop.Clear();
            GearOpenChoice();
        }
    }
}
