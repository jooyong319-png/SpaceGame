using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;
using Card = SalvageRun.Orbit.Sim.SweepSim.SkillCard;
using CSt = SalvageRun.Orbit.Sim.SweepSim.CardSt;

namespace SalvageRun.Orbit
{
    // 🃏 11-18 정비소 스킬 창 A안 (사장님 「지금 구조를 싹 갈아엎어도 돼 · 테마로 나눠 위에 버튼 · 정말 디테일하게」 · 시안 skill-window.html 승인 · wiki/plan-level-1118.md §5)
    //    위 6탭 · 왼쪽 현재 빌드 · 가운데 카드(지금 성장 → 보유 → 다음 행성) · 오른쪽 상세 · 아래 구매 / 출동. 매핑은 Sim/SweepSim.Cards.cs · 구매는 BuyTile 그대로
    //    마우스 · 키보드 (Tab 구역 이동 · Q E 탭 · 방향키 카드 · Enter 구매)
    public partial class SweepHud
    {
        public static bool CardSkills = true;                                  // 🃏 false = 옛 회로 트리 (SweepHudBay.Bay)

        // 색 — 시안 팔레트
        static readonly Color SkBg = new Color(0.031f, 0.059f, 0.11f), SkPanel = new Color(0.063f, 0.106f, 0.169f), SkLine = new Color(0.161f, 0.22f, 0.294f),
            SkCardBg = new Color(0.067f, 0.118f, 0.188f), SkSelBg = new Color(0.169f, 0.157f, 0.122f), SkTabBg = new Color(0.078f, 0.129f, 0.2f), SkAmber = new Color(0.96f, 0.71f, 0.33f),
            SkMuted = new Color(0.545f, 0.604f, 0.69f), SkInk = new Color(0.878f, 0.906f, 0.929f), SkBox = new Color(0.051f, 0.09f, 0.149f);
        static readonly string[] SkStHex = { "f5b653", "e59a86", "bda1df", "8ba1bc", "b4ad96", "83c7ac" };   // 구매 가능 · 돈 부족 · 코어 부족 · 행성 잠금 · 부모 잠금 · 완료
        static readonly string[] SkStKo = { "구매 가능", "돈 부족", "코어 부족", "행성 잠금", "부모 잠금", "완료" };
        static readonly string[] SkLegEn = { "Buy", "Cash", "Core", "Planet", "Prereq", "Done" };   // 범례는 영어만 짧게 (한 줄에 여섯)
        static Color SkStCol(CSt s) { ColorUtility.TryParseHtmlString("#" + SkStHex[(int)s], out var c); return c; }

        int skTab, skFocus = 1, skChild = -1, skLastFrame = -9, skStFrame = -1, skModalFrame = -9, skDetailN;
        Card skSel; readonly Card[] skTabSel = new Card[SweepSim.CardTabs]; readonly float[] skScroll = new float[SweepSim.CardTabs];
        bool skOwnOpen, skFirstNote, skEvoNote, skAllOpen; float skDetScroll, skAllScroll, skToastT, skBigKeyT = -9;
        string skToast; Card skDenyCard; float skDenyT = -9;
        readonly Dictionary<Card, int> skGroup = new Dictionary<Card, int>();          // 0 지금 성장 · 1 보유 · 2 다음 행성 (정비소에 들어올 때 한 번 — 사는 동안 순서 고정)
        readonly Dictionary<Card, int> skRecKind = new Dictionary<Card, int>(); readonly List<Card> skRecOrder = new List<Card>();
        readonly Dictionary<Card, (CSt st, int n)> skSt = new Dictionary<Card, (CSt, int)>();
        readonly Dictionary<Card, float> skBuyAt = new Dictionary<Card, float>();
        readonly List<(Card c, string txt, float t0)> skCoins = new List<(Card, string, float)>();
        readonly List<(Card c, Rect r)> skCardRects = new List<(Card, Rect)>();            // 이번 그림의 카드 자리 (목록 안 좌표) — 키보드 이동 · 자동 스크롤
        readonly Dictionary<string, string> skWrapCache = new Dictionary<string, string>();
        GUIStyle skL, skC, skR, skLM;
        public string TestSkillsSel;                                           // 에디터 시험용 — 이 노드(id)의 카드를 고른 채로
        public void TestSkillsReset() { skLastFrame = -9; skGroup.Clear(); skAllOpen = false; for (int t = 0; t < skScroll.Length; t++) skScroll[t] = 0; }   // 에디터 시험용 — 다시 들어온 셈
        public void TestSkillsGo(string id) { var c = SweepSim.CardOfNode(SweepSim.NodeAt(id)); if (c == null) return; SkGo(c); if (c.Multi && c.nodes[0] != SweepSim.NodeAt(id)) skChild = SweepSim.NodeAt(id); }   // 에디터 시험용
        public void TestSkillsBuy() { if (skSel != null) SkTryBuy(skSel, SkBuyNode(skSel), false); }   // 에디터 시험용
        public void TestSkillsAll(bool on) { skAllOpen = on; skAllScroll = 0; }   // 에디터 시험용

