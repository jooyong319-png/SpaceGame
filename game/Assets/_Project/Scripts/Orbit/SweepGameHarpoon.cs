using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // 🏹 11-28 작살선 그림 — PixelLab 그림 없이 코드로 그린다 (사장님 「작살선은 너가 만드는 게 낫겠어 픽셀랩보다」)
    //    화살 = 검정 바깥선 · 진홍 꼬리 · 흰 심 · 미늘 두 갈래 / 맞음 = 각진 X 섬광 · 꿰뚫는 줄 · 네모 조각 / 각성 = 꺾쇠 조준 → 굵은 금색 작살 일제 발사
    //    🔴 둥근 빛 · 원형 번짐 없음 (얇은 선 · 꺾쇠 · 네모만)
    public partial class SweepGame
    {
        static readonly Color HarpRed = new Color(1f, 0.32f, 0.27f, 1f), HarpCore = new Color(1f, 0.95f, 0.9f, 1f), HarpGold = new Color(1f, 0.85f, 0.42f, 1f), HarpEdge = new Color(0.06f, 0f, 0.02f, 0.75f);
        Vector3 harpMuzzle; bool harpWarm;
        /// <summary>출동 중 작살선이면 효과 그릇을 미리 채운다 — 첫 각성 때 수백 개를 새로 만들어 60ms 멈칫 (11-28 측정)</summary>
        void HarpPrewarm()
        {
            if (harpWarm || sim.Ship != SweepSim.HarpoonShip || sim.R == null || sim.R.over) return;
            harpWarm = true; if (VAwkOn == null) { } if (VMuzzle == null) { }                                // 각성 켜짐 그림도 미리 불러 둠 (첫 각성 멈칫)
            for (int i = pool.Count + fx.Count; i < 700; i++) { var go = new GameObject("fx"); go.transform.SetParent(transform); var sr = go.AddComponent<SpriteRenderer>(); go.SetActive(false); pool.Push(sr); }   // 임시값: 700
        }

        /// <summary>남는 선 (kind 8 — 그어진 뒤 가늘어지며 사라짐)</summary>
        P HLine(Vector3 a, Vector3 b, float w, Color c, float life, float delay, int order)
        {
            var p = Add(pixel, (a + b) / 2, 0.06f, c, 8, life); p.a = a; p.b = b; p.size = w; p.age = -delay; p.sr.sortingOrder = order; return p;
        }

        /// <summary>포구 — 진행 쪽으로 긴 날 하나 · 비스듬한 날 둘 · 가로 막대 (각진 섬광)</summary>
        void HarpMuzzleFx(Vector3 at, float ang, float k)
        {
            var d = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0); var n = new Vector3(-d.y, d.x, 0);
            float s = 0.34f * OrthoBase / 6f * k;   // 임시값: 섬광 길이
            HLine(at, at + d * s * 1.7f, 0.16f * k, HarpCore, 0.07f, 0, 152);
            HLine(at, at + (d * 0.75f + n * 0.65f) * s * 0.8f, 0.1f * k, HarpRed, 0.08f, 0, 151);
            HLine(at, at + (d * 0.75f - n * 0.65f) * s * 0.8f, 0.1f * k, HarpRed, 0.08f, 0, 151);
            HLine(at - n * s * 0.45f, at + n * s * 0.45f, 0.08f * k, HarpCore, 0.05f, 0, 151);
        }

        /// <summary>맞음 — 각진 X 섬광 · 진행 방향으로 꿰뚫는 줄 · 앞쪽 부채꼴 네모 조각</summary>
        void HarpSparkFx(Vector3 at, Vector3 dir, float k, float delay)
        {
            if (dir.sqrMagnitude < 1e-6f) dir = Vector3.up; dir.Normalize();
            var n = new Vector3(-dir.y, dir.x, 0); float s = 0.3f * OrthoBase / 6f * k * DepthAt(at);   // 임시값: 섬광 크기
            HLine(at - (dir + n) * s * 0.5f, at + (dir + n) * s * 0.5f, 0.1f * k, HarpCore, 0.09f, delay, 118);
            HLine(at - (dir - n) * s * 0.5f, at + (dir - n) * s * 0.5f, 0.1f * k, HarpCore, 0.09f, delay, 118);
            float baseA = Mathf.Atan2(dir.y, dir.x);
            for (int i = 0; i < 2; i++)
            {
                float a = baseA + Random.Range(-0.75f, 0.75f), sp = Random.Range(2f, 4f) * k * OrthoBase / 6f;   // 임시값: 조각 2개 · 속도 (11-28 랙 — 5개 · 꿰뚫는 줄 뺌)
                var q = Add(pixel, at, 0.055f * k, i % 2 == 0 ? HarpRed : HarpGold, 0, 0.26f);
                q.v = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * sp; q.age = -delay; q.sr.sortingOrder = 118;
            }
        }

        /// <summary>✨ 각성 조준 — 표적 둘레 꺾쇠 넷이 크게 떴다가 좁혀 잠기고, 작살이 닿을 때 하얗게 번쩍</summary>
        void HarpLockFx(Vector3 at, int index)
        {
            float r = 0.36f * OrthoBase / 6f * DepthAt(at), d0 = index * 0.03f;   // 임시값: 꺾쇠 반경 · 차례 간격
            Brackets(at, r, HarpRed, HarpFirst + 0.06f, d0, 0.05f);
            Brackets(at, r * 0.85f, HarpCore, 0.1f, HarpFirst, 0.06f);
        }
        void Brackets(Vector3 c, float r, Color col, float life, float delay, float w)
        {
            float L = r * 0.45f;
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1 : 1, sy = i < 2 ? -1 : 1; var corner = c + new Vector3(sx * r, sy * r, 0);
                HLine(corner, corner - new Vector3(sx * L, 0, 0), w, col, life, delay, 119);
                HLine(corner, corner - new Vector3(0, sy * L, 0), w, col, life, delay, 119);
            }
        }

        /// <summary>🏹 작살 한 발 — 포구 → 맞힌 자리들 → 포구 (경로는 sim.HarpoonLog · 같은 프레임 여러 발이면 각성 일제 발사)</summary>
        void HarpoonFx(int hits)
        {
            System.Collections.Generic.IList<double> path = harpUse < harpFrame.Count ? harpFrame[harpUse++] : (System.Collections.Generic.IList<double>)sim.HarpoonPath;   // 발마다 제 경로 (각성은 한 프레임 여러 발)
            bool awk = harpFrame.Count > 1, first = !awk || harpUse <= 1;
            var muzzle = !first ? harpMuzzle : sim.R != null && !sim.R.over ? ShotFrom() : new Vector3(0, camBase - OrthoBase - 0.4f, 0);   // 각성 일제 발사는 포구 섬광 한 번만
            harpMuzzle = muzzle;
            var pts = new System.Collections.Generic.List<Vector3> { muzzle };
            for (int i = 2; i + 1 < path.Count; i += 2) pts.Add(PxToWorld(path[i], path[i + 1]));
            pts.Add(muzzle);                                                                                  // 돌아오기
            float W = awk ? 1.2f : 1f;                                                                        // 임시값: 굵기 배율 (11-28 사장님 「좀 더 얇게」 → 바깥선 0.17 · 꼬리 0.11 · 심 0.04 · 머리 0.09)
            Color headC = awk ? HarpGold : HarpCore;
            float t = 0; int Steps = awk ? 2 : 3;                                                            // 임시값: 구간당 조각 — 11-28 사장님 「랙」 측정: 한 발 300조각 · 늘 1천 개 떠 있음 → 평타 3 · 각성 2
            for (int s = 0; s + 1 < pts.Count; s++)
            {
                bool back = s == pts.Count - 2;
                if (back && awk) break;                                                                       // 각성 일제 발사는 돌아오는 길을 안 그림 (화면이 주황으로 덮임 · PM 검수)
                float T = s == 0 ? HarpFirst : back ? 0.24f : HarpHop;                                       // SweepGameLate 가 같은 값으로 결과를 미룬다
                Vector3 a = pts[s], b = pts[s + 1], ab = b - a, nrm = new Vector3(-ab.y, ab.x, 0).normalized;
                float bend = back ? 0.55f : s == 0 ? 0.08f : 0.28f;                                           // 꺾여 날기 — 돌아올 땐 크게 휜다
                var ctl = (a + b) / 2 + nrm * ab.magnitude * bend * (s % 2 == 0 ? 1 : -1);
                float lift = PerspectiveOn ? (back ? 0.12f : 0.22f) : 0;                                      // 임시값: 원근 포물선 — 구간 전체에 한 번
                Vector3 prev = a;
                for (int q = 1; q <= Steps; q++)
                {
                    float u = q / (float)Steps;
                    var cur = (1 - u) * (1 - u) * a + 2 * (1 - u) * u * ctl + u * u * b; cur.y += lift * 4f * u * (1f - u);
                    float at = t + T * (q - 1) / Steps, life = back ? 0.22f : 0.4f;
                    if (!awk) HLine(prev, cur, 0.17f, HarpEdge, life, at, 39);                                       // 검정 바깥선
                    HLine(prev, cur, 0.11f * W, HarpRed, awk ? 0.28f : life, at, 41);                              // 진홍 꼬리
                    float hl = T / Steps + 0.03f;
                    var hd = Add(pixel, prev, 0.05f, headC, 9, hl); hd.a = prev; hd.b = cur; hd.size = (awk ? 0.1f : 0.09f) * W; hd.age = -at; hd.v = new Vector3(0, 0, 1); hd.sr.sortingOrder = 43;   // 화살 머리 (v.z=1: 포물선 · 깊이는 이미 점에 들어감)
                    prev = cur;
                }
                t += T;
                if (!back && s < pts.Count - 2 && hits > 0)
                {   // 맞힌 자리 — 꿰뚫고 꺾이는 점 (다음 구간 쪽으로 조각이 튄다) · 각성은 첫 표적만 크게
                    if (!awk) HarpSparkFx(b, pts[s + 2] - b, s == 0 ? 1.3f : 1f, t);
                    else if (s == 0) HarpSparkFx(b, b - a, 1.6f, t);
                }
            }
            if (!first) return;
            if (hits > 0) { OrbitSfx.Play("whoosh", 0.45f, 0.08f); OrbitSfx.Play("clank", 0.55f, 0.05f); shake = Mathf.Max(shake, awk ? 0.12f : 0.03f + 0.01f * Mathf.Min(hits, 5)); }
            else OrbitSfx.Play("whoosh", 0.3f, 0.08f);
        }
    }
}
