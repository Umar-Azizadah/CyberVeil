using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static CyberVeil.Colossus.Masonry;

namespace CyberVeil.Colossus
{
    internal sealed class LungPress
    {
        public static readonly Vector3 Center=new Vector3(32,0,33.5f);
        readonly Transform root;
        readonly Transform[] rams=new Transform[2], ribs=new Transform[6];
        readonly Material alloy;
        readonly Mesh rib, piston, bed;
        bool resting;

        public LungPress(Cathedral city,Shader surface)
        {
            var lung=root=new GameObject("Veymar   /   costal press").transform;
            root.position=city.Surface(Center);
            alloy=new Material(surface){name="Iron lungs"};
            alloy.SetTexture("_BaseMap",Resources.Load<Texture2D>("Rock"));
            var m=new Masonry(alloy,lung);
            var dark=Ink("291F37");var steel=Ink("847993");var pale=Ink("C6BFD7");
            var blood=Ink("EC1639",true);
            // Radial hydraulic rods slide into the two static bearing blocks.
            for(int i=-1;i<=1;i+=2){
                var p=right*(i*5.85f);
                m.Spire(p-up*1.7f,p+up*3.35f,2,1.63f,dark,8);
                m.Spire(p+up*3.35f,p+up*3.8f,1.64f,1.38f,steel,8);
                m.Spire(p+up*3.8f,p+up*4.47f,1.29f,.43f,dark,8);
                m.Spire(p+up*4.47f,p+up*4.79f,.43f,.034f,pale,8);
                for(int j=-1;j<=1;j+=2){
                    var corner=p+forward*(1.52f*j);
                    m.Spire(corner-up*.9f,corner+up*5.7f,.51f,.066f,steel,8);
                    m.Beam(corner-right*(i*.65f),corner-right*(i*.65f)+up*3.4f,.12f,blood);
                }
                m.Spire(p+up*1.46f,p+up*1.46f-right*i,1.54f,1.37f,steel,12);
            }
            bed=Finish(m,"Bearing housings");
            for(int i=0;i<2;i++){
                rams[i]=Node("Valve",lung,zero);
                rams[i].localRotation=Quaternion.Euler(0,i*180,0);
            }
            m=new Masonry(alloy,rams[0]);
            var hub=up*1.46f;
            m.Spire(hub,hub+right*8,.56f,.61f,pale,12);
            m.Spire(hub,hub+right*.74f,1.22f,.87f,dark,10);
            for(int k=0;k<4;k++){
                var a=hub+right*(.28f+k*.94f);
                m.Spire(a,a+right*.22f,1.02f,.96f,steel,12);
                m.Spire(a+right*.22f,a+right*.32f,.92f,.88f,blood,12);
            }
            for(int k=-1;k<=1;k++){
                var p=hub+forward*(k*.75f);
                float h=1.21f-.16f*Abs(k);
                m.Spire(p-up*h,p+up*h,.411f,.411f,steel,6);
                m.Spire(p+up*h,p+up*(h+.31f),.411f,.045f,pale,6);
                m.Spire(p-up*h,p-up*(h+.23f),.411f,.045f,dark,6);
                m.Beam(p-right*.38f-up*.84f,p-right*.38f+up*.84f,.076f,blood);
                for(int face=-1;face<=1;face+=2){
                    var v=p+forward*(face*.355f);
                    m.Block(v,new Vector3(.25f,1.7f,.067f),dark);
                    m.Block(v+forward*face*.041f,new Vector3(.065f,1.53f,.035f),blood);
                }
            }
            piston=Finish(m,"Knuckle");
            Mirror(piston,rams[1]);

            // Three pairs of vertebrae propagate each breath toward the heart.
            for(int k=0;k<6;k++){
                int sign=(k%2)*2-1;
                ribs[k]=Node("Costal arch",lung,new Vector3(sign*7.2f,-1.5f,(k/2-1)*4.1f));
                ribs[k].localRotation=Quaternion.Euler(0,sign<0?180:0,0);
            }
            m=new Masonry(alloy,ribs[0]);
            Vector3 prev=zero;
            for(int k=1;k<=7;k++){
                float t=k/7f;
                var p=new Vector3(-6.75f*t*t,14.6f*Sin(1.41f*t),.93f*t);
                m.Spire(prev,p,1.25f-.91f*(k-1)/7,.15f+1.11f*(1-t),k%3==0?pale:steel,8);
                m.Beam(prev+forward*.88f,p+forward*.88f,.23f,dark);
                m.Beam(prev+forward*.99f,p+forward*.99f,.082f,blood);
                m.Beam(prev-forward*.88f,p-forward*.88f,.12f,blood);
                prev=p;
            }
            rib=Finish(m,"Veined rib");
            for(int i=1;i<6;i++)Mirror(rib,ribs[i]);
            foreach(var arch in ribs)city.AddOccluder(arch.GetComponentInChildren<MeshRenderer>());

        }
        static Transform Node(string name,Transform parent,Vector3 p)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);t.localPosition=p;
            return t;
        }
        static Mesh Finish(Masonry m,string name)=>m.Finish(name).GetComponent<MeshFilter>().sharedMesh;
        void Mirror(Mesh mesh,Transform parent)
        {
            var t=Node(mesh.name,parent,zero);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=alloy;
        }

        static void Restore(Mesh part)
        {
            var colors=part.colors;
            var blue=Ink("585EFF",true);
            for(int i=0;i<colors.Length;i++)if(colors[i].a>.5f)colors[i]=blue;
            part.colors=colors;
        }
        public void Tick(float time,float squeeze,bool warning,bool vented)
        {
            if(vented&&!resting){
                Restore(rib);Restore(piston);Restore(bed);
                resting=true;
            }
            for(int i=0;i<2;i++){
                int sign=i*2-1;
                float idle=warning?.22f:.08f+.08f*Sin(time*1.72f);
                rams[i].localPosition=right*(-sign*Lerp(4.21f+idle,.34f,squeeze));
            }
            for(int i=0;i<6;i++){
                float breath=Sin(time*(resting?1.2f:1.72f)-i/2*.63f);
                ribs[i].localRotation=Quaternion.Euler(0,i%2==0?180:0,-1.65f+1.6f*breath+2.15f*squeeze);
            }
        }
        public void Dispose()
        {
            // Scene unload can remove this root before the campaign owner.
            if(root)Object.Destroy(root.gameObject);
            Object.Destroy(rib);Object.Destroy(bed);Object.Destroy(piston);
            Object.Destroy(alloy);
        }
    }
}
