using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static CyberVeil.Colossus.Masonry;

namespace CyberVeil.Colossus
{
    // Terrain-following details. All walked surfaces use the same height field as the knight.
    internal sealed class Wayside
    {
        readonly Transform root;
        readonly Cathedral city;
        readonly Material alloy,porcelain;
        readonly Masonry detail;
        readonly List<Mesh> owned=new();
        readonly Color dark=Ink("271D32"), iron=Ink("53455E"), edge=Ink("91889D"),
            silver=Ink("D2CADD"), pulse=Ink("CE1032",true), flux=Ink("6358FD",true);
        Vector3 At(float x,float z,float offset=0)=>new Vector3(x,city.Height(x,z)+offset,z);

        public Wayside(Cathedral city,Shader surface)
        {
            this.city=city;
            root=new GameObject("Veymar   /   processional road").transform;
            alloy=new Material(surface){name="Ancient silver and shale"};
            alloy.SetTexture("_BaseMap",Resources.Load<Texture2D>("Rock"));
            detail=new Masonry(alloy,root);
            porcelain=new Material(Resources.Load<Shader>("Relics")){name="Burnished porcelain"};
            porcelain.SetTexture("_BaseMap",Archive.Load().steel);
            RecoverSilhouettes();
            Threshold();
            Spine();
            PilgrimMarkers();
            Irrigation();
        }

        void RecoverSilhouettes()
        {
            // Keep the saved layout authoritative for hand-placed edits. Move only
            // the known overlapping background assemblies at the original anchors.
            foreach(var f in city.heart.root.GetComponentsInChildren<MeshFilter>(true)){
                if(!f.sharedMesh)continue;
                var t=f.transform;var p=t.position;
                // Large recovered structures used a flat, fully lit toon coat.
                // Share a shadow-receiving finish here. Retain the small shrine
                // trim and actor materials so the silhouettes still pop.
                if((f.sharedMesh.name is "Ribs" or "Walker" or "Lung" or "Turret") &&
                    f.TryGetComponent<MeshRenderer>(out var renderer)){
                    var slots=renderer.sharedMaterials;
                    for(int j=0;j<slots.Length;j++){
                        if(slots[j]&&(slots[j].name=="New Material 1"||slots[j].name=="Porcelain"))
                            slots[j]=porcelain;
                    }
                    renderer.sharedMaterials=slots;
                }
                bool Near(float x,float z)=>Abs(p.x-x)<.03f&&Abs(p.z-z)<.03f;
                switch(f.sharedMesh.name){
                    case "Walker" when Near(16,18):
                        t.position+=new Vector3(6,-2.6f,10);break;
                    case "Lung" when Near(-13,15):
                        t.position+=new Vector3(-3,-2.6f,3);break;
                    case "Lung" when Near(20,16.5f):
                        t.position+=new Vector3(.5f,-5,4);break;
                    case "Joint" when Near(4,-9):
                        t.position+=new Vector3(1.7f,-1.2f,0);break;
                    case "Scab" when p.x>27&&p.x<35&&p.z>=7.98f&&p.z<9.16f:
                        // Fragments of a ruptured valve settle into the two banks.
                        bool left=p.x<31.8f;
                        float x=left?p.x-2.3f:p.x+3.1f;
                        t.position=At(x,p.z+(left?-.7f:1.6f),-.26f);
                        t.Rotate(0,left?29:-33,left?11:-14);break;
                    case "Scab" when p.z>51&&p.z<90:
                        t.position+=new Vector3(Sign(p.x)*1.75f,-.26f,0);break;
                    case "Scab" when p.z>94&&p.z<119:
                        t.position-=up*.21f;break;
                }
            }
        }

        void Finish(string label)
        {
            var built=detail.Finish(label);
            owned.Add(built.GetComponent<MeshFilter>().sharedMesh);
        }
        void Pipe(Vector3 a,Vector3 b,float width,Color tint)
            =>detail.Spire(a,b,width,width,tint,7);

        void Threshold()
        {
            // Grating gives way to a buried stone sill. Side runs turn out
            // toward the two organ shrines before disappearing under the turf.
            foreach(int side in new[]{-1,1}){
                for(int i=0;i<24;i++){
                    float x=side*(2.05f+i*.083f),z=-19+i*.62f;
                    float h=Lerp(.08f,-.28f,InverseLerp(13,23,i));
                    var a=At(x,z,h);var b=At(x+side*.083f,z+.62f,h);
                    Pipe(a,b,.185f,iron);
                    Pipe(a+up*.18f,b+up*.18f,.033f,edge);
                    if(i%4==0)Pipe(a,Lerp(a,b,.25f),.224f,silver);
                }
                for(int i=0;i<16;i++){
                    float z=-7.65f+.32f*i;
                    float x=side*(2.1f+Sin(i*.22f)*.5f);
                    var a=At(x,z,.012f);
                    var b=At(x+side*(.62f+.45f*Cos(i)),z+.27f,-.06f);
                    detail.Beam(a,b,.17f,i%3==0?edge:iron);
                }
            }
            Finish("Breach   /   broken sill");
        }

