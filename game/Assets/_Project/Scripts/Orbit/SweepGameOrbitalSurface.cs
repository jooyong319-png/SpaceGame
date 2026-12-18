using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        enum OrbitalPass { Target, Shell, Impact, Aftershock }
        struct OrbitalBurst
        {
            public Vector3 at;
            public float radius;
            public double started;
            public bool after;
        }

        Material orbitalSurface;
        MaterialPropertyBlock orbitalProperties;
        static readonly int OrbitalGrid = Shader.PropertyToID("_OrbitalGrid");
        static readonly int OrbitalPhase = Shader.PropertyToID("_OrbitalPhase");
        readonly List<SpriteRenderer> orbitalViews = new List<SpriteRenderer>();
        readonly List<OrbitalBurst> orbitalBursts = new List<OrbitalBurst>();
        int orbitalUsed;
        SweepRun orbitalRun;

        float OrbitalMotion => hud != null && hud.reduceMotion ? 0 : Mathf.Clamp01(FlashMul);

        bool UseOrbitalSurface()
        {
            if (sim?.R == null || sim.R.over || square == null ||
                (sim.Lv("w_orb_u") == 0 && sim.Lv("w_orb_a") == 0)) return false;
            if (orbitalProperties == null)
            {
                orbitalProperties = new MaterialPropertyBlock();
                EnsureOrbArt();
                if (orbAp == null || orbAp.Length < 2 || !orbAp[0] || !orbAp[1]) return false;
                orbitalSurface = LoadSurface("vfx/OrbitalSurface");
                if (orbitalSurface != null)
                {
                    orbitalSurface.SetTexture("_ShellA", orbAp[0].texture);
                    orbitalSurface.SetTexture("_ShellB", orbAp[1].texture);
                }
            }
            return orbitalSurface != null;
        }

        void SyncOrbitalRun()
        {
            if (orbitalRun == sim.R && orbitalRun != null && !orbitalRun.over) return;
            skyShots.Clear();
            orbitalLifts.Clear();
            orbitalBursts.Clear();
            for (int i = 0; i < orbitalUsed; i++) orbitalViews[i].enabled = false;
            orbitalUsed = 0;
            orbitalRun = sim.R;
        }

        // Consume each scheduled round once, at the actual Blast event. Nominal delay
        // and the simulation tick can differ, especially with fast or stacked salvos.
        bool ResolveOrbitalShot(Vector3 at, float radius)
        {
            if (sim.R == null || sim.R.over || sim.R != orbitalRun) return false;
            int index = -1;
            double due = double.MaxValue;
            for (int i = 0; i < skyShots.Count; i++)
            {
                var s = skyShots[i];
                if (!s.shaded || (s.at - at).sqrMagnitude > .000001f || Mathf.Abs(s.R - radius) > .0001f) continue;
                if (s.t0 + s.delay < due) { due = s.t0 + s.delay; index = i; }
            }
            if (index < 0) return false;
            var shot = skyShots[index];
            ShotImpact(shot, OrbU);
            skyShots.RemoveAt(index);
            return true;
        }

        void StartOrbitalBurst(Vector3 at, float radius, bool after)
        {
            SyncOrbitalRun();
            orbitalBursts.Add(new OrbitalBurst { at = at, radius = radius, started = sim.R.t, after = after });
        }

        // One shared quad material, with independent clocks for overlapping strikes.
        void OrbitalQuad(OrbitalPass pass, Vector3 center, float w, float h, float angle,
                         int order, float age, float size, float extra)
        {
            if (orbitalViews.Count <= orbitalUsed)
            {
                var view = Make(square, center, 1, Color.white, order);
                view.sharedMaterial = orbitalSurface;
                orbitalViews.Add(view);
            }
            var sr = orbitalViews[orbitalUsed++];
            sr.enabled = true;
            sr.sortingOrder = order;
            sr.transform.SetPositionAndRotation(center, Quaternion.Euler(0, 0, angle));
            sr.transform.localScale = new Vector3(w * EffectPixel / square.bounds.size.x,
                                                  h * EffectPixel / square.bounds.size.y, 1);
            orbitalProperties.SetVector(OrbitalGrid, new Vector4(w, h, (int)pass, OrbitalMotion));
            orbitalProperties.SetVector(OrbitalPhase, new Vector4(age, size, extra, (float)sim.R.t));
            sr.SetPropertyBlock(orbitalProperties);
        }

        void DrawOrbitalApproach(SkyShot shot)
        {
            float fall = Mathf.Min(OrbFallT, shot.delay * .5f);
            float lockTime = shot.delay - fall;
            float locked = Mathf.Clamp01(shot.t / lockTime);
            float flight = Mathf.Clamp01((shot.t - lockTime) / fall);
            float u = EffectPixel;
            bool secondary = shot.relativeSize < .95f || skyShots.Count > 16;
            float side = secondary ? 13 : Mathf.Clamp(shot.R / u * .52f, 25, 46);
            float extent = side * Mathf.Lerp(1, secondary ? .70f : .54f, locked * (2 - locked));
            float box = 2 * Mathf.Ceil(extent + 7);
            OrbitalQuad(OrbitalPass.Target, shot.at, box, box, 0, 140, locked, extent, secondary ? 1 : 0);
            if (flight <= 0) return;

            Vector3 tip = Vector3.Lerp(shot.top, shot.at, flight * (.6f + .4f * flight));
            if (PerspectiveOn) tip.y += .72f * flight * (1 - flight);
            float length = Mathf.Clamp(orbAp[0].rect.width * OrbU * 1.3f / u, 45, 67);
            if (secondary) length *= .78f;
            float w = Mathf.Ceil(length + 100);
            float rotation = Mathf.Atan2(shot.dir.y, shot.dir.x) * Mathf.Rad2Deg;
            OrbitalQuad(OrbitalPass.Shell, tip - shot.dir * ((w * .5f - 8) * u),
                        w, 44, rotation, 142, flight, length, shot.relativeSize);
        }

        void DrawOrbitalBursts()
        {
            for (int i = 0; i < orbitalBursts.Count; i++)
            {
                var burst = orbitalBursts[i];
                float age = (float)(sim.R.t - burst.started) / (burst.after ? .47f : .35f);
                if (age >= 1) { orbitalBursts.RemoveAt(i--); continue; }
                float r = burst.radius / EffectPixel;
                float size = 2 * Mathf.Ceil(r + 2);
                float seed = Mathf.Repeat(burst.at.x * 2.65f + burst.at.y * .97f + (float)burst.started * 2.49f, 6.283185f);
                OrbitalQuad(burst.after ? OrbitalPass.Aftershock : OrbitalPass.Impact,
                            burst.at, size, size, 0, 118, age, r, seed);
            }
        }
    }
}
