using UnityEngine;
using SalvageRun.Orbit.Sim;
using Card = SalvageRun.Orbit.Sim.SweepSim.SkillCard;

namespace SalvageRun.Orbit
{
    // 🃏 스킬 창 키보드 — Tab 구역 · Q E · 1~3 탭 · 방향키 트리 안 가까운 칸 · Enter (장비 탭은 탭 바꾸기만)
    public partial class SweepHud
    {
        // ───────────────────────── 키보드 — Tab 구역(탭 → 트리 → 출동) · Q E · 1~3 탭 · 방향키 · Enter
        void SkKeys(Event ev)
        {
            if (ev.type != EventType.KeyDown) return;
            var k = ev.keyCode; bool used = true;
            int tabs = SweepSim.CardTabs;
            if (gearOpen && k != KeyCode.Q && k != KeyCode.E && !(k >= KeyCode.Alpha1 && k < KeyCode.Alpha1 + tabs)) return;   // 장비 탭 — 그 밖의 키는 장비 화면 몫
            if (k == KeyCode.Tab) { skFocus = (skFocus + (ev.shift ? 2 : 1)) % 3; skKeyMode = true; if (skFocus == 1 && skSel == null) skSel = SkFirstChip(); OrbitSfx.Play("tick", 0.3f); }
            else if (k == KeyCode.Q) { SkSetTab((skTab + tabs - 1) % tabs); skKeyMode = true; OrbitSfx.Play("tick", 0.4f); }
            else if (k == KeyCode.E) { SkSetTab((skTab + 1) % tabs); skKeyMode = true; OrbitSfx.Play("tick", 0.4f); }
            else if (k >= KeyCode.Alpha1 && k < KeyCode.Alpha1 + tabs) { SkSetTab(k - KeyCode.Alpha1); OrbitSfx.Play("tick", 0.4f); }
            else if (k == KeyCode.LeftArrow || k == KeyCode.RightArrow || k == KeyCode.UpArrow || k == KeyCode.DownArrow)
            {
                skKeyMode = true;
                int dx = k == KeyCode.LeftArrow ? -1 : k == KeyCode.RightArrow ? 1 : 0, dy = k == KeyCode.UpArrow ? -1 : k == KeyCode.DownArrow ? 1 : 0;
                if (skFocus == 0) { if (dx != 0) SkSetTab((skTab + tabs + dx) % tabs); else if (dy > 0) { skFocus = 1; if (skSel == null) skSel = SkFirstChip(); } }
                else if (skFocus == 2) { if (dx < 0 || dy < 0) skFocus = 1; }
                else
                {
                    skFocus = 1; int at = skCardRects.FindIndex(t => t.c == skSel);
                    if (at < 0) { skSel = SkFirstChip(); if (skSel == null && dy < 0) skFocus = 0; }
                    else
                    {   // 그 쪽으로 가장 가까운 칸 — 옆은 같은 줄 높이를 · 위아래는 같은 열을 먼저
                        var cur = skCardRects[at].r.center; int to = at; float best = float.MaxValue;
                        for (int i = 0; i < skCardRects.Count; i++)
                        {
                            if (i == at) continue;
                            var o = skCardRects[i].r.center; float ax = (o.x - cur.x) * dx, ay = (o.y - cur.y) * dy;
                            float d = dx != 0 ? (ax > 4 ? ax + Mathf.Abs(o.y - cur.y) * 2 : -1) : (ay > 4 ? ay + Mathf.Abs(o.x - cur.x) * 3 : -1);
                            if (d >= 0 && d < best) { best = d; to = i; }
                        }
                        if (to == at && dy < 0) skFocus = 0;
                        else if (to == at && dy > 0) skFocus = 2;
                        if (to != at) { skSel = skCardRects[to].c; skChild = -1; OrbitSfx.Play("tick", 0.3f); }
                    }
                }
            }
            else if (k == KeyCode.Return || k == KeyCode.KeypadEnter)
            {
                skKeyMode = true;
                if (skFocus == 0) { skFocus = 1; if (skSel == null) skSel = SkFirstChip(); }
                else if (skFocus == 2) Go();
                else if (skSel != null) SkTryBuy(skSel, SkBuyNode(skSel), true);
                else skSel = SkFirstChip();
            }
            else used = false;
            if (used) ev.Use();
        }
        /// <summary>처음 고를 칸 — 살 수 있는 첫 칸 · 없으면 트리 첫 칸</summary>
        Card SkFirstChip()
        {
            foreach (var (c, _) in skCardRects) if (SkState(c).st == Sim.SweepSim.CardSt.Buy) return c;
            return skCardRects.Count > 0 ? skCardRects[0].c : null;
        }
    }
}
