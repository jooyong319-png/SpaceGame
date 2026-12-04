using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🧬 12-04 복제 연출 — 대기열이 한 칸 밀림 → 캡슐에서 몸이 한 줄씩 출력 → 기록 이식 → 눈 뜸 → 문 열림 (시안 XnGQ5ESVgJaEHswKdksZGs A+B · 시간 임시값)
    public partial class SweepHud
    {
        public const float CloneQueueLen = 1.3f, CloneBodyLen = 5.9f;   // 임시값: 대기열 1.3초 · 캡슐 5.9초
        static readonly string[] CloneBody =
        {
            "......2222......", ".....222222.....", "....22222222....", "....22322322....", "....22222222....", ".....222222.....", "......2222......",
            "....11111111....", "...1111111111...", "..111111111111..", "..111.1111.111..", "..111.1111.111..", "..111.1111.111..", "..11..1111..11..", "..11..1111..11..",
            ".....111111.....", ".....111111.....", ".....11..11.....", ".....11..11.....", ".....11..11.....", ".....11..11.....", ".....22..22.....", "....222..222....",
        };
        static readonly Color CloneTeal = new Color(0.37f, 0.88f, 0.72f);

        void CloneFigure(float x, float y, float s, int rows, Color b, Color d, Color? eyes)
        {
            int n = CloneBody.Length;
            for (int r = 0; r < n; r++)
            {
                if (n - r > rows) continue;
                string line = CloneBody[r];
                for (int i = 0; i < line.Length; i++)
                {
                    char k = line[i]; if (k == '.') continue;
                    Color c = k == '1' ? b : k == '3' && eyes.HasValue ? eyes.Value : d;
                    CastBox(new Rect(x + i * s, y + r * s, s, s), c);
                }
            }
        }

        void CloneCapsule(Rect r, float fill)
        {
            CastBox(new Rect(r.x - 6, r.yMax, r.width + 12, 10), new Color(0.11f, 0.14f, 0.2f));
            CastBox(new Rect(r.x - 6, r.y - 10, r.width + 12, 10), new Color(0.11f, 0.14f, 0.2f));
            CastBox(r, new Color(0.03f, 0.045f, 0.07f));
            if (fill > 0)
            {
                float fh = r.height * fill;
                CastBox(new Rect(r.x, r.yMax - fh, r.width, fh), new Color(0.24f, 0.67f, 0.59f, 0.22f));
                CastBox(new Rect(r.x, r.yMax - fh, r.width, 1), CloneTeal);
            }
            CastBox(new Rect(r.x, r.y, 1, r.height), new Color(0.23f, 0.29f, 0.38f));
            CastBox(new Rect(r.xMax - 1, r.y, 1, r.height), new Color(0.23f, 0.29f, 0.38f));
            CastBox(new Rect(r.x + 6, r.y + 8, 1, r.height - 16), new Color(0.8f, 0.9f, 1f, 0.16f));
        }

        void CloneLab()
        {
            CastFill(new Color(0.02f, 0.027f, 0.047f));
            var g = new Color(0.05f, 0.067f, 0.1f);
            for (float x = 0; x < vw; x += 48) CastBox(new Rect(x, 0, 1, RefH), g);
            for (float y = 0; y < RefH; y += 48) CastBox(new Rect(0, y, vw, 1), g);
            CastBox(new Rect(0, 470, vw, RefH - 470), new Color(0.03f, 0.04f, 0.07f));
            CastBox(new Rect(0, 470, vw, 1), new Color(0.11f, 0.14f, 0.2f));
        }

        /// <summary>queue = 방송 사고 뒤 (깨진 지난 번호가 빠지는 대기열부터) · no = 이번에 깨어나는 번호</summary>
        void CloneScene(float t, bool queue, int no)
        {
            CloneLab();
            if (queue && t < CloneQueueLen)
            {
                float tw = 78, th = 230, gap = 170, y = 200;
                float shift = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 0.2f) / 0.9f)) * gap;
                for (int i = 0; i < 6; i++)
                {
                    float x = vw / 2 - tw / 2 + i * gap - shift;
                    if (x < -tw - 20 || x > vw + 20) continue;
                    int n = no - 1 + i; var r = new Rect(x, y, tw, th);
                    bool broken = i == 0, mid = Mathf.Abs(x + tw / 2 - vw / 2) < 6;
                    CloneCapsule(r, broken ? 0 : 0.85f);
                    if (broken)
                    {
                        CastBox(new Rect(r.x + 22, r.y + 70, 2, 70), SweepGame.Red); CastBox(new Rect(r.x + 24, r.y + 104, 34, 2), SweepGame.Red); CastBox(new Rect(r.x + 40, r.y + 106, 2, 30), SweepGame.Red);
                        Lbl(new Rect(r.x - 50, r.yMax + 16, tw + 100, 22), "<color=#ff8a7a>#" + n + " · " + Loc.T("송출 중단") + "</color>", this.center);
                    }
                    else
                    {
                        float s = 4f; var dim = new Color(0.16f, 0.21f, 0.27f); var dimD = new Color(0.11f, 0.15f, 0.2f);
                        CloneFigure(r.x + tw / 2 - 8 * s, r.yMax - CloneBody.Length * s - 8, s, CloneBody.Length, dim, dimD, null);
                        Lbl(new Rect(r.x - 30, r.yMax + 16, tw + 60, 22), (mid ? "<color=#f2c14e>#" : "<color=#4a5468>#") + n + "</color>", this.center);
                        if (!mid) Lbl(new Rect(r.x - 30, r.yMax + 36, tw + 60, 20), "<size=11><color=#3a4458>" + Loc.T("대기") + "</color></size>", this.center);
                    }
                }
                if (t > CloneQueueLen - 0.15f) CastFill(new Color(1, 1, 1, (t - (CloneQueueLen - 0.15f)) / 0.15f * (SweepGame.FlashMul > 0 ? 0.5f : 0.15f)));   // 다가가는 컷
                return;
            }
            float u = queue ? t - CloneQueueLen : t;
            float cx = vw / 2, tw2 = 132, th2 = 320, ty = 82;
            float pr = Mathf.Clamp01((u - 0.2f) / 2.2f);
            float fill = u < 0.2f ? 0.2f : u < 3.8f ? Mathf.Min(1, 0.2f + pr) : Mathf.Max(0, 1 - (u - 3.8f) / 0.8f);
            float door = Mathf.SmoothStep(0, 1, Mathf.Clamp01((u - 4.6f) / 0.8f));
            // 옆 장비 (흐르는 막대 · 다음 번호)
            CastBox(new Rect(cx - tw2 / 2 - 110, ty + 50, 56, 190), new Color(0.05f, 0.07f, 0.11f)); CastBox(new Rect(cx - tw2 / 2 - 110, ty + 50, 56, 1), new Color(0.15f, 0.2f, 0.29f));
            for (int i = 0; i < 7; i++) CastBox(new Rect(cx - tw2 / 2 - 100, ty + 68 + i * 24, (Mathf.Sin(Time.unscaledTime * 3 + i) * 0.5f + 0.5f) * 36, 3), new Color(0.18f, 0.44f, 0.38f));
            CastBox(new Rect(cx + tw2 / 2 + 54, ty + 50, 56, 190), new Color(0.05f, 0.07f, 0.11f)); CastBox(new Rect(cx + tw2 / 2 + 54, ty + 50, 56, 1), new Color(0.15f, 0.2f, 0.29f));
            Lbl(new Rect(cx + tw2 / 2 + 54, ty + 70, 56, 26), "<size=18><color=#f2c14e>#" + (no + 1) + "</color></size>", center);
            Lbl(new Rect(cx + tw2 / 2 + 54, ty + 96, 56, 18), "<size=10><color=#8a90a0>" + Loc.T("대기") + "</color></size>", center);
            // 캡슐 (문이 위로 열린다)
            var cap = new Rect(cx - tw2 / 2, ty - door * th2, tw2, th2);
            CloneCapsule(cap, door > 0 ? 0 : fill);
            CastBox(new Rect(cx - tw2 / 2, ty + th2, tw2, 1), new Color(0.23f, 0.29f, 0.38f));
            float s2 = 6f; int rows = Mathf.FloorToInt(pr * CloneBody.Length);
            float bx = cx - 8 * s2, by = ty + th2 - CloneBody.Length * s2 - 8;
            Color? eyes = u > 4.2f ? (Mathf.FloorToInt(Time.unscaledTime * 6) % 2 == 0 ? Color.white : CastGold) : (Color?)null;
            CloneFigure(bx, by, s2, rows, new Color(0.6f, 0.65f, 0.72f), new Color(0.36f, 0.41f, 0.47f), eyes);
            if (pr > 0 && pr < 1) { float sy = by + (CloneBody.Length - rows) * s2; CastBox(new Rect(cap.x + 2, sy, tw2 - 4, 1), new Color(0.9f, 1f, 0.97f)); CastBox(new Rect(cap.x + 2, sy + 1, tw2 - 4, 1), new Color(0.37f, 0.88f, 0.72f, 0.5f)); }
            Lbl(new Rect(cx - 150, ty - 34, 300, 20), "<size=12><color=#8a90a0>" + Loc.T("복제 캡슐") + " · #" + no + "</color></size>", center);
            if (u > 0.2f && u < 2.5f) Lbl(new Rect(cx - 150, ty + th2 + 16, 300, 22), "<color=#5fe0b8>" + Loc.T("복제 중") + " " + Mathf.RoundToInt(pr * 100) + "%</color>", center);
            // 기록 이식 — 지난 번호들이 간 행성 (= 기록 보너스의 이유)
            if (u >= 2.4f && u < 4.6f)
            {
                float k = Mathf.Clamp01((u - 2.4f) / 1.2f), bw = 340, bx2 = cx - bw / 2, by2 = ty + th2 + 22;
                Lbl(new Rect(bx2, by2 - 20, 200, 18), "<size=11><color=#f2c14e>" + Loc.T("기록 이식") + "</color></size>", label);
                CastBox(new Rect(bx2, by2, bw, 9), new Color(0.07f, 0.1f, 0.15f)); CastBox(new Rect(bx2, by2, bw * k, 9), CastGold);
                int best = Mathf.Clamp(sim.M.bestZone, 0, SweepSim.OrbitOrder.Length - 1), shown = Mathf.CeilToInt(k * (best + 1));
                var names = new System.Text.StringBuilder();
                for (int i = 0; i < shown; i++) { if (i > 0) names.Append(" · "); names.Append(SweepSim.Orbits[SweepSim.OrbitOrder[i]].name); }
                var ns = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
                var nr = new Rect(cx - 300, by2 + 14, 600, 22); Lbl(nr, names.ToString(), ns);
                if (shown > best) { float w = ns.CalcSize(new GUIContent(names.ToString())).x, fx = cx + w / 2 + 8, fy = nr.y + 5; CastBox(new Rect(fx, fy, 1, 12), CastGold); CastBox(new Rect(fx + 1, fy, 7, 5), CastGold); }   // 깃발 (글꼴에 ⚑ 없음)
            }
            if (u > 4.8f) Subtitle(Loc.T("윤 대리"), "#" + no + Loc.T(" 님, 오늘부터 출근입니다."));
        }
    }
}
