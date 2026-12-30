Shader "CyberVeil/VeinMist"
{
    Properties { [HideInInspector] _Eddies("Eddies",3D) = "" {} }
    SubShader
    {
        // Before the slash particles, projectiles and warning glows. Opaque
        // silhouettes clip the ray using URP's after-opaques depth texture.
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Front
            ZTest Always
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE3D(_Eddies);
            SAMPLER(sampler_Eddies);
            CBUFFER_START(UnityPerMaterial)
                float4 _Breath;
                float4 _ClearSight;
            CBUFFER_END
            struct Input {
                float3 p : POSITION;
                float3 centre : TEXCOORD0;
                float3 invScale : TEXCOORD1;
                float4 dye : COLOR;
            };
            struct Varyings {
                float4 positionCS : SV_POSITION;
                float3 pointWS : TEXCOORD0;
                float3 centre : TEXCOORD1;
                float3 invScale : TEXCOORD2;
                half4 dye : COLOR;
            };
            Varyings Vertex(Input i)
            {
                Varyings o;
                o.pointWS=TransformObjectToWorld(i.p);
                o.centre=i.centre;
                o.invScale=i.invScale;
                o.dye=i.dye;
                o.positionCS=TransformWorldToHClip(o.pointWS);
                float distanceToEye=length(GetCameraPositionWS()-o.centre);
                o.dye.a*=1-smoothstep(25,48,distanceToEye);
                if(distanceToEye>=48)o.positionCS=float4(0,0,0,1);
                return o;
            }
            half4 Fragment(Varyings i) : SV_Target
            {
                // Intersect in ellipsoid space. A world-distance parameter lets
                // us truncate the march at the actual geometry, even inside fog.
                float3 cameraWS=GetCameraPositionWS();
                float3 ray=normalize(i.pointWS-cameraWS);
                float3 origin=(cameraWS-i.centre)*i.invScale;
                float3 dir=ray*i.invScale;
                float a=dot(dir,dir);
                float b=dot(origin,dir);
                float c=dot(origin,origin)-1;
                float disc=b*b-a*c;
                clip(disc);
                float radius=sqrt(max(0,disc));
                float front=max(_ClearSight.x,(-b-radius)/a);
                float back=(-b+radius)/a;
                float2 uv=GetNormalizedScreenSpaceUV(i.positionCS.xy);
                float opaque=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
                float forwardDepth=max(.001,-mul((float3x3)UNITY_MATRIX_V,ray).z);
                back=min(back,opaque/forwardDepth);
                clip(back-front);

                // Integrate advecting billows. A small, static per-pixel offset
                // breaks up the step bands without adding temporal sparkle.
                const int taps=9;
                float ds=(back-front)/taps;
                float jitter=frac(52.982*frac(dot(i.positionCS.xy,float2(.06711,.00584))));
                float t=front+ds*(.25+.5*jitter);
                float3 wind=float3(-.38,-.14,.17)*_Breath.x;
                float mass=0;
                [unroll] for(int k=0;k<taps;k++){
                    float3 q=origin+dir*t;
                    float3 p=cameraWS+ray*t;
                    float cloud=SAMPLE_TEXTURE3D_LOD(_Eddies,sampler_Eddies,(p+wind)*float3(.021,.048,.021),0).r;
                    float curl=SAMPLE_TEXTURE3D_LOD(_Eddies,sampler_Eddies,(p.zxy-wind*.44)*float3(.056,.056,.112),0).r;
                    float fibres=smoothstep(.29,.73,cloud*.73+curl*.27);
                    float shell=saturate(1-dot(q,q));
                    float clear=saturate((t-_ClearSight.x)*.24);
                    mass+=shell*shell*(.11+.89*fibres)*clear;
                    t+=ds;
                }
                float steam=smoothstep(15,30,i.centre.x)*(1-smoothstep(42,64,i.centre.x));
                half3 scatter=lerp(i.dye.rgb,half3(.15,.17,.39),steam*_Breath.w*.72);
                scatter*=half3(1+.17*_Breath.z,1-.16*_Breath.z,1);
                float opacity=1-exp(-mass*ds*i.dye.a*(1+.09*_Breath.y));
                return half4(scatter,min(.36,opacity)*_ClearSight.y);
            }
            ENDHLSL
        }
    }
}
