using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 🔩 부품 가게 · 🔑 열쇠 · ◆ 핵심 칸.
    /// 정비고 왼쪽 위 [부품 가게] → 창: 위에 청소선 부품 칸 다섯, 아래 진열 셋 (출동마다 바뀜) · 새로고침. 산 부품은 제 칸으로 날아가 끼워진다.
    /// </summary>
    public partial class SweepHud
    {
        static readonly Color[] RarCol = { new Color(0.72f, 0.76f, 0.82f), new Color(0.44f, 0.83f, 0.91f), new Color(0.8f, 0.45f, 1f), new Color(1f, 0.8f, 0.35f) };   // 일반 · 희귀 · 영웅(진보라 — 열쇠의 옅은 보라와 다르게) · 전설
        const string UpHex = "#9ff0bf", DownHex = "#ff9b8f";
        static readonly System.Collections.Generic.Dictionary<int, Texture2D> itemTex = new System.Collections.Generic.Dictionary<int, Texture2D>();
        static Texture2D ItemTex(int id)                                     // 🖼 가게 물건 도트 (픽셀랩) — shop/part_N · cons_N · key
        {
            if (itemTex.TryGetValue(id, out var t)) return t;
            string n = id == Parts.Key ? "shop/key" : "shop/part_" + id;
            t = Resources.Load<Texture2D>(n); itemTex[id] = t; return t;
        }
        static readonly Color ShopLine = new Color(0.173f, 0.227f, 0.4f), ShopTeal2 = new Color(0.122f, 0.561f, 0.533f), ShopAmber2 = new Color(0.949f, 0.722f, 0.294f);
    }
}
