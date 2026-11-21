using UnityEngine;
using SalvageRun.Orbit.Sim;
using Card = SalvageRun.Orbit.Sim.SweepSim.SkillCard;
using CSt = SalvageRun.Orbit.Sim.SweepSim.CardSt;

namespace SalvageRun.Orbit
{
    // 🃏 스킬 창 가운데 — 카드 격자 · 카드 한 장 · 툴팁 · 보유 줄 · 다음 행성
    public partial class SweepHud
    {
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
            const int cols = 4; float pad = 6, gap = 12, sbw = 6;
            float ch = Mathf.Clamp(Mathf.Floor((r.height - SkTop - gap - 8) / 2), 136, 156);   // 11-22 첫 화면에 두 줄이 가격 단추까지 다 들게 (보유 · 다음 행성 줄이 같이 있으면 격자가 낮다)
            skCardH = ch;
            float cw = Mathf.Floor((r.width - sbw - 4 - pad * 2 - gap * (cols - 1)) / cols);
            var list = skGridBuf;
            float contentH = SkTop + Mathf.Ceil(list.Count / (float)cols) * (ch + gap) - gap + 8;
            skGridH = r.height;
            if (!modal && Et == EventType.ScrollWheel && r.Contains(Mp)) { float rowH = ch + gap; skScroll[skTab] = (Mathf.Round(skScroll[skTab] / rowH) + Mathf.Sign(ev.delta.y)) * rowH; ev.Use(); }   // 휠은 한 줄씩 (줄이 반쯤 걸치지 않게)
            skScroll[skTab] = Mathf.Clamp(skScroll[skTab], 0, Mathf.Max(0, contentH - r.height));
            float sy = skScroll[skTab];
            float sparseX = pad;                                                  // 11-22 카드가 적어도 왼쪽 위부터 (넓은 빈칸 가운데에 뜨지 않게)
            bool inGrid = r.Contains(Mp);
            skCardRects.Clear();
            GUI.BeginGroup(r);
            if (list.Count == 0)
            {
                var er = new Rect(pad, SkTop, r.width - pad * 2 - sbw - 4, 96); SkDash(er, new Color(0.2f, 0.26f, 0.36f));
                Lbl(er, Col(HDim, Loc.T("지금 살 것 없음") + (skNextBuf.Count > 0 ? "\n" + Loc.T("다음 행성 도착 대기") : "")), skC);
            }
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                var cr = new Rect(sparseX + (i % cols) * (cw + gap), SkTop - sy + (i / cols) * (ch + gap), cw, ch);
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
            string t = "Lv " + lv + "/" + mx; float tw = SkW(t), bw = Mathf.Clamp(maxW - tw - 8, 30, 70);   // 11-22 「0/26」만으론 단계로 안 읽혔다 · 툴팁 「Lv 0/26」과 같은 꼴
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
            var mp = Mp;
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
            int fxLines = skCardH < 150 ? 2 : 3;                                  // 낮은 카드는 효과 두 줄까지 (가격 단추와 안 겹치게)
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
            float popA = 0; string popTxt = null; float popE = 0;
            for (int i = skPops.Count - 1; i >= 0; i--)
            {   // 숫자 튐 — 이 카드 것 (효과 줄 자리에 잠깐 대신 뜬다)
                var p = skPops[i]; float e = now - p.t0; if (e > 0.9f) { skPops.RemoveAt(i); continue; }
                if (p.c != c || popTxt != null) continue;
                popTxt = p.txt; popE = e; popA = Mathf.Clamp01((0.9f - e) / 0.35f);
            }
            GUI.color = new Color(1, 1, 1, (can ? 1 : low ? 0.82f : 0.76f) * (1 - 0.9f * popA)); Lbl(new Rect(x, fy, w + 4, 58), Col(can ? HInk : "b5bfcc", fx), skL);   // 11-22 잠긴 카드 효과 글이 너무 어두웠다 · 테두리 · 아이콘 · 이름은 흐린 그대로 (잠김 느낌) GUI.color = Color.white;
            if (popTxt != null)
            {   // 11-22 결과 글은 효과 줄 자리에서 (위 「Lv 0/26」과 겹치지 않게 · 조금만 떠오름)
                float ps = 1 + 0.25f * Mathf.Clamp01(1 - popE / 0.2f); int psz = Mathf.RoundToInt(16 * ps);
                string pt = "<size=" + psz + "><b>" + Col(HGold, popTxt) + "</b></size>"; float pw = Mathf.Min(w, skL.CalcSize(new GUIContent(pt)).x);
                float py = fy + 2 - 6 * popE;
                GUI.color = new Color(0, 0, 0, 0.6f * popA); Lbl(new Rect(x + 1, py + 1, pw + 4, 26), "<size=" + psz + "><b>" + popTxt + "</b></size>", skL);
                GUI.color = new Color(1, 1, 1, popA); Lbl(new Rect(x, py, pw + 4, 26), pt, skL); GUI.color = Color.white;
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
                var b = new Rect(x - 2, by, w + 4, 28); SkFill(b, SkLowBtn);   // 11-22 살 수 있는 단추와 같은 높이 · 단추 밑 빈 막대(어두운 줄)가 단추가 잘린 것처럼 보였다
                float f = (float)System.Math.Min(1, sim.S.cash / System.Math.Max(1, sim.TileCost(n)));
                if (f > 0) SkFill(new Rect(b.x, b.yMax - 3, b.width * f, 3), SkGold);   // 돈 모인 정도 — 단추 안 아래 끝 금빛 (빈 몫은 그리지 않는다)
                Lbl(new Rect(b.x, b.y, b.width, b.height - 2), "<size=15>" + Col(HDim, KNum.ShortDec(sim.TileCost(n)) + " " + Loc.T("오르브")) + "</size>", skC);
            }
            else if (done) Lbl(new Rect(x, by, w, 28), Col(HDim, Loc.T("보유 중")), skC);   // 11-22 3차: 「완료」는 스킬을 다 산 것처럼 읽혀 되돌림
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
        /// <summary>보유 중 줄 — 끝 단계까지 다 산 카드 이름만 작게</summary>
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
        /// <summary>다른 행성에서 열림 (카드마다 행성이 다르다) — 최대 3장 (이름 · 효과 · 이유) · 더 있으면 「외 N장」</summary>
        void SkNext(Rect r)
        {
            SkFill(new Rect(r.x + 6, r.y, r.width - 16, 1), SkLine);
            string t = "<b>" + Col(HInk, Loc.T("다른 행성에서 열림")) + "</b>" + (skNextBuf.Count > 3 ? "   " + Col(HDim, string.Format(Loc.T("{0}장"), skNextBuf.Count)) : "");   // 11-22 「… 열림 외 2장」 어색 → 전체 장 수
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
    }
}
