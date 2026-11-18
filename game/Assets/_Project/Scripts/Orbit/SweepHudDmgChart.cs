using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>📊 출동 결과 — 곳별 피해 도넛 · 목록 (09-27 · 시안 https://claude.ai/artifact/YKcUqfg3fbM4Ewzdksm6qd). 1% 안 되는 건 「기타」로.</summary>
    public partial class SweepHud
    {
        static readonly Color[] DmgCol =
        {
            new Color(1f, 0.76f, 0.35f),                                           // 주 무기 — 배마다 덧칠
            new Color(1f, 0.3f, 0.37f), new Color(0.62f, 0.85f, 1f), new Color(0.37f, 0.9f, 0.78f), new Color(1f, 0.6f, 0.24f),
            new Color(0.75f, 0.94f, 1f), new Color(1f, 0.82f, 0.4f), new Color(0.77f, 0.61f, 1f), new Color(0.92f, 0.95f, 1f),
            new Color(0.5f, 0.88f, 0.54f), new Color(1f, 0.48f, 0.27f), new Color(0.54f, 0.36f, 1f), new Color(0.88f, 0.63f, 1f),
            new Color(0.45f, 0.55f, 1f), new Color(0.82f, 0.84f, 0.9f), new Color(1f, 0.9f, 0.45f),   // 🌌 11-18 웜홀 · 시간 정지장 · 초신성 씨앗 (SweepSim.DmgCatN 16)
        };
        static readonly Color DmgEtc = new Color(0.29f, 0.33f, 0.43f);
        Texture2D donutTex; float donutK = -1; SweepRun donutRun;
        readonly System.Collections.Generic.List<(string n, double v, Color c)> dmgItems = new System.Collections.Generic.List<(string, double, Color)>();

        void DmgChart(Rect RT, SweepRun R, float tally)
        {
            // 조각 — 많은 순, 1% 안 되는 건 기타
            if (donutRun != R) { donutRun = R; donutK = -1; }
            dmgItems.Clear();
            double tot = 0; for (int i = 0; i < SweepSim.DmgCatN; i++) tot += R.dmgBy[i];
            if (tot <= 0) { Lbl(new Rect(RT.x + 18, RT.y + 44, RT.width - 36, 20), Loc.T("<size=12><color=#5f6878>이번 판 피해 없음</color></size>"), label); return; }
            double etc = 0;
            for (int i = 0; i < SweepSim.DmgCatN; i++)
            {
                double v = R.dmgBy[i]; if (v <= 0) continue;
                if (v / tot < 0.01) { etc += v; continue; }
                string nm = i == 0 ? SweepSim.Ships[sim.Ship].weapon : SweepSim.DmgCatName[i];
                Color c = i == 0 ? ShipCol[Mathf.Clamp(sim.Ship, 0, ShipCol.Length - 1)] : DmgCol[i];
                dmgItems.Add((nm, v, c));
            }
            dmgItems.Sort((a, b) => b.v.CompareTo(a.v));
            while (dmgItems.Count > 9) { etc += dmgItems[dmgItems.Count - 1].v; dmgItems.RemoveAt(dmgItems.Count - 1); }   // 10-09 다듬기: 13줄이면 칸이 12px 로 눌려 겹쳤다 — 위 9개 + 기타 (두 칸 × 5줄)
            if (etc > 0) dmgItems.Add((Loc.T("기타"), etc, DmgEtc));

            if (dmgItems.Count == 1)
            {   // 10-26 사장님 결정 5A — 피해원이 하나면 100% 한 색 도넛 대신 이름 · 총 피해만
                var one = dmgItems[0]; float cy = RT.y + 14 + (RT.height - 14) / 2;
                Lbl(new Rect(RT.x + 14, cy - 34, RT.width - 28, 32), Fit("<color=#ffdf95>" + one.n + "</color>", 22, RT.width - 28, center, 12), center);   // 10-31 하나뿐이면 ★(1등 표시)는 낯선 기호일 뿐
                Lbl(new Rect(RT.x + 14, cy + 2, RT.width - 28, 26), "<size=16><color=#8a93a3>" + Loc.T("준 피해") + "</color>  <color=#e7ecf8>" + KNum.ShortDec(one.v * Mathf.Clamp01(tally)) + "</color></size>", center);
                return;
            }
            bool tall = RT.height > 200;                                        // 🗂 10-17 「다음 청구서」 판을 빼고 피해 판을 위아래로 크게 — 도넛 크게 · 한 줄에 하나 + 막대
            // 도넛 — 결과가 열리며 한 바퀴 차오른다
            var dr = tall ? new Rect(RT.x + 18, RT.y + 34 + Mathf.Max(10, (RT.height - 34 - 150) / 2), 150, 150) : new Rect(RT.x + 14, RT.y + 28, 86, 86);   // 10-17 큰 판에선 도넛을 위아래 가운데로
            float k = Mathf.Clamp01(tally);
            if (Event.current.type == EventType.Repaint && (donutTex == null || Mathf.Abs(k - donutK) > 0.01f)) { donutK = k; BuildDonut(tot, k); }
            if (donutTex != null) GUI.DrawTexture(dr, donutTex);
            Lbl(new Rect(dr.x, dr.center.y - 18, dr.width, 18), Fit(Loc.T("<color=#8a93a3>총 피해</color>"), 11, dr.width - 30, center, 8), center);   // 10-09 다듬기: 영어 「Total damage」가 고리 밖으로 나갔다 — 구멍 폭에 맞춤
            Lbl(new Rect(dr.x - 6, dr.center.y - 2, dr.width + 12, 20), "<size=11><color=#ffdf95>" + KNum.ShortDec(tot * k) + "</color></size>", center);

            if (tall)
            {
                float tx = dr.xMax + 18, tw = RT.xMax - 14 - tx, trh = Mathf.Min(22f, (RT.height - 40) / Mathf.Max(1, dmgItems.Count));
                for (int i = 0; i < dmgItems.Count; i++)
                {
                    float ty0 = dmgItems.Count <= 4 ? dr.center.y - dmgItems.Count * trh / 2 : RT.y + 34;   // 10-17 줄이 적으면 도넛 옆 가운데에 (한 줄이면 판 위에만 붙어 휑했다)
                    var it = dmgItems[i]; float y = ty0 + i * trh, share = (float)(it.v / tot);
                    GUI.color = it.c; GUI.DrawTexture(new Rect(tx, y + 5, 9, 9), white);
                    GUI.color = new Color(it.c.r, it.c.g, it.c.b, 0.28f); GUI.DrawTexture(new Rect(tx + 13, y + trh - 5, (tw - 13) * share * k, 3), white); GUI.color = Color.white;
                    string pc = (share * 100).ToString(share < 0.1 ? "0.0" : "0") + "%";
                    string val = "<size=12><color=#9aa4b4>" + KNum.ShortDec(it.v) + "</color>  <color=#e7ecf8>" + pc + "</color></size>";
                    float vw = cost.CalcSize(new GUIContent(val)).x;
                    Lbl(new Rect(tx + 13, y - 1, tw - 19 - vw, 20), Fit(i == 0 ? "<color=#ffdf95>" + it.n + " ★</color>" : "<color=#c8d0dc>" + it.n + "</color>", 13, tw - 19 - vw, label, 8), label);
                    Lbl(new Rect(tx + 13, y - 1, tw - 13, 20), val, cost);
                }
                return;
            }
            // 목록 — 두 줄로 (칸마다 이름 · 피해 · %)
            float lx = dr.xMax + 12, ly = RT.y + 28, cw = (RT.xMax - 12 - lx) / 2, rh = 17f;
            int rows = Mathf.CeilToInt(dmgItems.Count / 2f);
            if (rows > 5) rh = 86f / rows;
            for (int i = 0; i < dmgItems.Count; i++)
            {
                var it = dmgItems[i]; int col = i < rows ? 0 : 1, row = i < rows ? i : i - rows;
                float x = lx + col * cw, y = ly + row * rh;
                GUI.color = it.c; GUI.DrawTexture(new Rect(x, y + 5, 9, 9), white); GUI.color = Color.white;
                string pc = (it.v / tot * 100).ToString(it.v / tot < 0.1 ? "0.0" : "0") + "%";
                string val = "<size=11><color=#6f7a8c>" + KNum.ShortDec(it.v) + "</color> <color=#e7ecf8>" + pc + "</color></size>";
                float vw = cost.CalcSize(new GUIContent(val)).x;   // 10-09 다듬기: 영어 이름이 길면 숫자와 붙었다 (Blast·Chain90.9B) — 이름은 숫자 앞까지만
                Lbl(new Rect(x + 13, y - 1, cw - 19 - vw, 20), Fit(i == 0 ? "<color=#ffdf95>" + it.n + " ★</color>" : "<color=#c8d0dc>" + it.n + "</color>", 11, cw - 19 - vw, label, 7), label);   // 10-10 큰 피해 숫자 옆 「Cluster Bomb」 — 8 로도 넘쳤다
                Lbl(new Rect(x + 13, y - 1, cw - 16, 20), val, cost);
            }
        }

        void BuildDonut(double tot, float k)
        {
            const int N = 96;
            if (donutTex == null) donutTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            float r1 = N * 0.5f - 1, r0 = r1 * 0.6f;
            // 조각 끝 각도 (위에서 시계 방향)
            var ends = new float[dmgItems.Count]; double acc = 0;
            for (int i = 0; i < dmgItems.Count; i++) { acc += dmgItems[i].v; ends[i] = (float)(acc / tot); }
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = x + 0.5f - N / 2f, dy = y + 0.5f - N / 2f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > r1 || d < r0) { px[y * N + x] = new Color32(0, 0, 0, 0); continue; }
                    float a = Mathf.Atan2(dx, dy) / (Mathf.PI * 2); if (a < 0) a += 1;      // 위 = 0, 시계 방향
                    if (a > k) { px[y * N + x] = new Color32(26, 34, 54, 255); continue; }
                    int s = 0; while (s < ends.Length - 1 && a > ends[s]) s++;
                    bool edge = s > 0 && a - ends[s - 1] < 0.006f;                   // 조각 사이 가는 틈
                    px[y * N + x] = edge ? new Color32(8, 10, 16, 255) : (Color32)dmgItems[s].c;
                }
            donutTex.SetPixels32(px); donutTex.Apply();
        }
    }
}
