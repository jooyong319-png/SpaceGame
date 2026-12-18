using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // ☄ 11-27 궤도 포격 그림 · 소리 — 원본 gear-era-1124 SweepGameNewWeapons.cs (b8497eaf 11-15 이펙트 다시: 십자 과녁 · 철갑탄 · 흰 · 주황 각진 섬광 · 옅은 팔각 범위)
    //    전자 채찍 · 홀로 포대는 안 가져옴 (사장님 「궤도 포격만 살릴래」) · 둥근 빛 없음 — 조각은 네모(square)
    public partial class SweepGame
    {
        class SkyShot { public Vector3 at, top, dir; public float R, delay, t; public double t0; public bool hit, shaded; public float relativeSize; }   // t0 = 과녁이 뜬 sim 시각 — 그림 시계를 sim 에 맞춘다 (히트스톱 · 느린 화면에도 착탄 = 폭발)
        readonly System.Collections.Generic.List<SkyShot> skyShots = new System.Collections.Generic.List<SkyShot>();
        // ☄ 궤도 철갑탄 — 60fps 기준 예고 24 · 낙하 12 · 착탄 6 · 잔상 8 프레임
        const float OrbFallT = 0.2f, OrbFlashT = 0.1f, OrbRingT = 0.15f, SkyAfter = 0.234f;   // 11-27 판독 「팔각 범위가 안 보인다」 — 범위 테두리 0.05 → 0.15초 (흐려지며)
        static readonly Color OrbMark = new Color(0.92f, 1f, 1f);                  // 11-27 판독 「과녁이 작고 흐리다 · 조준 테두리 주황과 헷갈린다」 — 흰 꺾쇠 과녁
        // 🖼 그림 — 철갑탄(67x18 · 오른쪽 촉) 2장 · 십자 과녁 56/48/40/32px 4장 · 착탄 섬광 64x40 3장
        static Sprite[] orbAp, orbCross, orbFlash;
        static int[] Seq(int n) { var a = new int[n]; for (int i = 0; i < n; i++) a[i] = i; return a; }
        static bool orbArtTried;
        void EnsureOrbArt() { if (orbArtTried) return; orbArtTried = true; orbAp = LoadAnim("orbap", Seq(2)); orbCross = LoadAnim("orbcross", Seq(4)); orbFlash = LoadAnim("orbflash", Seq(3)); }
        /// <summary>시안 1px → 월드. 작은 맵에선 화면 1px 그대로 · 맵이 넓어지면 잔해처럼 월드 기준(JunkVis)이라 화면에선 작아진다</summary>
        float OrbU => Mathf.Min(2f * OrthoBase / 720f, JunkVis / 60f);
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

        P FxLine(Vector3 a, Vector3 b, float w, Color c, float life, int order = 100)
        {
            var q = Add(square, a, 0.05f, c, life > 0.06f ? 8 : 13, life); q.a = a; q.b = b; q.size = w; q.sr.sortingOrder = order; return q;   // 11-27 판독 「윤곽이 흐리다」 — 둥근 점(pixel)을 늘리면 가장자리가 옅어 흐렸다 → 네모 (같은 1 단위 크기)
        }

        /// <summary>☄ 궤도 포격 — 십자 과녁이 조여든 뒤 철갑탄이 비스듬히 내리꽂힌다 (폭발 판정은 Sim 이 같은 때 낸다 · OrbDelay 그대로)</summary>
        void OrbFx(SwEvent e, Vector3 at)
        {
            SyncOrbitalRun();
            float camTop = cam != null ? cam.transform.position.y + cam.orthographicSize : at.y + OrthoBase;
            float H = Mathf.Max(OrthoBase * 0.45f, camTop - at.y + 0.04f * OrthoBase);   // 11-27 판독 「철갑탄이 안 보인다」 — 과녁 위 OrthoBase×1.25 에서 떨어져 낙하 대부분이 화면 밖이었다 → 화면 위 끝 바로 위에서
            var top = at + new Vector3(H * 0.35f, H, 0);
            // Keep every scheduled impact. Dense volleys simplify decoration instead of dropping shots.
            skyShots.Add(new SkyShot {
                at = at, top = top, dir = (at - top).normalized, R = (float)e.v / PxPerUnit,
                delay = Mathf.Max(0.05f, (float)e.x2), t0 = sim.R != null ? sim.R.t : 0,
                shaded = UseOrbitalSurface(), relativeSize = (float)(e.v / System.Math.Max(1, sim.OrbR * sim.RadK))
            });
            OrbitSfx.PlayPitch("launch", 0.3f, 2.2f);                                             // 내려오는 소리
        }

        static readonly Color OrbHot = new Color(1f, 0.95f, 0.78f), OrbAmber = new Color(1f, 0.55f, 0.13f);
        // Each volley rises as one carrier, then separates above the visible sky.
        struct OrbitalLift
        {
            public Vector3 tip, apex;
            public double start;
        }
        readonly System.Collections.Generic.List<OrbitalLift> orbitalLifts = new System.Collections.Generic.List<OrbitalLift>();
        void StartOrbitalLift(Vector3 tip, Vector3 apex)
        {
            SyncOrbitalRun();
            orbitalLifts.Add(new OrbitalLift { tip = tip, apex = apex, start = sim.R.t });
        }
        void DrawOrbitalLifts(float life)
        {
            for (int i = orbitalLifts.Count - 1; i >= 0; i--)
            {
                var lift = orbitalLifts[i];
                float t = (float)(sim.R.t - lift.start) / .21f;
                if (t >= 1) { orbitalLifts.RemoveAt(i); continue; }
                float u = EffectPixel;
                Vector3 dir = (lift.apex - lift.tip).normalized;
                Vector3 head = Vector3.Lerp(lift.tip, lift.apex, t * (.48f + .52f * t));
                float tail = Mathf.Min((head - lift.tip).magnitude, 42 * u);
                FxLine(head - dir * tail, head, 3*u, new Color(1,.39f,.08f,.75f), life, 144);
                FxLine(head - dir * tail * .47f, head, 1*u, OrbHot, life, 145);
                FxLine(head, head + dir * 10*u, 5*u, OrbAmber, life, 146);
                FxLine(head + dir * 2*u, head + dir * 12*u, 3*u, OrbHot, life, 147);
            }
        }

        void DrawSkyShots(float dt)
        {
            SyncOrbitalRun();
            if (sim.R == null || sim.R.over) { seqFx.Clear(); return; }
            int previous = orbitalUsed;
            orbitalUsed = 0;
            float life = Mathf.Max(0.02f, dt * 1.6f), u = OrbU;
            if (orbitalLifts.Count > 0) DrawOrbitalLifts(life);
            for (int i = skyShots.Count - 1; i >= 0; i--)
            {
                var o = skyShots[i]; o.t = Mathf.Max(o.t, (float)(sim.R.t - o.t0));
                if (o.shaded)
                {
                    // A hit may be held briefly by the harpoon presentation queue.
                    if (o.t > o.delay + 1f) skyShots.RemoveAt(i);
                    else DrawOrbitalApproach(o);
                    continue;
                }
                if (o.t < o.delay) { DrawShotFalling(o, life, u); continue; }
                if (!o.hit) { o.hit = true; ShotImpact(o, u); }
                float at = o.t - o.delay;
                if (at >= SkyAfter) { skyShots.RemoveAt(i); continue; }
                if (at < OrbRingT) OrbOctagon(o.at, o.R, 4f * u, new Color(1f, 0.8f, 0.45f, 1f - 0.55f * at / OrbRingT), life);   // 실제 폭발 범위 — 밝은 주황 팔각 테두리 4px · 흐려지며 0.15초 (11-27 판독 「너무 흐리다」)
                if (at >= OrbFlashT)
                {   // 잔상 — 탄도 방향 짧은 선이 착탄점 쪽으로 줄어든다
                    float a = (at - OrbFlashT) / (SkyAfter - OrbFlashT), len = 30f * u * (1 - a);
                    if (len > u) FxLine(o.at - o.dir * len, o.at, 2f * u, new Color(OrbAmber.r, OrbAmber.g, OrbAmber.b, 1 - a * 0.6f), life, 116);
                }
            }
            DrawOrbitalBursts();
            for (int i = orbitalUsed; i < previous; i++) orbitalViews[i].enabled = false;
        }

        /// <summary>궤도판에 누운 팔각 테두리 — 반경 R(월드) · 세로는 Tilt 만큼 납작</summary>
        void OrbOctagon(Vector3 c, float R, float w, Color col, float life)
        {
            Vector3 prev = default;
            for (int j = 0; j <= 8; j++)
            {
                float b = (j + 0.5f) * Mathf.PI / 4f;
                var p = c + new Vector3(Mathf.Cos(b) * R, Mathf.Sin(b) * R * (float)SweepSim.Tilt, 0);
                if (j > 0) FxLine(prev, p, w, col, life, 117);
                prev = p;
            }
        }

        void DrawShotFalling(SkyShot o, float life, float u)
        {
            EnsureOrbArt();
            float fallT = Mathf.Min(OrbFallT, o.delay * 0.5f), lockT = o.delay - fallT;
            // 예고 — 흰 꺾쇠 넷이 범위(팔각) 크기에서 조여든다 · 가운데 짧은 십자 · 가운데는 비워 잔해가 보인다 (원본 주황 십자 그림은 작고 조준 테두리와 헷갈렸다)
            if (skyShots.Count > 16)
            {
                // Dense salvos retain a compact marker and the falling projectile for every hit.
                FxLine(o.at - Vector3.right * 5 * u, o.at + Vector3.right * 5 * u, 2 * u, OrbMark, life, 140);
                FxLine(o.at - Vector3.up * 5 * u, o.at + Vector3.up * 5 * u, 2 * u, OrbMark, life, 140);
            }
            else
            {
                float k = Mathf.Clamp01(o.t / Mathf.Max(0.01f, lockT)), half = Mathf.Max(o.R, 28f * u) * Mathf.Lerp(1.35f, 0.8f, k * (2 - k)), arm = Mathf.Max(10f * u, half * 0.38f), w = 4.5f * u;   // 11-27 판독 — 3 → 4.5px
                bool show = true;   // 11-27 판독 「흰 꺾쇠가 안 보인다」 — 떨어지는 동안 깜빡(초당 15)이 0.525초 촬영 때 마침 꺼진 장이었다 → 늘 켬 (낙하 중엔 조금 옅게)
                if (show)
                {
                    float hy = half * (float)SweepSim.Tilt, ay = arm * (float)SweepSim.Tilt, cr = 7f * u, cg = 3f * u;
                    for (int pass = 0; pass < 2; pass++)
                    {   // 0 = 어두운 바탕 선(대비 · 주황 잔해 · 조준 테두리 위에서도 흰색으로 읽히게) · 1 = 흰 선 — 조준 링(130)보다 위
                        var c = pass == 0 ? new Color(0.02f, 0.03f, 0.06f, 0.7f) : o.t < lockT ? OrbMark : new Color(OrbMark.r, OrbMark.g, OrbMark.b, 0.8f); float lw = pass == 0 ? w + 3f * u : w; int ord = pass == 0 ? 140 : 141;
                        for (int sx = -1; sx <= 1; sx += 2) for (int sy = -1; sy <= 1; sy += 2)
                        {
                            var cn = o.at + new Vector3(sx * half, sy * hy, 0);
                            FxLine(cn, cn - new Vector3(sx * arm, 0, 0), lw, c, life, ord); FxLine(cn, cn - new Vector3(0, sy * ay, 0), lw, c, life, ord);
                        }
                        FxLine(o.at + new Vector3(cg, 0, 0), o.at + new Vector3(cg + cr, 0, 0), lw, c, life, ord); FxLine(o.at - new Vector3(cg, 0, 0), o.at - new Vector3(cg + cr, 0, 0), lw, c, life, ord);   // 가운데 십자 — 끝만 (가운데 비움)
                        FxLine(o.at + new Vector3(0, cg, 0), o.at + new Vector3(0, cg + cr, 0), lw, c, life, ord); FxLine(o.at - new Vector3(0, cg, 0), o.at - new Vector3(0, cg + cr, 0), lw, c, life, ord);
                    }
                }
            }
            if (o.t < lockT) return;
            // 낙하 — 철갑탄 (흰 촉 · 청회색 몸통 · 짧은 주황 꼬리) · 촉이 정확히 떨어지는 자리로 간다
            float f = (o.t - lockT) / fallT;
            var pos = Vector3.Lerp(o.top, o.at, f * (0.6f + 0.4f * f));
            if (PerspectiveOn) pos.y += 0.18f * 4f * f * (1f - f);   // 임시값: 포격 낙하 포물선 높이 0.18 월드
            var sp = orbAp != null ? orbAp[((int)(o.t * 30f)) % orbAp.Length] : null;
            if (sp == null) { FxLine(pos - o.dir * 40f * u, pos, 4f * u, OrbHot, life, 115); FxLine(pos - o.dir * 70f * u, pos - o.dir * 40f * u, 3f * u, OrbAmber, life, 114); return; }   // 그림을 못 읽으면 흰 촉 · 주황 꼬리 선
            float L = sp.rect.width * u * 1.3f * (PerspectiveOn ? Mathf.Lerp(1.3f, DepthAt(o.at), f) : 1f);   // 임시값: 포구 1.3→착탄 깊이
            var sv = Add(sp, pos - o.dir * (L * 0.5f), L, Color.white, 12, life); sv.sr.sortingOrder = 115;
            sv.sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(o.dir.y, o.dir.x) * Mathf.Rad2Deg);
        }

        /// <summary>궤도 포격 착탄 폭발(Blast k 3)이 막 떨어지는 철갑탄 자리면 true — 그림은 ShotImpact 가 같은 자리에 낸다 (각성 · 늦은 폭발은 false)</summary>
        bool OrbShotAt(Vector3 at) { foreach (var o in skyShots) if ((o.at - at).sqrMagnitude < 0.01f && (o.shaded || o.t - o.delay < 0.1f)) return true; return false; }

        void ShotImpact(SkyShot o, float u)
        {
            SurfaceFlash(o.at,Mathf.Max(o.R,EffectPixel*48),LightFire,1.4f,.24f);
            if (o.shaded) StartOrbitalBurst(o.at, o.R, false);
            else DrawLegacyOrbitalImpact(o, u);
            shake = Mathf.Max(shake, 0.05f / (1f + 0.25f * Mathf.Max(0, skyShots.Count - 2)));   // 여러 발이면 흔들림은 덜
            OrbitSfx.PlayPitch("collide", 0.4f, 0.75f);
        }

        void DrawLegacyOrbitalImpact(SkyShot o, float u)
        {
            EnsureOrbArt();
            Fireball(o.at, Mathf.Min(o.R, 0.45f) * 1.6f, 99f);                   // 폭발 그림도 여기서 — 섬광과 같은 자리 (Blast k 3 은 소리만 · 11-27 판독 「섬광이 폭발 중심에서 벗어남」)
            bool detailed = skyShots.Count <= 16;
            if (detailed && orbFlash != null) PlaySeq(orbFlash, o.at, 80f * u, 0.16f, 0, 118);   // 착탄 — 네 갈래 각진 섬광 (흰 중심 · 주황 끝) · 0.16초 (가운데 흰 장이 찍히게)
            else for (int k = 0; k < 4; k++) { float b = k * Mathf.PI / 2; FxLine(o.at, o.at + new Vector3(Mathf.Cos(b), Mathf.Sin(b) * 0.6f, 0) * 30f * u, 4f * u, OrbHot, OrbFlashT, 118); }   // 그림을 못 읽으면 네 갈래 선   // 착탄 — 네 갈래 각진 섬광 64x40 (흰 중심 · 주황 끝) · 6프레임
            for (int k = 0; k < (detailed ? 4 : 0); k++)
            {   // 네모 조각 넷 — 흩어지며 사라진다 (잔상과 같이 끝남)
                float b = Mathf.Atan2(-o.dir.y, -o.dir.x) + (k - 1.5f) * 0.9f + Random.Range(-0.15f, 0.15f);
                var q = Add(square, o.at, 3f * u, k % 2 == 0 ? OrbHot : OrbAmber, 0, SkyAfter);
                q.v = new Vector3(Mathf.Cos(b), Mathf.Sin(b) * 0.8f, 0) * (u * Random.Range(260f, 380f)); q.sr.sortingOrder = 116;
            }
        }
    }
}
