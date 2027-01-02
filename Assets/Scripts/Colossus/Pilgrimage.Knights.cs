using UnityEngine;
using CyberVeil.Core;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        internal static string SignatureName(int role) => role switch {
            0 => "Sunder", 1 => "Phantom", 2 => "Gravity", 3 => "Starfall", _ => ""
        };
        internal static string SupportName(int role) => role switch {
            0 => "Guardbreak", 1 => "Decoys", 2 => "Recall axe", 3 => "Skystrike", _ => ""
        };
        internal static string PassiveText(int role) => role switch {
            0 => "Axe blows stagger foes longer.",
            1 => "Blink recovers sooner.",
            2 => "Axe swings reach farther.",
            3 => "Charged hits launch small foes.", _ => ""
        };
        internal static string SignatureText(int role) => role switch {
            0 => "Slam both axes down to break the line.",
            1 => "Cut through foes. Press again to return.",
            2 => "Pull in nearby foes and crush them.",
            3 => "Leap and dive onto your target.", _ => ""
        };
        internal static string SupportText(int role) => role switch {
            0 => "Shatter guards ahead of you.",
            1 => "Decoys draw pursuers away.",
            2 => "An axe cuts out and back.",
            3 => "A diving ally strikes your target.", _ => ""
        };

        const int SpringBit=128;
        float SignatureInterval => run.role switch {0=>4.2f,1=>3.4f,2=>5.6f,_=>4.8f};
        int SignatureCharges => (run.signatureCD<=0?1:0)+(run.spare?1:0);
        bool AnchorReady => anchorTime>0;
        float readyCue;
        bool signatureShown;
        float anchorTime,castTime,castLength,signatureBuffer;
        Vector3 phaseAnchor,castPoint,castAim;
        bool castHit;

        // Charge only from a connected player action. Neither a cleave through a
        // dozen targets nor an echo from a relic can charge an entire call.
        void ChargeSupport(float amount)
        {
            if(CampaignRun&&run.support>=0&&!CampaignHeart){
                if(run.supportCharge<100&&run.supportCharge+amount>=100)readyCue=3.2f;
                run.supportCharge=Min(100,run.supportCharge+amount);
            }
        }

        void TickKnightActions(Intent cmd,float dt)
        {
            readyCue=Max(0,readyCue-dt);
            if(!signatureShown&&hitCount>0){
                signatureShown=true;
                if(SignatureCharges>0&&run.supportCharge<100)readyCue=3.2f;
            }
            if(run.signatureCD>0){
                run.signatureCD=Max(0,run.signatureCD-dt);
                if(run.signatureCD==0&&!run.spare&&(run.relics&SpringBit)!=0){
                    run.signatureCD=SignatureInterval;
                    run.spare=true;
                }
            }
            if(anchorTime>0){
                anchorTime-=dt;
                var axis=Quaternion.AngleAxis(clock*115,up)*forward;
                float radius=.58f+.3f*Clamp01(anchorTime);
                fx.Ring(phaseAnchor+up*.14f,radius,.08f,counterBlue,axis,155);
                fx.Ring(phaseAnchor+up*.14f,radius,.08f,veil,-axis,155);
                fx.Crown(phaseAnchor+up*.48f,counterBlue,Clamp01(anchorTime/2.8f));
            }
            signatureBuffer=cmd.phantom?.18f:Max(0,signatureBuffer-dt);
            if(!CampaignHeart&&cmd.gravity&&run.support>=0&&run.supportCharge>=100&&callLeft<=0)
                Summon();
            if(callLeft>0)TickSummon(dt);
        }

        // The actual rig plays its heavy animation. Only the time to contact
        // changes between the overhead, the gravity collapse and the dive.
        bool KnightSignature(Vector3 heading,float dt)
        {
            var body=knight.transform;
            if(castTime<=0){
                if(signatureBuffer<=0||(!AnchorReady&&SignatureCharges==0))return false;
                signatureBuffer=0;
                signatureShown=true;
                if(run.supportCharge<100)readyCue=0;
                if(!AnchorReady){
                    if(run.signatureCD<=0)run.signatureCD=SignatureInterval;
                    else run.spare=false;
                }
                charge=buffer=heavyBuffer=contactPower=stride=0;
                swing=-1;move=2;counterSwing=chargeReleased=tempered=false;
                var target=focus??Closest(9);
                castAim=target!=null?(target.p-pos).normalized:heading;
                if(castAim.sqrMagnitude<.001f)castAim=body.forward;
                body.forward=castAim;
                if(GuildDriving)Debug.Log("CV SIGNATURE "+SignatureName(run.role));
                if(run.role==1){
                    PhaseCut(target);
                    return true;
                }
                castLength=run.role==0?.55f:run.role==2?.63f:.68f;
                castTime=castLength;
                castHit=false;
                float distance=target==null?6:Max(.2f,Distance(target.p,pos)-.65f);
                castPoint=city.Move(pos,castAim*(run.role==3?Min(distance,8):run.role==2?2.4f:1.6f));
                invincible=Max(invincible,castLength*.68f);
                effects.RevealAxes();
                if(run.role==2){
                    fx.Gravity(castPoint);music.Cue("gravity");
                }else{
                    music.Attack(2,1,castLength*.62f);
                    if(run.role==3)fx.Wave(pos+up*.12f,2.4f,frost,.29f,.13f);
                }
            }

            state.ChangeState(CharacterState.Attacking);
            castTime=Max(0,castTime-dt);
            float t=1-castTime/castLength;
            swing=t<.62f?ContactPhase*t/.62f:Lerp(ContactPhase,1,(t-.62f)/.38f);
            if(!castHit){
                if(run.role==3){
                    pos=city.Move(pos,ClampMagnitude(castPoint-pos,dt*22));
                    fx.Ring(castPoint+up*.15f,4.5f*(1-t),.1f,frost);
                }else if(run.role==2){
                    foreach(var e in foes){
                        if(!Available(e)||e==boss||IsGuardian(e)||(e.p-castPoint).sqrMagnitude>81)continue;
                        // Keep already telegraphed attacks honest. Heavy guardians
                        // are struck by the collapse but never leave their arena.
                        if(e.wind>0||e.room==5)continue;
                        e.p=city.Move(e.p,ClampMagnitude(castPoint-e.p,dt*23));
                        e.stagger=Max(e.stagger,.16f);
                    }
                }else{
                    fx.Charge(.8f+t*.3f);
                    fx.Ring(castPoint+up*.08f,1.9f-t*2,.105f,amber,castAim,165);
                }
                if(t>=.62f){
                    castHit=true;
                    pinAxes=true;
                    ResolveSignature();
                }
            }
            if(castTime<=0)swing=-1;
            return true;
        }

        void PhaseCut(Foe target)
        {
            bool returning=AnchorReady;
            Vector3 start=pos;
            if(returning){
                pos=city.Move(pos,phaseAnchor-pos);
                anchorTime=0;
            }else{
                phaseAnchor=start;anchorTime=2.8f;
                pos=city.Move(pos,castAim*(target==null?6:Distance(start,target.p)+1.85f));
            }
            // Movement respects both the walkable grid and the current
            // encounter. Damage must end at the actual destination.
            ConfineEncounter();
            if(CampaignHeart&&awakeBoss&&pos.z<91)pos.z=91;
            var dir=(pos-start).normalized;
            if(dir.sqrMagnitude>.01f)knight.transform.forward=dir;
            foreach(var e in foes){
                if(!Available(e)||ToSeam(e.p,start,pos)>4.41f)continue;
                Damage(e,returning?52:76,veil,dir*3,Strike.Phantom);
            }
            invincible=Max(invincible,.38f);
            fx.Phantom(start,pos);fx.Blink(start);effects.Blink(city.Surface(start));
            effects.Cut(city.Surface(start),knight.transform.forward,1,.5f);
            fx.Spray(pos+up,frost,14,4);music.Cue("phantom");
        }

        void ResolveSignature()
        {
            bool overhead=run.role==0,gravity=run.role==2;
            var center=run.role==3?pos:castPoint;
            var tint=overhead?amber:gravity?veil:frost;
            float radius=overhead?4.1f:gravity?4.7f:5.1f;
            foreach(var e in foes){
                if(!Available(e))continue;
                var delta=e.p-center;
                if(delta.sqrMagnitude>radius*radius||
                    overhead&&Dot(e.p-pos,castAim)<-.85f)continue;
                float raw=overhead?175:gravity?86:e.loft>0?178:118;
                e.loft=0;
                Damage(e,raw*(surge>0?1.25f:1),tint,delta.normalized*(gravity?3:14),
                    gravity?Strike.Gravity:Strike.Charge);
            }
            fx.Wave(center+up*.18f,radius,tint,.3f,.19f,castAim,overhead?205:360);
            fx.Spray(center+up*.22f,tint,34,10);
            effects.Cut(city.Surface(pos),castAim,2,1);
            effects.Hit(city.Surface(center),false,true);
            if(overhead){
                var side=Cross(up,castAim);
                for(int i=-1;i<=1;i+=2){
                    var p=center+side*i*.46f;
                    fx.Strand(p-castAim+up*.12f,p+castAim*3.5f,amber,clock);
                    fx.Scuff(p,castAim,1.3f,true);
                }
            }
            music.Cue("slam");
            Kick(-castAim,.13f,.08f,-1.6f);
        }

        // Render-only lifts keep pathfinding, hit tests and camera tracking in
        // the existing ground plane, including directly beside stairs and seals.
        void PresentKnightActions()
        {
            if(!CampaignRun)return;
            if(castTime>0&&run.role==3&&hp>0){
                float t=Clamp01((1-castTime/castLength)/.62f);
                knight.transform.position+=up*(10*t*(1-t));
            }
            foreach(var e in foes)
                if(e.loft>0&&e.hp>0){
                    float t=e.loft/.74f;
                    e.rig.transform.position+=up*(7.6f*t*(1-t));
                }
        }

        float callLeft,callLength;
        Vector3 callOrigin,callPoint,callAim,axePrevious,lureLeft,lureRight;
        readonly System.Collections.Generic.HashSet<Foe> axeContacts=new();
        bool callLanded,returningAxe;
        void Summon()
        {
            run.supportCharge=0;
            readyCue=0;
            callLeft=callLength=run.support switch {0=>.58f,1=>3.15f,2=>.95f,_=>.78f};
            callLanded=returningAxe=false;
            axeContacts.Clear();
            var target=focus??Closest(11);
            callAim=target!=null?(target.p-pos).normalized:knight.transform.forward;
            if(callAim.sqrMagnitude<.01f)callAim=knight.transform.forward;
            callOrigin=axePrevious=pos;
            callPoint=city.Move(pos,callAim*(run.support switch {
                0=>2,1=>2,2=>11,_=>target==null?4:Distance(pos,target.p)
            }));
            var side=Cross(up,callAim);
            lureLeft=city.Move(callPoint,-side*2.4f);
            lureRight=city.Move(callPoint,side*2.4f);
            PrepareProjection();
            fx.Wave(callPoint+up*.24f,2.3f,counterBlue,.26f,.15f,inward:true);
            music.Cue("phantom");
            if(GuildDriving)Debug.Log("CV SUPPORT "+SupportName(run.support));
        }

        void TickSummon(float dt)
        {
            callLeft=Max(0,callLeft-dt);
            float t=1-callLeft/callLength;
            if(projectionTint)projectionTint.SetColor(TintId,new Color(.26f,.56f,1.82f,.45f*Clamp01(callLeft*5)));
            if(run.support==2)TickReturningAxe(t);
            else if(run.support==1){
                ShowProjection(0,lureLeft+up*(.15f+.12f*Sin(clock*5)),callAim);
                ShowProjection(1,lureRight+up*(.15f+.12f*Cos(clock*5)),callAim);
                fx.Ring(lureLeft+up*.14f,.94f,.08f,counterBlue);
                fx.Ring(lureRight+up*.14f,.94f,.08f,counterBlue);
            }else{
                bool guard=run.support==0;
                float approach=Clamp01(t/(guard?.29f:.56f));
                var at=guard?Lerp(callOrigin,callPoint,approach):
                    callPoint+up*(5.6f*(1-approach*approach))-callAim*((1-approach)*2.4f);
                ShowProjection(0,at,callAim);
                if(!callLanded&&approach>=1){
                    callLanded=true;
                    foreach(var e in foes){
                        if(!Available(e))continue;
                        var offset=e.p-callPoint;
                        if(offset.sqrMagnitude>(guard?36:25)||guard&&Dot(e.p-callOrigin,callAim)<0)continue;
                        if(guard&&!IsGuardian(e)){
                            e.reversal=0;e.stagger=Max(.8f,e.stagger);
                            if(e.kind==Bearer){e.fauna.open=3;e.fauna.reply=0;}
                            if(e.kind is 1 or 2 or Bearer)e.wind=0;
                        }
                        Damage(e,guard?46:118,guard?amber:counterBlue,offset.normalized*9,Strike.Finish,true);
                        if(guard&&!IsGuardian(e))e.stagger=Max(.8f,e.stagger);
                    }
                    fx.Wave(callPoint+up*.27f,guard?6:5,guard?amber:counterBlue,.34f,.24f,callAim,guard?170:360);
                    fx.Spray(callPoint+up*.19f,guard?amber:frost,38,9);
                    effects.Hit(city.Surface(callPoint),false,true);
                    music.Cue("slam");
                }
            }
            if(callLeft<=0)HideProjection();
        }

        void TickReturningAxe(float t)
        {
            bool inbound=t>.5f;
            if(inbound&&!returningAxe){returningAxe=true;axeContacts.Clear();}
            var point=inbound?Lerp(callPoint,pos,2*t-1):Lerp(callOrigin,callPoint,t*2);
            foreach(var e in foes){
                if(!Available(e)||ToSeam(e.p,axePrevious,point)>2.89f||!axeContacts.Add(e))continue;
                Damage(e,58,counterBlue,callAim*(inbound?-6:6),Strike.Return,true);
                fx.Spray(e.p+up,frost,6,4);
            }
            var axis=Quaternion.AngleAxis(t*1800,up)*callAim;
            float lift=1+Sin(t*PI)*.45f;
            if(spectralAxe)spectralAxe.SetPositionAndRotation(city.Surface(point)+up*lift,
                Quaternion.LookRotation(axis)*Quaternion.AngleAxis(90,right));
            fx.Ring(point+up*lift,1.1f,.17f,counterBlue,axis,154,.16f);
            fx.Ring(point+up*lift,.87f,.1f,veil,-axis,138,-.13f);
            axePrevious=point;
        }

        // Only free melee pursuers can take the bait. Never retarget a
        // telegraphed strike, boss, projectile or committed hazard.
        bool TryDecoy(Foe e,float dt)
        {
            if(callLeft<=0||run.support!=1||e.kind is not (1 or 2)||e.wind>0||e.stagger>0||
               e.recovery>0||e==runner||e==stitcher||IsGuardian(e)||!Available(e))return false;
            var a=lureLeft-e.p;var b=lureRight-e.p;
            var delta=a.sqrMagnitude<b.sqrMagnitude?a:b;
            if(delta.sqrMagnitude>81)return false;
            if(delta.sqrMagnitude>.01f)e.rig.transform.forward=Slerp(e.rig.transform.forward,delta.normalized,dt*10);
            bool walking=delta.sqrMagnitude>3;
            if(walking){
                e.p=city.Move(e.p,delta.normalized*(dt*4.7f));
                if(e.room==Swarm)e.p=Confine(e.p);
            }
            e.rig.Pose(walking?1:0,walking?-1:Repeat(clock*1.5f,1),0,0,e.hit,0,false);
            e.cooldown=Max(.26f,e.cooldown-dt);
            return true;
        }

        // Freeze one pose per call. Both decoys share that mesh. No additional
        // animated rigs, combat controllers or collision bodies are spawned.
        readonly Transform[] projections=new Transform[2];
        Mesh projectionPose;
        Material projectionTint;
        Transform spectralAxe;

        Transform ProjectionMesh(Mesh shape,string title)
        {
            var ghost=new GameObject(title,typeof(MeshFilter),typeof(MeshRenderer));
            ghost.GetComponent<MeshFilter>().sharedMesh=shape;
            var renderer=ghost.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var slots=new Material[shape.subMeshCount];
            for(int i=0;i<slots.Length;i++)slots[i]=projectionTint;
            renderer.sharedMaterials=slots;
            return ghost.transform;
        }
        void PrepareProjection()
        {
            if(!projectionTint){
                var shader=Resources.Load<Shader>("Effects/VeilParticle");
                if(!shader)return;
                projectionTint=new Material(shader);
            }
            if(run.support==2){
                if(!spectralAxe){
                    var blade=knight.transform.Find("CyberKnight/Arcane axe R");
                    if(!blade)return;
                    spectralAxe=ProjectionMesh(blade.GetComponent<MeshFilter>().sharedMesh,"Riftbinder • returning axe");
                    spectralAxe.localScale=one*1.3f;
                }
                spectralAxe.gameObject.SetActive(true);
                return;
            }
            if(!sourceSkin)sourceSkin=knight.GetComponentInChildren<SkinnedMeshRenderer>();
            if(!sourceSkin)return;
            if(!projectionPose)projectionPose=new Mesh{name="Guild intervention"};
            sourceSkin.BakeMesh(projectionPose,false);
            for(int i=0;i<(run.support==1?2:1);i++){
                if(!projections[i])projections[i]=ProjectionMesh(projectionPose,"Guild • apparition");
                projections[i].localScale=sourceSkin.transform.lossyScale*1.2f;
                projections[i].gameObject.SetActive(true);
            }
        }
        void ShowProjection(int index,Vector3 point,Vector3 facing)
        {
            var body=projections[index];
            if(body)body.SetPositionAndRotation(city.Surface(point),Quaternion.LookRotation(facing));
        }
        void HideProjection()
        {
            foreach(var body in projections)if(body)body.gameObject.SetActive(false);
            if(spectralAxe)spectralAxe.gameObject.SetActive(false);
        }
        void ResetKnightActions()
        {
            anchorTime=castTime=callLeft=signatureBuffer=readyCue=0;
            axeContacts.Clear();
            HideProjection();
        }
        void DisposeProjection()
        {
            foreach(var body in projections)if(body)Destroy(body.gameObject);
            if(spectralAxe)Destroy(spectralAxe.gameObject);
            if(projectionPose)Destroy(projectionPose);
            if(projectionTint)Destroy(projectionTint);
        }
    }
}
