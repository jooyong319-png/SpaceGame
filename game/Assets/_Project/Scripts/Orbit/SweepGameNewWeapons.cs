using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🔫 11-05 새 보조 무기 그림 · 소리 — 궤도 포격 · 전자 채찍 · 홀로 포대
    public partial class SweepGame
    {
        static readonly Color WhipCol = new Color(0.62f, 0.85f, 1f);

        // 11-06 사장님 「떨어지는 것 · 채찍 이펙트 개선」 — 매 프레임 움직이는 포탄 · 휘어 나가는 채찍
        class SkyShot { public Vector3 at, top, dir; public float R, delay, t; public bool hit; }
        class Lash { public double cx, cy; public float rad, a0, span, t, passT; public int passes, cracked; }
        readonly System.Collections.Generic.List<SkyShot> skyShots = new System.Collections.Generic.List<SkyShot>();
        readonly System.Collections.Generic.List<Lash> lashes = new System.Collections.Generic.List<Lash>();
        const float LashTail = 0.55f;
        // ☄ 11-15 사장님 「포격 이펙트 이미지가 애매하다」 → 궤도 철갑탄 (PM · GPT ②안) — 60fps 기준 예고 24 · 낙하 12 · 착탄 6 · 잔상 8 프레임
        const float OrbFallT = 0.2f, OrbFlashT = 0.1f, OrbRingT = 0.05f, SkyAfter = 0.234f;
        // 🖼 그림 — 철갑탄(67x18 · 오른쪽 촉 · 11-15 2차 1.2배) 2장 · 십자 과녁 56/48/40/32px 4장 · 착탄 섬광 64x40 3장 · 전기 타격
        static Sprite[] orbAp, orbCross, orbFlash, whipZap;
        static int[] Seq(int n) { var a = new int[n]; for (int i = 0; i < n; i++) a[i] = i; return a; }
        void EnsureWeaponArt() { if (orbAp != null) return; orbAp = LoadAnim("orbap", Seq(2)); orbCross = LoadAnim("orbcross", Seq(4)); orbFlash = LoadAnim("orbflash", Seq(3)); whipZap = LoadAnim("whipzap", Seq(9)); }
        /// <summary>시안 1px → 월드. 작은 맵에선 화면 1px 그대로 · 맵이 넓어지면 잔해처럼 월드 기준(JunkVis)이라 화면에선 작아진다</summary>
        float OrbU => Mathf.Min(2f * OrthoBase / 720f, JunkVis / 60f);
        class SeqFx { public Sprite[] f; public Vector3 at; public float t, dur, size, rot; public Color c = Color.white; public int order = 100; public bool flip; }
        readonly System.Collections.Generic.List<SeqFx> seqFx = new System.Collections.Generic.List<SeqFx>();
        void PlaySeq(Sprite[] f, Vector3 at, float size, float dur, float rot = 0, int order = 100) { if (seqFx.Count > 24) seqFx.RemoveAt(0); seqFx.Add(new SeqFx { f = f, at = at, size = size, dur = dur, rot = rot, order = order }); }
        void DrawSeqFx(float dt)
        {
            float life = Mathf.Max(0.02f, dt * 1.6f);
            for (int i = seqFx.Count - 1; i >= 0; i--)
            {
                var q = seqFx[i]; q.t += dt; if (q.t >= q.dur) { seqFx.RemoveAt(i); continue; }
                var sp = q.f[Mathf.Clamp((int)(q.t / q.dur * q.f.Length), 0, q.f.Length - 1)]; if (sp == null) continue;
                var v = Add(sp, q.at, q.size, q.c, 12, life); v.sr.sortingOrder = q.order; v.sr.transform.rotation = Quaternion.Euler(0, 0, q.rot); if (q.flip) { var ls = v.sr.transform.localScale; ls.x = -ls.x; v.sr.transform.localScale = ls; }
            }
        }

        public void TestWeaponFx() { var at = PxToWorld(480, 250); float H = OrthoBase * 1.25f; skyShots.Add(new SkyShot { at = at, top = at + new Vector3(H * 0.35f, H, 0), R = 1.3f, delay = 0.6f }); lashes.Add(new Lash { cx = 300, cy = 260, rad = 110, a0 = -1.2f, span = Mathf.PI, passes = 1, passT = 0.3f }); }   // 에디터 캡처용
        public void TestOrbDrop(double x, double y, double r, double delay) { OrbFx(new SwEvent { kind = SwEv.Orb, x = x, y = y, v = r, x2 = delay }, PxToWorld(x, y)); }   // 에디터 촬영용 (OrbCapture) · 판정 없이 그림만
        P FxLine(Vector3 a, Vector3 b, float w, Color c, float life, int order = 100)
        {
            var q = Add(pixel, a, 0.05f, c, life > 0.06f ? 8 : 13, life); q.a = a; q.b = b; q.size = w; q.sr.sortingOrder = order; return q;
        }
        P FxGlow(Vector3 at, float size, Color c, float life, int order = 100) { var q = Add(glow, at, size, c, life > 0.06f ? 7 : 12, life); q.sr.sortingOrder = order; return q; }

        /// <summary>☄ 궤도 포격 — 십자 과녁이 조여든 뒤 철갑탄이 비스듬히 내리꽂힌다 (폭발 판정은 Sim 이 같은 때 낸다 · OrbDelay 그대로)</summary>
        void OrbFx(SwEvent e, Vector3 at)
        {
            float H = OrthoBase * 1.25f;   // 화면 위 끝에서 — 떨어지는 게 다 보이게
            var top = at + new Vector3(H * 0.35f, H, 0);
            skyShots.Add(new SkyShot { at = at, top = top, dir = (at - top).normalized, R = (float)e.v / PxPerUnit, delay = Mathf.Max(0.05f, (float)e.x2) });
            OrbitSfx.PlayPitch("launch", 0.3f, 2.2f);                                             // 내려오는 소리
        }

        static readonly Color OrbHot = new Color(1f, 0.95f, 0.78f), OrbAmber = new Color(1f, 0.55f, 0.13f);
        void DrawSkyShots(float dt)
        {
            if (sim.R == null || sim.R.over) { skyShots.Clear(); return; }
            float life = Mathf.Max(0.02f, dt * 1.6f), u = OrbU;
            for (int i = skyShots.Count - 1; i >= 0; i--)
            {
                var o = skyShots[i]; o.t += dt;
                if (o.dir == Vector3.zero) o.dir = (o.at - o.top).normalized;
                if (o.t < o.delay) { DrawShotFalling(o, life, u); continue; }
                if (!o.hit) { o.hit = true; ShotImpact(o, u); }
                float at = o.t - o.delay;
                if (at >= SkyAfter) { skyShots.RemoveAt(i); continue; }
                if (at < OrbRingT) OrbOctagon(o.at, o.R, 2f * u, new Color(1f, 0.62f, 0.32f, at < OrbRingT * 0.67f ? 0.6f : 0.35f), life);   // 실제 폭발 범위 — 옅은 주황 팔각 테두리 3프레임 · 섬광보다 어둡게 (11-15 2차)
                if (at >= OrbFlashT)
                {   // 잔상 — 탄도 방향 짧은 선이 착탄점 쪽으로 줄어든다
                    float a = (at - OrbFlashT) / (SkyAfter - OrbFlashT), len = 30f * u * (1 - a);
                    if (len > u) FxLine(o.at - o.dir * len, o.at, 2f * u, new Color(OrbAmber.r, OrbAmber.g, OrbAmber.b, 1 - a * 0.6f), life, 116);
                }
            }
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
            EnsureWeaponArt();
            float fallT = Mathf.Min(OrbFallT, o.delay * 0.5f), lockT = o.delay - fallT;
            // 예고 — 주황 굵은 십자 네 팔이 56 → 48 → 40 → 32px 로 조여든다 · 가운데는 비워 잔해가 보인다
            if (orbCross != null)
            {
                int ci = o.t >= lockT ? 3 : Mathf.Min(3, (int)(o.t / Mathf.Max(0.01f, lockT) * 4f));
                bool show = o.t < lockT || ((int)(o.t * 30f) & 1) == 0;   // 떨어지는 동안은 깜빡
                var cs = orbCross[ci];
                if (show && cs != null) { var cv = Add(cs, o.at, cs.rect.width * u, Color.white, 12, life); cv.sr.sortingOrder = 112; }
            }
            if (o.t < lockT || orbAp == null) return;
            // 낙하 — 철갑탄 (흰 촉 · 청회색 몸통 · 짧은 주황 꼬리) · 촉이 정확히 떨어지는 자리로 간다
            float f = (o.t - lockT) / fallT;
            var pos = Vector3.Lerp(o.top, o.at, f * (0.6f + 0.4f * f));
            var sp = orbAp[((int)(o.t * 30f)) % orbAp.Length]; if (sp == null) return;
            float L = sp.rect.width * u;
            var sv = Add(sp, pos - o.dir * (L * 0.5f), L, Color.white, 12, life); sv.sr.sortingOrder = 115;
            sv.sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(o.dir.y, o.dir.x) * Mathf.Rad2Deg);
        }

        void ShotImpact(SkyShot o, float u)
        {
            EnsureWeaponArt();
            if (orbFlash != null) PlaySeq(orbFlash, o.at, 64f * u, OrbFlashT, 0, 118);   // 착탄 — 네 갈래 각진 섬광 64x40 (흰 중심 · 주황 끝) · 6프레임
            for (int k = 0; k < 4; k++)
            {   // 조각 넷 — 흩어지며 사라진다 (잔상과 같이 끝남)
                float b = Mathf.Atan2(-o.dir.y, -o.dir.x) + (k - 1.5f) * 0.9f + Random.Range(-0.15f, 0.15f);
                var q = Add(pixel, o.at, 3f * u, k % 2 == 0 ? OrbHot : OrbAmber, 0, SkyAfter);
                q.v = new Vector3(Mathf.Cos(b), Mathf.Sin(b) * 0.8f, 0) * (u * Random.Range(260f, 380f)); q.sr.sortingOrder = 116;
            }
            shake = Mathf.Max(shake, 0.05f / (1f + 0.25f * Mathf.Max(0, skyShots.Count - 2)));   // 여러 발이면 흔들림은 덜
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

        // 🛰 11-15 사장님 「포탑 외형 별로」 → 투사 포대 (GPT 1안 구조 · 색은 홀로 초록 유지) — 투사기 · 끊긴 기둥 · 속 빈 와이어 포탑 · 스캔 막대로 켜짐/꺼짐 · 곧은 예광선
        //    그림 48x48 (시안 1px = OrbU) · 몸체 4방향 0/45/90/-45° (왼쪽은 뒤집기) · 등장 5장 x 4방향 (사라짐은 거꾸로) · 포구 섬광 3장
        static Sprite[] hlBody, hlIn, hlFlash;
        static readonly Vector2[] HlTip = { new Vector2(19, 3), new Vector2(13, 17), new Vector2(-1, 23), new Vector2(13, -11) };   // 포구 — 그림 가운데에서 (y 위)
        static readonly Color HlLine = new Color(0.36f, 0.91f, 0.52f), HlCore = new Color(0.86f, 1f, 0.89f);
        const float HlInT = 0.3f, HlOutT = 0.25f;
        /// <summary>포대 그림 1px → 월드 — 궤도 포격(OrbU)의 2배 · 잔해 그림 픽셀과 비슷한 굵기 · 맵이 넓어지면 같이 작아진다</summary>
        float HoloU => OrbU * 2f;
        class HoloVis { public double x, y; public float age, fire, seen; public int dir; public bool flip; }
        readonly System.Collections.Generic.Dictionary<Holo, HoloVis> holoVis = new System.Collections.Generic.Dictionary<Holo, HoloVis>();
        void EnsureHoloArt() { if (hlBody != null) return; hlBody = LoadAnim("hlbody", Seq(4)); hlIn = LoadAnim("hlin", Seq(20)); hlFlash = LoadAnim("hlflash", Seq(3)); }
        HoloVis HoloVisAt(double x, double y) { HoloVis best = null; double bd = 9; foreach (var v in holoVis.Values) { double dd = (v.x - x) * (v.x - x) + (v.y - y) * (v.y - y); if (dd < bd) { bd = dd; best = v; } } return best; }
        Holo HoloAt(double x, double y) { foreach (var h in sim.Holos) if (System.Math.Abs(h.x - x) < 0.5 && System.Math.Abs(h.y - y) < 0.5) return h; return null; }
        bool HoloOrigin(double x, double y) => HoloAt(x, y) != null;
        /// <summary>겨눈 쪽 그림 방향 — 4방향 + 뒤집기 (아래쪽 표적도 -45° · 포신이 받침에 겹치지 않게) · 쏘는 순간에도 불러 포구가 표적 쪽에 있게</summary>
        void HoloAim(Holo h, HoloVis v)
        {
            var dir = PxToWorld(h.tx, h.ty) - PxToWorld(h.x, h.y); if (dir.sqrMagnitude < 1e-4f) return;
            v.flip = dir.x < -0.01f; float a = Mathf.Atan2(dir.y, Mathf.Abs(dir.x)) * Mathf.Rad2Deg;
            v.dir = a > 67.5f ? 2 : a > 22.5f ? 1 : a > -22.5f ? 0 : 3;
        }
        /// <summary>포구 자리 (월드) — 겨눈 방향 그림의 포구 끝</summary>
        Vector3 HoloMuzzle(HoloVis v, Vector3 p) { var t = HlTip[v.dir]; float u = HoloU; return p + new Vector3((v.flip ? -t.x : t.x) * u, t.y * u, 0); }
        /// <summary>예광선 — 곧은 줄 (번개 · 굽이 없이) · 끝에 네모 표시</summary>
        void HoloTracer(Vector3 from, Vector3 to, bool main)
        {
            float u = OrbU * 1.5f;
            var a = Add(pixel, from, 0.05f, main ? HlLine : new Color(HlLine.r, HlLine.g, HlLine.b, 0.7f), 8, 0.08f);   // 보조 줄기는 30% 어둡게 (GPT · 밝은 심은 주 줄기와 포구에만) a.a = from; a.b = to; a.size = (main ? 3 : 2) * u; a.sr.sortingOrder = 112;
            if (main) { var c = Add(pixel, from, 0.05f, HlCore, 8, 0.08f); c.a = from; c.b = to; c.size = u; c.sr.sortingOrder = 113; }
            if (hlFlash != null) PlaySeq(main ? new[] { hlFlash[1], hlFlash[2] } : new[] { hlFlash[2] }, to, 9 * u, main ? 0.1f : 0.06f, 0, 113);
        }

        /// <summary>🛰 홀로 포대 — k 0 나타남 · 1 사라짐 · 2 쏨 (x2,y2 = 맞은 자리) · 둘째 표적부터는 Sim 이 Bolt 로 내 PlayEv 에서 HoloExtra 로 돌린다</summary>
        void HoloFx(SwEvent e, Vector3 at)
        {
            EnsureHoloArt();
            if (e.k == 0) { OrbitSfx.PlayPitch("supply", 0.3f, 1.6f); return; }
            if (e.k == 1)
            {   // 사라짐 — 등장 그림을 거꾸로 (밝게 → 스캔 막대가 내려가며 지움 → 기둥 → 투사기)
                var v = HoloVisAt(e.x, e.y); int d = v != null ? v.dir : 0;
                if (hlIn != null) { var f = new Sprite[5]; for (int i = 0; i < 5; i++) f[i] = hlIn[d * 5 + 4 - i]; PlaySeq(f, HoloSnap(at), 48 * HoloU, HlOutT, 0, 111); seqFx[seqFx.Count - 1].flip = v != null && v.flip; }
                if (v != null) v.seen = -9;
                OrbitSfx.PlayPitch("tick", 0.25f, 0.8f); return;
            }
            var hv = HoloVisAt(e.x, e.y); var to = PxToWorld(e.x2, e.y2); var ho = HoloAt(e.x, e.y); if (hv != null && ho != null) HoloAim(ho, hv);
            var from = hv != null ? HoloMuzzle(hv, HoloSnap(at)) : at;
            if (hv != null) hv.fire = 0.09f;
            HoloTracer(from, to, true);
            OrbitSfx.PlayPitch("tick", 0.18f, 1.9f);
        }
        void HoloExtra(SwEvent e) { EnsureHoloArt(); var hv = HoloVisAt(e.x, e.y); var ho = HoloAt(e.x, e.y); if (hv != null && ho != null) HoloAim(ho, hv); var at = PxToWorld(e.x, e.y); HoloTracer(hv != null ? HoloMuzzle(hv, HoloSnap(at)) : at, PxToWorld(e.x2, e.y2), false); }
        Vector3 HoloSnap(Vector3 p) { float u = HoloU; return new Vector3(Mathf.Round(p.x / u) * u, Mathf.Round(p.y / u) * u, 0); }

        /// <summary>🛰 떠 있는 홀로 포대 — 투사기 위에 뜬 와이어 포탑 · 겨눈 쪽 4방향 그림 · 1px 둥실 · 꺼지기 직전 깜빡</summary>
        void DrawHolos(float dt)
        {
            if (sim.R == null || sim.R.over) { holoVis.Clear(); return; }
            EnsureHoloArt(); if (hlBody == null || hlIn == null) return;
            float life = Mathf.Max(0.02f, dt * 1.6f), u = HoloU, now = Time.time;
            foreach (var h in sim.Holos)
            {
                if (!holoVis.TryGetValue(h, out var v) || v.x != h.x || v.y != h.y) { v = new HoloVis { x = h.x, y = h.y }; holoVis[h] = v; }   // 새로 · 옮겨 감 — 등장부터
                v.age += dt; v.fire = Mathf.Max(0, v.fire - dt); v.seen = now;
                var p = HoloSnap(PxToWorld(h.x, h.y));
                HoloAim(h, v);
                var body = p + new Vector3(0, Mathf.Round(Mathf.Sin(now * 2.6f + (float)h.x * 0.05f)) * u, 0);   // 1px 둥실
                if (v.fire > 0) { var bk = HlTip[v.dir].normalized; body -= new Vector3((v.flip ? -bk.x : bk.x) * u, bk.y * u, 0); }   // 쏠 때 1px 반동
                Sprite sp = v.age < HlInT ? hlIn[v.dir * 5 + Mathf.Min(4, (int)(v.age / HlInT * 5))] : hlBody[v.dir];
                float al = h.t < 0.6 ? (Mathf.Repeat(now, 0.12f) < 0.06f ? 0.35f : 1f) : (Mathf.Repeat(now + (float)h.x, 1.7f) < 0.05f ? 0.55f : 0.95f);   // 꺼지기 직전 깜빡 · 평소엔 가끔 한 번 흔들림
                var q = Add(sp, body, 48 * u, new Color(1, 1, 1, al), 12, life); q.sr.sortingOrder = 111;
                if (v.flip) { var ls = q.sr.transform.localScale; ls.x = -ls.x; q.sr.transform.localScale = ls; }
                if (v.fire > 0 && hlFlash != null) { var f = Add(hlFlash[v.fire > 0.05f ? 0 : 1], HoloMuzzle(v, body), 9 * u, Color.white, 12, life); f.sr.sortingOrder = 113; }   // 포구 섬광
            }
            if (holoVis.Count > sim.Holos.Count) { var gone = new System.Collections.Generic.List<Holo>(); foreach (var kv in holoVis) if (now - kv.Value.seen > 0.5f) gone.Add(kv.Key); foreach (var g in gone) holoVis.Remove(g); }
        }
    }
}
