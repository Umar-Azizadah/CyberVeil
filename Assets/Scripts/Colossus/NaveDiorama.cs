using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static CyberVeil.Colossus.Masonry;
using Object = UnityEngine.Object;

namespace CyberVeil.Colossus
{
    // The courtyard is built entirely under this scene's root. No gameplay
    // actors, cameras, input handlers or persistent managers live here.
    internal sealed partial class NaveDiorama : IDisposable
    {
        // Author in metres, then fit the court inside the existing PC shadow cascade.
        const float CourtScale=.58f;
        readonly Transform musterSite,armorySite;
        readonly Camera eye;
        readonly Transform root;
        readonly List<Object> generated = new();
        readonly Dictionary<string, Material> alloys = new();
        const int Capacity = 4, SiteCount = 3 + Capacity;
        readonly BoxCollider[] targets = new BoxCollider[SiteCount];
        readonly Vector3[] labels = new Vector3[SiteCount];
        readonly GameObject[] rims = new GameObject[SiteCount];
        readonly int pickLayer = LayerMask.NameToLayer("Interactable");
        readonly BodyRig[] knights = new BodyRig[Capacity];
        readonly GameObject[] vows = new GameObject[Capacity], circuits = new GameObject[4];
        readonly GameObject[] proofLamps = new GameObject[2];
        GameObject forgeRepair, salvageChest, thirdSocket;
        readonly Material plate, threshold, radiance;
        readonly Color iron=Ink("262238"), slate=Ink("514D67"), steel=Ink("928BA6"),
            pearl=Ink("D9D7E7"), brass=Ink("B17B5A"), gold=Ink("F9C473"),
            dark=Ink("110F1C"), violet=Ink("955CFF",true), blue=Ink("66D4FF",true),
            amber=Ink("FFAC48",true), ivory=Ink("FFF0BE",true);
        Transform motes;
        Light fire;
        Volume volume;

        // Keep facility indices stable for control hints and portal raycasts.
        public static int KnightSite(int index) => index == 0 ? 1 : index + 3;

        public NaveDiorama(Camera view, Shader lit, Shader unlit, CampaignData campaign)
        {
            eye=view;
            root=new GameObject("The Hollow Nave  /  court of the order").transform;
            Lighting();
            plate=New(Resources.Load<Shader>("Sanctuary"));
            plate.SetFloat("_CourtScale",CourtScale);
            plate.SetTexture("_BaseMap",Resources.Load<Texture2D>("Rock"));
            threshold=New(Resources.Load<Shader>("Relics"));
            threshold.SetFloat("_Kind",8);
            radiance=New(Resources.Load<Shader>("Corona"));
            void Finish(string key, Color color, float metal=.42f) {
                var mat=New(metal<0?unlit:lit);
                mat.name=key;
                mat.SetColor("_BaseColor",color.gamma);
                if(metal>=0){
                    mat.SetFloat("_Metallic",metal);
                    mat.SetFloat("_Smoothness",.48f);
                }
                alloys[key]=mat;
            }
            Finish("Iron",iron); Finish("Slate",slate); Finish("Ivory",pearl,.24f);
            Finish("Brass",brass); Finish("Gold",gold); Finish("Void",dark,0);
            Finish("Glow",violet*2,-1); Finish("Light",amber*3,-1); Finish("Cool",blue*2,-1);
            for(int i=0;i<knights.Length;i++){
                var actor=Node("CyberKnight "+(i+1),root,zero);
                actor.localScale=one*.665f;
                knights[i]=actor.gameObject.AddComponent<BodyRig>();
                knights[i].Init(0,lit,unlit);
                Target(KnightSite(i),actor,new Vector3(0,.72f,0),new Vector3(1.56f,1.58f,1.1f),.76f,0,gold);
            }
            musterSite=Node("Muster and memorial",root,new Vector3(-6.85f,0,.28f),-21);
            armorySite=Node("Armory",root,new Vector3(.38f,0,4.53f),-6);
            Court();
            Cloister();
            Gate();
            Muster();
            Armory();
            labels[0]=new Vector3(7.83f,3.21f,1.98f);
            labels[2]=musterSite.localPosition+up*2.18f;
            labels[3]=armorySite.localPosition+up*2.05f;
            Dust();
            root.localScale=one*CourtScale;
            Tick(0,-1,campaign,-1);
        }

