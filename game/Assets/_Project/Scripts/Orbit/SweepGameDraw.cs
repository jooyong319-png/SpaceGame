using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🪐 궤도 그리기 — 행성 · 잔해 · 도구 (09-28 나눔)
    public partial class SweepGame
    {
        // ───────────────────────────────── 궤도 · 지구 (궤도마다 카메라가 물러난다 §1-5)

        // 🪐 행성마다 크기 · 대기 빛 · 띠 색 (지구 · 달 · 화성 · 목성 · 토성)
        static readonly float[] PlanetR = { 118, 80, 96, 150, 104, 64, 130, 125, 58, 70, 110, 96, 162 };   // 9 오르트 · 10 태양권 계면 · 11 성간 (09-27)   // 5 소행성대(세레스) · 6 천왕성 · 7 해왕성 · 8 카이퍼(명왕성)
        static readonly Color[] AtmoCol = { new Color(0.35f, 0.6f, 1f, 0.35f), new Color(0.8f, 0.8f, 0.85f, 0.06f), new Color(1f, 0.5f, 0.35f, 0.18f), new Color(1f, 0.8f, 0.55f, 0.2f), new Color(1f, 0.9f, 0.6f, 0.16f) , new Color(0.7f, 0.65f, 0.6f, 0.05f), new Color(0.55f, 0.9f, 0.95f, 0.3f), new Color(0.3f, 0.45f, 1f, 0.35f), new Color(0.85f, 0.8f, 0.75f, 0.05f), new Color(0.75f, 0.9f, 1f, 0.12f), new Color(1f, 0.45f, 0.8f, 0.35f), new Color(0.55f, 0.4f, 1f, 0.2f), new Color(.14f,.93f,.84f,.18f) };
        static readonly Color[] BandCol = { new Color(0.43f, 0.55f, 0.78f), new Color(0.6f, 0.6f, 0.66f), new Color(0.8f, 0.45f, 0.35f), new Color(0.8f, 0.62f, 0.42f), new Color(0.85f, 0.75f, 0.5f) , new Color(0.62f, 0.55f, 0.48f), new Color(0.5f, 0.78f, 0.82f), new Color(0.38f, 0.5f, 0.9f), new Color(0.7f, 0.66f, 0.62f), new Color(0.72f, 0.85f, 0.95f), new Color(0.9f, 0.45f, 0.7f), new Color(0.45f, 0.38f, 0.75f), new Color(.16f,.62f,.70f) };
        int shownPlanet = -1;
        Material planetDefault, earthSurface, orbitSurface, saturnRings;
        static readonly int EarthClock = Shader.PropertyToID("_EarthClock");
        static readonly int OrbitClock = Shader.PropertyToID("_OrbitClock");
        static readonly int OrbitId = Shader.PropertyToID("_OrbitId");

        static Material LoadSurface(string path)
        {
            var shader = Resources.Load<Shader>(path);
            return shader != null && shader.isSupported ? new Material(shader) : null;
        }

        void SelectPlanet(int index, Sprite[] frames)
        {
            shownPlanet = index;
            if (planetDefault == null) planetDefault = earth.sharedMaterial;
            if (frames != null)
            {
                if (index == 0)
                {
                    if (earthSurface == null) earthSurface = LoadSurface("vfx/EarthSurface");
                }
                else
                {
                    if (orbitSurface == null) orbitSurface = LoadSurface("vfx/OrbitSurface");
                    if (orbitSurface != null) orbitSurface.SetFloat(OrbitId, index);
                }
            }

            var surface = index == 0 ? earthSurface : orbitSurface;
            earth.sharedMaterial = frames != null && surface != null ? surface : planetDefault;
            earth.sprite = frames != null ? frames[0] : PlanetArt.Get(index);
            if (index == 4 && frames != null && orbitSurface != null && saturnRings == null)
            {
                saturnRings = new Material(orbitSurface.shader);
                saturnRings.EnableKeyword("SATURN_RING");
            }
            ringB.sharedMaterial = ringF.sharedMaterial = index == 4 && saturnRings != null ? saturnRings : planetDefault;
        }

        void DrawWorld()
        {
            float slide=0;
            int pi=hud==null?sim.DisplayOrbit:hud.NavigationView(sim.DisplayOrbit,out slide);
            int sky = sim.M.endless ? SweepSim.Mobius : pi;
            var o = SweepSim.Orbits[sky];
            if (sim.HomeFlight) pi = SweepSim.OrbitOrder[sim.HomeRank];
            else ExitHomeSky();
            SetSkyDetails(sky);
            BeginOptics(sky);
            var offset=Vector3.right*(slide*410/PxPerUnit);
            earth.transform.position=atmo.transform.position=atmoDash.transform.position=offset;
            ringB.transform.position=ringF.transform.position=offset;
            var frames = PlanetFrames(pi);
            if (pi != shownPlanet) SelectPlanet(pi,frames);
            // Use a fixed silhouette. Move the weather and light on the original texel grid.
            float seconds = hud != null && hud.reduceMotion ? 6f : t;
            if (frames != null)
            {
                var surface = pi == 0 ? earthSurface : orbitSurface;
                if (surface != null)
                {
                    surface.SetFloat(pi == 0 ? EarthClock : OrbitClock, seconds);
                    // Use the original pixel-art cloud frames during cruise. Animation
                    // and the lit surface stay on the same source texel grid.
                    bool cruising = hud != null && hud.Cruise.Motion > 0;
                    int frame = cruising ? (int)(hud.Cruise.Seconds*1.65f)%frames.Length : 0;
                    if (earth.sprite != frames[frame]) earth.sprite=frames[frame];
                }
                else earth.sprite = frames[(int)(Time.time * 3f) % frames.Length];
            }
            if (pi == 4 && saturnRings != null) saturnRings.SetFloat(OrbitClock, seconds);
            earthR = Mathf.Lerp(earthR, PlanetR[pi], 1 - Mathf.Exp(-Time.deltaTime * 2.5f));
            float d = earthR * 2 / PxPerUnit*(1-.32f*Mathf.Abs(slide));
            earth.transform.localScale = Vector3.one * d / earth.sprite.bounds.size.x;
            // Let the original map fade back in as the boss releases the camera.
            earth.color = StationRigActive || SectorRigActive
                ? Color.Lerp(Color.white,new Color(.38f,.46f,.60f),bossFrameWeight)
                : Color.white;
            float spin = hud == null ? 0 : hud.Cruise.Motion*6.5f*Mathf.Sin(.145f*hud.Cruise.Seconds);
            earth.transform.rotation = Quaternion.Euler(0, 0, pi == 3 || pi == 4 || pi == SweepSim.Mobius ? 0 : -8f+spin);
            atmo.color = AtmoCol[pi];
            atmo.transform.localScale = Vector3.one * d * 1.45f / glow.bounds.size.x;
            { var ac = AtmoCol[pi]; ac.a *= 0.45f; atmoDash.color = ac; atmoDash.transform.localScale = atmo.transform.localScale; atmoDash.transform.rotation = Quaternion.Euler(0, 0, t * 5f); }   // 대기 둘레 옅은 점선 테가 천천히 돎
            rim.transform.localScale = Vector3.one * (d + 0.12f) / ring.bounds.size.x;
            rim.color = new Color(1f, 0.87f, 0.58f, 0);                                  // 행성 둘레 노란 고리 — 없앰 (09-24)
            // 토성 — 고리가 행성을 감싼다 (띠 안쪽까지만)
            bool saturn = pi == 4;
            ringB.enabled = ringF.enabled = saturn;
            if (saturn)
            {
                ringB.color = ringF.color = earth.color;
                float rw = (float)o.bi * 0.95f * 2 / PxPerUnit*(1-.32f*Mathf.Abs(slide));
                var sc = new Vector3(rw / ringB.sprite.bounds.size.x, rw * 0.3f / ringB.sprite.bounds.size.y, 1);
                ringB.transform.localScale = ringF.transform.localScale = sc;
                ringB.transform.rotation = ringF.transform.rotation = Quaternion.Euler(0, 0, -6f);
            }
            // 멀리 — 지구에선 달이, 화성 너머로는 작은 해가 보인다
            moon.enabled = sky == 0;
            if (pi == 0 && moon.sprite != PlanetArt.Get(1)) { moon.sprite = PlanetArt.Get(1); moon.color = Color.white; moon.transform.localScale = Vector3.one * 0.6f / moon.sprite.bounds.size.x; }
            bool geo = sky >= 2 && sky != SweepSim.Mobius;
            sun.enabled = sunCore.enabled = geo;
            if (geo)
            {
                float far = pi == 2 ? 1f : pi == 5 ? 0.8f : pi == 3 ? 0.6f : pi == 4 ? 0.42f : pi == 6 ? 0.3f : pi == 7 ? 0.22f : 0.15f;   // 멀수록 해가 작다
                float pulse = (1f + 0.03f * Mathf.Sin(t * 0.8f)) * far;
                sun.transform.localScale = Vector3.one * 7.5f * pulse / glow.bounds.size.x;
                sunCore.transform.localScale = Vector3.one * 0.5f * pulse / disc.bounds.size.x;
            }
            float inner = (float)(SweepSim.Orbits[sim.S.orbit].bi / sim.Bo);
            if (Mathf.Abs(inner - bandInner) > 0.001f) { bandInner = inner; bandSprite = Ring(256, inner); band.sprite = bandSprite; }
            float outer = (float)sim.Bo * 2 / PxPerUnit;
            band.transform.localScale = new Vector3(outer / bandSprite.bounds.size.x, outer * (float)SweepSim.Tilt / bandSprite.bounds.size.y, 1);
            Color bc = BandCol[sky];
            bc.a = 0.018f + bandLit * 0.02f; band.color = bc;                               // 띠 채움은 아주 옅게 — 궤도선이 주인공
            bandGlow.transform.localScale = new Vector3(outer * 1.004f / thinRing.bounds.size.x, outer * 1.004f * (float)SweepSim.Tilt / thinRing.bounds.size.y, 1);
            bandGlow.color = new Color(1f, 0.85f, 0.5f, bandLit * 0.8f + edgeGlow * 0.3f);   // 케슬러 — 바깥 궤도선이 빛난다
            float tilt = (float)SweepSim.Tilt;
            for (int k = 0; k < 5; k++)
            {
                float rk = Mathf.Lerp(inner, 1f, k / 4f), w = outer * rk; bool edgeK = k == 0 || k == 4;
                trackRoot[k].localScale = new Vector3(w / thinRing.bounds.size.x, w * tilt / thinRing.bounds.size.y, 1);
                tracks[k].transform.localRotation = Quaternion.Euler(0, 0, (t * 0.22f / Mathf.Pow(rk, 1.5f) * (float)o.spin) * Mathf.Rad2Deg * 0.6f);   // 점선이 궤도를 따라 흐름 (안쪽일수록 빠르게 · 빛점과 같은 방향)
                var tc = Color.Lerp(bc, Color.white, 0.45f); tc.a = (k == 0 ? 0.16f : edgeK ? 0.3f : 0.11f) + bandLit * 0.15f; tracks[k].color = tc;   // 한 단계 어둡게 · 잔해가 먼저
            }
            // 빛점 — 안쪽 궤도일수록 빨리 돈다 (케플러 느낌). 뒤쪽 반은 행성 뒤로
            for (int i = 0; i < trackDots.Length; i++)
            {
                int k = i % 5; float rk = Mathf.Lerp(inner, 1f, k / 4f), R = outer * 0.5f * rk;
                float a = dotPhase[i] + t * 0.22f / Mathf.Pow(rk, 1.5f) * (float)o.spin;
                var dv = trackDots[i]; dv.transform.position = new Vector3(Mathf.Cos(a) * R, Mathf.Sin(a) * R * tilt, 0);
                dv.sortingOrder = Mathf.Sin(a) < 0 ? 3 : 6;
                var dc = Color.Lerp(bc, Color.white, 0.7f); dc.a = i % 2 == 1 ? 0 : 0.55f + 0.25f * Mathf.Sin(t * 3 + i); dv.color = dc;   // 빛점 절반만
                dv.transform.localScale = Vector3.one * (k == 0 || k == 4 ? 0.09f : 0.065f) / square.bounds.size.x;   // 네모 빛점
            }
            if (sim.HomeFlight) FlyBy(pi);
        }

        // 👁 10-07 사장님 「출발에서 쓰레기들 크기가 너무 작다」 — 그리는 크기만 종류별로 키운다 (맞는 판정 r 은 그대로 · 작은 것일수록 더)
        static readonly float[] KindVis = { 1.45f, 1.3f, 1.15f, 1.2f, 1.25f, 1.25f, 1f };   // 조각 · 위성 · 로켓 · 금고 · 연료통 · 탱크 · 큰 잔해
        /// <summary>🛰 관문 그림 반 폭 (월드) — DrawJunk 의 관문 크기와 같은 셈 (HUD 방어막 원 · 이름표 자리)</summary>
        public float GateVisHalf => (float)SweepSim.Types[SweepSim.Big].r * JunkVis * 2.6f / PxPerUnit * KindVis[SweepSim.Big] * 1.3f * 1.7f * (float)sim.GateSz * 0.5f * (sim.GateJunk != null ? DepthAt(sim.GateJunk.y) : 1f);
        SpriteRenderer olK, olW; int olN = -1;
        readonly SpriteRenderer[] targetMarks = new SpriteRenderer[16], gateHeat = new SpriteRenderer[3];
        /// <summary>👾 11-10 관문 테두리 — Resources/gate_ol 의 검정(3px) · 흰(바깥 2px) 실루엣을 관문 뒤에 겹친다 (셰이더 없이 · 그림은 관문 그림에서 만들어 둠)</summary>
        void P5TargetMark(Junk d, SpriteRenderer v)
        {
            if (sim.Lv("z7_mark") <= 0 || sim.R.t >= d.markUntil) return;
            float rawR = (float)sim.WeakMarkRadius / 0.35f / PxPerUnit, k = rawR > 0 ? v.bounds.extents.x / rawR : 1;   // 임시값
            Vector3 center = v.bounds.center + (PxToWorld(d.x + d.markX, d.y + d.markY) - PxToWorld(d.x, d.y)) * k; center.z = v.transform.position.z;
            float spread = Mathf.Max(EffectPixel*8,v.bounds.extents.x*.25f), arm=spread*.55f;
            float remaining=(float)(d.markUntil-sim.R.t),alpha=Mathf.Clamp01(remaining/.35f);
            for(int i=0;i<16;i++) {
                int n=i%8,corner=n/2;bool horizontal=n%2==0,outline=i<8;
                float sx=corner%2==0?-1:1,sy=corner<2?-1:1;
                if(targetMarks[i]==null)targetMarks[i]=Make(square,center,.1f,Color.white,120);
                var m=targetMarks[i];m.enabled=true;m.sortingOrder=v.sortingOrder+(outline?4:5);
                m.color=outline?new Color(.03f,.02f,.01f,alpha):new Color(1f,.7f,.15f,alpha);
                m.transform.position=EffectSnap(center+new Vector3(sx*(spread-(horizontal?arm*.5f:0)),sy*(spread-(horizontal?0:arm*.5f))));
                float width=EffectPixel*(outline?4:2);
                m.transform.localScale=new Vector3((horizontal?arm:width)/square.bounds.size.x,(horizontal?width:arm)/square.bounds.size.y,1);
            }
        }

        void P5GateHeat(Junk d, SpriteRenderer v)
        {
            if (sim.Lv("z4_heat") <= 0 || sim.R.t >= sim.R.heatUntil) return;
            int left = Mathf.Clamp(Mathf.CeilToInt((float)(sim.R.heatUntil - sim.R.t)), 0, 3);
            for (int i = 0; i < left; i++) { if (gateHeat[i] == null) gateHeat[i] = Make(square, v.bounds.center, 0.1f, Amber, 119); var line = gateHeat[i]; line.enabled = true; line.sortingOrder = v.sortingOrder + 3; line.color = Amber; line.transform.position = v.bounds.center + new Vector3((i - 1) * v.bounds.extents.x * 0.25f, v.bounds.extents.y * 0.65f); line.transform.localScale = new Vector3(v.bounds.extents.x * 0.12f, 2f / PxPerUnit, 1); }   // 임시값
        }
        bool BossAttackOutline => sim.BossPatternsEnabled && !sim.R.over && sim.Boss.kind >= BossPatternKind.AbsorbAttack && sim.Boss.phase > 0 && !sim.Boss.success;
        Color GateOutlineColor(Junk d)
        {
            if (hud != null && hud.BossArrivalActive) return hud.ArrivalOutline;
            if (sim.BossStunned)return (Color)BPOk;
            if (sim.Boss.phase==3 && sim.Boss.kind==BossPatternKind.MoonVault && sim.Boss.shield>0)
                return new Color(.78f,.87f,.95f);
            if (BossAttackOutline&&sim.SignatureActive)return (Color)SignatureColor;
            if (BossAttackOutline&&sim.Boss.kind==BossPatternKind.Targets)return new Color(.37f,.91f,.68f);
            if (BossAttackOutline&&sim.Boss.kind==BossPatternKind.Replica)return new Color(.32f,.84f,1f);
            if (BossAttackOutline&&sim.Boss.kind==BossPatternKind.Projectiles)return new Color(1f,.58f,.15f);
            if (BossAttackOutline) return sim.Boss.kind==BossPatternKind.AbsorbAttack||sim.Boss.kind==BossPatternKind.AbsorbShield?(Color)BPAbsorb:new Color(1f, 0.18f, 0.24f);
            bool last = sim.GateUp && SweepSim.RemainingGateLines(d.hp, d.max, sim.GateLines) == 1;
            return !sim.GateUp ? new Color(0.62f, 0.85f, 1f) : last && Mathf.Repeat(Time.time, 0.6f) < 0.3f ? Color.white : new Color(1f, 0.8f, 0.38f);
        }
        void GateOutline(Junk d, Vector3 pos, Vector3 sc, Quaternion rot, float a)
        {
            int fr = Mathf.Clamp(sim.BossRank, 0, 10);
            if (olK == null) { olW = Make(disc, pos, 0.1f, Color.white, 114); olK = Make(disc, pos, 0.1f, Color.black, 115); }
            if (olN != fr) { olN = fr; olK.sprite = Resources.Load<Sprite>("gate_ol/gate_" + fr + "_olk"); olW.sprite = Resources.Load<Sprite>("gate_ol/gate_" + fr + "_olw"); }
            if (olK.sprite == null || olW.sprite == null) return;
            bool last = sim.GateUp && SweepSim.RemainingGateLines(d.hp, d.max, sim.GateLines) == 1;
            Color w = GateOutlineColor(d);
            bool aimed = false; var R = sim.R; if (R != null && sim.GateUp) { double dx = d.x - R.ax, dy = d.y - R.ay, rr = SweepSim.Types[d.k].r * sim.JunkK * sim.GateSz; aimed = dx * dx + dy * dy < rr * rr; }   // 🎯 11-10 조준점이 관문 위 — 「겨눠야 깨진다」를 알려 준다 (범위 피해로는 반응 안 함)
            if (aimed && !BossAttackOutline && !(last && w == Color.white) && (hud == null || !hud.BossArrivalActive)) { w = Color.Lerp(w, Color.white, 0.55f); sc *= 1.04f; }
            w.a = a; olW.color = w; olK.color = new Color(0, 0, 0, a);
            olK.enabled = olW.enabled = true;
            olK.transform.SetPositionAndRotation(pos, rot);
            olW.transform.SetPositionAndRotation(pos, rot);
            olK.transform.localScale = olW.transform.localScale = sc;
            olW.sortingOrder = 114; olK.sortingOrder = 115;
        }
        readonly SpriteRenderer[] p53Box = new SpriteRenderer[4], p53Shells = new SpriteRenderer[10];
        SpriteRenderer p53GateView; Junk p53GateBody;
        Vector3 P53GatePoint(double x, double y)
        {
            var point = PxToWorld(x, y);
            if (p53GateView == null || p53GateBody != sim.GateJunk) return point;
            float raw = (float)(sim.WeakMarkRadius / 0.35) / PxPerUnit;   // 임시값
            return p53GateView.bounds.center + (point - PxToWorld(p53GateBody.x, p53GateBody.y)) * (raw > 0 ? p53GateView.bounds.extents.x / raw : 1);
        }
        void P53JunkMark(Junk d, SpriteRenderer view)
        {
            var b = view.bounds;
            if (d.sig == SweepSim.GateSig) { p53GateView = view; p53GateBody = d; }
            if (d.att == Att.BBox && sim.Lv("z8_box") > 0)
                for (int n = 0; n < 4; n++)
                {
                    if (p53Box[n] == null) p53Box[n] = Make(square, b.center, 1, Amber, view.sortingOrder + 2);
                    p53Box[n].gameObject.layer = view.gameObject.layer;
                    var mark = p53Box[n]; mark.enabled = true; mark.sortingOrder = view.sortingOrder + 2;
                    mark.transform.position = b.center + new Vector3(n < 2 ? 0 : (n == 2 ? -b.extents.x : b.extents.x), n < 2 ? (n == 0 ? -b.extents.y : b.extents.y) : 0);
                    mark.transform.localScale = n < 2 ? new Vector3(b.size.x, 2f / PxPerUnit, 1) : new Vector3(2f / PxPerUnit, b.size.y, 1);   // 임시값
                }
            if (d.sig == SweepSim.GateSig && sim.SavedShells > 0)
                for (int n = 0; n < 10; n++)
                {
                    if (p53Shells[n] == null) p53Shells[n] = Make(square, b.center, 1, Amber, view.sortingOrder + 3);
                    var mark = p53Shells[n]; mark.enabled = true; mark.sortingOrder = view.sortingOrder + 3; mark.color = n < sim.SavedShells ? Amber : new Color(0.2f, 0.2f, 0.2f);
                    mark.transform.position = b.center + new Vector3((n - 4.5f) * b.size.x / 12, b.extents.y + 0.1f); mark.transform.localScale = new Vector3(b.size.x / 16, 3f / PxPerUnit, 1);   // 임시값
                }
        }
        // The pool can hand the same renderer to scrap, a pickup or a boss on consecutive frames.
        Material debrisReflection, debrisDefault;
        static readonly int PlanetLightId = Shader.PropertyToID("_PlanetLight");
        static readonly int RimLightId = Shader.PropertyToID("_RimLight");
        static readonly int GlintId = Shader.PropertyToID("_Glint");

        static readonly int ReliefId = Shader.PropertyToID("_Relief");

        // Linear colours in orbit ID order. Focus narrows the glint, relief separates lit
        // and shaded facets on pale or dark sprites. Earth and Mars retain their original response.
        static readonly (Vector3 face, Vector3 rim, float focus, float relief)[] DebrisLights =
        {
            (new(.028f, .46f, 1f),  new(.028f, .46f, 1f), 7.3f, 0f),    // Earth
            (new(.20f, .35f, .62f), new(.88f, .96f, 1f),  8.5f, .86f),  // Moon, silver
            (new(1f, .238f, .027f), new(1f, .238f, .027f),7.3f, 0f),    // Mars
            (new(1f, .215f, .07f),  new(1f, .61f, .31f),  5.1f, .28f),  // Jupiter, rust and cream
            (new(1f, .46f, .035f),  new(1f, .90f, .40f),  9.5f, .75f),  // Saturn, rings
            (new(.95f, .31f, .10f), new(.13f, .78f, 1f),  9.0f, .32f),  // Asteroid belt, copper and ore
            (new(.01f, .72f, .67f), new(.13f, 1f, .58f),  5.9f, .56f),  // Uranus, aurora
            (new(.05f, .14f, 1f),   new(.06f, .56f, 1f),  9.5f, .35f),  // Neptune, storm
            (new(.89f, .28f, .08f), new(.54f, .74f, 1f),  7.8f, .72f),  // Kuiper, frosted rock
            (new(.03f, .49f, .91f), new(.29f, .92f, 1f), 10.0f, .78f),  // Oort, ice
            (new(1f, .032f, .23f),  new(1f, .45f, .04f),  5.0f, .81f),  // Heliopause, plasma
            (new(.35f, .04f, .95f), new(.60f, .31f, 1f),  7.9f, 1f),    // Interstellar fractures
            (new(.045f, .72f, .64f), new(1f, .51f, .14f), 8.3f, .78f),   // Möbius
        };

        Material DebrisLight()
        {
            int orbit = sim.S.orbit;
            if (orbit >= DebrisLights.Length) return null;
            if (debrisReflection == null) debrisReflection = LoadSurface("vfx/DebrisReflection");
            if (debrisReflection == null) return null;
            var (face, rim, focus, relief) = DebrisLights[orbit];
            debrisReflection.SetVector(PlanetLightId, new Vector4(face.x, face.y, face.z, PlanetR[orbit] / PxPerUnit));
            debrisReflection.SetVector(RimLightId, new Vector4(rim.x, rim.y, rim.z, focus));
            debrisReflection.SetFloat(ReliefId, relief);
            debrisReflection.SetFloat(GlintId, hud != null && hud.reduceMotion ? 0f : 1f);
            return debrisReflection;
        }

        static bool ReflectiveScrap(Junk d)
        {
            if (d.sig != 0 || d.fuelDrop || d.cargoCache || d.charged || d.spotHeld || d.frz > 0 || d.att == Att.Ice) return false;
            return d.k == SweepSim.Chip || d.k == SweepSim.Sat || d.k == SweepSim.Rocket || d.k == SweepSim.Big;
        }

        int usedJunkViews;
        void DrawJunk()
        {
            var reflection = DebrisLight();
            var aim = new SweepSim.PrimaryAim(sim, aimPx.x, aimPx.y);
            bool preview = aimOn && !sim.R.over && sim.R.fuel > 0 && sim.Ship == 0 && !aim.Counter;
            Junk selected = preview && aim.SingleBeam ? aim.NearestBeam() : null;
            bool showFrost = !sim.R.over && (sim.Lv("w_frz_u") > 0 || sim.Lv("w_frz_a") > 0);
            Material frost = null;
            float ambient = sim.SignatureActive ? 1f - .57f * (float)sim.BossFocus : 1f;
            var list = sim.R.junk;
            foreach (var mark in targetMarks) if (mark != null) mark.enabled = false;
            foreach (var mark in gateHeat) if (mark != null) mark.enabled = false;
            foreach (var mark in p53Box) if (mark != null) mark.enabled = false;
            foreach (var mark in p53Shells) if (mark != null) mark.enabled = false;
            bool live = !sim.R.over;
            bool markPrices = sim.Lv("z0_price") > 0, scout = sim.Lv("z2_scout") > 0, ore = sim.Lv("z3_ore") > 0;
            bool slow = sim.Lv("z1_slow") > 0 && sim.R.aimStill >= 1;
            double radiusSquared = slow ? sim.AimRadius * sim.AimRadius : 0;
            if (olK != null) { olK.enabled = false; olW.enabled = false; }   // 👾 관문 테두리 — 관문이 그려질 때만 켠다
            int n = 0;
            bool lateOn = LateShip; if (lateOn) viewOf.Clear();
            SeeBegin();                                                          // 🎆 부서질 때 그림 크기 · 재질 (SweepGameVfx.cs)
            float boV = (float)(sim.Bo * SweepSim.Tilt) + 30, gateSz = (float)sim.GateSz;   // 🗺 앞뒤 순서는 띠 기준 · 작은 맵 관문 크기
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i];
                if (d.dead || d.BossConstruct) continue;
                while (views.Count <= n) { views.Add(Make(junkArt[0], Vector3.zero, 0.2f, Color.white, 10)); attViews.Add(Make(disc, Vector3.zero, 0.1f, Color.white, 12)); }
                var v = views[n]; var av = attViews[n]; n++;
                // The same pool slot can become a gate. Keep its silhouette and telegraphs together.
                int layer = d.sig == SweepSim.GateSig || d.charged ? 0 : sceneryLayer;
                if (v.gameObject.layer != layer) v.gameObject.layer = av.gameObject.layer = layer;
                if (lateOn) viewOf[d.id] = n - 1;
                if (d.sig == SweepSim.GateSig) lateGateId = d.id;
                double dh = lateOn ? LateHit(d) : d.hit;   // 🎯 11-10 탄이 닿을 때 번쩍 (SweepGameLate.cs)
                v.enabled = true;
                if(d.sig==SweepSim.GateSig && (ChargeRigActive||TeleportRigActive||StationRigActive||SectorRigActive)) {v.enabled=false;av.enabled=false;continue;}
                if(d.sig==SweepSim.GateSig && sim.BossPatternsEnabled && sim.Boss.kind==BossPatternKind.Teleport && sim.Boss.phase==2 && sim.Boss.t<SweepSim.BossTeleportAt) { v.enabled=false; av.enabled=false; continue; }
                var pos = PxToWorld(d.x, d.y);
                var tr = v.transform;
                Sprite s; Color c = Color.white;
                var px = d.sig == SweepSim.GateSig ? GatePx(sim.BossRank) : d.sp >= 0 ? SpeciesPx(d.sp) : null; if (px == null) px = JunkPx(d.k, d.id);   // 🛰 관문은 전용 그림   // 종 그림 먼저                                                // 🛰 픽셀랩 쓰레기 그림이 있으면 그걸로
                if (px != null) { s = px; if (d.k == SweepSim.Vault) c = Color.Lerp(Color.white, new Color(1f, 0.95f, 0.75f), 0.5f + 0.5f * Mathf.Sin(t * 6)); }
                else switch (d.k)
                {
                    case SweepSim.Sat: s = deadSat; break;
                    case SweepSim.Rocket: s = junkArt[2 % junkArt.Length]; break;
                    case SweepSim.Vault: s = deadSat; c = new Color(1f, 0.82f, 0.4f); c = Color.Lerp(c, Color.white, 0.2f + 0.2f * Mathf.Sin(t * 6)); break;
                    case SweepSim.Fuel: s = square; c = Green; break;
                    case SweepSim.Tank: s = disc; c = Red; break;
                    case SweepSim.Big: s = wreck; break;
                    default: s = junkArt[d.id % junkArt.Length]; break;
                }
                if (v.sprite != s) v.sprite = s;
                float dmg = 1f - (float)d.hp / Mathf.Max(1, d.max);
                if (d.max > 1) c = Color.Lerp(c, new Color(0.3f, 0.26f, 0.24f), dmg * 0.55f);   // 금 간 만큼 어두워진다
                if (d.frz > 0) c = Color.Lerp(c, Ice, 0.75f);                      // 냉동 빔 — 언 것
                if (markPrices && d.k == (sim.Frontier % 2 == 0 ? SweepSim.Sat : SweepSim.Vault) || scout && (d.k == SweepSim.Vault || d.att == Att.BBox) || ore && d.att == Att.Rock) c = Color.Lerp(c, Amber, 0.55f);   // 임시값
                if (slow && (d.x - sim.R.ax) * (d.x - sim.R.ax) + (d.y - sim.R.ay) * (d.y - sim.R.ay) <= radiusSquared) c = Color.Lerp(c, Amber2, 0.6f);   // 임시값
                c = PlanetTraitColor(d, c, dh > 0);
                if (dh > 0) c = Color.white;
                if (PerspectiveOn && dh <= 0) c = Color.Lerp(c, new Color(0.42f, 0.57f, 0.78f, c.a), 0.18f * Mathf.Clamp01((float)((SweepSim.EY - d.y) / (sim.Bo * SweepSim.Tilt))));   // 임시값: 먼 잔해 최대 18% 푸른 공기 원근
                if (ambient < 1f && d.sig != SweepSim.GateSig && !d.charged && !d.cargoCache && !d.fuelDrop)
                    c *= ambient;
                c.a = (float)d.fade;
                v.color = c;
                float r = (float)SweepSim.Types[d.k].r * JunkVis;   // 🗺 11-13 맵이 넓어지면 잔해도 (판정 · 그림 같이)
                float size = r * 2.6f / PxPerUnit * KindVis[d.k] * (dh > 0 ? 1.25f : 1f) * (px != null ? 1.3f : d.k == SweepSim.Fuel ? 0.6f : 1f) * (d.sig == 2 ? 1.9f : d.sig == 3 ? 1.5f : d.sig == 6 ? 1.5f : d.sig == SweepSim.GateSig ? 1.7f * gateSz : 1f) * DepthAt(d.y);   // 임시값: 깊이 그림 배율 0.85~1.15
                if (d.cargoCache) size *= 1.85f;
                if (d.fuelDrop) size *= 1.3f;
                float spriteScale = size / Mathf.Max(0.01f, s.bounds.size.x);
                tr.localScale = new Vector3(spriteScale, spriteScale * (px == null && d.k == SweepSim.Fuel ? 1.6f : 1f), 1);
                SeeJunk(d, dh > 0 ? size / 1.25f : size);
                tr.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, (float)d.rot * Mathf.Rad2Deg));
                int order = 10 + Mathf.Clamp((int)((d.y - SweepSim.EY + boV) / (2 * boV) * 99), 0, 99);   // 🗺 띠 위 → 아래 (전: 화면 600px 기준 · 넓은 맵에선 위아래가 한 층에 몰렸다)
                bool behind = !sim.M.endless && d.y < SweepSim.EY && (d.x - SweepSim.EX) * (d.x - SweepSim.EX) + (d.y - SweepSim.EY) * (d.y - SweepSim.EY) < earthR * earthR;
                P53JunkMark(d, v);
                v.sortingOrder = d.cargoCache || d.fuelDrop ? 112 : behind ? 3 : order;      // 지구 뒤로 지나가는 것
                if (debrisDefault == null) debrisDefault = v.sharedMaterial;
                var material = reflection != null && dh <= 0 && ReflectiveScrap(d) ? reflection : debrisDefault;
                if (showFrost && d.frz > 0 && dh <= 0 && d.sig == 0 && !d.charged && !d.fuelDrop && !d.cargoCache)
                {
                    if (frost == null) frost = FrozenScrapSurface();
                    material = frost ?? material;
                }
                if (d.sig == SweepSim.GateSig && dh <= 0 && d.frz <= 0)
                {
                    if (sim.BossRank == 0 && sim.Boss.phase == 0)
                        material = StationSurface(s, pos, tr.rotation) ?? material;
                    else if (sim.BossRank > 0)
                        material = OrbitHullSurface(s, pos, tr.rotation) ?? material;
                }
                PoseAbsorbCarrier(d, v, material);
                HighlightScrap(d,v,size,dmg,dh>0);
                if (preview && d.sig != SweepSim.GateSig && (aim.SingleBeam ? d == selected : aim.Covers(d)))
                    Coat(Finish.Acquired, v, SightInk, Vector4.zero, .88f);
                if (d.sig == SweepSim.GateSig)
                {
                    bool featured = sim.BossFocusActive || (hud != null && hud.BossArrivalActive);
                    if (featured) v.sortingOrder = 180;
                    else v.sortingOrder = 116;
                    GateOutline(d, pos, v.transform.localScale, v.transform.rotation, (float)d.fade);
                    P5TargetMark(d, v); P5GateHeat(d, v);
                    if (PerspectiveOn || featured) { olW.sortingOrder = v.sortingOrder - 2; olK.sortingOrder = v.sortingOrder - 1; }
                }
                // 부착물 — 가장자리에 붙어 함께 돈다 (§3-2)
                if (d.att == Att.None || d.att == Att.Cable) { av.enabled = false; continue; }
                av.enabled = true;
                Color ac = AttColor(d.att); ac.a = (float)d.fade;
                if (d.att == Att.Ice || d.att == Att.Armor)
                {   // 원 대신 쓰레기 색 — 얼음 = 하늘빛 · 장갑 = 쇳빛 (09-24)
                    av.enabled = false;
                    var vc = v.color; v.color = Color.Lerp(vc, d.att == Att.Ice ? new Color(0.62f, 0.88f, 1f, vc.a) : new Color(0.55f, 0.6f, 0.7f, vc.a), 0.55f);
                    continue;
                }
                else
                {
                    var ap = AttPx(d.att);                                                   // 🧷 픽셀랩 부착물 그림
                    av.sprite = ap != null ? ap : d.att == Att.BBox || d.att == Att.Det ? square : disc;
                    if (ap != null) ac = new Color(1f, 1f, 1f, (float)d.fade);
                    if ((d.att == Att.Det || d.att == Att.Beacon) && Mathf.Sin(t * 8 + d.id) < 0) ac = Color.Lerp(ac, new Color(0.35f, 0.35f, 0.4f, ac.a), 0.6f);
                    float ang = (float)d.rot + 0.9f;
                    av.transform.position = pos + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0) * size * 0.62f;
                    float asz = Mathf.Max(0.09f, size * (ap != null ? 0.62f : 0.42f));
                    av.transform.localScale = Vector3.one * asz / Mathf.Max(0.01f, av.sprite.bounds.size.x);
                }
                av.transform.rotation = v.transform.rotation;
                av.color = ac;
                av.sortingOrder = v.sortingOrder + 1;
            }
            for (int i = n; i < usedJunkViews; i++) { views[i].enabled = false; attViews[i].enabled = false; }
            usedJunkViews = n;
            FieldLighting();

            // 케이블 — 이어진 둘 사이 가는 선
            int cn = 0;
            foreach (var d in list)
            {
                var l = d.link1;
                if (d.dead || l == null || l.dead) continue;
                while (cableViews.Count <= cn) cableViews.Add(Make(pixel, Vector3.zero, 0.05f, new Color(0.56f, 0.63f, 0.72f, 0.7f), 9));
                var cv = cableViews[cn++]; cv.enabled = true;
                Vector3 a = PxToWorld(d.x, d.y), b = PxToWorld(l.x, l.y), dir = b - a;
                cv.transform.position = (a + b) / 2;
                cv.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                cv.transform.localScale = new Vector3(dir.magnitude / pixel.bounds.size.x, 0.03f / pixel.bounds.size.y, 1);
            }
            for (int i = cn; i < cableViews.Count; i++) cableViews[i].enabled = false;

            // 지구 보급 — 지구에서 올라와 청소선까지 (폭탄은 보라 · 연료는 초록)
            var pods = sim.R.pods; int pn = 0;
            if (live)
                foreach (var p in pods)
                {
                    if (!p.up || p.got) continue;
                    while (podViews.Count <= pn) podViews.Add(Make(square, Vector3.zero, 0.2f, Color.white, 80));
                    var pv = podViews[pn++]; pv.enabled = true;
                    var pspr = p.kind == 1 ? Prop(ref podRareSpr, "pod_rare") : Prop(ref podFuelSpr, "pod_fuel");   // 📦 보급 캡슐 (픽셀랩) — 초록 연료 · 보라 특수
                    var pp = PxToWorld(p.x, p.y);
                    pv.transform.position = pp;
                    var to = PxToWorld(aimPx.x, aimPx.y) - pp;
                    if (pspr != null)
                    {
                        pv.sprite = pspr; pv.color = Color.white;
                        pv.transform.localScale = Vector3.one * 0.75f / FullW(pspr);   // 09-27 0.5 → 0.75 (잔해 사이에서 안 보였다)
                        pv.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 3f + pn) * 12f);
                    if(p.kind!=1) Coat(Finish.Canister,pv,Color.white,new Vector4(0,pn,0,0),.92f);   // 살짝 흔들 — 방향대로 돌리면 눕거나 뒤집혔다
                    }
                    else
                    {
                        pv.color = p.kind == 1 ? Violet : Green;
                        pv.transform.localScale = new Vector3(0.16f / square.bounds.size.x, 0.28f / square.bounds.size.y, 1);
                        pv.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg - 90);
                    }
                    if (Random.value < 0.7f) Add(pixel, pp - to.normalized * 0.15f, 0.07f, p.kind == 1 ? Violet : Green, 0, 0.4f);   // 꼬리
                    { float pul = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f); var pc = p.kind == 1 ? Violet : Green;   // 📦 09-27 보급 — 숨 쉬는 빛 + 퍼지는 고리 (잔해 사이에서 보이게)
                      Add(glow, pp, 1.1f + 0.3f * pul, new Color(pc.r, pc.g, pc.b, 0.28f + 0.2f * pul), 7, 0.03f);
                      if (Time.time - podRingT > 0.35f) { podRingT = Time.time; Add(ring, pp, 0.3f, new Color(pc.r, pc.g, pc.b, 0.7f), 5, 0.45f, 1.4f); } }
                }
            for (int i = pn; i < podViews.Count; i++) podViews[i].enabled = false;

            // 드론
            var drs = sim.R.drones;
            if (dronePx == null) dronePx = Resources.Load<Sprite>("ship/drone");
            while (droneViews.Count < drs.Count) droneViews.Add(dronePx != null ? Make(dronePx, Vector3.zero, 0.42f, Color.white, 60) : Make(droneArt, Vector3.zero, 0.32f, Cyan, 60));   // 🤖 픽셀랩 드론
            for (int i = 0; i < droneViews.Count; i++)
            {
                bool on = i < drs.Count;
                droneViews[i].enabled = on;
                if (!on) continue;
                var dr = drs[i];
                var view = droneViews[i];
                float heat = Mathf.Clamp01(1 - (float)(sim.R.t - dr.lastShot) * 5f);
                float pixels = dr.merged ? 46 : i == 0 && sim.Lv("d_king") > 0 ? 39 : 30;
                view.sortingOrder = 125;
                view.transform.position = EffectSnap(PxToWorld(dr.x, dr.y));
                view.transform.localScale = Vector3.one * (pixels + heat * 3) * EffectPixel / FullW(view.sprite);
                view.transform.rotation = Quaternion.Euler(0,0,-(float)dr.a*Mathf.Rad2Deg);
                view.color = Color.Lerp(Color.white, new Color(.48f,1,1), heat);
                DroneWake(view,pixels,heat);
            }
        }

        internal float BossSightRadius { get; private set; }
        void DrawTools()
        {
            var R = sim.R;
            DrawNova();
            bool show = aimOn && !R.over;
            shipView.enabled = shipFlame.enabled = false;                 // 작은 배 없앰 — 조종실 포구에서 쏜다 (09-24)
            for (int i = 0; i < mineViews.Count || i < R.mines.Count; i++)
            {
                if (i >= mineViews.Count) mineViews.Add(Make(OrbitFxArt.Mine[0], Vector3.zero, 0.34f, Color.white, 64));
                var mv = mineViews[i]; bool on = !R.over && i < R.mines.Count; mv.enabled = on; if (!on) continue;
                var m = R.mines[i]; var mp = PxToWorld(m.x, m.y);
                float fly = (float)sim.MineArmSeconds;
                float travel = Mathf.Clamp01((fly - (float)m.t) / (fly * .85f));
                if (travel < 1)
                {
                    var from = PxToWorld(m.launchX, m.launchY);
                    mp = Vector3.Lerp(from, mp, travel) + Vector3.up * (Mathf.Sin(travel*Mathf.PI)*27*EffectPixel);
                }
                if (HasMineSurface())
                {
                    DrawMineSurface(mv, mp, m, travel);
                    continue;
                }
                mv.transform.position = mp;
                var mf = OrbitFxArt.Mine;
                bool blink = m.t <= 0 && ((int)(R.t * (m.attached == null ? 5 : 12)) + i) % 2 == 0;
                mv.sprite = mf[blink ? 0 : 1];
                mv.sortingOrder = 124;
                mv.color = Color.white;
                mv.transform.localScale = Vector3.one * (21 * EffectPixel / FullW(mv.sprite));
            }
            DrawPlanetTraits(R);
            DrawTurret(!R.over);
            float rangePixels = show && R.fuel > 0 ? DrawPrimaryRange() : 0;
            EndOptics();
            DrawBlackHole(R);
            Cursor.visible = true;
            if (!show) { if(reticleView!=null)reticleView.enabled=false; return; }
            var at = PxToWorld(aimPx.x, aimPx.y);
            bool fuel = R.fuel > 0;
            float wind = 1f - Mathf.Clamp01((float)(R.next / sim.Gap));
            if (retSpr == null) retSpr = Resources.Load<Sprite>("ship/reticle");
            if (reticleView == null && retSpr != null) reticleView = Make(retSpr, at, 1f, Color.white, 300);
            if (reticleView != null)
            {
                reticleView.enabled = hud == null || sim.GateJunk == null;
                // Recoil moves the brackets, never the simulation boundary.
                float bracket = rangePixels > 0 ? Mathf.Clamp(rangePixels * 1.2f, 20, 44) : 37;
                float sc = EffectPixel * bracket * (1 + .14f * retKick);
                retKick = Mathf.MoveTowards(retKick, 0, Time.deltaTime * 6f);
                BossSightRadius = .48f*sc/EffectPixel;
                reticleView.transform.position = at; reticleView.transform.rotation = Quaternion.identity;
                reticleView.transform.localScale = Vector3.one * sc / retSpr.bounds.size.x;
                float spinHeat = (float)sim.SpinFrac;
                reticleView.color = fuel ? Color.Lerp(new Color(1f, 1f, 1f, sim.Boss.phase>0 ? 1f : 0.75f + 0.2f * wind), new Color(1f, 0.32f, 0.26f, spinHeat >= 0.99f ? 0.75f + 0.25f * Mathf.Sin(t * 18f) : 0.95f), spinHeat) : new Color(0.45f, 0.48f, 0.55f, 0.6f);
            }
        }

    }
}
