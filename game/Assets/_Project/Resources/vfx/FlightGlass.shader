Shader "SalvageRun/FlightGlass"
{
    Properties
    {
        _MainTex ("Camera", 2D) = "white" {}
        _Display ("Grid, seconds, intensity", Vector) = (960,540,0,1)
        _Impact ("Centre, elapsed, scale", Vector) = (480,270,0,1)
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _Display,_Impact;
        struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
        Varyings Vert(float4 p:POSITION,float2 uv:TEXCOORD0)
        {
            Varyings o; o.pos=UnityObjectToClipPos(p); o.uv=uv; return o;
        }
        float hash(float2 p)
        {
            float3 v=frac(p.xyx*float3(.1031,.1030,.0973));
            v+=dot(v,v.yzx+33.33);
            return frac((v.x+v.y)*v.z);
        }
        float ridge(float x,float n) { return saturate(1-abs(x)/n); }
        float3 readGlass(float2 p)
        {
            return tex2D(_MainTex,(clamp(floor(p),0,_Display.xy-1)+.5)/_Display.xy).rgb;
        }
        half4 Hit(Varyings i):SV_Target
        {
            float2 px=floor(i.uv*_Display.xy)+.5;
            float2 d=(px-_Impact.xy)/max(.3,_Impact.w);
            float t=_Impact.z;
            float r=length(d);
            float power=_Display.w*saturate(1-t/.46);
            float front=12+(1-pow(saturate(1-t/.46),3))*161;
            float ring=ridge(r-front,14);
            float2 radial=d/max(1,r);
            float facet=hash(floor((radial+.04)*5));
            float shards=ridge(r,136)*smoothstep(0,38,r);
            float2 offset=radial*power*(11*ring+13*(facet-.5)*shards);
            float2 split=radial*power*(3.3*ring+2.8*shards);
            // Leave the original GUI.DrawTexture pass in place outside displaced pixels.
            clip(185-r);
            float3 col=readGlass(px+offset);
            col.r=lerp(col.r,readGlass(px+offset+split).r,.65);
            col.b=lerp(col.b,readGlass(px+offset-split).b,.65);
            #ifndef UNITY_COLORSPACE_GAMMA
                col=LinearToGammaSpace(max(0,col));
            #endif
            col+=float3(.13,.28,.36)*power*ridge(r-front,2.3)*(.25+.75*facet);
            return half4(col,saturate((ring+shards)*3.3)*saturate(power*4));
        }
        half4 Snow(Varyings i):SV_Target
        {
            float2 p=floor(i.uv*_Display.xy);
            float t=floor(_Display.z*18);
            float row=hash(float2(floor(p.y/5),t));
            float slip=step(.84,row);
            float n=hash(float2(floor(p.x*.5)+t*9,p.y));
            float h=ridge(p.y-frac(_Display.z*.74)*_Display.y,42);
            float scan=step(1,fmod(p.y,3));
            float3 c=float3(.015,.029,.048)+(.036+.16*n+.052*h)*(.43+.57*scan);
            float edge=step(.65,hash(float2(floor(p.x/70),floor(p.y/5)+t)));
            c+=slip*edge*float3(.027,.134,.16);
            c+=slip*step(.82,hash(float2(floor((p.x+9)/84),t+p.y)))*float3(.21,.025,.013);
            return half4(c,1);
        }
        half4 Cut(Varyings i):SV_Target
        {
            float t=saturate(_Display.z/.43);
            float2 p=abs(floor((i.uv-.5)*_Display.xy));
            float halfHeight=max(1.1,124*pow(saturate(1-t*2),3));
            float halfWidth=max(1,456*(1-smoothstep(.38,.91,t)));
            float horiz=step(p.x,halfWidth);
            float envelope=ridge(p.y,halfHeight+11)*horiz;
            float stripe=step(p.y,halfHeight)*horiz;
            float beam=step(abs(p.y-halfHeight),1.12)*horiz;
            float spark=ridge(p.x,22)*ridge(p.y,6)*smoothstep(.67,.86,t);
            float a=max(.29*envelope,.23*stripe*step(1,fmod(p.y,3)));
            a=max(a,max(beam*(.45+.55*t),spark));
            float3 c=lerp(float3(.12,.75,.76),1,saturate(spark+beam*.64));
            return half4(c,a*(1-smoothstep(.8,1,t))*_Display.w);
        }
        ENDCG
        Pass
        {
            Name "Contact"
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Hit
            ENDCG
        }
        Pass
        {
            Name "Static"
            Blend Off
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Snow
            ENDCG
        }
        Pass
        {
            Name "SignOff"
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Cut
            ENDCG
        }
    }
    Fallback Off
}
