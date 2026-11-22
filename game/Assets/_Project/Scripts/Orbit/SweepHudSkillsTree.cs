using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;
using Card = SalvageRun.Orbit.Sim.SweepSim.SkillCard;
using CSt = SalvageRun.Orbit.Sim.SweepSim.CardSt;

namespace SalvageRun.Orbit
{
    // 🌳 스킬 창 가운데 — 탭 하나 = 트리 하나 (11-22 사장님 승인 시안 treemock)
    //    왼쪽 뿌리 → 오른쪽 깊이별 열 · 깊이 = 같은 탭 안 부모 카드로 가는 가장 긴 길 (부모 카드 = Nodes[].par 가 든 카드)
    //    같은 열은 부모 높이 평균 순 · 자리는 늘 고정 (상태로 정렬하지 않음) · 스크롤 없음
    //    「심화」 묶음은 맨 오른쪽 (열이 남으면 따로 한 열 · 모자라면 마지막 열 맨 아래) · 행성 잠금 칸도 반투명으로 자리 유지
    public partial class SweepHud
    {
        sealed class SkTNode
        {
            public Card c; public int col; public float fy; public Rect r;
            public readonly List<int> par = new List<int>();                 // 같은 탭 부모 (트리 안 번호)
            public readonly List<Rect> link = new List<Rect>(); public readonly List<int> linkPar = new List<int>();   // 부모 선 조각 (1px 사각) · 조각마다 어느 부모 선인지
            public readonly List<Card> ext = new List<Card>();               // 다른 탭 부모
            public string extTxt; public float extW;
            public int nLines = 1; public int kLv = -1, kN = -9, kSt = -1; public double kCost = -1; public string tName, tLv, tVal;   // 글 캐시 — 단계 · 살 노드 · 상태 · 값이 바뀔 때만 새로
        }
        sealed class SkTreeLay { public readonly List<SkTNode> nodes = new List<SkTNode>(); public Rect area; public float gut; public bool en; }
        readonly SkTreeLay[] skTrees = new SkTreeLay[SweepSim.CardTabs];
        SweepSim skTreeSim;

        const float SkChipH = 44;
        static readonly Color SkChipBg = new Color(0.051f, 0.075f, 0.133f), SkChipHov = new Color(0.078f, 0.125f, 0.216f), SkLock = new Color(0.227f, 0.271f, 0.376f),
            SkCanLine = new Color(0.416f, 0.333f, 0.188f), SkOwnLine = new Color(0.18f, 0.4f, 0.337f), SkTeal = new Color(0.373f, 0.878f, 0.722f),
            SkLinkOn = new Color(0.29f, 0.416f, 0.541f), SkLinkOff = new Color(0.133f, 0.173f, 0.267f);
        const string HTeal = "5fe0b8", HPoor = "b9c2d3", HLockTxt = "8390a8";

