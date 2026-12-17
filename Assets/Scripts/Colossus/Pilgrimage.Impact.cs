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

        void Kick(Vector3 direction,float amount,float lift,float zoom,float length=.19f)
        {
            if(impulseAge<.055f && impulse.magnitude>amount) return;
            impulse=direction.normalized*amount+up*lift;
            impulseAge=0;impulseLength=length;lensKick=zoom;
        }

        Vector3 CameraRecoil(float dt,ref float fov)
        {
            if(impulseAge>=impulseLength)return zero;
            impulseAge+=dt;
            float t=Clamp01(impulseAge/impulseLength);
            float response=Cos(t*PI*2.15f)*(1-t)*(1-t);
            fov+=lensKick*(1-t);
            return impulse*response;
        }

        void LandBlow(Vector3 forward,int attack,float power,bool lethal,bool giant)
        {
            bool finisher=attack==2;
            float weight=finisher?.66f+.34f*power:.25f;
            if(lethal)weight+=.12f;
            if(giant)weight+=.07f;
            Vector3 side=Cross(up,forward);
            Vector3 dir=finisher?-forward:side*(attack==0?1:-1)-forward*.32f;
            Kick(dir,.035f+weight*.113f,finisher?.085f:.019f,-weight*2.9f,.12f+weight*.112f);
            stop.DoHitstop(Min(.084f,.018f+.052f*weight),.06f);
            music.Cue("hit");
            hitCount++;
        }

        // Gravity leaves a brief fault in a target. Phantom or a committed
        // finisher can split it once, even if both powers touch in one frame.
        void Fracture(Foe e){
            if(e.fracture<=0)return;
            e.fracture=0;
            resoundingHits++;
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
