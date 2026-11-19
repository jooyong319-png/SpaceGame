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
        double CostAt(int i, int l) => ScheduledCost(i, l);
        // 💸 10-17 사장님 「구매할수록 점점 비싸지게」 — 이번 회사에서 산 단계 수만큼 모든 칸 값이 오른다 (벌이가 곱으로 불어나 값을 앞지르던 것)
        public static double InflateK = 0.001;   // 🪙 11-13 0.002 → 0.001 (칸 값이 행성 벌이를 따라가니 물가는 얕게 · 봇 bal 20 끝 138 → 119분 · 같이 바꿈) · 💸 11-10 사장님 「스킬 값이 너무 싸짐 · 다 찍힘」 → 물가 다시 켬 0.2% (봇 bal 20: 끝 147 → 187분 · 파산 2.0 → 3.0 · 20/20 완주)   // 💸 11-08 사장님 「스킬 비싸지는 건 빼도 될 것 같다」 — 물가 상승 끔 (전 0.008 · 10-19 0.012 → 0.008)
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
        public static int Tiles(int i) => Math.Min(BaseMax(i), 5);   // 🌳 11-13 세분화한 칸도 칸 수는 옛 최대 기준 (자리 · 자식 칸 조건 그대로)   // ∞ 무한 칸은 09-26 없앴다 (11-09 남은 분기 삭제) — 5단계 일반 칸
        /// <summary>j번째 칸을 사면 되는 레벨 — 앞 칸은 작게(1레벨), 뒤로 갈수록 크게. 12레벨이면 1 · 3 · 5 · 8 · 12 · 🌳 11-13 세분화한 칸은 마지막 칸이 뒤 단계를 모두 품는다</summary>
        public static int TileLv(int i, int j)
        {
            int T = Tiles(i), max = BaseMax(i);
            if (j >= T) return Nodes[i].max;
            int v = Math.Max(j, (int)Math.Round(max * Math.Pow((double)j / T, 1.6)));
            return Math.Min(v, max - (T - j));
        }
        /// <summary>옛 최대 기준 칸 끝 레벨 (마지막 칸 = 옛 최대) — 옛 단계 값 · 구매 묶음이 그대로</summary>
        public static int TileLvBase(int i, int j) => j >= Tiles(i) ? BaseMax(i) : TileLv(i, j);
        public static int NextTileAt(int i, int lv) { for (int j = 1; j <= Tiles(i); j++) if (TileLv(i, j) > lv) return j; return Tiles(i) + 1; }
        public int NextTile(int i) => NextTileAt(i, S.lv[i]);
        public static bool GradualSkill(int i) {string id=Nodes[i].id;return id=="c_pow" || id=="o_wide" || id=="c_rad" || id=="c_spd" || id=="c_fuel" || id=="e_val" || id=="m2_pow" || id=="m2_rate" || id=="m2_lens" || id=="m2_fuel";}
        /// <summary>lv 에서 한 번 사면 되는 레벨 — 뒤 단계(세분화)는 한 단계씩</summary>
        public static int PurchaseLevelAt(int i, int lv) => GradualSkill(i) || lv >= BaseMax(i) ? Math.Min(Nodes[i].max, lv + 1) : Math.Min(Nodes[i].max, TileLvBase(i, NextTileAt(i, lv)));
        public int PurchaseLevel(int i) => PurchaseLevelAt(i, S.lv[i]);
        public double TileCost(int i)
        {
            int j = NextTile(i); if (j > Tiles(i)) return 0;
            if (Nodes[i].id == "t_main") return 0;                              // 🌳 11-10 강화 방향 고르기는 공짜 (보조 무기 쪽과 같게)
            double c = 0; for (int l = S.lv[i]; l < PurchaseLevel(i); l++) c += CostAt(i, l);
            return c;
        }
        public bool BuyTile(int i)
        {
            if (S.gearV > 0 && GearMovedNode(Nodes[i].id)) return false;
            if (!R.over || State(i) != NodeSt.Can) return false;
            double paid = TileCost(i); S.cash -= paid; S.lv[i] = PurchaseLevel(i); infN = -1; SkMarkDirty();
            var id = Nodes[i].id;
            if (KeyNodes.Contains(id)) S.keys--;   // 🔑 파산해도 남는다
            Mark("first_buy"); if (IsForm(id)) Mark("form");   // 📍 진행 기록
            if (id == "r_spare" && (S.spare < 2 || S.spare > 6)) S.spare = 2;   // ◇ 고르지 않고 샀다(봇) — 작살
            if (id == "e_shop") MerchantArrive();                       // 🧳 칸을 사면 상인이 바로 한 번 들른다
            int pi = Array.IndexOf(PlanetNode, id); if (pi > 0) PlanetBought(pi);
            if (pi > 0) Spend.route += paid; else Spend.skill += paid;          // 📒 디버그 로그
            Spend.bought.Add(id); Audit("skill_purchase", -paid, id);
            if (id == "e_quest" && S.lv[i] == 1 && S.contract < 0) RollContract();
            Emit(SwEv.NodeBought, 0, 0, i, S.lv[i]);
            return true;
        }
        // 🪐 행성 구역 (09-24 사장님 6·21번 「지구에선 여기까지 · 다 찍어야 다음 행성」) — 칸마다 구역(= 항로 순위).
        //    구역은 첫 가격으로 나누고 부모보다 앞설 수 없다. 항로 칸은 앞 행성 구역. 핵심 · 무한 · 네 번째 고리는 「다 찍기」에서 뺀다
        // 🧹 11-13 못 쓰는 ZoneCost 지움
        public static readonly string[] ZoneName = { Loc.T("지구"), Loc.T("달"), Loc.T("화성"), Loc.T("소행성대"), Loc.T("케레스"), Loc.T("목성"), Loc.T("유로파"), Loc.T("토성"), Loc.T("타이탄"), Loc.T("천왕성"), Loc.T("해왕성"), Loc.T("카이퍼 벨트"), Loc.T("오르트 구름"), Loc.T("태양권 계면"), Loc.T("성간 공간") };
        static int[] zone;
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
                    if (ProgressionZones.TryGetValue(n.id, out int scheduled)) v = scheduled;
                    else if (pi > 0) v = Math.Max(0, Array.IndexOf(OrbitOrder, pi) - 1);
                    else v = 0; // Retired legacy nodes retain their save slot.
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
            if (S.gearV > 0 && GearMovedNode(n.id)) return NodeSt.Locked;
            if (Retired(i)) return NodeSt.Locked;
            if (S.lv[i] >= n.max) return NodeSt.Max;
            if (Ring4(n.id) && Lv("p_jup") <= 0) return NodeSt.Locked;           // ✦ 외행성 면허 = 목성 항로
            if (ProgressionLocked(i)) return NodeSt.Locked;                          // 🪐 그 행성 항로를 사야 열린다
            if (n.id.StartsWith("p_")) return NodeSt.Locked;                     // 🛰 항로는 관문을 부숴야 열린다 (09-26 — 구역 칸 개수 · 허가증 돈은 없앴다)
            if (CapLocked(i)) return NodeSt.Locked;                             // 🛰 행성 한도 — 이 행성에선 여기까지
            if (n.id == "r_spare" && M.company < 2) return NodeSt.Locked;        // ◇ 예비 포신 — 둘째 회사부터
            if (TreeLocked(i)) return NodeSt.Locked;                            // 🔫 주포 형태는 하나만 · 후기 칸은 형태 · 각성 뒤
            foreach (var p in n.par) if (Lv(p) <= 0) return NodeSt.Hidden;
            var pl = Layout[n.id];
            if (pl.par != "R" && Lv(pl.par) < TileLv(NodeIx[pl.par], pl.tile)) return NodeSt.Hidden;
            if (IsWeaponNode(n.id) && WeaponFull) return NodeSt.Locked;   // 🔫 10-18 무기는 3개까지
            if (n.id == "w_slot2" && !AnyWeapon) return NodeSt.Poor;   // 10-10 갈림길 뒤 무기고 바로 아래 — 무기 없이 열쇠를 쓰지 않게
            if (KeyNodes.Contains(n.id) && S.keys < 1) return NodeSt.Poor;          // ◆ 열쇠가 없다
            return S.cash >= TileCost(i) ? NodeSt.Can : NodeSt.Poor;
        }
        public bool Buy(int i) => BuyTile(i);
        // 🔫 11-13 C안 — 주포는 늘 자람(t_main 늘 보유) · 보조 무기는 행성마다 하나씩 열리고 3개까지. 두 갈래 잠금 · 강화 방향 고르기는 없앰
        public static bool IsGeneralCombat(string id) => id != "c_find" && id != "w_hub" && Nodes[NodeIx[id]].branch == "arm";   // 보조 무기 쪽 칸 (무기고 아래 · 분류용)
        public bool MainChosen => true;   // 🔫 주포 강화는 늘 열림 (옛 저장 · 보조 무기를 고른 회사도)
        public bool GeneralChosen { get { if (S.gearV > 0 && OwnedWeapons > 0 || S.genPick) return true; for (int k = 0; k < NodeCount; k++) if (S.lv[k] > 0 && IsGeneralCombat(Nodes[k].id)) return true; return false; } }
        public bool TreeLocked(int i) { var id = Nodes[i].id; if (IsForm(id)) return FormChosen && S.lv[i] <= 0; if (id == "m3_awk" || id == "m3_core" || id == "mg_omen" || id == "mg_echo") return !AwkOwned; if (id.StartsWith("m3_")) return !FormChosen; return false; }   // 🔫 후기 칸(m3_)은 형태를 고른 뒤
        /// <summary>🔫 잠긴 까닭 한 줄 (TreeLocked 칸)</summary>
        public string TreeLockWhy(int i) { var id = Nodes[i].id; if (IsForm(id)) return Loc.T("주포 형태 선택 완료 · 다른 형태 잠김"); if (id == "m3_awk" || id == "m3_core" || id == "mg_omen" || id == "mg_echo") return Loc.T("형태 각성 칸 구매 후 해금"); return Loc.T("주포 형태 선택 후 해금"); }
        /// <summary>옛 저장 호환 — 강화 방향 고르기는 없앰 (늘 거짓)</summary>
        public bool BranchOpen => false;
        public bool PickGeneral() => false;   // 옛 호출 호환 — 보조 무기는 이제 고르지 않아도 열림
        /// <summary>🔫 t_main 을 늘 보유로 — 새 회사 · 옛 저장(보조 무기를 고른 회사 포함). 옛 배를 산 저장은 그 형태를 공짜로 (11-08 규칙 그대로)</summary>
        void GrantMainGun()
        {
            if (!NodeIx.TryGetValue("t_main", out int tm)) return;
            if (S.lv[tm] >= 1) return;
            S.lv[tm] = 1;
            if (!FormChosen && OldShip >= 2 && OldShip < FormNode.Length && FormNode[OldShip] != null) S.lv[NodeIx[FormNode[OldShip]]] = 1;   // 🔫 11-08 옛 저장에서 산 배 — 그 형태를 공짜로
        }
        public bool AnyWeapon { get { for (int w = 1; w < WeaponNode.Length; w++) if (WeaponOwned(w)) return true; return false; } }

    }
}
