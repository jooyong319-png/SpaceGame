Shader "SalvageRun/DebrisReflection"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _PlanetLight ("Linear tint and radius", Vector) = (0,0,0,1)
        [HideInInspector] _RimLight ("Facing edge tint and focus", Vector) = (0,0,0,7.3)
        [HideInInspector] _Relief ("Facet contrast", Range(0,1)) = 0
        [HideInInspector] _Glint ("Metal highlights", Float) = 1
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
                float4 _PlanetLight;
                float4 _RimLight;
                float _Relief;
                float _Glint;
            CBUFFER_END

            struct Attributes { float3 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings
            {
                float4 positionCS:SV_POSITION;
                float2 uv:TEXCOORD0;
                float2 world:TEXCOORD1;
                half4 color:COLOR;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(world);
                o.world = world.xy;
                o.uv = v.uv;
                o.color = v.color * unity_SpriteColor;
                return o;
            }

            half MetalHeight(float2 uv)
            {
                half4 s = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                return dot(s.rgb,half3(.25,.60,.15))*s.a;
            }

            half4 Frag(Varyings i):SV_Target
            {
                // The planet is at world origin. Project its direction onto the rotating
                // sprite's axes, even when Unity has batched the vertices in world space.
                float2 toPlanet = -i.world;
                float2 screenDir = float2(dot(ddx(i.world),toPlanet),dot(ddy(i.world),toPlanet));
                float2 localDir = (ddx(i.uv)*screenDir.x + ddy(i.uv)*screenDir.y)*_MainTex_TexelSize.zw;
                float2 light = localDir * rsqrt(max(1e-12,dot(localDir,localDir)));
                float nearSide = saturate(_PlanetLight.w/max(.01,length(toPlanet)));
                float strength = .53 + .47*nearSide;

                // Use the original texels for both the relief and the specular step.
                float2 texel = _MainTex_TexelSize.xy;
                float2 uv = (floor(i.uv*_MainTex_TexelSize.zw)+.5)*texel;
                half4 src = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                float2 dx = float2(texel.x,0), dy = float2(0,texel.y);
                float2 slope = float2(MetalHeight(uv-dx)-MetalHeight(uv+dx),
                                      MetalHeight(uv-dy)-MetalHeight(uv+dy));
                float2 p = uv*2-1;
                float facing = dot(p,light);
                float ridge = clamp(dot(slope,light)*1.65,-.55,1);
                float exposure = smoothstep(-.32,.71,facing+.39*ridge);
                exposure = floor(exposure*5+.5)*.2;

                half value = dot(src.rgb,half3(.25,.60,.15));
                half chroma = max(src.r,max(src.g,src.b))-min(src.r,min(src.g,src.b));
                half metal = smoothstep(.009,.062-.032*_Relief,value)*(1-.58*smoothstep(.24,.69,chroma));
                // Change hue on the bevels facing the planet. Keep the outline and dark side intact.
                half edge = smoothstep(.37,.85,facing+.24*saturate(ridge));
                half3 tint = lerp(_PlanetLight.rgb,_RimLight.rgb,edge);
                // Tint the existing highlights and reserve their brightest values for weapon light.
                half3 base = src.rgb*(1-(.30+.24*_Relief)*smoothstep(.04,.72,-facing));
                half3 reflected = base*(.30+.70*tint) + tint*(1-base)*(.16+.17*value+.15*saturate(ridge));
                // Reveal dark mechanical seams without painting over the outer black contour.
                reflected += tint*(1-reflected)*(.14*_Relief*saturate(.39+ridge));
                half3 bounce = lerp(base,reflected,exposure*lerp(strength,1,.48*_Relief));
                // A rotating panel catches a narrow glint, without a time-based flash.
                float facet = dot(p-light*.55,float2(.864,.504))+.085*ridge;
                float glint = floor(3.5*saturate(1-abs(facet)*_RimLight.w))/3;
                glint *= smoothstep(-.08,.36,facing)*(.44+.56*saturate(ridge+.26));
                half3 polish = lerp(tint,half3(1,1,1),.40)*glint*_Glint*(.51+.20*_Relief);
                half3 lit = lerp(src.rgb,bounce+(1-bounce)*polish*strength,metal);
                return half4(lit,src.a)*i.color;
            }
            ENDHLSL
        }
    }
}
