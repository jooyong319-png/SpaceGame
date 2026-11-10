using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🌳 트리 — 칸 값 · 칸 상태 · 구역 (09-28 나눔)
    public sealed partial class SweepSim
    {
        // ───────────────────────── 트리
        public const double CostMul = 3.8;                                   // 💰 10-19 사장님 소감 10 「값이 너무 비싼데 성능이 구려」 4.5 → 3.8 · 09-26 「아직도 너무 싸」 — 칸 값 전체 배수                                   // 💰 09-26 사장님 「아직도 너무 싸」 — 칸 값 전체 배수 (봇으로 맞춤)
        public double CostOf(int i, int l) => CostAt(i, l);                   // 봇 · 시험용 — 지금 상태에서 i 칸 l 단계 값
        double CostAt(int i, int l) { var n = Nodes[i]; return Math.Ceiling(CostMul * ZoneCostK[Math.Max(0, Math.Min(Zone[i], ZoneCostK.Length - 1))] * EffFirst(i) * Math.Pow(n.mult, l) * (1 - 0.15 * Cr(2)) * (1 - 0.05 * Lv("e_used")) * (n.id == "c_pow" && l < 3 ? PowEarlyK : 1) * (n.branch == "drone" ? DroneCostK : n.branch == "bh" ? BhCostK : 1) * Inflation); }
        // 💸 10-17 사장님 「구매할수록 점점 비싸지게」 — 이번 회사에서 산 단계 수만큼 모든 칸 값이 오른다 (벌이가 곱으로 불어나 값을 앞지르던 것)
        public static double InflateK = 0.002;   // 💸 11-10 사장님 「스킬 값이 너무 싸짐 · 다 찍힘」 → 물가 다시 켬 0.2% (봇 bal 20: 끝 147 → 187분 · 파산 2.0 → 3.0 · 20/20 완주)   // 💸 11-08 사장님 「스킬 비싸지는 건 빼도 될 것 같다」 — 물가 상승 끔 (전 0.008 · 10-19 0.012 → 0.008)
        double Inflation { get { if (infS != S) { infS = S; infN = -1; } if (infN < 0) { infN = 0; foreach (var v in S.lv) infN += Math.Max(0, v); } return Math.Pow(1 + InflateK, infN); } }
        int infN = -1; object infS;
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
                        if (n.id.StartsWith("p_") || !Layout.TryGetValue(n.id, out var pl) || pl.par == "R" || pl.par.StartsWith("p_") || pl.par == "c_pow" || pl.tile <= 0 || !NodeIx.ContainsKey(pl.par)) continue;
                        int pi = NodeIx[pl.par]; var pn = Nodes[pi];
                        int a = pl.tile > 1 ? TileLv(pi, pl.tile - 1) : 0, b = TileLv(pi, pl.tile);
                        double pc = 0; for (int l = a; l < b; l++) pc += fe[pi] * Math.Pow(pn.mult, l);
                        if (fe[k] < pc * ChildStepK) fe[k] = pc * ChildStepK;
                    }
                firstEff = fe;
            }
            return firstEff[i];
        }                                    // 🔰 09-27 사장님 「완전 처음이 어렵다 — 빔 위력 1 · 2 칸을 싸게」 (17 · 68 → 6 · 21)

        // 🔴 칸 = 한 번 사기 (사장님 09-23: "한 칸에 1/3 이런식 말고 무조건 다음칸으로 넘어가지는 방식")
        //    레벨이 여럿인 칸은 많아야 셋으로 나눈다 — 한 칸이 여러 레벨을 한꺼번에 올리고, 가격은 그 레벨들 값을 합친 것
        public static int Tiles(int i) => Math.Min(Nodes[i].max, 5);   // ∞ 무한 칸은 09-26 없앴다 (11-09 남은 분기 삭제) — 5단계 일반 칸
        /// <summary>j번째 칸을 사면 되는 레벨 — 앞 칸은 작게(1레벨), 뒤로 갈수록 크게. 12레벨이면 1 · 3 · 5 · 8 · 12</summary>
        public static int TileLv(int i, int j)
        {
            int T = Tiles(i), max = Nodes[i].max;
            if (j >= T) return max;
            int v = Math.Max(j, (int)Math.Round(max * Math.Pow((double)j / T, 1.6)));
            return Math.Min(v, max - (T - j));
        }
        public int NextTile(int i) { for (int j = 1; j <= Tiles(i); j++) if (TileLv(i, j) > S.lv[i]) return j; return Tiles(i) + 1; }
        public double TileCost(int i)
        {
            int j = NextTile(i); if (j > Tiles(i)) return 0;
            if (Nodes[i].id == "t_main") return 0;                              // 🌳 11-10 강화 방향 고르기는 공짜 (보조 무기 쪽과 같게)
            double c = 0; for (int l = S.lv[i]; l < TileLv(i, j); l++) c += CostAt(i, l);
            return c;
        }
        public bool BuyTile(int i)
        {
            if (!R.over || State(i) != NodeSt.Can) return false;
            double paid = TileCost(i); S.cash -= paid; S.lv[i] = TileLv(i, NextTile(i)); infN = -1;
            var id = Nodes[i].id;
            if (KeyNodes.Contains(id)) S.keys--;   // 🔑 파산해도 남는다
            Mark("first_buy"); if (IsForm(id)) Mark("form");   // 📍 진행 기록
            if (id == "r_spare" && (S.spare < 2 || S.spare > 6)) S.spare = 2;   // ◇ 고르지 않고 샀다(봇) — 작살
            if (id == "e_shop") MerchantArrive();                       // 🧳 칸을 사면 상인이 바로 한 번 들른다
            int pi = Array.IndexOf(PlanetNode, id); if (pi > 0) PlanetBought(pi);
            if (pi > 0) Spend.route += paid; else Spend.skill += paid;          // 📒 디버그 로그
            Spend.bought.Add(id);
            if (id == "e_quest" && S.lv[i] == 1 && S.contract < 0) RollContract();
            if (id == "t_main" && !FormChosen && OldShip >= 2 && OldShip < FormNode.Length && FormNode[OldShip] != null) { int fi = NodeIx[FormNode[OldShip]]; S.lv[fi] = 1; Emit(SwEv.Pop, EX, EY - 140, 0, 4, Loc.T("타던 배의 주포 그대로 · ") + Nodes[fi].name); }   // 🔫 11-08 옛 저장에서 산 배 — 그 형태를 공짜로
            Emit(SwEv.NodeBought, 0, 0, i, S.lv[i]);
            return true;
        }
        // 🪐 행성 구역 (09-24 사장님 6·21번 「지구에선 여기까지 · 다 찍어야 다음 행성」) — 칸마다 구역(= 항로 순위).
        //    구역은 첫 가격으로 나누고 부모보다 앞설 수 없다. 항로 칸은 앞 행성 구역. 핵심 · 무한 · 네 번째 고리는 「다 찍기」에서 뺀다
        public static readonly double[] ZoneCost = { 120, 1200, 12000, 150000, 2000000 };   // 구역 칸 합 ≈ 다음 항로 값 (봇으로 맞춤)   // 지구 · 달 · 화성 · 소행성대 · 목성 · (그 위 토성)
        public static readonly string[] ZoneName = { Loc.T("지구"), Loc.T("달"), Loc.T("화성"), Loc.T("소행성대"), Loc.T("목성"), Loc.T("토성"), Loc.T("천왕성"), Loc.T("해왕성"), Loc.T("카이퍼 벨트"), Loc.T("오르트 구름"), Loc.T("태양권 계면"), Loc.T("성간 공간") };
        static int[] zone;
        static readonly Dictionary<string, int> ZoneFix = new Dictionary<string, int> { { "q_auto", 10 }, { "r_spare", 0 }, { "o_mega", 2 }, { "k_supply", 1 }, { "k_after", 5 }, { "k_vault", 7 }, { "fh_x", 4 }, { "ft_x", 4 }, { "fm_x", 4 }, { "ff_x", 4 }, { "fc_x", 4 }, { "fl_x", 4 }, { "m3_core", 7 }, { "mg_push", 2 }, { "mg_mark", 2 }, { "mg_chill", 2 }, { "mg_link", 2 }, { "mg_crush", 2 }, { "mg_ember", 2 }, { "mg_gold", 2 }, { "mg_shard", 5 }, { "mg_arc", 5 }, { "mg_collapse", 5 }, { "mg_drone", 5 }, { "mg_omen", 5 }, { "mg_echo", 5 }, { "mg_core", 5 } };   // 🔫 각성은 목성 · 노심 해방은 해왕성   // 📌 11-07 사장님 「AUTO 는 거의 마지막 전 행성쯤」 — 값과 상관없이 이 구역 (10 = 태양권 계면)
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
                    if (ZoneFix.TryGetValue(n.id, out int zf)) v = zf;
                    else if (IsWeaponNode(n.id) && NodeIx.ContainsKey("t_main")) v = Calc(NodeIx["t_main"]);   // 🔫 11-08 사장님 「보조 무기랑 주무기 같은 시점에 열리게」 — 보조 무기(첫 값 3500 → 화성)도 주포 특화와 같은 구역(달)
                    else if (pi > 0) v = Math.Max(0, Array.IndexOf(OrbitOrder, pi) - 1);
                    else
                    {
                        v = 0; while (v < ZoneCost.Length && n.first >= ZoneCost[v]) v++;
                        foreach (var p in n.par) if (!Nodes[NodeIx[p]].id.StartsWith("p_")) v = Math.Max(v, Calc(NodeIx[p]));
                    }
                    z[i] = v + 1; return v;
                }
                for (int i = 0; i < Nodes.Length; i++) Calc(i);
                for (int i = 0; i < z.Length; i++) z[i]--;
                return zone = z;
            }
        }
        public int ZoneOpen { get { int oi = 0; while (oi + 1 < OrbitOrder.Length && (S.planets & (1 << OrbitOrder[oi + 1])) != 0) oi++; return oi; } }
        public static bool ZoneNeed(int i) { var id = Nodes[i].id; return !Retired(i) && !id.StartsWith("p_") && id != "e_shop" && !KeyNodes.Contains(id) && !Ring4(id) && !(id.StartsWith("w_") && id != "w_hub") && !id.StartsWith("l_") && id != "t_main" && !id.StartsWith("m2_") && !IsForm(id) && FormOf(id) == null && !id.StartsWith("m3_") && !id.StartsWith("mg_") && id != "r_spare"; }   // 무기 특화 · 복권 칸은 더 파고드는 선택 — 다 찍기에서 뺀다 (09-25 밸런스: 토성 구역 3480만 중 1800만이 레일건 특화)
        public int ZoneLeft(int z) { int c = 0; for (int i = 0; i < Nodes.Length; i++) if (Zone[i] == z && ZoneNeed(i) && S.lv[i] <= 0) c++; return c; }

        public NodeSt State(int i)
        {
            var n = Nodes[i];
            if (Retired(i)) return NodeSt.Locked;
            if (S.lv[i] >= n.max) return NodeSt.Max;
            if (Ring4(n.id) && Lv("p_jup") <= 0) return NodeSt.Locked;           // ✦ 외행성 면허 = 목성 항로
            if (Zone[i] > ZoneOpen) return NodeSt.Locked;                          // 🪐 그 행성 항로를 사야 열린다
            if (n.id.StartsWith("p_")) return NodeSt.Locked;                     // 🛰 항로는 관문을 부숴야 열린다 (09-26 — 구역 칸 개수 · 허가증 돈은 없앴다)
            if (CapLocked(i)) return NodeSt.Locked;                             // 🛰 행성 한도 — 이 행성에선 여기까지
            if (n.id == "r_spare" && M.company < 2) return NodeSt.Locked;        // ◇ 예비 포신 — 둘째 회사부터
            if (TreeLocked(i)) return NodeSt.Locked;                            // 🌳 두 갈래 — 주포 특화를 고르면 종합 장비 칸이 · 종합 장비를 고르면 주포 특화가
            if (!MainChosen && !GeneralChosen && IsGeneralCombat(n.id)) return NodeSt.Hidden;   // 🌳 11-10 강화 방향을 고르기 전엔 보조 무기 칸 숨김
            foreach (var p in n.par) if (S.lv[NodeIx[p]] <= 0) return NodeSt.Hidden;
            var pl = Layout[n.id];
            if (pl.par != "R" && S.lv[NodeIx[pl.par]] < TileLv(NodeIx[pl.par], pl.tile)) return NodeSt.Hidden;
            if (IsWeaponNode(n.id) && WeaponFull) return NodeSt.Locked;   // 🔫 10-18 무기는 3개까지
            if (n.id == "w_slot2" && !AnyWeapon) return NodeSt.Poor;   // 10-10 갈림길 뒤 무기고 바로 아래 — 무기 없이 열쇠를 쓰지 않게
            if (KeyNodes.Contains(n.id) && S.keys < 1) return NodeSt.Poor;          // ◆ 열쇠가 없다
            return S.cash >= TileCost(i) ? NodeSt.Can : NodeSt.Poor;
        }
        public bool Buy(int i) => BuyTile(i);
        // 🌳 11-07 두 갈래 트리 — 「★ 주포 특화」(t_main) vs 종합 장비(드론 · 보조 무기 · 블랙홀). 공통(빔 · 연료 · 항로 · 경제)은 둘 다
        public static bool IsGeneralCombat(string id) => id != "c_find" && id != "w_hub" && Nodes[NodeIx[id]].branch == "arm";   // 11-07 사장님 「블랙홀 · 드론까진 열려 있게」 — 주포 특화가 잠그는 건 보조 무기(무기고)만
        public bool MainChosen => NodeIx.ContainsKey("t_main") && Lv("t_main") > 0;
        public bool GeneralChosen { get { if (S.genPick) return true; for (int k = 0; k < NodeCount; k++) if (S.lv[k] > 0 && IsGeneralCombat(Nodes[k].id)) return true; return false; } }
        public bool TreeLocked(int i) { var id = Nodes[i].id; if (IsForm(id)) return FormChosen && S.lv[i] <= 0; if (id.StartsWith("m3_")) return !FormChosen; if (id == "t_main") return GeneralChosen; return MainChosen && IsGeneralCombat(id); }   // 🔫 후기 칸(m3_)은 형태를 고른 뒤
        /// <summary>🌳 11-10 강화 방향을 지금 고를 수 있나 (무기고 칸 · 달 항로 뒤)</summary>
        public bool BranchOpen => !MainChosen && !GeneralChosen && NodeIx.ContainsKey("t_main") && Zone[NodeIx["t_main"]] <= ZoneOpen;
        /// <summary>🌳 보조 무기 쪽으로 — 주포 특화 칸은 잠기고 무기 칸이 보인다</summary>
        public bool PickGeneral() { if (!BranchOpen || R != null && !R.over) return false; S.genPick = true; Emit(SwEv.NodeBought, 0, 0, NodeIx["w_hub"], 1); return true; }
        public bool AnyWeapon { get { for (int w = 1; w < WeaponNode.Length; w++) if (WeaponOwned(w)) return true; return false; } }

    }
}
