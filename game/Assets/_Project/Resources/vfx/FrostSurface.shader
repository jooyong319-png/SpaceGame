Shader "SalvageRun/FrostSurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _FrostFrame ("Atlas center and active radii", Vector) = (.5,.5,.5,.5)
        [HideInInspector] _FrostPhase ("Age, pixel radius, effect, motion", Vector) = (0,1,0,1)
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
                float4 _FrostFrame, _FrostPhase;
            CBUFFER_END

            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 tint : COLOR; };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(position);
                o.uv = uv;
                o.tint = color * unity_SpriteColor;
                return o;
            }

            half4 SampleArt(float2 uv)
            {
                return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0);
            }

            float Hash(float2 id)
            {
                float3 p = frac(float3(id.xyx)*float3(.1031,.1030,.0973));
                p += dot(p, p.yzx+33.33);
                return frac((p.x+p.y)*p.z);
            }

            // A frozen hull keeps its silhouette, damage tint and internal detail.
            // Offset the alpha probes by one screen pixel even on a rotating sprite.
            half4 FrozenHull(Varyings i)
            {
                float2 u = i.uv;
                float2 x = ddx(u), y = ddy(u);
                half4 src = SampleArt(u);
                float rim = 1-min(min(SampleArt(u+x).a,SampleArt(u-x).a),
                                  min(SampleArt(u+y).a,SampleArt(u-y).a));
                float value = dot(src.rgb,half3(.26,.59,.15));
                float plane = u.x-.53*u.y;
                float facet = frac(plane*2.6+floor((u.y+u.x*.34)*5)*.37);
                float tick = floor(_FrostPhase.x*16)*.0625;
                float glint = abs(frac((plane-tick*.86)*.45)-.5);
                float sheen = (step(glint,.035)+.33*step(glint,.073))*_FrostPhase.w;
                float3 ice = lerp(float3(.008,.09,.27),float3(.16,.79,1),saturate(.21+value*2.4));
                float3 body = lerp(src.rgb*i.tint.rgb,ice,.41);
                body += float3(.033,.105,.19)*step(.72,facet);
                body += float3(.42,.82,.95)*sheen*(.29+.64*value);
                float3 lip = lerp(float3(.08,.49,.89),float3(.54,.92,1),step(.32,u.y+.21*u.x));
                return half4(lerp(body,lip,rim*.94),src.a*i.tint.a);
            }

            // Irregular triangular facets. Each plate splits as one piece during thaw.
            float Facet(float2 p)
            {
                float2 grid = float2(p.x-.48*p.y,p.y*1.1);
                float2 id = floor(grid);
                float2 f = frac(grid);
                id += step(1,f.x+f.y)*float2(9.2,4.8);
                return Hash(id+float2(2.34,1.89));
            }

            half4 Crystal(float2 uv)
            {
                float t = _FrostPhase.x, radius = max(1,_FrostPhase.y);
                float awake = _FrostPhase.z, motion = _FrostPhase.w;
                float2 pixels = floor((uv-_FrostFrame.xy)/_FrostFrame.zw*radius)+.5;
                float2 p = pixels/radius;
                float r = length(p);
                if (r > 1) return 0;
                float a = atan2(p.y,p.x);
                float tooth = abs(frac(a*1.2732395+.5)-.5);
                float ripple = .034*sin(8*a) + .026*sin(17*a+1.5) + .013*cos(33*a);
                // Align the break lines with the crystal axes rather than the screen.
                float axis = a*1.2732395+.5;
                float lane = frac(axis)-.5;
                float seed = Hash(float2(floor(axis),4.39));
                float2 local = float2(r,lane*r*.785);
                float scale = clamp(radius*.091,10,29);
                float shard = Facet(local*float2(.87,2.13)*scale+seed*9.21);
                // The leading tips arrive first. Only the texture inside the
                // calibrated hit radius may contribute light or opacity.
                float front = saturate((t-.024)*lerp(3.15,2.72,awake));
                float head = front*(1.65-.65*front);
                float depth = head-r + ripple*4*front*(1-front);
                float fan = saturate(1-tooth*4);
                if (depth < -.075) return 0;

                float thaw = smoothstep(.34,1,t);
                float cut = .095+.52*r+.13*seed+.255*shard;
                float intact = smoothstep(-.105,.2,cut-thaw);
                float2 samplePos = p*(1-thaw*(.054+.072*seed));
                half4 art = SampleArt(_FrostFrame.xy+samplePos*_FrostFrame.zw);
                float light = dot(art.rgb,float3(.23,.55,.22));
                float arrival = saturate(depth*19+.65);
                float face = saturate(light*1.4+.09);
                float3 cold = lerp(float3(.011,.066,.31),float3(.016,.015,.17),awake);
                float3 cyan = lerp(float3(.075,.63,.96),float3(.073,.84,1.05),awake);
                float3 color = lerp(cold,cyan,smoothstep(.025,.68,light));
                color = lerp(color,float3(.84,1,1.16),smoothstep(.56,1,light));
                float facet = Facet(local*float2(.55,1.43)*scale+seed*5.44);
                float shade = .72+.28*facet;
                color *= shade;
                color = lerp(color,art.rgb,.26);

                // Reflected light runs from the base of each spike to the tip.
                float band = t*2.38-.22 - r + .105*facet + .06*sin(a*9);
                float shine = saturate(1-abs(band)*7);
                float edge = saturate(1-abs(band)*34);
                float sweep = saturate(1-abs(p.x-.38*p.y-2.8*t+1.6)*8);
                float glint = (shine*.57 + edge*.75 + sweep*.43) * motion;
                color += float3(.81,1,1.14) * (face*glint);
                float flash = saturate(1-t*3.6)*saturate(1-r*2.8);
                color += float3(.47,.90,.98)*flash*(.4+.6*motion);
                // Keep dark blue seams, so adjoining planes stay separate over a bright planet.
                float thawEdge = saturate(1-abs(cut-thaw-.035)*9);
                color += float3(.15,.52,.71)*thawEdge*face*motion;
                color *= .53+.47*arrival;
                float crystalAlpha = art.a*arrival*intact*(.93-.34*thaw);

                // A short blue shadow under the ice and a broken leading edge on the awakening.
                float tail = saturate((.91-t)*3.1);
                float vein = saturate(1-abs(depth-.016)*radius/8)*saturate((.48-t)*8);
                float path = saturate(.53+.47*sin(a*13+t*13)+ripple*4);
                float veil = saturate(depth*8+.55)*tail*(.17+.27*awake)*(.8+.2*fan)*saturate((1-r)*6);
                float wave = vein*(.13+.47*awake)*(.12+.88*path)*(.48+.52*motion)*saturate((1-r)*19);
                float3 shadow = lerp(float3(.01,.07,.19),float3(.027,.021,.16),awake);
                float3 backing = lerp(shadow,cyan,saturate(vein+.15*fan));
                float opacity = max(veil,wave);
                float3 rgb = lerp(backing,color,crystalAlpha);
                float alpha = crystalAlpha+opacity*(1-crystalAlpha);

                // Tiny glints on the outer shards, staggered across the circumference.
                if (awake > .5 && motion > .01 && t > .23 && r > .55)
                {
                    float turn = (a+3.141593)*3.8197186;
                    float rand = Hash(float2(floor(turn),14.6));
                    float crossPos = (frac(turn)-.23-.55*rand)*r*radius*.261799;
                    float along = (r-.56-.26*rand-.18*t)*radius;
                    float sparkle = saturate(1-abs(t-.34-.44*rand)*9);
                    float2 d = abs(float2(along,crossPos));
                    if (min(d.x,d.y)<.87 && max(d.x,d.y)<sparkle*5.8*motion)
                        return half4(.79,1.22,1.4,sparkle*motion);
                }
                return half4(rgb,alpha*(.76+.24*motion));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_FrostPhase.z > 1.5) return FrozenHull(i);
                return Crystal(i.uv)*i.tint;
            }
            ENDHLSL
        }
    }
}
