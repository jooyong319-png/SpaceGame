namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // Keep saved node indices stable. Only append new stats; retire old effects by ID.
        static void ConfigureEarlySkills()
        {
            foreach (string id in new[] { "z0_trail", "z0_end", "z0_fuel", "z0_price", "z0_chain", "z1_ruler", "z1_reflect", "z1_vault", "z1_slow", "z1_lock", "z1_cross" }) RetiredIds.Add(id);
            foreach (string id in new[] { "c_spin", "c_first", "c_find", "h_gate1" }) ZonePlan[id] = 3;
            ZonePlan["e_val"] = 2;
            foreach (string id in new[] { "moon_laser_power", "moon_laser_width" })
            {
                ZonePlan[id] = 1;
                Layout[id] = new TreeSpot { par = "w_laser", tile = 1 };
                IconAlias[id] = "w_laser";
            }
            // Curated catalog: old effects remain in save slots but cannot run or be purchased.
            var keep = new System.Collections.Generic.HashSet<string>();
            foreach (var chain in PlanetChains) foreach (var id in chain.ids) { keep.Add(id); ZonePlan[id] = chain.zone; }
            foreach (var n in Nodes)
                if (!keep.Contains(n.id) && !n.id.StartsWith("p_") && !n.id.StartsWith("fm_") && !n.id.StartsWith("fh_")) RetiredIds.Add(n.id);
            void Stages(string id, int count) { var n = Nodes[NodeIx[id]]; n.max = count; Nodes[NodeIx[id]] = n; }
            Stages("d_spd", 2); Stages("d_reach", 1); Stages("b_n", 1);
            Stages("b_pr", 2); Stages("b_br", 2); Stages("n_rate", 2); Stages("n_feed", 1); Stages("c_spin", 2);
            Stages("d_grade", 2);
            var range = Nodes[NodeIx["c_rad"]]; range.max = 2; Nodes[NodeIx["c_rad"]] = range;
            var power = Nodes[NodeIx["c_pow"]]; power.desc = Loc.T("주포 피해 ×1.5 · ×2 · ×2.6"); Nodes[NodeIx["c_pow"]] = power;
        }

        // Shared by purchase validation and the existing satellite layout.
        public static int PurchaseZone(int index, int level)
        {
            string id = Nodes[index].id;
            if (id == "o_wide") return WideZoneForLevel(level);
            if (id == "c_pow" || id == "c_fuel") return level >= 3 ? 1 : 0;
            return Zone[index];
        }

        static double EarlySkillPrice(string id, int level)
        {
            switch (id)
            {
                case "c_pow": return new double[] { 25, 160, 5500 }[System.Math.Min(2, level)];
                case "c_rad": return level == 0 ? 80 : 240;
                case "c_fuel": return new double[] { 100, 300, 3500 }[System.Math.Min(2, level)];
                case "w_laser": return 1800;
                case "d_n": return new double[] { 6500, 18000, 42000 }[System.Math.Min(2, level)];
                case "b_n": return 24000;
                case "w_laser_u": return new double[] { 50000, 110000, 200000 }[System.Math.Min(2, level)];
                case "n_seed": return 220000;
                case "c_spin": return level == 0 ? 500000 : 1200000;
                case "w_mine": return 2200000;
                case "v_volley": return new double[] { 2800000, 6000000, 12000000 }[System.Math.Min(2, level)];
                case "moon_laser_power": return 6000;
                case "moon_laser_width": return 4500;
                case "o_wide": if (level < 5) return new double[] { 140, 420, 5000, 7500, 11000 }[level]; break;
            }
            if (NodeIx.TryGetValue(id, out int i) && !Retired(i) && !id.StartsWith("p_"))
            {
                int zone = id == "o_wide" ? WideZoneForLevel(level + 1) : Zone[i];
                double income = ReviewedRunIncome[System.Math.Max(0, System.Math.Min(11, zone))];
                if (id == "o_wide")
                {
                    int local = 0;
                    for (int previous = level - 1; previous >= 0 && WideZoneForLevel(previous + 1) == zone; previous--) local++;
                    return System.Math.Ceiling(income * 1.4 * System.Math.Pow(1.5, local) / 10) * 10;
                }
                bool core = id == PlanetBigOne[zone];
                double role = core ? .6 : id.EndsWith("_a") || id == "n_twin" ? 2.2 : 1.05;
                return System.Math.Ceiling(System.Math.Round(income * role * System.Math.Pow(1.8, level) / 10, 3)) * 10;
            }
            return -1;
        }

        // Typical earnings from a normal run, calibrated against review-loop fixtures.
        public static readonly double[] ReviewedRunIncome = { 150, 3500, 10000, 180000, 2100000, 6500000, 22000000, 180000000, 900000000, 1500000000, 4000000000, 14000000000 };

        // First arrival at Jupiter starts the observation-focused phase. Kept across clones.
        public const int AutoUnlockZone = 4;
        public bool AutoUnlocked => M.bestZone >= AutoUnlockZone || ZoneOpen >= AutoUnlockZone;
    }
}
