using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Brood.bytes is built with Tools/Colossus/Bestiary/RestoreBrood.py.
        // Copies of a species share the original meshes, clips and toon surfaces.
        Mesh slimeBody, gauntlets, core, shield, mask, breather, bolt;
        Material ruby, porcelain, bone, broodInk, nucleus, ember;
        AnimationClip flap, tumble;
        GameObject bat;

        static Mesh ReadPart(BinaryReader r,string name)
        {
            int count=r.ReadInt32();
            var indices=new int[r.ReadInt32()];
            var positions=new Vector3[count];
            var normals=new Vector3[count];
            var uv=new Vector2[count];
            Vector3 Read()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            for(int i=0;i<count;i++){
                positions[i]=Read();normals[i]=Read();
                uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
            }
            for(int i=0;i<indices.Length;i++)indices[i]=r.ReadUInt16();
            var part=new Mesh{name=name,vertices=positions,normals=normals,uv=uv,triangles=indices};
            part.UploadMeshData(true);
            return part;
        }

        void LoadFauna()
        {
            var data=Resources.Load<TextAsset>("Bestiary/Brood");
            bat=Resources.Load<GameObject>("Bestiary/Bat");
            flap=Resources.Load<AnimationClip>("Bestiary/SA_Bat_Flap");
            tumble=Resources.Load<AnimationClip>("Bestiary/SA_Bat_Down");
            if(!data||!bat||!flap||!tumble)
                throw new FileNotFoundException("Restore original enemies using Tools/Colossus/Bestiary/RestoreBrood.py");
            using var r=new BinaryReader(new MemoryStream(data.bytes));
            if(r.ReadInt32()!=0x31425643)throw new InvalidDataException("Unknown Brood version");
            slimeBody=ReadPart(r,"Slime");
            gauntlets=ReadPart(r,"Gauntlets");
            core=ReadPart(r,"Heart");
            shield=ReadPart(r,"Dragon shield");
            mask=ReadPart(r,"Ivory mask");
            breather=ReadPart(r,"Breather");
            Material Finish(string name,Color tint,Color fill,Texture texture)
            {
                var m=new Material(archive.golem){name=name};
                m.SetTexture("_MainTex",texture);
                m.SetColor("_MainColor",tint);
                m.SetColor("_AmbientColor",fill);
                m.SetColor("_RimColor",tint*.82f);
                m.SetColor("_SpecularColor",new Color(1,.66f,.48f));
                return m;
            }
            ruby=Finish("Blood",new Color(1,.015f,.035f),new Color(.93f,.015f,.045f),archive.golem.GetTexture("_MainTex"));
            var ivory=new Color(.88f,.83f,.8f);
            porcelain=Finish("Dragon",Color.white,ivory,Resources.Load<Texture2D>("Bestiary/Dragon"));
            bone=Finish("Ivory",Color.white,ivory,Resources.Load<Texture2D>("Bestiary/Veil"));
            broodInk=Finish("Ink",new Color(.035f,.009f,.026f),new Color(.2f,.12f,.18f),Texture2D.whiteTexture);
            nucleus=Finish("Heart",Color.white,ivory,Resources.Load<Texture2D>("Bestiary/Slime"));
            ember=new Material(unlit){name="Cinder"};
            ember.SetColor("_BaseColor",new Color(5.2f,.82f,.15f));
            // Long tail, short tip. Face the dart along its velocity.
            bolt=new Mesh{name="Cinder"};
            var vertices=new Vector3[10];
            var faces=new int[48];
            vertices[0]=forward*.29f;vertices[1]=back*1.05f;
            for(int i=0;i<8;i++){
                float a=i*PI*.25f;
                vertices[i+2]=(right*Cos(a)+up*Sin(a))*.17f;
                int j=i*6,next=(i+1)%8+2;
                faces[j]=0;faces[j+1]=i+2;faces[j+2]=next;
                faces[j+3]=1;faces[j+4]=next;faces[j+5]=i+2;
            }
            bolt.vertices=vertices;bolt.triangles=faces;bolt.RecalculateNormals();
            bolt.UploadMeshData(true);
        }

        void DisposeFauna()
        {
            foreach(var asset in new Object[]{slimeBody,gauntlets,core,shield,mask,breather,bolt,
                ruby,porcelain,bone,broodInk,nucleus,ember})
                if(asset)Destroy(asset);
        }

        static Transform Attach(Transform parent,Mesh shape,Material surface)
        {
            var o=new GameObject(shape.name,typeof(MeshFilter),typeof(MeshRenderer));
            o.transform.SetParent(parent,false);
            o.GetComponent<MeshFilter>().sharedMesh=shape;
            o.GetComponent<MeshRenderer>().sharedMaterial=surface;
            return o.transform;
        }

        BodyRig FaunaActor(int kind,Vector3 p)
        {
            if(!slimeBody)LoadFauna();
            var rig=new GameObject(kind==4?"Bat":kind==5?"Slime":"Shield bearer").AddComponent<BodyRig>();
            rig.transform.position=city.Surface(p);
            var frame=new GameObject("Frame").transform;
            frame.SetParent(rig.transform,false);
            if(kind==4){
                var actor=Instantiate(bat,frame,false);
                // This FBX omits the root Animator. In the player the generic
                // clips need one on the exact object being sampled.
                if(!actor.TryGetComponent<Animator>(out var animator))
                    animator=actor.AddComponent<Animator>();
                animator.enabled=false;
                actor.transform.localScale=one*3.252245f;
                foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                    skin.sharedMaterial=skin.name=="eyes"?broodInk:ruby;
                    skin.updateWhenOffscreen=true;
                }
                var head=actor.transform.Find("root/body/head");
                if(!head)throw new InvalidDataException("Check recovered Bat head joint");
                Attach(head,mask,bone);Attach(head,breather,broodInk);
                Attach(rig.transform,bolt,ember);
            }else if(kind==5){
                Attach(frame,slimeBody,nucleus);
                // Push the ivory gauntlets out of the unskinned bind pose.
                var guards=Attach(frame,gauntlets,porcelain);
                guards.localScale=new Vector3(1.72f,.93f,1);
                guards.localPosition=new Vector3(.052f,.04f,.13f);
                Attach(frame,core,nucleus);
                // Use the recovered floating drop again for the recessed face
                // and two small burning eyes. They compress with the shell.
                void Drop(Material surface,Vector3 center,Vector3 size)
                {
                    var drop=Attach(frame,core,surface);
                    drop.localScale=size;
                    drop.localPosition=center-Scale(core.bounds.center,size);
                }
                Drop(broodInk,new Vector3(0,.55f,.285f),new Vector3(1.75f,2.25f,1.18f));
                for(int sign=-1;sign<=1;sign+=2)
                    Drop(ember,new Vector3(sign*.095f,.586f,.413f),new Vector3(.19f,.42f,.23f));
            }else{
                rig.Init(1,lit,unlit);
                Attach(frame,shield,porcelain).localScale=one*1.49f;
            }
            return rig;
        }

        sealed class Fauna
        {
            public readonly Transform frame,projectile,cuffs;
            public readonly GameObject skeleton;
            public readonly Renderer[] skins;
            public readonly Material[] original;
            public bool flashing;
            public Vector3 origin,previous,pace;
            public float open,offset,fallFrom,bank,reply,wingTime;
            public bool counter;
            public Fauna(Foe e)
            {
                frame=e.rig.transform.Find("Frame");
                projectile=e.rig.transform.Find("Cinder");
                if(e.kind==4)skeleton=frame.GetChild(0).gameObject;
                if(e.kind==5)cuffs=frame.Find("Gauntlets");
                skins=frame.GetComponentsInChildren<Renderer>(true);
                original=new Material[skins.Length];
                for(int i=0;i<skins.Length;i++)original[i]=skins[i].sharedMaterial;
            }
            public void Flash(Material red)
            {
                if(flashing==(red!=null))return;
                flashing=red!=null;
                for(int i=0;i<skins.Length;i++)skins[i].sharedMaterial=red?red:original[i];
            }
        }

        static void ResetFauna(Foe e)
        {
            var f=e.fauna??=new Fauna(e);
            f.origin=f.previous=e.home;
            f.open=f.fallFrom=f.bank=f.reply=0;
            f.pace=zero;f.counter=false;
            f.offset=Abs(e.home.x*1.37f+e.home.z*.51f);
            f.wingTime=f.offset;
            if(f.cuffs)f.cuffs.SetLocalPositionAndRotation(new Vector3(.052f,.04f,.13f),Quaternion.identity);
            f.frame.localRotation=Quaternion.identity;
            f.frame.localScale=one;
            f.frame.localPosition=e.kind==4?up*.86f:zero;
            if(f.projectile)f.projectile.gameObject.SetActive(false);
            f.Flash(null);
        }

        void FaunaCorpse(Foe e)
        {
            var f=e.fauna;
            var root=f.frame;
            float t=Clamp01(e.death);
            f.Flash(e.hit>.46f?archive.damage:null);
            if(f.projectile)f.projectile.gameObject.SetActive(false);
            float scale=Max(.001f,1-SmoothStep(0,1,(t-.58f)/.42f));
            root.localScale=one*scale;
            if(e.kind==4){
                tumble.SampleAnimation(f.skeleton,t*tumble.length);
                root.localPosition=up*Lerp(f.fallFrom,0,t*t*2);
            }else if(e.kind==5){
                root.localPosition=up*Lerp(f.fallFrom,0,t*t*3);
                root.localScale=Scale(one*scale,new Vector3(1+t*.48f,Max(.02f,1-t*1.38f),1+t*.48f));
            }else{
                e.rig.Pose(0,-1,0,0,e.hit,t,false);
                root.localPosition=new Vector3(.45f*t,.9f*(1-t),.72f);
                root.localRotation=Quaternion.Euler(-87+85*t,24*t,49*t);
            }
        }
    }
}
