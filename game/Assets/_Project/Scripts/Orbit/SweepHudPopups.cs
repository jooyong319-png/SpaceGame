using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // ✨ 구입 효과 · 못 사는 이유 · 내일 1면 고르기
    public partial class SweepHud
    {
        // ───────────────────────────────── ✨ 칸을 샀을 때 — 퍼지는 고리 · 불꽃 · 해금 칸이면 「해금!」
        struct BuyBurst { public Vector2 p; public Color c; public float t0; public bool big; public string txt; }
        readonly List<BuyBurst> bursts = new List<BuyBurst>();
        void BuyFx(Vector2 p, Color c, bool big, string txt = null) { bursts.Add(new BuyBurst { p = p, c = c, t0 = Time.unscaledTime, big = big, txt = txt ?? Loc.T("해금!") }); if (big) OrbitSfx.Play("launch", 0.35f); }
        void BuyFxDraw()
        {
            float now = Time.unscaledTime;
            for (int i = bursts.Count - 1; i >= 0; i--)
            {
                var b = bursts[i]; float t = now - b.t0, L = b.big ? 1.1f : 0.6f;
                if (t > L) { bursts.RemoveAt(i); continue; }
                float k = t / L, a = 1 - k, R = (b.big ? 90 : 46) * Mathf.Sqrt(k);
                GUI.color = new Color(b.c.r, b.c.g, b.c.b, a * 0.8f);
                int seg = 28;
                var sq = new Rect(b.p.x - R, b.p.y - R, R * 2, R * 2); float sper = 8 * R; for (int s = 0; s < seg; s++) { var sp = GPerim(sq, sper * s / seg); GUI.DrawTexture(new Rect(Mathf.Round(sp.x - 2), Mathf.Round(sp.y - 2), 4, 4), white); }   // 퍼지는 테 = 네모 (둥근 고리 대신 11-22)
                for (int s = 0; s < (b.big ? 14 : 8); s++) { float an = s * 2.39996f, d = R * (0.6f + 0.5f * ((s * 37) % 10) / 10f); GUI.color = new Color(1f, 0.93f, 0.7f, a); GUI.DrawTexture(new Rect(b.p.x + Mathf.Cos(an) * d - 1.5f, b.p.y + Mathf.Sin(an) * d - 1.5f, 3, 3), white); }
                if (b.big) { GUI.color = new Color(1, 1, 1, Mathf.Clamp01(a * 1.5f)); string bt = "<size=18><b><color=#" + Hex(Color.Lerp(b.c, Color.white, 0.4f)) + ">" + b.txt + "</color></b></size>"; float bw = Mathf.Max(160, center.CalcSize(new GUIContent(bt)).x + 16); Lbl(new Rect(Mathf.Clamp(b.p.x - bw / 2, 4, vw - bw - 4), Mathf.Max(4, b.p.y - 46 - 30 * k), bw, 30), bt, center); }   // 글자 폭에 맞춘 띠 · 화면 위로 안 나가게
            }
            GUI.color = Color.white;
        }


        public void TestOpen(string w, bool v) { if (w == "bank") bankruptArmed = v; else if (w == "glass") { glassOpen = v; glassT = v ? 5f : 0; } }
    }
}
