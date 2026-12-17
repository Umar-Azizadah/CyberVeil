Shader "CyberVeil/Firmament"{
Properties{_Dawn("Dawn",Range(0,1))=0}
SubShader{Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
Cull Off ZWrite Off
Pass{
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float _Dawn;
struct v{float4 p:SV_POSITION;float3 d:TEXCOORD0;};
v vert(float4 p:POSITION){v o;o.p=TransformObjectToHClip(p.xyz);o.d=p.xyz;return o;}
float hash(float2 p){return frac(sin(dot(p,float2(13.47,87.57)))*43758.545);}
float noise(float2 p){float2 f=frac(p);p=floor(p);f=f*f*(3.-2.*f);return lerp(lerp(hash(p),hash(p+float2(1,0)),f.x),lerp(hash(p+float2(0,1)),hash(p+1),f.x),f.y);}
float4 frag(v i):SV_Target{
 float3 d=normalize(i.d);float a=saturate(d.y*1.85);
 float3 top=lerp(float3(.014,.002,.041),float3(.048,.007,.15),_Dawn);
 float3 low=lerp(float3(.108,.004,.075),float3(.76,.108,.163),_Dawn);
 float3 sky=lerp(low,top,smoothstep(-.1,.97,a));
 float moon=distance(d,normalize(float3(-.39,.206,1)));
 sky+=float3(1,.41,.07)*(.054/(moon+.05)+(1-smoothstep(.119,.122,moon))*3.4+.34*(1-smoothstep(.0007,.002,abs(moon-.156))))*lerp(.032,1.,_Dawn);
 float2 p=d.xz/(abs(d.y)+.04)*2+_Time.y*.018;
 float w=noise(p)*.5+noise(p*2.3)*.26+noise(p*5)*.15+noise(p*13)*.09;
 float cl=smoothstep(.37,.71,w)*lerp(.15,1.,_Dawn);
 sky=lerp(sky,lerp(top,low,.72-w*.56)+float3(.18,.102,.135)*(1-cl),cl*.79);
 float drift=noise(float2(d.x*8+_Time.y*.019,d.z*4+d.y*36));
 sky+=float3(.108,.023,.058)*_Dawn*smoothstep(.72,.98,drift)*(1-a);
 sky+=step(.9985,hash(floor(d.xz/(abs(d.y)+.2)*212)))*a;
 return float4(sky,1);
}
ENDHLSL
}}}
