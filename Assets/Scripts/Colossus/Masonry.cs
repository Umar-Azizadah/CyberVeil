using UnityEngine;
using System.Collections.Generic;
namespace CyberVeil.Colossus
{
    // Bake small, independently culled sections. Vertex alpha marks luminous inlays.
    internal sealed class Masonry
    {
        readonly List<Vector3> pts = new();
        readonly List<Color> tint = new();
        readonly List<int> indices = new();
        readonly Material mat;
        readonly Transform root;
        public Masonry(Material mat, Transform parent) { this.mat=mat;root=parent; }
        public static Color Ink(string hex, bool glow=false)
        {
            ColorUtility.TryParseHtmlString("#"+hex,out var c); c=c.linear;c.a=glow?1:0;return c;
        }
        internal void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
        {
            int n=pts.Count;
            pts.Add(a);pts.Add(b);pts.Add(c);pts.Add(d);
            for(int j=0;j<4;j++)tint.Add(color);
            indices.Add(n);indices.Add(n+1);indices.Add(n+2);
            indices.Add(n);indices.Add(n+2);indices.Add(n+3);
        }
        public void Block(Vector3 p,Vector3 size,Color c,Quaternion rot=default)
        {
            if(rot==default) rot=Quaternion.identity;
            Vector3 x=rot*Vector3.right*size.x*.5f,y=rot*Vector3.up*size.y*.5f,z=rot*Vector3.forward*size.z*.5f;
            Face(p-x+y-z,p-x+y+z,p+x+y+z,p+x+y-z,c);
            Face(p-x-y-z,p+x-y-z,p+x-y+z,p-x-y+z,c);
            Face(p-x-y-z,p-x+y-z,p+x+y-z,p+x-y-z,c);
            Face(p-x-y+z,p+x-y+z,p+x+y+z,p-x+y+z,c);
            Face(p+x-y-z,p+x+y-z,p+x+y+z,p+x-y+z,c);
            Face(p-x-y-z,p-x-y+z,p-x+y+z,p-x+y-z,c);
        }
        public void Beam(Vector3 a,Vector3 b,float wide,Color c)
        {
            var d=b-a;
            Block((a+b)*.5f,new Vector3(wide,wide,d.magnitude),c,Quaternion.FromToRotation(Vector3.forward,d));
        }
        public void Spire(Vector3 a,Vector3 b,float r,float tip,Color c,int sides=6)
        {
            Quaternion q=Quaternion.FromToRotation(Vector3.up,b-a);
            Vector3 edge=q*Vector3.right;
            for(int i=1;i<=sides;i++){
                Vector3 v=q*Quaternion.Euler(0,360f*i/sides,0)*Vector3.right;
                Face(a+edge*r,a+v*r,b+v*tip,b+edge*tip,c);
                edge=v;
            }
        }
        public void Orbit(Vector3 p,float radius,float width,Color c,int steps=72)
        {
            for(int i=0;i<steps;i++){
                float a=i*Mathf.PI*2/steps,b=(i+1)*Mathf.PI*2/steps;
                var d=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                var e=new Vector3(Mathf.Sin(b),0,Mathf.Cos(b));
                Face(p+d*radius,p+d*(radius+width),p+e*(radius+width),p+e*radius,c);
            }
        }
        public GameObject Finish(string name)
        {
            var o=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            o.transform.SetParent(root,false);
            Mesh m=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            m.SetVertices(pts);m.SetColors(tint);m.SetTriangles(indices,0);m.RecalculateNormals();
            o.GetComponent<MeshFilter>().sharedMesh=m;o.GetComponent<MeshRenderer>().sharedMaterial=mat;
            pts.Clear();indices.Clear();tint.Clear();return o;
        }
    }
}
