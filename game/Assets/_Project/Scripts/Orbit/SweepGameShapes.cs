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
        static Texture2D mapCursorTex;
        bool runCursorOn, mapCursorOn;
        void RunCursor()
        {
            bool want = sim != null && sim.R != null && !sim.R.over && hud != null && !hud.Blocking && !hud.settingsOpen && !hud.lobby && Application.isFocused;
            bool map = !want && hud != null && hud.PlanetMapActive && Application.isFocused;
            var lockWant = want ? CursorLockMode.Confined : CursorLockMode.None;
            if (Cursor.lockState != lockWant) Cursor.lockState = lockWant;
            if (want == runCursorOn && map == mapCursorOn) return;
            runCursorOn = want; mapCursorOn = map;
            if (want) { if (runCursorTex == null) runCursorTex = MakeRunCursor(); Cursor.SetCursor(runCursorTex, new Vector2(16, 16), CursorMode.Auto); }
            else if (map) { if (mapCursorTex == null) mapCursorTex = MakeMapCursor(); Cursor.SetCursor(mapCursorTex, new Vector2(3, 3), CursorMode.Auto); }
            else Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }
        void OnDisable() { StopHoleLens(); Cursor.lockState = CursorLockMode.None; Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto); runCursorOn = mapCursorOn = false; }
        static Texture2D MakeMapCursor()
        {
            const int n = 32;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[n * n];
            // Compact arrow, one-pixel dark edge, no halo. Coordinates here start at top-left.
            bool Inside(int x, int y) => x >= 3 && y >= 3 && y <= 21 && x <= 3 + (y - 3) * .58f && (y <= 17 || x <= 7);
            for (int y = 2; y <= 22; y++) for (int x = 2; x <= 15; x++)
            {
                bool inside = Inside(x, y), edge = Inside(x - 1, y) || Inside(x + 1, y) || Inside(x, y - 1) || Inside(x, y + 1);
                if (inside || edge) pixels[(n - 1 - y) * n + x] = inside ? new Color32(225, 234, 244, 255) : new Color32(12, 20, 30, 255);
            }
            t.SetPixels32(pixels); t.Apply(); return t;
        }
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
            // Stars, orbit tracks, planets and tether lines share the scenery pass.
            if (order >= -50 && order < 10) go.layer = sceneryLayer;
            go.transform.localScale = Vector3.one * size / Mathf.Max(0.01f, s.bounds.size.x);
            return sr;
        }

        SpriteRenderer bgView;                                                          // 🌌 (옛) 통 배경 — 지금은 안 쓴다
        readonly List<(SpriteRenderer sr, Vector2 at, float par, float alpha, bool galaxy)> bgParts = new();   // 🌌 배경 조각 (성운 그림에서 잘라 낸 은하 · 구름)
        readonly List<(SpriteRenderer sr, Vector3 at, float par, Color tint)> stars = new();
        bool starsCruising;
        int detailedSky = -1;
        // Stage the small existing galaxies against the new cloud banks, outside the aim area.
        void SetSkyDetails(int id)
        {
            if (id == detailedSky) return;
            detailedSky = id;
            for(int i=0;i<bgParts.Count;i++)
            {
                var part=bgParts[i];
                bool left=part.at.x<0;
                part.sr.enabled=id!=SweepSim.Mobius && (!part.galaxy || (id%3==0 ? left : id%3==1 && !left));
                if(!part.sr.enabled)continue;
                var c=part.sr.color;
                c.a=part.alpha*(part.galaxy?.79f:.34f);
                part.sr.color=c;
                part.sr.transform.rotation=Quaternion.Euler(0,0,(id*41+i*107)%125-60);
            }
        }

        void UpdateStars()
        {
            bool on = PerspectiveOn;
            float zoom = Mathf.Max(1f, cam.orthographicSize / 6f);
            var c = hud?.Cruise;
            bool moving = c != null && c.Motion > 0;
            bool distant=moving && sim.DisplayOrbit==SweepSim.OrbitOrder[SweepSim.OrbitOrder.Length-1];
            float unit=cam.orthographicSize/300f;
            var cameraAt = cam.transform.position; cameraAt.z=0;
            foreach (var s in stars)
            {
                if (!moving)
                {
                    if (starsCruising) s.sr.color=s.tint;
                    s.sr.transform.position=on ? s.at*Mathf.Lerp(1f,zoom,1f-s.par)+cameraAt*s.par : s.at;
                    continue;
                }
                float speed=!on ? 4 : s.par>.85f ? 2.1f : s.par>.7f ? 9 : 28;
                if (on&&distant) speed*=s.par>.85f?1.8f:.68f;
                float x=Mathf.Repeat(s.at.x*31+372-c.Passage*speed,744)-372;
                float y=s.at.y*26+150;
                float depth=on ? 1-s.par : .2f;
                s.sr.transform.position=cameraAt+new Vector3(x-c.Offset.x*depth,y-c.Offset.y*depth)*unit;
                Color ink=s.tint;
                ink.a=Mathf.Lerp(ink.a,.16f+ink.a*1.7f+depth*.34f,c.Motion);
                s.sr.color=ink;
            }
            starsCruising=moving;
        }
        void Stars()
        {
            Sprite nb = null;                                                          // 픽셀랩 성운 배경은 09-24 사장님 「아쉽다」 → 되돌림 (ArtUnused/bg)
            // 조각만 골라 붙인다 (09-24 사장님 「필요한 부분만 뽑아서」) — (이름, 자리, 가로 크기, 밝기, 따라오는 정도)
            foreach (var (n, at, w, a, par) in new[] { ("galaxy_a", new Vector2(9.5f, 4.6f), 3.2f, 0.75f, 0.85f), ("galaxy_b", new Vector2(-10.5f, -3.8f), 3.8f, 0.6f, 0.85f), ("wisp_a", new Vector2(-5.5f, 3.2f), 7.5f, 0.32f, 0.9f), ("wisp_b", new Vector2(6.5f, -4.4f), 6.5f, 0.28f, 0.9f) })
            {
                var sp = Resources.Load<Sprite>("bgparts/" + n); if (sp == null) continue;
                var sr = Make(sp, at, w, new Color(1, 1, 1, a), -40); bgParts.Add((sr, at, par, a, n.StartsWith("galaxy")));
            }
            if (nb != null) bgView = Make(nb, Vector3.zero, 1f, new Color(0.42f, 0.42f, 0.5f), -50);   // 어둡게 — 쓰레기보다 뒤로
            var r = new System.Random(5);
            var star = Ring(8, 0f);
            for (int i = 0; i < 220; i++)
            {
                var p = new Vector3((float)(r.NextDouble() * 24 - 12), (float)(r.NextDouble() * 12 - 6));
                var sr = Make(star, p, 0.035f + (float)r.NextDouble() * 0.025f, new Color(1, 1, 1, 0.035f + (float)r.NextDouble() * 0.13f), -39);
                stars.Add((sr, p, i % 3 == 0 ? 0.55f : i % 3 == 1 ? 0.75f : 0.92f, sr.color));
            }
        }

        static Sprite Square()
        {
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
            var px = new Color32[64]; for (int i = 0; i < 64; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px); tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8); s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        /// <summary>점선 고리 · 다각형 고리 (11-22 사장님 「원형 다 · 점선이 나은 듯」 · mode 1 점선 · 2 다각형 · n = 점선 수 · 변 수)</summary>
        public static Sprite ShapeRing(int size, float inner, float outer, int mode, int n)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float c = (size - 1) * 0.5f, R = size * 0.5f, seg = 6.2832f / n;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float dx = x - c, dy = y - c, r = Mathf.Sqrt(dx * dx + dy * dy) / R, th = Mathf.Atan2(dy, dx) + 3.1416f;
                if (mode == 2) { float k = Mathf.Repeat(th, seg) - seg / 2; r = r * Mathf.Cos(k) / Mathf.Cos(seg / 2); }   // 다각형 거리
                float a = Mathf.Min(Mathf.Clamp01((outer - r) * size * 0.5f), Mathf.Clamp01((r - inner) * size * 0.5f));
                if (mode == 1 && Mathf.Repeat(th / 6.2832f * n, 1f) > 0.5f) a = 0;   // 점선
                px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * a));
            }
            tex.SetPixels32(px); tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size); s.hideFlags = HideFlags.HideAndDontSave;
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
