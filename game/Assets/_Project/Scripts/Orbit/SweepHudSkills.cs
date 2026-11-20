using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;
using Card = SalvageRun.Orbit.Sim.SweepSim.SkillCard;
using CSt = SalvageRun.Orbit.Sim.SweepSim.CardSt;

namespace SalvageRun.Orbit
{
    // 🃏 11-18 정비소 스킬 창 · 저녁 개편 (사장님 승인 시안 skills-ux.html)
    //    맨 위 돈 + 6탭(지금 살 수 있는 수 점) · 왼쪽 현재 빌드 · 가운데 카드 격자 하나 (추천 1장 금테 → 살 수 있음 싼 순 → 돈 모자람 → 잠김) · 보유 줄 · 다음 행성에서 열림 줄
    //    카드 한 번 누르면 바로 구매 (BuyTile 그대로 · 매핑은 Sim/SweepSim.Cards.cs) · 마우스 올리면 두 줄 툴팁
    //    키보드 (Tab 구역 · Q E · 1~6 탭 · 방향키 카드 · Enter 구매)
    public partial class SweepHud
    {
        public static bool CardSkills = true;                                  // 🃏 false = 옛 회로 트리 (SweepHudBay.Bay)

        // 색 — 시안 팔레트
        static readonly Color SkBg = new Color(0.039f, 0.055f, 0.094f), SkPanel = new Color(0.067f, 0.094f, 0.153f), SkLine = new Color(0.173f, 0.227f, 0.353f),
            SkTile = new Color(0.078f, 0.11f, 0.18f), SkLowBg = new Color(0.063f, 0.09f, 0.165f), SkAmber = new Color(1f, 0.71f, 0.28f), SkGold = new Color(1f, 0.81f, 0.353f),
            SkInk = new Color(0.9f, 0.92f, 0.96f), SkDim = new Color(0.514f, 0.565f, 0.659f), SkBox = new Color(0.039f, 0.055f, 0.094f), SkCanEdge = new Color(0.353f, 0.416f, 0.549f),
            SkLowBtn = new Color(0.145f, 0.184f, 0.278f), SkTabBg = new Color(0.078f, 0.11f, 0.18f);
        static readonly string[] SkTabHex = { "5fd0ff", "ffb547", "7cf29c", "b28cff", "ffcf5a", "5fd0ff" };
        const string HInk = "e6ebf5", HDim = "b4bfd0", HAmber = "ffb547", HGold = "ffcf5a", HDark = "1a1405";
        static readonly string[] SkStHex = { "f5b653", "a9b4c6", "bda1df", "8ba1bc", "b4ad96", "83c7ac" };   // 구매 가능 · 돈 부족 · 코어 부족 · 행성 잠금 · 부모 잠금 · 완료 (전체 스킬 목록 표시)
        static readonly string[] SkStKo = { "구매 가능", "돈 부족", "코어 부족", "행성 잠금", "부모 잠금", "완료" };
        static Color SkStCol(CSt s) { ColorUtility.TryParseHtmlString("#" + SkStHex[(int)s], out var c); return c; }
        static Color SkTabCol(int t) { ColorUtility.TryParseHtmlString("#" + SkTabHex[t], out var c); return c; }