        T Own<T>(T value) where T:Object { generated.Add(value); return value; }
        Material New(Shader shader) => Own(new Material(shader));
        static Transform Node(string name,Transform parent,Vector3 p,float yaw=0){
            var node=new GameObject(name).transform;
            node.SetParent(parent,false);
            node.SetLocalPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
            return node;
        }
        Transform Bake(Masonry builder,string name){
            var o=builder.Finish(name);
            Own(o.GetComponent<MeshFilter>().sharedMesh);
            return o.transform;
        }
        Transform Part(string key,Transform parent,Vector3 p,float size,float yaw=0,string lamp="Glow"){
            var source=Resources.Load<GameObject>(key);
            var part=Object.Instantiate(source,parent,false).transform;
            part.localPosition=p;
            part.localRotation=Quaternion.Euler(0,yaw,0)*part.localRotation;
            part.localScale*=size;
            foreach(var r in part.GetComponentsInChildren<Renderer>()){
                var slots=r.sharedMaterials;
                for(int j=0;j<slots.Length;j++){
                    string name=slots[j]?slots[j].name.Split('.')[0]:"Iron";
                    if(name=="Glow")name=lamp;
                    slots[j]=alloys.TryGetValue(name,out var m)?m:alloys["Iron"];
                }
                r.sharedMaterials=slots;
                if(key.StartsWith("Chancel/",StringComparison.Ordinal))
                    r.shadowCastingMode=ShadowCastingMode.Off;
            }
            return part;
        }
        void Lighting(){
            eye.allowHDR=true;
            eye.nearClipPlane=.14f;
            eye.farClipPlane=80;
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=new Color(.102f,.032f,.181f);
            var lens=eye.GetUniversalAdditionalCameraData();
            lens.renderPostProcessing=true;
            lens.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            lens.antialiasingQuality=AntialiasingQuality.High;
            RenderSettings.fog=true;
            RenderSettings.fogColor=new Color(.121f,.054f,.215f);
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=.034f;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.39f,.34f,.55f);
            RenderSettings.ambientEquatorColor=new Color(.25f,.19f,.36f);
            RenderSettings.ambientGroundColor=new Color(.19f,.088f,.18f);
            var key=Node("Chapel skylight",root,up*12).gameObject.AddComponent<Light>();
            key.type=LightType.Directional;
            key.transform.rotation=Quaternion.Euler(34,-109,0);
            key.color=new Color(.88f,.89f,1);
            key.intensity=1.16f;
            key.shadows=LightShadows.Soft;
            key.shadowStrength=.72f;
            key.shadowBias=.03f;
            key.shadowNormalBias=.24f;
            RenderSettings.sun=key;
            volume=root.gameObject.AddComponent<Volume>();
            volume.isGlobal=true;
            volume.priority=30;
            volume.sharedProfile=Resources.Load<VolumeProfile>("HeartAtmosphere");
            var grade=volume.profile;
            if(grade.TryGet(out Bloom bloom)){
                bloom.intensity.Override(.39f); bloom.threshold.Override(1.05f);
                bloom.scatter.Override(.58f); bloom.clamp.Override(6);
            }
            if(grade.TryGet(out Tonemapping tone))tone.mode.Override(TonemappingMode.ACES);
            if(grade.TryGet(out Vignette edge))edge.intensity.Override(.22f);
            // Shallow falloff at the near edge, with the actors and stalls in focus.
            if(!grade.TryGet(out DepthOfField depth))depth=grade.Add<DepthOfField>();
            depth.mode.Override(DepthOfFieldMode.Bokeh);
            depth.focusDistance.Override(11.4f);
            depth.aperture.Override(3.25f);
            depth.focalLength.Override(114);
        }
        Light LightAt(Transform parent,Vector3 p,Color color,float intensity,float range=5){
            var l=Node("Reflected light",parent,p).gameObject.AddComponent<Light>();
            l.type=LightType.Point;l.color=color.gamma;l.intensity=intensity*CourtScale*CourtScale;l.range=range*CourtScale;
            return l;
        }
        public void Tick(float time,int focus,CampaignData campaign,int arriving){
            // Frame the same paths in 16:10, 16:9 and narrower windows.
            float lens=.315f*1.60f/Clamp(eye.aspect,.9f,1.72f);
            eye.fieldOfView=2*Atan(lens)*Rad2Deg;
            var angle=Quaternion.Euler(24,0,0);
            eye.transform.SetPositionAndRotation(angle*back*(20*CourtScale),angle);
            for(int i=0;i<knights.Length;i++){
                var record=i<campaign.knights.Length?campaign.knights[i]:null;
                var rig=knights[i];
                bool living=record!=null && !record.dead;
                if(rig.gameObject.activeSelf!=living)rig.gameObject.SetActive(living);
                if(vows[i].activeSelf!=living)vows[i].SetActive(living);
                if(!living)continue;

                // Reserved places leave a visible gap when someone falls.
                var post=i switch {
                    0=>new Vector3(-1.73f,.025f,-4.96f),
                    1=>new Vector3(3.22f,.025f,-.81f),
                    2=>new Vector3(-3.41f,.025f,-1.43f),
                    _=>new Vector3(2.29f,.025f,-5.24f)
                };
                float t=arriving==i?SmoothStep(0,1,time/1.75f):1;
                var start=new Vector3(6.95f,.025f,.51f);
                var at=Lerp(start,post,t);
                if(i!=1)at.z+=(i==2?1.33f:-1.64f)*Sin(PI*t);
                var rest=Quaternion.Euler(0,i%2==1?211:153,0);
                var facing=t<1?Quaternion.Slerp(Quaternion.LookRotation(post-start),rest,SmoothStep(0,1,(t-.8f)*5)):rest;
                rig.transform.SetLocalPositionAndRotation(at,facing);
                float practice=Repeat(time+2f*i,8);
                bool train=time>2 && campaign.selected!=i && practice<1;
                rig.Pose(t<1?.78f:0,train?practice:-1,0,0,0,0,false);
                labels[KnightSite(i)]=at+up*1.13f;
            }
            for(int j=0;j<circuits.Length;j++){
                bool on=j>=campaign.corruption;
                if(circuits[j].activeSelf!=on)circuits[j].SetActive(on);
            }
            motes.localPosition=up*(.11f*Sin(time*.83f));
            motes.localRotation=Quaternion.Euler(0,time*1.21f,0);
            void Visible(GameObject feature,bool on){
                if(feature.activeSelf!=on)feature.SetActive(on);
            }
            Visible(forgeRepair,campaign.forge);
            Visible(salvageChest,campaign.salvage);
            Visible(proofLamps[0],(campaign.powers&1)!=0);
            Visible(proofLamps[1],(campaign.powers&2)!=0);
            Visible(thirdSocket,campaign.slots==3);
            fire.intensity=((campaign.forge?7.5f:4.8f)+.67f*Sin(time*8)+.43f*Sin(time*19))*CourtScale*CourtScale;
            for(int j=0;j<rims.Length;j++){
                bool on=j==focus;
                if(rims[j].activeSelf!=on)rims[j].SetActive(on);
                if(on)rims[j].transform.localScale=one*(1+.018f*Sin(4*time));
            }
        }
        public int Pick(Vector2 screen){
            if(Physics.Raycast(eye.ScreenPointToRay(screen),out var hit,40,1<<pickLayer,QueryTriggerInteraction.Collide)){
                for(int j=0;j<targets.Length;j++)if(targets[j]==hit.collider)return j;
            }
            return -1;
        }
        public Vector3 Anchor(int index)=>root.TransformPoint(labels[index]);
        void Target(int id,Transform site,Vector3 at,Vector3 size,float radius,float y,Color color){
            site.gameObject.layer=pickLayer;
            var box=site.gameObject.AddComponent<BoxCollider>();
            box.isTrigger=true;box.center=at;box.size=size;
            targets[id]=box;
            labels[id]=site.TransformPoint(at+up*(size.y*.5f+.06f));
            var marker=new Masonry(plate,site);
            color.a=1;
            for(int i=0;i<4;i++)
                Arc(marker,up*(y+.032f),radius,.042f,i*90-31,62,color);
            rims[id]=Bake(marker,"Selection reflection").gameObject;
        }
        public void Dispose(){
            if(volume && volume.HasInstantiatedProfile()){
                foreach(var effect in volume.profile.components)Object.Destroy(effect);
                Object.Destroy(volume.profile);
            }
            foreach(var item in generated)if(item)Object.Destroy(item);
            generated.Clear();
            if(root)Object.Destroy(root.gameObject);
        }

