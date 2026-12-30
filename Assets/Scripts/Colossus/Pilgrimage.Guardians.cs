using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static CyberVeil.Colossus.Masonry;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Both wings and Vesper share the same two tells. Only one can be
        // committed at a time, and a pulse always supersedes an aftershock.
        const float LaneWidth=1.58f, PistonRadius=4.15f, ShockRadius=3.45f;
        const float RushSpeed=26, SetRoots=.75f, GlassWind=.99f, PressWind=1.21f;
        Foe guardianOwner,shockOwner;
        bool glassAttack,rushing,shattered,recallPending,followThrough;
        float guardianTime,shockTime;
        Vector3 laneStart,laneEnd,shockAt;
        readonly Vector3[] roots=new Vector3[2];
        readonly Transform[] growths=new Transform[2];
        Transform antlers,antlerHead,piston;
        Mesh crownMesh,pistonMesh,rootMesh;
        Material armour;

        static bool IsGuardian(Foe e)=>e.id=="f5"||e.id=="f8";

        void ResetGuardians()
        {
            if(!armour)ForgeGuardians();
            ResetHunters();
            ClearGuardianAttack();
            shockOwner=null;
            recallPending=false;
            antlers.gameObject.SetActive(true);
            piston.gameObject.SetActive(true);
            piston.localPosition=up*1.39f+forward*.76f;
            piston.localRotation=Quaternion.identity;
            SyncCrown();
        }

        void ClearGuardianAttack()
        {
            guardianOwner=null;
            guardianTime=0;
            rushing=shattered=false;
            foreach(var growth in growths)if(growth)growth.gameObject.SetActive(false);
        }

        float GuardianProtection(Foe e)
        {
            if(guardianOwner!=e)return 1;
            // The ram locks its bearing when it braces. Crossing with Phantom
            // or simply walking around the plate opens the weak side.
            if(!glassAttack&&Dot(e.aim,pos-e.p)<0)return 1.3f;
            fx.Spray(e.p+up*1.5f,glassAttack?frost:amber,5,4);
            return .18f;
        }

        void WingGuardian(Foe e,float dt,bool recovering)
        {
            if(e==guardianOwner){TickGuardianAttack(dt);return;}
            var to=pos-e.p;
            bool pursuing=Pursuing(e,to.magnitude);
            if(!pursuing&&e.recovery<=0&&!recovering&&e.hit<=0)return;
            e.recovery-=dt;
            e.cooldown-=dt;
            if(!pursuing){
                e.rig.Pose(0,-1,0,0,e.hit,0,false);
                if(e.room==1)SyncCrown();
                return;
            }
            engaged=true;
            float walk=0;
            if(e.recovery<=0){
                if(to.sqrMagnitude>.01f)e.rig.transform.forward=Slerp(e.rig.transform.forward,to.normalized,dt*10);
                if(to.magnitude>8.5f||e.cooldown>0&&to.magnitude>2.75f){
                    e.p=WingPoint(e,city.Move(e.p,to.normalized*dt*(e.hp<e.life*.5f?4.35f:3.6f)));
                    walk=.95f;
                }else if(e.cooldown<=0&&guardianOwner==null&&shockOwner==null&&CanCommit(e)){
                    BeginGuardianAttack(e,e.room==1);
                    // Every damage frame must also refresh the skin, including
                    // the exact frame we cross from pursuit into a commitment.
                    TickGuardianAttack(0);
                    return;
                }
            }
            if(to.sqrMagnitude<1.44f)e.p=WingPoint(e,city.Move(e.p,-to.normalized*dt*6));
            e.rig.Pose(walk,e.recovery>0?Lerp(1,.46f,Clamp01(e.recovery/1.45f)):-1,
                e.room==1?0:2,0,e.hit,0,false);
            if(e.room==1)SyncCrown();
            else{
                piston.localRotation=Quaternion.Slerp(piston.localRotation,
                    Quaternion.Euler(0,e.recovery>0?80:0,0),dt*9);
                piston.localPosition=Lerp(piston.localPosition,up*1.39f+forward*.76f,dt*7);
            }
        }

        bool TickRecall(float dt)
        {
            if(guardianOwner==boss){TickGuardianAttack(dt);return true;}
            if(!recallPending||boss.recovery>0)return false;
            recallPending=false;
            BeginGuardianAttack(boss,run.lastWing!=2);
            return true;
        }

        void BeginGuardianAttack(Foe e,bool glass)
        {
            guardianOwner=e;
            glassAttack=glass;
            rushing=shattered=false;
            guardianTime=glass?SetRoots+GlassWind:PressWind;
            followThrough=false;
            laneStart=e.p;
            e.aim=(pos-e.p).normalized;
            if(e.aim==zero)e.aim=e.rig.transform.forward;
            e.rig.transform.forward=e.aim;
            if(glass){
                // Two rooted lanes appear before the charge locks on. The
                // player can move sideways to put a spire behind them.
                float depth=Clamp(Distance(pos,e.p)+1.8f,5,9.8f);
                var side=Cross(up,e.aim);
                for(int i=0;i<2;i++){
                    roots[i]=city.Move(e.p,e.aim*depth+side*(i==0?-2.9f:2.9f));
                    if(e.room==1)roots[i]=WingPoint(e,roots[i]);
                    growths[i].position=city.Surface(roots[i]);
                    growths[i].localScale=one*.01f;
                    growths[i].gameObject.SetActive(true);
                }
            }else laneEnd=city.Move(e.p,e.aim*3.8f);
            if(e==boss)Say(glass?"Vesper recalls the Orchard. Watch the red lane.":
                "Vesper recalls the Lung. Blink through the piston.",2.5f);
            else if(e.pattern++==0)Say(glass?
                "Glass Crown   /   Bait the charge into crystal.":
                "Costal Guard   /   Strike behind the shield.",3.5f);
            music.Cue(glass?"windup":"press");
            if(testing)Debug.Log($"QA guardian {(glass?"lane":"press")} {e.id}");
        }

        void TickGuardianAttack(float dt)
        {
            var e=guardianOwner;
            engaged=true;
            if(!rushing){
                float before=guardianTime;
                guardianTime=Max(0,before-dt);
                if(glassAttack&&before>GlassWind&&guardianTime<=GlassWind){
                    if((pos-e.p).sqrMagnitude>.01f)e.aim=(pos-e.p).normalized;
                    e.rig.transform.forward=e.aim;
                    laneEnd=city.Move(laneStart,e.aim*11);
                    if(e==boss)laneEnd.z=Max(92,laneEnd.z);
                    else laneEnd=WingPoint(e,laneEnd);
                    music.Cue("charge");
                }
                float wind=glassAttack?1-guardianTime/(GlassWind+SetRoots):1-guardianTime/PressWind;
                e.rig.Pose(0,wind*.46f,glassAttack?0:2,0,e.hit,0,false);
                if(e.room==1)SyncCrown();
                if(e.room==2){
                    piston.localPosition=up*1.39f+forward*(.76f+.4f*wind);
                    piston.localRotation=Quaternion.Slerp(piston.localRotation,Quaternion.identity,dt*14);
                }
            }
            if(glassAttack){
                float rise=SmoothStep(.02f,1,Clamp01((GlassWind+SetRoots-guardianTime)*3));
                for(int i=0;i<2;i++){
                    growths[i].localScale=one*rise;
                    fx.Ring(roots[i]+up*.16f,1.63f,.08f,frost);
                    if(guardianTime>GlassWind)PaintLane(roots[i],frost,.48f);
                }
                if(guardianTime<=GlassWind){
                    PaintLane(laneEnd,fire,LaneWidth);
                    var tip=Lerp(laneStart,laneEnd,1-guardianTime/GlassWind);
                    fx.Ring(tip+up*.19f,.53f,.115f,fire);
                    if(testing&&guardianTime<.68f)Snap(e==boss?"65_Recall":"61_Glass");
                }
                if(guardianTime<=0)Rush(e,dt);
            }else{
                var p=laneEnd+up*.16f;
                fx.Ring(p,PistonRadius,.11f,fire);
                fx.Ring(p,PistonRadius*(1-guardianTime/PressWind),.19f,fire);
                fx.Ring(e.p+up*.19f,1.72f,.13f,aquaGlow,-e.aim,157);
                if(testing&&guardianTime<.65f)Snap(e==boss?"65_Recall":"62_Piston");
                if(guardianTime>0)return;
                if((pos-laneEnd).sqrMagnitude<PistonRadius*PistonRadius)
                    Wound(29,(pos-e.p).normalized,"Costal piston");
                if(e.room==2)piston.localPosition=up*.94f+forward*1.63f;
                FinishGuardianAttack(e,laneEnd);
            }
        }

        void PaintLane(Vector3 end,Color color,float width)
        {
            var side=Cross(up,(end-laneStart).normalized)*width;
            for(int sign=-1;sign<=1;sign+=2){
                var offset=side*sign+up*.15f;
                for(int j=0;j<=13;j++)
                    fx.Ring(Lerp(laneStart,end,j/13f)+offset,.115f,.075f,color,right,225);
            }
        }

        static float LaneDistance(Vector3 point,Vector3 start,Vector3 end)
        {
            var d=end-start;
            return Distance(point,start+d*Clamp01(Dot(point-start,d)/Max(.001f,d.sqrMagnitude)));
        }

        void Rush(Foe e,float dt)
        {
            rushing=true;
            Vector3 old=e.p;
            e.p=MoveTowards(old,laneEnd,RushSpeed*dt);
            e.rig.Pose(1,.44f,0,0,e.hit,0,false);
            if(e.room==1)SyncCrown();
            if(LaneDistance(pos,old,e.p)<LaneWidth)Wound(27,e.aim,"Glass charge");
            foreach(var root in roots)if(LaneDistance(root,old,e.p)<1.63f)shattered=true;
            foreach(var other in foes){
                if(other.kind!=1||other.room!=e.room||other.hp<=0)continue;
                if(LaneDistance(other.p,old,e.p)>=LaneWidth)continue;
                shattered=true;
                Damage(other,75,frost,e.aim*7,Strike.Finish,secondary:true);
            }
            if(shattered||e.p==laneEnd)FinishGuardianAttack(e,e.p);
        }

        void FinishGuardianAttack(Foe e,Vector3 at)
        {
            // Below half life the unbroken mechanism gets one return stroke.
            // It is aimed once, fully telegraphed and never overlaps a shock.
            if(IsGuardian(e)&&!followThrough&&!shattered&&e.hp<e.life*.5f&&hp>0&&
               (pos-e.p).sqrMagnitude<12*12){
                followThrough=true;
                rushing=false;
                laneStart=e.p;
                if((pos-e.p).sqrMagnitude>.01f)e.aim=(pos-e.p).normalized;
                e.rig.transform.forward=e.aim;
                laneEnd=WingPoint(e,city.Move(e.p,e.aim*(glassAttack?10.5f:3.6f)));
                guardianTime=glassAttack?GlassWind:PressWind;
                fx.Wave(at+up*.13f,2.15f,fire,.27f,.19f);
                music.Cue(glassAttack?"charge":"press");
                if(testing)Debug.Log("QA guardian return stroke "+e.id);
                return;
            }
            if(shattered){
                e.fracture=2.45f;
                music.Cue("secret");
                fx.Wave(e.p+up*.64f,3.2f,counterBlue,.44f,.2f);
                if(testing)Debug.Log("QA guardian broken "+e.id);
            }
            float pause=shattered?2.18f:glassAttack?.83f:1.42f;
            e.cooldown=e.recovery=pause;
            e.rig.transform.position=city.Surface(e.p);
            music.Cue("slam");
            fx.Spray(at+up*.44f,shattered?counterBlue:fire,40,10);
            fx.Wave(at+up*.15f,glassAttack?2.1f:PistonRadius,shattered?counterBlue:fire,.36f,.21f);
            Kick(back,.075f,.064f,2);
            ScheduleGuardianShock(e,at);
            ClearGuardianAttack();
        }

        bool GuardianThreat(float queued)
        {
            if(shockOwner!=null&&IsPerfectBlink(shockTime,queued,(shockAt-pos).sqrMagnitude,ShockRadius))return true;
            if(guardianOwner==null||shattered)return false;
            if(!glassAttack)return IsPerfectBlink(guardianTime,queued,(laneEnd-pos).sqrMagnitude,PistonRadius);
            if(guardianTime>GlassWind)return false;
            var from=guardianOwner.p;
            float impact=guardianTime+Max(0,Dot(pos-from,guardianOwner.aim)-LaneWidth)/RushSpeed;
            return impact+queued<=.16f&&LaneDistance(pos,from,laneEnd)<LaneWidth;
        }

        bool PilotGuardianDodge()=>blinkCD<=0&&GuardianThreat(.035f);

        void AnswerGuardian(float queued)
        {
            if(!GuardianThreat(queued))return;
            if(shockOwner!=null){
                shockOwner.fracture=2.45f;
                fx.Wave(shockAt+up*.21f,ShockRadius,counterBlue,.38f,.18f);
                shockOwner=null;
                return;
            }
            shattered=true;
            if(testing)Debug.Log("QA guardian reversal "+guardianOwner.id);
        }

        void ScheduleGuardianShock(Foe source,Vector3 point)
        {
            if(run.corruption<3||ward||source.hp<=0)return;
            shockOwner=source;
            shockAt=point;
            shockTime=1.03f;
            music.Cue("windup");
        }

        void TickGuardianShock(float dt)
        {
            if(shockOwner==null)return;
            if(ward||shockOwner.hp<=0||shockOwner==boss&&!boss.angry&&boss.hp<=boss.life*.5f){
                shockOwner=null;return;
            }
            shockTime-=dt;
            var p=shockAt+up*.2f;
            if(shockTime>0){
                fx.Ring(p,ShockRadius,.085f,fire);
                fx.Ring(p,ShockRadius*(1-shockTime/1.03f),.16f,fire);
                if(testing&&shockTime<.65f)Snap("64_Aftershock");
                return;
            }
            if(Distance(shockAt,pos)<ShockRadius)Wound(21,(pos-shockAt).normalized,"Aftershock");
            fx.Wave(p,ShockRadius,fire,.33f,.24f);
            music.Cue("slam");
            shockOwner=null;
        }

        // Reuse the environment's vertex-colour shader and faceted profiles.
        // The crown follows the original skeleton. The cylinders stay on the
        // locked bearing during a press. Meshes survive reconstruction.
        void ForgeGuardians()
        {
            armour=new Material(surface){name="Veymar   /   guardian inlays"};
            armour.SetTexture("_BaseMap",Resources.Load<Texture2D>("Rock"));
            var iron=Ink("322447");
            var edge=Ink("DAC8E1");
            var crystal=Ink("AB63FF",true);
            var glass=Ink("6849C8");
            var tip=Ink("71DAFF",true);
            var bronze=Ink("BE6536");
            var molten=Ink("FF6016",true);
            var crownRoot=foes[5].rig.transform;
            foreach(var bone in crownRoot.GetComponentsInChildren<Transform>(true)){
                if(bone.name=="head"&&!bone.GetComponent<Renderer>()){antlerHead=bone;break;}
            }
            var m=new Masonry(armour,crownRoot);
            void Branch(Vector3 a,Vector3 b,float radius)
            {
                var mid=Lerp(a,b,.71f);
                m.Spire(a,mid,radius,.65f*radius,glass,5);
                m.Spire(mid,b,.65f*radius,.004f,crystal,5);
                m.Beam(a+forward*radius,mid+forward*radius*.64f,.032f,tip);
            }
            for(int sign=-1;sign<=1;sign+=2){
                var side=right*sign;
                var jaw=side*.38f+forward*.36f;
                var root=side*.56f+up*.36f;
                var fork=root+side*.53f+up*.32f;
                m.Spire(jaw,root,.12f,.23f,iron);
                m.Spire(root,fork,.24f,.16f,glass);
                m.Beam(root+forward*.18f,fork+forward*.15f,.054f,tip);
                Branch(fork,fork+side*.6f+up*.91f,.16f);
                Branch(fork,fork+side*.99f+up*.26f,.12f);
                Branch(root,root+side*.18f+up*1.11f,.16f);
                Branch(jaw,jaw-side*.15f+up*.86f+forward*.17f,.13f);
            }
            antlers=m.Finish("Branching glass crown").transform;
            crownMesh=antlers.GetComponent<MeshFilter>().sharedMesh;

            m=new Masonry(armour,foes[8].rig.transform);
            for(int sign=-1;sign<=1;sign+=2){
                var axis=right*(sign*.63f);
                var basePoint=axis-forward*.51f;
                m.Spire(basePoint,axis+forward*.59f,.49f,.45f,iron,10);
                for(int n=0;n<4;n++){
                    var collar=basePoint+forward*n*.26f;
                    m.Spire(collar,collar+forward*.155f,.54f,.51f,bronze,10);
                    m.Spire(collar+forward*.155f,collar+forward*.21f,.5f,.51f,molten,10);
                }
                var pad=axis+forward*.53f;
                m.Spire(pad-up*.95f,pad+up*.94f,.43f,.43f,iron,8);
                m.Spire(pad+up*.94f,pad+up*1.24f,.44f,.04f,edge,8);
                m.Spire(pad-up*.95f,pad-up*1.21f,.43f,.04f,edge,8);
                for(int i=-1;i<=1;i++){
                    var band=pad+up*(i*.62f);
                    m.Spire(band-up*.075f,band+up*.075f,.475f,.475f,bronze,8);
                }
                m.Beam(pad-up*.86f+forward*.49f,pad+up*.86f+forward*.49f,.075f,molten);
            }
            m.Block(forward*.54f,new Vector3(1.27f,.74f,.41f),iron);
            m.Block(forward*.77f,new Vector3(.31f,.31f,.12f),molten,Quaternion.Euler(0,0,45));
            piston=m.Finish("Twin piston   /   shield").transform;
            pistonMesh=piston.GetComponent<MeshFilter>().sharedMesh;

            m=new Masonry(armour,null);
            Branch(zero,up*2.16f,.32f);
            Branch(right*.26f,right*.84f+up*1.19f,.28f);
            Branch(left*.24f,left*.74f+up*1.66f,.22f);
            growths[0]=m.Finish("Glass growth").transform;
            growths[1]=Instantiate(growths[0]);
            rootMesh=growths[0].GetComponent<MeshFilter>().sharedMesh;
        }

        void SyncCrown()
        {
            antlers.localPosition=antlerHead?
                antlers.parent.InverseTransformPoint(antlerHead.position):up*2.01f;
        }

        void DisposeGuardians()
        {
            DisposeHunters();
            foreach(var growth in growths)if(growth)Destroy(growth.gameObject);
            if(antlers)Destroy(antlers.gameObject);
            if(piston)Destroy(piston.gameObject);
            Destroy(rootMesh);Destroy(crownMesh);Destroy(pistonMesh);
            Destroy(armour);
        }
    }
}
