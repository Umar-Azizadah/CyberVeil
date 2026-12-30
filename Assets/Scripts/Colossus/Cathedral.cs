using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static CyberVeil.Colossus.Masonry;
using Random=UnityEngine.Random;
namespace CyberVeil.Colossus
{
    internal sealed class Cathedral
    {
        readonly Transform root;
        readonly Material sky,rock;
        readonly Anatomy old;
        readonly short[] relief;
        readonly Light sun;
        readonly Masonry m;
        readonly Dictionary<string,Material> colors=new();
        readonly List<Transform> wheels=new();
        readonly List<Rect> ground=new();
        readonly Color iron=Ink("191421"), slate=Ink("A69AB1"), brass=Ink("605968"), gold=Ink("EFE8F3"),
            violet=Ink("CC48FF",true), cyan=Ink("874BFF",true), honey=Ink("FFB521",true), dark=Ink("181524"),red=Ink("FF3255",true);
        readonly GameObject[] doors=new GameObject[4];
        public readonly Transform[] shrines=new Transform[5];
        public Transform heart, head;
        public float Dawn{get;private set;}
        static Vector3 P(float x,float z,float y=0)=>new Vector3(x,y,z);
        public Cathedral(Pilgrimage owner, Camera cam)
        {
            var lens=cam.GetUniversalAdditionalCameraData();
            lens.renderPostProcessing=true;
            lens.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            lens.antialiasingQuality=AntialiasingQuality.High;
            var saved=Object.FindAnyObjectByType<HeartLayout>();
            if(saved){
                root=saved.transform;sky=new Material(saved.sky);
                RenderSettings.skybox=sky;sun=saved.sun;heart=saved.heart;head=saved.face;
                doors=saved.seals;shrines=saved.shrines;
                ground.AddRange(saved.paths);blockers.AddRange(saved.occluders);
                // Overhead pipework can fill the entire view when the
                // camera swings wide in the Lung. Include these saved ribs.
                foreach(var r in root.GetComponentsInChildren<Renderer>(true))
                    if(r.name=="Ribs"&&!blockers.Contains(r))blockers.Add(r);
                SetLighting();
                relief=new short[513*513];System.Buffer.BlockCopy(saved.relief,0,relief,0,saved.relief.Length);
                return;
            }
            old=new Anatomy(Archive.Load());
            relief=old.height;
            root=new GameObject("Veymar   /   the walking city").transform;
            var state=Random.state; Random.InitState(45);
            sky=new Material(owner.sky);
            RenderSettings.skybox=sky; RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared;
            sun=new GameObject("Furnace sun").AddComponent<Light>();sun.type=LightType.Directional;
            sun.transform.rotation=Quaternion.Euler(44,-36,0);sun.shadows=LightShadows.Soft;
            sun.shadowStrength=.78f;sun.shadowBias=.045f;RenderSettings.sun=sun;
            sun.transform.SetParent(root);
            var probe=new GameObject("Vault reflection").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(root);probe.mode=ReflectionProbeMode.Custom;probe.size=new Vector3(200,200,400);
            var cube=new Cubemap(8,TextureFormat.RGBA32,false);
            for(int i=0;i<6;i++){
                var pixels=new Color[64];for(int j=0;j<64;j++)pixels[j]=i==2?new Color(.82f,.63f,.92f):i==3?new Color(.2f,.11f,.25f):new Color(.4f,.33f,.52f);
                cube.SetPixels(pixels,(CubemapFace)i);
            }
            cube.Apply();probe.customBakedTexture=cube;
            var vol=root.gameObject.AddComponent<Volume>();vol.isGlobal=true;vol.priority=30;
            // A serialized profile lets URP retain bloom and ACES variants in player builds.
            vol.sharedProfile=Resources.Load<VolumeProfile>("HeartAtmosphere");
            var stone=Resources.Load<Texture2D>("Rock");
            var surface=new Material(owner.surface);surface.SetTexture("_BaseMap",stone);
            m=new Masonry(surface,root);
            Material Alloy(string key,Color rgb,float metal=0,float power=0){
                var mat=new Material(power>0?owner.unlit:owner.lit){name=key};
                Color c=rgb.gamma* (power>0?Mathf.Sqrt(power):1);c.a=1;
                mat.SetColor("_BaseColor",c);
                if(power==0){mat.SetFloat("_Metallic",metal);mat.SetFloat("_Smoothness",.47f);}
                colors[key]=mat;return mat;
            }
            Alloy("Iron",iron,.42f); Alloy("Slate",slate,.25f);Alloy("Brass",brass,.43f);Alloy("Gold",gold,.57f);
            Alloy("Ivory",Ink("E6DDCB"));Alloy("Void",dark);Alloy("Glow",violet,0,3);Alloy("Light",honey,0,4);
            Alloy("Mint",cyan,0,3);Alloy("Blood",red,0,3);
            rock=Alloy("Rock",Ink("99859B"));rock.SetTexture("_BaseMap",stone);
            Build(); Random.state=state;
            if(Application.isPlaying)SetLighting();
        }
        public HeartLayout ExportLayout(){
            var layout=root.gameObject.AddComponent<HeartLayout>();
            layout.heart=heart;layout.face=head;layout.sun=sun;layout.sky=sky;layout.seals=doors;layout.shrines=shrines;
            layout.paths=ground.ToArray();layout.occluders=blockers.ToArray();
            layout.relief=new byte[relief.Length*2];System.Buffer.BlockCopy(relief,0,layout.relief,0,layout.relief.Length);
            Animate(Vector3.zero,0);
            return layout;
        }
        Transform Model(string name,Vector3 p,float size=1,float yaw=0,string energy="Glow")
        {
            bool mineral=name.StartsWith("Stone");
            var src=Resources.Load<GameObject>((mineral?"Stones/":"Forge/")+name);
            if(!src)throw new System.Exception("Missing model "+name);
            var o=Object.Instantiate(src,p,Quaternion.Euler(0,yaw,0),root);
            o.transform.localScale*=size;
            if(mineral)o.transform.position+=p-o.GetComponentInChildren<Renderer>().bounds.center;
            foreach(var renderer in o.GetComponentsInChildren<Renderer>()){
                if(name=="Pier"||name=="Arcade"||name=="Lamp"||name=="Reliquary"||mineral&&size<8) blockers.Add(renderer);
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++){
                    string key=slots[i]?slots[i].name.Split('.')[0]:"Iron";
                    if(key=="Glow")key=energy;
                    slots[i]=mineral?rock:colors.TryGetValue(key,out var mat)?mat:colors["Iron"];
                }
                renderer.sharedMaterials=slots;
            }
            if(name=="Wheel") wheels.Add(o.transform);
            return o.transform;
        }
        VolumeProfile grade;
        public void Dispose()
        {
            if(grade){
                foreach(var component in grade.components)if(component)Object.Destroy(component);
                Object.Destroy(grade);
            }
            if(RenderSettings.skybox==sky)RenderSettings.skybox=null;
            if(sky)Object.Destroy(sky);
        }
        void SetLighting()
        {
            sun.transform.rotation=Quaternion.Euler(52,-49,0);
            sun.shadowStrength=.9f;
            sun.shadowBias=.028f;
            sun.shadowNormalBias=.29f;
            // Instantiate only the campaign profile. Default and quality volumes stay shared.
            grade=root.GetComponent<Volume>().profile;
            if(grade.TryGet(out Bloom glow)){
                glow.threshold.Override(1.13f);
                glow.intensity.Override(.29f);
                glow.scatter.Override(.49f);
                glow.clamp.Override(5.5f);
            }
            if(grade.TryGet(out Tonemapping tone))tone.mode.Override(TonemappingMode.ACES);
            if(!grade.TryGet(out ColorAdjustments color))color=grade.Add<ColorAdjustments>();
            color.postExposure.Override(-.32f);
            color.saturation.Override(-6);
            color.contrast.Override(3);
            if(grade.TryGet(out Vignette edge))edge.intensity.Override(.21f);
        }
        public void Animate(Vector3 pos,float time,float contraction=0,float oxygen=0)
        {
            Dawn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(49,65,pos.z));

