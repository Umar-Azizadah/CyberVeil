using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        enum Cut { Butt, Pounce, Thorn, Hook, Sweep, Crush, Reversal }

        // The body plants behind the point of contact. Both the dodge window
        // and the real hit use that same point, fixed BEFORE the dash begins.
        static float Reach(Cut cut)=>cut switch{
            Cut.Hook=>10.5f,Cut.Thorn=>7,Cut.Pounce=>4.6f,Cut.Butt=>2.32f,
            Cut.Crush=>4.5f,Cut.Reversal=>3.7f,_=>3.35f
        };

        static float WindTime(Cut cut)=>cut switch{
            Cut.Hook=>1.16f,Cut.Thorn=>.88f,Cut.Pounce=>.76f,Cut.Butt=>.61f,
            Cut.Crush=>1.06f,Cut.Reversal=>.66f,_=>.83f
        };

        static float Recovery(Cut cut)=>cut switch{
            Cut.Hook=>.72f,Cut.Thorn=>.78f,Cut.Pounce=>.65f,Cut.Butt=>.47f,
            Cut.Crush=>.91f,Cut.Reversal=>.88f,_=>.36f
        };

        static Cut ReadOpponent(Foe e,float distance)
        {
            if(e.kind==1){
                if(e.barbed&&distance>2.35f&&e.cut!=Cut.Thorn)return Cut.Thorn;
                if(distance>2.32f&&e.cut!=Cut.Pounce)return Cut.Pounce;
                return Cut.Butt;
            }
            // Only the lighter cross-body sweep can be returned. Break the
            // chain with a heavy or leave its arc during the short reset.
            if(e.reversal>0&&distance<=Reach(Cut.Reversal))return Cut.Reversal;
            if(e.harpoon&&distance>3.8f&&e.cut!=Cut.Hook)return Cut.Hook;
            return distance>3.35f&&e.cut!=Cut.Crush||e.cut==Cut.Reversal||e.cut==Cut.Sweep?Cut.Crush:Cut.Sweep;
        }

        void PlanCut(Foe e,Cut cut,Vector3 aim,float distance,float wind)
        {
            e.cut=cut;
            e.pattern++;
            e.origin=e.p;
            e.aim=aim;
            e.wind=e.duration=wind;
            e.reversal=e.offCamera=0;
            e.lunging=cut==Cut.Thorn;
            e.catching=cut==Cut.Hook;
            float offset=e.kind==1?1.15f:1.78f;
            e.plant=e.catching?e.p:city.Move(e.p,aim*Max(0,distance-offset));
            e.center=e.catching?pos:e.plant+aim*offset;
            e.radius=cut switch{
                Cut.Hook=>2.38f,Cut.Thorn=>1.83f,Cut.Pounce=>1.64f,Cut.Butt=>1.58f,
                Cut.Crush=>2.22f,Cut.Reversal=>2.32f,_=>2.57f
            };
        }

        // A staggered entry has a short crossover. The arm leads the wider
        // swing and the backhand unwinds in the opposite direction.
        static void CutPose(Foe e,float t,float recover)
        {
            if(e.cut is Cut.Sweep or Cut.Reversal){
                float sign=e.flank*(e.cut==Cut.Sweep?1:-1);
                float yaw=-41*SmoothStep(0,1,t/.55f)+70*SmoothStep(0,1,(t-.65f)/.35f);
                e.rig.transform.forward=Quaternion.AngleAxis(sign*yaw*(1-recover),up)*e.aim;
            }
            if(recover>0)return;
            float start=(e.cut is Cut.Pounce or Cut.Thorn)?.62f:.72f;
            float drive=InverseLerp(start,1,t);
            e.p=Lerp(e.origin,e.plant,drive*drive*(2-drive));
        }

        void LandCut(Foe e)
        {
            if(e.catching||e.lunging)LandHunter(e);
            else if((pos-e.center).sqrMagnitude<e.radius*e.radius)Hurt(e);
            bool heavy=e.cut==Cut.Crush;
            // Dust stays on the leading edge instead of drawing the hit box.
            fx.Spray(e.center+up*.15f,heavy?amber:fire,heavy?9:4,heavy?5:3);
            music.Cue(e.kind==1?"mushroom":"slam");
            RecoverCut(e);
        }

        static void RecoverCut(Foe e)
        {
            e.recovery=Recovery(e.cut);
            if(e.cut==Cut.Sweep){
                e.reversal=e.recovery+.32f;
                e.cooldown=e.recovery;
            }else e.cooldown=e.recovery+(e.frenzy>0?.1f:e.kind==1?.36f:.48f);
        }

        // Steer around a companion's attacking side and leave a lane around
        // the Knight. The actors in reserve circle while the front commits.
        Vector3 PackSpace(Foe e,Vector3 side)
        {
            Vector3 push=zero;
            foreach(var other in foes){
                if(e==other||other.hp<=0||other.kind==Bat||Sleeping(other)||
                    other.room==6&&!spineActive)continue;
                var gap=e.p-other.p;
                if(gap.sqrMagnitude>9)continue;
                float space=other.kind==2||e.kind==2?2.68f:other.wind>0?2.35f:1.98f;
                float d=gap.magnitude;
                if(d<space)push+=(d>.01f?gap/d:side)*(space-d);
            }
            return ClampMagnitude(push*3.25f,4.6f);
        }

        // Do not send a biter through the back of a charging shield. A
        // second attacker must find a different shoulder or wait its turn.
        static bool SameLane(Foe lead,Vector3 aim,Vector3 target)=>
            lead.wind>0&&lead.kind!=Bat&&!lead.catching&&
            Dot(lead.aim,aim)>.52f&&(lead.center-target).sqrMagnitude<4;

        bool OccupiedLane(Foe e,Vector3 aim)
        {
            foreach(var lead in foes)
                if(lead!=e&&lead.hp>0&&SameLane(lead,aim,pos))return true;
            return false;
        }

        float DuelFootwork(Foe e,float dt)
        {
            var delta=pos-e.p;
            float distance=delta.magnitude;
            var root=e.rig.transform;
            var aim=distance>.001f?delta/distance:root.forward;
            var side=Cross(up,aim)*e.flank;
            bool lesson=Initiation&&e.room==0;
            bool quick=e.kind==1;
            root.forward=RotateTowards(root.forward,aim,(quick?8.6f:5.1f)*dt,0);
            Cut cut=lesson?Cut.Butt:ReadOpponent(e,distance);
            bool ready=e.cooldown<=0&&guardianOwner==null&&shockOwner==null;
            // Give an unseen opponent time to enter frame. Do not let a
            // player disable it indefinitely by facing away from the fight.
            var view=eye.transform.InverseTransformPoint(city.Surface(e.p)+up);
            float extent=view.z*Tan(.5f*eye.fieldOfView*Deg2Rad);
            bool blind=view.z<=.1f||Abs(view.x)>extent*eye.aspect||Abs(view.y)>extent;
            e.offCamera=blind?e.offCamera+dt:0;
            float wind=(lesson?1.06f:WindTime(cut))+(blind?.24f:0);
            if(!lesson&&!blind&&response>0&&run.corruption>=2&&cut!=Cut.Reversal)wind*=.91f;
            bool inReach=distance<=Reach(cut);
            bool waiting=(inReach||distance<4.6f)&&
                (!ready||!CanCommit(e)||!ClearLanding(wind)||blind&&e.offCamera<.55f||
                 cut!=Cut.Hook&&OccupiedLane(e,aim));
            // Every other biter cuts across the axe line once when the
            // Knight holds a charge. The player can turn and catch the step.
            if(!lesson&&quick&&e.flank>0&&charge>.24f&&e.evade<=-1.7f&&
                distance<5&&Dot(knight.transform.forward,-aim)>.75f)
                e.evade=.29f;
            if(e.evade<=0&&inReach&&!waiting&&Dot(root.forward,aim)>.9f){
                PlanCut(e,cut,aim,distance,wind);
                root.forward=aim;
                if(testing){
                    if(e.catching||e.lunging)Debug.Log("QA hunter "+(e.catching?"hook ":"thorn ")+e.id);
                    Debug.Log($"QA duel {cut} {e.id} wind={wind:F2} from={e.origin} toward={e.center}");
                }
                FoeCommit(e);
                return 0;
            }
            float speed=quick?(e.room==Swarm?5.3f:4.3f):3.45f;
            if(e.frenzy>0)speed*=1.45f;
            if(gardenChoice==2)speed*=1.14f;
            Vector3 velocity;
            if(e.evade>0)velocity=side*6.8f-aim*2.35f;
            else if(waiting){
                float spacing=lesson?1.65f:quick?2.8f:3.17f;
                velocity=aim*Clamp(3*(distance-spacing),-2.7f,3)+side*(lesson?.53f:quick?2.45f:1.4f);
                if(blind)velocity+=ProjectOnPlane(eye.transform.forward,up).normalized*2.1f;
            }else{
                float flank=lesson||distance>10||inReach?0:e.barbed?.52f:quick?.28f:.10f;
                velocity=(aim+side*flank).normalized*speed;
            }
            var from=e.p;
            e.p=city.Move(e.p,ClampMagnitude(velocity+PackSpace(e,side),Max(speed,velocity.magnitude))*dt);
            return (e.p-from).magnitude/Max(.0001f,dt);
        }

        void DuelStep(Foe e,float dt)
        {
            e.cooldown-=dt;e.stagger-=dt;e.recovery-=dt;e.evade-=dt;e.reversal-=dt;
            if(e.push.sqrMagnitude>.01f){
                if(e.wind<=0)e.p=city.Move(e.p,e.push*dt);
                e.push*=Exp(-8*dt);
            }
            float speed=0,phase=-1;
            if(e.stagger<=0&&e.wind<=0&&e.recovery<=0)speed=DuelFootwork(e,dt);
            if(e.wind>0){
                e.wind=Max(0,e.wind-dt);
                float t=1-e.wind/e.duration;
                phase=t*.46f;
                CutPose(e,t,0);
                FoeTell(e,t);
                if(e.catching||e.lunging)DrawHunter(e,t);
                if(e.wind<=0)LandCut(e);
            }else if(e.recovery>0){
                float r=1-e.recovery/Recovery(e.cut);
                CutPose(e,1,r);
                phase=.46f+.54f*r;
                if(e.reversal>0){
                    // Coil through the off hand, holding the fist well off
                    // centre until either the return or a guard break.
                    phase=.46f+.17f*r;
                    e.rig.transform.forward=Quaternion.AngleAxis(e.flank*(29+14*r),up)*e.aim;
                }
            }
            if(e.wind<=0){
                float space=e.kind==1?1.05f:1.4f;
                var sep=e.p-pos;
                if(sep.magnitude<space)e.p=city.Move(e.p,(sep==zero?back:sep.normalized)*Min(space-sep.magnitude,dt*9));
            }
            // Never strand a defender beyond its seal or around a right turn.
            if(e.room is 1 or 2)e.p=WingPoint(e,e.p);
            else if(e.room is 3 or 7)e.p=At(Clamp(e.p.x,-38,38),Clamp(e.p.z,35.65f,48.35f));
            else if(e.room==Swarm)e.p=Confine(e.p);
            e.rig.transform.position=e.p;
            e.rig.Pose(speed/4,phase,e.cut==Cut.Crush||e.catching?2:0,0,e.hit,0,false);
            if(e.mantle)SetMantlePose(e,phase);
        }

        void ProbeTactics()
        {
            // Separate records keep probe hits and cooldowns off living rigs.
            var biter=new Foe{kind=1,p=At(0,-8)};
            var stance=ReadOpponent(biter,4);
            Expect(stance==Cut.Pounce,"biter closes the gap");
            PlanCut(biter,stance,forward,4,WindTime(stance));
            CutPose(biter,.59f,0);
            Expect(biter.p==biter.origin,"hold until release");
            CutPose(biter,1,0);
            Expect(biter.p==biter.plant&&Distance(biter.center,At(0,-4))<.01f,"dash arrives on the committed bearing");
            Expect(IsPerfectBlink(.12f,0,0,biter.radius)&&
                !IsPerfectBlink(.12f,0,(biter.origin-biter.center).sqrMagnitude,biter.radius),"dodge only at the contact point");
            Expect(SameLane(biter,forward,biter.center)&&!SameLane(biter,right,biter.center),
                "a second biter must take a flank");
            Expect(ReadOpponent(biter,4)==Cut.Butt,"no repeated pounce");
            var hammer=new Foe{kind=2,cut=Cut.Sweep};
            RecoverCut(hammer);
            Expect(hammer.reversal>hammer.cooldown&&ReadOpponent(hammer,3)==Cut.Reversal,"return stroke");
            hammer.reversal=0;
            Expect(ReadOpponent(hammer,3)==Cut.Crush,"no return stroke after break");
            hammer.cut=Cut.Reversal;
            RecoverCut(hammer);
            Expect(hammer.recovery>.8f&&hammer.cooldown>hammer.recovery,"punishable return");
            Debug.Log("QA PASS biter commitment, perfect Blink footprint and hammer recovery");
        }
    }
}
