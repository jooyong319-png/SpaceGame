using System.Collections.Generic;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🎆 11-27 V5 보조 무기 8종 — 포대 포구(포신 끝) · 맞는 자리 · 끄는 동안 반복 그림 · 레일건 관통 줄 (궤도 포격은 SweepGameOrb.cs)
    //    그림이 없으면 옛 효과 그대로
    public partial class SweepGame
    {
        static VfxSheet VW(string n, bool loop = false) => Sheet("vfx_w_" + n, 14, loop);
        /// <summary>보조 무기 포구 그림 — 칸 폭(시안 px) · 없으면 null (기뢰 · 궤도 포격은 없음)</summary>
        static VfxSheet WFire(int w, out float wMock)
        {
            wMock = 48;
            switch (w) { case 1: return VW("laser_fire"); case 2: return VW("bolt_fire"); case 3: return VW("vac_fire"); case 5: return VW("frz_fire"); case 6: return VW("clus_fire"); case 7: return VW("mag_fire"); case 8: wMock = 64; return VW("rail_fire"); }
            return null;
        }
        static VfxSheet VWLaserHit => VW("laser_hit", true);
        static VfxSheet VWBoltHit => VW("bolt_hit");
        static VfxSheet VWVacPull => VW("vac_pull", true);
        static VfxSheet VWMineArm => VW("mine_arm", true);
        static VfxSheet VWFrzHit => VW("frz_hit", true);
        static VfxSheet VWMagPull => VW("mag_pull", true);
        static VfxSheet VWRailLine => VW("rail_line");
        public float TestV5At = -1;
        /// <summary>🎆 11-27 V6 — HUD(IMGUI) 재생기용 시트 칸 (json 칸 좌표대로 · 없으면 null)</summary>
        public static Sprite[] UiFrames(string n) { var s = Sheet(n, 14); return s != null ? s.f : null; }

        // ── 이어지는 반복 그림 (레이저 · 냉동 빔 닿는 자리 · 진공 · 자석 끄는 동안) — 이름마다 하나 · 다시 부르면 자리 옮기고 늘림 · 따로 8개
        class TLoop { public SpriteRenderer sr; public VfxSheet s; public Vector3 at; public float t, until, size, rot, sy = -1; }
        readonly Dictionary<string, TLoop> tLoops = new Dictionary<string, TLoop>();
        /// <summary>그렸으면 true</summary>
        bool LoopFx(string key, VfxSheet s, Vector3 at, float size, float dur, int order, float rot = 0, float sy = -1)
        {
            if (s == null) return false;
            if (!tLoops.TryGetValue(key, out var L))
            {
                if (tLoops.Count >= 8) return false;
                var go = new GameObject("tloop_" + key); go.transform.SetParent(transform); var sr = go.AddComponent<SpriteRenderer>();
                L = new TLoop { sr = sr }; tLoops[key] = L;
            }
            if (L.s != s || Time.time > L.until) L.t = 0;
            L.s = s; L.at = at; L.size = size; L.rot = rot; L.sy = sy; L.until = Time.time + dur; L.sr.sortingOrder = order;
            TestV5At = Time.time;
            return true;
        }
        void UpdateLoops(float dt)
        {
            foreach (var L in tLoops.Values)
            {
                if (L.s == null || Time.time > L.until || sim.R == null || sim.R.over) { if (L.sr.enabled) L.sr.enabled = false; continue; }
                L.t += dt; int fi = (int)(L.t * L.s.fps); fi = L.s.loop ? fi % L.s.f.Length : Mathf.Min(fi, L.s.f.Length - 1);
                var sp = L.s.f[fi]; var tr = L.sr.transform;
                L.sr.enabled = true; L.sr.sprite = sp; tr.position = L.at; tr.rotation = Quaternion.Euler(0, 0, L.rot);
                float k = L.size / Mathf.Max(0.001f, L.s.cellW);
                tr.localScale = L.sy > 0 ? new Vector3(k, L.sy / Mathf.Max(0.001f, sp.rect.height / 100f), 1) : Vector3.one * k;
            }
        }

        // ── ⚡ 번개 가지 — 튄 자리마다 (0.04초 간격)
        float wBoltT;
        void WBoltHit(Vector3 at) { if (Time.time - wBoltT < 0.04f) return; wBoltT = Time.time; if (PlayVfx(VWBoltHit, at, 80f * SP * 1.2f, 117, Random.Range(0, 4) * 90f, 0) > 0) TestV5At = Time.time; }

        // ── 💣 놓인 기뢰 — 반복 그림 (옛 도트 기뢰 대신) · 따로 16개
        readonly List<SpriteRenderer> mineArmViews = new List<SpriteRenderer>();
        /// <summary>그렸으면 true</summary>
        bool MineArms()
        {
            var s = VWMineArm; int n = 0;
            if (s != null && sim.R != null && !sim.R.over)
                foreach (var m in sim.R.mines)
                {
                    if (n >= 16) break;
                    while (mineArmViews.Count <= n) { var go = new GameObject("minearm"); go.transform.SetParent(transform); var nsr = go.AddComponent<SpriteRenderer>(); nsr.sortingOrder = 64; mineArmViews.Add(nsr); }
                    var sr = mineArmViews[n]; sr.enabled = true; sr.sprite = s.f[(int)(Time.time * s.fps + n) % s.f.Length];
                    sr.transform.position = PxToWorld(m.x, m.y); sr.transform.rotation = Quaternion.identity;
                    sr.transform.localScale = Vector3.one * 32f * SP * 1.5f / Mathf.Max(0.001f, s.cellW);
                    n++;
                }
            for (int i = n; i < mineArmViews.Count; i++) if (mineArmViews[i].enabled) mineArmViews[i].enabled = false;
            return s != null;
        }

        // ── 🔫 레일건 관통 줄 — 포구 → 끝까지 늘린 한 줄 (원점 = 아래 끝 · 0.3초)
        bool WRailLine(Vector3 s0, Vector3 s1)
        {
            var s = VWRailLine; if (s == null) return false;
            var d = s1 - s0; float len = d.magnitude; if (len < 0.1f) return false;
            return LoopFx("rail", s, s0, 32f * SP * 1.6f, 0.3f, 116, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f, len);
        }
    }
}
