using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    /// <summary>
    /// 🪐 행성 다섯 그림 — 코드로 한 번 그려 둔다 (지구 · 달 · 화성 · 목성 · 토성). 빛은 왼쪽 위에서.
    /// 토성 고리는 뒤 · 앞 두 장으로 나눠 행성을 감싸게 한다 (뒤 → 행성 → 앞).
    /// </summary>
    public static class PlanetArt
    {
        const int N = 256;
        static readonly Sprite[] cache = new Sprite[SweepSim.Orbits.Length];
        static Sprite ringBack, ringFront;

        // 🔴 ?? 는 쓰지 않는다 — Play 를 멈추면 유니티가 그림을 지우는데 C# 참조는 남는다. 유니티식 == null 로 봐야 다시 그린다
        public static Sprite Get(int kind) {
            if (kind == SweepSim.Mobius && cache[kind] == null) cache[kind] = MobiusGlobe();
            if (cache[kind] == null) cache[kind] = (kind == 5 || kind >= 9) && Resources.Load<Sprite>("planet_anim/p" + kind + "_0") is Sprite ce ? ce : Make(kind < 5 ? kind : kind >= 9 ? 1 : new[] { 1, 4, 3, 1 }[kind - 5]); return cache[kind]; }   // 소행성대 = 세레스 도트 (09-26 밤 — 달 그림을 빌려 써서 달과 똑같았다)   // 새 행성 넷은 픽셀랩 그림이 없을 때만 비슷한 것으로
        /// <summary>🪐 조종실 항로 다이얼 · 트리 아이콘용 — 출동 화면과 같은 픽셀랩 그림(첫 장)이 있으면 그것, 없으면 Get.
        /// 09-29 사장님 「조종석에서 고른 행성이랑 실제 행성이 다른 경우」: 다이얼은 코드 그림을 써서 천왕성 = 토성 무늬 · 해왕성 = 목성 무늬 · 카이퍼 = 달로 보였다</summary>
        public static Sprite Icon(int kind)
        {
            if (kind == SweepSim.Mobius) return Get(kind);
            if (icon[kind] == null) { var s = Resources.Load<Sprite>("planet_anim/p" + kind + "_0"); icon[kind] = s != null ? s : Get(kind); }
            return icon[kind];
        }
        static readonly Sprite[] icon = new Sprite[SweepSim.Orbits.Length];
        // Bake one snapped, full-rect globe for the bridge, combat and the navigation icon.
        // The two passes make the crossing dip behind the planet before it comes forward.
        static Sprite MobiusGlobe()
        {
            const int size=192;
            const float mid=size*.5f, radius=53;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false) {
                name="Möbius", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
            };
            var px=new Color32[size*size];
            Color32 Rgb(int n) => new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255);
            Color32[] gas = System.Array.ConvertAll(new[] {
                0x080c22,0x0d1933,0x122649,0x133d56,0x115364,0x127078,
                0x208e91,0x2cafaa,0x57cebb,0x83e5cd,0xb9f9dd,0xf0ffea },Rgb);
            Color32[] metal = System.Array.ConvertAll(new[] {
                0x432340,0x814447,0xb45b35,0xec8739,0xffbb54,0xffde86,0xfff5c7 },Rgb);

            void Weave(bool front)
            {
                for(int j=0;j<=1152;j++)
                {
                    float a=(j/1152f+(front?-.5f:.5f))*Mathf.PI;
                    float x=91*Mathf.Sin(a), y=38*Mathf.Sin(2*a);
                    float dx=91*Mathf.Cos(a), dy=76*Mathf.Cos(2*a);
                    float inv=1/Mathf.Sqrt(dx*dx+dy*dy);
                    float twist=Mathf.Cos(2*a+.6f);
                    for(int k=-14;k<=14;k++)
                    {
                        float h=k*.5f;
                        if(Mathf.Abs(h)>1.3f+2.2f*Mathf.Abs(twist) && Mathf.Abs(k)!=12)continue;
                        float u=x-dy*inv*h, v=y+dx*inv*h;
                        int ix=Mathf.FloorToInt(mid+.978f*u-.208f*v);
                        int iy=Mathf.FloorToInt(mid+.208f*u+.978f*v);
                        if(ix<0 || ix>=size || iy<0 || iy>=size)continue;
                        float sheen=1.8f*Mathf.Cos(a*4+.8f)+twist*h;
                        int tone=2+Mathf.RoundToInt(sheen)+(front?1:0);
                        if(k==0||k==1)tone=front?6:4;
                        if(Mathf.Abs(k)==12)tone=front?3:1;
                        px[iy*size+ix]=metal[Mathf.Clamp(tone,0,6)];
                    }
                }
            }
            Weave(false);
            var key=new Vector3(-.65f,.63f,.38f).normalized;
            for(int iy=0;iy<size;iy++)
            for(int ix=0;ix<size;ix++)
            {
                float x=(ix+.5f-mid)/radius,y=(iy+.5f-mid)/radius;
                if(x*x+y*y>1)continue;
                float z=Mathf.Sqrt(1-x*x-y*y);
                float u=Mathf.Atan2(x,z),v=Mathf.Asin(y)+.22f*x;
                float curl=Mathf.PerlinNoise(u*2.1f+8,v*5+42)-.5f;
                float swirls=Mathf.PerlinNoise(u*4.7f+35,v*11+curl*2+4);
                float belt=Mathf.Sin(19*v+curl*3+swirls*1.4f);
                float foam=Mathf.PerlinNoise(u*8+22,53+v*36+3*curl+belt);
                float diffuse=Mathf.Max(0,Vector3.Dot(key,new Vector3(x,y,z)));
                float albedo=.75f+.12f*belt+.15f*curl+.45f*foam;
                float limb=Mathf.Pow(1-z,3);
                float shade=(1.6f+7.3f*diffuse)*albedo+limb*6;
                if(foam>.68f && belt>-.2f) shade+=1.5f;
                if(z<.18f)shade=6f+4f*diffuse;
                px[iy*size+ix]=gas[Mathf.Clamp(Mathf.RoundToInt(shade),0,11)];
            }
            Weave(true);
            tex.SetPixels32(px); tex.Apply(false,true);
            return Sprite.Create(tex,new Rect(0,0,size,size),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }

        public static Sprite RingBack { get { if (ringBack == null) ringBack = Ring(false); return ringBack; } }
        public static Sprite RingFront { get { if (ringFront == null) ringFront = Ring(true); return ringFront; } }

        static float Fbm(float x, float y, int oct)
        {
            float s = 0, a = 0.5f, f = 1;
            for (int i = 0; i < oct; i++) { s += a * Mathf.PerlinNoise(x * f + 17.3f * i, y * f + 5.1f * i); a *= 0.5f; f *= 2.05f; }
            return s / (1 - Mathf.Pow(0.5f, oct));
        }

        static Sprite Make(int kind)
        {
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            var L = new Vector3(-0.55f, 0.5f, 0.67f).normalized;
            // 달 크레이터 자리 (고정)
            var rnd = new System.Random(11);
            var craters = new Vector3[26];
            for (int i = 0; i < craters.Length; i++) craters[i] = new Vector3((float)rnd.NextDouble() * 1.8f - 0.9f, (float)rnd.NextDouble() * 1.8f - 0.9f, 0.03f + (float)rnd.NextDouble() * (i < 5 ? 0.13f : 0.06f));
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float nx = (x + 0.5f) / N * 2 - 1, ny = (y + 0.5f) / N * 2 - 1, r2 = nx * nx + ny * ny;
                    if (r2 > 1) { px[y * N + x] = new Color32(0, 0, 0, 0); continue; }
                    float nz = Mathf.Sqrt(1 - r2);
                    float lon = Mathf.Atan2(nx, nz), lat = Mathf.Asin(Mathf.Clamp(ny, -1, 1));
                    float u = lon / Mathf.PI + 1, v = lat / Mathf.PI + 0.5f;
                    Color c;
                    switch (kind)
                    {
                        case 0:   // 지구 — 바다 · 대륙 · 얼음 · 구름
                        {
                            float land = Fbm(u * 3.2f, v * 3.6f, 5);
                            c = Color.Lerp(new Color(0.09f, 0.24f, 0.56f), new Color(0.18f, 0.42f, 0.78f), Fbm(u * 6, v * 6, 3));
                            if (land > 0.56f) c = Color.Lerp(new Color(0.24f, 0.5f, 0.24f), new Color(0.55f, 0.48f, 0.3f), Mathf.InverseLerp(0.56f, 0.8f, land));
                            if (Mathf.Abs(lat) > 1.2f) c = Color.Lerp(c, new Color(0.92f, 0.95f, 1f), Mathf.InverseLerp(1.2f, 1.32f, Mathf.Abs(lat)));
                            float cl = Fbm(u * 5 + 3, v * 9, 4);
                            if (cl > 0.55f) c = Color.Lerp(c, Color.white, Mathf.InverseLerp(0.55f, 0.75f, cl) * 0.85f);
                            break;
                        }
                        case 1:   // 달 — 회색 · 어두운 바다 · 크레이터
                        {
                            float g = 0.58f + 0.12f * (Fbm(u * 5, v * 5, 4) - 0.5f);
                            if (Fbm(u * 1.7f + 9, v * 1.9f, 3) > 0.58f) g -= 0.14f;
                            foreach (var cr in craters)
                            {
                                float dx = nx - cr.x, dy = ny - cr.y, d = Mathf.Sqrt(dx * dx + dy * dy);
                                if (d < cr.z) g -= 0.1f * (1 - d / cr.z);
                                else if (d < cr.z * 1.25f) g += 0.06f;
                            }
                            c = new Color(g, g * 0.98f, g * 0.95f);
                            break;
                        }
                        case 2:   // 화성 — 녹슨 땅 · 어두운 무늬 · 극관
                        {
                            float n1 = Fbm(u * 4, v * 4, 5);
                            c = Color.Lerp(new Color(0.78f, 0.38f, 0.2f), new Color(0.52f, 0.22f, 0.13f), Mathf.InverseLerp(0.45f, 0.7f, n1));
                            c = Color.Lerp(c, new Color(0.88f, 0.55f, 0.32f), Mathf.Clamp01((0.4f - n1) * 3));
                            if (lat > 1.22f) c = Color.Lerp(c, new Color(0.95f, 0.93f, 0.9f), Mathf.InverseLerp(1.22f, 1.3f, lat));
                            break;
                        }
                        case 3:   // 목성 — 줄무늬 · 대적점
                        {
                            float w = Fbm(u * 2.5f, v * 6, 3);
                            float band = Mathf.Sin(lat * 13f + w * 3f);
                            c = band > 0.35f ? new Color(0.93f, 0.86f, 0.74f) : band > -0.3f ? new Color(0.82f, 0.62f, 0.44f) : new Color(0.62f, 0.42f, 0.3f);
                            c = Color.Lerp(c, new Color(0.85f, 0.75f, 0.65f), Fbm(u * 12, v * 30, 2) * 0.25f);
                            float sx = (lon - 0.45f) / 0.32f, sy = (lat + 0.38f) / 0.13f;
                            float sp = sx * sx + sy * sy;
                            if (sp < 1) c = Color.Lerp(new Color(0.78f, 0.34f, 0.24f), c, sp * sp);
                            break;
                        }
                        default:  // 토성 — 옅은 금빛 줄
                        {
                            float band = Mathf.Sin(lat * 10f + Fbm(u * 2, v * 5, 2) * 1.5f);
                            c = Color.Lerp(new Color(0.9f, 0.82f, 0.6f), new Color(0.78f, 0.66f, 0.45f), band * 0.5f + 0.5f);
                            break;
                        }
                    }
                    // 빛 — 왼쪽 위에서 · 가장자리는 어둡게 (대기 있는 행성은 가장자리 살짝 푸르게/밝게)
                    float lam = Mathf.Max(0, nx * L.x + ny * L.y + nz * L.z);
                    float shade = 0.16f + 0.9f * Mathf.Pow(lam, 0.85f);
                    c *= shade;
                    if (kind == 0) c = Color.Lerp(c, new Color(0.45f, 0.7f, 1f), Mathf.Pow(1 - nz, 3) * 0.5f * lam);
                    float edge = Mathf.Clamp01((1 - Mathf.Sqrt(r2)) * N * 0.5f);   // 테두리 부드럽게
                    c.a = edge;
                    px[y * N + x] = c;
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N / 2f);   // 지름 2 유닛
        }

        // 토성 고리 — 납작하게 눌러 쓴다. front = 아래 반쪽만 (행성 앞을 지나는 부분)
        static Sprite Ring(bool front)
        {
            const int M = 512;
            var tex = new Texture2D(M, M, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[M * M];
            for (int y = 0; y < M; y++)
                for (int x = 0; x < M; x++)
                {
                    float nx = (x + 0.5f) / M * 2 - 1, ny = (y + 0.5f) / M * 2 - 1, r = Mathf.Sqrt(nx * nx + ny * ny);
                    Color c = new Color(0, 0, 0, 0);
                    if (r > 0.6f && r < 1f && (!front || ny < 0))
                    {
                        float t = Mathf.InverseLerp(0.6f, 1f, r);
                        float a = 0.55f + 0.3f * Mathf.Sin(t * 38f) * Mathf.Sin(t * 7f);
                        if (t > 0.62f && t < 0.68f) a *= 0.15f;                  // 카시니 틈
                        a *= Mathf.Clamp01((1 - r) * 40) * Mathf.Clamp01((r - 0.6f) * 40);
                        c = Color.Lerp(new Color(0.95f, 0.88f, 0.7f), new Color(0.75f, 0.64f, 0.46f), t);
                        c.a = Mathf.Clamp01(a);
                    }
                    px[y * M + x] = c;
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, M, M), new Vector2(0.5f, 0.5f), M / 2f);
        }
    }
}
