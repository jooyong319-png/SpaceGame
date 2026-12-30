using System;

namespace SalvageRun.Orbit.Sim
{
    public enum KeepsakeEffect
    {
        Crit, Value, Salvo, Density, Impact, Power, Consumption, Auto, CriticalDamage,
        DoubleShot, Reach, FireRate, Tank, DroneSpeed, Pull, StartAuto, Count
    }

    // Indices are permanent save IDs, independent of sorting and of the current ship.
    public sealed class Keepsake
    {
        readonly string ko, en, goalKo, goalEn;
        public readonly int price, amount, endlessFloor;
        public readonly KeepsakeEffect effect;
        public string Name => Loc.En ? en : ko;
        public string Goal => Loc.En ? goalEn : goalKo;
        public bool Award => price == 0;

        public Keepsake(string ko, string en, KeepsakeEffect effect, int amount, int price,
            string goalKo = "", string goalEn = "", int endlessFloor = 0)
        {
            this.ko = ko; this.en = en; this.effect = effect; this.amount = amount;
            this.price = price; this.endlessFloor = endlessFloor;
            this.goalKo = endlessFloor > 0 ? $"무한 {endlessFloor}층 보스 처치" : goalKo;
            this.goalEn = endlessFloor > 0 ? $"Beat the floor {endlessFloor} boss" : goalEn;
        }

        static readonly string[] Ko = { "치명타 확률", "고철 가치", "전탄 충전 속도", "잔해 수", "피격 연료 손실", "전체 공격력",
            "기본 연료 소모", "Auto 조준 속도", "치명타 피해", "추가 사격 확률", "드론 사거리", "주포 연사 속도", "최대 연료", "드론 공격 속도", "블랙홀 흡입 범위" };
        static readonly string[] En = { "Critical chance", "Scrap value", "Salvo charge rate", "Debris count", "Fuel lost on hit", "All attack power",
            "Fuel burn", "Auto aim speed", "Critical damage", "Extra shot chance", "Drone range", "Main fire rate", "Fuel capacity", "Drone attack rate", "Black hole range" };
        public static string Stat(KeepsakeEffect e, int value)
        {
            if (e == KeepsakeEffect.StartAuto) return Loc.En ? "Auto from the first sortie" : "첫 출동부터 Auto 사용";
            string unit = e == KeepsakeEffect.Tank ? (Loc.En ? "s" : "초") :
                e == KeepsakeEffect.Crit || e == KeepsakeEffect.CriticalDamage || e == KeepsakeEffect.DoubleShot ? "%p" : "%";
            return (Loc.En ? En : Ko)[(int)e] + " " + (value > 0 ? "+" : "") + value + unit;
        }
        public string Bonus => Stat(effect, amount);
    }

