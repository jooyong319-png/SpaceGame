using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🌳 트리 — 칸 값 · 칸 상태 · 구역 (09-28 나눔)
    public sealed partial class SweepSim
    {
        public static readonly string[] ForkNames = { Loc.T("사격"), Loc.T("드론"), Loc.T("블랙홀"), Loc.T("초신성"), Loc.T("경제"), Loc.T("레이저"), Loc.T("전격 구체"), Loc.T("진공 청소기"), Loc.T("기뢰"), Loc.T("냉동"), Loc.T("분열탄"), Loc.T("레일건"), Loc.T("궤도 포격") };
        public static readonly string[,] ForkSideNames = { { Loc.T("속사"), Loc.T("강타") }, { Loc.T("대군"), Loc.T("정예") }, { Loc.T("흡입"), Loc.T("폭발") }, { Loc.T("거성"), Loc.T("성단") }, { Loc.T("현찰"), Loc.T("적립") }, { Loc.T("레이저 각성"), Loc.T("굴절 거울") }, { Loc.T("✨ 각성 · 뇌운 핵"), Loc.T("번개 사슬") }, { Loc.T("진공 청소기 각성"), Loc.T("압축 발사") }, { Loc.T("기뢰 각성"), Loc.T("추적 기뢰") }, { Loc.T("✨ 각성 · 절대영도"), Loc.T("빙하 창") }, { Loc.T("✨ 각성 · 파쇄 성운"), Loc.T("역집중탄") }, { Loc.T("레일건 각성"), Loc.T("반사 궤도") }, { Loc.T("궤도 포격 각성"), Loc.T("유도 포격") } };
        static readonly string[][][] ForkIds =
        {
            new[] { new[] { "c_spin", "c_over", "f_chainload", "x_barrage" }, new[] { "c_crit", "z3_split", "z1_cross", "z1_lock", "z7_mark", "z4_split", "c_first", "c_double", "f_execute", "x_smite", "z10_nail" } },
            new[] { new[] { "d_pair", "z2_patrol", "z5_herd", "f_swarm", "x_horde" }, new[] { "d_king", "z2_scout", "d_grade", "d_sig", "f_spot", "x_elite", "z8_merge", "z8_pincer", "z10_choir" } },
            new[] { new[] { "b_pr", "z3_shell", "z3_fan", "z6_suckshot", "b_pf", "b_pack", "q_sling", "m_bh" }, new[] { "b_br", "b_after", "b_chain", "q_meteor", "x_collapse", "z10_cut" } },
            new[] { new[] { "n_feed", "n_blast", "f_heavy", "z4_cut", "x_hyper", "z9_sun" }, new[] { "n_twin", "f_comet", "x_cluster", "z11_shower", "z11_comb" } },
            new[] { new[] { "e_vault", "z2_cash", "e_att", "e_tip", "e_brink", "x_cash", "z9_jackpot" }, new[] { "e_save", "e_used", "e_shop", "x_compound", "z9_shell" } },
            new[] { new[] { "w_laser_a" }, new[] { "w_laser_b" } },
            new[] { new[] { "w_chain_a" }, new[] { "w_chain_b" } },
            new[] { new[] { "w_vac_a" }, new[] { "w_vac_b" } },
            new[] { new[] { "w_mine_a" }, new[] { "w_mine_b" } },
            new[] { new[] { "w_frz_a" }, new[] { "w_frz_b" } },
            new[] { new[] { "w_clus_a" }, new[] { "w_clus_b" } },
            new[] { new[] { "w_rail_a" }, new[] { "w_rail_b" } },
            new[] { new[] { "w_orb_a" }, new[] { "w_orb_b" } }
        };
        public static readonly HashSet<string> BigNodes = new HashSet<string> { "c_pow", "w_laser", "d_n", "b_n", "n_seed", "v_volley", "w_clus", "w_rail", "w_orb", "x_route_claw", "g_curtain", "z11_clean", "z0_weak", "z1_weak", "z2_weak", "z3_weak", "z4_armor", "z5_weak", "z6_weak", "z7_weak", "z8_range", "z9_weak", "z10_weak", "z11_weak" };
        static readonly string[] PlanetBigOne = { "c_pow", "w_laser", "d_n", "b_n", "n_seed", "v_volley", "w_clus", "w_rail", "w_orb", "x_route_claw", "g_curtain", "z11_clean" };
        static readonly string[] PlanetBigTwo = { "z0_weak", "z1_weak", "z2_weak", "z3_weak", "z4_armor", "z5_weak", "z6_weak", "z7_weak", "z8_range", "z9_weak", "z10_weak", "z11_weak" };
        static readonly int[] PlanetMajorFork = { -1, 0, 1, 2, 3, 6, 7, 8, 9, 10, 11, 12 };
        public static string PlanetBigOneId(int z) => PlanetBigOne[z];
        public static string PlanetBigTwoId(int z) => PlanetBigTwo[z];
        public static int PlanetMajorForkId(int z) => PlanetMajorFork[z];
        public string PlanetStepNeed(int i)
        {
            if (i < 0 || i >= NodeCount || S.lv[i] > 0 || Nodes[i].id.StartsWith("p_")) return "";
            int z = Zone[i]; if (z < 0 || z >= PlanetBigOne.Length || z > ZoneOpen) return "";
            string id = Nodes[i].id;
            if (z <= AutoUnlockZone) return ""; // Early upgrades use their visible chain prerequisites only.
            if (id == PlanetBigOne[z])
            {
                int bought = 0; for (int j = 0; j < NodeCount; j++) if (j != i && Zone[j] == z && !Retired(j) && !Nodes[j].id.StartsWith("p_") && S.lv[j] > 0) bought++;
                return bought >= (z == 0 ? 1 : 2) ? "" : Loc.T("작은 칸 먼저");   // 임시값
            }
            if (id == PlanetBigTwo[z])
            {
                if (Lv(PlanetBigOne[z]) == 0) return Loc.T("새 장난감 먼저");
                int major = PlanetMajorFork[z]; if (major >= 5 && ForkChosen(major) < 0) return Loc.T("갈림 먼저");
            }
            int fork = ForkOf(i);
            if (fork >= 0 && ForkFirstZone(fork) == z && Lv(PlanetBigOne[z]) == 0) return Loc.T("새 장난감 먼저");
            return "";
        }
        static readonly HashSet<string> FinishIds = new HashSet<string> { "x_barrage", "x_smite", "x_horde", "x_elite", "m_bh", "x_collapse", "x_hyper", "x_cluster", "x_cash", "x_compound", "w_laser_x", "w_laser_bx", "w_chain_bx", "w_vac_x", "w_vac_bx", "w_mine_x", "w_mine_bx", "w_frz_bx", "w_clus_bx", "w_rail_x", "w_rail_bx", "w_orb_x", "w_orb_bx" };
        public int ForkOf(int i) { if (i < 0 || i >= NodeCount) return -1; for (int f = 5; f < ForkIds.Length; f++) for (int s = 0; s < 2; s++) if (Array.IndexOf(ForkIds[f][s], Nodes[i].id) >= 0) return f; return -1; }
        public int SideOf(int i) { int f = ForkOf(i); if (f < 0) return -1; return Array.IndexOf(ForkIds[f][0], Nodes[i].id) >= 0 ? 0 : 1; }
        public int ForkChosen(int fork) { if (fork < 5 || fork >= ForkIds.Length) return -1; for (int side = 0; side < 2; side++) foreach (var id in ForkIds[fork][side]) if (Lv(id) > 0) return side; return -1; }
        public bool CrossReady(int i)
        {
            if (i < 0 || i >= NodeCount) return true;
            switch (Nodes[i].id)
            {
                case "x_mis_load": return Lv("c_spin") > 0 && Ship == MissileShip;
                case "x_har_crit": return Lv("c_first") > 0 && Ship == HarpoonShip;
                case "x_eclipse": return Lv("n_twin") > 0 && Lv("b_pr") > 0;   // 성단 + 흡입 (갈림 2 = 블랙홀)
                case "x_resonance": return Ship == 0 && Lv("w_laser") > 0;
                default: return true;
            }
        }
        public string CrossNeed(int i)
        {
            if (i < 0 || i >= NodeCount) return "";
            switch (Nodes[i].id)
            {
                case "x_mis_load": return ReadoutText("예열 포신 + 미사일 주포", "Heated barrel + missile primary");
                case "x_har_crit": return ReadoutText("첫 발 강타 + 작살 주포", "First-hit boost + harpoon primary");
                case "x_eclipse": return ReadoutText("쌍둥이 별 + 흡입 반경", "Twin stars + black-hole pull radius");
                case "x_resonance": return Loc.T("빔 주포 + 보조 레이저");
                default: return "";
            }
        }
        public bool ForkLocked(int i) { int f = ForkOf(i); return f >= 0 && S.lv[i] == 0 && ForkChosen(f) >= 0 && ForkChosen(f) != SideOf(i); }
        public static bool IsFinish(string id) => FinishIds.Contains(id) && !Retired(NodeIx[id]);   // ★ 가지 완성 칸
        public bool FinishReady(int i) { if (!FinishIds.Contains(Nodes[i].id) || Retired(i)) return true; int f = ForkOf(i), side = SideOf(i); if (f < 0) return true; foreach (var id in ForkIds[f][side]) { int j = NodeIx[id]; if (j != i && !Retired(j) && S.lv[j] < Nodes[j].max) return false; } return true; }
        // ───────────────────────── 트리
        public double Cost(int i) => CostAt(i, S.lv[i]);
        public const double CostMul = 4.5;                                   // 💰 09-26 사장님 「아직도 너무 싸」 — 칸 값 전체 배수 (봇으로 맞춤)
        static double FormerKeyPrice(int i)
        {
            var par = Layout[Nodes[i].id].par;
            return 3 * EffFirst(NodeIx.TryGetValue(par, out int near) ? near : Math.Max(0, i - 1));   // 임시값
        }
        double CostAt(int i, int l)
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

        // 🔴 칸 = 한 번 사기 (사장님 09-23: "한 칸에 1/3 이런식 말고 무조건 다음칸으로 넘어가지는 방식")
        //    레벨이 여럿인 칸은 많아야 셋으로 나눈다 — 한 칸이 여러 레벨을 한꺼번에 올리고, 가격은 그 레벨들 값을 합친 것
        public static bool Infinite(int i) => false;                     // ∞ 무한 칸은 없앴다 — 5단계 일반 칸 (09-26)
        public static int Tiles(int i) => Infinite(i) ? 1 : Math.Min(Nodes[i].max, 3);
        /// <summary>j번째 칸을 사면 되는 레벨 — 앞 칸은 작게(1레벨), 뒤로 갈수록 크게. 12레벨이면 1 · 3 · 5 · 8 · 12</summary>
        public static int TileLv(int i, int j)
        {
            if (Infinite(i)) return 1;
            int T = Tiles(i), max = Nodes[i].max;
            if (j >= T) return max;
            int v = Math.Max(j, (int)Math.Round(max * Math.Pow((double)j / T, 1.6)));
            return Math.Min(v, max - (T - j));
        }
        public static int LevelTile(int i, int level) { for (int k = 1; k <= Tiles(i); k++) if (level < TileLv(i, k)) return k; return Tiles(i); }
        public static int TileZone(int i, int k)
        {
            return Zone[i];
        }
        public int NextTile(int i) { for (int j = 1; j <= Tiles(i); j++) if (TileLv(i, j) > S.lv[i]) return j; return Tiles(i) + 1; }
        public static bool GradualSkill(int i) => Nodes[i].id == "o_wide";   // 🗺 11-13 궤도 확장은 한 번에 한 단계 (맵이 커지는 게 매번 느껴지게)
        public int PurchaseLevel(int i) => GradualSkill(i) ? Math.Min(Nodes[i].max, S.lv[i] + 1) : TileLv(i, NextTile(i));
        public double TileCost(int i)
        {
            if (Infinite(i)) return CostAt(i, S.lv[i]);
            int j = NextTile(i); if (j > Tiles(i)) return 0;
            double c = 0; for (int l = S.lv[i]; l < PurchaseLevel(i); l++) c += CostAt(i, l);
            return c;
        }
        // Read-only quote for a displayed purchase stage, including legacy partial progress.
        public double StageCost(int i, int from, int to)
        {
            double cost = 0;
            for (int level = Math.Max(from, S.lv[i]); level < to; level++) cost += CostAt(i, level);
            return cost;
        }
        public bool BuyTile(int i)
        {
            if (!R.over || State(i) != NodeSt.Can) return false;
            int fork = ForkOf(i), chosen = fork < 0 ? -1 : ForkChosen(fork);
            S.cash -= TileCost(i); S.lv[i] = Infinite(i) ? S.lv[i] + 1 : PurchaseLevel(i);
            var id = Nodes[i].id;
            if (id == "e_shop") RollShop();
            int pi = Array.IndexOf(PlanetNode, id); if (pi > 0) PlanetBought(pi);
            if (id == "e_quest" && S.lv[i] == 1 && S.contract < 0) RollContract();
            Emit(SwEv.NodeBought, 0, 0, i, S.lv[i]);
            if (fork >= 0 && chosen < 0) Emit(SwEv.ForkChosen, 0, 0, SideOf(i), fork);
            return true;
        }
        public bool BranchOpen(string br) => true;                        // 가지는 처음부터 다 보인다 — 값으로만 막는다 (09-24)
        // 🪐 행성 구역 (09-24 사장님 6·21번 「지구에선 여기까지 · 다 찍어야 다음 행성」) — 칸마다 구역(= 항로 순위).
        //    구역은 첫 가격으로 나누고 부모보다 앞설 수 없다. 항로 칸은 앞 행성 구역. 핵심 · 무한 · 네 번째 고리는 「다 찍기」에서 뺀다
        public static readonly double[] ZoneCost = { 120, 1200, 12000, 150000, 2000000 };   // 구역 칸 합 ≈ 다음 항로 값 (봇으로 맞춤)   // 지구 · 달 · 화성 · 소행성대 · 목성 · (그 위 토성)
        public static readonly string[] ZoneName = { Loc.T("지구"), Loc.T("달"), Loc.T("화성"), Loc.T("소행성대"), Loc.T("목성"), Loc.T("토성"), Loc.T("천왕성"), Loc.T("해왕성"), Loc.T("카이퍼 벨트"), Loc.T("오르트 구름"), Loc.T("태양권 계면"), Loc.T("성간 공간") };
        static int[] zone;
        static readonly Dictionary<string, int> ZoneFix = new Dictionary<string, int> { { "o_mega", 9 }, { "fm_x", 4 }, { "fh_x", 4 }, { "m_claw", 5 }, { "m_crit", 5 }, { "m_fuel", 6 }, { "m_drone", 6 }, { "i_drone", 6 }, { "i_claw", 6 }, { "m_dcount", 7 }, { "m_bh", 7 }, { "i_bh", 7 }, { "m_route", 9 }, { "i_route", 9 }, { "m_val", 10 }, { "i_eco", 11 }, { "w_laser", 2 }, { "w_laser_u", 3 }, { "w_laser_a", 4 }, { "w_laser_e", 5 }, { "w_laser_x", 9 }, { "w_chain", 2 }, { "w_chain_u", 3 }, { "w_chain_a", 4 }, { "w_vac", 2 }, { "w_vac_u", 3 }, { "w_vac_a", 4 }, { "w_vac_e", 5 }, { "w_vac_x", 9 }, { "w_mine", 2 }, { "w_mine_u", 3 }, { "w_mine_a", 4 }, { "w_mine_e", 5 }, { "w_mine_x", 9 }, { "w_frz", 2 }, { "w_frz_u", 3 }, { "w_frz_a", 4 }, { "w_clus", 2 }, { "w_clus_u", 3 }, { "w_clus_a", 4 }, { "w_rail", 2 }, { "w_rail_u", 3 }, { "w_rail_a", 4 }, { "w_rail_e", 5 }, { "w_rail_x", 9 }, { "w_orb", 2 }, { "w_orb_u", 3 }, { "w_orb_a", 4 }, { "w_orb_e", 5 }, { "w_orb_x", 9 }, { "f_chainload", 6 }, { "x_barrage", 11 }, { "f_execute", 6 }, { "x_smite", 11 }, { "f_swarm", 7 }, { "x_horde", 9 }, { "f_spot", 7 }, { "x_elite", 9 }, { "x_collapse", 10 }, { "f_heavy", 5 }, { "x_hyper", 10 }, { "f_comet", 7 }, { "x_cluster", 10 }, { "x_cash", 9 }, { "x_compound", 9 }, { "g_echo", 4 }, { "g_pierce", 6 }, { "g_curtain", 9 }, { "g_beam_r", 2 }, { "g_mis_n", 2 }, { "g_mis_r", 3 }, { "g_har_b", 2 }, { "g_har_p", 3 }, { "h_pow1", 1 }, { "h_pow2", 4 }, { "h_pow3", 8 }, { "h_luck", 5 }, { "h_dr", 4 }, { "h_chain", 5 }, { "h_val", 2 }, { "h_shop", 6 }, { "h_fuel", 1 }, { "h_gate1", 2 }, { "h_gate2", 5 }, { "h_gate3", 8 }, { "h_gate4", 11 }, { "w_laser_b", 4 }, { "w_laser_be", 5 }, { "w_laser_bx", 9 }, { "w_chain_b", 4 }, { "w_chain_be", 5 }, { "w_chain_bx", 9 }, { "w_vac_b", 4 }, { "w_vac_be", 5 }, { "w_vac_bx", 9 }, { "w_mine_b", 4 }, { "w_mine_be", 5 }, { "w_mine_bx", 9 }, { "w_frz_b", 4 }, { "w_frz_be", 5 }, { "w_frz_bx", 9 }, { "w_clus_b", 4 }, { "w_clus_be", 5 }, { "w_clus_bx", 9 }, { "w_rail_b", 4 }, { "w_rail_be", 5 }, { "w_rail_bx", 9 }, { "w_orb_b", 4 }, { "w_orb_be", 5 }, { "w_orb_bx", 9 } };   // 배 전용 각성은 목성, 광역 궤도는 오르트부터
        static readonly Dictionary<string, int> ZoneRebalance = new Dictionary<string, int>
        {
            ["b_n"] = 0, ["e_val"] = 0, ["d_reach"] = 4, ["d_mag"] = 5, ["d_sig"] = 4, ["b_pr"] = 4, ["b_cap"] = 4, ["n_rate"] = 8, ["n_feed"] = 9, ["d_king"] = 4,
            ["d_fix"] = 4, ["b_chain"] = 5, ["b_pack"] = 6, ["e_save"] = 6, ["e_used"] = 5, ["e_brink"] = 4, ["n_blast"] = 5, ["b_after"] = 5,
            ["w_vac_a"] = 5, ["w_mine_a"] = 5, ["w_frz_a"] = 6, ["w_clus_a"] = 6, ["w_rail_a"] = 7, ["w_orb_a"] = 7,
            ["w_vac_b"] = 5, ["w_mine_b"] = 5, ["w_frz_b"] = 6, ["w_clus_b"] = 6, ["w_rail_b"] = 7, ["w_orb_b"] = 7,
            ["q_meteor"] = 8, ["q_sling"] = 6, ["q_rock"] = 8, ["x_claw_arm"] = 9, ["x_arm_drone"] = 9, ["x_drone_bh"] = 8, ["x_route_claw"] = 8,
            ["g_echo"] = 5, ["g_pierce"] = 8, ["g_curtain"] = 10, ["o_mega"] = 9,
            ["c_first"] = 4, ["c_twin"] = 5, ["d_home"] = 6,
            ["c_magnet"] = 4, ["c_over"] = 4, ["b_br"] = 5, ["e_att"] = 5, ["e_tip"] = 6, ["v_volley"] = 7,
            ["d_pair"] = 6, ["b_pf"] = 5, ["q_gold"] = 7, ["n_twin"] = 10,
            ["x_horde"] = 10, ["x_elite"] = 10, ["x_collapse"] = 11, ["x_hyper"] = 11, ["x_compound"] = 10
        };   // 임시값
        // 🪐 12-05 트리 루프 3 · Claude 가 직접 짠 행성 배치 — 갈림 두 쪽은 같은 행성 · 보조 무기는 달부터 행성마다 하나(강화 다음 · 각성 그다음) · ★ 는 목성 뒤 상자마다 흩어서 · 행성마다 새 칸 5~12 (임시값)
        static readonly Dictionary<string, int> ZonePlan = new Dictionary<string, int> { { "z7_output", 7 }, { "z7_market", 7 }, { "z8_output", 8 }, { "z8_market", 8 }, { "z9_output", 9 }, { "z9_market", 9 }, { "z10_output", 10 }, { "z10_market", 10 }, { "z11_output", 11 }, { "z11_market", 11 }, { "z8_box", 8 }, { "z8_donate", 8 }, { "z8_merge", 8 }, { "z8_pincer", 8 }, { "z8_range", 8 }, { "z8_gap", 8 }, { "z9_sun", 9 }, { "z9_jackpot", 9 }, { "z9_shell", 9 }, { "z9_slow", 9 }, { "z9_melt", 9 }, { "z9_weak", 9 }, { "z10_nail", 10 }, { "z10_cut", 10 }, { "z10_bounty", 10 }, { "z10_choir", 10 }, { "z10_sail", 10 }, { "z10_weak", 10 }, { "z11_clean", 11 }, { "z11_weak", 11 }, { "z11_shower", 11 }, { "z11_comb", 11 }, { "z11_fan", 11 }, { "z11_sector", 11 }, { "z11_sparse", 11 }, { "z11_last", 11 }, { "c_fuel", 0 }, { "c_pow", 0 }, { "c_rad", 0 }, { "e_val", 0 }, { "o_wide", 0 }, { "c_find", 1 }, { "c_first", 1 }, { "c_spin", 1 }, { "h_gate1", 1 }, { "w_laser", 1 }, { "d_king", 2 }, { "d_mag", 2 }, { "d_n", 2 }, { "d_pair", 2 }, { "d_reach", 2 }, { "d_spd", 2 }, { "e_save", 2 }, { "e_vault", 2 }, { "w_chain", 2 }, { "w_laser_u", 2 }, { "b_br", 3 }, { "b_cap", 3 }, { "b_n", 3 }, { "b_pr", 3 }, { "c_crit", 3 }, { "c_over", 3 }, { "e_att", 3 }, { "g_echo", 3 }, { "w_chain_u", 3 }, { "w_vac", 3 }, { "b_after", 4 }, { "b_pf", 4 }, { "e_used", 4 }, { "n_feed", 4 }, { "n_rate", 4 }, { "n_seed", 4 }, { "n_twin", 4 }, { "w_laser_a", 4 }, { "w_laser_b", 4 }, { "w_mine", 4 }, { "w_vac_u", 4 }, { "c_double", 5 }, { "c_twin", 5 }, { "d_grade", 5 }, { "e_shop", 5 }, { "n_blast", 5 }, { "v_volley", 5 }, { "w_chain_a", 5 }, { "w_chain_b", 5 }, { "w_frz", 5 }, { "w_mine_u", 5 }, { "x_mis_load", 5 }, { "b_chain", 6 }, { "b_pack", 6 }, { "d_sig", 6 }, { "e_tip", 6 }, { "f_chainload", 6 }, { "f_execute", 6 }, { "f_swarm", 6 }, { "w_clus", 6 }, { "w_frz_u", 6 }, { "w_vac_a", 6 }, { "w_vac_b", 6 }, { "c_magnet", 7 }, { "d_fix", 7 }, { "e_brink", 7 }, { "f_comet", 7 }, { "f_spot", 7 }, { "q_meteor", 7 }, { "q_sling", 7 }, { "w_clus_u", 7 }, { "w_mine_a", 7 }, { "w_mine_b", 7 }, { "w_rail", 7 }, { "x_har_crit", 7 }, { "x_resonance", 7 }, { "d_home", 8 }, { "f_heavy", 8 }, { "g_pierce", 8 }, { "q_gold", 8 }, { "w_frz_a", 8 }, { "w_frz_b", 8 }, { "w_orb", 8 }, { "w_rail_u", 8 }, { "x_drone_bh", 8 }, { "q_rock", 9 }, { "w_clus_a", 9 }, { "w_clus_b", 9 }, { "w_orb_u", 9 }, { "x_arm_drone", 9 }, { "x_cash", 9 }, { "x_compound", 9 }, { "x_elite", 9 }, { "x_horde", 9 }, { "x_route_claw", 9 }, { "g_curtain", 10 }, { "m_bh", 10 }, { "o_mega", 10 }, { "w_rail_a", 10 }, { "w_rail_b", 10 }, { "x_barrage", 10 }, { "x_claw_arm", 10 }, { "x_eclipse", 10 }, { "x_smite", 10 }, { "w_orb_a", 11 }, { "w_orb_b", 11 }, { "x_cluster", 11 }, { "x_collapse", 11 }, { "x_hyper", 11 }, { "z0_trail", 0 }, { "z0_end", 0 }, { "z0_fuel", 0 }, { "z0_price", 0 }, { "z0_chain", 0 }, { "z0_weak", 0 }, { "z1_lock", 1 }, { "z1_cross", 1 }, { "z1_ruler", 1 }, { "z1_reflect", 1 }, { "z1_vault", 1 }, { "z1_slow", 1 }, { "z1_weak", 1 }, { "z2_ice", 2 }, { "z2_net", 2 }, { "z2_patrol", 2 }, { "z2_scout", 2 }, { "z2_cash", 2 }, { "z2_storm", 2 }, { "z2_weak", 2 }, { "z3_split", 3 }, { "z3_aim", 3 }, { "z3_fan", 3 }, { "z3_shell", 3 }, { "z3_ore", 3 }, { "z3_crack", 3 }, { "z3_weak", 3 }, { "z4_armor", 4 }, { "z4_split", 4 }, { "z4_guide", 4 }, { "z4_cut", 4 }, { "z4_heat", 4 }, { "z4_lens", 4 }, { "z4_link", 4 }, { "z5_prison", 5 }, { "z5_wedge", 5 }, { "z5_herd", 5 }, { "z5_edge", 5 }, { "z5_cable", 5 }, { "z5_weak", 5 }, { "z6_suckshot", 6 }, { "z6_charge", 6 }, { "z6_grid", 6 }, { "z6_vertical", 6 }, { "z6_ice", 6 }, { "z6_weak", 6 }, { "z7_combo", 7 }, { "z7_live", 7 }, { "z7_minebelt", 7 }, { "z7_mark", 7 }, { "z7_eye", 7 }, { "z7_fall", 7 }, { "z7_weak", 7 } };   // 12-06 B안 「행성별 스킬 12장」 (KLKg2D79wpX21E5pVnXrG5) — 상자 = 행성 · 지금 109칸 행성 배치 (임시값)
        public static int[] Zone
        {
            get
            {
                if (zone != null) return zone;
                var z = new int[Nodes.Length];
                int Calc(int i)
                {
                    if (z[i] > 0) return z[i] - 1;
                    var n = Nodes[i]; int v;
                    if (ZonePlan.TryGetValue(n.id, out int zp)) { z[i] = zp + 1; return zp; }   // 배치표가 우선
                    int pi = Array.IndexOf(PlanetNode, n.id);
                    if (pi > 0) v = Math.Max(0, Array.IndexOf(OrbitOrder, pi) - 1);
                    else
                    {
                        v = 0; while (v < ZoneCost.Length && n.first >= ZoneCost[v]) v++;
                        foreach (var p in n.par) if (!Nodes[NodeIx[p]].id.StartsWith("p_")) v = Math.Max(v, Calc(NodeIx[p]));
                        if (ZoneFix.TryGetValue(n.id, out int zf)) v = Math.Max(v, zf);
                        if (ZoneRebalance.TryGetValue(n.id, out int zr)) v = n.id == "b_n" || n.id == "e_val" ? zr : Math.Max(v, zr);
                    }
                    z[i] = v + 1; return v;
                }
                for (int i = 0; i < Nodes.Length; i++) Calc(i);
                for (int i = 0; i < z.Length; i++) z[i]--;
                return zone = z;
            }
        }
        public int ZoneOpen { get { int oi = 0; while (oi + 1 < OrbitOrder.Length && (S.planets & (1 << OrbitOrder[oi + 1])) != 0) oi++; return oi; } }
        public static bool ZoneNeed(int i) { var id = Nodes[i].id; return !id.StartsWith("p_") && id != "e_shop" && !Infinite(i) && !Ring4(id) && !(id.StartsWith("w_") && id.EndsWith("_e")) && ShipOfNode(id) < 0; }   // 🔫 배 전용 칸도 뺀다 (배마다 다르다) · 무기 특화 칸은 더 파고드는 선택 — 다 찍기에서 뺀다 (09-25 밸런스: 토성 구역 3480만 중 1800만이 레일건 특화)
        public int ZoneLeft(int z) { int c = 0; for (int i = 0; i < Nodes.Length; i++) if (!Retired(i) && Zone[i] == z && ZoneNeed(i) && S.lv[i] <= 0) c++; return c; }

        public NodeSt State(int i)
        {
            var n = Nodes[i];
            if (Retired(i)) return NodeSt.Locked;
            if (OtherShipNode(i)) return NodeSt.Hidden;                          // 🔫 다른 배의 전용 칸 — 안 보이고 못 산다 (산 단계는 그대로)
            if (!BranchOpen(n.branch)) return NodeSt.Locked;
            if (S.lv[i] >= n.max) return NodeSt.Max;
            if (GradualSkill(i) && WideZoneForLevel(S.lv[i] + 1) > ZoneOpen) return NodeSt.Locked;
            if (!CrossReady(i)) return NodeSt.Locked;
            if (ForkLocked(i) || !FinishReady(i)) return NodeSt.Locked;
            if (PlanetStepNeed(i).Length > 0) return NodeSt.Locked;
            if (Zone[i] > ZoneOpen) return NodeSt.Locked;                          // 🪐 그 행성 항로를 사야 열린다
            if (n.id.StartsWith("p_")) return NodeSt.Locked;                     // 🛰 항로는 관문을 부숴야 열린다 (09-26 — 구역 칸 개수 · 허가증 돈은 없앴다)
            if (HasChain(i)) return !ChainParentsBought(i) ? NodeSt.Hidden : S.cash >= TileCost(i) ? NodeSt.Can : NodeSt.Poor;
            foreach (var p in n.par) if (!ParentBought(p)) return NodeSt.Hidden;
            var pl = Layout[n.id];
            if (Array.IndexOf(WeaponNode, n.id) > 0) { }   // 12-06 B안 — 보조 무기는 행성으로 열림 (드론 격납고 조건 없앰 · 레이저 = 달 · 드론 = 화성)
            else if (pl.par != "R" && !ParentTileBought(pl.par, pl.tile)) return NodeSt.Hidden;
            return S.cash >= TileCost(i) ? NodeSt.Can : NodeSt.Poor;
        }
        public bool Buy(int i) => BuyTile(i);

        bool ParentBought(string id) => Retired(NodeIx[id]) ? Nodes[NodeIx[id]].par.Length == 0 || Array.TrueForAll(Nodes[NodeIx[id]].par, ParentBought) : S.lv[NodeIx[id]] > 0;
        bool ParentTileBought(string id, int tile) => Retired(NodeIx[id]) ? ParentBought(id) : S.lv[NodeIx[id]] >= TileLv(NodeIx[id], Math.Min(tile, Tiles(NodeIx[id])));

    }
}
