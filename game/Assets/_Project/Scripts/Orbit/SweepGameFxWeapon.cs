using System.Collections.Generic;
using UnityEngine;

namespace SalvageRun.Orbit
{
    // 🔫 무기 연출 — 빔 · 펄스 볼트 · 냉동 결정 · 산탄 · 작살 · 전격 · 미사일 · 구체 (11-21 SweepGameEvents.cs 에서 나눔)
    public partial class SweepGame
    {
        /// <summary>🔴 빔 — 화면 아래 선체(포구)에서 조준점까지 (사장님 09-23: "집게보단 우주선에서 빔 쏘는 느낌")</summary>
        // ⚡ 기본 무기 — 청록 펄스 볼트가 꼬리를 끌고 날아가 꽂힌다 (10-18 시안 UKB2b6EiDbnkwgGAfZKC5A B · B-1)
        //    radiusPx = 0 → 한 점: 작은 충격 고리 · 잔불 / 범위 칸이 있으면 볼트가 굵어지고 떨어진 자리에서 범위 원만큼 충격 고리가 퍼진다
        // ❄ 냉동선 — 가는 빛줄기가 닿으면 조준점에서 육각 얼음 결정이 바깥으로 번져 나간다 (10-19 시안 7bWrRbYbSSEEkjGauvmpKq D)
        static Sprite hexCrystal;
        void CrystalFx(Vector3 from, Vector3 at, float rw)
        {
            if (hexCrystal == null) hexCrystal = HexCrystal(64);
            var muzzle = sim.R != null && !sim.R.over ? ShotFrom() : from;
            const float Fly = 0.07f;
            var core = Add(pixel, muzzle, 0.05f, new Color(0.75f, 0.92f, 1f, 0.9f), 9, Fly + 0.04f); core.a = muzzle; core.b = at; core.size = 0.05f;   // 가는 빛줄기
            int n = Mathf.Clamp(Mathf.RoundToInt(7 + rw * 1.5f), 7, 13);   // 0.3초마다 쏜다 — 앞 결정이 사라지기 전에 겹치지 않게 적게 · 짧게
            float big = Mathf.Clamp(rw * 0.35f, 0.26f, 0.95f);                               // 결정 크기 — 범위가 넓으면 결정도 크게 (점처럼 흩어지지 않게)
            for (int q = 0; q < n; q++)
            {
                float u = Mathf.Pow(Random.value, 0.6f), a = Random.value * Mathf.PI * 2;
                var p = at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * rw * u;
                float sz = big * Random.Range(0.7f, 1.2f) * (0.8f + 0.4f * (1 - u));
                var h = Add(hexCrystal, p, 0.02f, new Color(1f, 1f, 1f, 0.85f), 5, Random.Range(0.22f, 0.28f), sz); h.age = -Fly - u * 0.1f;   // 가운데부터 바깥으로
            }
            var flash = Add(glow, at, 0.35f + rw * 0.4f, new Color(0.75f, 0.92f, 1f, 0.55f), 7, 0.18f); flash.age = -Fly;
            if (Random.value < 0.35f) OrbitSfx.PlayPitch("tick", 0.14f, 2.9f + Random.value * 0.3f);
        }

