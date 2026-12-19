Shader "SalvageRun/NovaAwakening"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Field ("Pixels and center offset", Vector) = (960,540,0,0)
        _Stage ("Seconds, heat, radius, solar", Vector) = (0,1,28,0)
        _Arc ("Azimuth, phase, reach, half angle", Vector) = (0,0,130,.72)
        _Style ("Flash, movement, foot radius, pulse", Vector) = (1,1,30,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Field,_Stage,_Arc,_Style;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V Vert(float3 pos:POSITION, float2 uv:TEXCOORD0)
            {
                V o; o.pos=TransformObjectToHClip(pos); o.uv=uv; return o;
            }
            float hash(float2 p)
            {
                float3 v=frac(p.xyx*float3(.1031,.103,.0973));
                v+=dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }
            float mist(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            float ridge(float d,float w) { return saturate(1-abs(d)/w); }
            float blocks(float x) {return floor(saturate(x)*9+.5)/9;}
            float3 fire(float s)
            {
                float3 c=lerp(float3(.39,.025,.07),float3(.96,.145,.045),saturate(s*3.6));
                c=lerp(c,float3(1,.57,.065),saturate((s-.28)*2.9));
                return lerp(c,float3(1,.996,.78),saturate((s-.62)*2.8));
            }
            half4 Sun(float2 p)
            {
                float age=_Stage.x, heat=_Stage.y, t=floor(age*18)*.05556*lerp(.44,1,_Style.y);
                float birth=smoothstep(0,.46,age);
                float r=max(4,_Stage.z*(.24+.76*birth+.21*ridge(age-.38,.24)));
                float d=length(p), a=atan2(p.y,p.x), u=d/r;
                float2 n=p/max(d,.01);
                float pulse=_Style.w;
                float arc=sin(3.141593*saturate(_Arc.y));
                if (u>2.55 && arc<.01) return 0;
                float grain=hash(p+floor(t*7));
                float2 swirl=float2(n.x*6+t*.38,n.y*6-t*.22);
                float knot=mist(swirl+u*2.4);
                float wisps=mist(n*24+float2(t,-t)-u*3);
                float edge=u+.052*(knot-.5)+.055*(wisps-.5);
                float ign=1-smoothstep(.06,.54,age);
                // Convective granules, dark sunspots, golden faculae and a fine limb.
                if(edge<=1)
                {
                    float z=sqrt(saturate(1-u*u));
                    float2 q=p/r*(1.8-.68*z)*4;
                    q.x+=t*.54;
                    float flow=mist(q*.63+t*.31);
                    float cell=mist(q*1.55+flow*2.4+float2(0,t*.84));
                    float convection=mist(q*4.7+float2(t,cell*2.5));
                    float f=.05+heat*.115+z*.13+cell*.44+convection*.145+grain*.03;
                    f-=.47*smoothstep(.65,.86,flow)*smoothstep(.36,.8,cell);
                    f+=.31*ridge(cell-.52,.115)*convection+.29*ridge(edge-.92,.08);
                    f+=.22*pulse+.62*ign;
                    float3 col=fire(blocks(f));
                    if(edge>.963) col=float3(1,.94,.53);
                    return half4(col,1);
                }
                float corona=1-smoothstep(.98,1.4+.23*heat+.32*knot,edge);
                float strands=mist(n*12+float2(u*3-t,u*1.4-t));
                float plasma=saturate(corona*(.29+strands*1.1+wisps*.44));
                float alpha=.19*saturate(1-(edge-1)*.88)+plasma*.81;
                float f=.09+plasma*.34+.36*ridge(edge-1,.12)+.38*ign;
                // Short quiescent prominences rotate independently of the attack front.
                float loops=0;
                [unroll] for(int i=0;i<4;i++)
                {
                    float turn=1.57*i+.57+.17*t;
                    float2 ax=float2(cos(turn),sin(turn));
                    float2 q=float2(dot(p/r,ax),dot(p/r,float2(-ax.y,ax.x)));
                    q.y-=(q.x-1)*.22;
                    q.x=(q.x-.92)/(.27+.3*heat+.14*sin(t*1.9+3*i));
                    q.y*=3.6;
                    float loop=ridge(length(q)-1+.15*wisps,.16);
                    loops=max(loops,loop);
                }
                f=max(f,loops*.87);
                alpha+=loops*1.6;
                // The bright loop traces the parabolic sector used by SolarTick.
                if(arc>.005)
                {
                    float s,c; sincos(_Arc.x,s,c);
                    float theta=atan2(n.y*c-n.x*s,n.x*c+n.y*s)/max(.01,_Arc.w);
                    float phase=saturate(_Arc.y);
                    float rise=smoothstep(0,.5,phase)*(1-smoothstep(.53,1,phase));
                    float span=saturate(1-theta*theta);
                    float height=(_Arc.z-_Style.z)*rise;
                    float apex=_Style.z + height*span;
                    float w=abs(theta), normal=rsqrt(1+pow(2*height*w/max(1,d*_Arc.w),2));
                    float delta=(d-apex)*normal;
                    float flux=mist(p*.12-n*t*3);
                    float dist=delta + (flux-.5)*5;
                    float lines=ridge(dist,3.6)+.69*ridge(dist+6+flux*4,2.8)+.45*ridge(dist-4,2.2);
                    float under=smoothstep(.5,.9,phase)*ridge(dist+12*span,5);
                    float border=1-smoothstep(.98,1.06,w);
                    float fill=step(d,apex)*span*(.055+.19*flux);
                    float filaments=mist(float2(theta*20+flux*2,(d-apex)*.036-5*phase));
                    fill+=step(.67,filaments)*ridge(dist+19,22)*span*.52;
                    float glow=border*(ridge(dist,19)*.54+fill);
                    float stream=border*(lines+under)*min(1,arc*5);
                    f=max(f,.2*glow+.96*stream);
                    alpha+=1.3*stream+glow*arc;
                    float fleck=step(.922,grain)*ridge(dist-6,18)*border;
                    f+=fleck; alpha+=fleck;
                }
                alpha+=ign*ridge(u-1.8,.68)*(.32+wisps*.42);
                return half4(fire(blocks(f)),floor(saturate(alpha)*20+.5)/20);
            }

            half4 Collapse(float2 p, float2 n, float age, float d, float beam, float flash)
            {
                float t=saturate(1+age/.92);
                float press=smoothstep(.36,.88,t);
                float r=lerp(28+23*smoothstep(0,.39,t),3.3,press);
                float u=d/r;
                float lobe=mist(n*9+t*2+u);
                float mask=saturate(.14+.79*t+.33*smoothstep(.745,.88,t));
                float3 sky=float3(.034,.022,.087)*(1-t);
                float needle=ridge(p.y,1.3+2.7*press)*ridge(d,222)*press;
                float tail=frac(beam*9+t*t*1.8+d*.0045);
                float rays=step(.71,beam)*smoothstep(.8,1,tail)*ridge(d,366)*(1-smoothstep(.76,.94,t));
                float rim=1-smoothstep(.87,1.32,u+.28*(lobe-.5));
                float corona=ridge(u-1,.88)*(.66+lobe)*.46;
                float cut=1-smoothstep(.854,.988,t);
                float core=(rim+needle+corona)*cut;
                float3 color=lerp(float3(.87,.24,.09),float3(1,.96,.7),saturate(core));
                color=lerp(color,float3(.78,.85,1),press);
                float k=saturate(core+rays);
                return half4(lerp(sky,color,k),max(mask*lerp(.36,1,flash),k));
            }
            half4 Detonate(float2 p, float2 n, float age, float d, float spoke, float beam, float flash)
            {
                float grain=hash(p+floor(age*8));
                float life=saturate(age/1.35), blast=1-smoothstep(.025,.194,age);
                float fall=1-smoothstep(.48,1,life);
                float progress=saturate(age/1.14);
                float front=18+795*progress*(2-progress);
                float rough=mist(n*10+age*2);
                float outflow=mist(n*54+age*4);
                float delta=d-front-(rough-.5)*52-(outflow-.5)*18;
                float broken=mist(p*.043-n*age*28);
                float crest=ridge(delta,9+broken*25);
                float ember=ridge(delta+30+broken*24,17)*outflow;
                float flare=ridge(p.y,1+8*(1-life))*ridge(d,455)*ridge(age,.57);
                float flame=ridge(delta+54,87)*(.35+broken*.65);
                // Radial streaks fall behind the shock front and separate into sparks.
                float tip=(front-32)*(.23+beam*.73);
                float rays=pow(beam,5)*ridge(d-tip,64+beam*82)*ridge(age,.66)*1.35;
                float trail=pow(hash(float2(floor(spoke*975),7)),7);
                float flecks=trail*ridge(d-(.26+trail*.38)*front,12+trail*17);
                float haze=mist(n*7-float2(d*.008-age*5,age));
                float cloud=mist(p*.018-n*age*17+float2(haze,rough)*2);
                float debris=hash(floor(p-n*floor(age*20)*6));
                float dust=saturate(cloud*1.7-.65)*ridge(d-front*.44,front*.34)*step(d,front);
                float sparkle=step(.962,debris)*smoothstep(.26,.92,dust)*1.36;
                dust*=.23*ridge(age,.54)*(.55+grain);
                float shell=ridge(delta+138+rough*52,7+broken*12)*haze;
                float crossbeam=ridge(d,292)*ridge(p.x-p.y*.44,3.2)*ridge(age,.49);
                flare+=crossbeam;
                float shock=crest+.52*ember+.49*flame;
                float inner=ridge(d,143*(1-life)+15)*ridge(age,.56);
                inner=inner*inner*(.85+.35*broken)+ridge(d,26)*ridge(age,.86);
                float flakes=step(.918,grain)*step(.6,beam)*step(d,front)*ridge(delta+75,140);
                float k=blocks(shock+inner+flare*.79+rays*.95+flakes+flecks+shell*.82+dust*.57+sparkle);
                float3 col=fire(k);
                col=lerp(col,float3(.65,.36,1),.81*smoothstep(.22,.78,life)*(1-k));
                float alpha=fall*saturate(shock*1.3+.36*flame+inner+rays*.83+flare+.8*flakes+flecks+.37*dust+.49*shell+sparkle);
                float white=blast*flash;
                col=lerp(col,float3(1,1,.985),white);
                return half4(col,max(white,alpha*lerp(.5,1,flash)));
            }
            half4 Hyper(float2 p)
            {
                float d=length(p), age=_Stage.x;
                float2 n=p/max(d,.1);
                float a=atan2(p.y,p.x), spoke=frac(a*.15915494+1);
                float beam=hash(float2(floor(spoke*415),12));
                float flash=_Style.x;
                half4 color=0;
                UNITY_BRANCH if(age<0) color=Collapse(p,n,age,d,beam,flash);
                else color=Detonate(p,n,age,d,spoke,beam,flash);
                return color;
            }
            half4 Frag(V i):SV_Target
            {
                float2 p=floor(i.uv*_Field.xy)+.5-_Field.xy*.5-_Field.zw;
                UNITY_BRANCH if(_Stage.w>.5) return Sun(p);
                return Hyper(p);
            }
            ENDHLSL
        }
    }
}
