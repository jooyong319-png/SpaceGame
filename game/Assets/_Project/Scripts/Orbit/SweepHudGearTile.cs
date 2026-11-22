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
        /// <summary>한 페이지 보관함 칸 (40px 안팎) — 아이콘 · 1px 등급색 테 + 꺾쇠 · +N · ▲ · 새 점 · 자물쇠 · 이름 · 숫자는 마우스 이름표 (11-22)</summary>
        void GItemCell(Rect r, GearItem it, bool sel, bool dim, bool mark, bool plain = false, float a = 1)
        {
            var rc = RarCol[it.rarity]; bool hov = r.Contains(Mp) && !dim;
            SkFill(r, new Color(sel || hov ? 0.1f : 0.078f, sel || hov ? 0.14f : 0.11f, sel || hov ? 0.22f : 0.18f, a));
            GTileEdge(r, rc, it.rarity, (dim ? 0.35f : 1) * a, hov, false);
            float ic = Mathf.Floor(Mathf.Min(r.width, r.height) - 12);
            GUI.color = new Color(1, 1, 1, a); GIconAt(new Rect(r.center.x - ic / 2, r.center.y - ic / 2, ic, ic), it, a); GUI.color = Color.white;
            if (it.enhance > 0) Lbl(new Rect(r.x + 3, r.y - 1, 30, 18), "<size=10><b>" + Col(HGold, "+" + it.enhance) + "</b></size>", skL);
            if (it.locked) Padlock(new Vector2(r.xMax - 9, r.y + 3), 1, new Color(SkGold.r, SkGold.g, SkGold.b, a));
            if (!plain && sim.GearUpgradeOver(it) > 1e-4) Lbl(new Rect(r.x + 3, r.yMax - 17, 16, 18), "<size=10><b>" + Col(UpHex.TrimStart('#'), "▲") + "</b></size>", skL);
            if (!plain && it.isNew) { float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5); SkFill(new Rect(r.xMax - 8, r.yMax - 8, 4, 4), new Color(SkGold.r, SkGold.g, SkGold.b, a)); Frame(new Rect(r.xMax - 10, r.yMax - 10, 8, 8), new Color(SkGold.r, SkGold.g, SkGold.b, (0.15f + 0.6f * p) * a), 1); }   // 새 장비 점 — 1px 사각 테가 깜빡
            if (mark) { SkFill(r, new Color(1f, 0.42f, 0.37f, 0.16f)); Frame(r, BlRed, 1); Brackets(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), BlRed, Mathf.Min(GBracketLen(r) + 3, r.width * 0.4f), 1); }   // 분해 표시 — 빨간 1px + 꺾쇠 (글자 없이)
            if (dim) SkFill(r, new Color(0.02f, 0.03f, 0.05f, 0.45f * a));
            if (sel) GTileEdge(r, rc, it.rarity, a, true, true);
            GUI.color = Color.white;
        }
        /// <summary>끼는 칸 한 줄 — 왼쪽 세로 판에 주포 · 보조 셋 · 부품 다섯이 다 보임 (11-22 한 페이지) · 잠긴 칸은 열리는 행성</summary>
        void GSlotRow(Rect r, int slot)
        {
            gSlotR[slot] = r;
            var drag = gDragId != 0 ? sim.GearById(gDragId) : null; bool fits = drag != null && sim.GearFits(drag, slot);
            float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7);
            if (fits) { var fc = new Color(SkGold.r, SkGold.g, SkGold.b, 0.4f + 0.5f * p); var fo = new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6); Frame(fo, fc, 1); Brackets(fo, fc, 10, 1); }   // 끌어다 놓을 수 있는 칸 — 1px + 꺾쇠 깜빡
            if (!GSlotOpen(slot))
            {
                SkFill(r, new Color(0.05f, 0.07f, 0.11f)); SkDash(r, new Color(0.22f, 0.28f, 0.38f));
                Padlock(new Vector2(r.x + 12, r.center.y - 4), 1, new Color(0.45f, 0.5f, 0.6f));
                Lbl(new Rect(r.x + 30, r.y, r.width - 36, r.height), Fit(Col("9aa7ba", string.Format(Loc.T("{0}에서 열림"), SweepSim.ZoneName[GSlotZone(slot)])), 12, r.width - 38, skL, 9), skLM);
                return;
            }
            var it = sim.GearAt(slot);
            if (it == null)
            {
                SkFill(r, new Color(0.05f, 0.07f, 0.11f)); SkDash(r, fits ? SkGold : new Color(0.22f, 0.28f, 0.38f));
                string nm = slot >= 4 ? Col(GDim, Parts.SlotName[slot - 4]) + "  " : "";
                Lbl(new Rect(r.x + 12, r.y, r.width - 18, r.height), Fit(nm + Col(fits ? HGold : "6f7b8e", Loc.T("빈 칸")), 12, r.width - 20, skL, 9), skLM);
                return;
            }
            var rc = RarCol[it.rarity]; bool sel = gearSel == it.id && !gearMulti, hov = r.Contains(Mp), big = r.height >= 50;
            SkFill(r, sel || hov ? new Color(0.1f, 0.14f, 0.22f) : SkTile);
            GTileEdge(r, rc, it.rarity, 1, hov, sel);
            float ic = r.height - 10, ix = r.x + 6;
            SkFill(new Rect(ix - 2, r.center.y - ic / 2 - 2, ic + 4, ic + 4), new Color(rc.r, rc.g, rc.b, 0.08f));   // 아이콘 뒤 아주 옅은 사각 바탕
            GIconAt(new Rect(ix, r.center.y - ic / 2, ic, ic), it);
            float tx = ix + ic + 8, tw = r.xMax - tx - 6;
            string pl = it.enhance > 0 ? "<size=12><b>" + Col(HGold, "+" + it.enhance) + "</b></size>" : ""; float pw = pl.Length > 0 ? skL.CalcSize(new GUIContent(pl)).x + 4 : 0;   // +N 은 이름 뒤 (아이콘 위에 얹으면 이름과 붙어 보였다)
            string nt = GFitPlain(GName(it), "e6ecf5", big ? 14 : 13, tw - pw, skL, 10, true); float nw = skL.CalcSize(new GUIContent(nt)).x;
            Lbl(new Rect(tx, r.y + (big ? 6 : 2), nw + 2, 20), nt, skL);
            if (pw > 0) Lbl(new Rect(tx + nw + 3, r.y + (big ? 6 : 2), pw + 2, 20), pl, skL);
            Lbl(new Rect(tx, r.yMax - (big ? 25 : 20), tw, 20), Fit(Col(GDim, GPowLabel(it)) + " <b>" + Col(RarHex(it.rarity), GPowNum(it)) + "</b>", big ? 14 : 12, tw, skL, 8), skL);
            if (hov && gDragId == 0 && !ModalUp) { gTipIt = it; gTipR = r; }
        }
    }
}
