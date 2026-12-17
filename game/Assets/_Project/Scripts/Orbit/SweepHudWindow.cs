using UnityEngine;

namespace SalvageRun.Orbit
{
    // 🪟 11-10 창문 A+B — 사장님 「출발 화면을 창문 보는 느낌으로 · 조종석도」 · GPT A+B 시안(content/zoom_mock.html) 컨펌 (4d35e395 · 409f7459)
    //    출동 버튼 → 조종실 그림이 창 가운데로 점점 빨리 커지며 화면을 넘어 지나감(0.8초 · 깜빡임 없음) · 결산 → 조종실(또는 가게)로 넘어갈 때 조종실 그림이 창에서 물러나며 다시 나타남
    //    출동 · 결산 창틀은 409f7459 에서 뺐다(위 · 양옆만 있어 가리고 아래가 비어 어색) · 움직임 줄이기면 줌 없음 · 줌 중엔 누르기 막음
    public partial class SweepHud
    {
        const float ZoomLen = 0.8f;
        float zoomInT, zoomOutT;

        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        Vector2 WinCenter => new Vector2(ox + 480, 190);                       // 조종실 창 가운데 (WinPoly)

        void ZoomAt(float sc) { var m = GUI.matrix; Vector3 p = m.MultiplyPoint3x4(WinCenter); GUI.matrix = Matrix4x4.Translate(p) * Matrix4x4.Scale(new Vector3(sc, sc, 1)) * Matrix4x4.Translate(-p) * m; }   // 창 가운데(화면 좌표)를 기준으로 키움

        /// <summary>🪟 줌 인 — 출동 직후 조종실 그림이 창 가운데로 커지며 지나간다 (조종실 그림은 색을 제가 칠해서 알파로 흐리게 못 한다 · GPT)</summary>
        void ZoomInCockpit()
        {
            if (zoomInT <= 0) return;
            if (!BossArrivalActive && Event.current.type == EventType.Repaint) zoomInT -= Time.unscaledDeltaTime;
            float k = 1 - Mathf.Clamp01(zoomInT / ZoomLen);
            if (k < 1f)
            {   // 11-10 사장님 「출발할 때 화면 깜빡이는 거 거슬림」 — 어둡게 했다 밝히던 단계를 빼고, 창이 화면을 넘을 때까지 점점 빨리 커지며 그대로 지나간다
                var m0 = GUI.matrix; bool en = GUI.enabled; GUI.enabled = false;
                ZoomAt(1 + 3.2f * k * k); Cockpit();
                GUI.matrix = m0; GUI.enabled = en;
            }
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
