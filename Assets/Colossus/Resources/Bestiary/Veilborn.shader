Shader "CyberVeil/Veilborn"
{
    Properties
    {
        _BaseMap("Paint",2D)="white"{}
        _Signal("Rune ink",2D)="black"{}
        _Dye("Plate tint",Color)=(1,1,1,1)
        _Fire("Heart light",Color)=(1,.5,.2,1)
        _Fungus("Fungus",Float)=0
        _Flash("Impact",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../HeartLights.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Signal); SAMPLER(sampler_Signal);
            CBUFFER_START(UnityPerMaterial)
                float4 _Dye, _Fire;
                float _Fungus, _Flash;
            CBUFFER_END
            struct Input { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; };
            struct Pixel
            {
                float4 positionCS:SV_POSITION;
                float3 w:TEXCOORD0;
                float3 n:TEXCOORD1;
                float2 uv:TEXCOORD2;
                float fog:TEXCOORD3;
            };
            Pixel vert(Input v)
            {
                Pixel o;
                o.w=TransformObjectToWorld(v.p.xyz);
                o.positionCS=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(v.n);
                o.uv=v.uv;
                o.fog=ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(Pixel p):SV_Target
            {
                half3 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.uv).rgb;
                half mark=SAMPLE_TEXTURE2D(_Signal,sampler_Signal,p.uv).r;
                half3 n=normalize(p.n);
                half3 viewDir=GetWorldSpaceNormalizeViewDir(p.w);
                Light sun=GetMainLight(TransformWorldToShadowCoord(p.w));
                // Two broad light bands with a thin, warm grazing highlight.
                half l=dot(n,sun.direction);
                half band=.37+.31*smoothstep(-.3,-.23,l)+.46*smoothstep(.39,.45,l);
                half rim=pow(1-saturate(dot(n,viewDir)),3);
                half3 tint=lerp(half3(.86,.78,1),clamp(sun.color,.72,1.4),.44);
                half3 metal=lerp(tex.rrr,tex,.38)*_Dye.rgb;
                half3 cap=half3(.34+tex.r*.45,.002+tex.g*.033,.014+tex.b*.048);
                cap+=smoothstep(.91,1,tex.g)*half3(.32,.09,.05);
                half3 surface=lerp(metal,cap,_Fungus);
                half3 rgb=surface*band*tint*lerp(.68,1,sun.shadowAttenuation);
                rgb+=ChamberLight(p.w,p.positionCS,n,viewDir)*(.14*surface+rim*.22);
                rgb+=rim*(half3(.16,.065,.13)+.058*_Fire.rgb);
                rgb+=_Fire.rgb*min(1,mark*3.8);
                rgb+=half3(1,.71,.53)*.34*smoothstep(.92,.975,dot(n,normalize(sun.direction+viewDir)));
                rgb+=_Flash*(.17+rim*.63+mark*.3)*half3(2.28,.68,1.3);
                return half4(MixFog(rgb,p.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
