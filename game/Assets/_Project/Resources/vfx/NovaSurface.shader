Shader "SalvageRun/NovaSurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _NovaGrid ("Grid width, radius, growth, motion", Vector) = (208,16,0,1)
        [HideInInspector] _NovaPhase ("Age, pulse/seed, ignition/top distance, shockwave", Vector) = (0,0,0,0)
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

            CBUFFER_START(UnityPerMaterial)
                float4 _NovaGrid, _NovaPhase;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                return o;
            }

            // Plasma follows a loop between two points on the limb.
            float Arch(float2 p, float turn, float rise)
            {
                float s,c;
                sincos(turn,s,c);
                float2 q = float2(dot(p,float2(c,s)),dot(p,float2(-s,c)));
                q.x = (q.x-.92)/rise;
                q.y = (q.y-.16*q.x)*2.95;
                return abs(length(q)-1);
            }

            half4 Star(float2 p, float r, float radius, float age, float heat, float motion)
            {
                float fuse = _NovaPhase.z;
                float pulse = _NovaPhase.y * motion;
                float t = floor(age*15)*(.33+.67*motion)/15;
                float a = atan2(p.y,p.x);
                float w = sin(a*5+t*3.2) + .56*sin(a*9-t*5) + .32*sin(a*17+t*3.8);
                float u = r / radius;
                float surface = u - w*.066;
                float fire = .5 + .24*sin(p.x*.47 + sin(p.y*.29+t*2.4)*2-t*2.6)
                                + .18*sin(p.y*.66 + sin(p.x*.63-t*1.8)*1.8)
                                + .12*sin(dot(p,float2(.82,-.57))+t*3.1);
                float burning = fuse*.39 + heat*.12 + pulse*.13;
                float layer = surface + (fire-.5)*.46 - burning;
                half3 hot = half3(1.45,1.14,.65);
                half3 gold = half3(1.28,.57,.058);
                half3 lava = half3(1,.175,.018);
                half3 crust = half3(.58,.039,.014);

                // Stepped envelope, individual flare loops and a clean diffraction spike.
                float wings = 1 - smoothstep(.66,3.15,u);
                half4 col = half4(1,.17,.025, floor(wings*wings*36)/36 * (.32+.16*fuse));
                if (surface < 1.2 && fire+w*.14 > (surface-.85)*2.2)
                    col = half4(lava,.77);
                if (surface < 1.04)
                {
                    half3 band = layer < .42 ? hot : layer < .65 ? gold : layer < .82 ? lava : crust;
                    if (surface > .90 && fire>.31) band = lerp(lava,gold,step(.64,fire));
                    col = half4(band,1);
                }
                else if (u < 2.2)
                {
                    float d = min(Arch(p/radius,t*.85+.73,.48+.2*sin(t*3.5)+pulse*.24),
                                  Arch(p/radius,3.9-t*.57,.65+.26*sin(t*2.3+.65)));
                    if (d < .24) col = half4(d < .105 ? gold : lava, d < .105 ? 1 : .79);
                }

                float2 ab = abs(p);
                float rays = max(1-ab.x/(radius*2.65+fuse*34+pulse*9)-ab.y/1.75,
                                 1-ab.y/(radius*1.95+fuse*13)-ab.x/1.75);
                if (rays > .06) col = half4(rays > .36 ? hot : gold,1);
                if (u < .22+.26*fuse) col = half4(1.62,1.52,1.13,1);
                col.rgb *= 1+.10*pulse+.09*fuse*motion;
                return col;
            }

            half4 Wave(float2 p, float r, float radius, float age, float heat, float motion)
            {
                // A fast front reaches the actual damage limit, then erodes in place.
                if (r > radius) return 0;
                float angle = atan2(p.y,p.x) + _NovaPhase.y;
                float k = saturate(age/.60);
                float edge = radius * (1 - .96*(1-k)*(1-k));
                float opacity = (1-smoothstep(.49,1,age))*(.59+.41*motion);
                // Dim the front as it crosses behind the mission text.
                opacity *= lerp(.15,1,smoothstep(34,63,_NovaPhase.z-p.y));
                float curl = sin(11*angle-age*4.2)+.54*sin(19*angle+age*6.4)+.3*sin(47*angle+age*2);
                float feather = .5+.5*sin(angle*31+curl*2.6-age*4);
                float stripe = .5+.5*cos(14*angle+sin(5*angle)*3.8);
                float width = clamp(radius*.103,7,15) * (1.22-.66*k);
                // Keep the leading wisps inside the hit radius. The hot rim fragments
                // before the final embers, instead of sitting at a fixed diameter.
                float scatter = smoothstep(.48,.91,age);
                float trail = min(radius,edge + (curl*.64+feather-.55)*width*(1-.72*k)) - r;
                float gaps = saturate(.53+curl*.27+feather*.38);
                opacity *= 1-smoothstep(gaps*.62,gaps*.62+.43,scatter);
                float tail = trail / width;
                half4 col = half4(1,.19,.018,.24*saturate(1.0-r/edge)*saturate(1-2*age));
                if (trail >= 0)
                {
                    float plume = tail - curl*.51-.38*feather;
                    if (plume < 1.9) col = half4(1,.115,.02,.22);
                    if (plume < .96) col = half4(1,.28,.025,.54);
                    if (plume < .29 && feather > .19) col = half4(1.36,.61,.063,.91);
                    if (trail < 1.2+feather*1.32 && (curl > -.72 || k < .77))
                        col = half4(1.45,1.13,.51,.98);
                    if (abs(trail-width*(1.9+.43*curl)) < .95 && stripe > .68)
                        col = half4(1,.59,.16,.75);
                    if (stripe>.967 && tail<4.6 && tail>1.4 && feather>.24)
                        col = half4(1.22,.57,.14,.7*saturate(1-tail*.17));
                }
                else if (trail > -width*1.1 && feather>.92 && stripe>.55)
                    col = half4(1,.65,.16,.82);
                // Small, detached sparks linger along the outside of the retiring front.
                float sector = floor(angle*31);
                float seed = frac(sin(sector*23.17)*598.55);
                float ember = radius * (.46+.54*sqrt(age)) - width*(.4+3.8*seed)*(1-.63*age);
                if (seed>.3 && abs(frac(angle*31)-.5)*r < 26 && abs(r-ember)<1.25)
                    col = half4(1.48,.78,.22,.93);
                col.a *= opacity;
                col.rgb *= 1+heat*.18;
                return col;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = floor((i.uv-.5)*_NovaGrid.x);
                float r = length(p);
                if (r < .01) p.x = .01;
                if (_NovaPhase.w > .5)
                    return Wave(p,r,_NovaGrid.y,_NovaPhase.x,_NovaGrid.z,_NovaGrid.w);
                if (r > 99) return 0;
                return Star(p,r,_NovaGrid.y,_NovaPhase.x,_NovaGrid.z,_NovaGrid.w);
            }
            ENDHLSL
        }
    }
}
