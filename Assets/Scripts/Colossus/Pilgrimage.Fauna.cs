using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        const int Bat=4,Slime=5,Bearer=6;
        const float LeapStart=.34f,RushStart=.64f;
        static float Rest(Foe e)=>e.kind==Bat?.56f:e.kind==Slime?.61f:.78f;
        // Two impact rings converging on the same spot at almost the same
        // instant obscure the Blink cue. Stagger only competing landings.
        bool ClearLanding(float delay)
        {
            foreach(var other in foes){
                if(other.hp<=0||other.wind<=0||Abs(other.wind-delay)>.24f)continue;
                if((other.center-pos).sqrMagnitude<1.5f*1.5f)return false;
            }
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
                    fx.Wave(e.p+up*.22f,e.radius,counterBlue,.31f,.14f);
                    Damage(e,e.kind==Slime?30:22,counterBlue,-e.aim*4,Strike.Riposte,true);
                }
                if(testing)Debug.Log("QA reversed "+e.rig.name);
            }
        }

        float ShieldScale(Foe e,Strike strike,bool secondary)
        {
            if(secondary||e.fauna.open>0||e.recovery>0)return 1;
            if(Dot(e.rig.transform.forward,(pos-e.p).normalized)<.37f)return 1.25f;
            var point=e.p+up*.94f+e.rig.transform.forward*.78f;
            if(strike is Strike.Forehand or Strike.Return){
                fx.Spray(point,amber,6,4);
                return .22f;
            }
            e.fauna.open=1.72f;
            fx.Wave(point,.85f,amber,.22f,.075f);
            fx.Spray(point,amber,15,6);
            if(testing)Debug.Log("QA dragon shield broken");
            return 1;
        }

        void FaunaStep(Foe e,float dt)
        {
            var f=e.fauna;
            var root=e.rig.transform;
            e.stagger-=dt;e.cooldown-=dt;e.recovery-=dt;f.open-=dt;
            if(e.push.sqrMagnitude>.01f){
                if(e.wind<=0)e.p=city.Move(e.p,e.push*dt);
                e.push*=Exp(-8*dt);
            }
            float speed=0;
            if(e.wind<=0&&e.stagger<=0&&e.recovery<=0){
                var delta=pos-e.p;
                float distance=delta.magnitude;
                var direction=distance>.001f?delta/distance:root.forward;
                root.forward=RotateTowards(root.forward,direction,dt*(e.kind==Bearer?4.4f:9),0);
                float reach=e.kind==Bat?11.6f:e.kind==Slime?6.7f:3.9f;
                float windup=e.kind==Bat?1.18f:e.kind==Slime?.99f:.79f;
                if(distance<=reach&&e.cooldown<=0&&Dot(root.forward,direction)>.81f&&
                   guardianOwner==null&&shockOwner==null&&CanCommit(e)&&ClearLanding(windup)){
                    e.pattern++;
                    e.aim=root.forward=direction;
                    f.origin=e.p;
                    e.center=e.kind==Bat?pos:city.Move(e.p,direction*Max(0,distance-(e.kind==Slime?.38f:.82f)));
                    e.radius=e.kind==Bat?1.62f:e.kind==Slime?2.15f:2.14f;
                    e.duration=e.wind=windup;
                    music.Cue("windup");
                }else{
                    // A bat circles the pack but never retreats from a knight in axe range.
                    // Ground enemies keep closing while a different rank owns the windup.
                    if(distance>reach)speed=e.kind==Bat?5.3f:e.kind==Slime?4.6f:3.85f;
                    else if(e.kind==Bat){
                        direction=Cross(up,direction)*(Sin(f.offset)<0?-1:1);
                        speed=distance>3.6f?1.68f:.52f;
                    }else if(distance>1.55f)speed=e.kind==Slime?3.4f:2.7f;
                    e.p=city.Move(e.p,direction*speed*(gardenChoice==2?1.14f:1)*dt);
                }
            }
            if(e.wind>0)FaunaAttack(e,dt);
            else{
                Vector3 away=e.p-pos;
                if(away.sqrMagnitude<1.1f)e.p=city.Move(e.p,(away==zero?back:away.normalized)*dt*5);
                foreach(var other in swarm){
                    if(e==other||other.hp<=0)continue;
                    away=e.p-other.p;
                    if(away.sqrMagnitude<1.69f)e.p=city.Move(e.p,away.normalized*dt*2.8f);
                }
            }
            PoseFauna(e,speed,dt);
        }

        void FaunaAttack(Foe e,float dt)
        {
            e.wind=Max(0,e.wind-dt);
            float t=1-e.wind/e.duration;
            var mark=e.center+up*.14f;
            fx.Ring(mark,e.radius,.067f,fire);
            fx.Ring(mark,e.radius*t,.13f,fire);
            if(e.kind==Bat){
                var dart=e.fauna.projectile;
                if(!dart.gameObject.activeSelf)dart.gameObject.SetActive(true);
                float u=InverseLerp(.39f,1,t);
                var muzzle=e.p+up*1.48f+e.aim*.46f;
                Vector3 start=city.Surface(muzzle),end=city.Surface(mark);
                float lift=2.3f*u*(1-u);
                var path=Lerp(start,end,u)+up*lift;
                dart.localPosition=e.rig.transform.InverseTransformDirection(path-city.Surface(e.p));
                dart.forward=(end-start+up*(2.3f-4.6f*u)).normalized;
                dart.localScale=one*SmoothStep(.1f,1,t/.39f);
                var glow=Lerp(muzzle,mark,u)+up*lift;
                fx.Ring(glow,.15f,.067f,amber,e.aim,360,.05f);
                if(t<.39f)fx.Ring(glow,.52f*(1-t/.39f),.043f,fire);
            }else{
                float u=InverseLerp(e.kind==Slime?LeapStart:RushStart,1,t);
                if(e.kind==Bearer)u*=u;
                e.p=Lerp(e.fauna.origin,e.center,u);
            }
            if(testing&&t>.54f&&t<.72f&&Dot(eye.transform.forward,(e.rig.transform.position-eye.transform.position).normalized)>.86f)
                Snap(e.kind==Bat?"80_BatBolt":e.kind==Slime?"81_SlimeLeap":"82_DragonShield");
            if(e.wind>0)return;
            if((pos-e.center).sqrMagnitude<e.radius*e.radius)
                Wound(e.kind==Bat?13:e.kind==Slime?17:19,e.aim,e.kind==Bat?"Bat bolt":e.kind==Slime?"Slime leap":"Shield bash");
            fx.Wave(mark,e.radius,fire,.28f,.21f);
            fx.Spray(mark,fire,16,5);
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
                flap.SampleAnimation(f.skeleton,Repeat(time*1.23f,flap.length));
                float draw=Sin(PI*wind);
                frame.localPosition=up*(.85f+.1f*Sin(time*5.4f)+.28f*draw)-forward*(.24f*e.hit);
                frame.localRotation=Quaternion.Euler(8*draw-18*e.hit,0,4*Sin(time*4));
            }else if(e.kind==Slime){
                float u=InverseLerp(LeapStart,1,wind);
                float jump=4*u*(1-u);
                float crouch=Sin(PI*Clamp01(wind/LeapStart));
                float squish=.39f*crouch+.45f*rest*rest+.11f*e.hit-.25f*jump+.053f*Sin(time*8.1f);
                frame.localScale=new Vector3(.91f*(1+.32f*squish),1.08f-squish,1.13f+.38f*squish);
                float height=jump*1.92f;
                if(e.wind<=0&&e.stagger>0)height=Max(0,frame.localPosition.y-dt*11);
                frame.localPosition=up*(height-.07f);
                frame.localRotation=Quaternion.Euler(jump*(u-.5f)*51,0,3*Sin(time*6));
            }else{
                float phase=e.wind>0?.46f*wind:rest>0?1-.54f*rest:-1;
                e.rig.Pose(speed/4,phase,0,0,e.hit,0,false);
                float open=SmoothStep(0,1,Max(f.open*3,rest*1.74f));
                float thrust=SmoothStep(0,1,InverseLerp(RushStart,1,wind))+.98f*rest*rest;
                frame.localPosition=new Vector3(.13f+.58f*open,.83f+.054f*Sin(time*7)-.24f*open,
                    .72f+.5f*thrust-.25f*open-.085f*e.hit);
                // The sculpted dragon is on local -Y, the tip is local -Z.
                frame.localRotation=Quaternion.Euler(-87+12*wind-14*thrust,63*open,12*e.hit-49*open);
            }
            f.fallFrom=frame.localPosition.y;
        }
    }
}
