using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎨 그림 불러오기 · 포대 · 미사일 · 효과 굴리기 (09-28 나눔)
    public partial class SweepGame
    {
        // ───────────────────────────────── 입자

        // ⚡ 09-29 성능 점검 — 큰 폭발이 겹치면 효과 조각이 1만 8천 개까지 늘어 한 프레임이 18ms 로 튀었다.
        //    평소는 1천 개 안팎. 4천을 넘으면 새로 만들지 않고 오래된 조각 자리를 돌려 가며 다시 쓴다.
        const int FxCap = 4000; int fxVictim;
        P Add(Sprite s, Vector3 at, float size, Color c, int kind, float life, float grow = 0)
        {
            P p;
            if (fx.Count >= FxCap)
            {
                p = fx[fxVictim];
                fxVictim = (fxVictim + 1) % FxCap;
            }
            else
            {
                p = pool.Count > 0 ? pool.Pop() : new P(transform);
                fx.Add(p);
            }

            // Callers may set a delay or a velocity after Add. Reset both on every reuse.
            p.age = 0;
            p.v = p.a = p.b = Vector3.zero;
            p.c = c;
            p.kind = kind;
            p.life = life;
            p.size = grow > 0 ? grow : size;
            p.sr.sprite = s;
            p.sr.color = c;
            p.sr.sortingOrder = kind == 2 ? 90 : kind == 7 ? 38 : 40;
            p.tr.SetPositionAndRotation(at, Quaternion.identity);
            p.tr.localScale = Vector3.one * size / Mathf.Max(0.01f, s.bounds.size.x);
            p.sr.enabled = true;
            return p;
        }

        // Legacy ring events deliberately leave the sprite work to the pixel animations.
        void RingFx(Vector3 at, Color c, float life, float grow) { }

        // ───────────────────────────────── 🔫 조종실 포구 (시안 좌표 1280×720 → 월드)
        readonly List<SpriteRenderer> turPool = new List<SpriteRenderer>(); int turN, turFire;
        readonly float[] recoil = new float[12]; Vector3 turAim; int turW = -1;
        const float Tur2MainWidth = 60f, Tur2SideWidth = SweepSim.SideSpriteWidth, Tur2FireSeconds = 0.16f; // 임시값: 보조 폭은 주포의 75%, 발사 장면은 0.16초
        readonly float[] mainFireAt = new float[12], sideFireAt = new float[10];
        readonly bool[] mainFiring = new bool[12], sideFiring = new bool[10];
        static readonly string[] MainTur2Name = { "beam", "missile", "harpoon" };
        static readonly string[] SideTur2Name = { null, "laser", "chain", "vac", "mine", "frz", "clus", "rail", "orb", null };   // 11-28 자석 삭제로 번호 당김 (레일건 7 · 궤도 포격 8 — SweepSim.WeaponNode 순서)
        static readonly Sprite[][] mainTur2 = new Sprite[MainTur2Name.Length][], sideTur2 = new Sprite[10][];
        static readonly bool[] mainTur2Tried = new bool[MainTur2Name.Length], sideTur2Tried = new bool[10];
        static readonly Sprite[] beamHeads = new Sprite[3];
        internal static Sprite BeamHead(int tier)
        {
            int i = Mathf.Clamp(tier, 1, 3) - 1;
            if (beamHeads[i] == null)
                beamHeads[i] = Resources.Load<Sprite>("ship/tur2/beam_tier" + (i + 1));
            return beamHeads[i];
        }

        static Sprite[] Tur2Frames(string name)
        {
            if (name == null) return null;
            var frames = new List<Sprite>();
            for (int i = 0; i < 7; i++)
            {
                var frame = Resources.Load<Sprite>("ship/tur2/" + name + "_" + i);
                if (frame == null) break;
                frames.Add(frame);
            }
            return frames.Count > 1 ? frames.ToArray() : null;
        }
        static Sprite[] MainTur2(int ship)
        {
            if (ship < 0 || ship >= mainTur2.Length) return null;
            if (!mainTur2Tried[ship]) { mainTur2Tried[ship] = true; mainTur2[ship] = Tur2Frames(MainTur2Name[ship]); }
            return mainTur2[ship];
        }
        static Sprite[] SideTur2(int w)
        {
            if (w < 0 || w >= sideTur2.Length) return null;
            if (!sideTur2Tried[w]) { sideTur2Tried[w] = true; sideTur2[w] = Tur2Frames(SideTur2Name[w]); }
            return sideTur2[w];
        }
        static Sprite Tur2Frame(Sprite[] frames, float started, bool firing)
        {
            if (frames == null) return null;
            float elapsed = Time.time - started;
            if (!firing || elapsed >= Tur2FireSeconds) return frames[0];
            return frames[1 + Mathf.Min(frames.Length - 2, (int)(Mathf.Max(0, elapsed) * (frames.Length - 1) / Tur2FireSeconds))];
        }
        float TK => 2f * (bossFrameWeight>0?cam.orthographicSize:OrthoBase) / 720f * (float)SweepSim.TurS;
        Vector3 TW(float mx, float my) => new Vector3((bossFrameWeight>0?bossFramedCenter.x:cam.transform.position.x) + (mx - 640) * TK, (bossFrameWeight>0?bossFramedCenter.y-cam.orthographicSize:camBase-OrthoBase) + (720 - my) * TK, 0);
        SpriteRenderer TPiece(Sprite s, Color c, int order)
        {
            if (turN >= turPool.Count) { var go = new GameObject("tur"); go.transform.SetParent(transform); turPool.Add(go.AddComponent<SpriteRenderer>()); }
            var sr = turPool[turN++]; sr.enabled = true; sr.sprite = s; sr.color = c; sr.sortingOrder = 140 + order; return sr;   // 쓰레기(~110)보다 앞
        }
        void TBox(Vector3 c, float w, float h, float ang, Color col, int order = 0)     // w · h = 시안 px
        {
            var sr = TPiece(square, col, order); sr.transform.position = c; sr.transform.rotation = Quaternion.Euler(0, 0, ang * Mathf.Rad2Deg);
            sr.transform.localScale = new Vector3(w * TK / square.bounds.size.x, h * TK / square.bounds.size.y, 1);
        }
        static Sprite hullSpr, turClawSpr, dronePx;
        static int turClawShip = -1;
        static readonly Sprite[] shipTur = new Sprite[3]; static readonly bool[] shipTurTried = new bool[3];
        static readonly string[] ShipTurName = { "claw", "missile", "harpoon" };
        static Sprite ShipTur(int s) { if (s < 0 || s >= ShipTurName.Length) return null; if (!shipTurTried[s]) { shipTurTried[s] = true; shipTur[s] = Resources.Load<Sprite>("ship/turret_" + ShipTurName[s]); } return shipTur[s] ?? TurSprite(0); }                                             // 🚀 포탑 그림을 불러온 배 (09-26)
        static readonly Sprite[][] planetFrames = new Sprite[SweepSim.Orbits.Length][]; static readonly bool[] planetTried = new bool[SweepSim.Orbits.Length];
        static Sprite[] PlanetFrames(int pi)
        {
            if (pi < 0 || pi >= planetFrames.Length) return null;
            if (pi == SweepSim.Mobius)
                return planetFrames[pi] ??= new[] { PlanetArt.Get(pi) };
            if (!planetTried[pi]) { planetTried[pi] = true; var f = new System.Collections.Generic.List<Sprite>(); for (int i = 0; i < 8; i++) { var sp = Resources.Load<Sprite>("planet_anim/p" + pi + "_" + i); if (sp != null) f.Add(sp); } planetFrames[pi] = f.Count > 0 ? f.ToArray() : null; }
            return planetFrames[pi];
        }
        // 🎞 픽셀랩 애니메이션 (09-24) — 폭발 9장 · 소용돌이 9장 · 블랙홀 6장(튀는 3장 뺌)
        static Sprite[] animExplode, animVortex, animHole, animFrost, animBurn;
        static Sprite[] LoadAnim(string n, int[] idx) { var a = new Sprite[idx.Length]; for (int i = 0; i < idx.Length; i++) a[i] = Resources.Load<Sprite>("anim/" + n + "_" + idx[i]); return a[0] != null ? a : null; }
        void LoadAnims()
        {
            if (animExplode != null && animExplode[0] != null) return;
            animExplode = LoadAnim("explode", new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 });
            animVortex = LoadAnim("vortex", new[] { 0, 1, 2, 3, 4, 5, 6, 7 });
            animHole = LoadAnim("blackhole", new[] { 0, 1, 2, 6, 7, 8 });
            animFrost = LoadAnim("frost", new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 });
            animBurn = LoadAnim("burn", new[] { 0, 1, 2, 3, 4, 5, 6, 7 });
        }
        class FrameFx { public SpriteRenderer sr; public Sprite[] f; public float t, fps; }
        // 🪐 행성 특성 화면 (09-26) — 대적점(붉은 점선 소용돌이) · 돌풍(바람 줄기) · 혜성 꼬리
        SpriteRenderer spotView; float gustFx;
        class Missile { public SpriteRenderer sr; public Vector3 p0, p1, p2; public float t, delay, dur, smokeT, baseScale; public bool small, noSmoke, pixelGrid; }
        // ⚡ 번개 차례로 튀기 · 🔫 포구 위치 (09-26 무기별 발사 방식 · 시안 https://claude.ai/artifact/Y679kvU53W1S3pprANSqgg)
        class LateBolt { public Vector3 p0, p1; public Color c; public float delay; public int hop; }
        readonly List<LateBolt> lateBolts = new List<LateBolt>();
        // 🛰 소품 도트 (09-26 사장님 「도트 필요한 부분 ㄱㄱ」) — 보급 캡슐 둘 · 관광 셔틀 · 운석 돌 (픽셀랩), 기뢰는 코드 그림
        static Sprite podFuelSpr, podRareSpr, meteorSpr; float podRingT;
        static Sprite Prop(ref Sprite s, string n) { if (s == null) s = Resources.Load<Sprite>("ship/" + n); return s; }
        class Meteor { public SpriteRenderer sr; public Vector3 a, b; public float t; public double started; }
        readonly List<Meteor> meteors = new List<Meteor>();
        float lastLaserCharge, lastVacLine;
        void Shot(Vector3 a, Vector3 b, Color c, float size, float delay, float dur) { var sr = Make(pixel, a, size, c, 63); sr.enabled = false; missiles.Add(new Missile { sr = sr, p0 = a, p1 = (a + b) / 2, p2 = b, delay = delay, dur = dur, small = true, noSmoke = true }); }
        void DrawBolt(LateBolt b)
        {
            AddSurfaceLight(b.p0,b.p1,EffectPixel*32,LightElectric,1.3f,.11f);
            // Electricity: short cyan zigzags and a small contact spark, not a sustained beam.
            Zap(b.p0, b.p1, new Color(.35f, .75f, 1f), .11f, .09f, 5);
            Add(square, b.p1, .055f, new Color(.7f, .92f, 1f, .8f), 0, .09f);
            OrbitSfx.PlayPitch("tick", .22f, 1.6f + b.hop * .12f);
        }
        readonly List<Missile> missiles = new List<Missile>();
        public string TestFxSizes() { var sb = new System.Text.StringBuilder("ortho=" + OrthoBase + " frameFx=" + frameFx.Count + " :"); foreach (var f in frameFx) if (f.sr != null) sb.Append(" " + f.sr.sprite.name + "@" + f.sr.bounds.size.x.ToString("0.00")); return sb.ToString(); }   // 에디터 시험용
        public Vector3 TestMissileScreen() { foreach (var m in missiles) if (!m.small && m.sr != null && m.sr.enabled) return cam.WorldToScreenPoint(m.sr.transform.position); return new Vector3(-1, -1, 0); }   // 에디터 시험용
        static Vector3 Bez(Vector3 a, Vector3 b, Vector3 c, float u) => (1 - u) * (1 - u) * a + 2 * (1 - u) * u * b + u * u * c;
        void UpdateMissiles(float dt)
        {
            for (int i = meteors.Count - 1; i >= 0; i--)
            {   // ☄ 운석 — 빙글 돌며 불꽃 꼬리를 달고 날아와 떨어지는 순간 터진다
                var m = meteors[i]; if (m.sr == null) { meteors.RemoveAt(i); continue; }
                m.t = sim.R != null ? (float)(sim.R.t-m.started) : m.t+dt; float u = m.t / 0.55f;
                if (u >= 1)
                {
                    Destroy(m.sr.gameObject); meteors.RemoveAt(i);
                    SurfaceFlash(m.b,EffectPixel*72,LightFire,1.4f,.28f);
                    if (!MeteorHitFx(m.b) && PlayVfx(VBlast, m.b, 2.2f * OrthoBase / 6f, 58, 0, 2, null, Random.value < 0.5f) < 0) Add(glow, m.b, 0.9f, new Color(1f, 0.55f, 0.2f, 0.6f), 7, 0.5f); Burst(m.b, Orange, 6, 4f);   // 🎆 11-25 운석 착탄 = 폭발 그림 (없으면 둥근 빛)
                    shake = Mathf.Max(shake, 0.25f); flash = Mathf.Max(flash, 0.2f);
                    continue;
                }
                var pos = Vector3.Lerp(m.a, m.b, u); m.sr.transform.position = pos; m.sr.transform.Rotate(0, 0, 540f * dt);
                PixelStroke(pos+(m.a-m.b).normalized*EffectPixel*14,pos,new Color(1f,.65f,.25f,.9f),.12f,2,121);
            }
            for (int i = lateBolts.Count - 1; i >= 0; i--) { var b = lateBolts[i]; b.delay -= dt; if (b.delay <= 0) { DrawBolt(b); lateBolts.RemoveAt(i); } }
            for (int i = missiles.Count - 1; i >= 0; i--)
            {
                var m = missiles[i];
                if (m.sr == null) { missiles.RemoveAt(i); continue; }
                m.t += dt; float lt = m.t - m.delay;
                if (lt < 0) continue;
                float u = Mathf.Clamp01(lt / m.dur);
                if (u >= 1) { Destroy(m.sr.gameObject); missiles.RemoveAt(i); continue; }
                m.sr.enabled = true;
                float ev = m.small ? u : u * u * (3 - 2 * u) * 0.4f + u * 0.6f;              // 처음엔 튀어 나가고 끝에 빨라진다
                Vector3 p = Bez(m.p0, m.p1, m.p2, ev), q = Bez(m.p0, m.p1, m.p2, Mathf.Min(1, ev + 0.02f));
                if (PerspectiveOn) { p.y += 0.25f * 4f * ev * (1f - ev); q.y += 0.25f * 4f * Mathf.Min(1, ev + 0.02f) * (1f - Mathf.Min(1, ev + 0.02f)); }   // 임시값: 미사일·분열탄 포물선 0.25 월드
                if (m.baseScale == 0) m.baseScale = m.sr.transform.localScale.x;
                m.sr.transform.localScale = Vector3.one * (m.pixelGrid ? EffectPixel*(m.small?3:26)/m.sr.sprite.bounds.size.x : m.baseScale * (PerspectiveOn ? Mathf.Lerp(1.3f, DepthAt(m.p2), ev) : 1f));   // 임시값: 포구 1.3→목표 깊이
                m.sr.transform.position = m.pixelGrid ? EffectSnap(p) : p;
                m.smokeT -= dt;
                if (!m.small)
                {
                    var d = q - p; m.sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);   // 머리가 날아가는 쪽
                    m.sr.sprite = OrbitFxArt.Missile[(int)(m.t * 30) % 2];
                    if (m.pixelGrid && m.smokeT <= 0) { m.smokeT=.06f; PixelStroke(p-(q-p).normalized*EffectPixel*3,p,new Color(.7f,.65f,.55f,.5f),.12f); }
                    else if (!m.pixelGrid && m.smokeT <= 0) { m.smokeT = 0.018f; Add(pixel, p - d.normalized * 0.3f, 0.09f, new Color(0.7f, 0.66f, 0.62f, 0.7f), 0, 0.45f).v = new Vector3(0, 0.12f, 0); }   // 연기
                }
                else if (!m.noSmoke && m.smokeT <= 0) { m.smokeT = 0.04f; Add(pixel, p, 0.035f, new Color(0.63f, 0.59f, 0.55f, 0.45f), 0, 0.22f); }
            }
        }
        readonly List<FrameFx> frameFx = new List<FrameFx>();
        SpriteRenderer reticleView; static Sprite retSpr; float retKick;
        SpriteRenderer vacView, holeAnim, burnView; float vacT, burnT, lastFrost;
        static readonly Sprite[] attPx = new Sprite[13]; static bool attTried;
        static Sprite AttPx(Att a)
        {
            if (!attTried)
            {
                attTried = true;
                foreach (var (k, n) in new[] { (Att.FuelPod, "fuelpod"), (Att.Pouch, "pouch"), (Att.Beacon, "beacon"), (Att.Magnet, "magnet"), (Att.Det, "det"), (Att.BBox, "bbox"), (Att.Gold, "gold"), (Att.Rock, "rock") })
                    attPx[(int)k] = Resources.Load<Sprite>("att/att_" + n);
            }
            int i = (int)a; return i >= 0 && i < attPx.Length ? attPx[i] : null;
        }
        static Sprite[] junkPx; static Sprite[] chipPx;
        static readonly Sprite[] spcPx = new Sprite[SweepSim.Spc.Length]; static readonly bool[] spcTried = new bool[SweepSim.Spc.Length];
        static Sprite SpeciesPx(int sp)
        {
            if (sp < 0 || sp >= spcPx.Length) return null;
            if (!spcTried[sp]) { spcTried[sp] = true; spcPx[sp] = Resources.Load<Sprite>("junk/" + SweepSim.Spc[sp].art); }
            return spcPx[sp];
        }
        static Sprite JunkPx(int k, int id)
        {
            if (junkPx == null)
            {
                string[] n = { null, "sat", "rocket", "vault", "fuel", "tank", "big" };
                junkPx = new Sprite[n.Length]; for (int i = 1; i < n.Length; i++) junkPx[i] = Resources.Load<Sprite>("junk/junk_" + n[i]);
                chipPx = new[] { Resources.Load<Sprite>("junk/junk_chip_a"), Resources.Load<Sprite>("junk/junk_chip_b"), Resources.Load<Sprite>("junk/junk_chip_c") };
            }
            if (k == SweepSim.Chip) { var c = chipPx[(id & 0x7fffffff) % 3]; return c; }
            return k > 0 && k < junkPx.Length ? junkPx[k] : null;
        }
        static readonly string[] TurName = { "claw", "laser", "bolt", "vac", "mine", "frz", "clus", "rail", "orb", "orb" };   // 11-28 자석 삭제로 번호 당김 (레일건 7 · 궤도 포격 8)   // 9 궤도 포격 = 위성 포대 (원본 gear-era-1124 turret_orb)
        static readonly float[] TurW = { 44, 56, 56, 40, 22, 48, 90, 50, 60, 56 };     // 시안 px 가로 — 포신 끝이 sim 포구 길이에 오도록
        static readonly Sprite[] turSpr = new Sprite[10]; static readonly bool[] turTried = new bool[10];
        static readonly Dictionary<string, Sprite> tierSpr = new Dictionary<string, Sprite>();
        /// <summary>🔧 11-10 포탑 단계 그림 — Resources/ship/tier/turret_s{배 번호}_t{2|3} (PixelLab · d4dda046 · 없으면 기본)</summary>
        static Sprite Tiered(Sprite b, string key, int tier) { if (tier < 2 || b == null) return b; string n = "ship/tier/turret_" + key + "_t" + tier; if (!tierSpr.TryGetValue(n, out var s)) { s = Resources.Load<Sprite>(n); tierSpr[n] = s; } return s ?? b; }
        int lastTier = -1, lastTierShip = -1;
        /// <summary>🔧 단계가 오르면 그 포대에서 번쩍 · 불꽃 (판 안에서 · 정비고에서 막 산 뒤 첫 출동 포함 · 배를 바꾼 첫 판은 조용히)</summary>
        void TierPop(int tier, Vector3 at)
        {
            int was = lastTier; bool same = lastTierShip == sim.Ship; lastTier = tier; lastTierShip = sim.Ship; if (was < 0 || !same || tier <= was) return;
            if (PlayVfx(Sheet("vfx_ui_tier", 14), at, 96f * SP * 1.6f, 153, 0, 3) < 0) Add(glow, at, 1.4f, new Color(1f, 0.9f, 0.6f, 0.9f), 7, 0.35f).sr.sortingOrder = 30; Burst(at, new Color(1f, 0.85f, 0.45f), 14, 4f); shake = Mathf.Max(shake, 0.12f);
            OrbitSfx.Play("unit", tier >= 3 ? 0.9f : 0.6f);
        }
        static Sprite TurSprite(int w) { if (w < 0 || w > 9) return null; if (!turTried[w]) { turTried[w] = true; turSpr[w] = Resources.Load<Sprite>("ship/turret_" + TurName[w]); } return turSpr[w]; }
        void TSprite(Sprite s, Vector3 c, float wMock, float ang, int order)            // 그림 조각 — 가로 wMock(시안 px), ang 라디안
        {
            var sr = TPiece(s, Color.white, order); sr.transform.position = c; sr.transform.rotation = Quaternion.Euler(0, 0, ang * Mathf.Rad2Deg);
            sr.transform.localScale = Vector3.one * wMock * TK / s.bounds.size.x;
        }
        void TDisc(Vector3 c, float r, Color col, int order = 0, Sprite s = null, float sy = 1)
        {
            s = s ?? disc; var sr = TPiece(s, col, order); sr.transform.position = c; sr.transform.rotation = Quaternion.identity;
            sr.transform.localScale = new Vector3(r * 2 * TK / s.bounds.size.x, r * 2 * TK * sy / s.bounds.size.y, 1);
        }
        // 포신 — 받침(base)에서 조준 쪽으로 len, 굵기 w. along = 받침에서 거리(시안 px)
        Vector3 TAlong(Vector3 b, float ang, float along, float side = 0) => b + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang)) * along * TK + new Vector3(-Mathf.Sin(ang), Mathf.Cos(ang)) * side * TK;
        void TBarrel(Vector3 b, float ang, float len, float w, Color tip, float rc, int order = 1)
        {
            float L = len - rc * 7;
            TBox(TAlong(b, ang, L / 2), L, w, ang, Metal, order); TBox(TAlong(b, ang, L / 2), L, 1.5f, ang, Metal2, order + 1);
            TBox(TAlong(b, ang, L - 2), 4, w, ang, tip, order + 2);
        }
        static readonly Color Metal = new Color(0.165f, 0.2f, 0.25f), Metal2 = new Color(0.23f, 0.27f, 0.34f), Dark = new Color(0.086f, 0.11f, 0.145f);
        // One paired capacitor per power purchase. Follow the original turret pivot and recoil.
        void PowerBanks(Vector3 at, float angle, int level, bool firing)
        {
            if (level < 1) return;
            Color light = level == 3 ? Amber2 : level == 2 ? Cyan : Amber;
            if (firing && FlashMul >= 1 && hud != null && !hud.reduceMotion) light = Color.white;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float side = sign * 13;
                int length = 7 * level;
                TBox(TAlong(at,angle,7+length*.5f,side),length+4,7,angle,new Color(.046f,.08f,.11f),3);
                for (int k=0;k<level;k++)
                    TBox(TAlong(at,angle,11+7*k,side),4,3,angle,light,4);
            }
        }

        void PowerExhaust(Vector3 at, float angle)
        {
            int power = sim.Lv("c_pow");
            if (power < 2 || hud == null || hud.reduceMotion || FlashMul < 1) return;
            float u = EffectPixel;
            Vector3 along = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * u;
            Vector3 side = new Vector3(-along.y,along.x);
            Color tint = power >= 3 ? Amber2 : Cyan;
            for (int sign=-1;sign<=1;sign+=2)
                PixelStroke(at+along*2+side*sign*3,at-along*(3+2*power)+side*sign*(5+power),tint,.10f,1,146);
        }

        Vector3 NextTurretAim() =>
            Vector3.Lerp(turAim, PxToWorld(sim.R.ax, sim.R.ay), 1 - Mathf.Exp(-Time.deltaTime * 10));

        // Consume runs before DrawTools. Use this frame's pose for both the beam and the sprite.
        // The emitter touches the top edge of each frame. The imported pivot is the swivel pin.
        void BeamPose(Sprite head, Vector3 aim, out Vector3 root, out float angle)
        {
            var mount = SweepSim.Mounts[0];
            Vector3 pivot = TW((float)mount[0], (float)mount[1]);
            Vector3 dir = aim - pivot;
            angle = Mathf.Atan2(dir.y, dir.x);
            float age = mainFiring[0] ? Time.time - mainFireAt[0] : Tur2FireSeconds;
            float kick = 1f - Mathf.SmoothStep(0, 1, age / Tur2FireSeconds);
            Vector3 axis = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            float px = EffectPixel;
            root = EffectSnap(pivot - axis * (kick * 6 * px));
            tipPos[0] = root + axis * ((head.rect.height - head.pivot.y) * px);
            tipAng[0] = angle;
            tipFrame[0] = Time.frameCount;
        }

        Vector3 ShotFrom()                                                             // 다음 포구 끝 (월드) · 반동
        {
            int w = sim.Weapon, n = sim.MountCount(w); turFire = (turFire + 1) % n; recoil[turFire] = 1; mainFireAt[turFire] = Time.time; mainFiring[turFire] = true;
            Warm(turFire,.47f);
            if (w == 0 && sim.Ship == 0 && BeamHead(sim.MainTier) is Sprite head)
                BeamPose(head, NextTurretAim(), out _, out _);
            sim.MountPx(w, turFire, out var bx, out var by, out var tx, out var ty);
            var p = PxToWorld(tx, ty);
            if (w == 0 && sim.Ship == SweepSim.HarpoonShip)
            {   // 🏹 11-28 작살선 포구는 코드로 그린 각진 섬광 (SweepGameHarpoon.cs)
                float ha = Mathf.Atan2(-(float)(ty - by), (float)(tx - bx)); if (TipOf(turFire, out var hp, out var hta)) { p = hp; ha = hta; }
                HarpMuzzleFx(p, ha, 1f); PowerExhaust(p, ha); return p;
            }
            float fw = 60; var fs = w == 0 ? MainFire(out fw) : VMuzzle;   // 🎆 11-27 배마다 포구 그림 (빔 · 작살 · 전격 — 나머지는 공용 섬광)
            float angle = Mathf.Atan2(-(float)(ty - by), (float)(tx - bx));
            if (TipOf(turFire, out var tp, out var tipAngle)) { p = tp; angle = tipAngle; }
            MuzzleFx(0, p, angle, fw * TK, Color.white, n > 1 ? 0.06f : 0.09f, fs);
            if (w == 0) PowerExhaust(p, angle);                          // 🎆 11-27 탄도 그린 포신 끝에서 나간다 (섬광과 같은 자리)
            return p;
        }
        public static Color WeaponCol(int w) => w switch { 1 => new Color(1f, 0.3f, 0.37f), 2 => new Color(0.62f, 0.85f, 1f), 3 => new Color(0.37f, 0.9f, 0.78f), 4 => new Color(1f, 0.6f, 0.24f), 5 => new Color(0.75f, 0.94f, 1f), 6 => new Color(1f, 0.82f, 0.4f), 7 => Color.white, 8 => new Color(1f, 0.62f, 0.32f), _ => new Color(1f, 0.76f, 0.35f) };
        void DrawTurret(bool on)
        {
            turN = 0;
            if (on)
            {
                int w = sim.Weapon; if (w != turW) { turW = w; turFire = 0; }
                float dt = Time.deltaTime; for (int i = 0; i < recoil.Length; i++) recoil[i] = Mathf.Max(0, recoil[i] - dt * 6);
                turAim = NextTurretAim();
                var M = SweepSim.Mounts[w]; int n = M.Length / 3; Color c = WeaponCol(w); float t = Time.time, pul = 0.5f + 0.5f * Mathf.Sin(t * 6);
                Vector3 B(int i) => TW((float)M[i * 3], (float)M[i * 3 + 1]);
                float A(int i) { var d = turAim - B(i); return Mathf.Atan2(d.y, d.x); }
                var plateC = Dark; var edge = new Color(0.17f, 0.2f, 0.26f);
                // 조종실 계기판 — 화면 아래 (가운데가 살짝 솟은 곡선)
                var panel = new Color(0.047f, 0.063f, 0.086f);
                const float q = 1f / (float)SweepSim.TurS;                                   // 계기판은 포구 배율과 상관없이 같은 크기
                // 🚀 창밖 — 청소선 선체 (픽셀랩 그림). 포대 받침이 포구 자리에 오게
                // 선체는 뺐다 (09-24 사장님 「화면에서 쏘는 걸 보는 거지 우주선이 있을 필요가 없다」) — 포대는 창턱 위에
                TBox(TW(640, 720 - 34 * q), 1800 * q, 68 * q, 0, panel, -12); TBox(TW(640, 720 - 68 * q), 1800 * q, 2 * q, 0, edge, -11);
                if (consoleSpr == null && !consoleTried) { consoleTried = true; consoleSpr = Resources.Load<Sprite>("ship/console"); mountSpr = Resources.Load<Sprite>("ship/mount"); }
                if (consoleSpr != null)
                {   // 🛠 도트 계기판 — 창턱을 따라 이어 붙인다 (09-24 사장님 10 · 28번 「우주선에서 공격하는 느낌」)
                    float tw = 68 * q * consoleSpr.bounds.size.x / consoleSpr.bounds.size.y;
                    for (int k = -4; k <= 4; k++) TSprite(consoleSpr, TW(640 + k * tw, 720 - 34 * q), tw, 0, -11);
                }
                if (mountSpr != null) TSprite(mountSpr, TW((float)M[0], (float)M[1]) + new Vector3(0, -12 * TK, 0), 64, 0, -1);
                var beam = w == 0 && sim.Ship == 0 ? BeamHead(sim.MainTier) : null;
                var tur2 = w == 0 && beam == null ? MainTur2(sim.Ship) : null;
                Sprite ts = null;
                if (beam == null && tur2 == null)
                    ts = w == 0 ? Tiered(sim.Ship > 0 ? ShipTur(sim.Ship) : TurSprite(0),
                        "s" + (sim.Ship > 0 ? sim.Ship + 1 : 0), sim.MainTier) : TurSprite(w);
                if (beam != null)
                {
                    BeamPose(beam, turAim, out var root, out float angle);
                    // One source pixel per texel of the same render target as the debris.
                    float width = beam.rect.width * EffectPixel / TK;
                    HotTurret(beam, root, width, angle - Mathf.PI/2, 0, 0, sim.MainTier);
                }
                else if (tur2 != null)
                {
                    for (int i = 0; i < n; i++)
                    {
                        var head = Tur2Frame(tur2, mainFireAt[i], mainFiring[i]);
                        if (Time.time - mainFireAt[i] >= Tur2FireSeconds) mainFiring[i] = false;
                        float angle = A(i);
                        var basePos = TAlong(B(i), angle, -recoil[i] * 6);
                        HotTurret(head,basePos,Tur2MainWidth,angle-Mathf.PI/2,i,w);
                        PowerBanks(basePos, angle, sim.Lv("c_pow"), mainFiring[i]);
                        TipSee(i, basePos, angle, Tur2MainWidth, head, true);
                    }
                }
                else if (ts != null)                                                            // 🔫 픽셀랩 포대 그림 (위를 보는 그림 → -90°)
                {
                    const float up = Mathf.PI / 2;
                    if (w == 2) { HotTurret(ts,B(0),TurW[2],0,0,w); TDisc(B(0), 26 + 6 * pul, new Color(c.r, c.g, c.b, 0.55f), 4, glow); }
                    else if (w == 6)
                    {
                        var pc = TW(651, 641); var d6 = turAim - pc; HotTurret(ts,pc,TurW[6],Mathf.Atan2(d6.y,d6.x)-up,0,w);
                        for (int i = 0; i < n; i++) if (recoil[i] > 0) TDisc(B(i), 14, new Color(c.r, c.g, c.b, recoil[i]), 4, glow);
                    }
                    else for (int i = 0; i < n; i++) { float tw = w == 0 && sim.Ship > 0 ? 54 : TurW[w]; HotTurret(ts,TAlong(B(i),A(i),-recoil[i]*6),tw,A(i)-up,i,w); TipSee(i, B(i), A(i), tw, ts); }   // 🎆 그린 포탑 끝 = 섬광 자리
                    if (w == 8) { float ch = Mathf.Clamp01(1f - (float)sim.R.next / 1.2f); if (ch > 0.5f) TDisc(TAlong(B(0), A(0), 108), 10 + 24 * ch, new Color(0.75f, 0.9f, 1f, ch * 0.8f), 4, glow); }
                }
                else switch (w)
                {
                    case 0: { var b = B(0); float a = A(0);
                        if (turClawSpr == null || turClawShip != sim.Ship) { turClawShip = sim.Ship; turClawSpr = Resources.Load<Sprite>("ship/turret_claw"); }   // 🚀 배마다 포탑
                        if (turClawSpr != null) { int mt = sim.MainTier; TierPop(mt, b); HotTurret(Tiered(turClawSpr,"s0",mt),TAlong(b,a,-recoil[0]*6),44,a-Mathf.PI/2,0,0); TipSee(0, b, a, 44, turClawSpr); break; }   // 🔧 단계 그림   // 🔫 픽셀랩 포대 — 위를 보는 그림이라 -90°
                        TDisc(b, 28, new Color(0.106f, 0.133f, 0.176f), 0); TBarrel(b, a, 52, 16, c, recoil[0]); break; }
                    case 1: for (int i = 0; i < n; i++) { var b = B(i); TBox(TW((float)M[i * 3], 666), 56, 32, 0, edge, -2); TBox(TW((float)M[i * 3], 666), 52, 28, 0, plateC, -1); TDisc(b, 16, new Color(0.106f, 0.133f, 0.176f), 0);
                            float a = A(i); TBarrel(b, a, 74, 5, c, 0); TDisc(TAlong(b, a, 74), 9, new Color(c.r, c.g, c.b, 0.55f), 5, glow); } break;
                    case 2: { var b = B(0); TBox(TW(640, 668), 82, 28, 0, edge, -2); TBox(TW(640, 668), 78, 24, 0, plateC, -1); TBox(TW(640, 624), 18, 76, 0, Metal, 0);
                        for (int k = 0; k < 3; k++) { bool lit = (k + t * 3) % 3 < 1; TDisc(TW(640, 604 + k * 18), 22 - k * 2, new Color(c.r, c.g, c.b, lit ? 0.85f : 0.35f), 1, ring, 0.28f); }
                        TDisc(b, 11, new Color(0.81f, 0.91f, 1f), 3); TDisc(b, 28 + 6 * pul, new Color(c.r, c.g, c.b, 0.6f), 4, glow); break; }
                    case 3: { var b = B(0); TBox(TW(640, 670), 112, 32, 0, edge, -2); TBox(TW(640, 670), 108, 28, 0, plateC, -1); float a = A(0);
                        for (int k = 0; k < 5; k++) { float u = (k + 0.5f) / 5f; TBox(TAlong(b, a, 50 * u), 10.5f, 24 + 36 * u, a, k % 2 == 0 ? Metal : Metal2, 1); }
                        TBox(TAlong(b, a, 50), 3, 60, a, new Color(c.r, c.g, c.b, 0.6f + 0.4f * pul), 3); break; }
                    case 4: { TBox(TW(640, 652), 98, 58, 0, edge, -2); TBox(TW(640, 652), 94, 54, 0, plateC, -1);
                        for (int i = 0; i < n; i++) { var b = B(i); TBarrel(b, A(i), 24, 13, c, recoil[i]); TDisc(b, 8, new Color(0.106f, 0.133f, 0.176f), 3); } break; }
                    case 5: { var b = B(0); TBox(TW(640, 666), 152, 36, 0, edge, -2); TBox(TW(640, 666), 148, 32, 0, plateC, -1);
                        foreach (float dx in new[] { -52f, 52f }) { TBox(TW(640 + dx, 658), 28, 40, 0, new Color(0.114f, 0.165f, 0.2f), 0); TBox(TW(640 + dx, 648), 20, 4, 0, new Color(c.r, c.g, c.b, 0.35f + 0.3f * pul), 1); TBox(TW(640 + dx, 658), 20, 4, 0, new Color(c.r, c.g, c.b, 0.35f + 0.3f * pul), 1); }
                        TDisc(b, 24, new Color(0.106f, 0.133f, 0.176f), 0); float a = A(0); TBarrel(b, a, 58, 20, c, 0);
                        foreach (float f in new[] { 0.35f, 0.55f, 0.75f }) TBox(TAlong(b, a, 58 * f), 2, 28, a, new Color(c.r, c.g, c.b, 0.8f), 4); break; }
                    case 6: { TBox(TW(651, 645), 140, 64, 0, edge, -2); TBox(TW(651, 645), 136, 60, 0, plateC, -1); TBox(TW(651, 645), 126, 50, 0, Metal, 0);
                        for (int i = 0; i < n; i++) { var b = B(i); TDisc(b, 8, new Color(0.35f, 0.29f, 0.16f), 1); TDisc(b, 6, new Color(0.05f, 0.067f, 0.09f), 2); if (recoil[i] > 0) TDisc(b, 16, new Color(c.r, c.g, c.b, recoil[i]), 3, glow); } break; }
                    case 7: { var b = B(0); TBox(TW(640, 668), 102, 34, 0, edge, -2); TBox(TW(640, 668), 98, 30, 0, plateC, -1); float a = A(0);
                        TDisc(TAlong(b, a, 12), 20, Metal, 0); TDisc(TAlong(b, a, 12), 8, plateC, 1);
                        for (int s = -1; s <= 1; s += 2) { TBox(TAlong(b, a, 36, s * 14), 48, 12, a, Metal, 1); TBox(TAlong(b, a, 56, s * 14), 8, 12, a, s < 0 ? new Color(0.44f, 0.66f, 1f) : new Color(1f, 0.42f, 0.48f), 2); }
                        TDisc(TAlong(b, a, 60), 14 + 8 * pul, new Color(c.r, c.g, c.b, 0.5f), 3, glow); break; }
                    case 8: { var b = B(0); TBox(TW(640, 668), 122, 32, 0, edge, -2); TBox(TW(640, 668), 118, 28, 0, plateC, -1); float a = A(0), L = 108 - recoil[0] * 10;
                        TBox(TAlong(b, a, L / 2, -9.5f), L, 5, a, Metal, 1); TBox(TAlong(b, a, L / 2, 9.5f), L, 5, a, Metal, 1); TBox(TAlong(b, a, 3), 26, 28, a, Metal2, 2);
                        float ch = Mathf.Clamp01(1f - (float)sim.R.next / 1.2f);
                        for (int k = 0; k < 6; k++) TBox(TAlong(b, a, 22 + k * 14), 6, 12, a, new Color(0.62f, 0.82f, 1f, 0.2f + 0.8f * (k < ch * 6 ? ch : 0.15f)), 3);
                        if (ch > 0.5f) TDisc(TAlong(b, a, L), 10 + 24 * ch, new Color(0.75f, 0.9f, 1f, ch * 0.8f), 4, glow); break; }
                }
                WeaponTurrets();
                DrawIcefall();
                DrawAwakeningAccents();
            }
            for (int i = turN; i < turPool.Count; i++) turPool[i].enabled = false;
        }

        // 🔫 산 무기마다 창턱에 포대 하나 — 가운데 기본 빔 둘레로 좌우 번갈아 (09-24 사장님 전탄 B안 「여러 곳에서 쏘는 느낌」)
        static Sprite consoleSpr, mountSpr; static bool consoleTried;
        readonly Vector3[] wTgt = new Vector3[10];
        readonly bool[] sideAwake = new bool[10];
        SweepRun rackRun;

        void ResetRack()
        {
            if (rackRun == sim.R) return;
            rackRun = sim.R;
            System.Array.Clear(sideFiring, 0, sideFiring.Length);
            System.Array.Clear(wTgt, 0, wTgt.Length);
        }
        void ReleaseSide(SwEvent e, Vector3 tip)
        {
            int w = e.k;
            if (!sim.WeaponOwned(w) || w <= 0) return;
            ResetRack();
            var target = PxToWorld(e.x2, e.y2);
            wTgt[w] = target;
            // Channel ticks keep the beam on target without pinning the barrel at full recoil.
            if (w == 8) StartOrbitalLift(tip, target);
            if (w == 1 && sideFiring[w] && Time.time - sideFireAt[w] < .065f) return;
            sideFireAt[w] = Time.time;
            sideFiring[w] = true;
            sideAwake[w] = e.v > 0;
            OrbitSfx.SideRelease(w,sideAwake[w]);
            Warm(12+w,sideAwake[w]?.95f:.71f);
        }

        Vector3 WTurretPos(int w)
        {
            sim.SidePivot(w, out var x, out var y);
            return PxToWorld(x, y);
        }
        float WTurretAng(int w, Vector3 b) { var t = wTgt[w] == Vector3.zero ? turAim : wTgt[w]; var d = t - b; return Mathf.Atan2(d.y, d.x); }

        // Draw a short flash in barrel space. It follows recoil and zoom until the last pixel fades.
        void DrawSideFlash(int w, Vector3 tip, float angle, float age)
        {
            float duration = sideAwake[w] ? .13f : .095f;
            if (age >= duration) return;
            float k = 1f - age / duration;
            float length = (w == 7 ? 26 : w == 4 ? 10 : 17) * k * (sideAwake[w] ? 1.25f : 1);
            Color ink = w == 7 ? new Color(1,.65f,.28f) : WeaponCol(w);
            ink.a = Mathf.Min(1, k * 2);
            TBox(TAlong(tip, angle, length * .45f), length + 3, 3 + 4*k, angle, ink, 6);
            TBox(TAlong(tip, angle, length * .36f), length * .75f + 2, 2, angle, new Color(1,1,.95f,ink.a), 7);
            if (k < .25f) return;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float offset = w == 7 ? 5 : 3 + (1-k)*6;
                float spread = w == 7 ? 0 : sign * .55f;
                TBox(TAlong(tip, angle, length * .33f, sign * offset), length * .54f, 2, angle + spread, ink, 6);
            }
        }
        void WeaponTurrets()
        {
            ResetRack();
            const float up = Mathf.PI / 2;
            var edge = new Color(0.17f, 0.2f, 0.26f);
            for (int w = 1; w < 10; w++)
            {
                float age = sideFiring[w] ? Mathf.Max(0, Time.time - sideFireAt[w]) : Tur2FireSeconds;
                float push = age < .035f ? age / .035f : 1 - Mathf.SmoothStep(0, 1, (age - .035f) / .125f);
                float kick = push * (w == 7 || w == 8 ? 8 : w == 1 ? 3 : 5) * (sideAwake[w] ? 1.2f : 1);
                if (!sim.WeaponOwned(w)) continue;
                var b = WTurretPos(w); float a = WTurretAng(w, b); var frames = SideTur2(w);
                var ts = frames != null ? Tur2Frame(frames, sideFireAt[w], sideFiring[w]) : TurSprite(w);
                if (frames == null && w == 8) ts = Tiered(ts, "w9", sim.Lv("w_orb_x") > 0 ? 3 : sim.Lv("w_orb_a") > 0 ? 2 : 1);
                if (mountSpr != null) TSprite(mountSpr, b + new Vector3(0, -12 * TK, 0), 64, 0, -1);                         // 도트 받침
                else { TBox(b + new Vector3(0, -10 * TK, 0), 58, 14, 0, edge, -2); TBox(b + new Vector3(0, -10 * TK, 0), 54, 10, 0, Dark, -1); }
                var root = TAlong(b, a, -kick);
                if (ts != null) HotTurret(ts,root,frames!=null?Tur2SideWidth:TurW[w]*.85f,a-up,12+w,w);
                else { TDisc(b, 14, Dark, 0); TBarrel(b, a, 50, 10, WeaponCol(w), push); }
                if (sideFiring[w])
                {
                    var tip = TAlong(root, a, (float)SweepSim.SideReach(w));
                    // A beam stays at its release point while the physical barrel kicks back.
                    if ((w == 1 || w == 7) && kick > .1f)
                    {
                        var wake = WeaponCol(w);
                        wake.a = Mathf.Clamp01((.15f - age) * 12);
                        TBox(TAlong(tip, a, kick * .5f), kick + 3, 2, a, wake, 5);
                    }
                    DrawSideFlash(w, tip, a, age);
                }
                if (Time.time - sideFireAt[w] >= Tur2FireSeconds) sideFiring[w] = false;
            }
        }

        void Burst(Vector3 at, Color c, int n, float speed)
        {
            for (int i = 0; i < n && fx.Count < 900; i++)
                Add(pixel, at, Random.Range(0.05f, 0.1f), Color.Lerp(c, Color.white, Random.value * 0.3f), 0, Random.Range(0.35f, 0.8f)).v = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(speed * 0.25f, speed));
        }

        void UpdateFx(float dt)
        {
            UpdateNovaBlasts(dt);
            DrawMineBursts(dt);
            DrawRailShots(dt);
            DrawClusterSalvos();
            UpdateMissiles(dt);
            UpdateVfx(dt);                                                         // 🎆 11-25 픽셀랩 시트 재생 (SweepGameVfx.cs)
            var aS = hud == null ? Vector2.zero : sim.R != null && !sim.R.over ? hud.TallyScreen : hud.CreditScreen;   // 출동 중엔 금화가 계산대로
            Vector3 anchor = hud != null ? ScreenToWorld(aS) : Vector3.zero;
            anchor.z = 0;
            fireballsThisFrame = 0;
            for (int i = frameFx.Count - 1; i >= 0; i--)
            {
                var ff = frameFx[i]; ff.t += dt; int fi = (int)(ff.t * ff.fps);
                if (fi >= ff.f.Length) { Destroy(ff.sr.gameObject); frameFx.RemoveAt(i); continue; }
                ff.sr.sprite = ff.f[fi];
            }
            if (burnView != null)
            {
                burnT -= dt; burnView.enabled = burnT > 0 && sim.R != null && !sim.R.over;
                if (burnView.enabled) burnView.sprite = animBurn[(int)(Time.time * 14) % animBurn.Length];
            }
            if (vacView != null)
            {
                vacT -= dt; vacView.enabled = vacT > 0 && sim.R != null && !sim.R.over;
                if (vacView.enabled) { vacView.sprite = animVortex[(int)(Time.time * 14) % animVortex.Length]; vacView.color = new Color(1, 1, 1, 0.7f * Mathf.Clamp01(vacT / 0.12f)); }
            }
            int liveBefore = fx.Count;
            bool expired = false;
            for (int i = liveBefore - 1; i >= 0; i--)
            {
                var p = fx[i];
                bool delayed = p.age < 0;
                p.age += dt;
                if (delayed) p.sr.enabled = p.age >= 0;                                          // 늦게 나타나는 것 (작살이 닿는 자리) — 나이가 음수인 동안 숨긴다
                float k = Mathf.Max(0, p.age) / p.life;
                var tr = p.tr;
                bool dead = k >= 1f;
                switch (p.kind)
                {
                    case 0: p.v *= Mathf.Exp(-3f * dt); tr.position += p.v * dt; p.sr.color = new Color(p.c.r, p.c.g, p.c.b, 1 - k); break;
                    case 2:   // 금화 — 돈 숫자까지 실제로 날아간다
                        if (p.age > 0.25f) { var to = anchor - tr.position; p.v = Vector3.Lerp(p.v, to.normalized * 18f, 1 - Mathf.Exp(-dt * 7f)); if (to.magnitude < 0.35f) { dead = true; creditPulse = 1f; tallyPulse = 1f; OrbitSfx.Play("coin", 0.3f, 0.05f, 0.1f); } }
                        else p.v *= Mathf.Exp(-3f * dt);
                        tr.position += p.v * dt;
                        break;
                    case 3:
                        tr.position = (p.a + p.b) / 2;
                        var dir = p.b - p.a;
                        tr.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                        tr.localScale = new Vector3(dir.magnitude / pixel.bounds.size.x, 0.04f / pixel.bounds.size.y, 1);
                        p.sr.color = new Color(p.c.r, p.c.g, p.c.b, 1 - k);
                        break;
                    case 5:
                        float s = Mathf.Lerp(0.1f, p.size, 1 - (1 - k) * (1 - k));
                        tr.localScale = Vector3.one * s / ring.bounds.size.x;
                        p.sr.color = new Color(p.c.r, p.c.g, p.c.b, 1 - k);
                        break;
                    case 6: tr.position += p.v * dt; break;       // 추심선
                    case 15: // Short, pixel-snapped splinters travel outward without scaling their pixels.
                    {
                        var head=EffectSnap(Vector3.Lerp(p.a,p.b,Mathf.Clamp01(k)));
                        var tail=EffectSnap(Vector3.Lerp(p.a,p.b,Mathf.Clamp01(k-.16f)));
                        var delta=head-tail;tr.position=(head+tail)*.5f;
                        tr.rotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
                        tr.localScale=new Vector3(Mathf.Max(EffectPixel,delta.magnitude)/square.bounds.size.x,p.size/square.bounds.size.y,1);
                        p.sr.color=p.c;break;
                    }
                    case 13: // One-frame orbital strokes are drawn again every frame at full opacity.
                    case 14: // Crisp effect line: fixed integer pixel thickness, opacity-only decay.
                    {
                        p.a+=p.v*dt;p.b+=p.v*dt;
                        var line=p.b-p.a;tr.position=EffectSnap((p.a+p.b)*.5f);
                        tr.rotation=Quaternion.Euler(0,0,Mathf.Atan2(line.y,line.x)*Mathf.Rad2Deg);
                        tr.localScale=new Vector3(line.magnitude/square.bounds.size.x,p.size/square.bounds.size.y,1);
                        p.sr.color = p.kind == 13 ? p.c : new Color(p.c.r,p.c.g,p.c.b,p.c.a*(1-k));break;
                    }
                    case 8:      // 빔 — 포구에서 조준점까지, 굵기가 줄며 사라진다
                    {
                        tr.position = (p.a + p.b) / 2;
                        var d8 = p.b - p.a;
                        tr.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d8.y, d8.x) * Mathf.Rad2Deg);
                        tr.localScale = new Vector3(d8.magnitude / pixel.bounds.size.x, p.size * (1 - k * 0.7f) / pixel.bounds.size.y, 1);
                        p.sr.color = new Color(p.c.r, p.c.g, p.c.b, p.c.a * (1 - k));
                        break;
                    }
                    case 7: p.sr.color = new Color(p.c.r, p.c.g, p.c.b, p.c.a * (1 - k)); break;
                    case 9:      // 날아가는 알 (작살 머리) — 포구에서 닿는 자리까지 짧은 굵은 선이 날아간다
                    {
                        float u = Mathf.Clamp01(p.age / Mathf.Max(0.01f, p.life - 0.05f)), h = Mathf.Min(1, u), tl = Mathf.Clamp01(u - 0.4f);
                        Vector3 ha = Vector3.Lerp(p.a, p.b, h), ta = Vector3.Lerp(p.a, p.b, tl);
                        if (PerspectiveOn && p.v.z == 0) { ha.y += 0.22f * 4f * h * (1f - h); ta.y += 0.22f * 4f * tl * (1f - tl); }   // 임시값: 작살 탄도 위로 0.22 월드, 양끝은 원래 자리
                        Vector3 d9 = ha - ta;
                        tr.position = (ha + ta) / 2;
                        tr.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d9.y, d9.x) * Mathf.Rad2Deg);
                        tr.localScale = new Vector3(Mathf.Max(0.02f, d9.magnitude) / pixel.bounds.size.x, p.size * (!PerspectiveOn ? 1f : p.v.z != 0 ? DepthAt(p.b) : Mathf.Lerp(1.3f, DepthAt(p.b), u)) / pixel.bounds.size.y, 1);   // 임시값: 포구 1.3→목표 깊이 (작살은 점마다 그 자리 깊이)
                        p.sr.color = new Color(p.c.r, p.c.g, p.c.b, d9.magnitude < 0.03f ? 0 : u >= 1 ? 1 - Mathf.Clamp01((p.age - (p.life - 0.05f)) / 0.05f) : 1);   // 11-27 판독: 막 떠날 땐 길이가 0 이라 포구에 둥근 점이 뭉쳐 번졌다 → 숨김
                        break;
                    }
                    case 10:
                    {
                        float u = Mathf.Clamp01(p.age / p.life);
                        var head = Vector3.Lerp(p.a, p.b, u);
                        var tail = Vector3.MoveTowards(head, p.a, PerspectiveOn ? 0.65f : 0.48f);   // 임시값: 원근 켬 예광선 길이 35% 증가
                        var streak = head - tail;
                        tr.position = (head + tail) * 0.5f;
                        tr.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(streak.y, streak.x) * Mathf.Rad2Deg);
                        tr.localScale = new Vector3(streak.magnitude / pixel.bounds.size.x, p.size * (PerspectiveOn ? Mathf.Lerp(1.3f, DepthAt(p.b), u) : 1f) / pixel.bounds.size.y, 1);   // 임시값: 포구 1.3→목표 깊이
                        p.sr.color = new Color(p.c.r, p.c.g, p.c.b, p.c.a * Mathf.Clamp01((1f - u) * 4f));
                        break;
                    }
                }
                if (dead)
                {
                    p.sr.enabled = false;
                    pool.Push(p);
                    fx[i] = null;
                    expired = true;
                }
            }
            // One stable compaction also preserves the order used for recycling at the cap.
            if (expired) fx.RemoveAll(p => p == null);
            for (int i = pops.Count - 1; i >= 0; i--) { pops[i].age += dt; pops[i].px.y -= 30 * dt; if (pops[i].age > 1f) pops.RemoveAt(i); }
            for (int i = notices.Count - 1; i >= 0; i--) { notices[i].t += Time.unscaledDeltaTime; if (notices[i].t > 2.8f) notices.RemoveAt(i); }
        }

    }
}
