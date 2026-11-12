using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🚀 11-13 항해 연출 — 관문을 깨고 다음 행성으로 가는 0.6초 (그림만 · sim 그대로)
    //    별 줄기가 가운데서 쏟아지고 · 지금 행성은 왼쪽 아래로 밀려 작아지고 · 다음 행성이 가운데서 커진다 · 카메라 살짝 당김
    //    도착하면 짧은 번쩍임 + 충격 고리 + 궤도선 물결 · 이름 띠는 SweepHudVoyage
    //    움직임 줄이기 — 별 줄기 · 밀림 · 당김 없이 제자리에서 엇갈려 흐려진다
    public partial class SweepGame
    {
        bool legOn; float legK, warpZoom, legArrT; int legTo = -1;
        const float LegArrLen = 0.45f;                                                     // 도착 뒤 띠 · 잔해가 들어오는 시간
        public bool LegOn => legOn;
        public float LegK => legOn ? legK : 0f;                                            // 0 → 1 (HUD 항로 띠 · 가림막이 읽는다)
        SpriteRenderer legPlanet, legGlow;
        const int StreakN = 44;
        readonly SpriteRenderer[] streaks = new SpriteRenderer[StreakN]; readonly float[] stA = new float[StreakN], stR = new float[StreakN], stV = new float[StreakN];
        bool Calm => hud != null && hud.reduceMotion;

        /// <summary>매 프레임 DrawWorld 앞 — 항해 중인지 읽고 k 를 정한다</summary>
        void LegTick(float dt)
        {
            var R = sim.R; bool on = R != null && !R.over && R.legNext >= 0;
            if (on && !legOn) LegBegin(R.legNext);
            legOn = on;
            legK = on ? 1f - Mathf.Clamp01((float)(R.legT / SweepSim.LegTravel)) : 0f;
            if (on) legTo = R.legNext;
            legArrT = Mathf.Max(0, legArrT - dt);
            warpZoom = on && !Calm ? 0.05f * legK * legK : Mathf.MoveTowards(warpZoom, 0, dt * 0.25f);   // 도착 뒤 0.2초에 제자리
            Streaks(on && !Calm, dt);
            if (!on && legPlanet != null) { legPlanet.enabled = false; legGlow.enabled = false; }
        }

        void LegBegin(int next)
        {
            legTo = next;
            float half = OrthoBase * NarrowK;
            for (int i = 0; i < StreakN; i++) { stA[i] = Random.value * 6.283f; stR[i] = Random.Range(0.05f, 1f) * half * 1.6f; stV[i] = Random.Range(0.6f, 1.4f); }
            OrbitSfx.Play("whoosh", 0.8f, 0.2f);
        }

        /// <summary>✦ 별 줄기 — 다음 행성 자리(가운데)에서 바깥으로 · 갈수록 빠르고 길게 · 가운데 가까이는 옅게 (행성을 가리지 않게)</summary>
        void Streaks(bool on, float dt)
        {
            if (!on) { if (streaks[0] != null) foreach (var s in streaks) s.enabled = false; return; }
            float half = OrthoBase * NarrowK, far = half * 2.4f;
            float fade = Mathf.Clamp01(legK / 0.15f) * Mathf.Clamp01((1 - legK) / 0.12f);
            for (int i = 0; i < StreakN; i++)
            {
                if (streaks[i] == null) streaks[i] = Make(pixel, Vector3.zero, 0.05f, Color.white, 3);
                stR[i] += stV[i] * (0.4f + 3.2f * legK) * dt * half;
                if (stR[i] > far) { stR[i] = Random.Range(0.1f, 0.4f) * half; stA[i] = Random.value * 6.283f; }
                float a = stA[i], len = (0.08f + 0.9f * legK) * stR[i] * 0.35f;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                var sr = streaks[i]; sr.enabled = true;
                sr.transform.position = dir * (stR[i] + len * 0.5f);
                sr.transform.rotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
                sr.transform.localScale = new Vector3(Mathf.Max(0.02f, len) / pixel.bounds.size.x, (0.03f + 0.012f * (i % 3)) / pixel.bounds.size.y, 1);
                float edge = Mathf.Clamp01(stR[i] / (half * 0.5f));
                sr.color = new Color(0.78f, 0.9f, 1f, (0.25f + 0.5f * legK) * fade * edge);
            }
        }

        /// <summary>DrawWorld 끝 — 항해 중이면 지금 행성을 밀어내고 다음 행성을 키운다 · 도착 직후엔 궤도 띠가 서서히 들어온다</summary>
        void LegWorld(int pi)
        {
            float k = legK; bool calm = Calm;
            Vector3 off = Vector3.zero; float sc = 1f, a = 1f;
            if (legOn)
            {
                if (calm) a = 1 - Mathf.Clamp01(k / 0.5f);
                else { float e = k * k; sc = Mathf.Lerp(1f, 0.35f, e); off = new Vector3(-1.2f, -0.9f, 0) * (e * OrthoBase * 0.9f); a = 1 - Mathf.Clamp01((k - 0.45f) / 0.45f); }
            }
            earth.transform.position = off; earth.transform.localScale *= sc; earth.color = new Color(1, 1, 1, a);
            atmo.transform.position = off; atmo.transform.localScale *= sc; var ac = atmo.color; ac.a *= a; atmo.color = ac;
            rim.transform.position = off;
            float bandA = legOn ? 1 - Mathf.Clamp01(k / 0.4f) : 1 - legArrT / LegArrLen;
            foreach (var rr in new[] { ringB, ringF }) { if (!rr.enabled) continue; rr.transform.position = off; rr.transform.localScale *= sc; rr.color = new Color(1, 1, 1, legOn ? a : bandA); }
            if (bandA < 1f)
            {
                var c = band.color; c.a *= bandA; band.color = c;
                c = bandGlow.color; c.a *= bandA; bandGlow.color = c;
                foreach (var tk in tracks) { c = tk.color; c.a *= bandA; tk.color = c; }
                foreach (var dv in trackDots) { c = dv.color; c.a *= bandA; dv.color = c; }
                if (legOn && k > 0.3f) { moon.enabled = false; sun.enabled = sunCore.enabled = false; }
            }
            if (!legOn || legTo < 0) return;
            // 다음 행성 — 가운데서 커진다
            int ni = Mathf.Clamp(legTo, 0, PlanetR.Length - 1);
            if (legPlanet == null) { legGlow = Make(glow, Vector3.zero, 1f, Color.white, 3); legPlanet = Make(PlanetArt.Get(ni), Vector3.zero, 1f, Color.white, 4); }
            var nf = PlanetFrames(ni); legPlanet.sprite = nf != null ? nf[(int)(Time.time * 3f) % nf.Length] : PlanetArt.Get(ni);
            float u = Mathf.Clamp01((k - 0.2f) / 0.8f), grow = calm ? 1f : Mathf.Lerp(0.04f, 1f, 1 - (1 - u) * (1 - u));
            float na = calm ? Mathf.Clamp01((k - 0.5f) / 0.5f) : Mathf.Clamp01((k - 0.15f) / 0.3f);
            float dn = PlanetR[ni] * 2 / PxPerUnit * grow;
            legPlanet.enabled = legGlow.enabled = true;
            legPlanet.transform.position = Vector3.zero; legPlanet.transform.localScale = Vector3.one * dn / Mathf.Max(0.01f, legPlanet.sprite.bounds.size.x);
            legPlanet.transform.rotation = Quaternion.Euler(0, 0, ni == 3 || ni == 4 ? 0 : -8f);
            legPlanet.color = new Color(1, 1, 1, na);
            var gc = AtmoCol[ni]; legGlow.transform.localScale = Vector3.one * dn * 1.45f / glow.bounds.size.x; legGlow.color = new Color(gc.r, gc.g, gc.b, gc.a * na);
        }

        /// <summary>DrawJunk 끝 — 항해 중엔 잔해가 흐려지며 바깥으로 밀려나고 · 도착 직후엔 바깥에서 제자리로 모여든다 (그림 자리만 · 판정은 sim 그대로)</summary>
        void LegJunk()
        {
            bool arr = !legOn && legArrT > 0; if (!legOn && !arr) return;
            float a, push;
            if (legOn) { a = 1 - Mathf.Clamp01(legK / 0.35f); push = Calm ? 1f : 1f + 0.5f * legK * legK; }
            else { float q = legArrT / LegArrLen; a = 1 - q; push = Calm ? 1f : 1f + 0.25f * q * q; }
            void F(SpriteRenderer r) { if (r == null || !r.enabled) return; var c = r.color; c.a *= a; r.color = c; if (push != 1f) r.transform.position *= push; }
            foreach (var r in views) F(r); foreach (var r in attViews) F(r); foreach (var r in cvViews) F(r); foreach (var r in weakViews) F(r); foreach (var r in crackViews) F(r); foreach (var r in cableViews) F(r);
            for (int q = 0; q < 3; q++) { F(olK[q]); F(olW[q]); }
        }

        /// <summary>🚀 도착 (SwEv.Leg) — 행성 크기는 바로 맞춘다(커지던 다음 행성과 이어지게) · 번쩍 · 고리 · 궤도선 물결 · 이름 띠</summary>
        void LegArrive(int next)
        {
            next = Mathf.Clamp(next, 0, PlanetR.Length - 1);
            earthR = PlanetR[next]; legArrT = LegArrLen; legTo = -1;
            bool calm = Calm; float d = earthR * 2 / PxPerUnit; var ac = AtmoCol[next];
            var tint = Color.Lerp(new Color(ac.r, ac.g, ac.b), Color.white, 0.55f);
            Add(glow, Vector3.zero, d * 2.4f, new Color(tint.r, tint.g, tint.b, 0.7f), 7, 0.45f);
            if (!calm) Add(ring, Vector3.zero, 0.1f, new Color(tint.r, tint.g, tint.b, 0.75f), 5, 0.55f, d * 3.2f);
            trackWave = 1; bandLit = Mathf.Max(bandLit, 0.5f);
            flash = Mathf.Max(flash, calm ? 0.12f : 0.4f);
            if (!calm) shake = Mathf.Max(shake, 0.08f);
            OrbitSfx.PlayPitch("supply", 0.45f, 0.85f);
            if (hud != null) hud.ArriveBanner(next);
        }
    }
}
