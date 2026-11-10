using UnityEngine;

namespace SalvageRun.Orbit
{
    // 🪟 11-10 창문 A+B — 사장님 「출발 화면을 창문 보는 느낌으로 · 조종석도」 · GPT A+B 시안(content/zoom_mock.html) 컨펌
    //    출동 버튼 → 조종실 그림이 창 가운데로 커지며 사라짐(0.8초 · 카메라는 원래대로 당겨짐) · 출동 · 결산 중 얇은 창틀(조종실 창틀과 같은 배 테마 색)
    //    결산 → 조종실(또는 가게)로 넘어갈 때 조종실 그림이 창에서 물러나며 다시 나타남 · 움직임 줄이기면 줌 없음 · 줌 중엔 누르기 막음
    public partial class SweepHud
    {
        const float ZoomLen = 0.8f;
        float zoomInT, zoomOutT;
        static Texture2D runFrameTex; static int runFrameShip = -1;

        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        Vector2 WinCenter => new Vector2(ox + 480, 190);                       // 조종실 창 가운데 (WinPoly)

        void ZoomAt(float sc) { var m = GUI.matrix; Vector3 p = m.MultiplyPoint3x4(WinCenter); GUI.matrix = Matrix4x4.Translate(p) * Matrix4x4.Scale(new Vector3(sc, sc, 1)) * Matrix4x4.Translate(-p) * m; }   // 창 가운데(화면 좌표)를 기준으로 키움
        /// <summary>출동 창틀 그림 — 960x600 에 위 테 · 좌우 기둥 · 모서리 꺾쇠 · 리벳 (배 테마 색)</summary>
        void BuildRunFrame()
        {
            const int W = 960, H = 600; var t = Th;
            runFrameTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[W * H]; var clear = new Color32(0, 0, 0, 0);
            Vector2[] top = { new Vector2(0, 0), new Vector2(W, 0), new Vector2(W - 34, 11), new Vector2(34, 11) };
            Vector2[] lp = { new Vector2(0, 0), new Vector2(30, 0), new Vector2(15, 548), new Vector2(0, 548) };
            Vector2[] rp = { new Vector2(W, 0), new Vector2(W - 30, 0), new Vector2(W - 15, 548), new Vector2(W, 548) };
            Vector2[] lb = { new Vector2(28, 10), new Vector2(76, 10), new Vector2(28, 52), new Vector2(28, 52) };
            Vector2[] rb = { new Vector2(W - 28, 10), new Vector2(W - 76, 10), new Vector2(W - 28, 52), new Vector2(W - 28, 52) };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float fx = x + 0.5f, fy = H - 1 - y + 0.5f;                   // 텍스처는 아래가 0 — GUI 좌표(위가 0)로
                    Color32 c = clear;
                    bool inTop = InQuad(top, fx, fy), inL = InQuad(lp, fx, fy), inR = InQuad(rp, fx, fy), inB = InQuad(lb, fx, fy) || InQuad(rb, fx, fy);
                    if (inTop || inL || inR || inB)
                    {
                        c = t.rim;                                                 // 테마 테 색 (plate 는 우주에 묻힌다)
                        bool edgeIn = inTop && !InQuad(top, fx, fy - 2) || inL && !InQuad(lp, fx + 2, fy) || inR && !InQuad(rp, fx - 2, fy) || inB && !(InQuad(lb, fx + 2, fy + 2) || InQuad(rb, fx - 2, fy + 2));
                        if (edgeIn) c = Color32.Lerp(t.edge, new Color32(255, 255, 255, 255), 0.25f);                                   // 창 쪽 가장자리 — 밝은 테
                        else if ((inL || inR) && ((int)fy % 120 < 4) && Mathf.Abs(inL ? fx - 9 : fx - (W - 9)) < 2.2f) c = (Color32)t.rivet;   // 기둥 리벳
                        else if ((inL && fx < 5) || (inR && fx > W - 5) || inTop && fy < 3) c = t.plate;   // 바깥쪽 어두운 띠
                    }
                    px[y * W + x] = c;
                }
            runFrameTex.SetPixels32(px); runFrameTex.Apply();
        }

        /// <summary>🪟 출동 · 결산 중 창틀 (계기판 위까지)</summary>
        void RunFrame()
        {
            if (runFrameTex == null || runFrameShip != sim.Ship) { runFrameShip = sim.Ship; BuildRunFrame(); }
            float a = zoomInT > 0 ? 1 - Mathf.Clamp01(zoomInT / ZoomLen) : 1;
            GUI.color = new Color(1, 1, 1, Mathf.Lerp(0.3f, 1f, a)); GUI.DrawTexture(new Rect(0, 0, vw, RefH), runFrameTex);
            GUI.color = new Color(0.8f, 0.9f, 1f, 0.05f * a);                    // 유리 반사 — 모서리에만 옅게
            for (int i = 0; i < 6; i++) GUI.DrawTexture(new Rect(44 + i * 6, 16 + i * 10, 64 - i * 9, 10), white);
            GUI.color = Color.white;
        }

        /// <summary>🪟 줌 인 — 출동 직후 조종실 그림이 창 가운데로 커지다가(0~0.6) 짧게 어두워졌다(0.6~0.75) 밝아지며 출동 화면 (조종실 그림은 색을 제가 칠해서 알파로 흐리게 못 한다 · GPT)</summary>
        void ZoomInCockpit()
        {
            if (zoomInT <= 0) return;
            if (Event.current.type == EventType.Repaint) zoomInT -= Time.unscaledDeltaTime;
            float k = 1 - Mathf.Clamp01(zoomInT / ZoomLen);
            if (k < 0.75f)
            {
                var m0 = GUI.matrix; bool en = GUI.enabled; GUI.enabled = false;
                ZoomAt(1 + 1.1f * Ease(k / 0.75f)); Cockpit();
                GUI.matrix = m0; GUI.enabled = en;
            }
            float dark = k < 0.6f ? 0 : k < 0.75f ? Ease((k - 0.6f) / 0.15f) : 1 - Ease((k - 0.75f) / 0.25f);
            if (dark > 0) { GUI.color = new Color(0.01f, 0.015f, 0.025f, dark); GUI.DrawTexture(new Rect(-ox - 20, -oy - 20, vw + 2 * ox + 40, RefH + 2 * oy + 40), white); }
            GUI.color = Color.white;
        }

        /// <summary>🪟 줌 아웃 — 결산에서 조종실 · 가게로 넘어올 때: 어둠이 걷히며 조종실 그림이 창에서 물러난다 (Strip 이 부른다)</summary>
        bool ZoomOutBegin(out Matrix4x4 m0)
        {
            m0 = GUI.matrix; if (zoomOutT <= 0) return false;
            float k = 1 - Mathf.Clamp01(zoomOutT / ZoomLen);
            ZoomAt(2.1f - 1.1f * Ease(k)); GUI.enabled = false;
            return true;
        }
        void ZoomOutEnd(Matrix4x4 m0)
        {
            GUI.matrix = m0; GUI.enabled = true;
            if (Event.current.type == EventType.Repaint) zoomOutT -= Time.unscaledDeltaTime;
            float k = 1 - Mathf.Clamp01(zoomOutT / ZoomLen), dark = 1 - Ease(k / 0.4f);
            if (dark > 0) { GUI.color = new Color(0.01f, 0.015f, 0.025f, dark); GUI.DrawTexture(new Rect(-ox - 20, -oy - 20, vw + 2 * ox + 40, RefH + 2 * oy + 40), white); }
            GUI.color = Color.white;
        }
    }
}
