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
        public static double[] GearFormK = { 2, 1, 0.7, 1, 0.5, 0.3 };   // 11-20 주포 장비 종류별 위력 (작살 · 전격 · 미사일 · 서리 · 분열 · 레이저) · 미사일과 분열의 후반 파산율 보정
        public static double GearPriceK = 1, GearLevelK = 0.08, GearEnhanceK = 0.06;   // 11-20 장비 돈 · 위력 손잡이 (봇 측정용)
        public static int GearDropMax = 3, GearRunBase = 1; public static double GearGateDrop = 0.5, GearVaultDrop = 0.02;   // 11-23 판 드롭 = 끝낼 때 GearRunBase 개 보장 + 관문 격파 · 금고 위성이 확률로 더 (합쳐 GearDropMax 개까지) · 임시값
        public static int GearLegendFrom = 11;   // 11-20 무작위 등급(상자 · 보상 · 드롭)에서 전설은 최전선 행성 순위가 이만큼 된 뒤부터 (전엔 천장 게이지만 쌓임 · 후반 도파민)
        public static double GearHeroP = 0.045, GearLegendP = 0.005, GearRareP = 0.23;   // 11-20 상자 기본 확률 영웅 · 전설 · 희귀
        public static double GearEnhRarK = 0.2;   // 11-20 강화 등급 배수 (1 + GearEnhRarK × 등급)
        public static readonly int[] GearMatByRarity = { 1, 3, 8, 20 };   // 11-23 분해하면 나오는 재료 (일반 · 희귀 · 영웅 · 전설) · 임시값
        public static int GearEnhMatBase = 1, GearEnhMatStep = 1;   // 11-23 강화 재료 = 첫 단계 개수 + 단계마다 더하는 수 (+1 → 1개 · +2 → 2개 …) · 임시값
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
        /// <summary>11-23 D 전설 특수 — 낀 보조 무기 장비(보조 무기 번호 w)가 전설이면 켜진다. 진공 웜홀 · 자석 정지장 · 기뢰 초신성 · 포격 둘레 포격 · 채찍 끝 폭발 · 홀로 사라질 때 폭발 · 레일건 이중 방출</summary>
        public bool LegendOn(int w) { var item = GearSub(w); return item != null && item.rarity == 3; }
        /// <summary>11-23 D 전설 특수 — 종류마다 이름 · 한 줄 (전설 카드는 「✦ 이름 · 설명」 · 전설 아닌 같은 종류는 「전설이면 ✦ …」 회색 · 부품은 특수 없음)</summary>
        static readonly string[][] GearSpecial = {
            new[] { "작살 폭우", "각성 · 둘레 잔해마다 강화 작살" }, new[] { "뇌운 핵", "각성 · 큰 번개 구체가 터짐" }, new[] { "포화 발사", "각성 · 미사일 일제 발사" },
            new[] { "절대영도", "각성 · 넓은 서리 폭발" }, new[] { "파쇄 성운", "각성 · 큰 포탄과 둘레 고리" }, new[] { "천공광", "각성 · 굵은 빔 잠시 유지" },
            new[] { "둘레 포격", "작은 포격 4발이 둘레에 떨어짐" }, new[] { "끝 폭발", "채찍 끝이 터짐" }, new[] { "웜홀", "삼킨 잔해를 출구에서 탄환으로" },
            new[] { "초신성 씨앗", "부서진 잔해를 먹고 커져 고리 폭발" }, new[] { "포대 증설", "포대 +1 · 사라질 때 폭발" }, new[] { "시간 정지장", "잔해를 멈추고 풀릴 때 덤 피해" }, new[] { "이중 방출", "한 번에 두 줄" } };
        public static bool GearHasSpecial(int kind) => kind >= 0 && kind < GearSpecial.Length;
        public static string GearSpecialName(int kind) => GearHasSpecial(kind) ? Loc.T(GearSpecial[kind][0]) : "";
        public static string GearSpecialText(int kind) => GearHasSpecial(kind) ? Loc.T(GearSpecial[kind][1]) : "";
        /// <summary>전설 주포를 이 강화까지 올리면 붙는 한 줄 (각성 효과 ×2)</summary>
        public static string GearCoreText => Loc.T("+10 강화 · 각성 효과 ×2");
        /// <summary>11-23 D 임시값 — 주포 · 보조 무기 강화 칸(c_pow · c_spd · c_rad · c_crit · c_double · m2_* · k_claw · i_claw)을 스킬에서 뺐더니 장비 옵션 줄만으론 봇이 400판 넘게 못 깼다(판당 수입 1/200). 그래서 이 칸들의 단계를 「행성 진행에 따라 저절로」 준다 (옛 규칙으로 행성마다 다 샀을 때와 같은 단계 · 돈은 안 듦). false 면 0 (장비로만)</summary>
        public static bool SkillAutoPower = true;
        static readonly HashSet<string> AutoPowerIds = new HashSet<string> { "c_pow", "c_spd", "c_rad", "c_crit", "c_double", "m2_pow", "m2_rate", "m2_lens", "k_claw", "i_claw", "c_final" };
        static volatile Dictionary<string, int[]> autoLvTab;
        int autoPl = -1, autoZ;
        static Dictionary<string, int[]> BuildAutoLv()
        {
            var tab = new Dictionary<string, int[]>();
            foreach (var id in AutoPowerIds)
            {
                int i = NodeIx[id]; var t = new int[LastRank + 1];
                for (int z = 0; z <= LastRank; z++) { int lv = 0; while (lv < Nodes[i].max && PurchaseZone(i, lv) <= z) lv = PurchaseLevelAt(i, lv); t[z] = lv; }
                tab[id] = t;
            }
            return tab;
        }
        int AutoLv(string id)
        {
            if (autoPl != S.planets) { autoPl = S.planets; autoZ = ZoneOpen; }
            var tab = autoLvTab; if (tab == null) autoLvTab = tab = BuildAutoLv();
            return tab[id][Math.Min(autoZ, LastRank)];
        }
        public static double GearLevelGrow = 1.15;   // 11-20 아이템 레벨마다 기본 위력 곱 (직선 GearLevelK 위에 · 늦은 행성 장비가 옛 스킬 창 각성 · 강화만큼 커지게)
        public double GearBase(GearItem item) => item == null ? 1 : (1 + GearLevelK * (item.level - 1)) * Math.Pow(GearLevelGrow, item.level - 1) * Math.Max(1, item.breakPower) * (1 + GearEnhanceK * item.enhance);
        public double GearMainDamage => GearLineSum(GearMain, "dmg");
        public double GearMainPower => GearMain == null ? 1 : GearMainPowerOf(GearMain);
        /// <summary>주포 장비 item 을 끼웠을 때 위력 (지금 주포 GearMainPower · 바꿀 후보 GearUpgradeOver 공용) — 종류별 배수는 화성 뒤부터 서서히 (첫 회사 초반 파산을 건드리지 않게)</summary>
        double GearMainPowerOf(GearItem item) => GearBase(item) * (1 + GearLineSum(item, "dmg")) * (1 + (GearFormK[Math.Min(5, Math.Max(0, item.kind))] - 1) * Math.Min(1, Math.Max(0, (ZoneOpen - 2) / 6.0)));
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
            if (GearStoredCount >= GearCapacity)
            {   // 11-23 가득 차면 제일 약한 안 낀 · 안 잠근 장비를 자동 분해해 자리를 만든다 (고를 것 없으면 새 장비를 재료로)
                var weak = GearWeakestStored();
                if (weak == null) { S.gearMat += GearMatOf(item); Audit("gear_autosalvage", 0, "new"); return; }
                S.gear.Remove(weak); S.gearMat += GearMatOf(weak); Audit("gear_autosalvage", 0, weak.id.ToString());
            }
            S.gear.Add(item);
        }
        GearItem GearWeakestStored()
        {
            GearItem weak = null;
            foreach (var item in S.gear)
            {
                if (item.locked || Array.IndexOf(S.gearEquipped, item.id) >= 0) continue;
                if (weak == null || item.rarity < weak.rarity || item.rarity == weak.rarity && GearScore(item) < GearScore(weak)) weak = item;
            }
            return weak;
        }
        /// <summary>옛 저장의 대기함 장비와 끝내지 못한 재련을 정리 (불러올 때 한 번)</summary>
        void GearFlushLegacy()
        {
            if (S.gearReforgeId != 0) { S.cash += GearCashBase * 0.35 * (1 + (GearById(S.gearReforgeId)?.rarity ?? 0)); S.gearReforgeId = 0; S.gearReforgeLine = 0; S.gearReforgeValue = 0; }
            if (S.gearInbox.Count == 0) return;
            var list = new List<GearItem>(S.gearInbox); S.gearInbox.Clear();
            foreach (var item in list) GearReceive(item);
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
            if (!GearFits(item, slot)) return false;   // 칸 규칙은 GearFits 한 곳 (끌어 놓기 화면 · 봇과 같다)
            var old = GearAt(slot); int from = Array.IndexOf(S.gearEquipped, id);
            bool swap = from >= 0 && from != slot && old != null && old != item && GearFits(old, from);   // 11-21 낀 보조끼리 칸 옮기기 = 맞바꾸기 (밀린 것이 보관함 100칸을 넘겼다)
            if (from >= 0 && from != slot && old != null && old != item && !swap && GearStoredCount >= GearCapacity) return false;
            if (carryEnhance && !swap && old != null && old != item && old.enhance > 0 && old.enhance - 2 > item.enhance)
            {
                item.enhance = Math.Max(item.enhance, Math.Max(0, old.enhance - 2));
                old.enhance = 0;
            }
            for (int s = 0; s < S.gearEquipped.Length; s++) if (S.gearEquipped[s] == id) S.gearEquipped[s] = 0;
            S.gearEquipped[slot] = id; item.isNew = false;
            if (swap) S.gearEquipped[from] = old.id;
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
        public int GearNewCount { get { int n = 0; foreach (var item in S.gear) if (item.isNew) n++; return n; } }
        public bool GearFits(GearItem item, int slot)
        {
            if (item == null || slot < 0 || slot >= 9) return false;
            if (item.kind < GearSubFirst) return slot == 0;
            if (item.kind < GearPartFirst)
            {
                if (slot < 1 || slot > WeaponMax) return false;
                for (int s = 1; s <= 3; s++) { var other = GearAt(s); if (s != slot && other != null && other != item && other.kind == item.kind) return false; }   // 11-21 자기 자신은 빼고 셈 (다른 빈 칸으로 옮기기)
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
                return GearMainPowerOf(item) - GearMainPower;
            }
            if (item.kind >= GearPartFirst) return GearScore(item) - GearScore(GearAt(item.kind - 9));
            var same = GearSub(GearSubWeapon[item.kind - GearSubFirst]);
            if (same != null) return GearScore(item) - GearScore(same);
            return 0;
        }
        public double GearCashBase => Math.Max(50, Math.Max(S.runAvg, ShopBase)) * GearPriceK;
        public double GearBoxPrice => GearCashBase * 0.55;   // 상자는 1개짜리만 (11-23)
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
        public GearItem GearDraw()
        {
            double price = GearBoxPrice;
            if (!GearWorkshopOpen || R == null || !R.over || S.cash < price) return null;
            S.cash -= price; Spend.shop += price; Audit("gear_box", -price, "1");
            var item = GearCreate(GearRandom(GearNames.Length), GearRollRarity());
            GearReceive(item);
            return item;
        }
        public double GearEnhancePrice(GearItem item) => item == null || item.enhance >= 10 ? 0 : GearCashBase * (0.10 + 0.04 * item.enhance) * (1 + GearEnhRarK * item.rarity);
        public int GearEnhanceMat(GearItem item) => item == null || item.enhance >= 10 ? 0 : GearEnhMatBase + GearEnhMatStep * item.enhance;
        /// <summary>강화 가능 여부 — 0 가능 · 1 최대 · 2 돈 부족 · 3 재료 부족 · 4 아직 안 열림</summary>
        public int GearEnhanceBlock(GearItem item)
        {
            if (item == null || !GearWorkshopOpen) return 4;
            if (item.enhance >= 10) return 1;
            if (S.cash < GearEnhancePrice(item)) return 2;
            return S.gearMat < GearEnhanceMat(item) ? 3 : 0;
        }
        /// <summary>누르면 오른다 (실패 없음) — 돈과 재료를 낸다</summary>
        public bool GearEnhance(int id)
        {
            var item = GearById(id);
            if (GearEnhanceBlock(item) != 0) return false;
            double price = GearEnhancePrice(item); S.cash -= price; Spend.shop += price; S.gearMat -= GearEnhanceMat(item);
            item.enhance++;
            Audit("gear_enhance", -price, item.id.ToString());
            return true;
        }
        public int GearMatOf(GearItem item) => item == null ? 0 : GearMatByRarity[Math.Max(0, Math.Min(3, item.rarity))];
        /// <summary>고른 장비를 분해해 재료로 (끼었거나 잠긴 것이 있으면 아무것도 안 함) · 받은 재료 수 (0 = 못 함)</summary>
        public int GearSalvage(params int[] ids)
        {
            if (!GearWorkshopOpen || ids == null || ids.Length == 0) return 0;
            var seen = new HashSet<int>(); int mat = 0;
            foreach (int id in ids)
            {
                var item = GearById(id);
                if (item == null || item.locked || Array.IndexOf(S.gearEquipped, id) >= 0 || !seen.Add(id)) return 0;
                mat += GearMatOf(item);
            }
            foreach (int id in ids) S.gear.Remove(GearById(id));
            S.gearMat += mat; Audit("gear_salvage", 0, ids.Length + "/" + mat);
            return mat;
        }
        /// <summary>같은 칸 종류에 낀 것이 있고 그것보다 약한지 (낀 것이 없으면 비교할 게 없어 false)</summary>
        public bool GearWeakerThanWorn(GearItem item)
        {
            if (item == null || Array.IndexOf(S.gearEquipped, item.id) >= 0) return false;
            if (item.kind < GearSubFirst) return GearMain != null && GearMainPowerOf(item) < GearMainPower - 1e-9;
            var worn = item.kind >= GearPartFirst ? GearAt(item.kind - 9) : GearSub(GearSubWeapon[item.kind - GearSubFirst]);
            return worn != null && GearScore(item) < GearScore(worn) - 1e-9;
        }
        /// <summary>한 번에 분해 대상 — 안 끼고 안 잠그고 같은 칸에 낀 것보다 약한 것 (개수 · 재료)</summary>
        public List<GearItem> GearBulkList()
        {
            var list = new List<GearItem>();
            foreach (var item in S.gear) if (!item.locked && GearWeakerThanWorn(item)) list.Add(item);
            return list;
        }
        public int GearBulkMat(List<GearItem> list) { int m = 0; foreach (var item in list) m += GearMatOf(item); return m; }
        public int GearSalvageBulk()
        {
            var list = GearBulkList(); if (list.Count == 0) return 0;
            var ids = new int[list.Count]; for (int i = 0; i < ids.Length; i++) ids[i] = list[i].id;
            return GearSalvage(ids);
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
            if (target < 0) { GearReceive(chosen); S.gearChoices.Clear(); Audit("gear_choice", 0, chosen.id.ToString()); return true; }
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
            if (orbit != OKuiper && orbit != OOort) return;
            int rarity = GearRand() < 0.35 ? 3 : 2;
            GearGot(GearCreate(GearMain?.kind ?? GearRandom(GearMainCount), rarity));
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
        /// <summary>11-23 이번 판에 얻은 장비 (결산 「얻은 것」 줄) · 판 시작에 비움 · 저장 안 함</summary>
        public readonly List<GearItem> RunGot = new List<GearItem>();
        void GearGot(GearItem item) { if (item == null) return; GearReceive(item); RunGot.Add(item); }
        public void GearReward(int minRarity = 0, int forcedKind = -1, string source = null)
        {
            int rarity = Math.Max(minRarity, GearRollRarity());
            GearGot(GearCreate(forcedKind >= 0 ? forcedKind : GearRandom(GearNames.Length), rarity));
            if (source != null) Audit(source);
        }
        GearItem GearMakeRunDrop()
        {
            int kind = GearRandom(GearNames.Length), rarity = GearRollRarity();
            if (M.company == 1 && S.runs == 3) { uint u = unchecked((uint)S.gearSeed); kind = (u & 1) == 0 ? GearMain?.kind ?? 0 : GearPartFirst + (int)(u % 5); rarity = Math.Min(1, rarity); }   // 첫 회사 3번째 판은 주포 · 부품 (낮은 등급)
            return GearCreate(kind, rarity);
        }
        void GearTryRunDrop(double chance)
        {   // 관문 · 금고가 판 끝 보장 드롭 위에 더 얹는다 (합쳐 GearDropMax 개까지)
            if (R == null || R.clean || M.endless || S.gearDrops.Count >= GearDropMax - GearRunBase) return;
            if (GearRand() >= chance) return;
            S.gearDrops.Add(GearMakeRunDrop());
        }
        void GearSettleRunDrops()
        {
            LastGearRunDrops.Clear();
            if (!R.clean && !M.endless) S.gearDrops.Insert(0, GearMakeRunDrop());   // 판을 끝내면 최소 GearRunBase 개 (지금은 1)
            foreach (var item in S.gearDrops) GearGot(item);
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
            if (dmgCat <= 0) return GearLineSum(GearMain, key);
            return GearLineSum(GearSub(dmgCat), key);
        }
        public double GearWeaponLine(int weapon, string key) => GearLineSum(GearSub(weapon), key);
        public double GearValueBonus
        {
            get
            {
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
    }
}
