using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    // Authored in Tools/Colossus/Chancel.py. Separate moving parts share the
    // same imported meshes. The original level and its routes stay editable.
    internal sealed class Chancel
    {
        readonly Transform root,lens;
        readonly Material iron,edge,steel,sap,artery;
        readonly List<Renderer> piers=new();
        readonly List<Drive> drives=new();
        readonly Transform inside,skyline;

        public Chancel(Shader lit, Shader unlit)
        {
            lens=Camera.main.transform;
            root=new GameObject("Veymar   /   the thoracic vault").transform;
            inside=Assembly("Thoracic vaults",root);
            skyline=Assembly("Cathedral district",root);

            Material Coat(string title,Color tint,float metal,float gloss)
            {
                var surface=new Material(metal<0?unlit:lit){name=title,enableInstancing=true};
                surface.SetColor("_BaseColor",tint);
                if(metal>=0){
                    surface.SetFloat("_Metallic",metal);
                    surface.SetFloat("_Smoothness",gloss);
                }
                return surface;
            }
            iron=Coat("Blued iron",new Color(.19f,.15f,.23f),.5f,.42f);
            edge=Coat("Gunmetal",new Color(.41f,.39f,.52f),.54f,.46f);
            steel=Coat("Worn bevels",new Color(.79f,.78f,.84f),.38f,.56f);
            sap=Coat("The night watch",new Color(.36f,.27f,1.54f),-1,0);
            artery=Coat("The infection",new Color(1.83f,.047f,.088f),-1,0);

            // The nave portal sits underneath the suspended blue pendant.
            // The lower silhouette on the left leaves space for the old lung.
            Span(inside,new Vector3(0,-.35f,22.9f),1,.85f);
            Engine(new Vector3(12.44f,6.42f,18.37f),3,1,.64f);
            // A second, heavier pump serves the damaged right lung. Its axle
            // sits outside the shrine approach and the far support goes east.
            Engine(new Vector3(41.84f,7.43f,28.83f),17,1.09f,.46f);
            // A ruined choir beyond the upper crossing. Its silhouette projects
            // through the canopies on the way up from the orchard.
            Span(inside,new Vector3(-31.8f,-3,53),1.51f,1);
            // Recede around the heart, preserving the negative space between
            // the moving hand, sun and face. Descending spires follow the ribs.
            Span(skyline,new Vector3(54,-22,139),2.52f,.98f,true);
            Tower(skyline,new Vector3(37,-17,144),1.44f,true);
            Tower(skyline,new Vector3(44,-19,139),1.82f,true);
            Tower(skyline,new Vector3(65,-20,136),1.67f,true);
            Tower(skyline,new Vector3(-53,-16,129),1.68f,true);
            Tower(skyline,new Vector3(-46,-23,133),1.95f,true);
            Tower(skyline,new Vector3(-42,-22,138),1.47f,true);
            Tick(Vector3.zero,0);
        }

        static Transform Assembly(string label,Transform parent)
        {
            var group=new GameObject(label).transform;
            group.SetParent(parent,false);
            return group;
        }

        Renderer Part(string key,Transform parent,bool distant=false)
        {
            var model=Object.Instantiate(Resources.Load<GameObject>("Chancel/"+key),parent,false);
            var r=model.GetComponentInChildren<Renderer>();
            var slots=r.sharedMaterials;
            for(int i=0;i<slots.Length;i++){
                string name=slots[i]?slots[i].name.Split('.')[0]:"Iron";
                slots[i]=name switch{
                    "Ivory"=>distant?edge:steel,"Slate"=>distant?iron:edge,
                    "Glow"=>sap,"Light"=>artery,_=>iron
                };
            }
            r.sharedMaterials=slots;
            if(distant)r.shadowCastingMode=ShadowCastingMode.Off;
            return r;
        }

        void Tower(Transform anchor,Vector3 p,float size,bool distant=false)
        {
            var pier=Assembly("Pinnacle",anchor);
            pier.localPosition=p;
            pier.localScale=Vector3.one*size;
            var r=Part("Buttress",pier,distant);
            if(!distant)piers.Add(r);
        }

        void Span(Transform anchor,Vector3 p,float size,float height,bool distant=false)
        {
            var span=Assembly("Rib vault",anchor);
            span.localPosition=p;
            span.localScale=new Vector3(size,height*size,size);
            Part("Vault",span,distant);
            Tower(span,Vector3.left*7.2f,1,distant);
            Tower(span,Vector3.right*7.2f,1,distant);
        }

        sealed class Drive
        {
            public Transform wheel,rod,piston;
            public float speed;

            public void Step(float now)
            {
                // Exact slider-crank. The wrist pin follows the flywheel,
                // the outer joint stays on the barrel axis throughout.
                const float radius=1.97f,length=6.6f;
                float angle=now*speed;
                float x=Cos(angle)*radius,y=Sin(angle)*radius;
                float dx=Sqrt(length*length-y*y);
                wheel.localRotation=Quaternion.Euler(0,0,angle*Rad2Deg);
                rod.SetLocalPositionAndRotation(new Vector3(x,y,-1.25f),
                        Quaternion.Euler(0,0,Atan2(-y,dx)*Rad2Deg));
                piston.localPosition=new Vector3(x+dx,0,-1.25f);
            }
        }

        void Engine(Vector3 place,float yaw,float size,float speed)
        {
            var bank=Assembly("Pressure regulator",inside);
            var drive=new Drive{speed=speed,wheel=Assembly("Rotor",bank),
                rod=Assembly("Throw",bank),piston=Assembly("Plunger",bank)};
            var wheel=Part("Escapement",drive.wheel);
            var rod=Part("Coupler",drive.rod);
            var piston=Part("Piston",drive.piston);
            var housing=Assembly("Cylinder",bank);
            var support=Part("Gantry",housing);
            // Detect the FBX importer's handedness before moving the assembly.
            // Placement nodes remain in the coordinate system used by Forge.
            var axes=new Vector3(Sign(rod.bounds.center.x),1,-Sign(wheel.bounds.center.z));
            foreach(var r in new[]{wheel,rod,piston,support}){
                // The moving piston can cross the boom behind the Knight in
                // the Lung. Test each part after its crank has been sampled.
                piers.Add(r);
                var asset=r.transform;
                while(asset.parent!=bank&&asset.parent.parent!=bank)asset=asset.parent;
                asset.localScale=Vector3.Scale(asset.localScale,axes);
            }
            bank.SetLocalPositionAndRotation(place,Quaternion.Euler(0,yaw,0));
            bank.localScale=Vector3.one*size;
            drives.Add(drive);
        }

        public void Tick(Vector3 pos,float time,float contraction=0,float oxygen=0)
        {
            bool interior=pos.z<86,exterior=pos.z>14;
            if(inside.gameObject.activeSelf!=interior)inside.gameObject.SetActive(interior);
            if(skyline.gameObject.activeSelf!=exterior)skyline.gameObject.SetActive(exterior);
            if(!interior)return;
            foreach(var drive in drives)drive.Step(time);
            var blood=Color.Lerp(new Color(1.62f,.047f,.088f),new Color(.29f,.19f,1.31f),oxygen);
            artery.SetColor("_BaseColor",blood*(1+.49f*contraction));
            if(!lens)return;
            var anchor=pos+Vector3.up*2;
            var gap=lens.position-anchor;
            var ray=new Ray(anchor,gap);
            foreach(var r in piers){
                var b=r.bounds;
                b.Expand(1.35f);
                r.forceRenderingOff=b.Contains(lens.position)||(b.IntersectRay(ray,out float d)&&d<gap.magnitude);
            }
        }

        // Called by the isolated soak test after each orbit sample.
        internal int CheckSight(Vector3 pivot)
        {
            int count=0;
            var gap=pivot+Vector3.up*2-lens.position;
            var sight=new Ray(lens.position,gap);
            foreach(var part in piers){
                var b=part.bounds;
                if(!b.Contains(lens.position)&&(!b.IntersectRay(sight,out var t)||t>gap.magnitude))continue;
                if(!part.forceRenderingOff)throw new System.InvalidOperationException("Blocked view at "+part.name);
                count++;
            }
            return count;
        }

        public void Dispose()
        {
            if(root)Object.Destroy(root.gameObject);
            Object.Destroy(iron);Object.Destroy(edge);Object.Destroy(steel);
            Object.Destroy(sap);Object.Destroy(artery);
        }
    }
}
