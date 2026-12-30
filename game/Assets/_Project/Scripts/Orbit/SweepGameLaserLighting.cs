using System.Collections.Generic;
using UnityEngine;

namespace SalvageRun.Orbit {
    public partial class SweepGame {
        // Surface-only light: no halo geometry, no change to attack visuals or damage.
        public bool laserSurfaceLighting = true;
        const int PulseLightLimit = 16;
        const int LaserLightLimit = 24;
        readonly Vector4[] laserLightA = new Vector4[LaserLightLimit];
        readonly Vector4[] laserLightB = new Vector4[LaserLightLimit];
        readonly Vector4[] surfaceLightColor = new Vector4[LaserLightLimit];
        readonly float[] surfaceLightStart = new float[LaserLightLimit];
        readonly float[] surfaceLightFade = new float[LaserLightLimit];
        readonly float[] laserLightUntil = new float[LaserLightLimit];
        readonly List<SpriteRenderer> laserLitViews = new List<SpriteRenderer>();
        // Project each active light once. The shader still gets the original slots and colours.
        struct LightSegment
        {
            public Vector2 start, delta;
            public float lengthSquared, radius;
        }
        readonly LightSegment[] activeSegments = new LightSegment[LaserLightLimit];
        int usedLightViews;

        bool ReachesDebris(Bounds bounds, int count)
        {
            Vector2 centre = bounds.center;
            float extent = bounds.extents.magnitude;
            for (int i = 0; i < count; i++)
            {
                ref var segment = ref activeSegments[i];
                float u = Mathf.Clamp01(Vector2.Dot(centre - segment.start, segment.delta) / segment.lengthSquared);
                Vector2 closest = segment.start + segment.delta * u;
                float radius = segment.radius + extent;
                if ((centre - closest).sqrMagnitude < radius * radius) return true;
            }
            return false;
        }

        void FinishLightViews(int used)
        {
            for (int i = used; i < usedLightViews; i++) laserLitViews[i].enabled = false;
            usedLightViews = used;
        }

        Material laserSurfaceMaterial;
        object laserLightRun;
        int laserLightNext;
        void OnDestroy() {
            if(lanceSprite){Destroy(lanceSprite.texture);Destroy(lanceSprite);}
            if (dawn && dawn.sprite) Destroy(dawn.sprite);
            DisposeHoleLens();
            if (gravitySurface) Destroy(gravitySurface);
            if (flightSurface) Destroy(flightSurface);
            if (flightGlass) Destroy(flightGlass);
            if (novaSurface != null) Destroy(novaSurface);
            if (stellarMaterial) Destroy(stellarMaterial);
            if (mineSurface != null) Destroy(mineSurface);
            if (frostSurface != null) Destroy(frostSurface);
            if (railSurface != null) Destroy(railSurface);
            if (orbitalSurface != null) Destroy(orbitalSurface);
            if (clusterSurface != null) Destroy(clusterSurface);
            if (teslaSurface != null) Destroy(teslaSurface);
            if (clusterMesh != null) Destroy(clusterMesh);
            if (frozenScrapSurface != null) Destroy(frozenScrapSurface);
            if (earthSurface != null) Destroy(earthSurface);
            if (orbitSurface != null) Destroy(orbitSurface);
            if (saturnRings != null) Destroy(saturnRings);
            if (debrisReflection != null) Destroy(debrisReflection);
            if (absorbSurface != null) Destroy(absorbSurface);
            if (laserSurfaceMaterial != null) Destroy(laserSurfaceMaterial);
            if (bossChargeMaterial != null) Destroy(bossChargeMaterial);
            if (stationThermal != null) Destroy(stationThermal);
            if (bossPatternSurface != null) Destroy(bossPatternSurface);
            if (signatureShadeSprite != null) Destroy(signatureShadeSprite);
            if (bossPatternLayer!=null && bossPatternLayer.sprite!=null) Destroy(bossPatternLayer.sprite);
            if (bossPatternTex!=null) Destroy(bossPatternTex);
        }

