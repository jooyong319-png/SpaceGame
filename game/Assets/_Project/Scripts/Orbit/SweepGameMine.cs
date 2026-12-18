using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        enum MinePass { Casing, Wire, Burst }

        Material mineSurface;
        MaterialPropertyBlock mineProperties;
        static readonly int MineGridId = Shader.PropertyToID("_MineGrid");
        static readonly int MinePhaseId = Shader.PropertyToID("_MinePhase");

        bool HasMineSurface()
        {
            if (mineProperties == null)
            {
                mineProperties = new MaterialPropertyBlock();
                var shader = Resources.Load<Shader>("vfx/MineSurface");
                if (shader && shader.isSupported)
                {
                    mineSurface = new Material(shader);
                    mineSurface.SetTexture("_MineArt", OrbitFxArt.Mine[0].texture);
                }
            }
            return mineSurface != null;
        }

        float MineMotion => hud != null && hud.reduceMotion ? 0 : Mathf.Clamp01(FlashMul);

        // A chain can start before the attached fuse finishes. Show the earlier deadline.
        static float MineHeat(Blast m)
        {
            float heat = m.attached == null ? 0 : 1 - (float)(m.stickTime / SweepSim.MineStickSeconds);
            if (m.chainDelay >= 0)
                heat = Mathf.Max(heat, 1 - .28f * (float)(m.chainDelay / SweepSim.MineChainSeconds));
            return Mathf.Clamp01(heat);
        }

        void MineQuad(SpriteRenderer sr, MinePass pass, Vector3 center, float w, float h, Vector4 phase)
        {
            sr.enabled = true;
            sr.transform.position = center;
            sr.transform.localScale = new Vector3(w * EffectPixel / square.bounds.size.x, h * EffectPixel / square.bounds.size.y, 1);
            mineProperties.SetVector(MineGridId, new Vector4(w, h, (int)pass, MineMotion));
            mineProperties.SetVector(MinePhaseId, phase);
            sr.SetPropertyBlock(mineProperties);
        }

        void DrawMineSurface(SpriteRenderer sr, Vector3 at, Blast m, float travel)
        {
            if (sr.sprite != square)
            {
                sr.sprite = square;
                sr.sharedMaterial = mineSurface;
                sr.sortingOrder = 124;
            }
            bool primed = m.attached != null || m.chainDelay >= 0;
            MineQuad(sr, MinePass.Casing, EffectSnap(at), 44, 44,
                     new Vector4((float)sim.R.t, travel, MineHeat(m), primed ? 1 : 0));
        }

        // The collision wire is live between the anchors even while the casings travel.
        void DrawMineWire(Vector3 a, Vector3 b, int index)
        {
            if (mineFenceViews.Count == index)
            {
                var view = Make(square, a, 1, Color.white, 117);
                view.sharedMaterial = mineSurface;
                mineFenceViews.Add(view);
            }
            var sr = mineFenceViews[index];
            Vector3 d = b - a;
            sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            float phase = Mathf.Clamp01((float)(sim.R.fenceT / SweepSim.MineFenceSeconds));
            MineQuad(sr, MinePass.Wire, (a + b) * .5f, d.magnitude / EffectPixel + 10, 12,
                     new Vector4((float)sim.R.t, phase, 0, 0));
        }

        sealed class MineBurst
        {
            public SpriteRenderer view;
            public Vector3 at;
            public float radius, age, seed;
        }
        readonly List<MineBurst> mineBursts = new List<MineBurst>();
        SweepRun mineBurstRun;

        void ClearMineBursts()
        {
            foreach (var b in mineBursts) b.view.enabled = false;
            mineBurstRun = sim.R;
        }

        void StartMineBurst(Vector3 at, float radius)
        {
            if (mineBurstRun != sim.R) ClearMineBursts();
            MineBurst burst = null;
            foreach (var b in mineBursts)
                if (!b.view.enabled) { burst = b; break; }
            if (burst == null)
            {
                // Leave the next armed mine, reticle and boss warnings on top.
                burst = new MineBurst { view = Make(square, at, 1, Color.white, 121) };
                burst.view.sharedMaterial = mineSurface;
                mineBursts.Add(burst);
            }
            burst.view.enabled = true;
            burst.at = at;
            burst.radius = radius;
            burst.seed = Mathf.Repeat(at.x * 2.83f + at.y * 1.7f, 2 * Mathf.PI);
            burst.age = 0;
        }

        void DrawMineBursts(float dt)
        {
            if (mineBursts.Count == 0) return;
            if (mineBurstRun != sim.R || sim.R == null || sim.R.over) { ClearMineBursts(); return; }
            foreach (var b in mineBursts)
            {
                if (!b.view.enabled) continue;
                const float life = .42f;
                if (b.age >= life) { b.view.enabled = false; continue; }
                // Preserve the hit radius through camera zoom, without scaling up the dots.
                float r = b.radius / EffectPixel;
                float w = 2 * Mathf.Ceil(r + 2);
                MineQuad(b.view, MinePass.Burst, EffectSnap(b.at), w, w, new Vector4(b.age / life, r, b.seed, 0));
                b.age += dt;
            }
        }
    }
}
