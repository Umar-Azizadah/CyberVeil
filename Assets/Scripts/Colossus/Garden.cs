using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static CyberVeil.Colossus.Masonry;

namespace CyberVeil.Colossus
{
    // A ruptured irrigation line feeds a bed of blood orchids. The foreground
    // stays open along Z 32 for the knight, the injured keeper and its attendant.
    internal sealed class Garden
    {
        readonly Cathedral city;
        readonly Transform root, lens;
        readonly Dictionary<string,MeshFilter> stock = new();
        readonly List<Renderer> walls = new();
        readonly List<Object> owned = new();
        readonly Material marrow, metal, blood;
        readonly Transform[] drips = new Transform[8];
        readonly Transform[] flowers = new Transform[14];
        readonly Light lamp;
        readonly Vector3 wound;
        readonly float seep;
        float mercy, hunger;
        static readonly int Tint = Shader.PropertyToID("_BaseColor");

        public Garden(Cathedral city, Shader lit, Shader unlit)
        {
            this.city = city;
            lens = Camera.main.transform;
            root = new GameObject("Forgotten Garden   /   the leaking valve").transform;
            var site = city.heart.root;
            MeshFilter floor = null;
            foreach (var f in site.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!f.sharedMesh) continue;
                string key = f.sharedMesh.name;
                if (key.StartsWith("Marrow   /")) floor = f;
                stock.TryAdd(key,f);
                // Match the original five basalt / pressure vessel instances. Never
                // touch nearby decoration or any changes saved to the scene on disk.
                var p = f.transform.position;
                bool At(float x,float z) => Abs(p.x-x)<.08f && Abs(p.z-z)<.08f;
                if ((key=="StoneB" && (At(-9.13f,29.72f)||At(-14.36f,29.13f))) ||
                    (key=="Boulder" && (At(-16.31f,27.14f)||At(-21.07f,31.72f))) ||
                    (key=="Lung" && At(-18,34))) f.gameObject.SetActive(false);
            }
            marrow = MaterialFor(Resources.Load<Shader>("Veymar"),"Stem and vein",Color.white);
            metal = MaterialFor(lit,"Torn silver",new Color(.64f,.55f,.73f));
            metal.SetFloat("_Metallic",.65f);
            metal.SetFloat("_Smoothness",.61f);
            blood = MaterialFor(unlit,"Veymar's sap",new Color(3,.03f,.37f));
            Graft(floor);
            Backdrop();

            wound = Surface(-17.75f,33.12f,4.1f);
            seep = wound.y - 4;
            Irrigation();
            lamp = LightAt(wound+up*.2f+right*.64f, new Color(1,.04f,.19f),13);
            LightAt(Surface(-6.8f,30.5f,2.7f),new Color(.55f,.07f,1),10);
            LightAt(Surface(-14.8f,28.4f,3.8f),new Color(.78f,.19f,1),15);

            // One shared silhouette, with the bud contracting before it falls.
            var bud = new Masonry(blood,root);
            bud.Spire(up*.87f,zero,.01f,.39f,Color.white,7);
            bud.Spire(zero,down*.36f,.39f,0,Color.white,7);
            var first=Finish(bud,"Sap");
            drips[0]=first.transform;
            var drop=first.GetComponent<MeshFilter>().sharedMesh;
            for(int i=1;i<drips.Length;i++) drips[i]=Part("Sap",drop,blood);
            Plant();
            stock.Clear();
            Tick(new Vector3(0,0,32),0,0);
        }

        Vector3 Surface(float x,float z,float h=0) => city.Surface(new Vector3(x,h,z));

        Material MaterialFor(Shader shader,string name,Color tint)
        {
            var m=new Material(shader){name=name};
            if(m.HasProperty(Tint)) m.SetColor(Tint,tint);
            owned.Add(m);
            return m;
        }

        Light LightAt(Vector3 p,Color c,float intensity)
        {
            var light = new GameObject("Sap light").AddComponent<Light>();
            light.transform.SetParent(root,false);
            light.transform.position=p;
            light.type=LightType.Point;
            light.color=c;light.intensity=intensity;light.range=7;
            return light;
        }

        Transform Part(string name,Mesh mesh,Material mat)
        {
            var o = new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            o.transform.SetParent(root,false);
            o.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=o.GetComponent<MeshRenderer>();
            r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;
            return o.transform;
        }