        // ───────────────────────── 상태 · 글
        (CSt st, int n) SkState(Card c)
        {
            if (skStFrame != Time.frameCount) { skSt.Clear(); skStFrame = Time.frameCount; }
            if (!skSt.TryGetValue(c, out var v)) { var st = sim.CardStatus(c, out int n); skSt[c] = v = (st, n); }
            return v;
        }
        static string SkPlain(string s) { if (string.IsNullOrEmpty(s)) return s; int i = 0; while (i < s.Length && !char.IsLetterOrDigit(s[i])) i++; return s.Substring(i).Trim(); }   // ◆ ★ ✦ 머리 표시 빼기
        string SkNodeName(int n) { var s = SkPlain(sim.NodeName(n)); var f = Loc.T("주포 형태 · "); if (s.StartsWith(f)) return s.Substring(f.Length); const string fk = "주포 형태 · "; if (s.StartsWith(fk)) return Loc.T(s.Substring(fk.Length)); return s; }   // 형태 이름은 두 조각을 이어 만들어 영어에서도 한국어로 남는다 — 뒤 조각만 번역
        string SkTitle(Card c)
        {
            if (c.formSuffix != null) { var ns = sim.CardNodes(c); return ns.Count > 0 ? SkNodeName(ns[0]) : Loc.T(c.title); }
            if (c.title == "응용" && c.nodes.Count > 0) { var b = SkNodeName(SweepSim.NodeAt(SweepSim.Nodes[c.nodes[0]].id.Substring(0, SweepSim.Nodes[c.nodes[0]].id.Length - 2))); return b + " " + Loc.T("응용"); }   // 「궤도 포격 응용」
            if (c.title != null) return Loc.T(c.title);
            return SkNodeName(c.nodes[0]);
        }
        string SkDesc(Card c, int n)
        {
            if (c.formSuffix != null && n < 0 && !sim.FormChosen) return Loc.T("주포 형태를 고르면 그 형태 전용 칸으로 바뀜");
            if (c.Multi && c.grp == 'M') { var sb = new System.Text.StringBuilder(); int k = 0; foreach (var x in c.nodes) { if (SweepSim.Retired(x)) continue; if (k++ > 0) sb.Append(" · "); sb.Append(SkNodeName(x)); if (k >= 4) break; } return sb.ToString(); }
            int d = n >= 0 ? n : c.nodes.Count > 0 ? c.nodes[0] : -1;
            return d < 0 ? "" : sim.NodeDesc(d).Split('\n')[0];
        }
        string SkTag(Card c) => c.grp == 'S' ? Loc.T("수치") : c.grp == 'F' ? Loc.T("기능") : c.grp == 'A' ? Loc.T("각성") : c.grp == 'X' ? Loc.T("최종") : Loc.T("묶음");
        static readonly string[] SkKindKo = { "수치", "새 효과", "시너지" };
        /// <summary>상태 한 줄의 값 — 가격 · 부족액 · 코어 · 도착할 행성 · 먼저 살 카드</summary>
        string SkStVal(Card c, CSt st, int n, out string lab, bool sh = false)
        {
            lab = Loc.T(SkStKo[(int)st]);
            switch (st)
            {
                case CSt.Buy: return sh ? KNum.Short(sim.TileCost(n)) : KNum.Fmt(sim.TileCost(n));
                case CSt.Cash: return "-" + (sh ? KNum.Short(System.Math.Ceiling(sim.TileCost(n) - sim.S.cash)) : KNum.Need(sim.TileCost(n) - sim.S.cash));
                case CSt.Core: return Loc.T("코어") + " " + sim.S.keys + "/1";
                case CSt.Done: return n >= 0 ? "Lv " + sim.S.lv[n] + "/" + SweepSim.Nodes[n].max : "Lv " + sim.CardLv(c) + "/" + sim.CardMax(c);
                case CSt.Planet:
                    if (sim.CapLocked(n)) return Loc.T("관문 파괴");
                    if (SweepSim.EndlessNode(n)) return Loc.T("무한 궤도");
                    if (SweepSim.Ring4(SweepSim.Nodes[n].id) && sim.Lv("p_jup") <= 0) return SweepSim.ZoneName[SweepSim.RankOf(SweepSim.OJupiter)];
                    return SweepSim.ZoneName[Mathf.Min(SweepSim.LastRank, sim.NextZone(n))];
            }
            if (n < 0) return Loc.T("주포 형태");                                    // 형태 전용 카드 — 아직 형태를 안 골랐다
            var id = SweepSim.Nodes[n].id;
            if (sim.State(n) == NodeSt.Locked)
            {
                if (SweepSim.IsWeaponNode(id) && sim.WeaponFull) { lab = Loc.T("보유 한도"); return Loc.T("보조 무기") + " " + sim.OwnedWeapons + "/" + sim.WeaponMax; }
                if (sim.FormBillLocked(n)) { lab = Loc.T("청구서 잠금"); return SweepSim.Bills[SweepSim.FormBill - 1].t; }
                if (sim.TreeLocked(n)) return id == "m3_awk" || id == "m3_core" || id == "mg_omen" || id == "mg_echo" ? Loc.T("형태 각성") : SweepSim.IsForm(id) ? Loc.T("다른 형태 선택") : Loc.T("주포 형태");
                if (id == "r_spare") return Loc.T("둘째 회사");
                return Loc.T("잠김");
            }
            if (id == "w_slot2" && !sim.AnyWeapon) return Loc.T("보조 무기 1개");
            int b = SkBlocker(n, out int need);
            return b < 0 ? Loc.T("앞 칸") : SkNodeName(b) + (need > 1 ? " " + need : "");
        }
        /// <summary>노드를 막는 앞 노드 (State 의 Hidden 조건 그대로) · need = 필요한 단계</summary>
        int SkBlocker(int n, out int need)
        {
            need = 1; var nd = SweepSim.Nodes[n];
            foreach (var p in nd.par) { int q = SweepSim.NodeAt(p); if (q >= 0 && sim.S.lv[q] <= 0) return q; }
            if (SweepSim.Layout.TryGetValue(nd.id, out var pl) && pl.par != "R") { int q = SweepSim.NodeAt(pl.par); if (q >= 0) { int t = SweepSim.TileLv(q, pl.tile); if (sim.S.lv[q] < t) { need = t; return q; } } }
            return -1;
        }
        string SkWrap(string s, float w, int lines)
        {
            string key = s + "|" + (int)w + "|" + lines + (Loc.En ? "e" : "k");
            if (skWrapCache.TryGetValue(key, out var r)) return r;
            if (skWrapCache.Count > 600) skWrapCache.Clear();
            var all = Loc.En ? EnWrap(s, w) : KWrap(s, 13, w);
            var ls = all.Split('\n');
            if (ls.Length > lines) { ls[lines - 1] = ls[lines - 1].TrimEnd() + "…"; all = string.Join("\n", ls, 0, lines); }
            return skWrapCache[key] = all;
        }
        string EnWrap(string s, float w)
        {
            if (kwrapSt == null) kwrapSt = new GUIStyle(label) { wordWrap = false, richText = false };
            kwrapSt.fontSize = 13; var sb = new System.Text.StringBuilder(); string line = "";
            foreach (var word in s.Split(' '))
            {
                string t = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && kwrapSt.CalcSize(new GUIContent(t)).x > w * 0.97f) { sb.Append(line).Append('\n'); line = word; } else line = t;
            }
            return sb.Append(line).ToString();
        }
        void SkStyles()
        {
            if (skL != null) return;
            skL = new GUIStyle(label) { fontSize = 13, wordWrap = false, clipping = TextClipping.Clip, alignment = TextAnchor.UpperLeft };
            skC = new GUIStyle(skL) { alignment = TextAnchor.MiddleCenter }; skR = new GUIStyle(skL) { alignment = TextAnchor.UpperRight }; skLM = new GUIStyle(skL) { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow };
        }
        void SkRect(Rect r, Color bg, Color edge, float w = 1) { GUI.color = bg; GUI.DrawTexture(r, white); GUI.color = Color.white; if (w > 0) Frame(r, edge, w); }
        void SkDash(Rect r, Color c)
        {
            GUI.color = c; float d = 5, g = 4;
            for (float x = r.x; x < r.xMax; x += d + g) { float l = Mathf.Min(d, r.xMax - x); GUI.DrawTexture(new Rect(x, r.y, l, 1), white); GUI.DrawTexture(new Rect(x, r.yMax - 1, l, 1), white); }
            for (float y = r.y; y < r.yMax; y += d + g) { float l = Mathf.Min(d, r.yMax - y); GUI.DrawTexture(new Rect(r.x, y, 1, l), white); GUI.DrawTexture(new Rect(r.xMax - 1, y, 1, l), white); }
            GUI.color = Color.white;
        }
        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        // ───────────────────────── 들어올 때 — 추천 · 묶음 (사는 동안 고정)
        void SkSnapshot()
        {
            skGroup.Clear(); skRecKind.Clear(); skRecOrder.Clear(); skFirstNote = skEvoNote = false; skStFrame = -1;
            foreach (var (c, k) in sim.CardRecommend()) { skRecKind[c] = k; skRecOrder.Add(c); }
            var nowBy = new List<Card>[SweepSim.CardTabs]; for (int t = 0; t < nowBy.Length; t++) nowBy[t] = new List<Card>();
            foreach (var c in SweepSim.Cards)
            {
                if (!sim.CardShown(c)) continue;
                var (st, _) = SkState(c); bool rec = skRecKind.ContainsKey(c);
                if (st == CSt.Planet || st == CSt.Parent) skGroup[c] = 2;
                else if (st == CSt.Done || sim.CardLv(c) > 0 && !rec || c.extra && !rec) skGroup[c] = 1;   // 심화 묶음은 추천일 때만 지금 성장
                else { skGroup[c] = 0; nowBy[c.tab].Add(c); }
            }
            foreach (var l in nowBy)
            {
                l.Sort((a, b) => { int ra = skRecOrder.IndexOf(a), rb = skRecOrder.IndexOf(b); if ((ra < 0) != (rb < 0)) return ra < 0 ? 1 : -1; if (ra != rb) return ra.CompareTo(rb); return SkCost(a).CompareTo(SkCost(b)); });
                for (int i = 4; i < l.Count; i++) skGroup[l[i]] = 1;                // 지금 성장은 최대 4장 · 남은 건 「보유 · 대기」로
            }
            skOwnOpen = false;   // 보유 중은 접어서 시작 (후반에 빽빽했다)
            try { skTab = Mathf.Clamp(PlayerPrefs.GetInt("orbit.cardTab", 0), 0, SweepSim.CardTabs - 1); } catch { skTab = 0; }
            if (!SkTabOpen(skTab)) skTab = 0;
            for (int t = 0; t < skTabSel.Length; t++) skTabSel[t] = null;
            if (skRecOrder.Count > 0 && !SkTabHasBuy(skTab) && SkTabOpen(skRecOrder[0].tab)) skTab = skRecOrder[0].tab;   // 이 탭에 살 게 없으면 첫 추천 탭으로
            skSel = SkPick(skTab); skChild = -1; skDetScroll = 0;
            if (!string.IsNullOrEmpty(TestSkillsSel)) { var tc = SweepSim.CardOfNode(SweepSim.NodeAt(TestSkillsSel)); if (tc != null) { skTab = tc.tab; skSel = tc; } }
        }
        bool SkTabHasBuy(int t) { foreach (var c in SweepSim.Cards) if (c.tab == t && skGroup.ContainsKey(c) && SkState(c).st == CSt.Buy) return true; return false; }
        double SkCost(Card c) { var (_, n) = SkState(c); return n >= 0 ? sim.TileCost(n) : double.MaxValue; }
        bool SkTabOpen(int t) { foreach (var c in SweepSim.Cards) if (c.tab == t && sim.CardShown(c) && SkState(c).st != CSt.Planet) return true; return false; }
        Card SkPick(int t)
        {
            foreach (var c in skRecOrder) if (c.tab == t && skGroup.TryGetValue(c, out int g) && g != 2) return c;
            Card best = null; foreach (var c in SweepSim.Cards) if (c.tab == t && skGroup.TryGetValue(c, out int g) && g == 0 && (best == null || SkCost(c) < SkCost(best))) best = c;
            if (best != null) return best;
            foreach (var c in SkList(t)) return c;
            return null;
        }
        /// <summary>탭의 카드 — 지금 성장(추천 순) · 보유 · 다음 행성(가까운 행성 순)</summary>
        List<Card> SkList(int t, int group = -1)
        {
            var l = new List<Card>();
            foreach (var c in SweepSim.Cards) if (c.tab == t && skGroup.TryGetValue(c, out int g) && (group < 0 || g == group)) l.Add(c);
            l.Sort((a, b) =>
            {
                int ga = skGroup[a], gb = skGroup[b]; if (ga != gb) return ga.CompareTo(gb);
                if (ga == 0) { int ra = skRecOrder.IndexOf(a), rb = skRecOrder.IndexOf(b); if ((ra < 0) != (rb < 0)) return ra < 0 ? 1 : -1; if (ra != rb) return ra.CompareTo(rb); return SkCost(a).CompareTo(SkCost(b)); }
                if (ga == 2) { int za = sim.CardZone(a), zb = sim.CardZone(b); if (za != zb) return za.CompareTo(zb); }
                if (ga == 1) { bool da = SkState(a).st == CSt.Done, db = SkState(b).st == CSt.Done; if (da != db) return da ? 1 : -1; }   // 보유 중 — 더 키울 수 있는 것 먼저 · 다 찬 것 뒤
                if (a.extra != b.extra) return a.extra ? 1 : -1;
                return a.min != b.min ? a.min.CompareTo(b.min) : a.order.CompareTo(b.order);
            });
            return l;
        }

