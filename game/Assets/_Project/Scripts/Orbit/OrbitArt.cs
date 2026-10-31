using UnityEngine;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 🔴 궤도 청소부 전용 도트 (2026-09-22). 사장님: *"함선들이나 쓰레기 생김새도 좀 바꿔도 될것같기도해 너무 안 어울린달까"*
    /// 그전 그림은 옛 게임(액션 파밍)의 PixelArt 를 빌려 쓰고 있었다.
    ///
    /// 색은 셋으로 가른다 — 한눈에 누구 것인지 읽히게 (Wiki_gm game-feel 「색은 정보다」):
    ///   · 우리 것 (드론 · 시설)  밝은 선체 + 🟠 호박색 불빛
    ///   · 쓰레기                  차가운 회색 · 부서진 태양판 · 녹슨 조각. 불빛이 없다
    ///   · 남의 위성               옅은 파랑
    /// 전부 코드로 찍는다. 텍스처는 HideAndDontSave (Wiki_gm unity.md).
    /// </summary>
    public static class OrbitArt
    {
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static readonly Color32 Line = new Color32(28, 32, 42, 255);
        static readonly Color32 HullL = new Color32(214, 220, 228, 255);
        static readonly Color32 HullM = new Color32(150, 158, 172, 255);
        static readonly Color32 HullD = new Color32(96, 104, 118, 255);
        static readonly Color32 Amber = new Color32(255, 196, 80, 255);
        static readonly Color32 AmberHi = new Color32(255, 236, 170, 255);
        static readonly Color32 Solar = new Color32(58, 98, 170, 255);
        static readonly Color32 SolarHi = new Color32(104, 150, 220, 255);
        static readonly Color32 JunkL = new Color32(150, 154, 160, 255);
        static readonly Color32 JunkM = new Color32(112, 116, 124, 255);
        static readonly Color32 JunkD = new Color32(76, 80, 88, 255);
        static readonly Color32 Rust = new Color32(132, 100, 80, 255);
        static readonly Color32 Foil = new Color32(170, 150, 96, 255);
        static readonly Color32 DeadPanel = new Color32(52, 70, 104, 255);

        // ───────────────────────────────── 캔버스

        sealed class C
        {
            public readonly int w, h;
            public readonly Color32[] px;
            public C(int w, int h) { this.w = w; this.h = h; px = new Color32[w * h]; }
            public void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < w && y < h) px[y * w + x] = c; }
            public void R(int x, int y, int rw, int rh, Color32 c) { for (int j = 0; j < rh; j++) for (int i = 0; i < rw; i++) P(x + i, y + j, c); }
            public void Disc(float cx, float cy, float r, Color32 c)
            {
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                    if ((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy) <= r * r) P(x, y, c);
            }
            public void L(int x0, int y0, int x1, int y1, Color32 c)
            {
                int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, e = dx + dy;
                while (true) { P(x0, y0, c); if (x0 == x1 && y0 == y1) break; int e2 = 2 * e; if (e2 >= dy) { e += dy; x0 += sx; } if (e2 <= dx) { e += dx; y0 += sy; } }
            }
            /// <summary>솔라 패널 — 격자 줄이 있어야 태양판으로 읽힌다.</summary>
            public void Panel(int x, int y, int pw, int ph, Color32 a, Color32 b)
            {
                R(x, y, pw, ph, a);
                for (int i = x + 2; i < x + pw; i += 3) for (int j = y; j < y + ph; j++) P(i, j, b);
            }
            /// <summary>1픽셀 어두운 테두리 — 작은 그림이 배경에 안 묻히게.</summary>
            public C Outline()
            {
                var src = (Color32[])px.Clone();
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    if (src[y * w + x].a != 0) continue;
                    bool near = false;
                    for (int k = 0; k < 4 && !near; k++)
                    {
                        int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (nx >= 0 && ny >= 0 && nx < w && ny < h && src[ny * w + nx].a != 0) near = true;
                    }
                    if (near) px[y * w + x] = Line;
                }
                return this;
            }
            public Sprite Sprite()
            {
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                t.SetPixels32(px); t.Apply();
                var s = UnityEngine.Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Mathf.Max(w, h));
                s.hideFlags = HideFlags.HideAndDontSave;
                return s;
            }
        }

        // ───────────────────────────────── 우리 것 — 호박색 불빛

        /// <summary>청소 드론 — 둥근 몸통 · 앞으로 벌린 집게 두 개 · 호박색 눈. 오른쪽을 본다.</summary>
        public static Sprite Drone()
        {
            var c = new C(13, 13);
            c.Disc(5.5f, 6.5f, 3.6f, HullL);
            c.Disc(5.5f, 6.5f, 2.2f, HullM);
            c.R(5, 6, 2, 2, Amber); c.P(5, 7, AmberHi);
            // 집게
            c.L(8, 9, 11, 10, HullM); c.L(11, 10, 12, 9, HullD);
            c.L(8, 4, 11, 3, HullM); c.L(11, 3, 12, 4, HullD);
            // 뒤 추진구
            c.R(1, 6, 1, 2, Amber);
            return c.Outline().Sprite();
        }

        // ───────────────────────────────── 쓰레기 — 불빛이 없다

        /// <summary>쓰레기 조각 여섯 가지. 전부 차갑고 불빛이 없다.</summary>
        public static Sprite[] Debris()
        {
            var list = new Sprite[6];
            C c;
            c = new C(8, 8); c.R(1, 2, 5, 3, JunkL); c.R(3, 5, 3, 2, JunkM); c.P(5, 2, JunkD); list[0] = c.Outline().Sprite();           // 휜 판
            c = new C(8, 8); c.Panel(1, 1, 5, 4, DeadPanel, Solar); c.P(5, 5, Clear); c.P(1, 4, Clear); list[1] = c.Outline().Sprite();   // 태양판 조각
            c = new C(9, 7); c.R(1, 1, 6, 4, JunkM); c.R(3, 1, 1, 4, JunkD); c.R(7, 2, 1, 2, JunkD); list[2] = c.Outline().Sprite();      // 로켓 동체 조각
            c = new C(8, 8); c.L(1, 1, 6, 3, Rust); c.L(1, 2, 5, 5, Rust); c.P(2, 5, JunkM); list[3] = c.Outline().Sprite();               // 녹슨 틀
            c = new C(7, 7); c.R(1, 1, 4, 3, Foil); c.P(4, 4, Foil); c.P(2, 4, JunkM); list[4] = c.Outline().Sprite();                     // 찢어진 단열재
            c = new C(7, 7); c.R(1, 1, 3, 3, JunkL); c.L(4, 4, 5, 5, JunkD); list[5] = c.Outline().Sprite();                               // 작은 상자 · 부러진 안테나
            return list;
        }

        /// <summary>죽은 위성 — 불 꺼진 몸통 · 한쪽 태양판은 부러졌다.</summary>
        public static Sprite DeadSat()
        {
            var c = new C(20, 14);
            c.R(8, 4, 5, 6, JunkM); c.R(8, 4, 5, 2, JunkL);
            c.Panel(1, 5, 7, 4, DeadPanel, Solar);
            c.Panel(13, 6, 3, 4, DeadPanel, Solar); c.L(16, 9, 18, 12, DeadPanel);
            c.L(10, 10, 12, 13, JunkD);
            return c.Outline().Sprite();
        }

        /// <summary>큰 우주선 잔해 — 몸통이 찢겨 있다. 여러 번 두드려야 깨진다.</summary>
        public static Sprite BigWreck()
        {
            var c = new C(32, 16);
            c.R(2, 4, 22, 8, JunkM); c.R(2, 4, 22, 2, JunkL); c.R(2, 10, 22, 2, JunkD);
            for (int x = 5; x < 20; x += 4) c.R(x, 7, 2, 2, Line);
            // 찢어진 뒤꽁무니
            for (int y = 4; y < 12; y++) c.R(24, y, (y * 7) % 5 + 1, 1, JunkM);
            c.L(28, 4, 31, 1, JunkD); c.L(27, 12, 30, 15, Rust);
            c.R(0, 6, 2, 4, JunkD);
            c.Panel(8, 12, 8, 3, DeadPanel, Solar);
            return c.Outline().Sprite();
        }
    }
}
