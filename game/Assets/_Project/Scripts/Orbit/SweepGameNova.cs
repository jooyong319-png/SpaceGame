using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    public partial class SweepGame
    {
        sealed class NovaView
        {
            public NovaStar star;
            public SpriteRenderer core, art;
            public SpriteRenderer[] rays = new SpriteRenderer[4];
            public SpriteRenderer[] range = new SpriteRenderer[24];
            public SpriteRenderer[] brackets = new SpriteRenderer[8];
            public float born, pulse;
        }

        sealed class NovaBlastView
        {
            public SpriteRenderer[] outer = new SpriteRenderer[8];
            public SpriteRenderer[] inner = new SpriteRenderer[8];
            public Vector3 at;
            public float radius, age;
        }

        // One shared shader for both the seed and the outward pulse. The property block
        // is copied by Unity per renderer, so twin stars can be at different stages.
        sealed class NovaWave
        {
            public SpriteRenderer sprite;
            public Vector3 at;
            public float radius, age, heat, seed;
        }

        readonly List<NovaWave> novaWaves = new List<NovaWave>();
        const float NovaWaveDuration = .56f;
        SweepRun novaWaveRun;
        Material novaSurface;
        MaterialPropertyBlock novaProperties;
        static readonly int NovaGridId = Shader.PropertyToID("_NovaGrid");
        static readonly int NovaPhaseId = Shader.PropertyToID("_NovaPhase");

        bool HasNovaSurface()
        {
            if (novaProperties == null)
            {
                novaProperties = new MaterialPropertyBlock();
                var shader = Resources.Load<Shader>("vfx/NovaSurface");
                if (shader && shader.isSupported) novaSurface = new Material(shader);
            }
            return novaSurface != null;
        }

        static float NovaHeat(int eaten) => Mathf.Clamp01(eaten / 20f);
        static float NovaFuse(NovaStar star) => Mathf.SmoothStep(0, 1, (1.15f - (float)star.t) / 1.15f);
        float NovaMotion => hud != null && hud.reduceMotion ? 0 : Mathf.Clamp01(FlashMul);

        void ShowNovaSurface(SpriteRenderer sr, Vector3 center, float width, float radius,
                             float heat, float clock, float pulseOrSeed, float fuseOrTop, bool wave)
        {
            sr.enabled = true;
            sr.transform.position = center;
            sr.transform.localScale = Vector3.one * (width * EffectPixel / square.bounds.size.x);
            novaProperties.SetVector(NovaGridId, new Vector4(width, radius, heat, NovaMotion));
            novaProperties.SetVector(NovaPhaseId, new Vector4(clock, pulseOrSeed, fuseOrTop, wave ? 1 : 0));
            sr.SetPropertyBlock(novaProperties);
        }

        void StartNovaWave(Vector3 center, float radius, int eaten)
        {
            if (novaWaveRun != sim.R) ClearNovaWaves();
            NovaWave wave = null;
            foreach (var item in novaWaves)
                if (!item.sprite.enabled) { wave = item; break; }
            if (wave == null)
            {
                wave = new NovaWave { sprite = Make(square, center, 1, Color.white, 128) };
                wave.sprite.sharedMaterial = novaSurface;
                novaWaves.Add(wave);
            }
            wave.at = center;
            wave.radius = radius;
            wave.heat = NovaHeat(eaten);
            wave.seed = Mathf.Repeat(center.x * .73f + center.y * .39f, 2 * Mathf.PI);
            wave.age = 0;
            wave.sprite.enabled = true;
        }

        void ClearNovaWaves()
        {
            foreach (var wave in novaWaves) wave.sprite.enabled = false;
            novaWaveRun = sim.R;
        }

        void DrawNovaWaves(float dt)
        {
            if (novaWaves.Count == 0) return;
            if (novaWaveRun != sim.R || sim.R == null || sim.R.over) { ClearNovaWaves(); return; }
            foreach (var wave in novaWaves)
            {
                if (!wave.sprite.enabled) continue;
                wave.age += dt;
                if (wave.age >= NovaWaveDuration) { wave.sprite.enabled = false; continue; }
                // e.v is the simulation's blast radius. Project it again during camera zoom.
                float radius = wave.radius / EffectPixel;
                float fromTop = PixH - cam.WorldToScreenPoint(wave.at).y;
                ShowNovaSurface(wave.sprite, EffectSnap(wave.at), 2 * Mathf.Ceil(radius + 2), radius,
                                wave.heat, wave.age / NovaWaveDuration, wave.seed, fromTop, true);
            }
        }

        static Sprite[] suns;
        static Sprite[] SunFrames => suns != null && suns[0] != null ? suns : (suns = BuildSuns());
        static Sprite[] BuildSuns()
        {
            // Native pixel grid. Discrete colour bands keep the corona readable over the planet.
            const int w = 45;
            var result = new Sprite[12];
            for(int f=0; f<result.Length; f++)
            {
                float phase = 2*Mathf.PI*f/result.Length;
                var tex = new Texture2D(w,w,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
                var px = new Color32[w*w];
                for(int y=-22;y<=22;y++)for(int x=-22;x<=22;x++)
                {
                    float r = Mathf.Sqrt(x*x+y*y);
                    float a = Mathf.Atan2(y,x);
                    float wave = Mathf.Sin(7*a+phase)+Mathf.Sin(11*a-phase)+Mathf.Sin(4*a-phase);
                    float fire = r-wave*1.9f;
                    float cross = Mathf.Min(Mathf.Abs(x),Mathf.Abs(y));
                    if (fire > 16 && cross > 0) continue;
                    px[(y+22)*w+x+22] = r<6 || cross==0 && r<19 ? new Color32(255,255,239,255)
                        : r<9+wave*.5f || cross<=1 && r<13 ? new Color32(255,236,134,255)
                        : fire<12 || r<10 ? new Color32(255,163,33,255)
                        : fire<14 || r<11 ? new Color32(255,82,15,255)
                        : new Color32(177,45,26,242);
                }
                tex.SetPixels32(px); tex.Apply(false,true);
                result[f] = Sprite.Create(tex,new Rect(0,0,w,w),new Vector2(.5f,.5f),w,0,SpriteMeshType.FullRect);
                result[f].hideFlags = HideFlags.HideAndDontSave;
            }
            return result;
        }
        /// <summary>그림 1칸 = 1080 화면 기준 2px — 늘이거나 줄이지 않는다 (11-29 사장님 「픽셀 수가 달라져서 아쉽다」)</summary>
        float NovaArtPx => EffectPixel;   // 임시값: 2px
        static VfxSheet VNovaBlast => Sheet("vfx_nova_blast", 14);   // 고리 폭발 (PixelLab · 빈 끝 두 장 잘라 냄)
        readonly List<NovaView> novaBody = new List<NovaView>();
        readonly List<NovaBlastView> novaBlasts = new List<NovaBlastView>();
        static readonly Color NovaGold = new Color(1f, 0.76f, 0.28f, 1f);
        static readonly Color NovaWhite = new Color(1f, 0.98f, 0.85f, 1f);

        SpriteRenderer NovaPixel(int order)
        {
            return Make(pixel, Vector3.zero, 0.02f, NovaGold, order);
        }

        void NovaSegment(SpriteRenderer sr, Vector3 a, Vector3 b, float width, Color color)
        {
            var d = b - a;
            sr.enabled = color.a > 0 && d.sqrMagnitude > 0.000001f;
            if (!sr.enabled) return;
            sr.transform.position = (a + b) * 0.5f;
            sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            sr.transform.localScale = new Vector3(d.magnitude / pixel.bounds.size.x, width / pixel.bounds.size.y, 1);
            sr.color = color;
        }

        NovaView NovaBodyFor(NovaStar star)
        {
            foreach (var v in novaBody) if (v.star == star) return v;
            NovaView view = null;
            foreach (var v in novaBody) if (v.star == null) { view = v; break; }
            if (view == null)
            {
                view = new NovaView();
                if (HasNovaSurface())
                {
                    view.art = Make(square, Vector3.zero, 1, Color.white, 131);
                    view.art.sharedMaterial = novaSurface;
                }
                else
                {
                    view.core = NovaPixel(120);
                    for (int i = 0; i < 4; i++) view.rays[i] = NovaPixel(119);
                }
                for (int i = 0; i < 24; i++) view.range[i] = NovaPixel(114);
                for (int i = 0; i < 8; i++) view.brackets[i] = NovaPixel(118);
                novaBody.Add(view);
            }
            view.star = star;
            view.born = Time.time;
            view.pulse = -10f;
            return view;
        }

        Material stellarMaterial;
        SpriteRenderer sunView, hyperView;
        MaterialPropertyBlock stellarProps;
        static readonly int StellarField = Shader.PropertyToID("_Field");
        static readonly int StellarStage = Shader.PropertyToID("_Stage");
        static readonly int StellarArc = Shader.PropertyToID("_Arc");
        static readonly int StellarStyle = Shader.PropertyToID("_Style");

        void DrawStellar()
        {
            if (sunView != null) sunView.enabled = false;
            if (hyperView != null) hyperView.enabled = false;
            var r = sim.R;
            if (r == null || r.over) return;
            var v = r.stellar;
            double elapsed = r.t - v.hyperAt;
            bool burst = v.pending || elapsed >= 0 && elapsed < SweepSim.HyperAfterglow;
            if (!v.Sun && !burst) return;
            if (stellarProps == null)
            {
                stellarProps = new MaterialPropertyBlock();
                stellarMaterial = LoadSurface("vfx/NovaAwakening");
            }
            if (!stellarMaterial) return;
            float u = EffectPixel, scale = 1 / (PxPerUnit * u);
            Vector3 offset = Vector3.zero;
            float radius = (float)v.Radius(sim.RadK)*scale;
            float arcPhase = Mathf.Clamp01((float)((r.t-v.flareAt)/SweepSim.SolarArcDuration));
            float pixels = Mathf.Ceil(Mathf.Max(radius*2.6f, arcPhase<1 ? (float)v.reach*scale+24 : 0))*2;
            float width = burst ? PixW : pixels, height = burst ? PixH : pixels;
            Vector3 at = EffectSnap(PxToWorld(v.sx,v.sy));
            if (burst)
            {
                at = cam.transform.position; at.z = 0;
                offset = (PxToWorld(v.hx,v.hy) - at) / u;
                if (!hyperView) hyperView = Make(square, at, 1, Color.white, 174);
            }
            else if (!sunView) sunView = Make(square, at, 1, Color.white, 7);
            var sr = burst ? hyperView : sunView;
            sr.enabled = true;
            sr.sharedMaterial = stellarMaterial;
            sr.transform.position = at;
            sr.transform.localScale = new Vector3(width, height, 1) * (u/square.bounds.size.x);
            float flash = Calm || FlashMul < .9f ? 0 : 1;
            // During an interrupt keep the targets readable even on the impact frame.
            if (sim.Boss.phase == 2) flash *= .26f;
            stellarProps.SetVector(StellarField, new Vector4(width,height,offset.x,offset.y));
            stellarProps.SetVector(StellarStage, new Vector4((float)(burst ? elapsed : r.t-v.birth),(float)v.Heat,radius,burst?0:1));
            stellarProps.SetVector(StellarArc, new Vector4(-(float)v.angle,arcPhase,(float)v.reach*scale,(float)v.span));
            stellarProps.SetVector(StellarStyle, new Vector4(flash,NovaMotion,(float)v.flareRadius*scale,
                .42f*(1-Mathf.Clamp01(Mathf.Abs(arcPhase-.5f)*5))));
            sr.SetPropertyBlock(stellarProps);
        }

        void StellarEvent(int kind, Vector3 at)
        {
            switch (kind)
            {
                case SweepSim.HyperStart:
                    OrbitSfx.Play("stellar_draw",.87f,0,0);
                    SurfaceFlash(at, EffectPixel*132, NovaGold, 1.3f, .48f);
                    break;
                case SweepSim.HyperImpact:
                    OrbitSfx.Play("stellar_break",.96f,0,0);
                    SurfaceFlash(at, EffectPixel*475, NovaWhite, 1.42f*NovaMotion, .42f);
                    if (!Calm) shake = Mathf.Max(shake,.16f);
                    break;
                case SweepSim.SunBorn:
                    OrbitSfx.PlayPitch("nova_burst",.68f,.76f);
                    SurfaceFlash(at,EffectPixel*108,NovaGold,1.2f,.51f);
                    break;
                case SweepSim.SunFlare:
                    OrbitSfx.Play("stellar_arc",.58f,.25f,.05f);
                    break;
            }
        }

        void DrawNova()
        {
            DrawStellar();
            var run = sim.R;
            foreach (var v in novaBody)
            {
                if (v.star != null && run != null && !run.over && run.novas.Contains(v.star)) continue;
                v.star = null;
                if (v.art != null) v.art.enabled = false;
                if (v.core != null)
                {
                    v.core.enabled = false;
                    foreach (var sr in v.rays) sr.enabled = false;
                }
                foreach (var sr in v.range) sr.enabled = false;
                foreach (var sr in v.brackets) sr.enabled = false;
            }
            if (run == null || run.over) return;
            foreach (var star in run.novas)
            {
                var v = NovaBodyFor(star);
                Vector3 c = EffectSnap(PxToWorld(star.x, star.y));
                float u = EffectPixel;
                float intro = Mathf.SmoothStep(0,1,(Time.time-v.born)/.35f);
                float heat = NovaHeat(star.eaten);
                float pulse = Mathf.Clamp01(1-(Time.time-v.pulse)/.24f);
                float remain = (float)star.t;
                float fuse = NovaFuse(star);
                float pinch = Mathf.SmoothStep(1,.48f,Mathf.Clamp01((.28f-remain)/.25f));
                float size = (1+.22f*heat+.07f*pulse+.13f*fuse)*pinch*Mathf.Lerp(.48f,1,intro);
                float clock = (float)(SweepSim.NovaLife-star.t) + star.lane * 1.73f;
                if (novaSurface != null)
                {
                    float diameter = Mathf.Round(32 * size);
                    ShowNovaSurface(v.art, c, 208, diameter * .5f, heat, clock, pulse, fuse, false);
                }
                else
                {
                    if (v.art==null) v.art = Make(SunFrames[0],c,1,Color.white,131);
                    v.art.sprite = SunFrames[Mathf.FloorToInt(clock*12) % SunFrames.Length];
                    v.art.transform.position = c;
                    v.art.transform.localScale = Vector3.one * Mathf.Round(45*size) * u / FullW(v.art.sprite);
                    v.art.color = Color.white;
                    v.art.enabled = v.core.enabled = true;
                    v.core.sprite = glow;
                    v.core.sortingOrder = 117;
                    v.core.transform.position = c;
                    v.core.color = new Color(1,.34f,.04f,.71f);
                    v.core.transform.localScale = Vector3.one * (100*size*u) / FullW(glow);
                    for(int ray=0;ray<4;ray++)
                    {
                        float a=ray*Mathf.PI*.5f;
                        var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a));
                        float flank = ray%2==0 ? 42 : 26;
                        NovaSegment(v.rays[ray],c+d*9*size*u,c+d*(flank+fuse*15)*size*u,u,NovaWhite);
                    }
                }
                var amber = new Color(1,.46f,.08f,.86f);
                // Hot particles accelerate inwards. The last second previews the actual blast limit.
                for(int i=0;i<v.range.Length;i++)
                {
                    float step=Mathf.Repeat(clock*(NovaMotion > 0 ? 1.23f : .45f)+i*.387f,1);
                    float a=clock*.61f+i*2.4f+step*.5f;
                    var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a));
                    var tangent=new Vector3(-d.y,d.x);
                    var p=c+d*(16*size+(1-step)*(22+i%3*7))*u;
                    NovaSegment(v.range[i],p,p+(tangent*2-d*5)*step*u,u,i%3==0?NovaWhite:amber);
                }
                float radius=(float)sim.NovaRingR(star.eaten)/PxPerUnit;
                for (int i=0;i<8;i++)
                {
                    float a = i*Mathf.PI/4 + clock*.12f;
                    var p = c+new Vector3(Mathf.Cos(a),Mathf.Sin(a))*radius;
                    var t = new Vector3(-Mathf.Sin(a),Mathf.Cos(a))*u*5;
                    NovaSegment(v.brackets[i],p-t,p+t,u,new Color(1,.68f,.12f,fuse));
                }

            }
        }

        void NovaEvent(SwEvent e, Vector3 at)
        {
            if (e.k >= SweepSim.HyperStart) { StellarEvent(e.k, at); return; }
            if (e.k == 0)
            {
                SurfaceFlash(at, EffectPixel*48, NovaGold, 1, .36f);
                OrbitSfx.Play("nova_seed", .72f,.22f);
                return;
            }
            if (e.k == 1)
            {
                double eatR = 200;
                if (sim.R != null)
                    foreach (var star in sim.R.novas)
                        if (System.Math.Abs(star.x - e.x) < 1 && System.Math.Abs(star.y - e.y) < 1) { NovaBodyFor(star).pulse = Time.time; eatR = star.eatR; }
                foreach (var next in sim.Events)
                {
                    if (next.kind != SwEv.Broke) continue;
                    double dx = next.x - e.x, dy = (next.y - e.y) / SweepSim.Tilt;
                    if (dx * dx + dy * dy > eatR * eatR) continue;
                    var from = PxToWorld(next.x, next.y);
                    var line = Add(pixel, from, 0.02f, NovaGold, 9, 0.2f);
                    line.a = from; line.b = at; line.size = 0.03f * DepthAt(e.y); line.v.z = 1f; line.sr.sortingOrder = 121;   // 임시값: 흡입 0.15초 + 소멸 0.05초, 선 0.03
                    break;
                }
                return;
            }
            if (e.k != 2) return;
            float radius = (float)e.v / PxPerUnit;
            SurfaceFlash(at, radius, NovaGold, 1.5f, .4f);
            if (HasNovaSurface())
                StartNovaWave(at, radius, (int)e.x2);
            else
            {
                PixelBlastFront(at, radius, new Color(1f,.63f,.13f,.96f));
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI / 12;
                    var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a));
                    float length = radius * (.13f + .12f * (i % 3));
                    var p = PixelStroke(at+d*EffectPixel*4, at+d*length, i%3==0 ? NovaWhite : NovaGold, .34f, i%3==0 ? 2 : 1, 135);
                    if (p != null) p.v = d*(radius-length)/.34f;
                }
            }
            OrbitSfx.Play("nova_burst", .94f, .18f);
            if (hud == null || !hud.reduceMotion) shake = Mathf.Max(shake, .055f + Mathf.Min(30, (float)e.x2)*.003f);
            // The original central spark stays in front of the wave.
            var spark = VNovaBlast;
            if (spark != null) PlayVfx(spark, at, Mathf.Min(radius*1.8f, spark.cellW*100f*NovaArtPx), 129, 0, 3);
            if (spark != null || novaSurface != null) return;

            float depth = DepthAt(e.y);
            NovaBlastView blast = null;
            foreach (var v in novaBlasts) if (v.age >= 0.52f) { blast = v; break; }
            if (blast == null && novaBlasts.Count < 8)   // 임시값: 동시 폭발 렌더러 최대 8벌
            {
                blast = new NovaBlastView();
                for (int i = 0; i < 8; i++) { blast.outer[i] = NovaPixel(117); blast.inner[i] = NovaPixel(116); }
                novaBlasts.Add(blast);
            }
            if (blast != null) { blast.at = at; blast.radius = radius; blast.age = 0; }
            float flashR = Mathf.Min(radius * 0.7f, (0.55f + (float)e.x2 * 0.012f) * depth * OrthoBase / 6f);   // 임시값: 섬광 길이, 먹은 수에 따라 증가
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                Vector3 tip = at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * flashR;
                HLine(at, tip, 0.075f * depth, NovaWhite, 0.06f, 0, 122);   // 임시값: 흰 각진 섬광 0.06초
                var piece = Add(square, at + (tip - at) * 0.4f, 0.065f * depth, i % 2 == 0 ? NovaWhite : NovaGold, 0, 0.38f);
                piece.v = (tip - at).normalized * (2.5f + (float)e.x2 * 0.04f) * depth;
                piece.sr.sortingOrder = 118;   // 임시값: 네모 파편 8개, 수명 0.38초
            }
            var core = Add(square, at, 0.25f * depth, NovaWhite, 7, 0.06f);
            core.sr.sortingOrder = 123;   // 임시값: 흰 심 섬광 지름 0.25
            OrbitSfx.Play("blast", 0.45f, 0.05f);
        }

        void UpdateNovaBlasts(float dt)
        {
            DrawNovaWaves(dt);
            foreach (var blast in novaBlasts)
            {
                blast.age += dt;
                bool live = blast.age < 0.52f;
                for (int i = 0; i < 8; i++) { blast.outer[i].enabled = live; blast.inner[i].enabled = live && blast.age >= 0.06f; }
                if (!live) continue;
                float u = Mathf.Clamp01(blast.age / 0.42f);   // 임시값: 바깥 고리 0.42초 확장
                float innerU = Mathf.Clamp01((blast.age - 0.06f) / 0.42f);   // 임시값: 안쪽 고리 0.06초 지연
                NovaOctagon(blast.outer, blast.at, blast.radius * Mathf.Lerp(0.12f, 1f, 1f - (1f - u) * (1f - u)), Mathf.Lerp(0.13f, 0.018f, u), new Color(1f, 0.75f, 0.26f, 1f - u));   // 임시값: 두께 0.13→0.018
                if (blast.age >= 0.06f) NovaOctagon(blast.inner, blast.at, blast.radius * 0.75f * Mathf.Lerp(0.1f, 1f, innerU), 0.022f, new Color(1f, 0.96f, 0.7f, 0.85f * (1f - innerU)));   // 임시값: 안쪽 반경 75%, 두께 0.022
            }
        }

        void NovaOctagon(SpriteRenderer[] lines, Vector3 at, float radius, float width, Color color)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 0.25f, b = (i + 1.5f) * Mathf.PI * 0.25f;
                Vector3 p = at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius;
                Vector3 q = at + new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0) * radius;
                NovaSegment(lines[i], p, q, width, color);
            }
        }
    }
}
