using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    // Each joint is a single faceted mesh. UVs select metal/cloth colours from a
    // common palette. The second submesh carries luminous cuts and filaments.
    public sealed partial class BodyRig : MonoBehaviour
    {
        enum Paint { Void, Iron, Steel, Edge, Brass, Gold, Bone, White, Claret, Scarlet, Indigo, Violet, Band, Gem, Glow }
        const Paint D=Paint.Void, I=Paint.Iron, S=Paint.Steel, E=Paint.Edge, B=Paint.Brass, G=Paint.Gold,
            W=Paint.Bone, L=Paint.White, C=Paint.Claret, R=Paint.Scarlet, T=Paint.Indigo, V=Paint.Violet,
            F=Paint.Band, J=Paint.Gem, H=Paint.Glow;

        static readonly int BaseMap=Shader.PropertyToID("_BaseMap"), BaseColor=Shader.PropertyToID("_BaseColor");
        static readonly Dictionary<string,Mesh> Library = new Dictionary<string,Mesh>();
        static Texture2D swatches;
        static int users;
        Material enamel, light;
        Color radiance;
        int kind;
        bool hero, king;
        Transform frame, chest, helm, cloak, weapon, halo;
        readonly Transform[] gait=new Transform[6], arms=new Transform[2], fists=new Transform[2], wings=new Transform[2];
        float clock, offset, reach;
        static readonly int[] Sides={-1,1};
        CyberKnightRig knight;
        internal CyberKnightRig Knight => knight;
        BestiaryRig creature;
        public Vector3 Tip => knight ? knight.Tip : weapon ? weapon.TransformPoint(0,reach,0) : transform.TransformPoint(0,.45f,.6f);
        public Vector3 LeftTip => knight ? knight.LeftTip : Tip;

        internal void React(Vector3 direction,float weight)
        {
            if(creature)creature.React(direction,weight);
        }

        public void Init(int kind, Shader lit, Shader unlit)
        {
            if(frame||knight||creature) return;
            if(kind==0){
                knight=gameObject.AddComponent<CyberKnightRig>();
                knight.Init(lit,unlit);return;
            }
            creature=gameObject.AddComponent<BestiaryRig>();
            creature.Init(kind,lit,unlit);
            if(creature.Ready)return;
            Destroy(creature);creature=null;
            Debug.LogError("Original enemy model unavailable for kind "+kind);
            this.kind=kind;
            users++;
            hero=kind==0;
            king=kind==3;
            offset=transform.position.x*.33f+transform.position.z;
            if(!swatches)
            {
                swatches=new Texture2D(16,1,TextureFormat.RGBA32,false) { name="Heraldry",filterMode=FilterMode.Point };
                var palette=new[] {0x0d0c1b,0x202139,0x454363,0x9293ad,0x9a5728,0xffbf54,0xdbdae4,0xfffdf4,
                    0x710f26,0xf02a30,0x32205d,0x8653d4,0xad1664,0x50bdcb,0xffffff,0xffffff};
                for(int i=0;i<palette.Length;i++) swatches.SetPixel(i,0,new Color32(
                    (byte)(palette[i]>>16),(byte)(palette[i]>>8),(byte)palette[i],255));
                swatches.Apply(false,true);
            }
            enamel=new Material(lit) {name="Inlaid steel",enableInstancing=true};
            enamel.SetTexture(BaseMap,swatches);
            enamel.SetFloat("_Metallic",.22f);
            enamel.SetFloat("_Smoothness",.46f);
            light=new Material(unlit) {name="Life thread",enableInstancing=true};
            radiance=hero?new Color(.11f,2.1f,3.1f):king?new Color(3.1f,.065f,.48f):new Color(3.4f,.31f,.035f);
            frame=new GameObject("Articulation").transform;
            frame.SetParent(transform,false);
            frame.localScale=Vector3.one*(king?2.63f:kind==2?1.29f:1);
            if(kind==1) BuildMite(); else BuildKnight();
            Pose(0,-1,0,0,0,0,false);
        }

        void OnDestroy()
        {
            if(!enamel) return;
            Destroy(enamel); Destroy(light);
            if(--users>0) return;
            foreach(var mesh in Library.Values) Destroy(mesh);
            Library.Clear();
            Destroy(swatches);
        }

        Transform Part(Transform parent,string title,Action<Forge> build)
        {
            string key=kind+" "+title;
            if(!Library.TryGetValue(key,out var mesh)||!mesh)
            {
                var forge=new Forge();
                build(forge);
                mesh=forge.Cast(key);
                Library[key]=mesh;
            }
            var obj=new GameObject(title,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterials=mesh.subMeshCount==1?new[]{enamel}:new[]{enamel,light};
            return obj.transform;
        }

        static Vector3 P(float x,float y,float z=0)=>new Vector3(x,y,z);
        static Quaternion Q(float x,float y,float z)=>Quaternion.Euler(x,y,z);
        sealed class Forge
        {
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> shell=new List<int>(), glow=new List<int>();
            public Mesh Cast(string title)
            {
                var m=new Mesh {name=title};
                m.SetVertices(vertices); m.SetUVs(0,uv);
                m.subMeshCount=glow.Count>0?2:1;
                m.SetTriangles(shell,0);
                if(glow.Count>0)m.SetTriangles(glow,1);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
            void Face(Paint p,Vector3 a,Vector3 b,Vector3 c, Vector3? d=null)
            {
                int i=vertices.Count;
                var t=p==H?glow:shell;
                var u=new Vector2(((int)p+.5f)/16,.5f);
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                uv.Add(u); uv.Add(u); uv.Add(u);
                t.Add(i);t.Add(i+1);t.Add(i+2);
                if(d.HasValue)
                {
                    vertices.Add(d.Value);uv.Add(u);
                    t.Add(i+2);t.Add(i+3);t.Add(i);
                }
            }

            // A cross section is (horizontal radius, elevation, depth radius).
            public void Turn(Paint p,Vector3 at,Quaternion rot,int n,params Vector3[] sections)
            {
                var bottom=at+rot*P(0,sections[0].y);
                var top=at+rot*P(0,sections[sections.Length-1].y);
                Vector3 Corner(Vector3 v,float a)=>at+rot*P(v.x*Sin(a),v.y,v.z*Cos(a));
                for(int i=0;i<n;i++)
                {
                    float a=(i-.5f)*PI*2/n, b=(i+.5f)*PI*2/n;
                    Vector3 left=Corner(sections[0],a),right=Corner(sections[0],b);
                    Face(p,bottom,right,left);
                    for(int j=1;j<sections.Length;j++)
                    {
                        var l=Corner(sections[j],a);var r=Corner(sections[j],b);
                        Face(p,left,right,r,l);
                        left=l;right=r;
                    }
                    Face(p,top,left,right);
                }
            }
            public void Shell(Paint p,Vector3 at,params Vector3[] sections)=>Turn(p,at,Quaternion.identity,10,sections);
            public void Rod(Paint p,Vector3 a,Vector3 b,float r,float s,int n=8)
            {
                Turn(p,a,Quaternion.FromToRotation(Vector3.up,b-a),n,P(r,0,r),P(s,(b-a).magnitude,s));
            }
            public void Disk(Paint p,float x,float y,float z,float radius,float depth=.025f,int n=10)=>
                Rod(p,P(x,y,z-depth*.5f),P(x,y,z+depth*.5f),radius,radius,n);

            // Convex plate, with bevelled borders and a flat or pointed centre.
            public void Plate(Paint p,float z,float thickness,params Vector3[] points)
            {
                var center=Vector3.zero;
                float area=0;
                for(int i=0;i<points.Length;i++)
                {
                    center+=points[i];
                    area+=Vector3.Cross(points[i],points[(i+1)%points.Length]).z;
                }
                center/=points.Length;
                if(area<0) Array.Reverse(points);
                var back=P(0,0,z-thickness*.5f);
                var face=P(0,0,z+thickness*.5f);
                for(int i=0;i<points.Length;i++)
                {
                    var a=points[i];var b=points[(i+1)%points.Length];
                    var l=Vector3.Lerp(a,center,.14f);var r=Vector3.Lerp(b,center,.14f);
                    Face(p,a+back,b+back,b+face,a+face);
                    Face(p,a+face,b+face,r+face+P(0,0,thickness*.16f),l+face+P(0,0,thickness*.16f));
                    Face(p,b+back,a+back,l+back-P(0,0,thickness*.16f),r+back-P(0,0,thickness*.16f));
                    Face(p,center+face+P(0,0,thickness*.16f),l+face+P(0,0,thickness*.16f),r+face+P(0,0,thickness*.16f));
                    Face(p,center+back-P(0,0,thickness*.16f),r+back-P(0,0,thickness*.16f),l+back-P(0,0,thickness*.16f));
                }
            }
            public void Rune(Paint p,float x,float y,float z,float w,float h,float thick=.012f)=>
                Plate(p,z,thick,P(x-w,y),P(x,y+h),P(x+w,y),P(x,y-h));
        }
    }
}
