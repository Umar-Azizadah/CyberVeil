using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    internal sealed partial class Outworks
    {
        readonly Transform[] dials=new Transform[3],rams=new Transform[4];
        Transform rotor,skyLens;
        readonly List<Vector3> motes=new();
        readonly List<Color> tint=new();
        readonly List<Vector2> uv=new();
        readonly List<int> triangles=new();

        void Vapour(Vector3 p,Vector3 x,Vector3 y,Color c,bool round=false)
        {
            int i=motes.Count;
            c.a=round?1:0;
            motes.Add(p-x-y);motes.Add(p-x+y);motes.Add(p+x+y);motes.Add(p+x-y);
            uv.Add(Vector2.zero);uv.Add(Vector2.up);uv.Add(Vector2.one);uv.Add(Vector2.right);
            for(int j=0;j<4;j++)tint.Add(c);
            triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
            triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
        }

        void Glow(Vector3 p,Color c,float r)
        {
            for(int i=0;i<3;i++)Vapour(p,Quaternion.Euler(0,i*60,0)*right*r,up*r,c*.49f,true);
        }

        void FinishLight()
        {
            var mesh=new Mesh{name="Salt spray and scattered light"};
            owned.Add(mesh);
            mesh.SetVertices(motes);mesh.SetUVs(0,uv);mesh.SetColors(tint);mesh.SetTriangles(triangles,0);
            motes.Clear();uv.Clear();tint.Clear();triangles.Clear();
            var o=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
            o.transform.SetParent(root,false);
            o.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=o.GetComponent<MeshRenderer>();r.sharedMaterial=air;r.shadowCastingMode=ShadowCastingMode.Off;
        }

        // Suspended focus rings, balanced by small moons running in separate
        // planes. Each narrow meridian has its own offset, teeth and bright limb.
        void Starwell()
        {
            var center=Point(-100,12,16);
            for(int j=0;j<3;j++){
                float r=5+j*3.6f;
                for(int i=0;i<72;i++){
                    var spoke=Quaternion.Euler(i*5,0,0)*up;
                    var next=Quaternion.Euler((i+1)*5,0,0)*up;
                    Tube(spoke*r,next*r,.32f,j==1?brass:teal);
                    Tube(spoke*(r-.27f),next*(r-.27f),.083f,j==1?sun:ice);
                    if(i%3!=0)continue;
                    var mount=spoke*r;
                    m.Spire(mount,mount+spoke*(i%9==0?1.56f:.74f),.37f,.01f,pewter,5);
                    if(i%18!=0)continue;
                    m.Spire(mount+spoke*.26f,mount+spoke*1.49f,.78f,.01f,azure);
                    m.Spire(mount+spoke*.26f,mount-spoke*.88f,.78f,.01f,azure);
                }
                dials[j]=Finish("Orbit "+(j+1));dials[j].position=center;
            }
            for(int i=0;i<12;i++){
                var d=Quaternion.Euler(i*30,0,0)*up;
                m.Spire(center,center+d*(i%3==0?3.5f:2.4f),.73f,.03f,ice,5);
            }
            Glow(center,ice,9);
            Vapour(center,forward*12,up*.53f,ice);
            for(int s=-1;s<=1;s+=2){
                var anchor=center+forward*s*16;
                m.Spire(anchor-up*45,anchor+up*7,5.1f,1.5f,plum,8);
                m.Spire(anchor+up*7,anchor+up*18,1.82f,.01f,indigo);
                Tube(anchor-up*6,anchor+up*5,2.6f,steel);
                Tube(anchor,anchor+up*.43f,2.83f,ice);
                Chain(anchor+up*7,center+up*21,3,pewter,.29f);
                Chain(anchor,Ground(-75,12+13*s),6,teal,.47f);
                Relic("Thorn",anchor+right*3-up*19,3,new Vector3(s*19,35,20));
                Relic("Icon",Ground(-87,12+12*s,-1),2.1f,new Vector3(0,90+s*24,0));
            }
            Finish("North star");
            for(int k=0;k<9;k++){
                var p=Point(-85+k*3,28,3);
                float h=12+5*Sin(k*1.44f);
                Relic("Thorn",p,h/5,new Vector3(11,39*k,16*Sin(k)));
                Tube(p+up*4,p+up*h,.14f,indigo);
                Glow(p+up*(h*.68f),azure,4);
                Vapour(p+up*(h*.68f),right*1.9f,up*h,azure*.27f);
            }
            Finish("Star garden");
        }

        void Bellows()
        {
            var center=Point(101,12,14);
            for(int i=0;i<24;i++){
                var a=Quaternion.Euler(i*15,0,0)*up;
                var b=Quaternion.Euler((i+1)*15,0,0)*up;
                var mid=a*5-right*.51f;
                m.Spire(a*1.8f,mid,1.05f,.94f,steel,5);
                m.Spire(mid,b*10,.94f,.44f,i%2==0?brass:copper,5);
                m.Beam(mid-right*.89f,b*10-right*.37f,.11f,ember);
                Tube(a*10,b*10,.46f,iron);
                Tube(a*10-right*.4f,b*10-right*.4f,.11f,ember);
            }
            m.Spire(right,-right*2,3.2f,2.6f,iron,12);
            m.Spire(-right*2,-right*2.51f,2.61f,.01f,sun,12);
            rotor=Finish("Turbine");rotor.position=center;
            Glow(center-right*3,ember,11);
            for(int i=0;i<4;i++){
                var p=Point(70+6.1f*i,29,1);
                Tube(p-up*21,p+up*23,2.51f,iron);
                Tube(p+up*4,p+up*15,2.67f,copper);
                Tube(p+up*15,p+up*21,2.71f,ember);
                Tube(p+up*21,p+up*25,2.88f,steel);
                Chain(p+up*24,center+up*13,4,steel,.48f);
                Relic("Joint",p-up,1.83f,new Vector3(0,180,0));
                Glow(p+up*17,ember,5.5f);
                Vapour(p+up*26,right*2,Point(1,2,6),sun*.6f);
                Finish("Compressed air");
                for(int j=0;j<4;j++){
                    var v=up*(j*1.48f);
                    Tube(v,v+up*1.2f,3,brass);
                    Tube(v+up*.33f,v+up*.42f,3.12f,iron);
                }
                rams[i]=Finish("Bellows ram");
                rams[i].position=p;
            }
            for(int s=-1;s<=1;s+=2)
                Relic("Lung",center+forward*s*14-up*16,1.63f,new Vector3(-19*s,-90,0));
        }

        // The relay is framed against a lower district built on the return
        // pipes. House lights switch off in bands with each extraction.
        readonly Transform[] districtLights=new Transform[4];
        void Reservoir()
        {
            for(int j=0;j<4;j++){
                for(int i=-6;i<=6;i++){
                    float h=5+21*PerlinNoise(15+i*.67f,j*.63f);
                    var p=Point(i*10+j*3,-79-j*10,-21);
                    float size=3+Sin(j*5+i);
                    m.Spire(p-up*22,p+up*h,size*1.35f,size,iron,8);
                    m.Spire(p+up*h,p+up*(h+8),size*1.24f,.09f,j%2==0?indigo:copper,8);
                    m.Spire(p+up*(h+8),p+up*(h+11),.2f,0,pewter);
                    if(i%4==1)Chain(p+up*h,p+right*20+up*(h-2),3,pewter,.18f);
                }
                Finish("Dwelling tier");
                for(int i=-6;i<=6;i++){
                    float h=5+21*PerlinNoise(15+i*.67f,j*.63f);
                    var p=Point(i*10+j*3,-79-j*10,-21);
                    float size=3+Sin(j*5+i);
                    for(int k=0;k<6;k++)for(int v=0;v<4;v++){
                        if((i*i+k+v*5+j)%4==0)continue;
                        var axis=Quaternion.Euler(0,(k-2.5f)*45,0)*forward;
                        var foot=p+axis*(size+v*.06f)+up*(h-1.8f-v*2.6f);
                        Tube(foot,foot+up*1.14f,.23f,i%2==1?ember:sun);
                    }
                }
                districtLights[j]=Finish("Borrowed light");
            }
            var center=Point(0,-70,12);
            for(int i=0;i<12;i++){
                var rot=Quaternion.Euler(0,0,i*30);
                var arm=rot*up;
                m.Spire(arm*2,arm*5,.61f,.015f,sun);
                m.Beam(arm*3,rot*Quaternion.Euler(0,0,30)*up*3,.25f,brass);
            }
            skyLens=Finish("City clock");
            skyLens.position=center;
            Glow(center,sun,7);
            for(int side=-1;side<=1;side+=2){
                int idx=side<0?0:1;
                var gate=Point(side*9,-66,6);
                Tube(gate-up*32,gate+up*8,1.37f,iron);
                m.Spire(gate+up*8,gate+up*13,1.44f,.03f,steel);
                Chain(gate+up*9,center+up*7,1.1f,brass,.19f);
                for(int i=0;i<4;i++){
                    var p=gate+up*(.7f+i*1.31f);
                    Tube(p,p+up*.97f,1.46f,brass);
                }
                Finish("Pressure return",true);
                for(int i=0;i<4;i++){
                    var p=gate+up*(1.66f+i*1.31f);
                    Tube(p,p+up*.32f,1.43f,lights[idx]);
                }
                Tube(gate+up*6,gate+up*32,.084f,lights[idx]);
                signals[idx]=Finish("Restored current");
                Glow(gate+up*6,lights[idx],3);
                Relic("Knuckle",gate+right*side*3-up*2,2,new Vector3(0,37,side*37));
            }
        }

        int lastMask=-1;
        public void Tick(Vector3 pos,float time,float contraction,int state,int discovered,int corruption)
        {
            int mask=state|(discovered<<3)|(corruption<<6);
            if(lastMask!=mask){
                lastMask=mask;
                for(int i=0;i<3;i++){
                    bool active=(state&(1<<i))!=0;
                    if(i<2){signals[i].gameObject.SetActive(active);channels[i].gameObject.SetActive(active);}
                    echoes[i].gameObject.SetActive((discovered&(1<<i))!=0);
                    valveGlow[i].gameObject.SetActive(!active);
                }
                for(int i=0;i<4;i++)districtLights[i].gameObject.SetActive(corruption<=i);
            }
            if(pos.z> -9&&Abs(pos.x)<26&&time>0)return;
            for(int i=0;i<3;i++){
                dials[i].rotation=Quaternion.Euler(time*(i%2==0?8:-12),19+i*26,7*i+time*2);
                valveGlow[i].position=altar[i]+up*(1.83f+.21f*Sin(time*2+i));
                valveGlow[i].rotation=Quaternion.Euler(0,time*47,0);
            }
            for(int i=0;i<4;i++){
                var p=rams[i].position;
                p.y=13+3.22f*Sin(time*1.6f+i*1.57f)-.4f*contraction;
                rams[i].position=p;
            }
            rotor.rotation=Quaternion.Euler(time*22,0,0);
            skyLens.rotation=Quaternion.Euler(0,0,-time*6);
            skyLens.localScale=one*(1+contraction*.12f);
        }
    }
}
