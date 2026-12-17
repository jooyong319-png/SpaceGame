Shader "SalvageRun/LaserSurfaceLight" {
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend One One
        Pass {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _LightA[24], _LightB[24], _LightColor[24];
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float2 world:TEXCOORD1; float4 color:COLOR; };
            v2f vert(appdata v) {
                v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv;
                o.world=mul(unity_ObjectToWorld,v.vertex).xy; o.color=v.color; return o;
            }
            half4 frag(v2f i):SV_Target {
                half4 tex=tex2D(_MainTex,i.uv);
                float energy=0;
                half3 lightColor=0;
                [loop] for(int n=0;n<24;n++) {
                    if(_LightB[n].w<=0)continue;
                    float2 ab=_LightB[n].xy-_LightA[n].xy;
                    float t=saturate(dot(i.world-_LightA[n].xy,ab)/max(dot(ab,ab),.0001));
                    float distanceToBeam=length(i.world-(_LightA[n].xy+ab*t));
                    float falloff=saturate(1-distanceToBeam/max(_LightA[n].z,.0001));
                    float e=falloff*falloff*_LightA[n].w*_LightB[n].w;
                    // Strongest local source wins: mixing many colors never turns the surface white.
                    if(e>energy){energy=e;lightColor=_LightColor[n].rgb;}
                }
                // Retain the sprite's material detail and dark outlines; light never fills transparent pixels.
                half luminance=dot(tex.rgb,half3(.2126,.7152,.0722));
                half mask=smoothstep(.015,.18,luminance);
                half3 reflected=(tex.rgb*.6+luminance*.4)*lightColor*min(energy,1.5)*mask;
                return half4(reflected*tex.a*i.color.a,0);
            }
            ENDHLSL
        }
    }
}
