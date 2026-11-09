using UnityEngine;

namespace SalvageRun.Orbit
{
    /// <summary>🖥 11-06 화면 전체 — 브라운관: 주사선 · 세로 RGB 줄 · 어두운 가장자리 · 위아래로 흐르는 밝은 띠 · 가벼운 깜빡임. HUD 까지 덮도록 맨 마지막에 그린다</summary>
    public class ScreenOverlay : MonoBehaviour
    {
        public static bool Off;   // 에디터 캡처용 — 전후 비교
        public static float ScanA = 0.3f, GrilleA = 0.16f, VigA = 0.78f, BandA = 0.09f;   // 11-07 사장님 「쉐이더 더 강하게」 (전 0.2 · 0.1 · 0.6 · 0.06)
        public static float ScanK = 1;   // 화면마다 — 글자가 많은 곳은 주사선을 줄인다 (GPT: 작은 글자 획이 끊긴다)
        public static float CalmK = 0.3f;   // 🖥 11-09 사장님 승인 (GPT 평가 「글자 위 CRT 가 작은 글자를 가린다」) — 대사창 · 칸 설명 판 안쪽만 주사선 · RGB 줄을 이만큼
        static Rect calm; static int calmFrame = -1;
        /// <summary>이번 프레임에 글자 판이 있는 자리 (GUI 좌표 그대로 — 화면 좌표로 바꿔 둔다). 판 하나만 · 마지막에 부른 것</summary>
        public static void CalmHere(Rect guiRect) { Vector2 a = GUIUtility.GUIToScreenPoint(guiRect.min), b = GUIUtility.GUIToScreenPoint(guiRect.max); calm = Rect.MinMaxRect(a.x, a.y, b.x, b.y); calmFrame = Time.frameCount; }   // 11-10 GUIToScreenRect 는 크기에 배율을 안 곱해 판 윗부분만 약해졌다 (대사창 · 칸 설명 판도) → 두 모서리로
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
            bool calmOn = calmFrame == Time.frameCount && calm.width > 4 && calm.height > 4;
            var c = calmOn ? Rect.MinMaxRect(Mathf.Max(0, calm.xMin), Mathf.Max(0, calm.yMin), Mathf.Min(w, calm.xMax), Mathf.Min(h, calm.yMax)) : Rect.zero;
            void Lines(float k)
            {   // 주사선 · RGB 줄 — 글자 판이 있으면 판 바깥 넷 + 판 안쪽(약하게)으로 나눠 그린다 · 무늬는 화면 전체 기준이라 이음매가 없다
                if (!calmOn) { Piece(full, k); return; }
                Piece(new Rect(0, 0, w, c.yMin), k); Piece(new Rect(0, c.yMax, w, h - c.yMax), k);
                Piece(new Rect(0, c.yMin, c.xMin, c.height), k); Piece(new Rect(c.xMax, c.yMin, w - c.xMax, c.height), k);
                Piece(c, k * CalmK);
            }
            void Piece(Rect r, float k)
            {
                if (r.width <= 0 || r.height <= 0) return;
                GUI.color = new Color(1, 1, 1, GrilleA * k); GUI.DrawTextureWithTexCoords(r, grille, new Rect(r.x / (3f * n), 0, r.width / (3f * n), 1));
                GUI.color = new Color(1, 1, 1, ScanA * k * flick); GUI.DrawTextureWithTexCoords(r, scan, new Rect(0, (h - r.yMax) / (3f * n), 1, r.height / (3f * n)));
            }
            Lines(ScanK);
            float bh = h * 0.22f, by = Mathf.Repeat(t * 0.09f, 1.3f) * h - bh;
            GUI.color = new Color(1, 1, 1, BandA); GUI.DrawTexture(new Rect(0, by, w, bh), band);
            void Vig(Rect r, float a)
            {   // 비네트도 같은 방식 — 판 안쪽은 약하게 (11-10 왼쪽 아래 액정이 모서리라 숫자 · 연료 칸이 눌렸다)
                if (r.width <= 0 || r.height <= 0) return;
                GUI.color = new Color(1, 1, 1, a); GUI.DrawTextureWithTexCoords(r, vig, new Rect(r.x / w, 1 - r.yMax / h, r.width / w, r.height / h));
            }
            if (!calmOn) { GUI.color = new Color(1, 1, 1, VigA); GUI.DrawTexture(full, vig); }
            else
            {
                Vig(new Rect(0, 0, w, c.yMin), VigA); Vig(new Rect(0, c.yMax, w, h - c.yMax), VigA);
                Vig(new Rect(0, c.yMin, c.xMin, c.height), VigA); Vig(new Rect(c.xMax, c.yMin, w - c.xMax, c.height), VigA);
                                                                       // 판 안쪽은 비네트 없음 — 글자 판 · 액정이 모서리에 있어도 제 밝기
            }
            GUI.color = Color.white;
        }
    }
}
