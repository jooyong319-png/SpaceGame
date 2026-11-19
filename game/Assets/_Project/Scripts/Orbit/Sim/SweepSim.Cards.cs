using System;
using System.Collections.Generic;

namespace SalvageRun.Orbit.Sim
{
    // 🃏 11-18 스킬 창 A안 (wiki/plan-level-1118.md §5.2~5.4) — 6탭 · 대표 카드 84장 + 탭마다 「심화」 묶음
    //    읽기 전용 매핑: 카드 → 원본 노드 id 목록 · 탭 · 순서 · 상태 · 추천. 구매는 BuyTile 그대로 · 레벨 · 저장 · 가격 · 해금 규칙은 안 건드린다
    //    한 노드는 카드 하나에만 (구매 원본 1개) · 표에 없는 현역 노드는 가지(branch)를 따라 그 탭의 「심화」 카드에 자동으로 붙는다
    public sealed partial class SweepSim
    {
        public sealed class SkillCard
        {
            public string key, title;                                        // title = 묶음 카드 이름(한국어 · 화면에서 Loc.T) · 단일 카드는 null (노드 이름)
            public int tab, min, order;                                      // min = 설계 첫 분 (정렬용)
            public char grp;                                                 // S 수치 · F 기능 · A 각성 · X 최종 · M 묶음
            public string formSuffix;                                        // 형태 전용 카드 (a · b · c · x) — 고른 형태의 fh_a … 로 바뀐다
            public bool extra;                                               // 84장 밖 「심화」 묶음
            public List<int> nodes = new List<int>();
            public bool Multi => formSuffix == null && nodes.Count > 1;
        }
        public enum CardSt { Buy, Cash, Core, Planet, Parent, Done }
        public const int CardTabs = 6;
        public static readonly string[] CardTabKo = { "주포", "보조 무기", "드론", "중력·폭발", "회수·계약", "항해" };