    public sealed partial class SweepSim
    {
        public const int FirstSortiePlantId = 16;
        public const int AutoBadgeId = 32;
        public static readonly Keepsake[] Keepsakes = {
            new Keepsake("황동 망원경","Brass telescope",KeepsakeEffect.Crit,5,6),
            new Keepsake("복고양이","Lucky cat",KeepsakeEffect.Value,8,4),
            new Keepsake("단파 라디오","Shortwave radio",KeepsakeEffect.Salvo,8,4),
            new Keepsake("지구 스노우볼","Earth globe",KeepsakeEffect.Density,10,6),
            new Keepsake("초대 헬멧","First helmet",KeepsakeEffect.Impact,-10,4),
            new Keepsake("꼬마 로켓","Tiny rocket",KeepsakeEffect.Power,5,6),
            new Keepsake("토성 고리","Saturn ring",KeepsakeEffect.Consumption,-3,5),
            new Keepsake("포켓 게임기","Pocket game",KeepsakeEffect.Auto,10,4),
            new Keepsake("버섯구름","Mushroom cloud",KeepsakeEffect.CriticalDamage,50,5),
            new Keepsake("쌍주사위","Twin dice",KeepsakeEffect.DoubleShot,3,5),
            new Keepsake("접시 비행선","Flying saucer",KeepsakeEffect.Reach,12,4),
            new Keepsake("번개 날개","Lightning wings",KeepsakeEffect.FireRate,5,5),
            new Keepsake("황금 우주인","Gold astronaut",KeepsakeEffect.CriticalDamage,30,0,endlessFloor:75),
            new Keepsake("깨진 왕관","Split crown",KeepsakeEffect.Power,10,0,endlessFloor:100),
            new Keepsake("청동 트로피","Bronze cup",KeepsakeEffect.Power,3,0,endlessFloor:10),
            new Keepsake("은빛 주사위","Silver die",KeepsakeEffect.Crit,3,0,endlessFloor:25),
            new Keepsake("고 영감의 화분","Ko's plant",KeepsakeEffect.Tank,1,0,"첫 출동 마치기","Finish your first sortie"),
            new Keepsake("정비 로봇","Repair bot",KeepsakeEffect.DroneSpeed,8,0,"한 함선에서 살 수 있는 스킬 전부 구매","Max all available skills on a ship"),
            new Keepsake("빨간 머그","Red mug",KeepsakeEffect.Tank,2,0,"보스에게 맞고 같은 출동에서 보스 처치","Take a hit and defeat the boss in that sortie"),
            new Keepsake("병 속의 배","Ship in a bottle",KeepsakeEffect.Consumption,-2,0,"태양권 계면 관문 돌파","Clear the heliopause gate"),
            new Keepsake("황금 로켓","Gold rocket",KeepsakeEffect.Density,10,0,endlessFloor:50),
            new Keepsake("구조된 고양이","Rescue cat",KeepsakeEffect.Value,4,0,"한 번에 50연쇄 달성","Build a chain of 50"),
            new Keepsake("무사 귀환 부적","Safe return",KeepsakeEffect.Impact,-5,0,"피격 없이 보스 처치","Beat a boss without taking a hit"),
            new Keepsake("성간 해파리","Star jelly",KeepsakeEffect.Pull,8,0,"성간 공간에서 출동 마치기","Finish an interstellar sortie"),
            new Keepsake("첫 공전 패치","First orbit",KeepsakeEffect.FireRate,2,0,"지구 관문 돌파","Clear the Earth gate"),
            new Keepsake("화성 원정대","Mars crew",KeepsakeEffect.Reach,5,0,"화성 관문 돌파","Clear the Mars gate"),
            new Keepsake("방송 사고","Off air",KeepsakeEffect.Impact,-5,0,"첫 게임 오버","First game over"),
            new Keepsake("헤엄치는 별","Star koi",KeepsakeEffect.Density,5,0,"잔해 누적 100만 개 파괴","Break 1,000,000 debris"),
            new Keepsake("첫 출근 사진","First day",KeepsakeEffect.Value,2,0,"보스 공격을 한 번 맞아 보기","Get hit by a boss attack"),
            new Keepsake("고향","Home",KeepsakeEffect.Crit,1,0,"한 출동에서 패턴 3회 저지 후 보스 처치","Stop 3 patterns and beat the boss in one sortie"),
            new Keepsake("기항지 핀 세트","Port pins",KeepsakeEffect.DoubleShot,2,0,"모든 관문 돌파","Clear all gates"),
            new Keepsake("시청자 전구","Fan lights",KeepsakeEffect.Salvo,5,0,"첫 시즌 방송 종료","Finish a season"),
            new Keepsake("자동 조종 배지","Autopilot badge",KeepsakeEffect.StartAuto,1,8)
        };

