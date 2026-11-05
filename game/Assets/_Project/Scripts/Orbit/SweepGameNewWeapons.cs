using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🔫 11-05 새 보조 무기 그림 · 소리 — 궤도 포격 · 전자 채찍 · 홀로 포대
    public partial class SweepGame
    {
        static Sprite holoSpr;
        static readonly Color OrbCol = new Color(1f, 0.82f, 0.4f), WhipCol = new Color(0.62f, 0.85f, 1f), HoloCol = new Color(0.55f, 1f, 0.55f);

        /// <summary>☄ 궤도 포격 — 과녁 원이 먼저 뜨고, 늦게 하늘에서 빛기둥이 꽂힌다 (터지는 건 Sim 이 같은 때 낸다)</summary>
        void OrbFx(SwEvent e, Vector3 at)
        {
            float R = (float)e.v / PxPerUnit, delay = Mathf.Max(0.05f, (float)e.x2);
            Add(ring, at, R * 2f, new Color(OrbCol.r, OrbCol.g, OrbCol.b, 0.8f), 7, delay);                    // 과녁 — 떨어질 자리 (범위 그대로)
            Add(glow, at, 0.35f, new Color(1f, 0.5f, 0.3f, 0.9f), 7, delay);
            for (int q = 0; q < 2; q++)
            {   // 십자선 — 「여기 떨어진다」 (GPT: 원만 있으면 범위 표시처럼 보임)
                var dv = q == 0 ? new Vector3(R * 1.25f, 0, 0) : new Vector3(0, R * 1.25f * (float)SweepSim.Tilt, 0);
                var cr = Add(pixel, at, 0.05f, new Color(1f, 0.88f, 0.55f, 0.85f), 8, delay); cr.a = at - dv; cr.b = at + dv; cr.size = 0.05f;
            }
            var top = at + new Vector3(0, OrthoBase * 2.2f, 0);
            var beam = Add(pixel, at, 0.05f, new Color(1f, 0.92f, 0.75f, 1f), 8, 0.28f); beam.a = top; beam.b = at; beam.size = Mathf.Max(0.18f, R * 0.7f); beam.age = -delay;   // 빛기둥
            var halo = Add(pixel, at, 0.05f, new Color(OrbCol.r, OrbCol.g, OrbCol.b, 0.5f), 8, 0.36f); halo.a = top; halo.b = at; halo.size = Mathf.Max(0.4f, R * 1.5f); halo.age = -delay;
            var hit = Add(glow, at, R * 3.2f, new Color(1f, 0.9f, 0.7f, 0.95f), 7, 0.22f); hit.age = -delay; hit.sr.sortingOrder = 120;
            OrbitSfx.PlayPitch("launch", 0.3f, 2.2f);                                             // 내려오는 소리
        }

        /// <summary>⚡ 전자 채찍 — 포구에서 조준점까지 손잡이, 거기서 빛 채찍이 반원(각성: 한 바퀴)을 그린다</summary>
        void WhipFx(SwEvent e, Vector3 at)
        {
            float rad = (float)e.v, a0 = (float)e.x2; bool full = (e.k & 1) != 0, twice = (e.k & 2) != 0;
            var mz = ShotFrom();
            var hd = Add(pixel, at, 0.05f, new Color(WhipCol.r, WhipCol.g, WhipCol.b, 0.8f), 8, 0.16f); hd.a = mz; hd.b = at; hd.size = 0.1f;   // 손잡이 — 포대에서 이어진 게 보이게
            int n = full ? 24 : 12; float span = full ? Mathf.PI * 2 : Mathf.PI;
            for (int pass = 0; pass < (twice ? 2 : 1); pass++)
                for (int i = 0; i < n; i++)
                {
                    int ii = pass == 0 ? i : n - 1 - i;
                    float u0 = ii / (float)n, u1 = (ii + 1) / (float)n, b0 = a0 - span / 2 + span * u0, b1 = a0 - span / 2 + span * u1;
                    var p0 = PxToWorld(e.x + Mathf.Cos(b0) * rad, e.y + Mathf.Sin(b0) * rad * SweepSim.Tilt);
                    var p1 = PxToWorld(e.x + Mathf.Cos(b1) * rad, e.y + Mathf.Sin(b1) * rad * SweepSim.Tilt);
                    float t0 = (pass * n + i) * (0.16f / n);
                    var core = Add(pixel, p0, 0.05f, new Color(1f, 1f, 1f, 1f), 8, 0.12f); core.a = p0; core.b = p1; core.size = 0.11f; core.age = -t0;
                    var gl = Add(pixel, p0, 0.05f, new Color(WhipCol.r, WhipCol.g, WhipCol.b, 0.85f), 8, 0.22f); gl.a = p0; gl.b = p1; gl.size = 0.34f; gl.age = -t0;
                }
            OrbitSfx.Play("whoosh", 0.35f, 0.08f); OrbitSfx.PlayPitch("zap", 0.35f, 1.3f);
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
