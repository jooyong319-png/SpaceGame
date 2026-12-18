using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        // Keep both directions in simulation space. The return can be much shorter
        // than the outgoing tracer and must start at its own event position.
        sealed class RailShot
        {
            public SpriteRenderer view;
            public Vector3 origin, direction;
            public float length, age, width, transit, progress;
            public bool returning;
        }

        const float RailLife = .36f;
        const int RailLimit = 16;
        const float RailMargin = 36;
        readonly List<RailShot> railShots = new List<RailShot>();
        SweepRun railRun;
        Material railSurface;
        MaterialPropertyBlock railProperties;
        static readonly int RailGridId = Shader.PropertyToID("_RailGrid");
        static readonly int RailPhaseId = Shader.PropertyToID("_RailPhase");
        static readonly Color RailReturnLight = new Color(1, .25f, .048f);

        float RailMotion => hud != null && hud.reduceMotion ? 0 : Mathf.Clamp01(FlashMul);

        bool UseRailSurface()
        {
            if (sim?.R == null || sim.R.over || square == null ||
                (sim.Lv("w_rail_u") == 0 && sim.Lv("w_rail_a") == 0)) return false;
            if (railProperties == null)
            {
                railProperties = new MaterialPropertyBlock();
                railSurface = LoadSurface("vfx/RailSurface");
            }
            return railSurface != null;
        }

        void ClearRailShots()
        {
            foreach (var shot in railShots)
            {
                shot.age = RailLife;
                shot.view.enabled = false;
            }
            railRun = sim.R;
        }

        RailShot GetRailShot()
        {
            RailShot oldest = null;
            foreach (var shot in railShots)
            {
                if (shot.age >= RailLife) return shot;
                if (oldest == null || shot.age > oldest.age) oldest = shot;
            }
            if (railShots.Count >= RailLimit) return oldest;
            var fresh = new RailShot { view = Make(square, Vector3.zero, 1, Color.white, 118) };
            fresh.view.sharedMaterial = railSurface;
            railShots.Add(fresh);
            return fresh;
        }

        void StartRailShot(Vector3 a, Vector3 b, bool returning, float delay)
        {
            if (railRun != sim.R) ClearRailShots();
            float length = Vector3.Distance(a, b);
            if (length < .001f) return;
            var shot = GetRailShot();
            shot.origin = a;
            shot.direction = (b - a) / length;
            shot.length = length;
            shot.width = 1 + .4f * sim.Lv("rail_width");
            shot.age = -delay;
            shot.progress = 0;
            shot.returning = returning;
            shot.transit = returning ? Mathf.Clamp(length / EffectPixel / 2200, .12f, .2f)
                                    : Mathf.Clamp(length / EffectPixel / 4250, .09f, .23f);
            var sr = shot.view;
            sr.enabled = false;
            sr.sortingOrder = returning ? 119 : 118;
            sr.transform.SetPositionAndRotation((a + b) * .5f,
                Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg));
            AddSurfaceLight(a, b, EffectPixel * 26 * shot.width, returning ? RailReturnLight : LightGold,
                            .74f + .21f * RailMotion, .17f, delay);
        }

        void DrawRailShots(float dt)
        {
            if (railShots.Count == 0) return;
            if (sim.R != railRun || sim.R == null || sim.R.over) { ClearRailShots(); return; }
            float u = EffectPixel;
            foreach (var shot in railShots)
            {
                if (shot.age >= RailLife) continue;
                shot.age += dt;
                var sr = shot.view;
                sr.enabled = shot.age >= 0 && shot.age < RailLife;
                if (!sr.enabled) continue;
                float len = shot.length / u;
                shot.progress = Mathf.Clamp01(shot.age / shot.transit);
                sr.transform.localScale = new Vector3((shot.length + 2 * RailMargin * u) / square.bounds.size.x,
                                                       2 * RailMargin * u / square.bounds.size.y, 1);
                railProperties.SetVector(RailGridId, new Vector4(len, RailMargin, shot.width, shot.returning ? 1 : 0));
                railProperties.SetVector(RailPhaseId, new Vector4(shot.age, shot.progress, shot.age / RailLife, RailMotion));
                sr.SetPropertyBlock(railProperties);
            }
        }
    }
}
