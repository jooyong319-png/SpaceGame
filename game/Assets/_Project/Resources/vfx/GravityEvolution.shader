Shader "SalvageRun/GravityEvolution"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Grid ("Field size and half separation", Vector) = (512,512,0,0)
        _Phase ("Spin age, echo time, white, flash", Vector) = (0,-1,0,1)
        _Shape ("Core, wave radius, motion, visibility", Vector) = (18,160,1,1)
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
                float4 _Grid,_Phase,_Shape;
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
            float2 spin(float2 p, float a)
            {
                float s,c;
                sincos(a,s,c);
                return float2(p.x*c-p.y*s,p.x*s+p.y*c);
            }
            float3 dye(float heat,float3 pigment)
            {
                float k=floor(saturate(heat)*12+.5)/12;
                return lerp(pigment*.47,pigment,saturate(k*2))+
                    (1-pigment)*smoothstep(.43,.97,k)+saturate(heat-1)*.58;
            }
            // A compact shadow in front of a tipped accretion disc. The far side is lensed up over the rim.
            float4 Well(float2 pixel,float signId)
            {
                float age=_Phase.x, white=_Phase.z;
                float t=age*_Shape.z;
                float ready=smoothstep(1.82,2.98,age);
                float pinch=smoothstep(2.7,3.02,age);
                float size=_Shape.x*lerp(.15,1,smoothstep(0,.32,age))*(1+ready*.23-pinch*.39);
                float2 q=spin(pixel,signId*.34+.16*sin(t*2.3));
                float d=length(q),r=d/size;
                if (r>5.65) return 0;
                float a=atan2(q.y,q.x);
                float2 n=q/max(d,.01);
                float turn=t*(2.6+.8*ready);
                float noise=mist(n*8+turn+float2(r*2,0));
                float band=r+.05*(noise-.5);
                float grain=hash(floor(pixel)+floor(t*10));
                float2 flat=float2(q.x,(q.y+sin(q.x*.038+turn)*1.15)*3.25);
                float axis=length(flat)/size;
                float az=atan2(flat.y,flat.x);
                float ripples=sin(axis*27+noise*4-turn*5);
                float hot=mist(float2(axis*6+sin(az*4+turn*3),cos(az+turn)*5));
                float disc=ridge(axis-1.57,1.71)*(.45+hot*.76+ripples*.16);
                disc+=ridge(axis-1.64, .093)*.82+ridge(axis-2.33,.055)*.51;
                disc*=smoothstep(.68,1.08,axis);
                float outside=smoothstep(.95,1.05,r);
                disc*=max(outside,smoothstep(-.11,.08,-q.y/size));
                float rim=ridge(band-1, .092)+ridge(band-1.13,.2)*(.33+.32*noise);
                float lens=ridge(r-1.27-.09*n.y,.055)*saturate(n.y+.35);
                float fold=frac((a+2.9*log(max(r,.2))+turn)*.47746+.21*noise);
                float hair=ridge(fold-.6,.13)*ridge(r-1.85,1.13)*(.19+grain*.37);
                float spinDust=step(.904,grain)*ridge(fold-.53,.38)*ridge(r-2.38,1.46);
                float flick=hash(float2(floor(a*48),7));
                float rain=ridge(frac(r*.37+turn+flick)-.5,.07)*step(.78,flick)*ridge(r-2.54,2.1);
                float halo=ridge(r-1.1,2.1);
                float core=(rim+.81*lens+disc+hair+spinDust+rain*.66);
                float3 pigment=signId>0?float3(.59,.2,1):float3(.05,.62,1);
                pigment=lerp(pigment,float3(.13,.94,1),white*ready);
                float3 col=dye(core+.24*halo*outside,pigment);
                float alpha=max(1-outside,saturate(core*1.68+halo*halo*.59));
                col=lerp(float3(.008,.002,.034),col,max(outside,saturate(disc*1.6)));
                if(white>.5)
                {
                    // Fractures travel inward before the shell inverts.
                    float radial=a*1.43+.16*mist(q*.14)+.06*sin(q.x*.8);
                    float crack=ridge(frac(radial)-.5,.028+.037*ready)*step(.27,hash(floor(radial).xx));
                    float vein=crack*smoothstep(.96-ready,1.08-ready,r)*ready*1.94*(1-smoothstep(.8,1.34,r));
                    vein+=ridge(r-.94,.052)*ready;
                    float invert=smoothstep(2.56,2.94,age);
                    float burn=vein+ridge(r,1.06)*invert*2.6+ridge(q.y,1.6)*ridge(q.x,size*4)*invert;
                    col+=float3(.65,1,1)*burn;
                    alpha=saturate(alpha+burn);
                }
                return float4(col,alpha);
            }
            float4 Pair(float2 p)
            {
                float2 wing=_Grid.zw;
                float4 a=Well(p-wing,1), b=Well(p+wing,-1);
                float side=step(0,dot(p,wing));
                float4 front=lerp(b,a,side), rear=lerp(a,b,side);
                float len=max(1,length(wing));
                float2 axis=wing/len;
                float2 local=float2(dot(p,axis),dot(p,float2(-axis.y,axis.x)));
                float t=abs(local.x)/len;
                float flow=frac(1.75*t-_Phase.x*1.85*_Shape.z);
                float braid=abs(local.y-local.x*(1-t)*1.04);
                float bridge=ridge(braid,2.2)*(1-smoothstep(.78,1,t))*(.22+.5*flow);
                float d=length(p);
                float theta=atan2(local.y,local.x);
                float winding=frac((theta-(d-len)/(len+26)*3.2)*.31831+.5);
                float curl=ridge(winding-.5,.035)*ridge(d-len-22,42);
                float fleck=mist(float2(d*.19+_Phase.x*3,theta*5));
                float trail=(bridge+curl*(.16+fleck*.83))*smoothstep(16,65,len);
                float alpha=front.w+rear.w*(1-front.w);
                float3 rgb=lerp(rear.rgb*rear.a,front.rgb,front.a)+float3(.48,.51,1)*trail*(1-front.a);
                alpha=saturate(alpha+trail*(1-front.a));
                return float4(rgb/max(.01,alpha),alpha);
            }

            float4 ReleaseWave(float2 p)
            {
                float t=_Phase.y;
                float white=_Phase.z;
                float d=length(p),a=atan2(p.y,p.x);
                float2 n=p/max(1,d);
                float f=saturate(1-t/1.06);
                float arrival=1-pow(1-saturate(t/.55),3);
                float radius=max(50,_Shape.y);
                float rim=radius*arrival;
                float spokes=hash(float2(floor(112*a),3));
                float shimmer=mist(n*10-t*4);
                float delta=d-rim-(shimmer-.5)*5;
                float ripple=ridge(delta,2.6)+.41*ridge(delta,10)+.68*ridge(delta+12,1.45);
                ripple+=ridge(delta+25,3.5)*.37*shimmer;
                float streak=ridge(d-rim*(.3+.65*spokes),9+spokes*14)*step(.82,spokes);
                float sparkle=step(.938,hash(floor(p-n*floor(t*14)*5)))*ridge(delta+14,30);
                float plane=ridge(p.y+p.x*.14,1.3+f*f*3)*ridge(d,min(255,radius*1.3))*ridge(t,.54);
                float body, stream,back;
                if(white>.5)
                {
                    float core=(1-smoothstep(.09,.68,t))*26+2;
                    float base=ridge(d,core*2.22);
                    body=base*base*2.84+ridge(d-core,2.2)*.95;
                    float jet=abs(p.x+p.y*.32);
                    float shaft=ridge(jet,2.2+abs(p.y)*.04)*ridge(d,155)*smoothstep(0,.1,t);
                    stream=shaft+ridge(jet,1)*ridge(d,190)+plane*.67;
                    back=base*.88;
                    ripple*=.22;
                    streak*=.16;
                    float skirt=ridge(length(float2(p.x,p.y*3.9))-core*1.64,11);
                    body+=skirt*.91*ridge(t,.62);
                }
                else
                {
                    // Collapsing binary: contracting shadow, opposed remnant spirals, outgoing gravity fronts.
                    float shadow=29*(1-smoothstep(.02,.53,t));
                    float twist=a*2.0+d*.076+t*10;
                    float swirl=pow(saturate(.5+.5*cos(twist)),12)*ridge(d-shadow,57);
                    float disk=ridge(d-shadow,3.4)*1.15;
                    body=disk+swirl*.78+ridge(t,.16)*ridge(d,53);
                    stream=plane*1.15+ridge(p.x-.35*p.y,1.6)*ridge(d,103)*ridge(t,.32);
                    back=ridge(d,shadow+35)*.91;
                }
                float flash=ridge(t,.175)*ridge(d,94)*_Phase.w;
                float bright=(body+stream+sparkle+streak*.57+ripple)*f+flash*1.6;
                float3 pigment=lerp(float3(.48,.19,1),float3(.04,.81,1),white);
                pigment=lerp(pigment,float3(.12,.65,1),.55*step(0,p.x)*(1-white));
                float3 col=dye(bright,pigment);
                col=lerp(float3(.016,.005,.06),col,saturate(bright*2.38));
                float alpha=saturate(f*back+bright*1.35)*_Shape.w;
                return float4(col,alpha);
            }
            half4 Frag(V i):SV_Target
            {
                float2 p=floor(i.uv*_Grid.xy)+.5-_Grid.xy*.5;
                float4 result=0;
                UNITY_BRANCH if(_Phase.y<0)
                {
                    UNITY_BRANCH if(_Phase.z>.5) result=Well(p,1);
                    else result=Pair(p);
                }
                else result=ReleaseWave(p);
                return result;
            }
            ENDHLSL
        }
    }
}