        /// <summary>탭 t 의 트리 — 카드 · 부모는 한 번만 계산 · 화면 칸 크기나 언어가 바뀌면 자리만 다시</summary>
        SkTreeLay SkTreeOf(int t, Rect area)
        {
            if (!ReferenceEquals(skTreeSim, sim)) { for (int i = 0; i < skTrees.Length; i++) skTrees[i] = null; skTreeSim = sim; }
            var tr = skTrees[t];
            if (tr != null && tr.area == area && tr.en == Loc.En) return tr;
            tr = skTrees[t] = new SkTreeLay { area = area, en = Loc.En };
            var idx = new Dictionary<Card, int>();
            foreach (var c in SweepSim.Cards) { if (c.tab != t || !sim.CardShown(c)) continue; idx[c] = tr.nodes.Count; tr.nodes.Add(new SkTNode { c = c }); }
            foreach (var nd in tr.nodes)
            {   // 부모 카드 — 품은 노드의 par 가 든 카드 (자기 자신 · 심화 묶음 · 다 은퇴한 카드는 뺀다)
                if (nd.c.extra) continue;
                foreach (int n in nd.c.nodes)
                {
                    if (SweepSim.Retired(n)) continue;
                    foreach (var p in SweepSim.Nodes[n].par)
                    {
                        int q = SweepSim.NodeAt(p); if (q < 0 || SweepSim.Retired(q)) continue;
                        var pc = SweepSim.CardOfNode(q); if (pc == null || pc == nd.c || pc.extra || !sim.CardShown(pc)) continue;
                        if (pc.tab == t) { if (idx.TryGetValue(pc, out int pi) && !nd.par.Contains(pi)) nd.par.Add(pi); }
                        else if (!nd.ext.Contains(pc)) nd.ext.Add(pc);
                    }
                }
            }
            // 깊이 — 부모로 가는 가장 긴 길 (돌고 도는 고리는 끊는다)
            int cnt = tr.nodes.Count; var dep = new int[cnt]; var stk = new bool[cnt];
            for (int i = 0; i < cnt; i++) dep[i] = -1;
            int Depth(int i)
            {
                if (dep[i] >= 0) return dep[i];
                if (stk[i]) return -1;
                stk[i] = true; int d = 0;
                foreach (int p in tr.nodes[i].par) { int pd = Depth(p); if (pd >= 0) d = Mathf.Max(d, pd + 1); }
                stk[i] = false; return dep[i] = d;
            }
            int maxD = 0; for (int i = 0; i < cnt; i++) if (!tr.nodes[i].c.extra) maxD = Mathf.Max(maxD, Depth(i));
            for (int i = 0; i < cnt; i++) { int di = dep[i]; tr.nodes[i].par.RemoveAll(p => dep[p] >= di); }   // 거꾸로 가는 선(고리)은 그리지 않는다
            const float pad = 10;
            int cols = maxD + 1; bool deepCol = (cols + 1) * 170 <= area.width - pad * 2;   // 심화 — 열이 남으면 따로 한 열
            bool anyDeep = false; foreach (var nd in tr.nodes) if (nd.c.extra) anyDeep = true;
            if (anyDeep && deepCol) cols++;
            for (int i = 0; i < cnt; i++) tr.nodes[i].col = tr.nodes[i].c.extra ? cols - 1 : dep[i];
            float colW = Mathf.Min(170, (area.width - pad * 2) / cols), nw = Mathf.Floor(Mathf.Min(132, colW - (colW < 120 ? 8 : 14)));   // 좁은 트리(항해)는 열 사이 틈을 줄여 칸을 넓힌다
            tr.gut = colW - nw;
            var colList = new List<SkTNode>();
            for (int d = 0; d < cols; d++)
            {
                colList.Clear();
                foreach (var nd in tr.nodes) if (nd.col == d) colList.Add(nd);
                float Avg(SkTNode nd) { if (nd.par.Count == 0) return 0; float s = 0; foreach (int p in nd.par) s += tr.nodes[p].fy; return s / nd.par.Count; }
                colList.Sort((a, b) => a.c.extra != b.c.extra ? (a.c.extra ? 1 : -1) : d == 0 ? a.c.order.CompareTo(b.c.order) : Avg(a) != Avg(b) ? Avg(a).CompareTo(Avg(b)) : a.c.order.CompareTo(b.c.order));
                float gap = area.height / (colList.Count + 1);
                for (int k = 0; k < colList.Count; k++)
                {
                    var nd = colList[k]; nd.fy = gap * (k + 1);
                    nd.r = new Rect(Mathf.Round(area.x + pad + d * colW + (colW - nw) / 2), Mathf.Round(area.y + nd.fy - SkChipH / 2), nw, SkChipH);
                }
            }
            foreach (var nd in tr.nodes)
                foreach (int p in nd.par) SkRoute(tr, tr.nodes[p], nd, p);
            foreach (var nd in tr.nodes)
            {   // 다른 탭 부모 — 「← 탭 · 이름」
                if (nd.ext.Count == 0) continue;
                var sb = new System.Text.StringBuilder("← "); var seen = new List<int>();
                for (int k = 0; k < nd.ext.Count; k++) { int tb = nd.ext[k].tab; if (seen.Contains(tb)) continue; if (seen.Count > 0) sb.Append(", "); seen.Add(tb); sb.Append(Loc.T(SweepSim.CardTabKo[tb])); }   // 11-23 탭 이름만 (카드 이름은 길어 아래 칸에 붙었다)
                nd.extW = nd.r.width + tr.gut - 6; nd.extTxt = SkEllip(sb.ToString(), 11, nd.extW, false);
            }
            return tr;
        }

