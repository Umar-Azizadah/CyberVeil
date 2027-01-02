using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Impulses are sampled in real time, including the few frames of hit stop.
        // A crowd takes one camera hit, irrespective of how many axes connect.
        Vector3 impulse, impactArc;
        float impactScale=1;
        float impulseAge=1, impulseLength, lensKick;
        float arrival;
        bool gateFired;
        int hitCount, resoundingHits;

        const float ContactPhase=.46f;
        enum Strike { Forehand, Return, Finish, Charge, Riposte, Phantom, Gravity }
        float pendingWeight;
        Vector3 pendingPoint, pendingAim;
        Strike pendingStrike;
        bool pinAxes, pendingLethal;
        int pendingTargets, impactSamples;

        void ClearGuildImpact()
        {
            impulse=impactArc=zero;
            impulseAge=1;
            impulseLength=lensKick=0;
            pendingTargets=0;
        }

        void Kick(Vector3 direction,float amount,float lift,float zoom,float length=.19f)
        {
            if(impulseAge<.055f && impulse.magnitude>amount) return;
            impulse=direction.normalized*amount+up*lift;
            impactArc=zero;
            impulseAge=0;impulseLength=length;lensKick=zoom;
        }

        // A straight blow along the sightline barely moves the image. Drive the
        // stroke across the view, then let it spring back on a narrower arc.
        void GuildAxeKick(Vector3 aim,float hand,float weight,float zoom)
        {
            var view=eye.transform;
            float across=hand!=0?hand:Clamp(-Dot(view.right,aim),-.72f,.72f);
            var stroke=(view.right*across+view.up*(hand!=0?.26f:1)).normalized;
            float size=Min(.25f,.067f+.158f*weight+(pendingLethal?.013f:0));
            impulse=stroke*size;
            impactArc=Cross(view.forward,impulse)*.38f;
            impulseAge=0;
            impulseLength=.136f+.082f*Clamp01(weight);
            lensKick=zoom;
        }

        Vector3 CameraRecoil(float dt,ref float fov)
        {
            if(impulseAge>=impulseLength)return zero;
            // Always show the first displacement, even on a slow frame.
            float t=Clamp01(impulseAge/impulseLength);
            float gain=GuildRun?Clamp01(impactScale):1;
            fov+=lensKick*(1-t)*(1-t)*gain;
            if(impactArc==zero){
                impulseAge+=dt;
                float response=Cos(t*PI*2.6f)*(1-t)*(1-t);
                return impulse*response*gain;
            }
            // Sample in seconds so even 30 Hz sees the first reversal.
            float phase=impulseAge*2*PI*8.5f;
            var offset=(impulse*Cos(phase)+impactArc*Sin(phase))*(gain*(1-t)*(1-t));
            impulseAge+=dt;
            if(GuildDriving){
                impactSamples++;
                if(impulseAge>=impulseLength)
                    Debug.Log($"CV RECOIL samples={impactSamples} elapsedMs={impulseAge*1000:F1} lastKick={offset.magnitude:F4}");
            }
            return offset;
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
            // Great Cleave reaches different enemies on different frames.
            // Only the first contact per pass should stop time and kick the camera.
            if(Cleaving&&cleaveHits.Count>1){
                fx.Spray(point,color,6,7);
                return;
            }
            if(pendingWeight==0)effects.Hit(city.Surface(point),lethal,heavy);
            fx.Spray(point,color,heavy?6:3,5+weight*3);
            weight+=(lethal?.08f:0)+(e.kind>1?.045f:0);
            if(GuildDriving)pendingTargets++;
            if(weight<=pendingWeight)return;
            pendingWeight=weight;
            pendingLethal=lethal;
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
            float zoom=phase?2.6f:-.6f-2.55f*w;
            bool guildAxe=GuildRun&&!awakeBoss&&!phase&&!pull;
            if(guildAxe)GuildAxeKick(aim,Cleaving?(castLength-castTime<ReturnDraw?-1:1):light?side:0,w,zoom);
            else Kick(dir,.055f+.116f*w,lift,zoom,.131f+.108f*w);
            float hold=Min(.094f,.019f+.071f*w)*(surge>0?.79f:1);
            stop.DoHitstop(hold,phase?.12f:.035f);
            if(testing)CheckImpact(pendingStrike,hold,w);
            if(GuildDriving){
                Debug.Log($"CV IMPACT {pendingStrike} targets={pendingTargets} lethal={pendingLethal} weight={w:F3} "+
                          $"stopMs={hold*1000:F1} scale={impactScale:F1} kick={impulse.magnitude*impactScale:F3} "+
                          $"lengthMs={impulseLength*1000:F1} frameMs={Time.unscaledDeltaTime*1000:F1}");
                pendingTargets=impactSamples=0;
            }
            music.Impact(Clamp01(w),light?side*.09f:0);
            fx.Contact(pendingPoint,Clamp01(w),light?side:0,phase||pull?zero:aim,guildAxe,pendingLethal);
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