            float west=Mathf.InverseLerp(9,28,-pos.x),east=Mathf.InverseLerp(9,28,pos.x);
            Color amb=Color.Lerp(new Color(.17f,.115f,.245f),new Color(.16f,.132f,.33f),west);
            amb=Color.Lerp(amb,new Color(.31f,.12f,.17f),east);
            amb=Color.Lerp(amb,new Color(.195f,.14f,.32f),east*oxygen);
            RenderSettings.ambientSkyColor=Color.Lerp(amb,new Color(.36f,.29f,.45f),Dawn);
            RenderSettings.ambientEquatorColor=amb*.64f;
            RenderSettings.ambientGroundColor=new Color(.084f,.025f,.052f);
            var mist=Color.Lerp(new Color(.159f,.034f,.103f),new Color(.069f,.041f,.182f),west);
            mist=Color.Lerp(mist,new Color(.248f,.052f,.086f),east);
            mist=Color.Lerp(mist,new Color(.151f,.064f,.201f),east*oxygen);
            RenderSettings.fogColor=Color.Lerp(mist,new Color(.46f,.144f,.229f),Dawn);
            // The hanging aqueduct is open above, yet still beneath the city.
            float open=Mathf.Max(Mathf.InverseLerp(-30,-49,pos.z),Mathf.InverseLerp(54,72,Mathf.Abs(pos.x)));
            RenderSettings.fogDensity=Mathf.Lerp(Mathf.Lerp(.033f,.016f,open),.0078f,Dawn);
            sky.SetFloat("_Dawn",Mathf.Max(open*.24f,Dawn));
            sun.color=Color.Lerp(new Color(.83f,.81f,1),new Color(1,.68f,.54f),Dawn);
            sun.intensity=Mathf.Lerp(1.04f,1.38f,Dawn);
            for(int j=0;j<wheels.Count;j++)
                wheels[j].localRotation=Quaternion.Euler(0,wheels[j].position.x<0?90:-90,time*(j%2==0?6:-8));
            head.position=P(22,169,Mathf.Sin(time*.34f)*1.6f-3);
            heart.localScale=Vector3.one*(1.21f+.112f*contraction);
            heart.position=P(0,122,2.3f+.45f*Mathf.Sin(time*2));
        }
        // The combat plane uses XZ. Reproject both the actors and their contact effects
        // onto a continuous surface resampled from the original MainAreaTerrain.
        // Shallow raised lips along the edges of each pilgrim road, interrupted
        // by runoff and the transepts. Match the actors to the altered ground.
        public static float Ridge(float x,float z){
            if(z<=-7||z>=50||Mathf.Abs(x)>=46)return 0;
            float lateral=Mathf.Min(Mathf.Abs(x),Mathf.Abs(Mathf.Abs(x)-32));
            float across=Mathf.Min(Mathf.Abs(z),Mathf.Abs(z-42));
            float d=Mathf.Min(lateral,across);
            if(d<1.8f||d>7.6f)return 0;
            float grain=Mathf.PerlinNoise(.28f*x+37,.36f*z+63);
            float bank=Mathf.Clamp01(1-Mathf.Abs(d+1.6f*grain-5.4f)*.47f);
            float blend=Mathf.Min(Mathf.InverseLerp(-7,-1,z),Mathf.InverseLerp(50,46,z));
            blend*=Mathf.InverseLerp(46,41,Mathf.Abs(x));
            return (.075f+.52f*grain)*bank*bank*blend;
        }
        public float Height(float x,float z){
            // Continuous at the three joins. Contact sparks, camera, defenders
            // and incoming attacks all use this same height, including on slopes.
            float side=Mathf.Abs(x);
            if(z< -32&&side<54)return 6*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-32,-48,z));
            if(side<=55||z>27)return TerrainHeight(x,z);
            float span=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-49,-25,z))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,-25,z));
            float level=6+(x<0?8:-6)*span;
            if(side>=67||z< -48)return level;
            return Mathf.Lerp(TerrainHeight(x,z),level,Mathf.SmoothStep(0,1,Mathf.InverseLerp(55,67,side)));
        }
        float TerrainHeight(float x,float z){
            float approach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-10,-4,z));
            if(approach==0)return 0;
            float u=Mathf.Clamp((x+74.5f)*3.413333f,0,511);
            float v=Mathf.Clamp((z+101.7f-101*Mathf.SmoothStep(0,1,Mathf.InverseLerp(34,92,z)))*3.413333f,0,511);
            int i=(int)u+513*(int)v;float a=u-(int)u,b=v-(int)v;
            var h=relief;
            float y=Mathf.Lerp(Mathf.Lerp(h[i],h[i+1],a),Mathf.Lerp(h[i+513],h[i+514],a),b)*.006104f;
            float undulation=(Mathf.PerlinNoise(x*.116f+14,z*.11f+25)-.5f)*.89f+Mathf.Sin(.21f*z+.043f*x)*.39f;
            float spine=Mathf.InverseLerp(48,58,z)*(1-Mathf.InverseLerp(85,93,z));
            return Ridge(x,z)+approach*Mathf.Lerp(undulation+1.7f*y/(y+3),.48f+Mathf.Sin(.19f*z)*.52f,spine);
        }
        public Vector3 Surface(Vector3 p)=>p+Vector3.up*Height(p.x,p.z);
        float Border(float x,float z){
            float d=-1000;
            foreach(var r in ground)
                d=Mathf.Max(d,Mathf.Min(Mathf.Min(x-r.xMin,r.xMax-x),Mathf.Min(z-r.yMin,r.yMax-z)));
            return d;
        }
        void Earth(){
            const int width=210,depth=281;
            const float cell=.6f;
            var vertices=new Vector3[width*depth];var shades=new Color[width*depth];var faces=new List<int>();
            for(int j=0;j<depth;j++)for(int i=0;i<width;i++){
                int k=i+j*width;
                float x=i*cell-63+Random.Range(-.11f,.11f),z=j*cell-40+Random.Range(-.11f,.11f);
                float d=Border(x,z);
                float edge=d+.48f+2.3f*Mathf.PerlinNoise(x*.31f+5,z*.29f+18);
                // Ridge is applied once at runtime when the garden is grafted.
                float y=Height(x,z)-Ridge(x,z)-.037f;
                if(z<-8)y-=Mathf.InverseLerp(-8,-11,z)*.23f;
                if(edge<0)y+=edge*2.75f;
                if(d<-.1f&&z<55)y+=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,3,-d))*5;
                vertices[k]=P(x,z,y);
                float f=Mathf.Clamp01(.36f+.59f*Mathf.PerlinNoise(x*.53f+44,z*.48f+10)+Random.Range(-.13f,.13f));
                shades[k]=new Color(f,f*.89f,f,Mathf.Lerp(.1f,.93f,Mathf.InverseLerp(6,-1,d)));
                if(i==0||j==0||d< -5)continue;
                faces.Add(k-1-width);faces.Add(k-1);faces.Add(k);
                faces.Add(k-1-width);faces.Add(k);faces.Add(k-width);
            }
            var mesh=new Mesh{name="Marrow   /   MainAreaTerrain"};
            mesh.vertices=vertices;mesh.colors=shades;mesh.SetTriangles(faces,0);mesh.RecalculateNormals();
            Show(mesh,old.skin);
        }
        Transform Show(Mesh geo,Material mat){
            var o=new GameObject(geo.name,typeof(MeshFilter),typeof(MeshRenderer));
            o.transform.SetParent(root,false);o.GetComponent<MeshFilter>().sharedMesh=geo;
            var r=o.GetComponent<MeshRenderer>();r.sharedMaterial=mat;
            if(mat==old.shaft)r.shadowCastingMode=ShadowCastingMode.Off;
            return o.transform;
        }
        Transform Relic(string key,float x,float z,float size=1,float yaw=0,float lift=0,float roll=0,float tilt=0){
            var t=old.Place(key,root,Surface(P(x,z,lift)),Vector3.one*size,Quaternion.Euler(tilt,yaw,roll));
            if(key!="Grate"&&key!="Ribs"&&key!="Scab"&&key!="Bush"&&key!="Fern"&&key!="Small"&&size<9)
                blockers.Add(t.GetComponent<Renderer>());
            return t;
        }
        readonly List<Vector3> shafts=new();
        readonly List<Color> tints=new();
        readonly List<Vector2> uv=new();
        readonly List<int> indices=new();
        void Mist(Vector3 p,Vector3 right,Vector3 up,Color color,bool round=false){
            color.a=round?1:0;
            int i=shafts.Count;
            shafts.Add(p-right-up);shafts.Add(p-right+up);shafts.Add(p+right+up);shafts.Add(p+right-up);
            uv.Add(Vector2.zero);uv.Add(Vector2.up);uv.Add(Vector2.one);uv.Add(Vector2.right);
            for(int j=0;j<4;j++)tints.Add(color);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }
        void Radiance(Vector3 p,Color c,float size){
            for(int j=0;j<3;j++)Mist(p,Quaternion.Euler(0,j*60,0)*Vector3.right*size,Vector3.up*size,c*.29f,true);
        }
        void Rays(float x,float z,float height,Color color){
            var p=Surface(P(x,z));var axis=new Vector3(-1.3f,height*.54f,.44f);
            for(int j=0;j<10;j++){
                float r=Random.Range(.4f,2.8f);
                Mist(p+axis+P(Random.Range(-3f,3f),Random.Range(-2f,2f),-1),
                    Quaternion.Euler(0,j*37,0)*Vector3.right*r,axis*1.13f,color*Random.Range(.08f,.46f));
            }
            Radiance(p+Vector3.up*.8f,color*.31f,3.4f);
        }
        void FinishAir(){
            var mesh=new Mesh{name="Dust and furnace light"};
            mesh.SetVertices(shafts);mesh.SetUVs(0,uv);mesh.SetColors(tints);mesh.SetTriangles(indices,0);
            Show(mesh,old.shaft);shafts.Clear();uv.Clear();tints.Clear();indices.Clear();
        }
        void Gate(int id,float x,float z,float size=1){
            var p=Surface(P(x,z,-.15f));var t=Relic("Cleanser",x,z,size,0,-.15f);
            var disc=new Mesh{name="Golden threshold"};
            const int count=80;
            var points=new Vector3[count+2];var tex=new Vector2[count+2];var tris=new int[count*3];
            tex[0]=Vector2.one*.5f;
            for(int j=0;j<=count;j++){
                var d=Quaternion.Euler(0,0,j*360f/count)*Vector3.right;
                points[j+1]=d*3.54f*size;tex[j+1]=new Vector2(d.x,d.y)*.5f+tex[0];
                if(j==count)continue;
                tris[j*3]=0;tris[j*3+1]=j+1;tris[j*3+2]=j+2;
            }
            disc.vertices=points;disc.uv=tex;disc.triangles=tris;disc.RecalculateNormals();
            var portal=Show(disc,old.portal);portal.position=p+P(0,-.18f,3.02f)*size;
            doors[id]=portal.gameObject;
            for(int i=0;i<30;i++){
                float a=i*.2094f;
                var at=portal.position+P(Mathf.Sin(a)*3.94f,0,Mathf.Cos(a)*3.94f)*size;
                if(at.y>p.y+.12f)Radiance(at,honey*.11f,size*2);
            }
            Torch(p+P(0,-2,2),honey,17);
        }
        void Torch(Vector3 p,Color c,float power=7){
            var o=new GameObject("Lumen");o.transform.SetParent(root);o.transform.position=p;
            var l=o.AddComponent<Light>();l.type=LightType.Point;l.range=10;l.intensity=power;l.color=c.gamma;
        }
        readonly List<Renderer> blockers=new();
        public void ClearView(Vector3 player,Vector3 eye){
            var ray=new Ray(player,eye-player);
            foreach(var r in blockers){
                if(!r)continue;
                var b=r.bounds;
                b.Expand(.85f);
                bool hide=b.IntersectRay(ray,out float d)&&d<Vector3.Distance(player,eye);
                r.shadowCastingMode=hide?ShadowCastingMode.ShadowsOnly:ShadowCastingMode.On;
            }
            foreach(var g in doors){
                if(!g.activeSelf)continue;
                var r=g.GetComponent<Renderer>();
                r.shadowCastingMode=r.bounds.IntersectRay(ray,out float d)&&d<Vector3.Distance(player,eye)?ShadowCastingMode.ShadowsOnly:ShadowCastingMode.On;
            }
        }
        public void RestoreSeals(int mask){
            for(int i=0;i<doors.Length;i++)doors[i].SetActive((mask&(1<<i))==0);
        }
        public void Open(int id){doors[id].SetActive(false);}
        public bool Closed(int id)=>doors[id].activeSelf;
        public static readonly Vector3[] Seals={P(-32,28),P(32,28),P(0,23),P(0,51)};
        public void OpenGarden(){
            ground.Add(new Rect(-13f,29.8f,10f,4.4f));
            ground.Add(new Rect(-20f,27.8f,9f,6.6f));
        }
        public void AddPassage(Rect area)=>ground.Add(area);
        public void AddOccluder(Renderer r)=>blockers.Add(r);
        public bool Walk(Vector3 p,float margin=.43f)
        {
            foreach(Rect g in ground){
                if(p.x<g.xMin+margin||p.x>g.xMax-margin||p.z<g.yMin+margin||p.z>g.yMax-margin)continue;
                for(int i=0;i<4;i++)
                    if(Closed(i)&&Mathf.Abs(p.x-Seals[i].x)<7&&Mathf.Abs(p.z-Seals[i].z)<.68f+margin)return false;
                return true;
            }
            return false;
        }
        public Vector3 Move(Vector3 p,Vector3 delta)
        {
            int count=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.32f)); delta/=count;
            for(int i=0;i<count;i++){
                if(Walk(p+Vector3.right*delta.x))p.x+=delta.x;
                if(Walk(p+Vector3.forward*delta.z))p.z+=delta.z;
            }
            return p;
        }


        void Growth(float x,float z,float h){
            var p=Surface(P(x,z,-.1f));
            Relic("Thorn",x,z,h/5.6f,Random.Range(0,360),-.15f,Random.Range(-9f,9f));
            var node=p+P(0,0,h*.41f);
            Radiance(node,violet,1.9f);
            for(int j=0;j<6;j++){
                float theta=j*1.047f;
                var a=p+P(Mathf.Cos(theta)*.65f,Mathf.Sin(theta)*.65f,0);
                m.Spire(a,node,.098f,.018f,Ink("7D14BB",true),4);
            }
        }
        void Marrow(float x,float z,float size){
            var at=Surface(P(x,z));
            for(int i=0;i<5;i++){
                var v=Random.insideUnitCircle*size;
                Relic("Shard",x+v.x,z+v.y,size*Random.Range(.52f,1.58f),Random.Range(0,360),-.29f*size,Random.Range(-27f,27f));
            }
            Radiance(at+Vector3.up*size*.7f,violet*.56f,size*2.7f);
        }
        void Wire(Vector3 a,Vector3 b,float sag,float width,Color c){
            var prev=a;
            for(int j=1;j<=14;j++){
                float t=j/14f;
                var p=Vector3.Lerp(a,b,t)-Vector3.up*(sag*4*t*(1-t));
                m.Spire(prev,p,width,width,c,7);prev=p;
            }
        }
        void Habitat(){
            // Shape the border of the same navigable loop with an irregular cross section.
            for(int i=0;i<330;i++){
                float x=Random.Range(-61f,61f),z=Random.Range(-32f,55f);
                if(Border(x,z)>-2.8f){i--;continue;}
                float h=Random.Range(1.18f,4.8f);
                foreach(var seal in Seals)if(Mathf.Abs(x-seal.x)<15&&Mathf.Abs(z-seal.z)<10)h*=.46f;
                var cliff=Relic(i%4==0?"StoneB":"Boulder",x,z,h,Random.Range(0,360),-h*.72f,Random.Range(-12f,12f));
                cliff.localScale=Vector3.Scale(cliff.localScale,new Vector3(.85f,Random.Range(.8f,1.97f),.98f));
            }
            for(int j=0;j<540;j++){
                float z=Random.Range(-12f,48f),x=Random.Range(-56f,56f);
                float d=Border(x,z);
                if(d<-.5f||d>4.6f){j--;continue;}
                float size=Random.Range(.3f,1.54f)*(d>1.8f?.44f:1);
                if(j%6==1)Relic("Scab",x,z,size*.74f,Random.Range(0,360),-.06f,Random.Range(-9f,9f));
                else if(j%7==2)Relic("Fern",x,z,size*.67f,Random.Range(0,360));
                else if(j%5==3)Relic("Bush",x,z,size*.76f,Random.Range(0,360));
                else Relic(j%3==0?"Stone":"Small",x,z,size,Random.Range(0,360),-.15f*size,Random.Range(-20f,20f));
                if(j%4!=0)continue;
                for(int k=0;k<32;k++){
                    var p=Surface(P(x+Random.Range(-.9f,.9f),z+Random.Range(-.91f,.91f),-.03f));
                    float h=size*Random.Range(.2f,.91f);
                    var c=k%9==0?Ink(x>20?"EE1640":"E3138C",true):Ink(k%2==1?"B10758":"6A0647");
                    m.Spire(p,p+P(-.08f,.092f,h),.069f,0,c,3);
                }
            }
            m.Finish("Bloodgrass");
            for(int j=0;j<36;j++){
                float z=Random.Range(-8f,49f),x=Random.Range(-49f,49f);
                if(Border(x,z)>-.5f){j--;continue;}
                var p=P(x,z,Random.Range(13,22));
                var q=p+P(Random.Range(-7,8),Random.Range(-15,16),Random.Range(-1,11));
                Wire(p,q,Random.Range(3f,7f),Random.Range(.15f,.48f),iron);
                m.Spire(p,p+P(0,0,35),Random.Range(1,3),.67f,dark,9);
                m.Spire(p,p-P(0,0,4),.68f,0,j%4==0?violet:slate);
            }
            m.Finish("Severed nerves");
        }
        void Build(){
            void Land(float x,float z,float w,float d)=>ground.Add(new Rect(x-w*.5f,z-d*.5f,w,d));
            Land(0,-22,10,25);Land(0,0,30,30);Land(0,25,10,26);
            Land(0,42,78,14);Land(0,71,12,50);Land(0,106,34,32);
            for(int i=0;i<2;i++){
                int s=i==0?-1:1;
                Land(18*s,0,14,10);Land(32*s,11,24,32);Land(32*s,31,10,14);Land(49*s,12,16,8);
            }
            Earth();Habitat();
            // Face the recovered service corridor down the new nave. Its floor is an open grille.
            Relic("Ribs",0,-20,.86f,0,-2.34f);
            var grate=Relic("Grate",0,-20,.86f,0,-.12f);grate.localScale=new Vector3(1.14f,.86f,.86f);
            Relic("Joint",4,-9,1.2f,40,.9f,31);
            Relic("Lamp",-4,-13,.55f,80,6.35f,37);
            Relic("Relic",-8.6f,-4,1.75f,2,3.1f,-19);
            Relic("Turret",17,7,1.18f,23,5,-9);
            Relic("Walker",16,18,.93f,-67,.54f,12);
            Relic("Lung",-13,15,1.57f,68,-4,-14);
            Relic("Husk",6.1f,-3.5f,.85f,137,-.1f);
            Relic("Buttress",-11,7,1.5f,22,-2,27);
            Relic("Knuckle",12,-5,1.75f,-99,0,12);
            Growth(-6.1f,-3,4.7f);Growth(8.7f,6,3.5f);Growth(-9,12,8);
            Marrow(-12,4,.94f);Marrow(10.2f,-5.4f,1.33f);
            for(int j=0;j<9;j++){
                float x=Random.Range(-8,10),z=Random.Range(-6,12);
                if(Mathf.Abs(x)>3)Relic("Scab",x,z,Random.Range(.74f,1.64f),Random.Range(0,360),-.08f,Random.Range(-7,7));
            }
            Torch(P(-6,-3,2),violet,13);Torch(P(5,3,4),red,14);
            Rays(-4,8,22,honey);Rays(5,12,19,violet);Rays(3,26,26,honey);
            Radiance(P(-7,14,5),violet*.57f,12);
            // A cooling orchard overgrows the buried shoulder. Broken ribs carry its electrical sap.
            for(int j=0;j<20;j++){
                float x=j%2==0?-42f:-22;
                float z=Random.Range(-4f,26f);
                if(z<4&&x> -29||Mathf.Abs(z-12)<4&&x< -32)continue;
                Growth(x+Random.Range(-1f,1f),z,Random.Range(5f,12f));
                if(j%3==0)Marrow(x,z+1,.84f);
            }
            Relic("Ribs",-49,12,.54f,90,-1.9f,12);
            Relic("Lung",-39,24,1.34f,27,-8,23);
            Relic("Icon",-24,19,1.8f,-18,-.68f,-14);
            Growth(-36.6f,20,11);Growth(-27.2f,23,6);Growth(-39,2,7);
            Marrow(-38,5,1.4f);Marrow(-26,17,1.68f);
            Rays(-32,18,19,violet);Rays(-42,7,23,cyan);
            Torch(P(-37,7,4),cyan,21);Torch(P(-30,19,2),violet,18);
            // In the red lung the plating has ruptured. The far valve hangs from torn ducts.
            Relic("Walker",39,22,.83f,147,5,-12);
            Relic("Ribs",46,21,1.04f,52,2,18,40);
            Relic("Turret",29,-9,.95f,-13,1,-22);
            Relic("Husk",25,6,1.36f,-26,-.23f);
            for(int j=0;j<8;j++){
                float z=j*4.3f-5;float x=j%2==0?44:20;
                if(x<24&&Mathf.Abs(z)<6||x>38&&Mathf.Abs(z-12)<4)continue;
                Relic("Lung",x,z,.84f,12*j,-4,j%2==0?-8:9);
                Relic("Joint",x+(x>32?-3:3),z,1.3f,64,1,37);
                Wire(P(x,z,12),P(32,17,17),5,.24f,red);
                Rays(x,z,21,red);
            }
            for(int j=0;j<5;j++)Relic("Scab",28+j*1.6f,8+j*.28f,1.3f,-63,-.06f,j*1.5f);
            Marrow(41,23,1.33f);Growth(39.8f,3,5.2f);Growth(23,13,4.8f);
            Rays(30,19,24,honey);Torch(P(30,5,3),red,22);Torch(P(35,17,3),honey,14);
            for(int i=0;i<2;i++){
                int s=i==0?-1:1;
                shrines[i]=Model("Reliquary",Surface(P(s*32,19)),1.1f,0,i==0?"Mint":"Blood");
                shrines[i+2]=Model("Reliquary",Surface(P(s*54,12)),1,-90*s,"Light");
                Relic("Husk",s*55,10,1.23f,55*s,-.1f,12);
                Relic("Relic",s*55,15,.94f,125*s,.47f,-24);
                Gate(i,s*32,28,1.02f);
                Relic("Knuckle",s*17,-5,1.24f,37*s,0,16);
                Relic("Joint",s*17,5,1.48f,71*s,.08f,-21);
                Marrow(s*17,4.7f,.86f);
                Torch(P(s*17,3,2),violet);
            }
            shrines[4]=Model("Reliquary",Surface(P(0,-30)),1,180,"Light");
            Gate(2,0,23,1.08f);Gate(3,0,51,1.22f);
            Relic("Grate",19,42,.91f,90,.08f,0,-1);
            Relic("Lung",-18,34,1.36f,0,-7,13);
            Relic("Lung",22,51,2.1f,0,-12,-7);
            Relic("Turret",-26,53,1.4f,41,0,23);
            Relic("Relic",-12,46,2.6f,26,3,-52);
            Growth(-2,35,6);Growth(-24,38,6);Growth(26,47,7);
            Marrow(8,37,1.45f);Marrow(-15,46.5f,1.72f);
            Rays(-8,43,29,honey);Rays(18,40,20,red);
            // The spine is open to the sky. Its split vertebrae expose a row of bundled cables.
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<6;j++){
                    float z=54+j*6.8f+(s<0?2:0);
                    var anchor=P(s*(11+j*.55f),z,-15);
                    var hinge=P(s*Random.Range(22f,31f),z+3,Random.Range(-7,-2));
                    var tip=hinge+P(-s*Random.Range(2f,8f),Random.Range(1,6),Random.Range(5,9));
                    m.Spire(anchor,hinge,3.9f,2.47f,iron,8);m.Spire(hinge,tip,2.55f,.13f,slate,7);
                    Relic("Joint",hinge.x,z+3,1.65f,33*s,hinge.y-1.8f,-23*s);
                    Wire(hinge,P(s*6,z-1,-1),4,.3f,iron);
                    Wire(hinge+Vector3.up,P(s*6,z-1,-1),4,.095f,j%2==0?violet:red);
                    if(j%2==0)Relic("Scab",s*3.2f,z,1.69f,j*58,.09f,s*6);
                    if(s<0||j%2==0)Marrow(s*5.7f,z,Random.Range(.36f,1.14f));
                }
                for(int j=0;j<35;j++){
                    var p=P(s*Random.Range(33,146),Random.Range(32,241),Random.Range(-75,-28));
                    m.Spire(p,p+Vector3.up*Random.Range(8,64),Random.Range(5,13),Random.Range(.14f,4f),iron,6);
                    if(j%3==1)Relic("Turret",p.x,p.z,2.1f,j*81,p.y+23,j*11);
                }
                for(int j=0;j<4;j++){
                    var p=P(s*Random.Range(19,24),93+8*j);
                    Relic("Lung",p.x,p.z,1.32f,j*66,-23,-s*Random.Range(3,21));
                    Wire(p+Vector3.up*5,P(s*3,122,6),5,.38f,iron);
                    Marrow(s*15,92+j*8,Random.Range(1f,2f));
                }
            }
            m.Finish("Open sternum");
            head=Model("Spine",P(22,169),1.47f,17,"Light");
            heart=Model("Heart",P(0,122),1.22f,0,"Blood");
            Relic("Walker",-36,143,2.85f,-26,-17,18);
            Relic("Ribs",-6,137,1.07f,0,-8,-19);
            for(int j=0;j<9;j++){
                float z=Random.Range(94,119),x=Random.Range(-14,15);
                Relic("Scab",x,z,Random.Range(1.04f,2.4f),j*59,-.12f);
            }
            Torch(P(0,114,4),red,22);Rays(0,120,29,red);Radiance(P(0,120,7),red*.4f,10);
            FinishAir();
        }
    }
}
