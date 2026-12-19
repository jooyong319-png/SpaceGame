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
            new Color(1f, 0.88f, 0.42f),                                       // 초신성 씨앗
        };
        static readonly Color DmgEtc = new Color(0.29f, 0.33f, 0.43f);
        Texture2D donutTex; float donutK = -1; SweepRun donutRun;
        readonly System.Collections.Generic.List<(string n, double v, Color c,int kind)> dmgItems = new System.Collections.Generic.List<(string, double, Color,int)>();

        void DmgChart(Rect RT, SweepRun R, float tally)
        {
            // 조각 — 많은 순, 1% 안 되는 건 기타
            if (donutRun != R) { donutRun = R; donutK = -1; }
            dmgItems.Clear();
            double tot = 0; for (int i = 0; i < SweepSim.DmgCatN; i++) tot += R.dmgBy[i];
            if (tot <= 0) { Lbl(new Rect(RT.x + 18, RT.y + 44, RT.width - 36, 20), UiText("<size=12><color=#9aaabc>이번 판 피해 없음</color></size>", "<size=12><color=#9aaabc>No damage this run</color></size>"), label); return; }
            double etc = 0;
            for (int i = 0; i < SweepSim.DmgCatN; i++)
            {
                double v = R.dmgBy[i]; if (v <= 0) continue;
                if (v / tot < 0.01) { etc += v; continue; }
                string nm = i == 0 ? SweepSim.Ships[Mathf.Clamp(sim.S.main, 0, SweepSim.Ships.Length - 1)].weapon : SweepSim.DmgCatName[i];
                Color c = DmgCol[i];
                dmgItems.Add((nm, v, c,i));
            }
            dmgItems.Sort((a, b) => b.v.CompareTo(a.v));
            if (etc > 0) dmgItems.Add((Loc.T("기타"), etc, DmgEtc,14));

            // 도넛 — 결과가 열리며 한 바퀴 차오른다
            var dr = new Rect(RT.x + 14, RT.y + 37, 86, 86);
            float k = Mathf.Clamp01(tally);
            if (Event.current.type == EventType.Repaint && (donutTex == null || Mathf.Abs(k - donutK) > 0.01f || k == 1 && donutK < 1)) { donutK = k; BuildDonut(tot, k); }
            if (donutTex != null) GUI.DrawTexture(dr, donutTex);
            EnsureDeckGlyphs();
            DeckIcon(deckBars,dr.center.x,dr.center.y,2,TrinketGold);
            ReportText(new Rect(RT.x+168,RT.y+11,RT.width-186,22),
                UiText("총 피해  ","Total  ")+KNum.Fmt(tot*k),14,"ffdf95",cost);

            // Separate name and amount columns even for long translated labels.
            int cols = dmgItems.Count > 4 ? 2 : 1;
            int rows = (dmgItems.Count + cols - 1) / cols;
            float left = dr.xMax + 17, width = (RT.xMax - 12 - left) / cols;
            float rh = Mathf.Min(23, 96f / rows);
            for (int i = 0; i < dmgItems.Count; i++)
            {
                var it = dmgItems[i];
                float x = left + i / rows * width;
                float y = RT.y + 81 - rows * rh / 2 + i % rows * rh;
                int font = rows > 5 ? 10 : cols == 2 ? 11 : 14;
                float split = cols == 2 ? 108 : 178;
                DeckIcon(ReportSymbol(it.kind),x+6,y+rh/2,1,it.c);
                if(cols==1){
                    var track=new Rect(x+112,Mathf.Round(y+rh*.5f)-3,62,6);
                    CastBox(track,Steel);
                    track.width=Mathf.Max(1,track.width*(float)(it.v/dmgItems[0].v)*k);
                    CastBox(track,it.c);
                }
                string pc = (it.v / tot * 100).ToString(it.v / tot < .1 ? "0.0" : "0") + "%";
                ReportText(new Rect(x+17,y,cols==1?90:split-18,rh+1),it.n,font,i == 0 ? "ffe09d" : "c1d3e3");
                ReportText(new Rect(x+split,y,width-split-7,rh+1),cols == 2 ? pc : KNum.Fmt(it.v)+"  "+pc,font,"dbe9f7",cost);
            }
        }

        static Texture2D[] reportSymbols;
        static Texture2D ReportSymbol(int kind)
        {
            if(reportSymbols==null||!reportSymbols[0])
            {
                reportSymbols=new[]{
                    HudGlyph("Main",11,0,0x700,0x507,0x500,0x57f,0x500,0x507,0x700,0),
                    HudGlyph("Laser",11,1,6,28,56,112,224,448,768,1024),
                    HudGlyph("Arc",11,16,48,96,192,508,24,48,96,64),
                    HudGlyph("Vacuum",11,0x104,0x88,0x50,0x20,0x20,0x50,0x88,0x104),
                    HudGlyph("Mine",11,0x20,0x124,0xf8,0x104,0x727,0x104,0xf8,0x124,0x20),
                    HudGlyph("Ice",11,0x20,0x124,0xa8,0x70,0x3fe,0x70,0xa8,0x124,0x20),
                    HudGlyph("Split",11,0x102,0x184,0x88,0x7f,0x20,0x20,0x20),
                    HudGlyph("Rail",11,7,15,31,62,124,248,496,992,1984),
                    HudGlyph("Strike",11,0x104,0x124,0x124,0x124,0x20,0x20,0x1fc,0x70),
                    HudGlyph("Drone",11,0x606,0x606,0x1fc,0x104,0x1fc,0x50,0x88),
                    HudGlyph("Burst",11,0x20,0x222,0x124,0xf8,0x7ff,0xf8,0x124,0x222,0x20),
                    HudGlyph("Well",11,0xf8,0x104,0x272,0x28a,0x2aa,0x232,0x100,0xfc),
                    HudGlyph("Orbit",11,0x78,0x85,0x10e,0x13c,0x1e4,0x784,0x278),
                    HudGlyph("Star",11,0x20,0x20,0x70,0xf8,0x7ff,0xf8,0x70,0x20,0x20),
                    HudGlyph("Other",11,0,0,0,0x666,0x666,0,0,0)
                };
            }
            return reportSymbols[kind];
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
