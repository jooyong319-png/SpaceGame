using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🔫 11-05 새 보조 무기 그림 · 소리 — 궤도 포격 · 전자 채찍 · 홀로 포대
    public partial class SweepGame
    {
        static Sprite holoSpr;
        static readonly Color OrbCol = new Color(1f, 0.82f, 0.4f), WhipCol = new Color(0.62f, 0.85f, 1f), HoloCol = new Color(0.55f, 1f, 0.55f);

        // 11-06 사장님 「떨어지는 것 · 채찍 이펙트 개선」 — 매 프레임 움직이는 포탄 · 휘어 나가는 채찍
        class SkyShot { public Vector3 at, top; public float R, delay, t; public bool hit; }
        class Lash { public double cx, cy; public float rad, a0, span, t, passT; public int passes, cracked; }
        readonly System.Collections.Generic.List<SkyShot> skyShots = new System.Collections.Generic.List<SkyShot>();
        readonly System.Collections.Generic.List<Lash> lashes = new System.Collections.Generic.List<Lash>();
        const float SkyAfter = 0.34f, LashTail = 0.55f;
        // 🖼 11-06 사장님 「픽셀랩 그림으로」 — 포탄 · 착탄 폭발 · 과녁 · 전기 타격
        static Sprite[] orbShell, orbBlast, orbLock, whipZap;
        static int[] Seq(int n) { var a = new int[n]; for (int i = 0; i < n; i++) a[i] = i; return a; }
        void EnsureWeaponArt() { if (orbShell != null) return; orbShell = LoadAnim("orbshell", Seq(12)); orbBlast = LoadAnim("orbblast", Seq(12)); orbLock = LoadAnim("orblock", Seq(16)); whipZap = LoadAnim("whipzap", Seq(9)); }
        class SeqFx { public Sprite[] f; public Vector3 at; public float t, dur, size, rot; public Color c = Color.white; public int order = 100; }
        readonly System.Collections.Generic.List<SeqFx> seqFx = new System.Collections.Generic.List<SeqFx>();
        void PlaySeq(Sprite[] f, Vector3 at, float size, float dur, float rot = 0, int order = 100) { if (seqFx.Count > 24) seqFx.RemoveAt(0); seqFx.Add(new SeqFx { f = f, at = at, size = size, dur = dur, rot = rot, order = order }); }
        void DrawSeqFx(float dt)
        {
            float life = Mathf.Max(0.02f, dt * 1.6f);
            for (int i = seqFx.Count - 1; i >= 0; i--)
            {
                var q = seqFx[i]; q.t += dt; if (q.t >= q.dur) { seqFx.RemoveAt(i); continue; }
                var sp = q.f[Mathf.Clamp((int)(q.t / q.dur * q.f.Length), 0, q.f.Length - 1)]; if (sp == null) continue;
                var v = Add(sp, q.at, q.size, q.c, 12, life); v.sr.sortingOrder = q.order; v.sr.transform.rotation = Quaternion.Euler(0, 0, q.rot);
            }
        }

        public void TestWeaponFx() { var at = PxToWorld(480, 250); float H = OrthoBase * 1.25f; skyShots.Add(new SkyShot { at = at, top = at + new Vector3(H * 0.35f, H, 0), R = 1.3f, delay = 0.6f }); lashes.Add(new Lash { cx = 300, cy = 260, rad = 110, a0 = -1.2f, span = Mathf.PI, passes = 1, passT = 0.3f }); }   // 에디터 캡처용
        P FxLine(Vector3 a, Vector3 b, float w, Color c, float life, int order = 100)
        {
            var q = Add(pixel, a, 0.05f, c, life > 0.06f ? 8 : 13, life); q.a = a; q.b = b; q.size = w; q.sr.sortingOrder = order; return q;
        }
        P FxGlow(Vector3 at, float size, Color c, float life, int order = 100) { var q = Add(glow, at, size, c, life > 0.06f ? 7 : 12, life); q.sr.sortingOrder = order; return q; }
        void FxTiltRing(Vector3 at, float diam, Color c, float life)
        {   // 궤도판 기울기대로 납작한 원
            var q = Add(ring, at, diam, c, life > 0.06f ? 7 : 12, life); var ls = q.sr.transform.localScale; ls.y *= (float)SweepSim.Tilt; q.sr.transform.localScale = ls;
        }

        /// <summary>☄ 궤도 포격 — 과녁이 조여드는 동안 포탄이 비스듬히 내리꽂힌다 (폭발 판정은 Sim 이 같은 때 낸다)</summary>
        void OrbFx(SwEvent e, Vector3 at)
        {
            float H = OrthoBase * 1.25f;   // 화면 위 끝에서 — 떨어지는 게 다 보이게
            skyShots.Add(new SkyShot { at = at, top = at + new Vector3(H * 0.35f, H, 0), R = (float)e.v / PxPerUnit, delay = Mathf.Max(0.05f, (float)e.x2) });
            OrbitSfx.PlayPitch("launch", 0.3f, 2.2f);                                             // 내려오는 소리
        }

        float SkyDim => 1f / (1f + 0.25f * Mathf.Max(0, skyShots.Count - 2));   // 동시에 떨어지는 게 많을수록 옅게
        void DrawSkyShots(float dt)
        {
            if (sim.R == null || sim.R.over) { skyShots.Clear(); return; }
            float life = Mathf.Max(0.02f, dt * 1.6f);
            for (int i = skyShots.Count - 1; i >= 0; i--)
            {
                var o = skyShots[i]; o.t += dt;
                if (o.t < o.delay) DrawShotFalling(o, life);
                else
                {
                    if (!o.hit) { o.hit = true; ShotImpact(o); }
                    float a = (o.t - o.delay) / SkyAfter;
                    if (a >= 1) { skyShots.RemoveAt(i); continue; }
                    FxGlow(o.at, o.R * 1.5f, new Color(1f, 0.42f, 0.15f, 0.16f * (1 - a) * SkyDim), life, 38);   // 11-07 사장님 「이펙트가 과해서 아무것도 안 보여」 — 줄임                            // 달아오른 자리
                }
            }
        }

        void DrawShotFalling(SkyShot o, float life)
        {
            float k = o.t / o.delay, fall = Mathf.Pow(k, 1.7f), rr = o.R * Mathf.Lerp(1.45f, 1f, k * k);
            EnsureWeaponArt();
            // 과녁 — 조여들며 밝아진다 (그림이 이미 궤도판처럼 납작하다)
            var lk = orbLock[(int)(o.t * 16f) % orbLock.Length];
            if (lk != null) { var lv = Add(lk, o.at, rr * 2.3f, new Color(1, 1, 1, (0.25f + 0.35f * k) * SkyDim), 12, life); lv.sr.sortingOrder = 44; }
            FxGlow(o.at, o.R * 1.2f, new Color(1f, 0.42f, 0.18f, (0.03f + 0.1f * k * k) * SkyDim), life, 38);
            // 포탄 — 불꼬리가 달린 그림 · 앞머리가 정확히 떨어지는 자리로 간다
            var pos = Vector3.Lerp(o.top, o.at, fall); var dir = (o.at - o.top).normalized;
            float len = 0.5f + 5f * fall, w = 1f + 0.5f * fall, shellW = 3.1f * w;
            var sf = orbShell[(int)(o.t * 18f) % orbShell.Length];
            if (sf != null) { var sv = Add(sf, pos - dir * shellW * (63f - 37f) / 74f, shellW, Color.white, 12, life); sv.sr.sortingOrder = 100; sv.sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg); }
            if (fall > 0.2f) FxLine(pos - dir * shellW * 0.6f - dir * len, pos - dir * shellW * 0.6f, 0.1f * w, new Color(1f, 0.55f, 0.2f, 0.28f), life, 99);   // 빨라지면 꼬리 끝에 빛줄기
            if (fx.Count < 500 && Random.value < SkyDim * 0.6f)
            {   // 불똥이 뒤에 남는다
                var em = Add(pixel, pos - dir * Random.Range(0f, len * 0.5f) + (Vector3)(Random.insideUnitCircle * 0.1f), Random.Range(0.05f, 0.09f), new Color(1f, Random.Range(0.45f, 0.8f), 0.2f), 0, Random.Range(0.2f, 0.4f));
                em.v = -dir * Random.Range(0.4f, 1.4f) + (Vector3)(Random.insideUnitCircle * 0.5f); em.sr.sortingOrder = 99;
            }
        }

        void ShotImpact(SkyShot o)
        {
            EnsureWeaponArt();
            FxGlow(o.at, o.R * 2.0f, new Color(1f, 0.95f, 0.8f, 0.4f * SkyDim), 0.1f, 120);                                        // 번쩍
            if (SkyDim > 0.45f || Random.value < 0.5f) PlaySeq(orbBlast, o.at, Mathf.Max(1.8f, o.R * 1.9f), 0.5f);   // 여러 발이 겹치면 폭발 그림은 반만                                                     // 폭발 그림 — 반지름에 맞춘다
            shake = Mathf.Max(shake, 0.05f * SkyDim);
            OrbitSfx.PlayPitch("collide", 0.4f, 0.75f);
        }

        /// <summary>⚡ 전자 채찍 — 포대에서 휘어 나간 줄이 앞머리를 따라 호를 그린다. 끝에서 번개가 터진다</summary>
        void WhipFx(SwEvent e, Vector3 at)
        {
            bool full = (e.k & 1) != 0, twice = (e.k & 2) != 0;
            if (lashes.Count >= 8) lashes.RemoveAt(0);
            lashes.Add(new Lash { cx = e.x, cy = e.y, rad = (float)e.v, a0 = (float)e.x2, span = full ? Mathf.PI * 2 : Mathf.PI, passes = twice ? 2 : 1, passT = full ? 0.36f : 0.24f });
            OrbitSfx.Play("whoosh", 0.35f, 0.08f); OrbitSfx.PlayPitch("zap", 0.3f, 1.3f);
        }

        Vector3 LashPt(Lash l, float u)
        {
            float b = l.a0 - l.span / 2 + l.span * u;
            return PxToWorld(l.cx + Mathf.Cos(b) * l.rad, l.cy + Mathf.Sin(b) * l.rad * SweepSim.Tilt);
        }

        void DrawLashes(float dt)
        {
            if (sim.R == null || sim.R.over) { lashes.Clear(); return; }
            float life = Mathf.Max(0.02f, dt * 1.6f);
            for (int i = lashes.Count - 1; i >= 0; i--)
            {
                var l = lashes[i]; l.t += dt;
                float p = l.t / l.passT; int pass = Mathf.FloorToInt(p);
                if (pass >= l.passes) { lashes.RemoveAt(i); continue; }
                float u = p - pass, h = u * u * (3 - 2 * u) * (1 + LashTail); bool back = pass % 2 == 1;
                const int N = 16; Vector3 prev = default; bool has = false;
                for (int j = 0; j <= N; j++)
                {   // 앞머리에서 꼬리로 — 뒤로 갈수록 가늘고 흐리며 지직거린다
                    float fr = j / (float)N, um = h - LashTail * fr;
                    if (um > 1) continue;
                    if (um < 0) break;
                    var pt = LashPt(l, back ? 1 - um : um) + (Vector3)(Random.insideUnitCircle * 0.07f * Mathf.Sin(fr * Mathf.PI));
                    if (has)
                    {
                        FxLine(prev, pt, Mathf.Lerp(0.32f, 0.08f, fr), new Color(WhipCol.r, WhipCol.g, WhipCol.b, 0.6f * (1 - fr)), life);
                        FxLine(prev, pt, Mathf.Lerp(0.11f, 0.04f, fr), new Color(1f, 1f, 1f, 1 - fr * 0.7f), life);
                    }
                    prev = pt; has = true;
                }
                if (h > 1)
                {
                    if (l.cracked <= pass)
                    {   // 끝 — 탁 터진다
                        l.cracked = pass + 1; var tip = LashPt(l, back ? 0 : 1);
                        EnsureWeaponArt(); FxGlow(tip, 0.9f, new Color(0.8f, 0.93f, 1f, 0.8f), 0.1f); PlaySeq(whipZap, tip, 2.3f, 0.34f, Random.Range(0f, 360f));
                        OrbitSfx.PlayPitch("zap", 0.22f, 1.7f);
                    }
                    continue;
                }
                var head = LashPt(l, back ? 1 - h : h);
                // 손잡이 — 포대 → 조준점을 지나 앞머리까지 휘고, 물결이 앞으로 달린다
                Vector3 mz = ShotFrom(), ctl = PxToWorld(l.cx, l.cy), last = mz; const int HN = 12;
                for (int j = 1; j <= HN; j++)
                {
                    float q = j / (float)HN, iq = 1 - q; var bz = mz * iq * iq + ctl * 2 * iq * q + head * q * q; var d = head - mz;
                    var nrm = new Vector3(-d.y, d.x, 0).normalized; bz += nrm * Mathf.Sin(q * 9f - l.t * 38f) * 0.13f * Mathf.Sin(q * Mathf.PI);
                    FxLine(last, bz, Mathf.Lerp(0.12f, 0.05f, q), new Color(WhipCol.r, WhipCol.g, WhipCol.b, 0.8f), life); last = bz;
                }
                FxGlow(head, 0.62f, new Color(0.85f, 0.95f, 1f, 0.95f), life);
                EnsureWeaponArt(); { var zf = whipZap[Random.Range(0, 3)]; if (zf != null) { var zv = Add(zf, head, 1.5f, Color.white, 12, life); zv.sr.sortingOrder = 101; zv.sr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f)); } }
                if (Random.value < 0.55f)
                {   // 잔번개
                    var bp = head; for (int j = 0; j < 3; j++) { var nx = bp + (Vector3)(Random.insideUnitCircle * 0.42f); FxLine(bp, nx, 0.045f, new Color(0.85f, 0.95f, 1f, 0.9f), life * 1.5f); bp = nx; }
                }
            }
        }

        /// <summary>🛰 홀로 포대 — k 0 나타남 · 1 사라짐 · 2 쏨 (x2,y2 = 맞은 자리)</summary>
        void HoloFx(SwEvent e, Vector3 at)
        {
            if (e.k == 0) { RingFx(at, HoloCol, 0.3f, 1.2f); OrbitSfx.PlayPitch("supply", 0.3f, 1.6f); return; }
            if (e.k == 1) { Burst(at, HoloCol, 8, 3f); OrbitSfx.PlayPitch("tick", 0.25f, 0.8f); return; }
            var to = PxToWorld(e.x2, e.y2);
            var sh = Add(pixel, at, 0.05f, new Color(HoloCol.r, HoloCol.g, HoloCol.b, 0.95f), 8, 0.09f); sh.a = at; sh.b = to; sh.size = 0.1f;
            Add(glow, at, 0.45f, new Color(0.85f, 1f, 0.85f, 0.9f), 7, 0.08f).sr.sortingOrder = 46;   // 포구 번쩍
            Add(glow, to, 0.3f, new Color(HoloCol.r, HoloCol.g, HoloCol.b, 0.8f), 7, 0.1f);
            OrbitSfx.PlayPitch("tick", 0.18f, 1.9f);
        }

        /// <summary>🛰 떠 있는 홀로 포대 — 깜빡이는 반투명 원판 · 겨눈 쪽으로 포신</summary>
        void DrawHolos(float dt)
        {
            if (sim.R == null || sim.R.over) return;
            float life = Mathf.Max(0.02f, dt * 1.6f);
            foreach (var h in sim.Holos)
            {
                var p = PxToWorld(h.x, h.y);
                float fl = 0.55f + 0.2f * Mathf.Sin(Time.time * 23f + (float)h.x) * (h.t < 0.6 ? 2f : 1f);   // 사라지기 직전엔 크게 깜빡
                Add(glow, p, 1.3f, new Color(HoloCol.r, HoloCol.g, HoloCol.b, 0.3f * fl), 7, life);
                var dir = PxToWorld(h.tx, h.ty) - p; dir.z = 0; if (dir.sqrMagnitude < 1e-4f) dir = Vector3.up;
                if (holoSpr == null) holoSpr = Resources.Load<Sprite>("ship/turret_holo");
                if (holoSpr != null)
                {   // 반투명 포대 그림 — 위를 보는 그림이라 -90° · 겨눈 쪽으로 돈다
                    var hp = Add(holoSpr, p, 0.95f, new Color(0.88f, 1f, 0.9f, 0.95f * fl), 7, life);
                    hp.sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f); hp.sr.sortingOrder = 45;
                }
                Add(ring, p, 1.0f, new Color(HoloCol.r, HoloCol.g, HoloCol.b, 0.6f * fl), 7, life);
            }
        }
    }
}
