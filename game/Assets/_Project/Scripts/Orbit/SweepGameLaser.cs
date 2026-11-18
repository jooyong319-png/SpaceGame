using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🔴 11-18 집속 광선 그림 · 소리 — 청소선에서 고정 표적까지 한 줄 · 열(×1~5)에 따라 굵어지고 주황 → 흰색 · 닿은 점이 녹는 빛 · 녹은 방울 · 표적이 바뀌면 짧게 꺾인다
    public partial class SweepGame
    {
        public static int DbgLzSide, DbgLzDrop, DbgLzKink;   // 촬영 점검용
        float lzSnd, lzSpark, lzDropT, lzSideT; bool lzWas; Junk lzLast; Vector3 lzLastPt, lzSideA, lzSideB; int lzSideN;
        static readonly Color LzCol = new Color(1f, 0.5f, 0.16f);                       // 식은 빛 (열 ×1)
        static readonly Color LzMid = new Color(1f, 0.8f, 0.42f), LzWhite = new Color(1f, 0.97f, 0.9f), LzGold = new Color(1f, 0.78f, 0.38f);

        static Color LzHeatCol(float h) => h < 0.6f ? Color.Lerp(LzCol, LzMid, h / 0.6f) : Color.Lerp(LzMid, LzWhite, (h - 0.6f) / 0.4f);
        float LzHeat01 => Mathf.Clamp01((float)((sim.LzHeat - 1) / System.Math.Max(0.01, SweepSim.LzHeatMax - 1)));

        void LzEnds(out Vector3 m, out Vector3 far)
        {
            m = PxToWorld(sim.ShipX, sim.ShipY);
            if (sim.LzBeaming) { far = PxToWorld(sim.LzTargetX, sim.LzTargetY); return; }
            double sx = sim.ShipX, sy = sim.ShipY, dx = sim.R.ax - sx, dy = sim.R.ay - sy, L = System.Math.Sqrt(dx * dx + dy * dy) + 1e-6;
            far = PxToWorld(sx + dx / L * 420, sy + dy / L * 420);
        }
        /// <summary>선 한 줄 (매 프레임 다시 그림 · kind 13)</summary>
        void LzLine(Vector3 a, Vector3 b, float size, Color c, float life, int order = 0) { var p = Add(pixel, a, 0.05f, c, 13, life); p.a = a; p.b = b; p.size = size; p.sr.color = c; if (order != 0) p.sr.sortingOrder = order; }

        void DrawLaserShip(float dt)
        {
            if (sim.Ship != SweepSim.LaserShip || sim.R == null || sim.R.over) { lzWas = false; lzLast = null; return; }
            bool calm = hud != null && hud.reduceMotion;
            float u = OrthoBase / 6f, life = Mathf.Max(0.02f, dt * 1.5f), t = Time.time;
            if (!sim.LzBeaming) { lzWas = false; lzLast = null; return; }
            LzEnds(out var m, out var to);
            var tg = sim.R.lzTarget;
            float h = LzHeat01; bool awk = sim.R.lzAwkT > 0, gate = tg != null && tg.sig == SweepSim.GateSig;
            Color body = awk ? LzGold : LzHeatCol(h), hot = Color.Lerp(new Color(1f, 0.86f, 0.62f), Color.white, awk ? 1f : h);
            var dir = to - m; float len = dir.magnitude; dir /= Mathf.Max(0.001f, len);
            // 닿는 점 — 표적 몸통 가장자리 (한가운데까지 꽂히면 빔이 잔해를 뚫고 지나가 보인다)
            float rad = tg != null ? (float)(SweepSim.Rad(tg) / PxPerUnit) * (gate ? 0.45f : 0.6f) : 0f;
            var hitPt = to - dir * Mathf.Min(rad, len * 0.5f);
            float w = (float)(sim.LzHalfW / PxPerUnit) * 2f, jit = 1f + 0.06f * Mathf.Sin(t * 31f);
            if (!lzWas)
            {   // 켜지는 순간 — 포구 작은 번쩍
                Add(glow, m, 0.9f * u, new Color(body.r, body.g, body.b, 0.9f), 7, 0.14f).sr.sortingOrder = 150;
                OrbitSfx.PlayPitch("launch", 0.25f, 1.9f);
            }
            else if (tg != lzLast && lzLast != null)
            {   // 🔀 표적이 바뀜 — 옛 점에서 새 점으로 짧게 꺾인 잔상 (열을 이어받아 건너뛴다)
                var k1 = Add(pixel, m, 0.05f, new Color(body.r, body.g, body.b, 0.8f), 8, 0.16f); k1.a = m; k1.b = lzLastPt; k1.size = w * 0.9f;
                var k2 = Add(pixel, lzLastPt, 0.05f, new Color(hot.r, hot.g, hot.b, 0.95f), 8, 0.16f); k2.a = lzLastPt; k2.b = hitPt; k2.size = w * 0.7f;
                Add(glow, lzLastPt, (0.5f + 0.4f * h) * u, new Color(hot.r, hot.g, hot.b, 0.85f), 7, 0.2f).sr.sortingOrder = 149;
                OrbitSfx.PlayPitch("zap", 0.18f, 1.1f + 0.5f * h); DbgLzKink++;
            }
            lzWas = true; lzLast = tg; lzLastPt = hitPt;
            // 빔 — 세 겹 (바깥 안개 · 색 몸통 · 흰 심) · 열이 오를수록 굵고 하얗게
            LzLine(m, hitPt, w * (2.2f + 0.8f * h) * jit, new Color(body.r, body.g, body.b, 0.1f + 0.12f * h), life);
            LzLine(m, hitPt, w * 1.25f * jit, new Color(body.r, body.g, body.b, 0.85f), life);
            LzLine(m, hitPt, w * (0.3f + 0.25f * h), new Color(hot.r, hot.g, hot.b, 1f), life);
            // ✨ 천공광 — 곁가지 광선 둘 (sim 이 SwEv.Bolt k 8 로 알려 준 자리)
            if (awk && lzSideN > 0 && t - lzSideT < 0.08f)
            {
                var sa = lzSideA; LzLine(m, sa, w * 0.6f, new Color(LzGold.r, LzGold.g, LzGold.b, 0.75f), life); Add(glow, sa, 0.45f * u, new Color(1f, 0.9f, 0.6f, 0.7f), 7, life).sr.sortingOrder = 148;
                if (lzSideN > 1) { var sb = lzSideB; LzLine(m, sb, w * 0.6f, new Color(LzGold.r, LzGold.g, LzGold.b, 0.75f), life); Add(glow, sb, 0.45f * u, new Color(1f, 0.9f, 0.6f, 0.7f), 7, life).sr.sortingOrder = 148; }
            }
            // 포구 — 작은 빛 한 겹
            Add(glow, m, (0.45f + 0.25f * h) * u * jit, new Color(hot.r, hot.g, hot.b, 0.8f), 7, life).sr.sortingOrder = 150;
            // 🔥 닿은 점 — 녹는 빛 (열에 따라 커지고 하얘짐) · 관문은 한 단계 크게
            float gk = gate ? 1.5f : 1f, pul = 1f + 0.12f * Mathf.Sin(t * 22f);
            Add(glow, hitPt, (0.6f + 0.8f * h) * u * gk * pul, new Color(body.r, body.g, body.b, 0.55f + 0.3f * h), 7, life).sr.sortingOrder = 149;
            Add(glow, hitPt, (0.24f + 0.3f * h) * u * gk, new Color(hot.r, hot.g, hot.b, 0.95f), 7, life).sr.sortingOrder = 151;
            // 튀는 불티 — 열이 높을수록 잦게 · 빔 반대쪽으로 흩어진다
            lzSpark -= dt;
            if (lzSpark <= 0 && !calm && fx.Count < 1500)
            {
                lzSpark = Mathf.Lerp(0.09f, 0.03f, h);
                var sp = Add(pixel, hitPt, 0.045f + 0.03f * h, new Color(body.r, body.g, body.b, 1f), 0, 0.28f);
                sp.v = (Vector3)(Random.insideUnitCircle * 2.2f * u) - dir * (1.2f + 1.5f * h) * u;
            }
            lzSnd -= dt; if (lzSnd <= 0) { lzSnd = 0.13f; OrbitSfx.PlayPitch("zap", 0.08f + 0.08f * h, 0.7f + 0.5f * h); }   // 낮게 웅웅 · 열이 오르면 높아짐
            if (!calm && awk) shake = Mathf.Max(shake, 0.04f);
        }

        /// <summary>sim 의 레이저 사건 (SwEv.Bolt k 7 녹은 방울 · k 8 천공광 곁가지) — 번개 그림 대신 여기서</summary>
        bool LzBoltEv(SwEvent e)
        {
            if (e.kind != SwEv.Bolt || sim.Ship != SweepSim.LaserShip || e.k != 7 && e.k != 8) return false;
            if (e.k == 8)
            {   // 곁가지 — 자리만 기억해 DrawLaserShip 이 한 줄로 그린다 (틱마다 오는 사건을 선마다 그리면 겹쳐 지저분)
                var p = PxToWorld(e.x2, e.y2); float now = Time.time; DbgLzSide++;
                if (now - lzSideT > 0.02f) { lzSideN = 0; lzSideT = now; }
                if (lzSideN == 0) lzSideA = p; else lzSideB = p; lzSideN = Mathf.Min(2, lzSideN + 1);
                return true;
            }
            if (hud != null && hud.reduceMotion || fx.Count > 1500 || Time.time < lzDropT) return true;
            lzDropT = Time.time + 0.045f; DbgLzDrop++;                                                    // 한꺼번에 쏟아지지 않게 (방울 피해는 sim 그대로)
            float u = OrthoBase / 6f, h = LzHeat01;
            var a = PxToWorld(e.x, e.y); var b = PxToWorld(e.x2, e.y2);
            var c = LzHeatCol(Mathf.Max(0.35f, h));
            var dp = Add(pixel, a, 0.05f, c, 9, 0.24f); dp.a = a; dp.b = b; dp.size = 0.07f * u;   // 녹은 방울 — 짧은 굵은 알로 날아간다
            var hitG = Add(glow, b, 0.32f * u, new Color(c.r, c.g, c.b, 0.8f), 7, 0.22f); hitG.age = -0.2f; hitG.sr.sortingOrder = 148;   // 닿을 때 작은 빛 (늦게 나타남)
            for (int i = 0; i < 2; i++) { var s = Add(pixel, a, 0.04f, c, 0, 0.3f); s.v = (Vector3)(Random.insideUnitCircle * 1.6f * u); }
            return true;
        }

        /// <summary>전탄 발사 · 한 발 더 — 표적까지 흰 섬광 한 번</summary>
        void LzFlash()
        {
            if (sim.R == null) return;
            LzEnds(out var m, out var far);
            var core = Add(pixel, m, 0.05f, new Color(1f, 0.95f, 0.85f, 1f), 8, 0.15f); core.a = m; core.b = far; core.size = (float)(sim.LzHalfW / PxPerUnit) * 3f;
            Add(glow, far, 0.7f * OrthoBase / 6f, LzMid, 7, 0.14f).sr.sortingOrder = 150;
            OrbitSfx.Play("zap", 0.35f, 0.05f);
        }
    }
}
