using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎒 장비 화면 — 아이콘 · 테두리 그림 (11-21 SweepHudGear.cs 에서 나눔)
    public partial class SweepHud
    {
        // ───────────────────────── 그림
        static readonly string[] GIcoMain = { "gun_harpoon", "gun_tesla", "gun_missile", "gun_frost", "gun_clus", "gun_laser" };
        static readonly string[] GIcoSub = { "sub_orb", "sub_whip", "sub_vac", "sub_mine", "sub_holo", "sub_mag", "sub_rail" };
        static readonly Dictionary<string, Texture2D> gTex = new Dictionary<string, Texture2D>();
        static readonly int[] gPartIco = { -2, -2, -2, -2, -2 };
        static Texture2D GTex(string n)
        {
            if (gTex.TryGetValue(n, out var t)) return t;
            t = Resources.Load<Texture2D>("gear/" + n); if (t != null) t.filterMode = FilterMode.Point;
            gTex[n] = t; return t;
        }
        string GTileName(GearItem it, float width, string hex = "b5bfcc", bool bold = false)
        {
            string name = GName(it);
            string Mark(string value) => bold ? "<b>" + Col(hex, value) + "</b>" : Col(hex, value);
            string shown = Fit(Mark(name), bold ? 14 : 11, width, skC, 8);
            if (skC.CalcSize(new GUIContent(shown)).x <= width) return shown;
            for (int n = name.Length - 1; n >= 0; n--)
            {
                shown = "<size=8>" + Mark(name.Substring(0, n).TrimEnd() + "…") + "</size>";
                if (skC.CalcSize(new GUIContent(shown)).x <= width) return shown;
            }
            return "<size=8>" + Mark("…") + "</size>";
        }
        string GFitPlain(string value, string hex, int size, float width, GUIStyle style, int min = 9, bool bold = false)
        {
            string Mark(string text) => bold ? "<b>" + Col(hex, text) + "</b>" : Col(hex, text);
            string shown = Fit(Mark(value), size, width, style, min);
            if (style.CalcSize(new GUIContent(shown)).x <= width) return shown;
            while (value.Length > 0)
            {
                value = value.Substring(0, value.Length - 1);
                shown = "<size=" + min + ">" + Mark(value + "…") + "</size>";
                if (style.CalcSize(new GUIContent(shown)).x <= width) return shown;
            }
            return "";
        }
        string GTileNameTwo(GearItem it, float width)
        {
            string name = GName(it);
            if (skC.CalcSize(new GUIContent("<size=11>" + name + "</size>")).x <= width) return GTileName(it, width);
            for (int cut = name.LastIndexOf(' '); cut > 0; cut = name.LastIndexOf(' ', cut - 1))
            {
                string first = name.Substring(0, cut).TrimEnd(), rest = name.Substring(cut + 1).TrimStart();
                if (skC.CalcSize(new GUIContent("<size=10>" + first + "</size>")).x <= width && skC.CalcSize(new GUIContent("<size=10>" + rest + "</size>")).x <= width)
                    return "<size=10>" + Col("d2dbe8", first + "\n" + rest) + "</size>";
            }
            return GTileName(it, width);
        }
        static readonly int[,] GFrameBox = { { 8, 5, 80, 115 }, { 2, 2, 92, 124 }, { 0, 2, 96, 125 }, { 2, 2, 92, 124 } };   // 테두리 그림의 실제 칸 (frame_0 만 안쪽으로 작다 · 같은 크기로 보이게 잘라 그림)
        static readonly int[,] GBackBox = { { 0, 0, 96, 128 }, { 6, 3, 84, 122 }, { 6, 4, 84, 121 }, { 7, 4, 82, 121 } };
        static void GCrop(Rect r, Texture2D t, int[,] box, int i)
        {
            if (t == null) return;
            float tw = t.width, th = t.height, x = box[i, 0], y = box[i, 1], w = box[i, 2], h = box[i, 3];
            GUI.DrawTextureWithTexCoords(r, t, new Rect(x / tw, (th - y - h) / th, w / tw, h / th));
        }
        Texture2D GIcon(GearItem it)
        {
            if (it == null) return null;
            if (it.kind < SweepSim.GearSubFirst) return GTex(GIcoMain[Mathf.Clamp(it.kind, 0, 5)]);
            if (it.kind < SweepSim.GearPartFirst) return GTex(GIcoSub[Mathf.Clamp(it.kind - SweepSim.GearSubFirst, 0, 6)]);
            int slot = Mathf.Clamp(it.kind - SweepSim.GearPartFirst, 0, 4), t = it.template;
            if (t < 0 || t >= Parts.Defs.Length)
            {
                if (gPartIco[slot] == -2) { gPartIco[slot] = -1; for (int i = 0; i < Parts.Defs.Length; i++) if (Parts.Defs[i].slot == slot && !Parts.Retired(i)) { gPartIco[slot] = i; break; } }
                t = gPartIco[slot];
            }
            return t >= 0 ? ItemTex(t) : null;
        }
        void GIconAt(Rect r, GearItem it, float a = 1)
        {
            var t = GIcon(it); if (t == null) return;
            float s = Mathf.Min(r.width, r.height); var c = GUI.color; GUI.color = new Color(1, 1, 1, a * c.a);
            GUI.DrawTexture(new Rect(r.center.x - s / 2, r.center.y - s / 2, s, s), t, ScaleMode.ScaleToFit); GUI.color = c;
        }
    }
}