        int skTab, skFocus = 1, skChild = -1, skLastFrame = -9, skStFrame = -1, skModalFrame = -9;
        Card skSel, skTipCard; Rect skTipR; bool skKeyMode, skAllOpen; Vector2 skLastMouse; float skAllScroll, skToastT, skBigT = -9, skGridH;
        string skToast; Card skDenyCard; float skDenyT = -9; double skMoney;
        string skSpentTxt; float skSpentT = -9;
        readonly float[] skScroll = new float[SweepSim.CardTabs];
        readonly List<Card>[] skOrder = new List<Card>[SweepSim.CardTabs]; readonly Card[] skRec = new Card[SweepSim.CardTabs];   // 탭에 들어올 때 한 번 정한 순서 (사는 동안 자리 고정 · 연타가 다른 카드를 사지 않게)
        readonly List<Card> skRecOrder = new List<Card>(), skGridBuf = new List<Card>(), skOwnBuf = new List<Card>(), skNextBuf = new List<Card>();
        readonly Dictionary<Card, (CSt st, int n)> skSt = new Dictionary<Card, (CSt, int)>();
        readonly Dictionary<Card, CSt> skPrevSt = new Dictionary<Card, CSt>();
        readonly Dictionary<Card, float> skBuyAt = new Dictionary<Card, float>(), skFreshAt = new Dictionary<Card, float>();
        readonly List<(Card c, string txt, float t0)> skPops = new List<(Card, string, float)>();
        readonly List<(Card c, Rect r)> skCardRects = new List<(Card, Rect)>();            // 이번 그림의 카드 자리 (격자 안 좌표) — 키보드 이동 · 자동 스크롤
        readonly Dictionary<Card, Rect> skCardScr = new Dictionary<Card, Rect>();          // 화면 좌표 — 구매 연출
        readonly Dictionary<string, string> skWrapCache = new Dictionary<string, string>(), skFxCache = new Dictionary<string, string>();
        GUIStyle skL, skC, skR, skLM;
        Rect skInvestR, skGridR, skRecR;
        public string TestSkillsSel;                                           // 에디터 시험용 — 이 노드(id)의 카드를 고른 채로
        public void TestSkillsReset() { skLastFrame = -9; skAllOpen = false; for (int t = 0; t < skScroll.Length; t++) { skScroll[t] = 0; skOrder[t] = null; } }   // 에디터 시험용 — 다시 들어온 셈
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
        /// <summary>카드가 지금 보이는 상태 — 묶음에서 고른 줄이 있으면 그 줄</summary>
        CSt SkCardSt(Card c, int n) => n >= 0 ? sim.NodeCardSt(n) : SkState(c).st;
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
            int d = n >= 0 ? n : c.nodes.Count > 0 ? c.nodes[0] : -1;
            return d < 0 ? "" : sim.NodeDesc(d).Split('\n')[0];
        }
        /// <summary>상태 한 줄의 값 — 가격 · 부족액 · 코어 · 도착할 행성 · 먼저 살 카드</summary>
        string SkStVal(Card c, CSt st, int n, out string lab)
        {
            lab = Loc.T(SkStKo[(int)st]);
            switch (st)
            {
                case CSt.Buy: return KNum.ShortDec(sim.TileCost(n)) + " " + Loc.T("오르브");
                case CSt.Cash: return KNum.ShortDec(System.Math.Ceiling(sim.TileCost(n) - sim.S.cash)) + " " + Loc.T("오르브");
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
                if (sim.FormBillLocked(n)) { lab = Loc.T("할부 잠금"); return SweepSim.Bills[SweepSim.FormBill - 1].t; }
                if (sim.TreeLocked(n)) return id == "m3_awk" || id == "m3_core" || id == "mg_omen" || id == "mg_echo" ? Loc.T("형태 각성") : SweepSim.IsForm(id) ? Loc.T("다른 형태 선택") : Loc.T("주포 형태");
                if (id == "r_spare") return Loc.T("둘째 회사");
                return Loc.T("잠김");
            }
            if (id == "w_slot2" && !sim.AnyWeapon) return Loc.T("보조 무기 1개");
            int b = SkBlocker(n, out int need);
            return b < 0 ? Loc.T("앞 칸") : SkNodeName(b) + (need > 1 ? " " + need : "");
        }
        /// <summary>잠긴 이유 한 줄 — 「유로파에서 열림」 「충전 레이저 3 필요」 「코어 1개 필요」 (코어 · 부모 · 행성 잠금 모두 이 꼴)</summary>
        string SkWhy(Card c, CSt st, int n)
        {
            string v = SkStVal(c, st, n, out string lab);
            switch (st)
            {
                case CSt.Core: return string.Format(Loc.T("{0} 필요"), Loc.T("코어 1개"));
                case CSt.Planet: return n >= 0 && sim.CapLocked(n) ? Loc.T("관문 파괴 후 열림") : string.Format(Loc.T("{0}에서 열림"), v);
            }
            if (lab == Loc.T("보유 한도")) return Loc.T("보조 무기 칸 가득");
            if (lab == Loc.T("할부 잠금")) return string.Format(Loc.T("{0} 납부 필요"), v);
            if (v == Loc.T("잠김") || v == Loc.T("다른 형태 선택")) return v;
            return string.Format(Loc.T("{0} 필요"), v);
        }
        /// <summary>노드를 막는 앞 노드 (State 의 Hidden 조건 그대로) · need = 필요한 단계</summary>
        int SkBlocker(int n, out int need)
        {
            need = 1; var nd = SweepSim.Nodes[n];
            foreach (var p in nd.par) { int q = SweepSim.NodeAt(p); if (q >= 0 && sim.S.lv[q] <= 0) return q; }
            if (SweepSim.Layout.TryGetValue(nd.id, out var pl) && pl.par != "R") { int q = SweepSim.NodeAt(pl.par); if (q >= 0) { int t = SweepSim.TileLv(q, pl.tile); if (sim.S.lv[q] < t) { need = t; return q; } } }
            return -1;
        }
        /// <summary>size 글자로 폭 w 에 접기 · lines 줄 넘으면 끝을 … (마지막 수단 — 효과 글은 SkShortOf 로 먼저 줄인다)</summary>
        string SkWrapN(string s, int size, float w, int lines, bool bold = false)
        {
            if (string.IsNullOrEmpty(s)) return s;
            string key = s + "|" + size + "|" + (int)w + "|" + lines + (bold ? "b" : "") + (Loc.En ? "e" : "k");
            if (skWrapCache.TryGetValue(key, out var r)) return r;
            if (skWrapCache.Count > 800) skWrapCache.Clear();
            var all = SkWrapAll(s, size, w, bold);
            var ls = all.Split('\n');
            if (ls.Length > lines) { ls[lines - 1] = ls[lines - 1].TrimEnd() + "…"; all = string.Join("\n", ls, 0, lines); }
            return skWrapCache[key] = all;
        }
        /// <summary>띄어쓰기 자리에서 접기 — 그리는 꼴(skL · 같은 크기 · 굵기)로 재서 그릴 때 줄이 넘치지 않는다</summary>
        string SkWrapAll(string s, int size, float w, bool bold = false)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var para in s.Split('\n'))
            {
                if (sb.Length > 0) sb.Append('\n');
                string line = "";
                foreach (var word in para.Split(' '))
                {
                    if (word.Length == 0) continue;
                    string t = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && SkW(t, size, bold) > w - 2) { sb.Append(line).Append('\n'); line = word; } else line = t;
                }
                sb.Append(line);
            }
            return sb.ToString();
        }
        int SkLines(string s, int size, float w, bool bold = false) => string.IsNullOrEmpty(s) ? 0 : SkWrapAll(s, size, w, bold).Split('\n').Length;
        float SkW(string s, int size = 14, bool bold = false) => skL.CalcSize(new GUIContent("<size=" + size + ">" + (bold ? "<b>" + s + "</b>" : s) + "</size>")).x;
        static string Col(string hex, string s) => "<color=#" + hex + ">" + s + "</color>";
        void SkStyles()
        {
            if (skL != null) return;
            skL = new GUIStyle(label) { fontSize = 14, wordWrap = false, clipping = TextClipping.Clip, alignment = TextAnchor.UpperLeft };
            skC = new GUIStyle(skL) { alignment = TextAnchor.MiddleCenter }; skR = new GUIStyle(skL) { alignment = TextAnchor.UpperRight }; skLM = new GUIStyle(skL) { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow };
        }
        void SkFill(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, white); GUI.color = Color.white; }
        void SkRect(Rect r, Color bg, Color edge, float w = 1) { SkFill(r, bg); if (w > 0) Frame(r, edge, w); }
        void SkDash(Rect r, Color c)
        {
            GUI.color = c; float d = 5, g = 4;
            for (float x = r.x; x < r.xMax; x += d + g) { float l = Mathf.Min(d, r.xMax - x); GUI.DrawTexture(new Rect(x, r.y, l, 1), white); GUI.DrawTexture(new Rect(x, r.yMax - 1, l, 1), white); }
            for (float y = r.y; y < r.yMax; y += d + g) { float l = Mathf.Min(d, r.yMax - y); GUI.DrawTexture(new Rect(r.x, y, 1, l), white); GUI.DrawTexture(new Rect(r.xMax - 1, y, 1, l), white); }
            GUI.color = Color.white;
        }
        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        // ───────────────────────── 효과 한 줄 「피해 12 → 15」
        /// <summary>단계 l 의 효과 글 (Val) — 따로 없는 칸(단계 숫자 · 켜짐 · 잠김)은 null</summary>
        string SkEff(string id, int l)
        {
            if (l <= 0) return null;
            var v = Val(id, l);
            if (string.IsNullOrEmpty(v) || v == l.ToString() || v == Loc.T("켜짐") || v == Loc.T("꺼짐") || v == Loc.T("잠김") || v == Loc.T("없음") || v == Loc.T("각성!") || v == Loc.T("무기 효과 열림")) return null;
            return v.Trim();
        }
        /// <summary>설명 첫 줄을 lines 줄 안으로 — 「 · 」 「(」 「.」 「,」 앞에서 끊어 짧게 (말줄임 없이)</summary>
        string SkShortOf(string d, float w, int lines)
        {
            if (string.IsNullOrEmpty(d)) return d;
            d = d.Trim();
            if (SkLines(d, 14, w) <= lines) return d;
            string best = null;
            foreach (var sep in new[] { " · ", " (", "(", ". ", ", ", ": ", "; ", " — " })
            {
                int i = d.IndexOf(sep); if (i < 3) continue;
                var s = d.Substring(0, i).TrimEnd('.', ' ', ',', ':', ';');
                int op = s.LastIndexOf('('); if (op >= 0 && s.IndexOf(')', op) < 0) s = s.Substring(0, op).TrimEnd(' ', '·');   // 괄호를 열어 둔 채 끊지 않게
                if (sep == ": " && i + 2 < d.Length && SkLines(d.Substring(i + 2), 14, w) <= lines && (best == null || d.Length - i - 2 > best.Length)) best = d.Substring(i + 2);   // 「조건: 효과」 — 효과 쪽
                if (s.Length < 3) continue; if (SkLines(s, 14, w) <= lines && (best == null || s.Length > best.Length)) best = s;
            }
            return best ?? d;
        }
        /// <summary>「머리 a → b」 — 같은 머리(「피해 」)는 한 번만 · 한 줄에 안 들면 두 줄 · 그래도 안 들면 null</summary>
        string SkArrow(string a, string b, float w, int lines)
        {
            int sp = 0; for (int k = 0; k < a.Length && k < b.Length && a[k] == b[k]; k++) if (a[k] == ' ') sp = k + 1;
            string head = a.Substring(0, sp), ta = a.Substring(sp), tb = b.Substring(sp);
            string one = head + ta + " " + Col(HDim, "→") + " " + tb;
            if (SkW(one) <= w - 2) return one;
            if (lines < 2) return null;
            string l1 = head + ta, l2 = Col(HDim, "→") + " " + tb;
            if (SkW(l1) <= w - 2 && SkW(l2) <= w - 2) return l1 + "\n" + l2;
            return null;
        }
        string SkFxBody(Card c, int n, float w, int lines)
        {
            string Desc(string d) { int l2 = Mathf.Min(2, lines); var s = SkShortOf(d, w, l2); if (SkLines(s, 14, w) > l2) s = SkShortOf(d, w, lines); return SkWrapN(s, 14, w, lines); }   // 두 줄 안으로 줄여 보고 · 안 되면 세 줄까지
            if (n < 0) return Desc(SkDesc(c, n));
            var id = SweepSim.Nodes[n].id; int lv = sim.S.lv[n], mx = SweepSim.Nodes[n].max;
            string a = SkEff(id, lv);
            if (lv < mx)
            {
                string b = SkEff(id, SweepSim.PurchaseLevelAt(n, lv));
                if (a != null && b != null && a != b) { var t = SkArrow(a, b, w, lines); if (t != null) return t; }
            }
            else if (a != null && SkLines(a, 14, w) <= lines) return SkWrapN(a, 14, w, lines);
            return Desc(sim.NodeDesc(n).Split('\n')[0]);
        }
        /// <summary>카드 효과 글 (최대 세 줄 · 보통 한두 줄) — 묶음 카드는 첫 줄에 다음에 살 칸 이름</summary>
        string SkFx(Card c, int n, float w, int lines)
        {
            int lv = n >= 0 ? sim.S.lv[n] : -1;
            string key = c.key + "|" + n + "|" + lv + "|" + (int)w + "|" + lines + "|" + sim.Ship + "|" + sim.FormShip + (Loc.En ? "e" : "k");
            if (skFxCache.TryGetValue(key, out var r)) return r;
            if (skFxCache.Count > 400) skFxCache.Clear();
            if (c.Multi && n >= 0)
            {
                string head = Col(HGold, SkWrapN(SkNodeName(n), 14, w, 1)), body = SkFxBody(c, n, w, 1);
                r = body != null && body.IndexOf('\n') < 0 && !body.EndsWith("…") ? head + "\n" + body : head;
            }
            else r = SkFxBody(c, n, w, lines);
            return skFxCache[key] = r ?? "";
        }

        // ───────────────────────── 들어올 때 · 탭 순서
        void SkEnter()
        {
            skRecOrder.Clear(); foreach (var (c, _) in sim.CardRecommend()) skRecOrder.Add(c);
            for (int t = 0; t < skOrder.Length; t++) skOrder[t] = null;
            skStFrame = -1; skPrevSt.Clear(); skFreshAt.Clear(); skFxCache.Clear(); skPops.Clear();
            try { skTab = Mathf.Clamp(PlayerPrefs.GetInt("orbit.cardTab", 0), 0, SweepSim.CardTabs - 1); } catch { skTab = 0; }
            if (!SkTabOpen(skTab)) skTab = 0;
            if (skRecOrder.Count > 0 && SkBuyN(skTab) == 0 && SkTabOpen(skRecOrder[0].tab)) skTab = skRecOrder[0].tab;   // 이 탭에 살 게 없으면 첫 추천 탭으로
            skSel = null; skChild = -1; skKeyMode = false; skMoney = sim.S.cash; skSpentT = -9;
            if (!string.IsNullOrEmpty(TestSkillsSel)) { var tc = SweepSim.CardOfNode(SweepSim.NodeAt(TestSkillsSel)); if (tc != null) { skTab = tc.tab; skSel = tc; } }
        }
        int SkBuyN(int t) { int k = 0; foreach (var c in SweepSim.Cards) if (c.tab == t && sim.CardShown(c) && SkState(c).st == CSt.Buy) k++; return k; }
        double SkCost(Card c) { var (_, n) = SkState(c); return n >= 0 ? sim.TileCost(n) : double.MaxValue; }
        bool SkTabOpen(int t) { foreach (var c in SweepSim.Cards) if (c.tab == t && sim.CardShown(c) && SkState(c).st != CSt.Planet) return true; return false; }
        /// <summary>탭 격자 순서 — 추천 1장 → 살 수 있음(싼 순) → 돈 모자람(싼 순) → 코어 · 부모 잠금. 심화 묶음은 각 무리 끝</summary>
        List<Card> SkOrderOf(int t)
        {
            if (skOrder[t] != null) return skOrder[t];
            var buy = new List<Card>(); var cash = new List<Card>(); var lk = new List<Card>();
            foreach (var c in SweepSim.Cards)
            {
                if (c.tab != t || !sim.CardShown(c)) continue;
                var st = SkState(c).st;
                if (st == CSt.Buy) buy.Add(c); else if (st == CSt.Cash) cash.Add(c); else if (st == CSt.Core || st == CSt.Parent) lk.Add(c);
            }
            int Cheap(Card a, Card b) { if (a.extra != b.extra) return a.extra ? 1 : -1; int k = SkCost(a).CompareTo(SkCost(b)); return k != 0 ? k : a.order.CompareTo(b.order); }
            buy.Sort(Cheap); cash.Sort(Cheap);
            lk.Sort((a, b) => { bool ca = SkState(a).st == CSt.Core, cb = SkState(b).st == CSt.Core; if (ca != cb) return ca ? -1 : 1; if (a.extra != b.extra) return a.extra ? 1 : -1; return a.order.CompareTo(b.order); });
            Card rec = null; foreach (var c in skRecOrder) if (c.tab == t && buy.Contains(c)) { rec = c; break; }
            if (rec == null) foreach (var c in buy) if (!c.extra) { rec = c; break; }
            var o = new List<Card>(); if (rec != null) { o.Add(rec); buy.Remove(rec); }
            o.AddRange(buy); o.AddRange(cash); o.AddRange(lk);
            skRec[t] = rec;
            return skOrder[t] = o;
        }
        /// <summary>지금 그릴 격자 · 보유 · 다음 행성 — 순서는 들어올 때 그대로 · 사는 동안 새로 열린 카드는 끝에 · 다 산 카드는 그 자리에 「보유 중」</summary>
        void SkLists(int t)
        {
            var o = SkOrderOf(t); skGridBuf.Clear(); skOwnBuf.Clear(); skNextBuf.Clear();
            foreach (var c in o) { if (!sim.CardShown(c) || SkState(c).st == CSt.Planet) continue; skGridBuf.Add(c); }
            foreach (var c in SweepSim.Cards)
            {
                if (c.tab != t || !sim.CardShown(c) || o.Contains(c)) continue;
                var st = SkState(c).st;
                if (st == CSt.Done) skOwnBuf.Add(c); else if (st == CSt.Planet) skNextBuf.Add(c); else skGridBuf.Add(c);
            }
            skNextBuf.Sort((a, b) => { int za = sim.CardZone(a), zb = sim.CardZone(b); if (za != zb) return za.CompareTo(zb); if (a.extra != b.extra) return a.extra ? 1 : -1; return a.order.CompareTo(b.order); });
        }

        // ───────────────────────── 구매
        void SkTryBuy(Card c, int n, bool key)
        {
            if (c == null) return;
            if (n < 0 || sim.State(n) != NodeSt.Can)
            {
                OrbitSfx.Play("clank", 0.35f, 0.05f, 0f); skDenyCard = c; skDenyT = Time.unscaledTime;
                var st = SkCardSt(c, n);
                if (st == CSt.Done) return;
                skToast = st == CSt.Cash ? Loc.T("돈 부족") + " · " + SkStVal(c, st, n, out _) : SkWhy(c, st, n); skToastT = 1.6f;
                return;
            }
            bool big = c.grp == 'A' || c.grp == 'X' || SweepSim.KeyNodes.Contains(SweepSim.Nodes[n].id);
            if (big) { if (Time.unscaledTime - skBigT < 0.6f) return; skBigT = Time.unscaledTime; }   // 큰 각성은 연타로 두 번 사지 않게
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
            string a0 = SkEff(nd.id, lv0);
            if (!sim.BuyTile(n)) return;
            skStFrame = -1; skFxCache.Clear(); int lv1 = sim.S.lv[n];
            if (lv1 >= nd.max) skChild = -1;
            PlayerPrefs.SetString("orbit.lastTile", nd.id);
            nodePulse[n] = 1; OrbitSfx.Play("buy", 0.7f, 0.01f, 0.15f); lastBuyBranch = nd.branch;
            skBuyAt[c] = Time.unscaledTime;
            if (cash0 - sim.S.cash >= 1) { skSpentTxt = "-" + KNum.ShortDec(cash0 - sim.S.cash); skSpentT = Time.unscaledTime; }
            // 숫자 튐 — 새 값 (머리가 같으면 바뀐 끝만)
            string a1 = SkEff(nd.id, lv1), pop = "Lv " + lv1;
            if (a1 != null)
            {
                pop = a1;
                if (a0 != null) { int sp = 0; for (int k = 0; k < a0.Length && k < a1.Length && a0[k] == a1[k]; k++) if (a0[k] == ' ') sp = k + 1; pop = a1.Substring(sp); }
                if (SkW(pop, 16, true) > 140) pop = "Lv " + lv1;
            }
            skPops.Add((c, pop, Time.unscaledTime));
            if (nd.id == "e_shop") { roomGo = 5; roomGoAt = Time.unscaledTime + 0.5f; }
            else if (nd.id == "v_volley" && lv1 == 1) Guide(Loc.T("전탄 발사 해금 · 게이지가 차면 우클릭 자리로 (무기 2개부터)"));
            if (SweepSim.KeyNodes.Contains(nd.id)) BuyFx(skCardScr.TryGetValue(c, out var cr) ? cr.center : skGridR.center, new Color(0.71f, 0.61f, 1f), true, Loc.T("핵심 해금!"));
            if (SweepSim.IsForm(nd.id) || SweepSim.FormOf(nd.id) != null) { gtiles = null; }   // 형태가 바뀌면 옛 트리 표도 다시
        }
        /// <summary>카드를 누르면 살 노드 — 묶음은 전체 스킬에서 고른 줄 · 아니면 카드가 다음에 살 노드</summary>
        int SkBuyNode(Card c)
        {
            if (c == null) return -1;
            var ns = sim.CardNodes(c);
            if (c.Multi && skChild >= 0 && skSel == c && ns.Contains(skChild) && sim.S.lv[skChild] < SweepSim.Nodes[skChild].max) return skChild;
            return SkState(c).n;
        }

        // ───────────────────────── 그리기
        void SkillsWindow()
        {
            SkStyles();
            var ev = Event.current;
            bool entering = Time.frameCount - skLastFrame > 2; skLastFrame = Time.frameCount;
            if (entering) SkEnter();
            bool modal = branchAsk >= 0 || ModalUp; if (modal) skModalFrame = Time.frameCount;
            if (pendingBuy >= 0)
            {   // 🔀 확인 창에서 「예」 — 그 노드를 산다
                int pb = pendingBuy; bool ok = branchOk; pendingBuy = -1; branchOk = false;
                if (ok && gtiles != null && pb < gtiles.Count && gtiles[pb].stat >= 0) { int n = gtiles[pb].stat; var c = SweepSim.CardOfNode(n); if (c != null && sim.State(n) == NodeSt.Can) SkDoBuy(c, n); }
            }
            if (ev.type == EventType.Repaint)
            {   // 돈 — 줄어들 때도 굴러 내려간다
                double cash = sim.S.cash; skMoney += (cash - skMoney) * (1 - Mathf.Exp(-Time.unscaledDeltaTime * 9f));
                if (System.Math.Abs(cash - skMoney) < 1) skMoney = cash;
                foreach (var c in SweepSim.Cards)
                {   // 돈이 모여 살 수 있게 된 카드 — 한 번 빛남
                    if (c.tab != skTab || !sim.CardShown(c)) continue;
                    var st = SkState(c).st;
                    if (skPrevSt.TryGetValue(c, out var p) && p == CSt.Cash && st == CSt.Buy) skFreshAt[c] = Time.unscaledTime;
                    skPrevSt[c] = st;
                }
            }
            if ((ev.mousePosition - skLastMouse).sqrMagnitude > 9) { skKeyMode = false; skLastMouse = ev.mousePosition; }
            skTipCard = null;
            float X0 = ox + 14, W = 932, LW = 170, MX = X0 + LW + 14, MW = W - LW - 14;
            GUI.color = SkBg; GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;
            bool chip = BillChipShown;                                          // 🧾 11-20 할부 덩어리 — 탭 줄 오른쪽 끝 (시안 bills-ux v2)
            var tabsR = new Rect(MX, 8, MW - (chip ? BillChipW + 8 : 0), 40);
            SkMoneyHead(new Rect(X0, 6, LW, 44));
            SkTabs(tabsR, modal);
            if (chip) BillChip(new Rect(MX + MW - BillChipW, 8, BillChipW, 40), modal);
            var leftR = new Rect(X0, 58, LW, 488);
            SkBuild(leftR);
            SkMain(new Rect(MX, 58, MW, 488), modal);
            SkFooter(new Rect(X0, 556, W, 34), modal);
            tutTileK = skRecR.width > 0 ? 0 : -1; tutTile = skRecR; tutNextK = -1;
            tutFam = skInvestR; tutBayInfo = tabsR; tutBayPanel = skGridR;
            if (skTipCard != null && !modal && !skAllOpen) SkTip(X0, W);
            if (skAllOpen) SkAll(modal);
            if (!modal && !skAllOpen && Time.frameCount - skModalFrame > 1) SkKeys(ev);
            if (skToastT > 0)
            {
                skToastT -= UiDt * 0.5f; float a = Mathf.Clamp01(skToastT / 0.3f);
                string t = Col("ffdf95", skToast); float tw = skC.CalcSize(new GUIContent(t)).x + 28; var tr = new Rect(MX + MW / 2 - tw / 2, 516, tw, 30);
                GUI.color = new Color(0.04f, 0.06f, 0.1f, 0.94f * a); GUI.DrawTexture(tr, white); Frame(tr, new Color(SkAmber.r, SkAmber.g, SkAmber.b, a), 1); GUI.color = new Color(1, 1, 1, a); Lbl(tr, t, skC); GUI.color = Color.white;
            }
        }

        // ───────────────────────── 맨 위 — 돈 · 탭
        void SkMoneyHead(Rect r)
        {
            string lb = "<size=15>" + Col(HDim, Loc.T("현금")) + "</size>"; float lw = skL.CalcSize(new GUIContent(lb)).x + 8;
            Lbl(new Rect(r.x + 2, r.y + 2, lw, r.height), lb, skLM);
            string mt = "<b>" + Col(HGold, KNum.ShortDec(skMoney)) + "</b>";
            string fm = Fit(mt, 26, r.width - lw - 4, skL, 18);
            Lbl(new Rect(r.x + 2 + lw, r.y, r.width - lw, r.height), fm, skLM);
            { var cp = RoomPt(new Vector2(r.x + 30, r.y + 30)); CreditScreen = new Vector2(cp.x * scale, Screen.height - (cp.y + oy) * scale); }
            float e = Time.unscaledTime - skSpentT;
            if (e < 0.9f && skSpentTxt != null)
            {   // 쓴 돈 — 금액 오른쪽에서 떠올라 사라짐
                float a = Mathf.Clamp01((0.9f - e) / 0.4f);
                string st = "<size=15><b>" + Col(HAmber, skSpentTxt) + "</b></size>"; float sw = skL.CalcSize(new GUIContent(st)).x, mw = skL.CalcSize(new GUIContent(fm)).x;
                float sx = Mathf.Min(r.x + 2 + lw + mw + 6, r.xMax + 10 - sw);
                GUI.color = new Color(1, 1, 1, a); Lbl(new Rect(sx, r.y + 14 - 12 * e, sw + 4, 22), st, skL); GUI.color = Color.white;
            }
        }
        void SkTabs(Rect r, bool modal)
        {
            float gap = 6, w = (r.width - gap * 5) / 6;
            for (int t = 0; t < SweepSim.CardTabs; t++)
            {
                var b = new Rect(r.x + t * (w + gap), r.y, w, r.height);
                bool open = SkTabOpen(t), act = t == skTab, hov = !modal && b.Contains(Event.current.mousePosition);
                int nBuy = open ? SkBuyN(t) : 0;
                SkRect(b, act ? SkTile : SkPanel, SkLine, 1);
                SkFill(new Rect(b.x, b.yMax - 3, b.width, 3), act ? SkTabCol(t) : SkLine);
                if (skFocus == 0 && act && skKeyMode) Frame(new Rect(b.x - 3, b.y - 3, b.width + 6, b.height + 6), Color.white, 2);
                string nm = Loc.T(SweepSim.CardTabKo[t]);
                string nhex = act || hov && open ? HInk : open ? "a9b4c6" : "91a2bb";
                float bw = 0; string bt = nBuy.ToString();
                if (nBuy > 0) bw = Mathf.Max(22, SkW(bt, 13, true) + 12);
                float lockW = open ? 0 : 14; bool corner = bw > 0 && SkW(nm, 15) + bw + 6 + 14 + lockW > b.width;   // 🧾 11-20 할부 덩어리 자리만큼 탭이 좁아짐 — 이름이 안 들어가면 수는 오른쪽 위 모서리로
                float room = b.width - 14 - (bw > 0 && !corner ? bw + 6 : 0) - lockW;
                string fn = Fit(Col(nhex, nm), 15, room, skL, 12);
                float nw = skL.CalcSize(new GUIContent(fn)).x, tot = nw + (bw > 0 && !corner ? bw + 6 : 0) + lockW, x = b.x + (b.width - tot) / 2;
                if (!open) { Padlock(new Vector2(x + 1, b.center.y - 6), 1.4f, new Color(0.36f, 0.41f, 0.5f)); x += lockW; }
                Lbl(new Rect(x, b.y, nw + 4, b.height - 2), fn, skLM); x += nw + 6;
                if (bw > 0)
                {   // 지금 살 수 있는 수 — 작은 금색 점
                    float cw0 = Mathf.Max(16, SkW(bt, 11, true) + 8);
                    var br = corner ? new Rect(b.xMax - cw0 - 4, b.y + 2, cw0, 20) : new Rect(x, b.center.y - 11, bw, 20); SkFill(br, SkGold);
                    Lbl(new Rect(br.x, br.y, br.width, br.height), "<size=" + (corner ? 11 : 13) + "><b>" + Col(HDark, bt) + "</b></size>", skC);
                }
                if (!modal && Bt(b, GUIContent.none, GUIStyle.none)) { SkSetTab(t); skFocus = 0; OrbitSfx.Play("tick", 0.45f); }
            }
        }
        void SkSetTab(int t)
        {
            if (t == skTab) return;
            skTab = t; skOrder[t] = null; skSel = null; skChild = -1;   // 탭을 바꾸면 그 탭 순서를 다시 (추천 · 싼 순)
            try { PlayerPrefs.SetInt("orbit.cardTab", t); } catch { }
        }

        // ───────────────────────── 왼쪽 — 현재 빌드
        float SkSlot(float x, float y, float w, string txt, string hex, bool solid)
        {   // 이름이 길면 칸을 두 줄 높이로 (줄이지 않음)
            float tw = w - 14; bool two = SkW(txt) > tw - 2;
            string t = two ? SkWrapN(txt, 14, tw, 2) : txt; float h = two ? 42 : 26;
            var sr = new Rect(x, y, w, h);
            if (solid) SkRect(sr, SkBox, SkLine, 1); else SkDash(sr, new Color(0.22f, 0.29f, 0.38f));
            Lbl(new Rect(sr.x + 7, sr.y + (two ? 4 : 4), tw + 6, h - 4), Col(hex, t), skL);
            return y + h + 3;
        }
        void SkBuild(Rect r)
        {
            var S = sim.S; bool gear = S.gearV > 0;
            bool hov = gear && r.Contains(Event.current.mousePosition) && !ModalUp;
            SkRect(r, hov ? new Color(0.08f, 0.11f, 0.18f) : SkPanel, hov ? SkGold : SkLine, 1);
            float x = r.x + 10, w = r.width - 20, y = r.y + 10;
            if (gear)
            {   // 11-20 장비 — 판 전체가 「장비」로 들어가는 단추 (새것 수 · 낀 것 등급 색)
                int nn = sim.GearNewCount;
                Lbl(new Rect(x, y, w, 22), "<size=15><b>" + Col(hov ? HGold : HInk, Loc.T("장비") + " ▸") + "</b></size>", skL);
                if (nn > 0) { string bt = nn.ToString(); float bw = Mathf.Max(20, SkW(bt, 12, true) + 10); var br = new Rect(x + w - bw, y + 1, bw, 18); SkFill(br, SkGold); Lbl(br, "<size=12><b>" + Col(HDark, bt) + "</b></size>", skC); }
                y += 28;
            }
            else { Lbl(new Rect(x, y, w, 22), "<size=15><b>" + Col(HInk, Loc.T("현재 빌드")) + "</b></size>", skL); y += 28; }
            Lbl(new Rect(x, y, w, 23), Col(HDim, Loc.T("주포")), skL); y += 24;
            if (gear)
            {
                var gm = sim.GearMain;
                y = SkSlot(x, y, w, gm != null ? GName(gm) + (gm.enhance > 0 ? " +" + gm.enhance : "") : Loc.T("기본 빔"), gm != null ? RarHex(gm.rarity) : "ffdf95", true) + 5;
                Lbl(new Rect(x, y, w, 23), Col(HDim, Loc.T("보조 무기") + " " + sim.OwnedWeapons + "/" + sim.WeaponMax), skL); y += 24;
                for (int q = 1; q <= 3; q++)
                {
                    var gi = sim.GearAt(q);
                    y = gi != null ? SkSlot(x, y, w, GName(gi) + (gi.enhance > 0 ? " +" + gi.enhance : ""), RarHex(gi.rarity), true) : SkSlot(x, y, w, q <= sim.WeaponMax ? Loc.T("비어 있음") : SweepSim.ZoneName[GSlotZone(q)], "7d8ba0", false);
                }
            }
            else
            {
                int fs = sim.FormShip; string fn = fs >= 2 ? SkNodeName(SweepSim.NodeAt(SweepSim.FormNode[fs])) : Loc.T("기본 빔");
                y = SkSlot(x, y, w, fn, "ffdf95", true) + 5;
                var own = new List<int>(); for (int k = 1; k < SweepSim.WeaponNode.Length; k++) if (sim.WeaponOwned(k)) own.Add(k);
                Lbl(new Rect(x, y, w, 23), Col(HDim, Loc.T("보조 무기") + " " + own.Count + "/3"), skL); y += 24;
                for (int q = 0; q < 3; q++)
                    y = q < own.Count ? SkSlot(x, y, w, SkNodeName(SweepSim.NodeAt(SweepSim.WeaponNode[own[q]])), "c8d3e0", true) : SkSlot(x, y, w, q < sim.WeaponMax ? Loc.T("비어 있음") : Loc.T("다음 행성"), "7d8ba0", false);
            }
            y += 5;
            if (sim.StrangeMax > 0)
            {   // 🌌 특수 칸 3 — 한 줄에 하나 (이름이 잘리지 않게)
                Lbl(new Rect(x, y, w, 23), Col(HDim, Loc.T("특수 칸") + " " + sim.OwnedStrange + "/" + sim.StrangeMax), skL); y += 24;
                for (int q = 0; q < 3; q++)
                {
                    bool has = sim.StrangeOwned(q), open = q < sim.StrangeMax;
                    string nm = has ? SkNodeName(SweepSim.NodeAt(SweepSim.StrangeNode[q])) : open ? Loc.T("비어 있음") : SweepSim.ZoneName[SweepSim.RankOf(SweepSim.StrangeOrbit[q])];
                    y = SkSlot(x, y, w, nm, has ? "c8d3e0" : "7d8ba0", has);
                }
                y += 5;
            }
            int pn = 0; for (int q = 0; q < 5; q++) if (gear ? sim.GearAt(4 + q) != null : S.parts[q] >= 0) pn++;
            Lbl(new Rect(x, y, w, 23), Col(HDim, Loc.T("부품") + " " + pn + "/5"), skL); y += 25;
            float pw = (w - 4 * 4) / 5;
            for (int q = 0; q < 5; q++)
            {
                var pr = new Rect(x + q * (pw + 4), y, pw, 20);
                if (gear)
                {
                    var gi = sim.GearAt(4 + q);
                    if (gi != null) { var rc = RarCol[gi.rarity]; SkRect(pr, new Color(rc.r * 0.22f, rc.g * 0.22f, rc.b * 0.22f), rc, 1); SkFill(new Rect(pr.center.x - 3, pr.center.y - 3, 6, 6), rc); }
                    else SkRect(pr, SkBox, new Color(0.25f, 0.3f, 0.38f), 1);
                    continue;
                }
                bool has = S.parts[q] >= 0;
                SkRect(pr, has ? new Color(0.2f, 0.17f, 0.1f) : SkBox, has ? SkAmber : new Color(0.25f, 0.3f, 0.38f), 1);
                if (has) SkFill(new Rect(pr.center.x - 3, pr.center.y - 3, 6, 6), SkAmber);
            }
            if (gear && !ModalUp && Bt(new Rect(r.x, r.y, r.width, y + 24 - r.y), GUIContent.none, GUIStyle.none)) { GearOpenWin(); return; }
            // 청구 예약 · 투자 가능 · 코어 — 아래에 붙인다
            double reserve = 0;
            if (S.bill < SweepSim.Bills.Length && !sim.M.cleanReady) reserve = System.Math.Max(0, System.Math.Min(sim.BillAmount, sim.BillAmount - S.runAvg * System.Math.Max(0, S.billDue - 1)));   // 청구 예약액 — 남은 판 벌이(평균)로 못 메우는 몫 · 안내값
            double inv = System.Math.Max(0, S.cash - reserve);
            float my = r.yMax - 76;
            SkFill(new Rect(x, my, w, 1), SkLine); my += 8;
            skInvestR = new Rect(r.x + 2, my - 4, r.width - 4, 70);
            void Row(string k, string v, string hex) { string kk = Col(HDim, k); float kw = skL.CalcSize(new GUIContent(kk)).x; float vw = Mathf.Max(30, w - kw - 6); string vv = v; while (vv.Length > 1 && skR.CalcSize(new GUIContent("<size=10>" + vv + "…</size>")).x > vw) vv = vv.Substring(0, vv.Length - 1); if (vv != v) vv += "…"; Lbl(new Rect(x, my, kw + 2, 22), kk, skL); Lbl(new Rect(x + kw + 4, my, vw, 22), Fit(Col(hex, vv), 14, vw, skR, 10), skR); my += 22; }
            Row(Loc.T("할부 예약액"), KNum.ShortDec(reserve), "d0a580");
            Row(Loc.T("투자 가능액"), KNum.ShortDec(inv), HInk);
            Row(Loc.T("코어"), S.keys.ToString(), "d8ccff");
        }

        // ───────────────────────── 가운데 — 카드 격자 · 보유 · 다음 행성
        void SkMain(Rect r, bool modal)
        {
            SkLists(skTab);
            bool hasNext = skNextBuf.Count > 0, hasOwn = skOwnBuf.Count > 0;
            float nextH = hasNext ? 134 : 0, ownH = hasOwn ? 32 : 0;
            var gridR = new Rect(r.x, r.y, r.width, r.height - nextH - ownH);
            SkGrid(gridR, modal);
            if (hasOwn) SkOwned(new Rect(r.x, gridR.yMax + 2, r.width, 28));
            if (hasNext) SkNext(new Rect(r.x, r.yMax - 130, r.width, 130));
        }
        const float SkTop = 14;   // 격자 위 여백 — 추천 띠가 걸친다
        void SkGrid(Rect r, bool modal)
        {
            var ev = Event.current; skGridR = r; skRecR = default;
            const int cols = 4; float pad = 6, gap = 12, sbw = 6, ch = 156;
            float cw = Mathf.Floor((r.width - sbw - 4 - pad * 2 - gap * (cols - 1)) / cols);
            var list = skGridBuf;
            float contentH = SkTop + Mathf.Ceil(list.Count / (float)cols) * (ch + gap) - gap + 8;
            skGridH = r.height;
            if (!modal && ev.type == EventType.ScrollWheel && r.Contains(ev.mousePosition)) { skScroll[skTab] += ev.delta.y * 24; ev.Use(); }
            skScroll[skTab] = Mathf.Clamp(skScroll[skTab], 0, Mathf.Max(0, contentH - r.height));
            float sy = skScroll[skTab];
            bool inGrid = r.Contains(ev.mousePosition);
            skCardRects.Clear();
            GUI.BeginGroup(r);
            if (list.Count == 0)
            {
                var er = new Rect(pad, SkTop, r.width - pad * 2 - sbw - 4, 96); SkDash(er, new Color(0.2f, 0.26f, 0.36f));
                Lbl(er, Col(HDim, Loc.T("지금 살 것 없음") + (skNextBuf.Count > 0 ? "\n" + Loc.T("다음 행성 도착 대기") : "")), skC);
            }
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i]; float sparseY = list.Count <= cols ? Mathf.Max(0, (r.height - ch - SkTop) * 0.35f) : 0;
                var cr = new Rect(pad + (i % cols) * (cw + gap), SkTop + sparseY - sy + (i / cols) * (ch + gap), cw, ch);
                skCardRects.Add((c, cr));
                skCardScr[c] = new Rect(r.x + cr.x, r.y + cr.y, cr.width, cr.height);
                if (cr.yMax + 6 < 0 || cr.y - 14 > r.height) continue;
                SkCard(cr, c, c == skRec[skTab], modal, inGrid, r);
            }
            GUI.EndGroup();
            if (contentH > r.height)
            {   // 얇은 스크롤 막대
                var tr = new Rect(r.xMax - sbw, r.y + SkTop, 4, r.height - SkTop); SkFill(tr, new Color(0.12f, 0.17f, 0.24f));
                float th = Mathf.Max(30, tr.height * r.height / contentH), ty = tr.y + (tr.height - th) * (sy / Mathf.Max(1, contentH - r.height));
                SkFill(new Rect(tr.x, ty, 4, th), new Color(0.3f, 0.38f, 0.5f));
            }
        }
        /// <summary>단계 점 (10단계까지) · 넘으면 얇은 막대 + 숫자</summary>
        void SkLvMark(float x, float y, int lv, int mx, Color col, float a, float maxW)
        {
            if (mx <= 10)
            {
                for (int q = 0; q < mx; q++)
                {
                    var d = new Rect(x + q * 11, y, 8, 8);
                    if (q < lv) SkFill(d, new Color(col.r, col.g, col.b, a)); else { SkFill(d, new Color(0.04f, 0.05f, 0.09f, a)); Frame(d, new Color(SkDim.r, SkDim.g, SkDim.b, a * 0.8f), 1); }
                }
                return;
            }
            string t = lv + "/" + mx; float tw = SkW(t), bw = Mathf.Clamp(maxW - tw - 8, 30, 70);
            SkFill(new Rect(x, y + 2, bw, 4), new Color(0.04f, 0.05f, 0.09f, a));
            SkFill(new Rect(x, y + 2, bw * Mathf.Clamp01(lv / (float)mx), 4), new Color(col.r, col.g, col.b, a));
            GUI.color = new Color(1, 1, 1, a); Lbl(new Rect(x + bw + 6, y - 6, tw + 6, 20), Col(HDim, t), skL); GUI.color = Color.white;
        }
        void SkIcon(Rect box, Card c, int n, Color edge, float a)
        {
            SkFill(box, new Color(SkBox.r, SkBox.g, SkBox.b, a)); Frame(box, new Color(edge.r, edge.g, edge.b, a), 2);
            var ns = sim.CardNodes(c); int ico = n >= 0 ? n : ns.Count > 0 ? ns[0] : c.nodes.Count > 0 ? c.nodes[0] : -1;
            if (ico < 0) return;
            float s = Mathf.Round(box.width * 0.66f);
            GUI.color = new Color(1, 1, 1, a); DrawIcon(new Rect(box.center.x - s / 2, box.center.y - s / 2, s, s), SweepSim.Nodes[ico].id); GUI.color = Color.white;
        }
        void SkCard(Rect r, Card c, bool recSlot, bool modal, bool inGrid, Rect gridR)
        {
            int n = SkBuyNode(c); var st = SkCardSt(c, n);
            bool can = st == CSt.Buy, low = st == CSt.Cash, done = st == CSt.Done, lockd = !can && !low && !done;
            bool rec = recSlot && can;
            var mp = Event.current.mousePosition;
            bool hov = !modal && inGrid && r.Contains(mp);
            if (hov && can) r.y -= 2;
            if (rec) r = new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8);
            float a = can ? 1 : low ? 0.62f : done ? 0.5f : 0.48f;
            var tcol = SkTabCol(c.tab);
            if (rec) for (int g = 3; g >= 1; g--) { var gr = new Rect(r.x - g * 2, r.y - g * 2, r.width + g * 4, r.height + g * 4); Frame(gr, new Color(SkGold.r, SkGold.g, SkGold.b, 0.07f * (4 - g)), 2); }   // 금빛 번짐
            SkFill(r, can ? SkTile : low ? SkLowBg : SkPanel);
            float now = Time.unscaledTime;
            if (skBuyAt.TryGetValue(c, out var bt0))
            {   // 구매 반짝 — 금빛 채움 + 흰 테
                float k = Mathf.Clamp01((now - bt0) / 0.7f);
                if (k < 1) { SkFill(r, new Color(1f, 0.85f, 0.45f, 0.42f * (1 - k))); Frame(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(1, 1, 1, 1 - k), 3); }
                else if (now - bt0 > 2) skBuyAt.Remove(c);
            }
            if (skFreshAt.TryGetValue(c, out var ft0))
            {   // 돈이 모여 살 수 있게 됨 — 한 번 빛남
                float k = Mathf.Clamp01((now - ft0) / 0.9f);
                if (k < 1) Frame(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(SkGold.r, SkGold.g, SkGold.b, 1 - k), 2); else skFreshAt.Remove(c);
            }
            if (lockd) SkDash(r, new Color(0.24f, 0.31f, 0.43f));
            else if (rec) Frame(r, SkGold, 2);
            else if (can) Frame(r, hov ? SkGold : SkCanEdge, 2);
            else Frame(r, SkLine, low ? 2 : 1);
            if (skDenyCard == c && now - skDenyT < 0.3f) Frame(r, SkInk, 2);
            if (skKeyMode && skFocus == 1 && skSel == c) Frame(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Color.white, 2);
            if (rec)
            {   // 「추천」 띠
                string bt = "<b>" + Col(HDark, Loc.T("추천")) + "</b>"; float bw = skC.CalcSize(new GUIContent(bt)).x + 24;
                var br = new Rect(r.center.x - bw / 2, r.y - 11, bw, 20); SkFill(br, SkGold); Lbl(br, bt, skC);
                skRecR = new Rect(gridR.x + r.x, gridR.y + r.y - 12, r.width, r.height + 12);
            }
            float x = r.x + 10, w = r.width - 20, y0 = r.y + 12;
            // 아이콘 + 이름 + 단계
            SkIcon(new Rect(x, y0, 34, 34), c, n, lockd ? SkLine : tcol, Mathf.Max(a, 0.55f));
            string nm = SkTitle(c); float nx = x + 42, nw = x + w - nx, fy;
            GUI.color = new Color(1, 1, 1, Mathf.Max(a, 0.6f));
            int lv = sim.CardLv(c), mx = sim.CardMax(c);
            string nhex = can ? "eef2f6" : low ? "c3ccd8" : "9aa5b5";
            int fxLines = 3;
            int nsz = SkW(nm, 15, true) <= nw - 2 ? 15 : SkW(nm, 14, true) <= nw - 2 ? 14 : 0;
            if (nsz > 0)
            {
                Lbl(new Rect(nx, y0 - 1, nw + 4, 22), "<size=" + nsz + "><b>" + Col(nhex, nm) + "</b></size>", skL);
                GUI.color = Color.white; SkLvMark(nx, y0 + 25, lv, mx, tcol, Mathf.Max(a, 0.55f), nw);
                fy = y0 + 44;
            }
            else
            {
                Lbl(new Rect(nx, y0 - 3, nw + 4, 44), "<b>" + Col(nhex, SkWrapN(nm, 14, nw, 2, true)) + "</b>", skL);
                GUI.color = Color.white; SkLvMark(x, y0 + 38, lv, mx, tcol, Mathf.Max(a, 0.55f), w);
                fy = y0 + 49;
            }
            // 효과 「현재 → 다음」
            string fx = SkFx(c, n, w, fxLines);
            GUI.color = new Color(1, 1, 1, Mathf.Max(a, 0.6f)); Lbl(new Rect(x, fy, w + 4, 58), Col(can ? HInk : "b5bfcc", fx), skL); GUI.color = Color.white;
            for (int i = skPops.Count - 1; i >= 0; i--)
            {   // 숫자 튐 — 새 값이 떠오름
                var p = skPops[i]; float e = now - p.t0; if (e > 0.9f) { skPops.RemoveAt(i); continue; }
                if (p.c != c) continue;
                float pa = Mathf.Clamp01((0.9f - e) / 0.35f), ps = 1 + 0.25f * Mathf.Clamp01(1 - e / 0.2f);
                string pt = "<size=" + Mathf.RoundToInt(16 * ps) + "><b>" + Col(HGold, p.txt) + "</b></size>"; float pw = skL.CalcSize(new GUIContent(pt)).x;
                GUI.color = new Color(0, 0, 0, 0.6f * pa); Lbl(new Rect(x + w - pw + 1, fy - 2 - 34 * e + 1, pw + 4, 26), "<size=" + Mathf.RoundToInt(16 * ps) + "><b>" + p.txt + "</b></size>", skL);
                GUI.color = new Color(1, 1, 1, pa); Lbl(new Rect(x + w - pw, fy - 2 - 34 * e, pw + 4, 26), pt, skL); GUI.color = Color.white;
            }
            // 아래 — 가격 단추 · 돈 모인 정도 · 잠긴 이유 · 보유 중
            float by = r.yMax - 36;
            if (can)
            {
                var b = new Rect(x - 2, by, w + 4, 28); SkFill(b, hov ? new Color(1f, 0.8f, 0.45f) : SkAmber);
                Lbl(b, "<size=16><b>" + Col(HDark, KNum.ShortDec(sim.TileCost(n)) + " " + Loc.T("오르브")) + "</b></size>", skC);
            }
            else if (low)
            {
                var b = new Rect(x - 2, by + 2, w + 4, 23); SkFill(b, SkLowBtn);
                Lbl(b, "<size=15>" + Col(HDim, KNum.ShortDec(sim.TileCost(n)) + " " + Loc.T("오르브")) + "</size>", skC);
                float f = (float)System.Math.Min(1, sim.S.cash / System.Math.Max(1, sim.TileCost(n)));
                SkFill(new Rect(x - 2, by + 28, w + 4, 3), new Color(0.04f, 0.05f, 0.09f)); SkFill(new Rect(x - 2, by + 28, (w + 4) * f, 3), SkGold);
            }
            else if (done) Lbl(new Rect(x, by, w, 28), Col(HDim, Loc.T("보유 중")), skC);
            else
            {
                string why = SkWhy(c, st, n); float ww = w - 16; bool two = SkW(why) > ww - 2;
                string wt = two ? SkWrapN(why, 14, ww, 2) : why;
                float wy = two ? by - 8 : by + 5;
                Padlock(new Vector2(x + 1, wy + 3), 1.3f, SkAmber);
                Lbl(new Rect(x + 16, wy, ww + 4, 40), Col(HAmber, wt), skL);
            }
            if (hov) { skTipCard = c; skTipR = new Rect(gridR.x + r.x, gridR.y + r.y, r.width, r.height); }
            if (!modal && inGrid && Bt(r, GUIContent.none, GUIStyle.none))
            {   // 🔴 한 번 누르면 바로 구매
                skSel = c; skFocus = 1;
                SkTryBuy(c, n, false);
            }
        }
        /// <summary>마우스 올린 카드 — 두 줄 (이름 · 단계 / 설명)</summary>
        void SkTip(float X0, float W)
        {
            var c = skTipCard; int n = SkBuyNode(c); var ns = sim.CardNodes(c); int dn = n >= 0 ? n : ns.Count > 0 ? ns[0] : -1;
            float tw = 320, iw = tw - 20;
            string head = (c.Multi && dn >= 0 ? SkNodeName(dn) : SkTitle(c)) + (dn >= 0 ? "  " + Col(HDim, "Lv " + sim.S.lv[dn] + "/" + SweepSim.Nodes[dn].max) : "");
            string d = dn >= 0 ? sim.NodeDesc(dn).Replace("\n", " · ") : SkDesc(c, n);
            string body = SkWrapN(d, 14, iw, 3); int lines = body.Split('\n').Length;
            float h = 14 + 20 + lines * 18;
            float x = Mathf.Clamp(skTipR.x + skTipR.width / 2 - tw / 2, X0, X0 + W - tw), y = skTipR.y - h - 8;
            if (y < 52) y = skTipR.yMax + 8;
            var r = new Rect(x, y, tw, h);
            SkFill(r, new Color(0.02f, 0.03f, 0.06f, 0.97f)); Frame(r, SkLine, 1);
            Lbl(new Rect(r.x + 10, r.y + 7, iw + 4, 20), "<b>" + Col(HInk, head) + "</b>", skL);
            Lbl(new Rect(r.x + 10, r.y + 28, iw + 4, lines * 18 + 4), Col("b5bfcc", body), skL);
        }
        /// <summary>보유 줄 — 다 산 카드 이름만 작게</summary>
        void SkOwned(Rect r)
        {
            string lb = "<b>" + Col(HInk, Loc.T("보유 중")) + "</b>"; float lw = Mathf.Max(64, skL.CalcSize(new GUIContent(lb)).x + 12);
            Lbl(new Rect(r.x + 6, r.y, lw, r.height), lb, skLM);
            float x = r.x + 6 + lw, xEnd = r.xMax - 10; int shownN = 0;
            for (int i = 0; i < skOwnBuf.Count; i++)
            {
                var c = skOwnBuf[i]; string nm = SkTitle(c); float cw = 16 + 8 + SkW(nm) + 14;
                string more = string.Format(Loc.T("외 {0}"), skOwnBuf.Count - i); float mw = SkW(more) + 8;
                if (x + cw > xEnd - (i < skOwnBuf.Count - 1 ? mw : 0)) { Lbl(new Rect(x, r.y, mw + 4, r.height), Col(HDim, more), skLM); break; }
                var cr = new Rect(x, r.y + 2, cw, r.height - 4); SkRect(cr, SkPanel, SkLine, 1);
                SkIcon(new Rect(cr.x + 5, cr.center.y - 8, 16, 16), c, -1, SkTabCol(c.tab), 0.8f);
                Lbl(new Rect(cr.x + 26, cr.y, cw - 26, cr.height), Col("a9b4c6", nm), skLM);
                x += cw + 6; shownN++;
            }
        }
        /// <summary>다음 행성에서 열림 — 최대 3장 (이름 · 효과 · 이유) · 더 있으면 「외 N장」</summary>
        void SkNext(Rect r)
        {
            SkFill(new Rect(r.x + 6, r.y, r.width - 16, 1), SkLine);
            string t = "<b>" + Col(HInk, Loc.T("다음 행성에서 열림")) + "</b>" + (skNextBuf.Count > 3 ? "   " + Col(HDim, string.Format(Loc.T("외 {0}장"), skNextBuf.Count - 3)) : "");
            Lbl(new Rect(r.x + 6, r.y + 6, r.width, 20), t, skL);
            float gap = 12, bw = (r.width - 16 - gap * 2) / 3, by = r.y + 28, bh = 100;
            for (int i = 0; i < Mathf.Min(3, skNextBuf.Count); i++)
            {
                var c = skNextBuf[i]; var (st, n) = SkState(c);
                var b = new Rect(r.x + 6 + i * (bw + gap), by, bw, bh);
                SkFill(b, new Color(SkPanel.r, SkPanel.g, SkPanel.b, 0.8f)); SkDash(b, new Color(0.24f, 0.31f, 0.43f));
                SkIcon(new Rect(b.x + 10, b.y + 10, 30, 30), c, n, SkLine, 0.55f);
                float tx = b.x + 50, tw = b.xMax - tx - 8;
                Lbl(new Rect(tx, b.y + 3, tw + 4, 25), Fit("<b>" + Col(HInk, SkTitle(c)) + "</b>", 15, tw, skL, 12), skL);
                string fx = SkFxBody(c, n, tw, 2);
                Lbl(new Rect(tx, b.y + 28, tw + 4, 43), Col(HDim, fx), skL);
                string why = SkWhy(c, st, n);
                Padlock(new Vector2(tx + 1, b.yMax - 16), 1.2f, SkAmber);
                Lbl(new Rect(tx + 15, b.yMax - 24, tw - 11, 24), Fit(Col(HAmber, why), 14, tw - 15, skL, 12), skL);
            }
        }
        void SkGo(Card c)
        {
            if (c == null) return;
            SkSetTab(c.tab); skSel = c; skChild = -1;
            skScrollTo = c;
        }
        Card skScrollTo;

        // ───────────────────────── 아래 — 궤도일보 · 부품 가게 · 전체 스킬 · 위치(청구서) · 출동
        Rect skGoR;
        void SkFooter(Rect r, bool modal)
        {
            var S = sim.S;
            SkFill(new Rect(r.x, r.y - 6, r.width, 1), SkLine);
            float x = r.x;
            bool Btn(string t, bool hot)
            {
                string s = "<size=14>" + t + "</size>"; float bw = skC.CalcSize(new GUIContent(s)).x + 24; var b = new Rect(x, r.y, bw, r.height); x += bw + 8;
                return !modal && BpBtn(b, s, hot);
            }
            int unreadN = sim.Unread;
            if (Btn(Loc.T("궤도일보") + (unreadN > 0 ? "  " + Col(HAmber, "● " + unreadN) : ""), false)) { newsOpen = true; newsSel = -1; }
            if (S.gearV > 0)
            {   // 11-20 장비 — 늘 첫 단추 · 새것 수
                int nn = sim.GearNewCount;
                if (Btn(Col("ffdf95", Loc.T("장비") + " ▸") + (nn > 0 ? "  " + Col(HAmber, "● " + nn) : ""), true)) GearOpenWin();
                if (sim.ShopOpen && Btn(Col("ffdf95", Loc.T("떠돌이 상인") + " ▸"), false)) { GoFlow(5); OrbitSfx.Play("tick", 0.6f); }
            }
            else if (sim.ShopOpen)
            {
                int filled = 0; foreach (var pp in S.parts) if (pp >= 0) filled++;
                if (Btn(Col("ffdf95", Loc.T("부품 가게") + " ▸") + "  " + Col(HDim, filled + "/5"), true)) { GoFlow(5); OrbitSfx.Play("tick", 0.6f); }
            }
            if (Btn(Loc.T("전체 스킬"), false)) { skAllOpen = true; skAllScroll = 0; OrbitSfx.Play("tick", 0.5f); }
            bool due = S.overdue && !sim.M.cleanReady;
            skGoR = new Rect(r.xMax - 140, r.y, 140, r.height);
            var mid = Rect.MinMaxRect(x + 4, r.y, skGoR.x - 10, r.yMax);
            if (S.bill < SweepSim.Bills.Length && !sim.M.cleanReady && S.overdue)
            {   // 납부일 — 누르면 납부 창 (🧾 11-20 할부 6장)
                bool canPay = S.cash > 0 || BlLoanOk;
                string bl = string.Format(Loc.T("{0}차 할부"), S.bill + 1) + " " + Col("ffdf95", KNum.ShortDec(sim.BillLeft)) + Loc.T("  <color=#ff8a7a>오늘 납부일</color>").Replace("ff8a7a", HAmber) + (canPay ? "  " + Col("6fcf97", Loc.T("▶ 납부")) : "");
                if (BpBtn(mid, Fit(bl, 14, mid.width - 8, center, 12), canPay) && !modal && canPay) BillOpenWin();
            }
            else if (PayHoldOk && payHold <= 0 && S.cash >= sim.BillAmount && tutId == null && dlgId == null)
            {   // ⌨ Space 꾹 — 청구서 납부 안내
                var kc = new Rect(mid.x, r.y + 7, 58, 20); SkFill(kc, new Color(1f, 0.86f, 0.52f));
                Lbl(kc, "<b>" + Col("1c1405", "Space") + "</b>", skC);
                Lbl(new Rect(kc.xMax + 10, r.y + 8, mid.xMax - kc.xMax - 10, 20), Fit(Col("ffdf95", Loc.T("꾹 눌러 할부 납부") + " · <b>" + KNum.Fmt(sim.BillAmount) + "</b>"), 14, mid.xMax - kc.xMax - 10, skL, 13), skL);
            }
            else
            {
                string loc = Col(HDim, Loc.T("현재 위치")) + " " + Col(HInk, SweepSim.ZoneName[sim.ZoneOpen]);
                string progress = sim.HasGate ? sim.GateReady ? Col(HAmber, sim.GateName + " " + Mathf.CeilToInt((float)sim.GateLeft * 100) + "%") + "  " + Col(HDim, Loc.T("부수면") + " " + sim.NextName) : Col(HAmber, sim.GateLockReason) : "";
                if (mid.width > 40) { Marquee(new Rect(mid.x, r.y + (progress.Length > 0 ? 1 : 7), mid.width, 16), "<size=11>" + loc + "</size>", 11, label); if (progress.Length > 0) Marquee(new Rect(mid.x, r.y + 17, mid.width, 16), "<size=11>" + progress + "</size>", 11, label); }
            }
            string gw = due ? Loc.T("납부 먼저") : sim.M.cleanReady ? Loc.T("청산") : Loc.T("출동");
            bool gh = !modal && skGoR.Contains(Event.current.mousePosition);
            SkRect(skGoR, gh ? new Color(0.12f, 0.18f, 0.27f) : SkTabBg, gh || skFocus == 2 && skKeyMode ? new Color(1f, 0.87f, 0.58f) : new Color(0.5f, 0.56f, 0.64f), skFocus == 2 && skKeyMode ? 2 : 1);
            Lbl(skGoR, "<size=15><b>" + Col(HInk, gw + " ▸") + "</b></size>", skC);
            if (!modal && Bt(skGoR, GUIContent.none, GUIStyle.none)) SkLaunch(due);
        }
        void SkLaunch(bool due) { OrbitSfx.Play("tick", 0.6f); if (due && (sim.S.cash >= sim.BillLeft || BlLoanOk)) BillOpenWin(); else if (due) GoFlow(2); else Go(); }   // 🧾 11-20 납부일 — 낼 수 있으면 납부 창 · 못 내면 조종실(파산 덮개)

        // ───────────────────────── 키보드 — Tab 구역(탭 → 카드 → 출동) · Q E · 1~6 탭 · 방향키 · Enter
        void SkKeys(Event ev)
        {
            if (ev.type != EventType.KeyDown) { if (skScrollTo != null && ev.type == EventType.Repaint) SkEnsureVisible(skScrollTo); return; }
            var k = ev.keyCode; bool used = true;
            if (k == KeyCode.Tab) { skFocus = (skFocus + (ev.shift ? 2 : 1)) % 3; skKeyMode = true; if (skFocus == 1 && skSel == null && skCardRects.Count > 0) skSel = skCardRects[0].c; OrbitSfx.Play("tick", 0.3f); }
            else if (k == KeyCode.Q) { SkSetTab((skTab + 5) % 6); skKeyMode = true; OrbitSfx.Play("tick", 0.4f); }
            else if (k == KeyCode.E) { SkSetTab((skTab + 1) % 6); skKeyMode = true; OrbitSfx.Play("tick", 0.4f); }
            else if (k >= KeyCode.Alpha1 && k <= KeyCode.Alpha6) { SkSetTab(k - KeyCode.Alpha1); OrbitSfx.Play("tick", 0.4f); }
            else if (k == KeyCode.LeftArrow || k == KeyCode.RightArrow || k == KeyCode.UpArrow || k == KeyCode.DownArrow)
            {
                skKeyMode = true;
                int dx = k == KeyCode.LeftArrow ? -1 : k == KeyCode.RightArrow ? 1 : 0, dy = k == KeyCode.UpArrow ? -1 : k == KeyCode.DownArrow ? 1 : 0;
                if (skFocus == 0) { if (dx != 0) SkSetTab((skTab + 6 + dx) % 6); else if (dy > 0) { skFocus = 1; if (skSel == null && skCardRects.Count > 0) skSel = skCardRects[0].c; } }
                else if (skFocus == 2) { if (dx < 0 || dy < 0) skFocus = 1; }
                else
                {
                    skFocus = 1; int at = skCardRects.FindIndex(t => t.c == skSel);
                    if (at < 0) { if (skCardRects.Count > 0) skSel = skCardRects[0].c; else if (dy < 0) skFocus = 0; }
                    else
                    {
                        int to = at;
                        if (dx != 0) to = Mathf.Clamp(at + dx, 0, skCardRects.Count - 1);
                        else
                        {   // 위 · 아래 — 같은 열에서 가장 가까운 줄
                            var cur = skCardRects[at].r; float best = float.MaxValue;
                            for (int i = 0; i < skCardRects.Count; i++) { var o = skCardRects[i].r; float ddy = (o.center.y - cur.center.y) * dy; if (ddy <= 1) continue; float d = ddy * 4 + Mathf.Abs(o.center.x - cur.center.x); if (d < best) { best = d; to = i; } }
                            if (to == at && dy < 0) skFocus = 0;
                            else if (to == at && dy > 0) skFocus = 2;
                        }
                        if (to != at) { skSel = skCardRects[to].c; skChild = -1; OrbitSfx.Play("tick", 0.3f); }
                    }
                    skScrollTo = skSel;
                }
            }
            else if (k == KeyCode.Return || k == KeyCode.KeypadEnter)
            {
                skKeyMode = true;
                if (skFocus == 0) { skFocus = 1; if (skSel == null && skCardRects.Count > 0) skSel = skCardRects[0].c; }
                else if (skFocus == 2) SkLaunch(sim.S.overdue && !sim.M.cleanReady);
                else if (skSel != null) SkTryBuy(skSel, SkBuyNode(skSel), true);
                else if (skCardRects.Count > 0) skSel = skCardRects[0].c;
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
                if (top - SkTop < skScroll[skTab]) skScroll[skTab] = Mathf.Max(0, top - SkTop);
                else if (bot > skScroll[skTab] + skGridH) skScroll[skTab] = bot - skGridH + 8;
                return;
            }
        }

        // ───────────────────────── 전체 스킬 — 84장 밖 노드까지 전부 (§5.4) · 누르면 그 카드로
        /// <summary>상태 모양 (12px 정도) — 구매 가능 ■ · 돈 부족 오르브 · 코어 부족 코어 · 잠김 자물쇠 · 완료 체크</summary>
        void SkStIcon(CSt st, float ix, float sy0)
        {
            var scol = SkStCol(st);
            switch (st)
            {
                case CSt.Buy: SkFill(new Rect(ix, sy0 + 5, 9, 9), SkAmber); break;
                case CSt.Cash: GUI.color = new Color(1, 1, 1, 0.75f); OrbIco(ix, sy0 + 3, 11); GUI.color = Color.white; break;
                case CSt.Core: CoreIco(ix - 1, sy0 + 1, 15); break;
                case CSt.Done: { GUI.color = scol; int[] cy = { 2, 3, 4, 3, 2, 1, 0 }; for (int q = 0; q < 7; q++) GUI.DrawTexture(new Rect(ix + q * 1.7f, sy0 + 5 + cy[q] * 1.7f, 2.4f, 2.4f), white); GUI.color = Color.white; break; }   // 도트 체크
                default: Padlock(new Vector2(ix + 1, sy0 + 3), 1.4f, scol); break;
            }
        }
        void SkAll(bool modal)
        {
            var ev = Event.current;
            GUI.color = new Color(0.01f, 0.015f, 0.03f, 0.93f); GUI.DrawTexture(new Rect(0, -oy, vw, RefH + oy * 2), white); GUI.color = Color.white;
            var w = new Rect(ox + 60, 40, 840, 520);
            SkRect(w, SkPanel, SkAmber, 1);
            Lbl(new Rect(w.x + 18, w.y + 14, 500, 24), "<size=17><b>" + Loc.T("전체 스킬") + "</b></size>  " + Col(HDim, Loc.T("누르면 그 카드로")), skL);
            var xr = new Rect(w.xMax - 92, w.y + 12, 80, 26);
            if (BpBtn(xr, "<size=14>" + Loc.T("닫기") + "</size>") || ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape) { skAllOpen = false; if (ev.type == EventType.KeyDown) ev.Use(); OrbitSfx.Play("tick", 0.4f); return; }
            var lr = new Rect(w.x + 14, w.y + 50, w.width - 28, w.height - 64);
            if (ev.type == EventType.ScrollWheel && lr.Contains(ev.mousePosition)) { skAllScroll += ev.delta.y * 24; ev.Use(); }
            GUI.BeginGroup(lr);
            float y = -skAllScroll, colW = (lr.width - 16) / 3;
            for (int t = 0; t < SweepSim.CardTabs; t++)
            {
                Lbl(new Rect(0, y, lr.width, 20), "<b>" + Col("f5b653", Loc.T(SweepSim.CardTabKo[t])) + "</b>", skL); y += 24;
                int i = 0;
                var cardsT = new List<Card>(); foreach (var c in SweepSim.Cards) if (c.tab == t && sim.CardShown(c)) cardsT.Add(c);
                cardsT.Sort((a, b) => a.extra != b.extra ? (a.extra ? 1 : -1) : a.min != b.min ? a.min.CompareTo(b.min) : a.order.CompareTo(b.order));
                foreach (var c in cardsT)
                    foreach (var q in sim.CardNodes(c))
                    {
                        if (SweepSim.Retired(q)) continue;
                        var rr = new Rect((i % 3) * (colW + 8), y + (i / 3) * 22, colW, 20); i++;
                        if (rr.yMax < 0 || rr.y > lr.height) continue;
                        var qs = sim.NodeCardSt(q); bool h = rr.Contains(ev.mousePosition);
                        if (h) SkFill(rr, new Color(0.12f, 0.18f, 0.27f));
                        SkStIcon(qs, rr.x + 2, rr.y);
                        string lv = sim.S.lv[q] + "/" + SweepSim.Nodes[q].max; float lw = skR.CalcSize(new GUIContent(lv)).x;
                        Lbl(new Rect(rr.x + 19, rr.y + 1, rr.width - lw - 26, 18), Fit(Col(qs == CSt.Planet || qs == CSt.Parent ? "7d8a9c" : "e0e7ed", SkNodeName(q)), 14, rr.width - lw - 26, skL, 13), skL);
                        Lbl(new Rect(rr.xMax - lw - 4, rr.y + 1, lw + 2, 18), Col(HDim, lv), skR);
                        if (Bt(rr, GUIContent.none, GUIStyle.none)) { skAllOpen = false; SkGo(c); if (c.Multi) skChild = q; OrbitSfx.Play("tick", 0.45f); }
                    }
                y += Mathf.Ceil(i / 3f) * 22 + 10;
            }
            GUI.EndGroup();
            skAllScroll = Mathf.Clamp(skAllScroll, 0, Mathf.Max(0, y + skAllScroll - lr.height));
        }
    }
}
