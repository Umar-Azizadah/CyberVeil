Shader "CyberVeil/Relics"{
Properties{_BaseMap("Original map",2D)="white"{} _Kind("Surface",Float)=0}
SubShader{
Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
Pass{
Tags{"LightMode"="UniversalForward"}
Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.5
#pragma multi_compile_fog
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#pragma multi_compile_fragment _ _SHADOWS_SOFT
#pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
#pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "HeartLights.hlsl"
TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
CBUFFER_START(UnityPerMaterial)
float _Kind;
CBUFFER_END
struct A {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float4 color:COLOR;};
struct V {float4 p:SV_POSITION;float3 n:TEXCOORD0;float2 uv:TEXCOORD1;float3 w:TEXCOORD2;float f:TEXCOORD3;float4 color:COLOR;};
V vert(A v){
 V o;o.w=TransformObjectToWorld(v.p.xyz);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(v.n);
 o.uv=v.uv;o.f=ComputeFogFactor(o.p.z);o.color=v.color;return o;
}
float hash21(float2 p){float3 a=frac(p.xyx*.1031);a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
float field(float2 p){
 float2 a=floor(p),b=frac(p); b=b*b*(3.-2.*b);
 return lerp(lerp(hash21(a),hash21(a+float2(1,0)),b.x),lerp(hash21(a+float2(0,1)),hash21(a+1),b.x),b.y);
}
float vein(float2 p){
 return field(p)*.57+field(p*2.43)*.25+field(p*5.2)*.12+field(p*12)*.06;
}
half4 frag(V v):SV_Target{
 float3 n=normalize(v.n),e=GetWorldSpaceNormalizeViewDir(v.w);
 float fres=pow(1-saturate(abs(dot(n,e))),3);
 Light key=GetMainLight(TransformWorldToShadowCoord(v.w));
 float diff=saturate(dot(n,key.direction)*.75+.25)*(.26+.74*key.shadowAttenuation);
 float spec=pow(abs(dot(n,normalize(key.direction+e))),32);
 float2 q=v.w.xz+v.w.yy*float2(.45,.92);
 float3 map=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,v.uv).rgb;
 float3 c=0;
 float tm=_Time.y;
 float garden=smoothstep(14,33,-v.w.x),kiln=smoothstep(14,32,v.w.x);
 float3 red=lerp(float3(.155,.005,.022),float3(.08,.003,.125),garden);
 red=lerp(red,float3(.25,.014,.009),kiln);
 if(_Kind<2.5){
   float pat=dot(map,float3(.28,.54,.18));
   float albedo=.35+.65*pow(saturate(pat),.56);
   float3 pearl=lerp(float3(.052,.027,.08),float3(1.2,1.12,1.27),smoothstep(.15,.59,diff));
   c=pearl*albedo+float3(.19,.13,.32)*fres+.6*spec;
   if(_Kind>0.5)c=(_Kind>1.5?.068:.14)*c+float3(.02,.006,.035)+spec*.24;
   c+=float3(.11,.004,.047)*saturate(-n.y)*(.4+fres);
 }else if(_Kind==3||_Kind==9){
   float2 st=q*.18;
   float d=vein(st+float2(0,field(st*.68)*1.4));
   float fissure=abs(vein(st*1.36+d*.74)-.54);
   float t=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,q*.105).r;
   float factor=.18+.4*t+.7*smoothstep(.25,.73,d);
   float3 low=float3(.006,.001,.009);
   c=lerp(low,red,factor*(.17+.7*diff)*(.48+.52*field(st*.42)));
   c+=float3(.031,.002,.068)*fres;
   c+=float3(.105,.035,.135)*spec*(.18+t);
   if(_Kind==9){
     float grain=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,q*.74).r;
     float wet=smoothstep(.31,.65,d+.18*(grain-.5));
     c*=v.color.rgb*(.8+.74*grain);
     c+=red*wet*wet*(.18+.31*grain);
     c+=float3(.12,.04,.18)*wet*fres;
     float threads=(1-smoothstep(.002,.024,fissure))*smoothstep(.51,.74,d)*v.color.a;
     c+=float3(.74,.002,.26)*threads*(.7+.3*sin(q.x+tm*2));
   }else c*=.65;
   c+=pow(saturate(.5+.5*sin(v.w.z*.35+v.w.x*.18)),6)*float3(.033,.001,.032)*diff;
 }else if(_Kind==4||_Kind==5){
   float glint=pow(saturate(n.y*.55+.45),2);
   float3 violet=lerp(float3(.7,.008,1.78),float3(1.82,.014,.35),kiln);
   c=lerp(float3(.028,.002,.077),violet,(_Kind==4?.24:.055)+glint*.42+fres*.39+map.r*.32);
   c+=spec*float3(2.6,.4,3);
 }else if(_Kind==6){
   c=map*.93+float3(.04,.014,.06)+spec+fres*.2;
 }else if(_Kind==7){
   c=red*(map.r+.32)*(.29+diff)+float3(.32,.04,.027)*fres;
 }else{
   float2 p=(v.uv-.5)*2;
   float a=atan2(p.y,p.x),r=length(p);
   float2 spiral=float2(cos(a+r*5-tm),sin(a+r*5-tm))*r;
   float cloud=vein(spiral*3.3+tm*.37);
   float rim=abs(r-.85+.04*sin(a*6+tm*3)+.08*(cloud-.5));
   float heat=pow(1-saturate(r),1.2)+.64*cloud;
   float3 core=float3(3.1,1.12,.085)*heat*heat*2.25;
   c=lerp(float3(.52,.028,.002),core,1-smoothstep(.76,1,r));
   c+=(.044/(rim+.014))*float3(1.85,.69,.016);
   c+=float3(1.05,.22,.009)*pow(saturate(.5+.5*sin(a*3+r*26-tm*4+cloud*8)),6);
 }
 if(_Kind<8 || _Kind==9){
   float reflectivity=_Kind<2.5?.23:(_Kind==9?.14:.06);
   c+=ChamberLight(v.w,v.p,n,e)*(reflectivity+.14*fres);
 }
 return half4(MixFog(c,v.f),1);
}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
UsePass "Universal Render Pipeline/Lit/DepthOnly"
}}
