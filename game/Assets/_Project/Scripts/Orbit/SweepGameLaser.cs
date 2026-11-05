using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🔴 11-05 레이저선 그림 · 소리 — 누르면 포구에 빛이 모이고 조준선이 짙어진다 → 가득 차면 굵은 빔이 화면 끝까지 (조준을 따라 움직임)
    public partial class SweepGame
    {
        float lzSnd, lzSpark; bool lzWas;
        static readonly Color LzCol = new Color(1f, 0.36f, 0.56f);

        void LzEnds(out Vector3 m, out Vector3 far)
        {
            double sx = sim.ShipX, sy = sim.ShipY, dx = sim.R.ax - sx, dy = sim.R.ay - sy, L = System.Math.Sqrt(dx * dx + dy * dy) + 1e-6;
            m = PxToWorld(sx, sy); far = PxToWorld(sx + dx / L * SweepSim.LzLen, sy + dy / L * SweepSim.LzLen);
        }

        void DrawLaserShip(float dt)
        {
            if (sim.Ship != SweepSim.LaserShip || sim.R == null || sim.R.over) { lzWas = false; return; }
            bool calm = hud != null && hud.reduceMotion;
            float u = OrthoBase / 6f, life = Mathf.Max(0.02f, dt * 1.6f);
            LzEnds(out var m, out var far);
            if (sim.LzBeaming)
            {
                if (!lzWas)
                {   // 터지는 순간 — 포구 번쩍 · 고리 · 쿵
                    lzWas = true;
                    Add(glow, m, 1.4f * u, new Color(1f, 0.85f, 0.9f, 1f), 7, 0.16f).sr.sortingOrder = 150;
                    RingFx(m, LzCol, 0.25f, 1.3f);
                    if (!calm) { shake = Mathf.Max(shake, 0.12f); flash = Mathf.Max(flash, 0.1f); }
                    OrbitSfx.Play("blast", 0.55f, 0.05f); OrbitSfx.PlayPitch("launch", 0.4f, 1.7f);
                }
                float k = (float)sim.LzBeamLeft, fade = Mathf.Clamp01(k * 5f);          // 끝무렵 가늘어지며 꺼진다
                float w = (float)(sim.LzHalfW / PxPerUnit) * 2f, jit = 1f + 0.12f * Mathf.Sin(Time.time * 60f);
                var halo = Add(pixel, m, 0.05f, new Color(LzCol.r, LzCol.g, LzCol.b, 0.55f * fade), 8, life); halo.a = m; halo.b = far; halo.size = w * 2.8f * jit * fade;
                var core = Add(pixel, m, 0.05f, new Color(1f, 0.94f, 0.97f, fade), 8, life); core.a = m; core.b = far; core.size = w * 0.9f * fade;
                Add(glow, m, 0.8f * u * jit, new Color(1f, 0.6f, 0.75f, 0.8f * fade), 7, life).sr.sortingOrder = 150;
                if (!calm) shake = Mathf.Max(shake, 0.03f);
                lzSpark -= dt;
                if (lzSpark <= 0 && !calm && fx.Count < 1500) { lzSpark = 0.03f; var sp = Add(pixel, Vector3.Lerp(m, far, Random.Range(0.08f, 0.6f)), 0.07f, new Color(1f, 0.75f, 0.85f), 0, 0.25f); sp.v = (Vector3)(Random.insideUnitCircle * 2.5f); }
                lzSnd -= dt; if (lzSnd <= 0) { lzSnd = 0.11f; OrbitSfx.PlayPitch("zap", 0.2f, 0.8f + 0.2f * Random.value); }
                return;
            }
            lzWas = false;
            float c = (float)sim.LzCharge;
            if (c <= 0.01f) return;
            // 충전 — 포구 빛이 커지고, 빔이 갈 길(조준선)이 점점 짙어진다 · 거의 차면 깜빡
            float blink = c > 0.85f ? 0.6f + 0.4f * Mathf.Sin(Time.time * 40f) : 1f;
            Add(glow, m, (0.25f + 0.9f * c) * u, new Color(1f, 0.5f, 0.7f, 0.35f + 0.5f * c), 7, life).sr.sortingOrder = 150;
            var line = Add(pixel, m, 0.05f, new Color(LzCol.r, LzCol.g, LzCol.b, (0.08f + 0.32f * c * c) * blink), 8, life); line.a = m; line.b = far; line.size = 0.03f + 0.03f * c;
            if (!calm && Random.value < c * 0.6f && fx.Count < 1500) { var off = (Vector3)(Random.insideUnitCircle.normalized * (0.6f * u)); var pt = Add(pixel, m + off, 0.05f, new Color(1f, 0.7f, 0.85f, 0.9f), 0, 0.18f); pt.v = -off / 0.18f; }   // 빛 조각이 포구로 빨려 든다
            lzSnd -= dt; if (lzSnd <= 0) { lzSnd = 0.09f; OrbitSfx.PlayPitch("hit", 0.1f + 0.12f * c, 0.6f + 1.2f * c, 0.05f); }   // 차오를수록 높아지는 소리
        }

        /// <summary>전탄 발사 · 한 발 더 — 짧은 빔 한 번</summary>
        void LzFlash()
        {
            if (sim.R == null) return;
            LzEnds(out var m, out var far);
            var core = Add(pixel, m, 0.05f, new Color(1f, 0.9f, 0.95f, 1f), 8, 0.15f); core.a = m; core.b = far; core.size = (float)(sim.LzHalfW / PxPerUnit) * 1.2f;
            Add(glow, m, 0.8f * OrthoBase / 6f, LzCol, 7, 0.12f).sr.sortingOrder = 150;
            OrbitSfx.Play("zap", 0.4f, 0.05f);
        }
    }
}