        GameObject Finish(Masonry m,string name)
        {
            var o=m.Finish(name);
            owned.Add(o.GetComponent<MeshFilter>().sharedMesh);
            return o;
        }

        // The original border is a raised mesh. Lower it only beneath the
        // passage, then cover its missing triangles with the same terrain skin.
        void Graft(MeshFilter floor)
        {
            if (!floor) throw new System.InvalidOperationException("Missing MainAreaTerrain");
            if(floor.sharedMesh.isReadable)
            {
                var patch=Object.Instantiate(floor.sharedMesh);
                owned.Add(patch);
                var pts=patch.vertices;
                for(int i=0;i<pts.Length;i++)
                {
                    var p=pts[i];
                    if(p.x< -21||p.x> -4.5f||p.z<27.2f||p.z>34.9f){
                        pts[i].y+=Cathedral.Ridge(p.x,p.z);
                        continue;
                    }
                    pts[i].y=Min(p.y,city.Height(p.x,p.z)-.17f);
                }
                patch.vertices=pts;
                patch.RecalculateNormals();
                floor.sharedMesh=patch;
            }
            const int nx=65,nz=33;
            var land=new Mesh{name="Scar tissue"};
            var points=new Vector3[nx*nz];
            var tint=new Color[nx*nz];
            int[] triangles=new int[6*(nx-1)*(nz-1)];
            int k=0;
            for(int j=0;j<nz;j++)for(int i=0;i<nx;i++)
            {
                float x=Lerp(-21.8f,-3.4f,i/(nx-1f));
                float z=Lerp(26.35f,35.85f,j/(nz-1f));
                int n=i+j*nx;
                float edge=Min(Min(i,nx-i-1),Min(j,nz-j-1));
                float noise=PerlinNoise(x*.75f,z*.75f);
                points[n]=Surface(x,z,-.006f-.48f*Clamp01(1-edge*.39f));
                tint[n]=new Color(.46f+noise*.54f,.34f,.78f,.6f+noise*.34f);
                if(i==0||j==0)continue;
                triangles[k++]=n-1-nx;triangles[k++]=n-1;triangles[k++]=n;
                triangles[k++]=n-1-nx;triangles[k++]=n;triangles[k++]=n-nx;
            }
            land.vertices=points;land.colors=tint;land.triangles=triangles;land.RecalculateNormals();
            owned.Add(land);
            Part(land.name,land,floor.GetComponent<Renderer>().sharedMaterial);
        }

        // Keep shared mesh and materials, including the developer's scene overrides.
        void Relic(string key,float x,float z,Vector3 dimensions,float yaw,float sink=0,float lean=0)
        {
            if(!stock.TryGetValue(key,out var source))return;
            var o=new GameObject(key,typeof(MeshFilter),typeof(MeshRenderer));
            o.transform.SetParent(root,false);
            o.transform.SetPositionAndRotation(Surface(x,z,sink),Quaternion.Euler(0,yaw,lean));
            o.transform.localScale=dimensions;
            o.GetComponent<MeshFilter>().sharedMesh=source.sharedMesh;
            var r=o.GetComponent<Renderer>();
            r.sharedMaterials=source.GetComponent<Renderer>().sharedMaterials;
            if(r.bounds.size.y>1.35f)walls.Add(r);
        }

        void Backdrop()
        {
            // Re-site the dismantled lung on the blind end of the garden.
            Relic("Lung",-23.8f,31,one*.91f,37,-4,6);
            Relic("Boulder",-22.9f,26.9f,new Vector3(1.2f,2.7f,1.4f),86,-3,7);
            Relic("Boulder",-15.6f,24.1f,new Vector3(2.24f,2.53f,1.34f),3,-4,8);
            Relic("StoneB",-8.6f,27.1f,new Vector3(1.2f,1.76f,.78f),0,-1,13);
            Relic("Husk",-10,29.4f,one*.71f,46,-.49f,18);
            Relic("Joint",-6.3f,29.2f,one*.72f,-18,-.45f,-14);
            Relic("Knuckle",-9.9f,34.7f,one*.58f,168,-.48f,23);
            for(int i=0;i<7;i++)
                Relic("StoneB",-19.6f+i*2.13f,34.74f,
                    new Vector3(.83f,.72f+.35f*Sin(i*1.63f),.18f),3*Sin(i),-.63f,9*Cos(i));
            Relic("Thorn",-19.6f,29.7f,one*1.6f,37,-.32f,-9);
            Relic("Thorn",-12.9f,34.47f,one*.84f,177,-.49f,12);
            Relic("Thorn",-6.15f,29.37f,one*.94f,46,-.23f,18);
            Relic("Buttress",-18.83f,28.33f,one*.67f,61,-1,-21);
            Relic("Joint",-19.53f,32.71f,one*1.42f,94,.15f,-9);
            Relic("Knuckle",-17.98f,33.44f,one*.79f,34,3.72f,-21);
        }

