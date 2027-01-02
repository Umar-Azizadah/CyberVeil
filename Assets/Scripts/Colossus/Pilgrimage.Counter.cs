using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        const float CounterWindow=1.45f, EchoLifetime=.38f, DodgeQueue=.12f;
        float counterTime,counterFlash,echoAge;
        int perfectBlinks,counterHits;
        bool counterSwing;
        static readonly Color counterBlue=new Color(.16f,.43f,1.48f,1);

        // Match the same open discs and wind clocks as the actual damage tests.
        // Time spent in the input buffer cannot turn an early press into a perfect one.
        internal static bool IsPerfectBlink(float remaining,float queued,float distanceSq,float radius)
            =>remaining>0 && remaining+queued<=.16f && distanceSq<radius*radius;

        bool InDanger(float queued)
        {
            if(invincible>0||hp<=0)return false;
            if(PressThreat(queued)||GuardianThreat(queued)||SpineThreat(queued)||OuterThreat(queued)||FaunaThreat(queued)||VentThreat(queued))return true;
            if(ward&&!mercyReady&&IsPerfectBlink(pulse,queued,(pos-mark).sqrMagnitude,3.5f))return true;
            foreach(var e in foes){
                if(Available(e)&&IsPerfectBlink(e.wind,queued,(pos-e.center).sqrMagnitude,e.radius))
                    return true;
            }
            return false;
        }

        void BeginBlink()
        {
            dashStart=pos;
            // One answer per Blink, even when multiple windups overlap.
            ResetCounter();
            float queued=Max(0,DodgeQueue-dodgeBuffer);
            if(!InDanger(queued))return;
            AnswerPulse(queued);
            AnswerGuardian(queued);
            AnswerSpine(queued);
            AnswerFauna(queued);
            AnswerVent(queued);
            AnswerOuter(queued);
            if(CampaignRun&&Rank(3)==3&&lastCut>0)EchoStrike(pos,4,lastCut,counterBlue,zero);
            if(!CampaignRun)ArmChoir();
            ChargeSupport(18);
            Feed(10);
            if(!CampaignRun&&(run.relics&AfterimageBit)!=0)ArmAfterimage();
            perfectBlinks++;
            counterTime=CounterWindow;
            LeaveEcho();
            fx.Wave(pos+up*.12f,1.84f,counterBlue,.27f,.078f,inward:true);
            Kick(-knight.transform.forward,.035f,.016f,-2.7f,.21f);
            // Let the existing hitstop owner restore the game clock.
            stop.DoHitstop(.14f,.34f);
            if(testing)Debug.Log($"QA perfect blink {perfectBlinks} at {pos}");
        }

        void TickCounter(float dt)
        {
            counterTime=Max(0,counterTime-dt);
            counterFlash=Max(0,counterFlash-dt);
            if(counterTime>0&&dash<=0&&charge<=0){
                float a=counterTime/CounterWindow;
                fx.Charge(.36f+.24f*a);
            }
            if(!echo||!echo.enabled)return;
            echoAge+=dt;
            if(echoAge>=EchoLifetime){echo.enabled=false;return;}
            float t=echoAge/EchoLifetime;
            echoTint.SetColor(TintId,new Color(.32f,.063f,1.28f,.48f*Sin(PI*Sqrt(t))));
        }

        // Spend the opportunity on release. The riposte must still connect
        // through the normal hit test, and a miss cannot bank another swing.
        void CommitCounter()
        {
            counterSwing=counterTime>0;
            if(!counterSwing)return;
            counterTime=0;
            effects.RevealAxes();
            if(move!=2){
                move=2;
                duration=.395f*(surge>0?.74f:1);
            }
            contactPower=Max(contactPower,.68f);
        }

        void LandCounter(Vector3 aim)
        {
            counterHits++;
            ShatterRiposte();
            if(!CampaignRun&&run.corruption>=3)DelayRiposte(aim);
            counterFlash=.28f;
            fx.Wave(pos+up*.64f,3.4f,counterBlue,.23f,.083f,aim,134);
            if(testing)Debug.Log($"QA riposte {counterHits} at {pos}");
        }

        // Freeze just the original skinned pose at takeoff. Leave the actual
        // knight and both axe materials entirely under LegacyEffects' control.
        SkinnedMeshRenderer sourceSkin;
        MeshRenderer echo;
        Mesh echoMesh;
        Material echoTint;
        static readonly int TintId=Shader.PropertyToID("_Color");
        void LeaveEcho()
        {
            if(!echo){
                sourceSkin=knight.GetComponentInChildren<SkinnedMeshRenderer>();
                var shader=Resources.Load<Shader>("Effects/VeilParticle");
                if(!sourceSkin||!shader)return;
                var ghost=new GameObject("Perfect Blink   /   echo",typeof(MeshFilter),typeof(MeshRenderer));
                echo=ghost.GetComponent<MeshRenderer>();
                echo.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                echoTint=new Material(shader);
                echo.sharedMaterial=echoTint;
                echoMesh=new Mesh{name="Counter pose"};
                ghost.GetComponent<MeshFilter>().sharedMesh=echoMesh;
            }
            var pose=sourceSkin.transform;
            echo.transform.SetPositionAndRotation(pose.position,pose.rotation);
            echo.transform.localScale=pose.lossyScale;
            sourceSkin.BakeMesh(echoMesh,false);
            echoTint.SetColor(TintId,new Color(.16f,.02f,.88f,.23f));
            echoAge=0;
            echo.enabled=true;
        }

        void ResetCounter()
        {
            counterSwing=false;
            counterTime=counterFlash=0;
            if(echo)echo.enabled=false;
        }
        void DisposeCounter()
        {
            DisposeProjection();
            if(echo)Destroy(echo.gameObject);
            if(echoMesh)Destroy(echoMesh);
            if(echoTint)Destroy(echoTint);
        }
    }
}
