using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        sealed class NovaView
        {
            public NovaStar star;
            public SpriteRenderer core, art;
            public SpriteRenderer[] rays = new SpriteRenderer[4];
            public SpriteRenderer[] range = new SpriteRenderer[24];
            public SpriteRenderer[] brackets = new SpriteRenderer[8];
            public float born, pulse;
        }

        sealed class NovaBlastView
        {
            public SpriteRenderer[] outer = new SpriteRenderer[8];
            public SpriteRenderer[] inner = new SpriteRenderer[8];
            public Vector3 at;
            public float radius, age;
        }

        static VfxSheet VNovaS => Sheet("vfx_nova_s", 10, true);   // 11-29 PixelLab 별 세 단계 (먹은 만큼 큰 그림으로 바꿔 끼움)
        static VfxSheet VNovaM => Sheet("vfx_nova_m", 10, true);
        static VfxSheet VNovaL => Sheet("vfx_nova_l", 10, true);
        /// <summary>그림 1칸 = 1080 화면 기준 2px — 늘이거나 줄이지 않는다 (11-29 사장님 「픽셀 수가 달라져서 아쉽다」)</summary>
        float NovaArtPx => (cam != null ? cam.orthographicSize : OrthoBase) * 4f / 1080f;   // 임시값: 2px
        static VfxSheet VNovaBlast => Sheet("vfx_nova_blast", 14);   // 고리 폭발 (PixelLab · 빈 끝 두 장 잘라 냄)
        readonly List<NovaView> novaBody = new List<NovaView>();
        readonly List<NovaBlastView> novaBlasts = new List<NovaBlastView>();
        static readonly Color NovaGold = new Color(1f, 0.76f, 0.28f, 1f);
        static readonly Color NovaWhite = new Color(1f, 0.98f, 0.85f, 1f);

        SpriteRenderer NovaPixel(int order)
        {
            return Make(pixel, Vector3.zero, 0.02f, NovaGold, order);
        }

        void NovaSegment(SpriteRenderer sr, Vector3 a, Vector3 b, float width, Color color)
        {
            var d = b - a;
            sr.enabled = color.a > 0 && d.sqrMagnitude > 0.000001f;
            if (!sr.enabled) return;
            sr.transform.position = (a + b) * 0.5f;
            sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            sr.transform.localScale = new Vector3(d.magnitude / pixel.bounds.size.x, width / pixel.bounds.size.y, 1);
            sr.color = color;
        }

        NovaView NovaBodyFor(NovaStar star)
        {
            foreach (var v in novaBody) if (v.star == star) return v;
            NovaView view = null;
            foreach (var v in novaBody) if (v.star == null) { view = v; break; }
            if (view == null)
            {
                view = new NovaView { core = NovaPixel(120) };
                view.core.sprite = square;
                for (int i = 0; i < 4; i++) view.rays[i] = NovaPixel(119);
                for (int i = 0; i < 24; i++) view.range[i] = NovaPixel(114);
                for (int i = 0; i < 8; i++) view.brackets[i] = NovaPixel(118);
                novaBody.Add(view);
            }
            view.star = star;
            view.born = Time.time;
            view.pulse = -10f;
            return view;
        }

        void DrawNova()
        {
            var run = sim.R;
            foreach (var v in novaBody)
            {
                if (v.star != null && run != null && !run.over && run.novas.Contains(v.star)) continue;
                v.star = null;
                v.core.enabled = false; if (v.art != null) v.art.enabled = false;
                foreach (var sr in v.rays) sr.enabled = false;
                foreach (var sr in v.range) sr.enabled = false;
                foreach (var sr in v.brackets) sr.enabled = false;
            }
            if (run == null || run.over) return;
            foreach (var star in run.novas)
            {
                var v = NovaBodyFor(star);
                Vector3 c = PxToWorld(star.x, star.y);
                float depth = DepthAt(star.y);
                float intro = Mathf.Clamp01((Time.time - v.born) / 0.25f);   // 임시값: 생성 빛살 전개 0.25초
                float pulse = Mathf.Max(0, 1f - (Time.time - v.pulse) / 0.18f);   // 임시값: 흡수 후 0.18초 펄스
                float radius = (0.28f + Mathf.Min(star.eaten, 30) * 0.019f) * depth * (1f + pulse * 0.24f) * OrthoBase / 6f;   // 임시값: 0→30개 빛살 반경 약 3배, 펄스 24%
                float core = (0.15f + Mathf.Min(star.eaten, 30) * 0.01f) * depth * (1f + pulse * 0.24f) * OrthoBase / 6f;   // 임시값: 흰 심 지름 0.15→0.45
                bool warning = star.t < 1;
                float speed = warning ? 150f : 24f;   // 임시값: 마지막 1초 회전 24→150도/초
                float phase = Time.time * speed * Mathf.Deg2Rad;
                float blink = warning ? (Mathf.Sin(Time.time * 22f) > 0 ? 1f : 0.45f) : 1f;   // 임시값: 마지막 1초 22Hz 깜빡임
                var ls = star.eaten < 8 ? VNovaS : star.eaten < 18 ? VNovaM : VNovaL;   // 임시값: 8 · 18개에서 한 단계씩
                if (ls != null)
                {   // PixelLab 별 — 원래 픽셀 그대로 그리고 크기는 그림 세 장으로
                    if (v.art == null) { var go = new GameObject("nova"); go.transform.SetParent(transform); v.art = go.AddComponent<SpriteRenderer>(); v.art.sortingOrder = 119; }
                    v.art.enabled = true; v.art.sprite = ls.f[(int)(Time.time * ls.fps) % ls.f.Length];
                    v.art.transform.position = c; v.art.transform.localScale = Vector3.one * (ls.cellW * 100f * NovaArtPx) / Mathf.Max(0.001f, ls.cellW);   // 원래 픽셀 그대로
                    v.art.color = new Color(1f, 1f, 1f, blink);
                    v.core.enabled = false; foreach (var sr in v.rays) sr.enabled = false;
                }
                else
                {
                v.core.enabled = true;
                v.core.transform.position = c;
                v.core.transform.localScale = Vector3.one * core / square.bounds.size.x;
                v.core.transform.rotation = Quaternion.Euler(0, 0, 45f + Time.time * 8f);
                v.core.color = new Color(1f, 0.98f, 0.85f, blink);
                for (int i = 0; i < 4; i++)
                {
                    float a = phase + i * Mathf.PI * 0.5f;
                    Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    NovaSegment(v.rays[i], c + dir * core * 0.52f, c + dir * radius * intro, 0.034f * depth * OrthoBase / 6f, new Color(1f, 0.76f, 0.28f, blink));   // 임시값: 빛살 두께 0.034
                }
                }
                foreach (var sr in v.range) sr.enabled = false;   // 11-29 사장님 「테두리 팔각형 어색」 — 먹는 범위 점선 고리 없앰
                if (ls == null) {
                float eat = (float)star.eatR / PxPerUnit * depth;
                for (int side = 0; side < 8; side++)
                {
                    float a = (side + 0.5f) * Mathf.PI * 0.25f;
                    float b = (side + 1.5f) * Mathf.PI * 0.25f;
                    Vector3 p = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * eat;
                    Vector3 q = c + new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0) * eat;
                    for (int dash = 0; dash < 3; dash++)
                    {
                        float u = (dash + 0.12f) / 3f, w = (dash + 0.62f) / 3f;
                        NovaSegment(v.range[side * 3 + dash], Vector3.Lerp(p, q, u), Vector3.Lerp(p, q, w), 1f / PxPerUnit, new Color(1f, 0.72f, 0.3f, 0.6f));   // 임시값: 먹는 범위 1px 점선, 불투명도 60%
                    }
                }
                }   // 코드 별(그림 없을 때)만 범위 고리
                {   // 11-29 사장님 「눈에 잘 보이게 테두리」 — 먹는 범위를 모서리 꺾쇠 넷으로 (도형 테두리 대신) · 생길 때 크게 떴다 좁혀 잠김 · 먹으면 밝게 · 곧 터지면 깜빡
                    float ex = (float)star.eatR / PxPerUnit * depth, ey = ex * (float)SweepSim.Tilt;   // 먹는 범위 (위아래는 궤도판 기울기만큼 납작)
                    float k = 1.6f - 0.6f * intro, len = 0.28f, w = 2f * NovaArtPx;   // 임시값: 꺾쇠 길이 28% · 굵기 그림 2칸
                    float a = Mathf.Min(1f, 0.55f + pulse * 0.45f) * blink;   // 임시값: 평소 55% · 먹을 때 100%
                    Color bc = Color.Lerp(new Color(1f, 0.76f, 0.28f, a), new Color(1f, 0.97f, 0.85f, a), pulse);
                    for (int i = 0; i < 4; i++)
                    {
                        float sx = i % 2 == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f;
                        Vector3 corner = c + new Vector3(sx * ex * k, sy * ey * k, 0);
                        NovaSegment(v.brackets[i * 2], corner, corner - new Vector3(sx * ex * len, 0, 0), w, bc);
                        NovaSegment(v.brackets[i * 2 + 1], corner, corner - new Vector3(0, sy * ey * len, 0), w, bc);
                    }
                }
            }
        }

        void NovaEvent(SwEvent e, Vector3 at)
        {
            if (e.k == 0) return;
            if (e.k == 1)
            {
                double eatR = 200;
                if (sim.R != null)
                    foreach (var star in sim.R.novas)
                        if (System.Math.Abs(star.x - e.x) < 1 && System.Math.Abs(star.y - e.y) < 1) { NovaBodyFor(star).pulse = Time.time; eatR = star.eatR; }
                foreach (var next in sim.Events)
                {
                    if (next.kind != SwEv.Broke) continue;
                    double dx = next.x - e.x, dy = (next.y - e.y) / SweepSim.Tilt;
                    if (dx * dx + dy * dy > eatR * eatR) continue;
                    var from = PxToWorld(next.x, next.y);
                    var line = Add(pixel, from, 0.02f, NovaGold, 9, 0.2f);
                    line.a = from; line.b = at; line.size = 0.03f * DepthAt(e.y); line.v.z = 1f; line.sr.sortingOrder = 121;   // 임시값: 흡입 0.15초 + 소멸 0.05초, 선 0.03
                    break;
                }
                return;
            }
            if (e.k != 2) return;
            float depth = DepthAt(e.y);
            float radius = (float)e.v / PxPerUnit * depth;
            var bs = VNovaBlast;
            if (bs != null)
            {   // PixelLab 폭발 — 섬광 · 빛살 · 네모 조각이 다 들어 있어 코드 고리는 안 그림
                PlayVfx(bs, at, bs.cellW * 100f * NovaArtPx, 117, 0, 3);   // 원래 픽셀 그대로 (11-29 「픽셀 수가 달라져서」)
                shake = Mathf.Max(shake, 0.045f + Mathf.Min(30, (float)e.x2) * 0.003f);   // 임시값: 흔들림 0.045→0.135
                OrbitSfx.Play("blast", 0.45f, 0.05f);
                return;
            }
            NovaBlastView blast = null;
            foreach (var v in novaBlasts) if (v.age >= 0.52f) { blast = v; break; }
            if (blast == null && novaBlasts.Count < 8)   // 임시값: 동시 폭발 렌더러 최대 8벌
            {
                blast = new NovaBlastView();
                for (int i = 0; i < 8; i++) { blast.outer[i] = NovaPixel(117); blast.inner[i] = NovaPixel(116); }
                novaBlasts.Add(blast);
            }
            if (blast != null) { blast.at = at; blast.radius = radius; blast.age = 0; }
            float flashR = Mathf.Min(radius * 0.7f, (0.55f + (float)e.x2 * 0.012f) * depth * OrthoBase / 6f);   // 임시값: 섬광 길이, 먹은 수에 따라 증가
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                Vector3 tip = at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * flashR;
                HLine(at, tip, 0.075f * depth, NovaWhite, 0.06f, 0, 122);   // 임시값: 흰 각진 섬광 0.06초
                var piece = Add(square, at + (tip - at) * 0.4f, 0.065f * depth, i % 2 == 0 ? NovaWhite : NovaGold, 0, 0.38f);
                piece.v = (tip - at).normalized * (2.5f + (float)e.x2 * 0.04f) * depth;
                piece.sr.sortingOrder = 118;   // 임시값: 네모 파편 8개, 수명 0.38초
            }
            var core = Add(square, at, 0.25f * depth, NovaWhite, 7, 0.06f);
            core.sr.sortingOrder = 123;   // 임시값: 흰 심 섬광 지름 0.25
            shake = Mathf.Max(shake, 0.045f + Mathf.Min(30, (float)e.x2) * 0.003f);   // 임시값: 흔들림 0.045→0.135
            OrbitSfx.Play("blast", 0.45f, 0.05f);
        }

        void UpdateNovaBlasts(float dt)
        {
            foreach (var blast in novaBlasts)
            {
                blast.age += dt;
                bool live = blast.age < 0.52f;
                for (int i = 0; i < 8; i++) { blast.outer[i].enabled = live; blast.inner[i].enabled = live && blast.age >= 0.06f; }
                if (!live) continue;
                float u = Mathf.Clamp01(blast.age / 0.42f);   // 임시값: 바깥 고리 0.42초 확장
                float innerU = Mathf.Clamp01((blast.age - 0.06f) / 0.42f);   // 임시값: 안쪽 고리 0.06초 지연
                NovaOctagon(blast.outer, blast.at, blast.radius * Mathf.Lerp(0.12f, 1f, 1f - (1f - u) * (1f - u)), Mathf.Lerp(0.13f, 0.018f, u), new Color(1f, 0.75f, 0.26f, 1f - u));   // 임시값: 두께 0.13→0.018
                if (blast.age >= 0.06f) NovaOctagon(blast.inner, blast.at, blast.radius * 0.75f * Mathf.Lerp(0.1f, 1f, innerU), 0.022f, new Color(1f, 0.96f, 0.7f, 0.85f * (1f - innerU)));   // 임시값: 안쪽 반경 75%, 두께 0.022
            }
        }

        void NovaOctagon(SpriteRenderer[] lines, Vector3 at, float radius, float width, Color color)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 0.25f, b = (i + 1.5f) * Mathf.PI * 0.25f;
                Vector3 p = at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius;
                Vector3 q = at + new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0) * radius;
                NovaSegment(lines[i], p, q, width, color);
            }
        }
    }
}
