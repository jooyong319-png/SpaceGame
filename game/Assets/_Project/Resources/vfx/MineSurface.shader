Shader "SalvageRun/MineSurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _MineArt ("Casing", 2D) = "white" {}
        [HideInInspector] _MineGrid ("Width, height, pass, motion", Vector) = (44,44,0,1)
        [HideInInspector] _MinePhase ("Phase parameters", Vector) = (0,0,0,0)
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

            TEXTURE2D(_MineArt);
            SAMPLER(sampler_MineArt);
            CBUFFER_START(UnityPerMaterial)
                float4 _MineGrid, _MinePhase;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                return o;
            }

            // Light the original 21 x 21 sprite. The empty margin is for the glow only.
            half4 Casing(float2 p, float motion)
            {
                float t = _MinePhase.x, travel = _MinePhase.y;
                float heat = _MinePhase.z, primed = _MinePhase.w;
                float r = length(p);
                if (r > 21) return 0;
                float2 q = abs(p);
                float hi = max(q.x,q.y), lo = min(q.x,q.y);
                float armed = step(1,travel);
                float pulse = .5 + .5 * sin(t * 7.3);
                float lit = lerp(.36+.3*travel, .66+.31*motion*pulse, armed);
                lit = lerp(lit, .8+.2*heat, primed);
                float hot = smoothstep(.67,1,heat);
                float3 ember = lerp(float3(1,.53,.07),float3(1,.105,.044),armed);
                float3 lamp = lerp(ember, float3(1,.76,.35),hot);
                if (hi <= 10)
                {
                    float4 art = SAMPLE_TEXTURE2D_LOD(_MineArt,sampler_MineArt,(p+10.5)/21,0);
                    if (art.a > .5)
                    {
                        if (r <= 3)
                        {
                            float white = step(r,1.48+heat*.92);
                            return half4(lerp(lamp*lit, float3(1.2,1,.71), white * lit),1);
                        }
                        if (r <= 4.59) return half4(art.rgb + lamp*hot*.37,1);
                        // A narrow highlight travels along the cool metal during launch.
                        float glint = saturate(1-abs(p.x-.52*p.y+13-26*travel)*.45);
                        float3 metal = art.rgb * float3(.84,.96,1.10) + glint*.69*motion;
                        if (r <= 7 && r > 5.35)
                        {
                            // Clockwise fuse segments, keyed to the physical attachment/chain deadline.
                            float angle = frac(atan2(p.x,p.y)*.15915494 + 1.0625);
                            float filled = step(floor(angle*8),floor(heat*8))*primed;
                            if (filled > .5) return half4(1.17,.32+.54*hot,.084,1);
                            if (lo < 2) return half4(lerp(float3(1,.63,.17),lamp,armed)*(.72+.28*lit),1);
                        }
                        if (r > 7 && r <= 8) return half4(art.rgb,1);
                        if (r > 8 && (hi >= 8 || lo >= 6))
                            metal = lerp(metal, float3(1,.68,.29), primed*.86);
                        return half4(metal + ember*(.085*lit+.19*heat),1);
                    }
                }
                // Dark one-dot separation from the debris behind the fins.
                if (r < 9 || (lo < 2 && hi < 12) || (lo >= 4 && hi-lo <= 3 && hi <= 9))
                    return half4(.036,.024,.057,.94);
                float glow = saturate((19 + heat*2 - r)*.09);
                float spark = saturate(1-abs(travel-.89)*6) * (1-armed);
                if (lo == 0 && hi <= 11 + 6*spark*motion) return half4(1,.78,.35,.92);
                if (primed > .5 && lo == hi && hi >= 10 && hi <= 10 + floor(heat*3))
                    return half4(1,.48+.44*hot,.13,.95);
                return half4(ember,glow*glow*(.34*lit+.48*heat)*(.6+.4*motion));
            }

            half4 Wire(float2 p, float motion)
            {
                float t = _MinePhase.x;
                float d = _MineGrid.x*.5-5-abs(p.x);
                float r = length(float2(d,p.y));
                if (r < 3.8) return r < 1.8 ? half4(1,.94,.68,1) : half4(.97,.15,.12,1);
                if (d<0) return 0;
                float y = abs(p.y);
                float pulse = motion*smoothstep(.48,1,_MinePhase.y);
                float packet = saturate(1-abs(frac(d/38-t*2.4)-.5)*6)*motion;
                if (y<1) return half4(1,.24+packet*.62+pulse*.14,.24+packet*.36,1);
                if (y<2) return half4(.31+packet*.53,.035,.082,.93);
                return half4(1,.06,.1,(.2+.22*pulse+.25*packet)*saturate(1-y/6));
            }

            // Stagger the ejected teeth of the casing and leave gaps between them.
            // The fastest tips stop at the actual blast radius.
            half4 Burst(float2 p, float motion)
            {
                float t = _MinePhase.x, radius = _MinePhase.y, seed = _MinePhase.z;
                float r = length(p), u = r / max(1,radius);
                if (u > 1) return 0;
                float a = atan2(p.y,p.x+.001);
                float turn = (a + seed) * .15915494;
                float blade = abs(frac(turn*8+.5)-.5);
                float id = floor(frac(turn)*27);
                float rnd = frac(sin(id*42.51 + seed)*2389.4);
                float reach = 1-pow(saturate(1-t*2.4),3);
                float edge = .33+.67*reach;
                float fade = saturate((1-t)*2.35);
                float flare = saturate(1-t*2.6);
                float haze = saturate(1-u*1.18);
                half4 col = half4(1,.13,.027,haze*haze*fade*(.23+.38*flare));
                // A broken pressure front, followed by a few thin incandescent fragments.
                float front = (edge-u)*radius;
                if (front >= 0 && front < 1.7 && rnd < .76 && t < .5)
                    col = half4(1,.57,.16,.85-1.5*t);
                // Break the regular spacing of the sparks. Each chip slows down
                // independently instead of parking on the outer circumference.
                float jitter = frac(17.33*rnd);
                float across = (frac(turn*27)-.18-.64*jitter)*r*.233;
                float travel = saturate(t*(.94+.38*jitter));
                float head = (.29+.71*travel*(2-travel))*(.53+.46*rnd);
                float offset = (head-u)*radius;
                float tail = 1.4+radius*.26*(1-travel)*(.46+.54*jitter);
                float width = .52+.65*rnd;
                float sparkFade = saturate((.68+.32*jitter-t)*4);
                if (abs(across) < width && offset >= 0 && offset < tail)
                {
                    float spark = 1-offset/tail;
                    col = half4(1,.19+.62*spark,.045+.32*spark,sparkFade*(.35+.65*spark));
                }

                // Hot rim, shadowed steel and a single bright edge on the eight teeth.
                float toothId = floor(frac(turn+.0625)*8);
                float v = frac(sin(toothId*8.37+seed)*553.43);
                float tip = (.25+.75*sqrt(saturate(t*(1.05+.35*v))))*(.7+.3*v);
                float along = (tip-u)*radius;
                float side = (frac(turn*8+.5)-.5)*r*.785;
                float w = 1.45+.55*v;
                if (abs(side)<w && along>0 && along<3.8+2*v)
                {
                    float3 steel = side < -.57 ? float3(.81,.86,.95) : float3(.19,.19,.26);
                    if (along<1.4 || side>.83) steel=float3(1,.42,.09);
                    col = half4(lerp(steel,float3(1,.85,.51),flare),fade);
                }
                float rim = .046*sin(a*7+seed+t*10) + .022*cos(a*13-seed)
                          + .014*sin(p.x*.76+p.y*.54+t*12);
                float core = .205+.235*reach-.17*t;
                float tooth = saturate(1-blade*5);
                float depth = core + rim - u + tooth*tooth*flare*(.1+.22*v);
                if (depth > 0 && depth > (t-.23)*.77)
                {
                    float fire = depth - t*.37;
                    float3 c = fire < -.05 ? float3(.40,.069,.078) :
                               fire < .014 ? float3(1,.115,.055) :
                               fire < .102 ? float3(1,.54,.072) :
                               fire < .19 ? float3(1,.86,.37) : float3(1.24,1.1,.86);
                    col = half4(c,saturate((.8-t)*3.4));
                }
                // The first frame is already an impact, even at a low frame rate.
                if (flare > 0 && u < (.5+.25*rnd)*flare && blade*r < 1.19)
                    col = half4(1.4,1.07,.69,1);
                col.a *= .72+.28*motion;
                return col;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = floor((i.uv-.5) * _MineGrid.xy);
                if (_MineGrid.z < .5) return Casing(p, _MineGrid.w);
                if (_MineGrid.z < 1.5) return Wire(p+.5, _MineGrid.w);
                return Burst(p, _MineGrid.w);
            }
            ENDHLSL
        }
    }
}
