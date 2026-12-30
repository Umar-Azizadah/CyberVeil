using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    /// <summary>Samples the original monster skeletons on the combat clock.</summary>
    public sealed class BestiaryRig : MonoBehaviour
    {
        const string Path = "Bestiary/";
        static readonly int MainColor = Shader.PropertyToID("_MainColor");
        static readonly int RimColor = Shader.PropertyToID("_RimColor");
        static readonly int AmbientColor = Shader.PropertyToID("_AmbientColor");
        static readonly int SpecularColor = Shader.PropertyToID("_SpecularColor");
        readonly List<(Renderer renderer,Material skin)> surfaces = new();
        Material damage;
        Color wound, edge;
        bool flashing;
        readonly Dictionary<string,Material> metals = new Dictionary<string,Material>();
        readonly List<(Material material,Color tint,Color rim,Color ambient,Color specular)> skins = new();
        readonly Transform[] quills = new Transform[2], wings = new Transform[2], shoulders = new Transform[2];
        AnimationClip idle, walk, attack, slam, hurt, down, current;
        Transform frame, skeleton, head, witness, diadem, halo, carapace;
        Vector3 shellOffset;
        Transform[] joints;
        Vector3[] outgoingPosition;
        Quaternion[] outgoingRotation;
        bool small, king;
        Quaternion crownBind;
        float phase, clock, blend, scale, clockAngle;
        Vector3 recoil;
        float recoilWeight;
        public bool Ready { get; private set; }

        public void Init(int kind, Shader lit, Shader unlit)
        {
            if (Ready) return;
            small = kind == 1;
            king = kind == 3;
            string species = small ? "Mushroom" : "Golem";
            var model = Resources.Load<GameObject>(Path+species);
            var art = Archive.Load();
            var motions = Resources.Load<RuntimeAnimatorController>(Path+species+".motion");
            if (!model || !art || !art.player || !art.player.shader.isSupported || !motions) return;
            // The source controllers reference the original .anim assets by GUID.
            // The Mushroom sample controller omits idle entirely.
            if (small) idle = Resources.Load<AnimationClip>(Path+"SA_Mushroom_Idle");
            foreach (var clip in motions.animationClips)
            {
                if (!clip) continue;
                switch (clip.name)
                {
                    case "SA_Mushroom_Idle": case "SA_Golem_Idle": idle=clip; break;
                    case "SA_Mushroom_Walk": case "SA_Golem_Walk": walk=clip; break;
                    case "SA_Mushroom_Damage": case "SA_Golem_Damage": hurt=clip; break;
                    case "SA_Mushroom_Down": case "SA_Golem_Down": down=clip; break;
                    case "SA_Mushroom_Headbutt": case "SA_Golem_Hit": attack=clip; break;
                    case "SA_Golem_Hammer": slam=clip; break;
                }
            }
            if (!idle || !walk || !attack || !down || !hurt || (!small && !slam)) return;
            frame = new GameObject(king ? "Vesper" : species).transform;
            frame.SetParent(transform,false);
            scale = small ? 1.63f : king ? 2.43f : 1.43f;
            phase = transform.position.x*.33f + transform.position.z;
            clock = Repeat(phase,1);
            var actor = Instantiate(model,frame,false);
            var animator = actor.GetComponent<Animator>();
            if (animator) animator.enabled=false;
            var all = actor.GetComponentsInChildren<Transform>(true);
            Transform root = null;
            foreach (var node in all)
            {
                if (node.name=="root" && node.Find("hip")) root=node;
                if (node.name==(small ? "cap_root" : "head") && !node.GetComponent<Renderer>()) head=node;
                if (node.name=="shoulder_L" || node.name=="shoulder_R")
                    shoulders[frame.InverseTransformPoint(node.position).x<0 ? 0 : 1]=node;
            }
            if (!root || !head)
            {
                frame.gameObject.SetActive(false);
                Destroy(frame.gameObject);
                return;
            }
            skeleton = root.parent;
            joints = root.GetComponentsInChildren<Transform>(true);
            outgoingPosition = new Vector3[joints.Length];
            outgoingRotation = new Quaternion[joints.Length];
            // Use the same red silhouette as DamageHitEffect. Retain each renderer’s
            // original atlas and the distinct plate slots for the return to toon shader1.
            damage=art.damage;
            wound=damage ? damage.GetColor("_BaseColor") : new Color(.547f,0,0);
            edge=damage ? damage.GetColor(RimColor) : Color.red;
            var hide = Skin(small ? art.mushroom : art.golem);
            var armour = small ? hide : Skin(art.golemPlate,true);
            foreach (var renderer in actor.GetComponentsInChildren<Renderer>(true))
            {
                string part = renderer.name;
                renderer.sharedMaterial = (part=="arm" || part=="shoulder" || part=="foot") ? armour : hide;
                surfaces.Add((renderer,renderer.sharedMaterial));
                if (renderer is SkinnedMeshRenderer skin) skin.updateWhenOffscreen=true;
            }
            void Finish(string key, Color tint, bool luminous = false)
            {
                var m = new Material(art.player) { name=key };
                m.SetTexture("_MainTex",Texture2D.whiteTexture);
                m.SetColor(MainColor,tint);
                m.SetColor("_AmbientColor",luminous ? Color.white : new Color(.32f,.26f,.38f));
                m.SetColor("_SpecularColor",luminous ? tint : new Color(.38f,.29f,.39f));
                m.SetColor(RimColor,tint);
                metals.Add(key,m);
            }
            if (small || king)
            {
                Finish("Iron",king ? new Color(.19f,.12f,.29f) : new Color(.10f,.015f,.045f));
                Finish("Gold",king ? new Color(1,.64f,.23f) : new Color(.76f,.08f,.045f));
                Finish("Brass",king ? new Color(.62f,.26f,.14f) : new Color(.86f,.035f,.065f));
                Finish("Void",new Color(.03f,.01f,.06f));
                Finish("Light",new Color(2.3f,1.34f,.25f),true);
            }
            if (small) witness = Ornament("Witness");
            if (king)
            {
                Finish("Glow",Color.white,true);
                for (int i=0;i<2;i++) quills[i] = Ornament("Quill");
                crownBind = Quaternion.Inverse(head.rotation)*frame.rotation*Quaternion.Euler(-6,180,0);
                halo = Ornament("Corona");
                diadem = Ornament("Diadem");
                for (int i=0;i<2;i++) wings[i] = Ornament("Mantle");
            }
            Ready = true;
            Pose(0,-1,0,0,0,0,false);
        }

        Material Skin(Material source,bool plate=false)
        {
            var mat = new Material(source) {name=source.name+" • "+(king ? "Vesper" : "Veilborn")};
            // Preserve the original MushroomMaterial's crimson ambient band.
            // A pale fill here changes the spotted cap to dusty pink.
            if (king) mat.SetColor(AmbientColor,new Color(.91f,.73f,.81f,0));
            else if (!small)
            {
                mat.SetColor(AmbientColor,plate ? new Color(.93f,.14f,.18f) : new Color(.93f,.015f,.045f));
                mat.SetColor(MainColor,plate ? new Color(1,.38f,.34f) : new Color(1,.015f,.035f));
                mat.SetColor(RimColor,new Color(.97f,.12f,.13f));
                mat.SetColor(SpecularColor,new Color(1,.52f,.41f));
            }
            skins.Add((mat,mat.GetColor(MainColor),mat.GetColor(RimColor),mat.GetColor(AmbientColor),mat.GetColor(SpecularColor)));
            return mat;
        }

        internal void React(Vector3 direction,float weight)
        {
            // Resolve in the creature's own axes before movement or separation can
            // change the bearing. The boss braces and keeps its attack telegraph.
            recoil=transform.InverseTransformDirection(direction.normalized);
            recoilWeight=(king?.32f:small?1:.72f)*Lerp(.86f,1.54f,weight);
        }

        void DamageSkin(float hit,float blink,Color fire,float anticipation,bool surge)
        {
            bool solid=damage && hit>.46f;
            if(solid!=flashing)
            {
                flashing=solid;
                foreach(var part in surfaces)part.renderer.sharedMaterial=solid?damage:part.skin;
            }
            if(solid)return;
            float fade=SmoothStep(0,1,hit/.46f);
            foreach(var m in skins)
            {
                Color rim=m.rim+fire*(.36f*anticipation+.53f*blink+(king&&surge?.32f:0));
                m.material.SetColor(MainColor,Color.Lerp(m.tint,wound,fade));
                m.material.SetColor(RimColor,Color.Lerp(rim,edge,fade));
                m.material.SetColor(AmbientColor,Color.Lerp(m.ambient,new Color(.925f,0,0,0),fade));
                m.material.SetColor(SpecularColor,Color.Lerp(m.specular,Color.clear,fade));
            }
        }

        Transform Ornament(string id)
        {
            var source = Resources.Load<GameObject>(Path+id);
            if (!source) return null;
            var ornament = Instantiate(source,frame,false);
            foreach (var renderer in ornament.GetComponentsInChildren<Renderer>())
            {
                var slots = renderer.sharedMaterials;
                for (int i=0;i<slots.Length;i++)
                    slots[i] = slots[i] && metals.TryGetValue(slots[i].name,out var m) ? m : metals["Iron"];
                renderer.sharedMaterials = slots;
            }
            return ornament.transform;
        }

        // Capture the outgoing pose once, then crossfade over ~100ms without
        // retaining an Animator graph or firing legacy ExecuteAttack events.
        void Sample(AnimationClip clip,float seconds)
        {
            if (current!=clip)
            {
                blend = current ? 0 : 1;
                current = clip;
                for (int i=0;i<joints.Length;i++)
                    joints[i].GetLocalPositionAndRotation(out outgoingPosition[i],out outgoingRotation[i]);
            }
            clip.SampleAnimation(skeleton.gameObject,seconds);
            if (blend>=1) return;
            blend=Min(1,blend+Time.deltaTime*(clip==hurt ? 26 : clip==down ? 16 : 10));
            float u=SmoothStep(0,1,blend);
            for (int i=0;i<joints.Length;i++)
            {
                var joint=joints[i];
                joint.SetLocalPositionAndRotation(Vector3.Lerp(outgoingPosition[i],joint.localPosition,u),
                    Quaternion.Slerp(outgoingRotation[i],joint.localRotation,u));
            }
        }

        public void Pose(float speed,float swing,int move,float blink,float hit,float death,bool surge)
        {
            if (!Ready) return;
            hit=Clamp01(hit);
            death=Clamp01(death);
            speed=Clamp01(speed);
            bool moving=speed>.08f;
            bool striking=swing>=0;
            float wind=striking ? Clamp01(swing/.46f) : 0;
            float recover=Clamp01((swing-.46f)/.54f);
            bool hammer=!small && move!=0;
            float t=Time.time+phase;
            float breath=Sin(2.82f*t);
            if (death>0) Sample(down,Min(death*(small ? 2.4f : 1.7f),down.length-.01f));
            else if (striking)
            {
                var action=small || move==0 ? attack : slam;
                // Headbutt crosses the centre at 1.25s, the two fists land
                // at 1.83s. Keep contact at .46 across difficulty and surge.
                float contact=small ? 1.25f : action==slam ? 1.83f : .49f;
                // Hang briefly at the top, then accelerate into contact. The
                // hammer takes longer to lift back out of the floor.
                float draw=wind+(hammer?.135f:.095f)*Sin(2*PI*wind);
                float lift=hammer ? recover*(.55f+.45f*recover) : recover;
                float time=swing<=.46f ? draw*contact : Lerp(contact,action.length-.01f,lift);
                Sample(action,time);
            }
            else if (hit>.05f && !king) Sample(hurt,Min(.75f*(1-hit),hurt.length-.01f));
            else
            {
                clock+=Time.deltaTime*(moving ? Lerp(1,small ? 2.26f : king ? 1.51f : 1.91f,speed) : 1);
                var loop=moving ? walk : idle;
                Sample(loop,Repeat(clock,loop.length));
            }
            float anticipation=wind*(1-SmoothStep(0,1,(swing-.38f)/.13f));
            float impact=SmoothStep(0,1,(wind-.74f)/.26f)*(1-SmoothStep(0,1,recover/(hammer?.54f:.36f)));
            float crouch=SmoothStep(0,1,wind/.68f)*(1-SmoothStep(0,1,(wind-.72f)/.28f));
            float kick=recoilWeight*(striking?.52f:1)*hit*(1-.51f*Sin(2*PI*hit));
            frame.localScale=Vector3.one*scale*Max(.001f,1-SmoothStep(0,1,(death-.63f)/.37f));
            frame.localPosition=new Vector3(0,0,(small ? .39f : .15f)*impact-(small?.12f:.065f)*crouch)
                +recoil*(.136f*kick);
            frame.localRotation=Quaternion.Euler((small?6:3)*impact-4*crouch+recoil.z*11*kick,
                (hammer?5:-4)*crouch+recoil.x*8*kick,-recoil.x*14*kick);
            if(!king&&striking&&death<=0)
            {
                // Keep both feet planted during the draw. The cap compresses,
                // then springs over the leading foot. A hammer rocks back
                // on its heels and drives through the floor with the shoulders.
                float load=SmoothStep(0,1,wind/.47f)*(1-SmoothStep(0,1,(wind-.65f)/.31f));
                float release=SmoothStep(0,1,(wind-.645f)/.35f)*(1-SmoothStep(0,1,recover/.56f));
                float arc=Sin(PI*InverseLerp(.6f,1,wind));
                if(small){
                    frame.localScale=Vector3.Scale(frame.localScale,new Vector3(1+.085f*load,1-.19f*load+.07f*arc,1+.09f*load));
                    frame.localPosition+=new Vector3(0,arc*.33f,.17f*release-.145f*load);
                    frame.localRotation*=Quaternion.Euler(-15*load+12*release,0,7*load);
                }else{
                    frame.localPosition+=new Vector3(0,-.065f*load,(hammer?.34f:.21f)*release-.22f*load);
                    frame.localRotation*=Quaternion.Euler((hammer?-13:-6)*load+8*release,0,hammer?0:7*(load-release));
                }
            }
            Color fire=surge ? new Color(3.45f,.29f,.035f) :
                king ? new Color(2.13f,.09f,1.42f) : new Color(2.2f,.63f,.08f);
            fire*=1+breath*.1f+.58f*anticipation+.31f*impact;
            DamageSkin(hit,blink,fire,anticipation,surge);
            if (carapace)
                carapace.localPosition=transform.InverseTransformPoint(head.position)+shellOffset;
            if (king) metals["Glow"].SetColor(MainColor,fire);
            if (king || small) Adorn(t,breath,anticipation,impact,death,surge);
        }

        // Bind to the animated joint, retaining the art's forward direction
        // regardless of differences in the two original FBX bone orientations.
        internal void BindShell(Transform shell,Vector3 offset)
        {
            carapace=shell;
            shellOffset=offset;
            shell.localPosition=transform.InverseTransformPoint(head.position)+offset;
        }

        void Adorn(float time,float breath,float wind,float impact,float death,bool surge)
        {
            Vector3 h=frame.InverseTransformPoint(head.position);
            if (small)
            {
                if (witness) witness.SetLocalPositionAndRotation(h+new Vector3(.036f*Sin(time),.192f+.035f*breath,.04f),
                    Quaternion.Euler(-14,180+Sin(time*1.8f)*19,21*breath+wind*55));
                return;
            }
            if (diadem) diadem.SetLocalPositionAndRotation(h,Quaternion.Inverse(frame.rotation)*head.rotation*crownBind);
            if (halo) halo.SetLocalPositionAndRotation(new Vector3(h.x*.4f,Max(1.44f,h.y-.33f),-.82f),
                Quaternion.Euler(0,180,clockAngle+impact*7));
            if (king) clockAngle=Repeat(clockAngle+Time.deltaTime*(surge ? 35 : 11),360);
            for (int i=0;i<2;i++)
            {
                float s=i*2-1;
                if (quills[i])
                {
                    quills[i].localScale=Vector3.one*(king ? 1.69f : 1.29f);
                    Vector3 shoulder=shoulders[i] ? frame.InverseTransformPoint(shoulders[i].position)
                        : h+new Vector3(.61f*s,-.315f,0);
                    quills[i].SetLocalPositionAndRotation(shoulder+new Vector3(.055f*s,.268f,-.082f),
                        Quaternion.Euler(-18,180,s*(24+wind*10)));
                }
                if (wings[i])
                {
                    wings[i].localScale=new Vector3(-s,1,1);
                    wings[i].SetLocalPositionAndRotation(h+new Vector3(.46f*s,-.41f,-.65f),
                        Quaternion.Euler(0,180-s*(23+breath*5-19*wind+23*impact),s*(39*death-12*wind+6*breath)));
                }
            }
        }

        void OnDestroy()
        {
            foreach (var m in metals.Values) Destroy(m);
            foreach (var m in skins) Destroy(m.material);
        }
    }
}
