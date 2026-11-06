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
            bl.threshold.Override(0.66f); bl.intensity.Override(1.25f); bl.scatter.Override(0.7f); bl.tint.Override(new Color(1f, 0.93f, 0.85f));
            var ca = prof.Add<ChromaticAberration>(true); ca.intensity.Override(0.14f);
            var gr = prof.Add<ColorAdjustments>(true); gr.contrast.Override(14f); gr.saturation.Override(16f); gr.postExposure.Override(0.18f);   // 주사선으로 어두워진 만큼 올린다
            vol.sharedProfile = prof;
            ScreenVol = vol; go.AddComponent<ScreenOverlay>();
        }
    }
}