        // ───────────────────────── 구매
        void SkTryBuy(Card c, int n, bool key)
        {
            if (c == null || n < 0) return;
            if (sim.State(n) != NodeSt.Can)
            {
                OrbitSfx.Play("clank", 0.35f, 0.05f, 0f); skDenyCard = c; skDenyT = Time.unscaledTime;
                string why = SkStVal(c, sim.NodeCardSt(n), n, out string lab); skToast = lab + " · " + why; skToastT = 1.6f;
                return;
            }
            bool big = c.grp == 'A' || c.grp == 'X' || SweepSim.KeyNodes.Contains(SweepSim.Nodes[n].id);
            if (key && big) { if (Time.unscaledTime - skBigKeyT < 0.6f) return; skBigKeyT = Time.unscaledTime; }   // 큰 각성은 연타 불가
            if (BranchAskNeeded(n))
            {   // 🔀 주포 형태 · 예비 포신 — 옛 확인 창(시험 사격 포함)을 그대로 쓴다
                if (gtiles == null) { graphForm = sim.FormShip; graphSpare = sim.M.company >= 2; BuildGraph(); builtForm = sim.FormShip * 4 + (sim.M.company >= 2 ? 100 : 0); }
                int k = TileOfNode(SweepSim.Nodes[n].id); if (k >= 0) { branchAsk = k; OrbitSfx.Play("tick", 0.6f); }
                return;
            }
            SkDoBuy(c, n);
        }
        void SkDoBuy(Card c, int n)
        {
            var nd = SweepSim.Nodes[n]; int lv0 = sim.S.lv[n]; double cash0 = sim.S.cash;
            if (!sim.BuyTile(n)) return;
            skStFrame = -1; int lv1 = sim.S.lv[n];
            PlayerPrefs.SetString("orbit.lastTile", nd.id);
            nodePulse[n] = 1; OrbitSfx.Play("buy", 0.7f, 0.01f, 0.15f); lastBuyBranch = nd.branch;
            skBuyAt[c] = Time.unscaledTime; if (cash0 - sim.S.cash >= 1) skCoins.Add((c, "-" + KNum.Short(cash0 - sim.S.cash), Time.unscaledTime));
            string nm = SkNodeName(n);
            bool mile = lv1 >= nd.max || SweepSim.NextTileAt(n, lv0) != SweepSim.NextTileAt(n, lv1);
            if (lv0 == 0 && !skFirstNote && c.grp != 'S') { skFirstNote = true; skToast = Loc.T("첫 획득") + " · " + nm; skToastT = 2.4f; }   // 알림은 한 정비에 첫 획득 1 · 기능 변화 1
            else if (lv0 > 0 && mile && !skEvoNote && c.grp != 'S') { skEvoNote = true; skToast = Loc.T("기능 변화") + " · " + nm + " Lv " + lv1; skToastT = 2.4f; }
            else { skToast = Loc.T("구매") + " · " + nm + " Lv " + lv1; skToastT = 1.4f; }
            if (nd.id == "e_shop") { roomGo = 5; roomGoAt = Time.unscaledTime + 0.5f; }
            else if (nd.id == "v_volley" && lv1 == 1) Guide(Loc.T("전탄 발사 해금 · 게이지가 차면 우클릭 자리로 (무기 2개부터)"));
            if (SweepSim.KeyNodes.Contains(nd.id)) BuyFx(skDetCenter, new Color(0.71f, 0.61f, 1f), true, Loc.T("핵심 해금!"));
            if (SweepSim.IsForm(nd.id) || SweepSim.FormOf(nd.id) != null) { gtiles = null; }   // 형태가 바뀌면 옛 트리 표도 다시
        }
        Vector2 skDetCenter;

        // ───────────────────────── 그리기
        void SkillsWindow()
        {
            SkStyles();
            var ev = Event.current;
            bool entering = Time.frameCount - skLastFrame > 2; skLastFrame = Time.frameCount;
            if (entering || skGroup.Count == 0) SkSnapshot();
            bool modal = branchAsk >= 0 || ModalUp; if (modal) skModalFrame = Time.frameCount;
            if (pendingBuy >= 0)
            {   // 🔀 확인 창에서 「예」 — 그 노드를 산다
                int pb = pendingBuy; bool ok = branchOk; pendingBuy = -1; branchOk = false;
                if (ok && gtiles != null && pb < gtiles.Count && gtiles[pb].stat >= 0) { int n = gtiles[pb].stat; var c = SweepSim.CardOfNode(n); if (c != null && sim.State(n) == NodeSt.Can) SkDoBuy(c, n); }
            }
            if (skSel != null && (!skGroup.ContainsKey(skSel) || skSel.tab != skTab)) skSel = SkPick(skTab);
            float X0 = ox + 14, W = 932;
            GUI.color = SkBg; GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;
            SkHeader(X0, W);
            var tabsR = new Rect(X0, 50, W, 46); SkTabs(tabsR, modal);
            var leftR = new Rect(X0, 104, 150, 444); var midR = new Rect(X0 + 158, 104, 516, 444); var detR = new Rect(X0 + 682, 104, 250, 444);
            SkBuild(leftR);
            skTutWant = skSel; skTutRect = default;
            SkCatalog(midR, modal);
            tutTileK = skTutRect.width > 0 ? 0 : -1; tutTile = skTutRect; tutNextK = -1;
            SkDetail(detR, modal);
            SkFooter(new Rect(X0, 554, W, 34), modal);
            tutFam = leftR; tutBayInfo = tabsR; tutBayPanel = detR;
            if (skAllOpen) SkAll(modal);
            if (!modal && !skAllOpen && Time.frameCount - skModalFrame > 1) SkKeys(ev);
            if (skToastT > 0)
            {
                skToastT -= UiDt * 0.5f; float a = Mathf.Clamp01(skToastT / 0.3f);
                string t = "<color=#ffdf95>" + skToast + "</color>"; float tw = skC.CalcSize(new GUIContent(t)).x + 28; var tr = new Rect(midR.center.x - tw / 2, midR.yMax - 52, tw, 30);
                GUI.color = new Color(0.04f, 0.06f, 0.1f, 0.94f * a); GUI.DrawTexture(tr, white); Frame(tr, new Color(SkAmber.r, SkAmber.g, SkAmber.b, a), 1); GUI.color = new Color(1, 1, 1, a); Lbl(tr, t, skC); GUI.color = Color.white;
            }
        }

        void SkHeader(float X0, float W)
        {
            var S = sim.S;
            Lbl(new Rect(X0, 12, 120, 26), "<size=18><b><color=#ffdf95>" + Loc.T("정비소") + "</color></b></size>", skL);
            float x = X0 + skL.CalcSize(new GUIContent("<size=18><b>" + Loc.T("정비소") + "</b></size>")).x + 16;
            float right = X0 + W;
            int unreadN = sim.Unread;
            var nr = new Rect(right - 118, 12, 118, 28);
            if (BpBtn(nr, Loc.T("궤도일보") + (unreadN > 0 ? "  <color=#ff8a7a>● " + unreadN + "</color>" : ""))) { newsOpen = true; newsSel = -1; }
            right = nr.x - 8;
            if (sim.ShopOpen)
            {
                int filled = 0; foreach (var pp in S.parts) if (pp >= 0) filled++;
                var b = new Rect(right - 150, 12, 150, 28); right = b.x - 8;
                if (BpBtn(b, Loc.T("<size=13><color=#ffdf95>부품 가게 ▸</color>  <color=#8a93a3>") + filled + "/5</color></size>", true)) { GoFlow(5); OrbitSfx.Play("tick", 0.6f); }
            }
            if (S.bill < SweepSim.Bills.Length && !sim.M.cleanReady && S.overdue)
            {   // 납부일 — 옛 정비고 머리와 같은 단추
                string bl = Loc.T("청구서 · ") + SweepSim.Bills[S.bill].t + " <color=#ffdf95>" + KNum.Fmt(sim.BillAmount) + "</color>" + Loc.T("  <color=#ff8a7a>오늘 납부일</color>") + (S.cash >= sim.BillAmount ? Loc.T("  <color=#6fcf97>▶ 눌러서 갚기</color>") : "");
                bool loanPay = S.cash < sim.BillAmount && sim.BillAmount - S.cash <= sim.LoanCap;
                if (loanPay) bl += Loc.T("  <color=#6fcf97>▶ 대출 ") + KNum.Need(sim.BillAmount - S.cash) + Loc.T(" 받아 갚기</color>");
                var br = Rect.MinMaxRect(x, 12, right, 40);
                if (BpBtn(br, Fit(bl, 13, br.width - 8, center, 13), S.cash >= sim.BillAmount || loanPay)) { if (S.cash >= sim.BillAmount) sim.PayBill(); else if (loanPay) RequestLoan(sim.BillAmount - S.cash, true); }
                return;
            }
            string loc = "<color=#8b9ab0>" + Loc.T("현재 위치") + "</color> <color=#e0e7ed>" + SweepSim.ZoneName[sim.ZoneOpen] + "</color>";
            if (sim.HasGate) loc += sim.GateReady ? "  <color=#3a4a5e>|</color>  <color=#ffb36b>" + sim.GateName + " " + Mathf.CeilToInt((float)sim.GateLeft * 100) + "%</color> <color=#8b9ab0>" + Loc.T("부수면") + " " + sim.NextName + "</color>" : "  <color=#3a4a5e>|</color>  <color=#ffb36b>" + sim.GateLockReason + "</color>";
            if (right - x > 40) Marquee(new Rect(x, 15, right - x - 8, 22), "<size=13>" + loc + "</size>", 13, label);
        }

