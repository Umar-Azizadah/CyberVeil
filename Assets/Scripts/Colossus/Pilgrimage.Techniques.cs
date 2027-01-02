using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // 0 absent, 1 learned, 2 and 3 are alternative evolutions, never cumulative.
        static readonly string[,] techniqueNames={
            {"Toll","Hammer","Fault"}, {"Arc","Storm","Return"},
            {"Iron Moon","Crescent","Eclipse"}, {"Backdraft","Slipstream","Reprise"},
            {"Red Feast","Hunger","Frenzy"}, {"Glass Rain","Reversal","Second Wind"}
        };
        static readonly string[,] techniqueRules={
            {"Charges pierce ordinary guards.","Piercing blows stagger longer.","Charges split a line through the pack."},
            {"Finishers arc to two more foes.","Lightning jumps to five foes.","Last bolt rebounds into your target."},
            {"Finishers summon two orbiting blades.","Heavy blows fling active blades wide.","Tight orbits shield you from bat bolts."},
            {"Blink preserves your combo.","Blink carries you 35% farther.","Perfect Blink echoes your last cut."},
            {"Finish a combo for 5 Veil.","Gain 2 Veil and recover 3 life.","Finishers briefly speed up your axes."},
            {"Move immediately after a riposte.","Ripostes refresh Blink.","Ripostes restore 6 life."}
        };
        internal static string TechName(int line,int rank)=>techniqueNames[line,Clamp(rank-1,0,2)];
        internal static string TechText(int line,int rank)=>techniqueRules[line,Clamp(rank-1,0,2)];

        const float LightAxeDamage=28;
        float moonLife, moonLock, fling, trailSpeed, echoCut, frenzyTime, lastCut;
        Foe lastTarget;
        int bellCount;
        bool protectedHit;
        void ResetTechniques(){
            moonLife=moonLock=fling=trailSpeed=echoCut=frenzyTime=lastCut=0;
            protectedHit=false;
            lastTarget=null;
            bellCount=0;
        }

        void GuildAbsorb(ref float amount){
            protectedHit=false;
            if((run.relics&16)==0||run.guardCD>0)return;
            amount=Max(0,amount-12);
            protectedHit=(run.awakened&16)!=0;
            run.guardCD=12;
            fx.Wave(pos+up*.58f,1.8f,aquaGlow,.28f,.14f);
        }

        void GuildBlink(){
            if(Rank(3)>0)chain=Max(chain,.94f);
            if((run.relics&2)!=0)echoCut=3;
            if((run.relics&8)==0)return;
            seamStart=seamEnd=pos;
            seamTime=2.22f;
        }

        // First target per sweep. Extra damage never re-enters these hooks.
        void GuildContact(Foe e,float damage){
            bool changed=lastTarget!=e;
            float bonus=0;
            if((run.relics&64)!=0&&changed&&lastTarget!=null){
                bonus+=lastCut*.35f;
                fx.Strand(lastTarget.p+up,e.p+up,amber,clock);
                if((run.awakened&64)!=0)e.slow=1.4f;
            }
            if(echoCut>0){
                echoCut=0;
                bonus+=damage*((run.awakened&2)!=0?.5f:.3f);
                fx.Wave(e.p+up,1.6f,counterBlue,.23f,.17f,-knight.transform.forward,195);
            }
            lastCut=damage;
            lastTarget=e;
            bellCount=changed?1:bellCount+1;
            if(bellCount>=3){
                bellCount=0;
                if((run.relics&1)!=0){
                    bonus+=30;
                    fx.Crown(e.p+up,amber,1);
                    if((run.awakened&1)!=0&&e!=boss&&!IsGuardian(e)){
                        e.wind=0;e.stagger=.45f;
                    }
                }
            }
            if(bonus>0&&Available(e))Damage(e,bonus,counterBlue,zero,Strike.Finish,true);
        }

        void GuildStrike(Strike strike,bool heavy,bool charged,Vector3 aim,float force){
            bool finish=strike==Strike.Finish;
            if(charged&&Rank(0)==3){
                var end=city.Move(pos,aim*10);
                fx.Strand(pos+up*.25f,end+up*.25f,amber,clock);
                foreach(var e in foes)if(Available(e)&&ToSeam(e.p,pos,end)<3)
                    Damage(e,46,amber,aim*8,Strike.Finish,true);
            }
            if(heavy&&moonLife>0&&Rank(2)==2)fling=.55f;
            if(finish){
                if(Rank(2)>0&&moonLock<=0){
                    moonLife=3;moonLock=2;
                    fx.Wave(pos+up*.55f,3.45f,veil,.28f,.08f);
                }
                if((run.relics&4)!=0){
                    var point=city.Move(pos,aim*1.8f);
                    fx.Wave(point+up*.22f,5.6f,amber,.24f,.11f,inward:true);
                    foreach(var e in foes)if(Available(e)&&e!=boss&&!IsGuardian(e)&&(e.p-point).sqrMagnitude<32)
                        e.push=ClampMagnitude((point-e.p)*7,40);
                    if((run.awakened&4)!=0)Feed(5);
                }
                if(Rank(4)>0){
                    Feed(Rank(4)==2?2:5);
                    if(Rank(4)==2)hp=Min(MaxHealth,hp+3);
                    if(Rank(4)==3)frenzyTime=1.85f;
                }
                if(Rank(1)>0&&lastTarget!=null)ChainBolt(lastTarget);
            }
            if(surge>0&&(run.relics&256)!=0&&(finish||strike==Strike.Forehand&&(run.awakened&256)!=0)){
                var origin=pos+Cross(up,aim)*1.65f;
                fx.Strand(pos+up,origin+up,veil,clock);
                EchoStrike(origin,4.8f,force*1.64f,veil,aim);
            }
        }

        void ChainBolt(Foe source){
            int mode=Rank(1);
            var head=source.p;
            int count=0;
            while(count<(mode==2?5:2)){
                float best=mode==2?88:45;
                Foe victim=null;
                foreach(var other in foes){
                    if(other==source||!Available(other)||System.Array.IndexOf(conductive,other,0,count)>=0)continue;
                    float d=(head-other.p).sqrMagnitude;
                    if(d<best){best=d;victim=other;}
                }
                if(victim==null)break;
                conductive[count++]=victim;
                fx.Strand(head+up,victim.p+up,frost,clock);
                Damage(victim,24,frost,zero,Strike.Return,true);
                head=victim.p;
            }
            if(mode==3&&count>0&&Available(source)){
                fx.Strand(head+up,source.p+up,counterBlue,clock);
                Damage(source,42,counterBlue,zero,Strike.Return,true);
            }
        }

        void TickTechniques(float dt){
            if(run.guardCD>0&&engaged)run.guardCD=Max(0,run.guardCD-dt);
            echoCut-=dt;trailSpeed-=dt;frenzyTime-=dt;
            if(seamTime>0){
                seamTime-=dt;
                if(dash>0)seamEnd=pos;
                fx.Strand(seamStart+up*.17f,seamEnd+up*.17f,aquaGlow,clock);
                fx.Strand(seamStart+up*.37f,seamEnd+up*.37f,counterBlue,clock+.2f);
                foreach(var e in foes)if(Available(e)&&ToSeam(e.p,seamStart,seamEnd)<2.56f)e.slow=.4f;
                if(dash<=0&&(run.awakened&8)!=0&&ToSeam(pos,seamStart,seamEnd)<1.5f)trailSpeed=1.25f;
            }
            moonLock-=dt;fling-=dt;
            if(moonLife<=0)return;
            moonLife-=dt;
            float r=Rank(2)==3?2.5f:3.45f;
            if(fling>0)r+=Sin(PI*fling/.55f)*4;
            for(int i=0;i<2;i++){
                float turn=clock*5.8f+i*PI;
                var dir=At(Cos(turn),Sin(turn));
                var mid=pos+dir*r;
                var tint=i==0?counterBlue:amber;
                fx.Ring(pos+up*.78f,r,.14f,tint,dir,52,.08f);
                fx.Ring(mid+up*.78f,.52f,.18f,tint,dir,205,.22f);
                // Sample the visible blades every frame. Both blades share
                // one cooldown per target, even if a finisher refreshes them.
                foreach(var e in foes){
                    if(e.nextMoonHit>clock||(e.p-mid).sqrMagnitude>2.8f||!Available(e))continue;
                    e.nextMoonHit=clock+.33f;
                    Damage(e,LightAxeDamage*(surge>0?1.64f:1)*.7f,tint,dir*2,Strike.Return,true);
                }
            }
        }
    }
}