        readonly int[] gear = new int[(int)KeepsakeEffect.Count];
        public int KeepsakeBonus(KeepsakeEffect stat) => gear[(int)stat];
        double Factor(KeepsakeEffect stat) => 1 + gear[(int)stat] * .01;
        public double KeepsakePower => Factor(KeepsakeEffect.Power);
        public double AutoAimFactor => Factor(KeepsakeEffect.Auto);
        public double BaseBurnFactor => Factor(KeepsakeEffect.Consumption);
        public double DoubleShotChance => .1 * EffectLevel("c_double") + Part("dbl") + .01 * KeepsakeBonus(KeepsakeEffect.DoubleShot);
        public double MainRateFactor => Factor(KeepsakeEffect.FireRate);
        // Round small hits probabilistically. Leave RNG untouched with no damage bonuses.
        int BoostHit(int damage) => damage <= 0 || KeepsakeBonus(KeepsakeEffect.Power) == 0 ? damage :
            RoundP(Math.Min(int.MaxValue, damage * KeepsakePower));

        public int BestClearedFloor => Math.Max(0, M.bestDepth - 1);
        public int TapeBalance => Math.Max(0, M.earnedTapes - M.spentTapes);
        // Indexed by cleared gates this season, not boss identity. One full clear buys
        // two premium items or three inexpensive ones. Saved tapes carry over.
        static readonly int[] GateTapeAwards = { 1, 4, 4, 5, 6, 7, 8, 9, 10, 10, 11, 11, 12 };
        public const int FirstLossMinimum = 4, TapesPerEndlessBossFloor = 2;
        bool FinalResult => RecapReady || (M.won && !M.awaitingSignOff);
        public bool TapeShopOpen => R.over && S.tapesSettled && FinalResult;

        void RestoreTapeAccount(int savedVersion)
        {
            if (savedVersion < 53)
            {
                // Freeze the previous build's displayed balance exactly once. It used lifetime
                // sorties and the highest floor, neither of which pays out in the new system.
                int legacy = M.tapes + (M.totalRuns > 0 ? 2 : 0) + M.totalRuns / 5
                    + Math.Min(11, M.bestZone) + (M.legend > 0 ? 1 : 0) + BestClearedFloor / 5;
                M.earnedTapes = Math.Max(M.spentTapes, legacy);
            }
            SettleTapes();
        }

        void SettleTapes()
        {
            if (!FinalResult || S.tapesSettled) return;
            // A season and the following endless challenge are separate. The latter only
            // pays for this climb, never for the season's gates or an old record.
            int reward;
            if (M.endless) reward = EndlessTapeReward;
            else if (M.won) reward = GateTapeAwards[GateNames.Length];
            else reward = Math.Max(GateTapeAwards[Frontier], OwnsKeepsake(26) ? 0 : FirstLossMinimum);
            S.tapesSettled = true;
            S.tapeReward = reward;
            M.earnedTapes += reward;
        }

        public bool SignOff()
        {
            if (!M.won || !M.awaitingSignOff || !R.over) return false;
            M.awaitingSignOff = false;
            SettleTapes();
            CheckKeepsakes();
            return true;
        }
        static bool ValidKeepsake(int id) => id >= 0 && id < Keepsakes.Length;
        public bool OwnsKeepsake(int id) => ValidKeepsake(id) && (M.keepsakes & (1L << id)) != 0;
        public bool Wearing(int id) => OwnsKeepsake(id) && (M.wornKeepsakes & (1L << id)) != 0;
        public int WornCount { get; private set; }
        public int CollectionCount { get; private set; }
        public bool HasNewKeepsakes => (M.freshKeepsakes & M.keepsakes) != 0;
        public bool NewKeepsake(int id) => OwnsKeepsake(id) && (M.freshKeepsakes & (1L << id)) != 0;
        void CountKeepsakes()
        {
            Array.Clear(gear,0,gear.Length);
            CollectionCount = WornCount = 0;
            M.wornKeepsakes &= M.keepsakes;
            M.freshKeepsakes &= M.keepsakes;
            for (int i=0; i<Keepsakes.Length; i++)
            {
                if (OwnsKeepsake(i)) CollectionCount++;
                if (!Wearing(i)) continue;
                WornCount++;
                var item = Keepsakes[i];
                gear[(int)item.effect] += item.amount;
            }
        }

