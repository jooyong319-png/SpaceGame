Shader "SalvageRun/DeckOptics"
{
    Properties
    {
        _MainTex ("Sprite mask", 2D) = "white" {}
        [HideInInspector] _Pane ("Pixel grid, seconds, amount", Vector) = (960,540,0,1)
        [HideInInspector] _Lamp ("Light, motion", Vector) = (1,1,1,1)
        [HideInInspector] _State ("Local state", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        ColorMask RGB
        Blend One One
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _Pane, _Lamp, _State;
        struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
        Varyings Vert(float4 p:POSITION, float2 uv:TEXCOORD0)
        {
            Varyings o;
            o.pos = UnityObjectToClipPos(p);
            o.uv = float2(uv.x,1-uv.y);
            return o;
        }
        float2 pixel(Varyings i) { return floor(i.uv * _Pane.xy) + .5; }
        float ramp(float x, float radius) { return saturate(1-abs(x)/radius); }
        float spot(float2 v) { float k=saturate(1-dot(v,v)); return k*k; }
        float stripe(float d, float lo, float hi) { return step(lo,d)-step(hi,d); }
        float3 cool() { return lerp(float3(.65,.88,1),_Lamp.rgb,.72); }
        half4 lightOut(float3 c)
        {
            c=saturate(c*_Pane.w);
            #ifndef UNITY_COLORSPACE_GAMMA
                // UI is composited after the world pass. Retain dim details over near-black glass.
                c=lerp(GammaToLinearSpace(c),c,.23);
            #endif
            return half4(c,0);
        }

        // 960 x 540. Light grazes the steel posts and instrument wells. The centre
        // of the viewport stays clear, including the sight line during launch.
        half4 Bridge(Varyings i):SV_Target
        {
            float2 p=pixel(i);
            float t=_Pane.z, slide=_State.x, boost=_State.y;
            float x=p.x, y=p.y, ax=abs(x-480);
            float side=sign(x-480);
            float d=260+floor((y-26)*.104)-ax;
            float view=stripe(y,26,302);
            float facing=saturate(.64+side*(slide*.41+.17*sin(.72*t)));
            float beam=frac(t*.19+.24)*500-74;
            float sweep=ramp(y-beam+side*29,38)*_Lamp.w;
            float energy=.65+.55*facing+.45*boost;
            float3 sky=cool();
            float3 c=0;
            if(view>0 && d>-46)
            {
                float glass=step(0,d);
                float ref=d+floor(y*.32)+floor(13*sin(t*.74))+slide*18;
                float spec=stripe(ref,64,85)*.135+stripe(ref,91,96)*.19+stripe(ref,101,103)*.11;
                float edge=ramp(d,46);
                float bounce=ramp(y-302,40)*ramp(x-480-slide*240,290);
                c+=sky*energy*(edge*.218+bounce*.16+glass*spec*ramp(y-70,204));
                // Reflected slits of the console, foreshortened at the bottom of the glass.
                float a=ax+floor((300-y)*.29);
                c+=sky*glass*stripe(y,282,285)*stripe(a,184,272)*step(3,fmod(a,9))*.105;
                c+=sky*energy*(stripe(d,-6,-4)*(.24+.32*sweep)+stripe(d,-23,-22)*.2);
                c+=sky*spot(float2((d+10)/23,(y-beam+side*29)/49))*.26*_Lamp.w;
                // Three interrupted glints travel down the window mullions.
                float led=step(2,fmod(y,8))*stripe(d,-17,-14)*ramp(y-beam+side*29,27);
                c+=sky*led*.54*_Lamp.w;
                c+=sky*ramp(y-27,18)*.085*glass;
            }
            float rail=stripe(y,302,305)*ramp(ax-212,150);
            float2 railPos=float2((x-480-slide*250)/410,(y-302)/38);
            c+=sky*(spot(railPos)*.18+rail*.26)*energy;
            // Instrument light spills onto the bezel, never over the monitor text.
            float2 bay=float2(ax-391,y-87);
            float2 outside=max(abs(bay)-float2(66,54),0);
            c+=(x<480?float3(.22,.83,1):float3(1,.53,.13))*spot(outside/29)*.185;
            float3 lamp=float3(1,.67,.23);
            float cabinet=spot((p-float2(871,174))/float2(84,60));
            c+=lamp*(.38*cabinet+.25*stripe(y,171,174)*ramp(x-871,70));
            float lightCone=saturate((y-175)/110);
            float lightWidth=60+floor(lightCone*33);
            float haze=stripe(y,175,276)*saturate((lightWidth-abs(x-871))*.25)*ramp(x-871,75);
            c+=lamp*haze*(1-lightCone)*.14;
            c+=sky*.20*spot(float2((ax-145)/34,(y-390)/52));
            c+=lamp*_State.z*(.22+.15*boost)*spot((p-float2(480,483))/float2(179,67));
            c+=float3(.22,.87,1)*.17*spot((p-float2(180,451))/float2(150,106));
            return lightOut(c);
        }

        // Frosted instrument glass with a slow refresh line behind the labels.
        half4 Display(Varyings i):SV_Target
        {
            float2 p=pixel(i);
            float2 uv=p/_Pane.xy;
            float v=frac(_Pane.z*.28+_State.x)*1.55-.28;
            float scan=ramp(uv.y-v,.21)*_Lamp.w;
            float rows=1-step(1,fmod(p.y,3));
            float edge=min(p.x,_Pane.x-p.x);
            float sheen=uv.x+uv.y*.35;
            float streak=stripe(sheen,.18,.30)*.052+stripe(sheen,.33,.35)*.062;
            float l=.052+rows*.059+(.075+rows*.040)*scan+.08*ramp(p.y,25);
            l+=.15*ramp(edge,5)+streak*(1-uv.y)+.17*ramp(p.y-v*_Pane.y,1.6)*_Lamp.w;
            l+=.21*spot(float2((uv.x-.48)/.68,(uv.y-1)/.6))*_State.y;
            return lightOut(_Lamp.rgb*l);
        }

        // Moving reflection along a filled gauge. Gaps in segmented tanks remain dark.
        half4 Gauge(Varyings i):SV_Target
        {
            float2 p=pixel(i);
            float spec=ramp(p.x-frac(_Pane.z*.36)*(_Pane.x+70)+35,24)*_Lamp.w;
            float edge=ramp(_Pane.x-p.x,14);
            float segment=1-_State.x*step(7,fmod(p.x,9));
            float l=.11+.29*spec+edge*(.34+.28*_State.y);
            l+=.22*stripe(p.y,1,3)+.18*stripe(p.y,3,5)*spec;
            return lightOut(lerp(_Lamp.rgb,1,.50)*segment*l);
        }

        // Etched leads connect the die to the seven contacts on each side.
        half4 Die(Varyings i):SV_Target
        {
            float2 p=pixel(i)-40;
            float2 q=abs(p);
            float u=max(q.x,q.y), v=min(q.x,q.y);
            float reach=step(u,_State.x*40);
            float tr=v+max(0,32-u)*step(4,v)*.5;
            float trace=step(abs(tr-round(tr/10)*10),.56)*step(tr,31)*step(21,u)*step(u,38)*step(4,v)+step(v,.6)*stripe(u,21,39);
            float via=step(abs(v-round(v/10)*10),1.5)*stripe(u,34,37);
            float signal=frac(_Pane.z*.64+.2)*36+13;
            float pulse=ramp(u-signal,6)*_Lamp.w;
            float frame=stripe(u,20,21)+stripe(u,17,18)*step(14,v);
            float grad=spot(p/28);
            float shine=ramp(p.x+floor(p.y*.6)-frac(_Pane.z*.24)*167+80,11)*_Lamp.w;
            float3 tint=lerp(float3(.48,.66,.78),_Lamp.rgb,reach);
            float l=grad*(.17+.14*reach)+frame*.29+max(trace*.74,via)*(.37+.53*pulse*reach);
            l+=shine*(.13+.15*frame)+.12*ramp(u-39,6);
            return lightOut(tint*l);
        }

        // A narrow glint follows the original alpha / brightness of the pixel art.
        half4 Enamel(Varyings i):SV_Target
        {
            float2 p=pixel(i);
            float2 uv=p/_Pane.xy;
            float2 atlas=_State.xy+_State.zw*float2(uv.x,1-uv.y);
            half4 art=tex2D(_MainTex,atlas);
            float bright=saturate(dot(art.rgb,float3(.46,1.22,.32)));
            float d=uv.x+uv.y*.56-frac(.25*_Pane.z+.17)*3.2+.28;
            float glint=(ramp(d,.20)+.58*stripe(d,.26,.30))*_Lamp.w;
            float top=1-uv.y;
            return lightOut(art.a*bright*(_Lamp.rgb*top*.26+float3(.84,.95,1)*glint*.77));
        }

        half4 KeyCap(Varyings i):SV_Target
        {
            float2 p=pixel(i);
            float2 uv=p/_Pane.xy;
            float pos=uv.x+.15*uv.y;
            float d=pos-frac(_Pane.z*.21+.09)*2.1+.36;
            float sheen=(stripe(d,.0,.12)+.7*stripe(d,.15,.18))*_Lamp.w;
            float l=(1-uv.y)*.24+stripe(uv.y,0,.42)*.12+sheen*.25+.16*_State.x;
            return lightOut(lerp(_Lamp.rgb,1,.40)*l);
        }

        // Light decays in discrete steps around the tiny square LED.
        half4 Bulb(Varyings i):SV_Target
        {
            float2 p=abs(pixel(i)-_Pane.xy*.5);
            float r=max(p.x,p.y)+.375*min(p.x,p.y);
            float light=floor(10*ramp(r,22))/10;
            return lightOut(_Lamp.rgb*(.58*light*light+.18*ramp(r,9)));
        }

        // A broadcast losing vertical lock. No full-screen white flash.
        half4 Dropout(Varyings i):SV_Target
        {
            float2 p=pixel(i);
            float y=p.y-_Pane.y*.5;
            float k=_State.x;
            float slit=abs(y)-_Pane.y*.48*(1-k)*(1-k);
            float rows=step(2,fmod(p.y,4));
            float noise=frac(sin(dot(floor(float2(p.x/54,p.y/3)),float2(17.7,87.4))+floor(_Pane.z*14))*129.23);
            float trail=ramp(slit,29)*(.11+.18*noise)+ramp(slit,3)*.38;
            return lightOut(_Lamp.rgb*(trail+.08*rows*noise)*ramp(p.x-_Pane.x*.5,_Pane.x*.64));
        }
        ENDCG
        Pass
        {
            Name "Bridge"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Bridge
            ENDCG
        }
        Pass
        {
            Name "Display"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Display
            ENDCG
        }
        Pass
        {
            Name "Gauge"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Gauge
            ENDCG
        }
        Pass
        {
            Name "Die"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Die
            ENDCG
        }
        Pass
        {
            Name "Enamel"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Enamel
            ENDCG
        }
        Pass
        {
            Name "KeyCap"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment KeyCap
            ENDCG
        }
        Pass
        {
            Name "Dropout"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Dropout
            ENDCG
        }
        Pass
        {
            Name "Bulb"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Bulb
            ENDCG
        }
    }
    Fallback Off
}
