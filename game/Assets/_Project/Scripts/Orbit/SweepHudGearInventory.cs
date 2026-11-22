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
        /// <summary>보관함 한 페이지 (11-22 사장님 「인벤토리처럼 1페이지로」) — 왼쪽 낀 칸 아홉 · 가운데 보관함 칸 전부(최대 칸 수 그대로 · 스크롤 없음) · 오른쪽 카드</summary>
        void GInventory(Rect body, bool modal)
        {
            float sw = 176, cw = 292, gx = body.x + sw + 14, gw = body.width - sw - cw - 28, rx = body.xMax - cw;
            GListFor(-1);
            for (int i = 0; i < 9; i++) gSlotR[i] = default;
            // 낀 칸 — 주포 · 보조 셋 · 부품 다섯을 한 줄로
            float y = body.y;
            void Head(string t) { Lbl(new Rect(body.x + 2, y, sw, 18), "<size=12>" + Col(GDim, t) + "</size>", skL); y += 18; }
            Head(GTabName(0)); GSlotRow(new Rect(body.x, y, sw, 54), 0); y += 54 + 8;
            Head(Loc.T("보조 무기 칸") + " " + Col(HInk, sim.OwnedWeapons + "/" + sim.WeaponMax));
            for (int s = 1; s <= 3; s++) { GSlotRow(new Rect(body.x, y, sw, 40), s); y += 44; }
            y += 4; Head(Loc.T("부품"));
            for (int s = 4; s <= 8; s++) { GSlotRow(new Rect(body.x, y, sw, 40), s); y += 44; }
            SkFill(new Rect(gx - 8, body.y, 1, body.height), SkLine);
            // 보관함 머리
            y = body.y;
            string ct = "<size=15><b>" + Col(HInk, Loc.T("보관함")) + "</b></size>  <size=13>" + Col(GDim, sim.GearStoredCount + " / " + SweepSim.GearCapacity) + "</size>";
            float ctw = skL.CalcSize(new GUIContent(ct)).x;
            Lbl(new Rect(gx + 2, y, ctw + 8, 24), ct, skLM);
            float bx = gx + gw;
            bool Mini(string t, bool on)
            {
                float w = skC.CalcSize(new GUIContent("<size=13>" + t + "</size>")).x + 20; bx -= w; var b = new Rect(bx, y, w, 24); bx -= 8;
                bool hv = !modal && b.Contains(Mp);
                SkRect(b, on ? new Color(0.2f, 0.08f, 0.08f) : new Color(0, 0, 0, 0), on ? BlRed : hv ? SkGold : SkLine, 1);
                Lbl(b, "<size=13>" + Col(on ? HRed : hv ? HInk : GDim, t) + "</size>", skC);
                return !modal && Bt(b, GUIContent.none, GUIStyle.none);
            }
            gBulkIds.Clear();
            if (GearWorkshop)
            {   // 안 쓰는 것 한 번에 분해 — 같은 칸에 낀 것보다 약한 것 · 두 번 눌러야 (첫 누름은 「N개 분해 · 재료 +M」 확인 줄)
                var bulk = sim.GearBulkList(); bool armed = Time.unscaledTime - gBulkArmT < 3f && bulk.Count > 0; int bm = sim.GearBulkMat(bulk);
                string bt = armed ? string.Format(Loc.T("{0}개 분해 · 재료 +{1}"), bulk.Count, bm) : bulk.Count > 0 ? Loc.T("안 쓰는 것 한 번에 분해") : Loc.T("분해할 것 없음");
                if (armed) foreach (var bi in bulk) gBulkIds.Add(bi.id);   // 사라질 칸에 붉은 테
                if (Mini(bt, armed) && bulk.Count > 0)
                {
                    if (!armed) { gBulkArmT = Time.unscaledTime; OrbitSfx.Play("tick", 0.45f); }
                    else
                    {
                        int got = sim.GearSalvageBulk(); gBulkArmT = -9;
                        if (got > 0) { GFlyMat(got, new Vector2(bx, y + 12)); OrbitSfx.Play("buy", 0.8f); GSave(); } else GToast(Loc.T("분해 불가"));
                    }
                }
            }
            if (Mini(gearSort == 0 ? Loc.T("새것순") : Loc.T("등급순"), false)) { gearSort = 1 - gearSort; OrbitSfx.Play("tick", 0.45f); }
            y += 32;
            // 격자 — 최대 칸 수가 한 번에 (빈 칸도 그림)
            var gr = new Rect(gx, y, gw, body.yMax - y - 22);
            gr = gGridR = GGridFit(gr, gList, SweepSim.GearCapacity, 10, modal, (it, cr) =>
            {
                GItemCell(cr, it, it.id == gearSel, false); if (gBulkIds.Contains(it.id)) Frame(cr, BlRed, 1);
            });
            {   // 범례 한 줄 — 칸의 ▲ · 점 뜻 · 목록에 표시가 있을 때만 (격자 아래)
                bool anyUp = false, anyNew = false;
                foreach (var it in gList) { if (!anyUp && sim.GearUpgradeOver(it) > 1e-4) anyUp = true; if (!anyNew && it.isNew) anyNew = true; if (anyUp && anyNew) break; }
                string lg = "";
                void Add(string t) { lg += (lg.Length > 0 ? Col(GDim, "  ·  ") : "") + t; }
                if (anyUp) Add(Col(UpHex.TrimStart('#'), "▲") + " " + Col(HInk, Loc.T("더 셈")));
                if (anyNew) Add(Col(HGold, "●") + " " + Col(HInk, Loc.T("새 장비")));
                if (lg.Length > 0) Lbl(new Rect(gx + 2, gr.yMax + 4, gw, 18), Fit(lg, 12, gw - 4, skL, 9), skL);
            }
            if (gDragId != 0 && GEquipped(sim.GearById(gDragId)) && gr.Contains(Mp)) { var dc = new Color(SkGold.r, SkGold.g, SkGold.b, 0.6f); var dr = new Rect(gr.x - 2, gr.y - 2, gr.width + 4, gr.height + 4); Frame(dr, dc, 1); Brackets(dr, new Color(SkGold.r, SkGold.g, SkGold.b, 0.9f), 12, 1); }   // 빼서 놓는 자리 — 1px + 꺾쇠 (11-22)
            // 오른쪽 — 카드
            GDetail(new Rect(rx, body.y, cw, body.height), modal);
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
            bool cell = gTipR.height < 64, cut = cell || skC.CalcSize(new GUIContent("<size=10>" + name + "</size>")).x > gTipR.width - 6;   // 작은 칸(한 페이지 보관함)은 이름 · 숫자가 칸에 없어 늘 보임
            bool inv = gearMode == 0, up = inv && sim.GearUpgradeOver(it) > 1e-4, nw = inv && it.isNew;
            string hint = GSpecialHint(it), spLine = it.rarity >= 3 && SweepSim.GearHasSpecial(it.kind) ? Col(HGold, "✦ " + SweepSim.GearSpecialName(it.kind)) + " " + Col("f0dca0", SweepSim.GearSpecialText(it.kind)) : hint != null ? Col("8a96aa", hint) + " " + Col("6f7b8f", SweepSim.GearSpecialText(it.kind)) : null;   // 11-23 특수 한 줄
            if (!cut && !up && !nw && spLine == null) return;
            string t = "<size=13><b>" + Col(HInk, name) + "</b>" + (cell ? "   " + Col(RarHex(it.rarity), GRar(it.rarity)) + " " + Col(GDim, GPowLabel(it)) + " " + "<b>" + Col(RarHex(it.rarity), GPowNum(it)) + "</b>" + (it.enhance > 0 ? " " + Col(HGold, "+" + it.enhance) : "") : "") + (up ? "   " + Col(UpHex.TrimStart('#'), "▲ " + Loc.T("더 셈")) : "") + (nw ? "   " + Col(HGold, "● " + Loc.T("새 장비")) : "") + "</size>";
            string sp = spLine == null ? null : "<size=12>" + spLine + "</size>";
            float w = Mathf.Min(560, Mathf.Max(skL.CalcSize(new GUIContent(t)).x, sp == null ? 0 : skL.CalcSize(new GUIContent(sp)).x) + 20), h = sp == null ? 26 : 48;
            float x = Mathf.Clamp(gTipR.center.x - w / 2, ox + 4, ox + 956 - w), y = gTipR.y - h - 4; if (y < 52) y = gTipR.yMax + 4;
            var r = new Rect(x, y, w, h);
            SkFill(r, new Color(0.02f, 0.03f, 0.06f, 0.96f)); Frame(r, SkLine, 1);
            Lbl(new Rect(r.x + 10, r.y, w - 16, 26), t, skLM);
            if (sp != null) Lbl(new Rect(r.x + 10, r.y + 22, w - 16, 24), Fit(sp, 12, w - 20, skL, 9), skLM);
        }
        /// <summary>한 페이지 격자 — 칸 수(cap · 넘치면 목록 수)가 다 들어가게 칸 크기를 맞춤 · 스크롤 없음 · cols 0 = 가장 큰 칸이 되는 열 수 · 쓴 영역을 돌려줌</summary>
        Rect GGridFit(Rect gr, List<GearItem> list, int cap, int cols, bool modal, System.Action<GearItem, Rect> draw)
        {
            var ev = Event.current; const float gap = 4, maxS = 56;
            int n = Mathf.Max(1, list.Count, cap);
            float Side(int c) { int rw = Mathf.CeilToInt(n / (float)c); return Mathf.Floor(Mathf.Min((gr.width - gap * (c - 1)) / c, (gr.height - gap * (rw - 1)) / rw, maxS)); }
            if (cols <= 0) { cols = 6; for (int c = 7; c <= 20; c++) if (Side(c) > Side(cols)) cols = c; }
            int rows = Mathf.CeilToInt(n / (float)cols);
            float th = Side(cols), tw = Mathf.Min(Mathf.Floor((gr.width - gap * (cols - 1)) / cols), Mathf.Floor(th * 1.12f));
            var used = new Rect(gr.x, gr.y, cols * tw + gap * (cols - 1), rows * th + gap * (rows - 1));
            GearItem hovIt = null; Rect hovR = default;
            for (int i = 0; i < n; i++)
            {
                var cr = new Rect(used.x + (i % cols) * (tw + gap), used.y + (i / cols) * (th + gap), tw, th);
                if (i >= list.Count) { if (i < cap) { SkFill(cr, new Color(0.05f, 0.07f, 0.11f, 0.55f)); Frame(cr, new Color(0.16f, 0.21f, 0.3f, 0.7f), 1); } continue; }
                var it = list[i]; draw(it, cr);
                if (cr.Contains(Mp)) { hovIt = it; hovR = cr; }
                if (!modal && Et == EventType.MouseDown && ev.button == 0 && cr.Contains(Mp)) { gDownId = it.id; gDownPos = Mp; gDownSlot = false; ev.Use(); }
            }
            if (hovIt != null && !modal && gDragId == 0) { gTipIt = hovIt; gTipR = hovR; }
            return used;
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
