using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎆 11-27 V4 — 전탄(가득 · 착탄) · 드론(꼬리 · 집기) · 운석 착탄 · 보급 셔틀 · 예인선 분사 · 금고 · 연료통 · 돈 주머니 · 기폭 장치 터짐
    //    그림이 없으면 옛 효과 그대로
    public partial class SweepGame
    {
        static VfxSheet VVolleyReady => Sheet("vfx_volley_ready", 14);
        static VfxSheet VVolleyHit => Sheet("vfx_volley_hit", 14);
        static VfxSheet VDroneTrail => Sheet("vfx_drone_trail", 14, true);
        static VfxSheet VDroneGrab => Sheet("vfx_drone_grab", 14);
        static VfxSheet VMeteorHit => Sheet("vfx_meteor_hit", 14);
        static VfxSheet VThrust => Sheet("vfx_thrust", 14, true);
        static VfxSheet VVaultOpen => Sheet("vfx_vault_open", 14);
        static VfxSheet VFuelPop => Sheet("vfx_fuel_pop", 14);
        static VfxSheet VPouchPop => Sheet("vfx_pouch_pop", 14);
        static VfxSheet VDetPop => Sheet("vfx_det_pop", 14);
        public float TestV4At = -1;                                                  // 에디터 사진용 — 마지막 V4 그림 시각

        // ── 🚀 전탄
        void VolleyReadyFx()
        {
            Vector3 tip = PxToWorld(sim.ShipX, sim.ShipY); float ang = Mathf.PI / 2; if (TipOf(turFire, out var tp, out var ta)) { tip = tp; ang = ta; }
            if (PlayVfx(VVolleyReady, tip, 96f * SP * 1.6f, 153, 0, 3) > 0) TestV4At = Time.time;
        }
        float volleyHitT;
        void VolleyHitFx(Vector3 at)
        {
            if (Time.time - volleyHitT < 0.03f) return; volleyHitT = Time.time;
            if (PlayVfx(VVolleyHit, at, 64f * SP * 2.4f, 117, Random.Range(0, 4) * 90f, 1) > 0) TestV4At = Time.time;
        }

        // ── 🤖 드론 꼬리 — 드론마다 반복 그림 (원점 = 드론 쪽 · 꼬리는 +x → 진행 반대로) · 따로 12개
        const int DroneTrailCap = 12;
        readonly List<SpriteRenderer> dTrailViews = new List<SpriteRenderer>();
        readonly List<Vector3> dPrev = new List<Vector3>(); readonly List<Vector3> dDir = new List<Vector3>();
        /// <summary>그렸으면 true</summary>
        bool DroneTrails()
        {
            var s = VDroneTrail; int n = 0;
            if (s != null && sim.R != null && !sim.R.over)
                foreach (var dr in sim.R.drones)
                {
                    if (n >= DroneTrailCap) break;
                    while (dTrailViews.Count <= n) { var go = new GameObject("dtrail"); go.transform.SetParent(transform); var nsr = go.AddComponent<SpriteRenderer>(); nsr.sortingOrder = 59; dTrailViews.Add(nsr); dPrev.Add(Vector3.zero); dDir.Add(Vector3.right); }
                    var p = PxToWorld(dr.x, dr.y); var mv = p - dPrev[n]; dPrev[n] = p;
                    if (mv.sqrMagnitude > 1e-6f && mv.sqrMagnitude < 1f) dDir[n] = Vector3.Lerp(dDir[n], mv.normalized, 0.35f).normalized;
                    var sr = dTrailViews[n]; sr.enabled = true;
                    sr.sprite = s.f[(int)(Time.time * s.fps + n * 3) % s.f.Length];
                    sr.transform.position = p;
                    sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-dDir[n].y, -dDir[n].x) * Mathf.Rad2Deg);   // 꼬리(+x)가 진행 반대쪽
                    sr.transform.localScale = Vector3.one * 64f * SP * 1.1f / Mathf.Max(0.001f, s.cellW);
                    n++;
                }
            for (int i = n; i < dTrailViews.Count; i++) if (dTrailViews[i].enabled) dTrailViews[i].enabled = false;
            return s != null;
        }
        void DroneGrabFx(Vector3 at) { if (PlayVfx(VDroneGrab, at, 40f * SP * 1.6f, 117, 0, 0) > 0) TestV4At = Time.time; }

        // ── ☄ 운석 착탄
        /// <summary>그렸으면 true (없으면 옛 폭발 그림)</summary>
        bool MeteorHitFx(Vector3 at) { int r = PlayVfx(VMeteorHit, at, 192f * SP * 1.4f, 118, 0, 3); if (r > 0) TestV4At = Time.time; return r >= 0; }

        // ── 🛸 보급 셔틀 · 예인선 분사 — HUD 가 그림을 그릴 때 sim 좌표 · 속도로 알려 준다 (그 프레임에만 켜짐) · 따로 4개
        readonly List<SpriteRenderer> thrustViews = new List<SpriteRenderer>(); readonly List<int> thrustFrame = new List<int>(); int thrustN, thrustAt = -1;
        /// <summary>HUD(EventActors · Repaint 때)가 부른다 — p = 그림 가운데(sim px) · v = 진행(sim px/초) · size = 그림 폭(sim px)</summary>
        public void ThrustAt(Vector2 p, Vector2 v, float size)
        {
            var s = VThrust; if (s == null || v.sqrMagnitude < 1e-4f) return;
            if (thrustAt != Time.frameCount) { thrustAt = Time.frameCount; thrustN = 0; }
            if (thrustN >= 4) return;
            while (thrustViews.Count <= thrustN) { var go = new GameObject("thrust"); go.transform.SetParent(transform); var nsr = go.AddComponent<SpriteRenderer>(); nsr.sortingOrder = 120; thrustViews.Add(nsr); thrustFrame.Add(-9); }
            var dir = v.normalized; var back = p - dir * size * 0.42f;                  // 그림 뒤 끝 (엔진)
            var wd = new Vector3(dir.x, -dir.y, 0);                                     // sim y 는 아래로
            var sr = thrustViews[thrustN]; thrustFrame[thrustN] = Time.frameCount; thrustN++;
            sr.enabled = true; sr.sprite = s.f[(int)(Time.time * s.fps) % s.f.Length];
            sr.transform.position = PxToWorld(back.x, back.y);
            sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(wd.y, wd.x) * Mathf.Rad2Deg - 90f);   // 그림 위(+y) = 진행 · 분사(-y)는 뒤로
            sr.transform.localScale = Vector3.one * Mathf.Max(32f * SP, size * 0.45f / PxPerUnit) / Mathf.Max(0.001f, s.cellW);
            TestV4At = Time.time;
        }
        void ThrustEnd() { for (int i = 0; i < thrustViews.Count; i++) if (thrustViews[i].enabled && Time.frameCount - thrustFrame[i] > 2) thrustViews[i].enabled = false; }

        // ── 💰 금고 · 연료통 · 돈 주머니 · 기폭 장치 — VfxBroke 가 먼저 묻는다. 1 = 그렸다 (부서짐 그림은 안 씀) · 0 = 같이 그림 · -1 = 해당 없음
        int PopFx(Vector3 at, float size, int k, Att att)
        {
            float bs = Mathf.Max(size * 2.4f, 0.75f * OrthoBase / 6f) * 1.4f;   // 11-27 판독 「팝이 작음」 1.4배
            if (k == SweepSim.Vault && VVaultOpen != null) { PlayVfx(VVaultOpen, at, Mathf.Max(bs, 96f * SP * 1.3f), 113, 0, 2); TestV4At = Time.time; return 1; }
            if (k == SweepSim.Tank && VFuelPop != null) { PlayVfx(VFuelPop, at, Mathf.Max(bs, 64f * SP * 1.3f), 113, 0, 1); TestV4At = Time.time; return 1; }   // 뒤 폭발은 그대로
            if (att == Att.Det && VDetPop != null) { PlayVfx(VDetPop, at, Mathf.Max(bs * 0.8f, 64f * SP * 1.3f), 113, 0, 1); TestV4At = Time.time; return 1; }
            if (att == Att.Pouch && VPouchPop != null) { PlayVfx(VPouchPop, at + new Vector3(0, 0.1f * bs, 0), 48f * SP * 2.1f, 114, 0, 1); TestV4At = Time.time; return 0; }
            return -1;
        }

        /// <summary>매 프레임 (UpdateVfx 에서)</summary>
        void V4Tick() { DroneTrails(); ThrustEnd(); }

        /// <summary>에디터 사진용 (AspectTour) — 0 전탄 착탄 비 · 1 금고 · 연료통 · 주머니 · 기폭 섞어 터짐 (화면 사건만)</summary>
        public void TestV4(int what)
        {
            if (sim == null || sim.R == null) return;
            if (what == 2) { PlayEv(new SwEvent { kind = SwEv.Meteor, x = 500, y = 250 }); return; }   // 운석 — 0.28초 뒤 착탄 (TestV4At 은 그때)
            if (what == 0) { VolleyReadyFx(); for (int i = 0; i < 9; i++) { volleyHitT = -1; PlayVfx(VVolleyHit, PxToWorld(400 + i * 22 + Random.Range(-10, 10), 230 + Random.Range(-40, 40)), 64f * SP * 2.4f, 117, Random.Range(0, 4) * 90f, 1, null, false, 0.025f * i); } }
            else
            {
                float sz = 0.35f * OrthoBase / 6f;
                PopFx(PxToWorld(380, 230), sz * 1.6f, SweepSim.Vault, Att.None); PopFx(PxToWorld(470, 200), sz, SweepSim.Tank, Att.None);
                PopFx(PxToWorld(560, 240), sz, SweepSim.Chip, Att.Det); PopFx(PxToWorld(470, 280), sz, SweepSim.Chip, Att.Pouch);
            }
            TestV4At = Time.time;
        }
    }
}
