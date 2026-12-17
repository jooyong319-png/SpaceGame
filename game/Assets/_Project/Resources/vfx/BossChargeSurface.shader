Shader "SalvageRun/BossChargeSurface" {
 Properties {
  [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
  _GateRect ("Source UV rect", Vector) = (0,0,1,1)
  _Charge ("Charge / time / ignition", Vector) = (0,0,0,0)
  _Hit ("Body hit response", Float) = 0
  _Agitation ("Surface crackle strength", Float) = 1
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex; float4 _GateRect, _Charge; float _Hit, _Agitation;
   struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
   struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
   v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o; }
   half4 frag(v2f i):SV_Target {
    half4 tex=tex2D(_MainTex,i.uv);
    // All illumination follows the source sprite's texels and its existing orange vents.
    float2 cell=floor(((i.uv-_GateRect.xy)/_GateRect.zw)*128+.001)/128-.5;
    float r=length(cell), a=atan2(cell.y,cell.x)/6.2831853+.5;
    float ignition=saturate(_Charge.z*9-floor(a*8));
    float inner=floor(saturate((.54-r)/.30)*4)/4;
    float pulse=.82+.18*_Charge.w;
    float warmth=(.1+_Charge.x*.9)*ignition*pulse;
    float lum=dot(tex.rgb,float3(.2126,.7152,.0722));
    float vent=saturate((tex.r-tex.g*1.2)*7)*saturate((tex.g-tex.b)*8);
    float4 outColor=tex*i.color;
    // Stored energy is visible across the hull, not only at the tiny centre.
    // Preserve pixel-level luminance and dark joints while neutral plates heat from amber to red.
    float heat=smoothstep(.12,.97,_Charge.x)*_Charge.z;
    float material=smoothstep(.025,.18,lum);
    float3 heated=float3(lum*1.18+.055,lum*.09+.012,lum*.045+.006);
    float tint=heat*(.83+.10*_Charge.w)*material;
    outColor.rgb=lerp(outColor.rgb,heated,tint);
    outColor.rgb*=1-float3(0,.08,.28)*warmth*inner;
    outColor.rgb+=float3(.38,.15,.025)*warmth*inner*lum;
    outColor.rgb+=float3(.44,.29,.11)*vent*warmth;
    // Small, correlated patches crawl across the original texels and seams, not over empty space.
    // Held changes stay on the existing sprite grid; no large flickering halo or central light.
    float2 pixel=floor(((i.uv-_GateRect.xy)/_GateRect.zw)*128+.001);
    float2 patch=floor(pixel/4);
    float seed=frac(sin(dot(patch,float2(127.1,311.7)))*43758.5453);
    float ticks=floor(_Charge.y*12)/12;
    float phase=frac(ticks*1.7+ticks*ticks*.09+seed);
    float crackle=smoothstep(.63,.79,phase)*(1-smoothstep(.79,.94,phase));
    float eligible=step(.66,seed)*step(.45,frac(pixel.x*.5+pixel.y*.25));
    float surface=crackle*eligible*heat*_Agitation*material;
    outColor.rgb+=float3(.48,.36,.16)*surface;
    outColor.rgb+=float3(.16,.075,.02)*crackle*vent*heat*_Agitation;
    outColor.rgb+=float3(.26,.21,.16)*saturate(_Hit)*material;
    return half4(saturate(outColor.rgb),outColor.a);
   }
   ENDHLSL
  }
 }
}
