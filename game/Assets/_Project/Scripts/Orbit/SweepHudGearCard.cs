using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎒 장비 카드 그리기 — 큰 카드 · 작은 카드
    public partial class SweepHud
    {
        // ───────────────────────── 카드 (등급 테두리 · 아이콘 · 위력 큰 숫자 · +N · 효과 줄 · 출처 행성)
        /// <summary>카드 한 장. cmp = 비교 상대 (▲▼) · plus/rar = 미리 보기 값 · newLine = 돌파로 생길 줄 자리 · hi = 고른 줄 · over = 그 줄을 바꿔 쓴 글</summary>
        void GCard(Rect r, GearItem it, GearItem cmp, float a = 1, int plus = -1, int rar = -1, bool newLine = false, int hi = -1, string over = null, bool overGreen = false)
        {
            gLineR.Clear(); if (it == null) return;
            int rr = rar >= 0 ? rar : it.rarity, pl = plus >= 0 ? plus : it.enhance; var rc = RarCol[rr]; string rh = RarHex(rr);
            float k = r.width / 96f, now = Time.unscaledTime;
            var c0 = GUI.color;
            CardShadow(r, a);
            if (rr >= 2)
            {   // 영웅 · 전설 — 뒤에 은은한 빛
                float p = 0.5f + 0.5f * Mathf.Sin(now * 2.2f);
                GUI.color = new Color(rc.r, rc.g, rc.b, (rr == 3 ? 0.14f + 0.07f * p : 0.1f) * a);
                GUI.DrawTexture(new Rect(r.x - r.width * 0.05f, r.y - r.height * 0.04f, r.width * 1.1f, r.height * 1.08f), texDisc);
            }
            var inner = new Rect(r.x + 3 * k, r.y + 3 * k, r.width - 6 * k, r.height - 6 * k);
            GUI.color = new Color(0.055f, 0.078f, 0.13f, a); GUI.DrawTexture(inner, white);
            GUI.color = new Color(rc.r, rc.g, rc.b, 0.09f * a); GUI.DrawTexture(new Rect(inner.x, inner.y, inner.width, inner.height * 0.3f), white);
            GUI.color = new Color(1, 1, 1, a); GCrop(r, GTex("frame_" + rr), GFrameBox, rr);
            var c = new Rect(r.x + r.width * 0.155f, r.y + r.height * 0.105f, r.width * 0.69f, r.height * (rr == 3 ? 0.745f : 0.82f));
            if (r.width < 180) { GCardSmall(c, it, rr, pl, a); GUI.color = c0; return; }
            float s = Mathf.Clamp(c.width / 214f, 0.85f, 1.15f); int F(float v) => Mathf.RoundToInt(v * s);   // 작은 카드도 글자 13 이상 (강화 화면 카드가 목록보다 작은 글자였다 11-22)
            float y = c.y, ic = Mathf.Round(44 * s);
            SkFill(new Rect(c.x, y, ic, ic), new Color(0.03f, 0.045f, 0.08f, a)); Frame(new Rect(c.x, y, ic, ic), new Color(rc.r, rc.g, rc.b, 0.55f * a), 1);
            GUI.color = new Color(1, 1, 1, a); GIconAt(new Rect(c.x + 3, y + 3, ic - 6, ic - 6), it, a);
            float nx = c.x + ic + 8, nw = c.xMax - nx;
            if (pl > 0)
            {   // +N — 아이콘 아래 모서리에 금 딱지 (틀 장식과 이름을 피해)
                string pt = "<size=" + F(13) + "><b>" + Col(HDark, "+" + pl) + "</b></size>"; float pw = skC.CalcSize(new GUIContent(pt)).x + 6;
                var pb = new Rect(c.x + ic - pw + 4, y + ic - F(15), pw, F(22)); SkFill(pb, new Color(SkGold.r, SkGold.g, SkGold.b, a)); Lbl(pb, pt, skC);
            }
            var nameRect = new Rect(nx, y - 2, nw + 4, F(28)); string nameText = Fit("<b>" + Col(HInk, GName(it)) + "</b>", F(GTitleSize + 1), nw, skL, 9);
            Lbl(nameRect, nameText, skL); ProbeIn(c, nameRect, nameText, skL);
            Lbl(new Rect(nx, y + F(23), nw + 4, F(24)), Fit(Col(rh, GRar(rr) + " " + GType(it.kind)), F(GSmallSize + 1), nw, skL, 8), skL);
            Lbl(new Rect(nx, y + F(41), nw + 4, F(20)), Fit(Col(GDim, GPlanet(it)), F(GSmallSize + 1), nw, skL, 8), skL);
            y += Mathf.Max(ic + F(12), F(66));
            string dl = GPowDelta(it, cmp);
            float deltaW = dl == null ? 0 : Mathf.Max(F(44), skR.CalcSize(new GUIContent("<size=" + F(GBodySize + 1) + "><b>" + dl + "</b></size>")).x + 4);
            string lab = "<size=" + F(GSmallSize + 1) + ">" + Col(GDim, GPowLabel(it)) + "</size>"; float lw = Mathf.Min(skL.CalcSize(new GUIContent(lab)).x, c.width * (dl == null ? 0.45f : 0.34f));
            Lbl(new Rect(c.x, y + F(18), lw + 4, F(24)), GFitPlain(GPowLabel(it), GDim, F(GSmallSize + 1), lw, skL), skL);
            float numberW = Mathf.Max(20, c.width - lw - 8 - deltaW);
            string shownNum = GFitPlain(rar > it.rarity ? GPowNumBreak(it) : plus >= 0 && plus != it.enhance ? GPowNumAt(it, pl) : GPowNum(it), rh, F(38), numberW, skL, F(18), true);
            var numberRect = new Rect(c.x + lw + 6, y, numberW, F(51)); Lbl(numberRect, shownNum, skL); ProbeIn(c, numberRect, shownNum, skL);
            if (dl != null) Lbl(new Rect(c.xMax - deltaW, y + F(18), deltaW, F(24)), Fit("<b>" + dl + "</b>", F(GBodySize + 1), deltaW, skR, 9), skR);
            y += F(52);
            SkFill(new Rect(c.x, y, c.width, 1), new Color(SkLine.r, SkLine.g, SkLine.b, a)); y += F(7);
            float rh2 = F(25);
            float uniqueH = rr == 3 ? (GUnique(it).d.Length > 0 ? F(58) : F(34)) : 0;
            float lineBottom = c.yMax - uniqueH - F(10);
            bool clippedLines = false;
            if (it.lines.Count == 0 && rr < 3 && !newLine) { Lbl(new Rect(c.x, y, c.width, rh2), "<size=" + F(13) + ">" + Col(GDim, Loc.T("효과 없음")) + "</size>", skL); y += rh2; }
            for (int i = 0; i < it.lines.Count; i++)
            {
                if (y + rh2 > lineBottom) { clippedLines = true; break; }
                var ln = it.lines[i]; var row = new Rect(c.x - 4, y - 1, c.width + 8, rh2); gLineR.Add(row);
                if (i == hi) { SkFill(row, new Color(SkGold.r, SkGold.g, SkGold.b, 0.12f * a)); Frame(row, new Color(overGreen ? 0.48f : SkGold.r, overGreen ? 0.95f : SkGold.g, overGreen ? 0.61f : SkGold.b, a), 1); }
                string t = i == hi && over != null ? over : SweepSim.GearLineText(it.kind, ln);
                string d = null;
                if (cmp != null)
                {
                    double cv = 0; bool has = false; foreach (var q in cmp.lines) if (q.key == ln.key) { cv += q.value; has = true; }
                    d = has ? GDeltaShown(it.kind, ln.key, ln.value, cv) ?? Col(GDim, Loc.T("같음")) : GDelta(it.kind, ln.key, ln.value) ?? Col(UpHex.TrimStart('#'), "▲");
                }
                float dw = d != null ? skR.CalcSize(new GUIContent("<size=" + F(14) + ">" + d + "</size>")).x + 4 : 0;
                Lbl(new Rect(c.x, y, Mathf.Max(20, c.width - dw), rh2), Fit(Col(i == hi && overGreen ? UpHex.TrimStart('#') : HInk, t), F(GBodySize + 1), Mathf.Max(20, c.width - dw - 2), skL, 9), skL);
                if (d != null) Lbl(new Rect(c.x, y + 1, c.width, rh2), "<size=" + F(14) + ">" + d + "</size>", skR);
                y += rh2;
            }
            if (newLine && y + rh2 <= lineBottom) { Lbl(new Rect(c.x, y, c.width, rh2), Fit(Col(UpHex.TrimStart('#'), Loc.T("효과 1줄 추가")), F(15), c.width - 24, skL, 9), skL); Lbl(new Rect(c.x, y + 1, c.width, rh2), "<size=" + F(14) + ">" + Col(UpHex.TrimStart('#'), "▲") + "</size>", skR); y += rh2; }   // 돌파 = 같은 종류 효과 줄 하나 더 (Sim GearBreakthrough)
            else if (newLine) clippedLines = true;
            if (cmp != null)
                foreach (var q in cmp.lines)
                {
                    bool has = false; foreach (var ln in it.lines) if (ln.key == q.key) has = true; if (has) continue;
                    if (y + rh2 > lineBottom) { clippedLines = true; break; }
                    string t = SweepSim.GearLineText(cmp.kind, q);
                    Lbl(new Rect(c.x, y, c.width, rh2), Fit(Col(GDim, t), F(GBodySize + 1), c.width - 50, skL, 9), skL);
                    float tw = Mathf.Min(c.width - 50, skL.CalcSize(new GUIContent(Fit(t, F(15), c.width - 50, skL, 9))).x);
                    SkFill(new Rect(c.x, y + rh2 * 0.5f, tw, 1), new Color(0.36f, 0.41f, 0.5f, a));
                    Lbl(new Rect(c.x, y + 1, c.width, rh2), "<size=" + F(14) + ">" + Col(DownHex.TrimStart('#'), Loc.T("▼ 잃음")) + "</size>", skR);
                    y += rh2;
                }
            if (clippedLines) Lbl(new Rect(c.x, lineBottom - rh2, c.width, rh2), Col(GDim, "…"), skR);
            if (rr == 3)
            {   // 전설 고유 — 금테 상자
                var (ut, ud) = GUnique(it);
                float bh = ud.Length > 0 ? F(58) : F(34); var b = new Rect(c.x - 4, y, c.width + 8, bh);
                b.y = c.yMax - bh - F(4);
                SkFill(b, new Color(1f, 0.81f, 0.35f, 0.08f * a)); Frame(b, new Color(SkGold.r, SkGold.g, SkGold.b, a), 1);
                Lbl(new Rect(b.x + 12, b.y + 5, b.width - 24, F(25)), Fit("<b>" + Col(HGold, ut) + "</b>", F(GBodySize), b.width - 24, skL, 9), skL);
                if (ud.Length > 0) Lbl(new Rect(b.x + 12, b.y + F(30), b.width - 24, F(23)), GFitPlain(ud, "f0dca0", F(GSmallSize + 1), b.width - 24, skL, 9), skL);
            }
            GUI.color = c0;
        }
        string GPowNumAt(GearItem it, int plus) { int e0 = it.enhance; it.enhance = plus; string s = GPowNum(it); it.enhance = e0; return s; }
        string GPowNumBreak(GearItem it) { double b0 = it.breakPower; int e0 = it.enhance; it.breakPower = System.Math.Max(1, b0) * (1 + SweepSim.GearEnhanceK * e0); it.enhance = 0; string s = GPowNum(it); it.breakPower = b0; it.enhance = e0; return s; }
        /// <summary>작은 카드 (깔린 카드 · 보상) — 아이콘 크게 · 이름 · 등급 · 위력</summary>
        void GCardSmall(Rect c, GearItem it, int rr, int pl, float a)
        {
            string rh = RarHex(rr);
            // 세로 자리를 먼저 셈 · 전설 고유 줄이 위력 숫자에 붙었다 (상자 10회 끝 화면 11-22) · 모자라면 등급 줄을 뺌 (테 색 · 고유 줄이 등급을 말함)
            const float nameH = 21, rarH = 19, powH = 26, uqH = 22, pad = 8;
            float need = 4 + nameH + rarH + powH + (rr == 3 ? uqH : 0) + pad;
            float ic = Mathf.Round(Mathf.Min(c.width * 0.62f, c.height - need)); bool showRar = true;
            if (ic < c.width * 0.42f) { showRar = false; ic = Mathf.Round(Mathf.Min(c.width * 0.62f, c.height - need + rarH)); }
            ic = Mathf.Max(24, ic);
            GUI.color = new Color(RarCol[rr].r, RarCol[rr].g, RarCol[rr].b, 0.16f * a); GUI.DrawTexture(new Rect(c.center.x - ic * 0.75f, c.y + 2 - ic * 0.15f, ic * 1.5f, ic * 1.3f), texDisc);
            GUI.color = new Color(1, 1, 1, a); GIconAt(new Rect(c.center.x - ic / 2, c.y + 4, ic, ic), it, a);
            float y = c.y + ic + 4;
            Lbl(new Rect(c.x - 6, y, c.width + 12, 24), GTileName(it, c.width + 10, HInk, true), skC); y += nameH;
            if (showRar) { Lbl(new Rect(c.x - 6, y, c.width + 12, 21), GFitPlain(GRar(rr), rh, GSmallSize, c.width + 10, skC, 8), skC); y += rarH; }
            string pw = "<size=12>" + Col(GDim, GPowLabel(it)) + "</size> <b>" + Col(rh, GPowNum(it)) + "</b>";   // 숫자만 있으면 위력인지 몰랐다 (판 드롭 카드 11-22)
            if (skC.CalcSize(new GUIContent("<size=10>" + pw + "</size>")).x > c.width + 10) pw = "<b>" + Col(rh, GPowNum(it)) + "</b>";   // 좁으면(영어 · 10회 작은 카드) 숫자만
            if (c.width >= 48) Lbl(new Rect(c.x - 6, y, c.width + 12, 30), Fit(pw, 22, c.width + 10, skC, 10), skC);   // 깔리며 커지는 중(아주 작은 카드)엔 글자 생략
            if (pl > 0) Lbl(new Rect(c.x, c.y - 4, c.width, 18), "<size=13><b>" + Col(HGold, "+" + pl) + "</b></size>", skR);
            if (rr == 3) Lbl(new Rect(c.x - 6, c.yMax - uqH, c.width + 12, uqH), GFitPlain(GUnique(it).t, HGold, GSmallSize, c.width + 10, skC, 8), skC);
        }
    }
}
