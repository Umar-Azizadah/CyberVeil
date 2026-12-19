Shader "CyberVeil/Veymar" {
Properties{_BaseMap("Weathering",2D)="white"{}}
SubShader{
Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
Pass{
Tags{"LightMode"="UniversalForward"}
Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fog
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
#pragma multi_compile_fragment _ _SHADOWS_SOFT
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
struct a {float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;};
struct v {float4 p:SV_POSITION;float3 n:TEXCOORD0;float4 c:COLOR;float3 w:TEXCOORD1;float f:TEXCOORD2;};
v vert(a i){v o;o.w=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(i.n);o.c=i.c;o.f=ComputeFogFactor(o.p.z);return o;}
half4 frag(v i):SV_Target{
 float3 n=normalize(i.n),eye=GetWorldSpaceNormalizeViewDir(i.w);
 float2 uv=(abs(n.y)>.65?i.w.xz:(abs(n.z)>.65?i.w.xy:i.w.zy));
 float t=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv*.185).r;
 Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
 float3 base=i.c.rgb;
 float3 c=base*(.47+t*.61)*(.22+max(0,n.y)*.24+saturate(dot(n,l.direction))*l.color*l.shadowAttenuation*.71);
 c+=pow(1-saturate(dot(n,eye)),5)*float3(.026,.017,.048);
 c+=pow(saturate(dot(n,normalize(l.direction+eye))),28)*l.color*.18*l.shadowAttenuation;
 c=lerp(c,base*(2.7+.38*sin(_Time.y*2.4+i.w.z*.4)),i.c.a);
 return half4(MixFog(c,i.f),1);
}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
UsePass "Universal Render Pipeline/Lit/DepthOnly"
}
}
