namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // Keep saved node indices stable. Only append new stats; retire old effects by ID.
        static void ConfigureEarlySkills()
        {
            foreach (string id in new[] { "z0_trail", "z0_end", "z0_fuel", "z0_price", "z0_chain", "z1_ruler", "z1_reflect", "z1_vault", "z1_slow", "z1_lock", "z1_cross" }) RetiredIds.Add(id);
            foreach (string id in new[] { "c_spin", "c_first", "c_find", "h_gate1" }) ZonePlan[id] = 3;
            ZonePlan["e_val"] = 0;
            ZonePlan["auto_pilot"] = 0;
            Layout["auto_pilot"] = new TreeSpot { par = "R", tile = 1 };
            IconAlias["auto_pilot"] = "c_spin";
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
            RetiredIds.Remove("e_val"); RetiredIds.Remove("auto_pilot");
            RetiredIds.Remove("o_density");
            ZonePlan["o_density"] = DensityZone(1);
            Layout["o_density"] = new TreeSpot { par = "R", tile = 1 };
            IconAlias["o_density"] = "q_rock";
            void AutoStep(string id, int zone, string icon)
            {
                RetiredIds.Remove(id);
                ZonePlan[id] = zone;
                Layout[id] = new TreeSpot { par = Nodes[NodeIx[id]].par[0], tile = 1 };
                IconAlias[id] = icon;
            }
            AutoStep("auto_speed", 5, "d_spd");
            AutoStep("auto_scan", 5, "c_rad");
            AutoStep("auto_cluster", 6, "w_clus");
            AutoStep("auto_value", 6, "e_val");
            AutoStep("auto_boss", 6, "e_quest");
            AutoStep("auto_volley", 6, "v_volley");
            AutoStep("auto_fuel", 6, "c_fuel");
            AutoStep("auto_hazard", 7, "w_chain");
            foreach (string id in RemovedRouteSkills) RetiredIds.Add(id);
            void Stages(string id, int count) { var n = Nodes[NodeIx[id]]; n.max = count; Nodes[NodeIx[id]] = n; }
            Stages("d_spd", 2); Stages("d_reach", 1); Stages("b_n", 1);
            Stages("b_pr", 2); Stages("b_br", 2); Stages("n_rate", 2); Stages("n_feed", 1); Stages("c_spin", 2);
            Stages("d_grade", 2);
            var range = Nodes[NodeIx["c_rad"]]; range.max = 2; Nodes[NodeIx["c_rad"]] = range;
            var power = Nodes[NodeIx["c_pow"]]; power.desc = Loc.T("주포 피해 ×1.5 · ×2 · ×2.6"); Nodes[NodeIx["c_pow"]] = power;
        }

        static int DensityZone(int level) => level <= 1 ? 4 : level == 2 ? 7 : 9;

        // Shared by purchase validation and the existing satellite layout.
        public static int PurchaseZone(int index, int level)
        {
            string id = Nodes[index].id;
            if (id == "auto_pilot") return AutoUnlockZone;
            if (id == "prep_runs" || id == "boss_runs") return level==1?4:6;
            if (id == "e_val") return new[] { 0, 1, 3 }[System.Math.Min(2, level - 1)];
            if (id == "o_density") return DensityZone(level);
            if (id == "o_wide") return WideZoneForLevel(level);
            if (id == "c_pow" || id == "c_fuel") return level >= 3 ? 1 : 0;
            return Zone[index];
        }

        public int PreparationRuns => GateWaitN+Lv("prep_runs");
        public int BossAttemptRuns => GateRunsN+System.Math.Min(1,Lv("boss_runs"));
        public static double UpgradeProcScale(int level) => level<=0?1:level==1?1.4:level==2?2.1:3;
        public static double UpgradeDamageScale(int level) => level<=0?1:level==1?1.25:level==2?1.6:2;
        // Indexed by campaign rank, in OrbitOrder.
        static readonly double[] SalvageRates = { 1, 0.78, 1, 0.7, 0.65, 0.6, 0.53, 0.65, 0.65, 0.67, 0.67, 0.57 };
        public static double ProgressionIncomeScale(int zone, bool endless = false)
        {
            if (endless) return zone < 3 ? 1 : zone == 3 ? .7 : .65;
            return SalvageRates[System.Math.Max(0, System.Math.Min(zone, SalvageRates.Length - 1))];
        }

        public static int AutoParent(int stat)
        {
            var n = Nodes[stat];
            return n.id.StartsWith("auto_", System.StringComparison.Ordinal) && n.par.Length > 0 ? NodeIx[n.par[0]] : -1;
        }
        public bool AutoReady(int stat) { int parent = AutoParent(stat); return parent < 0 || SkillLevel(parent) > 0; }

        public const int AutoUnlockZone = 4;
        static readonly int AutoPilotStat;
        // The badge supplies the first node only while worn. Keep paid levels and refunds intact.
        public bool AutoFromBadge => S.lv[AutoPilotStat] == 0 && Wearing(AutoBadgeId);
        public int SkillLevel(int stat) => stat == AutoPilotStat && AutoFromBadge ? 1 : S.lv[stat];
        public bool AutoUnlocked => SkillLevel(AutoPilotStat) > 0;
    }
}
