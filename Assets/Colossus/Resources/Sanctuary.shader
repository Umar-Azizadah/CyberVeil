Shader "CyberVeil/Sanctuary"
{
Properties {
    _BaseMap("Weathering",2D)="white"{}
    _Soil("Sanctuary floor",Float)=0
    _CourtScale("Diorama scale",Float)=1
}
SubShader {
Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
Pass {
Tags { "LightMode"="UniversalForward" }
Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
#pragma multi_compile_fragment _ _SHADOWS_SOFT
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
CBUFFER_START(UnityPerMaterial)
float _Soil, _CourtScale;
CBUFFER_END
struct Attributes { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; };
struct Varyings { float4 p:SV_POSITION; float3 n:TEXCOORD0; float4 c:COLOR; float3 w:TEXCOORD1; };
Varyings vert(Attributes i){
    Varyings o;
    o.w=TransformObjectToWorld(i.p.xyz);
    o.p=TransformWorldToHClip(o.w);
    o.n=TransformObjectToWorldNormal(i.n);
    o.c=i.c;
    return o;
}
float pool(float2 v){ return exp2(-dot(v,v)); }
float stone(float2 p){return SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p).r;}
float3 earth(float2 p){
    // Worn paths split at the crossing, with undisturbed soil in the lee of the stalls.
    float coarse=stone(p*.072);
    float d=stone(float2(p.x+.53*p.y,p.y-.53*p.x)*.28);
    float grain=stone(p*1.57);
    float drift=(coarse-.36)*1.1+(d-.3)*.48;
    float track=abs(p.x-1.10*p.y-3.17+.58*sin(p.y*.95)+drift)*.73;
    float fork=abs(p.y+.24*p.x+1.44+drift);
    float wear=pool(float2(track*1.46,0))+pool(float2(fork*1.58,max(p.x-.8,0)));
    float3 base=lerp(float3(.054,.011,.072),float3(.154,.04,.121),saturate(.62*wear+.24*coarse));
    base*=.61+.58*coarse+.34*d+.21*grain;
    base*=1-.45*smoothstep(5.1,13,length(p*float2(.97,1.12)));
    return base;
}
half4 frag(Varyings i):SV_Target {
    float3 p=i.w/_CourtScale;
    float3 n=normalize(i.n);
    float3 eye=GetWorldSpaceNormalizeViewDir(i.w);
    if(dot(n,eye)<0) n=-n;
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
    float diff=saturate(dot(n,sun.direction));
    float shadow=sun.shadowAttenuation;
    float2 uv=abs(n.y)>.65?p.xz:(abs(n.z)>.65?p.xy:p.zy);
    float amber=pool((p.xz-float2(7.9,1.2))*float2(.55,.67));
    float forge=pool((p.xz-float2(.28,3.77))*float2(.6,.9));
    float frost=pool((p.xz-float2(-7,-.9))*float2(.56,.8));
    float3 c;
    if(_Soil>.5){
        c=earth(p.xz)*(.38+.68*shadow);
        c+=float3(.069,.025,.009)*amber+float3(.092,.035,.009)*forge+float3(.008,.033,.073)*frost;
    }else{
        float3 tint=i.c.rgb;
        float facing=pow(1-saturate(dot(n,eye)),3);
        float3 fill=float3(.38,.29,.51)+saturate(n.y)*float3(.21,.17,.29);
        float3 bounce=float3(.47,.25,.14)*(amber+forge)+float3(.04,.20,.37)*frost;
        float3 albedo=tint*(.82+.42*stone(uv*.34));
        c=albedo*(fill+diff*shadow*float3(.72,.61,.73)+bounce);
        c+=facing*float3(.04,.017,.07)+.095*pow(saturate(dot(n,normalize(sun.direction+eye))),32)*shadow;
        c*=.87+.13*saturate(p.y*1.9);
        float brazier=pool((p.xz-float2(.4,4.04))*float2(2.1,1.7));
        c+=float3(.27,.09,.012)*brazier*(.8+.09*sin(_Time.y*7))*saturate(1.3-p.y);
        c+=float3(.005,.028,.061)*frost*saturate(1.12-p.y);
        c=lerp(c,tint*2.35,saturate(i.c.a));
    }
    // Violet shafts behind the first row of ribs, fading to near-black overhead.
    float air=smoothstep(5,19,p.z);
    float shafts=.5+.5*sin(p.x*.77+p.z*.26);
    float current=stone(p.xy*.22+float2(.016,-.022)*_Time.y);
    float3 fog=float3(.014,.002,.043)+float3(.128,.003,.129)*shafts*shafts*pool(float2(0,(p.y-1.4)*.39))*(.43+current);
    c=lerp(c,fog,air*.96);
    float haze=pool(float2(0,(p.z-7)*.38))*smoothstep(0,.85,p.y);
    c+=float3(.017,.002,.054)*haze*(.68+.32*sin(p.x*3+.35*_Time.y));
    c*=1-.71*smoothstep(3.7,8.4,p.y);
    return half4(c,1);
}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
UsePass "Universal Render Pipeline/Lit/DepthOnly"
}
}
