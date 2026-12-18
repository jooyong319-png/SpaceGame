Shader "SalvageRun/OrbitalSurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _ShellA ("Iron shell A", 2D) = "white" {}
        [HideInInspector] _ShellB ("Iron shell B", 2D) = "white" {}
        [HideInInspector] _OrbitalGrid ("Width, height, pass, motion", Vector) = (100,100,0,1)
        [HideInInspector] _OrbitalPhase ("Age, pixel size, detail, clock", Vector) = (0,1,0,1)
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

            TEXTURE2D(_ShellA); SAMPLER(sampler_ShellA);
            TEXTURE2D(_ShellB); SAMPLER(sampler_ShellB);
            CBUFFER_START(UnityPerMaterial)
                float4 _OrbitalGrid, _OrbitalPhase;
            CBUFFER_END

            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                return o;
            }

            float Hash(float n)
            {
                float v = frac(n*.10993);
                v *= v+17.21;
                return frac(v*(v+v));
            }

            // Hollow white corners close on the primary strike. Smaller follow-up rounds
            // use four short ticks, so adjacent salvos don't fill the screen with boxes.
            half4 Target(float2 p)
            {
                float t = _OrbitalPhase.x, d = floor(_OrbitalPhase.y);
                float2 q = abs(p);
                float hi = max(q.x,q.y), lo = min(q.x,q.y);
                float3 gold = float3(1,.48,.075);
                float3 frost = float3(.76,.93,1);
                float3 ink = float3(.007,.012,.028);
                if (_OrbitalPhase.z > .5)
                {
                    // Keep five bright pixels on each arm right up to the hit.
                    if (hi >= d-6 && hi <= d+1 && lo < 2)
                        return lo<1 && hi<d && hi>=d-5 ? half4(lerp(frost,gold,t),1) : half4(ink,.91);
                    return 0;
                }
                float box = max(hi-d,(hi+lo-2*d+5)*.7071);
                float arm = clamp(floor(d*.47),9,12);
                if (abs(box)<2.3 && lo>d-arm-1)
                {
                    if (abs(box)>1.05 || lo<d-arm) return half4(ink,.93);
                    return half4(lerp(frost,gold,step(d-2-t*5,lo)),1);
                }
                if (lo<2 && hi>1 && hi<=8)
                    return lo<.75 && hi>2 && hi<7 ? half4(frost,.96) : half4(ink,.8);
                return 0;
            }

            // The original armor sprite points along +X. Keep its nose at x=0 and
            // let the wake stretch behind it without rescaling the steel casing.
            half4 Shell(float2 p, float motion)
            {
                float flight = _OrbitalPhase.x, len = _OrbitalPhase.y;
                float x = _OrbitalGrid.x*.5-8-p.x;
                float y = abs(p.y);
                float clock = floor(_OrbitalPhase.w*30);
                float2 uv = float2(1-x/len,.5+p.y/(len*(18.0/67)));
                float heat = saturate(1-abs(x-len*.21)/(len*.42));
                float behind = x-len*.39;
                float u = saturate(behind/(len*.6+83));
                float fuel = (1-u)*(1-u)*saturate(behind*.23);
                float split = Hash(floor(x*.09)+clock*2.93)*motion;
                float cone = fuel*(4.2+2.7*split);
                float rail = abs(y-6.5-4*u);
                float glow = max(heat*.52,fuel)*saturate(1-y/18);
                half4 color = half4(1,.16,.028,glow*glow*(.51+.41*motion));
                if (y < cone)
                    color = half4(1.08, .16+.68*fuel, .026+.47*fuel*fuel,.55+.45*fuel);
                else if (x>len*.28 && rail<.84 && x<len*.75+56*split)
                    color = half4(1,.63,.24,motion*(1-u));

                if (all(uv>=0) && all(uv<=1))
                {
                    float4 art = frac(clock*.5)<.5 ?
                        SAMPLE_TEXTURE2D_LOD(_ShellA,sampler_ShellA,uv,0) :
                        SAMPLE_TEXTURE2D_LOD(_ShellB,sampler_ShellB,uv,0);
                    if (art.a>.5)
                    {
                        float rim = smoothstep(.05,.13,y/len);
                        float sheen = saturate(1-abs(x/len-.17-.26*flight)*12);
                        art.rgb += float3(.32,.53,.79)*sheen*motion;
                        art.rgb += float3(1,.23,.024)*(rim*.53+step(x,len*.12)*.38);
                        color = art;
                    }
                }
                return color;
            }

            // radius is the collision radius, already projected through the current camera.
            half4 Strike(float2 p, float after, float motion)
            {
                float t = _OrbitalPhase.x, radius = max(1,_OrbitalPhase.y), seed = _OrbitalPhase.z;
                float r = length(p), u = r/radius;
                if (u>1) return 0;
                float a = atan2(p.y,p.x);
                float turn = frac(a*.15915494+seed);
                float angle = a+seed;
                float pulse = 1-smoothstep(.02,.43,t);
                float fade = 1-smoothstep(.46,1,t);
                float heat = 1-smoothstep(.08,.76,t);
                float ripple = sin(angle*7+t*4)*.044 + sin(angle*13-t*2)*.033 + cos(angle*23)*.017;
                float edge = .26+.74*(1-pow(saturate(1-t*(2.34-.49*after)),3));
                float front = (edge-u-.042-ripple*.49)*radius;
                float lobe = Hash(floor(turn*19)+seed);
                float3 fire = lerp(float3(1,.28,.028),float3(1,.09,.014),after);
                float3 gold = lerp(float3(1,.79,.28),float3(1,.51,.053),after);
                float3 ivory = float3(1.38,1.14,.73);
                float ash = saturate(edge+.15-u)*saturate(1-u)*fade;
                half4 c = half4(fire,(.29+.44*heat)*ash);
                // The disturbed edge is discontinuous, with a wider secondary
                // compression wave on each of the three awakening hits.
                float pressure = saturate(1-abs(front)*.12)*fade;
                if (pressure>.03)
                {
                    c.rgb = lerp(fire,gold,pressure*.58);
                    c.a = max(c.a,pressure*pressure*(.57+.31*after));
                }
                float lip = 1.12+after*1.04;
                if (abs(front)<lip && lobe>.15+.49*t)
                    c = half4(lerp(gold,ivory,heat*.56),fade);
                if (after>.5 && front>0 && abs(front-6-ripple*23)<1 && lobe>.38)
                    c = half4(1,.25,.034,fade*.84);

                // Scalloped burning fragments, cooling down to a dark, hollow center.
                float cloud = u-ripple + .032*sin(p.x*.59+sin(p.y*.41)*2+t*5);
                float depth = .265 + .33*edge - cloud - .16*after;
                float hollow = t*(.82+.31*after) - .28;
                if (depth>0 && u+ripple*.6>hollow)
                {
                    float hot = depth-.38*t;
                    float3 flame = hot<-.07 ? float3(.086,.037,.062) :
                                   hot<.01 ? float3(.46,.061,.015) :
                                   hot<.10 ? fire : hot<.20 ? gold : ivory;
                    c = half4(flame, fade*(.92-.22*t));
                }

                // Radial fissures along the expanding floor of the aftershock.
                if (after>.5)
                {
                    float ray = turn*14;
                    float seam = frac(ray+.095*sin(floor(r*.22)*1.2+seed)+.11*sin(u*8))-.5;
                    float split = abs(seam)*r*.449;
                    float strength = Hash(floor(ray)+seed);
                    float start = strength*.21+.31*t;
                    float width = (.65+1.4*heat)*(.75+.75*strength);
                    if (u>start && front>0 && split<width && u<1.15-.38*strength)
                        c = half4(split<width*.46 ? gold : fire,fade*(1-.53*t));
                }

                // Shards and hot slag fly out at different speeds on each hit.
                float slot = turn*31;
                float h = Hash(floor(slot)+seed);
                float jitter = Hash(floor(slot)+seed+31);
                float across = (frac(slot)-.16-.68*h)*r*.203;
                float d = saturate(t*(1.04+.45*jitter));
                float head = (.25+.74*d*(2-d))*(.56+.44*h);
                float offset = (head-u)*radius;
                float streak = 1.8+radius*.24*(1-d)*(.45+jitter);
                if (abs(across)<.68+.74*h && offset>0 && offset<streak && u>.23)
                {
                    float ember = 1-offset/streak;
                    c = half4(lerp(fire,ivory,ember*ember),fade*(.54+.46*ember));
                }
                // Bright impact, aligned with the incoming shell. Aftershocks
                // punch out sideways instead of replaying the fall.
                float2 q = after>.5 ? abs(p.yx) : abs(float2(.944*p.x-.33*p.y,.33*p.x+.944*p.y));
                float beam = max(0,1-q.y/(radius*.88));
                if (q.x < (1.09+5*beam*beam)*pulse && q.y < radius*(.03+.88*pulse))
                    c = half4(ivory,1);
                if (u<.20*pulse) c = half4(ivory,1);
                c.a *= .71+.29*motion;
                return c;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = floor((i.uv-.5)*_OrbitalGrid.xy)+.5;
                if (_OrbitalGrid.z<.5) return Target(p);
                if (_OrbitalGrid.z<1.5) return Shell(p,_OrbitalGrid.w);
                return Strike(p,_OrbitalGrid.z-2,_OrbitalGrid.w);
            }
            ENDHLSL
        }
    }
}
