using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        // Each purchase belongs to exactly one route, or the permanent left rail.
        public static readonly string[][] SkillRoutes = {
            new[] { "d_n", "d_spd", "d_reach", "d_grade", "d_king" },
            new[] { "b_n", "b_pr", "b_br", "bh_pull", "bh_ready", "b_after" },
            new[] { "n_seed", "n_rate", "n_feed", "n_blast", "nova_early", "n_twin" },
            new[] { "w_laser", "moon_laser_power", "moon_laser_width", "laser_cycle", "w_laser_u", "laser_pair", "w_laser_a" },
            new[] { "w_rail", "w_rail_u", "rail_cycle", "rail_width", "rail_finish", "w_rail_a" },
            new[] { "w_orb", "w_orb_u", "orb_fast", "orb_radius", "w_orb_b", "w_orb_a" },
            new[] { "w_mine", "w_mine_u", "mine_fuse", "mine_stock", "w_mine_b", "w_mine_a" },
            new[] { "w_frz", "w_frz_u", "frost_hold", "frost_brittle", "w_frz_a" },
            new[] { "w_clus", "w_clus_u", "cluster_cycle", "cluster_radius", "cluster_target", "w_clus_a" },
            new[] { "c_spin", "c_first", "c_crit", "heat_hold", "f_chainload" },
            new[] { "g_echo", "g_pierce", "g_curtain", "fm_c", "fm_speed", "fm_lock", "fm_x", "fh_a", "fh_b", "fh_c", "fh_x" },
            new[] { "v_volley", "salvo_charge", "salvo_opening", "salvo_duration" },
            // Append only. Saved discoveries are keyed by route number.
            new[] { "w_chain", "w_chain_u", "w_chain_a" }
        };
        public static readonly string[] CommonSkills = { "c_pow", "c_rad", "fm_a", "c_fuel", "e_val", "o_wide", "o_density", "auto_pilot", "prep_runs", "boss_runs",
            "auto_speed", "auto_scan", "auto_cluster", "auto_value", "auto_boss", "auto_volley", "auto_fuel", "auto_hazard" };
        public static readonly string[] RemovedRouteSkills = { "fm_b", "z7_output", "z8_output", "z9_output", "z10_output", "z11_output" };
        // Purchase order of the three routes that interleave levels of related upgrades.
        static readonly (string id, int stage)[][] InterleavedRoutes =
        {
            new[] { ("d_n", 1), ("d_spd", 1), ("d_n", 2), ("d_reach", 1), ("d_spd", 2), ("d_n", 3), ("d_grade", 1), ("d_grade", 2), ("d_king", 1) },
            new[] { ("b_n", 1), ("b_pr", 1), ("b_br", 1), ("b_pr", 2), ("b_br", 2), ("bh_pull", 1), ("bh_ready", 1), ("b_after", 1) },
            new[] { ("n_seed", 1), ("n_rate", 1), ("n_feed", 1), ("n_rate", 2), ("n_blast", 1), ("n_blast", 2), ("n_blast", 3), ("nova_early", 1), ("n_twin", 1) },
        };

        static readonly int[] RouteIndex = new int[NodeCount];
        static readonly int[] BranchIndex = new int[NodeCount];

        static void IndexRoutes()
        {
            for (int i = 0; i < NodeCount; i++)
                RouteIndex[i] = BranchIndex[i] = -1;

            for (int route = 0; route < SkillRoutes.Length; route++)
                foreach (var id in SkillRoutes[route])
                    RouteIndex[NodeIx[id]] = route;

            foreach (var branch in RouteBranches.Values)
                for (int slot = 0; slot < branch.Length; slot++)
                    BranchIndex[NodeIx[branch[slot]]] = slot;
        }

        public static int SkillRoute(int stat) =>
            stat < 0 || stat >= NodeCount || Retired(stat) ? -1 : RouteIndex[stat];

        public string RouteName(int route)
        {
            string[] ko = { "드론", "블랙홀", "초신성", "레이저", "레일건", "궤도 포격", "기뢰", "냉동", "분열탄", "예열 사격", Ship == HarpoonShip ? "작살 특화" : Ship == MissileShip ? "미사일 특화" : "빔 특화", "전탄 발사", "전격 구체" };
            string[] en = { "Drones", "Black holes", "Supernovas", "Laser", "Railgun", "Bombardment", "Mines", "Frost", "Cluster", "Heated fire", Ship == HarpoonShip ? "Harpoon" : Ship == MissileShip ? "Missile" : "Beam", "Full salvo", "Tesla orb" };
            return Loc.En ? en[route] : ko[route];
        }
        public IEnumerable<int> RouteStats(int route)
        {
            if (route < 0 || route >= SkillRoutes.Length) yield break;
            foreach (string id in SkillRoutes[route])
            {
                int i = NodeIx[id]; if (!Retired(i) && !OtherShipNode(i)) yield return i;
            }
        }
        public sealed class RouteStep
        {
            public int stat, stage, from, level;
            public int key => stat * 32 + stage - 1;
        }
        static readonly Dictionary<int, List<RouteStep>> orderedRouteSteps = new Dictionary<int, List<RouteStep>>();
        public IReadOnlyList<RouteStep> RouteSteps(int route)
        {
            int cacheKey = Ship * SkillRoutes.Length + route;
            if (orderedRouteSteps.TryGetValue(cacheKey, out var cached)) return cached;
            var result = new List<RouteStep>();
            void Add(string id, int stage)
            {
                int i = NodeIx[id];
                if (Retired(i) || OtherShipNode(i)) return;
                result.Add(new RouteStep { stat=i, stage=stage, from=stage==1?0:TileLv(i,stage-1), level=TileLv(i,stage) });
            }
            // Keep the first useful upgrade inexpensive, then alternate capacity and handling.
            if (route < InterleavedRoutes.Length)
            {
                foreach (var step in InterleavedRoutes[route]) Add(step.id, step.stage);
            }
            else
            {
                foreach (int stat in RouteStats(route))
                {
                    if (RouteBranchSlot(stat) >= 0) continue;
                    for (int stage = 1; stage <= Tiles(stat); stage++) Add(Nodes[stat].id, stage);
                }
            }
            if(RouteBranches.TryGetValue(route,out var branches))foreach(string id in branches)Add(id,1);
            orderedRouteSteps[cacheKey] = result;
            return result;
        }
        public RouteStep PreviousRouteStep(int stat, int level)
        {
            int route = SkillRoute(stat); if(route<0)return null;
            int slot=RouteBranchSlot(stat);
            if (slot >= 0)
            {
                var branches = RouteBranches[route];
                var steps = RouteSteps(route);
                // Two single nodes split after the trunk. Two-step paths branch earlier.
                if (branches.Length == 2) return steps[steps.Count - branches.Length - 1];
                if (slot % 2 == 0) return steps[1];
                return steps[steps.Count - branches.Length + slot - 1];
            }
            RouteStep previous=null;
            foreach(var step in RouteSteps(route))
            {
                if(step.stat==stat && step.level==level)return previous;
                previous=step;
            }
            return null;
        }
        // Route-local requirements: resetting one build cannot break another build.
        public int RouteParent(int stat)
        {
            string id = Nodes[stat].id, parent = null;
            int route = SkillRoute(stat);
            if (route < 0) return -1;
            if(RouteBranchSlot(stat)>=0)return PreviousRouteStep(stat,1).stat;
            if (id == "fm_x") parent = "fm_c";
            else if (id == "fh_b") parent = "fh_a";
            else if (id == "fh_c") parent = "fh_b";
            else if (id == "fh_x") parent = "fh_c";
            else if (route == 10 || route == 9 || route == 11) return -1;
            else if (id == "n_blast") parent = "n_feed";
            else if (id.EndsWith("_a")) parent = id.Substring(0, id.Length - 2) + "_u";
            else if (id != SkillRoutes[route][0]) parent = SkillRoutes[route][0];
            return parent == null ? -1 : NodeIx[parent];
        }
        public int RouteInvested(int route) { int total = 0; foreach (int i in RouteStats(route)) total += S.lv[i]; return total; }
        public int RouteAvailable(int route) { int total = 0; foreach (int i in RouteStats(route)) if (State(i) == NodeSt.Can) total++; return total; }
        void InitializeSkillPayments(int savedVersion)
        {
            if (S.skillPaid == null || S.skillPaid.Length != NodeCount) Array.Resize(ref S.skillPaid, NodeCount);
            if (S.skillLedgerVersion == 0)
            {
                // Old saves did not record prices: establish their refund basis once.
                for (int i = 0; i < NodeCount; i++)
                    if (!Retired(i) && S.lv[i] > 0) S.skillPaid[i] = UnrecordedPayment(i, S.lv[i]);
                S.skillLedgerVersion = 1;
            }
            MigrateExpandedSkills(savedVersion);
            if (savedVersion < 47)
            {
                foreach (string id in RemovedRouteSkills)
                {
                    int i = NodeIx[id]; double refund = S.skillPaid[i];
                    if (refund == 0)
                        for (int l = 0; l < S.lv[i]; l++)
                            refund += Math.Ceiling(Math.Round(ReviewedRunIncome[id == "fm_b" ? 2 : ZonePlan[id]] * 1.05 * Math.Pow(1.8, l) / 10, 3)) * 10;
                    S.cash += refund; S.lv[i] = 0; S.skillPaid[i] = 0;
                }
            }
        }
        public double RouteRefund(int route)
        {
            double amount = 0; foreach (int i in RouteStats(route)) amount += S.skillPaid[i]; return amount;
        }
        public bool ResetSkillRoute(int route)
        {
            if (R == null || !R.over || S.dead || M.won || route < 0 || route >= SkillRoutes.Length || RouteInvested(route) == 0) return false;
            MarkResearchSeen(route);
            double refund = RouteRefund(route);
            foreach (int i in RouteStats(route)) { S.lv[i] = 0; S.skillPaid[i] = 0; }
            S.cash += refund;
            return true;
        }
    }
}