        bool CanDecorate => TapeShopOpen || (R.over && !S.dead && !M.won && S.main >= 0);
        public bool BuyKeepsake(int id)
        {
            if (!TapeShopOpen || !ValidKeepsake(id) || OwnsKeepsake(id)) return false;
            var item = Keepsakes[id];
            if (item.Award || item.price > TapeBalance) return false;
            M.spentTapes += item.price;
            M.keepsakes |= 1L << id;
            return EquipKeepsake(id,true);
        }
        public bool EquipKeepsake(int id, bool equip)
        {
            if (!CanDecorate || !OwnsKeepsake(id) || Wearing(id)==equip) return false;
            long bit = 1L << id;
            M.wornKeepsakes = equip ? M.wornKeepsakes | bit : M.wornKeepsakes & ~bit;
            M.freshKeepsakes &= ~bit;
            CountKeepsakes();
            if (!TapeShopOpen && Keepsakes[id].effect == KeepsakeEffect.Density) Preview();
            return true;
        }
        public bool WearCollection()
        {
            if (!CanDecorate || M.wornKeepsakes == M.keepsakes) return false;
            int oldDensity = KeepsakeBonus(KeepsakeEffect.Density);
            M.wornKeepsakes = M.keepsakes;
            M.freshKeepsakes = 0;
            CountKeepsakes();
            if (!TapeShopOpen && KeepsakeBonus(KeepsakeEffect.Density) != oldDensity) Preview();
            return true;
        }

        bool FullyUpgraded()
        {
            foreach (string key in CommonSkills)
            {
                int i=NodeIx[key];
                if (!Retired(i) && !OtherShipNode(i) && SkillLevel(i)<Nodes[i].max) return false;
            }
            for (int route=0;route<SkillRoutes.Length;route++)
                foreach (var step in RouteSteps(route))
                    // Taking one path permanently excludes its sibling until the player refunds.
                    if (S.lv[step.stat]<step.level && !RouteBranchBlocked(step.stat)) return false;
            return true;
        }
        // Grant to storage. Do not silently change the loadout when an old save is loaded.
        void CheckKeepsakes(SweepRun finished = null)
        {
            long before = M.keepsakes;
            void Grant(int id,bool earned) { if (earned) M.keepsakes |= 1L << id; }
            int cleared = BestClearedFloor;
            for (int id=0; id<Keepsakes.Length; id++)
            {
                int floor = Keepsakes[id].endlessFloor;
                if (floor > 0) Grant(id, cleared >= floor);
            }
            Grant(FirstSortiePlantId,M.totalRuns>=1); Grant(17,!OwnsKeepsake(17) && FullyUpgraded());
            bool wonFight=finished?.launchGate != null && finished.launchGate.dead;
            bool hit=finished!=null && finished.lostToBoss>0;
            Grant(18,wonFight && hit); Grant(19,M.bestZone>=11);
            Grant(21,M.bestChain>=50);
            Grant(22,finished?.launchGate != null && finished.launchGate.dead && finished.lostToBoss<=0);
            Grant(23,finished!=null && finished.launchOrbit==OrbitOrder[11] || M.legend>0 || M.cleanReady);
            Grant(24,M.bestZone>=1); Grant(25,M.bestZone>=3);
            Grant(26,S.dead || M.lastFail>=0 || M.history.Exists(h=>h!=null && !h.won));
            Grant(27,M.broken>=1000000); Grant(28,hit);
            Grant(29,wonFight && Boss.successes>=3); Grant(30,M.cleanReady || M.legend>0 || M.endless);
            Grant(31,M.legend>0 && !M.awaitingSignOff);
            M.freshKeepsakes |= M.keepsakes & ~before;
            CountKeepsakes();
        }
    }
}
