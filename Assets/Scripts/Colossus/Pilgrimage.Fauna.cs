using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        const int Bat=4,Slime=5,Bearer=6;
        const float LeapStart=.37f,RushStart=.59f,SpitStart=.43f;
        static float Rest(Foe e)=>e.kind==Bat?.56f:e.kind==Slime?.61f:.78f;
        static readonly Color clay=Masonry.Ink("CA8257",true), glint=Masonry.Ink("FFE5AE",true);

        // Reserve different contact beats even when the Knight has moved
        // between the first commitment and the second.
        bool ClearLanding(float delay)
        {
            if(ventLife>0&&!ventFlipped&&Abs(ventLife-delay)<.4f)return false;
            foreach(var other in foes)
                if(other.hp>0&&other.wind>0&&Abs(other.wind-delay)<.32f)return false;
            return true;
        }
        bool FaunaThreat(float queued)
        {
            foreach(var e in swarm)
                if(e.kind>=Bat&&e.hp>0&&IsPerfectBlink(e.wind,queued,(pos-e.center).sqrMagnitude,e.radius))
                    return true;
            return false;
        }

        void AnswerFauna(float queued)
        {
            foreach(var e in swarm){
                if(e.kind<Bat||e.hp<=0||!IsPerfectBlink(e.wind,queued,(pos-e.center).sqrMagnitude,e.radius))continue;
                // Return the bolt, overturn the shield or rupture a landing slime.
                // Cancel contact before damage so a surviving attacker cannot hit twice.
                e.wind=0;e.recovery=Rest(e);e.cooldown=1.48f;
                e.fauna.open=1.68f;
                if(e.kind==Bat){
                    e.fauna.projectile.gameObject.SetActive(false);
                    fx.Strand(pos+up,e.p+up*1.36f,counterBlue,clock);
                    Damage(e,50,counterBlue,-e.aim*6,Strike.Riposte,true);
                }else{
                    fx.Spray(e.p+up*.85f,counterBlue,6,3.6f);
                    Damage(e,e.kind==Slime?30:22,counterBlue,-e.aim*4,Strike.Riposte,true);
                }
                if(testing)Debug.Log("QA reversed "+e.rig.name);
            }
        }

        float ShieldScale(Foe e,Strike strike,bool secondary)
        {
            if(e.fauna.open>0||e.recovery>0)return 1;
            if(Dot(e.rig.transform.forward,(pos-e.p).normalized)<.37f)return 1.25f;
            // Splash damage can soften the line. A flanking cut or a heavy
            // is still the fastest way to open an intact forward guard.
            if(secondary)return .57f;
            var point=e.p+up*.94f+e.rig.transform.forward*.78f;
            if(strike is Strike.Forehand or Strike.Return){
                // Striking a resting shield gives its owner a chance to
                // answer. Never shorten an attack the player has already seen.
                if(e.wind<=0){
                    e.fauna.reply=.78f;
                    e.cooldown=Min(e.cooldown,.12f);
                }
                fx.Spray(point,glint,5,4);
                return .22f;
            }
            e.fauna.open=1.72f;e.fauna.reply=0;
            fx.Spray(point,amber,9,6);
            if(testing)Debug.Log("QA dragon shield broken");
            return 1;
        }

        static Vector3 BroodLead(int kind,Vector3 pace,float distance)
            =>ClampMagnitude(pace*(kind==Bat?.22f:.16f),Min(1.35f,distance*.3f));

        void FaunaStep(Foe e,float dt)
        {
            var f=e.fauna;
            var root=e.rig.transform;
            e.stagger-=dt;e.cooldown-=dt;e.recovery-=dt;f.open-=dt;f.reply-=dt;
            // Read sustained strafing. Never predict a teleport or chase a
            // Blink mid-flight. Every aim is locked before a creature launches.
            var travel=pos-f.previous;
            f.previous=pos;
            if(travel.sqrMagnitude>dt*dt*110)f.pace=zero;
            else if(dt>0)f.pace=Lerp(f.pace,travel/dt,1-Exp(-9*dt));
            if(e.push.sqrMagnitude>.01f){
                if(e.wind<=0)e.p=city.Move(e.p,e.push*dt);
                e.push*=Exp(-8*dt);
            }
            var previous=e.p;
            if(e.wind<=0&&e.stagger<=0&&e.recovery<=0){
                var delta=pos-e.p;
                float distance=delta.magnitude;
                var direction=distance>.001f?delta/distance:root.forward;
                root.forward=RotateTowards(root.forward,direction,dt*(e.kind==Bearer?4.4f:9),0);
                float reach=e.kind==Bat?11.6f:e.kind==Slime?6.7f:5.55f;
                bool answer=e.kind==Bearer&&f.reply>0&&distance<3.85f;
                float windup=e.kind==Bat?Lerp(.83f,1.09f,distance/reach):
                    e.kind==Slime?response==0?1.1f:Lerp(.86f,1.07f,distance/reach):answer?.67f:.79f;
                var view=eye.WorldToViewportPoint(city.Surface(e.p)+up);
                bool seen=view.z>.1f&&view.x>.04f&&view.x<.96f&&view.y>.03f&&view.y<.98f;
                e.offCamera=seen?0:e.offCamera+dt;
                if(!seen)windup+=.24f;
                if(distance<=reach&&e.cooldown<=0&&Dot(root.forward,direction)>.81f&&
                   (seen||e.offCamera>.65f&&distance<4.7f)&&guardianOwner==null&&shockOwner==null&&
                   CanCommit(e)&&ClearLanding(windup)&&
                   (e.kind!=Bearer||f.open<=0)&&(e.kind!=Slime||!LeapInFlight())){
                    e.pattern++;
                    f.origin=e.p;f.counter=answer;f.reply=e.offCamera=0;
                    var lead=BroodLead(e.kind,f.pace,distance);
                    e.center=response==0||e.kind==Bearer?pos:Confine(city.Move(pos,lead));
                    var aim=e.center-e.p;
                    e.aim=aim.sqrMagnitude>.0001f?aim.normalized:direction;
                    root.forward=e.aim;
                    // Aim the shield face at the Knight. Its feet stop behind
                    // the face. A committed rush leaves the flank exposed.
                    e.radius=e.kind==Bat?1.38f:e.kind==Slime?2.15f:1.73f;
                    e.duration=e.wind=windup;
                    FoeCommit(e);
                }else AdvanceBrood(e,direction,distance,seen,dt);
            }
            if(e.wind>0)FaunaAttack(e,dt);
            var velocity=dt>0?(e.p-previous)/dt:zero;
            f.bank=Lerp(f.bank,Clamp(Dot(velocity,root.right)/3,-1,1),1-Exp(-7*dt));
            PoseFauna(e,velocity.magnitude,dt);
        }

        bool LeapInFlight()
        {
            foreach(var e in swarm)if(e.kind==Slime&&e.hp>0&&e.wind>0)return true;
            return false;
        }

        void AdvanceBrood(Foe e,Vector3 direction,float distance,bool seen,float dt)
        {
            var f=e.fauna;
            float side=Sin(f.offset+PI*e.pattern)<0?-1:1;
            var across=Cross(up,direction);
            // Archers bank away after a shot. A lone bat closes so a melee
            // build can always finish a wave. Shield rows protect the front.
            float stand=e.kind==Bat&&survivors>2?7.35f:e.kind==Slime&&survivors>2?4.65f:2.1f;
            float speed=e.kind==Bat?5.3f:e.kind==Slime?4.6f:3.85f;
            float flank=e.kind==Bat?2.7f:e.kind==Slime?1.75f:.86f;
            float close=Clamp((distance-stand)*1.85f,e.kind==Bat?-2.2f:-1.1f,speed);
            if(e.kind==Bearer&&f.open>0)close=distance<3?-1.72f:0;
            var steer=direction*close+across*(flank*side);
            if(!seen){
                // Work back into the composition instead of shooting blind
                // from behind the camera or standing still at a wave edge.
                var facing=ProjectOnPlane(eye.transform.forward,up).normalized;
                steer=(direction+facing*.72f+across*(.46f*side)).normalized*speed;
            }
            if(distance<1.25f)steer-=direction*4.6f;
            if(e.kind!=Bat)steer+=PackSpace(e,across*side);
            else foreach(var other in swarm){
                if(other==e||other.hp<=0||other.kind!=Bat)continue;
                var separation=e.p-other.p;
                if(separation.sqrMagnitude>=6.25f)continue;
                steer+=(separation==zero?across*side:separation.normalized)*(2.5f-separation.magnitude)*3;
            }
            e.p=Confine(city.Move(e.p,ClampMagnitude(steer,speed)*(gardenChoice==2?1.14f:1)*dt));
        }

        void FaunaAttack(Foe e,float dt)
        {
            e.wind=Max(0,e.wind-dt);
            float t=1-e.wind/e.duration;
            var mark=e.center+up*.14f;
            var f=e.fauna;
            if(e.kind==Bat){
                var dart=f.projectile;
                if(!dart.gameObject.activeSelf)dart.gameObject.SetActive(true);
                float u=InverseLerp(SpitStart,1,t);
                // A glowing dart grows in the mouth. It carries the warning
                // through the air, ending at chest height at the combat beat.
                var muzzle=e.p+up*1.95f+e.aim*.57f;
                Vector3 start=city.Surface(muzzle),end=city.Surface(e.center+up*.71f);
                float lift=1.42f*u*(1-u);
                var path=Lerp(start,end,u)+up*lift;
                dart.localPosition=e.rig.transform.InverseTransformDirection(path-city.Surface(e.p));
                var tangent=end-start+up*(1.42f-2.84f*u);
                if(tangent.sqrMagnitude>.0001f)dart.forward=tangent;
                float size=SmoothStep(.12f,1,t/SpitStart);
                dart.localScale=new Vector3(size,size,size*SmoothStep(.22f,1,u*4));
            }else if(e.kind==Slime){
                float u=InverseLerp(LeapStart,1,t);
                e.p=Lerp(f.origin,e.center,u);
                if(t>=.21f){
                    // The only landing warning. Segments brighten in place
                    // as the weight drops and share the true impact radius.
                    float heat=SmoothStep(0,1,InverseLerp(.68f,1,t));
                    var tint=Color.Lerp(clay,glint,heat);
                    for(int i=0;i<3;i++)
                        fx.Ring(mark,e.radius,.074f+.045f*heat,tint,Quaternion.Euler(0,i*120,0)*e.aim,107);
                }
            }else{
                float u=InverseLerp(RushStart,1,t);
                float stride=Distance(f.origin,e.center)-1.05f;
                e.p=city.Move(f.origin,e.aim*(stride*u*u));
            }
            FoeTell(e,t);
            if(testing&&t>.54f&&t<.72f&&Dot(eye.transform.forward,(e.rig.transform.position-eye.transform.position).normalized)>.86f)
                Snap(e.kind==Bat?"80_BatBolt":e.kind==Slime?"81_SlimeLeap":"82_DragonShield");
            if(e.wind>0)return;
            if(CampaignRun&&e.kind==Bat&&Rank(2)==3&&moonLife>0&&(pos-e.center).sqrMagnitude<e.radius*e.radius)
                fx.Wave(pos+up,2.5f,counterBlue,.3f,.13f);
            else if((pos-e.center).sqrMagnitude<e.radius*e.radius)
                Wound(e.kind==Bat?13:e.kind==Slime?17:19,e.aim,e.kind==Bat?"Bat bolt":e.kind==Slime?"Slime leap":"Shield bash");
            fx.Spray(e.kind==Slime?mark:mark+up*.62f,e.kind==Bearer?glint:clay,e.kind==Bat?4:8,4);
            music.Cue(e.kind==Bearer?"slam":"mushroom");
            e.recovery=Rest(e);
            e.cooldown=e.kind==Bat?1.67f:e.kind==Slime?1.46f:1.27f;
            if(testing)Debug.Log("QA attack "+e.rig.name+" "+e.center);
        }

        void PoseFauna(Foe e,float speed,float dt)
        {
            var f=e.fauna;
            var frame=f.frame;
            float time=clock+f.offset;
            float wind=e.wind>0?1-e.wind/e.duration:0;
            float rest=Clamp01(e.recovery/Rest(e));
            f.Flash(e.hit>.46f?archive.damage:null);
            if(e.kind==Bat){
                if(e.wind<=0&&f.projectile.gameObject.activeSelf)f.projectile.gameObject.SetActive(false);
                float draw=SmoothStep(0,1,wind/SpitStart);
                float spit=InverseLerp(SpitStart,1,wind);
                float strike=Sin(PI*Sqrt(spit));
                float lift=draw*(1-spit);
                f.wingTime+=dt*(1.13f+.42f*Abs(f.bank)+.62f*lift);
                flap.SampleAnimation(f.skeleton,Repeat(f.wingTime,flap.length));
                frame.localPosition=up*(.85f+.1f*Sin(time*5.4f)+.47f*lift-.27f*strike-.21f*rest)
                    +forward*(.31f*strike-.24f*e.hit-.18f*lift);
                frame.localRotation=Quaternion.Euler(33*strike-12*lift-18*e.hit,0,4*Sin(time*4)-21*f.bank);
            }else if(e.kind==Slime){
                float u=InverseLerp(LeapStart,1,wind);
                float jump=4*u*(1-u);
                float crouch=Sin(PI*Clamp01(wind/LeapStart));
                float squish=.52f*crouch+.52f*rest*rest+.11f*e.hit-.35f*jump+.053f*Sin(time*8.1f);
                frame.localScale=new Vector3(.91f*(1+.32f*squish),1.08f-squish,1.13f+.38f*squish);
                float height=jump*Lerp(1.36f,2.48f,Distance(f.origin,e.center)/6.7f);
                if(e.wind<=0)height=Max(0,frame.localPosition.y+.07f-dt*14);
                frame.localPosition=up*(height-.07f);
                frame.localRotation=Quaternion.Euler(jump*(u-.5f)*67,0,3*Sin(time*6)-8*f.bank);
                // Both ivory fists haul back at takeoff and lead the final drop.
                float slam=jump*SmoothStep(0,1,(u-.35f)*2.8f);
                f.cuffs.localPosition=new Vector3(.052f,.04f+.34f*jump-.42f*slam,.13f-.17f*jump+.52f*slam);
                f.cuffs.localRotation=Quaternion.Euler(-14*jump+29*slam,0,-7*f.bank);
            }else{
                float phase=e.wind>0?.46f*wind:rest>0?1-.54f*rest:-1;
                e.rig.Pose(speed/4,phase,0,0,e.hit,0,false);
                float draw=Sin(PI*Clamp01(wind/RushStart));
                float open=SmoothStep(0,1,Max(f.open*3,Sin(PI*rest)*1.4f));
                float thrust=SmoothStep(0,1,InverseLerp(RushStart,1,wind))+.98f*rest*rest;
                float turn=f.counter?1:-1;
                frame.localPosition=new Vector3(.13f+.58f*open+turn*.32f*draw,.83f+.054f*Sin(time*7)-.24f*open+.22f*draw,
                    .72f+.5f*thrust-.25f*open-.085f*e.hit-.17f*draw);
                // The sculpted dragon is on local -Y, the tip is local -Z.
                frame.localRotation=Quaternion.Euler(-87+18*draw-9*thrust,63*open+27*draw*turn,
                    12*e.hit-49*open-9*f.bank-21*turn*draw);
            }
            f.fallFrom=frame.localPosition.y;
        }

        void ProbeFauna()
        {
            var shield=swarm.Find(x=>x.kind==Bearer);
            // Use an isolated guard record and the existing rig's facing.
            var guard=new Foe{kind=Bearer,rig=shield.rig,hp=82,cooldown=1};
            guard.fauna=new Fauna(guard);
            guard.p=pos-guard.rig.transform.forward*2;
            Expect(ShieldScale(guard,Strike.Forehand,false)<.3f&&guard.fauna.reply>0&&
                guard.cooldown<.2f,"guard answers an idle block");
            guard.p=pos+guard.rig.transform.right*2;
            Expect(ShieldScale(guard,Strike.Forehand,false)>1,"shield flank exposed");
            Expect(BroodLead(Bat,right*10,11).magnitude<1.36f&&
                BroodLead(Slime,right*8,2).magnitude<.61f,"bounded lead");
            guard.wind=.86f;
            foes.Add(guard);
            try{
                Expect(!ClearLanding(.91f)&&ClearLanding(.48f),"reserve distinct attack beats");
            }finally{foes.RemoveAt(foes.Count-1);}
            Debug.Log("QA PASS shield counter and flank, bounded lead and separated impacts");
        }
    }
}