        void SkTabs(Rect r, bool modal)
        {
            float gap = 5, w = (r.width - gap * 5) / 6;
            for (int t = 0; t < SweepSim.CardTabs; t++)
            {
                var b = new Rect(r.x + t * (w + gap), r.y, w, r.height);
                bool open = SkTabOpen(t), act = t == skTab, hov = !modal && b.Contains(Event.current.mousePosition);
                int nBuy = 0; bool fresh = false; int lockZ = int.MaxValue;
                foreach (var c in SweepSim.Cards)
                {
                    if (c.tab != t || !skGroup.ContainsKey(c)) continue;
                    var (st, n) = SkState(c);
                    if (st == CSt.Buy) { nBuy++; if (n >= 0 && sim.S.lv[n] <= 0 && c.grp != 'S') fresh = true; }
                    if (!open) lockZ = Mathf.Min(lockZ, sim.CardZone(c));
                }
                SkRect(b, act ? new Color(0.13f, 0.12f, 0.09f) : open ? (hov ? new Color(0.11f, 0.17f, 0.25f) : SkTabBg) : new Color(0.05f, 0.09f, 0.145f), act ? SkAmber : hov ? new Color(0.36f, 0.42f, 0.5f) : SkLine, 1);
                if (act) { GUI.color = SkAmber; GUI.DrawTexture(new Rect(b.x, b.yMax - 3, b.width, 3), white); GUI.color = Color.white; }
                if (skFocus == 0 && act) Frame(new Rect(b.x - 2, b.y - 2, b.width + 4, b.height + 4), new Color(1f, 0.87f, 0.58f), 1);
                string nm = Loc.T(SweepSim.CardTabKo[t]);
                string badge = open ? "" : Loc.T("잠김");   // 구매 수는 아래 줄 「구매 가능 N장」 하나로
                float bw = open ? 0 : skR.CalcSize(new GUIContent(badge)).x;
                Lbl(new Rect(b.x + 10, b.y + 5, b.width - bw - 24, 20), Fit("<color=#" + (act ? "f5b653" : open ? "e0e7ed" : "8b9ab0") + ">" + nm + "</color>", 13, b.width - bw - 24, skL, 13), skL);
                if (!open) Lbl(new Rect(b.xMax - bw - 10, b.y + 5, bw + 2, 20), "<color=#8b9ab0>" + badge + "</color>", skR);
                if (fresh) { GUI.color = SkAmber; GUI.DrawTexture(new Rect(b.xMax - 16, b.y + 10, 7, 7), white); GUI.color = Color.white; }   // 새 효과 점 하나
                string sub = open ? (nBuy > 0 ? "<color=#f5b653>" + string.Format(Loc.T("구매 가능 {0}장"), nBuy) + "</color>" : Loc.T("지금 살 것 없음")) : Loc.T("조건") + " · " + SweepSim.ZoneName[Mathf.Clamp(lockZ == int.MaxValue ? 0 : lockZ, 0, SweepSim.LastRank)];
                Lbl(new Rect(b.x + 10, b.y + 24, b.width - 16, 20), Fit("<color=#8b9ab0>" + sub + "</color>", 13, b.width - 16, skL, 13), skL);
                if (!modal && Bt(b, GUIContent.none, GUIStyle.none)) { SkSetTab(t); skFocus = 0; OrbitSfx.Play("tick", 0.45f); }
            }
        }
        void SkSetTab(int t)
        {
            if (t == skTab) return;
            skTabSel[skTab] = skSel; skTab = t; skSel = skTabSel[t] ?? SkPick(t); skChild = -1; skDetScroll = 0;
            try { PlayerPrefs.SetInt("orbit.cardTab", t); } catch { }
        }

        void SkBuild(Rect r)
        {
            var S = sim.S;
            SkRect(r, SkPanel, SkLine, 1);
            float x = r.x + 10, w = r.width - 20, y = r.y + 10;
            Lbl(new Rect(x, y, w, 20), "<b>" + Loc.T("현재 빌드") + "</b>", skL); y += 24;
            Lbl(new Rect(x, y, w, 18), "<color=#8b9ab0>" + Loc.T("주포") + "</color>", skL); y += 19;
            int fs = sim.FormShip; string fn = fs >= 2 ? SkNodeName(SweepSim.NodeAt(SweepSim.FormNode[fs])) : Loc.T("기본 빔");
            var sr = new Rect(x, y, w, 26); SkRect(sr, SkBox, SkLine, 1); Lbl(new Rect(sr.x + 7, sr.y, sr.width - 10, sr.height), Fit("<color=#ffdf95>" + fn + "</color>", 13, sr.width - 12, skLM, 12), skLM); y += 32;
            var own = new List<int>(); for (int k = 1; k < SweepSim.WeaponNode.Length; k++) if (sim.WeaponOwned(k)) own.Add(k);
            Lbl(new Rect(x, y, w, 18), "<color=#8b9ab0>" + Loc.T("보조 무기") + " " + own.Count + "/3</color>", skL); y += 19;
            for (int q = 0; q < 3; q++)
            {
                var wr = new Rect(x, y, w, 26);
                if (q < own.Count) { SkRect(wr, SkBox, SkLine, 1); Lbl(new Rect(wr.x + 7, wr.y, wr.width - 10, wr.height), Fit("<color=#c8d3e0>" + SkNodeName(SweepSim.NodeAt(SweepSim.WeaponNode[own[q]])) + "</color>", 13, wr.width - 12, skLM, 12), skLM); }
                else { SkDash(wr, new Color(0.22f, 0.29f, 0.38f)); Lbl(new Rect(wr.x + 7, wr.y, wr.width - 10, wr.height), "<color=#7d8ba0>" + (q < sim.WeaponMax ? Loc.T("비어 있음") : Loc.T("다음 행성")) + "</color>", skLM); }
                y += 28;
            }
            y += 4; int pn = 0; foreach (var pp in S.parts) if (pp >= 0) pn++;
            Lbl(new Rect(x, y, w, 18), "<color=#8b9ab0>" + Loc.T("부품") + " " + pn + "/5</color>", skL); y += 20;
            float pw = (w - 4 * 4) / 5;
            for (int q = 0; q < 5; q++)
            {
                var pr = new Rect(x + q * (pw + 4), y, pw, 22); bool has = S.parts[q] >= 0;
                SkRect(pr, has ? new Color(0.2f, 0.17f, 0.1f) : SkBox, has ? SkAmber : new Color(0.25f, 0.3f, 0.38f), 1);
                if (has) { GUI.color = SkAmber; GUI.DrawTexture(new Rect(pr.center.x - 3, pr.center.y - 3, 6, 6), white); GUI.color = Color.white; }
            }
            // 돈 — 아래에 붙인다
            double reserve = 0;
            if (S.bill < SweepSim.Bills.Length && !sim.M.cleanReady) reserve = System.Math.Max(0, System.Math.Min(sim.BillAmount, sim.BillAmount - S.runAvg * System.Math.Max(0, S.billDue - 1)));   // 청구 예약액 — 남은 판 벌이(평균)로 못 메우는 몫 · 안내값
            double inv = System.Math.Max(0, S.cash - reserve);
            float my = r.yMax - 128;
            GUI.color = SkLine; GUI.DrawTexture(new Rect(x, my, w, 1), white); GUI.color = Color.white; my += 8;
            Lbl(new Rect(x, my, w, 18), "<color=#8b9ab0>" + Loc.T("현금") + "</color>", skL); my += 18;
            Lbl(new Rect(x, my, w, 30), Fit("<color=#f5b653>" + KNum.Fmt(shown) + "</color>", 22, w, skL, 14), skL);
            { var cp = RoomPt(new Vector2(x + 30, my + 12)); CreditScreen = new Vector2(cp.x * scale, Screen.height - (cp.y + oy) * scale); }
            my += 32;
            void Row(string k, string v, string hex) { string kk = "<color=#8b9ab0>" + k + "</color>"; float kw = skL.CalcSize(new GUIContent(kk)).x; Lbl(new Rect(x, my, w, 18), kk, skL); Lbl(new Rect(x + kw + 4, my, w - kw - 4, 18), Fit("<color=#" + hex + ">" + v + "</color>", 13, w - kw - 4, skR, 13), skR); my += 20; }
            Row(Loc.T("청구 예약액"), KNum.Short(reserve), "d0a580");
            Row(Loc.T("투자 가능액"), KNum.Short(inv), "e0e7ed");
            Row(Loc.T("코어"), S.keys.ToString(), "d8ccff");
        }

