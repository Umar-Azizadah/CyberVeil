Shader "CyberVeil/CyberKnight"
{
    Properties
    {
        _Impulse("Surge, hit, blink, strike", Vector) = (0,0,0,0)
        _Blade("Silver blade", Float) = 0
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _BaseMap("Base", 2D) = "white" {}
        [HideInInspector] _BaseColor("Base colour", Color) = (1,1,1,1)
        [HideInInspector] _Cutoff("Cutoff", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../HeartLights.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Impulse;
                float _Blade;
            CBUFFER_END
            struct Input
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                half4 paint : COLOR;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 paint : TEXCOORD2;
                float2 depthHeight : TEXCOORD3;
            };
            Varyings Vertex(Input v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.position = TransformWorldToHClip(o.world);
                o.depthHeight = float2(ComputeFogFactor(o.position.z), v.position.y);
                o.paint = SRGBToLinear(v.paint.rgb);
                return o;
            }
            half4 Fragment(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half rim = pow(1-saturate(dot(view,n)), 3);
                half light = saturate(dot(n,sun.direction)*.76+.24);
                half band = lerp(light,smoothstep(.40,.55,light),.54);
                half shine = pow(saturate(dot(n, SafeNormalize(view+sun.direction))), 28);
                half3 paint = i.paint;
                half violet = saturate((paint.b-paint.g)*6);
                half energy = _Impulse.x;
                half wave = .5+.5*sin(i.depthHeight.y*13-_Time.y*8);
                half3 field = lerp(half3(.28,.02,.76), half3(1,.09,.85),wave);
                half3 top = half3(.27,.29,.35) * saturate(n.y*.65+.55);
                half3 shade = half3(.30,.29,.36) + top + .66 * sun.color * band * sun.shadowAttenuation;
                half3 colour = paint * shade * (1+.45*_Blade);
                colour += ChamberLight(i.world,i.position,n,view) * (.2*paint + rim*.32);
                colour += rim * half3(.13,.10,.22) + shine*sun.color*(.16+.36*_Blade);
                colour += violet * (paint * 1.4 + half3(.14,0,.20));
                // The porcelain shell darkens while the inlay, edges and steel conduct the Veil.
                half3 charged = colour * half3(.18,.10,.38) + field * (.065+rim*2.4+violet*2.0);
                charged += _Blade * (paint + field*.48);
                colour = lerp(colour,charged,energy);
                colour += _Impulse.w * (violet*.55 + _Blade*.9) * half3(.51,.14,.95);
                colour += _Impulse.y * half3(2.6,1.15,.58) + _Impulse.z * half3(.95,.21,2.2);
                return half4(MixFog(colour,i.depthHeight.x),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
