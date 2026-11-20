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

        class GTile { public int stat, j, lpar = -1; public Vector2Int cell; }
        static List<GTile> gtiles;
        public int TileOfNode(string id) { if (gtiles == null) return -1; int ni = SweepSim.NodeAt(id); return gtiles.FindIndex(t => t.stat == ni && t.j == 1); }   // 칸 id → 칸 번호
        public int TileOf(string id) { if (gtiles == null) return -1; int n = SweepSim.NodeAt(id); for (int k = 0; k < gtiles.Count; k++) if (gtiles[k].stat == n) return k; return -1; }   // 에디터 시험용 — 노드 이름으로 칸 번호
        public float userZ = 1f; public Vector2 pan;                         // 에디터 시험용 — UxCapture 가 리플렉션으로 넣는다 (옛 트리 줌 · 끌기 자리)


        static void BuildGraph()
        {
            gtiles = new List<GTile>();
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
            }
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

        public void TestHoverNode(string id) { if (gtiles == null) BuildGraph(); testHoverK = -1; for (int k = 0; k < gtiles.Count; k++) if (gtiles[k].stat >= 0 && SweepSim.Nodes[gtiles[k].stat].id == id) { testHoverK = k; testFocusK = k; break; } }   // 에디터 시험용 — 칸 이름으로 말풍선
        public int testFocusK = -1, testHoverK = -1; public float testFocusDx, testZoom = -1;   // 에디터 시험용 — 이 칸을 가로 자리 dx(−0.5~0.5)로 · 이 칸에 마우스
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

        // ───────────────────────── 📐 정비 도면 (10-01 사장님 「싸 보인다 · 지저분」 → 시안 A 승인 · https://claude.ai/artifact/WV1DvQ4hB4ciFTTHXBCwTf)
        // 청사진 모눈 · 칸은 얇은 상자 + 살 수 있으면 숨 쉬는 꺾쇠 · 안 산 선 점선 / 산 선 금색 · 잠김은 도트 자물쇠 · 설명은 오른쪽 고정 판
        // 누르면 꾹 눌렸다 튀고 「승인」 도장 · 다음 칸으로 금색 선이 그려진다
        static readonly Color BpBg = new Color(0.039f, 0.086f, 0.149f), BpBox = new Color(0.043f, 0.102f, 0.173f), BpEdge = new Color(0.114f, 0.227f, 0.361f);
        int pendingBuy = -1;
        // 🔀 11-07 사장님 「주포 특화 선택할 때 예 · 아니요 모달로 물어보자」 — 갈림을 정하는 칸(★ 주포 특화 · 종합 쪽 첫 전투 칸)은 사기 전에 묻는다
        int branchAsk = -1; bool branchOk; int builtForm = -1; static int graphForm; static bool graphSpare;   // 🔫 BuildGraph 가 그릴 형태 (static)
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
            return SweepSim.Nodes[i].id == "r_spare";                            // ◇ 예비 포신 — 형태부터 고른다 (11-20 주포 형태 칸은 장비 창으로 · 카드에 없음)
        }
        void BranchAskDraw()
        {
            if (branchAsk < 0 || gtiles == null || branchAsk >= gtiles.Count) { branchAsk = -1; return; }
            SparePick();
        }

        bool BpBtn(Rect r, string s, bool hot = false)
        {
            bool ov = r.Contains(Event.current.mousePosition);
            GUI.color = ov ? new Color(0.06f, 0.14f, 0.235f) : BpBox; GUI.DrawTexture(r, white);
            Frame(r, hot ? SweepGame.Amber : ov ? new Color(0.18f, 0.37f, 0.56f) : BpEdge, 1);
            GUI.color = Color.white; Lbl(r, s, center);
            return Bt(r, GUIContent.none, GUIStyle.none);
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
        void Bay()
        {
            int gkey = sim.FormShip * 4 + (sim.M.company >= 2 ? 100 : 0);
            if (gtiles != null && builtForm != gkey) gtiles = null;   // 🔫 길 · 형태를 고르거나 새 회사면 트리를 다시
            if (gtiles == null) { graphForm = sim.FormShip; graphSpare = sim.M.company >= 2; BuildGraph(); builtForm = gkey; }
            if (gearOpen) GearWindow(); else SkillsWindow();   // 🃏 11-18 스킬 창 A안 (SweepHudSkills.cs)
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
