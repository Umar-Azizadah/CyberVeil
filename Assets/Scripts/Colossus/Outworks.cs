using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static CyberVeil.Colossus.Masonry;

namespace CyberVeil.Colossus
{
    // The southern pressure lines link the three existing memorials without
    // crossing a campaign seal. Only runtime copies of the old banks are cut.
    internal sealed partial class Outworks
    {
        readonly Cathedral city;
        readonly Transform root;
        readonly Masonry m;
        readonly Material plate,air;
        readonly List<Object> owned=new();
        readonly List<Rect> plates=new();
        readonly Dictionary<string,MeshFilter> originals=new();
        readonly Color steel=Ink("59596C"), silver=Ink("C0BACE"), plum=Ink("352940"),
            iron=Ink("221D31"), pewter=Ink("958597"), coal=Ink("100D1D"), brass=Ink("C48654"),
            ice=Ink("6EEFF3",true),azure=Ink("4A82DE",true),teal=Ink("237488"),indigo=Ink("4D448D"),
            ember=Ink("FF541A",true),sun=Ink("FFD479",true),copper=Ink("89462F"),red=Ink("C51D42",true);
        readonly Transform[] channels=new Transform[2],valveGlow=new Transform[3],echoes=new Transform[3];
        readonly Transform[] signals=new Transform[2];
        readonly Vector3[] altar={new(-85,6,12),new(85,6,12),new(0,6,-62)};
        readonly Color[] lights;
        static Vector3 Point(float x,float z,float y=0)=>new(x,y,z);
        Vector3 Ground(float x,float z,float y=0)=>Point(x,z,city.Height(x,z)+y);

        public Outworks(Cathedral city,Shader surface)
        {
            this.city=city;
            root=new GameObject("South pressure lines").transform;
            plate=new Material(surface){name="Salt, cobalt and worn bronze"};
            plate.SetTexture("_BaseMap",Resources.Load<Texture2D>("Rock"));
            owned.Add(plate);
            air=new Material(Resources.Load<Shader>("Corona")){name="Vapour"};
            owned.Add(air);
            lights=new[]{ice,ember,sun};
            m=new Masonry(plate,root);
            CutBanks();
            Roads();
            Starwell();
            Bellows();
            Reservoir();
            FinishLight();
            originals.Clear();
        }

        void CutBanks()
        {
            foreach(var f in city.heart.root.GetComponentsInChildren<MeshFilter>(true)){
                if(!f.sharedMesh)continue;
                string key=f.sharedMesh.name;
                originals.TryAdd(key,f);
                var p=f.transform.position;
                if(key=="Boulder"&&Abs(p.x+60.22f)<.08f&&Abs(p.z-11.39f)<.08f)
                    f.gameObject.SetActive(false);
                if(!key.StartsWith("Marrow   /")||!f.sharedMesh.isReadable)continue;
                var copy=Object.Instantiate(f.sharedMesh);
                owned.Add(copy);
                var verts=copy.vertices;
                for(int i=0;i<verts.Length;i++){
                    var v=verts[i];
                    if(Abs(v.x)>55&&Abs(v.z-12)<4.6f||v.z< -32&&Abs(v.x)<5.75f)
                        verts[i].y=Min(v.y,city.Height(v.x,v.z)-.21f);
                }
                copy.vertices=verts;
                copy.RecalculateNormals();
                f.sharedMesh=copy;
            }
        }

        Transform Finish(string name,bool occludes=false)
        {
            var o=m.Finish(name);
            owned.Add(o.GetComponent<MeshFilter>().sharedMesh);
            if(occludes)city.AddOccluder(o.GetComponent<MeshRenderer>());
            return o.transform;
        }

        void Relic(string name,Vector3 at,float scale,Vector3 turn)
        {
            if(!originals.TryGetValue(name,out var src))return;
            var part=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            part.transform.SetParent(root,false);
            part.transform.position=at;
            part.transform.rotation=Quaternion.Euler(turn);
            part.transform.localScale=one*scale;
            part.GetComponent<MeshFilter>().sharedMesh=src.sharedMesh;
            var r=part.GetComponent<MeshRenderer>();
            r.sharedMaterials=src.GetComponent<MeshRenderer>().sharedMaterials;
            city.AddOccluder(r);
        }

