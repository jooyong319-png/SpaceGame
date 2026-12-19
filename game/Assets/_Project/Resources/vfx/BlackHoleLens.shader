Shader "SalvageRun/BlackHoleLens"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _SceneTex ("Orbit scenery", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend One Zero
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_SceneTex);
            SAMPLER(sampler_SceneTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _SceneTex_TexelSize;
                float4 _Companion;
                float4 _Gravity; // lens centre and radius in bottom-left grid pixels, intensity
            CBUFFER_END

            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                return o;
            }

            float2 Warp(float2 pixel, float4 field)
            {
                float2 v = pixel - field.xy;
                float r2 = dot(v, v);
                float radius2 = field.z * field.z;
                if (r2 < radius2)
                {
                    // Inverse map. Compress the inner tracks and curve them along the
                    // pull velocity. Both the slope and the offset vanish at the rim.
                    float x = r2 / radius2;
                    float falloff = (1 - x) * (1 - x) * field.w;
                    float angle = falloff * 1.14 / (1 + 8.2 * x);
                    float stretch = 1 + falloff * .49 / (1 + 4 * x);
                    float si, co;
                    sincos(angle, si, co);
                    return (co * v + si * float2(v.y, -v.x)) * stretch - v;
                }
                return float2(0,0);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 grid = _SceneTex_TexelSize.zw;
                float2 pixel = floor(i.uv * grid) + 0.5;
                float2 offset = Warp(pixel,_Gravity);
                if (_Companion.w > 0) offset += Warp(pixel,_Companion);
                if (dot(offset,offset)>0)
                {
                    // Avoid stretching the last row/column when cast at the viewport edge.
                    float2 edge = min(pixel, grid - pixel);
                    offset *= smoothstep(0, 1, min(edge.x, edge.y) / (1.2 * length(offset) + 1));
                    pixel = floor(pixel + offset) + 0.5;
                }
                return SAMPLE_TEXTURE2D(_SceneTex, sampler_SceneTex, pixel * _SceneTex_TexelSize.xy);
            }
            ENDHLSL
        }
    }
}
