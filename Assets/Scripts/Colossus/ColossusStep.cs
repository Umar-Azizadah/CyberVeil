using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    // All distances are in metres. The four parts share bearing origins with Stride.py.
    internal sealed class ColossusStep
    {
        readonly Transform wrist,palm;
        readonly Transform[] knuckles = new Transform[5], tips = new Transform[5];
        readonly Material iron,ivory,light,glow,roof;
        float t;
        bool walking;

        public ColossusStep(Shader lit, Shader unlit)
        {
            Material Alloy(string title,Color tint,bool hot=false)
            {
                var material=new Material(hot?unlit:lit){name=title};
                material.SetColor("_BaseColor",tint);
                if(!hot){
                    material.SetFloat("_Metallic",.42f);
                    material.SetFloat("_Smoothness",.5f);
                }
                return material;
            }
            iron=Alloy("Obsidian",new Color(.2f,.14f,.27f));
            roof=Alloy("Steeples",new Color(.44f,.34f,.51f));
            ivory=Alloy("Bone silver",new Color(.93f,.86f,1));
            light=Alloy("Watch fires",new Color(3.1f,1.45f,.27f),true);
            glow=Alloy("Exposed nerve",new Color(2.73f,.05f,3.25f),true);
            wrist=Part("Watchtown",null,Vector3.zero);
            palm=Part("Gauntlet",wrist,Vector3.zero);
            for(int i=0;i<5;i++){
                bool thumb=i==4;
                float size=thumb?.79f:1-Abs(i-1)*.083f;
                knuckles[i]=Part("Hinge",palm,thumb?new Vector3(7.5f,6,1.4f):new Vector3((i-1.5f)*4.75f,14,0));
                knuckles[i].localScale*=size;
                tips[i]=Part("Talon",knuckles[i],Vector3.up*6.5f);
            }
            Pose(0);
            wrist.gameObject.SetActive(false);
        }

        Transform Part(string key,Transform parent,Vector3 position)
        {
            var obj=Object.Instantiate(Resources.Load<GameObject>("Stride/"+key),parent,false);
            obj.transform.localPosition=position;
            foreach(var renderer in obj.GetComponentsInChildren<Renderer>()){
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++){
                    string name=slots[i]?slots[i].name.Split('.')[0]:"Iron";
                    slots[i]=name switch{"Ivory"=>ivory,"Light"=>light,"Glow"=>glow,"Slate"=>roof,_=>iron};
                }
                renderer.sharedMaterials=slots;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            return obj.transform;
        }

        // The skyline and forearm rise first. Each digit closes a little later.
        void Pose(float seconds)
        {
            float reach=SmoothStep(0,1,seconds/1.24f);
            float settle=SmoothStep(0,1,(seconds-1.24f)/1.68f);
            wrist.position=new Vector3(-33+6*reach-9*settle,-32+23*reach-16*settle,111+7*settle);
            wrist.rotation=Quaternion.Euler(-10,24,-18+14*reach-19*settle);
            palm.localRotation=Quaternion.Euler(5+18*settle,0,-13*reach+12*settle);
            for(int i=0;i<5;i++){
                float grip=SmoothStep(0,1,(seconds-.81f-.073f*i)/.73f);
                knuckles[i].localRotation=Quaternion.Euler(12-16*reach+61*grip,
                    i==4?-41:0,i==4?-49+37*grip:(1.5f-i)*(11-8*grip));
                tips[i].localRotation=Quaternion.Euler(8+74*grip,0,0);
            }
        }

        public void ResetStep()
        {
            walking=false;
            t=0;
            Pose(0);
        }

        public bool Tick(Vector3 pos,float dt)
        {
            bool visible=pos.z>41&&pos.z<132;
            if(wrist.gameObject.activeSelf!=visible)wrist.gameObject.SetActive(visible);
            if(!walking&&pos.z>=53)walking=true;
            if(!walking||t>=3)return false;
            float before=t;
            t+=dt;
            Pose(t);
            return before<1.24f&&t>=1.24f;
        }

        public void Dispose()
        {
            if(wrist)Object.Destroy(wrist.gameObject);
            Object.Destroy(iron);Object.Destroy(ivory);Object.Destroy(light);Object.Destroy(glow);Object.Destroy(roof);
        }
    }
}
