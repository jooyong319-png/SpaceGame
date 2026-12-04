using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🌳 트리 — 칸 값 · 칸 상태 · 구역 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ───────────────────────── 트리
        public double Cost(int i) => CostAt(i, S.lv[i]);
        public const double CostMul = 4.5;                                   // 💰 09-26 사장님 「아직도 너무 싸」 — 칸 값 전체 배수 (봇으로 맞춤)
        double FormerKeyPrice(int i)
        {
            var par = Layout[Nodes[i].id].par;
            return 3 * EffFirst(NodeIx.TryGetValue(par, out int near) ? near : Math.Max(0, i - 1));   // 임시값
        }
        double CostAt(int i, int l) { var n = Nodes[i]; int k = LevelTile(i, l), a = ZoneNeed(i) && k > 1 ? TileLv(i, k - 1) : 0; int z = ZoneNeed(i) ? TileZone(i, k) : Math.Min(ZoneOpen, ZoneCostK.Length - 1); return Math.Ceiling(CostMul * ZoneCostK[z] * (FormerKeyNodes.Contains(n.id) ? FormerKeyPrice(i) : EffFirst(i)) * Math.Pow(n.mult, l - a) * (1 - 0.05 * Lv("e_used")) * (n.id == "c_pow" && l < 3 ? PowEarlyK : 1) * (n.branch == "drone" ? DroneCostK : n.branch == "bh" || n.branch == "nova" ? BhCostK : 1)); }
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
                foreach (var suffix in new[] { "", "_u", "_a", "_e", "_x" })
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
        public static int Tiles(int i) => Infinite(i) || Nodes[i].id == "w_chain_u" || Nodes[i].id == "w_frz_u" || Nodes[i].id == "w_clus_u" ? 1 : Math.Min(Nodes[i].max, 5);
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
            int t = Tiles(i), z = Zone[i];
            int gap = t > 1 ? Math.Max(1, Math.Min(3, (11 - z) / (t - 1))) : 0;
            return Math.Min(11, z + gap * (k - 1));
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
        public bool BuyTile(int i)
        {
            if (!R.over || State(i) != NodeSt.Can) return false;
            S.cash -= TileCost(i); S.lv[i] = Infinite(i) ? S.lv[i] + 1 : PurchaseLevel(i);
            var id = Nodes[i].id;
            if (id == "e_shop") RollShop();
            int pi = Array.IndexOf(PlanetNode, id); if (pi > 0) PlanetBought(pi);
            if (id == "e_quest" && S.lv[i] == 1 && S.contract < 0) RollContract();
            Emit(SwEv.NodeBought, 0, 0, i, S.lv[i]);
            return true;
        }
        public bool BranchOpen(string br) => true;                        // 가지는 처음부터 다 보인다 — 값으로만 막는다 (09-24)
        // 🪐 행성 구역 (09-24 사장님 6·21번 「지구에선 여기까지 · 다 찍어야 다음 행성」) — 칸마다 구역(= 항로 순위).
        //    구역은 첫 가격으로 나누고 부모보다 앞설 수 없다. 항로 칸은 앞 행성 구역. 핵심 · 무한 · 네 번째 고리는 「다 찍기」에서 뺀다
        public static readonly double[] ZoneCost = { 120, 1200, 12000, 150000, 2000000 };   // 구역 칸 합 ≈ 다음 항로 값 (봇으로 맞춤)   // 지구 · 달 · 화성 · 소행성대 · 목성 · (그 위 토성)
        public static readonly string[] ZoneName = { Loc.T("지구"), Loc.T("달"), Loc.T("화성"), Loc.T("소행성대"), Loc.T("목성"), Loc.T("토성"), Loc.T("천왕성"), Loc.T("해왕성"), Loc.T("카이퍼 벨트"), Loc.T("오르트 구름"), Loc.T("태양권 계면"), Loc.T("성간 공간") };
        static int[] zone;
        static readonly Dictionary<string, int> ZoneFix = new Dictionary<string, int> { { "o_mega", 9 }, { "fm_x", 4 }, { "fh_x", 4 }, { "m_claw", 5 }, { "m_crit", 5 }, { "m_fuel", 6 }, { "m_drone", 6 }, { "i_drone", 6 }, { "i_claw", 6 }, { "m_dcount", 7 }, { "m_bh", 7 }, { "i_bh", 7 }, { "m_route", 9 }, { "i_route", 9 }, { "m_val", 10 }, { "i_eco", 11 }, { "w_laser", 2 }, { "w_laser_u", 3 }, { "w_laser_a", 4 }, { "w_laser_e", 5 }, { "w_laser_x", 9 }, { "w_chain", 2 }, { "w_chain_u", 3 }, { "w_chain_a", 4 }, { "w_vac", 2 }, { "w_vac_u", 3 }, { "w_vac_a", 4 }, { "w_vac_e", 5 }, { "w_vac_x", 9 }, { "w_mine", 2 }, { "w_mine_u", 3 }, { "w_mine_a", 4 }, { "w_mine_e", 5 }, { "w_mine_x", 9 }, { "w_frz", 2 }, { "w_frz_u", 3 }, { "w_frz_a", 4 }, { "w_clus", 2 }, { "w_clus_u", 3 }, { "w_clus_a", 4 }, { "w_rail", 2 }, { "w_rail_u", 3 }, { "w_rail_a", 4 }, { "w_rail_e", 5 }, { "w_rail_x", 9 }, { "w_orb", 2 }, { "w_orb_u", 3 }, { "w_orb_a", 4 }, { "w_orb_e", 5 }, { "w_orb_x", 9 } };   // 배 전용 각성은 목성, 광역 궤도는 오르트부터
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
                    int pi = Array.IndexOf(PlanetNode, n.id);
                    if (pi > 0) v = Math.Max(0, Array.IndexOf(OrbitOrder, pi) - 1);
                    else
                    {
                        v = 0; while (v < ZoneCost.Length && n.first >= ZoneCost[v]) v++;
                        foreach (var p in n.par) if (!Nodes[NodeIx[p]].id.StartsWith("p_")) v = Math.Max(v, Calc(NodeIx[p]));
                        if (ZoneFix.TryGetValue(n.id, out int zf)) v = Math.Max(v, zf);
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
        public int ZoneLeft(int z) { int c = 0; for (int i = 0; i < Nodes.Length; i++) if (Zone[i] == z && ZoneNeed(i) && S.lv[i] <= 0) c++; return c; }

        public NodeSt State(int i)
        {
            var n = Nodes[i];
            if (Retired(i)) return NodeSt.Locked;
            if (OtherShipNode(i)) return NodeSt.Hidden;                          // 🔫 다른 배의 전용 칸 — 안 보이고 못 산다 (산 단계는 그대로)
            if (!BranchOpen(n.branch)) return NodeSt.Locked;
            if (S.lv[i] >= n.max) return NodeSt.Max;
            if (Ring4(n.id) && Lv("p_jup") <= 0) return NodeSt.Locked;           // ✦ 외행성 면허 = 목성 항로
            if (Zone[i] > ZoneOpen) return NodeSt.Locked;                          // 🪐 그 행성 항로를 사야 열린다
            if (n.id.StartsWith("p_")) return NodeSt.Locked;                     // 🛰 항로는 관문을 부숴야 열린다 (09-26 — 구역 칸 개수 · 허가증 돈은 없앴다)
            if (CapLocked(i)) return NodeSt.Locked;                             // 🛰 행성 한도 — 이 행성에선 여기까지
            foreach (var p in n.par) if (S.lv[NodeIx[p]] <= 0) return NodeSt.Hidden;
            var pl = Layout[n.id];
            if (Array.IndexOf(WeaponNode, n.id) > 0) { if (S.lv[NodeIx["d_n"]] < TileLv(NodeIx["d_n"], 2)) return NodeSt.Hidden; }
            else if (pl.par != "R" && S.lv[NodeIx[pl.par]] < TileLv(NodeIx[pl.par], pl.tile)) return NodeSt.Hidden;
            return S.cash >= TileCost(i) ? NodeSt.Can : NodeSt.Poor;
        }
        public bool Buy(int i) => BuyTile(i);

    }
}
