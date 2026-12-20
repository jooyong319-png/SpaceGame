Shader "SalvageRun/FlightOptics"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Grid ("Width, height, surface, seconds", Vector) = (64,64,0,0)
        _Crop ("Atlas UV", Vector) = (0,0,1,1)
        _Fx ("Surface data", Vector) = (0,0,0,0)
        _Ink ("Tint and strength", Vector) = (1,1,1,1)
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
            CBUFFER_START(UnityPerMaterial)
            float4 _Grid,_Crop,_Fx,_Ink;
            CBUFFER_END
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings Vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(p);
                o.uv=(uv-_Crop.xy)/_Crop.zw;
                return o;
            }
            float hash(float2 p)
            {
                float3 v=frac(p.xyx*float3(.1031,.1030,.0973));
                v+=dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }
            float noise(float2 p)
            {
                float2 f=frac(p), k=floor(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(k),hash(k+float2(1,0)),f.x),
                            lerp(hash(k+float2(0,1)),hash(k+1),f.x),f.y);
            }
            float ridge(float x,float width) { return saturate(1-abs(x)/width); }
            float band(float x,float a,float b) { return step(a,x)-step(b,x); }
            float2 turn(float2 p,float a)
            {
                float s,c; sincos(a,s,c);
                return float2(c*p.x-s*p.y,s*p.x+c*p.y);
            }
            float sector(float2 p,float seed,out float dist)
            {
                // The same three fracture lines are used for the detached shards.
                float radius=min(_Grid.x,_Grid.y)*.5;
                float2 v=turn(p,-seed)-float2(sin(seed*7),cos(seed*3))*radius*.21;
                float r=length(v);
                float arc=atan2(v.y,v.x+.0001)+3.141593;
                float bend=noise(float2(r*.16,seed*7))-.5;
                float asym=.22*sin(arc+seed)+.16*cos(arc*2-seed);
                float w=frac((arc+asym+bend*.6)/6.283185)*3;
                float jag=(hash(float2(floor(r*.52),seed))-.5)*2.3;
                dist=(frac(w)-.5)*r*2.094395+jag;
                return fmod(floor(w)+step(0,dist),3);
            }
            half4 Wear(float2 p,half4 tex)
            {
                float crack;
                float part=sector(p,_Fx.z,crack);
                float dmg=_Fx.x;
                float radius=min(_Grid.x,_Grid.y)*.5;
                float r=length(p);
                float cut=abs(crack);
                float thin=step(cut,.61+.36*dmg);
                if(_Fx.w>=1)
                {
                    float life=_Fx.w-1;
                    float3 c=lerp(tex.rgb*.75,_Ink.rgb,ridge(cut,2.2)*(1-life));
                    return half4(c,tex.a*(1-smoothstep(.33,1,life))*step(abs(part-_Fx.x),.25));
                }
                float spread=saturate((dmg-.12)*1.35);
                float core=1-smoothstep(radius*spread,radius*spread+1.6,r);
                float spur=r-radius*(.24+.05*part);
                float facet=step(.39,dmg)*step(abs(crack-spur*.68),.53)*step(0,spur)*step(spur,.36*radius);
                float mask=max(thin,facet*.78)*core;
                float hot=smoothstep(.40,.87,dmg);
                float lit=ridge(cut,3.4)*hot*core;
                float flare=step(.80,dmg)*step(.74,hash(floor(p)+floor(_Grid.w*7)));
                float3 metal=lerp(float3(.019,.009,.006),_Ink.rgb,hot);
                float3 col=lerp(_Ink.rgb*.38,metal,mask);
                col+=_Ink.rgb*(flare*.65+_Fx.y*.8)*mask;
                col+=_Ink.rgb*float3(.95,1,.8)*step(.88,dmg)*thin*.32*core;
                float a=max(mask,lit*.51);
                if(_Fx.w>0)
                {
                    float bolt=abs(p.y+floor(2.2*sin(p.x*.61+floor(_Grid.w*15)))+.27*p.x);
                    float arc=step(bolt,.82)+.28*ridge(bolt,3);
                    col=lerp(col,float3(.38,.89,1),saturate(arc*_Fx.w*3));
                    a=max(a,arc*_Fx.w);
                }
                return half4(col,tex.a*saturate(a));
            }

            half4 Canister(float2 uv,float2 p,half4 tex)
            {
                float lum=dot(tex.rgb,float3(.24,.62,.14));
                float body=lerp(.22,1,smoothstep(.008,.085,lum));
                float t=_Grid.w+_Fx.y;
                float level=.56+.088*sin(t*2.4)+.068*sin(uv.x*6.28+t*3.6);
                float meniscus=step(abs(uv.y-level)*_Grid.y,.82);
                float fill=step(uv.y,level);
                float2 q=float2(p.x,p.y-floor(t*5));
                float bubbles=step(.942,hash(q))*step(.18,uv.y);
                float rim=step(.22,lum);
                float3 c=lerp(float3(.003,.16,.039),float3(.027,.88,.23),uv.y+rim*.22);
                c*=.18+.82*fill;
                c+=float3(.46,.99,.57)*max(meniscus,bubbles*.73);
                float wall=step(abs(uv.x-.5),.32)*band(uv.y,.18,.80);
                half4 fuel=half4(c,tex.a*body*(.11+.19*rim+wall*(.21+fill*.15+meniscus*.54+bubbles*.32)));
                float pulse=.5+.5*sin(t*4.2);
                float vent=step(1,fmod(abs(p.y),4))*band(uv.x,.24,.76)*band(uv.y,.24,.76);
                float core=saturate(1-2*length(uv-.5));
                half4 tank=half4(lerp(float3(.92,.047,.012),float3(1,.61,.065),core*vent+.2*pulse),
                    tex.a*body*(.25+.58*core*vent+.24*pulse));
                return lerp(fuel,tank,step(.5,_Fx.x));
            }

            half4 Temper(float2 uv,half4 tex)
            {
                // Follow the painted capacitors and barrel instead of drawing bars over the armor.
                if (_Fx.z > .5)
                {
                    float energy = smoothstep(.15,.48,min(tex.g,tex.b)-tex.r);
                    float pulse = 1-smoothstep(.04,.15,abs(uv.y-(1-_Fx.y)*1.18));
                    float channel = (1-step(.065,abs(uv.x-.5)))*smoothstep(.38,.56,uv.y);
                    float rim = smoothstep(.82,.97,uv.y)*(1-step(.18,abs(uv.x-.5)));
                    float intensity = energy*(.24+.6*pulse+.38*_Fx.y)
                                    + channel*(.18+.46*pulse) + rim*.68*_Fx.y;
                    float3 c = lerp(_Ink.rgb,float3(.89,1,1),max(_Fx.y,pulse)*.88);
                    return half4(c,tex.a*saturate(intensity*_Fx.x));
                }
                float lum=dot(tex.rgb,float3(.28,.58,.14));
                float h=_Fx.x;
                float along=uv.y;
                float vent=step(.44,along)*step(abs(uv.x-.5),.27);
                float bands=band(frac(along*8),.06,.40)*vent;
                float exposure=step(.018,lum)*smoothstep(.16,.83,along);
                // Retain the steel silhouette, light the vent slots and the inner bore.
                float bore=step(.84,along)*step(abs(uv.x-.5),.13);
                float3 c=lerp(_Ink.rgb*.48,_Ink.rgb,bands);
                c=lerp(c,float3(.84,.96,1),bore*(.56+.44*_Fx.y));
                float a=exposure*(.14+.69*bands+.74*bore);
                return half4(c,tex.a*saturate(a*h));
            }

            half4 Exhaust(float2 p)
            {
                // The engine is at the local negative X end, independent of heading.
                float len=6+_Fx.x*8+_Fx.y*4;
                float a=-(p.x+_Fx.z);
                float k=saturate(1-a/len);
                float jet=step(abs(abs(p.y)-_Fx.z*.36),k*(1.9+_Fx.x));
                float halo=ridge(abs(p.y)-_Fx.z*.36,4)*k;
                float3 c=lerp(float3(.015,.32,.97),float3(.72,1,1),k*k);
                return half4(c,step(0,a)*max(jet*k,halo*.34));
            }

            half4 Salvage(float2 p)
            {
                float k=_Fx.x;
                float d=p.x+_Grid.x*.5;
                float path=max(2,_Grid.x-2);
                float phase=frac(k*1.65+d/path);
                float pulse=step(.75,phase)*step(abs(p.y-2*sin(d*.18+k*11)),1);
                float front=ridge(d-path*(1-k),9);
                float glow=ridge(p.y,3+2*front);
                float strength=sin(3.14159*k);
                return half4(lerp(float3(.015,.56,.95),float3(.74,1,1),front),
                    strength*max(glow*(.24+.63*front),pulse*.86));
            }

            half4 Aegis(float2 p)
            {
                float r=_Grid.x*.5;
                float d=length(p)/r;
                float2 cell=float2(1.73205,1)*max(6,floor(r/6));
                float2 a=p-cell*floor(p/cell+.5);
                float2 b=p-cell*(floor(p/cell)+.5);
                float2 q=abs(dot(a,a)<dot(b,b)?a:b);
                float edge=max(dot(q,float2(.866025,.5)),q.y);
                float lattice=step(cell.y*.5-1,edge);
                float range=length(p/r-_Fx.yz);
                float wave=ridge(range-_Fx.x*2.25,.22)*saturate(1.3-_Fx.x);
                float rim=ridge(d-.94,2/r);
                float breakage=_Fx.w;
                float cellId=hash(floor((p-(dot(a,a)<dot(b,b)?a:b))*.8));
                float intact=step(breakage,cellId+.003)*step(d,.96);
                float glow=max(rim*.74,lattice*(.16+.8*wave+.16*d));
                float3 color=lerp(_Ink.rgb,float3(.95,1,1),max(wave,breakage));
                float arc=atan2(p.y,p.x+.0001)*2.86479+9;
                float grain=hash(float2(floor(arc),23));
                float ring=.74+.14*grain+breakage*(grain*.15-.03);
                float radial=d-ring;
                float tangential=frac(arc)-.5+radial*(grain*8-4)*breakage;
                float fragment=step(abs(tangential),.24*(1-breakage)+.038)*step(abs(radial),.020+.038*grain);
                float splinters=fragment*saturate(breakage*9)*(1-breakage);
                return half4(color,saturate(intact*(glow+.28*wave)+splinters));
            }

            // Fixed pixel positions, varying brightness. Keep stars below the value of a shot.
            float3 Constellation(float2 p,float t,float seed,float scale)
            {
                float2 cell=floor(p/scale);
                float h=hash(cell+seed);
                float2 at=floor((float2(.13,.14)+.72*float2(h,hash(cell-seed-37)))*scale)+.5;
                float2 q=abs(p-cell*scale-at);
                float blink=.65+.35*sin(h*180+t*(.8+1.4*h));
                float speck=step(max(q.x,q.y),.51)*step(.48,h)*(.24+.76*h);
                float glint=step(.963,h)*step(min(q.x,q.y),.55)*step(max(q.x,q.y),2.55);
                return lerp(float3(.45,.7,1),float3(1,.78,.55),step(.86,h))*(speck+.23*glint)*blink;
            }

            float3 Cirrus(float2 v,float t,float id,float edge)
            {
                // The edge of a distant spiral arm. A dark cut separates the two cloud banks.
                float angle=.49*cos(id*2.4+.44);
                float2 u=turn(v,angle);
                u.y+=.155*sin(3*u.x+id*1.71)+.064*cos(5*u.x+id*.82);
                float2 p=u*float2(3,7)+float2(id*11+t*.008,13.8);
                float a=noise(p*.64);
                p.y+=1.8*a;
                float b=noise(p*1.44);
                float f=.43*a+.30*b+.17*noise(p*3.7+b)+.10*noise(p*12);
                float d=abs(u.y+.06+.33*(f-.52));
                float fog=ridge(d,.42)*saturate((f-.28)*2.4);
                float cut=ridge(d-.064,.058)*saturate((f-.34)*3.9);
                float wisps=floor(saturate(fog*.82+cut*.44-ridge(d,.054)*.44)*19)/19;
                float3 ice=lerp(float3(.12,.29,.77),_Ink.rgb,.79);
                float3 dust=lerp(float3(.39,.20,.73),float3(.84,.43,.22),step(.5,_Ink.r));
                if(id==1) dust=float3(.46,.61,.84);
                if(id==6) dust=float3(.17,.87,.55);
                if(id==10) dust=float3(.82,.07,.58);
                if(id==11) dust=float3(.13,.25,.75);
                float3 tint=lerp(ice,dust,smoothstep(-.33,.38,u.x+.45*(a-.5)));
                return float3(.0009,.0018,.0045)+edge*(tint*wisps*.106+ice*(.004+.017*fog));
            }

            float3 EndlessSky(float2 v,float t,float edge)
            {
                // Two tidal streams behind the play field, with the far bank in shadow.
                float2 u=turn(v,-.24);
                float2 n=u*float2(4,8)+float2(.014*t,5);
                float drift=noise(n*.52);
                float f=.54*noise(n+drift)+.29*noise(n*2.5+drift)+.17*noise(n*8.4);
                float h=abs(u.y+.082*(f-.5)+.17*(drift-.5));
                float path=.095+.54*u.x*u.x;
                float d=h-path;
                float veil=ridge(d,.35)*saturate((f-.19)*1.9);
                float lace=ridge(d+.05,.10)*saturate((f-.31)*3.1);
                float filament=ridge(d+.102-.042*f,.010)*(.36+.6*f);
                float3 cyan=float3(.044,.76,.69),amber=float3(1,.48,.12);
                float3 hue=lerp(cyan,amber,smoothstep(.17,.44,u.y-.32*u.x+f*.14));
                float3 c=float3(.0007,.0024,.0048)+float3(.02,.19,.23)*edge*.061*drift;
                float ink=floor((.57*veil+.45*lace+.35*filament)*20)/20;
                c+=edge*hue*ink*.144;
                // Thin orbital wakes at the very edges. Avoid a closed reticle around the player.
                float side=length(u*float2(.66,1.05))-.50;
                float rim=ridge(side,.0032)+.36*ridge(side-.024,.0017);
                c+=hue*rim*edge*smoothstep(.19,.67,abs(u.x))*(.032+.12*drift);
                return c;
            }

            half4 Dust(float2 p)
            {
                float2 v=p/_Grid.y;
                float t=_Grid.w;
                float edge=smoothstep(.12,.72,length(v*float2(.93,1.25)));
                float3 c;
                UNITY_BRANCH if(_Fx.x>11.5) c=EndlessSky(v,t,edge);
                else c=Cirrus(v,t,_Fx.x,edge);
                c+=Constellation(p,t,_Fx.x+13,29)*(.032+.134*edge);
                c+=Constellation(p,t*.61,_Fx.x+64,16)*(.009+.038*edge);
                return half4(c,1);
            }

            // One render-pixel inside the silhouette, including tightly cropped sprites.
            half Coverage(float2 uv)
            {
                float2 inside = step(0,uv)*step(uv,1);
                return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,_Crop.xy+_Crop.zw*uv).a*inside.x*inside.y;
            }
            half4 Acquired(float2 uv, half a)
            {
                float2 h = 1/_Grid.xy;
                half inner = min(min(Coverage(uv+float2(h.x,0)),Coverage(uv-float2(h.x,0))),
                                 min(Coverage(uv+float2(0,h.y)),Coverage(uv-float2(0,h.y))));
                return half4(_Ink.rgb,saturate(a-inner));
            }
            half4 SightRange(float2 p)
            {
                float2 q = p/_Fx.xy;
                float distancePx = abs(length(q)-1)*_Fx.x;
                float turn = atan2(q.y,q.x)*.15915494;
                float dash = abs(frac(turn*_Fx.z+.5)-.5);
                float mark = step(distancePx,.66)*step(dash,.20);
                float ink = step(distancePx,1.42)*step(dash,.27);
                return half4(lerp(float3(.025,.06,.09),_Ink.rgb,mark),max(mark,ink*.6));
            }

            half4 Frag(Varyings i):SV_Target
            {
                float2 p=floor(i.uv*_Grid.xy)+.5;
                float2 uv=p/_Grid.xy;
                p-=_Grid.xy*.5;
                half4 dst=half4(0,0,0,0);
                UNITY_BRANCH if(_Grid.z<.5) dst=Dust(p);
                else if(_Grid.z<1.5) dst=Exhaust(p);
                else if(_Grid.z<2.5) dst=Salvage(p);
                else if(_Grid.z<3.5) dst=Aegis(p);
                else if(_Grid.z>7.5) dst=SightRange(p);
                else
                {
                    half4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,_Crop.xy+_Crop.zw*uv);
                    if(_Grid.z<4.5) dst=Wear(p,tex);
                    else if(_Grid.z<5.5) dst=Canister(uv,p,tex);
                    else if(_Grid.z<6.5) dst=Temper(uv,tex);
                    else dst=Acquired(uv,tex.a);
                }
                dst.a*=_Ink.w;
                return dst;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
