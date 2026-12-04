using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        float openT = -1;
        int[] openDepth;
        float openStep;
        Vector2 openLo, openHi;
        bool openPressSfx, openSpreadSfx;
        public bool OpeningOn => openT >= 0;
        const float OpenPress = 0.6f, OpenSpread = 1.1f, OpenSettle = 3.2f, OpenOut = 4.2f, OpenEnd = 4.6f;

        void OpeningStart()
        {
            EnsureGraph();
            int n = gtiles.Count;
            var visible = new int[n]; System.Array.Fill(visible, 3); ArrangeTree(visible);
            openDepth = new int[n];
            System.Array.Fill(openDepth, -1);
            int Depth(int i) { if (openDepth[i] >= 0) return openDepth[i]; int p = gtiles[i].vpar; return openDepth[i] = p < 0 ? TreeTheme(i) * 2 + 1 : Depth(p) + 1; }
            int maxD = 1; for (int i = 1; i < n; i++) maxD = Mathf.Max(maxD, Depth(i));
            openStep = 1.9f / maxD;
            openLo = new Vector2(float.MaxValue, float.MaxValue); openHi = new Vector2(float.MinValue, float.MinValue);
            foreach (var panel in treePanels) { openLo = Vector2.Min(openLo, panel.position); openHi = Vector2.Max(openHi, panel.position + panel.size); }
            openPressSfx = openSpreadSfx = false; openT = Time.unscaledTime;
            dragging = false; pendingBuy = -1; panelK = -1;
        }

        void OpeningEnd()
        {
            openT = -1; sim.S.treeIntro = false;
            pendingBuy = -1; dragging = false;
        }

        static float OpenEase(float k) { k = Mathf.Clamp01(k); return 1 - (1 - k) * (1 - k) * (1 - k); }

        void Opening()
        {
            if (!OpeningOn) return;
            float t = Time.unscaledTime - openT;
            var ev = Event.current;
            if (t > 0.4f && t < OpenOut && (ev.type == EventType.MouseDown || ev.type == EventType.KeyDown)) { openT = Time.unscaledTime - OpenOut; t = OpenOut; ev.Use(); }
            else if (ev.isMouse || ev.isKey || ev.type == EventType.ScrollWheel) ev.Use();
            if (t >= OpenEnd) { OpeningEnd(); return; }
            GUI.color = new Color(0.02f, 0.03f, 0.06f); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;
            float fitZ = Mathf.Min(vw / ((openHi.x - openLo.x + 2) * 64f), RefH / ((openHi.y - openLo.y + 2) * 64f));
            float z = Mathf.Lerp(Mathf.Max(1.35f, fitZ), fitZ, OpenEase((t - 1f) / 2.2f));
            Vector2 centerCell = (openLo + openHi) * 0.5f;
            Vector2 P(Vector2 c) => new Vector2(vw / 2, RefH / 2) + (c - centerCell) * 64f * z;
            float Lit(int i) => OpenSpread + openDepth[i] * openStep;
            float fade = t > OpenSettle ? OpenEase((t - OpenSettle) / 0.8f) : 0;
            for (int i = 0; i < treePanels.Count; i++)
            {
                int theme = treePanelThemes[i]; if (t < (theme == 0 ? OpenPress : OpenSpread + theme * 2 * openStep)) continue;
                var panel = treePanels[i]; var a = P(panel.position); var b = P(panel.position + panel.size);
                var r = new Rect(a.x, a.y, b.x - a.x, b.y - a.y);
                GUI.color = BpBox; GUI.DrawTexture(r, white); Frame(r, new Color(0.65f, 0.52f, 0.27f), Mathf.Max(1, z));
                var hp = P(treeHeads[i]); float hs = 60 * z; var hr = new Rect(hp.x - hs / 2, hp.y - hs / 2, hs, hs);
                GUI.color = Color.white;
                if (!DrawTreeHead(hp, hs, i)) { GUI.color = BpBox; GUI.DrawTexture(hr, white); Frame(hr, SweepGame.Amber, Mathf.Max(1, z)); ChipPins(hr, SweepGame.Amber, true); GUI.color = Color.white; TreeHeadSymbol(hp, hs / 56f, theme); }   // 12-03 머리 칩은 테마 기호 (아이콘 중복 없앰)
            }
            for (int i = 1; i < gtiles.Count; i++)
            {
                var g = gtiles[i]; int pk = g.vpar;
                float k = (t - (Lit(i) - openStep)) / openStep;
                if (k <= 0) continue;
                Color c = new Color(0.95f, 0.77f, 0.35f);
                float al = k < 1 ? 1 : Mathf.Max(0.5f, 1 - (t - Lit(i)) * 0.9f) * (1 - fade * 0.25f);
                var a = pk >= 0 ? P(gtiles[pk].cell) : P(treeHeads[tilePanel.TryGetValue(i, out int bp) ? bp : 0]); var b = P(g.cell);
                var path = CircuitPath(a, b, (pk >= 0 ? 22 : 30) * z, 22 * z);
                float total = 0; for (int q = 1; q < path.Count; q++) total += Vector2.Distance(path[q - 1], path[q]);
                float left = total * Mathf.Clamp01(k); var m = path[0];
                for (int q = 1; q < path.Count && left > 0; q++) { float seg = Vector2.Distance(path[q - 1], path[q]); m = Vector2.Lerp(path[q - 1], path[q], seg > 0 ? Mathf.Min(1, left / seg) : 0); Line(path[q - 1], m, new Color(c.r, c.g, c.b, al), Mathf.Max(1, z)); left -= seg; }
                if (k < 1) { float d = Mathf.Max(2, Mathf.Round(4 * z)); GUI.color = c; GUI.DrawTexture(new Rect(Mathf.Round(m.x - d / 2), Mathf.Round(m.y - d / 2), d, d), white); GUI.color = Color.white; }
            }
            for (int i = 1; i < gtiles.Count; i++)
            {
                var g = gtiles[i];
                if (t < Lit(i)) continue;
                var p = P(g.cell);
                Color c = SweepGame.Amber;
                float e = t - Lit(i);
                float pop = e > 0 && e < 0.18f ? 1 + 0.25f * Mathf.Sin(e / 0.18f * Mathf.PI) : 1;
                float side = 44f * z * pop;
                var r = new Rect(p.x - side / 2, p.y - side / 2, side, side);
                GUI.color = Color.Lerp(BpBox, c, 0.25f); GUI.DrawTexture(r, white);
                Frame(r, c, Mathf.Max(1f, z)); ChipPins(r, c, false);
                float icon = side * 0.62f;
                GUI.color = new Color(0.9f, 0.94f, 1f);
                int planet = System.Array.IndexOf(SweepSim.PlanetNode, SweepSim.Nodes[g.stat].id);
                if (planet > 0) { var ps = PlanetArt.Icon(planet); GUI.DrawTextureWithTexCoords(new Rect(p.x - icon / 2, p.y - icon / 2, icon, icon), ps.texture, SprUV(ps)); }
                else if (z > 0.55f) DrawIcon(new Rect(p.x - icon / 2, p.y - icon / 2, icon, icon), SweepSim.Nodes[g.stat].id);
                GUI.color = Color.white;
            }
            GUI.color = Color.white;
            if (t > OpenSettle)
            {
                float a = Mathf.Clamp01((t - OpenSettle) / 0.3f) * (t > 4f ? Mathf.Clamp01(1 - (t - 4f) / 0.3f) : 1);
                Lbl(new Rect(0, RefH * 0.08f, vw, 48), "<size=30><b><color=#ffdf95" + Mathf.RoundToInt(a * 255).ToString("X2") + ">" + Loc.T("청소부 #") + sim.M.clone + Loc.T(" · 첫 방송") + "</color></b></size>", center);
            }
            if (t > OpenOut) { GUI.color = new Color(0.02f, 0.03f, 0.06f, Mathf.Clamp01((t - OpenOut) / 0.4f)); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white; }
            if (!openPressSfx && t > OpenPress) { openPressSfx = true; OrbitSfx.Play("buy", 0.8f); }
            if (!openSpreadSfx && t > OpenSpread) { openSpreadSfx = true; OrbitSfx.Play("launch", 0.5f); }
        }
    }
}
