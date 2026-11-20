using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 🔩 부품 가게 · 🔑 열쇠 · ◆ 핵심 칸 (09-24 설계서 3단계).
    /// 정비고 왼쪽 위 [부품 가게] → 창: 위에 청소선 부품 칸 다섯, 아래 진열 셋 (출동마다 바뀜) · 새로고침. 산 부품은 제 칸으로 날아가 끼워진다.
    /// </summary>
    public partial class SweepHud
    {
        static readonly Color[] RarCol = { new Color(0.72f, 0.76f, 0.82f), new Color(0.44f, 0.83f, 0.91f), new Color(0.8f, 0.45f, 1f), new Color(1f, 0.8f, 0.35f) };   // 일반 · 희귀 · 영웅(진보라 — 열쇠의 옅은 보라와 다르게) · 전설
        // 🎨 부품 칸 모양 (11-13 칸 색은 뺐다 — 색은 등급에만)
        static readonly string[] SlotMark = { "▼", "▲", "■", "◆", "●" };
        static readonly Color SlotInk = new Color(0.55f, 0.6f, 0.68f);         // 🎨 11-13 칸 = 모양 + 회색 글자 (색은 등급에만 · 테두리 + 이름)
        const string InkHex = "#8a93a3", UpHex = "#9ff0bf", DownHex = "#ff9b8f";
        static string SlotTxt(int slot) => SlotMark[slot] + " " + Parts.SlotName[slot];
        static readonly System.Collections.Generic.Dictionary<int, Texture2D> itemTex = new System.Collections.Generic.Dictionary<int, Texture2D>();
        static Texture2D ItemTex(int id)                                     // 🖼 가게 물건 도트 (픽셀랩) — shop/part_N · cons_N · key
        {
            if (itemTex.TryGetValue(id, out var t)) return t;
            string n = id == Parts.Key ? "shop/key" : SweepSim.IsCons(id) ? "shop/cons_" + (id - SweepSim.Cons0) : "shop/part_" + id;
            t = Resources.Load<Texture2D>(n); itemTex[id] = t; return t;
        }
        static readonly Color ShopLine = new Color(0.173f, 0.227f, 0.4f), ShopTeal2 = new Color(0.122f, 0.561f, 0.533f), ShopAmber2 = new Color(0.949f, 0.722f, 0.294f);
        void ShopRoom()
        {
            GearShopRoom();   // 11-20 장비 — 진열대 자리에 보급 상자 (SweepHudGacha.cs)
        }
        // 🔩 11-13 효과 줄 — 한 줄에 하나 · 오른쪽 끝에 지금 낀 것 대비 ▲▼ 차이 (가게 · 보상 공용 · 설계안 4-3)
        struct FxRow { public string t, d; public bool bad, up, dim; }
        static double PartVal(int id, string k) { double v = 0; var d = Parts.Defs[id]; for (int i = 0; i < d.k.Length; i++) if (d.k[i] == k) v += d.v[i]; return v; }
        static bool PartHas(int id, string k) => System.Array.IndexOf(Parts.Defs[id].k, k) >= 0;
        static bool HiddenKey(string k) => k == Parts.RetireKey || k == "div";
        List<FxRow> PartRows(int id)
        {
            var rows = new List<FxRow>(); var np = Parts.Defs[id];
            int cur = sim.S.parts != null && sim.S.parts.Length == 5 ? sim.S.parts[np.slot] : -1;
            bool cmp = cur >= 0 && cur != id && cur < Parts.Defs.Length;              // 빈 칸이면 화살표 없음
            var seen = new HashSet<string>();
            foreach (var ln in Parts.Fx(id))
            {
                var row = new FxRow { t = (ln.bad ? "▼ " : "") + ln.text, bad = ln.bad, d = "" };
                if (cmp && !string.IsNullOrEmpty(ln.k) && seen.Add(ln.k))
                {
                    double nv = PartVal(id, ln.k);
                    if (!PartHas(cur, ln.k)) { row.up = nv >= 0; row.d = row.up ? "▲" : "▼"; }   // 새로 생기는 효과 — 화살표만
                    else
                    {
                        double dv = nv - PartVal(cur, ln.k); string dt = Parts.DeltaText(ln.k, dv);
                        if (System.Math.Abs(dv) > 1e-9 && dt.Length > 0) { row.up = dv > 0; row.d = (row.up ? "▲ " : "▼ ") + dt; }
                    }
                }
                rows.Add(row);
            }
            if (cmp)
            {   // 지금 부품에만 있던 효과 — 사라짐
                var cp = Parts.Defs[cur];
                for (int i = 0; i < cp.k.Length; i++)
                {
                    string k = cp.k[i]; if (HiddenKey(k) || PartHas(id, k) || !seen.Add(k)) continue;
                    double cv = PartVal(cur, k); string dt = Parts.DeltaText(k, cv);
                    if (cv > 0) rows.Add(new FxRow { t = "▼ " + Parts.KeyName(k), bad = true, d = "▼" + (dt.Length > 0 ? " " + dt : "") });
                    else if (cv < 0) rows.Add(new FxRow { t = Parts.KeyName(k), dim = true, up = true, d = "▲" + (dt.Length > 0 ? " " + dt : "") });   // 지금 부품의 대가가 사라짐
                }
            }
            return rows;
        }
        /// <summary>효과 줄을 a 안에 그린다 — 넘치면 줄 높이를 줄임</summary>
        void PartFxRows(int id, Rect a, int fs, bool wrap = false)
        {
            var rows = PartRows(id); if (rows.Count == 0) return;
            float rh = Mathf.Min(fs + 7, a.height / rows.Count), dw = 46, y = a.y;
            var c0 = GUI.color;
            for (int i = 0; i < rows.Count; i++)
            {
                var rw = rows[i];
                string tc = rw.bad ? DownHex : rw.dim ? InkHex : "#e8edf3";
                float dwi = wrap && rw.d.Length == 1 ? 18 : dw;                   // 11-15 가게 — 화살표만 있는 줄은 글자 칸을 넓게
                float tw = a.width - (rw.d.Length > 0 ? dwi : 0);
                string tx = "<size=" + fs + "><color=" + tc + ">" + rw.t + "</color></size>";
                bool two = wrap && label.CalcSize(new GUIContent(tx)).x > tw - 2 && y + rh * 2 <= a.yMax + 2;   // 11-15 PM 「작은 글이 너무 작다」 — 줄이지 말고 두 줄로
                if (two) { var ws = new GUIStyle(label) { wordWrap = true }; Lbl(new Rect(a.x, y, tw, rh * 2 + 2), tx, ws); }
                else Lbl(new Rect(a.x, y, tw, rh + 2), Fit("<color=" + tc + ">" + rw.t + "</color>", fs, tw - 2, label, wrap ? 10 : 8), label);
                if (rw.d.Length > 0) Lbl(new Rect(a.xMax - dwi, y, dwi, rh + 2), "<size=" + (fs - 1) + "><color=" + (rw.up ? UpHex : DownHex) + ">" + rw.d + "</color></size>", cost);
                y += two ? rh * 2 : rh;
            }
            GUI.color = c0;
        }
    }
}
