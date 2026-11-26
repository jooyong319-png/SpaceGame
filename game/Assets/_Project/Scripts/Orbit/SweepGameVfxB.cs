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
            AwkLaserTick(dt);                                                        // ✨ 천공광 빛 기둥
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
                    sr.transform.localScale = Vector3.one * 16f * TK * 2.0f / Mathf.Max(0.001f, s.cellW);   // 11-27 판독 「지구 위에서 가늘어 안 보임」 1.1 → 2.0배
                    n++;
                }
            for (int i = n; i < mTrailViews.Count; i++) if (mTrailViews[i].enabled) mTrailViews[i].enabled = false;
            return s != null;
        }

        // ── ✨ 11-27 V2 각성 7종 — 켜짐(포탑 위로) · 작살 폭우 · 뇌운 핵 · 포화 발사 · 절대영도 · 파쇄 성운 · 천공광 (시트는 json 칸 좌표대로 · 열 수 상관없음)
        static VfxSheet VAwkOn => Sheet("vfx_awk_on", 14);
        static VfxSheet VAwkHarpoon => Sheet("vfx_awk_harpoon", 14);
        static VfxSheet VAwkTesla => Sheet("vfx_awk_tesla", 14);
        static VfxSheet VAwkMissile => Sheet("vfx_awk_missile", 14);
        static VfxSheet VAwkFrost => Sheet("vfx_awk_frost", 14);
        static VfxSheet VAwkCluster => Sheet("vfx_awk_cluster", 14);
        static VfxSheet VAwkLaser => Sheet("vfx_awk_laser", 14);
        public float TestAwkAt = -1;                                                 // 에디터 사진용 — 배 각성 그림이 막 나온 시각 (켜짐은 TestAwkOnAt)
        public float TestAwkOnAt = -1;
        void AwakeFx(SwEvent e, Vector3 at)
        {
            Vector3 tip = at; float ang = Mathf.PI / 2; if (TipOf(turFire, out var tp, out var ta)) { tip = tp; ang = ta; }
            float big(float rPx) => Mathf.Max(rPx * 2f / PxPerUnit / 0.8f, 1.6f * OrthoBase / 6f);   // 그림 폭의 80% = 범위 지름
            switch (e.k)
            {
                case 0: PlayVfx(VAwkOn, tip, 128f * TK * 1.3f, 153, ang * Mathf.Rad2Deg - 90f, 3); TestAwkOnAt = Time.time; shake = Mathf.Max(shake, 0.15f); OrbitSfx.Play("unit", 0.7f); return;
                case 2: PlayVfx(VAwkHarpoon, at, 128f * TK * 1.2f, 118, 0, 2, null, false, 0.06f * (float)e.v); break;   // 떨어지는 자리 기준 (원점 = 아래 끝) · 차례로
                case 3: PlayVfx(VAwkTesla, at, Mathf.Min(Mathf.Max((float)e.v * 2f / PxPerUnit / 0.93f, 1.6f * OrthoBase / 6f), 1.4f * OrthoBase) * 0.85f, 118, 0, 3, new Color(0.8f, 0.92f, 1f)); break;   // 11-27 판독 「가운데 흰 둥근 덩어리」 — 0.85배 · 옅은 하늘색   // 11-27 판독 「번개 가지 잘림」 — 화면 높이 70% 까지 (그림 2~5장째는 칸 테두리에 닿아 잘려 있음)
                case 4: PlayVfx(VAwkMissile, tip, 128f * TK * 1.5f, 153, ang * Mathf.Rad2Deg - 90f, 3); break;   // 포구
                case 5: PlayVfx(VAwkFrost, at, Mathf.Min(big((float)e.v) * 0.8f, 1.4f * OrthoBase), 118, 0, 3); break;   // 11-27 판독 — 20% 줄이고 화면 높이 70% 까지
                case 6: PlayVfx(VAwkCluster, at, big((float)e.v), 118, 0, 3); break;
                case 7: AwkLaserStart((float)e.v * 2f / PxPerUnit); break;
            }
            TestAwkAt = Time.time;
        }
        // 천공광 빛 기둥 — 11-27 판독 「세로줄 묶음 · 위에서 평평하게 끊김 · 금빛 빔과 어긋남」 → 실제 각성 빔을 따라 포신 끝 → 닿은 끝까지 한 줄기
        //    원점 = 아래 끝(포신 끝) · 길이만 빔에 맞추고 가로는 길이 배율의 0.6~1.4배 안에서 판정 폭에 맞춤 (많이 늘리면 줄무늬) · 끝은 각진 네 갈래 섬광
        //    8장 한 번 → 빔이 남아 있는 동안 3~6장 반복
        SpriteRenderer awkLzView; float awkLzT = -1, awkLzW, awkLzTip;
        void AwkLaserStart(float w)
        {
            if (VAwkLaser == null) return;
            if (awkLzView == null) { var go = new GameObject("awklaser"); go.transform.SetParent(transform); awkLzView = go.AddComponent<SpriteRenderer>(); awkLzView.sortingOrder = 119; }
            awkLzT = 0; awkLzW = w; awkLzTip = 0;
        }
        void AwkLaserTick(float dt)
        {
            var s = VAwkLaser; if (awkLzView == null) return;
            var r = sim.R;
            if (s == null || awkLzT < 0 || r == null || r.over || sim.Ship != SweepSim.LaserShip) { awkLzView.enabled = false; awkLzT = -1; return; }
            awkLzT += dt; int fi = (int)(awkLzT * s.fps);
            if (fi >= s.f.Length) { if (r.lzAwkT <= 0 || !sim.LzBeaming) { awkLzView.enabled = false; awkLzT = -1; return; } fi = 3 + (fi - s.f.Length) % 4; }
            LzEnds(out var m, out var far);
            float rk = Mathf.Clamp01((float)(sim.LzReach / SweepSim.LzLen)); if (rk < 0.999f) far = m + (far - m) * Mathf.Max(0.06f, rk);
            if (TipOf(turFire, out var tp, out _)) m = tp;                          // 그린 포신 끝에서
            var d = far - m; float len = Mathf.Max(0.3f, d.magnitude);
            var sp = s.f[fi]; float cw = Mathf.Max(0.001f, sp.rect.width / 100f), ch = Mathf.Max(0.001f, sp.rect.height / 100f), ys = len / ch;
            float xs = Mathf.Clamp(Mathf.Max(awkLzW, 0.3f) / cw, 0.6f * ys, 1.4f * ys);
            awkLzView.enabled = true; awkLzView.sprite = sp; awkLzView.transform.position = m;
            awkLzView.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
            awkLzView.transform.localScale = new Vector3(xs, ys, 1);
            awkLzTip -= dt;
            if (awkLzTip <= 0) { awkLzTip = 0.12f; EnsureOrbArt(); if (orbFlash != null) { PlaySeq(orbFlash, far, 1.3f * OrthoBase / 6f, 0.14f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 120); PlaySeq(orbFlash, m, 1.1f * OrthoBase / 6f, 0.14f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f, 120); } }   // 끝 — 각진 네 갈래 섬광 (11-27 판독: 아래 끝도 일직선으로 잘림 → 포신 끝에도)   // 끝 — 각진 네 갈래 섬광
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
