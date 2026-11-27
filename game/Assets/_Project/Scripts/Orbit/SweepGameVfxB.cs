using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎆 11-27 V1b 주포 셋 — 미사일선 · 냉동선 · 분열탄선 (PixelLab 8종 · Resources/vfx · 원점 = meta.anchor · fps 14)
    //    발사 = 포신 끝(TipOf) · 날아감 = 나는 그림(따로 상한) · 맞음 = PlayVfx (VfxCap 공용 상한). 그림이 없으면 옛 효과 그대로
    public partial class SweepGame
    {
        static VfxSheet VMissileFire => Sheet("vfx_missile_fire", 14);
        static VfxSheet VMissileTrail => Sheet("vfx_missile_trail", 14, true);
        static VfxSheet VFrostFire => Sheet("vfx_frost_fire", 14);
        static VfxSheet VFrostShell => Sheet("vfx_frost_shell", 14, true);
        static VfxSheet VFrostHit => Sheet("vfx_frost_hit", 14);
        static VfxSheet VClusFire => Sheet("vfx_cluster_fire", 14);
        static VfxSheet VClusShell => Sheet("vfx_cluster_shell", 14, true);
        static VfxSheet VClusSplit => Sheet("vfx_cluster_split", 14);

        /// <summary>V1b 배 포구 그림 (MainFire 가 묻는다) — 칸 폭 시안 px. 없으면 null</summary>
        static VfxSheet MainFireB(int ship, out float wMock)
        {
            wMock = 64;
            switch (ship) { case SweepSim.MissileShip: return VMissileFire; }
            return null;
        }

        // ── 날아가는 그림 (냉동 포탄 · 분열탄 포탄) — 따로 16개 · 직선 또는 휘는 길 · 머리가 나는 쪽
        class VFly { public SpriteRenderer sr; public VfxSheet s; public Vector3 a, c, b; public float t, delay, dur, size; public bool spin; }
        const int VFlyCap = 16;
        readonly List<VFly> vFlies = new List<VFly>();
        readonly Stack<SpriteRenderer> vFlyPool = new Stack<SpriteRenderer>();
        bool FlyVfx(VfxSheet s, Vector3 a, Vector3 c, Vector3 b, float size, float dur, float delay = 0, bool spin = false)
        {
            if (s == null) return false;
            if (vFlies.Count >= VFlyCap) { var o = vFlies[0]; if (o.sr != null) { o.sr.enabled = false; vFlyPool.Push(o.sr); } vFlies.RemoveAt(0); }
            var sr = vFlyPool.Count > 0 ? vFlyPool.Pop() : null;
            if (sr == null) { var go = new GameObject("vfly"); go.transform.SetParent(transform); sr = go.AddComponent<SpriteRenderer>(); sr.sortingOrder = 116; }
            sr.enabled = false;
            vFlies.Add(new VFly { sr = sr, s = s, a = a, c = c, b = b, size = size, dur = Mathf.Max(0.02f, dur), delay = delay, spin = spin });
            return true;
        }
        void UpdateFlies(float dt)
        {
            for (int i = vFlies.Count - 1; i >= 0; i--)
            {
                var f = vFlies[i]; f.t += dt; float lt = f.t - f.delay;
                if (lt >= f.dur || f.sr == null || sim.R == null || sim.R.over) { if (f.sr != null) { f.sr.enabled = false; vFlyPool.Push(f.sr); } vFlies.RemoveAt(i); continue; }
                if (lt < 0) { f.sr.enabled = false; continue; }
                float u = lt / f.dur;
                var p = (1 - u) * (1 - u) * f.a + 2 * (1 - u) * u * f.c + u * u * f.b;
                if (PerspectiveOn) p.y += 0.25f * 4f * u * (1f - u);   // 임시값: 분열·미사일 포탄 포물선 높이 0.25 월드
                var tan = 2 * (1 - u) * (f.c - f.a) + 2 * u * (f.b - f.c); if (tan.sqrMagnitude < 1e-6f) tan = f.b - f.a;
                var sr = f.sr; sr.enabled = true; sr.sprite = f.s.f[(int)(f.t * f.s.fps) % f.s.f.Length];
                sr.transform.position = p;
                sr.transform.rotation = Quaternion.Euler(0, 0, f.spin ? f.t * 540f : Mathf.Atan2(tan.y, tan.x) * Mathf.Rad2Deg - 90f);   // 그림 위(+y)가 나는 쪽
                sr.transform.localScale = Vector3.one * f.size * (PerspectiveOn ? Mathf.Lerp(1.3f, DepthAt(f.b), u) : 1f) / Mathf.Max(0.001f, f.s.cellW);   // 임시값: 포구 1.3→목표 깊이
            }
        }

        // ── 🚀 미사일 꼬리 — sim 미사일마다 반복 그림 (원점 = 몸통 쪽 · 꼬리는 진행 반대로) · 따로 16개
        const int MissileTrailCap = 16;
        readonly List<SpriteRenderer> mTrailViews = new List<SpriteRenderer>();
        /// <summary>그렸으면 true — 둥근 빛 머리 · 연기 대신</summary>
        bool MissileTrails()
        {
            var s = VMissileTrail; int n = 0;
            if (s != null && sim.R != null && !sim.R.over)
                foreach (var m in sim.R.missiles)
                {
                    if (n >= MissileTrailCap) break;
                    while (mTrailViews.Count <= n) { var go = new GameObject("mtrail"); go.transform.SetParent(transform); var nsr = go.AddComponent<SpriteRenderer>(); nsr.sortingOrder = 116; mTrailViews.Add(nsr); }
                    var sr = mTrailViews[n]; sr.enabled = true;
                    sr.sprite = s.f[(int)(Time.time * s.fps + n * 2) % s.f.Length];
                    float vx = (float)m.vx, vy = -(float)m.vy; if (vx * vx + vy * vy < 1e-6f) vy = 1;
                    sr.transform.position = PxToWorld(m.x, m.y);
                    sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(vy, vx) * Mathf.Rad2Deg - 90f);
                    sr.transform.localScale = Vector3.one * 16f * TK * 2.0f * (PerspectiveOn ? DepthAt(m.y) : 1f) / Mathf.Max(0.001f, s.cellW);   // 임시값: 미사일 깊이 배율
                    n++;
                }
            for (int i = n; i < mTrailViews.Count; i++) if (mTrailViews[i].enabled) mTrailViews[i].enabled = false;
            return s != null;
        }

        // ── ✨ 11-27 V2 각성 6종 — 켜짐(포탑 위로) · 작살 폭우 · 뇌운 핵 · 포화 발사 · 절대영도 · 파쇄 성운 (시트는 json 칸 좌표대로 · 열 수 상관없음)
        static VfxSheet VAwkOn => Sheet("vfx_awk_on", 14);
        static VfxSheet VAwkHarpoon => Sheet("vfx_awk_harpoon", 14);
        static VfxSheet VAwkTesla => Sheet("vfx_awk_tesla", 14);
        static VfxSheet VAwkMissile => Sheet("vfx_awk_missile", 14);
        static VfxSheet VAwkFrost => Sheet("vfx_awk_frost", 14);
        static VfxSheet VAwkCluster => Sheet("vfx_awk_cluster", 14);
        public float TestAwkAt = -1;                                                 // 에디터 사진용 — 배 각성 그림이 막 나온 시각 (켜짐은 TestAwkOnAt)
        public float TestAwkOnAt = -1;
        void AwakeFx(SwEvent e, Vector3 at)
        {
            Vector3 tip = at; float ang = Mathf.PI / 2; if (TipOf(turFire, out var tp, out var ta)) { tip = tp; ang = ta; }
            float big(float rPx) => Mathf.Max(rPx * 2f / PxPerUnit / 0.8f, 1.6f * OrthoBase / 6f);   // 그림 폭의 80% = 범위 지름
            switch (e.k)
            {
                case 0: PlayVfx(VAwkOn, tip, 128f * TK * 1.3f, 153, ang * Mathf.Rad2Deg - 90f, 3); TestAwkOnAt = Time.time; shake = Mathf.Max(shake, 0.15f); OrbitSfx.Play("unit", 0.7f); return;
                case SweepSim.HarpoonShip:
                {
                    int active = 0; foreach (var f in vFlies) if (f.s == VAwkHarpoon) active++;
                    if (active >= 10) break;
                    float index = (float)e.v;
                    float delay = index * 0.055f, duration = 0.31f + index * 0.025f;
                    float top = cam.transform.position.y + cam.orthographicSize + 1.2f;
                    var start = new Vector3(at.x + (index - 2.5f) * 0.78f + (index % 2 < 1 ? -0.35f : 0.35f), top + index * 0.16f, 0);
                    var control = Vector3.Lerp(start, at, 0.52f) + new Vector3((index - 2.5f) * 0.15f, 0, 0);
                    FlyVfx(VAwkHarpoon, start, control, at, 52f * TK, duration, delay);
                    PlayVfx(VHarpHit, at, 1.2f * OrthoBase / 6f, 119, index * 37f, 2, null, false, delay + duration);
                    break;
                }
                case 102: PlayVfx(VTeslaHit, at, Mathf.Min(Mathf.Max((float)e.v * 2f / PxPerUnit / 0.93f, 1.6f * OrthoBase / 6f), 1.4f * OrthoBase) * 0.85f, 118, 0, 3, new Color(0.8f, 0.92f, 1f)); break;   // 11-27 판독 「가운데 흰 둥근 덩어리」 — 0.85배 · 옅은 하늘색   // 11-27 판독 「번개 가지 잘림」 — 화면 높이 70% 까지 (그림 2~5장째는 칸 테두리에 닿아 잘려 있음)
                case SweepSim.TwinShip: PlayVfx(VMuzzle, tip, 90f * TK, 153, ang * Mathf.Rad2Deg - 90f, 3); break;
                case SweepSim.WaveShip: WaveRingFx(at, 1.8f * OrthoBase / 6f); break;
                case SweepSim.MissileShip: PlayVfx(VAwkMissile, tip, 128f * TK * 1.5f, 153, ang * Mathf.Rad2Deg - 90f, 3); break;   // 포구
                case 105: PlayVfx(VFrostHit, at, Mathf.Min(big((float)e.v) * 0.8f, 1.4f * OrthoBase), 118, 0, 3); break;   // 11-27 판독 — 20% 줄이고 화면 높이 70% 까지
                case 106: PlayVfx(VClusSplit, at, big((float)e.v), 118, 0, 3); break;
            }
            TestAwkAt = Time.time;
        }
    }
}