        static List<SkillCard> cards; static Dictionary<int, SkillCard> cardOfNode; static bool cardsGearEnabled;
        public static List<SkillCard> Cards { get { if (cards == null || cardsGearEnabled != GearEnabled) BuildCards(); return cards; } }
        /// <summary>노드가 들어 있는 카드 (형태 전용 노드는 형태 카드) · 없으면 null</summary>
        public static SkillCard CardOfNode(int i)
        {
            if (cards == null || cardsGearEnabled != GearEnabled) BuildCards();
            if (i < 0) return null;
            if (cardOfNode.TryGetValue(i, out var c)) return c;
            var fo = FormOf(Nodes[i].id); if (fo == null) return null;
            char suf = Nodes[i].id[Nodes[i].id.Length - 1];
            foreach (var k in cards) if (k.formSuffix != null && k.formSuffix[0] == suf) return k;
            return null;
        }
        static void BuildCards()
        {
            var list = new List<SkillCard>(); var own = new Dictionary<int, SkillCard>();
            int ord = 0;
            SkillCard Add(int tab, char grp, int min, string title, params string[] ids)
            {
                var c = new SkillCard { key = title ?? ids[0], title = title, tab = tab, grp = grp, min = min, order = ord++ };
                foreach (var id in ids) { int n = NodeAt(id); if (n < 0 || own.ContainsKey(n)) continue; c.nodes.Add(n); own[n] = c; }
                if (c.nodes.Count > 0) list.Add(c);
                return c;
            }
            // ── 주포 24
            Add(0, 'S', 1, null, "c_pow"); Add(0, 'S', 10, null, "c_rad"); Add(0, 'S', 20, null, "c_spd");
            Add(0, 'S', 24, null, "m2_pow"); Add(0, 'S', 24, null, "m2_rate"); Add(0, 'S', 29, null, "c_crit"); Add(0, 'S', 29, null, "m2_lens"); Add(0, 'S', 32, null, "c_double");
            if (!GearEnabled)
            {
                foreach (var f in new[] { "f_harpoon", "f_tesla", "f_missile", "f_frost", "f_clus", "f_laser" }) Add(0, 'F', 20, null, f);
                foreach (var suf in new[] { "a", "b", "c", "x" }) list.Add(new SkillCard { key = "form_" + suf, title = "형태 " + suf, tab = 0, grp = 'F', min = 30, order = ord++, formSuffix = suf });
            }
            Add(0, 'F', 29, null, "m3_gate"); Add(0, 'F', 36, null, "m3_heat"); Add(0, 'F', 57, null, "m3_twin"); Add(0, 'A', 57, null, "m3_awk"); Add(0, 'X', 92, null, "m3_core");
            Add(0, 'M', 29, "주포 응용", "c_magnet", "c_over", "mg_push", "mg_mark", "mg_chill", "mg_link", "mg_crush", "mg_ember", "mg_gold", "mg_shard", "mg_arc", "mg_collapse", "mg_drone", "mg_omen", "mg_echo", "mg_core", "h_markhop", "h_markchain", "h_markdrone");
            // ── 보조 무기 14 (무기고 · 공명은 심화 앞)
            if (!GearEnabled) Add(1, 'F', 22, null, "w_hub");
            if (!GearEnabled)
            {
                string[] wpn = { "w_orb", "w_whip", "w_mine", "w_vac", "w_holo", "w_mag", "w_rail" }; int[] wmin = { 24, 26, 32, 39, 54, 68, 76 };
                for (int w = 0; w < wpn.Length; w++) { var b = wpn[w]; Add(1, 'F', wmin[w], null, b, b + "_u", b + "_a", b + "_e", b + "_x"); Add(1, 'S', wmin[w], "응용", b + "_p", b + "_q").key = b + "_app"; }
            }
            Add(1, 'F', 70, null, "w_worm", "w_worm_u"); Add(1, 'F', 84, null, "w_stop", "w_stop_u"); Add(1, 'F', 96, null, "w_nova", "w_nova_u");   // 🌌 11-18 특수 칸 무기 셋
            // ── 드론 10
            Add(2, 'F', 22, null, "d_n"); Add(2, 'S', 29, null, "d_spd"); Add(2, 'S', 29, null, "d_mag"); Add(2, 'S', 32, null, "d_reach"); Add(2, 'F', 34, null, "d_escort");
            Add(2, 'F', 36, null, "d_sig"); Add(2, 'F', 36, null, "d_grade"); Add(2, 'F', 42, null, "d_fix"); Add(2, 'A', 50, null, "d_pair"); Add(2, 'F', 61, null, "d_fact");
            // ── 중력 · 폭발 10
            Add(3, 'F', 24, null, "b_tank"); Add(3, 'F', 27, null, "b_det"); Add(3, 'F', 34, null, "b_n"); Add(3, 'S', 39, null, "b_br"); Add(3, 'S', 42, null, "s_speed");
            Add(3, 'S', 42, null, "b_pr"); Add(3, 'F', 42, null, "b_chain"); Add(3, 'S', 47, null, "b_cap"); Add(3, 'S', 54, null, "b_pf"); Add(3, 'F', 57, null, "b_pack");
            // ── 회수 · 계약 10
            Add(4, 'S', 10, null, "e_val"); Add(4, 'S', 20, null, "e_vault"); Add(4, 'F', 24, null, "e_talk"); Add(4, 'S', 27, null, "e_att"); Add(4, 'F', 29, null, "e_convoy");
            Add(4, 'F', 32, null, "e_shop"); Add(4, 'S', 39, null, "e_save"); Add(4, 'F', 39, null, "e_guard"); Add(4, 'M', 39, "복권 연구", "l_luck", "l_free", "l_jack", "l_wild", "l_again"); Add(4, 'F', 47, null, "e_used");
            // ── 항해 16
            Add(5, 'S', 3, null, "c_fuel"); Add(5, 'S', 10, null, "o_wide"); Add(5, 'S', 24, null, "m2_fuel"); Add(5, 'F', 24, null, "c_find"); Add(5, 'S', 24, null, "z_belt");
            Add(5, 'F', 27, null, "v_volley", "h_salvo", "h_salvogate"); Add(5, 'F', 34, null, "s_tanker"); Add(5, 'S', 39, null, "z_jup"); Add(5, 'S', 54, null, "z_sat"); Add(5, 'S', 68, null, "z_ura");
            Add(5, 'S', 76, null, "z_nep"); Add(5, 'S', 84, null, "z_kui"); Add(5, 'S', 92, null, "z_oort"); Add(5, 'X', 98, null, "o_mega"); Add(5, 'S', 100, null, "z_helio"); Add(5, 'S', 109, null, "z_inter");
            // ── 심화 (84장 밖 · 원본 id 별 구매) — 뜻이 가까운 탭으로
            SkillCard Deep(int tab, string title, params string[] ids) { var c = Add(tab, 'M', 900, title, ids); c.extra = true; c.key = "deep" + tab; return c; }
            Deep(0, "주포 심화", "c_first", "c_big", "v_launch", "v_chase", "v_sweep", "c_frzx", "t_ice", "s_cell", "c_shard", "t_gust", "g_tri", "c_pierce", "t_rev", "t_cal", "c_final", "c_spin", "k_claw", "i_claw", "m_claw", "m_crit", "x_claw_arm", "x_route_claw", "r_spare");
            Deep(1, "보조 무기 심화", "w_slot2", "y_weapval");
            Deep(2, "드론 심화", "y_dronecrit", "d_gate", "x_arm_drone", "x_drone_bh", "k_drone", "i_drone", "m_drone", "m_dcount");
            Deep(3, "중력·폭발 심화", "b_ignite", "b_rock", "v_arrive", "b_long", "y_holeval", "b_echo", "y_blastgate", "t_knot", "b_knot", "y_holegate", "b_nova", "k_after", "q_meteor", "q_sling", "x_bh_eco", "k_bh", "i_bh", "m_bh");
            Deep(4, "회수·계약 심화", "t_line", "e_chip", "e_storm", "e_moonv", "t_rover", "t_ore", "t_vein", "t_spot", "v_front", "t_cryst", "v_reclaim", "y_chainval", "t_comet", "e_relic", "e_wave", "e_final", "e_brink", "k_vault", "q_gold", "q_debt", "k_eco", "i_eco", "m_val");
            Deep(5, "항해 심화", "v_legfuel", "s_recycle", "k_supply", "q_rock", "k_route", "i_route", "m_route", "m_fuel");
            // 안전망 — 표에 없는 현역 노드 (다른 작업에서 새로 생긴 칸 포함) 는 가지를 따라 심화 카드 끝에
            for (int i = 0; i < Nodes.Length; i++)
            {
                var id = Nodes[i].id;
                if (own.ContainsKey(i) || Retired(i) || GearEnabled && (GearMovedNode(id) || id == "w_hub") || id.StartsWith("p_") || id == "t_main" || FormOf(id) != null) continue;
                int tab = Nodes[i].branch switch { "claw" => 0, "arm" => 1, "drone" => 2, "bh" => 3, "route" => 5, _ => 4 };
                SkillCard d = null; foreach (var c in list) if (c.extra && c.tab == tab) d = c;
                if (d == null) { d = new SkillCard { key = "deep" + tab, title = CardTabKo[tab] + " 심화", tab = tab, grp = 'M', min = 900, order = ord++, extra = true }; list.Add(d); }
                d.nodes.Add(i); own[i] = d;
            }
            cards = list; cardOfNode = own; cardsGearEnabled = GearEnabled;
        }

