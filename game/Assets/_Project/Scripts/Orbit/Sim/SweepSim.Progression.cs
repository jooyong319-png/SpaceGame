using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public const string ProgressionVersion = "1112-simple-v7";
        // Explicit content schedule. Prices never determine unlock regions.
        // Rank 12 is the endless campaign; node indices and saved levels stay unchanged.
        static readonly Dictionary<string, int> ProgressionZones = new Dictionary<string, int>
        {
            { "c_pow", 0 },
            { "c_rad", 0 },
            { "c_spd", 0 },
            { "c_fuel", 0 },
            { "c_crit", 1 },
            { "c_double", 1 },
            { "c_magnet", 2 },
            { "c_over", 2 },
            { "d_n", 1 },
            { "d_spd", 1 },
            { "d_reach", 1 },
            { "d_mag", 1 },
            { "d_sig", 1 },
            { "d_grade", 2 },
            { "d_fix", 4 },
            { "d_pair", 5 },
            { "d_fact", 6 },
            { "b_n", 2 },
            { "c_find", 2 },
            { "s_speed", 1 },
            { "b_pr", 1 },
            { "b_cap", 1 },
            { "b_pf", 2 },
            { "b_br", 2 },
            { "b_chain", 3 },
            { "b_pack", 4 },
            { "o_wide", 0 },
            { "e_val", 0 },
            { "e_vault", 1 },
            { "e_att", 2 },
            { "e_talk", 2 },
            { "e_save", 2 },
            { "e_guard", 2 },
            { "e_used", 2 },
            { "m_claw", 12 },
            { "m_crit", 12 },
            { "m_fuel", 12 },
            { "m_drone", 12 },
            { "m_dcount", 12 },
            { "m_bh", 12 },
            { "m_val", 12 },
            { "m_route", 12 },
            { "w_orb_x", 8 },
            { "w_whip_x", 9 },
            { "w_vac_x", 10 },
            { "w_mine_x", 9 },
            { "w_holo_x", 11 },
            { "w_mag_x", 11 },
            { "w_rail_x", 10 },
            { "w_hub", 1 },
            { "w_orb", 1 },
            { "w_orb_u", 2 },
            { "w_orb_a", 4 },
            { "w_whip", 1 },
            { "w_whip_u", 2 },
            { "w_whip_a", 4 },
            { "e_shop", 2 },
            { "k_claw", 4 },
            { "k_drone", 5 },
            { "k_bh", 5 },
            { "k_eco", 4 },
            { "k_route", 6 },
            { "w_slot2", 3 },
            { "q_auto", 3 },
            { "q_debt", 3 },
            { "q_meteor", 6 },
            { "q_sling", 7 },
            { "q_rock", 8 },
            { "q_gold", 3 },
            { "w_vac", 1 },
            { "w_vac_u", 2 },
            { "w_vac_a", 4 },
            { "w_mine", 1 },
            { "w_mine_u", 2 },
            { "w_mine_a", 4 },
            { "w_holo", 1 },
            { "w_holo_u", 2 },
            { "w_holo_a", 4 },
            { "w_mag", 1 },
            { "w_mag_u", 2 },
            { "w_mag_a", 4 },
            { "w_rail", 1 },
            { "w_rail_u", 2 },
            { "w_rail_a", 4 },
            { "x_claw_arm", 4 },
            { "x_arm_drone", 4 },
            { "x_drone_bh", 4 },
            { "x_bh_eco", 4 },
            { "x_route_claw", 4 },
            { "i_claw", 5 },
            { "i_drone", 5 },
            { "i_bh", 5 },
            { "i_eco", 5 },
            { "i_route", 5 },
            { "w_orb_e", 5 },
            { "w_whip_e", 5 },
            { "w_vac_e", 5 },
            { "w_mine_e", 5 },
            { "w_holo_e", 5 },
            { "w_mag_e", 5 },
            { "w_rail_e", 5 },
            { "l_luck", 2 },
            { "l_free", 2 },
            { "l_jack", 3 },
            { "v_volley", 2 },
            { "l_wild", 2 },
            { "l_again", 2 },
            { "e_convoy", 2 },
            { "s_tanker", 1 },
            { "b_tank", 1 },
            { "b_det", 1 },
            { "c_spin", 1 },
            { "s_recycle", 1 },
            { "e_brink", 2 },
            { "b_ignite", 1 },
            { "d_escort", 1 },
            { "t_main", 1 },
            { "m2_pow", 1 },
            { "m2_rate", 1 },
            { "m2_lens", 1 },
            { "m2_fuel", 1 },
            { "f_harpoon", 1 },
            { "f_tesla", 1 },
            { "f_missile", 1 },
            { "f_frost", 1 },
            { "f_clus", 1 },
            { "f_laser", 1 },
            { "fh_a", 1 },
            { "fh_b", 2 },
            { "fh_c", 3 },
            { "fh_x", 4 },
            { "ft_a", 1 },
            { "ft_b", 2 },
            { "ft_c", 3 },
            { "ft_x", 4 },
            { "fm_a", 1 },
            { "fm_b", 2 },
            { "fm_c", 3 },
            { "fm_x", 4 },
            { "ff_a", 1 },
            { "ff_b", 2 },
            { "ff_c", 3 },
            { "ff_x", 4 },
            { "fc_a", 1 },
            { "fc_b", 2 },
            { "fc_c", 3 },
            { "fc_x", 4 },
            { "fl_a", 1 },
            { "fl_b", 2 },
            { "fl_c", 3 },
            { "fl_x", 4 },
            { "m3_gate", 2 },
            { "m3_twin", 5 },
            { "m3_heat", 2 },
            { "m3_awk", 5 },
            { "m3_core", 9 },
            { "mg_push", 2 },
            { "mg_mark", 2 },
            { "mg_chill", 2 },
            { "mg_link", 3 },
            { "mg_crush", 3 },
            { "mg_ember", 3 },
            { "mg_gold", 2 },
            { "mg_shard", 5 },
            { "mg_arc", 5 },
            { "mg_collapse", 5 },
            { "mg_drone", 6 },
            { "mg_omen", 6 },
            { "mg_echo", 8 },
            { "mg_core", 9 },
            { "r_spare", 0 },
            { "o_mega", 2 },
            { "k_supply", 1 },
            { "k_after", 5 },
            { "k_vault", 7 },
        };
        static readonly Dictionary<string, int[]> ProgressionSteps = new Dictionary<string, int[]>
        {
            { "c_pow", new[] { 0, 0, 0, 2, 4 } },
            { "c_rad", new[] { 0, 0, 1, 3, 5 } },
            { "c_spd", new[] { 0, 1, 2, 4, 6 } },
            { "c_fuel", new[] { 0, 1, 3, 5, 7 } },
            { "o_wide", new[] { 0, 0, 1, 2, 2 } },
            { "e_val", new[] { 0, 2, 4, 7, 10 } },
            { "m2_fuel", new[] { 2, 4, 6, 8 } },
            { "m2_rate", new[] { 2, 3, 5, 7 } },
            { "m2_pow", new[] { 1, 2, 4, 6 } },
            { "m2_lens", new[] { 1, 2, 4, 6 } },
            { "c_find", new[] { 2, 4, 6, 8, 10 } },
            { "s_tanker", new[] { 3, 6, 9 } },
            { "d_fix", new[] { 4, 7, 10 } },
            { "m3_awk", new[] { 5, 6 } }
        };
        // Reference earnings per region, NOT dynamically scaled to the player's income.
        public static readonly double[] RegionBudget = { 250, 6000, 100000, 1500000, 10000000, 150000000, 2000000000, 15000000000, 80000000000, 300000000000, 1000000000000, 2500000000000 };
        public static readonly double[] RegionValueK = { 1, 1, 1, .95, .9, .85, .8, .75, .7, .65, .6, .55 };

        public static bool EndlessNode(int i) => ProgressionZones.TryGetValue(Nodes[i].id, out int z) && z == 12;
        static int[][] tileZones;
        public static int TileZone(int i, int tile)
        {
            if (tileZones == null) { tileZones = new int[Nodes.Length][]; for (int k = 0; k < Nodes.Length; k++) { tileZones[k] = new int[Tiles(k)]; for (int t = 0; t < tileZones[k].Length; t++) tileZones[k][t] = -1; } }
            int at = Math.Max(0, Math.Min(Tiles(i) - 1, tile - 1));
            if (tileZones[i][at] >= 0) return tileZones[i][at];
            return tileZones[i][at] = ComputeTileZone(i, at + 1);
        }
        static int ComputeTileZone(int i, int tile)
        {
            var n = Nodes[i]; int j = Math.Max(1, Math.Min(Tiles(i), tile));
            int start = Zone[i];
            if (start >= 12) return 12;
            int desired = ProgressionSteps.TryGetValue(n.id, out var steps) ? steps[Math.Min(j - 1, steps.Length - 1)] : Math.Min(11, start + j - 1);
            // Effective gate includes the actual prerequisite TILE, not just its first level.
            foreach (var parent in n.par) if (!parent.StartsWith("p_")) desired = Math.Max(desired, TileZone(NodeIx[parent], 1));
            var p = Layout[n.id];
            if (p.par != "R" && !p.par.StartsWith("p_") && p.par != n.id) desired = Math.Max(desired, TileZone(NodeIx[p.par], Math.Max(1, p.tile)));
            return Math.Max(start, desired);
        }
        public int NextZone(int i) => TileZone(i, NextTile(i));
        public static int TileWorkStage(int i, int tile)
        {
            string id=Nodes[i].id; int zone=TileZone(i,tile);
            if(zone<4 || zone>=12 || id=="q_auto" || IsForm(id)) return 0;
            if(id.StartsWith("i_") || id=="m3_core" || id.StartsWith("w_") && (id.EndsWith("_e") || id.EndsWith("_x"))) return 2;
            if(id.StartsWith("w_") && (id.EndsWith("_u") || id.EndsWith("_a")) || FormOf(id)!=null || id.StartsWith("mg_") || tile>1) return 1;
            return 0;
        }
        public bool TileStageLocked(int i,int tile) => !M.endless && !EndlessNode(i) && ExpeditionStage(Math.Min(11,TileZone(i,tile)))<TileWorkStage(i,tile);
        public bool ProgressionLocked(int i) => EndlessNode(i) ? !M.endless : NextZone(i) > ZoneOpen || TileStageLocked(i,NextTile(i));
        public string ProgressionHint(int i) => EndlessNode(i) ? Loc.T("무한 궤도에서 해금") : ZoneName[Math.Min(11, NextZone(i))] +
            (NextZone(i)>ZoneOpen ? Loc.T(" 항로를 열면 해금") : (Loc.En ? " · salvage milestone " : " · 인양 작업 ") + TileWorkStage(i,NextTile(i)) + "/3");
        public void PurchaseOptions(out int count, out double cheapest)
        {
            count = 0; cheapest = 0;
            for (int i = 0; i < Nodes.Length; i++)
            {
                var state = State(i);
                if (state != NodeSt.Can && state != NodeSt.Poor) continue;
                if (KeyNodes.Contains(Nodes[i].id) && S.keys < 1) continue;
                double cost = TileCost(i); if (cost <= 0) continue;
                if (state == NodeSt.Can) count++;
                if (cheapest == 0 || cost < cheapest) cheapest = cost;
            }
        }
        double ScheduledCost(int i, int level)
        {
            var n = Nodes[i]; int j = 1;
            while (j < Tiles(i) && level >= TileLv(i, j)) j++;
            int z = TileZone(i, j), lo = j == 1 ? 0 : TileLv(i, j - 1), hi = TileLv(i, j);
            double raw;
            if (z == 0 || n.id == "r_spare")
                raw = CostMul * 1.5 * EffFirst(i) * Math.Pow(n.mult, level) * (n.id == "c_pow" && level < 3 ? PowEarlyK : 1);
            else
            {
                double weight = .55;
                if (IsForm(n.id) || IsWeaponNode(n.id)) weight = .5;
                else if (FormOf(n.id) != null) weight = n.id.EndsWith("_x") ? 1.2 : .45;
                else if (n.id.StartsWith("w_") && n.id.EndsWith("_a")) weight = 1.2;
                else if (n.id == "m3_core" || n.id.StartsWith("w_") && n.id.EndsWith("_x")) weight = 1.5;
                else if (KeyNodes.Contains(n.id)) weight = .7;
                else if (n.id.StartsWith("mg_") || n.id.StartsWith("q_")) weight = .5;
                double total = RegionBudget[Math.Min(11, z)] * weight * (1 + .12 * (j - 1));
                if (z == 12) total = RegionBudget[11] * 8 * Math.Pow(n.mult, j - 1);
                raw = total / Math.Max(1, hi - lo);
            }
            return Math.Ceiling(raw * (1 - .15 * Cr(2)) * (1 - .05 * Lv("e_used")) * Inflation);
        }
    }
}