        void Tube(Vector3 a,Vector3 b,float width,Color tint)=>m.Spire(a,b,width,width,tint,8);

        void Chain(Vector3 a,Vector3 b,float sag,Color tint,float radius)
        {
            Vector3 last=a;
            for(int i=1;i<=20;i++){
                float t=i/20f;
                var p=Lerp(a,b,t)-up*(4*t*(1-t)*sag);
                Tube(last,p,radius,tint);
                if(i%3==1)Tube(last,Lerp(last,p,.25f),radius*1.24f,pewter);
                last=p;
            }
        }

        // Independent plate meshes follow every slope. A grid preserves the
        // ground normal even at the three irregular joins to the old terrain.
        void Deck(string name,float x,float z,int width,int depth,Color baseTint)
        {
            var walk=new Rect(x-width*.5f,z-depth*.5f,width,depth);
            city.AddPassage(walk);
            int nx=width*2+1,nz=depth*2+1;
            var points=new Vector3[nx*nz];var tint=new Color[points.Length];
            var indices=new int[6*(nx-1)*(nz-1)];
            int n=0;
            for(int j=0;j<nz;j++)for(int i=0;i<nx;i++){
                float u=walk.xMin+.5f*i,v=walk.yMin+.5f*j;
                int k=j*nx+i;
                points[k]=Ground(u,v,-.045f);
                float grain=.81f+.33f*PerlinNoise(u*.46f,v*.46f);
                tint[k]=baseTint*grain;
                if(i==0||j==0)continue;
                bool covered=false;
                foreach(var other in plates)if(other.Contains(new Vector2(u-.25f,v-.25f))){covered=true;break;}
                if(covered)continue;
                indices[n++]=k-nx-1;indices[n++]=k-1;indices[n++]=k;
                indices[n++]=k-nx-1;indices[n++]=k;indices[n++]=k-nx;
            }
            plates.Add(walk);
            System.Array.Resize(ref indices,n);
            var geo=new Mesh{name=name,vertices=points,colors=tint,triangles=indices};
            geo.RecalculateNormals();
            var deck=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            deck.transform.SetParent(root,false);
            deck.GetComponent<MeshFilter>().sharedMesh=geo;
            deck.GetComponent<MeshRenderer>().sharedMaterial=plate;
            owned.Add(geo);
        }

        void Roads()
        {
            // Shared edges stop short of branching seams. Recess the overlap
            // under the transverse inlay so each join reads like a metal sill.
            Deck("Access ramp",0,-40,9,16,steel);
            Deck("Valve house",0,-56,28,22,plum);
            Deck("Hanging aqueduct",0,-56,166,10,steel);
            for(int side=-1;side<=1;side+=2){
                var edge=side<0?ice:ember;
                float x=78*side;
                Deck("Riser",x,-28,10,60,side<0?indigo:plum);
                Deck("Elbow",x,-56,17,17,plum);
                Deck("Watch court",x,12,24,25,side<0?steel:plum);
                Deck("Memory stair",62*side,12,14,7,steel);
                // Inlaid vein and relief pipes around the old niches.
                for(int s=-1;s<=1;s+=2){
                    for(int i=55;i<67;i++){
                        var a=Ground(i*side,12+s*3.28f);
                        var b=Ground((i+1)*side,12+s*3.28f);
                        Tube(a,b,.23f,iron);
                        Tube(a+up*.21f,b+up*.21f,.048f,edge);
                        m.Beam(a,a-back*(s*-.68f),.12f,pewter);
                    }
                    if(side<0)continue;
                    for(int i=32;i<46;i++){
                        var a=Ground(3.95f*s,-i);var b=Ground(3.95f*s,-i-1);
                        Tube(a,b,.29f,iron);
                        Tube(a+up*.24f,b+up*.24f,.07f,s<0?ice:ember);
                        if(i%2==0)Tube(a,Lerp(a,b,.17f),.33f,silver);
                    }
                    for(int i=32;i<46;i+=2)
                        m.Beam(Ground(0,-i),Ground(3.9f*s,-i),.093f,iron);
                }
                Finish("Splayed pressure lines");
                Aqueduct(side);
                Causeway(side);
                CradleLight(side);
            }
            for(int slot=0;slot<3;slot++)Altar(slot);
        }

