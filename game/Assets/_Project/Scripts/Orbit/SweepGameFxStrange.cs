using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🌌 11-18 특수 무기 셋 그림 · 소리 — 웜홀 · 시간 정지장 · 초신성 씨앗 (시안 arms-mock.html · Sim 은 SweepSim.Strange.cs)
    //    「화려하되 정돈」 층: 잔해(10~109) 위 → 정지장 막 111 · 테 112 · 바늘 113 / 웜홀 빛 112 · 고리 113 · 구멍 114 · 탄환 115~116 / 별 111~113 · 폭발 118
    //    지속 상태는 sim.Strange 를 매 프레임 읽어 그리고 (DrawStrange), 순간은 SwEv.Worm · Stop · Nova 로 받는다 (WormFx · StopFx · NovaFx)
    public partial class SweepGame
    {
        static readonly Color WormIn = new Color(0.7f, 0.55f, 1f), WormOut = new Color(0.37f, 0.82f, 1f), WormOutCore = new Color(0.78f, 0.95f, 1f);
        static readonly Color StopGrey = new Color(0.86f, 0.9f, 0.96f), StopGold = new Color(1f, 0.81f, 0.35f);
        static readonly Color NovaGold = new Color(1f, 0.76f, 0.38f), NovaPale = new Color(1f, 0.95f, 0.77f);
        static Sprite strangeArc, novaRing;
        /// <summary>꼬리가 옅어지는 호 (원의 62%) — 웜홀 고리가 돈다</summary>
        static Sprite StrangeArc()
        {
            if (strangeArc != null) return strangeArc;
            const int N = 128; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float c = (N - 1) * 0.5f, R = N * 0.5f, span = Mathf.PI * 2 * 0.62f; var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float dx = x - c, dy = y - c, r = Mathf.Sqrt(dx * dx + dy * dy) / R, an = Mathf.Repeat(Mathf.Atan2(dy, dx), Mathf.PI * 2);
                float a = Mathf.Min(Mathf.Clamp01((1 - r) * N * 0.5f), Mathf.Clamp01((r - 0.84f) * N * 0.5f));
                a *= an <= span ? Mathf.Pow(an / span, 0.7f) : 0;
                px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * a));
            }
            tex.SetPixels32(px); tex.Apply();
            strangeArc = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N); strangeArc.hideFlags = HideFlags.HideAndDontSave;
            return strangeArc;
        }
        static Sprite NovaRingSpr => novaRing != null ? novaRing : novaRing = Ring(256, 0.955f);
        static Sprite stopRim;
        /// <summary>안은 비고 가장자리로 갈수록 짙어지는 원 — 정지장 거품</summary>
        static Sprite StopRim
        {
            get
            {
                if (stopRim != null) return stopRim;
                const int N = 128; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                float c = (N - 1) * 0.5f, R = N * 0.5f; var px = new Color32[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / R; float a = Mathf.Clamp01((1 - r) * N * 0.5f) * Mathf.Pow(Mathf.Clamp01(r), 3f); px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * a)); }
                tex.SetPixels32(px); tex.Apply();
                stopRim = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N); stopRim.hideFlags = HideFlags.HideAndDontSave;
                return stopRim;
            }
        }

        /// <summary>화면 1px (720 기준) → 월드 — 맵이 넓어져 카메라가 물러나도 웜홀 · 별이 화면에서 같은 크기로 읽히게</summary>
        float StrU => 2f * OrthoBase / 720f;
        Vector3 TiltPt(double cx, double cy, double rx, float a) => PxToWorld(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * rx * SweepSim.Tilt);

        /// <summary>궤도판에 누운 타원 (Tilt) 선 — from ~ to 라디안</summary>
        void TiltArc(double cx, double cy, double r, float from, float to, int seg, float w, Color col, float life, int order)
        {
            Vector3 prev = TiltPt(cx, cy, r, from);
            for (int j = 1; j <= seg; j++) { var p = TiltPt(cx, cy, r, Mathf.Lerp(from, to, j / (float)seg)); FxLine(prev, p, w, col, life, order); prev = p; }
        }

        // ───────── 퍼지는 타원 고리 (정지장 깨짐 · 웜홀 열림)
        class ERing { public double x, y, r0, r1; public float t, dur, w; public Color c; public int order; }
        readonly List<ERing> eRings = new List<ERing>();
        void AddERing(double x, double y, double r0, double r1, float dur, float w, Color c, int order = 117) { if (eRings.Count > 12) eRings.RemoveAt(0); eRings.Add(new ERing { x = x, y = y, r0 = r0, r1 = r1, dur = dur, w = w, c = c, order = order }); }

        // ───────── 화면 쪽 상태 (열림 · 닫힘을 부드럽게)
        float wormK, stopK; Vector3 wormInAt, wormOutAt; double wormIx, wormIy, wormR; double stopX, stopY, stopR;
        float novaShow; int novaSeenEat; float novaDrip;
        Pop stopPop, stopGold;

        /// <summary>정지장 숫자 자리 — 막 바로 위 (화면 위쪽이면 관문 체력 띠와 겹치지 않게 막 아래)</summary>
        float StopNumY(double x, double y, double r)
        {
            float py = (float)(y - r * SweepSim.Tilt - 14);
            if (cam != null && cam.WorldToViewportPoint(PxToWorld(x, py)).y > 0.86f) py = (float)(y + r * SweepSim.Tilt + 14);
            return py;
        }

        void DrawStrange(float dt)
        {
            var R = sim.R; var s = sim.Strange;
            bool live = R != null && !R.over && s != null;
            float life = Mathf.Max(0.02f, dt * 1.6f), u = StrU, t = Time.time;
            for (int i = eRings.Count - 1; i >= 0; i--)
            {
                var e = eRings[i]; e.t += dt; if (e.t >= e.dur || !live) { eRings.RemoveAt(i); continue; }
                float k = e.t / e.dur, ek = 1 - (1 - k) * (1 - k);
                TiltArc(e.x, e.y, e.r0 + (e.r1 - e.r0) * ek, 0, Mathf.PI * 2, 40, e.w * (1 - 0.5f * k), new Color(e.c.r, e.c.g, e.c.b, e.c.a * (1 - k)), life, e.order);
            }
            if (stopGold != null) { if (stopGold.age >= 1f || !live) stopGold = null; else if (!pops.Contains(stopGold)) pops.Add(stopGold); }
            if (!live) { wormK = stopK = 0; novaShow = 0; if (stopPop != null) { pops.Remove(stopPop); stopPop = null; } return; }

            // 🕳 웜홀 — 보라 입구 · 하늘색 출구 (돌아가는 호 셋 · 가운데 검은 구멍) · 입구 둘레 옅은 소용돌이 · 빨려 드는 잔해 선 · 출구 탄환 꼬리
            if (s.wOn) { wormK = Mathf.MoveTowards(wormK, 1, dt / 0.3f); wormIx = s.wIx; wormIy = s.wIy; wormR = s.wR; wormInAt = PxToWorld(s.wIx, s.wIy); wormOutAt = PxToWorld(s.wOx, s.wOy); }
            else wormK = Mathf.MoveTowards(wormK, 0, dt / 0.3f);
            if (wormK > 0.01f)
            {
                float ek = wormK * wormK * (3 - 2 * wormK);
                Portal(wormInAt, ek, WormIn, 1, t, life, u);
                Portal(wormOutAt, ek, WormOut, -1, t, life, u);
                for (int i = 0; i < 2; i++)
                {   // 끌어당기는 범위 — 안으로 감기는 옅은 호 둘 (판정 반경 wR 안)
                    float a0 = -t * (1.6f + i * 0.7f) + i * 3.1f; double rr = wormR * (0.62f + 0.3f * i) * (0.85f + 0.15f * ek);
                    TiltArc(wormIx, wormIy, rr, a0, a0 + 1.7f, 10, 1.6f * u * 1.2f, new Color(WormIn.r, WormIn.g, WormIn.b, 0.22f * ek), life, 111);
                }
            }
            foreach (var q in s.suck)
            {   // 빨려 드는 잔해 — 지나온 길을 짧은 보라 선으로
                if (q.d == null || q.d.dead) continue;
                var cur = PxToWorld(q.d.x, q.d.y); double e0 = Mathf.Max(0, (float)q.t - 0.35f); e0 *= e0;
                var tail = PxToWorld(q.sx + (s.wIx - q.sx) * e0, q.sy + (s.wIy - q.sy) * e0);
                FxLine(tail, cur, 5f * u, new Color(WormIn.r, WormIn.g, WormIn.b, 0.35f), life, 112);
                FxLine(tail, cur, 1.8f * u, new Color(0.9f, 0.85f, 1f, 0.85f), life, 113);
            }
            foreach (var b in s.shots)
            {   // 출구 탄환 — 하늘색 꼬리 (출구 뒤로는 안 늘어난다)
                double sp = System.Math.Sqrt(b.vx * b.vx + b.vy * b.vy); if (sp < 1) continue;
                double gone = System.Math.Sqrt((b.x - s.wOx) * (b.x - s.wOx) + (b.y - s.wOy) * (b.y - s.wOy)), L = System.Math.Min(70, gone);
                var head = PxToWorld(b.x, b.y); var tl = PxToWorld(b.x - b.vx / sp * L, b.y - b.vy / sp * L);
                FxLine(tl, head, 6f * u, new Color(WormOut.r, WormOut.g, WormOut.b, 0.3f), life, 115);
                FxLine(tl, head, 2.2f * u, new Color(WormOutCore.r, WormOutCore.g, WormOutCore.b, 0.95f), life, 116);
                FxGlow(head, 14f * u, new Color(0.6f, 0.9f, 1f, 0.7f), life, 116);
            }

            // ⏸ 시간 정지장 — 회색 반투명 막(안쪽 색이 바랜다) · 테 · 눈금 · 남은 시간 바늘 · 위에 모인 피해 숫자 하나
            if (s.sOn) { stopK = Mathf.MoveTowards(stopK, 1, dt / 0.2f); stopX = s.sX; stopY = s.sY; stopR = s.sR; }
            else stopK = Mathf.MoveTowards(stopK, 0, dt / 0.15f);
            if (stopK > 0.01f)
            {
                float ek = 1 - (1 - stopK) * (1 - stopK); double r = stopR * ek; var c = PxToWorld(stopX, stopY);
                var mb = Add(disc, c, 1f, new Color(0.3f, 0.32f, 0.37f, 0.3f * ek), 12, life); mb.sr.sortingOrder = 111;   // 회색 막 — 안쪽 색이 바랜다 (하얗게 덮지 않게 옅게)
                mb.sr.transform.localScale = new Vector3((float)(r * 2) / PxPerUnit / disc.bounds.size.x, (float)(r * 2 * SweepSim.Tilt) / PxPerUnit / disc.bounds.size.y, 1);
                var rim = Add(StopRim, c, 1f, new Color(0.8f, 0.84f, 0.92f, 0.12f * ek), 12, life); rim.sr.sortingOrder = 111;   // 가장자리일수록 짙게 (거품)
                rim.sr.transform.localScale = new Vector3((float)(r * 2) / PxPerUnit / StopRim.bounds.size.x, (float)(r * 2 * SweepSim.Tilt) / PxPerUnit / StopRim.bounds.size.y, 1);
                TiltArc(stopX, stopY, r, 0, Mathf.PI * 2, 40, 2f * u * 1.2f, new Color(StopGrey.r, StopGrey.g, StopGrey.b, 0.85f * ek), life, 112);
                for (int i = 0; i < 12; i++)
                {   // 눈금 열둘
                    float a = i * Mathf.PI / 6; FxLine(TiltPt(stopX, stopY, r * 0.9f, a), TiltPt(stopX, stopY, r, a), (i % 3 == 0 ? 2f : 1.2f) * u, new Color(StopGrey.r, StopGrey.g, StopGrey.b, 0.5f * ek), life, 112);
                }
                float left = s.sOn && s.sDur > 0 ? Mathf.Clamp01((float)(s.sT / s.sDur)) : 0, hand = -Mathf.PI / 2 + (1 - left) * Mathf.PI * 2;   // 12시에서 시계 방향으로 한 바퀴 = 풀림 (sim px 는 y 가 아래)
                FxLine(c, TiltPt(stopX, stopY, r * 0.78f, hand), 2.2f * u, new Color(1f, 1f, 1f, 0.8f * ek), life, 113);
                FxGlow(c, 9f * u, new Color(1f, 1f, 1f, 0.8f * ek), life, 113);
                double pool = s.sOn ? s.sPool + s.sPoolG : 0;
                if (pool >= 1 && s.sOn)
                {   // 모인 피해 — 막 위에 숫자 하나 (매 프레임 같은 자리)
                    if (stopPop == null || !pops.Contains(stopPop)) { stopPop = new Pop { c = new Color(0.82f, 0.86f, 0.93f), size = 15 }; pops.Add(stopPop); }
                    stopPop.px = new Vector2((float)stopX, StopNumY(stopX, stopY, stopR)); stopPop.age = 0.05f; stopPop.text = stopPop.baseText = KNum.Fmt(pool); stopPop.size = 15 + Mathf.Min(5, Mathf.Log10((float)pool + 1));
                }
            }
            if (!s.sOn && stopPop != null) { pops.Remove(stopPop); stopPop = null; }

            // ✷ 초신성 씨앗 — 먹은 만큼 단계별로 부푸는 별 · 둘레에서 입자가 빨려 든다 · 터지기 직전 떨림
            if (s.nOn)
            {
                if (novaShow <= 0) novaSeenEat = s.nEat;
                float g = s.nCap > 0 ? Mathf.Clamp01(s.nEat / (float)s.nCap) : 0, stg = s.nStage / 3f;
                float ripe = Mathf.Clamp01(1 - (float)(s.nT / SweepSim.NovaT));
                float want = 5f + (float)s.nR * 0.45f + 4f * ripe; novaShow = novaShow <= 0 ? want * 0.5f : Mathf.Lerp(novaShow, want, 1 - Mathf.Exp(-dt * 8f));
                bool soon = s.nT < 0.6; float jit = soon ? (float)(0.6 - s.nT) * 6f : 0;
                var c = PxToWorld(s.nX, s.nY) + (Vector3)(Random.insideUnitCircle * jit * u);
                float pul = 1 + 0.06f * Mathf.Sin(t * (6 + 10 * g));
                FxGlow(c, (26 + 70 * g + 14 * ripe) * u * 2 * pul, new Color(NovaGold.r, NovaGold.g, NovaGold.b, 0.25f + 0.35f * g), life, 111);
                {   // 네 갈래 빛살 — 단계마다 길어지고, 2단계부터 대각 빛살이 더해진다 · 천천히 돈다
                    float ra = t * 0.6f, L = novaShow * (2.4f + 1.4f * stg) * u;
                    for (int i = 0; i < 2; i++) { var d = new Vector3(Mathf.Cos(ra + i * Mathf.PI / 2), Mathf.Sin(ra + i * Mathf.PI / 2)) * L; FxLine(c - d, c + d, 1.8f * u, new Color(1f, 0.92f, 0.7f, 0.5f + 0.3f * g), life, 112); }
                    if (stg >= 0.66f) for (int i = 0; i < 2; i++) { var d = new Vector3(Mathf.Cos(ra + Mathf.PI / 4 + i * Mathf.PI / 2), Mathf.Sin(ra + Mathf.PI / 4 + i * Mathf.PI / 2)) * L * 0.55f; FxLine(c - d, c + d, 1.3f * u, new Color(1f, 0.85f, 0.55f, 0.45f), life, 112); }
                }
                var core = Add(disc, c, novaShow * 2 * u * pul, new Color(1f, 0.8f, 0.45f, 1f), 12, life); core.sr.sortingOrder = 112;
                var hot = Add(disc, c, novaShow * 1.3f * u * pul, NovaPale, 12, life); hot.sr.sortingOrder = 113;
                for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6 + t * 0.4f; var p = TiltPt(s.nX, s.nY, s.nEatR, a); FxGlow(p, 6f * u, new Color(NovaGold.r, NovaGold.g, NovaGold.b, 0.5f), life, 111); }   // 먹는 범위 — 점 열둘
                if (!Calm && fx.Count < 1500)
                {
                    novaDrip -= dt;
                    int burst = Mathf.Clamp(s.nEat - novaSeenEat, 0, 6) * 3; novaSeenEat = s.nEat;
                    if (novaDrip <= 0) { novaDrip = 0.07f - 0.035f * g; burst += 1; }
                    for (int i = 0; i < burst; i++)
                    {   // 빨려 드는 입자 — 둘레에서 별로
                        float a = Random.value * Mathf.PI * 2; var p = TiltPt(s.nX, s.nY, s.nEatR * Random.Range(0.55f, 1f), a);
                        var q = Add(pixel, p, (i < burst - 1 ? 3.5f : 2.5f) * u, i < burst - 1 ? new Color(1f, 0.93f, 0.75f) : new Color(1f, 0.88f, 0.62f, 0.7f), 0, 0.32f);
                        q.v = (c - p) / 0.2f; q.sr.sortingOrder = 112;
                    }
                }
            }
            else novaShow = 0;
        }

        /// <summary>웜홀 한쪽 — 빛 · 돌아가는 호 셋 · 가운데 검은 구멍 (dir 1 입구 · -1 출구는 거꾸로 돈다)</summary>
        void Portal(Vector3 c, float k, Color col, int dir, float t, float life, float u)
        {
            float pr = 28f * u * k;
            FxGlow(c, pr * 3.4f, new Color(col.r, col.g, col.b, 0.42f * k), life, 112);
            var arc = StrangeArc();
            for (int i = 0; i < 3; i++)
            {
                var a = Add(arc, c, pr * 2 * (1 - i * 0.27f), new Color(col.r, col.g, col.b, (0.95f - i * 0.18f) * k), 12, life); a.sr.sortingOrder = 113;
                a.sr.transform.rotation = Quaternion.Euler(0, 0, dir * t * (160 + i * 90) + i * 120);
            }
            var hole = Add(disc, c, pr * 0.62f, new Color(0.016f, 0.024f, 0.05f, 0.95f * k), 12, life); hole.sr.sortingOrder = 114;
        }

        // ───────── 순간 (SweepGameEvents.cs PlayEv 에서)
        /// <summary>🕳 웜홀 사건 — kk 0 열림 · 1 빨려 듦 · 2 발사 · 3 닫힘 · 4 탄환 맞음 · 5 입구 이동</summary>
        void WormFx(SwEvent e, Vector3 at)
        {
            float u = StrU;
            switch (e.k)
            {
                case 0:
                {
                    var o = PxToWorld(e.x2, e.y2);
                    Add(ring, at, 0.1f, new Color(WormIn.r, WormIn.g, WormIn.b, 0.9f), 5, 0.3f, 70f * u).sr.sortingOrder = 113;
                    Add(ring, o, 0.1f, new Color(WormOut.r, WormOut.g, WormOut.b, 0.9f), 5, 0.3f, 70f * u).sr.sortingOrder = 113;
                    AddERing(e.x, e.y, e.v * 0.3, e.v, 0.45f, 2f * u, new Color(WormIn.r, WormIn.g, WormIn.b, 0.45f), 111);   // 끌어당길 범위를 한 번 보여 준다
                    OrbitSfx.PlayPitch("whoosh", 0.5f, 0.6f);
                    break;
                }
                case 1: OrbitSfx.PlayPitch("whoosh", 0.12f, 1.7f, 0.12f); break;
                case 2:
                {   // 출구에서 나가는 탄 — 곧 맞아 사라져도 읽히게 짧은 꼬리를 남긴다
                    var d = PxToWorld(e.x2, e.y2) - at; var tip = at + d.normalized * Mathf.Min(d.magnitude, 70f * u);
                    FxLine(at, tip, 6f * u, new Color(WormOut.r, WormOut.g, WormOut.b, 0.35f), 0.14f, 115); FxLine(at, tip, 2f * u, new Color(WormOutCore.r, WormOutCore.g, WormOutCore.b, 0.9f), 0.12f, 116);
                    FxGlow(at, 26f * u, new Color(0.7f, 0.93f, 1f, 0.85f), 0.1f, 116); OrbitSfx.PlayPitch("launch", 0.2f, 1.9f, 0.08f); break;
                }
                case 3: OrbitSfx.PlayPitch("whoosh", 0.3f, 0.45f); break;
                case 4: FxGlow(at, 22f * u, new Color(0.6f, 0.9f, 1f, 0.8f), 0.12f, 117); if (!Calm) Burst(at, WormOut, 3, 3f); OrbitSfx.Play("clank", 0.3f, 0.06f); break;
                case 5: FxGlow(PxToWorld(e.x2, e.y2), 50f * u, new Color(WormIn.r, WormIn.g, WormIn.b, 0.45f), 0.25f, 112); Add(ring, at, 0.1f, new Color(WormIn.r, WormIn.g, WormIn.b, 0.8f), 5, 0.25f, 60f * u).sr.sortingOrder = 113; OrbitSfx.PlayPitch("whoosh", 0.22f, 0.9f); break;
            }
        }

        /// <summary>⏸ 시간 정지장 사건 — kk 0 열림 · 1 풀림 (x2 = 덤 피해 합 · y2 = 맞는 수) · 2 관문 덤 피해</summary>
        void StopFx(SwEvent e, Vector3 at)
        {
            float u = StrU;
            if (e.k == 0) { AddERing(e.x, e.y, e.v * 1.25, e.v, 0.2f, 2.5f * u, new Color(StopGrey.r, StopGrey.g, StopGrey.b, 0.7f), 112); OrbitSfx.PlayPitch("tick", 0.55f, 0.5f); return; }
            if (e.k == 2) { FxGlow(at, 60f * u, new Color(StopGold.r, StopGold.g, StopGold.b, 0.6f), 0.25f, 118); return; }
            // 풀림 — 막이 깨진다: 테 조각이 바깥으로 · 금빛 고리 · 금색 큰 숫자 하나
            stopK = 0; if (stopPop != null) { pops.Remove(stopPop); stopPop = null; }
            double r = e.v;
            if (fx.Count < 1500)
                for (int i = 0; i < (Calm ? 10 : 22); i++)
                {
                    float a = i * Mathf.PI * 2 / (Calm ? 10 : 22) + Random.Range(-0.08f, 0.08f); var p = TiltPt(e.x, e.y, r, a);
                    var sh = Add(pixel, p, Random.Range(0.06f, 0.11f), i % 4 == 0 ? StopGold : StopGrey, 0, 0.6f); sh.sr.sortingOrder = 117;
                    sh.v = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * (float)SweepSim.Tilt, 0) * Random.Range(2.5f, 4.5f);
                }
            AddERing(e.x, e.y, r, r * 1.45, 0.4f, 4f * u, new Color(StopGold.r, StopGold.g, StopGold.b, 0.95f), 117);
            AddERing(e.x, e.y, r * 0.95, r * 1.15, 0.25f, 2f * u, new Color(1f, 1f, 1f, 0.8f), 117);
            var fl = Add(glow, at, 1f, new Color(1f, 0.9f, 0.6f, 0.22f), 7, 0.2f); fl.sr.sortingOrder = 112;
            fl.sr.transform.localScale = new Vector3((float)(r * 2.2) / PxPerUnit / glow.bounds.size.x, (float)(r * 2.2 * SweepSim.Tilt) / PxPerUnit / glow.bounds.size.y, 1);
            if (e.x2 >= 1) { PopAt(e.x, StopNumY(e.x, e.y, r), KNum.Fmt(e.x2), StopGold, 22 + Mathf.Min(10, Mathf.Log10((float)e.x2 + 1) * 1.6f)); stopGold = pops[pops.Count - 1]; }   // 덤 피해로 부서진 잔해 숫자들이 같은 프레임에 밀어내지 않게 DrawStrange 가 지킨다
            shake = Mathf.Max(shake, 0.08f);
            OrbitSfx.Play("break", 0.6f, 0.05f); OrbitSfx.PlayPitch("tick", 0.45f, 1.6f);
        }

        /// <summary>✷ 초신성 씨앗 사건 — kk 0 별 생김 · 1 커짐 (y2 = 단계) · 2 고리 폭발 (v = 반지름) · 3 관문 되돌림 (v = 피해)</summary>
        void NovaFx(SwEvent e, Vector3 at)
        {
            float u = StrU;
            if (e.k == 0) { novaShow = 0; FxGlow(at, 40f * u, new Color(1f, 0.9f, 0.6f, 0.7f), 0.2f, 112); OrbitSfx.PlayPitch("supply", 0.3f, 0.7f); return; }
            if (e.k == 1)
            {   // 한 단계 부풂 — 짧은 금빛 맥박
                int st = (int)e.y2;
                Add(ring, at, 0.1f, new Color(NovaGold.r, NovaGold.g, NovaGold.b, 0.8f), 5, 0.3f, ((float)e.v * 2 + 30) * u * 2).sr.sortingOrder = 112;
                OrbitSfx.PlayPitch("tick", 0.4f, 1.1f + 0.3f * st);
                return;
            }
            if (e.k == 3)
            {   // 11-18 관문 되돌림 — 먹은 관문 피해 일부가 한꺼번에 · 금색 큰 숫자 하나
                FxGlow(at, 70f * u, new Color(NovaGold.r, NovaGold.g, NovaGold.b, 0.7f), 0.3f, 118);
                if (e.v >= 1) PopAt(e.x, e.y - 46, KNum.Fmt(e.v), NovaGold, 22 + Mathf.Min(10, Mathf.Log10((float)e.v + 1) * 1.6f));
                return;
            }
            // 폭발 — 국소 섬광 · 흰 고리(판정 반지름) · 금빛 넓은 고리 · 불똥
            novaShow = 0;
            float rw = (float)e.v / PxPerUnit;
            Add(glow, at, rw * 1.6f, new Color(1f, 0.97f, 0.88f, 0.95f), 7, 0.16f).sr.sortingOrder = 118;
            Add(glow, at, rw * 0.6f, Color.white, 7, 0.1f).sr.sortingOrder = 119;
            Add(glow, at, rw * 2.4f, new Color(NovaGold.r, NovaGold.g, NovaGold.b, 0.4f), 7, 0.35f).sr.sortingOrder = 111;
            Add(NovaRingSpr, at, 0.1f, new Color(1f, 1f, 1f, 0.95f), 5, 0.38f, rw * 2f).sr.sortingOrder = 118;
            var gr = Add(ring, at, 0.1f, new Color(StopGold.r, StopGold.g, StopGold.b, 0.4f), 5, 0.45f, rw * 2.1f); gr.sr.sortingOrder = 117; gr.age = -0.03f;
            if (!Calm && fx.Count < 1500)
                for (int i = 0; i < 26; i++) { var sp = Add(pixel, at, Random.Range(0.07f, 0.12f), i % 2 == 0 ? Color.white : new Color(1f, 0.85f, 0.54f), 0, 0.55f); sp.v = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(0.4f, 1.1f) * rw * 3f); sp.sr.sortingOrder = 118; }
            shake = Mathf.Max(shake, 0.12f + Mathf.Min(0.12f, (float)e.x2 * 0.004f));
            OrbitSfx.Play("blast", 0.9f, 0.05f); OrbitSfx.PlayPitch("break", 0.55f, 0.8f);
        }
    }
}