        // Polished arcs use the floor's XZ plane unless turned into a vertical bezel.
        static void Arc(Masonry m,Vector3 p,float r,float w,float start,float span,Color color,bool vertical=false){
            int n=Max(1,CeilToInt(Abs(span)/5));
            Vector3 RayAt(float a)=>right*Sin(a)+(vertical?up:forward)*Cos(a);
            var a=RayAt(start*Deg2Rad);
            for(int j=1;j<=n;j++){
                var b=RayAt((start+span*j/n)*Deg2Rad);
                m.Face(p+a*r,p+a*(r+w),p+b*(r+w),p+b*r,color);
                a=b;
            }
        }
        static void Tier(Masonry m,float y,float r,float height,Color color,int count=24){
            m.Spire(up*y,up*(y+height),r,r,color,count);
            m.Orbit(up*(y+height),0,r,color,count);
        }
        void Court(){
            var ground=Own(new Material(plate));
            ground.SetFloat("_Soil",1);
            var floor=new Masonry(ground,root);
            floor.Face(new Vector3(-22,0,-14),new Vector3(-22,0,13),new Vector3(22,0,13),new Vector3(22,0,-14),iron);
            Bake(floor,"Worn paths of the order");
            var m=new Masonry(plate,root);
            var rng=new System.Random(173);
            // Fractured flagstones survive in small islands under the canvas.
            void Stone(float x,float z,float w,float d,float angle){
                var q=Quaternion.Euler(0,angle,0);
                var p=new Vector3(x,.023f+(float)rng.NextDouble()*.023f,z);
                var hue=Color.Lerp(Ink("493C5A"),Ink("817193"),rng.Next(9)*.091f);
                Vector3 Edge(int i){
                    float a=i*PI/3+.25f;
                    return p+q*new Vector3(w*Sin(a),0,d*Cos(a))*(.41f+rng.Next(14)*.01f);
                }
                var first=Edge(0);var last=first;
                for(int j=1;j<=6;j++){
                    var next=j==6?first:Edge(j);
                    var a=Lerp(last,p,.056f)+up*.012f;
                    var b=Lerp(next,p,.056f)+up*.012f;
                    m.Face(last,next,b,a,hue*1.37f);
                    m.Face(a,b,p+up*.012f,p+up*.012f,hue);
                    m.Face(last,last-up*.057f,next-up*.057f,next,iron);
                    last=next;
                }
            }
            void Patch(Transform t,float span){
                for(int i=-3;i<=3;i++)for(int j=-1;j<=1;j++){
                    var p=t.TransformPoint(i*span/7,0,j*.78f);
                    Stone(p.x,p.z,1.32f,1.18f,rng.Next(-32,32));
                }
            }
            Patch(musterSite,4.4f); Patch(armorySite,4.8f);
            Stone(-6.42f,-3.18f,2,.82f,-8);Stone(-5.6f,-2.99f,1,.57f,9);
            Stone(-4.62f,-1,1.35f,.36f,-33); Stone(-7.22f,-3.48f,.9f,.57f,12);
            Stone(6.85f,-1.98f,1.56f,.86f,18); Stone(7.35f,-2.19f,.76f,.43f,4);
            Stone(5.72f,1.15f,1.44f,.63f,17); Stone(4.76f,2.02f,1.11f,.52f,-13);
            Stone(1.01f,-8.24f,1.7f,.97f,20); Stone(1.63f,-8.67f,1.16f,.44f,-18);
            Stone(-2.09f,-7.89f,.45f,.38f,-8);
            Bake(m,"Shattered cloister walks");
            void Bed(float x,float z,float size,int seed) {
                CrystalGrove(m,new Vector3(x,0,z),size,seed);
                Glow(root,new Vector3(x,.52f*size,z-.09f),3.1f*size,Ink("6F0FEB")*.24f);
            }
            for(int s=-1;s<=1;s+=2){
                ThornTree(m,new Vector3(s*10.31f,0,3.44f),1.43f,8+s);
                ThornTree(m,new Vector3(s*5.97f,0,6.2f),.83f,10+s);
                ThornTree(m,new Vector3(s*12.23f,0,6.83f),1.71f,71+s);
                for(int j=0;j<5;j++)Bed(s*(10.9f+.53f*Sin(j)),j*2.37f-4.8f,1.24f+.64f*Cos(j+s),50+j+s);
                for(int j=0;j<2;j++){
                    var p=new Vector3(s*(3.35f+1.49f*j)+.34f,0,6.55f-j*.53f);
                    Bed(p.x,p.z,j==0?.71f:1.07f,140+j+s);
                    var glint=Node("Circuit in bloom",root,p+up*(.54f+.19f*j));
                    Glow(glint,back*.36f,1.27f,violet*.42f);
                    circuits[s<0?1-j:2+j]=glint.gameObject;
                }
            }
            Bed(8.94f,-1.35f,1.18f,129); Bed(-9.22f,-1.99f,.98f,173);
            Bed(5.91f,-8.73f,1.89f,77); Bed(-5.92f,-8.67f,1.06f,53);
            Bed(4.76f,-9.64f,1.27f,28); Bed(-4.68f,-9.52f,.94f,42);
            Bed(-6.81f,-6.76f,.71f,94);
            Flowers(m,new Vector3(3.17f,0,-7.81f),1.56f,913);
            Flowers(m,new Vector3(-5.22f,0,-5.89f),1.29f,941);
            Flowers(m,new Vector3(-3.95f,0,-5.45f),1.13f,61);
            Flowers(m,new Vector3(-.09f,0,-1.88f),1,12);
            Flowers(m,new Vector3(3.84f,0,-4.36f),1.14f,36);
            Flowers(m,new Vector3(-3.62f,0,1.19f),.92f,7);
            Flowers(m,new Vector3(-.19f,0,-8.55f),1.03f,119);
            Flowers(m,new Vector3(2.39f,0,-7.36f),.87f,54);
            Flowers(m,new Vector3(7.53f,0,-1.76f),1.12f,14);
            Flowers(m,new Vector3(-8.19f,0,-2.42f),1.26f,75);
            Flowers(m,new Vector3(-4.54f,0,3.73f),1.12f,951);
            Flowers(m,new Vector3(2.63f,0,3.46f),.74f,830);
            Flowers(m,new Vector3(5.34f,0,1.75f),.94f,947);
            Flowers(m,new Vector3(4.1f,0,-8.54f),1.36f,302);
            Flowers(m,new Vector3(-2.43f,0,3.86f),.8f,254);
            Bake(m,"The amethyst undercroft");
        }
        void Cloister(){
            var m=new Masonry(plate,root);
            // Concentric tracks from the great drive rise through the broken choir.
            void Rib(Vector3 hub,float r,float w,float depth,float from,float to,Color hue,bool teeth){
                int steps=CeilToInt(Abs(to-from)/3);
                Vector3 P(float a,float radius,float z)=>hub+new Vector3(Cos(a)*radius,Sin(a)*radius,z);
                for(int i=0;i<steps;i++){
                    float a=Lerp(from,to,i/(float)steps)*Deg2Rad,b=Lerp(from,to,(i+1f)/steps)*Deg2Rad;
                    var l=P(a,r,0);var h=P(a,r+w,0);var v=P(b,r+w,0);var u=P(b,r,0);
                    var d=forward*depth;
                    m.Face(l,h,v,u,hue);
                    m.Face(h,h+d,v+d,v,hue*.66f);
                    m.Face(l,u,u+d,l+d,hue*.34f);
                    if(teeth)
                        m.Block(P(a,r-.115f,depth*.51f),new Vector3(.23f,.29f,depth*.8f),slate,Quaternion.Euler(0,0,a*Rad2Deg));
                }
            }
            for(int s=-1;s<=1;s+=2){
                var seat=new Vector3(s*5.83f,-2.88f,9.62f);
                Part("Chancel/Buttress",root,seat,.78f,0,"Slate");
                Part("Chancel/Vault",root,new Vector3(s*12.04f,-3.8f,10.36f),.79f,0,"Iron");
                Part("Chancel/Escapement",root,new Vector3(s*11.68f,5.21f,12.08f),1.21f,0,"Slate");
                var hub=new Vector3(-s*4.55f,-1.17f+s*.47f,7.94f);
                float a=s==1?10:170,b=s==1?72:108;
                Rib(hub,9.24f,.63f,.94f,a,b,Ink("675B82"),false);
                Rib(hub+back*.043f,9.22f,.07f,.95f,a,b,steel,false);
                Rib(hub+forward*.25f,8.8f,.24f,.47f,a,b,iron,true);
                var arch=new Vector3(s*11.8f+.38f,-1.04f,6.97f);
                Rib(arch,8.58f,.43f,1.24f,0,180,Ink("65597E"),false);
                Rib(arch+back*.03f,8.95f,.081f,1.24f,0,180,steel,false);
                for(int i=0;i<2;i++)
                    Part("Chancel/Buttress",root,new Vector3(s*(12.43f+i),-3.4f,5.2f-3.79f*i),.97f,0,"Slate");
            }
            // A recessed layer catches the purple light between the silhouettes.
            for(int j=-12;j<=12;j++){
                float x=j*1.88f,z=17.5f+Sin(j*4.3f)*2;
                m.Block(new Vector3(x,4,z),new Vector3(2.12f,16,1.2f),iron);
                m.Block(new Vector3(x,3,z-1.48f),new Vector3(.43f,12,1.26f),slate);
                if(j%3!=0) m.Beam(new Vector3(x,-1,z-3),new Vector3(x-4,12,z-3),1.19f,iron);
            }
            Bake(m,"Ribs of the cathedral engine").GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            for(int j=-2;j<=2;j++){
                var at=new Vector3(j*6.86f,1.57f,8.34f);
                Glow(root,at,10,Ink("920DC3")*.21f);
                Glow(root,at+up*1.3f,7,Ink("980B93")*.12f);
                Glow(root,at+right*1.54f+up*.64f,5.2f,Ink("AD0AAE")*.135f);
            }
        }
        // The forked standards share one silver, split-axe device.
        void Banner(Masonry m, Vector3 top,float width,float length){
            Vector3 P(float u,float v,float front=0)=>top+new Vector3(u*width,-length*v,-front-.042f*Cos(u*5+v*2));
            var trim=Ink("C887AB");
            m.Beam(top-left*width*.72f,top+left*width*.72f,.032f,brass);
            for(int j=-1;j<=1;j+=2){
                m.Spire(top+right*width*.65f*j,top+right*width*.87f*j,.057f,0,brass);
                m.Beam(top+right*width*.58f*j,top+up*width*.33f,.015f,steel);
                m.Beam(P(.48f*j,0),P(.48f*j,1),.023f,trim);
                m.Beam(P(.48f*j,1),P(0,.83f),.023f,trim);
                for(int k=0;k<4;k++){
                    float a=j*.12f*k,b=j*.12f*(k+1);
                    m.Face(P(a,0),P(b,0),P(b,.83f+.17f*(k+1)/4),P(a,.83f+.17f*k/4),Ink("622491")*(.82f+.16f*k));
                }
                m.Face(P(0,.13f,.018f),P(.092f*j,.32f,.018f),P(0,.52f,.018f),P(0,.13f,.018f),pearl);
                m.Face(P(.25f*j,.28f,.02f),P(.32f*j,.47f,.02f),P(.16f*j,.53f,.02f),P(.21f*j,.41f,.02f),pearl);
                m.Beam(P(.22f*j,.45f,.03f),P(0,.59f,.03f),.028f,pearl);
            }
            m.Spire(P(0,.49f,.03f),P(0,.76f,.03f),.036f,0,pearl);
        }
        void Gate(){
            var gate=Node("Expedition Portal",root,new Vector3(7.83f,0,1.98f),24);
            var m=new Masonry(plate,gate);
            Tier(m,0,1.88f,.1f,iron);
            Tier(m,.101f,1.69f,.112f,slate);
            Tier(m,.214f,1.52f,.13f,iron);
            m.Orbit(up*.346f,1.455f,.035f,brass);
            var center=new Vector3(0,1.33f,0);

            // Keep the golden vortex shader from Cathedral.Gate. Build the
            // new smaller threshold around the same circular UV projection.
            const int n=72;
            var points=new Vector3[n+1];var uv=new Vector2[n+1];var tris=new int[n*3];
            uv[0]=Vector2.one*.5f;
            for(int j=0;j<n;j++){
                float a=2*PI*j/n;
                points[j+1]=new Vector3(Cos(a),Sin(a),0)*1.19f;
                uv[j+1]=uv[0]+new Vector2(Cos(a),Sin(a))*.5f;
                tris[3*j+1]=j+1;tris[3*j+2]=(j+1)%n+1;
            }
            var mesh=Own(new Mesh{name="Light from below",vertices=points,uv=uv,triangles=tris});
            mesh.RecalculateNormals();
            Show(gate,center,mesh,threshold);

            // Tapered porcelain teeth interlock over the old bronze bearing.
            Vector3 R(float angle)=>new Vector3(Sin(angle*Deg2Rad),Cos(angle*Deg2Rad),0);
            for(int i=-11;i<=11;i++){
                float a=i*12;
                var x=R(a-6);var y=R(a+6);var axis=R(a);
                var near=center+back*.115f;
                var far=center+forward*.34f;
                m.Face(near+x*1.16f,near+x*1.46f,near+y*1.46f,near+y*1.16f,brass);
                m.Face(near+x*1.45f,far+x*1.45f,far+y*1.45f,near+y*1.45f,iron);
                m.Face(near+x*1.16f,near+y*1.16f,far+y*1.16f,far+x*1.16f,gold);
                var toe=near+axis*1.18f+back*.05f;
                var ridge=near+axis*1.39f+back*.18f;
                var tip=center+R(a+Sign(a)*3)*(i==0?1.91f:i%3==0?1.79f:1.52f)+forward*.12f;
                for(int s=-1;s<=1;s+=2){
                    var flank=near+R(a+6*s)*1.405f;
                    var heel=near+R(a+6*s)*1.25f;
                    m.Face(toe,heel,flank,ridge,pearl*(s==1?.5f:.97f));
                    m.Face(flank,ridge,tip,tip,pearl*(s==1?.93f:1.18f));
                    m.Face(flank,tip,far+R(a+6*s)*1.45f,far+R(a+6*s)*1.45f,steel);
                }
            }
            Arc(m,center+back*.147f,1.155f,.035f,-134,268,brass,true);
            for(int s=-1;s<=1;s+=2){
                var baseAt=new Vector3(1.05f*s,.25f,-1.08f);
                m.Block(baseAt,new Vector3(.45f,.48f,.6f),iron);
                m.Block(baseAt+up*.25f,new Vector3(.49f,.055f,.64f),brass);
                m.Block(baseAt+back*.31f,new Vector3(.055f,.24f,.028f),amber);
                Part("Forge/Lamp",gate,baseAt+up*.27f,.226f,0,"Light");
                Glow(gate,baseAt+up*.67f+back*.16f,.97f,amber*.42f);
                var flag=new Vector3(s*2.12f,0,.11f);
                m.Beam(flag,flag+up*1.27f,.055f,brass);
                Banner(m,flag+up*1.18f,.42f,.81f);
                // A light above each wing banner records that wing's proof.
                var proof=Node("Wing proof",gate,flag+up*1.29f);
                Part("Forge/Lamp",proof,zero,.226f,0,s<0?"Cool":"Glow");
                Glow(proof,up*.42f+back*.09f,1.39f,(s<0?blue:violet)*.6f);
                proofLamps[s<0?0:1]=proof.gameObject;
            }
            var socket=Node("Third socket",gate,center+up*1.53f+back*.33f);
            Part("Forge/Reliquary",socket,zero,.2f,0,"Cool");
            Glow(socket,up*.2f+back*.14f,1.27f,blue*.47f);
            thirdSocket=socket.gameObject;
            Bake(m,"Ivory escapement and bronze bearing");
            Glow(gate,center+back*.31f,4.61f,amber*.38f);
            LightAt(gate,center+back*.86f,amber,7,4);
            Target(0,gate,up*1.52f,new Vector3(3.49f,3.04f,2.14f),1.89f,.07f,amber);
        }
        static void Show(Transform parent,Vector3 at,Mesh mesh,Material mat){
            var obj=Node(mesh.name,parent,at).gameObject;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=obj.AddComponent<MeshRenderer>();
            r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;
        }
        void Glow(Transform parent,Vector3 at,float width,Color color){
            float h=width*.5f;
            color.a=1;
            var mesh=Own(new Mesh{
                name="Diffusion",
                vertices=new[]{(left+down)*h,(left+up)*h,(right+up)*h,(right+down)*h},
                colors=new[]{color,color,color,color},
                uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},
                triangles=new[]{0,1,2,0,2,3}
            });
            Show(parent,at,mesh,radiance);
        }
        void Dust(){
            motes=Node("Veil dust",root,zero);
            var m=new Masonry(plate,motes);
            var rng=new System.Random(523);
            for(int i=0;i<134;i++){
                var p=new Vector3(rng.Next(-1170,1170),rng.Next(18,400),rng.Next(-510,910))*.01f;
                float radius=.004f+rng.Next(9)*.001f;
                m.Face(p+left*radius,p+up*radius*1.5f,p+right*radius,p+down*radius*1.5f,i%3==0?ivory:violet);
            }
            Bake(m,"Floating embers");
        }
    }
}