        static void Vine(Masonry m,Vector3 a,Vector3 b,Vector3 c,float radius,Color color)
        {
            var prev=a;
            for(int i=1;i<=12;i++)
            {
                float u=i/12f;
                var p=LerpPoint(a,b,c,u);
                m.Spire(prev,p,radius,radius,color,6);
                prev=p;
            }
        }

        static Vector3 LerpPoint(Vector3 a,Vector3 b,Vector3 c,float u)
            => a*((1-u)*(1-u))+b*(2*(1-u)*u)+c*(u*u);

        void Irrigation()
        {
            var m=new Masonry(marrow,root);
            var dark=Ink("35152D");
            var glow=Ink("FF0746",true);
            for(int i=0;i<5;i++)
            {
                var end=wound+new Vector3(.19f*Sin(i*7),.08f*i,.16f*Cos(i*8));
                var start=Surface(-21+i*.33f,29-.35f*i,8+i*.71f);
                var elbow=Surface(-17+i*.32f,33.5f,9-.34f*i);
                Vine(m,start,elbow,end,.14f+.055f*Sin(3*i),i==1?glow:dark);
            }
            for(int i=0;i<4;i++)
            {
                var a=Surface(-20,27.9f,4+i*.42f);
                var b=Surface(-8,27.5f,1+i);
                var c=Surface(-7.3f,34.5f,6+i*.59f);
                Vine(m,a,b,c,.083f+i*.033f,i==0?Ink("A733FE",true):dark);
            }
            for(int i=0;i<8;i++)
            {
                float f=i/7f;
                var a=Surface(-19,34.3f,1.4f+Sin(i)*.45f);
                var b=Surface(-15.8f,34.8f,3*f);
                var c=Surface(-11,34.58f,.2f+.6f*f);
                Vine(m,a,b,c,.08f,i==1?glow:dark);
            }
            Finish(m,"The last irrigation lines");
            var collar=new Masonry(metal,root);
            for(int i=0;i<9;i++)
            {
                var a=Quaternion.Euler(0,i*40,0)*forward;
                collar.Spire(wound+a*.58f+up*.88f,wound+a*.33f-up*(.14f*Sin(i)),.135f,.087f,Ink("FFFFFF"));
            }
            Finish(collar,"Ruptured nozzle");
        }

        // One detailed sculpt for the entire bed. Seven ridged petals taper
        // into silver tips, with a second set partially folded round the heart.
        Mesh Orchid()
        {
            var points=new List<Vector3>();
            var colors=new List<Color>();
            var triangles=new List<int>();
            for(int i=0;i<14;i++)
            {
                bool inside=i>=7;
                var axis=Quaternion.Euler(0,i*360f/7+(inside?23:0),0);
                float size=(inside?.62f:1f)*(1+.13f*Sin(i*11));
                for(int j=0;j<=8;j++)
                {
                    float t=j/8f;
                    float radius=size*(inside?.4f*t:.76f*t*t+.12f*t);
                    float h=size*(inside?1.18f*t:.96f*t-.73f*t*t*t);
                    float w=size*(.014f+.21f*Sin(PI*t));
                    var turn=axis*Quaternion.Euler(0,t*t*22,0);
                    for(int k=-1;k<=1;k++)
                    {
                        int index=points.Count;
                        var v=forward*(radius+Abs(k)*w*.15f)+right*(w*k);
                        v.y=h+(k==0?0:.51f*w);
                        points.Add(turn*v);
                        var tint=Color.Lerp(Ink("430D41"),Ink(inside?"FF1364":"AD22DF",true),.18f+.67f*t);
                        if(k==0)tint=Ink(inside?"FF9A57":"F742FF",true);
                        if(j==8)tint=Ink("FFD3F4",true);
                        colors.Add(tint);
                        if(j==0||k==-1)continue;
                        triangles.Add(index-4);triangles.Add(index-1);triangles.Add(index);
                        triangles.Add(index-4);triangles.Add(index);triangles.Add(index-3);
                    }
                }
            }
            var mesh=new Mesh{name="Blood orchid"};
            mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            owned.Add(mesh);
            return mesh;
        }

