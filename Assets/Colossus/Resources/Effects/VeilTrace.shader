Shader "CyberVeil/Veil trace" {
SubShader {
 Tags { "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
 Pass {
  // Only the parts of the original skinned mesh hidden behind opaque geometry.
  ZWrite Off ZTest Greater Cull Back Blend SrcAlpha OneMinusSrcAlpha
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  struct Output { float4 p:SV_POSITION; half rim:TEXCOORD0; };
  Output vert(float4 pos:POSITION,float3 normal:NORMAL) {
    Output o;
    float3 world=TransformObjectToWorld(pos.xyz);
    o.p=TransformWorldToHClip(world);
    half3 n=TransformObjectToWorldNormal(normal);
    o.rim=1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(world)));
    return o;
  }
  half4 frag(Output i):SV_Target {
    half band=frac(i.p.y/4)>.64?.15:0;
    half edge=smoothstep(.32,.82,i.rim);
    return half4(lerp(half3(.075,.042,.69),half3(.34,.87,1.64),edge),.46+band+.34*edge);
  }
  ENDHLSL
 }
}
}
