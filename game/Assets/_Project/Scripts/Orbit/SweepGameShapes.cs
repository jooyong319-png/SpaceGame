using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // ⬜ 기본 도형 · 별 — 코드로 만드는 스프라이트 (09-28 나눔)
    public partial class SweepGame
    {
        // 🖱 09-29 사장님 「마우스 커서 문제」 1 · 2 — 출동 중에만:
        //    1) 커서를 게임 창 안에 가둔다 (모니터 둘이면 옆으로 넘어가 누름이 끊기고, 옆을 누르면 게임이 내려갔다)
        //    2) 윈도우 화살표 대신 작은 조준 커서 (점 + 얇은 고리) — 게임 조준경 안에 들어가 둘이 겹쳐 보이지 않게
        //    조종실 · 설정 창 · 다른 창으로 넘어갔을 때는 원래대로.
        static Texture2D runCursorTex;
        bool runCursorOn;
        void RunCursor()
        {
            bool want = sim != null && sim.R != null && !sim.R.over && hud != null && !hud.Blocking && !hud.settingsOpen && !hud.lobby && Application.isFocused;
            var lockWant = want ? CursorLockMode.Confined : CursorLockMode.None;
            if (Cursor.lockState != lockWant) Cursor.lockState = lockWant;
            if (want == runCursorOn) return;
            runCursorOn = want;
            if (want) { if (runCursorTex == null) runCursorTex = MakeRunCursor(); Cursor.SetCursor(runCursorTex, new Vector2(16, 16), CursorMode.Auto); }
            else Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }
        void OnDisable() { Cursor.lockState = CursorLockMode.None; Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto); runCursorOn = false; }
        static Texture2D MakeRunCursor()
        {   // 32×32 — 가운데 점(3px) · 반지름 6 고리 · 어두운 테두리로 어느 배경에서도 보이게
            const int N = 32; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[N * N]; var amber = new Color32(255, 223, 149, 255); var dark = new Color32(20, 14, 6, 220); var clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = x - 15.5f, dy = y - 15.5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color32 c = clear;
                    if (d <= 2.2f) c = amber; else if (d <= 3.3f) c = dark;                          // 점 + 테두리
                    else if (Mathf.Abs(d - 7f) <= 0.75f) c = amber; else if (Mathf.Abs(d - 7f) <= 1.7f) c = dark;   // 고리 + 테두리
                    px[y * N + x] = c;
                }
            t.SetPixels32(px); t.Apply(); return t;
        }
        // ───────────────────────────────── 그림 (단순한 도형)

        static float FullW(Sprite s) => s.rect.width / s.pixelsPerUnit;         // 🔴 애니메이션 크기는 판 전체(48×48) 기준 — bounds(첫 장 그림 테두리)로 재면 뒷장이 몇 배로 커졌다 (09-26 「공격할 때 너무 큰 게」)
        SpriteRenderer MakeAnim(Sprite s, Vector3 pos, float size, Color c, int order) { var sr = Make(s, pos, size, c, order); sr.transform.localScale = Vector3.one * size / Mathf.Max(0.01f, FullW(s)); return sr; }
        SpriteRenderer Make(Sprite s, Vector3 pos, float size, Color c, int order)
        {
            var go = new GameObject("v"); go.transform.SetParent(transform); go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.color = c; sr.sortingOrder = order;
            go.transform.localScale = Vector3.one * size / Mathf.Max(0.01f, s.bounds.size.x);
            return sr;
        }

        SpriteRenderer bgView;                                                          // 🌌 (옛) 통 배경 — 지금은 안 쓴다
        readonly List<(SpriteRenderer sr, Vector2 at, float par)> bgParts = new List<(SpriteRenderer, Vector2, float)>();   // 🌌 배경 조각 (성운 그림에서 잘라 낸 은하 · 구름)
        void Stars()
        {
            Sprite nb = null;                                                          // 픽셀랩 성운 배경은 09-24 사장님 「아쉽다」 → 되돌림 (ArtUnused/bg)
            // 조각만 골라 붙인다 (09-24 사장님 「필요한 부분만 뽑아서」) — (이름, 자리, 가로 크기, 밝기, 따라오는 정도)
            foreach (var (n, at, w, a, par) in new[] { ("galaxy_a", new Vector2(9.5f, 4.6f), 3.2f, 0.75f, 0.85f), ("galaxy_b", new Vector2(-10.5f, -3.8f), 3.8f, 0.6f, 0.85f), ("wisp_a", new Vector2(-5.5f, 3.2f), 7.5f, 0.32f, 0.9f), ("wisp_b", new Vector2(6.5f, -4.4f), 6.5f, 0.28f, 0.9f) })
            {
                var sp = Resources.Load<Sprite>("bgparts/" + n); if (sp == null) continue;
                var sr = Make(sp, at, w, new Color(1, 1, 1, a), -40); bgParts.Add((sr, at, par));
            }
            if (nb != null) bgView = Make(nb, Vector3.zero, 1f, new Color(0.42f, 0.42f, 0.5f), -50);   // 어둡게 — 쓰레기보다 뒤로
            var r = new System.Random(5);
            var star = Ring(8, 0f);
            for (int i = 0; i < 220; i++)
                Make(star, new Vector3((float)(r.NextDouble() * 24 - 12), (float)(r.NextDouble() * 12 - 6)), 0.04f + (float)r.NextDouble() * 0.03f, new Color(1, 1, 1, 0.08f + (float)r.NextDouble() * 0.3f), 0);
        }

        static Sprite Square()
        {
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
            var px = new Color32[64]; for (int i = 0; i < 64; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px); tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8); s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        /// <summary>❄ 육각 얼음 결정 — 흰 테두리 + 옅은 하늘색 속 (10-19 냉동선 시안 D)</summary>
        public static Sprite HexCrystal(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float c = (size - 1) * 0.5f, R = size * 0.5f;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float ax = Mathf.Abs(x - c) / R, ay = Mathf.Abs(y - c) / R;
                float d = Mathf.Max(ax, ax * 0.5f + ay * 0.866f);                      // 육각 거리 (꼭짓점이 옆)
                float edge = Mathf.Clamp01((1 - d) * size * 0.5f), rim = Mathf.Clamp01((d - 0.8f) * size * 0.5f);
                byte a = (byte)(255 * edge * Mathf.Lerp(0.42f, 1f, rim));
                px[y * size + x] = rim > 0.5f ? new Color32(255, 255, 255, a) : new Color32(170, 220, 255, a);
            }
            tex.SetPixels32(px); tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size); s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        /// <summary>💥 11-05 타격감 — 금 무늬 (1 · 2 · 3단계). 흰 픽셀 · 그릴 때 어두운 색을 입힌다</summary>
        public static Sprite Crack(int stage)
        {
            const int N = 24; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N]; var rnd = new System.Random(7);
            int arms = stage == 1 ? 2 : stage == 2 ? 4 : 6; int len = stage == 1 ? 5 : stage == 2 ? 7 : 9;
            for (int a = 0; a < arms; a++)
            {
                double ang = a * System.Math.PI * 2 / arms + rnd.NextDouble() * 0.8; double x = N / 2, y = N / 2;
                int al = a == 0 ? len + 3 : len;   // 대표 금 하나는 길게 (GPT 11-05)
                for (int st = 0; st < al; st++)
                {
                    ang += (rnd.NextDouble() - 0.5) * 0.9; x += System.Math.Cos(ang); y += System.Math.Sin(ang);
                    int ix = (int)System.Math.Round(x), iy = (int)System.Math.Round(y); if (ix < 0 || iy < 0 || ix >= N || iy >= N) break;
                    px[iy * N + ix] = new Color32(255, 255, 255, 255);
                    if (stage == 3 && st == len / 2) { double b = ang + 1.1; double bx = x, by = y; for (int q = 0; q < 3; q++) { bx += System.Math.Cos(b); by += System.Math.Sin(b); int jx = (int)System.Math.Round(bx), jy = (int)System.Math.Round(by); if (jx >= 0 && jy >= 0 && jx < N && jy < N) px[jy * N + jx] = new Color32(255, 255, 255, 255); } }
                }
            }
            var ol = (Color32[])px.Clone();   // 짙은 테두리 1px — 흰 물체 위에서 밝은 금이 묻히지 않게
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                if (px[y * N + x].a > 0) continue;
                bool near = (x > 0 && px[y * N + x - 1].a == 255) || (x < N - 1 && px[y * N + x + 1].a == 255) || (y > 0 && px[(y - 1) * N + x].a == 255) || (y < N - 1 && px[(y + 1) * N + x].a == 255);
                if (near) ol[y * N + x] = new Color32(40, 28, 24, 210);
            }
            tex.SetPixels32(ol); tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N); s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }
        public static Sprite Ring(int size, float inner)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float c = (size - 1) * 0.5f, R = size * 0.5f;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / R;
                float a = Mathf.Min(Mathf.Clamp01((1 - r) * size * 0.5f), inner <= 0 ? 1 : Mathf.Clamp01((r - inner) * size * 0.5f));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * a));
            }
            tex.SetPixels32(px); tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size); s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        static Sprite Glow(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float c = (size - 1) * 0.5f, R = size * 0.5f;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / R;
                float gl = Mathf.Clamp01(1 - r); gl = gl * gl;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * gl));
            }
            tex.SetPixels32(px); tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size); s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }
    }
}