        void PulseBolt(Vector3 at, float radiusPx, bool hit)
        {
            var muzzle = MuzzleNow();
            float pg = PowGrow();   // 💥 11-05 사장님 「처음엔 답답 → 점점 도파민」 — 위력 1 → 10 따라 0 → 1 (그림만)
            float rw = radiusPx / PxPerUnit, fat = (1 + Mathf.Clamp01(radiusPx / 80f)) * (0.8f + 0.8f * pg);   // 범위가 클수록 굵게 (최대 2배) · 위력이 오를수록 0.8 → 1.6배
            const float Fly = PulseFly;
            var teal = new Color(0.55f, 1f, 0.92f, 1f);
            Add(glow, muzzle, 0.5f * fat, new Color(0.5f, 1f, 0.9f, 0.7f), 7, 0.07f);                                            // 포구 번쩍
            var halo = Add(pixel, muzzle, 0.05f, new Color(0.35f, 0.95f, 0.85f, 0.45f), 9, Fly + 0.05f); halo.a = muzzle; halo.b = at; halo.size = 0.16f * fat;   // 빛 꼬리
            var core = Add(pixel, muzzle, 0.05f, new Color(0.9f, 1f, 0.98f, 1f), 9, Fly + 0.05f); core.a = muzzle; core.b = at; core.size = 0.06f * fat;        // 볼트 심
            if (!hit) { var mi = Add(glow, at, 0.25f, new Color(0.5f, 0.9f, 0.85f, 0.4f), 7, 0.12f); mi.age = -Fly; OrbitSfx.Play("tick", 0.3f, 0.05f); return; }
            var hot = Add(glow, at, (0.45f + rw * 0.25f) * fat, new Color(1f, 0.82f, 0.55f, 0.85f), 7, 0.2f); hot.age = -Fly;    // 꽂힌 자리 잔불
            var r1 = Add(ring, at, 0.1f, new Color(teal.r, teal.g, teal.b, 0.9f), 5, rw > 0 ? 0.32f : 0.2f, rw > 0 ? rw * 2f : 0.7f); r1.age = -Fly;   // 충격 고리 — 지름 = 판정 원 (10-18 사장님 「터지는 범위가 타격 범위보다 큼」 · 전엔 ×3.2)
            if (rw > 0) { var r2 = Add(ring, at, 0.1f, new Color(0.8f, 1f, 0.96f, 0.5f), 5, 0.26f, rw * 1.3f); r2.age = -Fly - 0.02f; }   // 안쪽 고리
            if (pg > 0.05f && !(hud != null && hud.reduceMotion) && fx.Count < 1500)
                for (int k = 0, n = Mathf.RoundToInt(2 + 8 * pg); k < n; k++) { var sp = Add(pixel, at, 0.06f + 0.05f * pg, new Color(1f, 0.85f + 0.1f * Random.value, 0.5f), 0, 0.22f + 0.12f * pg); sp.v = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(1.5f, 2.5f + 3f * pg)); sp.age = -Fly; }   // 불똥 — 위력이 오를수록 많고 멀리
            if (pg > 0.3f) { var wf = Add(glow, at, 0.35f + 0.55f * pg, new Color(1f, 1f, 0.95f, 0.4f + 0.45f * pg), 7, 0.06f); wf.age = -Fly; }   // 맞는 순간 흰 섬광 — 성장 후에만 (불똥보다 잘 읽힌다 · GPT)
            OrbitSfx.Play(rw > 0 ? "zap" : "clank", rw > 0 ? 0.35f : 0.45f, 0.06f);
            shake = Mathf.Max(shake, (rw > 0 ? 0.04f + rw * 0.01f : 0.035f) * (0.6f + 0.9f * pg));   // 흔들림 — 처음엔 약하게, 위력이 오르면 1.5배 (GPT: 연사 피로 주의)
        }

        /// <summary>💥 11-05 성장 체감 — 위력 1 → 0, 10 이상 → 1 (로그 눈금 · 처음 몇 번 오를 때도 티가 나게)</summary>
        float PowGrow() => Mathf.Clamp01(Mathf.Log(Mathf.Max(1f, (float)sim.Pow)) / Mathf.Log(10f));

