using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        const int WakeBit=8, SutureBit=16;
        float seamTime, arcDelay, repeatDelay, repeatDamage;
        bool trackingDash, cutting, repeatReady;
        Vector3 dashStart, seamStart, seamEnd, arcCenter, arcAim, repeatCenter;
        readonly HashSet<Foe> cutBySeam=new();

        void ResetBonds()
        {
            trackingDash=cutting=repeatReady=false;
            seamTime=arcDelay=repeatDelay=0;
            cutBySeam.Clear();
        }

        void BeginSurge()=>repeatReady=!CampaignRun&&run.corruption>=4;

        void OnBreak(Foe e,float damage)
        {
            if(!CampaignRun&&(run.relics&SutureBit)!=0&&!run.suture){
                run.suture=true;
                fx.Wave(pos+up*.6f,1.22f,aquaGlow,.36f,.1f,inward:true);
                if(testing)Debug.Log("QA Suture ready");
            }
            if(surge<=0||!repeatReady||run.corruption<4)return;
            repeatReady=false;
            repeatCenter=e.p;
            repeatDamage=damage;
            repeatDelay=.25f;
        }

        bool SpendSuture()
        {
            if(CampaignRun)return protectedHit;
            if(!run.suture)return false;
            run.suture=false;
            bool burst=(run.awakened&SutureBit)!=0;
            fx.Wave(pos+up*.58f,burst?4.6f:1.8f,aquaGlow,.24f,.14f);
            if(burst)foreach(var e in foes){
                if(!Available(e)||e==boss||IsGuardian(e)||(pos-e.p).sqrMagnitude>4.6f*4.6f)continue;
                e.wind=0;e.stagger=.49f;e.cooldown=.6f;
                if(e==stitcher)BreakTether();
            }
            if(testing)Debug.Log("QA Suture spent");
            return true;
        }

        void DelayRiposte(Vector3 aim)
        {
            arcCenter=pos;arcAim=aim;arcDelay=.31f;
        }

        // Delayed cuts resolve at their original point. They cannot consume a
        // mark, gain Veil or recursively trigger a second hit.
        void EchoStrike(Vector3 center,float radius,float damage,Color tint,Vector3 aim)
        {
            fx.Wave(center+up*.58f,radius,tint,.26f,.16f,aim,aim==zero?360:216);
            music.Cue("phantom");
            foreach(var e in foes){
                if(!Available(e))continue;
                var offset=e.p-center;
                if(offset.sqrMagnitude>radius*radius||aim!=zero&&Dot(aim,offset.normalized)<-.31f)continue;
                Damage(e,damage,tint,offset.normalized*4,Strike.Finish,secondary:true);
            }
        }

        static float ToSeam(Vector3 p,Vector3 a,Vector3 b)
        {
            var d=b-a;
            var closest=a+d*Clamp01(Dot(p-a,d)/Max(.001f,d.sqrMagnitude));
            return (closest-p).sqrMagnitude;
        }

        void BurstSeam()
        {
            if(seamTime<=0||(run.awakened&WakeBit)==0)return;
            seamTime=0;
            EchoStrike((seamStart+seamEnd)*.5f,4.8f,54,aquaGlow,zero);
            if(testing)Debug.Log("QA Glass Wake detonated");
        }

        void TickBonds(float dt)
        {
            if(arcDelay>0&&(arcDelay-=dt)<=0){
                EchoStrike(arcCenter,5.2f,48,counterBlue,arcAim);
                if(testing)Debug.Log("QA corruption delayed riposte");
            }
            if(repeatDelay>0&&(repeatDelay-=dt)<=0){
                EchoStrike(repeatCenter,2.7f,repeatDamage,veil,zero);
                if(testing)Debug.Log("QA corruption repeated cut");
            }
            if((run.relics&WakeBit)==0)return;
            if(dash>0){
                if(!trackingDash){
                    trackingDash=true;cutting=false;
                }
                if(!cutting)foreach(var e in foes){
                    if(!Available(e)||e.fracture<=0||ToSeam(e.p,dashStart,pos)>1.6f*1.6f)continue;
                    seamStart=dashStart;
                    cutting=true;
                    cutBySeam.Clear();
                    music.Cue("secret");
                    if(testing)Debug.Log("QA Glass Wake cut");
                    break;
                }
                if(cutting){seamEnd=pos;seamTime=2.4f;}
            }else trackingDash=false;
            if(seamTime<=0)return;
            seamTime-=dt;
            fx.Strand(seamStart+up*.22f,seamEnd+up*.22f,aquaGlow,clock);
            fx.Strand(seamStart+up*.46f,seamEnd+up*.46f,counterBlue,clock+.2f);
            foreach(var e in foes){
                if(!Available(e)||ToSeam(e.p,seamStart,seamEnd)>1.6f*1.6f||!cutBySeam.Add(e))continue;
                Damage(e,36,aquaGlow,zero,Strike.Finish,secondary:true);
            }
        }
    }
}
