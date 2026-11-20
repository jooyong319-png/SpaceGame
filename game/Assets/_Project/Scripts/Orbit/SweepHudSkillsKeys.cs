using UnityEngine;
using Card = SalvageRun.Orbit.Sim.SweepSim.SkillCard;

namespace SalvageRun.Orbit
{
    // 🃏 스킬 창 키보드 — Tab 구역 · Q E · 1~6 탭 · 방향키 · Enter (11-21 SweepHudSkills.cs 에서 나눔)
    public partial class SweepHud
    {
        // ───────────────────────── 키보드 — Tab 구역(탭 → 카드 → 출동) · Q E · 1~6 탭 · 방향키 · Enter
        void SkKeys(Event ev)
        {
            if (ev.type != EventType.KeyDown) { if (skScrollTo != null && ev.type == EventType.Repaint) SkEnsureVisible(skScrollTo); return; }
            var k = ev.keyCode; bool used = true;
            if (k == KeyCode.Tab) { skFocus = (skFocus + (ev.shift ? 2 : 1)) % 3; skKeyMode = true; if (skFocus == 1 && skSel == null && skCardRects.Count > 0) skSel = skCardRects[0].c; OrbitSfx.Play("tick", 0.3f); }
            else if (k == KeyCode.Q) { SkSetTab((skTab + 5) % 6); skKeyMode = true; OrbitSfx.Play("tick", 0.4f); }
            else if (k == KeyCode.E) { SkSetTab((skTab + 1) % 6); skKeyMode = true; OrbitSfx.Play("tick", 0.4f); }
            else if (k >= KeyCode.Alpha1 && k <= KeyCode.Alpha6) { SkSetTab(k - KeyCode.Alpha1); OrbitSfx.Play("tick", 0.4f); }
            else if (k == KeyCode.LeftArrow || k == KeyCode.RightArrow || k == KeyCode.UpArrow || k == KeyCode.DownArrow)
            {
                skKeyMode = true;
                int dx = k == KeyCode.LeftArrow ? -1 : k == KeyCode.RightArrow ? 1 : 0, dy = k == KeyCode.UpArrow ? -1 : k == KeyCode.DownArrow ? 1 : 0;
                if (skFocus == 0) { if (dx != 0) SkSetTab((skTab + 6 + dx) % 6); else if (dy > 0) { skFocus = 1; if (skSel == null && skCardRects.Count > 0) skSel = skCardRects[0].c; } }
                else if (skFocus == 2) { if (dx < 0 || dy < 0) skFocus = 1; }
                else
                {
                    skFocus = 1; int at = skCardRects.FindIndex(t => t.c == skSel);
                    if (at < 0) { if (skCardRects.Count > 0) skSel = skCardRects[0].c; else if (dy < 0) skFocus = 0; }
                    else
                    {
                        int to = at;
                        if (dx != 0) to = Mathf.Clamp(at + dx, 0, skCardRects.Count - 1);
                        else
                        {   // 위 · 아래 — 같은 열에서 가장 가까운 줄
                            var cur = skCardRects[at].r; float best = float.MaxValue;
                            for (int i = 0; i < skCardRects.Count; i++) { var o = skCardRects[i].r; float ddy = (o.center.y - cur.center.y) * dy; if (ddy <= 1) continue; float d = ddy * 4 + Mathf.Abs(o.center.x - cur.center.x); if (d < best) { best = d; to = i; } }
                            if (to == at && dy < 0) skFocus = 0;
                            else if (to == at && dy > 0) skFocus = 2;
                        }
                        if (to != at) { skSel = skCardRects[to].c; skChild = -1; OrbitSfx.Play("tick", 0.3f); }
                    }
                    skScrollTo = skSel;
                }
            }
            else if (k == KeyCode.Return || k == KeyCode.KeypadEnter)
            {
                skKeyMode = true;
                if (skFocus == 0) { skFocus = 1; if (skSel == null && skCardRects.Count > 0) skSel = skCardRects[0].c; }
                else if (skFocus == 2) SkLaunch(sim.S.overdue && !sim.M.cleanReady);
                else if (skSel != null) SkTryBuy(skSel, SkBuyNode(skSel), true);
                else if (skCardRects.Count > 0) skSel = skCardRects[0].c;
            }
            else used = false;
            if (used) ev.Use();
        }
        void SkEnsureVisible(Card c)
        {
            skScrollTo = null;
            foreach (var (cc, r) in skCardRects)
            {
                if (cc != c) continue;
                float top = r.y + skScroll[skTab], bot = r.yMax + skScroll[skTab];
                if (top - SkTop < skScroll[skTab]) skScroll[skTab] = Mathf.Max(0, top - SkTop);
                else if (bot > skScroll[skTab] + skGridH) skScroll[skTab] = bot - skGridH + 8;
                return;
            }
        }
    }
}
