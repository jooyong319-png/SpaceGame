using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎒 오른쪽 카드 (낀 것과 비교) · 단추
    public partial class SweepHud
    {
        void GDetail(Rect r, bool modal)
        {
            var ev = Event.current;
            if (gearMulti)
            {
                int n = 0; double m = 0; foreach (int id in gearMarks) { var it = sim.GearById(id); if (it != null) { n++; m += sim.GearScrapValue(it); } }
                var sb = new Rect(r.x, r.y + 168, r.width, 140); SkRect(sb, SkPanel, SkLine, 1);
                Lbl(new Rect(sb.x, sb.y + 22, sb.width, 22), Col(GDim, string.Format(Loc.T("선택 {0}개"), n)), skC);
                Lbl(new Rect(sb.x, sb.y + 52, sb.width, 56), "<size=44><b>" + Col(HGold, "+" + KNum.ShortDec(m)) + "</b></size>", skC);
                var b = new Rect(r.x, sb.yMax + 14, r.width, 46); bool ok = n > 0;
                GBtn(b, ok ? string.Format(Loc.T("분해 {0}개"), n) + "  +" + KNum.ShortDec(m) : Loc.T("분해할 장비 선택"), ok ? 2 : 0, modal, () =>
                {
                    var ids = new List<int>(gearMarks); double got = sim.GearSalvage(ids.ToArray());
                    if (got > 0) { GFlyMoney(got, b.center); OrbitSfx.Play("buy", 0.8f); gearMarks.Clear(); gearMulti = false; GSave(); } else GToast(Loc.T("분해 불가"));
                });
                Lbl(new Rect(r.x, b.yMax + 8, r.width, 24), "<size=12>" + Col(GDim, Loc.T("낀 장비 · 잠금 장비 제외")) + "</size>", skC);
                return;
            }
            var cur = sim.GearById(gearSel);
            if (cur == null || !GInTab(cur, gearTab)) { cur = gList.Count > 0 ? gList[0] : null; if (cur == null) foreach (int s in gearTab == 0 ? new[] { 0 } : gearTab == 1 ? new[] { 1, 2, 3 } : new[] { gearTab + 2 }) if (sim.GearAt(s) != null) { cur = sim.GearAt(s); break; } gearSel = cur?.id ?? 0; }
            if (cur == null) { var er = new Rect(r.x, r.y + 22, r.width, 120); SkDash(er, new Color(0.2f, 0.26f, 0.36f)); Lbl(er, Col(GDim, Loc.T("장비 없음")), skC); return; }
            bool eq = GEquipped(cur); var cmp = GCounter(cur);
            string cap = eq ? Col(HGold, Loc.T("장착 중")) : cmp != null ? Col(GDim, Loc.T("비교")) + " " + Col(HInk, GName(cmp)) + " " + Col(RarHex(cmp.rarity), GPowNum(cmp)) : Col(GDim, Loc.T("빈 칸에 끼움"));
            Lbl(new Rect(r.x, r.y, r.width, 20), Fit(cap, 14, r.width, skL, 10), skL);
            float cw = 306, ch = 382; var cr = new Rect(r.x + (r.width - cw) / 2, r.y + 24, cw, ch);
            if (gEquipSlot >= 0 && Time.unscaledTime - gEquipFlash < 0.5f && sim.GearAt(gEquipSlot) == cur) { float k = (Time.unscaledTime - gEquipFlash) / 0.5f; Frame(new Rect(cr.x - 4, cr.y - 4, cr.width + 8, cr.height + 8), new Color(1, 1, 1, 1 - k), 3); }
            GCard(cr, cur, cmp);
            if (!eq && cmp != null && cmp.enhance - 2 > cur.enhance)
            {
                var tb = new Rect(r.x, r.yMax - 88, r.width, 34);
                int after = System.Math.Max(cur.enhance, System.Math.Max(0, cmp.enhance - 2));
                GBtn(tb, string.Format(Loc.T("강화 옮기기 · 장착 +{0} → 이 장비 +{1}"), cmp.enhance, after), gearCarry ? 4 : 1, modal, () => { gearCarry = !gearCarry; OrbitSfx.Play("tick", 0.45f); }, 14);   // 어느 장비가 +3 이 되는지 안 읽혔다 (11-22) · 끼면 지금 낀 것의 강화가 고른 장비로
            }
            float by = r.yMax - 46, gx = 8;
            if (eq)
            {
                int s = System.Array.IndexOf(sim.S.gearEquipped, cur.id); float w1 = (r.width - gx) / 2;
                GBtn(new Rect(r.x, by, w1, 46), Loc.T("빼기"), s > 0 ? 1 : 0, modal, () => { if (sim.GearUnequip(s)) { OrbitSfx.Play("tick", 0.6f); GSave(); } else if (sim.GearStoredCount >= SweepSim.GearCapacity) GToast(Loc.T("보관함 가득")); });
                GBtn(new Rect(r.x + w1 + gx, by, w1, 46), Loc.T("강화") + " ▸", GearWorkshop ? 1 : 0, modal, () => GSetMode(1));
            }
            else
            {
                float lk = 64, w1 = (r.width - lk - gx * 2) * 0.5f;
                int ts = GTargetSlot(cur); bool canEq = ts >= 0 && GSlotOpen(ts);
                GBtn(new Rect(r.x, by, w1, 46), cmp != null ? Loc.T("교체 장착") : Loc.T("끼기"), canEq ? 3 : 0, modal, () => GEquipTo(cur, ts));
                var sr = new Rect(r.x + w1 + gx, by, w1, 46); bool sv = GearWorkshop && !cur.locked;
                GBtn(sr, Loc.T("분해") + " +" + KNum.ShortDec(sim.GearScrapValue(cur)), sv ? 2 : 0, modal, () =>
                {
                    double got = sim.GearSalvage(cur.id); if (got > 0) { GFlyMoney(got, sr.center); OrbitSfx.Play("buy", 0.8f); gearSel = 0; GSave(); } else GToast(Loc.T("분해 불가"));
                });
                var lr = new Rect(r.xMax - lk, by, lk, 46);
                GBtn(lr, cur.locked ? Loc.T("잠금") : Loc.T("잠금"), cur.locked ? 4 : 1, modal, () => { sim.GearLock(cur.id, !cur.locked); OrbitSfx.Play("tick", 0.5f); GSave(); });
                if (cur.locked) Padlock(new Vector2(lr.x + 6, lr.y + 5), 1.1f, SkGold);
            }
        }
        /// <summary>단추 — kind 0 꺼짐 · 1 보통 · 2 빨강(분해) · 3 호박(주 단추) · 4 금테(켜짐)</summary>
        void GBtn(Rect b, string t, int kind, bool modal, System.Action go, int size = 16)
        {
            bool hv = !modal && kind > 0 && b.Contains(Mp);
            Color bg = kind == 3 ? (hv ? new Color(1f, 0.8f, 0.45f) : SkAmber) : kind == 2 && hv ? new Color(0.22f, 0.08f, 0.08f) : kind == 0 ? new Color(0, 0, 0, 0) : hv ? SkTile : new Color(0, 0, 0, 0);
            Color edge = kind == 3 ? SkAmber : kind == 2 ? BlRed : kind == 4 ? SkGold : kind == 0 ? SkLine : hv ? SkGold : SkCanEdge;
            SkRect(b, bg, edge, kind == 0 ? 1 : 2);
            string hx = kind == 3 ? HDark : kind == 2 ? HRed : kind == 4 ? HGold : kind == 0 ? GDim : HInk;
            Lbl(b, Fit("<b>" + Col(hx, t) + "</b>", size, b.width - 12, skC, 10), skC);
            if (!modal && Bt(b, GUIContent.none, GUIStyle.none)) { if (kind > 0) go(); else OrbitSfx.Play("clank", 0.3f, 0.05f, 0f); }
        }
    }
}
