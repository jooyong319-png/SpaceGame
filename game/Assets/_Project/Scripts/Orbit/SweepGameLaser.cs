using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🔴 11-05 레이저선 그림 · 소리 — 누르면 포구에 빛이 모이고 조준선이 짙어진다 → 가득 차면 굵은 빔이 화면 끝까지 (조준을 따라 움직임)
    //    빔 층은 매 프레임 다시 그리는 선(kind 13 · 원본 11-06) — kind 8 은 한 프레임 만에 가늘고 옅어져 실 같은 선이 됐다
    //    원본 8085e83d · dbd7b904(층 나누기) · 1d013eef(그림 폭 = 판정 폭) · ca9dfbb6(닿은 거리까지) 를 11-25 지금 코드에 맞춤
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
            if (sim.Ship != SweepSim.LaserShip || sim.R == null || sim.R.over || !sim.LzBeaming) { lzHitN = 0; LzHitEnd(); }   // 🎆 빔이 없으면 닿는 자리 불꽃도 끈다
            if (sim.Ship != SweepSim.LaserShip || sim.R == null || sim.R.over) { lzWas = false; LzChargeAt(default, 0, -1); return; }
            bool calm = hud != null && hud.reduceMotion;
            float u = OrthoBase / 6f, life = Mathf.Max(0.02f, dt * 1.6f);
            LzEnds(out var m, out var far);
            if (sim.LzBeaming)
            {
                if (!lzWas)
                {   // 터지는 순간 — 포구 번쩍 · 쿵
                    lzWas = true;
                    { var fd = far - m; var bs = VLaserBurst; if (!MuzzleFx(0, m, Mathf.Atan2(fd.y, fd.x), bs != null ? 80f * TK * 1.3f : 1.5f * u, bs != null ? Color.white : new Color(1f, 0.82f, 0.9f), 0.05f, bs)) Add(glow, m, 1.4f * u, new Color(1f, 0.85f, 0.9f, 1f), 7, 0.16f).sr.sortingOrder = 150; }   // 🎆 11-27 V1b 빔 터지는 순간 그림 (없으면 섬광 · 둥근 빛)   // 🎆 11-25 포구 섬광 그림 (없으면 둥근 빛)
                    if (!calm) { shake = Mathf.Max(shake, 0.12f); flash = Mathf.Max(flash, 0.1f); }
                    OrbitSfx.Play("blast", 0.55f, 0.05f); OrbitSfx.PlayPitch("launch", 0.4f, 1.7f);
                }
                float rk = Mathf.Clamp01((float)(sim.LzReach / SweepSim.LzLen)); if (rk < 0.999f) far = m + (far - m) * Mathf.Max(0.06f, rk);   // 🔫 11-15 닿은 거리까지
                float k = (float)sim.LzBeamLeft, fade = Mathf.Clamp01(k * 5f);          // 끝무렵 가늘어지며 꺼진다
                bool awk = sim.R.lzAwkT > 0;                                                 // ✨ 천공광 — 금빛
                Color body = awk ? new Color(1f, 0.78f, 0.38f) : LzCol, hot = awk ? new Color(1f, 0.96f, 0.82f) : new Color(1f, 0.9f, 0.96f);
                float w = (float)(sim.LzHalfW / PxPerUnit) * 2f, t = Time.time, jit = 1f + 0.03f * Mathf.Sin(t * 23f);   // 11-10 그림 폭 = 판정 폭 · 떨림 줄임
                // 🎨 11-08 층 나누기: 바깥 안개 · 색 몸통 · 흰 심 · 달리는 빛 · 맞는 자리 불꽃
                var haze = Add(pixel, m, 0.05f, new Color(body.r, body.g, body.b, 0.16f * fade), 13, life); haze.a = m; haze.b = far; haze.size = w * 1.9f * jit * fade;
                var mid = Add(pixel, m, 0.05f, new Color(body.r, body.g, body.b, 0.7f * fade), 13, life); mid.a = m; mid.b = far; mid.size = w * 1.0f * jit * fade;
                var core = Add(pixel, m, 0.05f, new Color(hot.r, hot.g, hot.b, fade), 13, life); core.a = m; core.b = far; core.size = w * 0.4f * fade;
                var dir = (far - m); float len = dir.magnitude; dir /= Mathf.Max(0.001f, len);
                for (int q = 0; q < 4; q++)
                {   // 빔을 따라 바깥으로 달리는 빛 덩어리 넷
                    float ph = Mathf.Repeat(t * 1.9f + q * 0.25f, 1f), a0 = ph * len, seg = len * 0.07f;
                    var pa = m + dir * a0; var pb = m + dir * Mathf.Min(len, a0 + seg);
                    var pu = Add(pixel, pa, 0.05f, new Color(1f, 1f, 1f, 0.9f * fade * (1 - 0.6f * ph)), 13, life); pu.a = pa; pu.b = pb; pu.size = w * 0.6f * fade;
                }
                LzChargeAt(default, 0, -1);
                // 포구 — 맥동하는 빛 두 겹 (11-27 V1b 터짐 그림이 있으면 없이)
                if (VLaserBurst == null) Add(glow, m, (1.1f + 0.25f * Mathf.Sin(t * 30f)) * u, new Color(body.r, body.g, body.b, 0.55f * fade), 7, life).sr.sortingOrder = 150;
                if (VLaserBurst == null) Add(glow, m, 0.55f * u * jit, new Color(hot.r, hot.g, hot.b, 0.95f * fade), 7, life).sr.sortingOrder = 151;
                // 맞는 자리 — 빔에 닿은 잔해마다 빛 · 불꽃 (계산은 sim 과 같은 선)
                {
                    double sx = sim.ShipX, sy = sim.ShipY, dx = sim.R.ax - sx, dy = sim.R.ay - sy, L = System.Math.Sqrt(dx * dx + dy * dy) + 1e-6; dx /= L; dy /= L;
                    int shown = 0; bool hitArt = LzHitBegin(); float hitRot = Mathf.Atan2(-dir.y, -dir.x) * Mathf.Rad2Deg - 90f;   // 🎆 11-25 닿은 자리 불꽃 그림 반복 (불꽃이 포구 쪽으로 튄다)
                    foreach (var d in sim.R.junk)
                    {
                        if (d.dead || shown >= 10) continue;
                        double px = d.x - sx, py = d.y - sy, along = px * dx + py * dy; if (along < 0 || along > sim.LzReach) continue;
                        if (System.Math.Abs(px * dy - py * dx) > sim.LzHalfW + sim.JunkR(d)) continue;
                        shown++; var hp = PxToWorld(sx + dx * along, sy + dy * along);
                        if (hitArt) LzHitAt(hp, Mathf.Clamp(w * 2.2f, 0.8f * u, 2.2f * u) * (0.85f + 0.15f * fade), hitRot, awk ? new Color(1f, 0.85f, 0.55f, fade) : new Color(1f, 1f, 1f, fade));
                        else Add(glow, hp, 0.7f * u * jit, new Color(hot.r, hot.g, hot.b, 0.8f * fade), 7, life).sr.sortingOrder = 149;
                        if (!calm && fx.Count < 1500 && Random.value < (hitArt ? 0.25f : 0.5f)) { var sp = Add(pixel, hp, 0.06f, new Color(body.r, body.g * 1.1f, body.b, 1f), 0, 0.22f); sp.v = (Vector3)(Random.insideUnitCircle * 4f * u) + dir * 1.5f * u; }
                    }
                }
                LzHitEnd();
                if (!calm) shake = Mathf.Max(shake, awk ? 0.06f : 0.03f);
                lzSpark -= dt;
                if (lzSpark <= 0 && !calm && fx.Count < 1500) { lzSpark = 0.03f; var sp = Add(pixel, Vector3.Lerp(m, far, Random.Range(0.05f, 0.5f)), 0.07f, new Color(1f, 0.8f, 0.9f), 0, 0.25f); sp.v = (Vector3)(Random.insideUnitCircle * 2.5f * u); }
                lzSnd -= dt; if (lzSnd <= 0) { lzSnd = 0.11f; OrbitSfx.PlayPitch("zap", 0.2f, 0.8f + 0.2f * Random.value); }
                return;
            }
            lzWas = false;
            float c = (float)sim.LzCharge;
            if (c <= 0.01f) { LzChargeAt(default, 0, -1); return; }
            // 충전 — 포구 빛이 커지고, 빔이 갈 길(조준선)이 점선으로 차오른다 · 거의 차면 깜빡
            float blink = c > 0.85f ? 0.6f + 0.4f * Mathf.Sin(Time.time * 40f) : 1f;
            { var fd = far - m; if (!LzChargeAt(m, Mathf.Atan2(fd.y, fd.x), c)) Add(glow, m, (0.25f + 0.9f * c) * u, new Color(1f, 0.5f, 0.7f, 0.35f + 0.5f * c), 7, life).sr.sortingOrder = 150; }   // 🎆 11-27 V1b 충전 그림 — 충전만큼 장이 넘어간다 (없으면 둥근 빛)
            {   // 🎨 11-08 갈 길이 점선으로 차오른다 (가득 차면 끝까지)
                var dir = (far - m); float len = dir.magnitude; dir /= Mathf.Max(0.001f, len); float reach = len * Mathf.Min(1f, c * 1.15f);
                for (float a0 = 0; a0 < reach; a0 += len * 0.05f) { var pa = m + dir * a0; var pb = m + dir * Mathf.Min(reach, a0 + len * 0.028f); var dl = Add(pixel, pa, 0.05f, new Color(LzCol.r, LzCol.g, LzCol.b, (0.15f + 0.45f * c) * blink), 13, life); dl.a = pa; dl.b = pb; dl.size = 0.035f + 0.03f * c; }
            }
            {   // 🔫 11-15 충전 게이지 — 포구 아래 짧은 막대 (충전 → 일격 리듬이 AUTO 에서도 보이게)
                var g0 = m + new Vector3(-0.5f * u, -0.42f * u, 0); var g1 = m + new Vector3(0.5f * u, -0.42f * u, 0); var gf = Vector3.Lerp(g0, g1, Mathf.Clamp01(c));
                var bg = Add(pixel, g0, 0.05f, new Color(0.15f, 0.05f, 0.1f, 0.6f), 13, life); bg.a = g0; bg.b = g1; bg.size = 0.06f * u;
                var fg = Add(pixel, g0, 0.05f, new Color(LzCol.r, LzCol.g, LzCol.b, 0.95f * blink), 13, life); fg.a = g0; fg.b = gf; fg.size = 0.05f * u;
            }
            if (!calm && Random.value < 0.3f + c * 0.9f && fx.Count < 1500) { var off = (Vector3)(Random.insideUnitCircle.normalized * (0.6f * u)); var pt = Add(pixel, m + off, 0.05f, new Color(1f, 0.7f, 0.85f, 0.9f), 0, 0.18f); pt.v = -off / 0.18f; }   // 빛 조각이 포구로 빨려 든다
            lzSnd -= dt; if (lzSnd <= 0) { lzSnd = 0.09f; OrbitSfx.PlayPitch("hit", 0.1f + 0.12f * c, 0.6f + 1.2f * c); }   // 차오를수록 높아지는 소리
        }

        /// <summary>전탄 발사 — 짧은 빔 한 번</summary>
        void LzFlash()
        {
            if (sim.R == null) return;
            LzEnds(out var m, out var far);
            var core = Add(pixel, m, 0.05f, new Color(1f, 0.9f, 0.95f, 1f), 8, 0.15f); core.a = m; core.b = far; core.size = (float)(sim.LzHalfW / PxPerUnit) * 1.2f;
            { var fd = far - m; if (!MuzzleFx(0, m, Mathf.Atan2(fd.y, fd.x), 1.2f * OrthoBase / 6f, new Color(1f, 0.82f, 0.9f), 0.05f)) Add(glow, m, 0.8f * OrthoBase / 6f, LzCol, 7, 0.12f).sr.sortingOrder = 150; }   // 🎆 섬광 그림 (없으면 둥근 빛)
            OrbitSfx.Play("zap", 0.4f, 0.05f);
        }
    }
}
