using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Impulses are sampled in real time, including the few frames of hit stop.
        // A crowd takes one camera hit, irrespective of how many axes connect.
        Vector3 impulse;
        float impulseAge=1, impulseLength, lensKick;
        float arrival;
        bool gateFired;
        int hitCount, resoundingHits;

        const float ContactPhase=.46f;
        enum Strike { Forehand, Return, Finish, Charge, Riposte, Phantom, Gravity }
        float pendingWeight;
        Vector3 pendingPoint, pendingAim;
        Strike pendingStrike;
        bool pinAxes;

        void Kick(Vector3 direction,float amount,float lift,float zoom,float length=.19f)
        {
            if(impulseAge<.055f && impulse.magnitude>amount) return;
            impulse=direction.normalized*amount+up*lift;
            impulseAge=0;impulseLength=length;lensKick=zoom;
        }

        Vector3 CameraRecoil(float dt,ref float fov)
        {
            if(impulseAge>=impulseLength)return zero;
            // Always show the first displacement, even on a slow frame.
            float t=Clamp01(impulseAge/impulseLength);
            impulseAge+=dt;
            float response=Cos(t*PI*2.6f)*(1-t)*(1-t);
            fov+=lensKick*(1-t)*(1-t);
            return impulse*response;
        }

        // One authoritative contact for audio, shake and time. All enemies in the
        // sweep still get individual impact particles, red materials and recoil.
        void RegisterImpact(Foe e,Strike strike,Vector3 direction,Color color)
        {
            float weight=strike switch{
                Strike.Forehand=>.21f, Strike.Return=>.31f, Strike.Finish=>.65f,
                Strike.Charge=>.59f+.41f*contactPower, Strike.Riposte=>.84f,
                Strike.Phantom=>.39f, _=>.57f
            };
            bool heavy=strike!=Strike.Forehand&&strike!=Strike.Return;
            bool lethal=e.hp<=0;
            if(direction.sqrMagnitude<.001f)direction=knight.transform.forward;
            var aim=direction.normalized;
            var side=Cross(up,aim);
            float across=heavy?0:strike==Strike.Forehand?-1:1;
            // PulseField conforms its vertices to the terrain at render time.
            // Only the old particle prefabs expect world altitude here.
            Vector3 point=e.p+up*(e==boss?2.34f:e.kind==2?1.53f:1.32f)
                -aim*(e==boss?1.16f:e.kind==2?.63f:.38f)-side*(across*.39f);
            e.rig.React(aim+side*(across*.68f),weight);
            if(pendingWeight==0)effects.Hit(city.Surface(point),lethal,heavy);
            fx.Spray(point,color,heavy?6:3,5+weight*3);
            weight+=(lethal?.08f:0)+(e.kind>1?.045f:0);
            if(weight<=pendingWeight)return;
            pendingWeight=weight;
            pendingAim=aim;
            pendingPoint=point;
            pendingStrike=strike;
        }

        void ResolveImpact()
        {
            if(pendingWeight<=0)return;
            float w=pendingWeight;
            pendingWeight=0;
            var aim=pendingAim;
            bool phase=pendingStrike==Strike.Phantom;
            bool pull=pendingStrike==Strike.Gravity;
            bool light=pendingStrike==Strike.Forehand||pendingStrike==Strike.Return;
            float side=pendingStrike==Strike.Return?-1:1;
            Vector3 dir=light?Cross(up,aim)*side-aim*.28f:pull?knight.transform.forward:-aim;
            float lift=phase?.032f:pull?-.103f:light?.027f:.055f+.087f*w;
            Kick(dir,.055f+.116f*w,lift,phase?2.6f:-.6f-2.55f*w,.131f+.108f*w);
            float hold=Min(.094f,.019f+.071f*w)*(surge>0?.79f:1);
            stop.DoHitstop(hold,phase?.12f:.035f);
            if(testing)CheckImpact(pendingStrike,hold,w);
            music.Impact(Clamp01(w),light?side*.09f:0);
            fx.Contact(pendingPoint,Clamp01(w),light?side:0,phase||pull?zero:aim);
        }

        // Gravity leaves a brief fault in a target. Phantom or a committed
        // finisher can split it once, even if both powers touch in one frame.
        void Fracture(Foe e,float damage){
            if(e.fracture<=0)return;
            e.fracture=0;
            resoundingHits++;
            OnBreak(e,damage);
            var p=e.p+up*(e==boss?1.68f:.85f);
            fx.Spray(p,veil,19,7);
            fx.Wave(p,2.6f,frost,.23f,.12f);
            music.Cue("secret");
        }

        void Entry(float dt){
            if(arrival<=0)return;
            float old=arrival;arrival=Max(0,arrival-dt);
            if(old>.57f&&arrival<=.57f){
                music.Cue("slam");
                Kick(back,.13f,.14f,3,.43f);
                fx.Wave(boss.p+up*.16f,7,amber,.58f,.11f);
                fx.Spray(boss.p,veil,58,9);
            }
            // Hold the face above the title, then slam on the sound cue.
            float wind=arrival>.92f?-1:.46f*Clamp01((.92f-arrival)/.35f);
            if(arrival<.57f)wind=.46f+.54f*(1-arrival/.57f);
            boss.rig.Pose(0,wind,2,0,0,0,false);
        }
    }
}
