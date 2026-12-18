Shader "SalvageRun/StationThermal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _StationRect ("Source pixel rect", Vector) = (0,0,128,128)
        [HideInInspector] _EarthLight ("Planet direction", Vector) = (0,0,0,0)
        [HideInInspector] _Thermal ("Power, opening, coil cycles, ignition", Vector) = (0,0,0,0)
        [HideInInspector] _Response ("Cooling, hit, motion, interrupted", Vector) = (0,0,0,0)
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
                float4 _StationRect, _EarthLight, _Thermal, _Response;
            CBUFFER_END

            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color * unity_SpriteColor;
                return o;
            }

            half brightness(half3 c) { return dot(c,half3(.26,.62,.12)); }
            half neighbour(float2 uv)
            {
                return brightness(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb);
            }

            half4 Frag(Varyings i):SV_Target
            {
                // Keep the same texel and heat pattern when the hull splits and rotates.
                float2 cell = floor(i.uv*_MainTex_TexelSize.zw)+.5;
                float2 uv = cell*_MainTex_TexelSize.xy;
                float2 p = (cell-_StationRect.xy)/_StationRect.zw-.5;
                half4 src = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                half value = brightness(src.rgb);
                half metal = smoothstep(.003,.038,value);
                half facing = floor(5*smoothstep(-.10,.41,dot(p,_EarthLight.xy))+.5)*.2;
                half3 blue = src.rgb*half3(.68,.86,1)+half3(.005,.065,.17)*(1-src.rgb);
                half3 cold = lerp(src.rgb,blue,metal*facing);
                if (_Thermal.y<=0 || _Response.x>=1) return half4(cold,src.a)*i.color;

                // Pick out the actual slots between pale armour and darker machinery.
                float2 dx = float2(_MainTex_TexelSize.x,0), dy = float2(0,_MainTex_TexelSize.y);
                half bright = max(max(neighbour(uv-dx),neighbour(uv+dx)),max(neighbour(uv-dy),neighbour(uv+dy)));
                half slot = smoothstep(.04,.38,bright-value)*(1-smoothstep(.05,.23,value));
                half vent = saturate((src.r-src.g*1.35)*15);
                float depth = saturate((length(p)-.16)/.31);
                float groove = max(slot*step(.003,value),vent);
                float live = _Thermal.y, power = _Thermal.x, ignition = _Thermal.w;
                float motion = _Response.z;

                // Heat travels out from the reactor. Cut power at the hub on interruption;
                // on firing, the outer ring drains first and the muzzle stays hot longest.
                float front = power*1.22+.13-.82*depth+.21*groove;
                float spread = smoothstep(-.12,.4,front);
                float order = lerp(1-depth,depth,_Response.w);
                float retained = 1-smoothstep(.52*order,.52*order+.48,_Response.x);
                float heat = live*retained*spread;
                float along = frac(_Thermal.z+depth*.68);
                float flow = floor(4*saturate(1-abs(along-.67)*5))*.25;
                float band = motion*flow*(1-ignition)*(1-_Response.x);
                float load = heat*(.29+.71*power);
                float weld = heat*groove;
                float3 iron = float3(value*1.03+.045,value*.046+.005,value*.017+.003);
                float3 hull = lerp(cold,iron,metal*saturate(load*1.08+heat*.11));
                hull += float3(.36,.048,.004)*metal*heat*(.28+band*.95);
                float intensity = saturate(.12+.70*power+.28*band+.42*ignition);
                float3 filament = lerp(float3(.73,.025,.002),float3(1,.32,.018),intensity);
                filament = lerp(filament,float3(1,.91,.58),smoothstep(.76,1,intensity)*(.55+.45*motion));
                hull = lerp(hull,filament,weld);
                // A short rise to white on inner bevels as the beam leaves the barrel.
                float peak = ignition*live*retained*(1-smoothstep(.06,.80,depth))*(.48+.52*motion);
                hull += float3(.84,.43,.09)*peak*metal*(.36+value);
                hull += float3(.33,.21,.1)*metal*_Response.y*(.40+.60*motion);
                return half4(saturate(hull),src.a)*i.color;
            }
            ENDHLSL
        }
    }
}
