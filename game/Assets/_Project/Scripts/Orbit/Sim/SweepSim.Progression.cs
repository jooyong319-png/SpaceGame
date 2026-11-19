using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public const string ProgressionVersion = "1113-skills-v1";   // 🌳 11-13 세분화 · 새 스킬 68 (전 1113-income-v1)   // 🪙 11-13 칸 값 = 행성 실측 벌이 × 몫 (전 1113-voyage-v8)
        // Explicit content schedule. Prices never determine unlock regions.
        // EndlessZone (= PlanetCount) is the endless campaign; node indices and saved levels stay unchanged. 숫자는 행성 순위 · 🪐 11-14 행성 15 로 밀었음 (옛 4 → 5 · 5 → 7 · 6~ → +3) · 새 행성 몫: 케레스 4 = 교차 핵심 다섯 · k_eco / 유로파 6 = 증폭 다섯 · d_pair / 타이탄 8 = mg_drone · mg_omen · q_meteor · d_fact · k_route
        static readonly Dictionary<string, int> ProgressionZones = new Dictionary<string, int>
        {
            { "c_pow", 0 },
            { "c_rad", 0 },
            { "c_spd", 0 },
            { "c_fuel", 0 },
            { "c_crit", 2 },
            { "c_double", 2 },
            { "c_magnet", 2 },
            { "c_over", 2 },
            { "d_n", 2 },
            { "d_spd", 2 },
            { "d_reach", 2 },
            { "d_mag", 2 },
            { "d_sig", 2 },
            { "d_grade", 2 },
            { "d_fix", 5 },
            { "d_pair", 6 },
            { "d_fact", 8 },
            { "b_n", 2 },   // 11-18 H 케레스 → 화성 되돌림 (G 에서 케레스로 옮기니 서리 외 형태가 20분씩 느려지고 레이저 파산 1 → 5/20 · 블랙홀 피해 몫이 약한 형태에서 큼)   // 11-18 G 블랙홀 화성 → 케레스 (설계 34분 · 전 26.8분) · 폭발 탱크 · 기폭 · 폭발 반경 · 적금 · 부품 거래 부모는 설계 §5.3 대로 (Data.cs)
            { "c_find", 2 },
            { "s_speed", 1 },
            { "b_pr", 1 },
            { "b_cap", 1 },
            { "b_pf", 2 },
            { "b_br", 2 },
            { "b_chain", 3 },
            { "b_pack", 5 },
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
            { "w_orb_x", 11 },
            { "w_whip_x", 12 },
            { "w_vac_x", 13 },
            { "w_mine_x", 12 },
            { "w_holo_x", 14 },
            { "w_mag_x", 14 },
            { "w_rail_x", 14 },
            { "w_hub", 1 },
            { "w_orb", 2 },   // 11-18 C 보조 무기 앞 셋을 형태 뒤로 한 칸씩 — 포격 화성 · 채찍 소행성대 · 기뢰 케레스 (행성마다 하나 · 3개까지 C안 그대로 · 설계 24 · 26 · 32분)   // 🔫 11-13 C안 — 보조 무기는 행성마다 하나: 달 궤도 포격 · 화성 채찍 · 소행성대 기뢰 · 목성 진공 · 토성 홀로 · 천왕성 자석 · 해왕성 레일건 (강화 +1 · 각성 +3 · 특화 +4 행성)
            { "w_orb_u", 2 },
            { "w_orb_a", 5 },
            { "w_whip", 3 },
            { "w_whip_u", 3 },
            { "w_whip_a", 7 },
            { "e_shop", 2 },
            { "k_claw", 5 },
            { "k_drone", 7 },
            { "k_bh", 7 },
            { "k_eco", 4 },
            { "k_route", 8 },
            { "w_slot2", 3 },
            { "q_auto", 3 },
            { "q_debt", 3 },
            { "q_meteor", 8 },
            { "q_sling", 10 },
            { "q_rock", 11 },
            { "q_gold", 3 },
            { "w_vac", 5 },
            { "w_vac_u", 7 },
            { "w_vac_a", 10 },
            { "w_mine", 4 },
            { "w_mine_u", 5 },
            { "w_mine_a", 9 },
            { "w_holo", 7 },
            { "w_holo_u", 9 },
            { "w_holo_a", 11 },
            { "w_mag", 9 },
            { "w_mag_u", 10 },
            { "w_mag_a", 12 },
            { "w_rail", 10 },
            { "w_rail_u", 11 },
            { "w_rail_a", 13 },
            { "x_claw_arm", 4 },
            { "x_arm_drone", 4 },
            { "x_drone_bh", 4 },
            { "x_bh_eco", 4 },
            { "x_route_claw", 4 },
            { "i_claw", 6 },
            { "i_drone", 6 },
            { "i_bh", 6 },
            { "i_eco", 6 },
            { "i_route", 6 },
            { "w_orb_e", 7 },
            { "w_whip_e", 9 },
            { "w_vac_e", 11 },
            { "w_mine_e", 10 },
            { "w_holo_e", 12 },
            { "w_mag_e", 13 },
            { "w_rail_e", 14 },
            { "l_luck", 2 },
            { "l_free", 2 },
            { "l_jack", 3 },
            { "v_volley", 2 },
            { "l_wild", 2 },
            { "l_again", 2 },
            { "e_convoy", 2 },
            { "s_tanker", 1 },
            { "b_tank", 3 },
            { "b_det", 3 },
            { "c_spin", 2 },
            { "s_recycle", 2 },
            { "e_brink", 2 },
            { "b_ignite", 3 },
            { "d_escort", 2 },
            { "t_main", 1 },
            { "m2_pow", 2 },
            { "m2_rate", 2 },
            { "m2_lens", 2 },
            { "m2_fuel", 2 },
            { "f_harpoon", 2 },
            { "f_tesla", 2 },
            { "f_missile", 2 },
            { "f_frost", 2 },
            { "f_clus", 2 },
            { "f_laser", 2 },
            { "fh_a", 2 },
            { "fh_b", 2 },
            { "fh_c", 3 },
            { "fh_x", 5 },
            { "ft_a", 2 },
            { "ft_b", 2 },
            { "ft_c", 3 },
            { "ft_x", 5 },
            { "fm_a", 2 },
            { "fm_b", 2 },
            { "fm_c", 3 },
            { "fm_x", 5 },
            { "ff_a", 2 },
            { "ff_b", 2 },
            { "ff_c", 3 },
            { "ff_x", 5 },
            { "fc_a", 2 },
            { "fc_b", 2 },
            { "fc_c", 3 },
            { "fc_x", 5 },
            { "fl_a", 2 },
            { "fl_b", 2 },
            { "fl_c", 3 },
            { "fl_x", 5 },
            { "m3_gate", 2 },
            { "m3_twin", 7 },
            { "m3_heat", 2 },
            { "m3_awk", 7 },
            { "m3_core", 12 },
            { "mg_push", 2 },
            { "mg_mark", 2 },
            { "mg_chill", 2 },
            { "mg_link", 3 },
            { "mg_crush", 3 },
            { "mg_ember", 3 },
            { "mg_gold", 2 },
            { "mg_shard", 7 },
            { "mg_arc", 7 },
            { "mg_collapse", 7 },
            { "mg_drone", 8 },
            { "mg_omen", 8 },
            { "mg_echo", 11 },
            { "mg_core", 12 },
            { "r_spare", 0 },
            { "o_mega", 12 },   // 🗺 11-13 광역 궤도는 행성 순위 9 부터 (전 2)
            { "k_supply", 1 },
            { "k_after", 7 },
            { "k_vault", 10 },
            // 🌳 11-13 새 스킬 68 — 행성 테마 · 항해 연계 · 시너지 · 보조 무기 전용 (여러 단계 칸은 그 행성 · +1 · +2 행성에 한 단계씩)
            { "t_line", 0 },
            { "e_moonv", 1 }, { "c_first", 1 }, { "e_chip", 1 }, { "v_launch", 1 },
            { "e_storm", 2 }, { "c_big", 2 }, { "t_rover", 2 }, { "v_legfuel", 2 },
            { "z_belt", 3 }, { "t_ore", 3 }, { "t_vein", 3 }, { "b_rock", 3 }, { "v_arrive", 3 }, { "v_chase", 3 }, { "y_weapval", 3 },
            { "z_jup", 5 }, { "t_spot", 5 }, { "b_long", 5 }, { "v_sweep", 5 }, { "y_holeval", 5 },
            { "z_sat", 7 }, { "t_ice", 7 }, { "c_frzx", 7 }, { "s_cell", 7 }, { "v_front", 7 }, { "y_dronecrit", 7 },
            { "z_ura", 9 }, { "t_cryst", 9 }, { "c_shard", 9 }, { "b_echo", 9 }, { "v_reclaim", 9 }, { "y_chainval", 9 },
            { "z_nep", 10 }, { "t_gust", 10 }, { "g_tri", 10 }, { "d_gate", 10 }, { "y_blastgate", 10 },
            { "z_kui", 11 }, { "t_comet", 11 }, { "c_pierce", 11 }, { "e_relic", 11 },
            { "z_oort", 12 }, { "t_knot", 12 }, { "b_knot", 12 }, { "y_holegate", 12 },
            { "z_helio", 13 }, { "t_rev", 13 }, { "b_nova", 13 }, { "e_wave", 13 },
            { "z_inter", 14 }, { "t_cal", 14 }, { "c_final", 14 }, { "e_final", 14 },
            { "w_orb_p", 2 }, { "w_orb_q", 3 }, { "w_whip_p", 3 }, { "w_whip_q", 5 }, { "w_mine_p", 5 }, { "w_mine_q", 7 }, { "w_vac_p", 7 }, { "w_vac_q", 9 },
            { "w_holo_p", 9 }, { "w_holo_q", 10 }, { "w_mag_p", 10 }, { "w_mag_q", 11 }, { "w_rail_p", 11 }, { "w_rail_q", 12 },
            // 🖱 11-14 손 조작 연계 5 — 칸 한 개씩 행성 하나씩 (밀집 착탄 소행성대 · 관문 정조준 목성 · 표식 줄 화성부터)
            { "h_salvo", 3 }, { "h_salvogate", 5 }, { "h_markhop", 2 }, { "h_markchain", 3 }, { "h_markdrone", 4 },
            // 🌌 11-18 특수 칸 무기 — 천왕성 9 · 카이퍼 벨트 11 · 태양권 계면 13 (강화는 같은 행성 · 각성은 성간 14 자동)
            { "w_worm", 9 }, { "w_worm_u", 9 }, { "w_stop", 11 }, { "w_stop_u", 11 }, { "w_nova", 13 }, { "w_nova_u", 13 },
        };
        static readonly Dictionary<string, int[]> ProgressionSteps = new Dictionary<string, int[]>
        {
            { "o_wide", new[] { 0, 1, 3, 9, 12 } },   // 🗺 11-13 맵 20단계 — 1~2 · 3~5 · 6~9 · 10~14 · 15~20 단계가 행성 순위 0 · 1 · 3 · 6 · 9 부터 (전 {0,0,1,2,2} 면 화성에서 최대)
            // 🪨 11-15 2차 ⑦ 소행성대 정비 — 세 단계가 소행성대에서 다 열린다 (전: 그 행성 · +1 · +2 에 한 단계씩 → 떠날 때 늘 1단계 · 한 방/체력 0.57 → 0.82 · 이제 → 1.31 「다시 시원해짐」). 뒤 행성 정비까지 다 당기면 도착 한 방/체력이 1~2.9 · 토성 · 천왕성 · 카이퍼 · 오르트 4판 미만 · 관문이 안 막혀 소행성대만
            { "z_belt", new[] { 3, 3, 3 } },
            { "m2_fuel", new[] { 2, 5, 9, 11 } },
            { "m2_rate", new[] { 2, 3, 7, 10 } },
            { "m2_pow", new[] { 2, 2, 5, 9 } },   // 11-18 B 초반 답답 — 주포 출력은 화성부터 (형태 전 벌이로는 못 사는 값 · 형태 뒤 몰아 사기) (전 1, 2, 5, 9)
            { "m2_lens", new[] { 2, 2, 5, 9 } },   // 11-18 B (전 1, 2, 5, 9)
            { "c_find", new[] { 2, 5, 9, 11, 13 } },
            { "s_tanker", new[] { 3, 9, 12 } },
            { "e_convoy", new[] { 2, 8, 12 } },   // 11-18 F 호송 2단계 큰 금고 타이탄 · 3단계 두 줄 오르트 (전: 화성에서 셋 다 · 두 줄 43분 → 설계 64 · 98분)
            { "d_fix", new[] { 5, 10, 13 } },
            { "m3_awk", new[] { 7, 9 } }
        };
        // 🪙 11-13 칸 값 기준 벌이 = 그 행성이 최전선일 때 판당 벌이 (봇 = 사장님 자동 조준 · pacing planet 8 · bal 20 으로 맞춤. 봇 실측 평균 340 · 6800 · 20만 · 180만 · 1400만 · 1.2억 · 4.8억 · 31억 · 100억 · 430억 · 2200억 · 8200억 — 소행성대~카이퍼는 실측의 약 2배로 둬 몫이 큼). 전 RegionBudget(고정 예산)는 실제 벌이와 달라 달 47판 벽 · 화성부터 판마다 20~50개 삼
        // 11-18 B 달 3천 → 300 (형태 전 빔 벌이 판당 100~200) · 화성 15만 → 2.5만 (형태 전엔 못 사고 형태 뒤 몰아 사기 · 소행성대 전 따라잡기)
        public static readonly double[] RegionIncome = { 300, 300, 2.5e4, 3e6, 9.5e6, 3e7, 7.7e7, 2e8, 4.5e8, 1e9, 5e9, 2e10, 7e10, 2.5e11, 8e11 };   // 🪐 11-14 행성 15 — 케레스 · 유로파 · 타이탄은 앞뒤 사이(기하평균)
        // 🪙 11-13 그 행성 칸을 (봇 · 사람이 실제로 사는 몫만큼) 다 사는 데 드는 판 수 — 행성 5~20판 목표 (관문은 이 몫의 일부로 깸)
        public static readonly double[] RegionShare = { 0, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8 };   // 🌳 11-13 9~12 로 늘려 봤으나 완납 104분 · 파산 6/20 (살 칸에 돈이 묶여 청구서를 놓침) → 8 그대로   // 11-13 10 → 8 (봇 bal 20: 끝 138 → 119분)
        public static double FormCostK = 0.012;   // 11-18 B 주포 형태 값 배수 (화성 칸 값 기준 약 350 · 청구서 3장 납부 뒤 바로 사는 값 · 첫 큰 선택 18~23분)
        public static double ArrivalRuns = 2;   // 🪙 11-13 새 행성 첫 도착 보상 (최근 판당 벌이 × 이 수 · 소행성대부터)
        public static readonly double[] RegionBudget = { 250, 6000, 100000, 1500000, 3870000, 10000000, 38700000, 150000000, 548000000, 2000000000, 15000000000, 80000000000, 300000000000, 1000000000000, 2500000000000 };   // 무한 궤도 칸 값에만 씀
        public static readonly double[] RegionValueK = { 1, 1, 1, .95, .925, .9, .875, .85, .825, .8, .75, .7, .65, .6, .55 };   // 🪐 11-14 행성 15 (끼운 셋은 앞뒤 사이)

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
        // 🪙 11-13 단계 칸 레벨별 해금 — 그 행성까지 살 수 있는 누적 레벨 (지구 · 달 · 화성 · 소행성대 · 케레스 · 목성 · 유로파 · 토성 · 타이탄 · 천왕성 · 해왕성 · 카이퍼 · 오르트 · 계면 · 성간 — 11-14 끼운 셋은 앞 행성 값 그대로). 지구 몫은 전과 같음 · 뒤 행성마다 한두 단계씩 (전 5칸 띠: 화성 · 목성에 몰림)
        static readonly Dictionary<string, int[]> LevelPlan = new Dictionary<string, int[]>
        {   // 11-18 B 초반 답답 — c_spd 지구 1 · 달 2 → 0 · 1 (화성부터 그대로 · c_pow 단계 수는 그대로 두고 형태 전 효과만 작게 SweepSim.cs EarlyBeam)   // 🌳 11-13 세분화 — 지구 ~ 목성 몫은 그대로 · 옛 마지막 단계를 토성 ~ 해왕성으로 당기고 그 뒤로 뒤 단계(곱하기)를 행성마다 2 ~ 5개 (전 c_pow 12 · c_spd 7 · c_rad 8 · c_fuel 10 · e_val 10 에서 끝)
            { "c_pow",  new[] { 5, 6, 7, 8, 8, 9, 9, 10, 11, 12, 13, 14, 17, 21, 26 } },   // 11-18 G 타이탄 · 천왕성 · 해왕성 한 단계씩 (전 10 · 11 · 12 · D 정체 60~65분)
            { "c_spd",  new[] { 0, 1, 3, 3, 3, 4, 4, 5, 5, 6, 7, 9, 12, 16, 21 } },
            { "c_rad",  new[] { 2, 3, 4, 4, 4, 5, 5, 5, 5, 6, 7, 8, 10, 13, 16 } },
            { "c_fuel", new[] { 1, 2, 3, 4, 4, 5, 5, 6, 6, 7, 8, 10, 12, 14, 16 } },
            { "e_val",  new[] { 1, 2, 3, 4, 4, 5, 5, 5, 5, 6, 7, 8, 10, 12, 14 } },
        };
        // 🌳 11-13 세분화 뒤 단계 (LevelPlan 밖 칸) — 옛 최대 다음 단계부터 하나씩, 그 단계가 열리는 행성 순위
        static readonly Dictionary<string, int[]> DeepZones = new Dictionary<string, int[]>
        {
            { "m2_pow",   new[] { 7, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13, 14, 14, 14 } },   // 4 → 18
            { "m2_rate",  new[] { 9, 10, 11, 12, 13, 14 } },                               // 4 → 10
            { "m2_lens",  new[] { 9, 10, 11, 12, 13, 14 } },                               // 4 → 10
            { "m2_fuel",  new[] { 12, 13, 14 } },                                         // 4 → 7 (8 · 9 · 10 행성 뒤)
            { "d_n",      new[] { 9, 11, 13 } },                                          // 8 → 11 드론
            { "c_crit",   new[] { 9, 11, 13 } },                                          // 6 → 9
            { "c_double", new[] { 10, 13 } },                                             // 5 → 7
            { "d_reach",  new[] { 9, 11, 13 } },                                          // 5 → 8
            { "d_mag",    new[] { 9, 11, 13 } },                                          // 5 → 8
            { "b_pr",     new[] { 9, 11, 13 } },                                          // 6 → 9 블랙홀 흡입
            { "b_cap",    new[] { 9, 10, 12, 14 } },                                       // 6 → 10 블랙홀 용량
            { "b_br",     new[] { 10, 12, 14 } },                                          // 6 → 9 폭발 반경
            { "s_speed",  new[] { 9, 11, 13 } },                                          // 4 → 7 블랙홀 빈도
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
            if (id.StartsWith("l_") || id == "r_spare" || id.StartsWith("h_")) return 0;   // 🖱 11-14 손 조작 칸은 봇이 안 산다 → 행성 몫(다른 칸 값)에서 뺀다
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
        public bool ProgressionLocked(int i) => EndlessNode(i) ? !M.endless && !InterRepeatOpen(i) : NextZone(i)>ZoneOpen || FormBillLocked(i);
        /// <summary>11-18 H 성간에 닿으면 무한 궤도 반복 강화 둘(✦ 과충전 포신 · ✦ 시세 조작)을 연다 — 마지막 청구서까지 살 것이 남게 (전: 마지막 구매 뒤 완납까지 무구매 P50 5.6분)</summary>
        public static readonly HashSet<string> InterRepeat = new HashSet<string> { "m_claw", "m_val" };
        public bool InterRepeatOpen(int i) => !M.endless && InterRepeat.Contains(Nodes[i].id) && ZoneOpen >= LastRank;
        public static double InterRepeatRuns = 1.5;   // 첫 단계 값 = 성간 판당 벌이 × 이 수 · 단계마다 ×2
        public string ProgressionHint(int i) => EndlessNode(i)?(InterRepeat.Contains(Nodes[i].id)?Loc.T("무한 궤도 · 성간에서 해금"):Loc.T("무한 궤도에서 해금")):NextZone(i)<=ZoneOpen&&FormBillLocked(i)?Bills[FormBill-1].t+(Loc.En?" · pay to unlock":" 납부 뒤 해금"):ZoneName[Math.Min(LastRank,NextZone(i))]+(Loc.En?" · reach this planet to unlock":" · 도착하면 해금");
        /// <summary>11-18 B 첫 회사의 주포 형태는 청구서 3장(궤도 사용료) 납부 뒤 — 화성에서 형태 없이 버틴 뒤 첫 큰 선택 (18~23분). 봇이 싼 칸부터 사서 형태 시점이 9~40분으로 흔들리던 것 · 두 번째 회사부터는 없음</summary>
        public bool FormBillLocked(int i) => IsForm(Nodes[i].id) && M.company <= 1 && !M.endless && S.bill < FormBill && ZoneOpen < RankOf(OBelt);   // 소행성대가 열린 저장은 청구서와 상관없이 열림
        public const int FormBill = 1;                                        // 🧾 11-19 할부 6장 — 1차 납부 + 화성 (전 청구서 3장 · 궤도 사용료)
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
            if (!M.endless && InterRepeat.Contains(n.id)) raw = RegionIncome[LastRank] * InterRepeatRuns * Math.Pow(2, level);   // 11-18 H 성간 반복 강화 값
            if (IsForm(n.id)) raw *= FormCostK;   // 11-18 B 형태는 화성에서 형태 전 벌이로 몇 판 모아 사는 값 (화성 칸 값 그대로면 형태 전 벌이로 못 삼)
            return Math.Ceiling(raw * (1 - .15 * Cr(2)) * (1 - .05 * Lv("e_used")) * Inflation);
        }
    }
}