        // ───────────────────────── 그리기
        void SkTree(Rect area, bool modal)
        {
            var tr = SkTreeOf(skTab, area);
            skCardRects.Clear(); skTutR = default;
            bool inArea = !modal && !skAllOpen && area.Contains(Mp);
            if (Event.current.type == EventType.Repaint)
                for (int pass = 0; pass < 2; pass++)
                    foreach (var nd in tr.nodes)
                        for (int i = 0; i < nd.link.Count; i++)
                        {   // 부모 오른쪽 → 자식 왼쪽 꺾은 1px 선 · 부모를 샀으면 조금 밝게 (밝은 선이 위)
                            bool on = sim.CardLv(tr.nodes[nd.linkPar[i]].c) > 0;
                            if (on != (pass == 1)) continue;
                            SkFill(nd.link[i], on ? SkLinkOn : SkLinkOff);
                        }
            foreach (var nd in tr.nodes) SkChip(nd, modal, inArea);
            var tipC = skTipCard ?? (TestSkillsTip ? skSel : null);   // 에디터 촬영은 마우스가 없어 고른 칸으로
            if ((inArea || TestSkillsTip) && tipC != null && skCardScr.TryGetValue(tipC, out var tipR)) SkChipTip(tipC, tipR, area);
        }
        /// <summary>마우스 올린 칸 옆 작은 설명 (11-23 사장님 「찍으면서 뭔지 모르겠더라」) — 이름 · 단계 · 효과 · 가격 또는 잠긴 이유</summary>
        public bool TestSkillsTip;   // 에디터 촬영용
        void SkChipTip(Card c, Rect cr, Rect area)
        {
            const float w = 280, pad = 10, bw = w - pad * 2;
            int n = SkBuyNode(c); var st = SkCardSt(c, n);
            int dn = n >= 0 ? n : c.nodes.Count > 0 ? c.nodes[0] : -1;
            string nm = SkTitle(c);
            if (c.Multi && dn >= 0 && SkNodeName(dn) != nm) nm += " · " + SkNodeName(dn);
            string lvs = dn >= 0 ? "Lv " + sim.S.lv[dn] + "/" + SweepSim.Nodes[dn].max : "";
            string head = "<size=14><b>" + Col(HInk, SkEllip(nm, 14, bw - 60, true)) + "</b></size>" + (lvs.Length > 0 ? "  <size=12>" + Col(HDim, lvs) + "</size>" : "");
            string fx = SkFxBody(c, n, bw, 4);
            int fl = string.IsNullOrEmpty(fx) ? 0 : fx.Split('\n').Length;
            string right = st == CSt.Done ? Col(HTeal, Loc.T("완료")) : st == CSt.Buy ? Col(HAmber, KNum.ShortDec(sim.TileCost(n)) + " " + Loc.T("오르브")) : st == CSt.Cash ? Col(HDim, Loc.T("돈 부족") + " · " + KNum.ShortDec(sim.TileCost(n)) + " " + Loc.T("오르브")) : Col(HAmber, SkWhy(c, st, n));
            float h = pad + 20 + (fl > 0 ? 4 + fl * 19 : 0) + 6 + 20 + pad;
            float x = cr.xMax + 8 + w <= area.xMax ? cr.xMax + 8 : cr.x - 8 - w;
            float y = Mathf.Clamp(cr.y, area.y, area.yMax - h);
            var r = new Rect(x, y, w, h);
            SkFill(r, SkPanel); Frame(r, SkLine, 1);
            float ty = r.y + pad;
            Lbl(new Rect(r.x + pad, ty, bw, 20), head, skL); ty += 24;
            if (fl > 0) { for (int i = 0; i < fl; i++) Lbl(new Rect(r.x + pad, ty + i * 19, bw, 20), "<size=14>" + Col("c8d0dc", fx.Split('\n')[i]) + "</size>", skL); ty += fl * 19; }
            SkFill(new Rect(r.x + pad, ty + 3, bw, 1), SkLine); ty += 6;
            Lbl(new Rect(r.x + pad, ty, bw, 20), Fit("<size=13>" + right + "</size>", 13, bw, skL, 10), skL);
        }
        /// <summary>부모 a → 자식 b 선 조각 — 붙은 열은 자식 앞 틈에서 한 번 꺾고 · 열을 건너면 가운데 칸을 피해 빈 높이로 돌아간다</summary>
        void SkRoute(SkTreeLay tr, SkTNode a, SkTNode b, int pi)
        {
            float g = tr.gut, x1 = a.r.xMax, y1 = Mathf.Round(a.r.center.y), x2 = b.r.x, y2 = Mathf.Round(b.r.center.y);
            float xa = Mathf.Round(x1 + g / 2), xb = Mathf.Round(x2 - g / 2);
            void Seg(float x, float y, float w, float h) { if (w <= 0 || h <= 0) return; b.link.Add(new Rect(x, y, w, h)); b.linkPar.Add(pi); }
            void H(float xs, float xe, float y) => Seg(Mathf.Min(xs, xe), y, Mathf.Abs(xe - xs) + 1, 1);
            void V(float x, float ys, float ye) => Seg(x, Mathf.Min(ys, ye), 1, Mathf.Abs(ye - ys) + 1);
            if (b.col - a.col <= 1) { H(x1, xb, y1); V(xb, y1, y2); H(xb, x2, y2); return; }
            bool Free(float y)
            {   // 가운데 열 칸 (위 작은 글 자리 포함) 에 안 걸리는 높이
                foreach (var o in tr.nodes) if (o.col > a.col && o.col < b.col && y >= o.r.y - (o.extTxt != null || o.ext.Count > 0 ? 18 : 5) && y <= o.r.yMax + 5) return false;
                return true;
            }
            float best = float.NaN, bc = float.MaxValue;
            void Try(float y) { if (!Free(y)) return; float k = Mathf.Abs(y - y1) + Mathf.Abs(y - y2); if (k < bc) { bc = k; best = y; } }
            Try(y2); Try(y1);
            foreach (var o in tr.nodes) if (o.col > a.col && o.col < b.col) { Try(Mathf.Round(o.r.y - 22)); Try(Mathf.Round(o.r.yMax + 11)); }
            if (float.IsNaN(best)) best = y2;
            H(x1, xa, y1); V(xa, y1, best); H(xa, xb, best); V(xb, best, y2); H(xb, x2, y2);
        }
        /// <summary>칸 하나 — 이름 · 단계/최대 · 다음 가격 · 아래 2px 진행 막대 · 상태색 테 (구매 가능 = 호박색 + 꺾쇠)</summary>
        void SkChip(SkTNode t, bool modal, bool inArea)
        {
            var c = t.c; var r = t.r;
            int n = SkBuyNode(c); var st = SkCardSt(c, n);
            int lv = sim.CardLv(c), mx = sim.CardMax(c);
            bool can = st == CSt.Buy, done = st == CSt.Done, poor = st == CSt.Cash, lockd = !can && !done && !poor;
            bool hov = inArea && r.Contains(Mp);
            float a = lockd ? 0.5f : 1;
            skCardRects.Add((c, r)); skCardScr[c] = r;
            if (can && skTutR.width <= 0 && !c.extra) skTutR = new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8);
            // 바탕 · 테
            var bg = hov ? SkChipHov : SkChipBg; SkFill(r, new Color(bg.r, bg.g, bg.b, lockd ? 0.6f : 1));
            float now = Time.unscaledTime;
            if (skBuyAt.TryGetValue(c, out var bt0))
            {   // 산 칸 — 짧은 사각 깜빡임 (세 걸음)
                float k = (now - bt0) / 0.36f;
                if (k < 1) SkFill(r, new Color(1f, 0.78f, 0.3f, 0.34f * (1 - Mathf.Floor(k * 3) / 3)));
                else if (now - bt0 > 2) skBuyAt.Remove(c);
            }
            var edge = can ? SkCanLine : done ? SkTeal : lv > 0 && !lockd ? SkOwnLine : SkLock;
            Frame(r, new Color(edge.r, edge.g, edge.b, a), 1);
            if (can)
            {   // 모서리 꺾쇠 — 왼쪽 위 · 오른쪽 아래
                SkFill(new Rect(r.x - 3, r.y - 3, 7, 1), SkAmber); SkFill(new Rect(r.x - 3, r.y - 3, 1, 7), SkAmber);
                SkFill(new Rect(r.xMax - 4, r.yMax + 2, 7, 1), SkAmber); SkFill(new Rect(r.xMax + 2, r.yMax - 4, 1, 7), SkAmber);
            }
            if (skDenyCard == c && now - skDenyT < 0.3f) Frame(r, SkInk, 1);
            if (skKeyMode && skFocus == 1 && skSel == c) Frame(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Color.white, 1);
            // 글 — 바뀔 때만 다시 만든다
            double cost = n >= 0 ? sim.TileCost(n) : -1;
            if (t.tName == null || t.kLv != lv || t.kN != n || t.kSt != (int)st || t.kCost != cost)
            {
                t.kLv = lv; t.kN = n; t.kSt = (int)st; t.kCost = cost;
                float iw = r.width - 12;
                string nhex = done ? HTeal : can || lv > 0 && !lockd ? HInk : poor ? HPoor : HLockTxt;
                string ttl = SkTitle(c); int nsz = SkW(ttl, 13) <= iw ? 13 : SkW(ttl, 12) <= iw ? 12 : 11; t.nLines = 1;
                string shown = SkEllip(ttl, nsz, iw, false);
                if (SkW(ttl, nsz) > iw)
                {   // 한 줄에 안 들어가면 두 줄 (칸 높이 44 안 · 아래 Lv/가격 한 줄) · 그래도 넘치는 줄만 …
                    var ws = SkWrapAll(ttl, 10, iw).Split('\n');
                    if (ws.Length <= 2) { nsz = 10; t.nLines = ws.Length; for (int q = 0; q < ws.Length; q++) ws[q] = SkEllip(ws[q], 10, iw, false); shown = string.Join("\n", ws); }
                }
                t.tName = "<size=" + nsz + ">" + Col(nhex, shown) + "</size>";
                string val = done ? Loc.T("완료") : st == CSt.Planet ? SkStVal(c, st, n, out _) : n >= 0 ? KNum.ShortDec(cost) : "";
                string lvs = "Lv " + lv + "/" + mx;
                float vw0 = SkW(val, 11);
                if (SkW(lvs, 11) + vw0 + 6 > iw) lvs = lv + "/" + mx;
                if (SkW(lvs, 11) + vw0 + 6 > iw && lockd) lvs = "";   // 좁은 칸 — 잠긴 칸은 열리는 곳이 단계보다 먼저 (진행은 아래 막대)
                float lw0 = lvs.Length > 0 ? SkW(lvs, 11) : -6;
                if (lw0 + vw0 + 6 > iw) val = SkEllip(val, 11, iw - lw0 - 6, false);
                t.tLv = "<size=11>" + Col(HLockTxt, lvs) + "</size>";
                t.tVal = "<size=11>" + Col(done ? HTeal : can ? HAmber : HLockTxt, val) + "</size>";
            }
            if (a < 1) GUI.color = new Color(1, 1, 1, a);
            float ly = t.nLines > 1 ? r.y + 29 : r.y + 24;
            Lbl(new Rect(r.x + 6, t.nLines > 1 ? r.y + 1 : r.y + 4, r.width - 10, t.nLines > 1 ? 36 : 20), t.tName, skL);
            Lbl(new Rect(r.x + 6, ly, r.width - 10, 16), t.tLv, skL);
            Lbl(new Rect(r.x + 6, ly, r.width - 11, 16), t.tVal, skR);
            if (t.extTxt != null) Lbl(new Rect(r.x, r.y - 18, t.extW + 4, 19), "<size=11>" + Col(HLockTxt, t.extTxt) + "</size>", skL);
            GUI.color = Color.white;
            if (lv > 0) SkFill(new Rect(r.x, r.yMax - 2, Mathf.Round(r.width * Mathf.Clamp01(lv / (float)mx)), 2), new Color(SkTeal.r, SkTeal.g, SkTeal.b, a));
            if (hov) skTipCard = c;
            if (!modal && inArea && Bt(r, GUIContent.none, GUIStyle.none))
            {   // 🔴 한 번 누르면 바로 구매
                skSel = c; skFocus = 1;
                SkTryBuy(c, n, false);
            }
        }

