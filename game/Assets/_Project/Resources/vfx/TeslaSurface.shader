Shader "SalvageRun/TeslaSurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _OrbTex ("Orb atlas", 2D) = "black" {}
        [HideInInspector] _TeslaGrid ("Width height pass motion", Vector) = (80,80,0,1)
        [HideInInspector] _TeslaPhase ("Age size seed awakened", Vector) = (0,40,0,0)
        [HideInInspector] _TeslaFlow ("Direction charge zap", Vector) = (1,0,0,0)
        [HideInInspector] _TeslaRect ("Frame", Vector) = (0,0,1,1)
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
            TEXTURE2D(_OrbTex); SAMPLER(sampler_OrbTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _TeslaGrid, _TeslaPhase, _TeslaFlow, _TeslaRect;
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
                float v = frac(n*.1031);
                v *= v+33.33;
                return frac(v*(v+v));
            }

            // Linear interpolation between kinks produces angular lightning at any length.
            float Zig(float x, float seed)
            {
                float k = floor(x) + seed;
                return lerp(Hash(k), Hash(k+1), frac(x))*2-1;
            }

            float Path(float x, float len, float seed)
            {
                float envelope = saturate(min(x,len-x)/10);
                return envelope*(Zig(x*.087,seed)*min(9,len*.14) + Zig(x*.25,seed+17)*2.3);
            }

            half4 Arc(float2 p, float3 blue, float3 rim, float awake, float motion)
            {
                float t = _TeslaPhase.x, len = _TeslaPhase.y;
                float x = p.x+len*.5;
                float seed = _TeslaPhase.z*69 + step(.36,t)*step(.5,motion)*8.36;
                float bright = 1-smoothstep(.08,.87,t);
                float fade = 1-smoothstep(.31,1,t);
                float3 ice = float3(1.07,1.16,1.4);
                float y = p.y-Path(x,len,seed);
                float d = abs(y);
                half4 c = 0;
                if (x>=0 && x<=len)
                {
                    float glow = saturate(1-d/5);
                    c = half4(blue,glow*glow*(.27+.44*bright));
                    if (d<1.05+bright*.81) c = half4(lerp(blue,rim,.45),.95);
                    if (d<.60+bright*.34) c = half4(lerp(rim,ice,bright),1);
                    // A fine, broken offshoot dies out before the contact spark.
                    float join = len*(.19+.34*Hash(seed+4));
                    float f = (x-join)/min(24,max(1,len*.32));
                    if (len>30 && f>0 && f<1)
                    {
                        float side = Hash(seed)>.5 ? 1 : -1;
                        float branch = Path(join,len,seed)+f*(side*12+Zig(f*4,seed+11)*4);
                        if (abs(p.y-branch)<1.1-.55*f && d>1.5) c=half4(rim,(1-f*.66)*bright);
                    }
                }
                float2 q = abs(float2(x-len,p.y));
                float tip = min(q.x,q.y);
                float spoke = max(q.x,q.y);
                float reach = 3+(4+awake*2)*bright;
                if (spoke<reach && tip<.7+.11*(reach-spoke)) c=half4(rim,1);
                if (q.x+q.y < 1.6+bright*2.1) c=half4(ice,1);
                c.a *= fade*(.70+.30*motion);
                return c;
            }

            half4 Core(float2 p, float3 blue, float3 rim, float awake, float motion)
            {
                float clock = _TeslaPhase.x, seed = _TeslaPhase.z;
                float travel = step(_TeslaFlow.z,-.5);
                float charge = smoothstep(.62,1,_TeslaFlow.z);
                float pulse = _TeslaFlow.w*motion;
                float rot = clock*(2.9+1.7*motion)+seed*6.28;
                float tick = floor(clock*(6+8*motion))+seed*59;
                float r = length(p);
                float a = atan2(p.y,p.x);
                float3 light = lerp(float3(.78,1,1.38),float3(1.31,1,1.34),awake);
                float3 shade = lerp(float3(.004,.024,.085),float3(.05,.008,.117),awake);
                float inner = 7.3+awake*1.3+pulse*.6+charge*1.25;
                float corona = saturate(1-r/(inner+14));
                half4 c = half4(blue,corona*corona*.94);
                if (travel>.5)
                {
                    float2 dir = _TeslaFlow.xy;
                    float back = -dot(dir,p);
                    float width = dot(float2(-dir.y,dir.x),p);
                    float trail = saturate(1-back/34);
                    if (back>0 && back<34)
                    {
                        float d = abs(width-Zig(back*.23,tick)*3.2);
                        c.a = max(c.a,saturate(1-abs(width)/7)*trail*.56);
                        if (d<1.2*trail+.45) c = half4(rim,trail);
                    }
                }
                // Separate curved fragments of the electric sheath tighten before release.
                float radius = 14.7+awake*2+sin(rot*2)*.72+pulse*1.7-charge*4.1;
                float turn = frac((a+rot)*.15915494);
                float knot = turn*33;
                float corrugation = Zig(knot,tick)*2.8+sin(a*4-rot)*1.5;
                float front = r-radius-corrugation;
                float sweep = frac(turn*3);
                if (sweep<.72)
                {
                    float shine = saturate(1-abs(front)*.24);
                    c.a = max(c.a,shine*shine*.50);
                    if (abs(front)<1.4) c=half4(blue,.96);
                    if (abs(front)<.81 && sweep>.1) c=half4(lerp(rim,light,sweep),1);
                }
                if (abs(front-3.5)<.76 && frac((a-rot*.64)*.63662)<.24) c=half4(rim,.81);

                // Preserve the original sprite's diamond and its four electric tendrils.
                float2 uv = .5+p/(_TeslaPhase.y*(1+.14*awake+charge*.14));
                if (all(uv>=0) && all(uv<1))
                {
                    float4 art = SAMPLE_TEXTURE2D_LOD(_OrbTex,sampler_OrbTex,_TeslaRect.xy+uv*_TeslaRect.zw,0);
                    if (art.a>.45 && r>=inner-1)
                        c=half4(lerp(rim,light,art.r*.77),.97);
                }
                float2 axis = abs(p);
                float diamond = axis.x+axis.y;
                if (r<inner+1.6) c=half4(shade,.99);
                if (diamond<inner*1.20)
                {
                    float3 facet = p.y>0 ? rim : blue;
                    if (p.x<0) facet=lerp(facet,light,.27);
                    c = half4(facet,1);
                }
                if (diamond<inner*(.57+.11*pulse)) c=half4(light,1);
                if (min(axis.x,axis.y)<.7 && r<inner*(1.38+charge*.45)) c=half4(light,1);
                return c;
            }

            half4 Discharge(float2 p, float3 blue, float3 rim, float awake, float motion)
            {
                float r = length(p), radius = max(1,_TeslaPhase.y);
                if (r>radius) return 0;
                float t = _TeslaPhase.x;
                float echo = step(2.5,_TeslaGrid.z);
                float u = r/radius;
                float seed = _TeslaPhase.z*13;
                float tick = seed+floor(t*(1+3*motion))*14.23;
                float turn = frac(atan2(p.y,p.x)*.15915494+seed);
                float3 light = lerp(float3(.81,1,1.27),float3(1.14,.93,1.3),awake);
                // The smaller secondary discharge cools towards blue.
                rim = lerp(rim,float3(.12,.78,1),echo*.76);
                blue = lerp(blue,float3(.01,.33,1),echo*.64);
                float fade = 1-smoothstep(.32,1,t);
                float flash = 1-smoothstep(.03,.48,t);
                float edge = 1-.53*pow(saturate(1-t*3),2);
                half4 c = half4(blue,saturate(1-u)*flash*.31);

                // Each spoke is an independent strike with a kinked, branching end.
                float arms = 8+2*awake-2*echo;
                float s = turn*arms;
                float h = Hash(floor(s)+seed);
                float branch = floor(s)*29+tick;
                float lateral = (frac(s)-.5)*r*6.283/arms;
                float bend = (Zig(r*.095,branch)*6.1+Zig(r*.27,branch+5)*2.4)*saturate(r*.056);
                float dist = abs(lateral-bend);
                float limit = min(edge+.19,.68+.32*h);
                if (u<limit && u>t*t*.54)
                {
                    float fork = abs(lateral+sign(h-.5)*(u-.39)*radius*.19-Zig(r*.21,branch+14)*2.2);
                    if (u>.39 && fork<.89 && h>.27) c = half4(rim,.75);
                    if (dist<3.6) c=half4(blue,.27+.21*flash);
                    if (dist<1.7) c=half4(rim,.85);
                    if (dist<.74+.36*flash) c=half4(light,1);
                }

                float k = turn*57;
                float band = (edge-u-.048-Zig(k,tick)*.044)*radius;
                if (frac(turn*5+seed)<.51 && abs(band)<1.2 && t<.71)
                    c = half4(lerp(rim,light,flash),1-smoothstep(.25,.71,t));
                float sparks = turn*25;
                float jitter = Hash(floor(sparks)+seed);
                float nearRay = abs((frac(sparks)-.5)*r*.2513);
                float head = (.38+.60*t*(2-t))*(.64+.36*jitter);
                if (nearRay<.88 && u<head && u>head-.11*(1-t)) c = half4(light,.94);
                float2 d = abs(p);
                float reach = min(33,radius*.61)*flash;
                if (max(d.x,d.y)<reach && min(d.x,d.y)<.7+.10*(reach-max(d.x,d.y))) c=half4(light,1);
                if (d.x+d.y<min(14,radius*.28)*flash) c=half4(light,1);
                c.a *= fade*(.57+.43*motion)*(1-.19*echo);
                return c;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float awake = _TeslaPhase.w, motion = _TeslaGrid.w;
                float3 blue = lerp(float3(.014,.21,1),float3(.31,.042,1),awake);
                float3 rim = lerp(float3(.083,.74,1),float3(.51,.47,1.23),awake);
                float2 local = (i.uv-.5)*_TeslaGrid.xy;
                if (_TeslaGrid.z<.5)
                {
                    // Snap in screen axes before measuring the bolt along its rotated quad.
                    float2 dir = _TeslaFlow.xy;
                    float2 side = float2(-dir.y,dir.x);
                    float2 q = floor(dir*local.x+side*local.y)+.5;
                    return Arc(float2(dot(q,dir),dot(q,side)),blue,rim,awake,motion);
                }
                float2 p = floor(local)+.5;
                if (_TeslaGrid.z<1.5) return Core(p,blue,rim,awake,motion);
                return Discharge(p,blue,rim,awake,motion);
            }
            ENDHLSL
        }
    }
}
