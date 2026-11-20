using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎒 보관함 가득 — 새 장비 대기 · 분해 · 포기 (11-21 SweepHudGear.cs 에서 나눔)
    public partial class SweepHud
    {
        // ───────────────────────── 보관함 가득 — 새 장비가 기다림 · 골라 분해하면 들어옴
        void GFull(Rect body, bool modal)
        {
            var ev = Event.current; int inbox = sim.S.gearInbox.Count;
            float lw = 596, rx = body.x + 612, rw = body.xMax - rx;
            var wb = new Rect(body.x, body.y, lw, 46); bool full = sim.GearStoredCount >= SweepSim.GearCapacity;
            SkRect(wb, full ? new Color(0.114f, 0.102f, 0.078f) : SkPanel, full ? new Color(0.48f, 0.35f, 0.14f) : SkLine, 1);
            Lbl(new Rect(wb.x + 16, wb.y, 300, wb.height), "<size=18><b>" + Col(full ? HAmber : HInk, full ? Loc.T("보관함 가득") : Loc.T("보관함")) + "</b></size>", skLM);
            Lbl(new Rect(wb.x, wb.y, wb.width - 16, wb.height), "<size=20><b>" + Col(full ? HAmber : HInk, sim.GearStoredCount + " / " + SweepSim.GearCapacity) + "</b></size>", new GUIStyle(skLM) { alignment = TextAnchor.MiddleRight });
            gList.Clear(); var all = sim.GearInventorySorted(); all.Sort((a, b) => { int n = a.rarity.CompareTo(b.rarity); return n != 0 ? n : sim.GearScore(a).CompareTo(sim.GearScore(b)); }); gList.AddRange(all);
            var gr = new Rect(body.x, wb.yMax + 10, lw, body.yMax - wb.yMax - 10); gGridR = gr;
            GGrid(gr, gList, 6, GCompactTile, modal, 7, (it, cr) =>
            {
                bool eqd = GEquipped(it), dim = it.locked || eqd, mark = gearMarks.Contains(it.id);
                GItemTile(cr, it, false, dim, eqd ? Loc.T("장착") : it.locked ? Loc.T("잠금") : null, mark, true);
            });
            // 오른쪽 — 기다리는 새 장비
            var nw = inbox > 0 ? sim.S.gearInbox[0] : null;
            Lbl(new Rect(rx, body.y, rw, 22), "<size=14>" + Col(HGold, inbox > 0 ? string.Format(Loc.T("새 장비 대기 {0}"), inbox) : Loc.T("대기 없음")) + "</size>", skL);
            if (nw != null) { float cw = 260, ch = 320; GCard(new Rect(rx + (rw - cw) / 2, body.y + 26, cw, ch), nw, null); }
            int n2 = 0; double m = 0; foreach (int id in gearMarks) { var it = sim.GearById(id); if (it != null) { n2++; m += sim.GearScrapValue(it); } }
            var b1 = new Rect(rx, body.yMax - 46, rw * 0.62f, 46);
            GBtn(b1, n2 > 0 ? string.Format(Loc.T("분해 {0}개"), n2) + " +" + KNum.ShortDec(m) : Loc.T("분해할 장비 선택"), n2 > 0 ? 2 : 0, modal, () =>
            {
                double got = sim.GearSalvage(new List<int>(gearMarks).ToArray());
                if (got <= 0) { GToast(Loc.T("분해 불가")); return; }
                gearMarks.Clear(); GFlyMoney(got, b1.center); OrbitSfx.Play("buy", 0.8f);
                while (sim.S.gearInbox.Count > 0 && sim.GearClaimInbox(sim.S.gearInbox[0].id)) { }
                gSeenMax = GMaxId(); GSave();
            });
            var b2 = new Rect(b1.xMax + 8, b1.y, rw - b1.width - 8, 46);
            GBtn(b2, Loc.T("새 장비 포기"), nw != null ? 2 : 0, modal, () => { if (sim.GearDiscardInbox(nw.id)) { gSeenMax = GMaxId(); OrbitSfx.Play("tick", 0.5f); GSave(); } }, 14);
        }
    }
}
