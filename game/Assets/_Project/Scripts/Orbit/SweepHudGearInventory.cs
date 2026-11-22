using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎒 보관함 격자 — 목록 · 격자 · 스크롤
    public partial class SweepHud
    {
        // ───────────────────────── 보관함
        void GListFor(int tab)
        {
            gList.Clear();
            var src = sim.GearInventorySorted();
            if (gearSort == 1) src.Sort((a, b) => { int n = b.rarity.CompareTo(a.rarity); if (n != 0) return n; n = sim.GearScore(b).CompareTo(sim.GearScore(a)); return n != 0 ? n : b.level.CompareTo(a.level); });
            foreach (var it in src) if ((tab < 0 || GInTab(it, tab)) && !GEquipped(it)) gList.Add(it);
        }
        void GInventory(Rect body, bool modal)
        {
            var ev = Event.current;
            float lw = 580, rx = body.x + 596, rw = body.xMax - rx;
            GListFor(gearTab);
            // 칸
            float y = body.y;
            int[] slots = gearTab == 0 ? new[] { 0 } : gearTab == 1 ? new[] { 1, 2, 3 } : new[] { gearTab + 2 };
            string sl = gearTab == 1 ? Loc.T("보조 무기 칸") + " " + Col(HInk, sim.OwnedWeapons + "/" + sim.WeaponMax) : GTabName(gearTab) + " " + Loc.T("칸");
            Lbl(new Rect(body.x + 2, y, lw, 20), "<size=14>" + Col(GDim, sl) + "</size>", skL); y += 22;
            for (int i = 0; i < 9; i++) gSlotR[i] = default;
            if (slots.Length == 1) { GSlotCell(new Rect(body.x, y, lw, 108), slots[0], true); y += 108; }
            else { float sw = (lw - 24) / 3; for (int i = 0; i < 3; i++) GSlotCell(new Rect(body.x + i * (sw + 12), y, sw, 88), slots[i], false); y += 88; }
            y += 12;
            // 보관함 머리
            string ct = "<size=15><b>" + Col(HInk, Loc.T("보관함")) + "</b></size>  <size=13>" + Col(GDim, sim.GearStoredCount + " / " + SweepSim.GearCapacity) + "</size>";
            Lbl(new Rect(body.x + 2, y, 260, 24), ct, skLM);
            if (sim.S.gearInbox.Count > 0 && GearWorkshop)
            {
                string it = Col(HAmber, string.Format(Loc.T("대기 {0}"), sim.S.gearInbox.Count) + " ▸"); float iw = skL.CalcSize(new GUIContent(it)).x + 16;
                var ib = new Rect(body.x + 4 + skL.CalcSize(new GUIContent(ct)).x + 12, y + 1, iw, 22); SkRect(ib, new Color(0.18f, 0.13f, 0.06f), SkAmber, 1); Lbl(ib, it, skC);
                if (!modal && Bt(ib, GUIContent.none, GUIStyle.none)) GSetMode(6);
            }
            float bx = body.x + lw;
            bool Mini(string t, bool on)
            {
                float w = skC.CalcSize(new GUIContent("<size=13>" + t + "</size>")).x + 20; bx -= w; var b = new Rect(bx, y, w, 24); bx -= 8;
                bool hv = !modal && b.Contains(Mp);
                SkRect(b, on ? new Color(0.2f, 0.08f, 0.08f) : new Color(0, 0, 0, 0), on ? BlRed : hv ? SkGold : SkLine, 1);
                Lbl(b, "<size=13>" + Col(on ? HRed : hv ? HInk : GDim, t) + "</size>", skC);
                return !modal && Bt(b, GUIContent.none, GUIStyle.none);
            }
            if (GearWorkshop && Mini(gearMulti ? Loc.T("선택 끝") : Loc.T("여러 개 분해"), gearMulti)) { gearMulti = !gearMulti; gearMarks.Clear(); OrbitSfx.Play("tick", 0.45f); }
            if (Mini(gearSort == 0 ? Loc.T("새것순") : Loc.T("등급순"), false)) { gearSort = 1 - gearSort; OrbitSfx.Play("tick", 0.45f); }
            if (!gearMulti)
            {   // 범례 한 줄 — 칸의 ▲ · 점 뜻 (정지 화면에서 안 보였다 · 검토 gear-10 3차 11-22) · 목록에 표시가 있을 때만 · 머리 빈 곳에 들어갈 때만
                bool anyUp = false, anyNew = false;
                foreach (var it in gList) { if (!anyUp && sim.GearUpgradeOver(it) > 1e-4) anyUp = true; if (!anyNew && it.isNew) anyNew = true; if (anyUp && anyNew) break; }
                if (anyUp || anyNew)
                {
                    string lg = "<size=12>" + (anyUp ? Col(UpHex.TrimStart('#'), "▲") + " " + Col(HInk, Loc.T("더 셈")) : "") + (anyUp && anyNew ? Col(GDim, "  ·  ") : "") + (anyNew ? Col(HGold, "●") + " " + Col(HInk, Loc.T("새 장비")) : "") + "</size>";
                    float lgw = skL.CalcSize(new GUIContent(lg)).x + 4, lgx = bx - lgw;
                    float headR = body.x + 4 + skL.CalcSize(new GUIContent(ct)).x + 12 + (sim.S.gearInbox.Count > 0 && GearWorkshop ? skL.CalcSize(new GUIContent(Col(HAmber, string.Format(Loc.T("대기 {0}"), sim.S.gearInbox.Count) + " ▸"))).x + 16 + 8 : 0);
                    if (lgx >= headR) Lbl(new Rect(lgx, y, lgw, 24), lg, skLM);
                }
            }
            y += 32;
            // 격자
            var gr = new Rect(body.x, y, lw, body.yMax - y); gGridR = gr;
            GGrid(gr, gList, 5, GListTile, modal, gearTab, (it, cr) =>
            {
                bool sel = !gearMulti && it.id == gearSel, dim = gearMulti && it.locked, mark = gearMulti && gearMarks.Contains(it.id);
                GItemTile(cr, it, sel, dim, it.locked ? Loc.T("잠금") : null, mark);
            });
            if (gDragId != 0 && GEquipped(sim.GearById(gDragId)) && gr.Contains(Mp)) { var dc = new Color(SkGold.r, SkGold.g, SkGold.b, 0.6f); var dr = new Rect(gr.x - 2, gr.y - 2, gr.width + 4, gr.height + 4); Frame(dr, dc, 1); Brackets(dr, new Color(SkGold.r, SkGold.g, SkGold.b, 0.9f), 12, 1); }   // 빼서 놓는 자리 — 1px + 꺾쇠 (11-22)
            // 오른쪽 — 카드
            GDetail(new Rect(rx, body.y, rw, body.height), modal);
        }
        // ───────────────────────── 마우스 올린 칸 이름표 · 잘린 이름 전체 · ▲(낀 것보다 셈) · 점(새 장비) 뜻 (11-22 검토: 아이콘 뜻 · 「High-Output…」 잘림)
        GearItem gTipIt; Rect gTipR; int gTipId; float gTipT0;
        void GTipDraw()
        {
            if (Event.current.type != EventType.Repaint) return;
            var it = gTipIt; if (it == null) { gTipId = 0; return; }
            float now = Time.unscaledTime; if (it.id != gTipId) { gTipId = it.id; gTipT0 = now; }
            if (now - gTipT0 < 0.35f) return;
            string name = GName(it);
            bool cut = skC.CalcSize(new GUIContent("<size=10>" + name + "</size>")).x > gTipR.width - 6;
            bool inv = gearMode == 0 && !gearMulti, up = inv && sim.GearUpgradeOver(it) > 1e-4, nw = inv && it.isNew;
            if (!cut && !up && !nw) return;
            string t = "<size=13><b>" + Col(HInk, name) + "</b>" + (up ? "   " + Col(UpHex.TrimStart('#'), "▲ " + Loc.T("더 셈")) : "") + (nw ? "   " + Col(HGold, "● " + Loc.T("새 장비")) : "") + "</size>";
            float w = skL.CalcSize(new GUIContent(t)).x + 20, h = 26;
            float x = Mathf.Clamp(gTipR.center.x - w / 2, ox + 4, ox + 956 - w), y = gTipR.y - h - 4; if (y < 52) y = gTipR.yMax + 4;
            var r = new Rect(x, y, w, h);
            SkFill(r, new Color(0.02f, 0.03f, 0.06f, 0.96f)); Frame(r, SkLine, 1);
            Lbl(new Rect(r.x + 10, r.y, w - 16, h), t, skLM);
        }
        /// <summary>격자 공용 — 스크롤 · 칸 누르기(GTileClick) · 끌기 시작. draw 로 칸을 그린다</summary>
        void GGrid(Rect gr, List<GearItem> list, int cols, float th, bool modal, int scrollKey, System.Action<GearItem, Rect> draw, int capShow = 0)
        {
            var ev = Event.current; float gap = GGridGap, sbw = 6;
            float tw = Mathf.Floor((gr.width - sbw - 4 - gap * (cols - 1)) / cols);
            int n = Mathf.Max(list.Count, capShow);
            float pitch = th + gap;
            int visibleRows = Mathf.Max(1, Mathf.FloorToInt((gr.height + gap) / pitch));
            gr.height = Mathf.Min(gr.height, visibleRows * pitch - gap);
            int totalRows = Mathf.Max(1, Mathf.CeilToInt(n / (float)cols));
            float contentH = totalRows * pitch - gap;
            int maxRow = Mathf.Max(0, totalRows - visibleRows);
            if (!modal && Et == EventType.ScrollWheel && gr.Contains(Mp)) { gearScroll[scrollKey] += Mathf.Sign(ev.delta.y) * pitch; ev.Use(); }
            gearScroll[scrollKey] = Mathf.Clamp(Mathf.Round(gearScroll[scrollKey] / pitch), 0, maxRow) * pitch;
            float sy = gearScroll[scrollKey];
            GearItem hovIt = null; Rect hovR = default;
            GUI.BeginGroup(gr);
            for (int i = 0; i < n; i++)
            {
                var cr = new Rect((i % cols) * (tw + gap), (i / cols) * (th + gap) - sy, tw, th);
                if (cr.yMax < 0 || cr.y > gr.height) continue;
                if (i >= list.Count) { SkFill(cr, new Color(0.05f, 0.07f, 0.11f, 0.5f)); SkDash(cr, new Color(0.16f, 0.21f, 0.3f)); continue; }
                var it = list[i]; draw(it, cr);
                if (cr.Contains(Mp) && Mp.y >= 0 && Mp.y <= gr.height) { hovIt = it; hovR = new Rect(cr.x + gr.x, cr.y + gr.y, cr.width, cr.height); }
                if (!modal && Et == EventType.MouseDown && ev.button == 0 && cr.Contains(Mp) && Mp.y >= 0 && Mp.y <= gr.height)
                { gDownId = it.id; gDownPos = Mp + gr.position; gDownSlot = false; ev.Use(); }
            }
            GUI.EndGroup();
            if (hovIt != null && !modal && gDragId == 0) { gTipIt = hovIt; gTipR = hovR; }
            if (list.Count == 0 && capShow == 0) { var er = new Rect(gr.x, gr.y, gr.width - sbw - 4, 92); SkDash(er, new Color(0.2f, 0.26f, 0.36f)); Lbl(er, Col(GDim, Loc.T("비어 있음")), skC); }
            if (contentH > gr.height)
            {
                var tr = new Rect(gr.xMax - sbw, gr.y, 4, gr.height - 18); SkFill(tr, new Color(0.12f, 0.17f, 0.24f));
                float h = Mathf.Max(30, tr.height * visibleRows / totalRows), ty = tr.y + (tr.height - h) * (sy / Mathf.Max(1, maxRow * pitch));
                SkFill(new Rect(tr.x, ty, 4, h), new Color(0.3f, 0.38f, 0.5f));
                if (sy < maxRow * pitch) Lbl(new Rect(gr.xMax - 14, gr.yMax - 20, 14, 20), "<size=11>" + Col(GDim, "▼") + "</size>", skC);
            }
        }
    }
}