        void AddLaserSurfaceLight(Vector3 a, Vector3 b, float radius, float power) {
            AddSurfaceLight(a,b,radius,new Color(1,.42f,.12f),power,.14f);
        }
        static readonly Color LightFire = new Color(1,.42f,.12f);
        static readonly Color LightGold = new Color(1,.72f,.28f);
        static readonly Color LightElectric = new Color(.2f,.6f,1);
        static readonly Color LightFrost = new Color(.32f,.78f,1);
        static readonly Color LightGravity = new Color(.65f,.28f,1);
        void SurfaceFlash(Vector3 at, float radius, Color color, float power=1.2f, float life=.2f, float delay=0) {
            AddSurfaceLight(at,at,radius,color,power,life,delay);
        }
        void AddSurfaceLight(Vector3 a, Vector3 b, float radius, Color color, float power, float life=.14f, float delay=0) {
            if (sim == null || sim.R == null || sim.R.over) return;
            if (laserLightRun != sim.R) {
                System.Array.Clear(laserLightUntil, 0, LaserLightLimit);
                laserLightRun = sim.R;
            }
            // Reuse a nearby matching pulse first; dense volleys cannot accumulate brightness.
            int index=-1; bool merged=false;
            for(int i=0;i<PulseLightLimit;i++) {
                if(laserLightUntil[i]<=Time.time){if(index<0)index=i;continue;}
                Vector2 oldA=laserLightA[i],oldB=laserLightB[i];
                if(((Vector2)a-oldA).sqrMagnitude<EffectPixel*EffectPixel*36 && ((Vector2)b-oldB).sqrMagnitude<EffectPixel*EffectPixel*36 && ((Vector4)color-surfaceLightColor[i]).sqrMagnitude<.01f && Mathf.Abs(surfaceLightStart[i]-(Time.time+delay))<.08f){index=i;merged=true;break;}
            }
            if(index<0)index=laserLightNext++%PulseLightLimit;
            float previousStart=surfaceLightStart[index];
            WriteSurfaceLight(index,a,b,radius,color,power,life,delay);
            if(merged && delay>0)surfaceLightStart[index]=Mathf.Min(previousStart,surfaceLightStart[index]);
        }
        void WriteSurfaceLight(int index,Vector3 a,Vector3 b,float radius,Color color,float power,float life,float delay=0) {
            laserLightA[index] = new Vector4(a.x, a.y, Mathf.Clamp(radius,EffectPixel*8,EffectPixel*110), Mathf.Clamp(power,0,1.5f));
            laserLightB[index] = new Vector4(b.x, b.y, 0, 0);
            surfaceLightColor[index]=color;
            surfaceLightStart[index]=Time.time+delay;
            surfaceLightFade[index]=Mathf.Min(.14f,life*.6f);
            laserLightUntil[index] = Time.time+delay+life;
        }
        void MovingSurfaceLights() {
            for(int i=PulseLightLimit;i<LaserLightLimit;i++)laserLightUntil[i]=0;
            if(sim.R.over || !laserSurfaceLighting)return;
            int slot=PulseLightLimit;
            if(sim.SignatureActive && reflectionCount!=0)LightNearbyScrap(ref slot);
            void Light(Vector3 p,float r,Color c,float power){if(slot<LaserLightLimit)WriteSurfaceLight(slot++,p,p,r,c,power,.06f);}
            if(sim.SignatureActive && sim.Boss.phase==2 && !sim.IsOuterSignature) {
                var b=sim.Boss;
                for(int j=0;j<b.targets.Count;j++) {
                    var pt=b.targets[j];
                    if(pt.done || (b.kind==Sim.BossPatternKind.EngineJump && (j!=sim.EngineIndex || !sim.EngineVisible)) || (b.kind==Sim.BossPatternKind.OreSeam && j%2!=0))continue;
                    if(b.kind==Sim.BossPatternKind.MoonVault && !sim.MoonExposed)continue;
                    Light(PxToWorld(pt.x,pt.y),EffectPixel*(b.kind==Sim.BossPatternKind.GreatSpot?130:47),SignatureColor,.66f);
                }
            }
            foreach(var hazard in sim.R.hazards)
            {
                if(!hazard.Active || !hazard.CanAim(sim.R.t))continue;
                float u=cam.orthographicSize*2/bpH;
                float radius=hazard.Radius(sim.R.t)*u;
                var c=HazardColor(hazard.kind);
                Light(PxToWorld(hazard.x,hazard.y),radius+u*40,c,.72f);
                if(hazard.kind==Sim.HazardKind.Lightning && hazard.slot>0 && slot<LaserLightLimit)
                {
                    var prev=sim.R.hazards[hazard.slot-1];
                    WriteSurfaceLight(slot++,PxToWorld(prev.x,prev.y),PxToWorld(hazard.x,hazard.y),u*25,LightElectric,.68f,.06f);
                }
            }
            if (sim.R.holding)
            {
                var gravity=sim.R.gravity;
                if (gravity.Binary)
                {
                    Light(PxToWorld(gravity.ax,gravity.ay),EffectPixel*50,LightGravity,.68f);
                    Light(PxToWorld(gravity.bx,gravity.by),EffectPixel*50,LightFrost,.68f);
                }
                else Light(PxToWorld(sim.R.hx,sim.R.hy),EffectPixel*42,gravity.White ? LightFrost : LightGravity,.35f);
            }
            var sun = sim.R.stellar;
            if (sun.Sun)
            {
                Vector3 center = PxToWorld(sun.sx,sun.sy);
                float reach = (float)sun.Radius(sim.RadK)/PxPerUnit;
                Light(center,reach*3.6f,new Color(1,.39f,.08f),1.1f+.37f*(float)sun.Heat);
                float rise = Mathf.Sin(Mathf.PI*Mathf.Clamp01((float)((sim.R.t-sun.flareAt)/Sim.SweepSim.SolarArcDuration)));
                if (rise > .02f)
                    Light(center+new Vector3(Mathf.Cos((float)sun.angle),-Mathf.Sin((float)sun.angle))*((float)sun.reach/PxPerUnit*rise),
                          reach*2,new Color(1,.55f,.15f),1.5f*rise);
            }
            foreach (var star in sim.R.novas)
            {
                float heat = NovaHeat(star.eaten), fuse = NovaFuse(star);
                float reach = 59 + 22 * heat + 21 * fuse;
                var tint = Color.Lerp(new Color(1,.45f,.1f), new Color(1,.91f,.63f), fuse);
                Light(PxToWorld(star.x, star.y), EffectPixel * reach, tint, .58f + .26f * heat + .45f * fuse * NovaMotion);
            }
            foreach(var orb in sim.R.orbs)Light(PxToWorld(orb.x,orb.y),EffectPixel*23,LightElectric,.35f);
            foreach(var cell in sim.R.p5Lines)if(cell.grid && sim.R.t<cell.until)Light(PxToWorld((cell.x+cell.x2)*.5,(cell.y+cell.y2)*.5),EffectPixel*36,LightElectric,.3f);
            foreach (var m in sim.R.mines)
            {
                if (m.attached == null && m.chainDelay < 0) continue;
                float heat = MineHeat(m);
                Light(PxToWorld(m.x, m.y), EffectPixel * (24 + heat * 15),
                      new Color(1, .16f, .045f), .38f + .74f * heat * MineMotion);
            }
            if(sim.Lv("w_mine_a")>0)for(int i=0;i+1<sim.R.mines.Count && slot<LaserLightLimit;i++)WriteSurfaceLight(slot++,PxToWorld(sim.R.mines[i].x,sim.R.mines[i].y),PxToWorld(sim.R.mines[i+1].x,sim.R.mines[i+1].y),EffectPixel*20,new Color(1,.25f,.35f),.35f,.06f);
            foreach(var meteor in meteors)if(meteor.sr!=null)Light(meteor.sr.transform.position,EffectPixel*32,LightFire,.5f);
            foreach(var missile in sim.R.missiles)Light(PxToWorld(missile.x,missile.y),EffectPixel*18,LightFire,.25f);
            foreach (var shot in railShots)
            {
                if (slot == LaserLightLimit) break;
                if (!shot.view.enabled || shot.progress >= 1 || RailMotion <= 0) continue;
                var head = shot.origin + shot.direction * (shot.length * shot.progress);
                Light(head, EffectPixel * 39 * shot.width, shot.returning ? RailReturnLight : LightGold, 1.24f * RailMotion);
            }
        }

