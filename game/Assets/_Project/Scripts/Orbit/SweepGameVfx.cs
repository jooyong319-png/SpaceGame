#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎆 11-25 픽셀랩 VFX 7종 — Resources/vfx 시트(.png + TexturePacker .json) 를 한 번 재생 · 레이저 닿는 자리는 반복
    //    관문 붕괴 · 잔해 부서짐(금속 · 얼음 · 금) · 중간 폭발 · 포구 섬광 · 레이저 불꽃. 그림이 없으면 옛 효과 그대로
    //    동시 재생 VfxCap(40) · 한 프레임에 새로 VfxPerFrame(12) — 연쇄 · 블랙홀로 수백 개가 한꺼번에 부서져도 화면 · 성능이 안 덮인다
    public partial class SweepGame
    {
        [System.Serializable] class TpRect { public int x, y, w, h; }
        [System.Serializable] class TpPivot { public float x = 0.5f, y = 0.5f; }
        [System.Serializable] class TpFrame { public TpRect frame; public TpPivot pivot; }
        [System.Serializable] class TpSheet { public TpFrame[] frames; public float effectRadius; }
        class VfxSheet { public Sprite[] f; public float fps, cellW, radiusPx; public bool loop; }

        static readonly Dictionary<string, VfxSheet> vfxSheets = new Dictionary<string, VfxSheet>();
        /// <summary>시트 하나 — 칸마다 스프라이트를 만들어 둔다 (못 읽으면 null · 다시 안 읽는다)</summary>
        static VfxSheet Sheet(string n, float fps, bool loop = false)
        {
            if (vfxSheets.TryGetValue(n, out var s)) return s;
            s = null;
            try
            {
                var tex = Resources.Load<Texture2D>("vfx/" + n); var js = Resources.Load<TextAsset>("vfx/" + n);
                if (tex != null && js != null)
                {
                    tex.filterMode = FilterMode.Point;
                    var tp = JsonUtility.FromJson<TpSheet>(js.text);
                    if (tp != null && tp.frames != null && tp.frames.Length > 0)
                    {
                        var list = new List<Sprite>();
                        foreach (var fr in tp.frames)
                        {
                            var r = fr.frame; if (r == null || r.w <= 0 || r.h <= 0) continue;
                            var pv = fr.pivot ?? new TpPivot();
                            var sp = Sprite.Create(tex, new Rect(r.x, tex.height - r.y - r.h, r.w, r.h), new Vector2(pv.x, 1f - pv.y), 100f, 0, SpriteMeshType.FullRect);   // TexturePacker 는 위에서부터 · 유니티는 아래에서부터
                            sp.name = n + "_" + list.Count; list.Add(sp);
                        }
                        if (list.Count > 0) s = new VfxSheet { f = list.ToArray(), fps = fps, loop = loop, radiusPx = tp.effectRadius, cellW = list[0].rect.width / 100f };
                    }
                }
            }
            catch (System.Exception ex) { Debug.LogWarning("[vfx] " + n + " 못 읽음: " + ex.Message); s = null; }
            vfxSheets[n] = s; return s;
        }
        static VfxSheet VGate => Sheet("vfx_gate_break", 14);
        static VfxSheet VBreak(int mat) => mat == 1 ? Sheet("vfx_break_ice", 14) : mat == 2 ? Sheet("vfx_break_gold", 14) : Sheet("vfx_break_metal", 14);
        static VfxSheet VLaserHit => Sheet("vfx_laser_hit", 16, true);
        static VfxSheet VMuzzle => Sheet("vfx_muzzle", 14);
        static VfxSheet VBlast => Sheet("vfx_blast", 12);
        // 🎆 11-27 V1a 주포 넷 (발사 · 날아감 · 맞음) — 포구 그림은 원점이 포구(아래쪽) · 위로 퍼진다
        static VfxSheet VBeamFire => Sheet("vfx_beam_fire", 14);
        static VfxSheet VBeamHit => Sheet("vfx_beam_hit", 14, true);
        static VfxSheet VHarpFire => Sheet("vfx_harpoon_fire", 14);
        static VfxSheet VHarpTrail => Sheet("vfx_harpoon_trail", 14, true);
        static VfxSheet VHarpHit => Sheet("vfx_harpoon_hit", 14);
        static VfxSheet VTeslaOrb => Sheet("vfx_tesla2_orb", 14, true);
        static VfxSheet VTeslaHit => Sheet("vfx_tesla2_burst", 14);
        static VfxSheet VTeslaZap => Sheet("vfx_tesla2_zap", 14);
        /// <summary>주포 포구 그림 — 배마다 (낡은 청소선 · 작살선 · 전격선) · 나머지는 공용 섬광 · 칸 폭은 시안 px (섬광 56칸 = 60px 와 같은 밀도 · 11-27 판독: 빔 충전은 점 하나로 작아 60 → 96)</summary>
        VfxSheet MainFire(out float wMock)
        {
            VfxSheet s = null; wMock = 60;
            switch (sim.Ship) { case 0: s = VBeamFire; wMock = 96; break; case SweepSim.HarpoonShip: s = VHarpFire; wMock = 68; break; }
            if (s == null) { s = MainFireB(sim.Ship, out float wb); if (s != null) wMock = wb; }   // 🎆 11-27 V1b 미사일 · 냉동 · 분열탄 (SweepGameVfxB.cs)
            if (s == null) { s = VMuzzle; wMock = 60; }
            return s;
        }

        class VfxRun
        {
            public SpriteRenderer sr;
            public VfxSheet s;
            public int prio;
            public float t, fadeTail;
            public Color baseTint;
            public SweepRun frostOwner;
            public Material previousMaterial;
            public Vector4 frostFrame;
            public bool frostAwake;
        }   // t 가 음수면 아직 기다림 (작살이 닿는 시각까지)
        const int VfxCap = 40, VfxPerFrame = 12;
        readonly List<VfxRun> vfxLive = new List<VfxRun>();
        readonly Stack<VfxRun> vfxPool = new Stack<VfxRun>();
        int vfxStarts;
        public static List<Vector3> TestVfxLog;                                     // 에디터 GIF 촬영용 (평소 null)
        public static int VfxPeak;                                                  // 에디터 시험용 — 가장 많이 동시에 돈 수

        /// <summary>한 번 재생 — size = 칸 한 장의 월드 폭. 1 = 재생 · 0 = 상한에 막힘 · -1 = 그림 없음(옛 효과로). prio 가 높으면 상한일 때 낮은 것을 밀어낸다</summary>
        int PlayVfx(VfxSheet s, Vector3 at, float size, int order, float rotDeg = 0, int prio = 0, Color? tint = null, bool flip = false, float delay = 0, int layer = 0)
        {
            if (s == null) return -1;
            if (prio <= 0 && vfxStarts >= VfxPerFrame) return 0;
            VfxRun run = null;
            if (vfxLive.Count >= VfxCap)
            {
                int vi = 0; for (int i = 1; i < vfxLive.Count; i++) if (vfxLive[i].prio < vfxLive[vi].prio) vi = i;   // 가장 낮은 것 중 가장 오래된 것
                if (!(vfxLive[vi].prio < prio || prio > 0 && vfxLive[vi].prio <= prio)) return 0;
                run = vfxLive[vi]; UnbindFrost(run); vfxLive.RemoveAt(vi);
            }
            vfxStarts++;
            if (run == null) run = vfxPool.Count > 0 ? vfxPool.Pop() : new VfxRun();
            var sr = run.sr;
            if (sr == null)
            {
                var go = new GameObject("vfx");
                go.transform.SetParent(transform);
                run.sr = sr = go.AddComponent<SpriteRenderer>();
            }
            // Pooled spawn sprites can be reused for foreground blasts on the next frame.
            if (sr.gameObject.layer != layer) sr.gameObject.layer = layer;
            sr.enabled = delay <= 0;
            sr.sprite = s.f[0]; sr.color = tint ?? Color.white; sr.sortingOrder = order; sr.flipX = flip;
            sr.transform.position = at; sr.transform.rotation = Quaternion.Euler(0, 0, rotDeg);
            if (order < 150) size *= DepthAt(at);   // 임시값: 착탄 이펙트는 그 자리 깊이 0.85~1.15, 포구는 원래 크기
            sr.transform.localScale = Vector3.one * size / Mathf.Max(0.001f, s.cellW);
            run.s = s;
            run.prio = prio;
            run.t = -Mathf.Max(0, delay);
            run.fadeTail = 0;
            run.baseTint = default;
            vfxLive.Add(run);
            if (vfxLive.Count > VfxPeak) VfxPeak = vfxLive.Count;
            if (TestVfxLog != null && Camera.main != null) { var q = Camera.main.WorldToScreenPoint(at); q.z = Time.time; TestVfxLog.Add(q); if (TestVfxLog.Count > 600) TestVfxLog.RemoveRange(0, 300); }   // 에디터 GIF 촬영용 — 띄운 자리
            return 1;
        }
        bool ZapSheet(Vector3 a, Vector3 b)
        {
            var sheet = VTeslaZap; if (sheet == null) return false;
            var d = b - a; if (d.sqrMagnitude < 0.0001f) return false;
            float rot = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f;
            if (PlayVfx(sheet, a, 0.45f * OrthoBase / 6f, 119, rot, 2) <= 0) return false;
            var sr = vfxLive[vfxLive.Count - 1].sr;
            sr.transform.localScale = new Vector3(0.45f * OrthoBase / 6f / Mathf.Max(0.001f, sheet.cellW), d.magnitude / Mathf.Max(0.001f, sheet.f[0].bounds.size.y), 1);
            return true;
        }
        void UpdateVfx(float dt)
        {
            vfxStarts = 0;
            for (int i = vfxLive.Count - 1; i >= 0; i--)
            {
                var v = vfxLive[i]; v.t += dt;
                if (v.t < 0) { if (v.sr != null) v.sr.enabled = false; continue; }   // 닿기 전 — 숨김
                int fi = (int)(v.t * v.s.fps); if (v.sr != null && !v.sr.enabled) v.sr.enabled = true;
                bool endFrost = v.frostOwner != null && (v.frostOwner != sim.R || v.frostOwner.over);
                if (fi >= v.s.f.Length || v.sr == null || endFrost)
                {
                    UnbindFrost(v);
                    if (v.sr != null) { v.sr.enabled = false; vfxPool.Push(v); }
                    vfxLive.RemoveAt(i);
                    continue;
                }
                if (v.frostOwner != null) ShadeFrost(v);
                else v.sr.sprite = v.s.f[fi];
                if (v.fadeTail > 0) {
                    var c = v.baseTint;
                    c.a *= Mathf.Clamp01((v.s.f.Length / v.s.fps - v.t) / v.fadeTail);
                    v.sr.color = c;
                }
            }
            UpdateHarpTrails(dt);
            UpdateFlies(dt);
            V3Tick();
            V4Tick();
            UpdateLoops(dt);                                                         // 🎆 11-27 V5 보조 무기 반복 그림                                                                // 🎆 11-27 V4 드론 꼬리 · 분사                                                                // 🎆 11-27 V3 연쇄 · 관문 HP 줄 · 방어막                                                         // 🎆 11-27 V1b 냉동 · 분열탄 포탄
        }

        // ── 잔해 → 재질 · 크기 (DrawJunk 가 그릴 때 적어 둔다 · 부서진 뒤엔 목록에 없어서)
        struct VSeen { public float size; public byte mat; public bool gate; }
        readonly Dictionary<int, VSeen> vSeen = new Dictionary<int, VSeen>();
        SweepRun vSeenRun;
        static byte[] spcMat;
        /// <summary>0 금속 · 1 얼음 · 2 금</summary>
        static byte JunkMat(Junk d)
        {
            if (spcMat == null)
            {
                spcMat = new byte[SweepSim.Spc.Length];
                for (int i = 0; i < spcMat.Length; i++) { string a = SweepSim.Spc[i].art ?? ""; spcMat[i] = (byte)(a.Contains("ice") || a.Contains("comet") ? 1 : a.Contains("gold") || a.Contains("vault") ? 2 : 0); }
            }
            if (d.k == SweepSim.Vault || d.att == Att.Gold || d.sig == 2) return 2;   // 🌕 금고 · 황금 잔해 · 월면 금고
            if (d.att == Att.Ice || d.frz > 0 || d.sig == 6) return 1;              // ❄ 얼음 부착 · 언 것 · 고리 얼음 덩이
            return d.sp >= 0 && d.sp < spcMat.Length ? spcMat[d.sp] : (byte)0;      // 얼음 화물선 · 얼음 운반 로켓 · 고리 얼음 · 혜성 조각 · 금괴 캡슐 …
        }
        void SeeJunk(Junk d, float size)
        {
            vSeen[d.id] = new VSeen { size = size, mat = JunkMat(d), gate = d.sig == SweepSim.GateSig };
        }
        void SeeBegin()
        {
            if (sim.R != vSeenRun || vSeen.Count > 4000) { vSeenRun = sim.R; vSeen.Clear(); }
        }

        /// <summary>💥 잔해가 부서지는 그림 · 🛰 관문 붕괴. 1 재생 · 0 막힘 · -1 그림 없음</summary>
        int VfxBroke(Vector3 at, int id, int k, Att att)
        {
            if (!vSeen.TryGetValue(id, out var s))
            {   // 그려지기 전에 부서진 것 (같은 프레임에 생긴 조각 · 미룬 사건) — 종류로 셈
                s.size = (float)SweepSim.Types[k].r * JunkVis * 2.6f / PxPerUnit * KindVis[k] * 1.3f;
                s.mat = (byte)(k == SweepSim.Vault || att == Att.Gold ? 2 : att == Att.Ice ? 1 : 0);
                s.gate = id >= 0 && id == lateGateId;
            }
            { int pf = PopFx(at, s.size, k, att); if (pf > 0) return 1; }          // 🎆 11-27 V4 금고 · 연료통 · 기폭 장치 (돈 주머니는 부서짐 그림과 같이)
            if (s.gate)
            {
                float radius = Mathf.Max(42*EffectPixel, s.size*.54f);
                int effect = PlayVfx(VGate,at,radius*3.4f,147,0,4);
                SurfaceFlash(at,radius*1.7f,Amber2,1.4f,.46f);
                PixelBlastFront(at,radius*1.36f,Amber2);
                for(int i=0;i<6;i++)
                {
                    float a=i*2.4f;
                    Vector3 pos=at+new Vector3(Mathf.Cos(a),Mathf.Sin(a))*radius*(.33f+.12f*i);
                    PlayVfx(VBreak(0),pos,radius*(1.24f-.09f*i),148,i*67,3,null,i%2==0,.035f+.054f*i);
                }
                if(hud==null || !hud.reduceMotion) { hitStop=Mathf.Max(hitStop,.095f);shake=Mathf.Max(shake,.31f); }
                OrbitSfx.Play("boss_scrap_burst",.94f,.18f);
                Burst(at,new Color(1,.76f,.42f),28,8f);
                return effect;
            }
            if (k == SweepSim.Tank || att == Att.Det) return 1;                       // 💥 곧 폭발이 이어 터진다 — 부서짐 그림은 겹치기만
            bool big = k == SweepSim.Big || k == SweepSim.Vault;
            float bs = Mathf.Max(s.size * 2.4f, 0.75f * OrthoBase / 6f);              // 11-25 사진 판독 「잔해보다 작아 안 보인다」 — 1.6 → 2.4배 · 작은 조각은 바닥 크기
            return PlayVfx(VBreak(s.mat), at + new Vector3(0, -0.03f * bs, 0), bs, 112, 0, big ? 1 : 0, null, Random.value < 0.5f);   // 그림은 칸의 80%까지 · 아래로 살짝 치우침
        }

        /// <summary>🔫 포구 섬광 — 포구 끝에서 겨눈 쪽으로 (그림은 위로 퍼진다 → 각 -90°) · 같은 포대는 minGap 초에 한 번</summary>
        readonly float[] muzT = new float[10];
        bool MuzzleFx(int slot, Vector3 tip, float angRad, float size, Color tint, float minGap = 0.09f, VfxSheet sheet = null)
        {
            var s = sheet ?? VMuzzle; if (s == null) return false;
            slot = Mathf.Clamp(slot, 0, muzT.Length - 1);
            if (Time.time - muzT[slot] < minGap) return true;
            muzT[slot] = Time.time;
            if (TipOf(slot == 0 ? turFire : 9 + slot, out var tp, out var ta)) { tip = tp; angRad = ta; }   // 그린 포탑 끝에서
            PlayVfx(s, tip, size, 152, angRad * Mathf.Rad2Deg - 90f, 1, tint);
            return true;
        }

        // 🎆 그린 포탑의 포신 끝 — sim 포구 좌표는 화면 포탑과 어긋나 섬광이 위에 떴다 (11-25 사진 판독)
        //    11-27 포탑 그림은 원점이 가운데가 아니라 아래쪽(.meta spritePivot y 0.12~0.25)이다 → 원점에서 맨 위 불투명 줄까지 (그림 위 빈 줄 TopPad) × 시안 배율
        readonly Vector3[] tipPos = new Vector3[20]; readonly float[] tipAng = new float[20]; readonly int[] tipFrame = new int[20];
        static int TopPad(Sprite s)
        {   // 그림 맨 위 빈 줄 수 (11-27 포탑 png 를 읽어 잰 값 · 대부분 2~3)
            string n = s.texture != null ? s.texture.name : "";
            if (n.Contains("laser")) return 8;
            if (n.Contains("tesla") || n.Contains("s3_")) return 7;
            if (n.Contains("mag")) return 16;
            if (n.Contains("mine")) return 11;
            if (n.Contains("rail") || n.Contains("bolt")) return 8;
            return 3;
        }
        void TipSee(int i, Vector3 b, float ang, float wMock, Sprite s, bool tur2 = false)
        {
            if (i < 0 || i >= tipPos.Length || s == null) return;
            float pxW = Mathf.Max(1f, s.rect.width), along = (s.rect.height - s.pivot.y - (tur2 ? 3f : TopPad(s))) * wMock / pxW;   // 원점(받침) → 포신 끝 (시안 px)
            tipPos[i] = TAlong(b, ang, along); tipAng[i] = ang; tipFrame[i] = Time.frameCount;
        }
        bool TipOf(int i, out Vector3 p, out float ang) { p = default; ang = 0; if (i < 0 || i >= tipPos.Length || Time.frameCount - tipFrame[i] > 2) return false; p = tipPos[i]; ang = tipAng[i]; return true; }

        // 🏹 11-27 작살 꼬리 — 욘두 화살 머리를 따라 날아가는 반복 그림 (구간마다 2차 곡선 · HarpoonFx 의 붉은 꼬리 선과 같은 시각)
        //    그림은 원점(8,5)에서 아래로 늘어진다 → 아래가 진행 반대쪽이 되게 돌린다. 따로 8개 (VfxCap 과 별개)
        class HarpFlight { public readonly List<Vector3> a = new List<Vector3>(), c = new List<Vector3>(), b = new List<Vector3>(); public readonly List<float> t0 = new List<float>(), T = new List<float>(); public float age, size; public SpriteRenderer sr; }
        const int HarpTrailCap = 8;
        readonly List<HarpFlight> harpFlights = new List<HarpFlight>();
        readonly Stack<SpriteRenderer> harpTrailPool = new Stack<SpriteRenderer>();
        HarpFlight HarpFlightNew(float size)
        {
            if (VHarpTrail == null || harpFlights.Count >= HarpTrailCap) return null;
            var sr = harpTrailPool.Count > 0 ? harpTrailPool.Pop() : null;
            if (sr == null) { var go = new GameObject("harptrail"); go.transform.SetParent(transform); sr = go.AddComponent<SpriteRenderer>(); sr.sortingOrder = 116; }
            sr.enabled = false;
            var f = new HarpFlight { sr = sr, size = size }; harpFlights.Add(f); return f;
        }
        void UpdateHarpTrails(float dt)
        {
            var s = VHarpTrail;
            for (int i = harpFlights.Count - 1; i >= 0; i--)
            {
                var f = harpFlights[i]; f.age += dt;
                int k = 0; while (k < f.t0.Count && f.age >= f.t0[k] + f.T[k]) k++;
                if (s == null || k >= f.t0.Count || f.sr == null || sim.R == null || sim.R.over)
                {
                    if (f.sr != null) { f.sr.enabled = false; harpTrailPool.Push(f.sr); }
                    harpFlights.RemoveAt(i); continue;
                }
                float u = Mathf.Clamp01((f.age - f.t0[k]) / Mathf.Max(0.001f, f.T[k]));
                Vector3 a = f.a[k], c = f.c[k], b = f.b[k];
                var p = (1 - u) * (1 - u) * a + 2 * (1 - u) * u * c + u * u * b;
                if (PerspectiveOn) p.y += 0.22f * 4f * u * (1f - u);   // 임시값: 작살 포물선 높이 0.22 월드
                var tan = 2 * (1 - u) * (c - a) + 2 * u * (b - c);
                if (tan.sqrMagnitude < 1e-6f) tan = b - a;
                var sr = f.sr; sr.enabled = true;
                sr.sprite = s.f[(int)(f.age * s.fps) % s.f.Length];
                sr.transform.position = p; sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(tan.y, tan.x) * Mathf.Rad2Deg - 90f);   // 그림 위(+y)가 진행 쪽 → 늘어진 꼬리는 뒤로
                sr.transform.localScale = Vector3.one * f.size * (PerspectiveOn ? Mathf.Lerp(1.3f, DepthAt(b), u) : 1f) / Mathf.Max(0.001f, s.cellW);   // 임시값: 포구 1.3→목표 깊이
            }
        }

        // ⚡ 11-27 전격선 구체 — 반복 그림 (따로 12개 · 매 프레임 자리만 옮긴다 · 둥근 빛 대신)
        const int OrbViewCap = 12;
        readonly List<SpriteRenderer> orbViews = new List<SpriteRenderer>();
        void OrbViewAt(int i, Vector3 p, float size, float phase)
        {
            var s = VTeslaOrb; if (s == null) return;
            while (orbViews.Count <= i) { var go = new GameObject("orb"); go.transform.SetParent(transform); var nsr = go.AddComponent<SpriteRenderer>(); nsr.sortingOrder = 117; orbViews.Add(nsr); }
            var sr = orbViews[i]; sr.enabled = true;
            sr.sprite = s.f[(int)(Time.time * s.fps + phase) % s.f.Length];
            sr.transform.position = p; sr.transform.rotation = Quaternion.identity; sr.transform.localScale = Vector3.one * size / Mathf.Max(0.001f, s.cellW);
        }
        void OrbViewEnd(int from) { for (int i = from; i < orbViews.Count; i++) if (orbViews[i].enabled) orbViews[i].enabled = false; }
        /// <summary>에디터 사진용 — 날고 있는 작살 중 가장 많이 꺾인 수 (지나간 꺾이는 점 · 돌아오는 구간은 안 셈)</summary>
        public int TestHarpBends { get { int best = -1; foreach (var f in harpFlights) { int k = 0; while (k < f.t0.Count - 1 && f.age >= f.t0[k] + f.T[k]) k++; if (k < f.t0.Count - 1) best = Mathf.Max(best, k); } return best; } }

        // ── 에디터 사진용 (AspectTour RunOne) — 규칙은 안 건드리고 화면 사건만 흉내 낸다
        public float TestVfxAt = -1;
        public float TestVfxAge => TestVfxAt < 0 ? -1 : Time.time - TestVfxAt;
        /// <summary>0 잔해 여럿(금속 · 얼음 · 금) · 1 관문 붕괴 · 2 폭발 탱크 폭발</summary>
        public void TestVfx(int what)
        {
            if (sim == null || sim.R == null) return;
            TestVfxAt = Time.time;
            var picks = new List<Junk>(); var c = new Vector2(480, 300);
            var all = new List<Junk>(); foreach (var d in sim.R.junk) if (!d.dead && d.sig != SweepSim.GateSig) all.Add(d);
            all.Sort((a, b) => ((a.x - c.x) * (a.x - c.x) + (a.y - c.y) * (a.y - c.y)).CompareTo((b.x - c.x) * (b.x - c.x) + (b.y - c.y) * (b.y - c.y)));
            if (what == 0)
            {
                for (int i = 0; i < all.Count && picks.Count < 9; i++) if (all[i].k != SweepSim.Tank && all[i].att != Att.Det) picks.Add(all[i]);
                for (int i = 0; i < picks.Count; i++)
                {
                    var d = picks[i]; int mat = i % 3;                                       // 금속 · 얼음 · 금 번갈아
                    if (vSeen.TryGetValue(d.id, out var s)) { s.mat = (byte)mat; vSeen[d.id] = s; }
                    PlayEv(new SwEvent { kind = SwEv.Broke, x = d.x, y = d.y, v = d.id + 1, k = d.k * 100 + (mat == 1 ? (int)Att.Ice : mat == 2 ? (int)Att.Gold : 0) });
                }
            }
            else if (what == 1)
            {
                Junk gd = null; foreach (var d in sim.R.junk) if (!d.dead && d.sig == SweepSim.GateSig) gd = d;
                var at = gd != null ? PxToWorld(gd.x, gd.y) : PxToWorld(480, 260);
                float sz = gd != null && vSeen.TryGetValue(gd.id, out var s) ? s.size : GateVisHalf * 2f;
                if (sz < 0.5f) sz = 3f * OrthoBase / 6f;
                PlayVfx(VGate, at, sz * 1.8f, 118, 0, 3);
                flash = Mathf.Max(flash, 0.8f); shake = Mathf.Max(shake, 0.3f);           // 관문 붕괴 띠(Act)와 같은 번쩍 — 띠 글자는 안 띄운다
                Burst(at, JunkColor(SweepSim.Big), 14, 6f); Burst(at, new Color(1f, 0.75f, 0.45f), 24, 9f); OrbitSfx.Play("break", 0.7f, 0.03f);
            }
            else
            {
                var d = all.Count > 0 ? all[0] : null;
                PlayEv(new SwEvent { kind = SwEv.Blast, x = d != null ? d.x : 480, y = d != null ? d.y : 300, v = SweepSim.TankR * sim.RadK, k = 2 });
            }
        }
    }
}
