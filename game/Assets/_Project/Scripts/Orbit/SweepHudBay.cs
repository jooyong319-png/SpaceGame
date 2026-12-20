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
        public int TestTip = -1;                                               // 에디터 시험용 — 마우스 없이 칸 설명 띄우기
        // ✨ 09-29 사장님 「스킬 찍을 때 이펙트 + 애니」 — 칸 튕김 · 흰빛 · 다음 칸으로 흐르는 빛 · 쓴 돈이 떠오른다 (화려하되 정돈)
        readonly Dictionary<int, float> tileBuyT = new Dictionary<int, float>();   // 칸(타일) 번호 → 산 시각
        readonly List<(int from, int to, float t0)> buyFlows = new List<(int, int, float)>();
        readonly List<(int k, string txt, float t0)> buyCoins = new List<(int, string, float)>();
        public void TestBuyFx(int k) { if (gtiles != null && k >= 0 && k < gtiles.Count) testBuyFxK = k; }   // 에디터 시험용 — 다음 OnGUI 에서 그 칸 구매 연출만 (11-27 화면 좌표가 맞게)   // 에디터 시험용
        public int TileCount => gtiles != null ? gtiles.Count : 0;
        Vector2 pan;
        public void TestStartTreeIntro() { OpeningStart(); }

        static int graphShip = -1;                                              // 🔫 11-25 그래프를 지은 배 — 배 전용 칸은 그 배 것만 (a4a9fe48 원본의 graphForm)
        void EnsureGraph() { if (gtiles != null && graphShip == sim.Ship) return; if (gtiles != null) { panelK = -1; tileBuyT.Clear(); buyFlows.Clear(); buyCoins.Clear(); } graphShip = sim.Ship; BuildGraph(); }   // 배를 바꾸면 트리를 다시 (칸 번호가 바뀐다)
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
        public void OnForkChosen(int fork, int side) { if (fork >= 0 && fork < forkCutAt.Length) forkCutAt[fork] = Time.unscaledTime; OrbitSfx.Play("clank", 0.6f, 0.05f, 0f); }   // ✂ 반대쪽 회로선이 빨갛게 끊긴다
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

        string TileName(int k) { var t = gtiles[k]; if (t.stat < 0) return Loc.T("청소선"); return sim.NodeName(t.stat); }

        // 🎨 12-03 사장님 「허전해 · 외적 퀄리티」 — 회로판 그림 (Resources/tree: 머리 모듈 9 · 칩 틀 3 · 기판 · 상자 테)
        static readonly Dictionary<string, Texture2D> treeArt = new Dictionary<string, Texture2D>();
        static Texture2D TreeArt(string name)
        {
            if (!treeArt.TryGetValue(name, out var t)) { t = Resources.Load<Texture2D>("tree/" + name); if (t != null) t.filterMode = FilterMode.Point; treeArt[name] = t; }
            return t;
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
        static Texture2D blackHoleGlyph;
        static Texture2D BlackHoleGlyph()
        {
            if(blackHoleGlyph!=null)return blackHoleGlyph;
            const int size=24;
            blackHoleGlyph=new Texture2D(size,size,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name="Black hole skill glyph"};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float dx=x-11.5f,dy=y-11.5f;
                float radial=Mathf.Sqrt(dx*dx+dy*dy);
                float tilt=dy+dx*.3f;
                float disk=dx*dx/110f+tilt*tilt/17f;
                Color c=Color.clear;
                if(radial>=5&&radial<=7)c=new Color(.8f,.9f,1,1);
                if(disk>.65f&&disk<1.2f)c=Color.white;
                if(radial<4.7f)c=new Color(.025f,.045f,.075f,1);
                pixels[y*size+x]=c;
            }
            blackHoleGlyph.SetPixels(pixels);blackHoleGlyph.Apply(false,true);return blackHoleGlyph;
        }
        void DrawIcon(Rect r, string id)
        {
            var glyph=GlyphForSkill(id);
            if(glyph){GUI.DrawTexture(r,glyph);return;}
            if (iconTex == null) iconTex = Resources.Load<Texture2D>("tree_icons");
            string ik = id; for (int hop = 0; hop < 4 && SweepSim.IconAlias.TryGetValue(ik, out var al); hop++) ik = al;   // 별칭이 다른 별칭을 가리켜도 끝까지
            if(ik=="b_n"){GUI.DrawTexture(r,BlackHoleGlyph());return;}
            int idx = System.Array.IndexOf(SweepSim.IconOrder, ik);
            if (idx >= 46) idx++;   // 그림 파일의 옛 무기고 자리 이후 아이콘 좌표는 유지
            if (iconTex == null || idx < 0) return;
            int cols = 8, rows = Mathf.Max(1, iconTex.height / 96);
            float cw = 1f / cols, ch = 1f / rows;
            GUI.DrawTextureWithTexCoords(r, iconTex, new Rect((idx % cols) * cw, 1f - (idx / cols + 1) * ch, cw, ch));
        }

        // ───────────────────────── 📐 정비 도면 (10-01 사장님 「싸 보인다 · 지저분」 → 시안 A 승인 · https://claude.ai/artifact/WV1DvQ4hB4ciFTTHXBCwTf)
        // 청사진 모눈 · 칸은 얇은 상자 + 살 수 있으면 숨 쉬는 꺾쇠 · 안 산 선 점선 / 산 선 금색 · 잠김은 도트 자물쇠 · 설명은 오른쪽 고정 판
        // 누르면 꾹 눌렸다 튀고 「승인」 도장 · 다음 칸으로 금색 선이 그려진다
        static readonly Color BpBg = new Color(0.039f, 0.086f, 0.149f), BpMinor = new Color(0.055f, 0.133f, 0.22f), BpMajor = new Color(0.07f, 0.188f, 0.322f),
            BpBox = new Color(0.043f, 0.102f, 0.173f), BpEdge = new Color(0.114f, 0.227f, 0.361f), BpTile = new Color(0.169f, 0.29f, 0.431f), BpWire = new Color(0.169f, 0.329f, 0.502f), BpStrip = new Color(0.031f, 0.071f, 0.122f);
        int panelK = -1;
        int forkCompare = -1;
        readonly Vector2[] forkScroll = new Vector2[2];
        void OpenForkComparison(int fork) { forkCompare = fork; forkScroll[0] = forkScroll[1] = Vector2.zero; planetForkPurchase = -1; }

        bool BpBtn(Rect r, string s, bool hot = false)
        {
            bool ov = r.Contains(Event.current.mousePosition);
            GUI.color = ov ? new Color(0.06f, 0.14f, 0.235f) : BpBox; GUI.DrawTexture(r, white);
            Frame(r, hot ? SweepGame.Amber : ov ? new Color(0.18f, 0.37f, 0.56f) : BpEdge, 1);
            GUI.color = Color.white; Lbl(r, s, center);
            return Bt(r, GUIContent.none, GUIStyle.none);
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

        Rect testArea; float testK;
        /// <summary>에디터 촬영 점검용 — 이 칸 첫 타일이 지난 프레임 정비고 화면 안에 있었나</summary>
        public void TestTreeFocus(Vector2 cell) { if (testK > 0) pan = testArea.center - testArea.position - new Vector2(9, 9) - Vector2.Scale(cell, new Vector2(testK, testK * TreeStep.y / TreeStep.x)); }
        public void TestTreeFocusId(string id) => FocusTreeId(id);
        void FocusTreeId(string id) { int k = TileOf(id); if (k < 0) return; int i = gtiles[k].stat; EnsurePlanetMap(); var n = planetLayout.byStat[i]; foreach (var candidate in planetLayout.stages) if (candidate.stat == i && candidate.zone <= sim.ZoneOpen) { n = candidate; if (planetLayout.IsNext(sim, candidate)) break; } FocusPlanet(n.zone); if (n != null) { planetView.x = -n.position.x * planetView.zoom; planetView.y = -n.position.y * planetView.zoom; planetSelected = i; SavePlanetView(); } }
        public bool TestTileSeen(string id) { int k = TileOf(id); return k >= 0 && planetNodeRects.TryGetValue(gtiles[k].stat, out var r) && planetArea.Overlaps(r); }
        public int TileOf(string id) { EnsureGraph(); int ni = System.Array.FindIndex(SweepSim.Nodes, x => x.id == id); for (int k = 0; k < gtiles.Count; k++) if (gtiles[k].stat == ni && gtiles[k].j == 1) return k; return -1; }   // 에디터 촬영용 — 노드 첫 칸 번호

        public int testTip = -1; public string testTipId;                  // 에디터 시험용 — 툴팁 강제로 띄우기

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
