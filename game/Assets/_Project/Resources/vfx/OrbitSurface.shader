Shader "SalvageRun/OrbitSurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Body", 2D) = "white" {}
        [HideInInspector] _OrbitClock ("Orbit seconds", Float) = 0
        [HideInInspector] _OrbitId ("Orbit index", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ SATURN_RING
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float _OrbitClock;
                float _OrbitId;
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

            float Grain(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }

            float Noise2(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(Grain(i),Grain(i+float2(1,0)),f.x),
                            lerp(Grain(i+float2(0,1)),Grain(i+1),f.x),f.y);
            }

            float Ramp(float x, float steps, float d)
            {
                return floor(saturate(x)*steps+d)/steps;
            }

            // All coordinates below are pixel centres measured from the PNG's top left.
            half4 ReadArt(float2 p)
            {
                float2 uv = (floor(p)+.5)*_MainTex_TexelSize.xy;
                return SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,float2(uv.x,1-uv.y),0);
            }

            float3 Sphere(float2 p, float2 centre, float2 radius)
            {
                float2 xy = (p-centre)/radius;
                return float3(xy, sqrt(saturate(1-dot(xy,xy))));
            }

            float Sun(float3 n, float z)
            {
                return dot(n,normalize(float3(-.84,-.54,z)));
            }

            float Edge(float3 n)
            {
                return 1-smoothstep(.03,.41,n.z);
            }

            float2 Spin(float2 v, float a)
            {
                float s,c;
                sincos(a,s,c);
                return float2(c*v.x-s*v.y,s*v.x+c*v.y);
            }

            #include "OrbitTerrain.hlsl"
            #include "OrbitAtmosphere.hlsl"

            float3 Mobius(float2 p,float3 c,float seconds)
            {
                // Match the 192px orbit generated in PlanetArt, including the hidden crossover.
                float t=floor(seconds*15)/15;
                float2 pos=(p-96)*float2(1,-1);
                float2 xy=float2(dot(pos,float2(.978,.208)),dot(pos,float2(-.208,.978)));
                float a=t*.78539816;
                float2 glint=round(float2(91*sin(a),38*sin(2*a)));
                float trail=saturate(1-length(xy-glint)/10);
                float front=max(step(0,cos(a)),step(53.5,length(xy)));
                if(c.r>c.g*1.15)
                    return c*(.90+.12*cos(.09*xy.x+2*t))+float3(1,.84,.53)*trail*front;
                float lat=sin(.25*xy.y+sin(.07*xy.x+t*.4)+t*.8);
                float glimmer=smoothstep(.04,.65,c.g)*smoothstep(.38,1,lat);
                return c + float3(.024,.14,.105)*glimmer;
            }

            half4 Frag(Varyings i):SV_Target
            {
                #ifdef SATURN_RING
                return Rings(i.uv,_OrbitClock) * i.color;
                #else
                float2 p = floor(float2(i.uv.x,1-i.uv.y)*_MainTex_TexelSize.zw)+.5;
                half4 src = ReadArt(p);
                clip(src.a-.5);
                float2 parity = frac(floor(p)*.5);
                float d = frac(parity.x+1.5*parity.y+.125);
                float t = _OrbitClock;
                float3 c = src.rgb;
                // The orbit index is constant across the draw, independent of travel order.
                UNITY_BRANCH if (_OrbitId == 1) c = Lunar(p,c,t,d);
                else if (_OrbitId == 2) c = Mars(p,c,t,d);
                else if (_OrbitId == 3) c = Jupiter(p,c,t,d);
                else if (_OrbitId == 4) c = Saturn(p,c,t,d);
                else if (_OrbitId == 5) c = Belt(p,c,t,d);
                else if (_OrbitId == 6) c = Uranus(p,c,t,d);
                else if (_OrbitId == 7) c = Neptune(p,c,t,d);
                else if (_OrbitId == 8) c = Kuiper(p,c,t,d);
                else if (_OrbitId == 9) c = Oort(p,c,t,d);
                else if (_OrbitId == 10) c = Heliopause(p,c,t,d);
                else if (_OrbitId == 11) c = Interstellar(p,c,t,d);
                else if (_OrbitId == 12) c = Mobius(p,c,t);
                return half4(c,src.a) * i.color;
                #endif
            }
            ENDHLSL
        }
    }
}