        // ───────────────────────── 카드 상태 (읽기 전용)
        /// <summary>카드가 지금 품은 노드 — 형태 전용 카드는 고른 형태의 노드 하나 (안 골랐으면 빈 목록)</summary>
        public List<int> CardNodes(SkillCard c)
        {
            if (c.formSuffix == null) return c.nodes;
            formBuf.Clear(); int fs = FormShip; if (fs >= 2 && fs < FormKey.Length && FormKey[fs] != null) { int n = NodeAt(FormKey[fs] + "_" + c.formSuffix); if (n >= 0) formBuf.Add(n); }
            return formBuf;
        }
        readonly List<int> formBuf = new List<int>();
        /// <summary>목록에 보일 카드인가 — 고르지 않은 형태 다섯은 고른 뒤 숨김 · 품은 노드가 다 은퇴한 카드 숨김</summary>
        public bool CardShown(SkillCard c)
        {
            if (c.formSuffix != null) return true;
            int live = 0; foreach (var n in c.nodes) if (!Retired(n)) live++;
            if (live == 0) return false;
            if (c.nodes.Count == 1 && IsForm(Nodes[c.nodes[0]].id) && FormChosen && S.lv[c.nodes[0]] <= 0) return false;
            return true;
        }
        public int CardLv(SkillCard c) { int s = 0; foreach (var n in CardNodes(c)) if (!Retired(n)) s += S.lv[n]; return s; }
        public int CardMax(SkillCard c) { int s = 0; foreach (var n in CardNodes(c)) if (!Retired(n)) s += Nodes[n].max; return Math.Max(1, s); }
        /// <summary>카드에서 다음에 살 노드 — 살 수 있는 것(순서) → 돈 · 코어만 모자란 것(싼 순) → 잠긴 것(순서) · 다 찼으면 -1</summary>
        public int CardActive(SkillCard c)
        {
            int poor = -1, rest = -1; double pc = double.MaxValue;
            foreach (var n in CardNodes(c))
            {
                if (Retired(n)) continue;
                var st = State(n);
                if (st == NodeSt.Max) continue;
                if (st == NodeSt.Can) return n;
                if (st == NodeSt.Poor) { double k = TileCost(n); if (k < pc) { pc = k; poor = n; } }
                else if (rest < 0) rest = n;
            }
            return poor >= 0 ? poor : rest;
        }
        /// <summary>노드 하나의 카드 상태 — 잠금 사유 우선순위 행성 → 부모 → 코어 → 돈 (State 순서와 같다)</summary>
        public CardSt NodeCardSt(int i)
        {
            if (i < 0) return CardSt.Done;
            switch (State(i))
            {
                case NodeSt.Max: return CardSt.Done;
                case NodeSt.Can: return CardSt.Buy;
                case NodeSt.Hidden: return CardSt.Parent;
                case NodeSt.Poor: return KeyNodes.Contains(Nodes[i].id) && S.keys < 1 ? CardSt.Core : Nodes[i].id == "w_slot2" && !AnyWeapon ? CardSt.Parent : CardSt.Cash;
                default: return PlanetLocked(i) ? CardSt.Planet : CardSt.Parent;
            }
        }
        /// <summary>잠김(Locked) 중 행성 · 관문 · 무한 궤도 때문인 것</summary>
        public bool PlanetLocked(int i) => Ring4(Nodes[i].id) && Lv("p_jup") <= 0 || ProgressionLocked(i) && !(NextZone(i) <= ZoneOpen && FormBillLocked(i)) || CapLocked(i);
        public CardSt CardStatus(SkillCard c, out int node)
        {
            node = CardActive(c);
            if (c.formSuffix != null && node < 0) { if (!FormChosen) return CardSt.Parent; }
            return NodeCardSt(node);
        }
        /// <summary>카드가 처음 열리는 행성 순위 (탭 조건 · 「다음 행성」 정렬)</summary>
        public int CardZone(SkillCard c)
        {
            int z = int.MaxValue;
            foreach (var n in CardNodes(c)) if (!Retired(n)) z = Math.Min(z, Math.Max(Zone[n], NextZone(n)));
            if (z == int.MaxValue) z = c.formSuffix != null ? RankOf(OMars) : 0;
            return Math.Min(z, LastRank);
        }
        /// <summary>보조 무기 카드인가 (w_orb … 본체)</summary>
        public static bool CardIsWeapon(SkillCard c) => c.nodes.Count > 0 && IsWeaponNode(Nodes[c.nodes[0]].id);
        static bool Synergy(SkillCard c) { if (c.grp == 'M') return true; var id = c.nodes.Count > 0 ? Nodes[c.nodes[0]].id : ""; return id == "m3_gate" || id == "b_chain" || id == "d_sig" || id == "e_convoy" || id == "v_volley" || id == "b_pack" || id == "d_escort"; }

