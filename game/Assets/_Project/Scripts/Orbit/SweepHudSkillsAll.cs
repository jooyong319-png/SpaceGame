using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;
using Card = SalvageRun.Orbit.Sim.SweepSim.SkillCard;
using CSt = SalvageRun.Orbit.Sim.SweepSim.CardSt;

namespace SalvageRun.Orbit
{
    // 🃏 전체 스킬 목록 (11-21 SweepHudSkills.cs 에서 나눔)
    public partial class SweepHud
    {
        // ───────────────────────── 전체 스킬 — 84장 밖 노드까지 전부 (§5.4) · 누르면 그 카드로
        /// <summary>상태 모양 (12px 정도) — 구매 가능 ■ · 돈 부족 오르브 · 코어 부족 코어 · 잠김 자물쇠 · 완료 체크</summary>
        void SkStIcon(CSt st, float ix, float sy0)
        {
            var scol = SkStCol(st);
            switch (st)
            {
                case CSt.Buy: SkFill(new Rect(ix, sy0 + 5, 9, 9), SkAmber); break;
                case CSt.Cash: GUI.color = new Color(1, 1, 1, 0.75f); OrbIco(ix, sy0 + 3, 11); GUI.color = Color.white; break;
                case CSt.Core: CoreIco(ix - 1, sy0 + 1, 15); break;
                case CSt.Done: { GUI.color = scol; int[] cy = { 2, 3, 4, 3, 2, 1, 0 }; for (int q = 0; q < 7; q++) GUI.DrawTexture(new Rect(ix + q * 1.7f, sy0 + 5 + cy[q] * 1.7f, 2.4f, 2.4f), white); GUI.color = Color.white; break; }   // 도트 체크
                default: Padlock(new Vector2(ix + 1, sy0 + 3), 1.4f, scol); break;
            }
        }
        void SkAll(bool modal)
        {
            var ev = Event.current;
            GUI.color = new Color(0.01f, 0.015f, 0.03f, 0.93f); GUI.DrawTexture(new Rect(0, -oy, vw, RefH + oy * 2), white); GUI.color = Color.white;
            var w = new Rect(ox + 60, 40, 840, 520);
            SkRect(w, SkPanel, SkAmber, 1);
            Lbl(new Rect(w.x + 18, w.y + 14, 500, 24), "<size=17><b>" + Loc.T("전체 스킬") + "</b></size>  " + Col(HDim, Loc.T("누르면 그 카드로")), skL);
            var xr = new Rect(w.xMax - 92, w.y + 12, 80, 26);
            if (BpBtn(xr, "<size=14>" + Loc.T("닫기") + "</size>") || ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape) { skAllOpen = false; if (ev.type == EventType.KeyDown) ev.Use(); OrbitSfx.Play("tick", 0.4f); return; }
            var lr = new Rect(w.x + 14, w.y + 50, w.width - 28, w.height - 64);
            if (ev.type == EventType.ScrollWheel && lr.Contains(ev.mousePosition)) { skAllScroll += ev.delta.y * 24; ev.Use(); }
            GUI.BeginGroup(lr);
            float y = -skAllScroll, colW = (lr.width - 16) / 3;
            for (int t = 0; t < SweepSim.CardTabs; t++)
            {
                Lbl(new Rect(0, y, lr.width, 20), "<b>" + Col("f5b653", Loc.T(SweepSim.CardTabKo[t])) + "</b>", skL); y += 24;
                int i = 0;
                var cardsT = new List<Card>(); foreach (var c in SweepSim.Cards) if (c.tab == t && sim.CardShown(c)) cardsT.Add(c);
                cardsT.Sort((a, b) => a.extra != b.extra ? (a.extra ? 1 : -1) : a.min != b.min ? a.min.CompareTo(b.min) : a.order.CompareTo(b.order));
                foreach (var c in cardsT)
                    foreach (var q in sim.CardNodes(c))
                    {
                        if (SweepSim.Retired(q)) continue;
                        var rr = new Rect((i % 3) * (colW + 8), y + (i / 3) * 22, colW, 20); i++;
                        if (rr.yMax < 0 || rr.y > lr.height) continue;
                        var qs = sim.NodeCardSt(q); bool h = rr.Contains(ev.mousePosition);
                        if (h) SkFill(rr, new Color(0.12f, 0.18f, 0.27f));
                        SkStIcon(qs, rr.x + 2, rr.y);
                        string lv = sim.S.lv[q] + "/" + SweepSim.Nodes[q].max; float lw = skR.CalcSize(new GUIContent(lv)).x;
                        Lbl(new Rect(rr.x + 19, rr.y + 1, rr.width - lw - 26, 18), Fit(Col(qs == CSt.Planet || qs == CSt.Parent ? "7d8a9c" : "e0e7ed", SkNodeName(q)), 14, rr.width - lw - 26, skL, 13), skL);
                        Lbl(new Rect(rr.xMax - lw - 4, rr.y + 1, lw + 2, 18), Col(HDim, lv), skR);
                        if (Bt(rr, GUIContent.none, GUIStyle.none)) { skAllOpen = false; SkGo(c); if (c.Multi) skChild = q; OrbitSfx.Play("tick", 0.45f); }
                    }
                y += Mathf.Ceil(i / 3f) * 22 + 10;
            }
            GUI.EndGroup();
            skAllScroll = Mathf.Clamp(skAllScroll, 0, Mathf.Max(0, y + skAllScroll - lr.height));
        }
    }
}
