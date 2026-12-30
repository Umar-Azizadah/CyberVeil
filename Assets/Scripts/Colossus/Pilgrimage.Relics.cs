using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        const int BellBit=1, AfterimageBit=2, LodestoneBit=4;
        string deathCause="";
        bool chargeReleased;
        Foe bellMark, ringing;
        Vector3 echoOrigin;
        float echoDelay;
        Foe courier, runner, stitcher, recipient;
        int calls, repairs;
        float callTime, repairTime;
        const float AlertDuration=2.2f, RepairDuration=2.1f;

        void ConfigurePack()
        {
            // Change who reaches the knight first without changing save identities.
            (foes[3].home,foes[4].home,foes[5].home)=run.pack switch{
                1=>(At(-37,10),At(-26,12),At(-30,4)),
                2=>(At(-26,3),At(-37,14),At(-35,8)),
                _=>(At(-36,6),At(-29,8),At(-32,14))
            };
            (foes[6].home,foes[7].home,foes[8].home,foes[9].home)=run.lungPack switch{
                1=>(At(26,11),At(38,12),At(32,5),At(30,17)),
                2=>(At(36,3),At(36,14),At(28,10),At(28,4)),
                _=>(At(28,4),At(36,6),At(32,13),At(34,16))
            };
            (foes[10].home,foes[11].home)=run.crossingPack switch{
                1=>(At(-12,39),At(4,45)),
                2=>(At(-4,45),At(12,39)),
                _=>(At(-10,42),At(10,42))
            };
        }

        void ResetRelics()
        {
            deathCause="";
            bellMark=ringing=courier=runner=stitcher=recipient=null;
            chargeReleased=false;
            echoDelay=repairTime=callTime=0;
            calls=repairs=0;
        }

        bool RoomCleared(int room)
        {
            foreach(var e in foes)if(e.room==room&&e.hp>0)return false;
            return true;
        }

        // A furnace eruption spends one of the same attack slots. Reserve
        // enough room for the guardian's long tell and any return stroke.
        bool CanCommit(Foe foe=null)
        {
            int budget=Initiation?1:InWave?(response==0?2:run.corruption>=2?4:3):2;
            int strikes=0;
            if(GuildRun&&InWave){
                budget=response>0&&!EliteHunt&&run.corruption>=2?3:2;
                if(ventLife>0)strikes++;
                if(foe!=null&&IsGuardian(foe)&&
                    (ventLife>0||!ClearLanding(foe.room==2?PressWind:SetRoots+GlassWind)))return false;
            }
            foreach(var e in foes){
                if(e.hp<=0||e.wind<=0)continue;
                if(++strikes>=budget||foe?.kind==2&&e.kind==2)return false;
            }
            return true;
        }

        void RingBell(Foe target)
        {
            bellMark=target;
            target.fracture=2.45f;
            fx.Wave(target.p+up*.55f,1.48f,frost,.4f,.11f,inward:true);
            music.Cue("secret");
            if(testing)Debug.Log("QA relic Split Bell marked");
        }

        void ConsumeMark(Foe e,float damage)
        {
            if(e.fracture<=0)return;
            if(e==bellMark&&(run.awakened&BellBit)!=0)ringing=e;
            Fracture(e,damage);
        }

        // Resolve after the entire sweep. Enemy iteration order must never
        // decide whether the same swing consumes both marks.
        void TransferMark()
        {
            if(ringing==null)return;
            Foe next=null;
            float best=81;
            foreach(var e in foes){
                if(e==ringing||!Available(e)||e.fracture>0)continue;
                float d=(e.p-ringing.p).sqrMagnitude;
                if(d<best){next=e;best=d;}
            }
            if(next!=null){
                next.fracture=2.45f;
                fx.Strand(ringing.p+up,next.p+up,frost,clock);
                fx.Wave(next.p+up*.45f,1.8f,frost,.45f,.12f,inward:true);
                if(testing)Debug.Log("QA relic Split Bell transferred");
            }
            bellMark=ringing=null;
        }

        void ArmAfterimage()
        {
            echoOrigin=pos;
            echoDelay=(run.awakened&AfterimageBit)!=0?.55f:.26f;
        }

        void TickAfterimage(float dt)
        {
            if(echoDelay<=0)return;
            if((run.awakened&AfterimageBit)!=0&&(charge>0||swing>=0&&chargeReleased)){
                fx.Ring(echoOrigin+up*.19f,1.15f,.08f,counterBlue,forward,260,.22f);
                return;
            }
            echoDelay-=dt;
            if(echoDelay<=0)CutEcho(38,4.25f);
        }

        void ReleaseAfterimage()
        {
            if(echoDelay>0&&(run.awakened&AfterimageBit)!=0)
                CutEcho(force,5.15f);
        }

        void CutEcho(float damage,float radius)
        {
            echoDelay=0;
            fx.Wave(echoOrigin+up*.75f,radius,counterBlue,.31f,.2f,knight.transform.forward,330);
            music.Cue("phantom");
            foreach(var e in foes){
                if(!Available(e)||(e.p-echoOrigin).sqrMagnitude>radius*radius)continue;
                Damage(e,damage,counterBlue,(e.p-echoOrigin).normalized*4,Strike.Finish,secondary:true);
                if(testing)Debug.Log($"QA relic Afterimage cut {damage:F0}");
            }
        }

        void GatherBiters(Vector3 aim)
        {
            var at=city.Move(pos,aim*1.8f);
            fx.Wave(at+up*.42f,6,amber,.29f,.15f,inward:true);
            foreach(var e in foes){
                if(!Available(e)||e.kind!=1||(e.p-pos).sqrMagnitude>64)continue;
                e.push=ClampMagnitude((at-e.p)*8,52);
                e.wind=0;e.stagger=.44f;
                if(testing)Debug.Log("QA relic Lodestone pulled");
            }
        }

        void SnareRepairer()
        {
            if(stitcher==null||Distance(pos,stitcher.p)>12)return;
            var caster=stitcher;
            var before=caster.p;
            caster.p=city.Move(caster.p,MoveTowards(before,pos,Max(0,Distance(pos,before)-2.5f))-before);
            fx.Wave(before+up*.6f,2.5f,amber,.35f,.14f,inward:true);
            fx.Spray(caster.p+up,amber,16);
            BreakTether();
        }

        void FractureOnSurge()
        {
            foreach(var e in foes){
                if(!Available(e)||(e.p-pos).sqrMagnitude>64)continue;
                e.fracture=2.45f;
                fx.Wave(e.p+up*.25f,1.54f,frost,.32f,.13f);
                if(testing)Debug.Log("QA corruption Surge fracture");
            }
        }

        // A courier rallies a second biter from the same authored pack. Slaying
        // the caller prevents the rush without changing persistence indices.
        void Alert(int room,int callerIndex,int runnerIndex)
        {
            if(courier!=null||(calls&(1<<room))!=0)return;
            var caller=foes[callerIndex];
            var reserve=foes[runnerIndex];
            if(reserve==stitcher||caller==stitcher||caller.hp<=0||reserve.hp<=0||reserve.wind>0||(caller.p-pos).sqrMagnitude>144)return;
            calls|=1<<room;
            courier=caller;runner=reserve;callTime=AlertDuration;
            music.Cue("windup");
            Say("Silence the red courier.",2.2f);
            if(testing){Debug.Log("QA corruption courier");Snap("50_Courier");}
        }

        void TickCourier(float dt)
        {
            if(courier==null)return;
            if(courier.hp<=0||runner.hp<=0){
                fx.Spray(courier.p+up*1.7f,aquaGlow,12);
                courier=runner=null;
                return;
            }
            var crest=courier.p+up*1.91f;
            var socket=runner.p+up*.32f;
            fx.Strand(crest,socket,fire,clock);
            fx.Crown(crest,fire,callTime/AlertDuration);
            callTime-=dt;
            if(callTime>0)return;
            runner.frenzy=8;
            fx.Wave(socket,2.2f,fire,.31f,.17f);
            music.Cue("slam");
            courier=runner=null;
            if(testing)Debug.Log("QA corruption frenzy");
        }

        void StartRepair()
        {
            foreach(var wounded in foes){
                if(wounded.room==10||wounded.room<1||wounded.room==4||(repairs&(1<<wounded.room))!=0)continue;
                if(!Available(wounded)||wounded.hp>=wounded.life||(wounded.p-pos).sqrMagnitude>100)continue;
                foreach(var source in foes){
                    // A hunt replaces the two resident allies with summoned escorts.
                    bool ally=source.room==wounded.room||EliteHunt&&IsGuardian(wounded)&&source.room==Swarm;
                    if(!ally||IsGuardian(source)||!Available(source)||source==wounded||source==runner||source==courier||source.wind>0)continue;
                    if((source.p-wounded.p).sqrMagnitude>22*22)continue;
                    repairs|=1<<wounded.room;
                    stitcher=source;recipient=wounded;repairTime=RepairDuration;
                    source.push=zero;
                    music.Cue("interact");
                    Say("Sever the gold tether at its crown.",2.1f);
                    if(testing){Debug.Log("QA corruption repair");Snap("51_Tether");}
                    return;
                }
            }
        }

        void BreakTether()
        {
            fx.Wave(stitcher.p+up,2.2f,aquaGlow,.3f,.11f);
            fx.Spray(recipient.p+up,aquaGlow,14);
            stitcher=recipient=null;
            if(testing)Debug.Log("QA corruption tether severed");
        }

        void TickImmunity(float dt)
        {
            if(GuildLesson)return;
            if(bellMark!=null&&(bellMark.hp<=0||bellMark.fracture<=0))bellMark=null;
            // The second wing always readies a reinforcement. Drawing from the
            // cradle makes the first wing react too.
            if(run.corruption>=1||run.route==2)Alert(1,3,4);
            if(run.corruption>=1||run.route==1)Alert(2,6,7);
            TickCourier(dt);
            if(run.corruption<2){
                if(stitcher!=null)BreakTether();
                return;
            }
            if(stitcher==null)StartRepair();
            if(stitcher==null)return;
            if(!Available(recipient)||!Available(stitcher)){BreakTether();return;}
            var a=stitcher.p+up*(stitcher.kind==1?2:3.1f);
            var b=recipient.p+up*1.1f;
            fx.Strand(a,b,amber,clock);
            fx.Crown(a,amber,repairTime/RepairDuration);
            repairTime-=dt;
            if(repairTime>0)return;
            recipient.hp=Min(recipient.life,recipient.hp+65);
            fx.Wave(b,1.72f,amber,.44f,.14f,inward:true);
            music.Cue("secret");
            stitcher=recipient=null;
            if(testing)Debug.Log("QA corruption repaired");
        }
    }
}
