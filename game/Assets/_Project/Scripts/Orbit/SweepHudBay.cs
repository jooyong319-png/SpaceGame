using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🌳 정비고 트리 — 칸 그래프 · 아이콘 · 설명 · 칸 수치 (09-28 나눔)
    public partial class SweepHud
    {
        // ───────────────────────────────── 정비고 — 네 칸 · 칸마다 카드 (설명 창 없이 카드에 다)

        // ───────────────────────────────── 정비소 — 가운데 한 칸에서 격자로 뻗는 트리 (사장님이 보여 주신 Bills Must Be Paid 트리)
        // 🔴 칸 = 한 번 사기. 레벨이 여럿인 능력은 칸 여러 개가 한 줄로 이어진다 (Ⅰ Ⅱ Ⅲ …)
        // 산 칸 = 밝게 · 다음 칸 = 보인다(살 수 있으면 빛난다) · 그 너머 = 어두운 실루엣 · 더 먼 곳 = 안 보인다
        // 화면은 보이는 칸에 맞춰 저절로 당겨지고 물러난다. 끌어서 옮길 수도 있다.

        class GTile { public int stat, j, lpar = -1; public List<int> xpar = new List<int>(); public Vector2Int cell; public Vector2Int inDir; }
        static List<GTile> gtiles;
        public int TestTip = -1;                                               // 에디터 시험용 — 마우스 없이 칸 설명 띄우기
        public int TileOfNode(string id) { if (gtiles == null) return -1; int ni = SweepSim.NodeAt(id); return gtiles.FindIndex(t => t.stat == ni && t.j == 1); }   // 에디터 시험용 — 칸 id → TestTip 번호
        // ✨ 09-29 사장님 「스킬 찍을 때 이펙트 + 애니」 — 칸 튕김 · 흰빛 · 다음 칸으로 흐르는 빛 · 쓴 돈이 떠오른다 (화려하되 정돈)
        readonly Dictionary<int, float> tileBuyT = new Dictionary<int, float>();   // 칸(타일) 번호 → 산 시각
        readonly List<(int from, int to, float t0)> buyFlows = new List<(int, int, float)>();
        readonly List<(int k, string txt, float t0)> buyCoins = new List<(int, string, float)>();
        const float FlowLen = 0.45f, PingLen = 0.4f;
        public void TestPanZero() { pan = Vector2.zero; }   // 에디터 시험용 — 보이는 칸 전체 가운데로
        public void TestBuyFx(int k) { if (gtiles != null && k >= 0 && k < gtiles.Count) BuyAnim(k, "-1.2K"); }   // 에디터 시험용
        void BuyAnim(int k, string spent)
        {
            float now = Time.unscaledTime; tileBuyT[k] = now;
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
        public int TileOf(string id) { if (gtiles == null) return -1; int n = SweepSim.NodeAt(id); for (int k = 0; k < gtiles.Count; k++) if (gtiles[k].stat == n) return k; return -1; }   // 에디터 시험용 — 노드 이름으로 칸 번호
        string lastBuyBranch = "";
        int bayLastFrame = -9, bayCntFrame = -1, bayCanN, bayCapN;   // 정비고를 막 열었는지 (앞 프레임에 안 그렸으면)
        Vector2 camC; float camZ = 1f, userZ = 1f; Vector2 pan; bool dragging, dragMoved; int dragBtn; Vector2 dragFrom, dragStart;


        static readonly Dictionary<long, List<Vector2>> wireCache = new Dictionary<long, List<Vector2>>();
        static void BuildGraph()
        {
            gtiles = new List<GTile>(); wireCache.Clear();
            var N = SweepSim.Nodes;
            var first = new Dictionary<string, int>();
            gtiles.Add(new GTile { stat = -1, j = 1, cell = Vector2Int.zero });          // 가운데 — 청소선
            first["R"] = 0;
            for (int i = 0; i < N.Length; i++)
            {
                if (SweepSim.Retired(i)) continue;                             // 없앤 칸 (의뢰) — 트리에 안 그린다
                if (N[i].id == "r_spare" && !graphSpare) continue;              // ◇ 예비 포신 — 첫 회사엔 아예 없다
                { var fo = SweepSim.FormOf(N[i].id); if (fo != null && fo != SweepSim.FormNode[graphForm]) continue; }   // 🔫 11-08 고른 형태의 전용 칸만
                if (N[i].id == "t_main") continue;                              // 🔫 11-13 C안 — 주포 강화는 늘 열림 · 칸은 무기고에 합침 (주포 · 보조 무기 칸이 함께 보임)
                var pl = SweepSim.Layout[N[i].id];
                for (int j = 1; j <= SweepSim.Tiles(i); j++)
                {
                    if (j == 1) first[N[i].id] = gtiles.Count;
                    gtiles.Add(new GTile { stat = i, j = j, cell = new Vector2Int(pl.x + pl.dx * (j - 1), pl.y + pl.dy * (j - 1)) });
                }
            }
            if (first.ContainsKey("w_hub")) first["t_main"] = first["w_hub"];
            for (int k = 1; k < gtiles.Count; k++)
            {
                var t = gtiles[k]; var n = N[t.stat];
                if (t.j > 1) { t.lpar = k - 1; continue; }
                var pl = SweepSim.Layout[n.id];
                t.lpar = pl.par == "R" || !first.ContainsKey(pl.par) ? 0 : first[pl.par] + pl.tile - 1;   // 안 그리는 칸에 매달린 건 칩에
                foreach (var p in n.par) if (p != pl.par && first.TryGetValue(p, out int fp)) t.xpar.Add(fp);
            }
            busHub = -1;   // ♻ 11-04 회로 배치 — 모든 선이 직각이라 무기고 배선을 따로 두지 않는다
            cellSet.Clear(); foreach (var g in gtiles) cellSet.Add(g.cell);
        }

        // 🔫 10-10 무기고 갈림길 — 무기고에서 뻗는 무기 줄은 곧은 선 대신 배선(아래 · 오른쪽 · 세로 줄기 · 가지)으로 (곧은 선 여덟 개가 다른 칸을 가로질렀다)
        static readonly HashSet<Vector2Int> cellSet = new HashSet<Vector2Int>();
        // ⚡ 11-04 회로 선 — 같은 줄이면 곧게 · 아니면 세로 먼저 꺾고, 그 길에 칸이 있으면 가로 먼저 (배치 도구 pcb2.py 와 같은 규칙) · 가운데 칩에서는 옆 기둥(x ±1)을 타고 나간다
        static readonly List<Vector2> wireBuf = new List<Vector2>();
        static List<Vector2> WirePath(Vector2Int a, Vector2Int b, bool fromRoot)
        {
            wireBuf.Clear(); wireBuf.Add(a);
            if (fromRoot && b.x == 0) { wireBuf.Add(b); return wireBuf; }   // 11-06 가운데 세로축은 칩에서 곧장
            if (fromRoot) { int sx = b.x >= 0 ? 1 : -1; if (b.y != 0) { wireBuf.Add(new Vector2(sx, 0)); wireBuf.Add(new Vector2(sx, b.y)); } wireBuf.Add(b); return wireBuf; }
            if (a.x == b.x || a.y == b.y) { wireBuf.Add(b); return wireBuf; }
            bool vBlocked = false; int sy = b.y > a.y ? 1 : -1, sxx = b.x > a.x ? 1 : -1;
            for (int y = a.y + sy; y != b.y + sy && !vBlocked; y += sy) if (cellSet.Contains(new Vector2Int(a.x, y))) vBlocked = true;
            for (int x = a.x + sxx; x != b.x && !vBlocked; x += sxx) if (cellSet.Contains(new Vector2Int(x, b.y))) vBlocked = true;
            if (vBlocked)
            {   // 11-15 밤 붙여 놓은 칸 — 가로 먼저도 막히면 곧은 선 (L자 선이 남의 칸 위로 지나가지 않게 · 배치 도구 treelayout.py 와 같은 규칙)
                bool hBlocked = false;
                for (int x = a.x + sxx; x != b.x + sxx && !hBlocked; x += sxx) if (cellSet.Contains(new Vector2Int(x, a.y))) hBlocked = true;
                for (int y = a.y + sy; y != b.y && !hBlocked; y += sy) if (cellSet.Contains(new Vector2Int(b.x, y))) hBlocked = true;
                if (hBlocked) { wireBuf.Add(b); return wireBuf; }
            }
            wireBuf.Add(vBlocked ? new Vector2(b.x, a.y) : new Vector2(a.x, b.y)); wireBuf.Add(b); return wireBuf;
        }
        static int busHub = -1; readonly List<(int k, int s)> busKids = new List<(int, int)>();
        bool OnBus(int k, int pk) { if (pk != busHub || busHub < 0) return false; var h = gtiles[busHub].cell; var c = gtiles[k].cell; return c.x > h.x + 1 && c.y < h.y; }
        Vector2[] BusPath(int k) { var h = gtiles[busHub].cell; var c = gtiles[k].cell; return new Vector2[] { h, new Vector2(h.x, h.y - 1), new Vector2(h.x + 2, h.y - 1), new Vector2(h.x + 2, c.y), c }; }

        int[] gmemo; int treeHover = -1;
        /// <summary>이 칸을 막고 있는 앞 칸 (아직 안 산 부모 칸) — 없으면 -1</summary>
        public static string ExportTiles() { if (gtiles == null) return ""; var sb = new System.Text.StringBuilder(); foreach (var t in gtiles) sb.Append(t.cell.x + " " + t.cell.y + " " + (t.lpar >= 0 ? gtiles[t.lpar].cell.x + " " + gtiles[t.lpar].cell.y : "_ _") + " " + (t.stat < 0 ? "root" : SweepSim.Nodes[t.stat].id) + " " + (t.stat < 0 ? "ffcf6b" : ColorUtility.ToHtmlStringRGB(VisCol(SweepSim.Nodes[t.stat].id))) + ";"); return sb.ToString(); }   // 에디터 시험용 — 시안에 쓸 칸 배치
        public void TestHoverNode(string id) { if (gtiles == null) BuildGraph(); testHoverK = -1; for (int k = 0; k < gtiles.Count; k++) if (gtiles[k].stat >= 0 && SweepSim.Nodes[gtiles[k].stat].id == id) { testHoverK = k; testFocusK = k; break; } }   // 에디터 시험용 — 칸 이름으로 말풍선
        public string TestTileStates(string id) { if (gtiles == null) BuildGraph(); if (gmemo == null || gmemo.Length != gtiles.Count) gmemo = new int[gtiles.Count]; System.Array.Fill(gmemo, -1); string o = ""; for (int k = 0; k < gtiles.Count; k++) if (gtiles[k].stat >= 0 && SweepSim.Nodes[gtiles[k].stat].id == id) o += "j" + gtiles[k].j + "=" + GTileState(k) + "(lp" + gtiles[k].lpar + ") "; return o; }   // 에디터 시험용
        public int testFocusK = -1, testHoverK = -1; public float testFocusDx, testZoom = -1;   // 에디터 시험용 — 이 칸을 가로 자리 dx(−0.5~0.5)로 · 이 칸에 마우스
        public int[] TestLockedWithBlocker() { if (gtiles == null) return null; for (int k = 0; k < gtiles.Count; k++) { int s = GTileState(k); if (gtiles[k].stat < 0 || s == 3 || !(s == 1 || sim.State(gtiles[k].stat) == NodeSt.Hidden)) continue; int b = BlockTile(k); if (b >= 0 && GTileState(b) != 0) return new[] { k, b }; } return null; }   // 에디터 시험용 — 「먼저 이 칸」이 뜨는 {잠긴 칸, 막는 칸}
        int BlockTile(int k)
        {
            var t = gtiles[k];
            if (t.lpar >= 0 && GTileState(t.lpar) != 3) return t.lpar;
            foreach (var x in t.xpar) if (GTileState(x) != 3) return x;
            return -1;
        }
        string TileName(int k) { var t = gtiles[k]; if (t.stat < 0) return Loc.T("청소선"); return sim.NodeName(t.stat) + (SweepSim.Tiles(t.stat) > 1 ? " " + Roman[t.j] : ""); }
        string PlainName(int k) { string s = TileName(k); int i = 0; while (i < s.Length && !char.IsLetter(s[i])) i++; return s.Substring(i); }   // 11-01 이름표에는 ◆ · 🚀 같은 머리 표시를 뺀다
        int GTileState(int k)   // 0 안 보임 · 1 실루엣 · 2 다음 칸 · 3 산 것 (한 번 그릴 때 한 번만 계산 — 부모를 거슬러 가는 재귀가 겹치면 기하급수로 느려진다)
        {
            if (gmemo[k] >= 0) return gmemo[k];
            return gmemo[k] = GTileCalc(k);
        }
        int GTileCalc(int k)
        {
            var t = gtiles[k];
            if (t.stat < 0) return 3;                                   // 청소선 — 늘 있다
            if (sim.S.lv[t.stat] >= SweepSim.TileLv(t.stat, t.j)) return 3;
            {   // 🪐 11-06 사장님 「행성마다 점점 확장」 — 안 열린 행성 칸은 없는 셈 · 막 열린 행성 칸은 칩에서 바깥으로 차례로
                int tz = SweepSim.TileZone(t.stat, t.j), zv = plZone < 0 ? sim.ZoneOpen : plZone;
                if (SweepSim.EndlessNode(t.stat) ? !sim.M.endless : tz > zv) return 0;
                if (tz == zv && Time.unscaledTime - revealAt < RevealLen && ((Vector2)t.cell).magnitude > (Time.unscaledTime - revealAt) * RevealSpd) return 0;
            }
            if (sim.TileStageLocked(t.stat,t.j)) return 1;
            bool parOwned = t.lpar < 0 || GTileState(t.lpar) == 3;
            foreach (var x in t.xpar) if (GTileState(x) != 3) parOwned = false;
            if (parOwned) return 2;
            if (t.lpar >= 0 && GTileState(t.lpar) == 2) return 1;
            return 0;
        }

        static readonly string[] PlanetHint = { "", Loc.T("달 · 느린 궤도 · 금고 위성이 많아 노려 볼 만함"), Loc.T("화성 · 판 중간에 모래 폭풍 · 큰 잔해 많음"), Loc.T("목성 · 잔해를 안쪽으로 모으는 중력 · 블랙홀은 안쪽 가장자리에"), Loc.T("토성 · 고리가 두 겹 · 가운데 틈은 비어 있음") , Loc.T("소행성대 · 단단한 암석과 광석 많음"), Loc.T("천왕성 · 옆으로 누운 궤도 · 얼음 결정"), Loc.T("해왕성 · 초속 폭풍이 잔해를 흩뜨림"), Loc.T("카이퍼 벨트 · 태양계 끝 · 고대 탐사선과 혜성"), Loc.T("오르트 구름 · 단단한 얼음 혜성 떼 · 혜성 머리를 맞히면 코어"), Loc.T("태양권 계면 · 태양풍이 불면 잔해가 한쪽으로 쏠림 · 폭풍 땐 값 ×1.5"), Loc.T("성간 공간 · 드문드문하지만 하나하나가 비쌈 · 결정 하나를 깨면 같은 결정 전부"), Loc.T("케레스 · 보급 기지 · 얼음 연료 탱크를 부수면 연료 충전"), Loc.T("유로파 · 단단한 얼음 금고 · 깨면 언 금고가 쏟아짐"), Loc.T("타이탄 · 메탄 폭풍 · 탱크 무리를 쏘면 큰 폭발") };   // 11-14 행성 id 12 · 13 · 14
        static Texture2D iconTex;
        void DrawIcon(Rect r, string id)
        {
            if (iconTex == null) iconTex = Resources.Load<Texture2D>("tree_icons");
            int idx = System.Array.IndexOf(SweepSim.IconOrder, SweepSim.IconAlias.TryGetValue(id, out var al) ? al : id);   // ✦ 새 칸은 비슷한 아이콘을 빌린다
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
                default: return SweepGame.Green;
            }
        }

        static readonly string[] Roman = { "", "Ⅰ", "Ⅱ", "Ⅲ", "Ⅳ", "Ⅴ" };

        // ───────────────────────── 📐 정비 도면 (10-01 사장님 「싸 보인다 · 지저분」 → 시안 A 승인 · https://claude.ai/artifact/WV1DvQ4hB4ciFTTHXBCwTf)
        // 청사진 모눈 · 칸은 얇은 상자 + 살 수 있으면 숨 쉬는 꺾쇠 · 안 산 선 점선 / 산 선 금색 · 잠김은 도트 자물쇠 · 설명은 오른쪽 고정 판
        // 누르면 꾹 눌렸다 튀고 「승인」 도장 · 다음 칸으로 금색 선이 그려진다
        static readonly Color BpBg = new Color(0.039f, 0.086f, 0.149f), BpMinor = new Color(0.055f, 0.133f, 0.22f), BpMajor = new Color(0.07f, 0.188f, 0.322f),
            BpBox = new Color(0.043f, 0.102f, 0.173f), BpEdge = new Color(0.114f, 0.227f, 0.361f), BpTile = new Color(0.169f, 0.29f, 0.431f), BpWire = new Color(0.169f, 0.329f, 0.502f), BpStrip = new Color(0.031f, 0.071f, 0.122f);
        const float PanelW = 280; float bayTop = 84, tipEndY;
        int plZone = -1; bool plSnap; Vector2 plLo, plHi; float revealAt = -99; const float RevealLen = 1.2f, RevealSpd = 26f;
        int panelK = -1, pendingBuy = -1; float panelHoverAt;
        // 🔀 11-07 사장님 「주포 특화 선택할 때 예 · 아니요 모달로 물어보자」 — 갈림을 정하는 칸(★ 주포 특화 · 종합 쪽 첫 전투 칸)은 사기 전에 묻는다
        int branchAsk = -1; bool branchOk; GUIStyle stBranchD; int builtForm = -1; static int graphForm; static bool graphSpare;   // 🔫 BuildGraph 가 그릴 형태 (static)
        const float FamW = 150, FamMiniH = 26 + 6 * 27 + 8;
        public void TestFocusNode(string id) { if (gtiles == null) return; for (int k = 0; k < gtiles.Count; k++) if (gtiles[k].stat >= 0 && SweepSim.Nodes[gtiles[k].stat].id == id) { testFocusK = k; testFocusDx = 0; return; } }   // 에디터 시험용
        public void TestBranchAsk(string id) { if (gtiles == null) BuildGraph(); for (int k = 0; k < gtiles.Count; k++) if (gtiles[k].stat >= 0 && SweepSim.Nodes[gtiles[k].stat].id == id) { branchAsk = k; return; } }   // 에디터 시험용
        /// <summary>🎯 11-09 시험 사격이 끝나 정비고로 — 같은 형태의 확인 창을 다시 (GPT)</summary>
        public void TrialBack(string formId)
        {
            launchT = 0; banner = null; bannerT = 0; flow = 3; bayOpen = true; postRun = false; gtiles = null;
            BuildGraph(); TestBranchAsk(formId);
        }
        string TrialName() { var f = sim.FormShip; return f >= 2 ? SweepSim.Nodes[SweepSim.NodeAt(SweepSim.FormNode[f])].name.Replace(Loc.T("◇ 주포 형태 · "), "") : ""; }
        /// <summary>◇ 11-09 예비 포신 — 형태 다섯 중 하나 (그림 · 이름) · 고르면 바로 구매</summary>
        void SparePick()
        {
            var ev = Event.current;
            GUI.color = new Color(0, 0, 0, 0.65f); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white);
            var w = new Rect(vw / 2 - 390, RefH / 2 - 165, 780, 330);
            GUI.color = new Color(0.05f, 0.06f, 0.08f, 0.98f); GUI.DrawTexture(w, white); Frame(w, new Color(1f, 0.81f, 0.42f), 2); GUI.color = Color.white;
            Lbl(new Rect(w.x, w.y + 18, w.width, 30), Loc.T("<size=20><b><color=#ffdf95>예비 포신 형태</color></b></size>"), center);
            Lbl(new Rect(w.x, w.y + 50, w.width, 20), Loc.T("<size=12><color=#8a97ad>주 무기 네 발마다 한 발 · 위력 20% · 이 회사 동안</color></size>"), center);
            float cw = 140, gap = 12, x0 = w.center.x - (cw * 5 + gap * 4) / 2, y0 = w.y + 84;
            for (int k = 2; k <= 6; k++)
            {
                var c = new Rect(x0 + (k - 2) * (cw + gap), y0, cw, 152); bool hov = c.Contains(ev.mousePosition);
                GUI.color = hov ? new Color(0.06f, 0.14f, 0.235f) : BpBox; GUI.DrawTexture(c, white); Frame(c, hov ? SweepGame.Amber : BpEdge, 1); GUI.color = Color.white;
                var tx = WPrev(SweepSim.FormNode[k]); if (tx != null) { var pv = new Rect(c.x + 6, c.y + 8, c.width - 12, Mathf.Round((c.width - 12) / 1.6f)); PrevSheet(pv, tx); Frame(pv, BpEdge, 1); }   // 🎬 칸 설명 판과 같은 18장 시트
                Lbl(new Rect(c.x + 4, c.yMax - 30, c.width - 8, 24), Fit("<color=#ffdf95>" + SweepSim.SpareName(k) + "</color>", 13, c.width - 8, center, 9), center);
                if (Bt(c, GUIContent.none, GUIStyle.none)) { sim.S.spare = k; pendingBuy = branchAsk; branchOk = true; branchAsk = -1; OrbitSfx.Play("tick", 0.7f); return; }
            }
            var al = btn.alignment; btn.alignment = TextAnchor.MiddleCenter;
            bool no = Bt(new Rect(w.center.x - 100, w.yMax - 58, 200, 40), Loc.T("<size=15>아니요</size>"), btn);
            btn.alignment = al;
            if (no || ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape) { branchAsk = -1; OrbitSfx.Play("tick", 0.6f); }
        }
        bool BranchAskNeeded(int i)
        {
            var id = SweepSim.Nodes[i].id;
            if (SweepSim.IsForm(id)) return !sim.FormChosen;                     // 🔫 11-08 주포 형태도 한 번 고르면 끝
            return id == "r_spare";                                              // ◇ 예비 포신 — 형태부터 고른다
        }
        void BranchAskDraw()
        {
            if (branchAsk < 0 || gtiles == null || branchAsk >= gtiles.Count) { branchAsk = -1; return; }
            var bn = SweepSim.Nodes[gtiles[branchAsk].stat]; bool form = SweepSim.IsForm(bn.id);
            if (bn.id == "r_spare") { SparePick(); return; }
            var ev = Event.current;
            GUI.color = new Color(0, 0, 0, 0.65f); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white);
            var w = form ? new Rect(vw / 2 - 250, RefH / 2 - 150, 500, 290) : new Rect(vw / 2 - 250, RefH / 2 - 120, 500, 230);   // 🎯 형태는 시험 사격 줄만큼 길게
            GUI.color = new Color(0.05f, 0.06f, 0.08f, 0.98f); GUI.DrawTexture(w, white); Frame(w, new Color(1f, 0.81f, 0.42f), 2); GUI.color = Color.white;
            if (form)
            {   // 🔫 주포 형태 — 이름 · 옛 배 설명 · 다른 다섯 잠김
                Lbl(new Rect(w.x, w.y + 20, w.width, 30), "<size=20><b><color=#ffdf95>" + bn.name.Replace(Loc.T("◇ 주포 형태 · "), "") + Loc.T(" 주포로 갈까요?") + "</color></b></size>", center);
                var dw = Re(ref stBranchD, center); dw.wordWrap = true; dw.fontSize = 13;
                Lbl(new Rect(w.x + 30, w.y + 58, w.width - 60, 66), "<color=#c8d0dc>" + bn.desc + "</color>", dw);
                Lbl(new Rect(w.x + 30, w.y + 126, w.width - 60, 22), Loc.T("<size=12><color=#ff9b8f>다른 형태 다섯은 잠김 · 한 번 고르면 되돌릴 수 없음</color></size>"), center);
                var al0 = btn.alignment; btn.alignment = TextAnchor.MiddleCenter;   // 🎯 11-09 주포 시험 사격 — 고르기 전에 15초
                if (Bt(new Rect(w.x + 30, w.y + 160, w.width - 60, 38), Loc.T("<size=15><color=#ffdf95>시험 사격 · 15초</color></size>"), btn)) { string fid = bn.id; branchAsk = -1; OrbitSfx.Play("tick", 0.6f); game.TrialStart(fid); btn.alignment = al0; return; }
                btn.alignment = al0;
                Lbl(new Rect(w.x + 30, w.y + 200, w.width - 60, 20), Loc.T("<size=11><color=#8a93a3>구매 아님 · 벌이 · 기록 안 남음</color></size>"), center);
            }
            var al = btn.alignment; btn.alignment = TextAnchor.MiddleCenter;
            bool yes = Bt(new Rect(w.x + 30, w.yMax - 62, 205, 40), Loc.T("<size=15><b><color=#ffdf95>예</color></b></size>"), btn);
            bool no = Bt(new Rect(w.xMax - 235, w.yMax - 62, 205, 40), Loc.T("<size=15>아니요</size>"), btn);
            btn.alignment = al;
            if (ev.type == EventType.KeyDown && (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter)) { yes = true; ev.Use(); }
            if (yes) { pendingBuy = branchAsk; branchOk = true; branchAsk = -1; }
            else if (no) { branchAsk = -1; OrbitSfx.Play("tick", 0.6f); }
        }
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
        void Brackets(Rect r, Color c, float len, float th)   // 모서리 꺾쇠 넷
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, len, th), white); GUI.DrawTexture(new Rect(r.x, r.y, th, len), white);
            GUI.DrawTexture(new Rect(r.xMax - len, r.y, len, th), white); GUI.DrawTexture(new Rect(r.xMax - th, r.y, th, len), white);
            GUI.DrawTexture(new Rect(r.x, r.yMax - th, len, th), white); GUI.DrawTexture(new Rect(r.x, r.yMax - len, th, len), white);
            GUI.DrawTexture(new Rect(r.xMax - len, r.yMax - th, len, th), white); GUI.DrawTexture(new Rect(r.xMax - th, r.yMax - len, th, len), white);
            GUI.color = Color.white;
        }
        const float XStubLong = 6f, XStubLen = 1.1f;
        /// <summary>둘째 선이 길면(칸 6 넘게) 자식 칸 끝에서 부모 쪽으로 1.1칸만 — sa = 꼬리 끝(점) · sb = 자식 칸</summary>
        static bool XStub(List<Vector2> wp, out Vector2 sa, out Vector2 sb)
        {
            sa = sb = Vector2.zero; if (wp.Count < 2) return false;
            float tot = 0; for (int i = 1; i < wp.Count; i++) tot += Vector2.Distance(wp[i - 1], wp[i]);
            if (tot <= XStubLong) return false;
            sb = wp[wp.Count - 1]; var prev = wp[wp.Count - 2]; float d = Vector2.Distance(prev, sb);
            sa = Vector2.Lerp(sb, prev, Mathf.Min(1f, XStubLen / Mathf.Max(0.01f, d)));
            return true;
        }
        static readonly Dictionary<long, int[]> pressCache = new Dictionary<long, int[]>();
        /// <summary>j번째 칸을 채우는 데 사는 횟수 (n) · 그중 산 횟수 (done) — 단계 칸(한 번에 1단계)과 마지막 칸의 뒤 단계는 여러 번</summary>
        static int TilePress(int i, int j, int lv, out int done)
        {
            long key = ((long)i << 8) | (uint)j;
            if (!pressCache.TryGetValue(key, out var steps))
            {
                var ls = new List<int>(); int a = j == 1 ? 0 : SweepSim.TileLv(i, j - 1), b = SweepSim.TileLv(i, j);
                for (int l = a; l < b && ls.Count < 999;) { int nx = SweepSim.PurchaseLevelAt(i, l); if (nx <= l) break; ls.Add(nx); l = nx; }
                pressCache[key] = steps = ls.ToArray();
            }
            done = 0; foreach (var s in steps) if (lv >= s) done++;
            return steps.Length;
        }
        void StepMark(Rect r, int done, int n, float zz)   // 여러 번 사는 칸 — 칸 아래쪽 안에 눈금(산 만큼 호박색) · 크게 보면 오른쪽 위에 「산 횟수/전체」
        {
            float u = Mathf.Max(3f, Mathf.Round(3.5f * zz)), pad = Mathf.Max(4f, 6 * zz), w = r.width - pad * 2, y = r.yMax - pad - u;   // GPT 「테두리에 묻힘」 — 아래 테두리에서 띄움 · 11-15 밤 3px 이상
            GUI.color = new Color(0.02f, 0.04f, 0.07f, 0.9f); GUI.DrawTexture(new Rect(r.x + pad - 1, y - 1, w + 2, u + 2), white);   // 어두운 바탕 띠 — 아이콘 · 칸 색 위에서도 또렷하게
            if (n <= 12) { float g = u, sw = (w - g * (n - 1)) / n; for (int q = 0; q < n; q++) { GUI.color = q < done ? SweepGame.Amber : new Color(0.52f, 0.64f, 0.8f); GUI.DrawTexture(new Rect(r.x + pad + q * (sw + g), y, Mathf.Max(1f, sw), u), white); } }
            else { GUI.color = new Color(0.52f, 0.64f, 0.8f); GUI.DrawTexture(new Rect(r.x + pad, y, w, u), white); GUI.color = SweepGame.Amber; GUI.DrawTexture(new Rect(r.x + pad, y, w * done / n, u), white); }
            if (r.width >= 30f)   // 확대했을 때만 글자 · 기본 보기에선 눈금만 (글자가 아이콘을 가렸다)
            {
                string s = "<size=10>" + done + "/" + n + "</size>";
                var sz = center.CalcSize(new GUIContent(s)); var br = new Rect(r.xMax - sz.x * 0.7f, r.y - sz.y * 0.45f, sz.x + 4, sz.y);
                GUI.color = new Color(BpStrip.r, BpStrip.g, BpStrip.b, 0.92f); GUI.DrawTexture(br, white);
                GUI.color = done > 0 ? new Color(1f, 0.87f, 0.58f) : new Color(0.62f, 0.68f, 0.76f); Lbl(br, s, center);
            }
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
            w = w * 0.97f - 2;   // 10-20 KWrap 과 같은 여유
            if (kwrapSt == null) kwrapSt = new GUIStyle(label) { wordWrap = false, richText = false };
            kwrapSt.fontSize = size;
            var lines = new List<string>(); string line = "", plain = "";
            foreach (var word in DotGlue(s))
            {
                string wp = System.Text.RegularExpressions.Regex.Replace(word, "<[^>]+>", "");
                string tp = plain.Length == 0 ? wp : plain + " " + wp;
                if (plain.Length > 0 && kwrapSt.CalcSize(new GUIContent(tp)).x > w) { lines.Add(line); line = word; plain = wp; }
                else { line = line.Length == 0 ? word : line + " " + word; plain = tp; }
            }
            lines.Add(line);
            Widow(lines, l => kwrapSt.CalcSize(new GUIContent(System.Text.RegularExpressions.Regex.Replace(l, "<[^>]+>", ""))).x <= w);   // 10-18 짧은 낱말 홀로 남기 막기
            return string.Join("\n", lines);
        }


        // ⭐ 11-09 다음 핵심 (사장님 「GPT 제안 전부」 · GPT 컨펌) — 아직 안 산 ★ · ◆ 칸 하나와 그 조건. 계열 판 아래 카드 · 누르면 그 칸으로 · 트리의 그 칸에 주황 고리
        int nextKeyK = -1, nextKeyNode = -1, focusOnceK = -1; string nextKeyWhy; Rect nextKeyR;
        static readonly Color NextKeyCol = new Color(1f, 0.7f, 0.42f);
        void NextKeyPick()
        {
            nextKeyNode = -1; nextKeyK = -1; nextKeyWhy = null;
            int bestD = int.MaxValue, bestC = 2, bestP = 2; double bestCost = double.MaxValue;
            for (int i = 0; i < SweepSim.NodeCount; i++)
            {
                var n = SweepSim.Nodes[i];
                bool major = SweepSim.IsForm(n.id) || SweepSim.FormOf(n.id) != null || n.id == "m3_core" || SweepSim.IsWeaponNode(n.id) || n.id.StartsWith("w_") && (n.id.EndsWith("_a") || n.id.EndsWith("_x"));
                if (SweepSim.FormOf(n.id) != null && (!sim.FormChosen || SweepSim.FormOf(n.id) != SweepSim.FormNode[sim.Ship])) continue;
                if (!major && (n.name.Length == 0 || (n.name[0] != '★' && n.name[0] != '◆'))) continue;
                if (sim.S.lv[i] > 0 || SweepSim.Retired(i) || sim.TreeLocked(i)) continue;
                var ns = sim.State(i); if (ns == NodeSt.Max) continue;
                if (ns == NodeSt.Locked && SweepSim.IsWeaponNode(n.id) && sim.WeaponFull) continue;   // 무기 칸이 꽉 차 못 사는 것은 빼고
                if (SweepSim.EndlessNode(i) && !sim.M.endless) continue;
                int d = System.Math.Max(0, sim.NextZone(i) - sim.ZoneOpen), c = ns == NodeSt.Can ? 0 : 1; double cost = sim.TileCost(i);
                int priority = major ? 0 : 1;
                if (d < bestD || d == bestD && (priority < bestP || priority == bestP && (c < bestC || c == bestC && cost < bestCost))) { bestD = d; bestC = c; bestP = priority; bestCost = cost; nextKeyNode = i; }   // 가까운 구역 → 지금 살 수 있는 것 → 싼 것 (GPT)
            }
            if (nextKeyNode < 0) return;
            int ni = nextKeyNode, nt = sim.NextTile(ni);
            for (int k = 0; k < gtiles.Count; k++) if (gtiles[k].stat == ni && gtiles[k].j == nt) { nextKeyK = k; break; }
            var st = sim.State(ni); var nd = SweepSim.Nodes[ni];
            if (st == NodeSt.Can) nextKeyWhy = Loc.T("구매 가능 ") + "· " + KNum.Fmt(sim.TileCost(ni));
            else if (st == NodeSt.Poor) nextKeyWhy = SweepSim.KeyNodes.Contains(nd.id) && sim.S.keys < 1 ? Loc.T("코어 필요") : Loc.T("오르브 ") + KNum.Fmt(System.Math.Ceiling(sim.TileCost(ni) - sim.S.cash)) + Loc.T(" 부족");
            else if (st == NodeSt.Hidden)
            {
                int pi = -1; foreach (var p in nd.par) { int q = SweepSim.NodeAt(p); if (q >= 0 && sim.S.lv[q] <= 0) { pi = q; break; } }
                if (pi < 0) { var pl = SweepSim.Layout[nd.id]; if (pl.par != "R") pi = SweepSim.NodeAt(pl.par); }
                nextKeyWhy = pi >= 0 ? (Loc.En ? "\"" : "「") + sim.NodeName(pi) + (Loc.En ? "\" " : "」 ") + Loc.T("선행 구매 필요") : Loc.T("앞 칸 선행 구매 필요");
            }
            else if (SweepSim.Ring4(nd.id) && sim.Lv("p_jup") <= 0) nextKeyWhy = SweepSim.ZoneName[SweepSim.RankOf(SweepSim.OJupiter)] + Loc.T(" 도착 필요");
            else if (sim.ProgressionLocked(ni)) nextKeyWhy = sim.ProgressionHint(ni);
            else if (sim.CapLocked(ni)) nextKeyWhy = Loc.T("관문 파괴 필요");
            else nextKeyWhy = Loc.T("잠김");
        }
        void NextKeyCard(Rect famR)
        {
            nextKeyR = Rect.zero;
            if (nextKeyNode < 0) return;
            var r = new Rect(famR.x, famR.yMax + 6, famR.width, 62); nextKeyR = r;
            bool hov = r.Contains(Event.current.mousePosition);
            GUI.color = new Color(0f, 0f, 0f, 0.35f); GUI.DrawTexture(new Rect(r.x + 3, r.y + 4, r.width, r.height), white);
            GUI.color = new Color(0.043f, 0.07f, 0.125f, 0.9f); GUI.DrawTexture(r, white);
            Frame(r, new Color(NextKeyCol.r, NextKeyCol.g, NextKeyCol.b, hov ? 0.95f : 0.6f), 1); GUI.color = Color.white;
            Lbl(new Rect(r.x + 10, r.y + 4, r.width - 20, 18), "<size=11><color=#ffb36b>" + Loc.T("다음 핵심") + "</color></size>", label);
            Lbl(new Rect(r.x + 10, r.y + 20, r.width - 20, 20), Fit("<color=#ffdf95>" + sim.NodeName(nextKeyNode) + "</color>", 14, r.width - 20, label, 10), label);
            Lbl(new Rect(r.x + 10, r.y + 40, r.width - 20, 18), Fit("<color=#8a97ad>" + nextKeyWhy + "</color>", 11, r.width - 20, label, 8), label);
            if (nextKeyK >= 0 && Bt(r, GUIContent.none, GUIStyle.none)) { focusOnceK = nextKeyK; OrbitSfx.Play("tick", 0.5f); }
        }
        int[] baySt;
        void Bay()
        {
            int gkey = sim.FormShip * 4 + (sim.M.company >= 2 ? 100 : 0);
            if (gtiles != null && builtForm != gkey) gtiles = null;   // 🔫 길 · 형태를 고르거나 새 회사면 트리를 다시
            if (gtiles == null) { graphForm = sim.FormShip; graphSpare = sim.M.company >= 2; BuildGraph(); builtForm = gkey; }
            if (CardSkills) { if (gearOpen) GearWindow(); else SkillsWindow(); return; }   // 🃏 11-18 스킬 창 A안 (SweepHudSkills.cs) · 옛 트리는 CardSkills = false
            var S = sim.S;
            float right = ox + 948;                                          // 오른쪽 세로 탭(ox+964) · 모니터 테(8) 앞에서 멈춘다
            var pr = new Rect(right - PanelW, 84, PanelW, 460);
            var famR = new Rect(ox + 10, 92, FamW, FamMiniH); tutFam = famR;   // 🧬 11-08 사장님 시안 A — 계열 판은 트리 위에 떠 있는 작은 반투명 카드 (트리는 전체 폭)
            var area = new Rect(0, 84, right, 460); tutBayPanel = pr;   // 11-07 설명은 칸 옆 말풍선 — 트리가 오른쪽 끝까지
            GUI.color = BpBg; GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;
            void BayHead()
            {
            // 머리 — 궤도일보 · 청구서 · 열쇠 · 돈
            GUI.color = BpStrip; GUI.DrawTexture(new Rect(0, 0, vw, 46), white); GUI.color = BpEdge; GUI.DrawTexture(new Rect(0, 46, vw, 1), white); GUI.color = Color.white;
            big.fontSize = 22;   // 도트 글꼴 11의 배수 (정돈 5)
            // 11-04 사장님 「돈 · 열쇠는 오른쪽 위로」 — 오른쪽 판 끝에 맞춘다 · 폭은 지금 값 · 목표 값 중 넓은 쪽 (큰 값이 글자가 더 적을 수 있다: 8.8Qa < 8.79Qa)
            float headR = Mathf.Min(right, vw - 66), cashLw = 16f;
            float cashW = Mathf.Max(big.CalcSize(new GUIContent(KNum.Fmt(shown))).x, big.CalcSize(new GUIContent(KNum.Fmt(S.cash))).x), cashX = headR - cashW;
            OrbIco(cashX - cashLw - 8, 14);
            Lbl(new Rect(cashX, 6, cashW + 4, 32), "<color=#ffdf95>" + KNum.Fmt(shown) + "</color>", big);
            big.fontSize = 20;
            float headEnd = cashX - cashLw - 18;
            if (S.keys > 0 || sim.ShopOpen)
            {
                var kr = new Rect(headEnd - 70, 9, 70, 28); headEnd = kr.x - 8;
                GUI.color = new Color(0.08f, 0.07f, 0.15f); GUI.DrawTexture(kr, white); Frame(kr, new Color(KeyCol.r, KeyCol.g, KeyCol.b, 0.7f), 1); GUI.color = Color.white;
                CoreBox(kr, S.keys);
            }
            var cp = RoomPt(new Vector2(cashX + cashW / 2, 22)); CreditScreen = new Vector2(cp.x * scale, Screen.height - (cp.y + oy) * scale);
            if (S.bill < SweepSim.Bills.Length && !sim.M.cleanReady && S.overdue)   // 10-20 뺄 것 8 — 평소엔 조종실에서 · 납부일에만 여기도
            {
                string bl = Loc.T("청구서 · ") + SweepSim.Bills[S.bill].t + " <color=#ffdf95>" + KNum.Fmt(sim.BillAmount) + "</color>" + (S.overdue ? Loc.T("  <color=#ff8a7a>오늘 납부일</color>") : " · " + Loc.RunsLeft(S.billDue)) + (S.debt > 0 ? Loc.T("  <color=#ffb3a8>빚 ") + KNum.Fmt(S.debt) + "</color>" : "") + (S.cash >= sim.BillAmount ? Loc.T("  <color=#6fcf97>▶ 눌러서 갚기</color>") : "");
                bool loanPay = S.overdue && S.cash < sim.BillAmount && sim.BillAmount - S.cash <= sim.LoanCap;
                if (loanPay) bl += Loc.T("  <color=#6fcf97>▶ 대출 ") + KNum.Need(sim.BillAmount - S.cash) + Loc.T(" 받아 갚기</color>");
                float billX = ox + 150, billW = headEnd - billX; if (BpBtn(new Rect(billX, 8, billW, 30), Fit(bl, 13, billW - 8, center, 8), S.cash >= sim.BillAmount || loanPay)) { if (S.cash >= sim.BillAmount) sim.PayBill(); else if (loanPay) RequestLoan(sim.BillAmount - S.cash, true); }   // 10-10 큰 돈 · 마지막 청구서 · 납부일 · 빚이 다 붙으면 칸을 넘었다
            }
            int unreadN = sim.Unread;
            if (BpBtn(new Rect(ox + 12, 8, 130, 30), Loc.T("궤도일보") + (unreadN > 0 ? "  <color=#ff8a7a>● " + unreadN + "</color>" : ""))) { newsOpen = true; newsSel = -1; }
            } // Shared maintenance header is drawn after the tree.


            bool inArea = area.Contains(Event.current.mousePosition) && !famR.Contains(Event.current.mousePosition) && !nextKeyR.Contains(Event.current.mousePosition);   // 🧬 떠 있는 계열 카드 밑의 칸은 안 눌림
            int nT = gtiles.Count;
            if (baySt == null || baySt.Length != nT) baySt = new int[nT];
            NextKeyPick();
            int[] st = baySt;                                                // 칸 상태 — 아래 반복이 매번 모든 칸을 다시 채운다 (11-09 GUI 이벤트마다 새 배열 대신 재사용)
            Vector2 lo = new Vector2(1e9f, 1e9f), hi = new Vector2(-1e9f, -1e9f);
            for (int k = 0; k < nT; k++)
            {
                if (k == 0) { if (gmemo == null || gmemo.Length != nT) gmemo = new int[nT]; System.Array.Fill(gmemo, -1); }
                st[k] = GTileState(k);
                if (st[k] == 0) continue;
                lo = Vector2.Min(lo, gtiles[k].cell); hi = Vector2.Max(hi, gtiles[k].cell);
            }
            {   // 🪐 11-06 사장님 「공백이 너무 많아」 — 판은 지금 보이는 칸만큼 · 칸을 살 때마다 조금씩 넓어진다
                Vector2 tLo = Vector2.Min(lo, new Vector2(-1, -1)), tHi = Vector2.Max(hi, new Vector2(1, 1));
                if (plSnap) { plLo = tLo; plHi = tHi; plSnap = false; }
                float pk = 1 - Mathf.Exp(-UiDt * 2.5f); plLo = Vector2.Lerp(plLo, tLo, pk); plHi = Vector2.Lerp(plHi, tHi, pk);
            }
            // 화면 맞추기 — 보이는 칸이 다 들어오게 (끌면 옮겨진다)
            float cellPx = 56f;   // 11-15 밤 사장님 「스킬 간격이 너무 넓어」 — 칸 사이 20 → 12
            // 11-05 사장님 「가운데 CPU 가 항상 가운데로」 — 칸이 늘어도 칩 기준으로 맞춘다
            var size = new Vector2(Mathf.Max(Mathf.Abs(lo.x), Mathf.Abs(hi.x)) * 2 + 2, Mathf.Max(Mathf.Abs(lo.y), Mathf.Abs(hi.y)) * 2 + 2) * cellPx;
            float wantZ = Mathf.Clamp(Mathf.Min(area.width / size.x, area.height / size.y), 0.45f, 1.15f);
            var wantC = Vector2.zero;
            camZ = Mathf.Lerp(camZ, wantZ, 1 - Mathf.Exp(-UiDt * 4));
            camC = Vector2.Lerp(camC, wantC, 1 - Mathf.Exp(-UiDt * 4));
            if (bayLastFrame < 0)
            {   // 🔍 10-16 사장님 「너무 멀다 · 최근에 찍은 칸 쪽으로 266%」 — 정비소에 들어올 때마다 마지막으로 산 칸을 가운데에
                camZ = wantZ; camC = wantC;
                float span = Mathf.Max(Mathf.Max(Mathf.Abs(lo.x), Mathf.Abs(hi.x)), Mathf.Max(Mathf.Abs(lo.y), Mathf.Abs(hi.y))); userZ = Mathf.Clamp(2.3f * 6f / Mathf.Max(6f, span), 1f, 2.3f); pan = Vector2.zero;   // 11-07 사장님 「스킬 찍은 게 많아질수록 확대가 바뀌어야」 — 보이는 칸이 넓을수록 처음 확대를 줄임 (작을 땐 230% 그대로)   // 들어올 때마다 칩이 가운데 · 230% (끌면 옮겨진다)
            }
            bayLastFrame = Time.frameCount;
            var ev = Event.current;
            // 🔍 확대 (09-24 사장님 「PC 게임이니 확대」) — 휠 = 마우스 자리를 중심으로 0.6~3배 · 끌기(왼쪽/오른쪽) = 이동 · [+][−][맞춤]
            void ZoomAt(Vector2 at, float nz)
            {
                nz = Mathf.Clamp(nz, 0.6f, 3f);
                float z0 = camZ * userZ, z1 = camZ * nz;
                var wc = (at - area.center - pan) / (cellPx * z0);      // 마우스 아래 칸 좌표 (camC 기준)
                pan = at - area.center - wc * cellPx * z1; userZ = nz;
            }
            if (ev.type == EventType.ScrollWheel && inArea) { ZoomAt(ev.mousePosition, userZ * (ev.delta.y > 0 ? 1 / 1.15f : 1.15f)); ev.Use(); }
            if (ev.type == EventType.MouseDown && (ev.button == 1 || ev.button == 0) && inArea) { dragging = true; dragMoved = false; dragBtn = ev.button; dragFrom = dragStart = ev.mousePosition; }
            if (ev.type == EventType.MouseDrag && dragging)
            {
                if (!dragMoved && (ev.mousePosition - dragStart).sqrMagnitude > 36) dragMoved = true;   // 6px 넘게 움직여야 끌기 — 칸 누르기와 안 헷갈리게
                if (dragMoved) { pan += ev.mousePosition - dragFrom; dragFrom = ev.mousePosition; ev.Use(); }
            }
            if (ev.type == EventType.MouseUp && dragging && ev.button == dragBtn) { dragging = false; if (dragMoved) ev.Use(); }
            if (testZoom > 0) userZ = testZoom;   // 에디터 시험용
            if (focusOnceK >= 0 && focusOnceK < nT) { pan = -((Vector2)gtiles[focusOnceK].cell - camC) * cellPx * camZ * userZ; focusOnceK = -1; }   // ⭐ 다음 핵심 카드를 눌렀다 — 그 칸을 가운데로 한 번
            if (testFocusK >= 0 && testFocusK < nT) pan = -((Vector2)gtiles[testFocusK].cell - camC) * cellPx * camZ * userZ + new Vector2(area.width * testFocusDx, 0);   // 에디터 시험용
            float zz = camZ * userZ;
            Vector2 ToScr(Vector2Int c) => area.center + pan + ((Vector2)c - camC) * cellPx * zz;
            Vector2 ToScrF(Vector2 c) => area.center + pan + (c - camC) * cellPx * zz;
            float tile = 44f * zz;
            if (ev.type == EventType.Repaint) {   // ⏱ 11-07 사장님 「스킬 쪽 렉」 — 모눈 · 선은 그릴 때만 (마우스가 움직일 때마다 도는 다른 이벤트에선 건너뜀)
            // 📐 모눈 — 굵은 선이 칸 자리를 지난다 (트리와 같이 움직인다) · 가는 선은 다섯 칸
            {
                float maj = cellPx * zz, mn = maj / 5; var o = ToScr(Vector2Int.zero);
                for (int pass = mn >= 7 ? 0 : 1; pass < 2; pass++)
                {
                    float step = pass == 0 ? mn : maj; GUI.color = pass == 0 ? BpMinor : BpMajor;
                    for (float x = area.x + Mathf.Repeat(o.x - area.x, step); x < area.xMax; x += step) GUI.DrawTexture(new Rect(x, area.y, 1, area.height), white);
                    for (float y = area.y + Mathf.Repeat(o.y - area.y, step); y < area.yMax; y += step) GUI.DrawTexture(new Rect(area.x, y, area.width, 1), white);
                }
                GUI.color = new Color(0.01f, 0.03f, 0.06f, 0.85f); GUI.DrawTexture(area, texVignette); GUI.color = Color.white;
            }
            {   // 🪐 판 — 바깥은 어둡게 · 테두리 (막 넓어질 땐 호박색)
                Vector2 pa = ToScrF(plLo - Vector2.one * 1.2f), pb = ToScrF(plHi + Vector2.one * 1.2f);
                float l = Mathf.Clamp(pa.x, area.x, area.xMax), r0 = Mathf.Clamp(pb.x, area.x, area.xMax), t0 = Mathf.Clamp(pa.y, area.y, area.yMax), b0 = Mathf.Clamp(pb.y, area.y, area.yMax);
                GUI.color = new Color(0.008f, 0.016f, 0.03f, 0.82f);
                GUI.DrawTexture(Rect.MinMaxRect(area.x, area.y, area.xMax, t0), white); GUI.DrawTexture(Rect.MinMaxRect(area.x, b0, area.xMax, area.yMax), white);
                GUI.DrawTexture(Rect.MinMaxRect(area.x, t0, l, b0), white); GUI.DrawTexture(Rect.MinMaxRect(r0, t0, area.xMax, b0), white);
                float fl = Mathf.Clamp01(1 - (Time.unscaledTime - revealAt) / (RevealLen + 0.6f));
                var plF = Rect.MinMaxRect(pa.x, pa.y, pb.x, pb.y); if (plF.Overlaps(area)) Frame(plF, Color.Lerp(BpEdge * 1.5f, SweepGame.Amber, fl), 1.5f + fl * 1.5f);
                GUI.color = Color.white;
            }
            // 선 — 안 산 길은 점선 · 둘 다 산 것이면 금색
            for (int k = 0; k < nT; k++)
            {
                if (st[k] == 0) continue;
                var t = gtiles[k];
                int np = t.xpar.Count + (t.lpar >= 0 ? 1 : 0);
                for (int pi = 0; pi < np; pi++)
                {
                    int pk = pi < t.xpar.Count ? t.xpar[pi] : t.lpar;
                    if (st[pk] == 0) continue;
                    bool gold = st[k] == 3 && st[pk] == 3;
                    if (OnBus(k, pk)) { busKids.Add((k, gold ? 2 : st[k] == 1 || pk != t.lpar ? 0 : 1)); continue; }
                    var wkey = ((long)pk << 32) | (uint)k; if (!wireCache.TryGetValue(wkey, out var wp)) wireCache[wkey] = wp = new List<Vector2>(WirePath(gtiles[pk].cell, t.cell, pk == 0));   // 선 경로는 칸이 안 바뀌면 그대로 — 한 번만 계산   // 11-07 사장님 「왜 스킬끼리 안 이어져 있음」 — WirePath 는 공용 버퍼라 복사 안 하면 전부 마지막 선 하나가 됐다
                    if (pk != t.lpar && treeHover != k && treeHover != pk && XStub(wp, out var sa, out var sb))
                    {   // 11-15 밤 긴 둘째 선(다른 가지에서 오는 ✕ 선)은 평소엔 자식 칸 쪽 꼬리만 · 마우스를 올리면 전체
                        var p0 = ToScrF(sa); var p1 = ToScrF(sb); var col = gold ? SweepGame.Amber : new Color(BpWire.r, BpWire.g, BpWire.b, 0.55f);
                        DashLine(p0, p1, col, 1.2f * zz, 3 * zz); float ds = Mathf.Max(3f, 5 * zz); GUI.color = col; GUI.DrawTexture(new Rect(p0.x - ds / 2, p0.y - ds / 2, ds, ds), texDisc); GUI.color = Color.white;
                        continue;
                    }
                    for (int wi = 1; wi < wp.Count; wi++)
                    {
                        var a = ToScrF(wp[wi - 1]); var b = ToScrF(wp[wi]);
                        if (!gold && pk != t.lpar)
                        {   // ✕ 연결 칸의 둘째 선 — 안 샀으면 흐리게, 마우스를 올린 칸 것만 밝게 (09-26 정돈 15)
                            bool hl = treeHover == k || treeHover == pk;
                            DashLine(a, b, new Color(BpWire.r, BpWire.g, BpWire.b, hl ? 1f : 0.4f), (hl ? 2f : 1.2f) * zz, 3 * zz);
                            continue;
                        }
                        if (gold) Line(a, b, SweepGame.Amber, 2.5f * zz);
                        else DashLine(a, b, new Color(BpWire.r, BpWire.g, BpWire.b, st[k] == 1 ? 0.4f : 1f), 1.5f * zz, 4 * zz);
                    }
                    if (pk == t.lpar && st[k] != 1)
                        for (int wi = 1; wi < wp.Count - 1; wi++) { var c = ToScrF(wp[wi]); float ds = Mathf.Max(3f, 6 * zz); GUI.color = gold ? SweepGame.Amber : BpWire; GUI.DrawTexture(new Rect(c.x - ds / 2, c.y - ds / 2, ds, ds), white); GUI.color = Color.white; }   // ⚡ 11-04 GPT 「교차가 연결인지 헷갈림」 — 꺾이는(갈라지는) 자리에만 점 · 그냥 지나가는 교차엔 점이 없다
                }
            }
            if (busKids.Count > 0)
            {   // 줄기는 한 번만 — 겹쳐 그리면 흐린 점선이 진해진다
                var hb = gtiles[busHub].cell; float low = hb.y - 1, goldLow = hb.y; bool bright = false;
                foreach (var (bk, bs) in busKids) { low = Mathf.Min(low, gtiles[bk].cell.y); if (bs == 2) goldLow = Mathf.Min(goldLow, gtiles[bk].cell.y); if (bs >= 1) bright = true; }
                var bdc = new Color(BpWire.r, BpWire.g, BpWire.b, bright ? 1f : 0.4f);
                var p0 = ToScrF(hb); var p1 = ToScrF(new Vector2(hb.x, hb.y - 1)); var p2 = ToScrF(new Vector2(hb.x + 2, hb.y - 1)); var p3 = ToScrF(new Vector2(hb.x + 2, low));
                DashLine(p0, p1, bdc, 1.5f * zz, 4 * zz); DashLine(p1, p2, bdc, 1.5f * zz, 4 * zz); DashLine(p2, p3, bdc, 1.5f * zz, 4 * zz);
                foreach (var (bk, bs) in busKids)
                {
                    var bc = gtiles[bk].cell;
                    if (bs == 2) Line(ToScrF(new Vector2(hb.x + 2, bc.y)), ToScr(bc), SweepGame.Amber, 2.5f * zz);
                    else DashLine(ToScrF(new Vector2(hb.x + 2, bc.y)), ToScr(bc), new Color(BpWire.r, BpWire.g, BpWire.b, bs == 1 ? 1f : 0.4f), 1.5f * zz, 4 * zz);
                }
                if (goldLow < hb.y) { Line(p0, p1, SweepGame.Amber, 2.5f * zz); Line(p1, p2, SweepGame.Amber, 2.5f * zz); Line(p2, ToScrF(new Vector2(hb.x + 2, goldLow)), SweepGame.Amber, 2.5f * zz); }
                busKids.Clear();
            }
            // ✨ 산 칸 → 다음 칸으로 금색 선이 그려진다 (잉크) · 닿으면 잠깐 남았다 사라진다
            {
                float now = Time.unscaledTime;
                for (int i = buyFlows.Count - 1; i >= 0; i--)
                {
                    var f = buyFlows[i]; float e = now - f.t0;
                    if (e > FlowLen + PingLen) { buyFlows.RemoveAt(i); continue; }
                    if (e < 0 || f.from >= nT || f.to >= nT || st[f.to] == 0) continue;
                    var a = ToScr(gtiles[f.from].cell); var b = ToScr(gtiles[f.to].cell);
                    float u = Mathf.Clamp01(e / FlowLen); u = 1 - (1 - u) * (1 - u);
                    float al = e > FlowLen ? 1 - (e - FlowLen) / PingLen : 1;
                    if (OnBus(f.to, f.from))
                    {   // 배선을 따라 흐른다
                        var bp = BusPath(f.to); float tot = 0; for (int q = 1; q < bp.Length; q++) tot += Vector2.Distance(bp[q - 1], bp[q]);
                        float left = tot * u;
                        for (int q = 1; q < bp.Length && left > 0; q++)
                        {
                            float d = Vector2.Distance(bp[q - 1], bp[q]); if (d <= 0) continue;
                            Line(ToScrF(bp[q - 1]), ToScrF(Vector2.Lerp(bp[q - 1], bp[q], Mathf.Min(1, left / d))), new Color(1f, 0.76f, 0.31f, al), 2.5f * zz);
                            left -= d;
                        }
                        continue;
                    }
                    Line(a, Vector2.Lerp(a, b, u), new Color(1f, 0.76f, 0.31f, al), 2.5f * zz);
                }
                GUI.color = Color.white;
            }
            }
            // 칸
            int hover = -1; tutTileK = -1; tutNextK = -1; double tutNextC = double.MaxValue;
            bool shift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            bool showCost = zz >= 0.6f;
            var m0 = GUI.matrix;
            for (int k = 0; k < nT; k++)
            {
                if (st[k] == 0) continue;
                var t = gtiles[k];
                bool isRoot = t.stat < 0;
                var n = isRoot ? SweepSim.Nodes[0] : SweepSim.Nodes[t.stat];
                Color bcol = isRoot ? SweepGame.Amber : VisCol(n.id);
                bool next = st[k] == 2, owned = st[k] == 3, sil = st[k] == 1;
                var ns = isRoot ? NodeSt.Max : sim.State(t.stat);
                bool can = next && ns == NodeSt.Can;
                bool lockedTile = !owned && ns == NodeSt.Locked;
                bool circle = !isRoot && n.id.StartsWith("q_");
                bool diamond = !isRoot && !circle && n.max == 1;
                var pc = ToScr(t.cell);
                if (tileDenyT.TryGetValue(k, out var dt0)) { float de = Time.unscaledTime - dt0; if (de > 0.32f) tileDenyT.Remove(k); else if (!reduceMotion) pc.x += Mathf.Sin(de * 60) * 4 * (1 - de / 0.32f); }   // 🚫 안 되는 칸 — 도리도리
                float grow = isRoot ? 0 : nodePulse[t.stat] * 6 * zz;
                float sz = ((isRoot ? cellPx * zz * 2.3f : diamond ? tile * 0.8f : tile) + grow) * BuyScale(k);   // 🖥 11-04 가운데 = CPU 칩 (옆 기둥 x ±1 을 덮어 선이 칩 다리에서 나온다)   // 11-15 밤 마름모 0.92 → 0.8 (붙여 놓은 마름모 끝이 서로 닿았다)
                bool hubT = !isRoot && n.id == "w_hub";
                if (hubT) sz *= 1.15f;   // 11-15 밤 1.35 → 1.15 (옆 형태 칸을 덮었다)
                var r = new Rect(pc.x - sz / 2, pc.y - sz / 2, sz, sz);
                if (isRoot) { GUI.color = new Color(0.78f, 0.62f, 0.3f); float pw = Mathf.Max(2f, 5 * zz), pl = 9 * zz; for (int q = 0; q < 7; q++) { float o = r.x + sz * (q + 1) / 8f - pw / 2, o2 = r.y + sz * (q + 1) / 8f - pw / 2; GUI.DrawTexture(new Rect(o, r.y - pl, pw, pl), white); GUI.DrawTexture(new Rect(o, r.yMax, pw, pl), white); GUI.DrawTexture(new Rect(r.x - pl, o2, pl, pw), white); GUI.DrawTexture(new Rect(r.xMax, o2, pl, pw), white); } }   // 칩 다리 — 네 변에 일곱 개씩
                if (can && tutTileK < 0 && area.Contains(pc)) { tutTileK = k; tutTile = new Rect(r.x, r.y, r.width, r.height + (zz >= 1f ? 42 : 24)); }   // 🎓 튜토리얼 — 처음 보이는 살 수 있는 칸 · 11-08 아래 이름 · 값까지 구멍에 넣는다
                if (next && !lockedTile && !isRoot && area.Contains(pc) && sim.TileCost(t.stat) < tutNextC) { tutNextC = sim.TileCost(t.stat); tutNextK = k; tutNext = new Rect(r.x, r.y, r.width, r.height + 24); }   // 🎓 11-08 사장님 「정비소 튜토리얼 처음꺼 잘못됨」 — 살 칸이 없으면 빈 오른쪽 판(11-07 없어짐)을 가리켰다 → 다음에 살 가장 싼 칸
                if (diamond) GUI.matrix = m0 * Matrix4x4.TRS(new Vector3(pc.x, pc.y, 0), Quaternion.Euler(0, 0, 45), Vector3.one) * Matrix4x4.TRS(new Vector3(-pc.x, -pc.y, 0), Quaternion.identity, Vector3.one);
                GUI.color = owned ? Color.Lerp(BpBox, bcol, 0.3f) : sil ? BpBg : BpBox; GUI.DrawTexture(r, circle ? texDisc : white);
                float bfl = BuyFlash(k); if (bfl > 0) { GUI.color = new Color(1f, 0.85f, 0.5f, 0.55f * bfl); GUI.DrawTexture(r, circle ? texDisc : white); }   // ✨ 산 순간 금빛
                if (circle) { GUI.color = owned ? bcol : sil ? BpEdge : BpTile; GUI.DrawTexture(r, texRing); GUI.color = Color.white; }
                else if (sil) DashFrame(r, new Color(0.14f, 0.28f, 0.44f));
                else if (lockedTile) DashFrame(r, new Color(0.3f, 0.42f, 0.58f));
                else Frame(r, owned ? bcol : can ? SweepGame.Amber : BpTile, owned ? 1.5f : can ? 2f : 1f);   // 🧭 11-05 GPT 「살 수 있는 칸이 작은 꺾쇠뿐」 — 호박색 굵은 테
                if (isRoot) { var die = new Rect(r.x + sz * 0.22f, r.y + sz * 0.22f, sz * 0.56f, sz * 0.56f); Frame(die, new Color(bcol.r, bcol.g, bcol.b, 0.45f), 1f); GUI.color = new Color(bcol.r, bcol.g, bcol.b, 0.8f); GUI.DrawTexture(new Rect(r.x + 6 * zz, r.y + 6 * zz, 6 * zz, 6 * zz), white); GUI.color = Color.white; }   // 칩 안쪽 다이 테 · 1번 다리 점
                GUI.matrix = m0;
                if (owned && !isRoot && !sil && SweepSim.IsWeaponNode(n.id) && n.id != "w_hub") { float dd = Mathf.Max(7f, 8 * zz); var dc = diamond ? new Vector2(pc.x, pc.y - sz * 0.7071f) : new Vector2(r.xMax, r.y); GUI.color = new Color(0.04f, 0.05f, 0.08f); GUI.DrawTexture(new Rect(dc.x - dd * 0.75f, dc.y - dd * 0.75f, dd * 1.5f, dd * 1.5f), texDisc); GUI.color = SweepGame.Amber; GUI.DrawTexture(new Rect(dc.x - dd / 2, dc.y - dd / 2, dd, dd), texDisc); GUI.color = Color.white; }   // 장착한 보조 무기 — 모서리 호박색 점
                if (can) { float br = (5 + 3 * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f + k * 0.3f))) * zz; Brackets(new Rect(r.x - br, r.y - br, r.width + br * 2, r.height + br * 2), SweepGame.Amber, 9 * zz, Mathf.Max(1.5f, 2 * zz)); }   // 살 수 있다 — 꺾쇠가 숨 쉰다
                else if (k == panelK && !isRoot && !sil) Brackets(new Rect(r.x - 5 * zz, r.y - 5 * zz, r.width + 10 * zz, r.height + 10 * zz), new Color(0.91f, 0.95f, 0.98f), 9 * zz, Mathf.Max(1.5f, 2 * zz));   // 판에 보이는 칸
                // 아이콘 — 칸 안에 글자 없이 (시안에서 구운 tree_icons.png)
                GUI.color = owned ? new Color(1f, 0.96f, 0.86f) : can ? new Color(1f, 0.93f, 0.75f) : next ? (lockedTile ? new Color(0.3f, 0.36f, 0.44f) : new Color(0.62f, 0.68f, 0.76f)) : new Color(0.16f, 0.22f, 0.3f);   // 살 수 있으면 아이콘도 밝게 · 못 사는 다음 칸은 한 단계 어둡게
                float isz = isRoot ? sz * 0.4f : sz * 0.62f;
                int planetI = isRoot ? -1 : System.Array.IndexOf(SweepSim.PlanetNode, n.id);
                if (planetI > 0) { var plr = new Rect(pc.x - isz * 0.62f, pc.y - isz * 0.62f, isz * 1.24f, isz * 1.24f); GUI.color = owned ? Color.white : next ? new Color(0.6f, 0.62f, 0.66f) : new Color(0.2f, 0.22f, 0.26f); var ps = PlanetArt.Icon(planetI); GUI.DrawTextureWithTexCoords(plr, ps.texture, SprUV(ps)); }
                else DrawIcon(new Rect(pc.x - isz / 2, pc.y - isz / 2, isz, isz), isRoot ? "R" : n.id);
                if (!isRoot && SweepSim.KeyNodes.Contains(n.id) && !sil) { float kp = sim.S.keys > 0 && next ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3 + k) : 0.3f; GUI.color = new Color(0.71f, 0.61f, 1f, owned ? 0.9f : 0.35f + 0.3f * kp); Frame(new Rect(r.x - 3 * zz, r.y - 3 * zz, r.width + 6 * zz, r.height + 6 * zz), GUI.color, 1.5f); GUI.color = Color.white; }   // 열쇠 칸 — 보라 테 · 열쇠가 있을 때만 깜빡
                if (!isRoot && n.max == 1 && System.Array.IndexOf(SweepSim.WeaponNode, n.id) == sim.Weapon && owned) { GUI.color = new Color(1f, 0.55f, 0.5f); Lbl(new Rect(pc.x - 40, r.yMax + 2 * zz, 80, 16), Loc.T("<size=10><b>장착 중</b></size>"), center); GUI.color = Color.white; }
                if (lockedTile && next) { float u = Mathf.Max(1f, Mathf.Round(1.6f * zz)); bool gate = gtiles[k].stat >= 0 && (sim.CapLocked(gtiles[k].stat) || n.id.StartsWith("p_")); Padlock(diamond ? new Vector2(pc.x - 3.5f * u, pc.y + sz * 0.707f - 12.5f * u) : new Vector2(r.xMax - 8 * u - 1, r.yMax - 8 * u - 1), u, gate ? new Color(1f, 0.7f, 0.42f) : new Color(0.6f, 0.65f, 0.72f)); }   // 🔒 잠김 = 자물쇠 (주황 = 관문을 부수면 풀린다)
                if (next && !isRoot && !lockedTile) { int pn = TilePress(t.stat, t.j, sim.S.lv[t.stat], out int pd); if (pn > 1) StepMark(r, pd, pn, zz); }   // 11-15 밤 사장님 「한 칸을 몇 번 찍어야 하는 경우」 — 여러 번 사는 칸은 아래 눈금 + 「2/6」
                if (showCost && next && !lockedTile)
                    costLbls.Add((new Vector2(pc.x, r.yMax), (can && zz >= 1f ? PlainName(k) + "\n" : "") + KNum.Short(sim.TileCost(t.stat)), can ? new Color(1f, 0.87f, 0.58f) : new Color(0.5f, 0.56f, 0.64f)));   // 값은 칸 아래에 바로
                GUI.color = Color.white;
                if (inArea && r.Contains(ev.mousePosition)) hover = k;
                bool clicked = !isRoot && next && (pendingBuy == k || branchAsk < 0 && inArea && Bt(r, GUIContent.none, GUIStyle.none));
                if (clicked && ns == NodeSt.Can && BranchAskNeeded(t.stat) && !(branchOk && pendingBuy == k)) { branchAsk = k; clicked = false; OrbitSfx.Play("tick", 0.6f); }   // 🔀 갈림 칸은 먼저 묻는다
                if (clicked && ns == NodeSt.Can)
                {
                    int times = shift ? 5 : 1; double cash0 = sim.S.cash;
                    while (times-- > 0 && sim.State(t.stat) == NodeSt.Can) sim.BuyTile(t.stat);
                    PlayerPrefs.SetString("orbit.lastTile", n.id);   // 다음에 정비고를 열면 이 칸을 가운데로
                    BuyAnim(k, cash0 - sim.S.cash >= 1 ? "-" + KNum.Short(cash0 - sim.S.cash) : null);
                    if (n.id == "e_shop") { roomGo = 5; roomGoAt = Time.unscaledTime + 0.5f; }                // 🧭 09-27 사장님 「증권 · 가게 스킬 열리면 바로 거기 가게」 — 사는 효과를 보고 그 방으로
                    else if (n.id == "v_volley" && sim.S.lv[t.stat] == 1) Guide(Loc.T("전탄 발사 해금 · 게이지가 차면 우클릭 자리로 (무기 2개부터)"));
                    else if (n.id == "q_auto" && sim.S.lv[t.stat] == 1) Guide(Loc.T("자동 조종 해금 · 출동 중 V 로 AUTO 켜고 끄기 · 오른쪽 아래 칩"));
                    else if (n.id == "b_manual" && sim.S.lv[t.stat] == 1) Guide(Loc.T("수동 블랙홀 · 출동 중 오른쪽 단추로 조준점에 블랙홀"));
                    else if (n.id == "a_open") Guide(Loc.T("거래 수수료") + " 1% → 0.6%");   // 10-19 매수는 처음부터 — 증권 방으로 넘기지 않음
                    nodePulse[t.stat] = 1; OrbitSfx.Play("buy", 0.7f, 0.01f, 0.15f); lastBuyBranch = n.branch; panelK = k; panelHoverAt = Time.unscaledTime;
                    if (SweepSim.KeyNodes.Contains(n.id)) BuyFx(pc, new Color(0.71f, 0.61f, 1f), true, Loc.T("핵심 해금!"));   // 핵심 칸만 큰 글자 — 나머지는 도장으로
                }
                else if (clicked && ns != NodeSt.Max)
                { OrbitSfx.Play("clank", 0.35f, 0.05f, 0f); tileDenyT[k] = Time.unscaledTime; int bk = ns == NodeSt.Hidden ? BlockTile(k) : -1; Deny(pc, bk >= 0 ? TileName(bk) + Loc.T(" 먼저") : WhyNot(t.stat)); }   // 🚫 안 눌리는 칸 — 왜 안 되는지 그 자리에 (09-25 사장님 「안 눌리는 게 있던데」)
            }
            pendingBuy = -1; branchOk = false;
            if (nextKeyK >= 0 && nextKeyK < nT && st[nextKeyK] != 0)
            {   // ⭐ 다음 핵심 칸에 주황 고리 (숨은 칸이면 카드만)
                var nc = ToScr(gtiles[nextKeyK].cell); float rr = tile * (0.78f + 0.04f * Mathf.Sin(Time.unscaledTime * 3));
                GUI.color = new Color(NextKeyCol.r, NextKeyCol.g, NextKeyCol.b, 0.85f); GUI.DrawTexture(new Rect(nc.x - rr, nc.y - rr, rr * 2, rr * 2), texRing); GUI.color = Color.white;
            }
            // 💲 값 딱지 — 칸을 다 그린 뒤 맨 위에 (옆 칸에 깔리지 않게)
            foreach (var (cp, cs, cc) in costLbls)
            {
                string ct = "<size=12><color=#" + ColorUtility.ToHtmlStringRGB(cc) + ">" + cs + "</color></size>";   // 11-01 살 수 있는 칸은 이름 · 값 두 줄 (아이콘만으로는 뜻을 몰랐다)
                float cw = center.CalcSize(new GUIContent(ct)).x + 8; bool two = cs.IndexOf('\n') >= 0; var cr = new Rect(cp.x - cw / 2, cp.y - (two ? 15 : 7), cw, two ? 36 : 20);   // 11-01 두 줄이면 8 위로 — 아래 칸을 덮었다 · 16 은 칸이 작을 때 아이콘을 가렸다
                GUI.color = new Color(BpStrip.r, BpStrip.g, BpStrip.b, 0.92f); GUI.DrawTexture(cr, white); GUI.color = Color.white; Lbl(cr, ct, center);
            }
            costLbls.Clear();
            // ✨ 「승인」 도장 · 잉크 번짐 · 다음 칸에 닿은 선 끝 상자 · 쓴 돈이 금색으로 떠오른다
            {
                float now = Time.unscaledTime;
                foreach (var kv in tileBuyT)
                {
                    if (kv.Key >= nT || st[kv.Key] == 0) continue;
                    float e = now - kv.Value; var p = ToScr(gtiles[kv.Key].cell);
                    if (e < 0.55f && !reduceMotion) { float s = tile * (1 + 1.4f * e / 0.55f) / 2; GUI.color = new Color(1f, 0.76f, 0.31f, 1 - e / 0.55f); Frame(new Rect(p.x - s, p.y - s, s * 2, s * 2), GUI.color, 1); }
                    if (e < 0.7f)
                    {
                        float k1 = Mathf.Clamp01(e / 0.154f), sc = reduceMotion ? 1 : Mathf.Lerp(1.7f, 1f, k1 * k1), al = e < 0.154f ? k1 : e > 0.49f ? 1 - (e - 0.49f) / 0.21f : 1;
                        float hs = 40 * zz * sc;
                        GUI.matrix = m0 * Matrix4x4.TRS(new Vector3(p.x, p.y, 0), Quaternion.Euler(0, 0, -9), Vector3.one) * Matrix4x4.TRS(new Vector3(-p.x, -p.y, 0), Quaternion.identity, Vector3.one);
                        var sr = new Rect(p.x - hs, p.y - hs, hs * 2, hs * 2);
                        GUI.color = new Color(0.04f, 0.09f, 0.15f, 0.55f * al); GUI.DrawTexture(sr, white);
                        Frame(sr, new Color(1f, 0.76f, 0.31f, al), Mathf.Max(1.5f, 2 * zz));
                        GUI.color = new Color(1, 1, 1, al); Lbl(sr, "<size=" + Mathf.Clamp(Mathf.RoundToInt(12 * zz * sc), 9, 26) + "><color=#f2c14e>" + Loc.T("승인") + "</color></size>", center);
                        GUI.matrix = m0; GUI.color = Color.white;
                    }
                }
                foreach (var f in buyFlows)
                {
                    float e = now - f.t0 - FlowLen; if (e < 0 || e > PingLen || f.to >= nT || st[f.to] == 0) continue;
                    var p = ToScr(gtiles[f.to].cell); float k2 = e / PingLen, R = tile * (0.55f + 0.5f * k2);
                    Frame(new Rect(p.x - R, p.y - R, R * 2, R * 2), new Color(1f, 0.86f, 0.45f, 0.8f * (1 - k2)), 1.5f);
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
            if (testHoverK >= 0 && testHoverK < nT) hover = testHoverK;   // 에디터 시험용
            treeHover = hover;
            if (hover >= 0 && gtiles[hover].stat >= 0 && st[hover] != 3 && (st[hover] == 1 || sim.State(gtiles[hover].stat) == NodeSt.Hidden))
            {   // 🔗 막고 있는 칸을 깜빡 — 「먼저 이것」
                int bk = BlockTile(hover);
                if (bk >= 0 && st[bk] != 0 && area.Contains(ToScr(gtiles[bk].cell)))
                {
                    var bp = ToScr(gtiles[bk].cell); float bp2 = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8), bs = tile * (1.3f + 0.2f * bp2);
                    Brackets(new Rect(bp.x - bs / 2, bp.y - bs / 2, bs, bs), new Color(1f, 0.6f, 0.55f, 0.5f + 0.4f * bp2), 9 * zz, 2);
                    string bfT = Loc.T("<size=11><b><color=#ff9b8f>먼저 이 칸</color></b></size>"); float bfW = center.CalcSize(new GUIContent(bfT)).x + 12;
                    var bfR = new Rect(Mathf.Clamp(bp.x - bfW / 2, area.x + 2, area.xMax - bfW - 2), bp.y - tile * 0.75f - 22, bfW, 18);   // 10-26 꺾쇠가 칸의 1.5배까지 커져 글자와 겹쳤다(영어 「Buy this first」) — 꺾쇠 바깥 위 · 어두운 바탕
                    GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.85f); GUI.DrawTexture(bfR, white); GUI.color = Color.white;
                    Lbl(bfR, bfT, center);   // 10-22 영역 오른쪽 끝 칸이면 글자 절반이 오른쪽 판 밑으로 — 영역 안으로
                }
            }
            // 영역 밖 띠 — 넘어간 칸을 덮고 머리 · 줄 · 판 · 아래 안내를 다시 그린다
            GUI.color = BpStrip; GUI.DrawTexture(new Rect(0, 0, vw, area.y), white); GUI.DrawTexture(new Rect(0, area.yMax, vw, RefH - area.yMax), white);
            GUI.color = BpEdge; GUI.DrawTexture(new Rect(0, area.y - 1, vw, 1), white); GUI.DrawTexture(new Rect(0, area.yMax, vw, 1), white);
            GUI.color = Color.white;
            BayHead();
            FamMini(famR);   // 🧬 떠 있는 계열 카드
            NextKeyCard(famR);   // ⭐ 11-09 다음 핵심
            {   // 둘째 줄 — 구역 진행 · 관문 · 부품 정비 · 확대
                float y = 54, zx = right - 166;
                GUI.color = new Color(0.07f, 0.06f, 0.11f);
                float bw3 = 36;
                if (BpBtn(new Rect(zx, y - 1, bw3, 26), "<size=16>−</size>")) ZoomAt(area.center, userZ / 1.25f);
                if (BpBtn(new Rect(zx + bw3 + 3, y - 1, bw3, 26), "<size=16>+</size>")) ZoomAt(area.center, userZ * 1.25f);
                if (BpBtn(new Rect(zx + (bw3 + 3) * 2, y - 1, 40, 26), Loc.T("<size=11>맞춤</size>"))) { userZ = 1; pan = Vector2.zero; }
                Lbl(new Rect(zx + (bw3 + 3) * 2 + 44, y + 2, 44, 20), "<size=11><color=#8a93a3>" + Mathf.RoundToInt(userZ * 100) + "%</color></size>", center);
                float endX = zx - 10;
                if (sim.ShopOpen)
                {
                    int filled = 0; foreach (var pp in S.parts) if (pp >= 0) filled++;
                    var b = new Rect(endX - 150, y - 1, 150, 26); endX = b.x - 6;
                    if (BpBtn(b, Loc.T("<size=12><color=#ffdf95>부품 가게 ▸</color>  <color=#8a93a3>") + filled + "/5</color></size>", true)) { GoFlow(5); OrbitSfx.Play("tick", 0.6f); }
                }
                GUI.color = Color.white;
                int zo = sim.ZoneOpen, zl = sim.ZoneLeft(zo), zt = 0; for (int i = 0; i < SweepSim.Nodes.Length; i++) if (SweepSim.Zone[i] == zo && SweepSim.ZoneNeed(i)) zt++;
                float x = ox + 16;
                string zn = "<size=12><color=#ffdf95>" + SweepSim.ZoneName[zo] + "</color></size>";
                float zw = label.CalcSize(new GUIContent(zn)).x; Lbl(new Rect(x, y + 1, zw + 4, 22), zn, label); x += zw + 8;
                if (zt > 0)
                {
                    float sw = Mathf.Min(12, (110 - 3 * (zt - 1)) / (float)zt);
                    for (int i = 0; i < zt; i++) { GUI.color = i < zt - zl ? SweepGame.Amber : BpEdge; GUI.DrawTexture(new Rect(x + i * (sw + 3), y + 8, sw, 7), white); }
                    GUI.color = Color.white; x += zt * (sw + 3) + 4;
                    string zc = "<size=12><color=#bcd3ea>" + (zt - zl) + "/" + zt + "</color></size>"; float cw = label.CalcSize(new GUIContent(zc)).x;
                    Lbl(new Rect(x, y + 1, cw + 4, 22), zc, label); x += cw + 10;
                }
                string zs = sim.HasGate && !sim.GateReady
                    ? "<color=#ffb36b>" + sim.GateLockReason + "</color>"
                    : sim.HasGate
                    ? "<color=#ffb36b>🛰 " + sim.GateName + " " + Mathf.CeilToInt((float)sim.GateLeft * 100) + Loc.T("%</color> <color=#8a93a3>부수면 ") + sim.NextName + "</color>"
                    : "<color=#8a93a3>" + Loc.T("</color> <color=#8a93a3>· 마지막 행성 · 한도 없음</color></size>");
                {   // 🧮 11-07 다듬기 5 — 사장님 「찍을 게 없다」 → 지금 살 수 있는 칸 · 행성 한도로 잠긴 칸 수를 윗줄에 (칸마다 이유는 말풍선에 이미 있다)
                    if (bayCntFrame != Time.frameCount) { bayCntFrame = Time.frameCount; bayCanN = 0; bayCapN = 0; for (int i = 0; i < SweepSim.NodeCount; i++) { var ns = sim.State(i); if (ns == NodeSt.Can) bayCanN++; else if (ns == NodeSt.Locked && sim.CapLocked(i)) bayCapN++; } }   // 한 프레임에 한 번만 (OnGUI 는 이벤트마다 여러 번 돈다)
                    int canN = bayCanN, capN = bayCapN;
                    string cnt = "<color=#ffdf95>" + Loc.T("구매 가능 ") + canN + "</color>" + (capN > 0 ? "  <color=#ffb36b>" + Loc.T("한도로 잠김 ") + capN + "</color>" : "") + "  <color=#3a4a5e>|</color> ";
                    zs = cnt + zs;
                }
                tutBayInfo = Rect.MinMaxRect(ox + 10, y - 3, endX, y + 25);   // 🎓
                if (endX - x > 30) Marquee(new Rect(x, y + 1, endX - x, 22), zs.Replace("</size>", ""), 12, label);   // 🛰 09-26 구역 칸 개수 → 관문 · 길면 흐른다
            }
            if (hover < 0 && TestTip >= 0 && TestTip < nT && st[TestTip] != 0) hover = TestTip;   // 에디터 시험용 — 이 칸 설명을 띄운다
            // 11-05 사장님 「오른쪽 말고 마우스를 올린 자리에」 — 칸 옆 말풍선 (누르는 건 칸 자체 · 판은 눌리지 않는다)
            panelK = hover >= 0 && gtiles[hover].stat >= 0 ? hover : -1;
            if (panelK >= 0 && st[panelK] != 0)
            {
                GUI.BeginClip(new Rect(0, 0, 0, 0)); BayPanel(new Rect(0, 0, PanelW, 900), panelK, st); GUI.EndClip();   // 먼저 높이만 잰다 (그림은 잘려 안 보인다)
                float tipH = tipEndY, tipW = PanelW, tipS = tile * 0.5f + 10; var tc = ToScr(gtiles[panelK].cell);
                float tipX = tc.x + tipS + tipW <= area.xMax - 4 ? tc.x + tipS : tc.x - tipS - tipW;
                tipX = Mathf.Clamp(tipX, 4, area.xMax - tipW - 4);
                float tipY = Mathf.Clamp(tc.y - tipH / 2, bayTop + 4, area.yMax - tipH - 4);
                BayPanel(new Rect(tipX, tipY, tipW, tipH), panelK, st);
                if (Event.current.type == EventType.Repaint) ScreenOverlay.CalmHere(new Rect(tipX, tipY, tipW, tipH));   // 🖥 11-09 칸 설명 판 안쪽은 CRT 줄을 약하게
            }
        }

        static readonly System.Collections.Generic.Dictionary<string, Texture2D> wprevTex = new System.Collections.Generic.Dictionary<string, Texture2D>();
        /// <summary>🎬 무기 칸(강화 칸 포함 · w_orb_u 등)의 미리보기 그림 — Resources/wprev/w_무기.png · 없으면 null</summary>
        static readonly System.Collections.Generic.Dictionary<string, string> PrevAlias = new System.Collections.Generic.Dictionary<string, string> { { "b_n", "b_n" }, { "k_after", "k_after" }, { "o_wide", "o_mega" }, { "o_mega", "o_mega" } };
        /// <summary>🎬 18장 시트 재생 — 장 사이를 섞어 부드럽게 · 끝 장면에서 잠깐 멈춘 뒤 첫 장면이 서서히 겹쳐 돌아간다 (11-13 todo-content ⑨ 「끊기는 느낌」 · 전엔 끝 → 처음이 확 튀었다)</summary>
        static void PrevSheet(Rect pv, Texture2D tx)
        {
            static Rect Uv(int f) => new Rect((f % 6) / 6f, 1f - (f / 6 + 1) / 3f, 1f / 6f, 1f / 3f);
            float t = Time.unscaledTime * 12f % 24f; int fr = Mathf.Min(17, Mathf.FloorToInt(t));
            GUI.color = Color.white; GUI.DrawTextureWithTexCoords(pv, tx, Uv(fr));
            float mix = fr < 17 ? t - fr : Mathf.Clamp01((t - 21f) / 3f); int nx = fr < 17 ? fr + 1 : 0;
            if (mix > 0.01f) { GUI.color = new Color(1, 1, 1, mix); GUI.DrawTextureWithTexCoords(pv, tx, Uv(nx)); GUI.color = Color.white; }
        }
        static Texture2D WPrev(string id)
        {
            string b;
            if (PrevAlias.TryGetValue(id, out var pa)) b = pa;                    // 🎬 11-09 스킬 미리보기 (사장님 「미리보기가 필요할 스킬은 미리보기까지」 · GPT 컨펌) — 블랙홀 · 붕괴 여파 · 맵 넓어짐
            else if (SweepSim.IsForm(id)) b = id;                                   // 🎬 11-08 사장님 「어디에 넣었다는 거임?」 — 주포 형태 칸(f_harpoon …)도
            else if (SweepSim.FormOf(id) != null) b = SweepSim.FormOf(id);      // 형태 전용 칸(fh_a …)은 그 형태 그림
            else { if (!id.StartsWith("w_")) return null; var parts = id.Split('_'); if (parts.Length < 2) return null; b = "w_" + parts[1]; if (!SweepSim.IsWeaponNode(b)) return null; }
            if (!wprevTex.TryGetValue(b, out var tx)) { tx = Resources.Load<Texture2D>("wprev/" + b); wprevTex[b] = tx; }
            return tx;
        }
        readonly List<(Rect, Color)> lockLbls = new List<(Rect, Color)>();
        public int testTip = -1; public string testTipId;                  // 에디터 시험용 — 툴팁 강제로 띄우기
        /// <summary>오른쪽 고정 판 — 칸 이름 · 단계 · 설명 · 지금 ▸ 사면 · 값 · [사기] (마우스를 떼도 마지막 칸이 남는다)</summary>
        void BayPanel(Rect pr, int k, int[] st)
        {
            GUI.color = new Color(0.027f, 0.059f, 0.102f, 0.98f); GUI.DrawTexture(pr, white); Frame(pr, BpEdge, 1); GUI.color = Color.white;
            if (pTitle == null) { pTitle = new GUIStyle(label) { fontSize = 16, wordWrap = true }; pBody = new GUIStyle(label) { fontSize = 12, wordWrap = true }; }
            float x = pr.x + 14, w = pr.width - 28, y = pr.y + 12;
            void Text(string s, GUIStyle gs, float gap) { if (!Loc.En) s = AutoWrapK(s, gs, w); float h = gs.CalcHeight(new GUIContent(s), w); Lbl(new Rect(x, y, w, h), s, gs); y += h + gap; }   // 10-20 높이도 낱말 단위로 접은 글로 잰다 (Lbl 안전장치에 걸려 낱말 가운데 줄바꿈이 남았다)
            void Rule() { GUI.color = BpEdge; GUI.DrawTexture(new Rect(x, y, w, 1), white); GUI.color = Color.white; y += 9; }
            if (k < 0 || k >= gtiles.Count || st[k] == 0 || gtiles[k].stat < 0)
            {
                return;
            }
            var t = gtiles[k]; var n = SweepSim.Nodes[t.stat]; var ns = sim.State(t.stat); int vis = st[k];
            if (vis == 1)
            {
                Text("<color=#8a93a3>?</color>", pTitle, 8);
                int bk = BlockTile(k);
                Text("<color=#c9c3b6>" + KWrapRich(bk >= 0 ? (Loc.En ? "\"" : "「") + TileName(bk) + Loc.T("」 구매 시 공개") : Loc.T("앞 칸 구매 시 공개"), 12, w) + "</color>", pBody, 0);
                tipEndY = y + 8; return;
            }
            Text("<color=#" + ColorUtility.ToHtmlStringRGB(VisCol(n.id)) + ">" + KWrap(TileName(k), 16, w) + "</color>", pTitle, 6);
            { int nf = SweepSim.NodeFam(n.id); if (nf >= 0) { FamChip(new Rect(x, y, w, 18), nf, Loc.T("계열") + " · " + Pts(sim.FamPoints()[nf])); y += 22; } }   // 🧬
            int tiles = SweepSim.Tiles(t.stat);
            if (tiles > 1 && tiles <= 9)
            {
                for (int j = 1; j <= tiles; j++) { GUI.color = sim.S.lv[t.stat] >= SweepSim.TileLv(t.stat, j) ? SweepGame.Amber : BpEdge; GUI.DrawTexture(new Rect(x + (j - 1) * 22, y, 18, 6), white); }
                GUI.color = Color.white; y += 14;
            }
            Text("<color=#c9c3b6>" + KWrap(sim.NodeDesc(t.stat), 12, w) + "</color>", pBody, 10);
            if (n.id == "t_main")
            {   // 🌳 11-07 사장님 「스킬에서 고르게 · 미리보기 보여 주면서」 — 굵은 주포가 잔해를 쓸고 지나가는 작은 그림
                var pv = new Rect(x, y, w, 96); y += 104; float tt = Time.unscaledTime;
                GUI.color = new Color(0.02f, 0.035f, 0.06f, 1f); GUI.DrawTexture(pv, white); Frame(pv, BpEdge, 1);
                for (int q = 0; q < 14; q++) { float jx = pv.x + 14 + (q * 37 % (int)(pv.width - 28)), jy = pv.y + 10 + (q * 23 % 56); float hit = Mathf.Repeat(tt * 0.7f - q * 0.07f, 1f); GUI.color = hit < 0.12f ? new Color(1f, 0.85f, 0.5f) : new Color(0.55f, 0.6f, 0.68f); GUI.DrawTexture(new Rect(jx, jy, 5, 5), white); }
                var o = new Vector2(pv.center.x, pv.yMax - 8); float ang = -90 + Mathf.Sin(tt * 1.4f) * 55, len = pv.height - 14, thick = 4 + 5 * (0.5f + 0.5f * Mathf.Sin(tt * 3f));
                var tip = o + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * len;
                Line(o, tip, new Color(1f, 0.75f, 0.3f, 0.55f), thick * 2.2f); Line(o, tip, new Color(1f, 0.95f, 0.8f, 0.95f), thick * 0.7f);
                GUI.color = SweepGame.Amber; GUI.DrawTexture(new Rect(o.x - 6, o.y - 4, 12, 8), white); GUI.color = Color.white;
                Lbl(new Rect(pv.x + 6, pv.y + 2, pv.width - 12, 16), "<size=10><color=#ffcf6e>" + Loc.T("주포 하나를 끝까지") + "</color></size>", label);
            }
            { var wpt = WPrev(n.id == "r_spare" && sim.S.spare >= 2 && sim.S.spare <= 6 ? SweepSim.FormNode[sim.S.spare] : n.id); if (wpt != null)   // ◇ 예비 포신은 고른 형태 그림
            {   // 🎬 11-08 사장님 「각 무기별로 마우스 오버하면 어떤 스킬인지 미리보기」 — 실제 게임에서 찍은 18장 (6 × 3 판) · 초당 12장 · 끝 장면에서 잠깐 멈춤
                float ph = Mathf.Round(w / 1.6f); var pv = new Rect(x, y, w, ph); y += ph + 8;
                PrevSheet(pv, wpt);
                Frame(pv, BpEdge, 1);
            } }
            Rule();
            int from = t.j == 1 ? 0 : SweepSim.TileLv(t.stat, t.j - 1), to = SweepSim.TileLv(t.stat, t.j);
            if(SweepSim.GradualSkill(t.stat) && vis == 2) {from=sim.S.lv[t.stat];to=sim.PurchaseLevel(t.stat);}
            if (vis == 3 && n.id == "w_hub") { }   // 무기고 — 지금 값 줄 없음
            else if (vis == 3) Text(Loc.T("<color=#8a93a3>지금</color>  <color=#ffdf95>") + Val(n.id, to) + "</color>", pBody, 6);   // 산 칸은 지금 값만
            else Text("<color=#8a93a3>" + Loc.T("지금 ") + "</color>" + Val(n.id, from) + "\n<color=#8a93a3>" + (n.id.StartsWith("p_") ? Loc.T("관문 부순 뒤") + " " : Loc.T("구매 후 ")) + "</color><color=#ffdf95>" + Val(n.id, to) + "</color>", pBody, 6);
            int b = System.Array.IndexOf(SweepSim.BranchIds, n.branch);
            string foot;
            if (vis == 3) foot = "";   // 10-21 아래 단추가 이미 「보유 중」 · 두 번 쓰지 않음
            else if (ns == NodeSt.Locked && n.id.StartsWith("p_")) foot = "<color=#ffb36b>🛰 " + (sim.HasGate ? (sim.GateReady ? "" : sim.GateLockReason + " · ") + sim.GateName + Loc.T(" 관문을 부수면 해금") : Loc.T("앞 행성부터")) + "</color>";   // 🛰 항로 = 관문
            else if (ns == NodeSt.Locked && SweepSim.IsWeaponNode(n.id) && sim.WeaponFull) foot = "<color=#ffb36b>" + (sim.WeaponMax >= 3 ? Loc.T("보조 무기 3개까지 보유") : Loc.T("지금 행성에선 무기 ") + sim.WeaponMax + Loc.T("개까지 · 다음 행성에서 1개 더")) + "</color>";
            else if (ns == NodeSt.Locked && sim.TreeLocked(t.stat)) foot = "<color=#ffb36b>" + sim.TreeLockWhy(t.stat) + "</color>";   // 🔫 형태 하나 · 후기 칸
            else if (ns == NodeSt.Locked && sim.ProgressionLocked(t.stat)) foot = "<color=#ffb36b>" + sim.ProgressionHint(t.stat) + "</color>";

            else if (ns == NodeSt.Locked) foot = SweepSim.Ring4(n.id) ? Loc.T("<color=#ff9b8f>목성 도착 뒤 · 외행성 면허</color>") : Loc.T("<color=#ff9b8f>청구서 ") + SweepSim.BranchNeed[b] + Loc.T("을 갚으면 해금</color>");
            else if (ns == NodeSt.Hidden) { int bk = BlockTile(k); foot = "<color=#ff9b8f>" + (bk >= 0 ? (Loc.En ? "\"" : "「") + TileName(bk) + Loc.T("」 먼저 구매 필요") : Loc.T("앞 칸 먼저 구매 필요")) + "</color>"; }   // 어느 칸인지 콕 집어 (09-25 사장님)
            else if (SweepSim.KeyNodes.Contains(n.id) && sim.S.keys < 1) foot = Loc.T("<color=#ff9b8f>+ 코어 1 (없음)</color>");   // 돈은 되는데 열쇠가 없다
            else if (ns == NodeSt.Poor && SweepSim.Nodes[t.stat].id == "w_slot2" && !sim.AnyWeapon) foot = "<color=#ff9b8f>" + Loc.T("무기 하나 이상 필요") + "</color>";
            else if (ns == NodeSt.Poor && SweepSim.KeyNodes.Contains(SweepSim.Nodes[t.stat].id) && sim.S.keys < 1 && sim.S.cash >= sim.TileCost(t.stat)) foot = "<color=#ff9b8f>" + Loc.T("코어 필요") + "</color>";
            else if (ns == NodeSt.Poor) foot = "<color=#ff9b8f>" + Loc.T("오르브 ") + KNum.Need(sim.TileCost(t.stat) - sim.S.cash) + Loc.T(" 부족") + "</color>";
            else foot = SweepSim.KeyNodes.Contains(n.id) ? Loc.T("  <color=#d8ccff>+ 코어 1</color>").Trim() : "";
            {   // 💸 11-07 GPT 돈 점검 6 — 납부일 · 마지막 판에 사면 청구서 돈이 모자라게 되면 미리 알린다
                var S0 = sim.S; double bill0 = sim.BillAmount, left0 = S0.cash - sim.TileCost(t.stat);
                if (ns == NodeSt.Can && S0.bill < SweepSim.Bills.Length && !sim.M.cleanReady && (S0.overdue || S0.billDue <= 1) && S0.cash >= bill0 && left0 < bill0)
                    foot = (foot.Length > 0 ? foot + "\n" : "") + "<color=#ffb36b>" + Loc.T("구매 후 청구서 ") + KNum.Need(bill0 - left0) + Loc.T(" 부족") + "</color>";
            }
            bool keyNote = vis != 3 && SweepSim.KeyNodes.Contains(n.id) && ns != NodeSt.Locked && ns != NodeSt.Hidden;
            if (foot.Length > 0 || keyNote) Rule();   // 아래 줄이 없으면 구분선도 없음
            if (foot.Length > 0) Text(KWrapRich(foot, 12, w), pBody, 6);
            if (keyNote) Text("<size=11><color=#b9a9ee>" + KWrap(sim.S.keys < 1 ? Loc.T("코어 0 · 지역 첫 인양과 관문 돌파로 회수") : Loc.T("가진 코어 ") + sim.S.keys + Loc.T(" · ◆ 핵심 칸은 파산해도 유지"), 11, w) + "</color></size>", pBody, 6);
            // [사기] — 칸을 누르는 것과 같다
            y += 4; var bb = new Rect(x, y, w, 30); tipEndY = bb.yMax + 12;   // 11-07 말풍선 — 사는 건 칸을 눌러서
            bool canBuy = vis == 2 && ns == NodeSt.Can;
            string bt = vis == 3 ? Loc.T("보유 중") : ns == NodeSt.Locked || ns == NodeSt.Hidden ? Loc.T("잠김") : Loc.T("구매 · ") + KNum.Fmt(sim.TileCost(t.stat));
            bool ov = false;
            GUI.color = canBuy ? (ov ? new Color(1f, 0.82f, 0.4f) : SweepGame.Amber) : BpBox; GUI.DrawTexture(bb, white); if (!canBuy) Frame(bb, BpEdge, 1); GUI.color = Color.white;
            Lbl(bb, Fit("<color=#" + (canBuy ? "1c1405" : "56708f") + ">" + bt + "</color>", 14, bb.width - 10, center, 10), center);
        }

        void Line(Vector2 a, Vector2 b, Color col, float w)
        {
            var m = GUI.matrix;
            float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            GUI.matrix = m * Matrix4x4.TRS(new Vector3(a.x, a.y, 0), Quaternion.Euler(0, 0, ang), Vector3.one);
            GUI.color = col; GUI.DrawTexture(new Rect(0, -w / 2, (b - a).magnitude, w), white);
            GUI.matrix = m; GUI.color = Color.white;
        }

        // 무기 칸 「구매 후」 발동 — 안 산 무기는 ProcChance 가 0 이라 그 단계로 잠깐 올려 놓고 잰다 (10-10 「구매 후 발동 0%」)
        string ProcTxt(string id, int l)
        {
            if (l <= 0) return Loc.T("잠김");
            int ni = SweepSim.NodeAt(id), old = sim.S.lv[ni];
            if (old < l) sim.S.lv[ni] = l;
            double p = sim.ProcChance(System.Array.IndexOf(SweepSim.WeaponNode, id));
            sim.S.lv[ni] = old;
            return Loc.T("발동 ") + Mathf.RoundToInt((float)p * 100) + "%";
        }
        string Val(string id, int l)
        {
            switch (id)
            {
                case "c_pow": return Loc.T("피해 ") + (1 + Mathf.Min(12, l)) + (l > 12 ? " · ×" + Mathf.Pow(1.08f, l - 12).ToString("0.00") : "");   // 🌳 11-13 뒤 단계 곱하기
                case "m2_pow": return Loc.T("주포 피해 +") + (15 * Mathf.Min(4, l)) + "%" + (l > 4 ? " · ×" + Mathf.Pow(1.05f, l - 4).ToString("0.00") : "");
                case "m2_rate": return Loc.T("발사 간격 −") + Mathf.RoundToInt(100 * (1 - (1 - 0.06f * Mathf.Min(4, l)) * Mathf.Pow(0.97f, Mathf.Max(0, l - 4)))) + "%";
                case "m2_lens": return Loc.T("빔 굵기 +") + (6 * Mathf.Min(4, l) + 3 * Mathf.Max(0, l - 4));
                case "m2_fuel": return Loc.T("쏠 때 연료 −") + (8 * Mathf.Min(4, l)) + "%" + (l > 4 ? " · " + Loc.T("연료") + " +" + (2.5f * (l - 4)).ToString("0.#") + "%" : "");
                case "t_main": return l > 0 ? Loc.T("주포 보유") : Loc.T("없음");
                case "c_rad" when l > 8: return Val("c_rad", 8) + " · " + Loc.T("범위 +") + Mathf.RoundToInt(100 * (Mathf.Pow(1.02f, l - 8) - 1)) + "%";   // 🌳 11-13 뒤 단계
                case "c_rad":   // 10-10 배마다 범위 칸이 늘리는 게 다르다 — 전엔 모든 배에 빔 반지름(20+5×단계)을 보였다
                    switch (sim.Ship)
                    {
                        case 1: return Loc.T("반지름 ") + (38 + 6 * l);
                        case 2: return Loc.T("튀는 수") + " " + (int)(3 + SweepSim.HarpoonExtraN + SweepSim.HarpoonPerLv * l + SweepSim.HarpoonPerPlanet * sim.Rank);   // 10-19 욘두 화살 — 옛 「관통」
                        case 3: return Loc.T("번개") + " " + (2 + l / 3) + (Loc.En ? "" : "줄") + " · " + Loc.T("범위") + " " + (70 + 10 * l);
                        case 4: return Loc.T("미사일") + " " + (SweepSim.MissileBase + l) + (Loc.En ? "" : "발");
                        case 5: return Loc.T("서리 원 +").TrimEnd('+', ' ') + " " + (44 + 6 * l);   // 문장 꼴 「Frost circle」 (「서리 원」 번역은 칸 이름이라 「Frost Circle」)
                        case 6: return Loc.T("파편") + " " + (4 + l / 3) + (Loc.En ? "" : "개");
                    }
                    return l > 0 ? Loc.T("반지름 ") + (20 + 5 * l) : Loc.T("한 점");
                case "c_spd": return Loc.T("피해 +") + 10 * Mathf.Min(7, l) + "%" + (l > 7 ? " · ×" + Mathf.Pow(1.06f, l - 7).ToString("0.00") : "");   // 10-19 +8 → +10
                case "c_breath": return l > 0 ? Loc.T("충전탄") + " ×" + (2 + l) : Loc.T("없음");
                case "s_recycle": return l > 0 ? Loc.T("연쇄 10마다 연료") + " +" + (1 + 0.5 * (l - 1)).ToString("0.#") + Loc.T("초") : Loc.T("없음");
                case "e_brink": return l > 0 ? Loc.T("연료") + " " + (2 + l) + Loc.T("초 이하 잔해 값 ×2") : Loc.T("없음");
                case "e_bounty": return l > 0 ? Loc.T("번 오르브") + " +" + (5 + 10 * l) + "%" : Loc.T("없음");
                case "b_manual": return l > 0 ? Loc.T("판마다") + " " + l + Loc.T("번") : Loc.T("없음");
                case "b_ignite": return l > 0 ? Loc.T("폭발 범위") + " " + (45 + 15 * l) : Loc.T("없음");
                case "c_spin": return l > 0 ? Loc.T("최대 공격 속도") + " +" + 30 * l + "%" : Loc.T("없음");
                case "a_open": return Loc.T("거래 수수료") + " " + (l > 0 ? "0.6%" : "1%");   // 10-19 증권 계좌(해금) → 우대 계좌
                case "w_hub": return l > 0 ? Loc.T("무기 효과 열림") : Loc.T("잠김");
                case "w_orb": case "w_whip": return ProcTxt(id, l);
                case "w_orb_e": case "w_whip_e": case "w_vac_e": case "w_mine_e": case "w_holo_e": case "w_clus_e": case "w_mag_e": case "w_rail_e": return l > 0 ? Loc.T("특화 ") + l + Loc.T("단계") : Loc.T("없음");   // ◇ 무기 특화
                case "w_orb_u": return new[] { Loc.T("없음"), Loc.T("범위 +30%"), Loc.T("범위 +30% · 두 발") }[Mathf.Min(2, l)];
                case "w_whip_u": return new[] { Loc.T("없음"), Loc.T("길이 +30%"), Loc.T("길이 +30% · 왕복") }[Mathf.Min(2, l)];
                case "w_orb_a": case "w_whip_a": return l > 0 ? Loc.T("각성!") : Loc.T("잠김");
                case "e_shop": return l > 0 ? Loc.T("상인 하루 더") : Loc.T("없음");
                case "x_claw_arm": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");
                case "x_arm_drone": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");
                case "x_drone_bh": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");
                case "x_bh_eco": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");
                case "x_eco_route": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");
                case "x_route_claw": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");
                case "i_claw": return Loc.T("피해 +") + 10 * l + "%";
                case "i_drone": return Loc.T("드론 +") + 10 * l + "%";
                case "i_bh": return Loc.T("블랙홀 확률 +") + (0.2 * l).ToString("0.#") + "%";
                case "i_eco": return Loc.T("잔해 값 +") + 8 * l + "%";
                case "i_route": return Loc.T("행성 값 +") + 5 * l + "%";
                case "w_vac": return ProcTxt(id, l);
                case "w_vac_u": return new[] { Loc.T("없음"), Loc.T("1단계"), Loc.T("2단계") }[Mathf.Min(2, l)];
                case "w_vac_a": return l > 0 ? Loc.T("각성!") : Loc.T("잠김");
                case "w_mine": return ProcTxt(id, l);
                case "w_mine_u": return new[] { Loc.T("없음"), Loc.T("1단계"), Loc.T("2단계") }[Mathf.Min(2, l)];
                case "w_mine_a": return l > 0 ? Loc.T("각성!") : Loc.T("잠김");
                case "w_holo": return ProcTxt(id, l);
                case "w_holo_u": return new[] { Loc.T("없음"), Loc.T("4초"), Loc.T("4초 · 2개") }[Mathf.Min(2, l)];
                case "w_holo_a": return l > 0 ? Loc.T("각성!") : Loc.T("잠김");
                case "w_clus": return ProcTxt(id, l);
                case "w_clus_u": return new[] { Loc.T("없음"), Loc.T("1단계"), Loc.T("2단계") }[Mathf.Min(2, l)];
                case "w_clus_a": return l > 0 ? Loc.T("각성!") : Loc.T("잠김");
                case "w_mag": return ProcTxt(id, l);
                case "w_mag_u": return new[] { Loc.T("없음"), Loc.T("1단계"), Loc.T("2단계") }[Mathf.Min(2, l)];
                case "w_mag_a": return l > 0 ? Loc.T("각성!") : Loc.T("잠김");
                case "w_rail": return ProcTxt(id, l);
                case "w_rail_u": return new[] { Loc.T("없음"), Loc.T("1단계"), Loc.T("2단계") }[Mathf.Min(2, l)];
                case "w_rail_a": return l > 0 ? Loc.T("각성!") : Loc.T("잠김");
                case "k_claw": case "k_drone": case "k_bh": case "k_eco": case "k_route": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");
                case "w_slot2": return l > 0 ? Loc.T("발동률 ×1.5") : Loc.T("없음");
                case "v_volley": { double[] du = { 0, 0.5, 0.8, 1.1 }, gp = { 0, 0.16, 0.12, 0.09 }, fl = { 0, 0.5, 0.75, 1 }; int q = Mathf.Clamp(l, 0, 3); return q == 0 ? Loc.T("없음") : du[q].ToString("0.0") + Loc.T("초 · 초당 ") + Mathf.RoundToInt((float)(1 / gp[q])) + Loc.T("발"); }   // 게이지 배율은 설명에 — 값 줄이 길어 잘렸다
                case "q_insider": case "q_auto": case "q_front": case "q_debt": case "q_meteor": case "q_sling": case "q_tour": case "q_rock": case "q_gold": case "q_lazy": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");
                case "p_moon": case "p_mars": case "p_jup": case "p_sat": return l > 0 ? Loc.T("열림 · 이미 개방됨") : Loc.T("잠김");
                case "a_auto": return l > 0 ? Loc.T("내 종목 봉마다 +0.08% 쪽으로") : Loc.T("없음");
                case "a_read": return new[] { Loc.T("없음"), Loc.T("다음 속보까지 시간"), Loc.T("+ 업종"), Loc.T("+ 제목까지") }[Mathf.Min(3, l)];
                case "a_ins": return l == 0 ? Loc.T("없음") : Loc.T("나쁜 속보 피하기 ") + new[] { 0, 60, 70, 80 }[Mathf.Min(3, l)] + "%";
                case "a_big": return Loc.T("수수료 ") + new[] { "1", "0.6", "0.3", "0" }[Mathf.Min(3, l)] + Loc.T("% · 배당 +") + (0.03f * l).ToString("0.00") + "%";
                case "c_fuel": return "+" + Mathf.RoundToInt((float)(SweepSim.FuelTankPct * l * 100)) + "%";
                case "c_crit": return (5 * l) + "%";
                case "c_double": return (10 * l) + "%";
                case "c_magnet": return l > 0 ? Loc.T("반경 +") + (40 + 20 * l) : Loc.T("없음");
                case "c_over": return l > 0 ? Loc.T("마지막 5초 ×2") : Loc.T("없음");
                case "d_n": return l > 0 ? (1 + l) + Loc.T("대") : Loc.T("없음");   // 10-31 실제는 DroneCount = 1 + 단계 · 전엔 안 산 칸도 2대 · 첫 칸 3대로 보였다
                case "d_spd": return Mathf.Max(0.4f, 1 - 0.1f * l).ToString("0.0") + Loc.T("초마다");
                case "d_reach": return Loc.T("거리 ") + (80 + 15 * l);
                case "d_mag": return "+" + (25 * l) + "%";
                case "d_sig": return (3 + 2 * l) + Loc.T("초");
                case "d_grade": return Loc.T("피해 ") + "×" + (1 + l);   // 10-31 실제 피해는 잔해 단단함을 따라 커진다(DroneDmg) — 배수로
                case "d_fix": return (6 * l) + "%";
                case "d_pair": return l > 0 ? Loc.T("둘씩") : Loc.T("하나씩");
                case "d_fact": return "+" + l + Loc.T("대");
                case "b_n": return Loc.T("공격마다 +") + (0.2f * l).ToString("0.#") + "%";
                case "c_find": return Loc.T("판마다 ") + l + Loc.T("번");
                case "s_speed": return Loc.T("공격마다 ") + (1.2f + 0.2f * sim.Lv("b_n") + 0.25f * l).ToString("0.##") + "%";
                case "b_pr": return Loc.T("반경 ") + (260 + 30 * l);
                case "b_cap": return (40 + 15 * l) + Loc.T("개");
                case "b_pf": return "×" + (1 + 0.25f * l).ToString("0.00");
                case "b_br": return "+" + (15 * l) + "%";
                case "b_chain": return Mathf.Min(85, 30 + 7 * l) + "%";
                case "b_pack": return Loc.T("개당 +") + (2 + 1.2f * l).ToString("0.0") + "% · " + Loc.T("최대") + " ×3";
                case "o_wide": return Loc.T("맵 크기 ×") + (sim.BoAt(SweepSim.WidenAt(l)) / sim.BoAt(SweepSim.WideStart)).ToString("0.00");   // 🗺 11-13 새 게임 맵 대비 바깥 반지름
                case "e_val": return "×" + (Mathf.Pow(1.25f, Mathf.Min(10, l)) * Mathf.Pow(1.05f, Mathf.Max(0, l - 10))).ToString("0.00");
                case "e_vault": return "+" + (50 * l) + "%";
                case "e_convoy": return l <= 0 ? Loc.T("없음") : l == 1 ? Loc.T("호송대 +1") : l == 2 ? Loc.T("+ 큰 금고") : Loc.T("+ 두 줄");
                case "s_tanker": return l <= 0 ? Loc.T("없음") : l == 1 ? Loc.T("보급선 +1") : l == 2 ? Loc.T("+ 연료통 둘") : Loc.T("+ 셔틀 두 대");
                case "b_tank": return l <= 0 ? Loc.T("없음") : "×" + (0.5f + 0.25f * (l - 1)).ToString("0.##");
                case "b_det": return l <= 0 ? Loc.T("없음") : Loc.T("몫") + " " + l;
                case "e_att": return "+" + (40 * l) + "%";
                case "e_quest": return "+" + (25 + 10 * l) + "%";
                case "e_talk": return Loc.T("기한 +") + l + Loc.T("판");
                case "e_tip": return (25 + 10 * l) + "%";
                case "e_save": return Loc.T("이자 ") + (2 * l) + "%";
                case "e_guard": return Loc.T("상환 ") + (l > 0 ? 20 : 30) + "%";
                case "e_used": return "-" + (5 * l) + "%";
                case "l_more": case "l_free": case "l_jack": case "l_wild": case "l_again": return l > 0 ? Loc.T("켜짐") : Loc.T("꺼짐");   // 🎟 10-06 복권 칸
                case "l_luck": return Loc.T("당첨 +") + (30 * l) + "%";
                // 🌳 11-13 새 스킬 68
                case "z_belt": case "z_jup": case "z_sat": case "z_ura": case "z_nep": case "z_kui": case "z_oort": case "z_helio": case "z_inter":
                    { int zi = System.Array.IndexOf(new[] { "z_belt", "z_jup", "z_sat", "z_ura", "z_nep", "z_kui", "z_oort", "z_helio", "z_inter" }, id); return Loc.T("피해") + " ×" + Mathf.Pow((float)SweepSim.PlanetCareK[zi], l).ToString("0.00"); }
                case "c_final": return Loc.T("피해") + " ×" + Mathf.Pow(1.1f, l).ToString("0.00");
                case "e_final": return Loc.T("잔해 값") + " ×" + Mathf.Pow(1.06f, l).ToString("0.00");
                case "t_line": return "+" + (30 * l) + "%";
                case "e_moonv": case "t_ore": case "t_cryst": return "+" + (40 * l) + "%";
                case "c_first": return "+" + (15 * l) + "%";
                case "e_chip": case "c_big": case "c_frzx": case "y_holeval": return "+" + (20 * l) + "%";
                case "v_launch": case "b_rock": case "c_pierce": return "+" + (25 * l) + "%";
                case "e_storm": return "×" + (1.5f + 0.25f * l).ToString("0.##");
                case "t_rover": case "t_comet": case "e_relic": return "+" + (50 * l) + "%";
                case "v_legfuel": return "+" + (0.4f * l).ToString("0.#") + Loc.T("초");
                case "t_vein": return "+" + (30 * l) + "%";
                case "v_arrive": return l + Loc.T("발");
                case "v_chase": case "t_gust": return "+" + (20 * l) + "%";
                case "v_reclaim": return "+" + (8 * l) + "%";
                case "y_weapval": case "y_chainval": case "g_tri": return "+" + (15 * l) + "%";
                case "h_salvo": return Loc.T("잔해당") + " +" + l + "%";   // 🖱 11-14 손 조작 연계 5
                case "h_salvogate": return "×" + (0.35f + 0.1f * l).ToString("0.##");
                case "h_markhop": return l <= 0 ? Loc.T("없음") : Loc.T("거리") + " " + (160 + 60 * l);
                case "h_markchain": return l <= 0 ? Loc.T("없음") : Loc.T("반경") + " " + (50 + 20 * l);
                case "h_markdrone": return "+" + (30 * l) + "%";
                case "t_spot": return "×" + (2 + 0.5f * l).ToString("0.#");
                case "b_long": return "+" + (0.5f * l).ToString("0.#") + Loc.T("초");
                case "v_sweep": return "−" + (12 * l) + "%";
                case "t_ice": return "+" + (20 * l) + "% · +" + l + Loc.T("초");
                case "s_cell": return l > 0 ? "+" + (1 + l) + Loc.T("초") : Loc.T("없음");
                case "v_front": return "+" + (6 * l) + "%";
                case "y_dronecrit": return l > 0 ? (20 + 20 * l) + "%" : Loc.T("없음");
                case "c_shard": return "+" + l;
                case "b_echo": return l > 0 ? Loc.T("반경 ") + (45 + 15 * l) : Loc.T("없음");
                case "d_gate": return l > 0 ? Loc.T("관문 공격 ") + (30 * l) + "%" : Loc.T("없음");
                case "y_blastgate": case "e_wave": return "+" + (30 * l) + "%";
                case "t_knot": return "×" + (1.3f + 0.1f * l).ToString("0.0");
                case "b_knot": return (30 * l) + "%";
                case "y_holegate": return "+" + (40 * l) + "%";
                case "t_rev": return "×" + (1.6f + 0.15f * l).ToString("0.00");
                case "b_nova": return "+" + (12 * l) + "%";
                case "t_cal": return "×" + (1.5f + 0.1f * l).ToString("0.0");
                case "w_orb_p": case "w_whip_p": case "w_mine_p": case "w_vac_p": case "w_holo_p": case "w_mag_p": case "w_rail_p": return Loc.T("피해 +") + (25 * l) + "%";
                case "w_orb_q": case "w_whip_q": case "w_mine_q": case "w_vac_q": case "w_holo_q": case "w_mag_q": case "w_rail_q": return Loc.T("발동 +") + (15 * l) + "%";
            }
            return l.ToString();
        }

        // 파산 뒤 화면은 격납고 (SweepHudHangar.cs · 09-26) — 경력 6칸은 영구 강화로 바꿨다

    }
}
