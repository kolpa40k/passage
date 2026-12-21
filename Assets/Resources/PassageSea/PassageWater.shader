Shader "Passage/Water" {
 SubShader {
  Tags { "Queue"="Geometry+10" "RenderType"="Opaque" }
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "PassageSea.cginc"
   struct Data {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float crest:TEXCOORD2;};
   Data vert(float4 vertex:POSITION){
     Data o;
     float t=_PSWeather.x;
     float3 w=mul(unity_ObjectToWorld,vertex).xyz;
     float4 a=w.x*float4(.42,-.62,.97,1.55)+w.z*float4(-.38,.28,.83,-1.16)+t*float4(1.62,2.06,-2.7,3.3);
     float4 amp=float4(.129,.06,.032,.017)*(1.+_PSWeather.y*1.25);
     float4 slope=cos(a)*amp;
     float h=dot(sin(a),amp);
     float fade=1.-smoothstep(38.,142.,length(_WorldSpaceCameraPos.xz-w.xz));
     w.y=.055+h*fade;
     o.n=float3(-dot(slope,float4(.42,-.62,.97,1.55))*fade,1.,-dot(slope,float4(-.38,.28,.83,-1.16))*fade);
     o.world=w;o.crest=h*fade;
     o.pos=UnityWorldToClipPos(w);
     return o;
   }
   float4 frag(Data i):SV_Target{
     float t=_PSWeather.x;
     float2 p=i.world.xz;
     float3 ray=i.world-_WorldSpaceCameraPos;
     float dist=length(ray);
     ray/=max(.01,dist);
     float2 drift=float2(.81,-.4)*t;
     float2 ripple=tex2D(_PSNoise,(p*float2(6.,12.)+drift*3.1)/256.).rg-.5;
     ripple+=.6*(tex2D(_PSNoise,(p*float2(22.,35.)-drift*5.4)/256.).gb-.5);
     ripple*=.14*(1.-smoothstep(10.,90.,dist));
     float3 normal=normalize(i.n+float3(ripple.x,0,ripple.y));
     float3 reflection=reflect(ray,normal);
     float fres=.043+.8*pow(1.-saturate(dot(normal,-ray)),4.);
     float coast=min(length(p-float2(-42,0)),length(p-float2(642,900)));
     float shoal=1.-smoothstep(29.,57.,coast+psNoise(p*.44)*6.);
     float3 oceanColor=lerp(float3(.025,.24,.33),float3(.07,.63,.61),shoal);
     oceanColor*=lerp(float3(.09,.19,.26),float3(1.,1.,1.),_PSWeather.z)*(1.-.4*_PSWeather.y);
     float3 color=lerp(oceanColor,firmament(reflection),fres);
     float3 lightdir=_PSSun.y>0.?_PSSun.xyz:-_PSSun.xyz;
     float sparkle=pow(saturate(dot(reflection,lightdir)),380.);
     color+=sparkle*_PSLight.rgb*(1.3-_PSWeather.y)*(.32+.68*_PSWeather.z);
     float broken=psNoise(p*1.7+drift);
     float white=smoothstep(.17,.29,i.crest)*smoothstep(.36,.78,broken);
     white+=saturate(1.-abs(coast-27.5-sin(t*1.4+broken)*.8)*.6)*broken;
     color=lerp(color,_PSLight.rgb,saturate(white)*.76);
     return float4(lerp(color,_PSHorizon.rgb,smoothstep(_PSWeather.w*.13,_PSWeather.w,dist)),1);
   }
   ENDCG
  }
 }
}
