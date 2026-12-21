Shader "Passage/Atmosphere" {
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "PassageSea.cginc"
   struct Interpolated{float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
   Interpolated vert(float4 vertex:POSITION){
      Interpolated o;o.pos=UnityObjectToClipPos(vertex);o.dir=vertex.xyz;return o;
   }
   float clouds(float2 p){
      return .54*psNoise(p)+.26*psNoise(p*2.12)+.135*psNoise(p*4.5)+.065*psNoise(p*9.7);
   }
   float4 frag(Interpolated i):SV_Target{
      float3 d=normalize(i.dir);
      float3 col=firmament(d);
      float2 skyUV=d.xz/(max(d.y,0.)+.095);
      float2 p=skyUV*3.7+float2(.12,-.045)*_PSWeather.x;
      float storm=_PSWeather.y;
      float dens=clouds(p);
      float edge=clouds(p+_PSSun.xz*.24);
      float density=smoothstep(.49-.24*storm,.76-.13*storm,dens);
      float shade=saturate(.72+(dens-edge)*3.2-dens*.64);
      float3 color=lerp(_PSTop.rgb*.57+_PSHorizon.rgb*.23,_PSLight.rgb,shade);
      color+=.22*_PSLight.rgb*pow(saturate(dot(d,_PSSun.xyz)),7)*(1.-density);
      float2 cell=skyUV*135.;
      float star=step(.992,psNoise(floor(cell)+.5))*(1.-smoothstep(.03,.25,length(frac(cell)-.5)));
      col+=star*(1.-_PSWeather.z)*.8;
      col=lerp(col,color,density*.96);
      col=lerp(_PSHorizon.rgb,col,smoothstep(-.012,.115,d.y));
      return float4(col,1);
   }
   ENDCG
  }
 }
}
