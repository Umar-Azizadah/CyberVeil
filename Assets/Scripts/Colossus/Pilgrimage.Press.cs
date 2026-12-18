using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        const float PressAt=.95f, PressRange=3.65f;
        LungPress lung;
        bool vented;
        float pressure=-1;
        float beatAge,contraction,oxygen;
        int beats;

        // The heart, artery lighting and physical thumps share a clock. Windups
        // remain independent so the beat can never mask a changed damage time.
        void VitalSigns(float dt)
        {
            bool ending=page==Page.End;
            if(page!=Page.Run&&page!=Page.Choice&&!ending)return;
            oxygen=MoveTowards(oxygen,vented?1:0,dt*.63f);
            float period=ending?spare?1.08f:1.68f:awakeBoss?boss.angry?.87f:1.04f:
                finished?1.61f:Lerp(1.29f,1.16f,oxygen);
            beatAge+=dt;
            if(beatAge>=period&&(!ending||spare||elapsed<1.2f)){
                beatAge=Repeat(beatAge,period);
                float near=InverseLerp(76,102,pos.z);
                float gain=Lerp(.105f,.57f,near);
                beats++;
                if(!vented&&beats%4==0&&pos.z<51)gain*=.32f;
                if(engaged)gain*=.54f;
                music.Beat(gain);
            }
            float first=Max(0,1-Abs(beatAge-.047f)/.173f);
            float second=Max(0,1-Abs(beatAge-.28f)/.137f);
            contraction=first*first+.61f*second*second;
        }

        bool PressThreat(float queued)=>pressure>=0&&
            IsPerfectBlink(PressAt-pressure,queued,(pos-LungPress.Center).sqrMagnitude,PressRange);

        void TickPress(float dt)
        {
            if(pressure<0){
                if(vented||city.Closed(1)||(pos-LungPress.Center).sqrMagnitude>8.65f*8.65f)return;
                music.Cue("press");pressure=0;
            }
            float before=pressure;pressure+=dt;
            var center=LungPress.Center+up*.18f;
            if(pressure<PressAt){
                fx.Ring(center,PressRange,.075f,fire);
                fx.Ring(center,PressRange*pressure/PressAt,.12f,fire);
            }else if(before<PressAt){
                bool exposed=Distance(pos,LungPress.Center)<PressRange&&invincible<=0;
                fx.Wave(center,PressRange,vented?counterBlue:fire,.28f,.11f);
                fx.Spray(center,vented?counterBlue:fire,20,8);
                if(exposed){
                    if(testing)pressHit=true;
                    Wound(16,pos.z>LungPress.Center.z?forward:back);
                }
                if(Distance(pos,LungPress.Center)<10)Kick(back,.048f,-.074f,1.43f,.23f);
                if(testing)Debug.Log($"QA piston at {pos} exposed {exposed}, vented {vented}");
            }
            if(pressure>3.85f)pressure=-1;
        }

        void DrawPress()
        {
            music.SyncPress(page==Page.Run);
            float squeeze=SmoothStep(0,1,InverseLerp(.74f,PressAt,pressure))*
                (1-SmoothStep(0,1,InverseLerp(1.03f,1.91f,pressure)));
            lung.Tick(clock,squeeze,pressure>=0&&pressure<PressAt,vented);
        }

        void AnswerPulse(float queued)
        {
            if(PressThreat(queued)&&!vented){
                vented=true;Feed(24);Camp(checkpointIndex);
                fx.Wave(LungPress.Center+up*.16f,PressRange,counterBlue,.4f,.11f);
                Say("The lung draws a steady breath.",3.2f);
            }
            if(!ward||mercyReady||!IsPerfectBlink(pulse,queued,(pos-mark).sqrMagnitude,3.5f))return;
            // Convert the unshielded pulse into a short opening on both keepers.
            foreach(var e in choir)if(e.hp>0){
                e.fracture=2.45f;
                fx.Spray(e.p+up,frost,10,4);
                fx.Wave(e.p+up*.17f,2.2f,frost,.4f,.105f);
            }
            if(testing){pulseTurned=true;Debug.Log("QA turned Vesper pulse");}
        }
    }
}
