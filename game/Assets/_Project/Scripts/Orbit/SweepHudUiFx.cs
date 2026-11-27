using System.Collections.Generic;
using UnityEngine;

namespace SalvageRun.Orbit
{
    // 🎆 11-27 V6 UI 연출 — IMGUI 화면용 시트 재생기 (게임 월드 스프라이트 풀과 따로)
    //    요청은 OnGUI 안(GUI 좌표 → 화면 px) 또는 기준 좌표(RefH 720) 로 · 그리는 건 SweepUiFxLayer(GUI.depth 가 낮아 맨 위) · 한 번 재생 · 12개 상한 · 같은 그림은 0.05초 간격
    public partial class SweepHud
    {
        class UiFx { public Sprite[] f; public Vector2 at; public float px, t0, delay; public string n; }
        readonly List<UiFx> uiFx = new List<UiFx>();
        readonly Dictionary<string, float> uiFxLast = new Dictionary<string, float>();
        SweepUiFxLayer uiLayer;
        public float TestUiFxAt = -1;
        public float TestVw => vw;                                                    // 에디터 사진용 — 기준 화면 폭                                                 // 에디터 사진용 — 마지막 UI 연출 시각
        void UiFxEnsure() { if (uiLayer == null) { uiLayer = gameObject.GetComponent<SweepUiFxLayer>() ?? gameObject.AddComponent<SweepUiFxLayer>(); uiLayer.hud = this; } }

        void UiFxAdd(string n, Vector2 screen, float px, float delay)
        {
            var f = SweepGame.UiFrames(n); if (f == null) return;
            float now = Time.unscaledTime;
            if (uiFxLast.TryGetValue(n, out var lt) && now - lt < 0.05f) return;
            uiFxLast[n] = now;
            if (uiFx.Count >= 12) uiFx.RemoveAt(0);
            uiFx.Add(new UiFx { f = f, at = screen, px = px, t0 = now, delay = delay, n = n });
            TestUiFxAt = now;
        }
        /// <summary>OnGUI 안에서 — 지금 GUI 좌표(묶음 · 배율 포함) 자리 · 칸 폭은 기준 px</summary>
        void UiFxAt(string n, Vector2 guiPos, float sizeRef, float delay = 0) { if (Event.current == null) { UiFxRef(n, guiPos, sizeRef, delay); return; } UiFxEnsure(); UiFxAdd(n, GUIUtility.GUIToScreenPoint(guiPos), sizeRef * scale, delay); }   // OnGUI 밖이면 기준 좌표로 본다
        public int testBuyFxK = -1; public bool testShipFx;                           // 에디터 사진용 — 다음 OnGUI 에서 그 자리 연출만 (상태는 안 바꾼다)
        /// <summary>어디서든 — 기준 좌표(RefH 720 · ox 포함한 값) 자리</summary>
        public void UiFxRef(string n, Vector2 refPos, float sizeRef, float delay = 0) { UiFxEnsure(); UiFxAdd(n, new Vector2(refPos.x * scale, (refPos.y + oy) * scale), sizeRef * scale, delay); }

        /// <summary>SweepUiFxLayer 가 Repaint 때 부른다 — 화면 px 좌표 · 원점 = 그림 pivot</summary>
        public void UiFxDraw()
        {
            if (uiFx.Count == 0) return;
            var m = GUI.matrix; GUI.matrix = Matrix4x4.identity; var c = GUI.color; GUI.color = Color.white;
            float now = Time.unscaledTime;
            for (int i = uiFx.Count - 1; i >= 0; i--)
            {
                var q = uiFx[i]; float t = now - q.t0 - q.delay; if (t < 0) continue;
                int fi = (int)(t * 14f); if (fi >= q.f.Length) { uiFx.RemoveAt(i); continue; }
                var sp = q.f[fi]; if (sp == null || sp.texture == null) continue;
                var tex = sp.texture; var tr = sp.textureRect; float k = q.px / Mathf.Max(1f, tr.width);
                var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
                var r = new Rect(q.at.x - sp.pivot.x * k, q.at.y - (tr.height - sp.pivot.y) * k, tr.width * k, tr.height * k);
                GUI.DrawTextureWithTexCoords(r, tex, uv);
            }
            GUI.color = c; GUI.matrix = m;
        }
    }
}
