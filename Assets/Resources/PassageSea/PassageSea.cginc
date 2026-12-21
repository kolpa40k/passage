#ifndef PASSAGE_SEA
#define PASSAGE_SEA
#include "UnityCG.cginc"
float4 _PSSun, _PSHorizon, _PSTop, _PSLight, _PSWeather;
sampler2D _PSNoise;
float psNoise(float2 p){return tex2D(_PSNoise,p/256.0).r;}
float3 firmament(float3 d){
    float elevation=saturate(d.y);
    float3 sky=lerp(_PSHorizon.rgb,_PSTop.rgb,sqrt(elevation));
    float sun=saturate(dot(d,_PSSun.xyz));
    float moon=saturate(-dot(d,_PSSun.xyz));
    float clear=1.-_PSWeather.y*.88;
    sky+=clear*(_PSLight.rgb*(.37*pow(sun,13)+.65*pow(sun,280)+1.55*smoothstep(.99977,.99989,sun)));
    sky+=clear*float3(.55,.69,.89)*(.20*pow(moon,67)+smoothstep(.99976,.99987,moon));
    return sky;
}
#endif
