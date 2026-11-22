using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎒 보관함 칸 · 끼는 칸 그리기
    public partial class SweepHud
    {
        /// <summary>칸 테 — 카드(GCardFrame)와 같은 말: 1px 등급색 선 + 모서리 꺾쇠 (칸 크기에 맞게 짧게) · 영웅 점 2 · 전설 점 3
        ///    마우스 = 1px 선 밝게 · 선택 = 꺾쇠가 바깥으로 길고 밝게 (11-22 사장님 「카드와 맞춰라」)</summary>
        void GTileEdge(Rect r, Color rc, int rar, float a, bool hov, bool sel)
        {
            float len = Mathf.Min(GBracketLen(r), r.width * 0.3f);
            Color ln = hov || sel ? new Color(Mathf.Lerp(rc.r, 1, 0.35f), Mathf.Lerp(rc.g, 1, 0.35f), Mathf.Lerp(rc.b, 1, 0.35f), a) : new Color(rc.r, rc.g, rc.b, (rar == 3 ? 0.8f : 0.62f) * a);
            Frame(r, ln, 1);
            Brackets(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(rc.r, rc.g, rc.b, a), len, 1);
            GCornerDots(r, rar, len, new Color(rc.r, rc.g, rc.b, a));
            if (sel) Brackets(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(1, 1, 1, a), Mathf.Min(len + 6, r.width * 0.4f), 1);
            GUI.color = Color.white;
        }
        // ───────────────────────── 보관함 칸 하나
        void GItemTile(Rect r, GearItem it, bool sel, bool dim, string tag, bool mark, bool plain = false, float a = 1)
        {
            var rc = RarCol[it.rarity]; bool hov = r.Contains(Mp) && !dim;
            SkFill(r, new Color(sel || hov ? 0.1f : 0.078f, sel || hov ? 0.14f : 0.11f, sel || hov ? 0.22f : 0.18f, a));
            GTileEdge(r, rc, it.rarity, (dim ? 0.35f : 1) * a, hov, false);   // 1.5~3px 테 · 전설 이중선 → 1px + 꺾쇠 (11-22)
            float ic = Mathf.Min(36, r.width * 0.42f, r.height * 0.36f);
            GUI.color = new Color(1, 1, 1, a); GIconAt(new Rect(r.center.x - ic / 2, r.y + Mathf.Max(5, r.height * 0.08f), ic, ic), it, a);
            float ny = r.y + Mathf.Max(5, r.height * 0.08f) + ic + 1; bool nm = r.height >= 78;
            Lbl(new Rect(r.x + 2, ny, r.width - 4, 24), GFitPlain(GPowNum(it), RarHex(it.rarity), r.height >= 70 ? GBodySize : GSmallSize, r.width - 6, skC, 8, true), skC);
            if (nm) Lbl(new Rect(r.x + 2, ny + 22, r.width - 4, r.height >= 108 ? 37 : 21), r.height >= 108 ? GTileNameTwo(it, r.width - 6) : GTileName(it, r.width - 6), skC);
            bool tiny = r.height < 64;
            if (it.enhance > 0 && !tiny) Lbl(new Rect(r.x + 4, r.y + 2, 40, 16), "<size=11><b>" + Col(HGold, "+" + it.enhance) + "</b></size>", skL);
            if (!string.IsNullOrEmpty(tag) && !tiny && !mark) Lbl(new Rect(r.x, r.y + 2, r.width - 4, 21), Fit(Col(tag == Loc.T("장착") ? HGold : GDim, tag), 10, r.width * 0.6f, skR, 8), skR);
            if (!plain && sim.GearUpgradeOver(it) > 1e-4) Lbl(new Rect(r.x + 4, r.yMax - 21, 20, 21), "<size=12><b>" + Col(UpHex.TrimStart('#'), "▲") + "</b></size>", skL);
            if (!plain && it.isNew) { float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5); SkFill(new Rect(r.xMax - 13, r.yMax - 13, 6, 6), new Color(SkGold.r, SkGold.g, SkGold.b, a)); Frame(new Rect(r.xMax - 16, r.yMax - 16, 12, 12), new Color(SkGold.r, SkGold.g, SkGold.b, (0.15f + 0.6f * p) * a), 1); }   // 새 장비 점 — 1px 사각 테가 깜빡 (원형 빛 대신)
            if (mark)
            {
                SkFill(r, new Color(1f, 0.42f, 0.37f, 0.12f)); Frame(r, BlRed, 1); Brackets(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), BlRed, Mathf.Min(GBracketLen(r) + 4, r.width * 0.4f), 1);
                string mt = "<size=10><b>" + Col("1a0806", Loc.T("분해")) + "</b></size>"; float mw = skC.CalcSize(new GUIContent(mt)).x + 8;
                var m = new Rect(r.xMax - mw - 2, r.y + 2, mw, 15); SkFill(m, BlRed); Lbl(m, mt, skC);
            }
            if (dim) SkFill(r, new Color(0.02f, 0.03f, 0.05f, 0.45f * a));   // 꺼진 칸도 이름 · 숫자는 읽히게 (11-22 0.62 → 0.45)
            if (sel) GTileEdge(r, rc, it.rarity, a, true, true);   // 선택 — 꺾쇠가 바깥으로 길고 밝게 (흐림 위에 다시)
            GUI.color = Color.white;
        }
        /// <summary>끼는 칸 — 주포 · 부품은 크게 하나 · 보조는 셋 (잠긴 칸은 열리는 행성만)</summary>
        void GSlotCell(Rect r, int slot, bool big)
        {
            gSlotR[slot] = r;
            var drag = gDragId != 0 ? sim.GearById(gDragId) : null; bool fits = drag != null && sim.GearFits(drag, slot);
            if (!GSlotOpen(slot))
            {
                SkFill(r, new Color(0.05f, 0.07f, 0.11f)); SkDash(r, new Color(0.22f, 0.28f, 0.38f));
                string zt = Fit(Col("9aa7ba", string.Format(Loc.T("{0}에서 열림"), SweepSim.ZoneName[GSlotZone(slot)])), 13, r.width - 34, skL, 9); float zw = skL.CalcSize(new GUIContent(zt)).x;   // 행성 이름만이라 칸 수 「2/2」 와 헷갈렸다 → 열리는 조건 (11-22)
                float x0 = r.center.x - (zw + 18) / 2; Padlock(new Vector2(x0, r.center.y - 6), 1.4f, new Color(0.45f, 0.5f, 0.6f));
                Lbl(new Rect(x0 + 18, r.y, zw + 4, r.height), zt, skLM);
                return;
            }
            var it = sim.GearAt(slot); float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7);
            if (it == null)
            {
                SkFill(r, new Color(0.05f, 0.07f, 0.11f)); SkDash(r, fits ? SkGold : new Color(0.22f, 0.28f, 0.38f));
                Lbl(r, Col(fits ? HGold : GDim, Loc.T("빈 칸")), skC);
                if (fits) { var fc = new Color(SkGold.r, SkGold.g, SkGold.b, 0.4f + 0.5f * p); var fo = new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6); Frame(fo, fc, 1); Brackets(fo, fc, 12, 1); }   // 끌어다 놓을 수 있는 칸 — 1px + 꺾쇠 깜빡
                return;
            }
            var rc = RarCol[it.rarity]; bool sel = gearSel == it.id && !gearMulti;
            SkFill(r, sel ? new Color(0.1f, 0.14f, 0.22f) : SkTile);
            GUI.color = new Color(rc.r, rc.g, rc.b, 0.07f); GUI.DrawTexture(new Rect(r.x, r.y, r.width, r.height * 0.45f), white); GUI.color = Color.white;
            bool shov = r.Contains(Mp);
            GTileEdge(r, rc, it.rarity, 1, shov, sel);   // 2~3px 테 → 카드와 같은 1px + 꺾쇠 · 선택은 바깥 흰 꺾쇠 (11-22)
            if (fits) { var fc = new Color(SkGold.r, SkGold.g, SkGold.b, 0.4f + 0.5f * p); var fo = new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8); Frame(fo, fc, 1); Brackets(fo, fc, 12, 1); }   // 끌어다 놓을 수 있는 칸
            float ic = big ? Mathf.Min(76, r.height - 24) : Mathf.Min(50, r.height - 22), ix = r.x + (big ? 26 : 12);
            SkFill(new Rect(ix - 4, r.center.y - ic / 2 - 4, ic + 8, ic + 8), new Color(rc.r, rc.g, rc.b, 0.07f));   // 아이콘 뒤 아주 옅은 사각 바탕 (원형 빛 대신)
            GIconAt(new Rect(ix, r.center.y - ic / 2, ic, ic), it);
            float tx = ix + ic + (big ? 22 : 10), tw = r.xMax - tx - 8;
            if (big)
            {
                Lbl(new Rect(tx, r.y + 12, tw, 31), Fit("<b>" + Col(HInk, GName(it)) + "</b>", 20, tw, skL, 12), skL);
                Lbl(new Rect(tx, r.y + 40, tw, 46), "<size=13>" + Col(GDim, GPowLabel(it)) + "</size> <size=34><b>" + Col(RarHex(it.rarity), GPowNum(it)) + "</b></size>", skL);
                Lbl(new Rect(tx, r.yMax - 28, tw, 20), Fit(Col(RarHex(it.rarity), GRar(it.rarity)) + (it.lines.Count > 0 ? Col(GDim, "  ·  " + SweepSim.GearLineText(it.kind, it.lines[0]) + (it.lines.Count > 1 ? "  " + string.Format(Loc.T("외 {0}"), it.lines.Count - 1) : "")) : ""), 13, tw, skL, 9), skL);
            }
            else
            {
                Lbl(new Rect(tx, r.y + 6, tw, 25), Fit("<b>" + Col(HInk, GName(it)) + "</b>", 15, tw, skL, 9), skL);
                Lbl(new Rect(tx, r.y + 28, tw, 36), Fit("<b>" + Col(RarHex(it.rarity), GPowNum(it)) + "</b>", 24, tw, skL, 12), skL);
                Lbl(new Rect(tx, r.yMax - 22, tw, 18), Fit(Col(RarHex(it.rarity), GRar(it.rarity)), 12, tw, skL, 8), skL);
            }
            if (it.enhance > 0) Lbl(new Rect(r.x + 6, r.y + 3, 40, 23), "<size=13><b>" + Col(HGold, "+" + it.enhance) + "</b></size>", skL);
            Lbl(new Rect(r.x, r.y + 4, r.width - 8, 16), "<size=11>" + Col(HGold, Loc.T("장착")) + "</size>", skR);
        }
    }
}
