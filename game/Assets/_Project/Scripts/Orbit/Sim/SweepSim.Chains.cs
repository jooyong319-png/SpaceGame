using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    public sealed partial class SweepSim
    {
        public sealed class PlanetChain
        {
            public readonly int zone, fork, side;
            public readonly string name;
            public readonly string[] ids;
            public readonly bool listed;
            public PlanetChain(int zone, string name, string ids, int fork = -1, int side = -1, bool listed = true) { this.zone = zone; this.name = name; this.ids = ids.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); this.fork = fork; this.side = side; this.listed = listed; }
        }
        public static readonly List<PlanetChain> PlanetChains = new List<PlanetChain>
        {
            new PlanetChain(0, Loc.T("주포"), "c_pow c_rad z0_trail z0_end", -1, -1),
            new PlanetChain(0, Loc.T("행성"), "c_fuel z0_fuel z0_chain z0_weak", -1, -1),
            new PlanetChain(0, Loc.T("경제"), "e_val z0_price o_wide", -1, -1),
            new PlanetChain(1, Loc.T("보조 무기"), "w_laser z1_ruler z1_reflect", -1, -1),
            new PlanetChain(1, Loc.T("행성"), "z1_vault z1_slow z1_weak", -1, -1),
            new PlanetChain(1, Loc.T("연료 · 관문"), "c_find h_gate1", -1, -1),
            new PlanetChain(1, Loc.T("속사"), "c_spin", 0, 0),
            new PlanetChain(1, Loc.T("강타"), "c_first z1_lock z1_cross", 0, 1),
            new PlanetChain(2, Loc.T("드론"), "d_n d_spd d_reach z2_net d_mag", -1, -1),
            new PlanetChain(2, Loc.T("행성"), "z2_ice z2_storm z2_weak", -1, -1),
            new PlanetChain(2, Loc.T("보조 무기"), "w_laser_u w_chain", -1, -1),
            new PlanetChain(2, Loc.T("대군"), "z2_patrol d_pair", 1, 0),
            new PlanetChain(2, Loc.T("정예"), "z2_scout d_king", 1, 1),
            new PlanetChain(2, Loc.T("현찰"), "e_vault z2_cash", 4, 0),
            new PlanetChain(2, Loc.T("적립"), "e_save", 4, 1),
            new PlanetChain(3, Loc.T("블랙홀"), "b_n b_cap z3_aim", -1, -1),
            new PlanetChain(3, Loc.T("행성"), "z3_ore z3_crack z3_weak", -1, -1),
            new PlanetChain(3, Loc.T("주포 · 보조"), "g_echo w_chain_u w_vac", -1, -1),
            new PlanetChain(3, Loc.T("흡입"), "b_pr z3_fan z3_shell", 2, 0),
            new PlanetChain(3, Loc.T("폭발"), "b_br", 2, 1),
            new PlanetChain(3, Loc.T("속사"), "c_over", 0, 0),
            new PlanetChain(3, Loc.T("강타"), "c_crit z3_split", 0, 1),
            new PlanetChain(3, Loc.T("현찰"), "e_att", 4, 0),
            new PlanetChain(4, Loc.T("초신성"), "n_seed n_rate z4_guide z4_heat", -1, -1),
            new PlanetChain(4, Loc.T("행성"), "z4_lens z4_link z4_armor", -1, -1),
            new PlanetChain(4, Loc.T("보조 무기"), "w_vac_u w_mine ", -1, -1),
            new PlanetChain(4, Loc.T("레이저 각성"), "w_laser_a", 5, 0),
            new PlanetChain(4, Loc.T("굴절 거울"), "w_laser_b", 5, 1),
            new PlanetChain(4, Loc.T("거성"), "n_feed z4_cut", 3, 0),
            new PlanetChain(4, Loc.T("성단"), "n_twin", 3, 1),
            new PlanetChain(4, Loc.T("흡입"), "b_pf", 2, 0),
            new PlanetChain(4, Loc.T("폭발"), "b_after", 2, 1),
            new PlanetChain(4, Loc.T("강타"), "z4_split", 0, 1),
            new PlanetChain(4, Loc.T("적립"), "e_used", 4, 1),
            new PlanetChain(5, Loc.T("전탄"), "v_volley c_twin x_mis_load", -1, -1),
            new PlanetChain(5, Loc.T("행성"), "z5_edge z5_cable z5_weak", -1, -1),
            new PlanetChain(5, Loc.T("보조 무기"), "w_frz z5_prison z5_wedge w_mine_u ", -1, -1),
            new PlanetChain(5, Loc.T("뇌운 핵"), "w_chain_a", 6, 0),
            new PlanetChain(5, Loc.T("번개 사슬"), "w_chain_b", 6, 1),
            new PlanetChain(5, Loc.T("강타"), "c_double", 0, 1),
            new PlanetChain(5, Loc.T("대군"), "z5_herd", 1, 0),
            new PlanetChain(5, Loc.T("정예"), "d_grade", 1, 1),
            new PlanetChain(5, Loc.T("거성"), "n_blast", 3, 0),
            new PlanetChain(5, Loc.T("적립"), "e_shop", 4, 1),
            new PlanetChain(6, Loc.T("행성"), "z6_vertical z6_ice z6_weak", -1, -1),
            new PlanetChain(6, Loc.T("보조 무기"), "w_clus w_frz_u z6_grid ", -1, -1),
            new PlanetChain(6, Loc.T("교차"), "z6_charge", -1, -1),
            new PlanetChain(6, Loc.T("진공 각성"), "w_vac_a", 7, 0),
            new PlanetChain(6, Loc.T("압축 발사"), "w_vac_b", 7, 1),
            new PlanetChain(6, Loc.T("속사"), "f_chainload", 0, 0),
            new PlanetChain(6, Loc.T("강타"), "f_execute", 0, 1),
            new PlanetChain(6, Loc.T("대군"), "f_swarm", 1, 0),
            new PlanetChain(6, Loc.T("정예"), "d_sig", 1, 1),
            new PlanetChain(6, Loc.T("흡입"), "b_pack z6_suckshot", 2, 0),
            new PlanetChain(6, Loc.T("폭발"), "b_chain", 2, 1),
            new PlanetChain(6, Loc.T("현찰"), "e_tip", 4, 0),
            new PlanetChain(7, Loc.T("강화"), "z7_output z7_market", -1, -1),
            new PlanetChain(7, Loc.T("행성"), "z7_eye z7_fall z7_weak", -1, -1),
            new PlanetChain(7, Loc.T("방송"), "z7_combo z7_live", -1, -1),
            new PlanetChain(7, Loc.T("보조 무기"), "w_rail w_clus_u z7_minebelt ", -1, -1),
            new PlanetChain(7, Loc.T("주포 · 드론"), "c_magnet d_fix x_har_crit x_resonance", -1, -1),
            new PlanetChain(7, Loc.T("기뢰 울타리"), "w_mine_a", 8, 0),
            new PlanetChain(7, Loc.T("추적 기뢰"), "w_mine_b", 8, 1),
            new PlanetChain(7, Loc.T("정예"), "f_spot", 1, 1),
            new PlanetChain(7, Loc.T("강타"), "z7_mark", 0, 1),
            new PlanetChain(7, Loc.T("흡입"), "q_sling", 2, 0),
            new PlanetChain(7, Loc.T("폭발"), "q_meteor", 2, 1),
            new PlanetChain(7, Loc.T("성단"), "f_comet", 3, 1),
            new PlanetChain(7, Loc.T("현찰"), "e_brink", 4, 0),
            new PlanetChain(8, Loc.T("강화"), "z8_output z8_market", -1, -1),
            new PlanetChain(8, Loc.T("행성"), "z8_gap z8_range", -1, -1),
            new PlanetChain(8, Loc.T("방송"), "z8_box z8_donate q_gold", -1, -1),
            new PlanetChain(8, Loc.T("보조 무기"), "w_rail_u w_orb ", -1, -1),
            new PlanetChain(8, Loc.T("주포 · 드론"), "g_pierce d_home x_drone_bh", -1, -1),
            new PlanetChain(8, Loc.T("절대영도"), "w_frz_a", 9, 0),
            new PlanetChain(8, Loc.T("빙하 창"), "w_frz_b", 9, 1),
            new PlanetChain(8, Loc.T("정예"), "z8_merge z8_pincer", 1, 1),
            new PlanetChain(8, Loc.T("거성"), "f_heavy", 3, 0),
            new PlanetChain(9, Loc.T("강화"), "z9_output z9_market", -1, -1),
            new PlanetChain(9, Loc.T("행성"), "z9_slow z9_melt z9_weak", -1, -1),
            new PlanetChain(9, Loc.T("보조 무기"), "w_orb_u ", -1, -1),
            new PlanetChain(9, Loc.T("교차"), "x_route_claw x_arm_drone q_rock", -1, -1),
            new PlanetChain(9, Loc.T("파쇄 성운"), "w_clus_a", 10, 0),
            new PlanetChain(9, Loc.T("역집중탄"), "w_clus_b", 10, 1),
            new PlanetChain(9, Loc.T("현찰"), "z9_jackpot x_cash", 4, 0),
            new PlanetChain(9, Loc.T("적립"), "z9_shell x_compound", 4, 1),
            new PlanetChain(9, Loc.T("거성"), "z9_sun", 3, 0),
            new PlanetChain(9, Loc.T("대군"), "x_horde", 1, 0),
            new PlanetChain(9, Loc.T("정예"), "x_elite", 1, 1),
            new PlanetChain(10, Loc.T("강화"), "z10_output z10_market", -1, -1),
            new PlanetChain(10, Loc.T("행성"), "z10_sail z10_bounty z10_weak", -1, -1),
            new PlanetChain(10, Loc.T("주포"), "g_curtain x_claw_arm o_mega", -1, -1),
            new PlanetChain(10, Loc.T("보조 무기"), " x_eclipse", -1, -1),
            new PlanetChain(10, Loc.T("레일건 각성"), "w_rail_a", 11, 0),
            new PlanetChain(10, Loc.T("반사 궤도"), "w_rail_b", 11, 1),
            new PlanetChain(10, Loc.T("속사"), "x_barrage", 0, 0),
            new PlanetChain(10, Loc.T("강타"), "z10_nail x_smite", 0, 1),
            new PlanetChain(10, Loc.T("정예"), "z10_choir", 1, 1),
            new PlanetChain(10, Loc.T("흡입"), "m_bh", 2, 0),
            new PlanetChain(10, Loc.T("폭발"), "z10_cut", 2, 1),
            new PlanetChain(11, Loc.T("강화"), "z11_output z11_market", -1, -1),
            new PlanetChain(11, Loc.T("청소"), "z11_sparse z11_clean z11_last", -1, -1),
            new PlanetChain(11, Loc.T("보조 무기"), "z11_fan z11_sector ", -1, -1),
            new PlanetChain(11, Loc.T("포격 각성"), "w_orb_a", 12, 0),
            new PlanetChain(11, Loc.T("유도 포격"), "w_orb_b", 12, 1),
            new PlanetChain(11, Loc.T("행성"), "z11_weak", -1, -1),
            new PlanetChain(11, Loc.T("성단"), "z11_shower z11_comb x_cluster", 3, 1),
            new PlanetChain(11, Loc.T("거성"), "x_hyper", 3, 0),
            new PlanetChain(11, Loc.T("폭발"), "x_collapse", 2, 1),
        };
        public static int[] ChainOf, ChainStep;
        static int[] chainPrevious;
        static string[][] chainExternal;
        static double[] chainFirst;
        static void ApplyPlanetChains()
        {
            var chainOrder = new Dictionary<PlanetChain, int>();
            var starter = new Dictionary<int, PlanetChain>();
            for (int c = 0; c < PlanetChains.Count; c++)
            {
                var chain = PlanetChains[c]; chainOrder[chain] = c;
                if (chain.fork < 0 && Array.IndexOf(chain.ids, PlanetBigOne[chain.zone]) < 0 && Array.IndexOf(chain.ids, PlanetBigTwo[chain.zone]) < 0 && !starter.ContainsKey(chain.zone)) starter[chain.zone] = chain;
            }
            int Priority(PlanetChain chain) => starter.TryGetValue(chain.zone, out var first) && first == chain ? 0 : Array.IndexOf(chain.ids, PlanetBigOne[chain.zone]) >= 0 ? 2 : Array.IndexOf(chain.ids, PlanetBigTwo[chain.zone]) >= 0 ? 8 : chain.fork >= 0 ? 5 : 4;
            PlanetChains.Sort((a, b) => a.zone != b.zone ? a.zone.CompareTo(b.zone) : Priority(a) != Priority(b) ? Priority(a).CompareTo(Priority(b)) : chainOrder[a].CompareTo(chainOrder[b]));
            var zones = Zone; var oldPrices = new double[NodeCount];
            for (int i = 0; i < NodeCount; i++) oldPrices[i] = FormerKeyNodes.Contains(Nodes[i].id) ? FormerKeyPrice(i) : EffFirst(i);
            ChainOf = new int[NodeCount]; ChainStep = new int[NodeCount]; chainPrevious = new int[NodeCount]; chainExternal = new string[NodeCount][]; chainFirst = oldPrices;
            for (int i = 0; i < NodeCount; i++) { ChainOf[i] = -1; chainPrevious[i] = -1; }
            var listed = new HashSet<string>(); foreach (var c in PlanetChains) foreach (string id in c.ids) listed.Add(id);
            for (int z = 0; z < ZoneName.Length; z++)
            {
                var rest = new List<string>(); for (int i = 0; i < NodeCount; i++) if (!Retired(i) && !Nodes[i].id.StartsWith("p_") && zones[i] == z && !listed.Contains(Nodes[i].id)) rest.Add(Nodes[i].id);
                if (rest.Count > 0) PlanetChains.Add(new PlanetChain(z, Loc.T("기타"), string.Join(" ", rest), listed: false));
            }
            for (int c = 0; c < PlanetChains.Count; c++)
            {
                var chain = PlanetChains[c]; int previous = -1;
                for (int step = 0; step < chain.ids.Length; step++)
                {
                    int i = NodeIx[chain.ids[step]]; ChainOf[i] = c; ChainStep[i] = step;
                    if (!chain.listed) continue;
                    var n = Nodes[i]; var parents = new List<string>();
                    foreach (string p in n.par) if (!Retired(NodeIx[p]) && !p.StartsWith("p_") && zones[NodeIx[p]] < zones[i] && !parents.Contains(p)) parents.Add(p);
                    int parent = previous;
                    while (parent >= 0 && OppositeChainChoice(i, parent)) parent = chainPrevious[parent];
                    chainExternal[i] = parents.ToArray(); chainPrevious[i] = parent;
                    if (parent >= 0) parents.Insert(0, Nodes[parent].id);
                    n.par = parents.ToArray();
                    double Factor(int k) => Nodes[k].branch == "drone" ? DroneCostK : Nodes[k].branch == "bh" || Nodes[k].branch == "nova" ? BhCostK : 1;
                    if (previous >= 0 && n.id != "z4_armor") { n.first = Math.Max(n.first, Nodes[previous].first * 1.15); chainFirst[i] = Math.Max(chainFirst[i], chainFirst[previous] * Factor(previous) / Factor(i) * 1.15); }   // 임시값
                    Nodes[i] = n; var layout = Layout[n.id]; layout.par = parent < 0 ? "R" : Nodes[parent].id; layout.tile = 1; Layout[n.id] = layout; previous = i;
                }
            }
            PreserveFormerChainPrices();
        }
        static void PreserveFormerChainPrices()
        {
            string[] weapons = { "laser", "chain", "vac", "mine", "frz", "clus", "rail", "orb" };
            foreach (string weapon in weapons)
            {
                int a = NodeIx["w_" + weapon + "_a"], b = NodeIx["w_" + weapon + "_b"];
                if (weapon == "orb") chainFirst[a] = Math.Max(chainFirst[a], chainFirst[NodeIx["z11_sector"]] * 1.15);   // 임시값
                chainFirst[b] = Math.Max(chainFirst[b], chainFirst[a] * 1.15);   // 임시값
            }
        }
        static bool OppositeChainChoice(int a, int b)
        {
            foreach (var fork in ForkIds)
                if (Array.IndexOf(fork[0], Nodes[a].id) >= 0 && Array.IndexOf(fork[1], Nodes[b].id) >= 0 || Array.IndexOf(fork[1], Nodes[a].id) >= 0 && Array.IndexOf(fork[0], Nodes[b].id) >= 0) return true;
            return false;
        }
        public int ForkFirstZone(int fork)
        {
            int first = ZoneName.Length;
            for (int i = 0; i < NodeCount; i++) if (!Retired(i) && ForkOf(i) == fork) first = Math.Min(first, Zone[i]);
            return first;
        }
        public bool HasChain(int i) => i >= 0 && i < NodeCount && ChainOf[i] >= 0 && PlanetChains[ChainOf[i]].listed;
        bool ChainCompatible(int child, int candidate)
        {
            if (OtherShipNode(candidate)) return false;
            string id = Nodes[candidate].id;
            if (id == "x_mis_load" && Ship != MissileShip || id == "x_har_crit" && Ship != HarpoonShip || id == "x_resonance" && Ship != 0) return false;
            int f = ForkOf(candidate), cf = ForkOf(child);
            return f < 0 || !(f == cf && SideOf(candidate) != SideOf(child)) && !ForkLocked(candidate);
        }
        public int ChainParentIndex(int i)
        {
            if (!HasChain(i)) return -1;
            int p = chainPrevious[i]; while (p >= 0 && !ChainCompatible(i, p)) p = chainPrevious[p]; return p;
        }
        public bool ChainParentsBought(int i)
        {
            int p = ChainParentIndex(i); if (p >= 0 && S.lv[p] < 1) return false;
            foreach (string id in chainExternal[i]) if (!ParentBought(id)) return false;
            return true;
        }
        public string[] ChainExternal(int i) => HasChain(i) ? chainExternal[i] : Nodes[i].par;
    }
}
