Shader "SalvageRun/BossDebrisSurface" {
 Properties { [PerRendererData] _MainTex("Sprite",2D)="white" {} }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _MainTex_TexelSize;
   struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   half4 frag(v2f i):SV_Target {
    half4 t=tex2D(_MainTex,i.uv);float2 p=_MainTex_TexelSize.xy;
    float a=min(min(tex2D(_MainTex,i.uv+float2(p.x,0)).a,tex2D(_MainTex,i.uv-float2(p.x,0)).a),min(tex2D(_MainTex,i.uv+float2(0,p.y)).a,tex2D(_MainTex,i.uv-float2(0,p.y)).a));
    // One source texel inside the existing silhouette: no enlarged halo, circle or overlay icon.
    float edge=saturate((t.a-a)*3);
    float3 colour=t.rgb*i.color.rgb;
    colour=lerp(colour,float3(.72,.49,1),edge*.94);
    return half4(colour,t.a*i.color.a);
   }
   ENDHLSL
  }
 }
}