        // ───────────────────────── 가운데 — 카드
        Rect skListR; float skListH;
        void SkCatalog(Rect r, bool modal)
        {
            var ev = Event.current;
            var all = SkList(skTab);
            Lbl(new Rect(r.x, r.y + 2, 300, 22), "<b>" + Loc.T(SweepSim.CardTabKo[skTab]) + "</b> <color=#8b9ab0>· " + string.Format(Loc.T("{0}장"), all.Count) + "</color>", skL);
            var ab = new Rect(r.xMax - 118, r.y, 118, 24);
            if (!modal && BpBtn(ab, Loc.T("<size=13>전체 스킬</size>"))) { skAllOpen = true; skAllScroll = 0; OrbitSfx.Play("tick", 0.5f); }
            var lr = new Rect(r.x, r.y + 30, r.width, r.height - 56); skListR = lr;
            float cols = 3, gap = 8, sbw = 8, cw = (lr.width - sbw - 4 - gap * (cols - 1)) / cols, ch = 132;
            if (!modal && ev.type == EventType.ScrollWheel && lr.Contains(ev.mousePosition)) { skScroll[skTab] += ev.delta.y * 22; ev.Use(); }
            float maxS = Mathf.Max(0, skListH - lr.height); skScroll[skTab] = Mathf.Clamp(skScroll[skTab], 0, maxS);
            float sy = skScroll[skTab];
            skCardRects.Clear();
            GUI.BeginGroup(lr);
            float y = -sy; var mp = Event.current.mousePosition;
            bool early = sim.ZoneOpen < 2; int farN = 0;
            for (int g = 0; g < 3; g++)
            {
                var arr = all.FindAll(c => skGroup[c] == g);
                string gn = g == 0 ? Loc.T("지금 성장") : g == 1 ? (arr.Exists(c => sim.CardLv(c) == 0) ? Loc.T("보유 중 · 대기") : Loc.T("보유 중")) : Loc.T("다음 행성");
                if (arr.Count == 0)
                {
                    if (g != 0) continue;
                    SkGroupTitle(new Rect(0, y, lr.width - sbw - 4, 20), gn, 0, false); y += 26;
                    var er = new Rect(0, y, lr.width - sbw - 4, 70); SkDash(er, new Color(0.15f, 0.2f, 0.28f));
                    Lbl(er, "<color=#6b7c94>" + Loc.T("지금 성장 없음") + "\n" + Loc.T("다음 행성 도착 대기") + "</color>", skC); y += 80; continue;
                }
                if (g == 1 && !skOwnOpen)
                {
                    var fb = new Rect(0, y, lr.width - sbw - 4, 22);
                    SkGroupTitle(fb, gn + " <color=#f5b653>" + arr.Count + "</color>  <color=#8b9ab0>" + Loc.T("펼치기") + " ▼</color>", -1, fb.Contains(mp));
                    if (!modal && Bt(fb, GUIContent.none, GUIStyle.none)) { skOwnOpen = true; OrbitSfx.Play("tick", 0.4f); }
                    y += 36; continue;
                }
                var tr = new Rect(0, y, lr.width - sbw - 4, 20);
                SkGroupTitle(tr, gn, arr.Count, false);
                if (g == 1) { var fb = new Rect(tr.xMax - 60, y - 1, 60, 20); Lbl(fb, "<color=#8b9ab0>" + Loc.T("접기") + " ▲</color>", skC); if (!modal && Bt(fb, GUIContent.none, GUIStyle.none)) { skOwnOpen = false; OrbitSfx.Play("tick", 0.4f); } }
                y += 26;
                if (g == 2) { var near = arr.FindAll(c => sim.CardZone(c) <= sim.ZoneOpen + 1); farN = arr.Count - near.Count; if (near.Count == 0 && arr.Count > 0) { near.Add(arr[0]); farN--; } arr = near; }   // 먼 행성 카드는 칸 대신 한 줄 (빈 잠긴 장치 칸 없앰)
                int lim = g == 2 ? (early ? 3 : 6) : 999, shown0 = Mathf.Min(arr.Count, lim);
                for (int i = 0; i < shown0; i++)
                {
                    var c = arr[i]; var cr = new Rect((i % 3) * (cw + gap), y + (i / 3) * (ch + gap), cw, ch);
                    bool mask = false;
                    skCardRects.Add((c, cr));
                    if (cr.yMax >= 0 && cr.y <= lr.height) SkCard(cr, c, g, mask, modal);
                    if (skTutWant == c) skTutRect = new Rect(lr.x + cr.x, lr.y + cr.y, cr.width, cr.height);
                }
                y += Mathf.Ceil(shown0 / 3f) * (ch + gap) + 12;
                if (g == 2 && farN + arr.Count - shown0 > 0)
                {
                    Lbl(new Rect(0, y, lr.width - sbw - 4, 20), "<color=#8b9ab0>" + string.Format(Loc.T("더 먼 행성 {0}장 · 도착하면 공개"), farN + arr.Count - shown0) + "</color>", skL);
                    y += 26;
                }
                else if (arr.Count > shown0)
                {
                    var sb = new System.Text.StringBuilder(); for (int i = shown0; i < arr.Count; i++) { if (sb.Length > 0) sb.Append(" · "); sb.Append(SkTitle(arr[i])); }
                    Lbl(new Rect(0, y, lr.width - sbw - 4, 20), Fit("<color=#6b7c94>" + string.Format(Loc.T("이름만 공개 {0}장"), arr.Count - shown0) + " · " + sb + "</color>", 13, lr.width - sbw - 4, skL, 13), skL);
                    y += 26;
                }
            }
            GUI.EndGroup();
            skListH = y + sy;
            if (skListH > lr.height)
            {   // 얇은 스크롤 막대
                var tr = new Rect(lr.xMax - sbw, lr.y, 4, lr.height); GUI.color = new Color(0.12f, 0.17f, 0.24f); GUI.DrawTexture(tr, white);
                float th = Mathf.Max(30, lr.height * lr.height / skListH), ty = lr.y + (lr.height - th) * (sy / Mathf.Max(1, skListH - lr.height));
                GUI.color = new Color(0.25f, 0.33f, 0.43f); GUI.DrawTexture(new Rect(tr.x, ty, 4, th), white); GUI.color = Color.white;
            }
            SkLegend(new Rect(r.x, r.yMax - 20, r.width, 20));
        }
        void SkGroupTitle(Rect r, string t, int n, bool hov)
        {
            string s = "<color=#" + (hov ? "e0e7ed" : "8b9ab0") + ">" + t + "</color>" + (n > 0 ? "  <color=#f5b653>" + n + "</color>" : "");
            float tw = skL.CalcSize(new GUIContent(s)).x;
            Lbl(new Rect(r.x, r.y + 1, tw + 4, 20), s, skL);
            GUI.color = SkLine; GUI.DrawTexture(new Rect(r.x + tw + 10, r.y + 10, Mathf.Max(0, r.width - tw - 10 - (n >= 0 ? 0 : 0)), 1), white); GUI.color = Color.white;
        }
        Card skTutWant; Rect skTutRect;
        void SkCard(Rect r, Card c, int g, bool mask, bool modal)
        {
            var (st, n) = SkState(c); bool sel = c == skSel, rec = skRecKind.TryGetValue(c, out int rk) && g != 2, dim = g == 2;
            bool hov = !modal && r.Contains(Event.current.mousePosition);
            var col = SkStCol(st);
            bool lockd = st == CSt.Planet || st == CSt.Parent;
            Color bg = sel ? SkSelBg : st == CSt.Buy ? new Color(0.15f, 0.125f, 0.075f) : hov ? new Color(0.09f, 0.15f, 0.23f) : lockd || dim ? new Color(0.05f, 0.09f, 0.145f) : st == CSt.Cash ? new Color(0.1f, 0.085f, 0.1f) : SkCardBg;
            GUI.color = bg; GUI.DrawTexture(r, white); GUI.color = Color.white;
            float ba = skBuyAt.TryGetValue(c, out var bt0) ? Mathf.Clamp01(1 - (Time.unscaledTime - bt0) / 0.35f) : 0;
            if (ba > 0) { GUI.color = new Color(1f, 0.85f, 0.5f, 0.45f * ba); GUI.DrawTexture(r, white); GUI.color = Color.white; } else if (bt0 > 0 && Time.unscaledTime - bt0 > 1f) skBuyAt.Remove(c);
            // 테두리 — 색만으로 가르지 않게: 구매 가능 굵은 호박 실선 + 왼쪽 띠 · 돈 부족 가는 붉은 실선 · 코어 부족 보라 · 잠김 점선 · 완료 굵은 초록 실선
            if (lockd) SkDash(r, new Color(0.3f, 0.38f, 0.48f));
            else if (st == CSt.Buy) { Frame(r, SkAmber, 2); GUI.color = SkAmber; GUI.DrawTexture(new Rect(r.x, r.y, 5, r.height), white); GUI.color = Color.white; }
            else if (st == CSt.Done) Frame(r, new Color(0.51f, 0.78f, 0.67f, 0.9f), 2);
            else Frame(r, st == CSt.Cash ? new Color(0.6f, 0.36f, 0.32f, 0.9f) : new Color(0.6f, 0.5f, 0.78f, 0.9f), 1);
            if (sel) { Frame(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), skFocus == 1 ? new Color(1f, 0.95f, 0.85f) : new Color(0.9f, 0.9f, 0.9f, 0.6f), skFocus == 1 ? 2 : 1); }
            if (skDenyCard == c && Time.unscaledTime - skDenyT < 0.3f) Frame(r, new Color(1f, 0.45f, 0.4f), 2);
            float x = r.x + 11, w = r.width - 20;
            string lv = mask ? "" : sim.CardLv(c) + "/" + sim.CardMax(c);
            string tag = mask ? Loc.T("잠김") : rec ? Loc.T("추천") + " · " + Loc.T(SkKindKo[rk]) : SkTag(c);
            float lvw = skR.CalcSize(new GUIContent(lv)).x;
            Lbl(new Rect(x, r.y + 7, w - lvw - 6, 18), "<color=#" + (rec ? "f5b653" : "9aa8ba") + ">" + (rec ? "<b>" + tag + "</b>" : tag) + "</color>", skL);
            Lbl(new Rect(x, r.y + 7, w, 18), "<color=#" + (sel ? "f5b653" : "b8c4d2") + ">" + lv + "</color>", skR);
            // 아이콘 + 이름 (영어가 길면 두 줄 · 그만큼 설명 한 줄 줄임)
            int icoN = n >= 0 ? n : sim.CardNodes(c).Count > 0 ? sim.CardNodes(c)[0] : c.nodes.Count > 0 ? c.nodes[0] : -1;
            float nx = x;
            if (!mask && icoN >= 0) { GUI.color = lockd ? new Color(0.45f, 0.5f, 0.58f) : Color.white; DrawIcon(new Rect(x - 1, r.y + 27, 20, 20), SweepSim.Nodes[icoN].id); GUI.color = Color.white; nx += 23; }
            string nm = mask ? Loc.T("잠긴 장치") : SkTitle(c); float nw = x + w - nx; string nhex = dim ? "aab5c3" : "eef2f6";
            int nameLines = 1;
            if (skL.CalcSize(new GUIContent("<size=14><b>" + nm + "</b></size>")).x <= nw) Lbl(new Rect(nx, r.y + 28, nw, 22), "<size=14><b><color=#" + nhex + ">" + nm + "</color></b></size>", skL);
            else if (skL.CalcSize(new GUIContent("<b>" + nm + "</b>")).x <= nw) Lbl(new Rect(nx, r.y + 29, nw, 22), "<b><color=#" + nhex + ">" + nm + "</color></b>", skL);
            else { nameLines = 2; Lbl(new Rect(nx, r.y + 29, nw + 2, 38), "<b><color=#" + nhex + ">" + SkWrap(nm, nw - 4, 2) + "</color></b>", skL); }
            float ey = r.y + (nameLines == 1 ? 52 : 68);
            int efN = Mathf.Clamp(Mathf.FloorToInt((r.yMax - 26 - ey) / Mathf.Max(14f, skL.lineHeight)), 1, nameLines == 1 ? 3 : 2);   // 영어 글꼴은 줄 간격이 커서 셋째 줄이 상태 줄에 닿았다
            string ef = mask ? "· · · · ·" : SkWrap(SkDesc(c, n), w, efN);
            Lbl(new Rect(x, ey, w, r.yMax - 26 - ey), "<color=#" + (dim ? "8592a4" : "c3cdd9") + ">" + ef + "</color>", skL);
            // 상태 줄 — 모양 표시: 구매 가능 ■ · 돈 부족 오르브 · 코어 부족 코어 · 잠김 자물쇠 · 완료 체크
            float sy0 = r.yMax - 22, ix = x;
            SkStIcon(st, ix, sy0);
            ix += 16;
            string val = SkStVal(c, st, n, out string lab, true);
            Lbl(new Rect(ix, sy0, x + w - ix, 20), Fit("<color=#" + SkStHex[(int)st] + "><b>" + lab + "</b> " + val + "</color>", 14, x + w - ix, skL, 13), skL);
            if (!modal && Bt(r, GUIContent.none, GUIStyle.none))
            {
                if (skSel == c && Event.current.clickCount >= 2) SkTryBuy(c, SkBuyNode(c), false);   // 두 번 누르면 구매
                else { skSel = c; skChild = -1; skDetScroll = 0; OrbitSfx.Play("tick", 0.4f); }
                skFocus = 1;
            }
            // 쓴 돈이 떠오른다
            for (int i = skCoins.Count - 1; i >= 0; i--)
            {
                var k = skCoins[i]; float e = Time.unscaledTime - k.t0; if (e > 0.9f) { skCoins.RemoveAt(i); continue; }
                if (k.c != c) continue;
                float ca = Mathf.Clamp01((0.9f - e) / 0.3f), cy = r.yMax - 46 - 30 * e; string ct = "<b><color=#ffdf95>" + k.txt + "</color></b>"; float ctw = skC.CalcSize(new GUIContent(ct)).x + 12; var crr = new Rect(r.xMax - ctw - 6, cy, ctw, 20);
                GUI.color = new Color(0.04f, 0.06f, 0.1f, 0.85f * ca); GUI.DrawTexture(crr, white); GUI.color = new Color(1, 1, 1, ca); Lbl(crr, ct, skC); GUI.color = Color.white;
            }
        }
        /// <summary>상태 모양 (12px 정도) — 구매 가능 ■ · 돈 부족 오르브 · 코어 부족 코어 · 잠김 자물쇠 · 완료 체크</summary>
        void SkStIcon(CSt st, float ix, float sy0)
        {
            var scol = SkStCol(st);
            switch (st)
            {
                case CSt.Buy: GUI.color = SkAmber; GUI.DrawTexture(new Rect(ix, sy0 + 5, 9, 9), white); GUI.color = Color.white; break;
                case CSt.Cash: GUI.color = new Color(1, 1, 1, 0.75f); OrbIco(ix, sy0 + 3, 11); GUI.color = Color.white; break;
                case CSt.Core: CoreIco(ix - 1, sy0 + 1, 15); break;
                case CSt.Done: Line(new Vector2(ix, sy0 + 10), new Vector2(ix + 4, sy0 + 14), scol, 2.5f); Line(new Vector2(ix + 3, sy0 + 14), new Vector2(ix + 11, sy0 + 4), scol, 2.5f); break;
                default: Padlock(new Vector2(ix + 1, sy0 + 3), 1.4f, scol); break;
            }
        }
        void SkLegend(Rect r)
        {
            float x = r.x;
            for (int s = 0; s < 6; s++)
            {
                var c = SkStCol((CSt)s); string t = "<color=#8b9ab0>" + (Loc.En ? SkLegEn[s] : SkStKo[s]) + "</color>";
                SkStIcon((CSt)s, x, r.y - 1);
                float tw = skL.CalcSize(new GUIContent(t)).x; Lbl(new Rect(x + 16, r.y + 1, tw + 4, 20), t, skL); x += 16 + tw + 12;
                if (x > r.xMax - 40) break;
            }
        }

        // ───────────────────────── 오른쪽 — 상세
        /// <summary>상세가 고른 노드 — 묶음 카드는 고른 줄 · 아니면 카드가 다음에 살 노드</summary>
        int SkBuyNode(Card c)
        {
            if (c == null) return -1;
            var ns = sim.CardNodes(c);
            if (c.Multi && skChild >= 0 && ns.Contains(skChild)) return skChild;
            return SkState(c).n;
        }
        void SkDetail(Rect r, bool modal)
        {
            SkRect(r, SkPanel, skFocus == 2 ? new Color(1f, 0.87f, 0.58f, 0.8f) : SkLine, 1);
            skDetCenter = r.center;
            var c = skSel;
            float x = r.x + 14, w = r.width - 28;
            if (c == null)
            {
                Lbl(new Rect(x, r.y + 16, w, 24), "<size=18><b>" + Loc.T("카드 선택") + "</b></size>", skL);
                Lbl(new Rect(x, r.y + 48, w, 60), "<color=#8b9ab0>" + SkWrap(Loc.T("카드를 누르면 현재 효과 · 다음 효과 · 가격 표시"), w, 3) + "</color>", skL);
                return;
            }
            var (st, an) = SkState(c); int n = SkBuyNode(c); var ns = sim.CardNodes(c);
            int dn = n >= 0 ? n : ns.Count > 0 ? ns[0] : -1;
            CSt dst = n >= 0 ? sim.NodeCardSt(n) : st;
            var ev = Event.current; var inner = new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 54);
            if (!modal && ev.type == EventType.ScrollWheel && inner.Contains(ev.mousePosition)) { skDetScroll = Mathf.Max(0, skDetScroll + ev.delta.y * 22); ev.Use(); }
            GUI.BeginGroup(inner);
            float lx = x - inner.x, y = 12 - skDetScroll;
            Lbl(new Rect(lx, y, w, 18), "<color=#8b9ab0>" + Loc.T(SweepSim.CardTabKo[c.tab]) + " · " + SkTag(c) + (skRecKind.TryGetValue(c, out int rk) ? " · <color=#f5b653>" + Loc.T("추천") + " " + Loc.T(SkKindKo[rk]) + "</color>" : "") + "</color>", skL); y += 22;
            string title = SkTitle(c);
            Lbl(new Rect(lx, y, w, 26), Fit("<b>" + title + "</b>", 19, w, skL, 14), skL); y += 30;
            string sv = SkStVal(c, dst, n, out string lab);
            Lbl(new Rect(lx, y, w, 20), Fit("<color=#" + SkStHex[(int)dst] + "><b>" + lab + "</b> " + sv + "</color>", 15, w, skL, 13), skL); y += 26;
            if (c.Multi)
            {   // 묶음 — 원본 노드마다 한 줄 (고르면 그 줄을 산다)
                Lbl(new Rect(lx, y, w, 18), "<color=#8b9ab0>" + Loc.T("구성") + " · Lv " + sim.CardLv(c) + "/" + sim.CardMax(c) + "</color>", skL); y += 21;
                skDetailN = 0;
                foreach (var q in ns)
                {
                    if (SweepSim.Retired(q)) continue;
                    var rr = new Rect(lx, y, w, 22); bool on = q == n; var qs = sim.NodeCardSt(q);
                    if (on) { GUI.color = new Color(0.17f, 0.15f, 0.1f); GUI.DrawTexture(rr, white); GUI.color = SkAmber; GUI.DrawTexture(new Rect(rr.x, rr.y, 2, rr.height), white); GUI.color = Color.white; }
                    else if (!modal && rr.Contains(ev.mousePosition)) { GUI.color = new Color(0.09f, 0.14f, 0.21f); GUI.DrawTexture(rr, white); GUI.color = Color.white; }
                    string lvq = sim.S.lv[q] + "/" + SweepSim.Nodes[q].max;
                    float lw = skR.CalcSize(new GUIContent(lvq)).x;
                    GUI.color = qs == CSt.Planet || qs == CSt.Parent ? new Color(1, 1, 1, 0.55f) : Color.white;
                    Lbl(new Rect(rr.x + 6, rr.y + 2, rr.width - lw - 30, 18), Fit("<color=#" + (on ? "ffdf95" : "c8d3e0") + ">" + SkNodeName(q) + "</color>", 13, rr.width - lw - 30, skL, 13), skL);
                    GUI.color = Color.white;
                    GUI.color = SkStCol(qs); GUI.DrawTexture(new Rect(rr.xMax - lw - 18, rr.y + 8, 6, 6), white); GUI.color = Color.white;
                    Lbl(new Rect(rr.xMax - lw - 6, rr.y + 2, lw + 4, 18), "<color=#a9b6c6>" + lvq + "</color>", skR);
                    if (!modal && Bt(rr, GUIContent.none, GUIStyle.none)) { skChild = q; skFocus = 2; OrbitSfx.Play("tick", 0.35f); }
                    y += 23; skDetailN++;
                }
                y += 6;
            }
            if (dn >= 0)
            {
                var nd = SweepSim.Nodes[dn]; int lv = sim.S.lv[dn], mx = nd.max;
                if (c.Multi) { Lbl(new Rect(lx, y, w, 20), Fit("<b><color=#ffdf95>" + SkNodeName(dn) + "</color></b>", 14, w, skL, 13), skL); y += 22; }
                Lbl(new Rect(lx, y, w, 18), "<color=#8b9ab0>" + Loc.T("단계") + " Lv " + lv + "/" + mx + "</color>", skL); y += 21;
                int segs = Mathf.Min(mx, 16), on = Mathf.RoundToInt(lv / (float)Mathf.Max(1, mx) * segs); float sw = (w - 3 * (segs - 1)) / segs;
                for (int q = 0; q < segs; q++) { GUI.color = q < on ? SkAmber : new Color(0.2f, 0.26f, 0.34f); GUI.DrawTexture(new Rect(lx + q * (sw + 3), y, sw, 5), white); }
                GUI.color = Color.white; y += 14;
                string desc = SkWrap(sim.NodeDesc(dn).Replace("\n", " · "), w - 4, 4);
                Lbl(new Rect(lx, y, w, 80), "<color=#a3b0c2>" + desc + "</color>", skL); y += desc.Split('\n').Length * 17 + 8;
                string Eff(int l) { var v = Val(nd.id, l); return v == l.ToString() ? null : v; }   // 효과 글이 따로 없는 칸은 단계만
                y = SkBoxLine(lx, y, w, Loc.T("현재 효과"), lv > 0 ? Eff(lv) ?? "Lv " + lv : Loc.T("미보유"), false);
                int nl = lv >= mx ? mx : SweepSim.PurchaseLevelAt(dn, lv); string ne = Eff(nl);
                y = SkBoxLine(lx, y, w, Loc.T("다음 효과"), lv >= mx ? Loc.T("최대 단계") : "Lv " + nl + (ne != null ? " · " + ne : ""), true);
                y = SkBoxLine(lx, y, w, Loc.T("다음 기능 변화"), SkMilestone(dn), false);
                // 연결 칩 — 필요(먼저 살 카드) · 연결(이 카드 뒤에 열리는 카드) 최대 2
                var chips = new List<(string t, Card to)>();
                int bk = SkBlocker(dn, out int need); if (bk >= 0) { var bc = SweepSim.CardOfNode(bk); if (bc != null && bc != c) chips.Add((Loc.T("필요") + " " + SkNodeName(bk) + (need > 1 ? " " + need : ""), bc)); }
                int linked = 0; var nid = nd.id;
                foreach (var oc in SweepSim.Cards)
                {
                    if (linked >= 2 || oc == c || !skGroup.ContainsKey(oc) || oc.extra) continue;
                    bool kid = false; foreach (var q in sim.CardNodes(oc)) { var qn = SweepSim.Nodes[q]; if (System.Array.IndexOf(qn.par, nid) >= 0 || SweepSim.Layout.TryGetValue(qn.id, out var pl) && pl.par == nid) { kid = true; break; } }
                    if (kid) { chips.Add((Loc.T("연결") + " " + SkTitle(oc), oc)); linked++; }
                }
                float cx = lx;
                foreach (var (t, to) in chips)
                {
                    float tw = Mathf.Min(w, skL.CalcSize(new GUIContent(t)).x + 16); if (cx + tw > lx + w) { cx = lx; y += 28; }
                    var cr = new Rect(cx, y, tw, 24); bool ch = !modal && cr.Contains(ev.mousePosition);
                    SkRect(cr, ch ? new Color(0.12f, 0.18f, 0.27f) : SkTabBg, ch ? SkAmber : SkLine, 1); Lbl(cr, Fit("<color=#c8d3e0>" + t + "</color>", 13, tw - 8, skC, 13), skC);
                    if (!modal && Bt(cr, GUIContent.none, GUIStyle.none)) { SkGo(to); OrbitSfx.Play("tick", 0.45f); }
                    cx += tw + 6;
                }
                if (chips.Count > 0) y += 30;
                var tx = WPrev(nd.id);   // 🎬 미리보기 — 효과 글 다음 (스크롤로 내려 봄)
                if (tx != null) { float ph = Mathf.Min(100, Mathf.Round(w / 1.6f)), pw = Mathf.Round(ph * 1.6f); var pv = new Rect(lx + (w - pw) / 2, y, pw, ph); if (pv.y >= 0 && pv.yMax <= inner.height) { PrevSheet(pv, tx); Frame(pv, SkLine, 1); } y += ph + 8; }   // 반쯤 걸치면 안 그림 (판 아래로 조각이 비쳤다)
            }
            float contentH = y + skDetScroll;
            GUI.EndGroup();
            skDetScroll = Mathf.Clamp(skDetScroll, 0, Mathf.Max(0, contentH - inner.height + 6));
            // 다음 가격 — 바닥 고정
            GUI.color = SkLine; GUI.DrawTexture(new Rect(x, r.yMax - 50, w, 1), white); GUI.color = Color.white;
            bool done = dn < 0 || sim.S.lv[dn] >= SweepSim.Nodes[dn].max;
            Lbl(new Rect(x, r.yMax - 38, w, 22), "<color=#8b9ab0>" + Loc.T("다음 가격") + "</color>", skL);
            Lbl(new Rect(x, r.yMax - 42, w, 28), "<size=20><color=#" + (dst == CSt.Buy ? "f5b653" : "8b9ab0") + ">" + (done || n < 0 ? "-" : KNum.Fmt(sim.TileCost(n))) + "</color></size>", skR);
        }
        float SkBoxLine(float x, float y, float w, string k, string v, bool next)
        {
            Lbl(new Rect(x, y, w, 18), "<color=#8b9ab0>" + k + "</color>", skL); y += 20;
            string t = SkWrap(v, w - 18, 3); int lines = t.Split('\n').Length; float h = 10 + lines * 17;
            var br = new Rect(x, y, w, h); GUI.color = SkBox; GUI.DrawTexture(br, white); GUI.color = next ? SkAmber : new Color(0.32f, 0.38f, 0.46f); GUI.DrawTexture(new Rect(br.x, br.y, 2, br.height), white); GUI.color = Color.white;
            Lbl(new Rect(br.x + 10, br.y + 5, br.width - 14, h - 6), "<color=#" + (next ? "f0ce95" : "e0e7ed") + ">" + t + "</color>", skL);
            return y + h + 8;
        }
        string SkMilestone(int n)
        {
            int lv = sim.S.lv[n], mx = SweepSim.Nodes[n].max;
            if (lv >= mx) return Loc.T("기능 변화 모두 달성");
            if (lv == 0) return Loc.T("첫 획득") + " · Lv 1";
            int j = SweepSim.NextTileAt(n, lv), b = j > SweepSim.Tiles(n) ? mx : SweepSim.TileLv(n, j);
            if (b >= mx) return string.Format(Loc.T("완성까지 {0}단계 (Lv {1})"), mx - lv, mx);
            return string.Format(Loc.T("강화 전환까지 {0}단계 (Lv {1})"), b - lv, b);
        }
        void SkGo(Card c)
        {
            if (c == null) return;
            SkSetTab(c.tab); skSel = c; skChild = -1; skDetScroll = 0;
            if (!skGroup.TryGetValue(c, out int g)) return;
            if (g == 1) skOwnOpen = true;
            skScrollTo = c;
        }
        Card skScrollTo;

        // ───────────────────────── 아래 — 구매 · 출동
        Rect skBuyR, skGoR;
        void SkFooter(Rect r, bool modal)
        {
            GUI.color = SkLine; GUI.DrawTexture(new Rect(r.x, r.y - 4, r.width, 1), white); GUI.color = Color.white;
            var c = skSel; int n = SkBuyNode(c);
            bool big = c != null && (c.grp == 'A' || c.grp == 'X');
            string note = big ? Loc.T("큰 각성은 구매 버튼으로만 · 연타 불가") : Loc.T("일반 강화는 연속 구매 가능");
            string keys = Loc.T("Tab 구역 · Q E 탭 · 방향키 카드 · Enter 구매");
            if (PayHoldOk && payHold <= 0 && sim.S.cash >= sim.BillAmount && tutId == null && dlgId == null)
            {   // ⌨ Space 꾹 — 청구서 납부 안내 (옛 정비고는 화면 아래 가운데 · 카드 창은 이 줄 안에)
                var kc = new Rect(r.x, r.y + 7, 58, 20); GUI.color = new Color(1f, 0.86f, 0.52f); GUI.DrawTexture(kc, white); GUI.color = Color.white;
                Lbl(kc, "<b><color=#1c1405>Space</color></b>", skC);
                Lbl(new Rect(kc.xMax + 10, r.y + 8, r.width - 440, 20), Fit("<color=#ffdf95>" + Loc.T("꾹 눌러 청구서 납부") + " · <b>" + KNum.Fmt(sim.BillAmount) + "</b></color>", 13, r.width - 440, skL, 13), skL);
            }
            else Lbl(new Rect(r.x, r.y + 8, r.width - 360, 20), Fit("<color=#8b9ab0>" + note + "</color>  <color=#4d5b70>|</color>  <color=#6b7c94>" + keys + "</color>", 13, r.width - 360, skL, 13), skL);
            bool due = sim.S.overdue && !sim.M.cleanReady;
            skGoR = new Rect(r.xMax - 140, r.y, 140, r.height);
            skBuyR = new Rect(skGoR.x - 212, r.y, 204, r.height);
            CSt st = n >= 0 ? sim.NodeCardSt(n) : c != null ? SkState(c).st : CSt.Done;
            bool can = c != null && n >= 0 && st == CSt.Buy;
            string bt = c == null ? Loc.T("카드 선택") : st == CSt.Done ? Loc.T("완료") : can ? Loc.T("구매") + " " + KNum.Fmt(sim.TileCost(n)) : SkFootLock(c, st, n);
            bool bh = !modal && skBuyR.Contains(Event.current.mousePosition);
            SkRect(skBuyR, can ? (bh ? new Color(1f, 0.8f, 0.45f) : SkAmber) : SkBox, can ? SkAmber : SkLine, 1);
            if (skFocus == 3) Frame(new Rect(skBuyR.x - 3, skBuyR.y - 3, skBuyR.width + 6, skBuyR.height + 6), new Color(1f, 0.95f, 0.85f), 2);
            Lbl(skBuyR, Fit("<b><color=#" + (can ? "1c1405" : "6b7c94") + ">" + bt + "</color></b>", 15, skBuyR.width - 12, skC, 13), skC);
            if (!modal && Bt(skBuyR, GUIContent.none, GUIStyle.none)) { skFocus = 3; SkTryBuy(c, n, false); }
            string gw = due ? Loc.T("납부 먼저") : sim.M.cleanReady ? Loc.T("청산") : Loc.T("출동");
            bool gh = !modal && skGoR.Contains(Event.current.mousePosition);
            SkRect(skGoR, gh ? new Color(0.12f, 0.18f, 0.27f) : SkTabBg, gh || skFocus == 4 ? new Color(1f, 0.87f, 0.58f) : new Color(0.5f, 0.56f, 0.64f), skFocus == 4 ? 2 : 1);
            Lbl(skGoR, "<b><color=#e0e7ed>" + gw + " ▸</color></b>", skC);
            if (!modal && Bt(skGoR, GUIContent.none, GUIStyle.none)) SkLaunch(due);
        }
        string SkFootLock(Card c, CSt st, int n) { string v = SkStVal(c, st, n, out string lab); return lab + " " + v; }
        void SkLaunch(bool due) { OrbitSfx.Play("tick", 0.6f); if (due) GoFlow(2); else Go(); }

        // ───────────────────────── 키보드 — Tab 구역(탭 → 카드 → 상세 → 구매 → 출동) · Q E 탭 · 방향키 · Enter
        void SkKeys(Event ev)
        {
            if (ev.type != EventType.KeyDown) { if (skScrollTo != null && ev.type == EventType.Repaint) SkEnsureVisible(skScrollTo); return; }
            var k = ev.keyCode; bool used = true;
            if (k == KeyCode.Tab) { skFocus = (skFocus + (ev.shift ? 4 : 1)) % 5; OrbitSfx.Play("tick", 0.3f); }
            else if (k == KeyCode.Q) { SkSetTab((skTab + 5) % 6); OrbitSfx.Play("tick", 0.4f); }
            else if (k == KeyCode.E) { SkSetTab((skTab + 1) % 6); OrbitSfx.Play("tick", 0.4f); }
            else if (k >= KeyCode.Alpha1 && k <= KeyCode.Alpha6) { SkSetTab(k - KeyCode.Alpha1); OrbitSfx.Play("tick", 0.4f); }
            else if (k == KeyCode.LeftArrow || k == KeyCode.RightArrow || k == KeyCode.UpArrow || k == KeyCode.DownArrow)
            {
                int dx = k == KeyCode.LeftArrow ? -1 : k == KeyCode.RightArrow ? 1 : 0, dy = k == KeyCode.UpArrow ? -1 : k == KeyCode.DownArrow ? 1 : 0;
                if (skFocus == 0) { if (dx != 0) SkSetTab((skTab + 6 + dx) % 6); else if (dy > 0) skFocus = 1; }
                else if (skFocus == 2 && skSel != null && skSel.Multi && dy != 0)
                {
                    var ns = sim.CardNodes(skSel).FindAll(q => !SweepSim.Retired(q)); int at = ns.IndexOf(SkBuyNode(skSel));
                    skChild = ns[Mathf.Clamp(at + dy, 0, ns.Count - 1)];
                }
                else if (skFocus == 3 || skFocus == 4) { if (dx != 0) skFocus = dx > 0 ? 4 : 3; else if (dy < 0) skFocus = 1; }
                else if (skFocus == 2 && dx != 0) { if (dx < 0) skFocus = 1; }
                else
                {
                    {
                        skFocus = 1; int at = skCardRects.FindIndex(t => t.c == skSel);
                        if (at < 0) { if (skCardRects.Count > 0) skSel = skCardRects[0].c; }
                        else
                        {
                            int to = at;
                            if (dx != 0) to = Mathf.Clamp(at + dx, 0, skCardRects.Count - 1);
                            else
                            {   // 위 · 아래 — 같은 열에서 가장 가까운 줄
                                var cur = skCardRects[at].r; float best = float.MaxValue;
                                for (int i = 0; i < skCardRects.Count; i++) { var o = skCardRects[i].r; float ddy = (o.center.y - cur.center.y) * dy; if (ddy <= 1) continue; float d = ddy * 4 + Mathf.Abs(o.center.x - cur.center.x); if (d < best) { best = d; to = i; } }
                                if (to == at && dy < 0) skFocus = 0;
                            }
                            if (to != at) { skSel = skCardRects[to].c; skChild = -1; skDetScroll = 0; OrbitSfx.Play("tick", 0.3f); }
                        }
                        skScrollTo = skSel;
                    }
                }
            }
            else if (k == KeyCode.Return || k == KeyCode.KeypadEnter)
            {
                if (skFocus == 0) skFocus = 1;
                else if (skFocus == 4) SkLaunch(sim.S.overdue && !sim.M.cleanReady);
                else SkTryBuy(skSel, SkBuyNode(skSel), true);
            }
            else used = false;
            if (used) ev.Use();
        }
        void SkEnsureVisible(Card c)
        {
            skScrollTo = null;
            foreach (var (cc, r) in skCardRects)
            {
                if (cc != c) continue;
                float top = r.y + skScroll[skTab], bot = r.yMax + skScroll[skTab];
                if (top - 26 < skScroll[skTab]) skScroll[skTab] = Mathf.Max(0, top - 26);
                else if (bot > skScroll[skTab] + skListR.height) skScroll[skTab] = bot - skListR.height + 4;
                return;
            }
        }

        // ───────────────────────── 전체 스킬 — 84장 밖 노드까지 전부 (§5.4) · 누르면 그 카드로
        void SkAll(bool modal)
        {
            var ev = Event.current;
            GUI.color = new Color(0.01f, 0.015f, 0.03f, 0.93f); GUI.DrawTexture(new Rect(0, -oy, vw, RefH + oy * 2), white); GUI.color = Color.white;
            var w = new Rect(ox + 60, 40, 840, 520);
            SkRect(w, SkPanel, SkAmber, 1);
            Lbl(new Rect(w.x + 18, w.y + 14, 400, 24), "<size=17><b>" + Loc.T("전체 스킬") + "</b></size>  <color=#8b9ab0>" + Loc.T("누르면 그 카드로") + "</color>", skL);
            var xr = new Rect(w.xMax - 92, w.y + 12, 80, 26);
            if (BpBtn(xr, Loc.T("<size=13>닫기</size>")) || ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape) { skAllOpen = false; if (ev.type == EventType.KeyDown) ev.Use(); OrbitSfx.Play("tick", 0.4f); return; }
            var lr = new Rect(w.x + 14, w.y + 50, w.width - 28, w.height - 64);
            if (ev.type == EventType.ScrollWheel && lr.Contains(ev.mousePosition)) { skAllScroll += ev.delta.y * 24; ev.Use(); }
            GUI.BeginGroup(lr);
            float y = -skAllScroll, colW = (lr.width - 16) / 3;
            for (int t = 0; t < SweepSim.CardTabs; t++)
            {
                Lbl(new Rect(0, y, lr.width, 20), "<color=#f5b653><b>" + Loc.T(SweepSim.CardTabKo[t]) + "</b></color>", skL); y += 24;
                int i = 0;
                foreach (var c in SkList(t))
                    foreach (var q in sim.CardNodes(c))
                    {
                        if (SweepSim.Retired(q)) continue;
                        var rr = new Rect((i % 3) * (colW + 8), y + (i / 3) * 22, colW, 20); i++;
                        if (rr.yMax < 0 || rr.y > lr.height) continue;
                        var qs = sim.NodeCardSt(q); bool h = rr.Contains(ev.mousePosition);
                        if (h) { GUI.color = new Color(0.12f, 0.18f, 0.27f); GUI.DrawTexture(rr, white); GUI.color = Color.white; }
                        GUI.color = SkStCol(qs); GUI.DrawTexture(new Rect(rr.x + 2, rr.y + 7, 6, 6), white); GUI.color = Color.white;
                        string lv = sim.S.lv[q] + "/" + SweepSim.Nodes[q].max; float lw = skR.CalcSize(new GUIContent(lv)).x;
                        Lbl(new Rect(rr.x + 13, rr.y + 1, rr.width - lw - 20, 18), Fit("<color=#" + (qs == CSt.Planet || qs == CSt.Parent ? "7d8a9c" : "e0e7ed") + ">" + SkNodeName(q) + "</color>", 13, rr.width - lw - 20, skL, 13), skL);
                        Lbl(new Rect(rr.xMax - lw - 4, rr.y + 1, lw + 2, 18), "<color=#8b9ab0>" + lv + "</color>", skR);
                        if (Bt(rr, GUIContent.none, GUIStyle.none)) { skAllOpen = false; SkGo(c); if (c.Multi) skChild = q; OrbitSfx.Play("tick", 0.45f); }
                    }
                y += Mathf.Ceil(i / 3f) * 22 + 10;
            }
            GUI.EndGroup();
            skAllScroll = Mathf.Clamp(skAllScroll, 0, Mathf.Max(0, y + skAllScroll - lr.height));
        }
    }
}