        Vector3 MuzzleNow() => sim.R != null && !sim.R.over ? ShotFrom() : new Vector3(0, camBase - OrthoBase - 0.4f, 0);   // 쏘는 자리 — 출동 중엔 포구 · 아니면 화면 아래 가운데 (11-09 같은 식 다섯 곳을 하나로)
        // 🚀 산탄선 — 포구 불꽃 · 굵은 알 여덟이 날아가 조준 원 안에 흩어진다 · 닿는 자리 불똥 · 탄피 (09-26 사장님 「기본 무기 외형 바꾸자」)
        void ScatterFx(Vector3 at, float radiusPx, bool hit)
        {
            var muzzle = MuzzleNow();
            float rw = radiusPx / PxPerUnit; var col = new Color(1f, 0.8f, 0.25f); const float fly = ScatterFly;
            Add(glow, muzzle, 1.1f, new Color(1f, 0.85f, 0.4f, 0.95f), 7, 0.1f);                    // 포구 불꽃
            Star(muzzle, new Color(1f, 0.9f, 0.55f), 0.7f, 8, 0.09f);
            for (int i = 0; i < 8; i++)
            {
                var p = at + (Vector3)(Random.insideUnitCircle * rw);
                var tr = Add(pixel, muzzle, 0.05f, new Color(1f, 0.95f, 0.7f, 1f), 9, fly + 0.05f); tr.a = muzzle; tr.b = p; tr.size = 0.12f;   // 날아가는 알
                var hitFx = Add(glow, p, hit ? 0.45f : 0.26f, new Color(col.r, col.g, col.b, hit ? 0.75f : 0.35f), 7, 0.16f); hitFx.age = -fly;   // 닿는 자리
                if (hit) for (int k = 0; k < 2; k++) { var sp = Add(pixel, p, 0.05f, new Color(1f, 0.85f, 0.45f), 0, 0.3f); sp.v = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(1.5f, 3.5f)); sp.age = -fly; }
            }
            for (int k = 0; k < 2; k++)                                                              // 탄피 — 옆으로 튀어 떨어진다
            {
                float side = Random.value < 0.5f ? -1 : 1;
                var cs = Add(pixel, muzzle + new Vector3(side * 0.25f, -0.35f, 0), 0.06f, new Color(0.85f, 0.62f, 0.2f), 10, 0.8f);
                cs.v = new Vector3(side * Random.Range(1.6f, 2.6f), Random.Range(2.2f, 3.4f), 0);
            }
            if (hit) { OrbitSfx.Play("blast", 0.35f, 0.08f); shake = Mathf.Max(shake, 0.06f); }
            else OrbitSfx.Play("tick", 0.4f, 0.05f);
        }

        // 🚀 작살선 — 10-18 사장님 「욘두 화살처럼」: 화살이 맞힌 자리들을 꺾여 이어 날고 붉은 꼬리를 남긴 뒤 크게 휘어 배로 돌아온다
        //    판정은 sim.Harpoon 이 쏘는 순간 끝냈다 — 여기선 그 길을 시간차로 그리기만 한다 (조각 수: 구간마다 6조각 × 꼬리 · 머리)
        void HarpoonFx(int hits)
        {
            var muzzle = MuzzleNow();
            System.Collections.Generic.IList<double> path = harpUse < harpFrame.Count ? harpFrame[harpUse++] : (System.Collections.Generic.IList<double>)sim.HarpoonPath;   // 11-10 발마다 제 경로 (작살 폭우 · GPT)
            var pts = new System.Collections.Generic.List<Vector3> { muzzle };
            for (int i = 2; i + 1 < path.Count; i += 2) pts.Add(PxToWorld(path[i], path[i + 1]));
            pts.Add(muzzle);                                                                                  // 돌아오기
            var red = new Color(1f, 0.32f, 0.26f, 0.8f); var head = new Color(1f, 0.86f, 0.8f, 1f);
            Add(glow, muzzle, 0.7f, new Color(1f, 0.45f, 0.35f, 0.8f), 7, 0.09f);                           // 포구 불빛
            float t = 0; const int Steps = 6;
            for (int s = 0; s + 1 < pts.Count; s++)
            {
                bool back = s == pts.Count - 2;
                float T = s == 0 ? HarpFirst : back ? 0.24f : HarpHop;
                Vector3 a = pts[s], b = pts[s + 1], ab = b - a, nrm = new Vector3(-ab.y, ab.x, 0).normalized;
                float bend = back ? 0.55f : s == 0 ? 0.08f : 0.28f;                                           // 꺾여 날기 — 돌아올 땐 크게 휜다
                var ctl = (a + b) / 2 + nrm * ab.magnitude * bend * (s % 2 == 0 ? 1 : -1);
                Vector3 prev = a;
                for (int q = 1; q <= Steps; q++)
                {
                    float u = q / (float)Steps;
                    var cur = (1 - u) * (1 - u) * a + 2 * (1 - u) * u * ctl + u * u * b;
                    float at = t + T * (q - 1) / Steps;
                    var tr = Add(pixel, (prev + cur) / 2, 0.06f, red, 8, 0.4f); tr.a = prev; tr.b = cur; tr.size = 0.13f; tr.age = -at;            // 붉은 꼬리 (그어진 뒤 사라짐)
                    var hd = Add(pixel, prev, 0.05f, head, 9, T / Steps + 0.03f); hd.a = prev; hd.b = cur; hd.size = 0.09f; hd.age = -at;   // 화살 머리
                    var hg = Add(glow, cur, 0.42f, new Color(1f, 0.38f, 0.3f, 0.7f), 7, 0.1f); hg.age = -at;   // 머리 빛 (지나간 자리 잠깐)
                    prev = cur;
                }
                t += T;
                if (!back && s < pts.Count - 2 && hits > 0)
                {
                    var rg = Add(ring, b, 0.55f, new Color(1f, 0.4f, 0.32f, 0.9f), 5, 0.22f); rg.age = -t;         // 맞힌 자리 — 짧은 고리
                    var gl = Add(glow, b, 0.35f, new Color(1f, 0.6f, 0.5f, 0.8f), 7, 0.12f); gl.age = -t;
                }
            }
            if (hits > 0) { OrbitSfx.Play("whoosh", 0.45f, 0.08f); OrbitSfx.Play("clank", 0.55f, 0.05f); shake = Mathf.Max(shake, 0.03f + 0.01f * Mathf.Min(hits, 5)); }
            else OrbitSfx.Play("whoosh", 0.3f, 0.08f);
        }

        // 🚀 전격선 — 쏠 때 포구 번쩍 (구체는 DrawOrbs 가 매 판 그린다 · 09-27)
        void TeslaFx()
        {
            var muzzle = MuzzleNow();
            Add(glow, muzzle, 0.9f, new Color(0.6f, 0.9f, 1f, 0.9f), 7, 0.12f);
            Star(muzzle, new Color(0.75f, 0.95f, 1f), 0.5f, 6, 0.1f);
            OrbitSfx.PlayPitch("launch", 0.3f, 1.8f);
        }
        // 🚀 미사일선 — 발사 연기 · 날아가는 미사일(빨간 머리 + 꼬리 연기) · 닿으면 작은 폭발 (09-27)
        void MissileLaunchFx()
        {
            var muzzle = MuzzleNow();
            Add(glow, muzzle, 0.55f, new Color(1f, 0.7f, 0.45f, 0.8f), 7, 0.08f);
            for (int i = 0; i < 3; i++) { var sm = Add(glow, muzzle, 0.3f, new Color(0.7f, 0.7f, 0.75f, 0.5f), 0, 0.5f); sm.v = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(-0.6f, 0.2f), 0); }
            OrbitSfx.PlayAt("launch", 0.18f, 2.2f, 0.05f);
        }
        void DrawMissiles()
        {
            if (sim.R == null) return;
            float lf = Mathf.Max(0.03f, Time.deltaTime * 1.2f);   // 10-10 프레임이 느려도 깜빡이지 않게
            foreach (var m in sim.R.missiles)
            {
                var p = PxToWorld(m.x, m.y);
                var b = Add(OrbitFxArt.Missile[(int)(Time.time * 30) % 2], p, 0.42f, Color.white, 7, lf);   // 10-10 일제 사격 — 진짜 미사일 몸통이 날아가는 쪽을 본다
                b.sr.sortingOrder = 62; b.sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-(float)m.vy, (float)m.vx) * Mathf.Rad2Deg);
                Add(glow, p, 0.2f, new Color(1f, 0.35f, 0.3f, 0.95f), 7, lf);
                Add(glow, p, 0.42f, new Color(1f, 0.55f, 0.35f, 0.35f), 7, lf);
                if (Random.value < 0.6f) Add(glow, p, 0.16f, new Color(0.85f, 0.85f, 0.9f, 0.45f), 0, 0.35f);   // 꼬리 연기
            }
        }
        void DrawOrbs()
        {
            if (sim.R == null) return;
            float t = Time.time;
            foreach (var o in sim.R.orbs)
            {
                var p = PxToWorld(o.x, o.y); float pul = 0.5f + 0.5f * Mathf.Sin(t * 30 + (float)o.x);
                Add(glow, p, 0.62f + 0.12f * pul, new Color(0.45f, 0.8f, 1f, 0.55f), 7, 0.035f);
                Add(glow, p, 0.26f, new Color(0.9f, 0.98f, 1f, 0.95f), 7, 0.035f);
                if (Random.value < 0.35f) { var q = p + (Vector3)(Random.insideUnitCircle * 0.35f); Zap(p, q, new Color(0.7f, 0.9f, 1f), 0.05f, 0.08f, 3); }
            }
        }
    }
}
