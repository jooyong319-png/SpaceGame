#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🌳 정비고 트리 — 칸 그래프 · 아이콘 · 설명 · 칸 수치 (09-28 나눔)
    public partial class SweepHud
    {
        int CanCount(int b) { int n = 0; for (int i = 0; i < SweepSim.NodeCount; i++) if (SweepSim.Nodes[i].branch == SweepSim.BranchIds[b] && sim.State(i) == NodeSt.Can) n++; return n; }
        int Total(int b) { int n = 0; for (int i = 0; i < SweepSim.NodeCount; i++) if (SweepSim.Nodes[i].branch == SweepSim.BranchIds[b]) n++; return n; }
        int Owned(int b) { int n = 0; for (int i = 0; i < SweepSim.NodeCount; i++) if (SweepSim.Nodes[i].branch == SweepSim.BranchIds[b] && sim.S.lv[i] > 0) n++; return n; }

        // ───────────────────────────────── 정비고 — 네 칸 · 칸마다 카드 (설명 창 없이 카드에 다)

        // ───────────────────────────────── 정비소 — 가운데 한 칸에서 격자로 뻗는 트리 (사장님이 보여 주신 Bills Must Be Paid 트리)
        // 🔴 스킬 하나 = 칸 하나. 아래 숫자로 산 묶음 수를 보여 준다.
        // 산 칸 = 밝게 · 다음 칸 = 보인다(살 수 있으면 빛난다) · 그 너머 = 어두운 실루엣 · 더 먼 곳 = 안 보인다
        // 화면은 보이는 칸에 맞춰 저절로 당겨지고 물러난다. 끌어서 옮길 수도 있다.

        class GTile { public int stat, j, lpar = -1, vpar = -1; public List<int> xpar = new List<int>(); public Vector2 cell; public Vector2Int inDir; }
        static List<GTile> gtiles;
        readonly List<Rect> treePanels = new List<Rect>();
        readonly List<Vector2> treeHeads = new List<Vector2>();
        readonly List<int> treePanelThemes = new List<int>(); readonly List<string> treePanelKeys = new List<string>(); readonly Dictionary<int, int> tilePanel = new Dictionary<int, int>();   // 칸 → 상자 번호
        static readonly string[] TreeThemes = { "claw", "drone", "bh", "nova", "eco", "hull", "route", "arm", "cross" };
        static readonly string[] TreePlanets = { "p_moon", "p_mars", "p_belt", "p_jup", "p_sat", "p_ura", "p_nep", "p_kui", "p_oort", "p_helio", "p_inter" };
        static readonly string[] TreeWeapons = { "laser", "chain", "vac", "mine", "frz", "clus", "rail", "orb" };
        public int TestTip = -1;                                               // 에디터 시험용 — 마우스 없이 칸 설명 띄우기
        // ✨ 09-29 사장님 「스킬 찍을 때 이펙트 + 애니」 — 칸 튕김 · 흰빛 · 다음 칸으로 흐르는 빛 · 쓴 돈이 떠오른다 (화려하되 정돈)
        readonly Dictionary<int, float> tileBuyT = new Dictionary<int, float>();   // 칸(타일) 번호 → 산 시각
        readonly List<(int from, int to, float t0)> buyFlows = new List<(int, int, float)>();
        readonly List<(int k, string txt, float t0)> buyCoins = new List<(int, string, float)>();
        const float FlowLen = 0.45f, PingLen = 0.4f;
        public void TestBuyFx(int k) { if (gtiles != null && k >= 0 && k < gtiles.Count) testBuyFxK = k; }   // 에디터 시험용 — 다음 OnGUI 에서 그 칸 구매 연출만 (11-27 화면 좌표가 맞게)   // 에디터 시험용
        void BuyAnim(int k, string spent)
        {
            float now = Time.unscaledTime; tileBuyT[k] = now;
            if (gtiles[k].vpar >= 0) buyFlows.Add((gtiles[k].vpar, k, now));
            if (spent != null) buyCoins.Add((k, spent, now));
            if (reduceMotion) return;
            int j = 0;
            for (int c = 0; c < gtiles.Count; c++)
                if ((gtiles[c].lpar == k || gtiles[c].xpar.Contains(k)) && !(gtiles[c].stat >= 0 && sim.State(gtiles[c].stat) == NodeSt.Locked))
                    buyFlows.Add((k, c, now + 0.08f + 0.06f * j++));   // 새로 열린 다음 칸들로 — 조금씩 어긋나게 · 잠긴 칸은 빼서 「다음은 여기」만
        }
        /// <summary>산 칸 — 꾹 눌렸다 튀어 오른다 (0.42초)</summary>
        float BuyScale(int k) { if (!tileBuyT.TryGetValue(k, out var t0)) return 1; float e = Time.unscaledTime - t0; if (e > 0.75f) { tileBuyT.Remove(k); return 1; } if (reduceMotion || e > 0.42f) return 1; float u = e / 0.42f; return u < 0.3f ? Mathf.Lerp(1, 0.84f, u / 0.3f) : u < 0.65f ? Mathf.Lerp(0.84f, 1.12f, Mathf.SmoothStep(0, 1, (u - 0.3f) / 0.35f)) : Mathf.Lerp(1.12f, 1, (u - 0.65f) / 0.35f); }   // 📐 도장 — 꾹 눌렸다(0.84) 튀고(1.12) 제자리 · 도장 그림 때문에 0.75초 남긴다
        float BuyFlash(int k) => tileBuyT.TryGetValue(k, out var t0) ? Mathf.Clamp01(1 - (Time.unscaledTime - t0) / 0.25f) : 0;
        public int TileCount => gtiles != null ? gtiles.Count : 0;
        static readonly Vector2Int[] Dirs8 = { new Vector2Int(0, -1), new Vector2Int(1, -1), new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(0, 1), new Vector2Int(-1, 1), new Vector2Int(-1, 0), new Vector2Int(-1, -1) };
        string lastBuyBranch = "";
        Vector2 camC; float camZ = 1f, userZ = 1f; Vector2 pan; bool dragging, dragMoved; int dragBtn; Vector2 dragFrom, dragStart;
        public void TestStartTreeIntro() { OpeningStart(); }

        static Vector2Int Rot(Vector2Int d, int k) { int i = System.Array.IndexOf(Dirs8, d); return Dirs8[((i + k) % 8 + 8) % 8]; }

        static int graphShip = -1;                                              // 🔫 11-25 그래프를 지은 배 — 배 전용 칸은 그 배 것만 (a4a9fe48 원본의 graphForm)
        void EnsureGraph() { if (gtiles != null && graphShip == sim.Ship) return; if (gtiles != null) { panelK = -1; pendingBuy = -1; treeHover = -1; tileBuyT.Clear(); buyFlows.Clear(); buyCoins.Clear(); } graphShip = sim.Ship; BuildGraph(); }   // 배를 바꾸면 트리를 다시 (칸 번호가 바뀐다)
        void BuildGraph()
        {
            gtiles = new List<GTile>();
            var N = SweepSim.Nodes;
            var first = new Dictionary<string, int>();
            gtiles.Add(new GTile { stat = -1, j = 1, cell = Vector2Int.zero });          // 가운데 — 청소선
            first["R"] = 0;
            for (int i = 0; i < N.Length; i++)
            {
                if (SweepSim.Retired(i)) continue;                             // 없앤 칸 (의뢰) — 트리에 안 그린다
                { int so = SweepSim.ShipOfNode(N[i].id); if (so >= 0 && so != graphShip) continue; }   // 🔫 고른 배의 전용 칸만
                first[N[i].id] = gtiles.Count;
                gtiles.Add(new GTile { stat = i, j = 1 });
            }
            for (int k = 1; k < gtiles.Count; k++)
            {
                var t = gtiles[k]; var n = N[t.stat];
                var pl = SweepSim.Layout[n.id];
                int chainParent = sim.ChainParentIndex(t.stat);
                string up = sim.HasChain(t.stat) ? chainParent < 0 ? "R" : N[chainParent].id : pl.par; for (int g = 0; g < 20 && up != "R" && !first.ContainsKey(up); g++) up = SweepSim.Layout.TryGetValue(up, out var ul) ? ul.par : "R";   // 12-06 앞 칸이 은퇴 칸(k_bh 등)이면 그 앞으로 거슬러 감 · 사장님 에디터 KeyNotFound
                t.lpar = up == "R" || !first.ContainsKey(up) ? 0 : first[up];
                foreach (var p in sim.ChainExternal(t.stat)) if (p != up && first.TryGetValue(p, out int xi)) t.xpar.Add(xi);
            }
        }

        int TreeTheme(int k)
        {
            if (k == 0) return 0;
            string id = SweepSim.Nodes[gtiles[k].stat].id;
            string branch = SweepSim.VisBranch(id);
            if (SweepSim.ShipOfNode(id) > 0) return 0;
            for (int i = 0; i < TreeThemes.Length; i++) if (branch == TreeThemes[i]) return i;
            return 0;
        }

        // 12-04 사장님 「같은 모양 쓰지 마 · 데미지 관련 나눠」 — 상자 = 하는 일 하나 (칸 수로 자르지 않음) · 머리 모듈은 상자마다 다른 그림 head_<key>
        // 🔀 12-04 갈림 「가」 — 갈림 쪽마다 상자 하나 (fk<갈림><a|b>) · 한쪽을 사면 반대쪽 상자가 그 번호 동안 잠긴다
        static readonly string[] TreeBoxKeys = { "z0", "z1", "z2", "z3", "z4", "z5", "z6", "z7", "z8", "z9", "z10", "z11", "route" };   // 12-06 B안 상자 = 행성 12 (사장님 「스킬을 행성별로」)
        static readonly int[] TreeBoxTheme = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 6 };
        static bool PanelFork(string key, out int fork, out int side) { fork = side = -1; if (key == null || key.Length != 4 || !key.StartsWith("fk")) return false; fork = key[2] - '0'; side = key[3] == 'a' ? 0 : 1; return true; }
        float[] forkCutAt = { -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9 };
        readonly List<(Rect, Color)> cutSparks = new List<(Rect, Color)>();
        readonly Dictionary<int, bool> finishSeen = new Dictionary<int, bool>();   // ★ 완성 칸 열림 — 바뀌는 순간만 연출
        readonly Dictionary<int, float> finishRevealT = new Dictionary<int, float>(), finishPanelT = new Dictionary<int, float>();
        const float RevealLen = 0.7f, RunLen = 1.2f;   // 임시값
        public void OnForkChosen(int fork, int side) { if (fork >= 0 && fork < forkCutAt.Length) forkCutAt[fork] = Time.unscaledTime; OrbitSfx.Play("clank", 0.6f, 0.05f, 0f); }   // ✂ 반대쪽 회로선이 빨갛게 끊긴다
        bool PanelLocked(int panel, out int fork, out int side) { fork = side = -1; if (panel < 0 || panel >= treePanelKeys.Count || !PanelFork(treePanelKeys[panel], out fork, out side)) return false; int ch = sim.ForkChosen(fork); return ch >= 0 && ch != side; }
        static readonly Dictionary<string, string> TreeBoxOf = MakeTreeBoxOf();
        static Dictionary<string, string> MakeTreeBoxOf()
        {
            var m = new Dictionary<string, string>();
            void Put(string box, params string[] ids) { foreach (var id in ids) m[id] = box; }
            Put("claw_fire", "h_pow1", "c_pow", "c_spd", "c_first", "c_crit", "c_double", "c_over", "k_claw", "i_claw", "m_claw", "m_crit");
            Put("claw_shot", "c_rad", "c_twin", "c_spin", "c_magnet");
            Put("drone_fleet", "d_n", "d_home", "d_pair", "d_fact", "k_drone", "m_drone", "m_dcount");
            Put("drone_perf", "d_spd", "d_reach", "d_king", "d_grade", "d_sig", "i_drone");
            Put("drone_supply", "d_mag", "d_fix", "q_lazy");
            Put("bh_pull", "b_n", "b_pr", "b_pf", "b_pack", "q_sling");
            Put("bh_blast", "b_cap", "b_br", "b_after", "b_chain", "q_meteor", "i_bh");
            Put("bh_freq", "s_speed", "k_bh", "m_bh");
            Put("hull", "c_fuel", "c_find", "m_fuel", "o_wide", "q_gold", "o_mega", "h_fuel", "h_gate1", "h_gate2", "h_gate3", "h_gate4");
            Put("eco_val", "h_val", "e_val", "e_save", "e_used", "e_shop", "k_eco", "m_val", "i_eco");
            Put("eco_eye", "e_vault", "e_att", "e_tip", "e_brink", "e_quest");
            Put("w_laser", "v_volley", "w_slot2");
            return m;
        }
        int TreeBox(int k)   // 12-06 B안 — 칸이 열리는 행성 = 상자
        {
            string id = SweepSim.Nodes[gtiles[k].stat].id;
            if (id.StartsWith("p_")) return 12;
            return Mathf.Clamp(SweepSim.Zone[gtiles[k].stat], 0, 11);
        }

        /// <summary>상자에 열린 칸(산 칸 · 살 수 있는 칸 · 돈만 모자란 칸)이 하나라도 있나 — 갈림에서 막 잠긴 쪽은 끊김 연출 동안만 남긴다</summary>
        bool BoxOpen(List<int> items, int[] st, string key)
        {
            foreach (int k in items)
            {
                int s = gtiles[k].stat; if (s < 0) return true;
                if (st[k] == 3 || sim.S.lv[s] > 0) return true;
                if (st[k] == 2) { var ns = sim.State(s); if (ns == NodeSt.Can || ns == NodeSt.Poor) return true; }
            }
            if (PanelFork(key, out int f, out _) && f < forkCutAt.Length) { float ce = Time.unscaledTime - forkCutAt[f]; if (ce >= 0 && ce < 1.2f) return true; }   // 임시값
            return false;
        }

        const float TreeK = 1.5f;   // 12-05 트리 개편 · 칩 약 30 (예전 2.4 = 53) · 임시값
        const float BadgeW = 42f;   // 12-05 칩 옆 값 · 단계 딱지 폭 (임시값)
        static readonly Vector2 TreeStep = new Vector2(122f, 41f);   // 12-05 칸 한 칸 = 칩 + 값 딱지 + 선 (가로) · 줄 간격 (세로) · 임시값
        public readonly List<(Rect r, int fork)> forkRows = new List<(Rect, int)>();   // 🔀 상자 안 갈림 줄 (셀 단위 · 이름표 · 잠김 막)
        readonly List<(Vector2 p, string name)> chainLabels = new List<(Vector2, string)>();
        readonly List<(Rect r, int fork, int side)> forkSides = new List<(Rect, int, int)>();
        /// <summary>행성 상자 안 무리 — 1 주포 · 2 드론 · 3 블랙홀 · 4 초신성 · 5 경제 · 6 교차 · 10+ 무기마다 · 30 전탄 발사 · 100+ 갈림(갈림 × 2 + 쪽)</summary>
        int TreeGroup(int k, string key) => SweepSim.ChainOf[gtiles[k].stat];
        // 12-05 사장님 시안 RNcvcDXehbteHMP1G6RkHQ 「나쁘진 않아 · 해 보자」 — 상자 = 무기 하나 · 가로 꽉 · 줄 = 사슬 · 갈림은 상자 안 두 줄
        void ArrangeTree(int[] st, float fullW = 0)
        {
            treePanels.Clear(); treeHeads.Clear(); treePanelThemes.Clear(); treePanelKeys.Clear(); tilePanel.Clear(); forkRows.Clear(); forkSides.Clear(); chainLabels.Clear();
            var ids = new Dictionary<string, int>();
            for (int k = 1; k < gtiles.Count; k++) ids[SweepSim.Nodes[gtiles[k].stat].id] = k;
            var boxOf = new Dictionary<int, int>();
            for (int k = 1; k < gtiles.Count; k++) boxOf[k] = TreeBox(k);
            float top = 0;
            for (int bi = 0; bi < TreeBoxKeys.Length; bi++)
            {
                string key = TreeBoxKeys[bi];
                var items = new List<int>();
                for (int k = 1; k < gtiles.Count; k++) if (boxOf[k] == bi) items.Add(k);
                if (items.Count == 0) continue;
                if (key == "route" || bi < 12 && bi > sim.ZoneOpen || !BoxOpen(items, st, key)) { foreach (int k in items) st[k] = 0; continue; }   // 항로는 트리에 안 그림(관문으로 열림) · 12-05 열린 칸 없는 상자는 숨김
                var grp = new Dictionary<int, int>(); foreach (int k in items) grp[k] = TreeGroup(k, key);
                var order = new SortedSet<int>(); foreach (int k in items) order.Add(grp[k]);
                var groups = new List<int>(order);
                float y = top + 0.35f; float maxX = 0; bool any = false; var namedForks = new HashSet<int>();
                foreach (int g in groups)
                {
                    if (g < 0) continue;
                    var chain = SweepSim.PlanetChains[g]; var gi = new List<int>();
                    foreach (int k in items) if (grp[k] == g && st[k] > 0) gi.Add(k);
                    gi.Sort((a, b) => SweepSim.ChainStep[gtiles[a].stat].CompareTo(SweepSim.ChainStep[gtiles[b].stat]));
                    if (gi.Count == 0) continue;
                    int fk = chain.fork;
                    bool firstFork = fk >= 0 && bi == sim.ForkFirstZone(fk);
                    bool selectedLater = fk >= 0 && !firstFork && sim.ForkChosen(fk) >= 0;
                    if (selectedLater && sim.ForkChosen(fk) != chain.side) { foreach (int k in gi) st[k] = 0; continue; }
                    if (fk >= 0 && !selectedLater && namedForks.Add(fk)) { y += 0.5f; forkRows.Add((new Rect(1.2f, y - 0.42f, 0, 0), fk)); }   // 임시값
                    if (fk < 0) { chainLabels.Add((new Vector2(1.2f, y - 0.12f), chain.name)); y += 0.35f; }   // 임시값
                    float gmax = 0; int previous = -1;
                    for (int n = 0; n < gi.Count; n++)
                    {
                        int k = gi[n]; gtiles[k].vpar = previous; previous = k;
                        gtiles[k].cell = new Vector2(1.3f + n, y + 0.5f); tilePanel[k] = treePanels.Count;
                        maxX = Mathf.Max(maxX, 1.3f + n); gmax = Mathf.Max(gmax, 1.3f + n); any = true;   // 임시값
                    }
                    if (fk >= 0 && firstFork) forkSides.Add((new Rect(1.0f, y, gmax - 1.0f + 0.75f, 1), fk, chain.side));   // 임시값
                    y += 1;
                }
                if (!any) continue;
                float height = y - top + 0.2f;
                float w = Mathf.Max(maxX + 1.1f, fullW);
                treePanels.Add(new Rect(0, top, w, height));
                treeHeads.Add(new Vector2(0.5f, top + height * 0.5f));
                treePanelThemes.Add(TreeBoxTheme[bi]); treePanelKeys.Add(key);
                top += height + 0.15f;   // 12-05 GPT 검수 「상자 사이 세로 여백 줄이기」
            }
        }

        int[] gmemo; int treeHover = -1;
        /// <summary>이 칸을 막고 있는 앞 칸 (아직 안 산 부모 칸) — 없으면 -1</summary>
        int BlockTile(int k)
        {
            var t = gtiles[k];
            if (sim.HasChain(t.stat)) { int p = sim.ChainParentIndex(t.stat); if (p >= 0 && sim.S.lv[p] == 0) return gtiles.FindIndex(q => q.stat == p); foreach (string id in sim.ChainExternal(t.stat)) { int k0 = gtiles.FindIndex(q => q.stat >= 0 && SweepSim.Nodes[q.stat].id == id); if (k0 > 0 && sim.S.lv[gtiles[k0].stat] == 0) return k0; } return -1; }
            if (t.lpar >= 0 && t.lpar != 0 && sim.S.lv[gtiles[t.lpar].stat] < SweepSim.TileLv(gtiles[t.lpar].stat, SweepSim.Layout[SweepSim.Nodes[t.stat].id].tile)) return t.lpar;
            foreach (var x in t.xpar) if (sim.S.lv[gtiles[x].stat] <= 0) return x;
            return -1;
        }
        string TileName(int k) { var t = gtiles[k]; if (t.stat < 0) return Loc.T("청소선"); return sim.NodeName(t.stat); }
        int GTileState(int k)   // 0 안 보임 · 1 실루엣 · 2 다음 칸 · 3 산 것 (한 번 그릴 때 한 번만 계산 — 부모를 거슬러 가는 재귀가 겹치면 기하급수로 느려진다)
        {
            if (gmemo[k] >= 0) return gmemo[k];
            return gmemo[k] = GTileCalc(k);
        }
        int GTileCalc(int k)
        {
            var t = gtiles[k];
            if (t.stat < 0) return 3;                                   // 청소선 — 늘 있다
            if (sim.S.lv[t.stat] >= SweepSim.Nodes[t.stat].max) return 3;
            var pl = SweepSim.Layout[SweepSim.Nodes[t.stat].id];
            if (sim.HasChain(t.stat)) { if (sim.ChainParentsBought(t.stat)) return 2; int p = sim.ChainParentIndex(t.stat), pk = p < 0 ? 0 : gtiles.FindIndex(q => q.stat == p); if (pk <= 0) return 1; int ps = GTileState(pk); return ps >= 1 ? 1 : 0; }
            bool unlock = System.Array.IndexOf(SweepSim.WeaponNode, SweepSim.Nodes[t.stat].id) > 0;
            bool parOwned = unlock ? true : t.lpar < 0 || t.lpar == 0 || sim.S.lv[gtiles[t.lpar].stat] >= SweepSim.TileLv(gtiles[t.lpar].stat, pl.tile);
            foreach (var x in t.xpar) if (sim.S.lv[gtiles[x].stat] <= 0) parOwned = false;
            if (parOwned) return 2;
            if (t.lpar > 0 && System.Array.IndexOf(SweepSim.WeaponNode, SweepSim.Nodes[gtiles[t.lpar].stat].id) > 0) return 0;
            if (t.lpar >= 0 && GTileState(t.lpar) == 2) return 1;   // 흐릿한 칸 = 지금 살 수 있는 칸 다음
            if (t.lpar > 0 && GTileState(t.lpar) == 1 && gtiles[t.lpar].lpar >= 0 && GTileState(gtiles[t.lpar].lpar) == 2) return 1;   // 12-04 사장님 「다음다음 칸도 보이게」 — 두 칸 앞까지 (아이콘은 ?)
            return 0;
        }

        static readonly string[] PlanetHint = { "", Loc.T("달 — 느린 궤도 · 금고 위성이 많아 노려 볼 만함"), Loc.T("화성 — 판 중간에 모래 폭풍 · 얼음 껍질은 먼저 깨 둘 것"), Loc.T("목성 — 잔해를 안쪽으로 모으는 중력 · 블랙홀은 안쪽 가장자리에"), Loc.T("토성 — 고리가 두 겹 · 가운데 틈은 비어 있음") , Loc.T("소행성대 — 단단한 암석과 광석 많음"), Loc.T("천왕성 — 옆으로 누운 궤도 · 얼음 결정"), Loc.T("해왕성 — 초속 폭풍이 잔해를 흩뜨림"), Loc.T("카이퍼 벨트 — 태양계 끝 · 고대 탐사선과 혜성"), Loc.T("오르트 구름 — 단단한 얼음 혜성 떼 · 혜성 머리 주의"), Loc.T("태양권 계면 — 태양풍이 불면 잔해가 한쪽으로 쏠림 · 폭풍 땐 값 ×1.5"), Loc.T("성간 공간 — 드문드문하지만 하나하나가 비쌈 · 결정 하나를 깨면 같은 결정 전부") };
        // 🎨 12-03 사장님 「허전해 · 외적 퀄리티」 — 회로판 그림 (Resources/tree: 머리 모듈 9 · 칩 틀 3 · 기판 · 상자 테)
        static readonly Dictionary<string, Texture2D> treeArt = new Dictionary<string, Texture2D>();
        static Texture2D TreeArt(string name)
        {
            if (!treeArt.TryGetValue(name, out var t)) { t = Resources.Load<Texture2D>("tree/" + name); if (t != null) t.filterMode = FilterMode.Point; treeArt[name] = t; }
            return t;
        }
        static void Slice9(Rect r, Texture2D t, float b, float s)   // b = 그림 테 폭(px) · s = 그림 1px 의 화면 크기
        {
            float bw = Mathf.Round(b * s), uw = b / t.width, vh = b / t.height;
            float[] xs = { r.x, r.x + bw, r.xMax - bw, r.xMax }, ys = { r.y, r.y + bw, r.yMax - bw, r.yMax };
            float[] us = { 0, uw, 1 - uw, 1 }, vs = { 1, 1 - vh, vh, 0 };
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
            {
                var dst = new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]);
                if (dst.width <= 0 || dst.height <= 0) continue;
                GUI.DrawTextureWithTexCoords(dst, t, new Rect(us[i], vs[j + 1], us[i + 1] - us[i], vs[j] - vs[j + 1]));
            }
        }
        // ⚡ 12-04 사장님 「선에 뭔가 지나가는 느낌」 — 회로선을 따라 네모 빛 조각이 흐른다 (산 칸 = 밝게 촘촘 · 다음 칸 = 흐리게 가끔 · 둥근 빛 없음)
        void WireFlow(List<Vector2> path, int k, bool live, float zz)
        {
            float length = 0; for (int q = 1; q < path.Count; q++) length += Vector2.Distance(path[q - 1], path[q]);
            if (length < 8) return;
            float speed = (live ? 70f : 45f) * zz, gap = live ? 90f * zz : 260f * zz;   // 임시값
            float head0 = (Time.unscaledTime * speed + k * 37f * zz) % gap;
            float px = Mathf.Max(2, Mathf.Round(3 * zz));
            for (float d = head0; d < length; d += gap)
                for (int tail = 0; tail < 5; tail++)   // 앞 조각 + 꼬리 넷 (뒤로 갈수록 흐림)
                {
                    float at = d - (tail == 0 ? 0 : px * 0.6f + tail * px * 1.5f); if (at < 0) break;
                    float edge = Mathf.Min(1, Mathf.Min(at, length - at) / (12 * zz));   // 양 끝에서 스며들고 사라짐
                    float al = (live ? 1f : 0.5f) * (1 - tail * 0.2f) * edge;
                    var p = PathPoint(path, at);
                    GUI.color = tail == 0 && live ? new Color(1f, 0.98f, 0.86f, al) : live ? new Color(1f, 0.84f, 0.45f, al) : new Color(0.85f, 0.7f, 0.42f, al);
                    float s = tail == 0 ? px * 2f : px * 1.2f;
                    GUI.DrawTexture(new Rect(Mathf.Round(p.x - s / 2), Mathf.Round(p.y - s / 2), s, s), white);
                }
            GUI.color = Color.white;
        }
        static Vector2 PathPoint(List<Vector2> path, float d)
        {
            for (int q = 1; q < path.Count; q++) { float seg = Vector2.Distance(path[q - 1], path[q]); if (d <= seg) return Vector2.Lerp(path[q - 1], path[q], seg > 0 ? d / seg : 0); d -= seg; }
            return path[path.Count - 1];
        }
        bool DrawTreeHead(Vector2 p, float body, int panel)   // body = 머리 몸체 화면 크기 (그림 64px 중 몸체 54px) · 상자마다 head_<key> · 없으면 테마 그림
        {
            if (panel < 0 || panel >= treePanelKeys.Count) return false;
            string pk = treePanelKeys[panel];
            if (pk.Length > 1 && pk[0] == 'z' && int.TryParse(pk.Substring(1), out int zi) && zi >= 0 && zi < SweepSim.OrbitOrder.Length)   // 12-06 B안 — 행성 상자 머리 = 행성 그림 + 이름
            {
                var ps = PlanetArt.Icon(SweepSim.OrbitOrder[zi]); float ps2 = body * 1.1f;
                GUI.color = zi <= sim.ZoneOpen ? Color.white : new Color(0.5f, 0.5f, 0.55f); GUI.DrawTextureWithTexCoords(new Rect(Mathf.Round(p.x - ps2 / 2), Mathf.Round(p.y - ps2 / 2 - 6), Mathf.Round(ps2), Mathf.Round(ps2)), ps.texture, SprUV(ps));
                GUI.color = Color.white; Lbl(new Rect(p.x - 46, p.y + ps2 / 2 - 6, 92, 18), "<size=11><color=#e0d6bd>" + SweepSim.ZoneName[zi] + "</color></size>", center);
                return true;
            }
            int theme = treePanelThemes[panel];
            var t = TreeArt("head_" + treePanelKeys[panel]);
            if (t == null && theme >= 0 && theme < TreeThemes.Length) t = TreeArt("head_" + TreeThemes[theme]);
            if (t == null) return false;
            float s = body / 54f; GUI.DrawTexture(new Rect(Mathf.Round(p.x - 32 * s), Mathf.Round(p.y - 32 * s), Mathf.Round(64 * s), Mathf.Round(64 * s)), t);
            return true;
        }
        static Texture2D iconTex;
        void DrawIcon(Rect r, string id)
        {
            if (iconTex == null) iconTex = Resources.Load<Texture2D>("tree_icons");
            string ik = id; for (int hop = 0; hop < 4 && SweepSim.IconAlias.TryGetValue(ik, out var al); hop++) ik = al;   // 별칭이 다른 별칭을 가리켜도 끝까지
            int idx = System.Array.IndexOf(SweepSim.IconOrder, ik);
            if (idx >= 46) idx++;   // 그림 파일의 옛 무기고 자리 이후 아이콘 좌표는 유지
            if (iconTex == null || idx < 0) return;
            int cols = 8, rows = Mathf.Max(1, iconTex.height / 96);
            float cw = 1f / cols, ch = 1f / rows;
            GUI.DrawTextureWithTexCoords(r, iconTex, new Rect((idx % cols) * cw, 1f - (idx / cols + 1) * ch, cw, ch));
        }

        static Color VisCol(string id)
        {
            if (id.StartsWith("q_")) return new Color(1f, 0.36f, 0.81f);
            switch (SweepSim.VisBranch(id))
            {
                case "claw": return SweepGame.Amber;
                case "hull": return new Color(0.56f, 0.72f, 0.9f);
                case "route": return new Color(0.6f, 0.72f, 1f);
                case "cross": return new Color(1f, 0.87f, 0.58f);
                case "drone": return SweepGame.Cyan;
                case "bh": return SweepGame.Violet;
                case "nova": return new Color(1f, 0.78f, 0.42f);
                default: return SweepGame.Green;
            }
        }

        static readonly string[] Roman = { "", "Ⅰ", "Ⅱ", "Ⅲ", "Ⅳ", "Ⅴ" };

        // ───────────────────────── 📐 정비 도면 (10-01 사장님 「싸 보인다 · 지저분」 → 시안 A 승인 · https://claude.ai/artifact/WV1DvQ4hB4ciFTTHXBCwTf)
        // 청사진 모눈 · 칸은 얇은 상자 + 살 수 있으면 숨 쉬는 꺾쇠 · 안 산 선 점선 / 산 선 금색 · 잠김은 도트 자물쇠 · 설명은 오른쪽 고정 판
        // 누르면 꾹 눌렸다 튀고 「승인」 도장 · 다음 칸으로 금색 선이 그려진다
        static readonly Color BpBg = new Color(0.039f, 0.086f, 0.149f), BpMinor = new Color(0.055f, 0.133f, 0.22f), BpMajor = new Color(0.07f, 0.188f, 0.322f),
            BpBox = new Color(0.043f, 0.102f, 0.173f), BpEdge = new Color(0.114f, 0.227f, 0.361f), BpTile = new Color(0.169f, 0.29f, 0.431f), BpWire = new Color(0.169f, 0.329f, 0.502f), BpStrip = new Color(0.031f, 0.071f, 0.122f);
        const float PanelW = 252;
        int panelK = -1, pendingBuy = -1;
        int forkCompare = -1;
        readonly Vector2[] forkScroll = new Vector2[2];
        void OpenForkComparison(int fork) { forkCompare = fork; forkScroll[0] = forkScroll[1] = Vector2.zero; dragging = false; pendingBuy = -1; planetForkPurchase = -1; }
        readonly Dictionary<int, float> tileDenyT = new Dictionary<int, float>();
        readonly List<(Vector2 p, string s, Color c)> costLbls = new List<(Vector2, string, Color)>();
        GUIStyle pTitle, pBody, pRight;

        bool BpBtn(Rect r, string s, bool hot = false)
        {
            bool ov = r.Contains(Event.current.mousePosition);
            GUI.color = ov ? new Color(0.06f, 0.14f, 0.235f) : BpBox; GUI.DrawTexture(r, white);
            Frame(r, hot ? SweepGame.Amber : ov ? new Color(0.18f, 0.37f, 0.56f) : BpEdge, 1);
            GUI.color = Color.white; Lbl(r, s, center);
            return Bt(r, GUIContent.none, GUIStyle.none);
        }
        void DashLine(Vector2 a, Vector2 b, Color c, float w, float dash)
        {
            float L = Vector2.Distance(a, b); if (L < 1) return; var d = (b - a) / L; dash = Mathf.Max(2, dash);
            for (float s = 0; s < L; s += dash * 2) Line(a + d * s, a + d * Mathf.Min(L, s + dash), c, w);
        }
        List<Vector2> CircuitPath(Vector2 a, Vector2 b, float halfA, float halfB)
        {
            var path = new List<Vector2>();
            var p = new Vector2(a.x + halfA, a.y); var end = new Vector2(b.x - halfB, b.y);
            path.Add(p);
            float gap = Mathf.Max(0, end.x - p.x);
            if (Mathf.Abs(end.y - p.y) < 0.5f) { path.Add(end); return path; }
            float lead = Mathf.Min(8, gap * 0.2f);
            float diag = Mathf.Min(Mathf.Abs(end.y - p.y) * 0.5f, Mathf.Max(0, (gap - lead * 2) * 0.5f));
            float sy = Mathf.Sign(end.y - p.y);
            path.Add(new Vector2(p.x + lead, p.y));
            path.Add(new Vector2(p.x + lead + diag, p.y + sy * diag));
            if (diag * 2 < Mathf.Abs(end.y - p.y)) path.Add(new Vector2(p.x + lead + diag, end.y - sy * diag));
            path.Add(new Vector2(p.x + lead + diag * 2, end.y));
            path.Add(end);
            return path;
        }
        void TreeHeadSymbol(Vector2 p, float z, int theme)
        {
            Color c = new Color(0.95f, 0.77f, 0.35f);
            float u = Mathf.Max(1f, Mathf.Round(z));
            void Stroke(float x1, float y1, float x2, float y2) { Line(p + new Vector2(x1, y1) * z, p + new Vector2(x2, y2) * z, c, u); }
            void Box(float x, float y, float w, float h) { Frame(new Rect(p.x + x * z, p.y + y * z, w * z, h * z), c, u); }
            switch (theme)
            {
                case 0: Box(-8, -8, 16, 16); Stroke(-13, 0, -4, 0); Stroke(4, 0, 13, 0); Stroke(0, -13, 0, -4); Stroke(0, 4, 0, 13); break;
                case 1: Box(-12, -4, 7, 7); Box(5, -4, 7, 7); Box(-3, 5, 7, 7); break;
                case 2: Box(-12, -12, 24, 24); Box(-7, -7, 14, 14); Box(-2, -2, 4, 4); break;
                case 3: Stroke(-13, 0, -4, 0); Stroke(4, 0, 13, 0); Stroke(0, -13, 0, -4); Stroke(0, 4, 0, 13); Box(-3, -3, 6, 6); break;
                case 4: Box(-12, 2, 5, 10); Box(-2, -4, 5, 16); Box(8, -10, 5, 22); break;
                case 5: Stroke(-11, -11, 11, -11); Stroke(-11, -11, -9, 6); Stroke(11, -11, 9, 6); Stroke(-9, 6, 0, 13); Stroke(9, 6, 0, 13); break;
                case 6: Stroke(-12, 0, 10, 0); Stroke(2, -8, 10, 0); Stroke(2, 8, 10, 0); break;
                case 7: Box(-12, -7, 10, 14); Box(2, -7, 10, 14); Stroke(-2, 0, 2, 0); break;
                case 8: Stroke(-10, -10, 10, 10); Stroke(-10, 10, 10, -10); break;
            }
        }
        void ChipPins(Rect r, Color c, bool head)
        {
            float s = Mathf.Max(2, Mathf.Round(r.width / (head ? 20 : 16)));
            GUI.color = c;
            for (int i = 0; i < 4; i++)
            {
                float y = Mathf.Round(r.y + r.height * (i + 1) / 5);
                GUI.DrawTexture(new Rect(Mathf.Round(r.x - s), y, s, s), white);
                GUI.DrawTexture(new Rect(Mathf.Round(r.xMax), y, s, s), white);
                if (head)
                {
                    float x = Mathf.Round(r.x + r.width * (i + 1) / 5);
                    GUI.DrawTexture(new Rect(x, Mathf.Round(r.y - s), s, s), white);
                    GUI.DrawTexture(new Rect(x, Mathf.Round(r.yMax), s, s), white);
                }
            }
            GUI.color = Color.white;
        }
        void Brackets(Rect r, Color c, float len, float th)   // 모서리 꺾쇠 넷
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, len, th), white); GUI.DrawTexture(new Rect(r.x, r.y, th, len), white);
            GUI.DrawTexture(new Rect(r.xMax - len, r.y, len, th), white); GUI.DrawTexture(new Rect(r.xMax - th, r.y, th, len), white);
            GUI.DrawTexture(new Rect(r.x, r.yMax - th, len, th), white); GUI.DrawTexture(new Rect(r.x, r.yMax - len, th, len), white);
            GUI.DrawTexture(new Rect(r.xMax - len, r.yMax - th, len, th), white); GUI.DrawTexture(new Rect(r.xMax - th, r.yMax - len, th, len), white);
            GUI.color = Color.white;
        }
        void Padlock(Vector2 p, float u, Color c)   // 도트 자물쇠 7×7 (p = 왼쪽 위 · u = 한 점 크기)
        {
            GUI.color = new Color(0.03f, 0.05f, 0.08f, 0.92f); GUI.DrawTexture(new Rect(p.x - u, p.y - u, u * 9, u * 9), white);
            GUI.color = c;
            GUI.DrawTexture(new Rect(p.x + u, p.y + 3 * u, 5 * u, 4 * u), white);
            GUI.DrawTexture(new Rect(p.x + 2 * u, p.y, 3 * u, u), white);
            GUI.DrawTexture(new Rect(p.x + 2 * u, p.y, u, 3 * u), white); GUI.DrawTexture(new Rect(p.x + 4 * u, p.y, u, 3 * u), white);
            GUI.color = new Color(0.03f, 0.05f, 0.08f); GUI.DrawTexture(new Rect(p.x + 3 * u, p.y + 4 * u, u, 2 * u), white);
            GUI.color = Color.white;
        }
        /// <summary>꾸밈 태그가 있어도 띄어쓰기 자리에서만 줄을 끊는다 (KWrap 은 태그가 있으면 건너뛴다)</summary>
        string KWrapRich(string s, int size, float w)
        {
            if (string.IsNullOrEmpty(s) || w < 20) return s;
            if (kwrapSt == null) kwrapSt = new GUIStyle(label) { wordWrap = false, richText = false };
            kwrapSt.fontSize = size;
            var sb = new System.Text.StringBuilder(); string line = "", plain = "";
            foreach (var word in s.Split(' '))
            {
                string wp = System.Text.RegularExpressions.Regex.Replace(word, "<[^>]+>", "");
                string tp = plain.Length == 0 ? wp : plain + " " + wp;
                if (plain.Length > 0 && kwrapSt.CalcSize(new GUIContent(tp)).x > w) { sb.Append(line).Append('\n'); line = word; plain = wp; }
                else { line = line.Length == 0 ? word : line + " " + word; plain = tp; }
            }
            return sb.Append(line).ToString();
        }

        void LegacyBay()
        {
            EnsureGraph();
            var S = sim.S;
            if (S.main < 0)
            {
                GUI.color = BpBg; GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;
                MainChoice();
                return;
            }
            if (S.treeIntro) S.treeIntro = false;   // 12-04 트리 펼침 연출 없음 (사장님 「처음에 스킬 창 보여주는 연출 빼」) · 옛 저장에 켜져 있어도 끈다
            if (OpeningOn) { var ev0 = Event.current; if (ev0.isMouse || ev0.isKey || ev0.type == EventType.ScrollWheel) ev0.Use(); return; }
            float right = (monTex != null ? MonRight : ox + 960) - 12;      // 오른쪽 세로 탭 · 모니터 테(8) · ⚙ 설정 앞에서 멈춘다 (넓은 화면 ox+948)
            float areaL = ox + MonBd + 6;   // 12-03 모니터 테 안쪽부터
            var pr = new Rect(areaL, 54, PanelW, 490);   // 12-04 사장님 「확대 줄 전체 지워」 — 둘째 줄 없애고 위로 30   // 12-03 사장님 「왼쪽에 설명 · 스킬은 오른쪽」
            var area = new Rect(pr.xMax + 2, 54, right - pr.xMax - 2, 490);   // 트리는 설명 칸 오른쪽
            GUI.color = BpBg; GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;
            void BayHead()
            {
            // 머리 — 돈 · 청구서 · 궤도일보
            GUI.color = BpStrip; GUI.DrawTexture(new Rect(0, 0, vw, 46), white); GUI.color = BpEdge; GUI.DrawTexture(new Rect(0, 46, vw, 1), white); GUI.color = Color.white;
            big.fontSize = 22;   // 도트 글꼴 11의 배수 (정돈 5)
            float cashLw = dim.CalcSize(new GUIContent(Loc.T("돈"))).x;   // 🌐 이름 폭만큼 띄운다 (영어 Cash 는 더 길다)
            Lbl(new Rect(ox + 16, 12, cashLw + 4, 20), Loc.T("돈"), dim);
            Lbl(new Rect(ox + Mathf.Max(38, 22 + cashLw), 6, 240, 32), "<color=#ffdf95>" + KNum.Fmt(shown) + "</color>", big);
            RecordBonusLabel(new Rect(ox + 260, 14, 390, 22));
            big.fontSize = 20;
            var cp = RoomPt(new Vector2(ox + 60, 22)); CreditScreen = new Vector2(cp.x * scale, Screen.height - (cp.y + oy) * scale);
            int unreadN = sim.Unread;
            if (BpBtn(new Rect(ox + 650, 8, 94, 30), UiText("현재 행성", "Current")))
            {
                JumpToPlanet(sim.ZoneOpen);
            }
            // 오른쪽 끝은 ⚙ 설정 단추(vw-58) 앞에서 멈춘다 — 겹쳐서 설정을 누르면 신문이 열렸다 (09-28)
            if (BpBtn(new Rect(ox + 750, 8, Mathf.Min(166, vw - 66 - (ox + 750)), 30), Loc.T("궤도일보") + (unreadN > 0 ? "  <color=#ff8a7a>● " + unreadN + "</color>" : ""))) { newsOpen = true; newsSel = -1; }
            }

            bool inArea = area.Contains(Event.current.mousePosition);
            int nT = gtiles.Count;
            int[] st = new int[nT];
            for (int k = 0; k < nT; k++)
            {
                if (k == 0) { if (gmemo == null || gmemo.Length != nT) gmemo = new int[nT]; System.Array.Fill(gmemo, -1); }
                st[k] = GTileState(k);
            }
            ArrangeTree(st, (area.width - 18) / TreeStep.x);
            Vector2 cellStep = TreeStep;   // 12-05 트리 개편 · 칸 = 칩 + 값 딱지
            camZ = 1f; camC = Vector2.zero;
            var ev = Event.current;
            // 12-04 확대 · 축소 없앰 (사장님 「이 정도면 확대 없어도 될 듯」) — 휠 = 위아래 이동 · 끌기 = 이동
            if (ev.type == EventType.ScrollWheel && area.Contains(ev.mousePosition)) { pan.y -= ev.delta.y * 34f; ev.Use(); }
            if (ev.type == EventType.MouseDown && (ev.button == 1 || ev.button == 0) && area.Contains(ev.mousePosition)) { dragging = true; dragMoved = false; dragBtn = ev.button; dragFrom = dragStart = ev.mousePosition; }
            if (ev.type == EventType.MouseDrag && dragging)
            {
                if (!dragMoved && (ev.mousePosition - dragStart).sqrMagnitude > 36) dragMoved = true;   // 6px 넘게 움직여야 끌기 — 칸 누르기와 안 헷갈리게
                if (dragMoved) { pan += ev.mousePosition - dragFrom; dragFrom = ev.mousePosition; ev.Use(); }
            }
            if (ev.type == EventType.MouseUp && dragging && ev.button == dragBtn) { dragging = false; if (dragMoved) ev.Use(); }
            float zz = camZ * userZ;
            if (treePanels.Count > 0)
            {
                float contentH = treePanels[treePanels.Count - 1].yMax * cellStep.y * zz + 18;
                float contentW = 0; foreach (var box in treePanels) contentW = Mathf.Max(contentW, box.xMax * cellStep.x * zz + 18);
                pan.y = Mathf.Clamp(pan.y, Mathf.Min(0, area.height - contentH), 0);
                pan.x = Mathf.Clamp(pan.x, Mathf.Min(0, area.width - contentW), 0);
            }
            Vector2 ToScr(Vector2 c) => area.position + new Vector2(9, 9) + pan + Vector2.Scale(c, cellStep) * zz;
            testArea = area; testK = cellStep.x * zz;                                 // 촬영 점검용 (TestTileSeen)
            float tile = 22f * TreeK * zz;
            {
                var board = TreeArt("board_tile");
                if (board != null) { board.wrapMode = TextureWrapMode.Repeat; float bs = 64f * 2f * zz; GUI.color = Color.white; GUI.DrawTextureWithTexCoords(area, board, new Rect(-pan.x / bs, (pan.y - area.height) / bs, area.width / bs, area.height / bs)); }   // 기판 바탕 — 끌면 같이 움직인다
                else { GUI.color = BpMinor; for (float y = area.y + 10; y < area.yMax; y += 20) for (float x = area.x + 10; x < area.xMax; x += 20) GUI.DrawTexture(new Rect(Mathf.Round(x), Mathf.Round(y), 2, 2), white); }
                GUI.color = Color.white;
            }
            var forkBoxes = new List<(Rect r, int panel)>(); cutSparks.Clear();
            for (int i = 0; i < treePanels.Count; i++)
            {
                var box = treePanels[i]; var a = ToScr(box.position); var b = ToScr(box.position + box.size);
                var r = new Rect(Mathf.Round(a.x), Mathf.Round(a.y), Mathf.Round(b.x - a.x), Mathf.Round(b.y - a.y));
                if (PanelFork(treePanelKeys[i], out _, out _)) forkBoxes.Add((r, i));
                GUI.color = new Color(0.04f, 0.09f, 0.15f, 0.9f); GUI.DrawTexture(r, white);
                var pf = TreeArt("panel_frame");
                if (pf != null) { GUI.color = Color.white; Slice9(r, pf, 16, Mathf.Max(1, 1.5f * zz)); }   // 상자 테 = 얇은 금선 + 모서리 나사 판
                else Frame(r, new Color(0.48f, 0.39f, 0.22f, 0.65f), Mathf.Max(1, Mathf.Round(zz)));
                GUI.color = Color.white;
                var h = ToScr(treeHeads[i]); float hs = 31 * TreeK * zz;
                if (!DrawTreeHead(h, hs, i))
                {
                    var hr = new Rect(h.x - hs / 2, h.y - hs / 2, hs, hs);
                    GUI.color = BpBox; GUI.DrawTexture(hr, white); Frame(hr, new Color(0.95f, 0.77f, 0.35f), Mathf.Max(2, 2 * zz));
                    ChipPins(hr, new Color(0.8f, 0.64f, 0.3f), true);
                    GUI.color = Color.white; TreeHeadSymbol(h, zz * TreeK, treePanelThemes[i]);
                }
            }
            for (int k = 0; k < nT; k++)
            {
                if (k == 0 || st[k] == 0) continue;
                var t = gtiles[k];
                int pk = t.vpar;
                if (pk >= 0 && st[pk] == 0) continue;
                var a = pk >= 0 ? ToScr(gtiles[pk].cell) : ToScr(treeHeads[tilePanel.TryGetValue(k, out int bp) ? bp : 0]);
                var b = ToScr(t.cell);
                var path = CircuitPath(a, b, pk >= 0 ? tile * 0.5f + BadgeW : 31 * TreeK * zz * 32f / 54f, tile * 0.5f + 1);   // 12-05 선은 값 딱지 오른쪽 끝에서   // 머리 모듈은 핀 끝에서 선 시작 (홈 안까지 안 파고들게)
                Color wire = st[k] == 3 ? new Color(0.95f, 0.77f, 0.35f) : st[k] == 2 ? new Color(0.57f, 0.45f, 0.24f) : new Color(0.31f, 0.27f, 0.19f);
                int wf = t.stat >= 0 ? sim.ForkOf(t.stat) : -1; bool cutWire = pk < 0 && wf >= 0 && wf < forkCutAt.Length && sim.ForkFirstZone(wf) == SweepSim.Zone[t.stat] && sim.ForkLocked(t.stat);
                if (cutWire)   // ✂ 잠긴 갈림 — 머리 모듈에서 오는 선이 가운데서 끊긴 빨간 선
                {
                    float ce = Time.unscaledTime - forkCutAt[wf];
                    float plen = 0; for (int q = 1; q < path.Count; q++) plen += Vector2.Distance(path[q - 1], path[q]);
                    float gap = Mathf.Max(10, 16 * zz), mid = plen * 0.5f;
                    bool anim = ce >= 0 && ce < 0.9f && !reduceMotion;
                    float flick = anim && ce < 0.35f ? (Mathf.Sin(ce * 90) > 0 ? 1 : 0.35f) : 1;
                    Color rc = anim ? Color.Lerp(new Color(1f, 0.35f, 0.3f), new Color(0.42f, 0.14f, 0.12f), Mathf.Clamp01((ce - 0.35f) / 0.5f)) : new Color(0.42f, 0.14f, 0.12f);
                    rc.a *= flick;
                    float run = 0;
                    for (int q = 1; q < path.Count; q++)
                    {
                        float seg = Vector2.Distance(path[q - 1], path[q]); if (seg <= 0) continue;
                        float s0 = run, s1 = run + seg; run = s1;
                        float g0 = mid - gap / 2, g1 = mid + gap / 2;
                        if (s1 <= g0 || s0 >= g1) { Line(path[q - 1], path[q], rc, Mathf.Max(2, 3 * zz)); continue; }
                        if (s0 < g0) Line(path[q - 1], Vector2.Lerp(path[q - 1], path[q], (g0 - s0) / seg), rc, Mathf.Max(2, 3 * zz));
                        if (s1 > g1) Line(Vector2.Lerp(path[q - 1], path[q], (g1 - s0) / seg), path[q], rc, Mathf.Max(2, 3 * zz));
                    }
                    if (anim)   // 끊긴 자리에서 네모 불똥이 튄다
                    {
                        var cp = PathPoint(path, mid); float u = ce / 0.9f;
                        for (int sp = 0; sp < 12; sp++)
                        {
                            float ang = (sp * 137f + k * 53f) * Mathf.Deg2Rad, dist = (6 + 26 * u) * zz * (0.6f + (sp % 3) * 0.25f);
                            float s = Mathf.Max(2, Mathf.Round(4 * zz * (1 - u * 0.6f)));
                            cutSparks.Add((new Rect(Mathf.Round(cp.x + Mathf.Cos(ang) * dist - s / 2), Mathf.Round(cp.y + Mathf.Sin(ang) * dist - s / 2), s, s), new Color(1f, 0.55f - 0.3f * u, 0.35f, 1 - u)));   // 어두운 막 위에 그린다
                        }
                    }
                    continue;
                }
                GUI.color = wire; GUI.DrawTexture(new Rect(path[0].x - 2 * zz, path[0].y - 2 * zz, 4 * zz, 4 * zz), white); GUI.color = Color.white;
                for (int q = 1; q < path.Count; q++) if (st[k] == 1) DashLine(path[q - 1], path[q], wire, Mathf.Max(1, 2 * zz), 6 * zz); else Line(path[q - 1], path[q], wire, Mathf.Max(2, 3 * zz));   // 12-03 칩이 커져 선도 굵게
                if (!reduceMotion && st[k] >= 2) WireFlow(path, k, st[k] == 3 || t.stat >= 0 && sim.S.lv[t.stat] > 0, zz);
            }
            // ✨ 산 칸 → 다음 칸으로 금색 선이 그려진다 (잉크) · 닿으면 잠깐 남았다 사라진다
            {
                float now = Time.unscaledTime;
                for (int i = buyFlows.Count - 1; i >= 0; i--)
                {
                    var f = buyFlows[i]; float e = now - f.t0;
                    if (e > FlowLen + PingLen) { buyFlows.RemoveAt(i); continue; }
                    if (e < 0 || f.from >= nT || f.to >= nT || st[f.to] == 0) continue;
                    if (gtiles[f.to].vpar != f.from) continue;
                    var path = CircuitPath(ToScr(gtiles[f.from].cell), ToScr(gtiles[f.to].cell), tile * 0.5f + BadgeW, tile * 0.5f + 1);
                    float u = Mathf.Clamp01(e / FlowLen), al = e > FlowLen ? 1 - (e - FlowLen) / PingLen : 1;
                    float length = 0; for (int q = 1; q < path.Count; q++) length += Vector2.Distance(path[q - 1], path[q]);
                    float travel = length * u;
                    for (int q = 1; q < path.Count; q++) { float seg = Vector2.Distance(path[q - 1], path[q]); if (travel > seg) { travel -= seg; continue; } var point = Vector2.Lerp(path[q - 1], path[q], seg > 0 ? travel / seg : 0); GUI.color = new Color(1f, 0.83f, 0.38f, al); GUI.DrawTexture(new Rect(point.x - 3 * zz, point.y - 3 * zz, 6 * zz, 6 * zz), white); break; }
                }
                GUI.color = Color.white;
            }
            // 칸
            int hover = -1;
            bool shift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            bool showCost = userZ >= 0.85f;
            for (int k = 0; k < nT; k++)
            {
                if (k == 0 || st[k] == 0) continue;
                var t = gtiles[k];
                bool isRoot = t.stat < 0;
                var n = isRoot ? SweepSim.Nodes[0] : SweepSim.Nodes[t.stat];
                Color bcol = isRoot ? SweepGame.Amber : VisCol(n.id);
                bool next = st[k] == 2, owned = st[k] == 3, sil = st[k] == 1;
                bool paid = !isRoot && sim.S.lv[t.stat] > 0;
                var ns = isRoot ? NodeSt.Max : sim.State(t.stat);
                bool inf = !isRoot && SweepSim.Infinite(t.stat);
                bool can = (next || inf && owned) && ns == NodeSt.Can;
                bool lockedTile = !owned && ns == NodeSt.Locked;
                var pc = ToScr(t.cell);
                if (tileDenyT.TryGetValue(k, out var dt0)) { float de = Time.unscaledTime - dt0; if (de > 0.32f) tileDenyT.Remove(k); else if (!reduceMotion) pc.x += Mathf.Sin(de * 60) * 4 * (1 - de / 0.32f); }   // 🚫 안 되는 칸 — 도리도리
                float grow = isRoot ? 0 : nodePulse[t.stat] * 6 * zz;
                float sz = (tile + grow) * BuyScale(k);
                var r = new Rect(pc.x - sz / 2, pc.y - sz / 2, sz, sz);
                var chipArt = sil ? null : TreeArt(owned || paid ? "chip_owned" : lockedTile ? "chip_locked" : "chip_idle");
                float bfl = BuyFlash(k);
                if (chipArt != null)   // 칩 틀 그림 (몸체 40px = 칸 크기 · 가운데 28px 홈에 아이콘)
                {
                    float cs = sz / 40f; GUI.color = Color.white;
                    GUI.DrawTexture(new Rect(Mathf.Round(pc.x - 24 * cs), Mathf.Round(pc.y - 24 * cs), Mathf.Round(48 * cs), Mathf.Round(48 * cs)), chipArt);
                    var hole = new Rect(pc.x - 14 * cs, pc.y - 14 * cs, 28 * cs, 28 * cs);
                    // ✨ 12-04 사장님 「산 칸은 점점 밝아지고 다 사면 번쩍」 — 단계만큼 홈 · 테가 밝아짐 · 다 사면 빛줄기가 주기적으로 훑고 지나감 (수치 임시값)
                    float fill = isRoot ? 1 : Mathf.Clamp01(sim.S.lv[t.stat] / (float)Mathf.Max(1, n.max));
                    bool maxed = !isRoot && fill >= 1;
                    if (owned || paid)
                    {
                        GUI.color = new Color(1f, 0.9f, 0.6f, 0.03f + 0.17f * fill); GUI.DrawTexture(hole, white);
                        Frame(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(1f, 0.86f, 0.5f, 0.1f + 0.9f * fill), Mathf.Max(1, Mathf.Round(zz * (1 + fill))));
                    }
                    if (maxed && !reduceMotion)
                    {
                        float per = 3.2f, ph = (Time.unscaledTime + k * 0.73f) % per, dur = 0.45f;
                        if (ph < dur)
                        {
                            float u = ph / dur; var body = new Rect(pc.x - 20 * cs, pc.y - 21 * cs, 40 * cs, 42 * cs);
                            float step = Mathf.Max(2, Mathf.Round(2 * cs)), bw = 6 * cs, x0 = Mathf.Lerp(body.x - body.height * 0.6f - bw, body.xMax + bw, u), al = Mathf.Sin(u * Mathf.PI);
                            for (float yy = body.y; yy < body.yMax; yy += step)   // 계단식 대각 빛줄기 (회전 없이 픽셀 줄로)
                            {
                                float xs = x0 + (body.yMax - yy) * 0.6f, xa = Mathf.Max(body.x, xs), xb = Mathf.Min(body.xMax, xs + bw);
                                if (xb > xa) { GUI.color = new Color(1f, 0.97f, 0.85f, 0.75f * al); GUI.DrawTexture(new Rect(Mathf.Round(xa), yy, Mathf.Round(xb - xa), step), white); }
                                float xc = Mathf.Max(body.x, xs + bw + step), xd = Mathf.Min(body.xMax, xs + bw + step * 2);
                                if (xd > xc) { GUI.color = new Color(1f, 0.97f, 0.85f, 0.4f * al); GUI.DrawTexture(new Rect(Mathf.Round(xc), yy, Mathf.Round(xd - xc), step), white); }
                            }
                        }
                    }
                    if (bfl > 0) { GUI.color = new Color(1f, 0.82f, 0.42f, 0.3f * bfl); GUI.DrawTexture(r, white); }
                    if (maxed && tileBuyT.TryGetValue(k, out var mt0))   // 다 산 순간 — 크게 번쩍 + 꺾쇠가 바깥으로 퍼짐
                    {
                        float me = Time.unscaledTime - mt0;
                        if (me < 0.6f)
                        {
                            float mu = me / 0.6f;
                            GUI.color = new Color(1f, 0.95f, 0.8f, 0.55f * (1 - mu)); GUI.DrawTexture(r, white);
                            float spread = (6 + 22 * mu) * zz;
                            Brackets(new Rect(r.x - spread, r.y - spread, r.width + spread * 2, r.height + spread * 2), new Color(1f, 0.9f, 0.6f, 1 - mu), 10 * zz, Mathf.Max(2, 2 * zz));
                        }
                    }
                }
                else
                {
                    GUI.color = owned || paid ? new Color(0.18f, 0.17f, 0.10f) : BpBox; GUI.DrawTexture(r, white);
                    if (bfl > 0) { GUI.color = new Color(1f, 0.82f, 0.42f, 0.25f * bfl); GUI.DrawTexture(r, white); }
                    if (sil) DashFrame(r, new Color(0.36f, 0.32f, 0.25f));
                    else if (lockedTile) DashFrame(r, new Color(0.3f, 0.42f, 0.58f));
                    else Frame(r, owned || paid ? new Color(0.95f, 0.77f, 0.35f) : new Color(0.45f, 0.39f, 0.28f), Mathf.Max(2, 2 * zz));
                    if (!isRoot && SweepSim.BigNodes.Contains(n.id)) Brackets(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(0.95f, 0.77f, 0.35f), 8 * zz, 1);   // 임시값
                    ChipPins(r, sil ? new Color(0.27f, 0.25f, 0.2f) : new Color(0.68f, 0.54f, 0.27f), false);
                }
                if (can) { float br = 5 * zz; Brackets(new Rect(r.x - br, r.y - br, r.width + br * 2, r.height + br * 2), SweepGame.Amber, 9 * zz, Mathf.Max(1, zz)); }
                else if (k == panelK && !isRoot && !sil) Brackets(new Rect(r.x - 5 * zz, r.y - 5 * zz, r.width + 10 * zz, r.height + 10 * zz), new Color(0.91f, 0.95f, 0.98f), 9 * zz, Mathf.Max(1.5f, 2 * zz));   // 판에 보이는 칸
                // 아이콘 — 칸 안에 글자 없이 (시안에서 구운 tree_icons.png)
                GUI.color = owned || paid ? new Color(1f, 0.96f, 0.86f) : next ? (lockedTile ? new Color(0.3f, 0.36f, 0.44f) : new Color(0.74f, 0.8f, 0.88f)) : new Color(0.16f, 0.22f, 0.3f);
                float isz = sz * 0.62f;
                int planetI = isRoot ? -1 : System.Array.IndexOf(SweepSim.PlanetNode, n.id);
                bool crossNode = !isRoot && sim.CrossNeed(t.stat) != "";   // 2-E 새 교차 칸 (갈림 쪽 + 주포 조건)
                bool finishHid = !isRoot && !paid && (SweepSim.IsFinish(n.id) && !sim.FinishReady(t.stat) || crossNode && !sim.CrossReady(t.stat));   // ★ 가지를 다 사기 전 · 교차 조건 전엔 ?
                if (!isRoot && (SweepSim.IsFinish(n.id) || crossNode))
                {
                    bool ready = !finishHid;
                    if (finishSeen.TryGetValue(k, out bool was) && !was && ready) { finishRevealT[k] = Time.unscaledTime; if (tilePanel.TryGetValue(k, out int rp)) finishPanelT[rp] = Time.unscaledTime; OrbitSfx.Play("ending", 0.6f, 0.02f, 0f); }
                    finishSeen[k] = ready;
                }
                float rv = finishRevealT.TryGetValue(k, out float rv0) ? Time.unscaledTime - rv0 : 9;
                if (rv < RevealLen && !reduceMotion)   // 「?」가 뒤집히며 아이콘 · 꺾쇠가 퍼짐
                {
                    float u = rv / RevealLen;
                    if (u < 0.5f) finishHid = true;   // 앞 절반은 ? 가 줄어들고 뒤 절반은 아이콘이 커진다
                    float spread = (4 + 20 * u) * zz;
                    Brackets(new Rect(r.x - spread, r.y - spread, r.width + spread * 2, r.height + spread * 2), new Color(1f, 0.88f, 0.5f, 1 - u), 10 * zz, Mathf.Max(2, 2 * zz));
                    GUI.color = new Color(1f, 0.95f, 0.75f, 0.5f * (1 - u)); GUI.DrawTexture(r, white);
                    GUI.color = owned || paid ? new Color(1f, 0.96f, 0.86f) : new Color(0.74f, 0.8f, 0.88f);
                    isz *= Mathf.Abs(Mathf.Cos(u * Mathf.PI));
                }
                if (sil || finishHid) { GUI.color = finishHid ? new Color(0.95f, 0.77f, 0.35f, lockedTile && sim.ForkLocked(t.stat) ? 0.35f : 0.8f) : new Color(0.42f, 0.48f, 0.56f); Lbl(new Rect(pc.x - sz / 2, pc.y - sz / 2, sz, sz), "<size=" + Mathf.Max(1, Mathf.RoundToInt(sz * 0.5f * (rv < RevealLen ? isz / (sz * 0.62f) : 1))) + "><b>?</b></size>", center); }   // 12-04 사장님 「다음다음 칸도 보이게 · 아이콘은 ?」
                else if (planetI > 0) { var plr = new Rect(pc.x - isz * 0.62f, pc.y - isz * 0.62f, isz * 1.24f, isz * 1.24f); GUI.color = owned ? Color.white : next ? new Color(0.6f, 0.62f, 0.66f) : new Color(0.2f, 0.22f, 0.26f); var ps = PlanetArt.Icon(planetI); GUI.DrawTextureWithTexCoords(plr, ps.texture, SprUV(ps)); }
                else DrawIcon(new Rect(pc.x - isz / 2, pc.y - isz / 2, isz, isz), isRoot ? "R" : n.id);
                if (!isRoot && n.max == 1 && System.Array.IndexOf(SweepSim.WeaponNode, n.id) == sim.S.weapon && owned) { GUI.color = new Color(1f, 0.55f, 0.5f); Lbl(new Rect(pc.x - 40, r.yMax + 2 * zz, 80, 16), Loc.T("<size=10><b>장착 중</b></size>"), center); GUI.color = Color.white; }
                if (!isRoot && !sil)   // 12-05 값 · 단계 딱지 — 칩에 붙은 작은 판 (시안)
                { var bd = new Rect(Mathf.Round(r.xMax), Mathf.Round(r.y + 1), BadgeW, Mathf.Round(r.height - 2)); GUI.color = new Color(0.03f, 0.06f, 0.11f, 0.95f); GUI.DrawTexture(bd, white); Frame(bd, lockedTile ? new Color(0.2f, 0.24f, 0.32f) : new Color(0.33f, 0.29f, 0.2f), 1); GUI.color = Color.white; }
                if (lockedTile && next)   // 🔒 잠김 — 딱지 안에 (행성 때문이면 행성 이름 · 12-05 시안 「언제 열리나」)
                {
                    int zz2 = gtiles[k].stat >= 0 ? SweepSim.Zone[gtiles[k].stat] : 0;
                    if (gtiles[k].stat >= 0 && zz2 > sim.ZoneOpen && !n.id.StartsWith("p_")) { GUI.color = Color.white; Lbl(new Rect(r.xMax + 1, r.y, BadgeW, 17), "<size=9><color=#7fd6d0>" + SweepSim.ZoneName[zz2].Split(' ')[0] + "</color></size>", center); }
                    else { float u = 1.5f; Padlock(new Vector2(Mathf.Round(r.xMax + BadgeW / 2 - 3.5f * u), Mathf.Round(r.y + 4)), u, new Color(0.6f, 0.65f, 0.72f)); }
                }
                if (!isRoot && (owned || paid) && !next && SweepSim.Tiles(t.stat) <= 1) { GUI.color = Color.white; Lbl(new Rect(r.xMax + 1, pc.y - 9, BadgeW, 18), "<color=#e0b860>" + Loc.T("<size=9>보유</size>") + "</color>", center); }
                if (!isRoot && !sil && SweepSim.Tiles(t.stat) > 1)   // 12-05 단계 막대 — 딱지 아래쪽 (0/3 글자 대신)
                {
                    int bought = sim.NextTile(t.stat) - 1, T = SweepSim.Tiles(t.stat);
                    for (int q = 0; q < T; q++) { var pr2 = new Rect(Mathf.Round(r.xMax + 4 + q * 10), Mathf.Round(pc.y + 4), 8, 4); if (q < bought) { GUI.color = SweepGame.Amber; GUI.DrawTexture(pr2, white); } else Frame(pr2, lockedTile || sil ? new Color(0.3f, 0.33f, 0.4f) : new Color(0.62f, 0.5f, 0.27f), 1); }
                    GUI.color = Color.white;
                }
                if (showCost && (next && !lockedTile || inf && owned))
                    costLbls.Add((new Vector2(r.xMax + 2, pc.y - 5), (inf && owned ? "∞" + sim.S.lv[t.stat] + " · " : "") + KNum.Short(sim.TileCost(t.stat)), can ? new Color(1f, 0.87f, 0.58f) : new Color(0.5f, 0.56f, 0.64f)));   // 값은 칩 오른쪽에
                GUI.color = Color.white;
                if (inArea && r.Contains(ev.mousePosition)) hover = k;
                tileScr[k] = r;                                                 // 💬 마우스 오버 설명 창 자리
                if (testBuyFxK == k && Event.current.type == EventType.Repaint) { testBuyFxK = -1; BuyAnim(k, "-1.2K"); }
                bool equipNode = owned && (n.id == "w_chain" || n.id == "w_frz" || n.id == "w_clus");
                bool clicked = !isRoot && (next || inf && owned || equipNode) && (pendingBuy == k || inArea && Bt(r, GUIContent.none, GUIStyle.none));
                if (clicked && equipNode) { sim.Equip(System.Array.IndexOf(SweepSim.WeaponNode, n.id)); panelK = k; continue; }
                if (clicked && ns == NodeSt.Can)
                {
                    int times = shift ? 5 : 1; double cash0 = sim.S.cash;
                    while (times-- > 0 && sim.State(t.stat) == NodeSt.Can) sim.BuyTile(t.stat);
                    BuyAnim(k, cash0 - sim.S.cash >= 1 ? "-" + KNum.Short(cash0 - sim.S.cash) : null);
                    if (n.id == "e_shop") { roomGo = 5; roomGoAt = Time.unscaledTime + 0.5f; }                // 🧭 09-27 사장님 「가게 스킬 열리면 바로 거기 가게」 — 사는 효과를 보고 그 방으로
                    else if (n.id == "v_volley" && sim.S.lv[t.stat] == 1) Guide(Loc.T("전탄 발사 해금 — 출동 중 게이지가 차면 Space · 계기판 가운데 단추 (무기 2개부터)"));
                    nodePulse[t.stat] = 1; OrbitSfx.Play("buy", 0.7f, 0.01f, 0.15f); lastBuyBranch = n.branch; panelK = k;
                }
                else if (clicked && ns != NodeSt.Max)
                { OrbitSfx.Play("clank", 0.35f, 0.05f, 0f); tileDenyT[k] = Time.unscaledTime; int bk = ns == NodeSt.Hidden ? BlockTile(k) : -1; Deny(pc, bk >= 0 ? TileName(bk) + Loc.T(" 먼저") : WhyNot(t.stat)); }   // 🚫 안 눌리는 칸 — 왜 안 되는지 그 자리에 (09-25 사장님 「안 눌리는 게 있던데」)
            }
            pendingBuy = -1;
            foreach (var (sr, sf, ss) in forkSides)   // 🔀 12-05 잠긴 갈림 쪽 줄은 어둡게 (상자 안)
            {
                int ch = sim.ForkChosen(sf); if (ch < 0 || ch == ss) continue;
                var a0 = ToScr(sr.position); var b0 = ToScr(sr.position + sr.size);
                float ce = Time.unscaledTime - forkCutAt[sf], dim = ce >= 0 && ce < 0.9f && !reduceMotion ? Mathf.Clamp01((ce - 0.3f) / 0.6f) : 1;
                GUI.color = new Color(0.01f, 0.02f, 0.04f, 0.55f * dim); GUI.DrawTexture(new Rect(a0.x, a0.y + 3, b0.x - a0.x, b0.y - a0.y - 6), white);
            }
            foreach (var (position, name) in chainLabels) { var p0 = ToScr(position); GUI.color = Color.white; Lbl(new Rect(p0.x, p0.y, 180, 16), name, new GUIStyle(label) { fontSize = 10, alignment = TextAnchor.MiddleLeft }); }   // 임시값
            foreach (var (lr, lf) in forkRows)   // 🔀 갈림 이름표 — A 줄 위 「속사 │ 강타 · 둘 중 하나」
            {
                int ch = sim.ForkChosen(lf); string A = SweepSim.ForkSideNames[lf, 0], Bn = SweepSim.ForkSideNames[lf, 1];
                string txt = ch < 0 ? "<color=#ffdf95><b>" + A + "</b></color> <color=#5a6684>│</color> <color=#ffdf95><b>" + Bn + "</b></color>  <color=#8a93a3>" + Loc.T("둘 중 하나") + "</color>"
                    : "<color=#ffdf95><b>" + (ch == 0 ? A : Bn) + "</b></color>  <color=#ff8a7a>" + Loc.T("선택 · 반대쪽은 이번 번호 동안 잠김") + "</color>";
                var ts = new GUIStyle(label) { fontSize = 11, alignment = TextAnchor.MiddleLeft, richText = true };
                float tw = ts.CalcSize(new GUIContent(txt)).x + 12, th = 17;
                var p0 = ToScr(lr.position); var tr = new Rect(Mathf.Round(p0.x), Mathf.Round(p0.y), tw, th);
                GUI.color = new Color(0.04f, 0.07f, 0.12f, 1); GUI.DrawTexture(tr, white);
                Frame(tr, ch >= 0 ? new Color(0.62f, 0.22f, 0.19f) : new Color(0.62f, 0.5f, 0.27f), 1);
                GUI.color = Color.white; Lbl(new Rect(tr.x + 6, tr.y, tw, th), txt, ts);
                var compare = new Rect(tr.xMax + 6, tr.y - 3, 66, 23);
                if (compare.xMax <= area.xMax && Bt(compare, UiText("비교", "Compare"), btnC)) OpenForkComparison(lf);
            }
            for (int fp = 0; fp < treePanels.Count; fp++)   // ★ 완성 칸이 열린 상자 — 테를 금빛 조각이 한 바퀴
            {
                if (!finishPanelT.TryGetValue(fp, out float pt0)) continue;
                var fa = ToScr(treePanels[fp].position); var fb = ToScr(treePanels[fp].position + treePanels[fp].size); var fr = new Rect(fa.x, fa.y, fb.x - fa.x, fb.y - fa.y);
                float pe = Time.unscaledTime - pt0; if (pe > RunLen || reduceMotion) continue;
                float per = 2 * (fr.width + fr.height), head = per * pe / RunLen, px = Mathf.Max(3, 4 * zz);
                for (int tl = 0; tl < 14; tl++)
                {
                    float d = head - tl * px * 1.4f; if (d < 0) break;
                    Vector2 q = d < fr.width ? new Vector2(fr.x + d, fr.y) : d < fr.width + fr.height ? new Vector2(fr.xMax, fr.y + d - fr.width) : d < 2 * fr.width + fr.height ? new Vector2(fr.xMax - (d - fr.width - fr.height), fr.yMax) : new Vector2(fr.x, fr.yMax - (d - 2 * fr.width - fr.height));
                    GUI.color = new Color(1f, 0.9f, 0.55f, (1 - tl / 14f) * Mathf.Clamp01((RunLen - pe) / 0.2f));
                    GUI.DrawTexture(new Rect(Mathf.Round(q.x - px / 2), Mathf.Round(q.y - px / 2), px, px), white);
                }
            }
            foreach (var (sr, sc) in cutSparks) { GUI.color = sc; GUI.DrawTexture(sr, white); }
            GUI.color = Color.white;
            // 💲 값 딱지 — 칸을 다 그린 뒤 맨 위에 (옆 칸에 깔리지 않게)
            foreach (var (cp, cs, cc) in costLbls)
            {
                string ct = "<size=11><color=#" + ColorUtility.ToHtmlStringRGB(cc) + ">" + cs + "</color></size>";   // 12-05 값 7 → 11 (칩 옆에 늘 보이게)
                float cw = center.CalcSize(new GUIContent(ct)).x + 2; var cr = new Rect(cp.x, cp.y - 9, cw, 18);   // 12-05 잘림 — 글자 칸 넉넉히
                GUI.color = Color.white; Lbl(cr, ct, center);
            }
            costLbls.Clear();
            // ✨ 「승인」 도장 · 잉크 번짐 · 다음 칸에 닿은 선 끝 상자 · 쓴 돈이 금색으로 떠오른다
            {
                float now = Time.unscaledTime;
                foreach (var kv in tileBuyT)
                {
                    if (kv.Key >= nT || st[kv.Key] == 0) continue;
                    float e = now - kv.Value; var p = ToScr(gtiles[kv.Key].cell);
                    if (e < 0.45f && !reduceMotion) { float s = tile * 0.52f; Frame(new Rect(p.x - s, p.y - s, s * 2, s * 2), new Color(1f, 0.8f, 0.35f, 1 - e / 0.45f), Mathf.Max(1, zz)); }
                }
                foreach (var f in buyFlows)
                {
                    float e = now - f.t0 - FlowLen; if (e < 0 || e > PingLen || f.to >= nT || st[f.to] == 0) continue;
                    var p = ToScr(gtiles[f.to].cell); float k2 = e / PingLen, R = tile * 0.54f;
                    Frame(new Rect(p.x - R, p.y - R, R * 2, R * 2), new Color(1f, 0.86f, 0.45f, 0.8f * (1 - k2)), Mathf.Max(1, zz));
                }
                for (int i = buyCoins.Count - 1; i >= 0; i--)
                {
                    var c = buyCoins[i]; float e = now - c.t0; if (e > 0.9f || c.k >= nT) { buyCoins.RemoveAt(i); continue; }
                    var p = ToScr(gtiles[c.k].cell); float a = Mathf.Clamp01((0.9f - e) / 0.3f);
                    GUI.color = new Color(1, 1, 1, a); Lbl(new Rect(p.x - 60, p.y - tile * 0.9f - 26 * e, 120, 20), "<size=13><b><color=#ffdf95>" + c.txt + "</color></b></size>", center);
                }
                GUI.color = Color.white;
            }
            if (testTip >= 0) { for (int k = 0; k < nT; k++) if (gtiles[k].stat >= 0 && SweepSim.Nodes[gtiles[k].stat].id == testTipId) hover = k; }   // 에디터 시험용
            treeHover = hover;
            if (hover >= 0 && gtiles[hover].stat >= 0 && st[hover] != 3 && (st[hover] == 1 || sim.State(gtiles[hover].stat) == NodeSt.Hidden))
            {   // 🔗 막고 있는 칸을 깜빡 — 「먼저 이것」
                int bk = BlockTile(hover);
                if (bk >= 0 && st[bk] != 0 && area.Contains(ToScr(gtiles[bk].cell)))
                {
                    var bp = ToScr(gtiles[bk].cell); float bp2 = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8), bs = tile * (1.3f + 0.2f * bp2);
                    Brackets(new Rect(bp.x - bs / 2, bp.y - bs / 2, bs, bs), new Color(1f, 0.6f, 0.55f, 0.5f + 0.4f * bp2), 9 * zz, 2);
                    Lbl(new Rect(bp.x - 40, bp.y - tile * 0.5f - 20, 80, 18), Loc.T("<size=11><b><color=#ff9b8f>먼저 이 칸</color></b></size>"), center);
                }
            }
            // 영역 밖 띠 — 넘어간 칸을 덮고 머리 · 줄 · 판 · 아래 안내를 다시 그린다
            GUI.color = BpStrip; GUI.DrawTexture(new Rect(0, -2000, vw, area.y + 2000), white); GUI.DrawTexture(new Rect(0, area.yMax, vw, RefH - area.yMax + 2000), white);   // 12-05 16:10 화면 아래위 빈 띠까지 덮는다 (트리가 비쳐 보였음)
            GUI.color = BpEdge; GUI.DrawTexture(new Rect(0, area.y - 1, vw, 1), white); GUI.DrawTexture(new Rect(0, area.yMax, vw, 1), white);
            GUI.color = Color.white;
            BayHead();
            {   // 아래 줄 — 알림표 · 조작
                float y = area.yMax + 6, x = ox + 16;
                void LegendKey(Color c, bool hollow, string s)
                {
                    var kr = new Rect(x, y + 4, 10, 10);
                    if (hollow) Brackets(new Rect(kr.x - 1, kr.y - 1, 12, 12), c, 4, 1.5f); else { GUI.color = c; GUI.DrawTexture(kr, white); GUI.color = Color.white; }
                    string t = "<size=11><color=#8a93a3>" + s + "</color></size>"; float w = label.CalcSize(new GUIContent(t)).x;
                    Lbl(new Rect(x + 16, y, w + 4, 18), t, label); x += w + 34;
                }
                LegendKey(SweepGame.Amber, false, Loc.T("보유 칸")); LegendKey(SweepGame.Amber, true, Loc.T("구매 가능")); LegendKey(BpTile, false, Loc.T("아직 · 잠김"));
                if (sim.ShopOpen)
                {
                    int filled = 0; foreach (var pp in S.parts) if (pp >= 0) filled++;
                    var b = new Rect(x, y - 3, 150, 24); x = b.xMax + 6;
                    if (BpBtn(b, Loc.T("<size=12><color=#ffdf95>부품 가게 ▸</color>  <color=#8a9bb3>") + filled + "/5</color></size>", true)) { GoFlow(5); OrbitSfx.Play("tick", 0.6f); }
                }
                Lbl(new Rect(x, y, right - x, 18), Loc.T("<size=11><color=#8a93a3>휠 · 끌기 = 이동 · Shift+누르기 = 다섯 번</color></size>"), pRight ?? (pRight = new GUIStyle(label) { alignment = TextAnchor.UpperRight }));
            }
            if (hover < 0 && TestTip >= 0 && TestTip < nT && st[TestTip] != 0) hover = TestTip;   // 에디터 시험용 — 이 칸 설명을 띄운다
            if (hover >= 0) panelK = hover;
            BayPanel(pr, panelK, st);
            // 12-03 마우스 오버 작은 설명 창 없앰 — 설명은 왼쪽 칸
            tileScr.Clear();
        }

        // ───────────────────────── 💬 마우스 오버 설명 창 (11-23 04d17c78 SkChipTip 을 트리 칸에 옮김 · 사장님 「찍으면서 뭔지 모르겠더라」)
        // 칸 바로 옆 작은 창 — 미리보기(있으면) · 이름 · 단계 · 효과 · 값 · 상태. 오른쪽 판은 [구매] 단추와 긴 안내 몫으로 남긴다
        readonly Dictionary<int, Rect> tileScr = new Dictionary<int, Rect>();
        GUIStyle tipSt;
        Rect testArea; float testK;
        /// <summary>에디터 촬영 점검용 — 이 칸 첫 타일이 지난 프레임 정비고 화면 안에 있었나</summary>
        public void TestTreeFocus(Vector2 cell) { if (testK > 0) pan = testArea.center - testArea.position - new Vector2(9, 9) - Vector2.Scale(cell, new Vector2(testK, testK * TreeStep.y / TreeStep.x)); }
        public void TestTreeFocusId(string id) => FocusTreeId(id);
        void FocusTreeId(string id) { int k = TileOf(id); if (k < 0) return; int i = gtiles[k].stat; EnsurePlanetMap(); var n = planetLayout.byStat[i]; foreach (var candidate in planetLayout.stages) if (candidate.stat == i && candidate.zone <= sim.ZoneOpen) { n = candidate; if (planetLayout.IsNext(sim, candidate)) break; } FocusPlanet(n.zone); if (n != null) { planetView.x = -n.position.x * planetView.zoom; planetView.y = -n.position.y * planetView.zoom; planetSelected = i; SavePlanetView(); } }
        public bool TestTileSeen(string id) { int k = TileOf(id); return k >= 0 && planetNodeRects.TryGetValue(gtiles[k].stat, out var r) && planetArea.Overlaps(r); }
        public int TileOf(string id) { EnsureGraph(); int ni = System.Array.FindIndex(SweepSim.Nodes, x => x.id == id); for (int k = 0; k < gtiles.Count; k++) if (gtiles[k].stat == ni && gtiles[k].j == 1) return k; return -1; }   // 에디터 촬영용 — 노드 첫 칸 번호
        void TileTip(int k, int[] st, Rect cr, Rect area)
        {
            var t = gtiles[k]; if (t.stat < 0 || st[k] == 0) return;
            if (tipSt == null) tipSt = new GUIStyle(label) { fontSize = 12, wordWrap = false, richText = true };
            const float w = 270, pad = 10, bw = w - pad * 2;
            var n = SweepSim.Nodes[t.stat]; var ns = sim.State(t.stat); int vis = st[k];
            var lines = new List<string>();
            Texture2D pvT = vis == 1 ? null : WPrev(n.id);
            if (vis == 1)
            {   // 실루엣 — 이름 대신 공개 조건만
                int bk = BlockTile(k);
                lines.Add("<size=14><b><color=#8aa0b8>?</color></b></size>");
                foreach (var l in KWrapRich(bk >= 0 ? "「" + TileName(bk) + Loc.T("」 구매 시 공개") : Loc.T("앞 칸 구매 시 공개"), 12, bw).Split('\n')) lines.Add("<color=#c9c3b6>" + l + "</color>");
            }
            else
            {
                int lv = sim.S.lv[t.stat];
                lines.Add("<size=14><b><color=#" + ColorUtility.ToHtmlStringRGB(VisCol(n.id)) + ">" + Fit(TileName(k), 14, bw - 64, tipSt, 10) + "</color></b></size>" + (n.max > 1 && !SweepSim.Infinite(t.stat) ? "  <color=#8a93a3>Lv " + lv + "/" + n.max + "</color>" : SweepSim.Infinite(t.stat) && lv > 0 ? "  <color=#8a93a3>∞" + lv + "</color>" : ""));
                var dl = KWrap(sim.NodeDesc(t.stat), 12, bw).Split('\n');
                for (int i = 0; i < Mathf.Min(4, dl.Length); i++) lines.Add("<color=#c9c3b6>" + (i == 3 && dl.Length > 4 ? dl[i].TrimEnd() + "…" : dl[i]) + "</color>");
                int nextTile = sim.NextTile(t.stat);
                int from = nextTile <= 1 ? 0 : SweepSim.TileLv(t.stat, nextTile - 1), to = SweepSim.TileLv(t.stat, nextTile);
                if (SweepSim.GradualSkill(t.stat) && vis != 3 && lv >= from) { from = lv; to = sim.PurchaseLevel(t.stat); }
                bool inf = SweepSim.Infinite(t.stat);
                lines.Add(null);
                if (vis == 3 && !inf) lines.Add("<color=#8a93a3>" + Loc.T("지금 ") + "</color><color=#ffdf95>" + Fit(Val(n.id, to), 12, bw - 50, tipSt, 9) + "</color>");
                else lines.Add("<color=#8a93a3>" + Loc.T("지금 ") + "</color>" + Fit(Val(n.id, from), 12, bw * 0.4f, tipSt, 9) + "  <color=#8a93a3>▸ " + Loc.T("구매 후 ") + "</color><color=#ffdf95>" + Fit(Val(n.id, to), 12, bw * 0.4f, tipSt, 9) + "</color>");
                if (sim.CapLocked(t.stat)) lines.Add("<color=#ffb36b>" + SweepSim.ZoneName[SweepSim.TileZone(t.stat, nextTile)] + Loc.T(" 진입 시 오픈") + "</color>");
                string cost = KNum.Fmt(sim.TileCost(t.stat));
                string stl = vis == 3 && !inf ? "<color=#6fcf97>" + Loc.T("보유 중") + "</color>"
                    : ns == NodeSt.Can ? "<color=#ffdf95>" + Loc.T("구매 · ") + cost + "</color>"
                    : ns == NodeSt.Poor ? "<color=#ff9b8f>" + Loc.T("돈 부족 · ") + cost + "</color>"
                    : ns == NodeSt.Hidden ? "<color=#ff9b8f>" + (BlockTile(k) >= 0 ? Fit(TileName(BlockTile(k)), 12, bw - 50, tipSt, 9) + Loc.T(" 먼저") : Loc.T("잠김")) + "</color>"
                    : "<color=#ff9b8f>" + Loc.T("잠김") + "</color>";
                lines.Add(stl);
            }
            float lh = 18, ph = pvT != null ? Mathf.Round(bw / 1.6f) : 0;
            float h = pad + (ph > 0 ? ph + 8 : 0); foreach (var l in lines) h += l == null ? 7 : lh; h += pad - 2;
            var r = TipSpot(cr, w, Mathf.Round(h), area, k);
            GUI.color = new Color(0.027f, 0.059f, 0.102f, 0.97f); GUI.DrawTexture(r, white); Frame(r, BpTile, 1); GUI.color = Color.white;
            float ty = r.y + pad;
            if (pvT != null) { var pv = new Rect(r.x + pad, ty, bw, ph); PrevSheet(pv, pvT); Frame(pv, BpEdge, 1); ty += ph + 8; }   // 🎬 11-08 089bdb36 발사 장면 · 11-09 스킬 미리보기 (18장 시트)
            foreach (var l in lines)
            {
                if (l == null) { GUI.color = BpEdge; GUI.DrawTexture(new Rect(r.x + pad, ty + 3, bw, 1), white); GUI.color = Color.white; ty += 7; continue; }
                Lbl(new Rect(r.x + pad, ty, bw, lh + 2), l, tipSt); ty += lh;
            }
        }

        /// <summary>설명 창 자리 — 칸 오른쪽 · 왼쪽 · 아래 · 위 후보 중 화면 안에 들고 다른 칸을 가장 적게 덮는 곳 (마우스 칸은 절대 안 덮음)</summary>
        Rect TipSpot(Rect cr, float w, float h, Rect area, int self)
        {
            const float gap = 10, m = 4;
            var cand = new[] {
                new Vector2(cr.xMax + gap, cr.center.y - h / 2), new Vector2(cr.x - gap - w, cr.center.y - h / 2),
                new Vector2(cr.xMax + gap, cr.y - 6), new Vector2(cr.x - gap - w, cr.y - 6),
                new Vector2(cr.xMax + gap, cr.yMax + 6 - h), new Vector2(cr.x - gap - w, cr.yMax + 6 - h),
                new Vector2(cr.center.x - w / 2, cr.yMax + gap), new Vector2(cr.center.x - w / 2, cr.y - gap - h) };
            Rect best = default; float bs = float.MaxValue;
            for (int i = 0; i < cand.Length; i++)
            {
                var p = cand[i]; float x = Mathf.Clamp(p.x, area.x + m, area.xMax - w - m), y = Mathf.Clamp(p.y, area.y + m, area.yMax - h - m);
                var r = new Rect(Mathf.Round(x), Mathf.Round(y), w, h);
                float s = i * 30 + (Mathf.Abs(x - p.x) + Mathf.Abs(y - p.y)) * 20;   // 앞 후보 · 덜 밀린 자리가 먼저
                foreach (var kv in tileScr)
                {
                    var o = kv.Value; float ox = Mathf.Min(r.xMax, o.xMax + 4) - Mathf.Max(r.x, o.x - 4), oy = Mathf.Min(r.yMax, o.yMax + 4) - Mathf.Max(r.y, o.y - 4);
                    if (ox > 0 && oy > 0) s += kv.Key == self ? 1e7f : 400 + ox * oy;
                }
                if (s < bs) { bs = s; best = r; }
            }
            return best;
        }

        static readonly Dictionary<string, Texture2D> wprevTex = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, string> PrevAlias = new Dictionary<string, string> { { "b_n", "b_n" }, { "o_wide", "o_mega" }, { "o_mega", "o_mega" } };   // 🎬 11-09 2c7a7ed7 스킬 미리보기 — 블랙홀 · 맵 넓어짐 (붕괴 여파 k_after 는 지금 칸이 없어 뺌)
        /// <summary>🎬 무기 칸(강화 칸 포함 · w_vac_u 등)의 미리보기 그림 — Resources/wprev/w_무기.png · 그림 없는 무기는 null (11-08 089bdb36)</summary>
        static Texture2D WPrev(string id)
        {
            string b;
            if (PrevAlias.TryGetValue(id, out var pa)) b = pa;
            else { if (!id.StartsWith("w_")) return null; var parts = id.Split('_'); if (parts.Length < 2) return null; b = "w_" + parts[1]; if (System.Array.IndexOf(SweepSim.WeaponNode, b) < 0) return null; }
            if (!wprevTex.TryGetValue(b, out var tx)) { tx = Resources.Load<Texture2D>("wprev/" + b); wprevTex[b] = tx; }
            return tx;
        }
        /// <summary>🎬 18장 시트 재생 — 장 사이를 섞어 부드럽게 · 끝 장면에서 잠깐 멈춘 뒤 첫 장면이 서서히 겹쳐 돌아간다 (원본 gear-era)</summary>
        static void PrevSheet(Rect pv, Texture2D tx)
        {
            static Rect Uv(int f) => new Rect((f % 6) / 6f, 1f - (f / 6 + 1) / 3f, 1f / 6f, 1f / 3f);
            float t = Time.unscaledTime * 12f % 24f; int fr = Mathf.Min(17, Mathf.FloorToInt(t));
            GUI.color = Color.white; GUI.DrawTextureWithTexCoords(pv, tx, Uv(fr));
            float mix = fr < 17 ? t - fr : Mathf.Clamp01((t - 21f) / 3f); int nx = fr < 17 ? fr + 1 : 0;
            if (mix > 0.01f) { GUI.color = new Color(1, 1, 1, mix); GUI.DrawTextureWithTexCoords(pv, tx, Uv(nx)); GUI.color = Color.white; }
        }

        GUIStyle tipWrap; Rect recLbl; readonly List<(Rect, Color)> lockLbls = new List<(Rect, Color)>();
        public int testTip = -1; public string testTipId;                  // 에디터 시험용 — 툴팁 강제로 띄우기
        /// <summary>오른쪽 고정 판 — 칸 이름 · 단계 · 설명 · 지금 ▸ 사면 · 값 · [사기] (마우스를 떼도 마지막 칸이 남는다)</summary>
        void JumpToPlanet(int zone)
        {
            int pi = treePanelKeys.IndexOf("z" + zone);
            if (pi < 0) return;
            pan = new Vector2(0, -treePanels[pi].y * TreeStep.y + 8);
            panelK = -1;
        }

        void BayPanel(Rect pr, int k, int[] st)
        {
            GUI.color = new Color(0.027f, 0.059f, 0.102f, 0.97f); GUI.DrawTexture(pr, white); GUI.color = BpEdge; GUI.DrawTexture(new Rect(pr.x, pr.y, 1, pr.height), white); GUI.color = Color.white;
            if (pTitle == null) { pTitle = new GUIStyle(label) { fontSize = 18, wordWrap = true }; pBody = new GUIStyle(label) { fontSize = 14, wordWrap = true }; }
            float x = pr.x + 14, w = pr.width - 28, y = pr.y + 12;
            if (k >= 0 && Bt(new Rect(x, y, w, 28), UiText("‹ 항로 목록", "‹ Planet list"), btn)) { panelK = -1; k = -1; }
            if (k >= 0) y += 38;
            void Text(string s, GUIStyle gs, float gap) { float h = gs.CalcHeight(new GUIContent(s), w); Lbl(new Rect(x, y, w, h), s, gs); y += h + gap; }
            void Rule() { GUI.color = BpEdge; GUI.DrawTexture(new Rect(x, y, w, 1), white); GUI.color = Color.white; y += 9; }
            if (k < 0 || k >= gtiles.Count || st[k] == 0 || gtiles[k].stat < 0)
            {
                Text(Loc.T("<color=#e8f1fb>항로</color>"), pTitle, 6);   // 12-05 트리 루프 4 — 칸을 고르기 전엔 행성 진행 (지금 · 다음 · 행성마다 새 칸 수)
                int zo = sim.ZoneOpen; var cnt = new int[SweepSim.ZoneName.Length];
                for (int i = 0; i < SweepSim.NodeCount; i++) { if (SweepSim.Retired(i) || SweepSim.Nodes[i].id.StartsWith("p_") || sim.OtherShipNode(i)) continue; int z = SweepSim.Zone[i]; if (z >= 0 && z < cnt.Length) cnt[z]++; }
                Text(UiText("열린 행성을 누르면 이동\n+숫자 = 새로 열리는 스킬 수", "Select an unlocked planet to jump\n+number = new skills"), pBody, 10);
                var rs = pBody; float lh = 29;
                for (int z = 0; z < cnt.Length; z++)
                {
                    bool hidden = z > zo + 1;   // 12-07 사장님 「현재 행성 다음 건 안 보이게」 — 다음 행성 이름까지만 · 그 뒤는 ??? (트리는 지금 행성까지만)
                    string nm = hidden ? "???" : SweepSim.ZoneName[z], tag = z == zo ? Loc.T("지금") : z == zo + 1 ? Loc.T("다음") : "";
                    string col = z < zo ? "b7c6d8" : z == zo ? "ffdf95" : z == zo + 1 ? "7fd6d0" : "8a93a3";
                    if (z == zo) { GUI.color = new Color(0.95f, 0.77f, 0.35f, 0.12f); GUI.DrawTexture(new Rect(x - 4, y, w + 8, lh), white); GUI.color = Color.white; }
                    var row = new Rect(x - 4, y, w + 8, lh - 2);
                    if (z <= zo && treePanelKeys.Contains("z" + z) && Bt(row, GUIContent.none, btn)) JumpToPlanet(z);
                    Lbl(new Rect(x, y + 1, w - 58, lh), Fit("<color=#" + col + ">" + (z == zo ? "◆ " : "· ") + nm + (tag.Length > 0 ? " " + tag : "") + "</color>", 14, w - 58, rs, 11), rs);
                    Lbl(new Rect(x + w - 56, y + 3, 56, lh), "<size=12><color=#" + col + ">" + (hidden ? "" : "+" + cnt[z]) + "</color></size>", pRight ?? (pRight = new GUIStyle(label) { alignment = TextAnchor.UpperRight }));
                    y += lh;
                }
                return;
            }
            var t = gtiles[k]; var n = SweepSim.Nodes[t.stat]; var ns = sim.State(t.stat); int vis = st[k];
            if (vis == 1)
            {
                Text("<color=#8aa0b8>?</color>", pTitle, 8);
                int bk = BlockTile(k);
                Text("<color=#c9c3b6>" + KWrapRich(bk >= 0 ? "「" + TileName(bk) + Loc.T("」 구매 시 공개") : Loc.T("앞 칸 구매 시 공개"), 12, w) + "</color>", pBody, 0);
                return;
            }
            Text("<color=#" + ColorUtility.ToHtmlStringRGB(VisCol(n.id)) + ">" + KWrap(TileName(k), 18, w) + "</color>", pTitle, 6);
            int tiles = SweepSim.Tiles(t.stat);
            if (tiles > 1 && tiles <= 9)
            {
                for (int j = 1; j <= tiles; j++) { GUI.color = sim.S.lv[t.stat] >= SweepSim.TileLv(t.stat, j) ? SweepGame.Amber : BpEdge; GUI.DrawTexture(new Rect(x + (j - 1) * 22, y, 18, 6), white); }
                GUI.color = Color.white; y += 14;
            }
            string nodeDesc = n.id == "e_val" ? UiText("단계마다 고철 값 ×1.25 · 이전 단계와 곱연산", "Scrap value ×1.25 per level · multiplicative") : n.id == "k_eco" ? Loc.T("모든 값 +25%") : n.id == "q_rock" ? Loc.T("가끔 소행성 출현 · 부수면 돈 뭉치") : sim.NodeDesc(t.stat);
            Text("<color=#dbe5f2>" + KWrap(nodeDesc, 14, w) + "</color>", pBody, 10);
            Rule();
            int nextTile = sim.NextTile(t.stat);
            int from = nextTile <= 1 ? 0 : SweepSim.TileLv(t.stat, nextTile - 1), to = SweepSim.TileLv(t.stat, nextTile);
            if (SweepSim.GradualSkill(t.stat) && vis != 3 && sim.S.lv[t.stat] >= from) { from = sim.S.lv[t.stat]; to = sim.PurchaseLevel(t.stat); }   // 🗺 한 단계씩 사는 칸 — 지금 → 다음 단계
            bool inf = SweepSim.Infinite(t.stat);
            if (vis == 3 && !inf) Text(Loc.T("<color=#8a93a3>지금</color>  <color=#ffdf95>") + Val(n.id, to) + "</color>", pBody, 6);   // 산 칸은 지금 값만
            else Text("<color=#8a93a3>" + Loc.T("지금 ") + "</color>" + Val(n.id, from) + "\n<color=#8a93a3>" + Loc.T("구매 후 ") + "</color><color=#ffdf95>" + Val(n.id, to) + "</color>", pBody, 6);
            Rule();
            string foot = "";
            if (vis == 3 && inf) foot = "<color=#ffdf95>∞ " + sim.S.lv[t.stat] + Loc.T("번 구매 · 반복 구매 가능</color>");   // 누적 칸 — 다음 가격은 단추에
            else if (vis == 3) foot = Loc.T("<color=#6fcf97>보유 중</color>");
            else if (sim.PlanetStepNeed(t.stat).Length > 0) foot = "<color=#ffdf95>" + sim.PlanetStepNeed(t.stat) + "</color>";
            else if (ns == NodeSt.Locked && sim.ForkLocked(t.stat)) { int ff = sim.ForkOf(t.stat); foot = "<color=#ff8a7a>「" + SweepSim.ForkSideNames[ff, sim.ForkChosen(ff)] + Loc.T("」 선택 · 이번 번호 동안 잠김") + "</color>"; }
            else if (ns == NodeSt.Locked && !sim.CrossReady(t.stat)) foot = "<color=#ff8fb1>" + Loc.T("조건") + " · " + sim.CrossNeed(t.stat) + "</color>";
            else if (ns == NodeSt.Locked && !sim.FinishReady(t.stat)) foot = "<color=#ffdf95>「" + SweepSim.ForkSideNames[sim.ForkOf(t.stat), sim.SideOf(t.stat)] + Loc.T("」 칸 전부 구매 시 오픈") + "</color>";
            else if (ns == NodeSt.Locked && n.id.StartsWith("p_")) foot = "<color=#ffb36b>🛰 " + (sim.HasGate ? sim.GateName + Loc.T(" 관문을 부수면 해금") : Loc.T("앞 항로부터")) + "</color>";   // 🛰 항로 = 관문
            else if (ns == NodeSt.Locked && sim.CapLocked(t.stat)) foot = "<color=#ffb36b>" + SweepSim.ZoneName[SweepSim.TileZone(t.stat, nextTile)] + Loc.T(" 진입 시 오픈") + "</color>";
            else if (ns == NodeSt.Locked && SweepSim.Zone[t.stat] > sim.ZoneOpen) foot = "<color=#ff9b8f>" + SweepSim.ZoneName[SweepSim.Zone[t.stat]] + Loc.T(" 항로를 열면 해금</color>");
            else if (ns == NodeSt.Locked) foot = SweepSim.Ring4(n.id) ? Loc.T("<color=#ff9b8f>목성 항로를 열면 — 외행성 면허</color>") : Loc.T("<color=#ff9b8f>앞 칸 구매 필요</color>");
            else if (ns == NodeSt.Hidden) { int bk = BlockTile(k); foot = "<color=#ff9b8f>" + (bk >= 0 ? "「" + TileName(bk) + Loc.T("」 먼저 구매 필요") : Loc.T("앞 칸 먼저 구매 필요")) + "</color>"; }   // 어느 칸인지 콕 집어 (09-25 사장님)
            else if (ns == NodeSt.Poor) foot = "<color=#ff9b8f>" + Loc.T("돈 ") + KNum.Fmt(sim.TileCost(t.stat) - sim.S.cash) + Loc.T(" 부족") + "</color>";
            if (foot.Length > 0) Text(KWrapRich(foot, 12, w), pBody, 6);
            // [사기] — 칸을 누르는 것과 같다
            var bb = new Rect(x, pr.yMax - 52, w, 38);
            int compareFork = sim.ForkOf(t.stat);
            if (compareFork >= 0 && Bt(new Rect(x, bb.y - 34, w, 28), UiText("갈림길 양쪽 비교", "Compare both branches"), btnC)) OpenForkComparison(compareFork);
            bool canBuy = (vis == 2 || inf && vis == 3) && ns == NodeSt.Can;
            string bt = vis == 3 && !inf ? Loc.T("보유 중") : ns == NodeSt.Locked || ns == NodeSt.Hidden ? Loc.T("잠김") : Loc.T("구매 · ") + KNum.Fmt(sim.TileCost(t.stat));
            bool ov = canBuy && bb.Contains(Event.current.mousePosition);
            GUI.color = canBuy ? (ov ? new Color(1f, 0.82f, 0.4f) : SweepGame.Amber) : BpBox; GUI.DrawTexture(bb, white); if (!canBuy) Frame(bb, BpEdge, 1); GUI.color = Color.white;
            Lbl(bb, Fit("<color=#" + (canBuy ? "1c1405" : "56708f") + ">" + bt + "</color>", 14, bb.width - 10, center, 10), center);
            if (canBuy && Bt(bb, GUIContent.none, GUIStyle.none)) pendingBuy = k;
        }

        void ForkComparison()
        {
            int fork = forkCompare;
            if (fork < 0 || fork >= SweepSim.ForkNames.Length) { forkCompare = -1; return; }
            var oldMatrix = GUI.matrix;
            GUI.matrix = ReadableModalMatrix(940);
            try
            {
                CastFill(new Color(.01f, .018f, .03f, .97f));
                float left = vw / 2 - 440;
                Lbl(new Rect(left, 22, 710, 38), UiText("갈림길 비교 · ", "Compare branches · ") + SweepSim.ForkNames[fork], new GUIStyle(big) { fontSize = 24 });
                if (Bt(new Rect(left + 764, 22, 116, 32), UiText("닫기 · Esc", "Close · Esc"), btnC)) forkCompare = -1;
                Lbl(new Rect(left, 67, 880, 28), UiText("한쪽 스킬을 구매하면 반대쪽은 이번 청소부 동안 잠깁니다.", "Buying a skill locks the other branch for this cleaner."), label);
                int chosen = sim.ForkChosen(fork);
                for (int side = 0; side < 2; side++)
                {
                    var box = new Rect(left + side * 450, 108, 430, 444);
                    GUI.color = new Color(.035f, .065f, .10f); GUI.DrawTexture(box, white); GUI.color = Color.white;
                    Frame(box, chosen == side ? SweepGame.Amber : BpEdge, 2);
                    string status = chosen < 0 ? UiText("미선택", "Not chosen") : chosen == side ? UiText("선택한 갈림길", "Chosen branch") : UiText("이번 청소부 동안 잠김", "Locked for this cleaner");
                    Lbl(new Rect(box.x + 16, box.y + 12, 398, 32), Fit(SweepSim.ForkSideNames[fork, side], 20, 398, label, 14), label);
                    Lbl(new Rect(box.x + 16, box.y + 46, 398, 24), "<color=#ffdf95>" + status + "</color>", label);
                    var items = new List<int>();
                    for (int k = 1; k < gtiles.Count; k++)
                    {
                        int ni = gtiles[k].stat;
                        if (sim.ForkOf(ni) == fork && sim.SideOf(ni) == side && SweepSim.Zone[ni] <= sim.ZoneOpen && !sim.OtherShipNode(ni)) items.Add(k);
                    }
                    items.Sort((a, b) => { int z = SweepSim.Zone[gtiles[a].stat].CompareTo(SweepSim.Zone[gtiles[b].stat]); return z != 0 ? z : a.CompareTo(b); });
                    var body = new GUIStyle(label) { fontSize = 14, wordWrap = true };
                    const float textW = 368;
                    var content = new System.Text.StringBuilder();
                    foreach (int k in items)
                    {
                        int ni = gtiles[k].stat;
                        content.Append("<color=#ffdf95><b>").Append(TileName(k)).Append("</b></color>\n");
                        content.Append(sim.NodeDesc(ni)).Append("\n");
                        content.Append("<color=#9eafc5>").Append(sim.S.lv[ni] > 0 ? UiText("보유", "Owned") : UiText("구매 비용 ", "Cost ") + KNum.Fmt(sim.TileCost(ni))).Append("</color>\n\n");
                    }
                    content.Append(UiText("아직 발견하지 않은 행성의 스킬은 표시하지 않습니다.", "Skills on undiscovered destinations are not shown."));
                    string text = content.ToString(); float height = body.CalcHeight(new GUIContent(text), textW) + 12;
                    var view = new Rect(box.x + 16, box.y + 84, 398, 284);
                    forkScroll[side] = GUI.BeginScrollView(view, forkScroll[side], new Rect(0, 0, textW + 4, Mathf.Max(284, height)));
                    Lbl(new Rect(0, 0, textW, height), text, body);
                    GUI.EndScrollView();
                    int purchase = -1;
                    foreach (int k in items) if (sim.State(gtiles[k].stat) == NodeSt.Can) { purchase = gtiles[k].stat; break; }
                    bool confirming = planetForkPurchase >= 0;
                    if (confirming && sim.SideOf(planetForkPurchase) == side && sim.State(planetForkPurchase) == NodeSt.Can) purchase = planetForkPurchase;
                    bool enabled = GUI.enabled; GUI.enabled = enabled && (confirming ? purchase >= 0 : items.Count > 0);
                    string action = confirming ? (purchase >= 0 ? UiText("선택 · 구매 ", "Choose & buy ") + KNum.Fmt(sim.TileCost(purchase)) : UiText("지금 구매 불가", "Unavailable")) : UiText("이쪽 트리 보기", "View this branch");
                    if (Bt(new Rect(box.x + 16, box.yMax - 56, 398, 40), action, bigBtn))
                    {
                        if (confirming) { PlanetPurchase(purchase, true); planetForkPurchase = -1; forkCompare = -1; }
                        else { int k = items[0]; FocusTreeId(SweepSim.Nodes[gtiles[k].stat].id); panelK = k; forkCompare = -1; }
                    }
                    GUI.enabled = enabled;
                }
                Lbl(new Rect(left, 564, 880, 24), planetForkPurchase >= 0 ? UiText("선택·구매를 누르면 확정됩니다. 취소하려면 닫기 또는 Esc.", "Choose & buy commits the branch. Close or Esc cancels.") : UiText("트리 보기만으로는 구매되지 않습니다.", "Viewing a branch does not purchase it."), center);
            }
            finally { GUI.matrix = oldMatrix; }
        }

        void Line(Vector2 a, Vector2 b, Color col, float w)
        {
            var m = GUI.matrix;
            float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            GUI.matrix = m * Matrix4x4.TRS(new Vector3(a.x, a.y, 0), Quaternion.Euler(0, 0, ang), Vector3.one);
            GUI.color = col; GUI.DrawTexture(new Rect(0, -w / 2, (b - a).magnitude, w), white);
            GUI.matrix = m; GUI.color = Color.white;
        }

        string Val(string id, int l)
        {
            string reviewed = sim.SkillReadout(id, l);
            if (reviewed != null) return reviewed;
            switch (id)
            {
                case "c_pow": return Loc.T("피해 ") + "×" + SweepSim.PowerUpgradeAt(l).ToString("0.#");
                case "c_rad": return l > 0 ? Loc.T("반지름 ") + (20 + 5 * l) : Loc.T("한 점");
                case "c_spd": return Loc.T("화력 +") + 8 * l + "%";
                case "c_spin": return l > 0 ? Loc.T("최대 공격 속도") + " +" + 30 * l + "%" : Loc.T("없음");
                case "e_brink": return l > 0 ? Loc.T("연료") + " " + (2 + l) + Loc.T("초 이하 잔해 값 ×2") : Loc.T("없음");
                case "w_laser": case "w_chain": return l > 0 ? Loc.T("발동 ") + Mathf.RoundToInt((float)sim.ProcChance(System.Array.IndexOf(SweepSim.WeaponNode, id)) * 100) + "%" : Loc.T("잠김");
                case "w_laser_e": case "w_vac_e": case "w_mine_e": case "w_rail_e": case "w_orb_e": return l > 0 ? Loc.T("특화 ") + l + Loc.T("단계") : Loc.T("없음");   // ◇ 무기 특화
                case "w_laser_u": return new[] { Loc.T("없음"), Loc.T("굵기 +50%"), Loc.T("굵기 +50% · 열 축적") }[Mathf.Min(2, l)];
                case "w_chain_u": return Loc.T("강화 ") + l + Loc.T("단계");
                case "w_laser_a": case "w_chain_a": return l > 0 ? Loc.T("각성!") : Loc.T("잠김");
                case "e_shop": return l > 0 ? Loc.T("부품 가게 열림") : Loc.T("잠김");
                case "x_claw_arm": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");
                case "x_arm_drone": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");
                case "x_drone_bh": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");
                case "x_route_claw": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");
                case "i_claw": return Loc.T("화력 +") + 10 * l + "%";
                case "i_drone": return Loc.T("드론 +") + 10 * l + "%";
                case "i_bh": return Loc.T("블랙홀 확률 +") + (0.2 * l).ToString("0.#") + "%";
                case "i_eco": return Loc.T("값 +") + 8 * l + "%";
                case "i_route": return Loc.T("행성 값 +") + 5 * l + "%";
                case "w_vac": return l > 0 ? Loc.T("발동 ") + Mathf.RoundToInt((float)sim.ProcChance(System.Array.IndexOf(SweepSim.WeaponNode, id)) * 100) + "%" : Loc.T("잠김");
                case "w_vac_u": return new[] { Loc.T("없음"), Loc.T("1단계"), Loc.T("2단계") }[Mathf.Min(2, l)];
                case "w_vac_a": return l > 0 ? Loc.T("각성!") : Loc.T("잠김");
                case "w_mine": return l > 0 ? Loc.T("발동 ") + Mathf.RoundToInt((float)sim.ProcChance(System.Array.IndexOf(SweepSim.WeaponNode, id)) * 100) + "%" : Loc.T("잠김");
                case "w_mine_u": return new[] { Loc.T("없음"), Loc.T("1단계"), Loc.T("2단계") }[Mathf.Min(2, l)];
                case "w_mine_a": return l > 0 ? Loc.T("각성!") : Loc.T("잠김");
                case "w_frz": return l > 0 ? Loc.T("발동 ") + Mathf.RoundToInt((float)sim.ProcChance(System.Array.IndexOf(SweepSim.WeaponNode, id)) * 100) + "%" : Loc.T("잠김");
                case "w_frz_u": return Loc.T("강화 ") + l + Loc.T("단계");
                case "w_frz_a": return l > 0 ? Loc.T("각성!") : Loc.T("잠김");
                case "w_clus": return l > 0 ? Loc.T("발동 ") + Mathf.RoundToInt((float)sim.ProcChance(System.Array.IndexOf(SweepSim.WeaponNode, id)) * 100) + "%" : Loc.T("잠김");
                case "w_clus_u": return Loc.T("강화 ") + l + Loc.T("단계");
                case "w_clus_a": return l > 0 ? Loc.T("각성!") : Loc.T("잠김");
                case "w_rail": return l > 0 ? Loc.T("발동 ") + Mathf.RoundToInt((float)sim.ProcChance(System.Array.IndexOf(SweepSim.WeaponNode, id)) * 100) + "%" : Loc.T("잠김");
                case "w_rail_u": return new[] { Loc.T("없음"), Loc.T("1단계"), Loc.T("2단계") }[Mathf.Min(2, l)];
                case "w_rail_a": return l > 0 ? Loc.T("각성!") : Loc.T("잠김");
                case "w_orb": return l > 0 ? Loc.T("발동 ") + Mathf.RoundToInt((float)sim.ProcChance(System.Array.IndexOf(SweepSim.WeaponNode, id)) * 100) + "%" : Loc.T("잠김");   // ☄ 11-27 궤도 포격
                case "w_orb_u": return new[] { Loc.T("없음"), Loc.T("범위 +30%"), Loc.T("범위 +30% · 두 발") }[Mathf.Min(2, l)];
                case "w_orb_a": return l > 0 ? Loc.T("각성!") : Loc.T("잠김");
                case "k_claw": case "k_drone": case "k_bh": case "k_eco": case "k_route": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");
                case "w_slot2": return l > 0 ? Loc.T("발동률 ×1.5") : Loc.T("없음");
                case "v_volley": { double[] du = { 0, 0.5, 0.8, 1.1 }, gp = { 0, 0.16, 0.12, 0.09 }, fl = { 0, 0.5, 0.75, 1 }; int q = Mathf.Clamp(l, 0, 3); return q == 0 ? Loc.T("없음") : du[q].ToString("0.0") + Loc.T("초 · 초당 ") + Mathf.RoundToInt((float)(1 / gp[q])) + Loc.T("발"); }   // 게이지 배율은 설명에 — 값 줄이 길어 잘렸다
                case "q_meteor": case "q_sling": case "q_rock": case "q_gold": case "q_lazy": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");
                case "p_moon": case "p_mars": case "p_jup": case "p_sat": return l > 0 ? Loc.T("열림 — 항로 다이얼에서 선택") : Loc.T("잠김");
                case "c_fuel": return "+" + (l > 0 ? 5 * (l + sim.Frontier) : 0) + "%"; // Match FuelMax, including the discovered-planet bonus.
                case "c_crit": return (5 * l) + "%";
                case "c_double": return (10 * l) + "%";
                case "c_magnet": return l > 0 ? Loc.T("반경 +") + (40 + 20 * l) : Loc.T("없음");
                case "c_over": return l > 0 ? Loc.T("마지막 5초 ×2") : Loc.T("없음");
                case "d_n": return (2 + l) + Loc.T("대");
                case "d_spd": return Mathf.Max(0.4f, 1 - 0.1f * l).ToString("0.0") + Loc.T("초마다");
                case "d_reach": return Loc.T("거리 ") + (80 + 15 * l);
                case "d_mag": return "+" + (25 * l) + "%";
                case "d_sig": return (3 + 2 * l) + Loc.T("초");
                case "d_grade": return Loc.T("피해 ") + (1 + l);
                case "d_fix": return "+" + l + Loc.T("초");
                case "d_pair": return l > 0 ? Loc.T("둘씩") : Loc.T("하나씩");
                case "d_fact": return "+" + l + Loc.T("대");
                case "b_n": return Loc.T("공격마다 +") + (0.2f * l).ToString("0.#") + "%";
                case "c_find": return Loc.T("판마다 ") + l + Loc.T("번");
                case "s_speed": return Loc.T("공격마다 ") + (1.2f + 0.25f * l).ToString("0.##") + "%";
                case "b_pr": return Loc.T("반경 ") + (260 + 30 * l);
                case "b_cap": return (40 + 15 * l) + Loc.T("개");
                case "b_pf": return "×" + (1 + 0.25f * l).ToString("0.00");
                case "b_br": return "+" + (15 * l) + "%";
                case "b_chain": return (25 + 7 * l) + "%";
                case "b_pack": return Loc.T("개당 +") + (2 + 1.2f * l).ToString("0.0") + "%";
                case "o_wide": return Loc.T("맵 크기 ×") + (sim.BoAt(SweepSim.WidenAt(l)) / sim.BoAt(SweepSim.WideStart)).ToString("0.00");   // 🗺 새 게임 맵 대비 바깥 반지름
                case "e_val": return "×" + Mathf.Pow(1.25f, l).ToString("0.00");
                case "e_vault": return "+" + (50 * l) + "%";
                case "e_att": return "+" + (40 * l) + "%";
                case "e_quest": return "+" + (25 + 10 * l) + "%";
                case "e_tip": return (25 + 10 * l) + "%";
                case "e_save": return Loc.T("이자 ") + (2 * l) + "%";
                case "e_used": return "-" + (10 * l) + "%";
            }
            return l.ToString();
        }

        // 파산 뒤 화면은 격납고 (SweepHudHangar.cs · 09-26) — 경력 6칸은 영구 강화로 바꿨다

    }
}
