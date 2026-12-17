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
#pragma editor_sync_compilation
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
// XZ centre and reciprocal squared radius. Limited to nearby actors.
float4 _VeilContacts[12];
int _VeilCount;
half contactShade(float2 p){
 float shade=0;
 [loop] for(int j=0;j<min(12,_VeilCount);j++){
   float2 d=p-_VeilContacts[j].xy;
   float f=saturate(1-dot(d,d)*_VeilContacts[j].z);
   shade=max(shade,f*f);
 }
 return 1-.84*shade;
}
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
 float3 n=SafeNormalize(v.n),e=GetWorldSpaceNormalizeViewDir(v.w);
 float fres=pow(1-saturate(abs(dot(n,e))),3);
 Light key=GetMainLight(TransformWorldToShadowCoord(v.w));
 float diff=saturate(dot(n,key.direction)*.75+.25)*(.26+.74*key.shadowAttenuation);
 float spec=pow(saturate(dot(n,SafeNormalize(key.direction+e))),46)*key.shadowAttenuation;
 float dist=distance(GetCameraPositionWS(),v.w);
 float upper=smoothstep(48,66,v.w.z);
 float air=lerp(1.,.23,smoothstep(12,52+upper*90,dist));
 float2 q=v.w.xz+v.w.yy*float2(.45,.92);
 float3 map=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,v.uv).rgb;
 float3 c=0;
 float tm=_Time.y;
 float garden=smoothstep(14,33,-v.w.x),kiln=smoothstep(14,32,v.w.x);
 float3 red=lerp(float3(.155,.005,.022),float3(.08,.003,.125),garden);
 red=lerp(red,float3(.25,.014,.009),kiln);
 if(_Kind<2.5){
   float pat=dot(map,float3(.28,.54,.18));
   // Cold enamel on the light-facing facets, graphite and wine in the returns.
   float weather=field(q*1.56+pat*.61);
   float finish=(.58+.48*sqrt(saturate(pat)))*(.78+.28*weather);
   float3 pearl=lerp(float3(.07,.055,.093),float3(.42,.39,.55),smoothstep(.01,.4,diff));
   pearl=lerp(pearl,float3(1.31,1.29,1.55),smoothstep(.45,.82,diff));
   float cap=saturate(.48+n.y*.52);
   c=pearl*finish*lerp(.48,1.,cap)*(.56+.44*key.color);
   c+=float3(.128,.14,.28)*fres*(.25+.75*cap);
   c+=float3(.097,.009,.028)*saturate(-n.y)*(.2+fres);
   if(_Kind>.5)c=c*(_Kind>1.5?.145:.24)+float3(.008,.005,.015);
   c+=spec*lerp(float3(.31,.26,.44),float3(.87,.79,.74),pat);
   c*=.22+.78*air;
 }else if(_Kind==3||_Kind==9){
   float2 st=q*.18;
   float d=vein(st+float2(0,field(st*.68)*1.4));
   float fissure=abs(vein(st*1.36+d*.74)-.54);
   float t=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,q*.105).r;
   float2 grainUV=q*.82;
   float grain=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,grainUV).r;
   float ridge=field(q*.77+d*3);
   float broken=smoothstep(.29,.72,d+.24*(grain-.42)+.16*(ridge-.5));
   float route=min(abs(v.w.x),abs(abs(v.w.x)-32));
   route=min(route,min(abs(v.w.z),abs(v.w.z-42)));
   float worn=1-smoothstep(1.,4.4,route+(d-.48)*4.8);
   float wet=smoothstep(.32,.7,ridge*.42+d*.58+.18*grain);
   float3 basalt=lerp(float3(.008,.002,.012),red*.77,broken);
   float3 reflection=lerp(float3(.028,.011,.069),float3(.12,.035,.098),wet);
   if(_Kind==9){
     float3 clay=lerp(red*.79,float3(.174,.044,.092),.55*worn);
     float3 ground=lerp(basalt,clay,.36*worn+.22);
     float talus=smoothstep(.15,.6,abs(n.x)+abs(n.z));
     float ripple=field(q*float2(.72,3.24)+d*3.6+grain*.32);
     float sheen=smoothstep(.32,.91,ripple+wet*.18);
     c=ground*(.56+.78*t+grain*.82)*(.52+.82*diff)*v.color.rgb;
     c+=float3(.038,.012,.042)*sheen*(.27+.95*talus)*(.48+.72*diff);
     c*=lerp(1,.48,talus*(1-diff));
     c+=reflection*(spec*.87+.32*fres)*(.19+wet);
     // Hairline infection at broken edges, never a luminous web across a fight.
     float threads=(1-smoothstep(.003,.018,fissure))*smoothstep(.45,.68,d)*v.color.a;
     c+=float3(.25,.001,.026)*threads*(.6+.31*sin(q.x-tm*1.6));
     c+=float3(.036,.01,.052)*smoothstep(.55,.79,d+.22*grain)*worn;
   }else{
     c=basalt*(.19+.64*diff)*(.48+t+grain*.45);
     c+=reflection*spec*.31+float3(.015,.006,.037)*fres;
   }
 }else if(_Kind==4||_Kind==5){
   // Body colour stays dark. The strongest energy belongs to the cut edges.
   float glint=pow(saturate(n.y*.46+.46),3);
   float3 violet=lerp(float3(.39,.035,1.57),float3(1.32,.008,.095),kiln);
   float stria=field(q*2.8+v.w.y*1.54);
   float edge=pow(fres,.79);
   float gem=_Kind==4?1:.29;
   float3 inside=lerp(float3(.015,.002,.038),violet*.2,saturate(diff*.51+stria*.31+map.r*.7));
   c=inside+violet*(glint*.46+edge*.57+map.r*.14)*gem;
   c+=float3(.74,.39,1.25)*gem*(spec*2+smoothstep(.88,1,edge)*.67);
   c*=.44+.56*air;
 }else if(_Kind==6){
   c=(map*.47+float3(.02,.009,.045)+spec*.43+fres*.094)*air;
 }else if(_Kind==7){
   c=red*(map.r+.28)*(.28+.74*diff)+float3(.115,.021,.022)*fres;
 }else{
   float2 p=(v.uv-.5)*2;
   float a=atan2(p.y,p.x),r=length(p);
   float2 spiral=float2(cos(a+r*5-tm),sin(a+r*5-tm))*r;
   float cloud=vein(spiral*3.3+tm*.37);
   float rim=abs(r-.85+.04*sin(a*6+tm*3)+.08*(cloud-.5));
   float heat=pow(1-saturate(r),1.2)+.64*cloud;
   // The doorway remains the brightest stable surface through the nave haze.
   float3 core=float3(2.95,1.28,.092)*heat*heat*2.23;
   c=lerp(float3(.52,.028,.002),core,1-smoothstep(.76,1,r));
   c+=(.044/(rim+.014))*float3(1.85,.69,.016);
   c+=float3(1.05,.22,.009)*pow(saturate(.5+.5*sin(a*3+r*26-tm*4+cloud*8)),6);
 }
 if(_Kind<8 || _Kind==9){
   float reflectivity=_Kind<2.5?.145:(_Kind==9?.092:.041);
   c+=ChamberLight(v.w,v.p,n,e)*(reflectivity+.07*fres)*air;
   if(_Kind==9||_Kind==2)c*=contactShade(v.w.xz);
 }
 return half4(MixFog(c,_Kind==8?lerp(v.f,1,.36):v.f),1);
}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
UsePass "Universal Render Pipeline/Lit/DepthOnly"
}}
