using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepHud
    {
        float openT = -1;
        int[] openDepth;
        bool[] openFired;
        float openStep;
        Vector2 openLo, openHi;
        bool openPressSfx, openSpreadSfx;
        readonly List<(Vector2 cell, Vector2 v, float t0, Color c)> openSparks = new List<(Vector2, Vector2, float, Color)>();
        public bool OpeningOn => openT >= 0;
        const float OpenPress = 0.6f, OpenSpread = 1.1f, OpenSettle = 3.2f, OpenOut = 4.2f, OpenEnd = 4.6f;

        void OpeningStart()
        {
            EnsureGraph();
            int n = gtiles.Count;
            var kids = new List<int>[n];
            for (int i = 1; i < n; i++) (kids[gtiles[i].lpar] ??= new List<int>()).Add(i);
            openDepth = new int[n];
            System.Array.Fill(openDepth, -1);
            var q = new Queue<int>();
            q.Enqueue(0); openDepth[0] = 0;
            int maxD = 1;
            while (q.Count > 0)
            {
                int i = q.Dequeue();
                if (kids[i] == null) continue;
                foreach (int j in kids[i]) { openDepth[j] = openDepth[i] + 1; maxD = Mathf.Max(maxD, openDepth[j]); q.Enqueue(j); }
            }
            openStep = 1.9f / maxD;
            openLo = new Vector2(float.MaxValue, float.MaxValue); openHi = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < n; i++) { openLo = Vector2.Min(openLo, gtiles[i].cell); openHi = Vector2.Max(openHi, gtiles[i].cell); }
            var ext = Vector2.Max(new Vector2(Mathf.Abs(openLo.x), Mathf.Abs(openLo.y)), new Vector2(Mathf.Abs(openHi.x), Mathf.Abs(openHi.y)));
            ext = Vector2.Max(ext, new Vector2(2, 2)); openLo = -ext; openHi = ext;
            openFired = new bool[n]; openSparks.Clear();
            openPressSfx = openSpreadSfx = false; openT = Time.unscaledTime;
            dragging = false; pendingBuy = -1; panelK = -1;
        }

        void OpeningEnd()
        {
            openT = -1; openSparks.Clear(); sim.S.treeIntro = false;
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
            for (int i = 1; i < gtiles.Count; i++)
            {
                var g = gtiles[i]; int pk = g.lpar;
                float k = (t - (Lit(i) - openStep)) / openStep;
                if (k <= 0) continue;
                Color c = VisCol(SweepSim.Nodes[g.stat].id);
                float al = k < 1 ? 1 : Mathf.Max(0.5f, 1 - (t - Lit(i)) * 0.9f) * (1 - fade * 0.25f);
                var a = P(gtiles[pk].cell); var b = P(g.cell);
                var m = Vector2.Lerp(a, b, Mathf.Clamp01(k));
                Line(a, m, new Color(c.r, c.g, c.b, al), Mathf.Max(1f, 2f * z));
                if (k < 1) { float d = Mathf.Max(2, Mathf.Round(4 * z)); GUI.color = c; GUI.DrawTexture(new Rect(Mathf.Round(m.x - d / 2), Mathf.Round(m.y - d / 2), d, d), white); GUI.color = Color.white; }
            }
            for (int i = 0; i < gtiles.Count; i++)
            {
                var g = gtiles[i]; bool root = i == 0;
                if (!root && t < Lit(i)) continue;
                var p = P(g.cell);
                Color c = root ? SweepGame.Amber : VisCol(SweepSim.Nodes[g.stat].id);
                float e = root ? t - OpenPress : t - Lit(i);
                float pop = e > 0 && e < 0.18f ? 1 + 0.25f * Mathf.Sin(e / 0.18f * Mathf.PI) : 1;
                if (root && e > 0 && e < 0.42f) { float u = e / 0.42f; pop = u < 0.3f ? Mathf.Lerp(1, 0.84f, u / 0.3f) : u < 0.65f ? Mathf.Lerp(0.84f, 1.12f, Mathf.SmoothStep(0, 1, (u - 0.3f) / 0.35f)) : Mathf.Lerp(1.12f, 1, (u - 0.65f) / 0.35f); }
                float side = (root ? 55f : 44f) * z * pop;
                var r = new Rect(p.x - side / 2, p.y - side / 2, side, side);
                bool diamond = !root && SweepSim.Nodes[g.stat].max == 1 && !SweepSim.Nodes[g.stat].id.StartsWith("q_");
                var matrix = GUI.matrix;
                if (diamond) GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(p.x, p.y, 0), Quaternion.Euler(0, 0, 45), Vector3.one) * Matrix4x4.TRS(new Vector3(-p.x, -p.y, 0), Quaternion.identity, Vector3.one);
                GUI.color = Color.Lerp(BpBox, c, root ? 0.4f : 0.25f); GUI.DrawTexture(r, white);
                Frame(r, c, Mathf.Max(1f, root ? 2 * z : z)); GUI.matrix = matrix;
                float icon = side * 0.62f;
                GUI.color = new Color(0.9f, 0.94f, 1f);
                int planet = root ? -1 : System.Array.IndexOf(SweepSim.PlanetNode, SweepSim.Nodes[g.stat].id);
                if (planet > 0) { var ps = PlanetArt.Icon(planet); GUI.DrawTextureWithTexCoords(new Rect(p.x - icon / 2, p.y - icon / 2, icon, icon), ps.texture, SprUV(ps)); }
                else if (z > 0.55f || root) DrawIcon(new Rect(p.x - icon / 2, p.y - icon / 2, icon, icon), root ? "R" : SweepSim.Nodes[g.stat].id);
                GUI.color = Color.white;
                if (root)
                {
                    float flash = t > OpenPress ? Mathf.Clamp01(1 - (t - OpenPress) / 0.25f) : 0;
                    if (flash > 0) { GUI.color = new Color(1, 1, 1, flash * 0.85f); GUI.DrawTexture(r, white); GUI.color = Color.white; }
                    if (t > OpenPress + 0.05f && t < OpenPress + 1f)
                    {
                        float u = (t - OpenPress - 0.05f) / 0.95f;
                        Lbl(new Rect(p.x - 160, r.y - 34 - u * 20, 320, 30), "<size=18><b><color=#ffdf95" + Mathf.RoundToInt((1 - u) * 255).ToString("X2") + ">" + Loc.T("구매 · 청소선") + "</color></b></size>", center);
                    }
                }
                else if (!openFired[i])
                {
                    openFired[i] = true;
                    for (int s = 0; s < 4; s++) { float an = Random.Range(0f, 6.28f), sp = Random.Range(0.5f, 1.4f); openSparks.Add((g.cell, new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * sp, Time.unscaledTime, c)); }
                }
            }
            for (int k = openSparks.Count - 1; k >= 0; k--)
            {
                var s = openSparks[k]; float e = Time.unscaledTime - s.t0;
                if (e > 0.5f) { openSparks.RemoveAt(k); continue; }
                var p = P(s.cell + s.v * e * 2f); float d = Mathf.Max(2, 3 * z);
                GUI.color = new Color(s.c.r, s.c.g, s.c.b, 1 - e / 0.5f); GUI.DrawTexture(new Rect(p.x - d / 2, p.y - d / 2, d, d), white);
            }
            GUI.color = Color.white;
            if (t > OpenSettle)
            {
                float a = Mathf.Clamp01((t - OpenSettle) / 0.3f) * (t > 4f ? Mathf.Clamp01(1 - (t - 4f) / 0.3f) : 1);
                Lbl(new Rect(0, RefH * 0.08f, vw, 48), "<size=30><b><color=#ffdf95" + Mathf.RoundToInt(a * 255).ToString("X2") + ">" + Loc.T("궤도 청소부 · 영업 시작") + "</color></b></size>", center);
            }
            if (t > OpenOut) { GUI.color = new Color(0.02f, 0.03f, 0.06f, Mathf.Clamp01((t - OpenOut) / 0.4f)); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white; }
            if (!openPressSfx && t > OpenPress) { openPressSfx = true; OrbitSfx.Play("buy", 0.8f); }
            if (!openSpreadSfx && t > OpenSpread) { openSpreadSfx = true; OrbitSfx.Play("launch", 0.5f); }
        }
    }
}
