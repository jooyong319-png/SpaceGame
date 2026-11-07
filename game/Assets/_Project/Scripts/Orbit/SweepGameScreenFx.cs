using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SalvageRun.Orbit
{
    // 🖥 11-06 사장님 「화면 전체에 쉐이더」 추천안 — 게임 화면엔 빛 번짐(HUD 제외) · 위에 주사선과 어두운 가장자리(ScreenOverlay)
    public partial class SweepGame
    {
        public Volume ScreenVol;
        void EnsureScreenFx()
        {
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var go = new GameObject("ScreenFx"); go.transform.SetParent(transform);
            var vol = go.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            var bl = prof.Add<Bloom>(true);
            bl.threshold.Override(0.58f); bl.intensity.Override(1.9f); bl.scatter.Override(0.75f); bl.tint.Override(new Color(1f, 0.93f, 0.85f));   // 11-07 더 강하게 (전 0.66 · 1.25 · 0.7 · 색수차 0.14 · 대비 14 · 채도 16 · 노출 0.18)
            var ca = prof.Add<ChromaticAberration>(true); ca.intensity.Override(0.26f);
            var gr = prof.Add<ColorAdjustments>(true); gr.contrast.Override(20f); gr.saturation.Override(24f); gr.postExposure.Override(0.26f);   // 주사선으로 어두워진 만큼 올린다
            vol.sharedProfile = prof;
            ScreenVol = vol; go.AddComponent<ScreenOverlay>();
        }
    }
}
