using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎆 11-27 V3 — 블랙홀(생김 · 도는 중 · 붕괴) · 연쇄(오를 때 · 큰 문턱) · 관문 방어막(맞음 · 풀림) · 관문(맞음 · HP 줄 깨짐)
    //    방어막 둥근 푸른 원(HUD) → 육각 테두리 (지구 대기 빛은 그대로). 그림이 없으면 옛 효과 그대로
    public partial class SweepGame
    {
        static VfxSheet VBhSpawn => Sheet("vfx_bh_spawn", 14);
        static VfxSheet VBhLoop => Sheet("vfx_bh_loop", 14, true);
        static VfxSheet VBhCollapse => Sheet("vfx_bh_collapse", 14);
        static VfxSheet VChainPop => Sheet("vfx_chain_pop", 14);
        static VfxSheet VChainBig => Sheet("vfx_chain_big", 14);
        static VfxSheet VShieldHit => Sheet("vfx_shield_hit", 14);
        static VfxSheet VShieldBreak => Sheet("vfx_shield_break", 14);
        static VfxSheet VGateHit => Sheet("vfx_gate_hit", 14);
        static VfxSheet VGateLine => Sheet("vfx_gate_line", 14);
        float SP => 2f * OrthoBase / 720f;                                           // 화면 1px(720 기준) → 월드
        public float TestV3At = -1, TestBhAt = -1;                                   // 에디터 사진용 — 마지막 V3 그림 · 블랙홀 붕괴 시각

        // Planet rings finish at 6. Tethers start at 9, foreground debris at 10.
        const int HoleHaloOrder = 7, HoleCoreOrder = 8;
        SpriteRenderer bhView;
        bool bhWas;

        void DrawBlackHole(SweepRun run)
        {
            bool evolved = DrawGravityEvolution(run);
            bool holding = run.holding && !run.over && !evolved;
            var sheet = VBhLoop;
            LoadAnims();
            if (sheet != null && bhView == null)
                bhView = Make(sheet.f[0], Vector3.zero, 1f, Color.white, HoleCoreOrder);
            if (animHole != null && holeAnim == null)
                holeAnim = Make(animHole[0], Vector3.zero, 1f, new Color(1, 1, 1, .8f), HoleHaloOrder);

            if (bhView != null) bhView.enabled = holding && sheet != null;
            holeCore.enabled = holeGlow.enabled = holding && sheet == null;
            if (holeAnim != null) holeAnim.enabled = holeCore.enabled;
            bool opening = holding && !bhWas;
            bhWas = holding;
            if (!holding) return;

            int n = run.packed.Count;
            var center = PxToWorld(run.hx, run.hy);
            float core = (9 + n * .5f) * 2 / PxPerUnit;
            bool danger = n > .8f * Mathf.Max(1, sim.Cap);
            var at = center + (danger ? (Vector3)(Random.insideUnitCircle * .04f) : Vector3.zero);

            // The scenery lens compresses the centre more than the glow. Start with
            // the unwarped size each frame so the halo never inherits last frame's scale.
            float power = HoleLensReady() ? HoleLensPower(run) : 0;
            var rotation = Quaternion.Euler(0, 0, -39f * power);
            float coreScale = 1 + .435f * power;
            if (sheet != null)
            {
                float size = Mathf.Max(core * 3.1f, OrthoBase / 3f);
                if (opening) PlayVfx(VBhSpawn, center, size * 1.2f, HoleCoreOrder, prio: 2, layer: sceneryLayer);
                bhView.sprite = sheet.f[(int)(Time.time * sheet.fps) % sheet.f.Length];
                bhView.transform.SetPositionAndRotation(center, rotation);
                bhView.transform.localScale = Vector3.one * (size * coreScale / Mathf.Max(.001f, sheet.cellW));
            }
            else
            {
                holeCore.transform.SetPositionAndRotation(at, rotation);
                holeCore.transform.localScale = Vector3.one * (core * coreScale / disc.bounds.size.x);
                holeGlow.transform.SetPositionAndRotation(at, rotation);
                holeGlow.transform.localScale = Vector3.one * (core * 3.2f * (1 + .25f * power) / glow.bounds.size.x);
                holeGlow.color = danger ? new Color(.9f, .3f, .25f, .9f) : new Color(.42f, .31f, .78f, .9f);
                if (holeAnim != null)
                {
                    holeAnim.sprite = animHole[(int)(Time.time * 10) % animHole.Length];
                    holeAnim.transform.SetPositionAndRotation(at, rotation);
                    holeAnim.transform.localScale = Vector3.one * (core * 2.6f * (1 + .27f * power) / FullW(animHole[0]));
                }
            }
            if (danger) OrbitSfx.Play("danger", .6f, .45f, .05f);
            if (Random.value < .5f && n > 0)
            {
                float a = Random.value * 6.28f;
                var p = Add(pixel, center + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * (core * .8f), .06f, Grey, 0, .3f);
                p.v = new Vector3(-Mathf.Sin(a), Mathf.Cos(a)) * 2f;
            }
        }

        /// <summary>블랙홀 터짐 — 붕괴 그림 (폭발 범위 지름 = 그림 닿는 몫 0.77) · 그림이 있으면 Blast k 5 는 소리만</summary>
        void BhCollapseFx(Vector3 at, int n, float radius = 0)
        {
            float R = radius > 0 ? radius / PxPerUnit : (60 + n * 2.5f) * (float)sim.BlastK / PxPerUnit;
            PixelBlastFront(at, R, new Color(.7f,.5f,1f,.8f));
            var sheet=VBhCollapse;
            if(sheet!=null && PlayVfx(sheet, at, Mathf.Min(R * 2f, sheet.cellW * 100f * EffectPixel), 118, 0, 3)>0) TestBhAt=Time.time;
        }

        // ── 🔗 연쇄 — 숫자가 오를 때마다 작은 번쩍(0.1초 간격) · 문턱(10 · 30 · 80 · 200)마다 큰 번쩍
        int chainSeen; float chainPopT;
        /// <summary>연쇄 문턱 큰 번쩍 — 코드로 그린 각진 빛살 (11-27 판독 「가운데 회색 네모 판」 = chain_big 그림 4~6장째의 회백색 연기 → 그림은 안 쓴다) · 둘레에 작은 번쩍</summary>
        void ChainBig(Vector3 at, int tier)
        {
            if (tier <= 0) return;
            int n = 8 + 4 * Mathf.Min(3, tier); float L0 = 70f * SP * (1f + 0.3f * tier), a0 = Random.Range(0f, Mathf.PI * 2);
            for (int i = 0; i < n; i++)
            {
                float a = a0 + i * Mathf.PI * 2 / n, L = L0 * (i % 2 == 0 ? 1f : 0.55f) * Random.Range(0.85f, 1.15f), g = 10f * SP;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                FxLine(at + d * g, at + d * (g + L), (i % 2 == 0 ? 4f : 2.5f) * SP, i % 2 == 0 ? new Color(1f, 0.93f, 0.7f, 1f) : new Color(1f, 0.7f, 0.3f, 0.9f), 0.28f, 119);
            }
            for (int i = 0; i < 6; i++) { float a = a0 + i * Mathf.PI / 3; PlayVfx(VChainPop, at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * L0 * 1.1f, 48f * SP * 1.4f, 119, 0, 1, null, false, 0.03f * i); }
            TestV3At = Time.time;
        }

        // ── 🛡 관문 방어막 · 관문
        float shieldHitT, gateHitT; int gateLinesSeen = -1, gateSeenId = -1; bool gateReadySeen;
        void GateFx(SwEvent e, Vector3 at)
        {
            if (e.k == 0)
            {   // 방어막 맞음 — 막의 맞은 쪽(배 쪽) 가장자리 · 0.08초 간격
                if (Time.time - shieldHitT < 0.08f) return; shieldHitT = Time.time;
                var ship = PxToWorld(sim.ShipX, sim.ShipY); var dir = (ship - at); dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector3.down;
                shFlashAt = Time.time; shFlashC = at; shFlashAng = Mathf.Atan2(dir.y, dir.x); ShieldSparks(at, shFlashAng);                     // 11-27 판독 「shield_hit 가 축구공 같은 구체」 → 그림 대신 맞은 쪽 육각 변이 납작하게 반짝
                TestV3At = Time.time;
            }
            else
            {   // 풀린 관문 맞음 — 관문 위 아무 곳 · 0.1초 간격
                if (Time.time - gateHitT < 0.1f) return; gateHitT = Time.time;
                bool stun=sim.BossStunned;
                Vector3 delta=PxToWorld(sim.R.ax,sim.R.ay)-at;
                Vector3 impact=at+Vector3.ClampMagnitude(delta,GateVisHalf*.72f);
                PlayVfx(VGateHit,impact,64f*SP*(stun?1.65f:1.28f),172,Random.Range(0,4)*90f,1);
                OrbitSfx.PlayPitch(stun?"break":"clank",stun?.52f:.35f,stun?.84f:1.07f);
                if(!GentleHazards)
                {
                    if(stun)shake=Mathf.Max(shake,.08f);
                    for(int j=0;j<(stun?7:4);j++)
                    {
                        float a=Time.time*3+j*2.4f;
                        Vector3 ray=new Vector3(Mathf.Cos(a),Mathf.Sin(a))*EffectPixel;
                        DelayedStroke(impact+ray*5,impact+ray*(stun?19:12),stun?Amber:Color.white,.11f,.015f*(j%3),1);
                    }
                }
                TestV3At = Time.time;
            }
        }
        void GateLineFx(Vector3 gp) { if (PlayVfx(VGateLine, gp + new Vector3(0, GateVisHalf * 0.25f, 0), Mathf.Max(256f * SP * 1.1f, GateVisHalf * 2.2f), 119, 0, 3) > 0) TestV3At = Time.time; }   // 11-27 판독 「안 찍힘」 — 관문 위 1.15 는 화면 위 밖으로 나갔다 → 관문 몸통 위

        /// <summary>매 프레임 — 연쇄 숫자 · 관문 HP 줄 · 방어막 풀림을 보고 · 방어막 육각 테두리를 그린다 (UpdateVfx 에서)</summary>
        void V3Tick()
        {
            var r = sim.R;
            if (r == null || r.over) { chainSeen = 0; gateLinesSeen = -1; return; }
            ShieldEdgeFlash(shFlashC, shFlashAng);                                  // 방어막 맞은 변 반짝 (관문이 없어도 · 흉내 사건도)
            if (r.chain < chainSeen) chainSeen = r.chain;
            if (r.chain > chainSeen)
            {
                chainSeen = r.chain;
                if (r.chain >= 3 && Time.time - chainPopT >= 0.1f && VChainPop != null) { chainPopT = Time.time; PlayVfx(VChainPop, PxToWorld(r.chainX, r.chainY), 48f * SP * 1.4f, 119, Random.Range(0, 4) * 90f, 0); }
            }
            var gj = sim.GateJunk; bool ready = sim.GateUp;
            if (gj == null || gj.dead) { gateLinesSeen = -1; gateSeenId = -1; gateReadySeen = ready; return; }
            var gp = PxToWorld(gj.x, gj.y);
            if (gateSeenId != gj.id) { gateSeenId = gj.id; gateLinesSeen = -1; gateReadySeen = ready; }
            if (ready && !gateReadySeen) { PlayVfx(VShieldBreak, gp, GateVisHalf * 2.52f / 0.77f, 118, 0, 3); shake = Mathf.Max(shake, 0.15f); OrbitSfx.Play("break", 0.8f, 0.03f); TestV3At = Time.time; }   // 방어막 풀림
            gateReadySeen = ready;
            if (ready)
            {
                int lines = SweepSim.RemainingGateLines(gj.hp, gj.max, sim.GateLines);
                if (gateLinesSeen >= 0 && lines < gateLinesSeen) GateLineFx(gp);
                gateLinesSeen = lines;
            }
            else ShieldHex(gp);
        }
        void LateUpdate()
        {
            ApplyBossImpactCamera();
            AlignBossOverlay();
            UpdateHoleLens();
            if (shieldFace != null) shieldFace.enabled = shieldFaceFrame == Time.frameCount;
        }
        /// <summary>방어막 맞음 — 맞은 쪽 육각 변 하나가 밝게 · 이웃 변 반쪽씩 · 안쪽 평행선 · 네모 불똥 (ShieldHex 와 같은 회전)</summary>
        float shFlashAt = -9, shFlashAng; Vector3 shFlashC;
        /// <summary>HUD 관문 이름표가 맞은 변을 덮지 않게 — 반짝이는 동안 1 → 0 (11-27: 관문이 화면 위쪽이면 이름표가 막 아래로 내려와 배 쪽 변을 짙은 상자로 덮었다)</summary>
        public float ShieldFlashK { get { float k = (Time.time - shFlashAt) / ShFlashT; return k < 0 || k >= 1 ? 0 : 1 - k; } }
        const float ShFlashT = 0.4f;
        // 11-27 판독 「사진에 안 나옴」 — 흐려지는 조각(수명 0.16 · 0.35초)은 배치 모드의 긴 프레임(dt)에서 찍기 전에 수명이 끝났다 → 매 프레임 그 시각 기준으로 다시 그린다 (V3Tick)
        void ShieldSparks(Vector3 c, float ang)
        {
            float R = GateVisHalf * 1.26f, a0 = Time.time * 0.15f;
            float rel = Mathf.Repeat(ang - a0, Mathf.PI * 2); int j = Mathf.FloorToInt(rel / (Mathf.PI / 3f)) % 6;
            float b0 = a0 + j * Mathf.PI / 3f, b1 = b0 + Mathf.PI / 3f;
            Vector3 p0 = c + new Vector3(Mathf.Cos(b0), Mathf.Sin(b0), 0) * R, p1 = c + new Vector3(Mathf.Cos(b1), Mathf.Sin(b1), 0) * R, mid = (p0 + p1) / 2, outv = (mid - c).normalized;
            for (int i = 0; i < 4; i++) { var q = Add(square, mid + (p1 - p0) * Random.Range(-0.35f, 0.35f), 4f * SP, i % 2 == 0 ? new Color(0.9f, 1f, 1f) : new Color(0.55f, 0.9f, 1f), 0, 0.4f); q.v = (outv + (Vector3)(Random.insideUnitCircle * 0.6f)) * 140f * SP; q.sr.sortingOrder = 118; }
        }
        void ShieldEdgeFlash(Vector3 c, float ang)
        {
            float fk = (Time.time - shFlashAt) / ShFlashT; if (fk < 0 || fk >= 1) return; float fa = 1f - fk * fk, life = Mathf.Max(0.02f, Time.deltaTime * 1.6f);
            float R = GateVisHalf * 1.26f, a0 = Time.time * 0.15f;
            float rel = Mathf.Repeat(ang - a0, Mathf.PI * 2); int j = Mathf.FloorToInt(rel / (Mathf.PI / 3f)) % 6;
            Vector3 V(int k, float rr) { float b = a0 + k * Mathf.PI / 3f; return c + new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0) * rr; }
            Vector3 p0 = V(j, R), p1 = V(j + 1, R), pm = V(j - 1, R), pn = V(j + 2, R);
            var hot = new Color(0.9f, 1f, 1f, 1f); var cy = new Color(0.55f, 0.9f, 1f, 0.8f);
            hot.a = fa; cy.a = 0.85f * fa;
            FxLine(p0, p1, 6f * SP, hot, life, 118);
            FxLine(p0, Vector3.Lerp(p0, pm, 0.5f), 3.5f * SP, cy, life, 118); FxLine(p1, Vector3.Lerp(p1, pn, 0.5f), 3.5f * SP, cy, life, 118);
            FxLine(V(j, R * 0.9f), V(j + 1, R * 0.9f), 2.5f * SP, new Color(0.6f, 0.9f, 1f, 0.6f * fa), life, 118);
        }

        /// <summary>방어막 — 육각 테두리 두 겹 · 꼭짓점 네모 · 한 변씩 훑는 빛 (11-29 사장님 「보스 방어막 너무 안 보임」 → 굵게 · 진하게 · 잔해 앞으로)</summary>
        void ShieldHex(Vector3 c)
        {
            if (sim.R == null || sim.R.over) return;
            float life = Mathf.Max(0.02f, Time.deltaTime * 1.6f), sp = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f), R = GateVisHalf * 1.26f, w = 12f * SP;   // 임시값: 굵기 2.5 → 12 (화면 약 4px)
            const int Order = 112;   // 임시값: 잔해 · 정거장 앞 (예전 64 는 그림 뒤에 묻혔다)
            ShieldFace(c, R, Time.time * 0.15f);
            for (int layer = 0; layer < 2; layer++)
            {
                float rr = layer == 0 ? R : R * 0.9f, a0 = Time.time * (layer == 0 ? 0.15f : -0.1f);
                var col = layer == 0 ? new Color(0.45f, 1f, 1f, 0.85f + 0.15f * sp) : new Color(0.3f, 0.85f, 1f, 0.55f + 0.15f * sp);   // 임시값: 선명한 하늘색 (11-30 「아직 잘 안 보여」)
                Vector3 prev = default;
                for (int j = 0; j <= 6; j++)
                {
                    float b = a0 + j * Mathf.PI / 3f; var p = c + new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0) * rr;
                    if (j > 0) FxLine(prev, p, layer == 0 ? w : w * 0.6f, col, life, Order);
                    if (layer == 0 && j < 6) FxLine(p - new Vector3(w, 0, 0), p + new Vector3(w, 0, 0), w * 2f, new Color(0.9f, 1f, 1f, 0.9f), life, Order + 1);   // 꼭짓점 네모
                    prev = p;
                }
            }
            {   // 한 변씩 돌아가며 훑는 흰 빛 (1.8초에 한 바퀴)
                float a0 = Time.time * 0.15f, t = Mathf.Repeat(Time.time / 1.8f, 1f) * 6f; int j = Mathf.FloorToInt(t); float u = t - j;   // 임시값: 1.8초
                Vector3 V(int k) { float bb = a0 + k * Mathf.PI / 3f; return c + new Vector3(Mathf.Cos(bb), Mathf.Sin(bb), 0) * R; }
                Vector3 p0 = V(j), p1 = V(j + 1), h = Vector3.Lerp(p0, p1, u);
                FxLine(Vector3.Lerp(p0, p1, Mathf.Max(0, u - 0.35f)), h, w * 1.2f, new Color(1f, 1f, 1f, 0.85f), life, Order + 2);
            }
        }

        // 🛡 11-30 사장님 「관문 쉴드 아직 잘 안 보여」 — 육각 안을 반투명 벌집 무늬로 채운다 (픽셀 그림 · 둥근 빛 없음) · 맞으면 벌집이 번쩍
        SpriteRenderer shieldFace; int shieldFaceFrame = -1; static Sprite shieldFaceSp;
        static Sprite ShieldFaceSprite()
        {
            if (shieldFaceSp != null) return shieldFaceSp;
            const int N = 128; float R = N * 0.5f - 1, cell = R / 4.2f;   // 임시값: 벌집 칸 크기
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N]; float s3 = Mathf.Sqrt(3f);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float fx = x + 0.5f - N * 0.5f, fy = y + 0.5f - N * 0.5f;
                float inner = 1e9f; for (int k = 0; k < 6; k++) { float an = (30f + 60f * k) * Mathf.Deg2Rad; inner = Mathf.Min(inner, R * s3 * 0.5f - (fx * Mathf.Cos(an) + fy * Mathf.Sin(an))); }   // 꼭짓점이 0도인 육각 (테두리 선과 같은 방향)
                if (inner < 0) { px[y * N + x] = new Color32(0, 0, 0, 0); continue; }
                float q = (2f / 3f * fx) / cell, r = (-1f / 3f * fx + s3 / 3f * fy) / cell;   // 벌집 칸 좌표 (꼭짓점 0도 육각 격자)
                float cx = q, cz = r, cy = -q - r; float rx = Mathf.Round(cx), ry = Mathf.Round(cy), rz = Mathf.Round(cz);
                float dx = Mathf.Abs(rx - cx), dy = Mathf.Abs(ry - cy), dz = Mathf.Abs(rz - cz);
                if (dx > dy && dx > dz) rx = -ry - rz; else if (dy > dz) ry = -rx - rz; else rz = -rx - ry;
                float ccx = cell * 1.5f * rx, ccy = cell * s3 * (rz + rx * 0.5f), ex = fx - ccx, ey = fy - ccy;
                float edge = 1e9f; for (int k = 0; k < 6; k++) { float an = (30f + 60f * k) * Mathf.Deg2Rad; edge = Mathf.Min(edge, cell * s3 * 0.5f - (ex * Mathf.Cos(an) + ey * Mathf.Sin(an))); }
                byte a = edge < 1.2f ? (byte)120 : (byte)38;   // 임시값: 벌집 선 47% · 면 15%
                if (inner < 2.5f) a = 0;   // 바깥 테두리는 선으로 따로 그린다
                px[y * N + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px); tex.Apply(false);
            shieldFaceSp = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            return shieldFaceSp;
        }
        void ShieldFace(Vector3 c, float R, float ang)
        {
            if (shieldFace == null) { var go = new GameObject("shieldFace"); go.transform.SetParent(transform); shieldFace = go.AddComponent<SpriteRenderer>(); shieldFace.sprite = ShieldFaceSprite(); shieldFace.sortingOrder = 111; }
            shieldFaceFrame = Time.frameCount; shieldFace.enabled = true;
            shieldFace.transform.position = c; shieldFace.transform.rotation = Quaternion.Euler(0, 0, ang * Mathf.Rad2Deg);
            shieldFace.transform.localScale = Vector3.one * (R * 2f) / shieldFace.sprite.bounds.size.x;
            float hit = Mathf.Clamp01(1f - (Time.time - shieldHitT) / 0.25f);   // 임시값: 맞으면 0.25초 번쩍
            float breathe = 0.85f + 0.15f * Mathf.Sin(Time.time * 2.4f);
            shieldFace.color = Color.Lerp(new Color(0.35f, 0.9f, 1f, breathe), new Color(0.9f, 1f, 1f, 1f), hit);
        }

        /// <summary>에디터 사진용 (AspectTour) — 0 연쇄 큰 번쩍 · 1 방어막 맞음 · 2 풀린 관문 맞음 + HP 줄 깨짐 (화면 사건만 흉내)</summary>
        public void TestV3(int what)
        {
            if (sim == null || sim.R == null) return;
            var gj = sim.GateJunk; var gp = gj != null ? PxToWorld(gj.x, gj.y) : PxToWorld(480, 260);
            if (what == 0) { OnTier(3); ChainBig(PxToWorld(480, 280), 3); for (int i = 0; i < 4; i++) PlayVfx(VChainPop, PxToWorld(480 + Random.Range(-80, 80), 280 + Random.Range(-50, 50)), 48f * SP * 1.4f, 119, 0, 1); }
            else if (what == 1) { shieldHitT = -1; GateFx(new SwEvent { kind = SwEv.GateFx, x = gj != null ? gj.x : 480, y = gj != null ? gj.y : 260, k = 0 }, gp); Debug.Log("[V3] 방어막 맞음 흉내 — 관문 " + (gj != null) + " · 풀림 " + sim.GateUp + " · 자리 " + gp + " · 반경 " + (GateVisHalf * 1.26f).ToString("0.00") + " · 반짝 시각 " + shFlashAt.ToString("0.00")); }
            else { gateHitT = -1; GateFx(new SwEvent { kind = SwEv.GateFx, k = 1 }, gp); GateLineFx(gp); }
            TestV3At = Time.time;
        }
    }
}
