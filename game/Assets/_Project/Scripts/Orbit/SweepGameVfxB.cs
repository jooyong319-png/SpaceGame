using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎆 11-27 V1b 주포 넷 — 미사일선 · 냉동선 · 분열탄선 · 레이저선 (PixelLab 10종 · Resources/vfx · 원점 = meta.anchor · fps 14)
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
        static VfxSheet VLaserCharge => Sheet("vfx_laser_charge", 14);
        static VfxSheet VLaserBurst => Sheet("vfx_laser_burst", 14);

        /// <summary>V1b 배 포구 그림 (MainFire 가 묻는다) — 칸 폭 시안 px. 없으면 null</summary>
        static VfxSheet MainFireB(int ship, out float wMock)
        {
            wMock = 64;
            switch (ship) { case 4: return VMissileFire; case 5: return VFrostFire; case 6: return VClusFire; }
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
                var tan = 2 * (1 - u) * (f.c - f.a) + 2 * u * (f.b - f.c); if (tan.sqrMagnitude < 1e-6f) tan = f.b - f.a;
                var sr = f.sr; sr.enabled = true; sr.sprite = f.s.f[(int)(f.t * f.s.fps) % f.s.f.Length];
                sr.transform.position = p;
                sr.transform.rotation = Quaternion.Euler(0, 0, f.spin ? f.t * 540f : Mathf.Atan2(tan.y, tan.x) * Mathf.Rad2Deg - 90f);   // 그림 위(+y)가 나는 쪽
                sr.transform.localScale = Vector3.one * f.size / Mathf.Max(0.001f, f.s.cellW);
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
                    sr.transform.localScale = Vector3.one * 16f * TK * 1.1f / Mathf.Max(0.001f, s.cellW);
                    n++;
                }
            for (int i = n; i < mTrailViews.Count; i++) if (mTrailViews[i].enabled) mTrailViews[i].enabled = false;
            return s != null;
        }

        // ── 🔴 레이저선 충전 — 포구에 충전 그림 (충전 0 → 1 에 맞춰 10장) · 한 장만
        SpriteRenderer lzChargeView;
        /// <summary>충전 그림을 그렸으면 true (둥근 빛 대신). c &lt; 0 이면 끈다</summary>
        bool LzChargeAt(Vector3 m, float ang, float c)
        {
            var s = VLaserCharge;
            if (s == null || c < 0) { if (lzChargeView != null) lzChargeView.enabled = false; return s != null; }
            if (lzChargeView == null) { var go = new GameObject("lzcharge"); go.transform.SetParent(transform); lzChargeView = go.AddComponent<SpriteRenderer>(); lzChargeView.sortingOrder = 152; }
            if (TipOf(turFire, out var tp, out var ta)) { m = tp; ang = ta; }                // 그린 포신 끝에서
            int fi = Mathf.Clamp((int)(c * s.f.Length), 0, s.f.Length - 1);
            var sr = lzChargeView; sr.enabled = true; sr.sprite = s.f[fi];
            sr.transform.position = m; sr.transform.rotation = Quaternion.Euler(0, 0, ang * Mathf.Rad2Deg - 90f);
            sr.transform.localScale = Vector3.one * 64f * TK * 1.2f / Mathf.Max(0.001f, s.cellW);
            return true;
        }
    }
}
