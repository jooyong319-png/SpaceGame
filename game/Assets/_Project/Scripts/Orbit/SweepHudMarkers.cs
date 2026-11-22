using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎯 겨눌 곳 표식 — 네 모서리 꺾쇠(검은 외곽선 · 속 비움) + 가운데 픽셀 아이콘 + 바깥 눈금 셋 회전 + 1.2초 맥박 (사장님 「그냥 원이라 애매 · 이펙트를 괜찮게」 11-10)
    //    등장 0.18초 꺾쇠가 바깥에서 제자리로 · 겨누는 중 꺾쇠가 안으로 모임 + 아래 8칸 진행 · 성공 0.1초 흰빛 → 0.2초 벌어지며 사라짐
    public partial class SweepHud
    {
        // 7x7 픽셀 아이콘 — 0 안테나(지구) · 1 수신부(화성) · 2 파형 + 블랙홀(천왕성) · 3 나선(오르트) · 4 겹친 십자(성간)
        static readonly string[][] MarkIcons =
        {
            new[] { "..#....", "...#...", "#.#.#..", ".#.#.#.", "..###..", "...#...", "..###.." },
            new[] { "#.....#", ".#...#.", "..###..", "..#.#..", "..###..", ".#...#.", "#.....#" },
            new[] { "#.....#", ".#...#.", "#..#..#", "..###..", "#..#..#", ".#...#.", "#.....#" },
            new[] { "#####..", "#...#..", "#.#.#..", "#.#.#.#", "#.###.#", "#.....#", "#######" },
            new[] { "#..#..#", ".#.#.#.", "..###..", "#######", "..###..", ".#.#.#.", "#..#..#" },
        };

        /// <summary>🎯 표식 하나 — 월드 좌표(시뮬 px) · 반지름(시뮬 px) · 색 · 아이콘 · 나온 지 · 진행(0~1 · 음수면 없음) · 성공 뒤 시간(음수면 아직) · 블랙홀 기호</summary>
        void AimMark(double sx, double sy, double sr, Color col, int icon, float age, float prog, float done, bool hole, bool aimed = false, string tag = null)
        {
            Vector3 p = game.WorldToScreen(game.PxToWorld(sx, sy)), q = game.WorldToScreen(game.PxToWorld(sx + sr, sy));
            float cx = p.x / scale, cy = (Screen.height - p.y) / scale - oy, R = Mathf.Max(12, Mathf.Abs(q.x - p.x) / scale);
            float t = Time.unscaledTime;
            float a = Mathf.Clamp01(age / 0.18f);
            float spread = Mathf.Lerp(R * 0.8f, 0, a * a * (3 - 2 * a));                       // 등장 — 바깥에서 제자리로
            float fade = 1, flash = 0;
            if (done >= 0) { flash = done < 0.1f ? 1 : 0; spread = done < 0.1f ? 0 : (done - 0.1f) / 0.2f * R * 0.7f; fade = Mathf.Clamp01(1 - (done - 0.1f) / 0.2f); if (done < 0.1f) fade = 1; }   // 성공 — 흰빛 → 벌어지며 사라짐
            else if (prog > 0 || aimed) spread = -Mathf.Min(1, prog > 0 ? prog * 2 : 1) * R * 0.12f;   // 겨누는 중 — 안으로 모임 · 진행이 없는 표식(블랙홀형)도
            if (fade <= 0) return;
            float pulse = done >= 0 ? 1 : 0.85f + 0.15f * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2 / 1.2f));
            Color c = Color.Lerp(col * pulse, Color.white, flash); c.a = fade;
            Color ink = new Color(0, 0, 0, 0.9f * fade);
            float L = R * 0.6f, th = 3.5f, h = R + spread;
            for (int k = 0; k < 4; k++)
            {   // 꺾쇠 — 검은 외곽선 먼저
                float sxk = (k & 1) == 0 ? -1 : 1, syk = (k & 2) == 0 ? -1 : 1;
                float x0 = cx + sxk * h, y0 = cy + syk * h;
                Rect hor = new Rect(sxk < 0 ? x0 : x0 - L, syk < 0 ? y0 : y0 - th, L, th), ver = new Rect(sxk < 0 ? x0 : x0 - th, syk < 0 ? y0 : y0 - L, th, L);
                GUI.color = ink; GUI.DrawTexture(new Rect(hor.x - 1, hor.y - 1, hor.width + 2, hor.height + 2), white); GUI.DrawTexture(new Rect(ver.x - 1, ver.y - 1, ver.width + 2, ver.height + 2), white);
                GUI.color = c; GUI.DrawTexture(hor, white); GUI.DrawTexture(ver, white);
            }
            if (done < 0)
            {   // 바깥 눈금 셋 — 초당 20°
                for (int k = 0; k < 3; k++)
                {
                    float ang = (t * 20f + k * 120f) * Mathf.Deg2Rad, rr = h + 7;
                    var pp = GPerim(new Rect(cx - rr, cy - rr, rr * 2, rr * 2), 8 * rr * ang / (Mathf.PI * 2)); var d = new Rect(Mathf.Round(pp.x - 1.5f), Mathf.Round(pp.y - 1.5f), 3, 3);   // 네모 둘레를 돈다 (원 궤도 대신 11-22)
                    GUI.color = ink; GUI.DrawTexture(new Rect(d.x - 1, d.y - 1, 5, 5), white); GUI.color = c; GUI.DrawTexture(d, white);
                }
            }
            // 가운데 아이콘 (7x7 · 한 칸 2)
            var ic = MarkIcons[Mathf.Clamp(icon, 0, MarkIcons.Length - 1)]; float px = 3f, ix = cx - 3.5f * px, iy = cy - 3.5f * px;
            GUI.color = ink; for (int y = 0; y < 7; y++) for (int x = 0; x < 7; x++) if (ic[y][x] == '#') GUI.DrawTexture(new Rect(ix + x * px - 1, iy + y * px - 1, px + 2, px + 2), white);
            GUI.color = c; for (int y = 0; y < 7; y++) for (int x = 0; x < 7; x++) if (ic[y][x] == '#') GUI.DrawTexture(new Rect(ix + x * px, iy + y * px, px, px), white);
            if (hole)
            {   // 블랙홀 기호 — 오른쪽 아래 작은 점 고리
                var hr = new Rect(cx + h - 2, cy + h - 2, 8, 8);
                GUI.color = ink; GUI.DrawTexture(new Rect(hr.x - 1, hr.y - 1, 10, 10), texDisc); GUI.color = new Color(0.75f, 0.6f, 1f, fade); GUI.DrawTexture(hr, texRing);
            }
            if (prog >= 0 && done < 0)
            {   // 아래 8칸 진행
                float bw = 27, cw = (bw - 7) / 8f, bx = cx - bw / 2, by = cy + h + 6;
                GUI.color = ink; GUI.DrawTexture(new Rect(bx - 1, by - 1, bw + 2, 6), white);
                for (int k = 0; k < 8; k++) { GUI.color = prog * 8 > k ? c : new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.3f, fade); GUI.DrawTexture(new Rect(bx + k * (cw + 1), by, cw, 4), white); }
            }
            if (!string.IsNullOrEmpty(tag) && done < 0)
            {   // 보상 글자 — 진행 막대 아래 가운데 · 흰 글자 + 검은 외곽선 (사장님 「어떤 의미인지 모르겠다」 11-10)
                float ty = cy + h + 12; string s0 = "<size=10>" + tag + "</size>";
                for (int k = 0; k < 4; k++) Lbl(new Rect(cx - 70 + (k == 0 ? 1 : k == 1 ? -1 : 0), ty + (k == 2 ? 1 : k == 3 ? -1 : 0), 140, 16), "<color=#000000>" + s0 + "</color>", center);
                Lbl(new Rect(cx - 70, ty, 140, 16), "<color=#ffffff>" + s0 + "</color>", center);
            }
            GUI.color = Color.white;
        }

        bool In(double x, double y, double r) { var R = sim.R; double dx = R.ax - x, dy = R.ay - y; return dx * dx + dy * dy < r * r; }
        /// <summary>🎯 이번 판 표식들 — RunHud 앞에서 (글자보다 아래)</summary>
        void AimMarks()
        {
            var R = sim.R; if (R == null || R.over) return;
            if (sim.KnotOn) AimMark(R.knotX, R.knotY, SweepSim.KnotR, new Color(0.78f, 0.55f, 1f), 3, 5f - (float)R.knotLeft, -1, -1, true, In(R.knotX, R.knotY, SweepSim.KnotR), Loc.T("관문 피해 ×1.3"));
            else if (R.knotDoneT >= 0 && R.t - R.knotDoneT < 0.5) AimMark(R.knotX, R.knotY, SweepSim.KnotR, new Color(0.78f, 0.55f, 1f), 3, 1, -1, (float)(R.t - R.knotDoneT), true);
            int ek = sim.EarlyKind; Color ec = ek == 1 ? new Color(0.6f, 1f, 0.4f) : ek == 2 ? new Color(1f, 0.62f, 0.3f) : new Color(0.55f, 0.85f, 1f); int ei = ek - 1;   // 🎯 앞쪽 — 지구 연두 안테나 · 화성 주황 수신부 · 천왕성 하늘 파형
            if (sim.EarlyOn) AimMark(R.emX, R.emY, SweepSim.EmR, ec, ei, (float)((ek == 2 ? 1.2 : ek == 1 ? 6 : 5) - R.emLeft), (float)sim.EarlyProgress, -1, ek == 3, ek == 3 && In(R.emX, R.emY, SweepSim.EmR), ek == 1 ? Loc.T("보급선 호출") : ek == 2 ? Loc.T("호송대 호출") : Loc.T("관문 피해 ×1.3"));
            else if (ek > 0 && R.emDoneT >= 0 && R.t - R.emDoneT < 0.5) AimMark(R.emX, R.emY, SweepSim.EmR, ec, ei, 1, -1, (float)(R.t - R.emDoneT), ek == 3);
            if (sim.CalOn) AimMark(R.calX, R.calY, SweepSim.CalR, new Color(0.35f, 1f, 0.85f), 4, 4f - (float)R.calLeft, (float)sim.CalProgress, -1, false, false, Loc.T("주포 ×1.5"));
            else if (R.calDoneT >= 0 && R.t - R.calDoneT < 0.5) AimMark(R.calX, R.calY, SweepSim.CalR, new Color(0.35f, 1f, 0.85f), 4, 1, -1, (float)(R.t - R.calDoneT), false);
        }
    }
}
