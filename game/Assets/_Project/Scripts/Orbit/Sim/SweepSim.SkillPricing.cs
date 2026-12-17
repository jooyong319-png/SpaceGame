using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // Per-level base prices. Planet pacing and route progression are applied below.
        static readonly Dictionary<string, double[]> BasePrices = new Dictionary<string, double[]>
        {
            { "c_pow", new double[] { 25, 130, 5500 } },
            { "c_rad", new double[] { 55, 240 } },
            { "c_fuel", new double[] { 42, 300, 3500 } },
            { "e_val", new double[] { 250, 8000, 400000 } },
            { "o_wide", new double[] { 140, 420, 5000, 7500, 11000 } },
            { "auto_pilot", new double[] { 900000 } },
            { "auto_speed", new double[] { 1700000 } },
            { "auto_scan", new double[] { 3000000 } },
            { "auto_cluster", new double[] { 11500000 } },
            { "auto_value", new double[] { 24000000 } },
            { "auto_boss", new double[] { 17500000 } },
            { "auto_volley", new double[] { 28500000 } },
            { "auto_fuel", new double[] { 12500000 } },
            { "auto_hazard", new double[] { 95000000 } },
            { "prep_runs", new double[] { 6000000, 70000000 } },
            { "boss_runs", new double[] { 8000000 } },
            { "d_n", new double[] { 6500, 18000, 180000 } },
            { "d_spd", new double[] { 10000, 90000 } },
            { "d_reach", new double[] { 60000 } },
            { "d_grade", new double[] { 350000, 800000 } },
            { "d_king", new double[] { 1800000 } },
            { "b_n", new double[] { 35000 } },
            { "b_pr", new double[] { 100000, 350000 } },
            { "b_br", new double[] { 200000, 650000 } },
            { "bh_pull", new double[] { 320000 } },
            { "bh_ready", new double[] { 180000 } },
            { "b_after", new double[] { 700000 } },
            { "n_seed", new double[] { 220000 } },
            { "n_rate", new double[] { 600000, 1500000 } },
            { "n_feed", new double[] { 1000000 } },
            { "n_blast", new double[] { 2200000, 3500000, 5500000 } },
            { "nova_early", new double[] { 8000000 } },
            { "n_twin", new double[] { 14000000 } },
            { "w_laser", new double[] { 1800 } },
            { "moon_laser_power", new double[] { 6000 } },
            { "moon_laser_width", new double[] { 7500 } },
            { "laser_cycle", new double[] { 18000 } },
            { "w_laser_u", new double[] { 100000, 300000, 900000 } },
            { "laser_pair", new double[] { 1800000 } },
            { "w_laser_a", new double[] { 3500000 } },
            { "w_rail", new double[] { 108000000 } },
            { "w_rail_u", new double[] { 180000000, 280000000, 420000000 } },
            { "rail_cycle", new double[] { 600000000 } },
            { "rail_width", new double[] { 800000000 } },
            { "rail_finish", new double[] { 1100000000 } },
            { "w_rail_a", new double[] { 1800000000 } },
            { "w_orb", new double[] { 540000000 } },
            { "w_orb_u", new double[] { 800000000, 1200000000, 1800000000 } },
            { "orb_fast", new double[] { 2600000000 } },
            { "orb_radius", new double[] { 3800000000 } },
            { "w_orb_b", new double[] { 5500000000 } },
            { "w_orb_a", new double[] { 10000000000 } },
            { "w_mine", new double[] { 2200000 } },
            { "w_mine_u", new double[] { 4000000, 7000000, 12000000 } },
            { "mine_fuse", new double[] { 18000000 } },
            { "mine_stock", new double[] { 12000000 } },
            { "w_mine_b", new double[] { 35000000 } },
            { "w_mine_a", new double[] { 60000000 } },
            { "w_frz", new double[] { 13200000 } },
            { "w_frz_u", new double[] { 22000000, 36000000, 58000000 } },
            { "frost_hold", new double[] { 90000000 } },
            { "frost_brittle", new double[] { 140000000 } },
            { "w_frz_a", new double[] { 240000000 } },
            { "w_clus", new double[] { 900000000 } },
            { "w_clus_u", new double[] { 1400000000, 2100000000, 3200000000 } },
            { "cluster_cycle", new double[] { 4800000000 } },
            { "cluster_radius", new double[] { 7000000000 } },
            { "cluster_target", new double[] { 10500000000 } },
            { "w_clus_a", new double[] { 18000000000 } },
            { "c_spin", new double[] { 500000, 1200000 } },
            { "c_first", new double[] { 1600000 } },
            { "c_crit", new double[] { 2200000, 3000000, 4200000 } },
            { "heat_hold", new double[] { 2000000 } },
            { "f_chainload", new double[] { 7500000 } },
            { "v_volley", new double[] { 2800000, 6000000, 12000000 } },
            { "salvo_charge", new double[] { 18000000, 28000000 } },
            { "salvo_opening", new double[] { 40000000 } },
            { "salvo_duration", new double[] { 65000000 } },
            { "g_echo", new double[] { 35000 } },
            { "g_pierce", new double[] { 65000 } },
            { "g_curtain", new double[] { 140000 } },
            { "fm_c", new double[] { 35000, 90000 } },
            { "fm_speed", new double[] { 250000 } },
            { "fm_lock", new double[] { 450000 } },
            { "fm_x", new double[] { 1500000 } },
            { "path_drone_focus", new double[] { 35000 } },
            { "path_drone_focus_up", new double[] { 70000 } },
            { "path_drone_spread", new double[] { 35000 } },
            { "path_drone_spread_up", new double[] { 70000 } },
            { "path_laser_focus", new double[] { 22000 } },
            { "path_laser_focus_up", new double[] { 65000 } },
            { "path_laser_sweep", new double[] { 22000 } },
            { "path_laser_sweep_up", new double[] { 65000 } },
            { "path_mine_stick", new double[] { 6000000 } },
            { "path_mine_stick_up", new double[] { 10000000 } },
            { "path_mine_chain", new double[] { 6000000 } },
            { "path_mine_chain_up", new double[] { 10000000 } },
            { "path_frost_hold", new double[] { 30000000 } },
            { "path_frost_hold_up", new double[] { 55000000 } },
            { "path_frost_spread", new double[] { 30000000 } },
            { "path_frost_spread_up", new double[] { 55000000 } },
            { "path_salvo_focus", new double[] { 9000000 } },
            { "path_salvo_focus_up", new double[] { 16000000 } },
            { "path_salvo_spread", new double[] { 9000000 } },
            { "path_salvo_spread_up", new double[] { 16000000 } },
        };

        // Typical earnings from a normal run, calibrated against review-loop fixtures.
        public static readonly double[] ReviewedRunIncome = { 150, 3500, 12000, 60000, 350000, 3000000, 20000000, 150000000, 650000000, 1400000000, 3000000000, 6000000000 };

        double CostAt(int stat, int level)
        {
            double price = SkillPrice(stat, level);
            return price >= 0 ? price : LegacyPrice(stat, level);
        }

        static double SkillPrice(int stat, int level)
        {
            string id = Nodes[stat].id;
            double price = BaseSkillPrice(stat, level);
            if (price < 0 || id == "b_n" || Array.IndexOf(CommonSkills, id) >= 0) return price;

            if (Zone[stat] >= 3) price = Math.Ceiling(price * 1.6 / 10) * 10;
            int route = RouteIndex[stat];
            if (route >= 0 && route != 10)
            {
                int slot = RouteBranchSlot(stat);
                int step = RoutePriceStep(route, id, level);
                if (step > 0 || slot >= 0)
                {
                    int offset = slot >= 0 ? 1 + 2 * (slot % 2) : (int)Math.Floor(step * .8);
                    int target = ResearchZones[route] + offset;
                    int last = ReviewedRunIncome.Length - 1;
                    double income = ReviewedRunIncome[Math.Min(last, target)] * Math.Pow(1.6, Math.Max(0, target - last));
                    price = income * (slot >= 0 || step % 2 == 0 ? 1.25 : 1.6);
                }
                else if ((route >= 4 && route <= 8) || route == 11)
                    price = ReviewedRunIncome[ResearchZones[route]] * .9;
                if (level > 0) price = Math.Max(price, SkillPrice(stat, level - 1) * 1.35);
            }
            return Math.Ceiling(Math.Round(price / 10, 6)) * 10;
        }

        static int RoutePriceStep(int route, string id, int level)
        {
            if (route < InterleavedRoutes.Length)
            {
                var steps = InterleavedRoutes[route];
                for (int i = 0; i < steps.Length; i++)
                    if (steps[i].id == id && steps[i].stage == level + 1) return i;
                return 0;
            }

            int index = 0;
            foreach (string key in SkillRoutes[route])
            {
                int stat = NodeIx[key];
                if (RouteBranchSlot(stat) >= 0) continue;
                if (key == id) return index + level;
                index += Tiles(stat);
            }
            return 0;
        }

        static double BaseSkillPrice(int stat, int level)
        {
            string id = Nodes[stat].id;
            if (BasePrices.TryGetValue(id, out var prices) && (id != "o_wide" || level < prices.Length))
                return prices[Math.Min(level, prices.Length - 1)];
            if (Retired(stat) || id.StartsWith("p_", StringComparison.Ordinal)) return -1;

            int zone = id == "o_wide" ? WideZoneForLevel(level + 1) : Zone[stat];
            double income = ReviewedRunIncome[Math.Max(0, Math.Min(ReviewedRunIncome.Length - 1, zone))];
            if (id == "o_wide")
            {
                int local = 0;
                for (int prev = level - 1; prev >= 0 && WideZoneForLevel(prev + 1) == zone; prev--) local++;
                return Math.Ceiling(income * 1.4 * Math.Pow(1.5, local) / 10) * 10;
            }
            double role = id == PlanetBigOne[zone] ? .6 : id.EndsWith("_a", StringComparison.Ordinal) || id == "n_twin" ? 2.2 : 1.05;
            return Math.Ceiling(Math.Round(income * role * Math.Pow(1.8, level) / 10, 3)) * 10;
        }

        public double Cost(int i) => CostAt(i, S.lv[i]);

        public double TileCost(int i)
        {
            if (Infinite(i)) return CostAt(i, S.lv[i]);
            if (NextTile(i) > Tiles(i)) return 0;
            return StageCost(i, S.lv[i], PurchaseLevel(i));
        }

        public double StageCost(int i, int from, int to)
        {
            double cost = 0;
            for (int level = Math.Max(from, S.lv[i]); level < to; level++) cost += CostAt(i, level);
            return cost;
        }

        // Required for legacy save refunds, old part slots and orbit permits.
        public const double CostMul = 4.5;                                   // 💰 09-26 사장님 「아직도 너무 싸」 — 칸 값 전체 배수 (봇으로 맞춤)
        static double FormerKeyPrice(int i)
        {
            var par = Layout[Nodes[i].id].par;
            return 3 * EffFirst(NodeIx.TryGetValue(par, out int near) ? near : Math.Max(0, i - 1));   // 임시값
        }
        double LegacyPrice(int i, int l)
        {
            if (InPlanetBox(i)) return Math.Ceiling(PlanetRunIncome[Zone[i]] * (Zone[i] == 0 ? 0.3 : BoxPriceK) * BoxRoleK(i) * IntroPrice(i, l) * (1 + (Zone[i] == 0 ? 4.0 : 0.75) * Math.Max(0, ChainStep[i])) * Math.Pow(LevelK, Math.Min(l, 2)) * Math.Pow(LateLevelK, Math.Max(0, l - 2)) * (1 - 0.10 * Lv("e_used")));
            if (IsFinish(Nodes[i].id) && l == 0) return Math.Max(Math.Ceiling(FinishSideCost(i) * 0.6), HasChain(i) && ChainParentIndex(i) >= 0 ? Math.Ceiling(CostAt(ChainParentIndex(i), 0) * 1.15) : 0);   // 임시값
            var n = Nodes[i]; int k = LevelTile(i, l); int z = ChainOf != null && ChainOf[i] >= 0 ? Zone[i] : ZoneNeed(i) ? TileZone(i, k) : Math.Min(ZoneOpen, ZoneCostK.Length - 1);
            return Math.Ceiling(LegacyBoxCostAdj[Math.Max(0, Math.Min(11, Zone[i]))] * CostMul * ZoneCostK[z] * (chainFirst != null && ChainOf[i] >= 0 ? chainFirst[i] : FormerKeyNodes.Contains(n.id) ? FormerKeyPrice(i) : EffFirst(i)) * Math.Pow(n.mult, l) * (1 - 0.10 * Lv("e_used")) * (n.id == "c_pow" && l < 3 ? PowEarlyK : 1) * (n.branch == "drone" ? DroneCostK : n.branch == "bh" || n.branch == "nova" ? BhCostK : 1));   // 임시값
        }
        public static readonly double[] PlanetRunIncome = { 98, 20000, 60000, 5000000, 30000000, 2.847e+08, 1.079e+09, 3.646e+09, 6.784e+10, 7.02e+11, 2.094e+12, 5.198e+12 };
        public static double BoxPriceK = 0.5, LevelK = 3.2, LateLevelK = 1.15;
        // New systems are affordable to try; later stages retain their full saving target.
        static double IntroPrice(int i, int level) => level != 0 ? 1 : Nodes[i].id == "b_n" ? .04 : Nodes[i].id == "d_n" ? .5 : Nodes[i].id == "w_laser" ? .7 : 1;
        bool InPlanetBox(int i) => ChainOf != null && ChainOf[i] >= 0 && (HasChain(i) || ShipOfNode(Nodes[i].id) >= 0);
        static double[] boxRoles;
        double BoxRoleK(int i)
        {
            if (boxRoles == null)
            {
                boxRoles = new double[NodeCount];
                for (int j = 0; j < NodeCount; j++) if (InPlanetBox(j)) boxRoles[j] = ComputeBoxRoleK(j);
            }
            return boxRoles[i];
        }
        double ComputeBoxRoleK(int i)
        {
            string id = Nodes[i].id; int z = Zone[i];
            if (id == PlanetBigOne[z]) return 1.0;   // 임시값
            if (id == PlanetBigTwo[z]) return 1.6;   // 임시값
            var chain = PlanetChains[ChainOf[i]];
            if (chain.fork >= 0 && ChainStep[i] == 0 && ForkFirstZone(chain.fork) == z) return chain.fork == 4 || chain.fork == 5 ? 0.8 : 1.3;   // 임시값
            int one = NodeIx[PlanetBigOne[z]], two = NodeIx[PlanetBigTwo[z]];
            int firstFork = int.MaxValue;
            for (int j = 0; j < NodeCount; j++) if (InPlanetBox(j) && Zone[j] == z && ForkOf(j) >= 0 && ForkFirstZone(ForkOf(j)) == z) firstFork = Math.Min(firstFork, ChainOf[j]);
            int phase = ChainOf[i] < ChainOf[one] || ChainOf[i] == ChainOf[one] && ChainStep[i] < ChainStep[one] ? 0 : ChainOf[i] < firstFork ? 1 : 2;
            if (ChainOf[i] == ChainOf[two] && ChainStep[i] < ChainStep[two]) phase = 2;
            int rank = 0, count = 0;
            for (int j = 0; j < NodeCount; j++)
            {
                if (!InPlanetBox(j) || Zone[j] != z || BigNodes.Contains(Nodes[j].id)) continue;
                int p = ChainOf[j] < ChainOf[one] || ChainOf[j] == ChainOf[one] && ChainStep[j] < ChainStep[one] ? 0 : ChainOf[j] < firstFork ? 1 : 2;
                if (p != phase) continue;
                count++;
                if (ChainOf[j] < ChainOf[i] || ChainOf[j] == ChainOf[i] && ChainStep[j] <= ChainStep[i]) rank++;
            }
            double start = phase == 0 ? 0 : phase == 1 ? 0.3 : 0.6;   // 임시값
            double span = phase == 0 ? 0.3 : phase == 1 ? 0.3 : 0.4;   // 임시값
            return 0.25 + 0.35 * (start + span * rank / Math.Max(1, count));   // 임시값
        }
        public double FinishSideCost(int i)
        {
            double sum = 0; int f = ForkOf(i), side = SideOf(i);
            if (f >= 0)
                foreach (var id in ForkIds[f][side]) { int j = NodeIx[id]; if (j == i || Retired(j)) continue; for (int l = 0; l < TileLv(j, 1); l++) sum += CostAt(j, l); }
            else
            {
                string id = Nodes[i].id, parent = Layout[id].par;
                while (parent != "R" && NodeIx.TryGetValue(parent, out int j))
                {
                    if (!Retired(j) && !Nodes[j].id.StartsWith("p_")) for (int l = 0; l < TileLv(j, 1); l++) sum += CostAt(j, l);
                    parent = Layout[parent].par;
                }
            }
            return sum;
        }
        public static readonly double[] BoxCostAdj = { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };   // P6-2 부터 안 씀 · 임시값
        static readonly double[] LegacyBoxCostAdj = { 0.02495, 0.9942, 0.16, 0.4083, 2.386, 1.756, 0.0189, 0.03323, 0.8241, 2.728, 0.01177, 4.075 };   // 상자 밖 기존 값 보존 · 임시값
        public static double DroneCostK = 2.5, BhCostK = 2.5;                    // 💰 09-27 밤 사장님 「드론이 센 건 드론 칸 값을, 블랙홀도」 — 드론 · 블랙홀 줄 칸 값 배수
        public static double PowEarlyK = 0.3;
        // 🪜 09-27 밤 사장님 「스킬 찍다가 갑자기 싸지는 구간 — 흡입 반경 1」: 뒤에 붙은 칸 첫 값이 붙은 앞 칸 값보다 쌌다 (134칸 중 40칸).
        //    뒤 칸 첫 값 ≥ 붙은 앞 칸(그 칸 단계) 값 × ChildStepK — 트리를 따라가면 늘 오른다. 빔 위력(초반 할인) · 행성 항로 뒤는 뺀다
        public static double ChildStepK = 1.15;
        static double[] firstEff;
        static double EffFirst(int i)
        {
            if (firstEff == null)
            {
                var fe = new double[Nodes.Length];
                for (int k = 0; k < Nodes.Length; k++) fe[k] = Nodes[k].first;
                for (int pass = 0; pass < 16; pass++)
                    for (int k = 0; k < Nodes.Length; k++)
                    {
                        var n = Nodes[k];
                        if (n.id.StartsWith("p_") || n.branch == "arm" || !Layout.TryGetValue(n.id, out var pl) || pl.par == "R" || pl.par.StartsWith("p_") || pl.par == "c_pow" || pl.tile <= 0 || !NodeIx.ContainsKey(pl.par)) continue;
                        int pi = NodeIx[pl.par]; var pn = Nodes[pi];
                        int a = pl.tile > 1 ? TileLv(pi, pl.tile - 1) : 0, b = TileLv(pi, pl.tile);
                        double pc = 0; for (int l = a; l < b; l++) pc += fe[pi] * ZoneCostK[TileZone(pi, pl.tile)] * Math.Pow(pn.mult, l - a);
                        pc /= ZoneCostK[TileZone(k, 1)];
                        if (fe[k] < pc * ChildStepK) fe[k] = pc * ChildStepK;
                    }
                foreach (var suffix in new[] { "", "_u", "_a", "_e", "_x", "_b", "_be", "_bx" })
                {
                    double max = 0;
                    foreach (var weapon in new[] { "laser", "chain", "vac", "mine", "frz", "clus", "rail", "orb" }) if (NodeIx.TryGetValue("w_" + weapon + suffix, out int wi)) max = Math.Max(max, fe[wi]);
                    foreach (var weapon in new[] { "laser", "chain", "vac", "mine", "frz", "clus", "rail", "orb" }) if (NodeIx.TryGetValue("w_" + weapon + suffix, out int wi)) fe[wi] = max;
                }
                firstEff = fe;
            }
            return firstEff[i];
        }                                    // 🔰 09-27 사장님 「완전 처음이 어렵다 — 빔 위력 1 · 2 칸을 싸게」 (17 · 68 → 6 · 21)
    }
}
