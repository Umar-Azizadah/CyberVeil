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
    internal sealed class NaveDiorama : IDisposable
    {
        readonly Camera eye;
        readonly Transform root;
        readonly List<Object> generated = new();
        readonly Dictionary<string, Material> alloys = new();
        readonly BoxCollider[] targets = new BoxCollider[4];
        readonly Vector3[] labels = new Vector3[4];
        readonly GameObject[] rims = new GameObject[4];
        readonly int pickLayer = LayerMask.NameToLayer("Interactable");
        readonly BodyRig knight;
        readonly Material plate, threshold, radiance;
        readonly Color iron=Ink("262238"), slate=Ink("514D67"), steel=Ink("928BA6"),
            pearl=Ink("D9D7E7"), brass=Ink("B17B5A"), gold=Ink("F9C473"),
            dark=Ink("110F1C"), violet=Ink("955CFF",true), blue=Ink("66D4FF",true),
            amber=Ink("FFAC48",true), ivory=Ink("FFF0BE",true);
        Transform rotor, clock, spindle, jewel, motes;
        Light fire, charge;
        Volume volume;

        public bool Fallen {
            get => !targets[1].enabled;
            set {
                targets[1].enabled=!value;
                jewel.gameObject.SetActive(!value);
                var actor=knight.transform;
                actor.localPosition=value?new Vector3(-5.46f,.66f,.55f):new Vector3(-.55f,.075f,-1.97f);
                actor.localRotation=Quaternion.Euler(0,value?195:159,0);
                actor.localScale=one*(value?1.04f:1.33f);
            }
        }

        public NaveDiorama(Camera view, Shader lit, Shader unlit)
        {
            eye=view;
            root=new GameObject("The Hollow Nave  /  court of the order").transform;
            Lighting();
            plate=New(Resources.Load<Shader>("Veymar"));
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
            var actor=Node("First CyberKnight", root, new Vector3(-.55f,.075f,-1.97f),159);
            actor.localScale=one*1.33f;
            knight=actor.gameObject.AddComponent<BodyRig>();
            knight.Init(0,lit,unlit);
            Court();
            Cloister();
            Gate();
            Chamber();
            Armory();
            Target(1,actor,new Vector3(0,.72f,0),new Vector3(1.62f,1.56f,1.25f),.77f,0,gold);
            Dust();
            Tick(0,-1);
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
            }
            return part;
        }
        void Lighting(){
            eye.allowHDR=true;
            eye.nearClipPlane=.14f;
            eye.farClipPlane=80;
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=new Color(.105f,.062f,.19f);
            var lens=eye.GetUniversalAdditionalCameraData();
            lens.renderPostProcessing=true;
            lens.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            lens.antialiasingQuality=AntialiasingQuality.High;
            RenderSettings.fog=true;
            RenderSettings.fogColor=new Color(.195f,.107f,.31f);
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=.024f;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.39f,.34f,.55f);
            RenderSettings.ambientEquatorColor=new Color(.25f,.19f,.36f);
            RenderSettings.ambientGroundColor=new Color(.19f,.088f,.18f);
            var key=Node("Chapel skylight",root,up*12).gameObject.AddComponent<Light>();
            key.type=LightType.Directional;
            key.transform.rotation=Quaternion.Euler(51,-36,0);
            key.color=new Color(.88f,.89f,1);
            key.intensity=1.42f;
            key.shadows=LightShadows.Soft;
            key.shadowStrength=.84f;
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
            if(grade.TryGet(out Vignette edge))edge.intensity.Override(.31f);
        }
        Light LightAt(Transform parent,Vector3 p,Color color,float intensity,float range=5){
            var l=Node("Reflected light",parent,p).gameObject.AddComponent<Light>();
            l.type=LightType.Point;l.color=color.gamma;l.intensity=intensity;l.range=range;
            return l;
        }
        public void Tick(float time,int focus){
            // Keep the working area inside the PC renderer's 15 m shadow range.
            eye.fieldOfView=2*Atan(.435f*Max(1,1.61f/Max(.55f,eye.aspect)))*Rad2Deg;
            var angle=Quaternion.Euler(35.5f,0,0);
            eye.transform.SetPositionAndRotation(up*.54f+angle*back*11.8f,angle);
            knight.Pose(0,-1,0,0,0,Fallen?.35f:0,false);
            rotor.localRotation=Quaternion.AngleAxis(time*7,forward);
            clock.localRotation=Quaternion.AngleAxis(-time*9,forward);
            jewel.localRotation=Quaternion.Euler(0,time*31,0);
            jewel.localPosition=up*(1.59f+.09f*Sin(time*2.1f));
            spindle.localPosition=up*(2.94f+.075f*Cos(time*2.1f));
            motes.localPosition=up*(.11f*Sin(time*.83f));
            motes.localRotation=Quaternion.Euler(0,time*1.21f,0);
            fire.intensity=4.8f+.67f*Sin(time*8)+.43f*Sin(time*19);
            charge.intensity=(Fallen?13:5)+Sin(time*2.1f);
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
        public Vector3 Anchor(int index)=>labels[index];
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
        // The cast edge breaks up long grazing highlights on the individual floor slabs.
        static void Slab(Masonry m,Vector3 p,float w,float d,Color color){
            float x=w*.5f,z=d*.5f,b=.115f;
            Vector3 Corner(float a,float h)=>p+new Vector3(a,0,h);
            var v=new[]{Corner(-x+b,z),Corner(x-b,z),Corner(x,z-b),Corner(x,-z+b),
                Corner(x-b,-z),Corner(-x+b,-z),Corner(-x,-z+b),Corner(-x,z-b)};
            for(int j=0;j<8;j++){
                var a=v[j];var c=v[(j+1)%8];
                var e=Lerp(a,p,.035f)+up*.035f;var f=Lerp(c,p,.035f)+up*.035f;
                m.Face(c,f,e,a,color*1.33f);
                m.Face(f,p+up*.035f,p+up*.035f,e,color);
            }
        }
        void Court(){
            var m=new Masonry(plate,root);
            m.Block(down*.163f,new Vector3(19.6f,.25f,13),dark);
            for(int j=-5;j<=5;j++)for(int i=-7;i<=7;i++){
                float x=i*1.31f,z=j*1.15f;
                float light=Clamp01(1-(x*x*.01f+z*z*.021f));
                var tint=Color.Lerp(iron,slate,.31f+.63f*light+.06f*Cos(i*19+j*73));
                float Pool(float px,float pz)=>Exp(-.24f*((x-px)*(x-px)+(z-pz)*(z-pz)));
                tint+=amber*(.155f*Pool(5.4f,.1f))+blue*(.10f*Pool(-5.7f,.5f))+violet*(.07f*Pool(0,3));
                tint.a=0;
                Slab(m,new Vector3(x,-.035f,z),1.292f,1.13f,tint);
            }
            // Inlaid compass and paired service trenches cut into the nave.
            var p=new Vector3(0,.012f,-1);
            m.Orbit(p,2.79f,.154f,iron);
            m.Orbit(p+up*.005f,2.84f,.025f,brass);
            m.Orbit(p,2.25f,.035f,steel);
            m.Orbit(p,1.93f,.014f,brass);
            for(int j=0;j<36;j++){
                Arc(m,p,2.42f,j%3==0?.25f:.08f,j*10-1,2,j%3==0?brass:iron);
                if(j%3==0)Arc(m,p+up*.011f,2.84f,.037f,j*10-4,8,j%9==0?amber:steel);
            }
            for(int s=-1;s<=1;s+=2){
                float x=s*3.42f;
                m.Block(new Vector3(x,.015f,0),new Vector3(.68f,.02f,12),dark);
                for(int k=-1;k<=1;k+=2){
                    m.Block(new Vector3(x+.34f*k,.036f,0),new Vector3(.066f,.056f,12),steel);
                    m.Block(new Vector3(x+.137f*k,.03f,0),new Vector3(.025f,.008f,12),violet*.52f);
                }
                for(int j=-33;j<=33;j++)
                    m.Block(new Vector3(x,.054f,j*.178f),new Vector3(.64f,.057f,.092f),slate);
            }
            Bake(m,"Quatrefoil court and slotted maintenance walks");
        }
        void Cloister(){
            var m=new Masonry(plate,root);
            var rng=new System.Random(81);
            // The back rail overlooks rows of tiny lit windows. Keep the
            // silhouette of the exterior reveal out of this sheltered hall.
            for(int j=-15;j<=15;j++){
                float x=j*1.48f,y=.33f+rng.Next(10)*.48f,z=13+rng.Next(6);
                m.Block(new Vector3(x,y-5,z),new Vector3(1.32f,10,1.8f),iron);
                m.Spire(new Vector3(x,y,z),new Vector3(x,y+2.5f,z),.62f,.02f,slate);
                for(int h=0;h<10;h++)for(int k=-1;k<=1;k++){
                    if(rng.Next(3)==0)continue;
                    m.Block(new Vector3(x+k*.31f,y-.3f-h*.43f,z-.93f),new Vector3(.116f,.22f,.024f),
                        rng.Next(6)==0?amber*.58f:violet*.32f);
                }
            }
            for(int j=-2;j<=2;j++){
                Part("Chancel/Vault",root,new Vector3(j*6.68f,-2.04f,9.8f),.46f);
                Part("Chancel/Buttress",root,new Vector3(j*6.68f+3.34f,-2.04f,9.8f),.46f);
            }
            m.Block(new Vector3(0,.31f,6.1f),new Vector3(20,.77f,.6f),iron);
            m.Block(new Vector3(0,.68f,6.1f),new Vector3(20,.08f,.72f),steel);
            m.Block(new Vector3(0,.39f,5.79f),new Vector3(20,.04f,.04f),violet);
            for(int side=-1;side<=1;side+=2){
                float x=side*8.99f;
                for(int j=0;j<4;j++){
                    float z=-4.66f+j*3.55f;
                    Part("Forge/Pier",root,new Vector3(x,0,z),j==0?.26f:.47f);
                    if(j==3)break;
                    for(int k=0;k<4;k++)
                        m.Spire(new Vector3(x,.18f+k*.36f,z),new Vector3(x,.18f+k*.36f,z+3.55f),.15f,.15f,k==2?brass:slate);
                }
                // A pair of service gantries in the near corners frame the
                // open centre, with space between them for contextual UI.
                for(int k=0;k<3;k++){
                    float z=-5.66f+k*.2f;
                    m.Spire(new Vector3(side*2.42f,.33f,z),new Vector3(x,.33f,z),.109f,.109f,k==1?brass:iron);
                }
                for(int n=0;n<4;n++){
                    float u=side*(2.44f+n*1.63f);
                    m.Block(new Vector3(u,.39f,-5.46f),new Vector3(.25f,.8f,.81f),iron);
                    m.Block(new Vector3(u,.798f,-5.46f),new Vector3(.31f,.07f,.88f),steel);
                }
                Part("Forge/Lamp",root,new Vector3(5.7f*side,.84f,-5.45f),.51f);
                Part("Chancel/Buttress",root,new Vector3(7.32f*side,-1.82f,-5.28f),.38f);
                for(int n=0;n<=4;n++){
                    var at=new Vector3(side*(1.22f+n*1.87f),.66f,6.1f);
                    Part("Forge/Lamp",root,at,.42f,0,"Cool");
                    Glow(root,at+up*.83f,1.65f,blue*.25f);
                }
            }
            clock=Node("Hour wheel",root,new Vector3(-4.7f,2.95f,7.44f));
            Part("Chancel/Escapement",clock,zero,.62f);
            Part("Forge/Wheel",root,new Vector3(6.37f,2.66f,8.25f),.57f);
            Bake(m,"Perimeter rail and recessed city lights");
        }
        void Gate(){
            var gate=Node("Expedition Portal",root,new Vector3(5.54f,0,1.15f),24);
            var m=new Masonry(plate,gate);
            Tier(m,0,2.16f,.117f,iron);
            Tier(m,.12f,2,.058f,brass);
            Tier(m,.18f,1.87f,.09f,slate);
            m.Orbit(up*.28f,1.69f,.045f,amber);
            var center=new Vector3(0,1.91f,-.13f);
            // Keep the golden vortex shader from Cathedral.Gate. Build the
            // new smaller threshold around the same circular UV projection.
            const int n=72;
            var points=new Vector3[n+1];var uv=new Vector2[n+1];var tris=new int[n*3];
            uv[0]=Vector2.one*.5f;
            for(int j=0;j<n;j++){
                float a=2*PI*j/n;
                points[j+1]=new Vector3(Cos(a),Sin(a),0)*1.38f;
                uv[j+1]=uv[0]+new Vector2(Cos(a),Sin(a))*.5f;
                tris[3*j+1]=j+1;tris[3*j+2]=(j+1)%n+1;
            }
            var mesh=Own(new Mesh{name="Light from below",vertices=points,uv=uv,triangles=tris});
            mesh.RecalculateNormals();
            Show(gate,center,mesh,threshold);
            Part("Forge/Arcade",gate,new Vector3(0,.24f,.37f),.26f,0,"Light");
            Arc(m,center,1.36f,.31f,0,360,iron,true);
            Arc(m,center+back*.026f,1.37f,.054f,0,360,ivory,true);
            Arc(m,center+back*.026f,1.61f,.06f,0,360,brass,true);
            Bake(m,"Threshold and gold fillet");
            rotor=Node("Celestial ring",gate,center+back*.09f);
            var ring=new Masonry(plate,rotor);
            for(int i=0;i<24;i++){
                float a=i*15;
                Arc(ring,zero,1.46f,.117f,a-6,12,i%3==0?amber:gold,true);
                var rot=Quaternion.Euler(0,0,-a);
                ring.Block(rot*up*1.65f,new Vector3(.115f,i%3==0?.41f:.19f,.18f),pearl,rot);
                if(i%3==0)ring.Block(rot*up*1.75f+back*.105f,one*.092f,ivory,rot);
            }
            Bake(ring,"Twenty-four moving teeth");
            Glow(gate,center+back*.45f,6.7f,amber*.56f);
            LightAt(gate,center+back*.86f,amber,17,6);
            Target(0,gate,up*2,new Vector3(4.07f,4.04f,1.67f),2.07f,.12f,amber);
        }
        void Chamber(){
            var pod=Node("Reconstruction Chamber",root,new Vector3(-5.64f,0,1.07f),-21);
            var m=new Masonry(plate,pod);
            Tier(m,0,1.89f,.18f,iron);
            Tier(m,.18f,1.62f,.1f,steel);
            Tier(m,.28f,1.43f,.1f,slate);
            Tier(m,.38f,1.04f,.19f,iron);
            m.Orbit(up*.58f,.57f,.24f,blue);
            m.Orbit(up*.581f,.91f,.07f,pearl);
            for(int s=-1;s<=1;s+=2){
                // The cradle opens like two halves of a silver breastplate.
                for(int j=0;j<4;j++){
                    float angle=(j*32-26)*Deg2Rad;
                    var dir=new Vector3(s*Cos(angle),0,Sin(angle));
                    var a=dir*1.07f+up*.4f;
                    var b=dir*1.32f+up*(1.86f+.14f*j);
                    var c=dir*.78f+up*(2.51f+.26f*j);
                    m.Spire(a,b,.27f,.39f,steel);
                    m.Spire(b,c,.39f,.12f,pearl);
                    m.Spire(b-dir*.042f,b+up*.092f,.418f,.42f,brass);
                    m.Beam(a+dir*.26f,b+dir*.37f,.067f,blue);
                    m.Spire(c,c+up*.41f,.125f,0,brass);
                }
                Part("Forge/Pier",pod,new Vector3(s*1.29f,.18f,.82f),.288f,0,"Cool");
                Part("Forge/Lamp",pod,new Vector3(s*1.08f,.27f,-1.15f),.293f,0,"Cool");
            }
            m.Block(new Vector3(0,3.4f,.75f),new Vector3(2.81f,.25f,.51f),steel);
            m.Beam(up*3.4f,up*3.4f+forward*.85f,.38f,iron);
            Bake(m,"Reconstruction petals");
            jewel=Node("Seed of the order",pod,up*1.6f);
            var seed=new Masonry(plate,jewel);
            seed.Spire(down*.87f,up*.17f,.014f,.45f,blue,5);
            seed.Spire(up*.17f,up*.83f,.45f,.01f,ivory,5);
            Bake(seed,"Cut crystal");
            spindle=Node("Reconstruction piston",pod,up*2.94f);
            var cap=new Masonry(plate,spindle);
            Tier(cap,0,.62f,.21f,iron);
            Tier(cap,.21f,.56f,.062f,blue);
            Tier(cap,.272f,.42f,.58f,steel);
            Tier(cap,.63f,.46f,.08f,brass);
            cap.Spire(down*.36f,zero,.088f,.43f,pearl);
            Bake(cap,"Compression head");
            Glow(pod,up*1.77f+back*.32f,4.2f,blue*.55f);
            charge=LightAt(pod,up*1.82f+back*.52f,blue,6);
            Target(2,pod,up*1.85f,new Vector3(3.58f,3.8f,2.59f),1.74f,.18f,blue);
        }
        void Armory(){
            var bench=Node("Armory",root,new Vector3(0,0,3.14f),-4);
            var m=new Masonry(plate,bench);
            m.Block(up*.081f,new Vector3(4.65f,.16f,2.81f),iron);
            m.Block(up*.17f,new Vector3(4.48f,.08f,2.65f),slate);
            m.Block(up*.68f,new Vector3(3.54f,.83f,1.1f),iron);
            m.Block(up*1.07f,new Vector3(4.06f,.155f,1.22f),brass);
            m.Block(up*1.18f,new Vector3(4.12f,.12f,1.28f),steel);
            var axe=knight.GetComponentInChildren<MeshFilter>();
            for(int s=-1;s<=1;s+=2){
                Part("Forge/Pier",bench,new Vector3(s*1.64f,.2f,.56f),.231f);
                m.Block(new Vector3(s*1.46f,.7f,-.5f),new Vector3(.26f,1,.33f),steel);
                m.Block(new Vector3(s*1.59f,1.66f,.44f),new Vector3(.16f,2.1f,.21f),brass);
                var blade=Node("Armory display",bench,new Vector3(s*.39f,1.68f,.14f));
                blade.localRotation=Quaternion.Euler(0,0,-s*36)*Quaternion.Euler(0,90*s,0);
                blade.gameObject.AddComponent<MeshFilter>().sharedMesh=axe.sharedMesh;
                blade.gameObject.AddComponent<MeshRenderer>().sharedMaterials=axe.GetComponent<MeshRenderer>().sharedMaterials;
                Part("Forge/Lamp",bench,new Vector3(s*1.63f,1.23f,-.27f),.28f,0,"Light");
                for(int i=0;i<4;i++){
                    float x=s*(.135f+.24f*i);
                    m.Block(new Vector3(x,.69f,-.57f),new Vector3(.136f,.35f,.05f),amber);
                }
            }
            m.Block(new Vector3(0,1.99f,.52f),new Vector3(3.14f,1.63f,.22f),dark);
            m.Block(new Vector3(0,2.78f,.52f),new Vector3(3.31f,.11f,.32f),gold);
            Part("Forge/Reliquary",bench,up*1.27f+back*.22f,.39f,0,"Light");
            Bake(m,"Gilded forge and axe rack");
            fire=LightAt(bench,up*1.47f+back*.95f,amber,5);
            Glow(bench,up*.69f+back*.69f,2.38f,amber*.45f);
            Target(3,bench,up*1.4f,new Vector3(4.2f,2.8f,1.75f),2.48f,.02f,gold);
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
                var p=new Vector3(rng.Next(-880,880),rng.Next(18,400),rng.Next(-300,800))*.01f;
                float radius=.004f+rng.Next(15)*.001f;
                m.Face(p+left*radius,p+up*radius*1.5f,p+right*radius,p+down*radius*1.5f,i%3==0?ivory:violet);
            }
            Bake(m,"Floating embers");
        }
    }
}
