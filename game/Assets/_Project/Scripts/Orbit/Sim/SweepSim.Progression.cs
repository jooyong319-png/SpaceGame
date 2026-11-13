using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public const string ProgressionVersion = "1113-skills-v1";   // 🌳 11-13 세분화 · 새 스킬 68 (전 1113-income-v1)   // 🪙 11-13 칸 값 = 행성 실측 벌이 × 몫 (전 1113-voyage-v8)
        // Explicit content schedule. Prices never determine unlock regions.
        // EndlessZone (= PlanetCount) is the endless campaign; node indices and saved levels stay unchanged. 숫자는 행성 순위 (⚠ 행성을 끼우면 2단계에서 뒤 숫자를 밀어야 함)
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
            { "m_claw", EndlessZone },
            { "m_crit", EndlessZone },
            { "m_fuel", EndlessZone },
            { "m_drone", EndlessZone },
            { "m_dcount", EndlessZone },
            { "m_bh", EndlessZone },
            { "m_val", EndlessZone },
            { "m_route", EndlessZone },
            { "w_orb_x", 8 },
            { "w_whip_x", 9 },
            { "w_vac_x", 10 },
            { "w_mine_x", 9 },
            { "w_holo_x", 11 },
            { "w_mag_x", 11 },
            { "w_rail_x", 11 },
            { "w_hub", 1 },
            { "w_orb", 1 },   // 🔫 11-13 C안 — 보조 무기는 행성마다 하나: 달 궤도 포격 · 화성 채찍 · 소행성대 기뢰 · 목성 진공 · 토성 홀로 · 천왕성 자석 · 해왕성 레일건 (강화 +1 · 각성 +3 · 특화 +4 행성)
            { "w_orb_u", 2 },
            { "w_orb_a", 4 },
            { "w_whip", 2 },
            { "w_whip_u", 3 },
            { "w_whip_a", 5 },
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
            { "w_vac", 4 },
            { "w_vac_u", 5 },
            { "w_vac_a", 7 },
            { "w_mine", 3 },
            { "w_mine_u", 4 },
            { "w_mine_a", 6 },
            { "w_holo", 5 },
            { "w_holo_u", 6 },
            { "w_holo_a", 8 },
            { "w_mag", 6 },
            { "w_mag_u", 7 },
            { "w_mag_a", 9 },
            { "w_rail", 7 },
            { "w_rail_u", 8 },
            { "w_rail_a", 10 },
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
            { "w_whip_e", 6 },
            { "w_vac_e", 8 },
            { "w_mine_e", 7 },
            { "w_holo_e", 9 },
            { "w_mag_e", 10 },
            { "w_rail_e", 11 },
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
            { "o_mega", 9 },   // 🗺 11-13 광역 궤도는 행성 순위 9 부터 (전 2)
            { "k_supply", 1 },
            { "k_after", 5 },
            { "k_vault", 7 },
            // 🌳 11-13 새 스킬 68 — 행성 테마 · 항해 연계 · 시너지 · 보조 무기 전용 (여러 단계 칸은 그 행성 · +1 · +2 행성에 한 단계씩)
            { "t_line", 0 },
            { "e_moonv", 1 }, { "c_first", 1 }, { "e_chip", 1 }, { "v_launch", 1 },
            { "e_storm", 2 }, { "c_big", 2 }, { "t_rover", 2 }, { "v_legfuel", 2 },
            { "z_belt", 3 }, { "t_ore", 3 }, { "t_vein", 3 }, { "b_rock", 3 }, { "v_arrive", 3 }, { "v_chase", 3 }, { "y_weapval", 3 },
            { "z_jup", 4 }, { "t_spot", 4 }, { "b_long", 4 }, { "v_sweep", 4 }, { "y_holeval", 4 },
            { "z_sat", 5 }, { "t_ice", 5 }, { "c_frzx", 5 }, { "s_cell", 5 }, { "v_front", 5 }, { "y_dronecrit", 5 },
            { "z_ura", 6 }, { "t_cryst", 6 }, { "c_shard", 6 }, { "b_echo", 6 }, { "v_reclaim", 6 }, { "y_chainval", 6 },
            { "z_nep", 7 }, { "t_gust", 7 }, { "g_tri", 7 }, { "d_gate", 7 }, { "y_blastgate", 7 },
            { "z_kui", 8 }, { "t_comet", 8 }, { "c_pierce", 8 }, { "e_relic", 8 },
            { "z_oort", 9 }, { "t_knot", 9 }, { "b_knot", 9 }, { "y_holegate", 9 },
            { "z_helio", 10 }, { "t_rev", 10 }, { "b_nova", 10 }, { "e_wave", 10 },
            { "z_inter", 11 }, { "t_cal", 11 }, { "c_final", 11 }, { "e_final", 11 },
            { "w_orb_p", 2 }, { "w_orb_q", 3 }, { "w_whip_p", 3 }, { "w_whip_q", 4 }, { "w_mine_p", 4 }, { "w_mine_q", 5 }, { "w_vac_p", 5 }, { "w_vac_q", 6 },
            { "w_holo_p", 6 }, { "w_holo_q", 7 }, { "w_mag_p", 7 }, { "w_mag_q", 8 }, { "w_rail_p", 8 }, { "w_rail_q", 9 },
        };
        static readonly Dictionary<string, int[]> ProgressionSteps = new Dictionary<string, int[]>
        {
            { "o_wide", new[] { 0, 1, 3, 6, 9 } },   // 🗺 11-13 맵 20단계 — 1~2 · 3~5 · 6~9 · 10~14 · 15~20 단계가 행성 순위 0 · 1 · 3 · 6 · 9 부터 (전 {0,0,1,2,2} 면 화성에서 최대)
            { "m2_fuel", new[] { 2, 4, 6, 8 } },
            { "m2_rate", new[] { 2, 3, 5, 7 } },
            { "m2_pow", new[] { 1, 2, 4, 6 } },
            { "m2_lens", new[] { 1, 2, 4, 6 } },
            { "c_find", new[] { 2, 4, 6, 8, 10 } },
            { "s_tanker", new[] { 3, 6, 9 } },
            { "d_fix", new[] { 4, 7, 10 } },
            { "m3_awk", new[] { 5, 6 } }
        };
        // 🪙 11-13 칸 값 기준 벌이 = 그 행성이 최전선일 때 판당 벌이 (봇 = 사장님 자동 조준 · pacing planet 8 · bal 20 으로 맞춤. 봇 실측 평균 340 · 6800 · 20만 · 180만 · 1400만 · 1.2억 · 4.8억 · 31억 · 100억 · 430억 · 2200억 · 8200억 — 소행성대~카이퍼는 실측의 약 2배로 둬 몫이 큼). 전 RegionBudget(고정 예산)는 실제 벌이와 달라 달 47판 벽 · 화성부터 판마다 20~50개 삼
        public static readonly double[] RegionIncome = { 300, 3e3, 1.5e5, 3e6, 3e7, 2e8, 1e9, 5e9, 2e10, 7e10, 2.5e11, 8e11 };
        // 🪙 11-13 그 행성 칸을 (봇 · 사람이 실제로 사는 몫만큼) 다 사는 데 드는 판 수 — 행성 5~20판 목표 (관문은 이 몫의 일부로 깸)
        public static readonly double[] RegionShare = { 0, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8 };   // 🌳 11-13 9~12 로 늘려 봤으나 완납 104분 · 파산 6/20 (살 칸에 돈이 묶여 청구서를 놓침) → 8 그대로   // 11-13 10 → 8 (봇 bal 20: 끝 138 → 119분)
        public static double ArrivalRuns = 2;   // 🪙 11-13 새 행성 첫 도착 보상 (최근 판당 벌이 × 이 수 · 소행성대부터)
        public static readonly double[] RegionBudget = { 250, 6000, 100000, 1500000, 10000000, 150000000, 2000000000, 15000000000, 80000000000, 300000000000, 1000000000000, 2500000000000 };   // 무한 궤도 칸 값에만 씀
        public static readonly double[] RegionValueK = { 1, 1, 1, .95, .9, .85, .8, .75, .7, .65, .6, .55 };

        public static bool EndlessNode(int i) => ProgressionZones.TryGetValue(Nodes[i].id, out int z) && z == EndlessZone;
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
            if (start >= EndlessZone) return EndlessZone;
            int desired = LevelPlan.ContainsKey(n.id) ? LevelZone(i, j == 1 ? 0 : TileLv(i, j - 1)) : ProgressionSteps.TryGetValue(n.id, out var steps) ? steps[Math.Min(j - 1, steps.Length - 1)] : Math.Min(LastRank, start + j - 1);
            // Effective gate includes the actual prerequisite TILE, not just its first level.
            foreach (var parent in n.par) if (!parent.StartsWith("p_")) desired = Math.Max(desired, TileZone(NodeIx[parent], 1));
            var p = Layout[n.id];
            if (p.par != "R" && !p.par.StartsWith("p_") && p.par != n.id) desired = Math.Max(desired, TileZone(NodeIx[p.par], Math.Max(1, p.tile)));
            return Math.Max(start, desired);
        }
        public int NextZone(int i) => PurchaseZone(i, S.lv[i]);   // 🪙 11-13 단계 칸은 레벨마다 · 🌳 세분화 뒤 단계도 레벨마다
        /// <summary>lv 에서 한 번 더 사려면 열려야 하는 행성 순위 (봇 · 시험 · 화면 공용)</summary>
        public static int PurchaseZone(int i, int lv) => LevelPlan.ContainsKey(Nodes[i].id) ? Math.Max(TileZone(i, 1), LevelZone(i, lv)) : lv >= BaseMax(i) && DeepZones.ContainsKey(Nodes[i].id) ? DeepZone(i, lv) : TileZone(i, NextTileAt(i, lv));
        public bool TileStageLocked(int i,int tile) => false;   // 화면(SweepHudBay)이 부름 · 인양 작업 잠금은 없앰
        // 🪙 11-13 단계 칸 레벨별 해금 — 그 행성까지 살 수 있는 누적 레벨 (지구 · 달 · 화성 · 소행성대 · 목성 · 토성 · 천왕성 · 해왕성 · 카이퍼 · 오르트 · 계면 · 성간). 지구 몫은 전과 같음 · 뒤 행성마다 한두 단계씩 (전 5칸 띠: 화성 · 목성에 몰림)
        static readonly Dictionary<string, int[]> LevelPlan = new Dictionary<string, int[]>
        {   // 🌳 11-13 세분화 — 지구 ~ 목성 몫은 그대로 · 옛 마지막 단계를 토성 ~ 해왕성으로 당기고 그 뒤로 뒤 단계(곱하기)를 행성마다 2 ~ 5개 (전 c_pow 12 · c_spd 7 · c_rad 8 · c_fuel 10 · e_val 10 에서 끝)
            { "c_pow",  new[] { 5, 6, 7, 8, 9, 10, 11, 12, 14, 17, 21, 26 } },
            { "c_spd",  new[] { 1, 2, 3, 3, 4, 5, 6, 7, 9, 12, 16, 21 } },
            { "c_rad",  new[] { 2, 3, 4, 4, 5, 5, 6, 7, 8, 10, 13, 16 } },
            { "c_fuel", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 10, 12, 14, 16 } },
            { "e_val",  new[] { 1, 2, 3, 4, 5, 5, 6, 7, 8, 10, 12, 14 } },
        };
        // 🌳 11-13 세분화 뒤 단계 (LevelPlan 밖 칸) — 옛 최대 다음 단계부터 하나씩, 그 단계가 열리는 행성 순위
        static readonly Dictionary<string, int[]> DeepZones = new Dictionary<string, int[]>
        {
            { "m2_pow",   new[] { 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 11 } },   // 4 → 18
            { "m2_rate",  new[] { 6, 7, 8, 9, 10, 11 } },                               // 4 → 10
            { "m2_lens",  new[] { 6, 7, 8, 9, 10, 11 } },                               // 4 → 10
            { "m2_fuel",  new[] { 9, 10, 11 } },                                         // 4 → 7 (8 · 9 · 10 행성 뒤)
            { "d_n",      new[] { 6, 8, 10 } },                                          // 8 → 11 드론
            { "c_crit",   new[] { 6, 8, 10 } },                                          // 6 → 9
            { "c_double", new[] { 7, 10 } },                                             // 5 → 7
            { "d_reach",  new[] { 6, 8, 10 } },                                          // 5 → 8
            { "d_mag",    new[] { 6, 8, 10 } },                                          // 5 → 8
            { "b_pr",     new[] { 6, 8, 10 } },                                          // 6 → 9 블랙홀 흡입
            { "b_cap",    new[] { 6, 7, 9, 11 } },                                       // 6 → 10 블랙홀 용량
            { "b_br",     new[] { 7, 9, 11 } },                                          // 6 → 9 폭발 반경
            { "s_speed",  new[] { 6, 8, 10 } },                                          // 4 → 7 블랙홀 빈도
        };
        static int DeepZone(int i, int lv)
        {
            var arr = DeepZones[Nodes[i].id]; int k = Math.Max(0, Math.Min(arr.Length - 1, lv - BaseMax(i)));
            return Math.Max(TileZone(i, Tiles(i)), arr[k]);
        }
        /// <summary>뒤 단계 무게 — 같은 행성에 열리는 뒤 단계 중 몇 번째인지로 (단계 칸과 같은 .4 × 1.3^k)</summary>
        static double DeepWeight(int i, int lv)
        {
            var arr = DeepZones[Nodes[i].id]; int k = Math.Max(0, Math.Min(arr.Length - 1, lv - BaseMax(i))), c = 0;
            for (int q = 0; q < k; q++) if (arr[q] == arr[k]) c++;
            return LevelWeight(c);
        }
        /// <summary>단계 칸 i 를 lv 에서 한 단계 더 사려면 열려야 하는 행성 순위</summary>
        public static int LevelZone(int i, int lv)
        {
            if (!LevelPlan.TryGetValue(Nodes[i].id, out var plan)) return TileZone(i, 1);
            for (int z = 0; z < plan.Length; z++) if (lv < plan[z]) return z;
            return LastRank;
        }
        public static bool LevelPlanned(int i) => LevelPlan.ContainsKey(Nodes[i].id);
        static int LevelStart(int i, int z) => z <= 0 || !LevelPlan.TryGetValue(Nodes[i].id, out var plan) ? 0 : plan[Math.Min(z, plan.Length) - 1];
        // 🪙 11-13 칸 무게 — 판당 벌이 대비 상대 값 (전 weight 그대로) · 단계 칸 한 단계는 .4 × 1.3^(이 행성 몫 안 몇 번째)
        static double TileWeight(int i, int j)
        {
            var n = Nodes[i]; double weight = .55;
            if (IsForm(n.id) || IsWeaponNode(n.id)) weight = .5;
            else if (FormOf(n.id) != null) weight = n.id.EndsWith("_x") ? 1.2 : .45;
            else if (n.id.StartsWith("w_") && n.id.EndsWith("_a")) weight = 1.2;
            else if (n.id == "m3_core" || n.id.StartsWith("w_") && n.id.EndsWith("_x")) weight = 1.5;
            else if (KeyNodes.Contains(n.id)) weight = .7;
            else if (n.id.StartsWith("mg_") || n.id.StartsWith("q_")) weight = .5;
            return weight * (1 + .12 * (j - 1));
        }
        static double LevelWeight(int k) => .4 * Math.Pow(1.3, k);
        // 🪙 한 회사가 실제로 사는 몫 — 형태 전용 칸은 여섯 중 하나 · 보조 무기 줄은 일곱 중 셋
        static double BuyShare(string id)
        {
            if (IsForm(id) || FormOf(id) != null) return 1.0 / 6;
            foreach (var w in WeaponNode) if (w != null && (id == w || id.StartsWith(w + "_"))) return 3.0 / 7;
            if (id.StartsWith("l_") || id == "r_spare") return 0;
            return 1;
        }
        static double[] zoneWeight;
        /// <summary>행성 z 칸 무게 합 (실제로 사는 몫) — 값 = 벌이 × 몫 판 수 × 무게 ÷ 이 합</summary>
        static double ZoneWeight(int z)
        {
            if (zoneWeight == null)
            {
                var zw = new double[EndlessZone + 1];
                for (int i = 0; i < Nodes.Length; i++)
                {
                    var n = Nodes[i]; if (Retired(i) || n.id.StartsWith("p_") || EndlessNode(i)) continue;
                    double share = BuyShare(n.id); if (share <= 0) continue;
                    if (LevelPlan.ContainsKey(n.id)) { for (int l = 0; l < n.max; l++) { int lz = Math.Max(TileZone(i, 1), LevelZone(i, l)); if (lz > 0) zw[lz] += share * LevelWeight(Math.Max(0, l - LevelStart(i, lz))); } continue; }
                    for (int j = 1; j <= Tiles(i); j++) { int tz = TileZone(i, j); if (tz > 0 && tz < EndlessZone) zw[tz] += share * TileWeight(i, j); }
                    if (DeepZones.ContainsKey(n.id)) for (int l = BaseMax(i); l < n.max; l++) { int dz = DeepZone(i, l); if (dz > 0 && dz < EndlessZone) zw[dz] += share * DeepWeight(i, l); }   // 🌳 11-13 뒤 단계
                }
                zoneWeight = zw;
            }
            return Math.Max(1, zoneWeight[Math.Max(0, Math.Min(EndlessZone, z))]);
        }
        public static double ZoneWeightOf(int z) => ZoneWeight(z);   // 봇 · 시험용
        public bool ProgressionLocked(int i) => EndlessNode(i) ? !M.endless : NextZone(i)>ZoneOpen;
        public string ProgressionHint(int i) => EndlessNode(i)?Loc.T("무한 궤도에서 해금"):ZoneName[Math.Min(LastRank,NextZone(i))]+(Loc.En?" · reach this planet to unlock":" · 도착하면 해금");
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
            bool plan = LevelPlan.ContainsKey(n.id), deep = !plan && level >= BaseMax(i) && DeepZones.ContainsKey(n.id);   // 🌳 11-13 세분화 뒤 단계
            int z = plan ? Math.Max(TileZone(i, 1), LevelZone(i, level)) : deep ? DeepZone(i, level) : TileZone(i, j), lo = j == 1 ? 0 : TileLv(i, j - 1), hi = TileLvBase(i, j);
            double raw;
            if (z == 0 || n.id == "r_spare")
                raw = CostMul * 1.5 * EffFirst(i) * Math.Pow(n.mult, level) * (n.id == "c_pow" && level < 3 ? PowEarlyK : 1);
            else if (z == EndlessZone)
                raw = RegionBudget[LastRank] * 8 * Math.Pow(n.mult, j - 1) / Math.Max(1, hi - lo);
            else
            {   // 🪙 11-13 값 = 그 행성 판당 벌이 × 몫 판 수 × 이 칸 무게 ÷ 그 행성 무게 합 (전: RegionBudget × weight)
                double unit = RegionIncome[z] * RegionShare[z] / ZoneWeight(z);
                raw = plan ? unit * LevelWeight(Math.Max(0, level - LevelStart(i, z))) : deep ? unit * DeepWeight(i, level) : unit * TileWeight(i, j) / Math.Max(1, hi - lo);
            }
            return Math.Ceiling(raw * (1 - .15 * Cr(2)) * (1 - .05 * Lv("e_used")) * Inflation);
        }
    }
}
