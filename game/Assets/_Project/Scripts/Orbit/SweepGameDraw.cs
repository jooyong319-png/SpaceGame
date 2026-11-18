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
        static readonly float[] PlanetR = { 118, 80, 96, 150, 104, 64, 130, 125, 58, 70, 110, 96, 66, 76, 92 };   // 11-14 12 케레스 · 13 유로파 · 14 타이탄   // 9 오르트 · 10 태양권 계면 · 11 성간 (09-27)   // 5 소행성대(세레스) · 6 천왕성 · 7 해왕성 · 8 카이퍼(명왕성)
        static readonly Color[] AtmoCol = { new Color(0.35f, 0.6f, 1f, 0.35f), new Color(0.8f, 0.8f, 0.85f, 0.06f), new Color(1f, 0.5f, 0.35f, 0.18f), new Color(1f, 0.8f, 0.55f, 0.2f), new Color(1f, 0.9f, 0.6f, 0.16f) , new Color(0.7f, 0.65f, 0.6f, 0.05f), new Color(0.55f, 0.9f, 0.95f, 0.3f), new Color(0.3f, 0.45f, 1f, 0.35f), new Color(0.85f, 0.8f, 0.75f, 0.05f), new Color(0.75f, 0.9f, 1f, 0.12f), new Color(1f, 0.45f, 0.8f, 0.35f), new Color(0.55f, 0.4f, 1f, 0.2f), new Color(0.75f, 0.75f, 0.8f, 0.06f), new Color(0.7f, 0.88f, 1f, 0.14f), new Color(1f, 0.7f, 0.35f, 0.4f) };   // 11-14 케레스 · 유로파 · 타이탄(짙은 대기)
        static readonly Color[] BandCol = { new Color(0.43f, 0.55f, 0.78f), new Color(0.6f, 0.6f, 0.66f), new Color(0.8f, 0.45f, 0.35f), new Color(0.8f, 0.62f, 0.42f), new Color(0.85f, 0.75f, 0.5f) , new Color(0.62f, 0.55f, 0.48f), new Color(0.5f, 0.78f, 0.82f), new Color(0.38f, 0.5f, 0.9f), new Color(0.7f, 0.66f, 0.62f), new Color(0.72f, 0.85f, 0.95f), new Color(0.9f, 0.45f, 0.7f), new Color(0.45f, 0.38f, 0.75f), new Color(0.6f, 0.58f, 0.55f), new Color(0.62f, 0.8f, 0.92f), new Color(0.85f, 0.62f, 0.32f) };   // 11-14 케레스 · 유로파 · 타이탄
        int shownPlanet = -1;

        void DrawWorld()
        {
            int pi = sim.ViewPlanet;                                                     // 🌌 11-14 무한 궤도 구역은 다른 행성 그림을 빌려 쓴다 (궤도 값 o 는 그대로 성간)
            var o = SweepSim.Orbits[sim.S.orbit];
            if (pi != shownPlanet) { shownPlanet = pi; earth.sprite = PlanetArt.Get(pi); }
            var pf = PlanetFrames(pi);                                                   // 🪐 픽셀랩 회전 행성 (09-24) — 없으면 코드 그림
            if (pf != null) earth.sprite = pf[(int)(Time.time * 3f) % pf.Length];
            earthR = Mathf.Lerp(earthR, PlanetR[pi], 1 - Mathf.Exp(-Time.deltaTime * 2.5f));
            float d = earthR * 2 / PxPerUnit;
            earth.transform.localScale = Vector3.one * d / earth.sprite.bounds.size.x;
            earth.transform.rotation = Quaternion.Euler(0, 0, pi == 3 || pi == 4 ? 0 : -8f);
            atmo.color = AtmoCol[pi];
            atmo.transform.localScale = Vector3.one * d * 1.45f * (1f + 0.02f * Mathf.Sin(t)) / glow.bounds.size.x;
            rim.transform.localScale = Vector3.one * (d + 0.12f) / ring.bounds.size.x;
            rim.color = new Color(1f, 0.87f, 0.58f, 0);                                  // 행성 둘레 노란 고리 — 없앰 (09-24)
            // 토성 — 고리가 행성을 감싼다 (띠 안쪽까지만)
            bool saturn = pi == 4;
            ringB.enabled = ringF.enabled = saturn;
            if (saturn)
            {
                float rw = (float)o.bi * 0.95f * 2 / PxPerUnit;
                var sc = new Vector3(rw / ringB.sprite.bounds.size.x, rw * 0.3f / ringB.sprite.bounds.size.y, 1);
                ringB.transform.localScale = ringF.transform.localScale = sc;
                ringB.transform.rotation = ringF.transform.rotation = Quaternion.Euler(0, 0, -6f);
            }
            // 멀리 — 지구에선 달이, 화성 너머로는 작은 해가 보인다
            moon.enabled = pi == 0;
            if (pi == 0 && moon.sprite != PlanetArt.Get(1)) { moon.sprite = PlanetArt.Get(1); moon.color = Color.white; moon.transform.localScale = Vector3.one * 0.6f / moon.sprite.bounds.size.x; }
            bool geo = pi >= 2;
            sun.enabled = sunCore.enabled = geo;
            if (geo)
            {
                float far = pi == 2 ? 1f : pi == 5 ? 0.8f : pi == 12 ? 0.7f : pi == 3 ? 0.6f : pi == 13 ? 0.5f : pi == 4 ? 0.42f : pi == 14 ? 0.36f : pi == 6 ? 0.3f : pi == 7 ? 0.22f : 0.15f;   // 멀수록 해가 작다
                float pulse = (1f + 0.03f * Mathf.Sin(t * 0.8f)) * far;
                sun.transform.localScale = Vector3.one * 7.5f * pulse / glow.bounds.size.x;
                sunCore.transform.localScale = Vector3.one * 0.5f * pulse / disc.bounds.size.x;
            }
            float inner = (float)(o.bi / sim.Bo);
            if (Mathf.Abs(inner - bandInner) > 0.001f) { bandInner = inner; var oldBand = bandSprite; bandSprite = Ring(256, inner); band.sprite = bandSprite; if (oldBand != null) { Destroy(oldBand.texture); Destroy(oldBand); } }   // 10-31 행성을 옮길 때마다 텍스처가 남았다
            float outer = (float)sim.Bo * 2 / PxPerUnit;
            band.transform.localScale = new Vector3(outer / bandSprite.bounds.size.x, outer * (float)SweepSim.Tilt / bandSprite.bounds.size.y, 1);
            Color bc = BandCol[pi];
            bc.a = 0.018f + bandLit * 0.02f; band.color = bc;                               // 띠 채움은 아주 옅게 — 궤도선이 주인공
            bandGlow.transform.localScale = new Vector3(outer * 1.004f / thinRing.bounds.size.x, outer * 1.004f * (float)SweepSim.Tilt / thinRing.bounds.size.y, 1);
            bandGlow.color = new Color(1f, 0.85f, 0.5f, bandLit * 0.8f + edgeGlow * 0.3f);   // 케슬러 — 바깥 궤도선이 빛난다
            float tilt = (float)SweepSim.Tilt;
            for (int k = 0; k < 5; k++)
            {
                float rk = Mathf.Lerp(inner, 1f, k / 4f), w = outer * rk; bool edgeK = k == 0 || k == 4;
                tracks[k].transform.localScale = new Vector3(w / thinRing.bounds.size.x, w * tilt / thinRing.bounds.size.y, 1);
                var tc = Color.Lerp(bc, Color.white, 0.45f); tc.a = (edgeK ? 0.34f : 0.12f) + bandLit * 0.15f;
                if (trackWave > 0) { float wv = Mathf.Clamp01(1 - Mathf.Abs(k / 4f - (1 - trackWave) * 1.25f) * 3.2f); if (wv > 0) { tc = Color.Lerp(tc, new Color(1f, 0.87f, 0.58f, 0.9f), wv); } }   // 11-01 고비 — 금빛이 안쪽 궤도선에서 바깥으로 지나간다
                tracks[k].color = tc;
            }
            // 빛점 — 안쪽 궤도일수록 빨리 돈다 (케플러 느낌). 뒤쪽 반은 행성 뒤로
            for (int i = 0; i < trackDots.Length; i++)
            {
                int k = i % 5; float rk = Mathf.Lerp(inner, 1f, k / 4f), R = outer * 0.5f * rk;
                float a = dotPhase[i] + t * 0.22f / Mathf.Pow(rk, 1.5f) * (float)o.spin;
                var dv = trackDots[i]; dv.transform.position = new Vector3(Mathf.Cos(a) * R, Mathf.Sin(a) * R * tilt, 0);
                dv.sortingOrder = Mathf.Sin(a) < 0 ? 3 : 6;
                var dc = Color.Lerp(bc, Color.white, 0.7f); dc.a = 0.55f + 0.25f * Mathf.Sin(t * 3 + i); dv.color = dc;
                dv.transform.localScale = Vector3.one * (k == 0 || k == 4 ? 0.2f : 0.14f) / glow.bounds.size.x;
            }
            LegWorld(pi); EndSectorTint();                                                                   // 🚀 11-13 항해 연출 (SweepGameVoyage.cs)
        }

        /// <summary>🌌 11-14 무한 궤도 구역 색 — 행성 · 대기 · 고리에 구역 색을 곱한다 (LegWorld 가 흰색으로 돌려놓은 뒤 · 무한 궤도엔 항해가 없다)</summary>
        void EndSectorTint()
        {
            if (!sim.ViewTinted) return;
            var s = sim.EndSectorNow; var tc = new Color((float)s.r, (float)s.g, (float)s.b, 1);
            earth.color *= tc; atmo.color *= tc; if (ringB.enabled) { ringB.color *= tc; ringF.color *= tc; }
        }

        // 👁 10-07 사장님 「출발에서 쓰레기들 크기가 너무 작다」 — 그리는 크기만 종류별로 키운다 (맞는 판정 r 은 그대로 · 작은 것일수록 더)
        SweepRun hitRun;                                                                 // 🗺 11-13 판이 바뀌면 맞은 기록(hitSeen)을 비운다 — 잔해 번호가 쌓여만 갔다
        static readonly float[] KindVis = { 1.45f, 1.3f, 1.15f, 1.2f, 1.25f, 1.25f, 1f };   // 조각 · 위성 · 로켓 · 금고 · 연료통 · 탱크 · 큰 잔해
        readonly SpriteRenderer[] olK = new SpriteRenderer[3], olW = new SpriteRenderer[3]; readonly int[] olN = { -1, -1, -1 };
        public static readonly Color[] GateCols = { new Color(1f, 0.8f, 0.38f), new Color(0.5f, 0.9f, 1f), new Color(1f, 0.56f, 0.69f) };   // 👾 관문 셋 — 금 · 청록 · 분홍 (위 바 번호와 같은 색)
        /// <summary>👾 11-10 관문 테두리 — Resources/gate_ol 의 검정(3px) · 흰(바깥 2px) 실루엣을 관문 뒤에 겹친다 (셰이더 없이 · 그림은 관문 그림에서 만들어 둠) · 관문 셋이면 하나씩 색</summary>
        void GateOutline(Junk d, Vector3 pos, Vector3 sc, Quaternion rot, float a)
        {
            int fr = GateArt(sim.S.orbit), k = sim.GateMulti ? Mathf.Clamp(d.grp, 0, 2) : 0;
            if (olK[k] == null) { olW[k] = Make(disc, pos, 0.1f, Color.white, 114); olK[k] = Make(disc, pos, 0.1f, Color.black, 115); }
            if (olN[k] != fr) { olN[k] = fr; olK[k].sprite = Resources.Load<Sprite>("gate_ol/gate_" + fr + "_olk"); olW[k].sprite = Resources.Load<Sprite>("gate_ol/gate_" + fr + "_olw"); }
            if (olK[k].sprite == null || olW[k].sprite == null) return;
            int lines = sim.GateMulti ? sim.GateLines1 : sim.GateLines; bool last = sim.GateReady && (double)d.hp / Mathf.Max(1, d.max) * lines <= 1;
            Color w = !sim.GateReady ? new Color(0.62f, 0.85f, 1f) : last && Mathf.Repeat(Time.time, 0.6f) < 0.3f ? Color.white : GateCols[k];   // 방어막 = 푸른 테 · 풀림 = 제 색 · 마지막 줄 = 0.6초 깜빡
            bool aimed = false; var R = sim.R; if (R != null && sim.GateReady && !sim.GateShielded) { double dx = d.x - R.ax, dy = d.y - R.ay, rr = SweepSim.Rad(d); aimed = dx * dx + dy * dy < rr * rr; }   // 🎯 11-10 조준점이 관문 위 — 주포가 제 위력(보조는 1/6)이라 「겨눠야 깨진다」를 알려 준다 (범위 피해로는 반응 안 함)
            if (aimed && !(last && w == Color.white)) { w = Color.Lerp(w, Color.white, 0.55f); sc *= 1.04f; }
            w.a = a; olW[k].color = w; olK[k].color = new Color(0, 0, 0, a);
            foreach (var r in new[] { olK[k], olW[k] }) { r.enabled = true; r.transform.position = pos; r.transform.localScale = sc; r.transform.rotation = rot; }
            olW[k].sortingOrder = 114; olK[k].sortingOrder = 115;
        }
        // 💥 11-10 관문 파괴 손맛 (GPT 레시피) — 0.08초 하얗게 → 0.12초 줄어듦 → 파편 확산 · 테두리 색 그대로 · 마지막 관문은 크게 흔들림 + 묵직한 소리 (멈칫은 안 씀 — 10-10 사장님 · 시뮬 안 건드림)
        class GateDie { public SpriteRenderer sr, ol; public float t, size; public Color col; public bool last, burst; }
        readonly List<GateDie> gateDies = new List<GateDie>();
        void GateDieFx(Vector3 at, int grp, bool last, float rot)
        {
            var px = GatePx(sim.S.orbit); if (px == null) return;
            float size = (float)SweepSim.Types[SweepSim.Big].r * 2.6f / PxPerUnit * KindVis[SweepSim.Big] * 1.3f * (float)(SweepSim.GateVis * SweepSim.GateSz);
            var col = sim.GateMulti ? GateCols[Mathf.Clamp(grp, 0, 2)] : GateCols[0];
            var sr = Make(px, at, 1f, Color.white, 118); sr.transform.localScale = Vector3.one * size / Mathf.Max(0.01f, px.bounds.size.x); sr.transform.rotation = Quaternion.Euler(0, 0, rot * Mathf.Rad2Deg);
            var ow = Resources.Load<Sprite>("gate_ol/gate_" + GateArt(sim.S.orbit) + "_olw"); SpriteRenderer ol = null;
            if (ow != null) { ol = Make(ow, at, 1f, col, 117); ol.transform.localScale = sr.transform.localScale; ol.transform.rotation = sr.transform.rotation; }
            gateDies.Add(new GateDie { sr = sr, ol = ol, size = size, col = col, last = last });
            shake = Mathf.Max(shake, last ? 0.35f : 0.18f);
            Add(glow, at, size * 1.6f, new Color(1f, 0.95f, 0.8f, 0.95f), 7, 0.12f).sr.sortingOrder = 121;
            if (last) { OrbitSfx.Play("blast", 1f); OrbitSfx.PlayPitch("break", 0.8f, 0.6f); } else { OrbitSfx.Play("blast", 0.7f); OrbitSfx.PlayPitch("break", 0.6f, 0.8f); }
        }
        void GateDieTick(float dt)
        {
            for (int i = gateDies.Count - 1; i >= 0; i--)
            {
                var g = gateDies[i]; g.t += dt;
                float k = g.t < 0.08f ? 1f : Mathf.Max(0.05f, 1f - (g.t - 0.08f) / 0.12f);   // 하얗게 그대로 → 줄어듦
                var sc = Vector3.one * g.size * k / Mathf.Max(0.01f, g.sr.sprite.bounds.size.x);
                g.sr.transform.localScale = sc; g.sr.color = g.t < 0.08f ? new Color(3f, 3f, 3f, 1f) : Color.Lerp(Color.white, g.col, 0.5f);
                if (g.ol != null) { g.ol.transform.localScale = sc; g.ol.color = new Color(g.col.r, g.col.g, g.col.b, k); }
                if (!g.burst && g.t >= 0.2f)
                {   // 파편 확산 0.25초
                    g.burst = true; var at = g.sr.transform.position;
                    Burst(at, g.col, g.last ? 36 : 22, g.last ? 9f : 7f); Burst(at, Color.white, g.last ? 14 : 8, 5f);
                    Add(thickRing ?? (thickRing = Ring(64, 0.8f)), at, g.size * (g.last ? 2.2f : 1.6f), new Color(g.col.r, g.col.g, g.col.b, 0.8f), 7, 0.25f);
                }
                if (g.t >= 0.22f) { if (g.sr != null) Destroy(g.sr.gameObject); if (g.ol != null) Destroy(g.ol.gameObject); gateDies.RemoveAt(i); }
            }
        }
        void DrawJunk()
        {
            var list = sim.R.junk;
            bool live = !sim.R.over;
            GateDieTick(Time.deltaTime);
            for (int q = 0; q < 3; q++) if (olK[q] != null) { olK[q].enabled = false; olW[q].enabled = false; }   // 👾 관문 테두리 — 관문이 그려질 때만 켠다
            int n = 0;
            bool lateOn = LateShip; if (lateOn) viewOf.Clear();
            // 🗺 11-13 잔해 1000개 — 화면 밖은 그리지 않는다 · 많아지면 값싼 조각 · 죽은 위성은 옅게 (사장님 「미니멀」 · 값진 것만 또렷)
            float vhh = cam.orthographicSize * PxPerUnit + 70, vhw = vhh * cam.aspect + 70;
            float vcx = 480 + cam.transform.position.x * PxPerUnit, vcy = 310 - cam.transform.position.y * PxPerUnit;
            float crowd = Mathf.Clamp01((list.Count - 250) / 750f), boV = (float)(sim.Bo * SweepSim.Tilt) + 30;
            if (sim.R != hitRun) { hitRun = sim.R; hitSeen.Clear(); }
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i];
                if (d.dead) continue;
                if (System.Math.Abs(d.x - vcx) > vhw || System.Math.Abs(d.y - vcy) > vhh) continue;
                while (views.Count <= n) { views.Add(Make(junkArt[0], Vector3.zero, 0.2f, Color.white, 10)); attViews.Add(Make(disc, Vector3.zero, 0.1f, Color.white, 12)); }
                var v = views[n]; var av = attViews[n]; n++;
                if (lateOn) viewOf[d.id] = n - 1;
                double dh = lateOn ? LateHit(d) : d.hit;   // 🎯 11-10 탄이 닿을 때 번쩍 (SweepGameLate.cs)
                v.enabled = true;
                var pos = PxToWorld(d.x, d.y);
                // 💥 11-05 사장님 「타격감 좀 잡아보자」 — 맞으면 포대 반대쪽으로 움찔 + 살짝 비틀림 (그림만 · Sim 그대로 · 움직임 줄이기면 끔)
                float hk = dh > 0 && !(hud != null && hud.reduceMotion) ? Mathf.Clamp01((float)(dh / 0.12)) : 0f;
                if (hk > 0) { var kd = pos - TW(640, 668); kd.z = 0; pos += kd.normalized * (0.09f * hk * hk); }
                v.transform.position = pos;
                Sprite s; Color c = Color.white;
                var px = d.sig == SweepSim.GateSig ? GatePx(sim.S.orbit) : d.sp >= 0 ? SpeciesPx(d.sp) : null; if (px == null) px = JunkPx(d.k, d.id);   // 🛰 관문은 전용 그림   // 종 그림 먼저                                                // 🛰 픽셀랩 쓰레기 그림이 있으면 그걸로
                if (d.convoy && d.k == SweepSim.Big) { if (vaultBigPx == null) vaultBigPx = Resources.Load<Sprite>("junk/junk_vault_big"); if (vaultBigPx != null) px = vaultBigPx; }   // 🚚 11-04 호송 계약 2단계 「큰 금고 컨테이너」 — 평범한 큰 잔해 그림이었다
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
                if (d.sig == SweepSim.GateSig && sim.GateBoost) c = Color.Lerp(c, sim.Trait == 5 ? new Color(1f, 0.45f, 0.3f) : new Color(0.55f, 0.85f, 1f), 0.35f + 0.2f * Mathf.Sin(t * 8));   // 🪐 11-09 대적점 안 · 돌풍 중 — 관문 피해 ×1.5 (붉게 / 바람빛으로 깜빡)
                if (d.sig == SweepSim.GateSig && (!sim.GateReady || sim.GateShielded)) c = Color.Lerp(c, new Color(0.35f, 0.8f, 0.95f), 0.45f);   // 👾 11-09 보호막 생성기가 살아 있음 — 청록으로 흐리게
                if (d.sig == SweepSim.GateSig && sim.GateBreach) c = Color.Lerp(c, new Color(1f, 0.85f, 0.45f), 0.35f + 0.2f * Mathf.Sin(t * 8));   // 👾 보호막 해제 — 피해 ×1.6 (깜빡)
                if (d.sig == SweepSim.GenSig) c = Color.Lerp(c, new Color(0.45f, 0.95f, 1f), 0.5f + 0.25f * Mathf.Sin(t * 5 + d.grp));   // 👾 생성기 — 청록 맥박
                if (dh > 0) c = Color.white;
                c.a = (float)d.fade * (crowd > 0 && (d.k == SweepSim.Chip || d.k == SweepSim.Sat) && d.att == Att.None && d.sig == 0 && dh <= 0 ? 1 - 0.3f * crowd : 1);
                v.color = c;
                float r = (float)SweepSim.Types[d.k].r * JunkVis;
                float size = r * 2.6f / PxPerUnit * KindVis[d.k] * (dh > 0 ? 1.25f : 1f) * (px != null ? 1.3f : d.k == SweepSim.Fuel ? 0.6f : 1f) * (d.sig == SweepSim.GateSig ? (float)(SweepSim.GateVis * SweepSim.GateSz) : (float)SweepSim.SigVis(d.sig));   // 🪐 월면 금고 · 탐사차 · 얼음 덩이는 크게, 혜성 머리는 작게 · 🛰 관문은 큰 잔해의 세 배 남짓   // 그림은 둘레가 비어 있어 1.3배
                if (d.convoy && (d.k == SweepSim.Vault || d.k == SweepSim.Fuel)) size *= 1.6f; if (d.convoy && d.k == SweepSim.Big) size *= 1.25f;   // 🚚 10-19 사장님 「끌고 가는 연료 · 금고를 크게」
                v.transform.localScale = new Vector3(size / Mathf.Max(0.01f, s.bounds.size.x), size / Mathf.Max(0.01f, s.bounds.size.x) * (px == null && d.k == SweepSim.Fuel ? 1.6f : 1f), 1);
                v.transform.rotation = Quaternion.Euler(0, 0, (float)d.rot * Mathf.Rad2Deg + (hk > 0 ? Mathf.Sin(hk * Mathf.PI) * 12f * ((d.id & 1) == 0 ? 1f : -1f) : 0f));
                int order = 10 + Mathf.Clamp((int)((d.y - SweepSim.EY + boV) / (2 * boV) * 99), 0, 99);   // 🗺 띠 위 → 아래 (전: 화면 600px 기준 · 넓은 맵에선 위아래가 한 층에 몰렸다)
                bool behind = d.y < SweepSim.EY && (d.x - SweepSim.EX) * (d.x - SweepSim.EX) + (d.y - SweepSim.EY) * (d.y - SweepSim.EY) < earthR * earthR;
                v.sortingOrder = (d.convoy && (d.k == SweepSim.Vault || d.k == SweepSim.Fuel) || d.bounty) ? 110 : d.convoy && d.k == SweepSim.Big ? 113 : behind ? 3 : order;      // 지구 뒤로 지나가는 것 · 🥞 11-04 호송 금고 · 연료통 · 현상금은 놓치면 손해 — 관문(10~109)과 지구에 가려지지 않게 맨 앞
                if (d.sig == SweepSim.GateSig) { v.sortingOrder = 116; GateOutline(d, pos, v.transform.localScale, v.transform.rotation, (float)d.fade); }   // 👾 11-10 사장님 「보스를 레이어 앞에 · 잘 보이는 테두리」 — 잔해 · 호송대보다 앞 + 검정 3px · 밝은 2px 테
                while (cvViews.Count < n) { if (thickRing == null) thickRing = Ring(64, 0.8f); cvViews.Add(Make(thickRing, Vector3.zero, 0.2f, Color.white, 11)); }
                var cvv = cvViews[n - 1]; bool cvOn = d.convoy && (d.k == SweepSim.Vault || d.k == SweepSim.Fuel) || d.bounty || d.gm > 0 || d.sig == SweepSim.GateSig && (!sim.GateReady || sim.GateShielded); cvv.enabled = cvOn;   // 👾 11-09 생성기 · 보호막 관문 — 청록 고리   // 🔫 회수 표식도 굵은 고리 · 🚚 10-19 호송대 잔해 — 굵은 고리로 눈에 띄게 · 🐞 11-08 사장님 버그 「금고 호송대를 부수면 원이 남음」 — 끄는 코드가 주석에 먹혀 있었다
                while (weakViews.Count < n) weakViews.Add(Make(disc, Vector3.zero, 0.1f, new Color(1f, 0.25f, 0.2f), 13));
                var wv = weakViews[n - 1]; bool wOn = sim.HasWeak(d), gOn = d.sig == SweepSim.GenSig; wv.enabled = wOn || gOn;   // 👾 11-10 생성기 표식 (GPT 「찾기 어렵다」) — 위에 청록 점   // 🎯 약점 탐지기 — 빨간 점
                {   // 💥 11-05 사장님 「타격감」 — 깎인 만큼 금이 늘어난다 (1/3 · 2/3 · 거의) · 한 방에 부서지는 건 없음
                    if (live && d.max > 1 && d.hp > 0 && dh > 0) { hitSeen.TryGetValue(d.id, out double hs); if (dh > hs + 0.02) OrbitSfx.PlayPitch("hit", 0.3f, 0.8f + 0.8f * dmg); hitSeen[d.id] = dh; }   // 💥 새로 맞음 — 깎일수록 높은 「틱」 (부서지기 직전에 차오른다) · 11-07 금 무늬는 뺐다 (11-13 그림 조각도 안 만든다 · 잔해 1000개)
                }
                if (wOn) { sim.WeakPt(d, out double wx, out double wy); wv.transform.position = PxToWorld(wx, wy); wv.transform.localScale = Vector3.one * (0.09f + 0.03f * Mathf.Sin(t * 10f)) / disc.bounds.size.x; wv.color = new Color(1f, 0.25f, 0.2f, (float)d.fade); wv.sortingOrder = v.sortingOrder + 3; }
                else if (gOn) { wv.transform.position = pos + new Vector3(0, size * 0.62f, 0); wv.transform.localScale = Vector3.one * (0.24f + 0.05f * Mathf.Sin(t * 6f + d.grp)) / disc.bounds.size.x; wv.color = new Color(0.45f, 0.95f, 1f, (float)d.fade); wv.sortingOrder = 112; }   // 👾 생성기 머리 위 — 맨 앞
                if (cvOn) { cvv.transform.position = pos; cvv.transform.localScale = Vector3.one * size * (d.k == SweepSim.Vault && !d.bounty ? 1.08f : 1.18f) / thickRing.bounds.size.x; var cc = d.bounty ? new Color(1f, 0.92f, 0.2f) : d.k == SweepSim.Vault ? new Color(1f, 0.8f, 0.28f) : new Color(0.42f, 1f, 0.5f); cc.a = (float)d.fade * (d.bounty ? 0.6f + 0.4f * Mathf.Sin(t * 12f) : d.k == SweepSim.Vault ? 0.42f + 0.16f * Mathf.Sin(t * 6f) : 0.6f + 0.3f * Mathf.Sin(t * 6f)); if (d.sig == SweepSim.GateSig) { cc = new Color(0.45f, 0.95f, 1f, (float)d.fade * (0.5f + 0.25f * Mathf.Sin(t * 5f))); if (d.sig == SweepSim.GateSig) cvv.transform.localScale = Vector3.one * size * 0.95f / thickRing.bounds.size.x; } cvv.color = cc; cvv.sortingOrder = v.sortingOrder - 1; }   // 10-19 다듬기 S8: 두 개가 붙으면 「OO」로 겹쳐 금고를 가렸다 → 얇고 작게
                // 부착물 — 가장자리에 붙어 함께 돈다 (§3-2)
                if (d.att == Att.None || d.att == Att.Cable) { av.enabled = false; continue; }
                av.enabled = true;
                Color ac = AttColor(d.att); ac.a = (float)d.fade;
                if (d.att == Att.Ice || d.att == Att.Armor)
                {   // 원 대신 쓰레기 색 — 얼음 = 하늘빛 · 장갑 = 쇳빛 (09-24)
                    av.enabled = false;
                    var vc = v.color; if (dh <= 0) v.color = Color.Lerp(vc, d.att == Att.Ice ? new Color(0.62f, 0.88f, 1f, vc.a) : new Color(0.55f, 0.6f, 0.7f, vc.a), 0.55f);   // 11-01 맞는 순간은 흰색 그대로 — 색을 섞으면 번쩍임이 묻혔다
                    continue;
                }
                else
                {
                    var ap = AttPx(d.att);                                                   // 🧷 픽셀랩 부착물 그림
                    av.sprite = ap != null ? ap : d.att == Att.Tag || d.att == Att.Det ? square : disc;
                    if (ap != null) ac = new Color(1f, 1f, 1f, (float)d.fade);
                    if ((d.att == Att.Det || d.att == Att.Beacon) && Mathf.Sin(t * 8 + d.id) < 0) ac = Color.Lerp(ac, new Color(0.35f, 0.35f, 0.4f, ac.a), 0.6f);
                    float ang = (float)d.rot + 0.9f;
                    av.transform.position = pos + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0) * size * 0.62f;
                    float asz = Mathf.Max(0.09f, size * (ap != null ? 0.62f : d.att == Att.Tag ? 0.55f : 0.42f));
                    if (d.att == Att.Pouch && ap != null)
                    {   // 💰 10-07 사장님 「현금 캡슐이 눈에 안 띈다」 — 크게 · 두근 · 가끔 금빛 반짝이 (10-07 금고 상자 + 검 · 금 두 겹 테로 바꿈)
                        bool calm = hud != null && hud.reduceMotion;
                        asz = Mathf.Max(0.12f, size * 0.85f) * (calm ? 1f : 1f + 0.09f * Mathf.Sin(t * 5f + d.id));
                        if (!calm && d.fade > 0.9 && fx.Count < 700 && Random.value < Time.deltaTime * 2.4f)
                        {
                            var sp = Add(glow, av.transform.position + (Vector3)(Random.insideUnitCircle * asz * 0.45f), asz * 0.55f, new Color(1f, 0.86f, 0.36f, 0.85f), 0, 0.55f);
                            sp.v = new Vector3(0, asz * 0.6f, 0);
                        }
                    }
                    av.transform.localScale = Vector3.one * asz / Mathf.Max(0.01f, av.sprite.bounds.size.x);
                }
                av.transform.rotation = v.transform.rotation;
                av.color = ac;
                av.sortingOrder = v.sortingOrder + 1;
            }
            for (int i = n; i < views.Count; i++) { views[i].enabled = false; attViews[i].enabled = false; if (i < cvViews.Count) cvViews[i].enabled = false; if (i < weakViews.Count) weakViews[i].enabled = false; if (i < crackViews.Count) crackViews[i].enabled = false; }

            // 케이블 — 이어진 둘 사이 가는 선
            int cn = 0;
            foreach (var d in list)
                {
                    if (d.dead || d.att != Att.Cable && d.link1 == null) continue;
                    {
                        var l = d.link1;   // 🗺 11-13 잔해마다 배열을 새로 만들던 것 뺌
                        if (l == null || l.dead) continue;
                        while (cableViews.Count <= cn) cableViews.Add(Make(pixel, Vector3.zero, 0.05f, new Color(0.56f, 0.63f, 0.72f, 0.7f), 9));
                        var cv = cableViews[cn++]; cv.enabled = true;
                        Vector3 a = PxToWorld(d.x, d.y), b = PxToWorld(l.x, l.y), dir = b - a;
                        cv.transform.position = (a + b) / 2;
                        cv.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                        cv.transform.localScale = new Vector3(dir.magnitude / pixel.bounds.size.x, 0.03f / pixel.bounds.size.y, 1);
                    }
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
                        pv.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 3f + pn) * 12f);   // 살짝 흔들 — 방향대로 돌리면 눕거나 뒤집혔다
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
                var dp = PxToWorld(dr.x, dr.y);
                droneViews[i].transform.position = dp;
                droneViews[i].transform.rotation = Quaternion.Euler(0, 0, -(float)dr.a * Mathf.Rad2Deg);
                // 🤖 10-07 드론 = 내 편 표시 (시안 7nbFLkCVFB72bKaemf1hSv) — 숨 쉬는 엔진 불빛 · 하늘색 빛 꼬리 (움직임 줄이기면 꼬리 없음)
                while (droneGlows.Count <= i) droneGlows.Add(Make(glow, Vector3.zero, 0.55f, new Color(0.44f, 0.83f, 0.91f, 0.35f), 59));
                var dg = droneGlows[i]; dg.enabled = true; dg.transform.position = dp;
                dg.color = new Color(0.44f, 0.83f, 0.91f, 0.28f + 0.12f * Mathf.Sin(Time.time * 6 + i));
                bool calm = hud != null && hud.reduceMotion;
                if (!calm && fx.Count < 1500) Add(glow, dp, 0.2f, new Color(0.44f, 0.83f, 0.91f, 0.5f), 0, 0.3f);
            }
            for (int i = drs.Count; i < droneGlows.Count; i++) droneGlows[i].enabled = false;
            LegJunk();                                                                      // 🚀 11-13 항해 중 · 도착 직후 잔해 흐림 · 밀림
        }

        /// <summary>🛡 11-01 방어막 관문만 겨누고 있나 — 그 안에 잔해가 있으면 평소 조준점 (읽기만 한다)</summary>
        public bool AimOnShield;
        bool CalcAimOnShield()
        {
            var g = sim.GateNear(aimPx.x, aimPx.y); if (g == null || sim.GateReady) return false;
            double gx = g.x - aimPx.x, gy = g.y - aimPx.y, gr = SweepSim.Rad(g);
            if (gx * gx + gy * gy > gr * gr) return false;
            double reach = System.Math.Max(sim.ClawR, SweepSim.PickR);
            foreach (var d in sim.R.junk)
            {
                if (d.dead || d == g) continue;
                double dx = d.x - aimPx.x, dy = d.y - aimPx.y, rr = reach + SweepSim.Rad(d), dd = dx * dx + dy * dy;
                if (dd <= rr * rr && (sim.ClawR > 0 || dd < gx * gx + gy * gy)) return false;   // 범위가 없으면 가장 가까운 하나만 맞는다 (Strike)
            }
            return true;
        }

        void DrawTools()
        {
            var R = sim.R;
            bool show = aimOn && !R.over;
            bool holding = R.holding && !R.over;
            claw.enabled = show; clawRing.enabled = show && sim.Weapon == 0;       // 원 = 집게 빔의 범위 (다른 무기엔 없다)
            shipView.enabled = shipFlame.enabled = false;                 // 작은 배 없앰 — 조종실 포구에서 쏜다 (09-24)
            for (int i = 0; i < mineViews.Count || i < R.mines.Count; i++)
            {
                if (i >= mineViews.Count) mineViews.Add(Make(OrbitFxArt.Mine[0], Vector3.zero, 0.34f, Color.white, 64));
                var mv = mineViews[i]; bool on = !R.over && i < R.mines.Count; mv.enabled = on; if (!on) continue;
                var m = R.mines[i]; var mp = PxToWorld(m.x, m.y);
                if (!mineFrom.ContainsKey(m)) { if (mineFrom.Count > 64) mineFrom.Clear(); mineFrom[m] = sim.WeaponOwned(4) ? MuzzleOf(4) : mp; }
                float age = (float)(0.4 - m.t);                                            // 💣 깔린 뒤 0.3초 동안 포구에서 포물선으로 날아간다 (켜지기 0.4초 전)
                if (m.t > 0 && age < 0.3f) { float u = age / 0.3f; var fr = mineFrom[m]; mp = Vector3.Lerp(fr, mp, u) + new Vector3(0, Mathf.Sin(u * Mathf.PI) * 1.1f, 0); }
                mv.transform.position = mp;
                var mf = OrbitFxArt.Mine; mv.sprite = mf[m.t > 0 || Mathf.Sin(Time.time * 10 + i) < 0 ? 1 : 0];   // 💣 켜지면 빨간 불이 깜빡
                mv.color = Color.white; mv.transform.localScale = Vector3.one * 0.34f / FullW(mv.sprite);
            }
            TraitView(R);                                                           // 🪐 행성 특성 — 대적점 · 돌풍 · 혜성 꼬리
            DrawTurret(!R.over);
            clawWind.enabled = show && R.fuel > 0;
            HoleTallyTick(); ConvoyTick(); MineFenceTick(R);   // 🎬 11-18 G (SweepGameFxFin.cs)
            bool quiet = holding && HoleQuiet(R); if (quiet) OrbitSfx.QuietUntil = Time.unscaledTime + 0.05f;   // 터지기 직전 짧은 고요
            holeCore.enabled = holeGlow.enabled = holding; holeRing.enabled = holding;         // 🎬 11-18 G 범위 고리 = 실제 끌어당김 반경(PullR) · 옅게
            LoadAnims();
            if (animHole != null)
            {   // 🕳 픽셀랩 블랙홀 — 열려 있는 동안 돈다
                if (holeAnim == null) holeAnim = Make(animHole[0], Vector3.zero, 1f, Color.white, 66);
                holeAnim.enabled = holding;
                if (holding)
                {
                    holeAnim.sprite = animHole[(int)(Time.time * 10) % animHole.Length];
                    holeAnim.transform.position = holeCore.transform.position;
                    holeAnim.transform.localScale = Vector3.one * holeCore.transform.lossyScale.x * disc.bounds.size.x * 2.6f / FullW(animHole[0]); holeAnim.color = new Color(1, 1, 1, 0.8f);   // 3.4 → 2.5 (정돈 3)
                }
            }
            Cursor.visible = true;                                         // 마우스는 늘 보인다 — 판 중 · AUTO 여도 (사장님 09-24)
            if (holding)
            {
                var hp = PxToWorld(R.hx, R.hy);
                int n = R.packed.Count; float k = (float)n / Mathf.Max(1, sim.Cap);
                float core = (9 + n * 0.5f) / PxPerUnit * 2;
                var shakeOff = k > 0.8f ? (Vector3)(Random.insideUnitCircle * 0.04f) : Vector3.zero;
                holeCore.transform.position = hp + shakeOff; holeCore.transform.localScale = Vector3.one * core / disc.bounds.size.x;
                holeGlow.transform.position = hp + shakeOff; holeGlow.transform.localScale = Vector3.one * core * 3.2f / glow.bounds.size.x;
                holeGlow.color = k > 0.8f ? new Color(0.9f, 0.3f, 0.25f, 0.9f) : new Color(0.42f, 0.31f, 0.78f, 0.9f);
                if (k > 0.8f && !quiet) OrbitSfx.Play("danger", 0.6f, 0.45f, 0.05f);        // 붕괴 직전 — 떼라는 신호
                if (quiet) { holeGlow.color = new Color(holeGlow.color.r, holeGlow.color.g, holeGlow.color.b, 0.3f); if (holeAnim != null) holeAnim.color = new Color(0.75f, 0.75f, 0.85f, 0.55f); }   // 고요 — 빛을 죽였다가 터진다
                if (holeRing.sprite != ThinRing) holeRing.sprite = ThinRing; holeRing.transform.position = hp; holeRing.transform.localScale = Vector3.one * (float)sim.PullR * (quiet ? 0.9f : 1f) * 2 / PxPerUnit / ThinRing.bounds.size.x;   // 반경 그대로 (흔들림 없음) · 고요엔 살짝 조여 든다
                holeRing.color = quiet ? new Color(0.85f, 0.78f, 1f, 0.45f) : new Color(0.71f, 0.61f, 1f, 0.16f + 0.04f * Mathf.Sin(Time.time * 5f));   // 🌀 화면 전체를 빨아들인다 — 원은 크게 (09-26 사장님 「커져도 돼」)
                // 소용돌이 — 모인 것들이 가운데서 돈다
                if (Random.value < 0.5f && n > 0) { float a = Random.value * 6.28f, rr = core * 0.8f; var p = Add(pixel, hp + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * rr, 0.06f, Grey, 0, 0.3f); p.v = new Vector3(-Mathf.Sin(a), Mathf.Cos(a)) * 2f; }
            }
            AimOnShield = show && CalcAimOnShield();
            if (!show) return;
            var at = PxToWorld(aimPx.x, aimPx.y);
            bool area = sim.ClawR > 0;
            float r = (float)(area ? sim.ClawR : SweepSim.PickR) * 2 / PxPerUnit;
            bool fuel = R.fuel > 0;
            float wind = 1f - Mathf.Clamp01((float)(R.next / sim.Gap));
            clawWind.enabled = fuel;
            claw.transform.position = at;
            claw.transform.rotation = Quaternion.Euler(0, 0, t * 40f);        // 조준점이 천천히 돈다
            claw.transform.localScale = Vector3.one * (0.12f + 0.05f * wind) / Mathf.Max(0.01f, droneArt.bounds.size.x);
            clawRing.enabled = false; clawWind.enabled = false;                       // ⭕ 조준 원 → 🎯 도트 조준경 (09-24 사장님 「조준한다는 느낌 · 범위 표시도 어울리게」)
            if (retSpr == null) retSpr = Resources.Load<Sprite>("ship/reticle");
            if (reticleView == null && retSpr != null) reticleView = Make(retSpr, at, 1f, Color.white, 200);
            if (reticleView != null)
            {
                reticleView.enabled = claw.enabled;
                if (wind < lastWind - 0.3f) retKick = 1f;                                  // 방금 쐈다 — 꺾쇠가 튕겨 나간다
                lastWind = wind; retKick = Mathf.MoveTowards(retKick, 0, Time.deltaTime * 6f);
                float sc = r * 0.9f * (1f - 0.16f * wind + 0.14f * retKick);                   // 1.2 → 0.9 (09-26 정돈 4: 꺾쇠가 잔해 여러 개를 덮었다)                   // 장전될수록 조여들고 · 쏘면 벌어진다
                reticleView.transform.position = at; reticleView.transform.rotation = Quaternion.identity;
                reticleView.transform.localScale = Vector3.one * sc / retSpr.bounds.size.x;
                float heat = (float)sim.SpinFrac;                                          // 🔥 예열 포신 — 달아오를수록 붉게 · 최고 속도면 깜빡 (10-19 T2: 그림이 원래 주황이라 주황 물들이기는 티가 안 났다)
                float br = (float)sim.BreathFrac;                                          // 😮‍💨 숨 고르기 — 차오를수록 하늘색
                reticleView.color = fuel && br > 0 ? Color.Lerp(new Color(1f, 1f, 1f, 0.85f), new Color(0.45f, 0.95f, 1f, 1f), br) : fuel ? Color.Lerp(new Color(1f, 1f, 1f, 0.45f + 0.4f * wind), new Color(1f, 0.32f, 0.26f, heat >= 0.99f ? 0.75f + 0.25f * Mathf.Sin(t * 18f) : 0.95f), heat) : new Color(0.45f, 0.48f, 0.55f, 0.6f);
                if (AimOnShield) reticleView.enabled = false;                              // 🛡 11-01 방어막 관문 — 그림이 원래 주황이라 색을 곱하면 푸르게 안 된다 · 꺾쇠는 hud.ShieldAimTag 가
                claw.enabled = false;                                                      // 가운데 도는 표시는 조준경 가운데 점이 대신한다
            }
            float ang = wind * Mathf.PI * 2 + Mathf.PI / 2;
            clawWind.transform.position = at + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0) * r / 2;
        }

    }
}
