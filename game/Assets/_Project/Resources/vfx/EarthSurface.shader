Shader "SalvageRun/EarthSurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Earth", 2D) = "white" {}
        [HideInInspector] _EarthClock ("Orbit seconds", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float _EarthClock;
            CBUFFER_END

            struct Attributes { float3 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                o.color = v.color * unity_SpriteColor;
                return o;
            }

            float Hash(float2 cell)
            {
                float3 p = frac(cell.xyx * float3(.1031,.1030,.0973));
                p += dot(p,p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Weather(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                            lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }

            // Broken bands of high cloud move over the cloud shapes already painted on p0_0.
            float Cirrus(float3 normal, float seconds, float dither)
            {
                float2 p = normal.xy / (normal.z + 1) * float2(7,17);
                p.x -= floor(seconds * 6) * .017;
                p.y += sin(1.4*p.x + .8*p.y) * .56;
                float field = .64*Weather(p+32) + .25*Weather(p*2.8) + .11*Weather(p*6);
                return floor(saturate((field-.585)*4.6) * 3 + dither) / 3;
            }

            // Population follows the painted land, densest along the eastern seaboard.
            float Cities(float2 cell, float3 albedo)
            {
                float land = step(albedo.b * 1.7 + .009, min(albedo.r,albedo.g));
                float2 d = cell - float2(90,87);
                float corridor = saturate(1 - abs(d.x + .76*d.y) * .1);
                float density = Hash(floor(cell/3));
                float seed = Hash(cell+17);
                float city = step(.988 - (.056 + .34*corridor)*density*density,seed);
                return land * city * (.18 + density*(.28 + .38*Hash(cell+29)));
            }

            half4 Frag(Varyings i):SV_Target
            {
                // Lock every shade, city and cloud to the source texel, even during a zoom.
                float2 cell = floor(i.uv * _MainTex_TexelSize.zw);
                float2 uv = (cell + .5) * _MainTex_TexelSize.xy;
                half4 src = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                clip(src.a-.5);
                float2 xy = (uv*128 - float2(63.5,64)) / float2(57.6,58.6);
                float3 n = float3(xy,sqrt(saturate(1-dot(xy,xy))));
                float2 b = frac(.5 * cell);
                float dither = frac(b.x + 1.5*b.y + .125);

                // A slow shift of the terminator, with a fixed upper-left key light.
                float theta = _EarthClock * .2617994;
                float3 sun = normalize(float3(-.89,.46,.26 + .31*cos(theta)));
                float incidence = dot(n,sun);
                float day = floor(5*smoothstep(-.20,.22,incidence) + dither)/5;
                float direct = floor(5*saturate(incidence) + dither)/5;
                float sea = step(max(src.r,src.g)*1.55+.012,src.b);
                float3 lit = src.rgb * (.75 + .55*direct);
                lit += sea * float3(.002,.044,.128) * (.32+.68*direct);
                float reflection = saturate((dot(n,normalize(sun+float3(0,0,1)))-.925)*13.34);
                lit += sea * floor(reflection*3+dither) * float3(.008,.045,.052);

                float lights = Cities(float2(cell.x,127-cell.y),src.rgb);
                float3 night = src.rgb * float3(.062,.085,.16) + float3(.002,.005,.016);
                night += lights * float3(1,.44,.076) + lights*lights*float3(0,.15,.12);
                float3 surface = lerp(night,lit,day);
                float clouds = Cirrus(n,_EarthClock,dither) * smoothstep(.09,.48,n.z);
                surface = lerp(surface,lerp(float3(.036,.060,.123),float3(.77,.88,1),day),
                               clouds * (.18+.12*direct));

                // The atmosphere falls inside the existing alpha silhouette.
                float air = 1 - smoothstep(.04,.49,n.z);
                air = floor(air*4+dither)/4;
                float3 rim = lerp(float3(.016,.072,.192),float3(.11,.62,.97),day);
                surface = lerp(surface,rim,air * (.46 + day*.32));
                surface += air * direct * float3(.20,.27,.25);
                return half4(surface,src.a) * i.color;
            }
            ENDHLSL
        }
    }
}

