using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🧬 12-04 복제 연출 — 대기열이 한 칸 밀림 → 캡슐에서 몸이 아래부터 출력 → 기록 이식 → 눈 뜸 → 걸어 나옴 (시안 XnGQ5ESVgJaEHswKdksZGs A+B · 그림 PixelLab cast/clone_pod · clone_body · 시간 임시값)
    public partial class SweepHud
    {
        public const float CloneQueueLen = 1.3f, CloneBodyLen = 5.9f;   // 임시값: 대기열 1.3초 · 캡슐 5.9초
        static readonly Color CloneTeal = new Color(0.37f, 0.88f, 0.72f);
        // 그림 안 좌표 (픽셀) — clone_pod 96x192 의 유리 · clone_body 64x128 의 눈
        static readonly Rect PodGlass = new Rect(29, 38, 39, 110);
        const float BodyEyeY = 15, BodyEyeL = 28, BodyEyeR = 34;

        /// <summary>캡슐 뒤판 — 그림 · 유리 안을 어둡게 · 돌려주는 값 = 화면의 유리 칸 (몸은 이 다음, 액체 · 유리는 PodFront 로 몸 위에)</summary>
        Rect ClonePod(Rect r)
        {
            var pod = CastArt("cast/clone_pod"); float k = r.width / 96f;
            var g = new Rect(r.x + PodGlass.x * k, r.y + PodGlass.y * k, PodGlass.width * k, PodGlass.height * k);
            if (pod != null) GUI.DrawTexture(r, pod);
            CastBox(g, new Color(0.03f, 0.05f, 0.075f, 0.97f));
            return g;
        }

        /// <summary>캡슐 앞판 — 몸 위에 액체 · 수면 · 기포 · 유리 반사 (사장님 12-04 「사람이 물 밖에 있는 느낌」)</summary>
        void PodFront(Rect g, float fill, bool broken, int seed)
        {
            float k = g.width / PodGlass.width;
            if (fill > 0)
            {
                float fh = g.height * fill, top = g.yMax - fh;
                CastBox(new Rect(g.x, top, g.width, fh), new Color(0.2f, 0.62f, 0.55f, 0.34f));
                CastBox(new Rect(g.x, top, g.width, Mathf.Max(1, k * 0.6f)), CloneTeal);
                for (int i = 0; i < 7; i++)
                {   // 기포 — 바닥에서 수면까지 올라간다
                    float sp = 0.35f + ((i * 37 + seed) % 10) * 0.05f, ph = (Time.unscaledTime * sp + i * 0.17f + seed * 0.31f) % 1f;
                    float by = g.yMax - ph * fh, bx = g.x + g.width * (0.15f + ((i * 53 + seed * 7) % 70) / 100f) + Mathf.Sin(Time.unscaledTime * 3 + i) * k;
                    if (by > top + k) CastBox(new Rect(bx, by, Mathf.Max(1, k * 0.7f), Mathf.Max(1, k * 0.7f)), new Color(0.75f, 1f, 0.95f, 0.55f));
                }
            }
            CastBox(new Rect(g.x + g.width * 0.14f, g.y + k * 3, Mathf.Max(1, k * 0.6f), g.height - k * 6), new Color(0.85f, 0.95f, 1f, 0.14f));   // 유리 반사
            CastBox(new Rect(g.x + g.width * 0.8f, g.y + k * 6, Mathf.Max(1, k * 0.5f), g.height * 0.4f), new Color(0.85f, 0.95f, 1f, 0.08f));
            if (broken)
            {
                var red = SweepGame.Red;
                CastBox(new Rect(g.x + g.width * 0.3f, g.y + g.height * 0.25f, Mathf.Max(1, k * 0.7f), g.height * 0.35f), red);
                CastBox(new Rect(g.x + g.width * 0.3f, g.y + g.height * 0.42f, g.width * 0.45f, Mathf.Max(1, k * 0.7f)), red);
                CastBox(new Rect(g.x + g.width * 0.62f, g.y + g.height * 0.42f, Mathf.Max(1, k * 0.7f), g.height * 0.22f), red);
            }
        }

        static Color Submerged(float fill) => Color.Lerp(Color.white, new Color(0.66f, 0.9f, 0.86f), Mathf.Clamp01(fill * 1.4f));   // 물속 몸 색
        float Bob(float fill, float k, int seed) => fill > 0.5f ? Mathf.Sin(Time.unscaledTime * 1.6f + seed) * k * 0.9f : 0;   // 물속에서 둥실

        /// <summary>복제체 · show = 아래부터 보이는 몫 (출력) · tint = 잠든 색</summary>
        void CloneBodyArt(Rect b, float show, Color tint, bool eyes)
        {
            var tex = CastArt("cast/clone_body"); if (tex == null || show <= 0) return;
            show = Mathf.Clamp01(show);
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(new Rect(b.x, b.y + b.height * (1 - show), b.width, b.height * show), tex, new Rect(0, 0, 1, show));
            GUI.color = Color.white;
            if (eyes)
            {
                float k = b.width / 64f; var c = Mathf.FloorToInt(Time.unscaledTime * 6) % 2 == 0 ? Color.white : CastGold;
                CastBox(new Rect(b.x + BodyEyeL * k, b.y + BodyEyeY * k, 2 * k, k), c);
                CastBox(new Rect(b.x + BodyEyeR * k, b.y + BodyEyeY * k, 2 * k, k), c);
            }
        }

        static Rect BodyIn(Rect g) { float h = g.height * 0.95f, w = h * 0.5f; return new Rect(g.center.x - w / 2, g.yMax - h, w, h); }   // 유리 안 바닥에 선 몸 (64x128)

        void CloneLab()
        {
            CastFill(new Color(0.02f, 0.027f, 0.047f));
            var g = new Color(0.05f, 0.067f, 0.1f);
            for (float x = 0; x < vw; x += 48) CastBox(new Rect(x, 0, 1, RefH), g);
            for (float y = 0; y < RefH; y += 48) CastBox(new Rect(0, y, vw, 1), g);
            CastBox(new Rect(0, 478, vw, RefH - 478), new Color(0.03f, 0.04f, 0.07f));
            CastBox(new Rect(0, 478, vw, 1), new Color(0.11f, 0.14f, 0.2f));
        }

        /// <summary>queue = 방송 사고 뒤 (깨진 지난 번호가 빠지는 대기열부터) · no = 이번에 깨어나는 번호</summary>
        void CloneScene(float t, bool queue, int no)
        {
            CloneLab();
            if (queue && t < CloneQueueLen)
            {
                float pw = 124, ph = 248, gap = 210, y = 176;
                float shift = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 0.2f) / 0.9f)) * gap;
                for (int i = 0; i < 6; i++)
                {
                    float x = vw / 2 - pw / 2 + i * gap - shift;
                    if (x < -pw - 20 || x > vw + 20) continue;
                    int n = no - 1 + i; bool broken = i == 0, mid = Mathf.Abs(x + pw / 2 - vw / 2) < 6;
                    var gl = ClonePod(new Rect(x, y, pw, ph)); float qk = gl.width / PodGlass.width;
                    if (!broken) { var bq = BodyIn(gl); bq.y += Bob(0.85f, qk, i); CloneBodyArt(bq, 1, mid ? new Color(0.62f, 0.78f, 0.78f) : new Color(0.28f, 0.36f, 0.4f), false); }
                    PodFront(gl, broken ? 0 : 0.85f, broken, i);
                    string lab = broken ? "<color=#ff8a7a>#" + n + " · " + Loc.T("송출 중단") + "</color>" : (mid ? "<color=#f2c14e>#" : "<color=#4a5468>#") + n + "</color>";
                    Lbl(new Rect(x - 60, y + ph + 8, pw + 120, 22), lab, center);
                    if (!broken && !mid) Lbl(new Rect(x - 30, y + ph + 28, pw + 60, 20), "<size=11><color=#3a4458>" + Loc.T("대기") + "</color></size>", center);
                }
                if (t > CloneQueueLen - 0.15f) CastFill(new Color(1, 1, 1, (t - (CloneQueueLen - 0.15f)) / 0.15f * (SweepGame.FlashMul > 0 ? 0.5f : 0.15f)));   // 다가가는 컷
                return;
            }
            float u = queue ? t - CloneQueueLen : t;
            float cx = vw / 2, ph2 = 380, pw2 = ph2 / 2, py = 60;
            float pr = Mathf.Clamp01((u - 0.2f) / 2.2f);
            float fill = u < 0.2f ? 0.2f : u < 3.8f ? Mathf.Min(1, 0.2f + pr) : Mathf.Max(0, 1 - (u - 3.8f) / 0.8f);
            float step = Mathf.SmoothStep(0, 1, Mathf.Clamp01((u - 4.7f) / 0.7f));   // 걸어 나오기
            // 옆 장비 (흐르는 막대 · 다음 번호)
            float lx = cx - pw2 / 2 - 120, rx = cx + pw2 / 2 + 64;
            CastBox(new Rect(lx, py + 90, 56, 200), new Color(0.05f, 0.07f, 0.11f)); CastBox(new Rect(lx, py + 90, 56, 1), new Color(0.15f, 0.2f, 0.29f));
            for (int i = 0; i < 7; i++) CastBox(new Rect(lx + 10, py + 108 + i * 25, (Mathf.Sin(Time.unscaledTime * 3 + i) * 0.5f + 0.5f) * 36, 3), new Color(0.18f, 0.44f, 0.38f));
            CastBox(new Rect(rx, py + 90, 56, 200), new Color(0.05f, 0.07f, 0.11f)); CastBox(new Rect(rx, py + 90, 56, 1), new Color(0.15f, 0.2f, 0.29f));
            Lbl(new Rect(rx, py + 110, 56, 26), "<size=18><color=#f2c14e>#" + (no + 1) + "</color></size>", center);
            Lbl(new Rect(rx, py + 136, 56, 18), "<size=10><color=#8a90a0>" + Loc.T("대기") + "</color></size>", center);
            // 캡슐 · 몸 출력
            var gl2 = ClonePod(new Rect(cx - pw2 / 2, py, pw2, ph2)); float k2 = gl2.width / PodGlass.width;
            var body = BodyIn(gl2);
            bool eyes = u > 4.2f;
            if (step <= 0)
            {
                var bb = body; if (pr >= 1) bb.y += Bob(fill, k2, 0);
                CloneBodyArt(bb, pr, Submerged(fill), eyes);
                PodFront(gl2, fill, false, 0);
                if (pr > 0 && pr < 1) { float sy = body.y + body.height * (1 - pr); CastBox(new Rect(gl2.x, sy, gl2.width, 1), new Color(0.9f, 1f, 0.97f)); CastBox(new Rect(gl2.x, sy + 1, gl2.width, 2), new Color(0.37f, 0.88f, 0.72f, 0.45f)); }
            }
            else
            {   // 캡슐 앞으로 한 걸음 — 커지며 내려온다
                float sc = Mathf.Lerp(1, 1.3f, step); var b2 = new Rect(body.center.x - body.width * sc / 2, body.yMax + 70 * step - body.height * sc, body.width * sc, body.height * sc);
                PodFront(gl2, 0, false, 0);
                CloneBodyArt(b2, 1, Color.white, true);
            }
            Lbl(new Rect(cx - 150, py - 26, 300, 20), "<size=12><color=#8a90a0>" + Loc.T("복제 캡슐") + " · #" + no + "</color></size>", center);
            if (u > 0.2f && u < 2.5f) Lbl(new Rect(cx - 150, py + ph2 + 10, 300, 22), "<color=#5fe0b8>" + Loc.T("복제 중") + " " + Mathf.RoundToInt(pr * 100) + "%</color>", center);
            // 기록 이식 — 지난 번호들이 간 행성 (= 기록 보너스의 이유)
            if (u >= 2.4f && u < 4.7f)
            {
                float k = Mathf.Clamp01((u - 2.4f) / 1.2f), bw = 340, bx2 = cx - bw / 2, by2 = py + ph2 + 26;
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