        void Aqueduct(int side)
        {
            bool west=side<0;
            Color glow=west?ice:ember;
            Vector3 dir=right*side;
            var origin=Point(0,-56,6);
            for(int k=14;k<70;k+=2){
                var at=origin+dir*k;
                for(int s=-1;s<=1;s+=2){
                    var outward=forward*s;
                    var foot=at+outward*4.72f;
                    m.Block(foot-up*.57f,new Vector3(2,1.33f,.74f),k%6==0?steel:iron);
                    Tube(foot+up*.1f,foot+up*.1f+dir*2,.23f,west?teal:copper);
                    Tube(foot+up*.32f,foot+up*.32f+dir*2,.041f,glow);
                    m.Beam(at,foot+dir*.54f,.078f,iron);
                    m.Beam(at+dir*.23f,foot+dir*.77f,.058f,k%8==0?pewter:steel);
                    if((k-14)%8==0){
                        m.Spire(foot-up*18,foot,1.9f,.79f,iron,8);
                        m.Spire(foot+up*.12f,foot+up*1.28f,.42f,.29f,brass,6);
                        m.Spire(foot+up*1.25f,foot+up*1.87f,.3f,0,glow,6);
                        m.Beam(foot-up*6,at,1,plum);
                        Glow(foot+up*1.5f,glow,1.45f);
                    }
                }
            }
            Finish(west?"Filigree and verdigris":"Flues and fireboxes");
            for(int s=-1;s<=1;s+=2){
                var rail=origin+forward*(s*6.3f);
                var rotor=rail+dir*39;
                Tube(rotor-up*27,rotor+up*11,1.13f,iron);
                m.Spire(rotor+up*11,rotor+up*17,1.6f,.025f,west?indigo:copper);
                Tube(rotor+up*8,rotor+up*10,1.25f,steel);
                Tube(rotor+up*8.6f,rotor+up*8.84f,1.29f,glow);
                for(int i=-1;i<=1;i+=2){
                    var end=rail+dir*(39+22*i);
                    Chain(rotor+up*11,end,.9f,steel,.24f);
                    Chain(rotor+up*11.32f,end+up*.3f,.9f,glow,.045f);
                }
                Finish("Counterweight",true);
            }
            for(int k=15;k<69;k+=3){
                var tip=origin+dir*k+up*.035f;
                m.Beam(tip,tip+dir*.58f+forward*.51f,.055f,ice);
                m.Beam(tip,tip+dir*.58f-forward*.51f,.055f,ice);
            }
            for(int z=-48;z<=-4;z+=3){
                var tip=Ground(78*side,z,.055f);
                m.Beam(tip,Ground(78*side+.62f,z+.7f,.055f),.061f,ice);
                m.Beam(tip,Ground(78*side-.62f,z+.7f,.055f),.061f,ice);
            }
            channels[west?0:1]=Finish("Flooded line");
        }

