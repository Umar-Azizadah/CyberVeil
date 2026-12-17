Shader "CyberVeil/Corona"{
Properties {
 [HDR] _LightTint("Radiance",Color)=(1,1,1,1)
 [HideInInspector] _DepthTest("Depth test", Float)=4
}
SubShader{
Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent"}
Pass{
Blend One One
ZWrite Off Cull Off
ZTest [_DepthTest]
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
CBUFFER_START(UnityPerMaterial)
float4 _LightTint;
CBUFFER_END
struct a{float4 p:POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
struct v{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;float3 w:TEXCOORD1;};
v vert(a i){
 v o;o.w=TransformObjectToWorld(i.p.xyz);
 o.p=TransformWorldToHClip(o.w);o.uv=i.uv;o.c=i.c;return o;
}
half4 frag(v i):SV_Target{
 float s=distance(i.w,GetCameraPositionWS());
 float fade=smoothstep(.5,4,s)*(1-smoothstep(44,91,s));
 float2 p=i.uv*2-1;
 float g=max(0,1-dot(p,p));
 float value=pow(g,3);
 if(i.c.a<.5){
  float f=sin(i.uv.x*13+_Time.y*.24+i.w.x*.11)*.5+.5;
  value=pow(saturate(1-abs(p.x)),1.8)*(.38+f*f)*smoothstep(0,.29,i.uv.y)*(1-smoothstep(.7,1,i.uv.y));
 }else value=value*value+.18*g*g;
 return half4(i.c.rgb*_LightTint.rgb*value*fade*(i.c.a<.5?.42:.58),0);
}
ENDHLSL
}
}}