        public void DrawLaserSurfaceLighting() {
            if(sim==null || sim.R==null)return;
            if(laserLightRun!=sim.R){System.Array.Clear(laserLightUntil,0,LaserLightLimit);laserLightRun=sim.R;}
            MovingSurfaceLights();
            int active = 0;
            for (int i = 0; i < LaserLightLimit; i++) {
                var end = laserLightB[i];
                end.w = Time.time<surfaceLightStart[i]?0:Mathf.Clamp01((laserLightUntil[i] - Time.time) / Mathf.Max(.001f,surfaceLightFade[i]));
                if (laserLightRun != sim.R || sim.R.over || !laserSurfaceLighting) end.w = 0;
                laserLightB[i] = end;
                if (end.w <= 0) continue;
                ref var segment = ref activeSegments[active++];
                segment.start = laserLightA[i];
                segment.delta = (Vector2)end - segment.start;
                segment.lengthSquared = Mathf.Max(.0001f, segment.delta.sqrMagnitude);
                segment.radius = laserLightA[i].z;
            }
            if (active == 0) {
                FinishLightViews(0);
                return;
            }
            if (laserSurfaceMaterial == null) {
                var shader = Resources.Load<Shader>("vfx/LaserSurfaceLight");
                if (shader == null) return;
                laserSurfaceMaterial = new Material(shader);
            }
            laserSurfaceMaterial.SetVectorArray("_LightA", laserLightA);
            laserSurfaceMaterial.SetVectorArray("_LightB", laserLightB);
            laserSurfaceMaterial.SetVectorArray("_LightColor", surfaceLightColor);
            int used = 0;
            for (int index = 0; index < usedJunkViews; index++) {
                var source = views[index];
                if (!source.enabled || source.sprite == null) continue;
                // Skip distant sprites before submitting their overlay draw call.
                if (!ReachesDebris(source.bounds, active)) continue;
                if (used == laserLitViews.Count) {
                    var overlay = new GameObject("Laser surface light").AddComponent<SpriteRenderer>();
                    overlay.transform.SetParent(transform, false);
                    overlay.sharedMaterial = laserSurfaceMaterial;
                    laserLitViews.Add(overlay);
                }
                var light = laserLitViews[used++];
                light.enabled = true;
                light.sprite = source.sprite;
                light.color = source.color;
                light.flipX = source.flipX; light.flipY = source.flipY;
                light.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                light.transform.localScale = source.transform.lossyScale;
                light.sortingLayerID = source.sortingLayerID;
                light.sortingOrder = source.sortingOrder + 1;
            }
            FinishLightViews(used);
        }
    }
}