        void Causeway(int side)
        {
            Color glow=side<0?ice:ember;
            for(int s=-1;s<=1;s+=2){
                float edge=side*78+s*4.7f;
                for(int i=-48;i<0;i++){
                    var a=Ground(edge,i);var b=Ground(edge,i+1);
                    Tube(a-up*.45f,b-up*.45f,.62f,iron);
                    Tube(a+up*.13f,b+up*.13f,.11f,glow);
                    Tube(a+right*s*.37f,b+right*s*.37f,.23f,steel);
                    if(i%2==0)m.Beam(a,Ground(side*78,i),.086f,iron);
                    if(i%6!=0)continue;
                    m.Spire(a-up*16,a,1.7f,.86f,iron);
                    m.Spire(a,a+up*1.2f,.31f,.22f,pewter);
                    m.Spire(a+up*1.18f,a+up*1.56f,.31f,0,glow);
                    Tube(a,a+right*(s*.42f)+up*.94f,.11f,brass);
                }
                Finish("Pressure line");
                for(int k=0;k<6;k++){
                    float z=-44+7.5f*k;
                    var p=Ground(edge+s*2.4f,z);
                    if(side<0){
                        // A petrified grove grows up around the broken lens.
                        for(int j=-2;j<=2;j++){
                            var a=p+Point(s*j*.7f,j*.55f,-2.5f);
                            float h=7+5*Sin(k*1.53f+j*1.7f);
                            var mid=a+up*h*.74f+Point(s*(j+3)*.58f,j*.3f);
                            var tip=mid+up*(h*.35f)+Point(s*.5f,.28f);
                            m.Spire(a,mid,.9f,.56f,j==0?teal:indigo,5);
                            m.Spire(mid,tip,.56f,.015f,j==0?ice:azure,5);
                            m.Spire(mid-up*.64f,mid,.6f,.62f,brass,5);
                        }
                        Glow(p+up*5,azure,4);
                    }else{
                        // Ribbed stacks project out of the cooling bath.
                        float h=4+Sin(k*1.43f+s)*3;
                        Tube(p-up*24,p+up*h,1.65f,iron);
                        for(int i=0;i<6;i++){
                            var a=p+up*(h-i*.8f);
                            Tube(a,a-up*.53f,1.84f,copper);
                            Tube(a-up*.52f,a-up*.61f,1.8f,ember);
                        }
                        m.Spire(p+up*h,p+up*(h+1.17f),1.93f,1.4f,steel,10);
                        Vapour(p+up*(h+5),right*2,up*5,ember*.44f);
                        Glow(p+up*h,ember,4);
                    }
                    Finish("Scattered vent",true);
                }
                var post=Ground(side*78+s*5,-25);
                Tube(post-up,post+up*6,.5f,steel);
                m.Spire(post+up*6,post+up*7,.7f,.06f,brass);
                for(int i=0;i<4;i++){
                    var at=post+up*(1+i*.6f);
                    Tube(at,at+up*.37f,.6f,red);
                }
                Finish("Surge warning",true);
            }
            for(int i=-3;i<=3;i++){
                var p=Ground(side*78+i*1.19f,-25);
                m.Block(p,new Vector3(.96f,.058f,1.45f),iron);
                for(int s=-1;s<=1;s+=2)
                    m.Beam(p+right*.37f+forward*(s*.47f),p-right*.37f+forward*(s*.28f),.086f,glow);
            }
            Finish("Vent grille");
            for(int j=0;j<3;j++)
                Relic(side<0?"Thorn":"Lung",Point(95*side,-6-j*20,-11),side<0?4.5f:1.3f,new Vector3(0,32*j,17*side));
        }

        void CradleLight(int side)
        {
            var p=Ground(3.3f*side,-32.4f);
            m.Spire(p-up*.5f,p+up*2.14f,.4f,.098f,brass);
            m.Spire(p+up*2.1f,p+up*3.24f,.31f,.02f,side<0?ice:ember);
            Finish("Guide at the cradle",true);
            Glow(p+up*2.4f,side<0?ice:ember,1.67f);
        }

        void Altar(int i)
        {
            var p=altar[i];
            Color light=lights[i];
            m.Orbit(p+up*.025f,1.68f,.095f,brass);
            for(int j=0;j<16;j++){
                var d=Quaternion.Euler(0,j*22.5f,0)*forward;
                m.Beam(p+d*1.85f,p+d*(j%2==0?2.51f:2.08f),.077f,pewter);
            }
            m.Spire(p,p+up*.51f,.96f,.54f,iron,10);
            m.Spire(p+up*.49f,p+up*.64f,.54f,.76f,brass,10);
            m.Spire(p+up*.64f,p+up*.69f,.76f,.01f,steel,10);
            Finish("Tap");
            m.Spire(zero,up*.79f,.43f,.01f,light);
            m.Spire(zero,down*.79f,.43f,.01f,light);
            for(int s=-1;s<=1;s+=2){
                var elbow=right*(s*.8f);
                m.Beam(elbow,up,.054f,brass);
                m.Beam(elbow,down,.054f,brass);
            }
            valveGlow[i]=Finish("Pressure key");
            for(int j=0;j<10;j++){
                Vector3 a=Quaternion.Euler(0,j*36,0)*forward;
                var at=p+a*1.26f;
                m.Spire(at,at+a*.41f+up*.58f,.13f,.01f,ice,5);
            }
            echoes[i]=Finish("Memory of a dawn");
            Glow(p+up*1.45f,light,1.6f);
        }

        public void Dispose()
        {
            foreach(var obj in owned)if(obj)Object.Destroy(obj);
            if(root)Object.Destroy(root.gameObject);
        }
    }
}
