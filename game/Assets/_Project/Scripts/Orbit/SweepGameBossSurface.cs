using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        // One hull is active at a time. Split plates and replica strips all use the
        // uncut sprite rect, so the moving highlights stay on the same metal.
        Material bossPatternSurface;
        static readonly int HullRectId = Shader.PropertyToID("_HullRect");
        static readonly int PatternId = Shader.PropertyToID("_Pattern");
        static readonly int DynamicsId = Shader.PropertyToID("_Dynamics");
        static readonly int HullBounceId = Shader.PropertyToID("_HullBounce");
        static readonly int HullLightId = Shader.PropertyToID("_HullLight");

        // Explicit shader indices, independent of planet unlock order and saved orbit ids.
        enum HullEffect
        {
            Idle, Vault, Drill, Ore, Vortex, Ring, Engine, Thunder, Comet,
            Ice, Solar, Rift, Charge, Teleport, Absorb, Replica, Relay
        }

        Material HullSurface(Sprite sprite, HullEffect effect, float blend, float power,
            float signal = 0, float secondary = 0, float hit = 0)
        {
            if (bossPatternSurface == null) bossPatternSurface = LoadSurface("vfx/BossPatternSurface");
            if (bossPatternSurface == null) return null;
            var r = sprite.rect;
            float motion = GentleHazards ? 0 : Mathf.Clamp01(FlashMul);
            float clock = GentleHazards ? 0 : (float)sim.R.t;
            bossPatternSurface.SetVector(HullRectId, new Vector4(r.x, r.y, r.width, r.height));
            bossPatternSurface.SetVector(PatternId, new Vector4((float)effect, blend, power, clock));
            bossPatternSurface.SetVector(DynamicsId, new Vector4(signal, secondary, motion, hit));
            return bossPatternSurface;
        }

        Material OrbitHullSurface(Sprite sprite, Vector3 pos, Quaternion spin)
        {
            var b = sim.Boss;
            if (b.phase == 0)
            {
                var mat = HullSurface(sprite, HullEffect.Idle, 0, 0);
                if (mat == null) return null;
                mat.SetVector(HullBounceId, DebrisLights[sim.S.orbit].face);
                mat.SetVector(HullLightId, Quaternion.Inverse(spin) * (-pos / Mathf.Max(1, pos.magnitude)));
                return mat;
            }
            // Other patterns own their own plate, warp or duplicate renderers.
            if (b.kind != BossPatternKind.Targets && b.kind != BossPatternKind.AbsorbAttack) return null;
            float blend = b.phase == 1 ? Ramp(b.t, .08, .9) :
                b.phase == 3 ? 1 - Ramp(b.t, 0, b.success ? .23 : .8) : 1;
            float power = b.phase == 1 ? 0 : b.phase == 3 ? 1 : Mathf.Clamp01((float)(b.t / b.duration));
            if (b.kind == BossPatternKind.Targets)
            {
                int links = 0;
                foreach (var q in b.targets) if (!q.done) links++;
                return HullSurface(sprite, HullEffect.Relay, blend, power,
                    (float)links / Mathf.Max(1, b.targets.Count), b.phase == 3 && !b.success ? 1 : 0);
            }
            return HullSurface(sprite, HullEffect.Absorb, blend, power,
                (float)b.absorbed / Mathf.Max(1, b.targets.Count));
        }

        Material SectorSurface(Sprite sprite, BossPatternState b, float pose, float power, float roll)
        {
            bool resolved = b.phase == 3;
            float fade = !resolved ? 1 : b.success ? 1 - Ramp(b.t, .02, .39) :
                1 - Ramp(b.t, sim.BossImpactAt * .54, sim.BossImpactAt + .46);
            float blend = pose * fade;
            float hit = 1 - Ramp(sim.R.t - b.signature.counterAt, .01, .16);
            float a = 0, c = 0;
            HullEffect effect;
            var hazards = sim.R.hazards;
            switch (b.kind)
            {
                case BossPatternKind.MoonVault:
                    effect = HullEffect.Vault;
                    a = MoonLift(b);
                    c = (b.targets[0].done ? 1 : 0) + (b.targets[1].done ? 2 : 0);
                    if (resolved && !b.success) a = -1;
                    break;
                case BossPatternKind.Sandstorm:
                    effect = HullEffect.Drill;
                    a = Dive(b);
                    c = b.step;
                    break;
                case BossPatternKind.OreSeam:
                    effect = HullEffect.Ore;
                    a = (float)b.step / b.targets.Count;
                    c = b.signature.direction;
                    break;
                case BossPatternKind.GreatSpot:
                    effect = HullEffect.Vortex;
                    a = (float)b.signature.progress;
                    break;
                case BossPatternKind.IceRing:
                    effect = HullEffect.Ring;
                    // The response clock resets on resolution. Keep each reflection under its crystal.
                    double ringAngle = sim.RingPhase(0);
                    if (resolved) ringAngle += (b.signature.resolvedTime - b.t) * .70;
                    a = -(float)ringAngle - roll * Mathf.Deg2Rad;
                    for (int i = 0; i < b.targets.Count; i++) if (!b.targets[i].done) c += 1 << i;
                    break;
                case BossPatternKind.EngineJump:
                    effect = HullEffect.Engine;
                    a = b.phase == 2 && !sim.EngineVisible ? 1 : 0;
                    c = b.step;
                    break;
                case BossPatternKind.Thunder:
                    effect = HullEffect.Thunder;
                    foreach (var h in hazards) if (h.Active) a += 1f / 3;
                    c = b.phase == 2 ? Ramp(b.t, FlightHazard.LightningCharge - .35, FlightHazard.LightningCharge) : 0;
                    break;
                case BossPatternKind.CometFall:
                    effect = HullEffect.Comet;
                    a = b.phase == 1 ? pose : b.phase == 2 ? 1 - Ramp(b.t, .14, .62) : 0;
                    if (hazards.Count > 0) c = Mathf.Clamp01((float)(hazards[0].tracking / FlightHazard.TraceTime));
                    break;
                case BossPatternKind.IceFall:
                    effect = HullEffect.Ice;
                    foreach (var h in hazards) if (h.Active && h.fragment) a += 1f / 3;
                    c = b.phase == 2 ? Ramp(b.t, b.duration - .48, b.duration) : 0;
                    break;
                case BossPatternKind.SolarBurst:
                    effect = HullEffect.Solar;
                    foreach (var h in hazards) if (h.Active) a += 1f / 3;
                    break;
                case BossPatternKind.RiftTear:
                    effect = HullEffect.Rift;
                    foreach (var h in hazards)
                        if (h.sealedUntil > sim.R.t) a += .5f;
                    break;
                default: return null;
            }
            return HullSurface(sprite, effect, blend, power, a, c, hit);
        }
    }
}
