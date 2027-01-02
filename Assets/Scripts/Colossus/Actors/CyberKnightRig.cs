using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    // Keep the original FBX silhouette and paint; only the movement is new.
    // The rig faces local +Z and the root remains under gameplay control.
    public sealed class CyberKnightRig : MonoBehaviour
    {
        static readonly int MainColor = Shader.PropertyToID("_MainColor");
        static readonly int RimColor = Shader.PropertyToID("_RimColor");
        static readonly string[] Names = {
            "Pelvis", "Abdomen", "Chest", "Helmet",
            "Right shoulder", "Right elbow", "Left shoulder", "Left elbow",
            "Right hip", "Right knee", "Left hip", "Left knee"
        };
        static readonly int[] Parents = { -1,0,1,2, 2,4,2,6, -1,8,-1,10 };
        readonly Transform[] bone = new Transform[12], axe = new Transform[2];
        readonly Vector3[] pivot = new Vector3[12];
        Transform body;
        Mesh porcelain, arcane;
        Material armour, metal, handleWrap, core;
        Color shellTint, edgeTint;
        float phase, drawn, ready, surgeAmount, charge;
        float bank, traction, recoil, preload;
        Vector3 previousPosition, previousFacing;
        bool charging;

        public Vector3 Tip => BladeTip(0);
        public Vector3 LeftTip => BladeTip(1);
        Vector3 BladeTip(int index) => axe[index] ? axe[index].TransformPoint(0,1.24f,.07f) : transform.position;

        Transform Joint(string label, Transform parent)
        {
            var joint = new GameObject(label) { layer = gameObject.layer }.transform;
            joint.SetParent(parent,false);
            return joint;
        }

        public void Init(Shader lit, Shader unlit)
        {
            if (body) return;
            body = Joint("CyberKnight",transform);
            var art=Archive.Load();
            armour = new Material(art.player) { name = "CyberKnight • playerMaterial" };
            // Keep toon shader1 and the original atlas. Cool the unlit facets
            // so the silver ridges can read against the visor and the gate.
            armour.SetColor("_AmbientColor",new Color(.69f,.705f,.82f,0));
            armour.SetColor(RimColor,new Color(.71f,.75f,1f,0));
            shellTint=armour.GetColor(MainColor);
            // The original blade and grip use the earlier graph. Keep their
            // texture mappings and migrate only the two live instances.
            metal=new Material(art.blade){shader=armour.shader,name="Axe • edge"};
            handleWrap=new Material(art.haft){shader=armour.shader,name="Axe • haft"};
            core=new Material(armour){name="Axe • inlay"};
            core.SetTexture("_MainTex",Texture2D.whiteTexture);
            core.SetColor(MainColor,new Color(.24f,.025f,.47f));
            edgeTint=metal.GetColor(MainColor);
            porcelain = ReadMesh("CyberKnight",true);
            arcane = ReadMesh("ArcaneAxe",false);
            var skin = body.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.bones = bone;
            skin.rootBone = body;
            skin.sharedMesh = porcelain;
            skin.sharedMaterial = armour;
            skin.quality = SkinQuality.Bone4;
            skin.localBounds = new Bounds(Vector3.up, new Vector3(2.8f,2.8f,2.8f));
            for (int i=0;i<2;i++)
            {
                axe[i] = Joint(i==0 ? "Arcane axe R" : "Arcane axe L",body);
                axe[i].gameObject.AddComponent<MeshFilter>().sharedMesh = arcane;
                axe[i].gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[]{metal,handleWrap,core};
            }
            previousPosition=transform.position;
            previousFacing=transform.forward;
            Pose(0,-1,0,0,0,0,false);
        }

        // FromPlayer.py retains the complete UV seams and three axe submeshes.
        static Vector3 XYZ(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        Mesh ReadMesh(string asset,bool skin)
        {
            var data = Resources.Load<TextAsset>("Knight/"+asset);
            using var r = new BinaryReader(new MemoryStream(data.bytes,false));
            int count = r.ReadInt32(), parts = r.ReadInt32();
            var mesh = new Mesh { name = asset };
            if(count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            if (skin)
            {
                var inverse = new Matrix4x4[bone.Length];
                for (int i=0;i<bone.Length;i++)
                {
                    int parent = Parents[i];
                    pivot[i] = XYZ(r);
                    bone[i] = Joint(Names[i],parent<0 ? body : bone[parent]);
                    bone[i].localPosition = parent<0 ? pivot[i] : pivot[i]-pivot[parent];
                    inverse[i] = Matrix4x4.Translate(-pivot[i]);
                }
                mesh.bindposes = inverse;
                body.localScale=XYZ(r);
            }
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            var weights = skin ? new BoneWeight[count] : null;
            for (int i=0;i<count;i++)
            {
                vertices[i] = XYZ(r);
                normals[i] = XYZ(r);
                uv[i] = new Vector2(r.ReadSingle(),r.ReadSingle());
                if (!skin) continue;
                weights[i] = new BoneWeight {
                    boneIndex0=r.ReadByte(), boneIndex1=r.ReadByte(), boneIndex2=r.ReadByte(), boneIndex3=r.ReadByte(),
                    weight0=r.ReadByte()/255f, weight1=r.ReadByte()/255f, weight2=r.ReadByte()/255f, weight3=r.ReadByte()/255f
                };
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.subMeshCount=parts;
            for(int j=0;j<parts;j++){
                var faces=new int[r.ReadInt32()];
                for(int i=0;i<faces.Length;i++)faces[i]=r.ReadInt32();
                mesh.SetTriangles(faces,j,false);
            }
            if (skin) mesh.boneWeights = weights;
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            if (!skin) mesh.UploadMeshData(true);
            return mesh;
        }

        static float Ease(float x) => SmoothStep(0,1,x);
        static Quaternion Turn(float pitch,float yaw,float roll) => Quaternion.Euler(pitch,yaw,roll);

        public void Pose(float speed,float swing,int move,float blink,float hit,float death,bool surge)
        {
            if (!body) return;
            float dt = Min(.055f,Time.deltaTime);
            speed = Clamp01(speed);
            hit = Clamp01(hit);
            blink = Clamp01(blink);
            float fall = Ease(death);
            float breath = Sin(Time.time*3.25f);
            // Root movement belongs to gameplay. Do not keep running at a wall
            // or wind the legs through an entire step on teleport / respawn.
            var travel=transform.position-previousPosition;
            travel.y=0;
            var facing=transform.forward;
            float turn=Vector3.Cross(previousFacing,facing).y;
            previousFacing=facing;
            previousPosition=transform.position;
            float moving=travel.sqrMagnitude>.0000001f && travel.sqrMagnitude<1 && blink<=0 ? speed : 0;
            traction=MoveTowards(traction,moving,dt*12);
            bank=Lerp(bank,Clamp(turn/Max(.001f,dt*7),-1,1)*traction,1-Exp(-12*dt));
            phase=Repeat(phase+dt*(7+11*traction)*Clamp01(traction*4),2*PI);
            float cycle=Sin(phase);
            float stride=cycle*traction;
            float airborne=cycle*stride;
            bool heavy = move==2;
            bool attacking = swing>=0;
            float t = Clamp01(swing);
            // A held heavy repeatedly presents the anticipation pose. Keep the
            // arms there through release until the strike catches up.
            if (!attacking || !heavy || t>.205f) charging = false;
            if (heavy && Abs(t-.18f)<.0001f) charging = true;
            preload=charging ? Min(1,preload+dt*10) : 0;
            if (charging) t=.18f*preload;
            if(charging) charge=MoveTowards(charge,1,dt*1.15f);
            else if(!heavy||!attacking||t>.53f)charge=MoveTowards(charge,0,dt*7);
            surgeAmount = MoveTowards(surgeAmount,surge ? 1:0,dt*4.5f);
            ready = attacking || surge ? 1.1f : Max(0,ready-dt);
            drawn = MoveTowards(drawn,ready>0 ? 1:0,dt*(ready>0 ? 13f:3.4f));
            float draw = Ease(drawn);
            float weight = Min(Ease(t/.18f),Ease((1-t)/(heavy?.28f:.35f)));
            float impact = weight * Ease(1-Abs(t-.46f)/.14f);
            float sweep = Ease((t-.28f)/.36f);
            float direction = move==1 ? -1:1;
            // Hips turn first. The chest unwinds into contact at .46, then
            // the axes carry past it. Leave time for a heavy to settle low.
            float drive=heavy ? Ease((t-.263f)/.233f) : sweep;
            float load=weight*(1-drive);
            float follow=weight*drive;
            float settle=heavy ? Ease(1-Abs(t-.58f)/.205f) : 0;
            float yaw=Lerp(9*stride,heavy ? 6-12*drive : direction*(44-94*sweep),weight);
            float hipLead=heavy ? 0 : -8*direction*Ease(1-Abs(t-.36f)/.16f);
            recoil=MoveTowards(recoil,hit,dt*(hit>recoil?33:6));
            float pitch=traction*10+blink*21-recoil*19 + (heavy ? -(10+6*charge)*load+25*follow+5*settle : 4*load+11*follow);
            float roll=-stride*3-recoil*6-9*bank+weight*(heavy ? 0 : 9*direction*(sweep*2-1));
            float bend=heavy ? .059f*load+.072f*follow+.028f*settle : .035f*weight;
            float lift=airborne*.063f+.011f*breath-.035f*blink;
            float sideShift=heavy ? 0 : direction*(.045f*load-.053f*follow);
            Vector3 shift = new Vector3(-stride*.031f+sideShift+bank*.026f,lift-bend,
                -.057f*load+.092f*follow+.045f*impact-.062f*recoil);
            body.localPosition = new Vector3(0,fall*.565f,-fall*.13f);
            body.localRotation = Turn(-88*fall,0,20*fall);
            bone[0].localPosition = pivot[0]+shift;
            bone[0].localRotation = Turn(pitch*.35f,yaw*.30f+hipLead,roll*.34f);
            bone[1].localRotation = Turn(pitch*.45f,yaw*.35f,roll*.33f);
            bone[2].localRotation = Turn(pitch*.20f,yaw*.35f-hipLead,roll*.33f);
            bone[3].localRotation = Turn(-pitch*.63f+1.5f*breath,-yaw*.73f+bank*9,-roll*.6f);

            for (int i=0;i<2;i++)
            {
                int side = i==0 ? 1:-1;
                float step = stride*side;
                float raised = Max(0,side*Cos(phase))*traction;
                PlaceBoot(8+2*i,side,step,raised,airborne,shift,bend,weight,direction,heavy);
                float strike = heavy || side==direction ? weight : 0;
                float brace = weight-strike;
                int arm = 4+2*i;
                float shoulder = 30*step*(1-weight) + 22*brace - blink*25 + 16*recoil;
                shoulder = Lerp(shoulder,heavy ? Lerp(-16-10*charge,-69,drive)+14*settle : Lerp(26,-68,drive),strike);
                float open = Lerp(3*breath+draw*7+surgeAmount*6,heavy ? Lerp(37,6,drive) : Lerp(29,-14,drive),strike);
                bone[arm].localRotation = Turn(shoulder,-side*(4+drive*13*strike),side*open);
                bone[arm+1].localRotation = Turn(-15-draw*8-brace*20-10*impact,0,-side*5);
                HoldAxe(i,side,step,draw,strike,brace,sweep,t,heavy,settle);
            }
            armour.SetColor(MainColor,shellTint+new Color(1.15f,.24f,.38f,0)*hit);
            float energy=impact+charge+surgeAmount*.6f;
            metal.SetColor(MainColor,edgeTint+new Color(.63f,.09f,1.12f,0)*energy);
            handleWrap.SetColor(RimColor,new Color(1,1,1,0)+new Color(1,.04f,2,0)*energy);
        }

        void PlaceBoot(int hip,int side,float step,float raised,float airborne,Vector3 shift,float bend,
                       float weight,float direction,bool heavy)
        {
            float lead=side*direction*weight*(heavy?8:17);
            float flex=raised*67+10*airborne+350*bend;
            var thigh=Turn(-step*43-flex*.52f-lead,side*8-bank*6,side*(3+7*weight));
            var knee=Turn(flex,0,0);
            // These short boots share the shin bone. Project the heel and toe
            // from bind space to keep the low edge close to the walk surface.
            var boot=thigh*knee;
            var lower=thigh*(pivot[hip+1]-pivot[hip])+boot*new Vector3(0,-pivot[hip+1].y,0);
            float sole=lower.y-.056f*Abs((boot*Vector3.forward).y);
            var seat=pivot[hip]+new Vector3(shift.x*.62f+side*.033f*weight,shift.y*.65f,.035f*step+shift.z*.24f);
            float clearance=.067f*raised+.073f*airborne;
            seat.y+=Clamp(clearance-seat.y-sole,-.057f,.064f);
            bone[hip].SetLocalPositionAndRotation(seat,thigh);
            bone[hip+1].localRotation=knee;
        }

        void HoldAxe(int i,int side,float step,float draw,float strike,float brace,float sweep,float t,bool heavy,float settle)
        {
            // Rotate each handle about its own grip. During traversal the pair
            // crosses on the lower back, as in the original gameplay footage.
            var handle = axe[i];
            int elbow = 5+2*i;
            var socket = new Vector3(side*.432f,.418f,0);
            var fist = body.InverseTransformPoint(bone[elbow].TransformPoint(socket-pivot[elbow]));
            var carry = body.InverseTransformPoint(bone[1].TransformPoint(
                new Vector3(-side*.205f,.304f,-.245f-side*.037f)-pivot[1]));
            var sheathed = Quaternion.Inverse(body.rotation)*bone[1].rotation*
                Turn(0,0,-side*68)*Turn(0,side*90,0);
            float blend = Max(draw,strike);
            float idlePitch = 79-6*step-brace*12;
            float idleYaw = 130+step*14+surgeAmount*17;
            float pitch, heading, edge;
            if (heavy)
            {
                float down = Ease((t-.276f)/.199f);
                // Clear the crown on the draw. As the knees compress on
                // landing, lever the edge back so it rests at ground level.
                pitch = Lerp(42-3*charge,95,down)-3*settle;
                heading = Lerp(117,8,down)+charge*Sin(Time.time*19)*2*(1-down)+17*settle;
                edge = 0;
            }
            else
            {
                // Right axe cuts down, left rises through the return.
                pitch = 87+side*Lerp(-15,14,sweep);
                heading = Lerp(124,-77,Ease((t-.26f)/.298f));
                edge = -77+side*9;
            }
            // Recover around the outside of the helmet. The shortest arc from
            // the far side of a cut passes through the crown of this large head.
            var wielded = Turn(Lerp(idlePitch,pitch,strike),side*Lerp(idleYaw,heading,strike),0)
                * Turn(0,side*Lerp(58,edge,strike),0);
            handle.localPosition = Vector3.Lerp(carry,fist,blend);
            handle.localRotation = Quaternion.Slerp(sheathed,wielded,blend);
        }

        // Bring both grips onto the same haft before extending the original
        // double-edged mesh. Keeping its renderer preserves Blink's ownership
        // of visibility, the player's atlas and the emissive inlay.
        internal bool Joined { get; private set; }
        Color originalRim;
        internal void Greataxe(float angle,float grip,float size,float bank)
        {
            if(!Joined){
                originalRim=metal.GetColor(RimColor);
                Joined=true;
            }
            var twist=angle*grip;
            bone[0].localRotation=Turn(5*grip,twist*.28f,0);
            bone[1].localRotation=Turn(4*grip,twist*.32f,-twist*.052f);
            bone[2].localRotation=Turn(0,twist*.22f,0);
            bone[3].localRotation=Turn(-5*grip,-twist*.61f,0);
            var turn=Quaternion.AngleAxis(angle,Vector3.up);
            var radial=turn*Vector3.forward;
            var across=turn*Vector3.right;
            // A slight rise keeps the far cutting edge off the ground. Roll
            // the broad face toward the camera as the return stroke loads.
            var shaft=(radial+Vector3.up*(.105f+.035f*bank)).normalized;
            var edge=Quaternion.AngleAxis(-radial.x*(48+6*bank),shaft)*across;
            var rotation=transform.rotation*Quaternion.LookRotation(edge,shaft);
            var gripPoint=transform.TransformPoint(radial*.195f+Vector3.up*.37f);
            var reach=transform.TransformDirection(shaft);
            var root=gripPoint+reach*(1.22f*size);
            var scale=Vector3.Lerp(Vector3.one,new Vector3(1.9f,3.82f,4.6f)/body.lossyScale.y,size);
            for(int i=0;i<2;i++){
                int arm=4+i*2;
                int side=i==0?1:-1;
                var shoulder=bone[arm];
                var elbow=bone[arm+1];
                var socket=new Vector3(side*.432f,.418f,0)-pivot[arm+1];
                var gripTarget=gripPoint+reach*(side*.067f);
                var fist=elbow.TransformPoint(socket);
                var align=Quaternion.FromToRotation(fist-shoulder.position,gripTarget-shoulder.position);
                shoulder.rotation=Quaternion.Slerp(shoulder.rotation,align*shoulder.rotation,grip);
                var weapon=axe[i];
                weapon.position=Vector3.Lerp(weapon.position,root,grip);
                weapon.rotation=Quaternion.Slerp(weapon.rotation,rotation,grip);
                weapon.localScale=scale;
            }
            bool visible=grip<.999f;
            if(axe[1].gameObject.activeSelf!=visible)axe[1].gameObject.SetActive(visible);
            metal.SetColor(MainColor,edgeTint+new Color(.72f,.31f,.06f,0)*size);
            metal.SetColor(RimColor,Color.Lerp(originalRim,new Color(3.6f,1.52f,.42f),grip));
            core.SetColor(MainColor,Color.Lerp(new Color(.24f,.025f,.47f),new Color(3,1.1f,.21f),grip));
        }

        internal void ReleaseGreataxe()
        {
            if(!Joined)return;
            Joined=false;
            axe[0].localScale=axe[1].localScale=Vector3.one;
            axe[1].gameObject.SetActive(true);
            metal.SetColor(RimColor,originalRim);
            core.SetColor(MainColor,new Color(.24f,.025f,.47f));
        }

        void OnDestroy()
        {
            if (porcelain) Destroy(porcelain);
            if (arcane) Destroy(arcane);
            if (armour) Destroy(armour);
            if (metal) Destroy(metal);
            if (core) Destroy(core);
            if (handleWrap) Destroy(handleWrap);
        }
    }
}
