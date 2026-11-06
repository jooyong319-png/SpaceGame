using UnityEngine;
using System.Collections.Generic;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>🌱 10-27 사장님 「계약하고 시작할 때 정비고 가운데 스킬을 사는 느낌 · 사방으로 쫙」 — 시안 https://claude.ai/artifact/3S2FUkdU24Qm3P2DJpeRSp A안.
    /// 도장 뒤 계약서가 닫히면 청소선 칸을 「구매」하고, 빛이 줄기를 따라 바깥으로 번지며 트리 전체가 켜진다 (약 4.6초 · 누르면 건너뜀).
    /// 게임 시간은 건드리지 않는다 — 조종실 위에 그리기만 (멈칫 · 슬로모션 없음).</summary>
    public partial class SweepHud
    {
        public static bool OpeningWave = false;                                 // B안 — 충격파 고리 + 흔들림 (사장님이 A안 골라 꺼 둠)
        float openT = -1; bool openQuick; int[] openDepth; bool[] openFired; Vector2 openLo, openHi; float openStep;
        readonly List<(Vector2 cell, Vector2 v, float t0, Color c)> openSparks = new List<(Vector2, Vector2, float, Color)>();
        public bool OpeningOn => openT >= 0;
        const float OpenPress = 0.6f, OpenSpread = 1.1f, OpenSettle = 3.2f, OpenOut = 4.2f, OpenEnd = 4.6f;

        void OpeningStart(bool quick)
        {
            if (gtiles == null) BuildGraph();
            int n = gtiles.Count;
            var kids = new List<int>[n]; int root = -1;
            for (int i = 0; i < n; i++) { if (gtiles[i].stat < 0) root = i; if (gtiles[i].lpar >= 0) (kids[gtiles[i].lpar] ??= new List<int>()).Add(i); }
            openDepth = new int[n]; for (int i = 0; i < n; i++) openDepth[i] = -1;
            int maxD = 1;
            if (root >= 0)
            {
                var q = new Queue<int>(); openDepth[root] = 0; q.Enqueue(root);
                while (q.Count > 0) { int i = q.Dequeue(); if (kids[i] == null) continue; foreach (int j in kids[i]) if (openDepth[j] < 0) { openDepth[j] = openDepth[i] + 1; if (openDepth[j] > maxD) maxD = openDepth[j]; q.Enqueue(j); } }
            }
            for (int i = 0; i < n; i++) if (openDepth[i] < 0) openDepth[i] = maxD;
            openStep = 1.9f / maxD;
            openLo = new Vector2(1e9f, 1e9f); openHi = new Vector2(-1e9f, -1e9f);
            foreach (var t in gtiles) { openLo = Vector2.Min(openLo, t.cell); openHi = Vector2.Max(openHi, t.cell); }
            openFired = new bool[n]; openSparks.Clear();
            openQuick = quick; openT = Time.unscaledTime; openPressSfx = openSpreadSfx = false;
        }

        void OpeningEnd()
        {
            openT = -1; openSparks.Clear();
            hireFlyT = Time.unscaledTime; newStockBadge = SweepSim.HireGift.Length;   // 원래 계약 뒤 순서 — 사은품 주식이 날아가고 윤 대리 대사
            DlgStart(openQuick ? "re2" : "pro2", openQuick);
        }

        static float OpenEase(float k) { k = Mathf.Clamp01(k); return 1 - (1 - k) * (1 - k) * (1 - k); }

        void Opening()
        {
            if (openT < 0) return;
            float t = Time.unscaledTime - openT;
            var ev = Event.current;
            if (t > 0.4f && t < OpenOut && (ev.type == EventType.MouseDown || ev.type == EventType.KeyDown)) { openT = Time.unscaledTime - OpenOut; t = OpenOut; ev.Use(); }   // 누르면 건너뛰기 (검게 사라지는 끝만)
            if (t >= OpenEnd) { OpeningEnd(); return; }
            int n = gtiles.Count;
            GUI.color = new Color(0.02f, 0.03f, 0.06f, Mathf.Clamp01(t / 0.3f)); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white;
            // 카메라 — 청소선 칸 크게에서 트리 전체로
            float fitZ = Mathf.Min(vw / ((openHi.x - openLo.x + 2) * 64f), RefH / ((openHi.y - openLo.y + 2) * 64f));
            float zk = OpenEase((t - 1.0f) / 2.2f), z = Mathf.Lerp(1.35f, fitZ, zk);
            Vector2 cc = (openLo + openHi) / 2f * zk;
            Vector2 sh = Vector2.zero;
            if (OpeningWave && !reduceMotion && t > OpenPress && t < OpenPress + 0.38f) { float a = (1 - (t - OpenPress) / 0.38f) * 4; sh = new Vector2(Random.Range(-a, a), Random.Range(-a, a)); }
            Vector2 P(Vector2 c) => new Vector2(vw / 2, RefH / 2) + (c - cc) * 64f * z + sh;
            float Lit(int i) => OpenSpread + openDepth[i] * openStep;
            float fade = t > OpenSettle ? OpenEase((t - OpenSettle) / 0.8f) : 0;
            // 줄기 — 어둡게 깔고, 빛이 부모 → 자식으로 흐른다
            for (int i = 0; i < n; i++)
            {
                var g = gtiles[i]; if (g.lpar < 0) continue;
                Vector2 a = P(gtiles[g.lpar].cell), b = P(g.cell);
                float k = (t - (Lit(i) - openStep)) / openStep;
                if (k <= 0) continue;
                Color c = VisCol(SweepSim.Nodes[g.stat].id);
                float glow = k < 1 ? 1 : Mathf.Max(0.15f, 1 - (t - Lit(i)) * 0.9f) * (1 - fade * 0.7f);
                var m = Vector2.Lerp(a, b, Mathf.Min(1, k));
                Line(a, m, new Color(c.r, c.g, c.b, glow), Mathf.Max(1.5f, 3.6f * z));
                if (k < 1) { GUI.color = Color.white; float d = Mathf.Max(3, 7 * z); GUI.DrawTexture(new Rect(m.x - d / 2, m.y - d / 2, d, d), texDisc); GUI.color = Color.white; }
            }
            // 칸
            float tile = 46f * z;
            for (int i = 0; i < n; i++)
            {
                var g = gtiles[i]; bool isRoot = g.stat < 0; var p = P(g.cell);
                if (isRoot)
                {
                    float sc = 1, e = t - OpenPress;
                    if (e > 0 && e < 0.42f && !reduceMotion) { float u = e / 0.42f; sc = u < 0.3f ? Mathf.Lerp(1, 0.84f, u / 0.3f) : u < 0.65f ? Mathf.Lerp(0.84f, 1.12f, Mathf.SmoothStep(0, 1, (u - 0.3f) / 0.35f)) : Mathf.Lerp(1.12f, 1, (u - 0.65f) / 0.35f); }   // 정비고 칸 살 때와 같은 도장 움직임
                    float al = Mathf.Clamp01(t / 0.35f), s = tile * 1.25f * sc; var r = new Rect(p.x - s / 2, p.y - s / 2, s, s);
                    GUI.color = new Color(0.35f, 0.3f, 0.16f, al); GUI.DrawTexture(r, white);
                    Frame(r, new Color(1f, 0.81f, 0.42f, al), Mathf.Max(2, 3 * z));
                    GUI.color = new Color(1f, 0.96f, 0.86f, al); float isz = s * 0.62f; DrawIcon(new Rect(p.x - isz / 2, p.y - isz / 2, isz, isz), "R");
                    float fl = t > OpenPress ? Mathf.Clamp01(1 - (t - OpenPress) / 0.25f) : 0;
                    if (fl > 0) { GUI.color = new Color(1f, 1f, 1f, fl * 0.85f); GUI.DrawTexture(r, white); }
                    GUI.color = Color.white;
                    if (t > OpenPress + 0.05f && t < OpenPress + 1.0f)
                    {
                        float k = (t - OpenPress - 0.05f) / 0.95f;
                        Lbl(new Rect(p.x - 160, r.y - 34 - k * 20, 320, 30), "<size=18><b><color=#ffdf95" + Mathf.RoundToInt((1 - k) * 255).ToString("X2") + ">" + Loc.T("구매 · 청소선") + "</color></b></size>", center);
                    }
                    continue;
                }
                float li = Lit(i); if (t < li) continue;
                Color c = VisCol(SweepSim.Nodes[g.stat].id);
                if (!openFired[i])
                {
                    openFired[i] = true;
                    if (!reduceMotion) for (int s = 0; s < (OpeningWave ? 7 : 4); s++) { float an = Random.Range(0f, 6.28f), sp = Random.Range(0.5f, 1.4f); openSparks.Add((g.cell, new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * sp, Time.unscaledTime, c)); }
                }
                bool firstRing = openDepth[i] == 1;
                float e2 = t - li, pop = e2 < 0.18f && !reduceMotion ? 1 + 0.25f * Mathf.Sin(e2 / 0.18f * Mathf.PI) : 1;
                float bright = firstRing ? 1 : Mathf.Max(0.28f, 1 - e2 * 0.8f) * (1 - fade * 0.5f);
                float ss = tile * pop; var rr = new Rect(p.x - ss / 2, p.y - ss / 2, ss, ss);
                GUI.color = new Color(BpBox.r, BpBox.g, BpBox.b, Mathf.Clamp01(e2 * 4)); GUI.DrawTexture(rr, white);
                Frame(rr, new Color(c.r, c.g, c.b, bright), Mathf.Max(1, 2 * z));
                if (z > 0.55f) { GUI.color = new Color(0.74f, 0.8f, 0.88f, bright * 0.9f); float isz = ss * 0.62f; DrawIcon(new Rect(p.x - isz / 2, p.y - isz / 2, isz, isz), SweepSim.Nodes[g.stat].id); }   // 작아지면 아이콘은 뺀다 (뭉개진다)
                if (e2 < 0.25f) { GUI.color = new Color(1, 1, 1, (1 - e2 / 0.25f) * 0.6f); GUI.DrawTexture(rr, white); }
                GUI.color = Color.white;
            }
            // 불꽃
            for (int k = openSparks.Count - 1; k >= 0; k--)
            {
                var s = openSparks[k]; float e = Time.unscaledTime - s.t0; if (e > 0.5f) { openSparks.RemoveAt(k); continue; }
                var p = P(s.cell + s.v * e * 2f); float d = Mathf.Max(2, 3 * z);
                GUI.color = new Color(s.c.r, s.c.g, s.c.b, 1 - e / 0.5f); GUI.DrawTexture(new Rect(p.x - d / 2, p.y - d / 2, d, d), white);
            }
            GUI.color = Color.white;
            if (OpeningWave && t > OpenPress && t < OpenPress + 0.98f) { float k = (t - OpenPress) / 0.98f, rad = k * Mathf.Max(vw, RefH) * 0.7f; var c0 = P(Vector2.zero); GUI.color = new Color(1f, 0.87f, 0.58f, (1 - k) * 0.8f); GUI.DrawTexture(new Rect(c0.x - rad, c0.y - rad, rad * 2, rad * 2), texRing); GUI.color = Color.white; }
            // 영업 시작
            if (t > OpenSettle)
            {
                float a = Mathf.Clamp01((t - OpenSettle) / 0.3f) * (t > 4.0f ? Mathf.Clamp01(1 - (t - 4.0f) / 0.3f) : 1);
                Lbl(new Rect(0, RefH * 0.08f, vw, 48), "<size=30><b><color=#ffdf95" + Mathf.RoundToInt(a * 255).ToString("X2") + ">" + Loc.T("궤도 청소부 · 영업 시작") + "</color></b></size>", center);
            }
            if (t > OpenOut) { GUI.color = new Color(0.02f, 0.03f, 0.06f, Mathf.Clamp01((t - OpenOut) / 0.4f)); GUI.DrawTexture(new Rect(0, 0, vw, RefH), white); GUI.color = Color.white; }
            // 소리 — 도장 · 줄기 출발
            if (!openPressSfx && t > OpenPress) { openPressSfx = true; OrbitSfx.Play("buy", 0.8f); }
            if (!openSpreadSfx && t > OpenSpread) { openSpreadSfx = true; OrbitSfx.Play("launch", 0.5f); }
        }
        bool openPressSfx, openSpreadSfx;
    }
}
