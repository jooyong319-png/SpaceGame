using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        Material frostSurface, frozenScrapSurface;
        MaterialPropertyBlock frostProperties;
        static readonly int FrostFrameId = Shader.PropertyToID("_FrostFrame");
        static readonly int FrostPhaseId = Shader.PropertyToID("_FrostPhase");

        float FrostMotion => hud != null && hud.reduceMotion ? 0 : Mathf.Clamp01(FlashMul);

        bool HasFrostSurface()
        {
            if (frostProperties == null)
            {
                frostProperties = new MaterialPropertyBlock();
                frostSurface = LoadSurface("vfx/FrostSurface");
                if (frostSurface) frozenScrapSurface = new Material(frostSurface);
            }
            return frostSurface != null;
        }

        // Both sheets have their first intact, full-radius crystal at index 2.
        // Keep the original atlas, VFX budget, duration and world-space damage radius.
        void BindFrost(VfxRun run, bool awakened)
        {
            if (run.s.f.Length < 3 || sim?.R == null || !HasFrostSurface()) return;
            var crystal = run.s.f[2];
            var center = crystal.rect.center;
            float w = crystal.texture.width, h = crystal.texture.height;
            run.frostFrame = new Vector4(center.x / w, center.y / h, run.s.radiusPx / w, run.s.radiusPx / h);
            run.frostOwner = sim.R;
            run.frostAwake = awakened;
            run.previousMaterial = run.sr.sharedMaterial;
            run.sr.sharedMaterial = frostSurface;
            run.sr.sprite = crystal;
            ShadeFrost(run);
        }

        void ShadeFrost(VfxRun run)
        {
            float age = Mathf.Clamp01(run.t * run.s.fps / run.s.f.Length);
            float radius = run.sr.transform.localScale.x * run.s.radiusPx / (run.sr.sprite.pixelsPerUnit * EffectPixel);
            frostProperties.SetVector(FrostFrameId, run.frostFrame);
            frostProperties.SetVector(FrostPhaseId, new Vector4(age, radius, run.frostAwake ? 1 : 0, FrostMotion));
            run.sr.SetPropertyBlock(frostProperties);
        }

        // The regular VFX pool also evicts live effects when a higher priority shot arrives.
        static void UnbindFrost(VfxRun run)
        {
            if (run.frostOwner == null) return;
            if (run.sr != null)
            {
                run.sr.SetPropertyBlock(null);
                run.sr.sharedMaterial = run.previousMaterial;
            }
            run.previousMaterial = null;
            run.frostOwner = null;
        }

        // One shared material follows the existing debris sprites and their freeze timers.
        Material FrozenScrapSurface()
        {
            if (!HasFrostSurface()) return null;
            frozenScrapSurface.SetVector(FrostPhaseId, new Vector4((float)sim.R.t, 0, 2, FrostMotion));
            return frozenScrapSurface;
        }
    }
}
