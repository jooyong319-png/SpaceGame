using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        enum TeslaPass { Arc, Core, Burst, Echo }

        struct TeslaPulse
        {
            public Vector3 source, end;
            public double start;
            public float seconds, radius, seed;
            public TeslaCast cast;
            public Orb emitter;
            public TeslaPass pass;
        }

        static readonly Color TeslaViolet = new Color(.53f, .36f, 1);
        static readonly int TeslaGrid = Shader.PropertyToID("_TeslaGrid");
        static readonly int TeslaPhase = Shader.PropertyToID("_TeslaPhase");
        static readonly int TeslaFlow = Shader.PropertyToID("_TeslaFlow");
        static readonly int TeslaRect = Shader.PropertyToID("_TeslaRect");
        readonly List<TeslaPulse> teslaPulses = new List<TeslaPulse>();
        readonly List<SpriteRenderer> teslaViews = new List<SpriteRenderer>();
        MaterialPropertyBlock teslaBlock;
        Material teslaSurface;
        SweepRun teslaRun;
        int teslaUsed;

        bool HasTeslaSurface()
        {
            if (sim?.R == null || sim.R.over || square == null) return false;
            if (teslaBlock == null)
            {
                teslaBlock = new MaterialPropertyBlock();
                var sheet = VTeslaOrb;
                if (sheet == null || sheet.f.Length == 0) return false;
                teslaSurface = LoadSurface("vfx/TeslaSurface");
                if (teslaSurface != null) teslaSurface.SetTexture("_OrbTex", sheet.f[0].texture);
            }
            if (teslaSurface == null) return false;
            if (teslaRun != sim.R)
            {
                teslaPulses.Clear();
                teslaRun = sim.R;
            }
            return true;
        }

        bool TryTeslaArc(SwEvent e)
        {
            if (e.tesla == TeslaCast.None || !HasTeslaSurface()) return false;
            var from = PxToWorld(e.x, e.y);
            var end = PxToWorld(e.x2, e.y2);
            teslaPulses.Add(new TeslaPulse {
                source = from, end = end, start = sim.R.t, cast = e.tesla, pass = TeslaPass.Arc,
                emitter = e.zapEmitter,
                seconds = e.kind == SwEv.WeaponB ? .16f : e.zapEmitter?.there == false ? .094f : .122f,
                seed = Mathf.Repeat((float)sim.R.t * 1.7f + end.x * .7f + end.y * .41f + from.x * .31f, 1)
            });
            AddSurfaceLight(from, end, EffectPixel * 27, e.tesla == TeslaCast.Awakened ? TeslaViolet : LightElectric, 1.15f, .11f);
            OrbitSfx.PlayPitch("tick", .22f, 1.6f);
            return true;
        }

        bool TryTeslaBurst(SwEvent e, Vector3 at)
        {
            if (e.tesla == TeslaCast.None || !HasTeslaSurface()) return false;
            bool echo = e.kind == SwEv.Blast;
            float radius = (float)e.v / PxPerUnit;
            teslaPulses.Add(new TeslaPulse {
                source = at, start = sim.R.t, cast = e.tesla, radius = radius,
                pass = echo ? TeslaPass.Echo : TeslaPass.Burst, seconds = echo ? .24f : .30f,
                seed = Mathf.Repeat(at.x * .53f + at.y * .79f + (float)sim.R.t, 1)
            });
            SurfaceFlash(at, radius, e.tesla == TeslaCast.Awakened ? TeslaViolet : LightElectric, echo ? .85f : 1.25f, .19f);
            return true;
        }

        // One pixel in this grid is one pixel in the debris render target.
        void TeslaQuad(TeslaPass pass, Vector3 center, Vector3 axis, float w, float h,
                       Vector4 phase, float charge = 0, float pulse = 0)
        {
            if (teslaViews.Count == teslaUsed)
            {
                var view = Make(square, center, 1, Color.white, 117);
                view.sharedMaterial = teslaSurface;
                teslaViews.Add(view);
            }
            var sr = teslaViews[teslaUsed++];
            sr.enabled = true;
            sr.sortingOrder = pass == TeslaPass.Core ? 117 : pass == TeslaPass.Arc ? 115 : 113;
            float rotation = pass == TeslaPass.Arc ? Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg : 0;
            sr.transform.SetPositionAndRotation(center, Quaternion.Euler(0, 0, rotation));
            sr.transform.localScale = new Vector3(w * EffectPixel / square.bounds.size.x, h * EffectPixel / square.bounds.size.y, 1);
            float motion = hud != null && hud.reduceMotion ? 0 : Mathf.Clamp01(FlashMul);
            teslaBlock.SetVector(TeslaGrid, new Vector4(w, h, (int)pass, motion));
            teslaBlock.SetVector(TeslaPhase, phase);
            teslaBlock.SetVector(TeslaFlow, new Vector4(axis.x, axis.y, charge, pulse));
            sr.SetPropertyBlock(teslaBlock);
        }

        void DrawTeslaCore(Orb orb)
        {
            var at = PxToWorld(orb.x, orb.y);
            float clock = (float)sim.R.t;
            float seed = Mathf.Repeat((float)orb.tx * .037f + (float)orb.ty * .07f, 1);
            float charge = orb.there ? Mathf.Clamp01((float)(orb.t / sim.TeslaHoverDuration)) : -1;
            float pulse = 1 - Mathf.Clamp01((float)(SweepSim.ZapEvery - orb.zap) * 10);
            var axis = new Vector3((float)orb.vx, -(float)orb.vy).normalized;
            var sheet = VTeslaOrb;
            int frame = (int)(clock * sheet.fps + seed * sheet.f.Length) % sheet.f.Length;
            var sprite = sheet.f[frame];
            var rect = sprite.rect;
            float u = 1f / sprite.texture.width, v = 1f / sprite.texture.height;
            teslaBlock.SetVector(TeslaRect, new Vector4(rect.x * u, rect.y * v, rect.width * u, rect.height * v));
            TeslaQuad(TeslaPass.Core, at, axis, 80, 80,
                new Vector4(clock, 40, seed, orb.tesla == TeslaCast.Awakened ? 1 : 0), charge, pulse);
        }

        void DrawTeslaSalvos()
        {
            var run = sim.R;
            if (teslaUsed == 0 && teslaPulses.Count == 0 && (run == null || run.orbs.Count == 0)) return;
            if (teslaRun != run || run == null || run.over)
            {
                teslaPulses.Clear();
                teslaRun = run;
            }
            int previous = teslaUsed;
            teslaUsed = 0;
            if (run != null && !run.over)
            {
                int kept = 0;
                for (int i = 0; i < teslaPulses.Count; i++)
                {
                    var b = teslaPulses[i];
                    float age = (float)(run.t - b.start) / b.seconds;
                    if (age >= 1) continue;
                    teslaPulses[kept++] = b;
                    float awake = b.cast == TeslaCast.Awakened ? 1 : 0;
                    if (b.pass == TeslaPass.Arc)
                    {
                        // On the hit frame both ends are the event coordinates. Only
                        // the tail follows the moving core while the charge dissipates.
                        Vector3 from = age > 0 && b.emitter != null ? PxToWorld(b.emitter.x, b.emitter.y) : b.source;
                        Vector3 delta = b.end - from;
                        float len = delta.magnitude / EffectPixel;
                        // Extend past both endpoints for the contact sparks only.
                        TeslaQuad(b.pass, (b.end + from) * .5f, len < .01f ? Vector3.right : delta.normalized,
                                  2 * Mathf.Ceil(len * .5f + 12), 48, new Vector4(age, len, b.seed, awake));
                    }
                    else
                    {
                        float r = b.radius / EffectPixel;
                        float size = 2 * Mathf.Ceil(r + 1);
                        TeslaQuad(b.pass, b.source, Vector3.right, size, size, new Vector4(age, r, b.seed, awake));
                    }
                }
                teslaPulses.RemoveRange(kept, teslaPulses.Count - kept);
                foreach (var orb in run.orbs)
                {
                    if (orb.tesla == TeslaCast.None || !HasTeslaSurface()) continue;
                    double x = orb.x - orb.launchX, y = orb.y - orb.launchY;
                    if (orb.there || x*x + y*y >= 16*16) DrawTeslaCore(orb);
                }
            }
            for (int i = teslaUsed; i < previous; i++) teslaViews[i].enabled = false;
        }
    }
}