        /// <summary>🧭 추천 — 0 수치 강화 · 1 새 효과 · 2 시너지. 첫 출동들 2장 · 지구 3장 · 그 뒤 4장 · 목성부터 새 효과 1 + 수치 2 + 시너지 1 (§5.2). 가장 싼 순서만 쓰지 않음 — 값 비율 + 덜 키운 정도</summary>
        public List<(SkillCard card, int kind)> CardRecommend()
        {
            var cand = new List<(SkillCard c, double score, int kind)>();
            double cash = Math.Max(1, S.cash);
            foreach (var c in Cards)
            {
                if (!CardShown(c)) continue;
                var st = CardStatus(c, out int n);
                if (n < 0 || st != CardSt.Buy && st != CardSt.Cash && st != CardSt.Core) continue;
                int lv = CardLv(c), mx = CardMax(c);
                bool fresh = S.lv[n] <= 0 && (c.grp == 'F' || c.grp == 'A' || c.grp == 'X');
                int kind = fresh ? 1 : Synergy(c) ? 2 : 0;
                double ratio = TileCost(n) / cash;
                double score = (st == CardSt.Buy ? 0 : 1 + Math.Min(3, ratio)) + 0.5 * Math.Min(1, ratio) + 0.6 * lv / (double)mx + (c.extra ? 0.8 : 0) + (st == CardSt.Core ? 0.5 : 0);
                cand.Add((c, score, kind));
            }
            cand.Sort((a, b) => a.score.CompareTo(b.score) != 0 ? a.score.CompareTo(b.score) : a.c.order.CompareTo(b.c.order));
            int want = ZoneOpen > 0 ? 4 : S.runs <= 3 ? 2 : 3;
            var res = new List<(SkillCard, int)>(); var used = new HashSet<SkillCard>();
            void Take(Func<(SkillCard c, double score, int kind), bool> ok, int count) { foreach (var x in cand) { if (count <= 0 || res.Count >= want) return; if (used.Contains(x.c) || !ok(x)) continue; res.Add((x.c, x.kind)); used.Add(x.c); count--; } }
            if (ZoneOpen >= RankOf(OJupiter))
            {
                Take(x => x.kind == 1, 1);
                Take(x => x.kind == 0, 2);
                Take(x => x.kind == 2, 1);
            }
            Take(x => true, want);
            return res;
        }
    }
}
