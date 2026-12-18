Shader "SalvageRun/RailSurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _RailGrid ("Length, padding, width scale, returning", Vector) = (300,36,1,0)
        [HideInInspector] _RailPhase ("Seconds, travel, fade clock, motion", Vector) = (0,0,0,1)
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
                float4 _RailGrid, _RailPhase;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                return o;
            }

            float Hash(float x)
            {
                float v = frac(x*.11369);
                v *= v+19.19;
                return frac(v*(v+v));
            }

            // The shot is an oriented strip. All transverse sizes are in native world pixels.
            half4 Frag(Varyings i) : SV_Target
            {
                float len = _RailGrid.x, pad = _RailGrid.y, width = _RailGrid.z, back = _RailGrid.w;
                float t = _RailPhase.x, travel = _RailPhase.y, age = _RailPhase.z, motion = _RailPhase.w;
                float2 p = (i.uv-.5)*float2(len+2*pad,2*pad) + float2(.5*len,0);
                float x = p.x, y = abs(p.y);
                float dist = len*travel-x;
                float fade = 1-smoothstep(.38,1,age);
                float shot = 1-smoothstep(.87,1,travel);
                float side = step(0,p.y);
                float3 hot = lerp(float3(1,.48,.046),float3(1,.096,.014),back);
                float3 gold = lerp(float3(1,.83,.27),float3(1,.39,.085),back);
                float3 white = float3(1.24,1.13,.84);
                float energy = .61+.39*motion;
                float3 c = 0;
                float alpha = 0;
                float key = floor(x/46)+side*56+back*14;
                float noise = Hash(key);
                float launch = 1-smoothstep(.025,.13,t);
                float peak = saturate(1-abs(dist-17)/54)*shot;
                float radius = width*(8+back*4+7*peak);
                if (x >= 0 && x <= len)
                {
                    // Hits are instantaneous. Establish the complete trajectory on frame one.
                    // Let the residual heat clear in firing order.
                    float cooling = saturate(x / min(len,540));
                    fade *= 1-smoothstep(.51+.17*cooling,.74+.25*cooling,age);
                    float trail = smoothstep(-2,4,dist);
                    float wake = saturate(1-dist/(145+back*34))*trail*shot;
                    float beam = 1-smoothstep(.058+.026*cooling,.21+.04*cooling,t);
                    float glow = saturate(1-y/radius);
                    c = hot;
                    alpha = glow*glow*(.47*beam+.46*wake+.14*fade)*energy;
                    float spread = width*(3.7+back*1.6+1.8*wake);
                    float rib = abs(y-spread);
                    // A golden penetrator leaves a narrow white center. The returning
                    // shot has two copper edges and a darker gap between them.
                    float core = width*(1.38+.68*launch+1.28*peak);
                    if (y<core+1.05)
                    {
                        float body = saturate(beam+.62*wake);
                        c = y>core ? hot*.31 : lerp(hot,gold,body);
                        if (y < .74*core && body>.4) c = lerp(c,white,body*(1-.67*back));
                        alpha = max(alpha, (.65+.35*body)*fade*energy*(1-.4*back));
                    }
                    float ribs = lerp(peak+.68*wake, .49*beam+.72*trail, back);
                    if (rib < 1.1+peak*.54 && ribs>.04)
                    {
                        c = lerp(hot,white,.77*peak);
                        alpha = max(alpha,saturate(ribs)*fade*energy);
                    }
                    // The bright nose has a sharp point, a bevel and a long tapered tail.
                    float taper = min(saturate(dist/14),saturate((102-dist)/88));
                    float tipWidth = width*(5.75+back*2.15)*taper;
                    if (dist>0 && dist<102 && y<tipWidth && shot>.01)
                    {
                        c = y<tipWidth*.56 ? white : gold;
                        alpha = max(alpha,shot*energy);
                    }
                    // Staggered, straight fragments peel off the two sides of the track.
                    float elapsed = saturate((dist+18)/320);
                    float sparkY = width*(5+noise*4) + (5+10*noise)*elapsed;
                    float sparkX = frac(x/46-noise-.42*elapsed-.43*age);
                    if (noise>.17 && sparkX<.17+.4*noise && abs(y-sparkY)<.82 && dist>0)
                    {
                        c = lerp(gold,white,step(sparkX,.09));
                        alpha = max(alpha,fade*(1-elapsed*.77)*motion);
                    }
                }

                // A short fan at the real launch/reversal point. No second muzzle marker.
                float r = length(p);
                if (r < 34 && t<.21)
                {
                    float heat = saturate(1-r/28);
                    float flash = saturate(1-t/.15);
                    float aura = flash*heat*heat*(1.3+.69*back);
                    if (aura>alpha) { c = hot; alpha = saturate(aura)*energy; }
                    // Needle-thin flash across the bore. Split the hot fragments
                    // into uneven jets, leaving a clear gap between them and the nose.
                    float crossArm = max(0,1-y/(22+8*back));
                    float neck = abs(x + .17*p.y);
                    float crossWidth = .42+4.1*pow(crossArm,5);
                    if (neck < crossWidth && y<(21+7*back)*launch)
                    {
                        c = lerp(gold,white,crossArm);
                        alpha = max(alpha,energy);
                    }
                    if (abs(x)<24*launch && y<.76+4.28*saturate(1-abs(x)/10))
                    {
                        c = white;
                        alpha = max(alpha,energy);
                    }
                    float a = atan2(p.y,x+.001)*2.546479;
                    float id = floor(a);
                    float phase = Hash(id+11+back*26);
                    float tip = (14+phase*19)*sqrt(saturate(t*8.4));
                    float offset = tip-r;
                    float angle = abs(frac(a)-(.23+.54*Hash(id+3)));
                    if (r>6 && offset>=0 && offset < 1.5+(5+7*phase)*flash && angle*r<1.77)
                    {
                        c = lerp(hot,white,step(offset,2));
                        alpha = max(alpha,saturate((.21-t)*9)*motion);
                    }
                }
                return half4(c,alpha);
            }
            ENDHLSL
        }
    }
}
