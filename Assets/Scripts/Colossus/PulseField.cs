using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    // All sparks, sword arcs, air motes and attack telegraphs share one dynamic mesh.
    internal sealed class PulseField
    {
        struct Particle {
            public Vector3 start,velocity,axis;
            public float age,life,width,reach,angle;
            public Color color;
            public bool inward;
        }
        readonly List<Particle> sparks=new(500);
        readonly List<Vector3> pts=new(12000);
        readonly List<Color> colors=new(12000);
        readonly List<int> faces=new(18000);
        readonly Mesh mesh;
        readonly Camera camera;
        readonly Cathedral city;
        readonly Vector3[] lastEdge=new Vector3[2];
        struct Cut { public Vector3 a,b; public float age; public Color tint; }
        readonly List<Cut> cuts=new(96);
        readonly Vector3[] dust=new Vector3[330];
        readonly Color pollen=Masonry.Ink("FFBD69",true);
        // Limit the white contact flash to one target in a cluster.
        Vector3 glint;
        float flashAge=1,flashSize;
        public void Contact(Vector3 origin,bool heavy){
            if(flashAge<.04f)return;
            glint=origin;flashAge=0;flashSize=heavy?1.26f:.76f;
        }
        void Flash(float dt,Vector3 right,Vector3 up){
            if(flashAge>=.122f)return;
            float f=1-flashAge/.122f;
            flashAge+=dt;
            var center=glint-camera.transform.forward*.54f;
            for(int i=0;i<3;i++){
                float a=.33f+i*PI/3;
                var axis=(Cos(a)*right+Sin(a)*up)*(f*flashSize*(i==0?1.22f:.7f));
                var cross=(Sin(a)*right-Cos(a)*up)*(.075f*f);
                Quad(center-axis,center+cross,center+axis,center-cross,new Color(5.5f,2.4f*f,5.7f,1));
            }
        }
        Vector3 launch;
        float blinkAge=1;
        public void Blink(Vector3 origin){ launch=origin;blinkAge=0; }

        // The thin blue toroids in Teleport wash out in bloom. Trace their highlights
        // with the existing HDR trail mesh and leave a few rising filaments behind.
        void BlinkHighlights(float dt,Vector3 right){
            if(blinkAge>.39f)return;
            blinkAge+=dt;
            float crest=Clamp01(1-Abs(blinkAge-.117f)/.1f);
            if(crest>0){
                var spark=new Color(2.8f,3.3f,5.2f,1);
                for(int j=0;j<5;j++){
                    float turn=j*2.4f+blinkAge*19;
                    var axis=new Vector3(Cos(turn),0,Sin(turn));
                    float height=.085f+j*.113f+blinkAge*1.6f;
                    float radius=(.4f+j*.114f)*(.66f+.34f*crest);
                    Ring(launch+Vector3.up*height,radius,.052f*crest,spark,axis,360,.064f);
                }
            }
            for(int i=0;i<18;i++){
                float t=(blinkAge-.087f-.014f*(i%7))/.21f;
                if(t<=0||t>=1)continue;
                float a=i*2.4f, f=Sin(t*PI);
                var p=launch+new Vector3(Cos(a),0,Sin(a))*(.48f+.1f*(i%5))+Vector3.up*(.13f+t*(.4f+.12f*(i%4)));
                var h=Vector3.up*(.22f*f);var w=right*(.022f*f);
                Quad(p-h,p+w,p+h,p-w,new Color(.06f,.21f,3,1));
            }
        }
        public PulseField(Shader surface,Camera camera,Cathedral city){
            this.city=city;
            this.camera=camera;
            var o=new GameObject("Lifeblood",typeof(MeshFilter),typeof(MeshRenderer));
            mesh=new Mesh { name="Sparks", indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.MarkDynamic();o.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=o.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=new Material(surface);
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            for(int i=0;i<dust.Length;i++)dust[i]=Random.insideUnitSphere*18;
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color col){
            int n=pts.Count;pts.Add(a);pts.Add(b);pts.Add(c);pts.Add(d);
            colors.Add(col);colors.Add(col);colors.Add(col);colors.Add(col);
            faces.Add(n);faces.Add(n+1);faces.Add(n+2);faces.Add(n+2);faces.Add(n+3);faces.Add(n);
        }
        public void Spray(Vector3 p,Color color,int count=28,float speed=8){
            for(int j=0;j<count;j++)sparks.Add(new Particle{
                start=p,velocity=(Random.insideUnitSphere+Vector3.up*.55f)*speed,life=Random.Range(.16f,.54f),
                width=Random.Range(.014f,.069f),color=color});
        }
        public void Wave(Vector3 p,float radius,Color color,float life=.38f,float width=.15f,Vector3 axis=default,float arc=360,bool inward=false){
            sparks.Add(new Particle{start=p,reach=radius,width=width,life=life,color=color,axis=axis,angle=arc,inward=inward});
        }
        public void Blades(Vector3 right,Vector3 left,float swing,int move,bool surge,float dt){
            for(int i=0;i<2;i++){
                var p=i==0?right:left;
                p.y-=city.Height(p.x,p.z);
                if((move==i||move==2)&&swing>.22f&&swing<.74f&&(lastEdge[i]-p).sqrMagnitude<10)
                    cuts.Add(new Cut{a=lastEdge[i],b=p,tint=Masonry.Ink(surge?"F79CFF":"F012FF",true)});
                lastEdge[i]=p;
            }
            for(int j=cuts.Count-1;j>=0;j--){
                var trail=cuts[j];trail.age+=dt;
                if(trail.age>.145f){cuts.RemoveAt(j);continue;}
                cuts[j]=trail;
                float f=1-trail.age/.145f;
                var normal=Vector3.Cross(trail.b-trail.a,camera.transform.forward).normalized*(.145f*f);
                Quad(trail.a-normal,trail.a+normal,trail.b+normal,trail.b-normal,trail.tint);
            }
        }
        public void Strand(Vector3 start,Vector3 end,Color color,float time){
            Vector3 n=Vector3.Cross((end-start).normalized,camera.transform.forward)*.042f;
            var a=start;
            for(int i=1;i<=18;i++){
                float t=i/18f;
                var b=Vector3.Lerp(start,end,t)+Vector3.up*Sin(t*PI)*(1.32f+Sin(3*time+t*12)*.18f);
                Quad(a-n,a+n,b+n,b-n,color);a=b;
            }
        }
        public void Ring(Vector3 p,float r,float width,Color col,Vector3 axis=default,float angle=360,float slope=0){
            if(axis==default)axis=Vector3.forward;
            Vector3 lateral=Vector3.Cross(Vector3.up,axis)+Vector3.up*slope;
            int steps=Max(4,CeilToInt(angle/5));
            Vector3 last=default,edge=default;
            for(int j=0;j<=steps;j++){
                float t=j/(float)steps,a=(t-.5f)*angle*Deg2Rad;
                Vector3 d=Cos(a)*axis+Sin(a)*lateral;
                var next=p+d*r;
                var outer=next+width*(angle<360?Sin(PI*t):1)*d;
                if(j>0)Quad(last,edge,outer,next,col);
                last=next;edge=outer;
            }
        }
        public void Clear(){pts.Clear();colors.Clear();faces.Clear();}
        public void Render(float dt,float time,Vector3 center){
            var right=camera.transform.right;var up=camera.transform.up;
            BlinkHighlights(dt,right);Flash(dt,right,up);
            for(int j=0;j<dust.Length;j++){
                var v=dust[j];
                var p=center+new Vector3(Mathf.Repeat(v.x-center.x+16,32)-16,Mathf.Repeat(v.y+time*.48f,12),Mathf.Repeat(v.z-center.z+16,32)-16);
                float s=.016f+.013f*Sin(time*2+j);
                Quad(p-right*s,p+up*s*1.8f,p+right*s,p-up*s*1.8f,pollen);
            }
            for(int j=sparks.Count-1;j>=0;j--){
                var b=sparks[j];
                b.age+=dt;
                if(b.age>=b.life){sparks.RemoveAt(j);continue;}
                sparks[j]=b;
                float t=b.age/b.life;
                if(b.reach>0){
                    float r=b.reach*(b.inward?1-t:1-.66f*(1-t)*(1-t));
                    Ring(b.start,r,b.width*(1-t),b.color,b.axis,b.angle,b.angle<360?.31f:0);
                    continue;
                }
                var p=b.start+b.velocity*b.age-Vector3.up*8*b.age*b.age;
                var d=(b.velocity-Vector3.up*16*b.age)*.032f*(1-t);
                var side=Vector3.Cross(camera.transform.forward,d).normalized*b.width*(1-t);
                Quad(p-d,p+side,p+d,p-side,b.color);
            }
            for(int i=0;i<pts.Count;i++)pts[i]=city.Surface(pts[i]);
            mesh.Clear();mesh.SetVertices(pts);mesh.SetColors(colors);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();
        }
    }
}
