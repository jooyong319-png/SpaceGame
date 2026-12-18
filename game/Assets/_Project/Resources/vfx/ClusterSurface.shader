Shader "SalvageRun/ClusterSurface"
{
    Properties
    {
        [HideInInspector] _RocketA ("Shell A", 2D) = "white" {}
        [HideInInspector] _RocketB ("Shell B", 2D) = "white" {}
        [HideInInspector] _ClusterMotion ("Motion", Range(0,1)) = 1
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
            TEXTURE2D(_RocketA); SAMPLER(sampler_RocketA);
            TEXTURE2D(_RocketB); SAMPLER(sampler_RocketB);
            CBUFFER_START(UnityPerMaterial)
                float _ClusterMotion;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 local : TEXCOORD0;
                float4 phase : TEXCOORD1;
            };
            Varyings Vert(float3 position : POSITION, float4 local : TEXCOORD0, float4 phase : TEXCOORD1)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.local = local;
                o.phase = phase;
                return o;
            }

            float Hash(float n)
            {
                float v = frac(n*.1031);
                v *= v + 33.33;
                return frac(v * (v + v));
            }

            // The casing uses the existing two-frame sprite. Each tracer is a
            // hot facet travelling on the path to one actual fragment hit.
            half4 Flight(float2 p, float4 data, float awake, float3 fire, float3 gold)
            {
                bool shell = data.z < .5;
                float t = data.x, len = max(data.y,1);
                float x = -p.x, y = abs(p.y);
                float u = saturate(x/len);
                float fuel = (1-u)*(1-u);
                float3 ivory = float3(1.22,1.08,.78);
                float3 wake = lerp(fire,float3(.53,.045,.90),awake);
                float pulse = Hash(floor(t*11)+data.w*25)*_ClusterMotion;
                float width = (shell ? 3.4 : 1.55) * (1-u) * (1+pulse*.28);
                float glow = saturate(1-y/(shell ? 10 : 4.5))*fuel;
                half4 c = 0;
                if (x>=0 && x<len)
                {
                    c = half4(wake,glow*(.28+.34*_ClusterMotion));
                    if (y < width+.72) c = half4(wake,.28+.57*(1-u));
                    if (y < width) c = half4(lerp(fire,gold,fuel),1-u*.53);
                    if (y < width*.43 && u<.68) c = half4(lerp(gold,ivory,fuel),1);
                    if (shell && abs(y-5.5+u*3)<.68 && x>4 && u<.41+pulse*.43)
                        c = half4(gold,(1-u)*_ClusterMotion);
                }
                if (shell)
                {
                    float2 uv = p/float2(26,10)+.5;
                    if (all(uv>=0) && all(uv<=1))
                    {
                        float4 sprite = frac(t*5.25)<.5 ?
                            SAMPLE_TEXTURE2D_LOD(_RocketA,sampler_RocketA,uv,0) :
                            SAMPLE_TEXTURE2D_LOD(_RocketB,sampler_RocketB,uv,0);
                        if (sprite.a>.5)
                        {
                            float seam = 1-step(1.15,abs(p.x-4));
                            float3 steel = sprite.rgb * lerp(float3(1,1,1),float3(.9,.74,1.26),awake);
                            float3 hot = lerp(steel,gold,seam*.87);
                            if (p.x>8) hot = lerp(fire,ivory,.23+.72*t*t);
                            if (p.x< -5) hot = lerp(fire,ivory,saturate(.86+(.1*p.x)+pulse*.56));
                            c = half4(hot,1);
                        }
                    }
                    if (length(float2(p.x-12,p.y))<1.9) c = half4(ivory,1);
                }
                else
                {
                    float tip = abs(p.x) + y*1.74;
                    if (tip<5.6 && p.x>0) c = half4(.05,.012,.03,.9);
                    if (tip<4.7) c = half4(p.y<0 ? fire : gold,1);
                    if (tip<2.8) c = half4(ivory,1);
                }
                return c;
            }

            // The shell opens into long pieces of glowing armor. The next split
            // has shorter teeth and the final chips leave just a pinpoint spark.
            half4 Breakup(float2 p, float4 data, float awake, float3 fire, float3 gold)
            {
                float t = data.x, radius = max(data.y,1), seed = abs(data.w)-1;
                float r = length(p);
                if (r>radius) return 0;
                float u = r/radius;
                bool shell = data.z<2.5, chip = data.z>3.5;
                float fade = 1-smoothstep(.35,1,t);
                float outwards = t*(2-t);
                float3 ivory = float3(1.35,1.16,.84);
                float3 edge = lerp(float3(.60,.048,.009),float3(.56,.014,.22),awake);
                float3 hot = lerp(gold,ivory,.41);
                float turn = frac(atan2(p.y,p.x)*.15915494 + seed);
                float rays = shell ? 9 : chip ? 4 : 6;
                float slot = turn*rays;
                float h = Hash(floor(slot)+seed*17);
                float crossDist = (frac(slot)-.5)*r*6.283185/rays;
                float along = u/(.55+.45*h);
                float cap = .61+.39*outwards;
                float width = (shell ? 1.25 : .65)+(.104-.063*t)*radius*h;
                float sparkle = 1-smoothstep(.03,.54,t);
                float glow = saturate(1-u*1.34)*(1-smoothstep(.35,.72,t));
                half4 c = half4(fire,glow*glow*fade*(shell?.7:.33));
                // Separate pieces with dark gaps as the core cools.
                float tip = (cap-along)*radius;
                float tail = (shell ? .52 : .37)*radius*(1-t)+1;
                float facet = abs(crossDist+.09*tip) + abs(tip-tail*.39)*width/tail*1.66;
                if (tip>0 && tip<tail && facet<width+.78)
                {
                    float3 shade = facet>width ? edge : crossDist<0 ? fire : gold;
                    if (abs(crossDist)<.77 && tip<tail*.63) shade = hot;
                    c = half4(shade,fade);
                }
                float chips = turn*(shell?24:11);
                float jitter = Hash(floor(chips)+seed*71);
                float dist = (frac(chips)-.5)*r*(shell?.26:.57);
                float flight = (outwards*.72+.27)*(.53+.47*jitter);
                float streak = (flight-u)*radius;
                if (!chip && abs(dist)<.58+jitter*.64 && streak>=0 && streak<1+(1-t)*radius*.28*jitter)
                    c = half4(lerp(fire,hot,step(streak,1.6)),fade);
                // Keep a diamond of light at the center. In an awakening several
                // large-radius hits can land on top of the same reward popup.
                float2 axis = abs(p);
                float a = min(axis.x,axis.y);
                float b = max(axis.x,axis.y);
                float coreSize = min(shell ? 15 : chip ? 4 : 8, radius*(shell ? .44 : .36));
                float diamond = (b+a*.78)/max(1,coreSize);
                float energy = 1-t-diamond+.13*sin(slot*6.283);
                if (energy>0 && t<.56)
                {
                    float3 core = energy>.70 ? hot : energy>.42 ? gold : fire;
                    c = half4(core,1-smoothstep(.28,.56,t));
                }
                float reach = radius*(shell ? .93 : chip ? .70 : .43)*sparkle;
                if (b<reach && a<.6+(reach-b)*(reach-b)*.10/radius)
                    c = half4(lerp(gold,ivory,1-saturate(b/radius)),saturate(sparkle*2));
                if (diamond < .48*sparkle) c = half4(ivory,fade);
                c.a *= (.61+.39*_ClusterMotion)*(shell ? 1 : chip ? .78 : 1-.28*awake);
                return c;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = floor(i.local.xy)+.5;
                float awake = step(0,i.phase.w);
                float3 fire = lerp(float3(1,.19,.018),float3(1,.052,.16),awake);
                float3 gold = lerp(float3(1,.69,.15),float3(1,.43,.149),awake);
                if (i.phase.z<1.5)
                {
                    float2 dir = i.local.zw;
                    float2 local = float2(dot(p,dir),dot(p,float2(-dir.y,dir.x)));
                    return Flight(local,i.phase,awake,fire,gold);
                }
                return Breakup(p,i.phase,awake,fire,gold);
            }
            ENDHLSL
        }
    }
}