        void Spine()
        {
            for(int s=-1;s<=1;s+=2){
                for(int i=0;i<42;i++){
                    float z=49+i, x=s*(3.61f+.18f*Sin(i*.47f));
                    float next=s*(3.61f+.18f*Sin((i+1)*.47f));
                    float sink=.08f-.68f*(1-InverseLerp(49,55,z)*InverseLerp(91,85,z));
                    var a=At(x,z,sink);var b=At(next,z+1,sink);
                    Vector3 outside=right*s;
                    Pipe(a,b,.28f,dark);
                    Pipe(a+up*.24f,b+up*.24f,.059f,i%8<6?pulse:iron);
                    Pipe(a-outside*.45f,b-outside*.45f,.12f,edge);
                    if(i%4==1){
                        Pipe(a,Lerp(a,b,.3f),.34f,edge);
                        Pipe(a+up*.35f,a+up*.41f,.1f,dark);
                    }
                    // A fan of overlapping plates follows the slope. Leave
                    // gaps over the exposed nerve, with two irregular breaks.
                    if((i==11||i==12)&&s<0||i==27&&s>0)continue;
                    var tip=At(x-s*(1.3f+.4f*Sin(i*.43f)),z+.84f,sink-.1f);
                    detail.Beam(a-outside*.38f,tip,.243f,iron);
                    detail.Beam(a+outside*.32f,At(x+1.54f*s,z-.43f,sink+.21f),.42f,edge);
                    if(i%4==1)detail.Beam(a-outside*.57f+up*.129f,tip+up*.129f,.037f,silver);
                }
            }
            Finish("Vertebrae   /   exposed running gear");
        }

        // Clusters follow leaks in the cast-iron couplings. Each root runs
        // downhill into smaller, broken strands. Keep the walking line bare.
        void Irrigation()
        {
            var bark=Ink("53132B");var leaf=Ink("AB1D49");
            var indigo=Ink("42216D");var iris=Ink("78409F");
            void Root(float x,float z,float direction,float length,bool infected)
            {
                Color stem=infected?bark:indigo,blade=infected?leaf:iris,tint=infected?pulse:flux;
                var elbow=At(x,z,.44f);
                var heel=At(x-.66f*direction,z-1,-.34f);
                Pipe(heel,elbow,.51f,dark);
                Pipe(Lerp(heel,elbow,.74f),elbow,.56f,iron);
                Pipe(Lerp(heel,elbow,.83f),Lerp(heel,elbow,.88f),.581f,edge);
                for(int branch=-1;branch<=1;branch++){
                    var a=elbow;
                    for(int j=1;j<=10;j++){
                        float t=j*.1f;
                        float u=x+direction*(t*length+.31f*Sin(j*.87f+branch));
                        float v=z+branch*t*2.03f+t*.6f+.26f*Sin(j*.84f);
                        var b=At(u,v,.33f*(1-t)-.12f);
                        detail.Spire(a,b,(1.13f-t)*.194f,(1.03f-t)*.194f,stem,6);
                        if(branch==0&&j<7)Pipe(a+up*(1.13f-t)*.183f,b+up*(1.03f-t)*.183f,.019f,tint);
                        a=b;
                        if(j>7||j%3==0)continue;
                        for(int k=0;k<6;k++){
                            float angle=k*2.4f+branch+j;
                            var dir=new Vector3(Cos(angle),0,Sin(angle));
                            var foot=At(u+dir.x*.36f,v+dir.z*.36f,-.07f);
                            float size=(.63f+.29f*Cos(j*.8f+k))*(1-.67f*t);
                            var mid=foot+(up*.8f+dir*.34f)*size;
                            var tip=mid+(dir*.48f+up*.32f)*size;
                            detail.Spire(foot,mid,.03f,.108f*size,stem,4);
                            detail.Spire(mid,tip,.108f*size,0,blade,4);
                            if(k==2&&j%2==1)detail.Spire(tip,tip+up*.097f,.028f,0,tint,4);
                        }
                    }
                }
            }
            Root(7.8f,8.4f,-1,5.3f,true);Root(-6.4f,-2,1,3.7f,false);
            Finish("Nave   /   severed veins");
            Root(-39.4f,9.6f,1,4.4f,false);Root(-25.3f,15.4f,-1,4.15f,false);
            Finish("Orchard   /   irrigation");
            Root(25.7f,8,1,4.43f,true);Root(39.7f,12.7f,-1,4.08f,true);
            Finish("Lung   /   broken valves");
        }

        void PilgrimMarkers()
        {
            // Four small memorials. A shattered sword, wrapped grip and
            // fallen fragments recur beside the entrance and each lost name.
            void Marker(float x,float z,float lean){
                var foot=At(x,z,-.08f);
                var turn=Quaternion.Euler(-11,lean*2,lean);
                var axis=turn*up;var side=turn*right;var front=turn*back;
                var guard=foot+axis*1.33f;
                detail.Block(foot+axis*.67f,new Vector3(.174f,1.37f,.09f),silver,turn);
                detail.Beam(foot+front*.05f,guard+front*.05f,.033f,iron);
                detail.Beam(guard-side*.45f,guard+side*.45f,.121f,edge);
                Pipe(guard,guard+axis*.49f,.065f,dark);
                for(int i=0;i<5;i++)Pipe(guard+axis*(i*.074f),guard+axis*(i*.074f+.03f),.075f,iron);
                detail.Spire(guard+axis*.43f,guard+axis*.6f,.134f,0,flux,5);
                for(int i=0;i<11;i++){
                    float a=i*2.4f,r=.12f+i*.084f;
                    var p=At(x+Cos(a)*r,z+Sin(a)*r,-.065f);
                    detail.Spire(p,p+up*(.36f-.023f*i)+side*.06f,.25f-.013f*i,.023f,i%4==0?iron:dark,5);
                }
            }
            Marker(-3.85f,-5.8f,21);Marker(-2.45f,-29,-17);
            Marker(-51.7f,10.4f,-24);Marker(52.15f,13.7f,26);
            Finish("The fallen watch");
        }
        public void Dispose(){
            foreach(var m in owned)Object.Destroy(m);
            Object.Destroy(alloy);Object.Destroy(porcelain);
            if(root)Object.Destroy(root.gameObject);
        }
    }
}