        void Plant()
        {
            var m=new Masonry(marrow,root);
            var petal=Orchid();
            var rng=new System.Random(331);
            float Rand(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            for(int i=0;i<flowers.Length;i++)
            {
                float x=-4.65f-i*1.11f;
                bool north=i%2==1;
                float z=(north?34.04f:x<-11?28.2f:29.88f)+Rand(-.29f,.24f);
                float height=Rand(.44f,1.16f);
                var foot=Surface(x,z,-.09f);
                var crown=foot+new Vector3(Rand(-.28f,.24f),height,north?-.25f:.21f);
                Vine(m,foot,foot+up*height*.76f,crown,.045f,Ink("712454"));
                flowers[i]=Part("Blood orchid",petal,marrow);
                flowers[i].position=crown;
                Relic(i%3==0?"Bush":"Fern",x+Rand(-.47f,.52f),z+(north?.13f:-.12f),
                      one*Rand(.31f,.81f),Rand(-130,130),-.15f,12);
                if(i%3!=0)Relic("Shard",x+.54f,z,one*Rand(.33f,.93f),Rand(0,360),-.13f,Rand(-27,27));
                for(int j=0;j<15;j++)
                {
                    var p=Surface(x+Rand(-.48f,.49f),z+Rand(-.36f,.45f),-.09f);
                    var tip=p+new Vector3(Rand(-.31f,.32f),Rand(.19f,.62f),Rand(-.22f,.24f));
                    m.Spire(p,tip,.038f,0,j%5==0?Ink("C31577",true):Ink("57143B"),4);
                }
            }
            Finish(m,"Orchid bed");
        }

        // Hide only near obstructions between the orbit camera and the knight.
        // The walkable route remains independent of this presentation detail.
        void Sight(Vector3 pos)
        {
            if(!lens)return;
            var origin=city.Surface(pos)+up*1.13f;
            var span=lens.position-origin;
            var ray=new Ray(origin,span);
            float length=span.magnitude;
            foreach(var r in walls)
            {
                var box=r.bounds;
                box.Expand(.48f);
                r.forceRenderingOff=box.IntersectRay(ray,out float d)&&d<length;
            }
        }

        public void Tick(Vector3 pos,float clock,int choice)
        {
            bool close=pos.z<67&&pos.z> -9&&pos.x<28&&pos.x> -51;
            if(root.gameObject.activeSelf!=close)root.gameObject.SetActive(close);
            if(!close)return;
            Sight(pos);
            float dt=Min(.05f,Time.deltaTime);
            mercy=MoveTowards(mercy,choice==1?1:0,dt*.58f);
            hunger=MoveTowards(hunger,choice==2?1:0,dt*.91f);
            float beat=Pow(Max(0,Sin(clock*4.2f)),6);
            Color sap=Color.Lerp(new Color(2.9f,.019f,.28f),new Color(2.6f,1.18f,.09f),mercy);
            blood.SetColor(Tint,sap*(1+beat*.46f));
            lamp.color=Color.Lerp(new Color(1,.04f,.19f),new Color(1,.54f,.14f),mercy);
            lamp.intensity=(13+beat*4)*(1-.97f*hunger);
            for(int i=0;i<drips.Length;i++)
            {
                float t=Repeat(clock*(.73f+.055f*(i%3))+.261f*i,1);
                float u=Mathf.Lerp(t*t,1-t,mercy);
                var p=wound+new Vector3(.22f*Sin(i*8),0,.16f*Cos(i*2));
                p.y=Mathf.Lerp(wound.y,seep,u);
                drips[i].position=p;
                drips[i].localScale=new Vector3(.13f,.16f+.29f*t,.13f)*(1-hunger);
            }
            for(int i=0;i<flowers.Length;i++)
            {
                float turn=i*117f+Sin(clock+i)*4;
                flowers[i].rotation=Quaternion.Euler(15*Cos(i),turn,10+Sin(clock*1.4f+i)*6+63*hunger);
                float open=.45f+.085f*Cos(i*2)+.06f*beat;
                float width=open*(1+.7f*mercy-.65f*hunger);
                flowers[i].localScale=new Vector3(width,open*(1+.16f*mercy-.8f*hunger),width);
            }
        }

        public void Dispose()
        {
            foreach(var item in owned)if(item)Object.Destroy(item);
            if(root)Object.Destroy(root.gameObject);
        }
    }
}
