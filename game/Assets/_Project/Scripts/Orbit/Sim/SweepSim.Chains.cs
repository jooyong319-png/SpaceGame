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
            new PlanetChain(0, Loc.T("주포 위력"), "c_pow"),
            new PlanetChain(0, Loc.T("주포 범위"), "c_rad"),
            new PlanetChain(0, Loc.T("연료"), "c_fuel"),
            new PlanetChain(0, Loc.T("궤도"), "o_wide"),
            new PlanetChain(1, Loc.T("레이저"), "w_laser moon_laser_power"),
            new PlanetChain(1, Loc.T("레이저 폭"), "moon_laser_width"),
            new PlanetChain(2, Loc.T("드론 격납고"), "d_n"),
            new PlanetChain(2, Loc.T("드론 속도"), "d_spd"),
            new PlanetChain(2, Loc.T("드론 거리"), "d_reach"),
            new PlanetChain(3, Loc.T("블랙홀"), "b_n"),
            new PlanetChain(3, Loc.T("흡입 범위"), "b_pr"),
            new PlanetChain(3, Loc.T("폭발 범위"), "b_br"),
            new PlanetChain(3, Loc.T("레이저 강화"), "w_laser_u"),
            new PlanetChain(4, Loc.T("초신성"), "n_seed"),
            new PlanetChain(4, Loc.T("별 생성"), "n_rate"),
            new PlanetChain(4, Loc.T("별 성장"), "n_feed"),
            new PlanetChain(4, Loc.T("연사"), "c_spin"),
            new PlanetChain(5, Loc.T("기뢰"), "w_mine w_mine_u"),
            new PlanetChain(5, Loc.T("전탄 발사"), "v_volley"),
            new PlanetChain(6, Loc.T("냉동"), "w_frz w_frz_u"),
            new PlanetChain(6, Loc.T("냉동 각성"), "w_frz_a"),
            new PlanetChain(7, Loc.T("레일건"), "w_rail w_rail_u"),
            new PlanetChain(7, Loc.T("무기 출력"), "z7_output"),
            new PlanetChain(7, Loc.T("드론 위력"), "d_grade"),
            new PlanetChain(8, Loc.T("궤도 포격"), "w_orb w_orb_u"),
            new PlanetChain(8, Loc.T("무기 출력"), "z8_output"),
            new PlanetChain(9, Loc.T("분열탄"), "w_clus w_clus_u"),
            new PlanetChain(9, Loc.T("분열 각성"), "w_clus_a"),
            new PlanetChain(9, Loc.T("무기 출력"), "z9_output"),
            new PlanetChain(10, Loc.T("레이저 각성"), "w_laser_a"),
            new PlanetChain(10, Loc.T("레일건 각성"), "w_rail_a"),
            new PlanetChain(10, Loc.T("별 폭발"), "n_blast"),
            new PlanetChain(10, Loc.T("무기 출력"), "z10_output"),
            new PlanetChain(11, Loc.T("포격 각성"), "w_orb_a"),
            new PlanetChain(11, Loc.T("기뢰 각성"), "w_mine_a"),
            new PlanetChain(11, Loc.T("쌍둥이 별"), "n_twin"),
            new PlanetChain(11, Loc.T("무기 출력"), "z11_output"),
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
            Nodes[NodeIx["moon_laser_width"]].par = new[] { "w_laser" };
            chainPrevious[NodeIx["moon_laser_width"]] = NodeIx["w_laser"];
            chainExternal[NodeIx["moon_laser_width"]] = Array.Empty<string>();
            Nodes[NodeIx["d_spd"]].par = new[] { "d_n" };
            chainPrevious[NodeIx["d_spd"]] = NodeIx["d_n"];
            chainExternal[NodeIx["d_spd"]] = Array.Empty<string>();
            Nodes[NodeIx["d_reach"]].par = new[] { "d_n" };
            chainPrevious[NodeIx["d_reach"]] = NodeIx["d_n"];
            chainExternal[NodeIx["d_reach"]] = Array.Empty<string>();
            Nodes[NodeIx["b_pr"]].par = new[] { "b_n" };
            chainPrevious[NodeIx["b_pr"]] = NodeIx["b_n"];
            chainExternal[NodeIx["b_pr"]] = Array.Empty<string>();
            Nodes[NodeIx["b_br"]].par = new[] { "b_n" };
            chainPrevious[NodeIx["b_br"]] = NodeIx["b_n"];
            chainExternal[NodeIx["b_br"]] = Array.Empty<string>();
            Nodes[NodeIx["n_rate"]].par = new[] { "n_seed" };
            chainPrevious[NodeIx["n_rate"]] = NodeIx["n_seed"];
            chainExternal[NodeIx["n_rate"]] = Array.Empty<string>();
            Nodes[NodeIx["n_feed"]].par = new[] { "n_seed" };
            chainPrevious[NodeIx["n_feed"]] = NodeIx["n_seed"];
            chainExternal[NodeIx["n_feed"]] = Array.Empty<string>();
            Nodes[NodeIx["w_frz_a"]].par = new[] { "w_frz_u" };
            chainPrevious[NodeIx["w_frz_a"]] = NodeIx["w_frz_u"];
            chainExternal[NodeIx["w_frz_a"]] = Array.Empty<string>();
            Nodes[NodeIx["w_clus_a"]].par = new[] { "w_clus_u" };
            chainPrevious[NodeIx["w_clus_a"]] = NodeIx["w_clus_u"];
            chainExternal[NodeIx["w_clus_a"]] = Array.Empty<string>();
            Nodes[NodeIx["d_grade"]].par = new[] { "d_n" };
            chainPrevious[NodeIx["d_grade"]] = NodeIx["d_n"];
            chainExternal[NodeIx["d_grade"]] = Array.Empty<string>();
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
            foreach (var fork in new ArraySegment<string[][]>(ForkIds, 5, ForkIds.Length - 5))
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