        // ───────────────────────── 아래 한 줄 설명 띠 — 마우스 올린 칸 (없으면 고른 칸) 이름 · 효과 · 가격 또는 잠긴 이유
        void SkInfoBand(Rect r)
        {
            SkFill(new Rect(r.x, r.y, r.width, 1), SkLine);
            if (guideT > 0 && guideMsg != null && guideRoom != 4) return;   // 초록 안내 띠가 이 자리에 뜬다 · 아래 글이 비쳐 겹쳐 보였다 (11-23)
            if (skTipCard != null || TestSkillsTip) return;   // 마우스 오버 설명 창이 같은 내용을 보여 주고 있다 (11-23)
            var c = skKeyMode ? skSel : null;                   // 띠는 키보드로 고를 때만
            float y = r.y + 9;
            if (c == null) { Lbl(new Rect(r.x + 6, y, r.width - 12, 20), "<size=13>" + Col(HDim, Loc.T("누르면 1단계 구매")) + "</size>", skL); return; }
            int n = SkBuyNode(c); var st = SkCardSt(c, n);
            int dn = n >= 0 ? n : c.nodes.Count > 0 ? c.nodes[0] : -1;
            string nm = SkTitle(c);
            if (c.Multi && dn >= 0 && SkNodeName(dn) != nm) nm += " · " + SkNodeName(dn);
            string right = st == CSt.Done ? Col(HTeal, Loc.T("완료")) : st == CSt.Buy ? Col(HAmber, KNum.ShortDec(sim.TileCost(n)) + " " + Loc.T("오르브")) : st == CSt.Cash ? Col(HDim, Loc.T("돈 부족") + " · " + KNum.ShortDec(sim.TileCost(n)) + " " + Loc.T("오르브")) : Col(HAmber, SkWhy(c, st, n));
            string rt = "<size=14>" + right + "</size>"; float rw = Mathf.Min(r.width * 0.4f, skL.CalcSize(new GUIContent(rt)).x + 4);
            string lvs = dn >= 0 ? "Lv " + sim.S.lv[dn] + "/" + SweepSim.Nodes[dn].max : "";
            string head = "<size=14><b>" + Col(HInk, SkEllip(nm, 14, 260, true)) + "</b></size>" + (lvs.Length > 0 ? "  <size=12>" + Col(HDim, lvs) + "</size>" : "");
            float hw = Mathf.Min(360, skL.CalcSize(new GUIContent(head)).x + 4);
            Lbl(new Rect(r.x + 6, y, hw, 20), head, skL);
            float fx0 = r.x + 6 + hw + 14, fw = r.xMax - rw - 18 - fx0;
            string fx = SkFxBody(c, n, 9999, 1); if (fx != null) fx = fx.Replace("\n", " ");
            if (!string.IsNullOrEmpty(fx) && fw > 40) Lbl(new Rect(fx0, y + 1, fw, 20), "<size=13>" + Col("b5bfcc", SkEllipRich(fx, 13, fw)) + "</size>", skL);
            Lbl(new Rect(r.xMax - rw - 6, y, rw, 20), Fit(right, 14, rw, skL, 10), skR);
        }
        void SkGo(Card c)
        {
            if (c == null) return;
            SkSetTab(c.tab); skSel = c; skChild = -1;
        }
    }
}
