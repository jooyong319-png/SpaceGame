using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎒 끌어다 놓기 · 누르기 — 끼기 · 빼기
    public partial class SweepHud
    {
        /// <summary>끌기 · 놓기 · 누르기 — 칸 위에 놓으면 끼기 · 보관함에 놓으면 빼기 · 안 끌었으면 누르기</summary>
        void GDragDraw(Event ev)
        {
            if (Et == EventType.MouseDown && ev.button == 0 && gearMode == 0 && !ModalUp && gDownId == 0)
                for (int s = 0; s < 9; s++) if (gSlotR[s].width > 0 && gSlotR[s].Contains(Mp) && sim.GearAt(s) != null) { gDownId = sim.GearAt(s).id; gDownPos = Mp; gDownSlot = true; ev.Use(); break; }
            if (gDownId != 0 && Et == EventType.MouseDrag && gDragId == 0 && (Mp - gDownPos).sqrMagnitude > 36 && gearMode == 0)
                gDragId = gDownId;
            if (gDownId != 0 && EtRaw == EventType.MouseUp)
            {
                var it = sim.GearById(gDownId); int dragged = gDragId; gDownId = gDragId = 0;
                if (it != null)
                {
                    if (dragged != 0) GDrop(it, Mp);
                    else GTileClick(it, gDownSlot);
                }
                if (ev.type != EventType.Used) ev.Use();
            }
            if (gDragId != 0)
            {
                var it = sim.GearById(gDragId); if (it == null) { gDragId = 0; return; }
                GItemCell(new Rect(Mp.x - 22, Mp.y - 22, 44, 44), it, false, false, true, 0.85f);   // 한 페이지 보관함 칸 크기 그대로
            }
        }
        void GDrop(GearItem it, Vector2 mp)
        {
            for (int s = 0; s < 9; s++)
                if (gSlotR[s].width > 0 && gSlotR[s].Contains(mp))
                {
                    if (sim.GearFits(it, s) && sim.GearAt(s) != it) { GEquipTo(it, s); return; }
                    if (sim.GearAt(s) != it) GToast(GSlotOpen(s) ? Loc.T("맞지 않는 칸") : string.Format(Loc.T("{0}에서 열림"), SweepSim.ZoneName[GSlotZone(s)]));
                    return;
                }
            if (gGridR.Contains(mp) && GEquipped(it))
            {
                int s = System.Array.IndexOf(sim.S.gearEquipped, it.id);
                if (s == 0) GToast(Loc.T("주포는 늘 하나"));
                else if (sim.GearUnequip(s)) { gearSel = it.id; OrbitSfx.Play("tick", 0.6f); GSave(); }
                else if (sim.GearStoredCount >= SweepSim.GearCapacity) GToast(Loc.T("보관함 가득"));
            }
        }
        void GEquipTo(GearItem it, int s)
        {
            if (s < 0 || !sim.GearEquip(it.id, s, gearCarry)) { GToast(Loc.T("맞지 않는 칸")); return; }
            gearSel = it.id; gearCarry = true; OrbitSfx.Play("buy", 0.7f, 0.01f, 0.1f); gEquipFlash = Time.unscaledTime; gEquipSlot = s; GSave();
        }
        float gEquipFlash = -9; int gEquipSlot = -1;
        void GTileClick(GearItem it, bool fromSlot)
        {
            if (gearMode == 0)
            {
                if (gearSel != it.id) gearCarry = true; gearSel = it.id; if (it.isNew) sim.GearSeen(it.id); OrbitSfx.Play("tick", 0.35f); return;
            }
            if (gearMode == 1) { gearSel = it.id; gfxKind = null; if (it.isNew) sim.GearSeen(it.id); OrbitSfx.Play("tick", 0.35f); }
        }
    }
}
