Shader "Passage/Foam" {
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Blend SrcAlpha OneMinusSrcAlpha
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "PassageSea.cginc"
   struct FoamData{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 col:COLOR;float2 p:TEXCOORD1;};
   FoamData vert(float4 v:POSITION,float2 uv:TEXCOORD0,float4 color:COLOR){
      FoamData o;o.pos=UnityObjectToClipPos(v);o.uv=uv;o.col=color;o.p=v.xz;return o;
   }
   float4 frag(FoamData i):SV_Target{
      float n=psNoise(i.p*6.+_PSWeather.x*.8)*.63+psNoise(i.p*18.-_PSWeather.x)*.37;
      float x=abs(i.uv.x*2.-1.);
      float band=1.-smoothstep(.07,.28,abs(x-.75));
      float foam=saturate((n-.30)*2.65)*(.44+band*.71)*(1.-smoothstep(.8,1.,x));
      float splash=1.-smoothstep(.12,.5,length(i.uv-.5));
      return float4(lerp(_PSLight.rgb,_PSHorizon.rgb,.22),i.col.a*lerp(foam,splash,i.col.r));
   }
   ENDCG
  }
 }
}
