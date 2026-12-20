using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // Final scrap prices per level, independent of the player's wallet and earlier choices.
        // Stagger upgrades across routes so new weapons and mature branches compete for a sortie's earnings.
        static readonly Dictionary<string, double[]> StagePrices = new Dictionary<string, double[]>
        {
            // Common upgrades
            { "c_pow", new double[] { 25, 130, 5_500 } },
            { "c_rad", new double[] { 40, 240 } },
            { "c_fuel", new double[] { 42, 300, 3_500 } },
            { "o_wide", new double[] {
                140, 700, 5_000, 7_500, 11_000,
                170_000, 490_000, 950_000, 1_900_000,
                52_000_000, 125_000_000, 280_000_000, 550_000_000, 1_050_000_000,
                3_450_000_000, 6_650_000_000, 11_000_000_000, 15_200_000_000, 21_000_000_000, 29_200_000_000 } },
            { "e_val", new double[] { 250, 8_000, 400_000 } },
            { "fm_a", new double[] { 7_700, 13_860, 24_950 } },
            { "auto_pilot", new double[] { 900_000 } },
            { "prep_runs", new double[] { 13_000_000, 160_000_000 } },
            { "boss_runs", new double[] { 11_500_000 } },
            { "auto_speed", new double[] { 1_700_000 } },
            { "auto_scan", new double[] { 6_500_000 } },
            { "auto_cluster", new double[] { 44_000_000 } },
            { "auto_value", new double[] { 540_000_000 } },
            { "auto_boss", new double[] { 165_000_000 } },
            { "auto_volley", new double[] { 205_000_000 } },
            { "auto_fuel", new double[] { 110_000_000 } },
            { "auto_hazard", new double[] { 1_580_000_000 } },
            { "o_density", new double[] { 1_850_000, 140_000_000, 1_800_000_000 } },

            // Drones
            { "d_n", new double[] { 6_500, 75_000, 144_000_000 } },
            { "d_spd", new double[] { 19_200, 12_000_000 } },
            { "d_reach", new double[] { 2_000_000 } },
            { "d_grade", new double[] { 375_000_000, 1_300_000_000 } },
            { "d_king", new double[] { 4_600_000_000 } },
            { "path_drone_focus", new double[] { 75_000 } },
            { "path_drone_focus_up", new double[] { 43_000_000 } },
            { "path_drone_spread", new double[] { 75_000 } },
            { "path_drone_spread_up", new double[] { 43_000_000 } },

            // Black holes
            { "b_n", new double[] { 35_000 } },
            { "b_pr", new double[] { 96_000, 90_000_000 } },
            { "b_br", new double[] { 2_350_000, 455_000_000 } },
            { "b_after", new double[] { 4_400_000_000 } },
            { "bh_pull", new double[] { 1_430_000_000 } },
            { "bh_ready", new double[] { 3_600_000_000 } },

            // Supernova
            { "n_seed", new double[] { 460_000 } },
            { "n_rate", new double[] { 5_300_000, 210_000_000 } },
            { "n_feed", new double[] { 32_000_000 } },
            { "n_blast", new double[] { 940_000_000, 3_250_000_000, 5_500_000_000 } },
            { "nova_early", new double[] { 7_000_000_000 } },
            { "n_twin", new double[] { 8_000_000_000 } },

            // One mutually exclusive awakening per route. Both alternatives cost the same.
            { "b_binary", new double[] { 5_000_000_000 } },
            { "b_white", new double[] { 5_000_000_000 } },
            { "n_hyper", new double[] { 9_600_000_000 } },
            { "n_sun", new double[] { 9_600_000_000 } },

            // Laser
            { "w_laser", new double[] { 1_800 } },
            { "w_laser_u", new double[] { 840_000, 24_000_000, 145_000_000 } },
            { "w_laser_a", new double[] { 2_450_000_000 } },
            { "moon_laser_power", new double[] { 5_600 } },
            { "moon_laser_width", new double[] { 15_000 } },
            { "laser_cycle", new double[] { 96_000 } },
            { "laser_pair", new double[] { 455_000_000 } },
            { "path_laser_focus", new double[] { 15_000 } },
            { "path_laser_focus_up", new double[] { 2_300_000 } },
            { "path_laser_sweep", new double[] { 15_000 } },
            { "path_laser_sweep_up", new double[] { 2_300_000 } },

            // Railgun
            { "w_rail", new double[] { 128_000_000 } },
            { "w_rail_u", new double[] { 790_000_000, 3_100_000_000, 7_600_000_000 } },
            { "w_rail_a", new double[] { 17_000_000_000 } },
            { "rail_cycle", new double[] { 11_300_000_000 } },
            { "rail_width", new double[] { 12_950_000_000 } },
            { "rail_finish", new double[] { 14_500_000_000 } },

            // Orbital fire
            { "w_orb", new double[] { 860_000_000 } },
            { "w_orb_u", new double[] { 3_450_000_000, 7_950_000_000, 11_250_000_000 } },
            { "w_orb_a", new double[] { 23_400_000_000 } },
            { "w_orb_b", new double[] { 19_000_000_000 } },
            { "orb_fast", new double[] { 13_750_000_000 } },
            { "orb_radius", new double[] { 15_800_000_000 } },

            // Mines
            { "w_mine", new double[] { 550_000 } },
            { "w_mine_u", new double[] { 5_450_000, 35_000_000, 680_000_000 } },
            { "w_mine_a", new double[] { 12_600_000_000 } },
            { "w_mine_b", new double[] { 8_650_000_000 } },
            { "mine_fuse", new double[] { 1_050_000_000 } },
            { "mine_stock", new double[] { 3_850_000_000 } },
            { "path_mine_stick", new double[] { 14_000_000 } },
            { "path_mine_stick_up", new double[] { 1_180_000_000 } },
            { "path_mine_chain", new double[] { 92_000_000 } },
            { "path_mine_chain_up", new double[] { 2_450_000_000 } },

            // Frost
            { "w_frz", new double[] { 5_900_000 } },
            { "w_frz_u", new double[] { 25_000_000, 480_000_000, 2_850_000_000 } },
            { "w_frz_a", new double[] { 10_900_000_000 } },
            { "frost_hold", new double[] { 3_600_000_000 } },
            { "frost_brittle", new double[] { 7_300_000_000 } },
            { "path_frost_hold", new double[] { 165_000_000 } },
            { "path_frost_hold_up", new double[] { 1_950_000_000 } },
            { "path_frost_spread", new double[] { 550_000_000 } },
            { "path_frost_spread_up", new double[] { 3_850_000_000 } },

            // Cluster shells
            { "w_clus", new double[] { 39_000_000 } },
            { "w_clus_u", new double[] { 570_000_000, 2_170_000_000, 6_050_000_000 } },
            { "w_clus_a", new double[] { 18_000_000_000 } },
            { "cluster_cycle", new double[] { 10_540_000_000 } },
            { "cluster_radius", new double[] { 12_890_000_000 } },
            { "cluster_target", new double[] { 15_600_000_000 } },

            // Primary fire
            { "c_crit", new double[] { 23_000_000, 290_000_000, 1_720_000_000 } },
            { "c_spin", new double[] { 1_700_000, 8_200_000 } },
            { "c_first", new double[] { 3_600_000 } },
            { "f_chainload", new double[] { 7_950_000_000 } },
            { "heat_hold", new double[] { 2_950_000_000 } },

            // Ship-specific weapons
            { "fh_a", new double[] { 7_700, 13_860, 24_950 } },
            { "fh_b", new double[] { 12_600, 22_680, 40_830 } },
            { "fh_c", new double[] { 100_800, 181_440 } },
            { "fh_x", new double[] { 588_000 } },
            { "fm_c", new double[] { 56_000, 144_000 } },
            { "fm_x", new double[] { 2_400_000 } },
            { "g_echo", new double[] { 35_000 } },
            { "g_pierce", new double[] { 65_000 } },
            { "g_curtain", new double[] { 224_000 } },
            { "fm_speed", new double[] { 400_000 } },
            { "fm_lock", new double[] { 720_000 } },

            // Volley
            { "v_volley", new double[] { 6_500_000, 74_000_000, 720_000_000 } },
            { "salvo_charge", new double[] { 1_650_000_000, 5_650_000_000 } },
            { "salvo_opening", new double[] { 10_300_000_000 } },
            { "salvo_duration", new double[] { 11_600_000_000 } },
            { "path_salvo_focus", new double[] { 410_000_000 } },
            { "path_salvo_focus_up", new double[] { 4_050_000_000 } },
            { "path_salvo_spread", new double[] { 640_000_000 } },
            { "path_salvo_spread_up", new double[] { 5_950_000_000 } },

            // Tesla
            { "w_chain", new double[] { 4_400_000 } },
            { "w_chain_u", new double[] { 18_000_000, 360_000_000, 1_800_000_000 } },
            { "w_chain_a", new double[] { 4_100_000_000 } },
        };

        // Freeze the refund basis for saves without a purchase ledger. Only called on migration.
        double UnrecordedPayment(int stat, int owned)
        {
            double[] prices = Nodes[stat].id switch
            {
                "c_pow" => new double[] { 25, 130, 5_500 },
                "c_rad" => new double[] { 55, 240 },
                "c_fuel" => new double[] { 42, 300, 3_500 },
                "c_crit" or "w_chain_u" or "w_frz_u" => new double[] { 4_800_000, 25_000_000, 240_000_000 },
                "d_n" => new double[] { 6_500, 75_000, 32_000_000 },
                "d_spd" => new double[] { 19_200, 3_750_000 },
                "d_reach" => new double[] { 560_000 },
                "d_grade" => new double[] { 25_000_000, 240_000_000 },
                "b_n" or "g_echo" => new double[] { 35_000 },
                "b_pr" => new double[] { 96_000, 4_800_000 },
                "b_br" => new double[] { 437_500, 25_000_000 },
                "o_wide" => new double[] {
                    140, 420, 5_000, 7_500, 11_000,
                    84_000, 126_000, 189_000, 283_500, 28_000_000,
                    42_000_000, 63_000_000, 94_500_000, 141_750_000, 1_960_000_000,
                    2_940_000_000, 4_410_000_000, 6_615_000_000, 9_922_500_000, 14_883_750_000 },
                "e_val" => new double[] { 250, 8_000, 400_000 },
                "w_laser" => new double[] { 1_800 },
                "w_laser_u" => new double[] { 437_500, 4_800_000, 6_480_000 },
                "w_laser_a" or "bh_ready" or "mine_fuse" or "heat_hold" or
                "path_mine_stick_up" or "path_mine_chain_up" => new double[] { 187_500_000 },
                "w_chain" or "fm_x" => new double[] { 2_400_000 },
                "w_chain_a" or "d_king" or "w_mine_b" or "frost_hold" or
                "path_frost_hold_up" or "path_frost_spread_up" or "path_salvo_focus_up" or "path_salvo_spread_up" => new double[] { 812_500_000 },
                "w_mine" => new double[] { 315_000 },
                "w_mine_u" => new double[] { 560_000, 3_750_000, 32_000_000 },
                "w_mine_a" or "nova_early" or "frost_brittle" or "salvo_opening" => new double[] { 2_240_000_000 },
                "w_frz" => new double[] { 2_700_000 },
                "w_frz_a" or "cluster_cycle" or "salvo_duration" => new double[] { 1_750_000_000 },
                "w_clus" => new double[] { 18_000_000 },
                "w_clus_u" => new double[] { 32_000_000, 187_500_000, 1_040_000_000 },
                "w_clus_a" or "rail_width" => new double[] { 9_600_000_000 },
                "w_rail" => new double[] { 135_000_000 },
                "w_rail_u" => new double[] { 240_000_000, 812_500_000, 2_240_000_000 },
                "w_rail_a" or "orb_radius" => new double[] { 15_360_000_000 },
                "v_volley" => new double[] { 2_700_000, 4_800_000, 25_000_000 },
                "fh_a" or "fm_a" => new double[] { 7_700, 13_860, 24_950 },
                "fh_b" => new double[] { 12_600, 22_680, 40_830 },
                "fh_c" => new double[] { 100_800, 181_440 },
                "fh_x" => new double[] { 588_000 },
                "fm_c" => new double[] { 56_000, 144_000 },
                "w_orb" => new double[] { 585_000_000 },
                "w_orb_u" => new double[] { 1_040_000_000, 1_750_000_000, 4_800_000_000 },
                "w_orb_a" => new double[] { 24_576_000_010 },
                "c_spin" => new double[] { 800_000, 1_080_000 },
                "n_seed" => new double[] { 352_000 },
                "n_rate" => new double[] { 560_000, 32_000_000 },
                "n_feed" or "path_drone_focus_up" or "path_drone_spread_up" or "path_mine_stick" or
                "path_mine_chain" => new double[] { 3_750_000 },
                "n_blast" => new double[] { 187_500_000, 1_040_000_000, 1_404_000_000 },
                "n_twin" or "rail_cycle" or "cluster_target" => new double[] { 3_750_000_000 },
                "c_first" or "path_laser_focus_up" or "path_laser_sweep_up" => new double[] { 437_500 },
                "b_after" or "f_chainload" or "mine_stock" => new double[] { 1_040_000_000 },
                "g_pierce" => new double[] { 65_000 },
                "g_curtain" => new double[] { 224_000 },
                "w_orb_b" => new double[] { 12_000_000_000 },
                "moon_laser_power" => new double[] { 5_600 },
                "moon_laser_width" or "path_laser_focus" or "path_laser_sweep" => new double[] { 15_000 },
                "auto_pilot" => new double[] { 900_000 },
                "bh_pull" => new double[] { 240_000_000 },
                "laser_cycle" => new double[] { 96_000 },
                "laser_pair" => new double[] { 32_000_000 },
                "rail_finish" or "orb_fast" => new double[] { 7_500_000_000 },
                "cluster_radius" => new double[] { 4_800_000_000 },
                "fm_speed" => new double[] { 400_000 },
                "fm_lock" => new double[] { 720_000 },
                "salvo_charge" => new double[] { 240_000_000, 812_500_000 },
                "path_drone_focus" or "path_drone_spread" => new double[] { 75_000 },
                "path_frost_hold" or "path_frost_spread" or "path_salvo_focus" or "path_salvo_spread" => new double[] { 25_000_000 },
                "prep_runs" => new double[] { 6_000_000, 70_000_000 },
                "boss_runs" => new double[] { 8_000_000 },
                "auto_speed" => new double[] { 1_700_000 },
                "auto_scan" => new double[] { 3_000_000 },
                "auto_cluster" => new double[] { 11_500_000 },
                "auto_value" => new double[] { 24_000_000 },
                "auto_boss" => new double[] { 17_500_000 },
                "auto_volley" => new double[] { 28_500_000 },
                "auto_fuel" => new double[] { 12_500_000 },
                "auto_hazard" => new double[] { 95_000_000 },
                "o_density" => new double[] { 1_200_000, 140_000_000, 1_800_000_000 },
                _ => null
            };
            double total = 0;
            for (int level = 0; level < owned; level++)
                total += prices != null && level < prices.Length ? prices[level] : CostAt(stat, level);
            return total;
        }

        // Typical earnings from a normal run, calibrated against review-loop fixtures.
        public static readonly double[] ReviewedRunIncome = { 150, 3500, 12000, 60000, 350000, 3000000, 20000000, 150000000, 650000000, 1400000000, 3000000000, 6000000000 };

        double CostAt(int stat, int level)
        {
            if (StagePrices.TryGetValue(Nodes[stat].id, out var prices))
                return prices[Math.Min(level, prices.Length - 1)];
            return LegacyPrice(stat, level);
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
