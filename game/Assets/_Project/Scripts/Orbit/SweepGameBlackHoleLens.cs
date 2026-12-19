using UnityEngine;
using UnityEngine.Rendering.Universal;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        // Scenery includes the gravity well and debris. Keep sights, boss tells and
        // weapons on the main camera and bloom the combined image once.
        int sceneryLayer;
        int sceneMaskBeforeLens;
        Camera lensCamera;
        RenderTexture lensScene;
        SpriteRenderer lensPlane;
        Material lensMaterial;
        bool lensUnavailable;
        SweepRun lensRun;
        double lensLastTime;
        Vector3 lensCenter, secondCenter;
        bool doubleLens;
        static readonly int CompanionId = Shader.PropertyToID("_Companion");
        float lensRadius, lensPower;
        static readonly int GravityId = Shader.PropertyToID("_Gravity");

        bool CreateHoleLens()
        {
            if (lensUnavailable) return false;
            var shader = Resources.Load<Shader>("vfx/BlackHoleLens");
            if (!shader || !shader.isSupported || sceneryLayer == 0)
            {
                lensUnavailable = true;
                return false;
            }

            lensScene = new RenderTexture(PixW, PixH, 24, RenderTextureFormat.ARGBHalf)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Gravity Scenery"
            };
            lensCamera = new GameObject("Gravity Scenery").AddComponent<Camera>();
            lensCamera.transform.SetParent(transform, false);
            lensCamera.CopyFrom(cam);
            lensCamera.enabled = false;
            lensCamera.depth = cam.depth - 1;
            lensCamera.cullingMask = 1 << sceneryLayer;
            lensCamera.targetTexture = lensScene;
            var data = lensCamera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.requiresColorTexture = data.requiresDepthTexture = false;

            lensMaterial = new Material(shader);
            lensMaterial.SetTexture("_SceneTex", lensScene);
            lensPlane = Make(square, Vector3.zero, 1, Color.white, -100);
            lensPlane.enabled = false;
            lensPlane.sharedMaterial = lensMaterial;
            return true;
        }

        static float HoleLoad(SweepRun run) => Mathf.Clamp01(run.packed.Count / 26f);

        static float HoleLensPower(SweepRun run)
        {
            float onset = Mathf.SmoothStep(0, 1, (float)run.holdT / .28f);
            return onset * (.83f + .17f * HoleLoad(run));
        }

        bool HoleLensReady() => (hud == null || !hud.reduceMotion) && (lensCamera || CreateHoleLens());

        // After impact shake and boss framing, both passes must land on the same world pixel.
        void UpdateHoleLens()
        {
            var run = sim?.R;
            if (lensRun == null && (run == null || !run.holding)) return;
            if (run == null || run.over || (hud != null && hud.reduceMotion))
            {
                StopHoleLens();
                return;
            }

            float power;
            if (run.holding)
            {
                if (!HoleLensReady()) return;
                lensRun = run;
                lensLastTime = run.t;
                doubleLens = run.gravity.Binary;
                lensCenter = doubleLens ? PxToWorld(run.gravity.ax, run.gravity.ay) : PxToWorld(run.hx, run.hy);
                if (doubleLens) secondCenter = PxToWorld(run.gravity.bx, run.gravity.by);
                float pull = (float)(sim.PullR * run.gravity.PullScale) * (run.collapseRepeat ? .5f : 1f) / PxPerUnit;
                lensRadius = Mathf.Min(pull, (133f + 18f * HoleLoad(run)) * EffectPixel);
                power = lensPower = HoleLensPower(run);
            }
            else
            {
                if (run != lensRun) { StopHoleLens(); return; }
                // The collapse flash covers the first frames as the image relaxes.
                float age = (float)(run.t - lensLastTime);
                if (age >= .22f || age < 0) { StopHoleLens(); return; }
                power = lensPower * (1 - Mathf.SmoothStep(0, 1, age / .22f));
            }

            if (!lensCamera.enabled)
            {
                sceneMaskBeforeLens = cam.cullingMask;
                cam.cullingMask = sceneMaskBeforeLens & ~lensCamera.cullingMask;
                lensCamera.enabled = lensPlane.enabled = true;
            }
            var eye = cam.transform;
            lensCamera.transform.SetPositionAndRotation(eye.position, eye.rotation);
            lensCamera.orthographicSize = cam.orthographicSize;
            lensPlane.transform.position = new Vector3(eye.position.x, eye.position.y, 0);
            lensPlane.transform.localScale = new Vector3(PixW * EffectPixel, PixH * EffectPixel, 1);
            var at = cam.WorldToScreenPoint(lensCenter);
            Vector4 other = Vector4.zero;
            if (doubleLens)
            {
                var pos = cam.WorldToScreenPoint(secondCenter);
                float split = Mathf.SmoothStep(0,1,Vector3.Distance(pos,at)/70);
                power *= .8f-.16f*split;
                other = new Vector4(pos.x,pos.y,lensRadius / EffectPixel,power*split);
            }
            lensMaterial.SetVector(CompanionId,other);
            lensMaterial.SetVector(GravityId, new Vector4(at.x, at.y, lensRadius / EffectPixel, power));
        }

        void StopHoleLens()
        {
            lensRun = null;
            if (!lensCamera || !lensCamera.enabled) return;
            if (cam) cam.cullingMask = sceneMaskBeforeLens;
            lensCamera.enabled = lensPlane.enabled = false;
        }

        void DisposeHoleLens()
        {
            StopHoleLens();
            if (lensCamera) { lensCamera.targetTexture = null; Destroy(lensCamera.gameObject); }
            if (lensPlane) Destroy(lensPlane.gameObject);
            if (lensScene) { lensScene.Release(); Destroy(lensScene); }
            if (lensMaterial) Destroy(lensMaterial);
        }
    }
}
