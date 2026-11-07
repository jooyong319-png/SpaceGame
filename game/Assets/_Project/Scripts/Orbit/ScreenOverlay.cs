using UnityEngine;

namespace SalvageRun.Orbit
{
    /// <summary>🖥 11-06 화면 전체 — 브라운관: 주사선 · 세로 RGB 줄 · 어두운 가장자리 · 위아래로 흐르는 밝은 띠 · 가벼운 깜빡임. HUD 까지 덮도록 맨 마지막에 그린다</summary>
    public class ScreenOverlay : MonoBehaviour
    {
        public static bool Off;   // 에디터 캡처용 — 전후 비교
        public static float ScanA = 0.3f, GrilleA = 0.16f, VigA = 0.78f, BandA = 0.09f;   // 11-07 사장님 「쉐이더 더 강하게」 (전 0.2 · 0.1 · 0.6 · 0.06)
        public static float ScanK = 1;   // 화면마다 — 글자가 많은 곳은 주사선을 줄인다 (GPT: 작은 글자 획이 끊긴다)
        Texture2D scan, grille, vig, band;

        void Build()
        {
            const HideFlags HF = HideFlags.HideAndDontSave;
            scan = new Texture2D(1, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HF };
            scan.SetPixels(new[] { new Color(0, 0, 0, 1), new Color(0, 0, 0, 0), new Color(0, 0, 0, 0) }); scan.Apply();
            grille = new Texture2D(3, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HF };
            grille.SetPixels(new[] { new Color(0.3f, 0, 0, 1), new Color(0, 0.25f, 0, 1), new Color(0, 0, 0.3f, 1) }); grille.Apply();
            const int W = 128, H = 72;
            vig = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HF };
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W * 2 - 1, v = (y + 0.5f) / H * 2 - 1, r = Mathf.Sqrt(u * u + v * v);
                    float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.85f, 1.42f, r));
                    px[y * W + x] = new Color(0, 0, 0, k);
                }
            vig.SetPixels(px); vig.Apply();
            band = new Texture2D(1, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HF };
            for (int y = 0; y < 32; y++) band.SetPixel(0, y, new Color(0.75f, 0.9f, 1f, Mathf.Sin((y + 0.5f) / 32f * Mathf.PI)));
            band.Apply();
        }

        void OnGUI()
        {
            GUI.depth = -1000;
            if (Off) return;
            if (Event.current.type != EventType.Repaint) return;
            if (scan == null || vig == null) Build();
            GUI.matrix = Matrix4x4.identity;
            int w = Screen.width, h = Screen.height, n = Mathf.Max(1, h / 720);   // 정수 칸 — 물결무늬 방지
            var full = new Rect(0, 0, w, h); float t = Time.unscaledTime, flick = 1 + 0.06f * Mathf.Sin(t * 47f) + 0.04f * Mathf.Sin(t * 13f);
            GUI.color = new Color(1, 1, 1, GrilleA * ScanK); GUI.DrawTextureWithTexCoords(full, grille, new Rect(0, 0, w / (3f * n), 1));
            GUI.color = new Color(1, 1, 1, ScanA * ScanK * flick); GUI.DrawTextureWithTexCoords(full, scan, new Rect(0, 0, 1, h / (3f * n)));
            float bh = h * 0.22f, by = Mathf.Repeat(t * 0.09f, 1.3f) * h - bh;
            GUI.color = new Color(1, 1, 1, BandA); GUI.DrawTexture(new Rect(0, by, w, bh), band);
            GUI.color = new Color(1, 1, 1, VigA); GUI.DrawTexture(full, vig);
            GUI.color = Color.white;
        }
    }
}
