using UnityEngine;

namespace SalvageRun.Orbit
{
    // 💥 터짐 효과 — 번개 · 전탄 고리 · 별 · 눈꽃 · 불덩이 (11-21 SweepGameEvents.cs 에서 나눔)
    public partial class SweepGame
    {
        // ⚡ 지그재그 번개 — a→b 를 여러 마디로 (빔 둘레를 감거나 튄다). 하얀 심지 + 색 테두리
        void Zap(Vector3 a, Vector3 b, Color c, float life, float jit, int seg = 7)
        {
            if (fx.Count > 820) return;
            var prev = a; var d = b - a; var nrm = new Vector3(-d.y, d.x).normalized;
            for (int i = 1; i <= seg; i++)
            {
                float u = (float)i / seg;
                var q = i == seg ? b : a + d * u + nrm * Random.Range(-jit, jit);
                var h = Add(pixel, prev, 0.05f, new Color(c.r, c.g, c.b, 0.45f), 8, life); h.a = prev; h.b = q; h.size = 0.12f;
                var k = Add(pixel, prev, 0.05f, new Color(1f, 1f, 1f, 0.95f), 8, life * 0.8f); k.a = prev; k.b = q; k.size = 0.035f;
                prev = q;
            }
        }
        // ✦ 별빛살 — 맞는 자리에서 사방으로 가는 선
        /// <summary>🖱 11-13 전탄 착탄 자리 — 원 테두리가 바깥에서 퍼지며 자리를 찍고, 가운데 빛 · 흔들림 (그 뒤 원 안으로 포대마다 떨어진다)</summary>
        void VolleyRingFx(Vector3 at, float rw)
        {
            var amber = new Color(1f, 0.67f, 0.27f);
            Add(thickRing ?? (thickRing = Ring(64, 0.8f)), at, 0.1f, new Color(amber.r, amber.g, amber.b, 0.9f), 5, 0.3f, rw * 2f);
            var r2 = Add(ring, at, 0.1f, new Color(1f, 0.9f, 0.7f, 0.6f), 5, 0.4f, rw * 2.3f); r2.age = -0.06f;
            Add(glow, at, rw * 1.2f, new Color(1f, 0.7f, 0.35f, 0.3f), 7, 0.2f);
            Star(at, new Color(1f, 0.93f, 0.7f), 0.6f, 8, 0.16f);
            shake = Mathf.Max(shake, 0.4f); punch = Mathf.Max(punch, 1f);
        }
        void Star(Vector3 at, Color c, float r, int n, float life = 0.18f)
        {
            if (fx.Count > 820) return;
            float a0 = Random.value * 6.283f;
            for (int i = 0; i < n; i++)
            {
                float a = a0 + i * 6.283f / n + Random.Range(-0.15f, 0.15f), L = r * Random.Range(0.55f, 1f);
                var e = at + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * L;
                var ln = Add(pixel, at, 0.05f, new Color(c.r, c.g, c.b, 0.9f), 8, life); ln.a = at; ln.b = e; ln.size = 0.05f;
            }
            Add(glow, at, r * 0.9f, new Color(1f, 0.97f, 0.9f, 0.85f), 7, life * 0.8f);
        }
        // 💥 불덩이 — 한 프레임 3개까지 (연쇄 폭발이 쏟아져도 화면이 안 덮이게)
        int fireballsThisFrame;
        // ❄ 서리 원 눈꽃 — 범위가 커지면 하나를 키우지 않고 여러 개로 채운다 (09-27 사장님 「커질수록 1개로 커지지 말고 여러 개」)
        void FrostFlakes(Vector3 c, float R)
        {
            var ff = OrbitFxArt.Frost; const float Art = 96f / 36f;                    // 눈꽃 가지 끝 = 그림 폭의 37.5%
            float rb = Mathf.Min(R, 0.5f);                                            // 눈꽃 하나가 덮는 반지름 (월드)
            Add(glow, c, R * 2.4f, new Color(0.8f, 0.93f, 1f, 0.6f), 7, 0.14f);   // 11-16 맞는 자리 흰 섬광 (미리보기에서 옅어 잔해에 섞였다)
            void Flake(Vector3 at, float r) { var fr = Make(ff[0], at, r * 2 * Art, Color.white, 58); fr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 60f)); frameFx.Add(new FrameFx { sr = fr, f = ff, fps = 22 }); }
            Flake(c, rb);
            if (R <= rb * 1.3f) return;
            float ring = R - rb * 0.8f, sr = rb * 0.8f;
            int n = Mathf.Clamp(Mathf.RoundToInt(2 * Mathf.PI * ring / (sr * 1.8f)), 3, 8);
            float a0 = Random.Range(0f, Mathf.PI * 2);
            for (int k = 0; k < n; k++) { float an = a0 + k * Mathf.PI * 2 / n; Flake(c + new Vector3(Mathf.Cos(an) * ring, Mathf.Sin(an) * ring, 0), sr); }
        }
        // 💥 폭발 — 하나를 키우지 않고 범위를 여러 개로 채운다 (서리 눈꽃과 같은 방식 · 09-27 사장님 「커질수록 여러 개」)
        void FireFill(Vector3 at, float R)
        {
            const float Fill = 0.95f;                                                  // 폭발 그림이 가장 클 때 판 폭의 95%
            float rb = Mathf.Min(R, 0.45f);
            Fireball(at, rb * 2 / Fill / 1.2f, 99f);
            if (R <= rb * 1.3f) return;
            float ring = R - rb * 0.8f, sr = rb * 0.75f;
            int n = Mathf.Clamp(Mathf.RoundToInt(2 * Mathf.PI * ring / (sr * 1.8f)), 3, 7);
            float a0 = Random.Range(0f, Mathf.PI * 2);
            for (int k = 0; k < n && fireballsThisFrame < 3; k++) { float an = a0 + k * Mathf.PI * 2 / n; Fireball(at + new Vector3(Mathf.Cos(an) * ring, Mathf.Sin(an) * ring, 0), sr * 2 / Fill / 1.2f, 99f); }
        }
        void Fireball(Vector3 at, float R, float cap = 0.7f)
        {
            if (fireballsThisFrame >= 3 || fx.Count > 760) { Add(glow, at, R * 1.0f, new Color(1f, 0.6f, 0.3f, 0.22f), 7, 0.2f); return; }
            fireballsThisFrame++;
            LoadAnims();
            if (animExplode != null)
            {   // 💥 픽셀랩 폭발 9장 — 한 번 재생
                var sr = MakeAnim(animExplode[0], at, Mathf.Min(R * 1.2f, cap), new Color(1, 1, 1, 0.9f), 58);   // 판 전체 기준 · 폭발 반지름에 맞춤
                sr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0, 4) * 90);
                frameFx.Add(new FrameFx { sr = sr, f = animExplode, fps = 20 });
            }
            else
            {
                Add(glow, at, R * 2.6f, new Color(1f, 0.42f, 0.12f, 0.55f), 7, 0.42f);
                Add(glow, at, R * 1.5f, new Color(1f, 0.78f, 0.35f, 0.85f), 7, 0.28f);
                Add(glow, at, R * 0.7f, new Color(1f, 1f, 0.95f, 1f), 7, 0.16f);
            }
            Star(at, new Color(1f, 0.8f, 0.4f), R * 1.4f, 9, 0.24f);
            for (int i = 0; i < 6; i++) Add(pixel, at, Random.Range(0.08f, 0.14f), new Color(1f, Random.Range(0.5f, 0.85f), 0.25f), 0, Random.Range(0.4f, 0.7f)).v = (Vector3)(Random.insideUnitCircle.normalized * Random.Range(2f, 5f) * R);
        }
    }
}
