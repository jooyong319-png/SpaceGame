Shader "SalvageRun/BossPatternSurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _HullRect ("Full source sprite in pixels", Vector) = (0,0,128,128)
        [HideInInspector] _Pattern ("Effect, strength, power, clock", Vector) = (0,0,0,0)
        [HideInInspector] _Dynamics ("Pattern inputs, motion, hit", Vector) = (0,0,0,0)
        [HideInInspector] _HullBounce ("Orbit colour", Vector) = (0,0,0,0)
        [HideInInspector] _HullLight ("Planet direction", Vector) = (0,0,0,0)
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
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float4 _HullRect, _Pattern, _Dynamics, _HullBounce, _HullLight;
            CBUFFER_END

            struct Attributes { float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings { float4 position:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.vertex.xyz);
                o.uv = v.uv;
                o.color = v.color * unity_SpriteColor;
                return o;
            }
            float luminanceOf(float3 rgb) { return dot(rgb,float3(.26,.62,.12)); }
            float heightAt(float2 uv)
            {
                return luminanceOf(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb);
            }
            float band(float u,float width)
            {
                return floor(4*saturate(1-abs(frac(u+.5)-.5)/width)+.5)*.25;
            }
            float peak(float u,float width) { return saturate(1-abs(u)/width); }
            float noiseCell(float2 p)
            {
                float3 q = frac(p.xyx*float3(.11369,.13787,.09987));
                q += dot(q,q.yzx+19.19);
                return frac((q.x+q.y)*q.z);
            }
            half4 Frag(Varyings i):SV_Target
            {
                // Snap once in the original texture, before the hull is split, scaled or rotated.
                float2 cell = floor(i.uv*_MainTex_TexelSize.zw)+.5;
                float2 uv = cell*_MainTex_TexelSize.xy;
                float2 p = (cell-_HullRect.xy)/_HullRect.zw-.5;
                half4 src = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                int effect = (int)_Pattern.x;
                float amount = saturate(_Pattern.y);
                float power = saturate(_Pattern.z);
                float t = floor(_Pattern.w*18)/18;
                float a = _Dynamics.x, b = _Dynamics.y, motion = _Dynamics.z;
                float value = luminanceOf(src.rgb);
                float metal = smoothstep(.002,.029,value);
                float3 paint = src.rgb;
                if (effect==0)
                {
                    float facing = floor(5*smoothstep(-.12,.42,dot(p,_HullLight.xy))+.5)*.2;
                    float3 tint = src.rgb*(.78+.22*_HullBounce.rgb)+.13*_HullBounce.rgb*(1-src.rgb);
                    return half4(lerp(src.rgb,tint,metal*facing),src.a)*i.color;
                }
                float2 dx = float2(_MainTex_TexelSize.x,0), dy = float2(0,_MainTex_TexelSize.y);
                float2 slope = float2(heightAt(uv-dx)-heightAt(uv+dx),heightAt(uv-dy)-heightAt(uv+dy));
                float ridge = saturate((abs(slope.x)+abs(slope.y))*2.6);
                float r = length(p);
                float seed = noiseCell(floor(cell/4));
                float3 glow = 0;
                // Each branch is uniform across the draw. Indices match HullEffect.
                [branch] switch(effect)
                {
                    case 1: // Moon: separately vented halves. Shutters go cold when locked.
                    {
                        float side = p.x>0 ? 2 : 1;
                        float intact = 1-fmod(floor(b/side),2);
                        float valve = saturate(a)*intact;
                        float nozzle = length((float2(abs(p.x),p.y)-float2(.23,-.17))*float2(1.8,1));
                        float hot = valve*(1-smoothstep(.05,.52,nozzle));
                        float ventFlow = band(p.y*3.6+t*1.45,.17)*motion;
                        paint *= lerp(float3(.62,.73,.84),float3(1,.50,.12),hot);
                        glow = float3(1,.31,.024)*hot*(.33+.5*ridge+.46*ventFlow);
                        if(a<0)
                        {
                            paint = lerp(paint,value*float3(.42,.77,1),.85);
                            glow = float3(.27,.64,1)*(.06+.31*ridge);
                        }
                        paint *= .48+.52*intact;
                        break;
                    }
                    case 2: // Mars: spiral heat following the axis of the conical bit.
                    {
                        float along = dot(p,float2(.65,.76));
                        float across = dot(p,float2(.76,-.65));
                        float bit = smoothstep(-.03,.33,along)*(1-smoothstep(.10,.25,abs(across)));
                        float flute = band(9*along+across*2.2-t*1.68,.27);
                        float heat = (.5+.50*power)*(1-.24*saturate(b))+.24*a;
                        paint *= float3(1,.62,.48);
                        glow = float3(1,.095,.013)*heat*(.07+ridge*.32+bit*.34);
                        glow += float3(1,.60,.12)*heat*flute*(bit+.14*ridge)*(.3+.7*motion);
                        break;
                    }
                    case 3: // Asteroid: veins light the rock below the draggable seam.
                    {
                        float rock = 1-smoothstep(-.14,-.035,p.y);
                        float cut = (b<0?-p.x:p.x)+.5;
                        float intact = smoothstep(a-.025,a+.04,cut);
                        float fissure = abs(p.y+.163+(seed-.5)*.043+sin(p.x*20)*.017);
                        float gold = (1-smoothstep(.018,.205,fissure))*rock*intact;
                        float trace = band(abs(p.x)*2.36+t*.76,.24);
                        paint *= lerp(float3(1,1,1),float3(.66,.41,.32),rock);
                        glow = float3(1,.33,.024)*gold*(.12+.38*ridge+.45*trace*motion)*(.75+.55*power);
                        glow += float3(.93,.48,.033)*rock*ridge*step(.80,seed)*gold;
                        break;
                    }
                    case 4: // Jupiter: inward flow on both halves of the freighter.
                    {
                        float path = abs(p.x)+.48*abs(p.y);
                        float suction = (.65+.35*power)*(1-.77*a);
                        float stream = band(path*2.35+t*1.15+floor(p.y*21)*.051,.23);
                        float lip = 1-smoothstep(.012,.21,abs(p.x));
                        paint *= float3(1,.62,.54);
                        glow = float3(.99,.076,.012)*suction*(.055+.36*lip+.22*ridge);
                        glow += float3(1,.30,.044)*stream*(ridge+.34)*suction*(.18+.62*motion);
                        break;
                    }
                    case 5: // Saturn: cold metal, with light returned only by intact orbiting shards.
                    {
                        float3 phases = a-float3(0,2.094395,4.18879);
                        float3 rays = (cos(phases)*p.x+sin(phases)*p.y*.83)/max(.001,length(p*float2(1,.83)));
                        float3 enabled = fmod(floor(b/float3(1,2,4)),2);
                        float3 facets = smoothstep(.86,.995,rays)*enabled;
                        float light = max(facets.x,max(facets.y,facets.z));
                        float rim = smoothstep(.15,.43,r);
                        paint *= float3(.20,.46,.78);
                        glow = float3(.24,.84,1)*(.12+.61*rim+.39*ridge)*light*(.55+.45*power);
                        glow += float3(.02,.13,.25)*ridge*rim;
                        break;
                    }
                    case 6: // Uranus: power travels aft, with a short surge on each engine jump.
                    {
                        float aft = smoothstep(-.39,.28,p.x);
                        float feed = band(p.x*1.74-t*1.32+.045*floor(p.y*32),.25);
                        float thrust = saturate(.38+.12*b+.5*a);
                        paint *= float3(.62,.57,1);
                        glow = float3(.35,.065,1)*aft*thrust*(.33+.66*ridge);
                        glow += float3(.59,.72,1)*(feed*(.25+.75*motion)+.39*a)*(.17+aft)*thrust;
                        break;
                    }
                    case 7: // Neptune: forked discharges crawl between the storm mast and the clouds.
                    {
                        float charge = saturate(a)*(.42+.58*power);
                        float tick = floor(t*6);
                        float bends = noiseCell(float2(floor(p.x*25),tick))-.5;
                        float path = p.y-.09-.45*p.x+bends*.072;
                        float bolt = max(peak(path,.022),.68*peak(path-.28*abs(p.x),.017));
                        float sparks = step(.74,noiseCell(floor(cell/7)+tick))*ridge;
                        paint *= float3(.40,.60,1);
                        glow = float3(.024,.28,1)*charge*(.30+ridge*.55+b*.40);
                        glow += float3(.57,.93,1)*charge*(bolt*1.4+sparks*.48)*(.35+.65*motion);
                        break;
                    }
                    case 8: // Kuiper: hot rails at launch, followed by receding ember bands.
                    {
                        float stream = band(r*3-t*.72,.26);
                        float launch = saturate(a+.38*(1-power));
                        float panel = smoothstep(.16,.37,r);
                        paint *= lerp(float3(1,.91,.84),float3(1,.58,.27),saturate(panel*.8+launch));
                        glow = float3(1,.17,.018)*(.1+.86*launch)*(.19+.39*ridge+.39*panel);
                        glow += float3(1,.52,.12)*(1-.8*b)*stream*panel*(.23+.61*motion)*(.46+.54*a);
                        break;
                    }
                    case 9: // Oort: a rising frost line splits when the mass fragments.
                    {
                        float front = -.39+power*.86;
                        float ice = smoothstep(-.09,.06,front-p.y+(seed-.5)*.10);
                        float crack = band(p.x*3.2-p.y*1.78+floor(p.y*19)*.113,.081);
                        float fractured = b*crack*step(.3,a);
                        paint = lerp(paint*.74,value*float3(.22,.72,1)+float3(.002,.02,.05),ice*.89);
                        paint *= 1-.85*fractured;
                        glow = float3(.18,.84,1)*(ice*.29*ridge+peak(front-p.y,.06)*.56+.18*a)*(.56+.44*a);
                        glow += float3(.43,.83,.94)*ice*ridge*step(.8,seed)*(.37+.24*motion);
                        break;
                    }
                    case 10: // Heliopause: moving specular bands feed the dish's focal point.
                    {
                        float dish = length((p-float2(.20,.21))*float2(1,1.12));
                        float focus = 1-smoothstep(.04,.34,dish);
                        float rays = band(dish*1.94+t*.98,.22);
                        float solar = (.30+.7*power)*(.3+.70*a);
                        paint *= float3(1,.64,.27);
                        glow = float3(1,.32,.018)*solar*(.13+.42*ridge+.70*focus);
                        glow += float3(1,.79,.32)*solar*rays*(.37+.63*motion)*(.26+focus+.35*ridge);
                        break;
                    }
                    case 11: // Interstellar: opposing phase fronts on the separated probe halves.
                    {
                        float side = p.y>0?1:-1;
                        float shift = floor(p.y*37)*.081;
                        float sweep = band(p.x*1.9+shift+t*.88*side,.23);
                        float gap = 1-smoothstep(.02,.21,abs(p.y));
                        float3 prism = p.y>0?float3(.25,.45,1):float3(1,.12,.85);
                        float stress = (.44+.56*power)*(1-.86*a);
                        paint = lerp(paint,value*float3(.54,.37,1),.80);
                        glow = prism*stress*(.20+.4*ridge+.65*gap+.66*sweep*motion);
                        glow += float3(.86,.61,1)*gap*sweep*.7*motion;
                        break;
                    }
                    case 12: // Ram: pulse inward along the loaded armour before compression.
                    {
                        float pulse = lerp(.5,a,motion);
                        float load = saturate(power*power+.17*pulse);
                        float crush = band(r*2.4+t*1.17,.19)*motion;
                        paint = lerp(paint,value*float3(1,.033,.009),load);
                        glow = float3(1,.029,.005)*power*(.097+ridge*.34+crush*.41);
                        glow += float3(1,.55,.17)*load*(.18+ridge)*(.11+crush*1.34)*pulse;
                        break;
                    }
                    case 13: // Warp: the leading edge moves in reverse on re-entry.
                    {
                        float radius = .57*(1-power);
                        float front = peak(r-radius,.145);
                        paint = lerp(paint,value*float3(.09,.67,.94),.82);
                        glow = lerp(float3(.10,.94,.98),float3(.27,.62,1),a)*(.043+.18*ridge+front*.74);
                        break;
                    }
                    case 14: // Absorption: violet streams converge as more debris is consumed.
                    {
                        float pull = band(r*3.8+t*1.40+floor(p.y*18)*.045,.21);
                        float core = 1-smoothstep(.03,.30,r);
                        float intake = saturate(.42+.51*power+.38*a);
                        paint = lerp(paint,value*float3(.65,.31,1),.65);
                        glow = float3(.48,.064,1)*intake*(.085+.41*ridge+.22*core+.79*pull*motion);
                        glow += float3(.82,.46,1)*core*pull*intake*.55*motion;
                        break;
                    }
                    case 15: // Only the duplicate has scan lines. They brighten before its shots.
                    {
                        float row = fmod(floor(cell.y),4);
                        float scan = band(p.y*1.53+t*.84,.14);
                        float stripe = step(1.5,row);
                        paint = lerp(paint,value*float3(.13,.74,1),.91)*(1-.84*stripe);
                        glow = float3(.07,.74,1)*(.23+.21*ridge+.26*power)*(.56+.44*b)*(1-.78*stripe);
                        glow += float3(.43,1,1)*scan*(.43+.41*a)*motion;
                        break;
                    }
                    case 16: // Relays: mint transfer strips stop as their sources are cut.
                    {
                        float upload = band(abs(p.x)*2.74+t*.7+floor(p.y*16)*.052,.24);
                        float stage = 1-smoothstep(-.19,.25,p.y+(.5-power)*.74);
                        paint *= float3(.46,.77,.69);
                        glow = float3(.035,.84,.32)*a*(.025+stage*.13+ridge*.19+.21*b);
                        glow += float3(.32,1,.64)*upload*a*(.47+.27*stage)*motion;
                        break;
                    }
                }
                // Preserve black outlines, source alpha and all aiming/impact overlays.
                float3 lit = paint+glow*(1-.57*paint)*(.65+.35*smoothstep(.02,.16,value+ridge*.15));
                lit += _Dynamics.w*float3(.45,.72,.61)*(.19+.53*motion);
                return half4(lerp(src.rgb,saturate(lit),amount*metal),src.a)*i.color;
            }
            ENDHLSL
        }
    }
}
