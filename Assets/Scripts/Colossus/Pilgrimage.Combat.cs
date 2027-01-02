using UnityEngine;
using UnityEngine.InputSystem;
using CyberVeil.Core;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        sealed class Foe
        {
            public string id;
            public BodyRig rig;
            public Fauna fauna;
            public int kind,room,pattern;
            public Vector3 home,p,aim,center,push;
            public float spawn,life,hp,hit,hitStart,fracture,stagger,cooldown,wind,duration,recovery,radius,death;
            public bool angry,barbed,harpoon,lunging,catching;
            public Cut cut;
            public readonly Expression expression=new();
            public Vector3 origin,plant;
            public float flank,evade,reversal,offCamera;
            public float loft,slow,nextMoonHit;
            public Transform mantle;
            public float frenzy;
            float baseLife;
            public void Reset(float strength=1){
                // A pooled rig can return in both ranks and both regions.
                // Always start from the authored value, including legacy resets.
                if(baseLife==0)baseLife=life;
                life=strength==1?baseLife:Round(baseLife*strength);
                rig.transform.position=p=home;
                lunging=catching=false;
                expression.Reset();
                cut=Cut.Butt;origin=plant=home;
                evade=reversal=offCamera=loft=slow=nextMoonHit=0;
                flank=(RoundToInt(home.x*3+home.z*5)&1)==0?1:-1;
                if(mantle)mantle.gameObject.SetActive(barbed||harpoon);
                hp=life;push=zero;hitStart=-1;hit=fracture=stagger=wind=recovery=death=frenzy=0;pattern=0;angry=false;
                cooldown=.45f+Abs(home.x%3)*.22f;
                rig.transform.rotation=Quaternion.Euler(0,180,0);
                if(kind!=4&&kind!=5)rig.Pose(0,-1,0,0,0,0,false);
                if(kind>=4)ResetFauna(this);
            }
        }
        struct Intent
        {
            public Vector3 walk;
            public bool light,heavy,dodge,use,phantom,gravity,power,run,target;
        }
        readonly List<Foe> foes=new();
        readonly List<Foe> choir=new();
        bool ward;
        float pulse;
        Vector3 mark;
        Foe boss,focus,locked;
        float hp=100,gauge,dash,blinkCD,invincible,charge,buffer,stun,chain,phantomCD,gravityCD,surge,stride;
        float swing=-1,duration,force,heavyBuffer,dodgeBuffer,contactPower;
        int combo,move;
        Vector3 roll,knock;
        void Populate(){
            void Spawn(string id,int type,int room,float x,float z){
                var p=At(x,z);
                var e=new Foe{id=id,home=p,kind=type,room=room,rig=Actor(type,p),life=type==1?64:room==1?345:room==2?380:type==2?210:1720};
                e.Reset();foes.Add(e);if(type==3)boss=e;
                if(room==5){choir.Add(e);e.hp=0;e.rig.gameObject.SetActive(false);}
            }
            Spawn("f0",1,0,-2,-1);Spawn("f1",1,0,3,1);Spawn("f2",1,0,0,6);
            Spawn("f3",1,1,-36,6);Spawn("f4",1,1,-29,8);Spawn("f5",2,1,-32,14);
            Spawn("f6",1,2,28,4);Spawn("f7",1,2,36,6);Spawn("f8",2,2,32,13);Spawn("f9",1,2,34,16);
            Spawn("f10",2,3,-10,42);Spawn("f11",2,3,10,42);
            Spawn("f12",3,4,0,109);
            Spawn("f13",2,5,-10,106);Spawn("f14",2,5,10,106);
        }
        void GuardHeart(float dt){
            bool alive=false;
            // Lift the shielded guardian out of the camera's orbit while the knights fight below.
            Vector3 crown=boss.p+up*6.8f;
            boss.rig.transform.position=MoveTowards(boss.rig.transform.position,crown,dt*16);
            Vector3 anchor=boss.rig.transform.position+up*2.2f;
            foreach(var guard in choir){
                if(guard.hp<=0)continue;
                alive=true;
                fx.Strand(anchor,guard.p+up*1.6f,guard.home.x<0?frost:amber,clock);
            }
            if(!alive){
                ward=false;boss.cooldown=boss.recovery=1.45f;boss.pattern=0;
                recallPending=run.corruption>=4;
                music.Cue("slam");shake=.28f;locked=boss;
                fx.Spray(boss.p+up*2,amber,130,14);Say("The second pulse. Watch for the twin strike.");
                return;
            }
            boss.rig.Pose(0,.15f,2,0,boss.hit,0,true);
            fx.Ring(boss.p+up*.18f,3.1f,.16f,veil);
            fx.Strand(anchor,city.heart.position+up*4,veil,clock);
            float prev=pulse;pulse-=dt;
            if(prev>1.12f&&pulse<=1.12f){mark=pos;music.Cue("windup");}
            if(pulse>1.12f)return;
            fx.Ring(mark+up*.15f,3.5f,.09f,mercyReady?aquaGlow:fire);
            fx.Ring(mark+up*.15f,3.5f*Clamp01(1-pulse/1.12f),.13f,mercyReady?aquaGlow:fire);
            if(pulse>0)return;
            bool shielded=mercyReady;
            if(shielded){
                mercyReady=false;fx.Wave(mark+up*.25f,4,aquaGlow,.54f);
                hp=Min(MaxHealth,hp+18);
                music.Cue("secret");Say("The little mender catches the pulse.    +18 life",2.4f);
            }else if(Distance(pos,mark)<3.5f)Hurt(boss);
            fx.Spray(mark,shielded?aquaGlow:fire,shielded?42:95,14);if(!shielded)music.Cue("slam");pulse=gardenChoice==2?2.07f:2.65f;
        }
        Intent ReadInput(float dt){
            var gp=Gamepad.current;
            Vector2 axis=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            var look=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"));
            if(look.sqrMagnitude>.001f)pad=false;
            if(gp!=null&&pad){
                axis=gp.leftStick.ReadValue();
                look=gp.rightStick.ReadValue()*dt*76;
            }
            if(locked==null){yaw+=look.x*sensitivity;pitch=Clamp(pitch-look.y*sensitivity,-8,59);}
            var cmd=new Intent{walk=Quaternion.Euler(0,yaw,0)*ClampMagnitude(At(axis.x,axis.y),1),
                light=Input.GetMouseButton(0),heavy=Input.GetMouseButton(1),run=Input.GetKey(KeyCode.LeftShift),
                dodge=Input.GetKeyDown(KeyCode.Space),use=Input.GetKeyDown(KeyCode.E),target=Input.GetMouseButtonDown(2)||Input.GetKeyDown(KeyCode.F),
                phantom=Input.GetKeyDown(KeyCode.Q),gravity=Input.GetKeyDown(KeyCode.R),power=Input.GetKeyDown(KeyCode.X)};
            if(gp!=null){
                cmd.light|=gp.buttonWest.isPressed;cmd.heavy|=gp.rightTrigger.isPressed;cmd.run|=gp.leftTrigger.isPressed;
                cmd.dodge|=gp.buttonSouth.wasPressedThisFrame;cmd.use|=gp.buttonNorth.wasPressedThisFrame;
                cmd.target|=gp.rightStickButton.wasPressedThisFrame;cmd.phantom|=gp.leftShoulder.wasPressedThisFrame;
                cmd.gravity|=gp.rightShoulder.wasPressedThisFrame;cmd.power|=gp.buttonEast.wasPressedThisFrame;
            }
            return cmd;
        }
        bool Available(Foe e)=>e.hp>0&&!Sleeping(e)&&(e.room==10||e.room<8||OuterArena(e))&&(e.room!=6||spineActive)&&(e!=boss||awakeBoss&&!ward);
        Foe Closest(float range){
            Foe best=null;
            foreach(var e in foes){
                if(!Available(e))continue;
                float d=Distance(e.p,pos);
                if(d<range){range=d;best=e;}
            }
            return best;
        }
        void PlayerStep(Intent cmd,float dt){
            dash-=dt;blinkCD-=dt;invincible-=dt;phantomCD-=dt;gravityCD-=dt;stun-=dt;
            chain-=dt;buffer-=dt;surge-=dt;hurt-=dt;foot-=dt;
            TickAfterimage(dt);
            if(cmd.target)locked=locked!=null?null:Closest(17);
            focus=locked!=null&&Available(locked)&&Distance(locked.p,pos)<6?locked:Closest(6);
            Transform body=knight.transform;
            var heading=cmd.walk.sqrMagnitude>.05f?cmd.walk.normalized:body.forward;
            if(cmd.light)buffer=counterTime>0?.3f:.22f;
            heavyBuffer-=dt;dodgeBuffer-=dt;
            TickCounter(dt);
            if(cmd.dodge)dodgeBuffer=DodgeQueue;
            if(cmd.heavy && swing>.62f)heavyBuffer=.18f;
            if(cmd.power&&gauge>=100&&surge<=0){
                spentSurge=true;
                surge=7;gauge=0;hp=Min(MaxHealth,hp+12);invincible=1;
                BeginSurge();
                if(!CampaignRun&&run.corruption>=2)FractureOnSurge();
                fx.Wave(pos+up*.16f,8,frost,.48f,.115f);fx.Spray(pos,veil,54,10);music.Cue("surge");shake=.2f;
            }
            if(CampaignRun)TickKnightActions(cmd,dt);
            if(dodgeBuffer>0&&blinkCD<=0&&stun<=0&&castTime<=0){
                BeginBlink();
                LeaveCinder();
                heavyBuffer=dodgeBuffer=0;
                dash=CampaignRun&&Rank(3)==2?.30f:.22f;blinkCD=CampaignRun&&run.role==1?.49f:.72f;invincible=.34f;roll=heading;charge=0;buffer=0;swing=-1;
                if(cmd.light&&counterTime>0)buffer=.3f;
                fx.Blink(pos);effects.Blink(city.Surface(pos));music.Cue("blink");
            }
            if(dash>0){
                pos=city.Move(pos,roll*dt*23);
                state.ChangeState(CharacterState.Dashing);return;
            }
            if(stun>0){
                pos=city.Move(pos,knock*dt);knock*=Exp(-11*dt);state.ChangeState(CharacterState.Damaged);return;
            }
            if(CampaignRun&&KnightSignature(heading,dt))return;
            if(!CampaignRun&&cmd.phantom&&Learned(0)&&phantomCD<=0){
                phantomCD=3.4f;music.Cue("phantom");invincible=.48f;
                if(found[0]&&city.Closed(0)&&Distance(pos,Cathedral.Seals[0])<7)Unseal(0);
                var target=Closest(9);
                var dir=target!=null?(target.p-pos).normalized:heading;
                if(dir==zero)dir=heading;
                float reach=target!=null?Distance(target.p,pos)+1.85f:6;
                var start=pos;pos=city.Move(pos,dir*reach);
                bool crossed=false;
                foreach(var e in foes){
                    if(!Available(e))continue;
                    var nearest=start+dir*Clamp(Dot(e.p-start,dir),0,Distance(start,pos));
                    if(Distance(nearest,e.p)<2.1f){
                        float damage=e.fracture>0?108:64;
                        OnPhantom(e);
                        ConsumeMark(e,damage);crossed=true;
                        Damage(e,damage,veil,dir*3,Strike.Phantom);
                    }
                }
                fx.Phantom(start,pos);
                fx.Blink(start);effects.Blink(city.Surface(start));
                effects.Cut(city.Surface(start),dir,1,.5f);
                fx.Spray(pos+up,frost,12,4);charge=0;swing=-1;
                if(crossed){Feed(16);TransferMark();}
            }
            if(!CampaignRun&&cmd.gravity&&Learned(1)&&gravityCD<=0){
                gravityCD=5;music.Cue("gravity");
                if(found[1]&&city.Closed(1)&&Distance(pos,Cathedral.Seals[1])<7)Unseal(1);
                var center=city.Move(pos,body.forward*2);
                bool pulled=false;
                BeginPull();
                foreach(var e in foes)if(Available(e)&&Distance(e.p,pos)<9){
                    e.fracture=2.45f;pulled=true;
                    Damage(e,44,veil,ClampMagnitude((center-e.p)*7,44),Strike.Gravity);
                    OnPull(e);
                    if(e.kind<3)e.stagger=.98f;
                }
                fx.Gravity(center);
                fx.Spray(center,frost,18,5);effects.Hit(city.Surface(center+up),false,true);
                if(pulled)Feed(18);
            }
            if(swing<0){
                if(cmd.heavy||heavyBuffer>0){
                    heavyBuffer=0;
                    WindAxes(dt);
                }else if(charge>0||buffer>0){
                    if(chain<=0)combo=0;
                    move=charge>0?2:combo%3;
                    tempered=charge>0&&InGoldWindow;
                    force=tempered?124:charge>0?Lerp(40,115,charge):move==2?49:LightAxeDamage;
                    duration=(charge>0?.56f:move==2?.49f:.34f)*(surge>0?.74f:1);
                    if(charge>0)combo=0;else combo++;
                    if(CampaignRun&&frenzyTime>0)duration*=.78f;
                    chargeReleased=charge>0;
                    contactPower=charge;swing=0;charge=buffer=0;chain=.93f;
                    CommitCounter();
                    var aim=focus!=null?(focus.p-pos).normalized:heading;
                    if(aim!=zero)body.forward=aim;
                    music.Attack(move,contactPower,Max(0,duration*ContactPhase-dt));
                }
            }
            bool attack=swing>=0;
            float speed=attack?2.4f:charge>0?3:cmd.run?9.8f:6.2f;
            if(CampaignRun&&(attack&&(run.relics&512)!=0||charge>0&&(run.awakened&512)!=0))speed=5.25f;
            if(CampaignRun&&trailSpeed>0)speed*=1.35f;
            stride=MoveTowards(stride,cmd.walk.magnitude*speed/9,dt*8);
            state.ChangeState(attack?CharacterState.Attacking:stride<.05f?CharacterState.Idle:cmd.run?CharacterState.Sprinting:CharacterState.Moving);
            if(!attack&&cmd.walk.sqrMagnitude>.05f){
                body.forward=Slerp(body.forward,heading,1-Exp(-21*dt));
                if(foot<=0){music.Cue("step");foot=cmd.run?.24f:.33f;}
            }
            pos=city.Move(pos,cmd.walk*speed*dt);
            if(attack){
                float old=swing;swing+=dt/duration;
                if(old<ContactPhase&&(focus==null||Distance(focus.p,pos)>2.15f))pos=city.Move(pos,body.forward*dt*4);
                if(old<ContactPhase&&swing>=ContactPhase){
                    bool heavy=move==2;
                    var c=tempered?amber:counterSwing?counterBlue:surge>0?frost:veil;
                    float reach=heavy?4.45f:3.67f;
                    if(CampaignRun&&run.role==2)reach+=1.25f;
                    effects.Cut(city.Surface(pos),body.forward,move,contactPower);
                    if(heavy)fx.Wave(pos+up*.19f,reach,c,.25f,.085f+.064f*contactPower,body.forward,235+65*contactPower);
                    fx.Spray(pos+body.forward*1.75f+up,c,heavy?13:5);
                    Strike strike=counterSwing?Strike.Riposte:contactPower>0?Strike.Charge:
                        heavy?Strike.Finish:move==0?Strike.Forehand:Strike.Return;
                    bool hit=false;
                    Foe bellTarget=null;
                    Foe firstBlade=null;
                    bool charged=chargeReleased;
                    if(!CampaignRun){
                        if(heavy)SoundChoir();
                        if(heavy&&!charged)BurstSeam();
                        if(charged&&(run.awakened&LodestoneBit)!=0)SnareRepairer();
                    }
                    foreach(var e in foes){
                        if(!Available(e))continue;
                        var d=e.p-pos;
                        if(d.magnitude>reach+(e==boss?1:0)||(!heavy&&Dot(body.forward,d.normalized)<-.17f&&d.magnitude>1.45f))continue;
                        float amplified=heavy&&e.fracture>0?(CampaignRun?1.25f:1.45f):1;
                        float damage=force*(surge>0?1.64f:1)*amplified+(counterSwing?36:0);
                        if(CampaignRun&&(run.relics&32)!=0)damage*=(run.awakened&32)!=0?1.30f:1.20f;
                        if(heavy)ConsumeMark(e,damage);
                        Damage(e,damage,c,d.normalized*(heavy?12+contactPower*5:3),strike);
                        if(CampaignRun&&charged&&run.role==3&&e.hp>0&&(e.kind is 1 or Slime)&&!IsGuardian(e)){
                            e.loft=.74f;e.stagger=Max(.76f,e.stagger);e.wind=0;
                            fx.Wave(e.p+up*.1f,1,amber,.32f,.12f,inward:true);
                        }
                        if(!CampaignRun)OnAxeHit(e,damage,strike);
                        else if(firstBlade==null)GuildContact(e,damage);
                        firstBlade??=e;
                        if(e.hp>0&&(bellTarget==null||e.life>bellTarget.life))bellTarget=e;
                        hit=true;
                    }
                    if(firstBlade!=null)EvolvedHit(firstBlade,heavy);
                    if(CampaignRun&&hit){
                        ChargeSupport(9);
                        GuildStrike(strike,heavy,charged,body.forward,force);
                    }
                    if(!CampaignRun)TransferMark();
                    if(tempered)SplitFloor(body.forward);
                    if(!CampaignRun&&charged)ReleaseAfterimage();
                    if(hit){
                        if(!CampaignRun){
                            if(charged&&(run.relics&LodestoneBit)!=0)GatherBiters(body.forward);
                            if(!charged&&combo%3==0&&bellTarget!=null&&(run.relics&BellBit)!=0)RingBell(bellTarget);
                        }
                        if(testing&&trial&&heavy&&force>100)chargedHit=true;
                        if(counterSwing){
                            LandCounter(body.forward);
                            if(CampaignRun&&Rank(5)>0)swing=-1;
                        }
                        pinAxes=true;
                        hitCount++;
                        if(impactReview)ReviewStrike();
                    }
                    counterSwing=false;
                }
                if(swing>=1)swing=-1;
            }
            if(surge>0)fx.SurgeEmbers(pos+up,dt);
        }
        void Feed(float value){if(surge<=0)gauge=Min(100,gauge+value*(gardenChoice==2?1.5f:1));}
        void Damage(Foe e,float amount,Color color,Vector3 impulse,Strike strike,bool secondary=false){
            if(GuildRun&&!Available(e))return;
            bool pierces=!secondary&&tempered&&(strike==Strike.Charge||strike==Strike.Riposte);
            if(!pierces&&IsGuardian(e))amount*=GuardianProtection(e);
            // A golem catches a greedy light cut with its returning arm.
            // A heavy, a flank or a well-timed riposte opens the stance.
            bool toll=CampaignRun&&!secondary&&Rank(0)>0&&(strike==Strike.Charge||strike==Strike.Riposte&&chargeReleased);
            bool braced=!toll&&e.kind==2&&!IsGuardian(e)&&e.room!=5&&e.reversal>0&&
                strike is Strike.Forehand or Strike.Return&&Dot(e.rig.transform.forward,pos-e.p)>0;
            if(braced)amount*=.28f;
            if(e.kind==Bearer){
                float guard=toll?1:ShieldScale(e,strike,secondary);
                if(toll){e.fauna.open=1.72f;e.fauna.reply=0;}
                braced=guard<1;
                amount*=guard;
            }
            e.hp-=amount;e.hitStart=clock;
            Recoil(e,impulse,braced,e.hp<=0);
            if(!secondary){
                Feed(e.room==Swarm?4:7);
                RegisterImpact(e,strike,impulse,color);
            }else fx.Spray(e.p+up,color,3,5);
            if(e==stitcher)BreakTether();
            bool crush=strike!=Strike.Forehand&&strike!=Strike.Return;
            if(!braced&&e.kind!=3&&!IsGuardian(e)){
                e.push=impulse;
                // A launched biter keeps its momentum through a glancing cut.
                // In guild waves the final headbutt drive also carries through
                // a light chain. Break it with a heavy or Blink into a riposte.
                bool launched=e.kind==1&&e.wind>0&&e.wind<=e.duration*.32f&&
                    (e.cut is Cut.Pounce or Cut.Thorn||GuildRun&&InWave&&e.cut==Cut.Butt);
                bool interrupt=e.kind==1&&(!launched||crush&&!secondary)||
                    crush&&e.wind>e.duration*.35f&&!(secondary&&e.room==Swarm);
                if(crush&&!secondary){e.reversal=0;e.evade=0;}
                if(interrupt){e.wind=0;e.cooldown=Max(e.cooldown,.26f);}
                if(e.wind<=0)e.stagger=crush?.36f:e.kind==1?.21f:.065f;
                if(CampaignRun&&!secondary&&e.wind<=0&&e.room!=5){
                    if(run.role==0)e.stagger+=.12f;
                    if(toll&&Rank(0)==2)e.stagger+=.48f;
                }
            }
            if(e.hp>0)return;
            if(HarvestTarget(e))Harvest(e,!secondary);
            if(e==guardianOwner)ClearGuardianAttack();
            if(e.mantle)e.mantle.gameObject.SetActive(false);
            if(e==shockOwner)shockOwner=null;
            if(IsGuardian(e)){
                var plate=e.room==1?antlers:piston;
                if(plate)plate.gameObject.SetActive(false);
                fx.Spray(e.p+up*2.2f,e.room==1?frost:amber,36,9);
                if(testing)Debug.Log("QA guardian fallen "+e.id);
            }
            music.Cue("kill");fx.Spray(e.p+up,fire,8,7);
            if(!secondary)Feed(e.room==Swarm?6:10);
            if(e.room<4&&RoomCleared(e.room)&&(run.vow&2)==0)hp=Min(MaxHealth,hp+6);
            if(e!=boss)return;
            awakeBoss=false;finished=true;locked=null;music.Cue("win");
            fx.Wave(e.p,16,amber,1.2f,.36f);Say("The guard falls. Only your hand stands between two beats.",6);
            Camp(5);
        }
        void Hurt(Foe e){
            string attack=e==boss?ward?"Heart pulse":e.pattern%3==2?"Vesper’s leap":
                e.angry?"Paired strike":"Vesper’s hammer":e.kind==2?"Hammer blow":"Headbutt";
            Wound(e==boss?e.angry?32:26:e.kind==2?23:e.frenzy>0?22:Initiation&&e.room==0?9:15,(pos-e.p).normalized,attack);
        }
        void Wound(float amount,Vector3 direction,string attack="Lung press",bool hazard=false){
            if(invincible>0||hp<=0)return;
            // Only committed expedition enemies hit harder. Leave lessons,
            // the furnace and every Heart encounter at the original damage.
            if(GuildRun&&InWave&&!hazard)amount=Round(amount*(EliteHunt?1.15f:1.12f));
            if(CampaignRun)GuildAbsorb(ref amount);
            hp-=amount;
            if(testing)Debug.Log($"QA wound {attack} {amount} life={hp}");
            invincible=.77f;hurt=.36f;shake=.23f;music.Cue("hurt");fx.Spray(pos+up,fire);
            if(hp<=0||!SpendSuture()){
                ResetCounter();
                stun=.17f;knock=direction*18;
                charge=buffer=0;swing=-1;
            }
            if(hp<=0){deathCause=attack;hp=0;fallen=0;SetPage(Page.Dead);music.Cue("death");}
        }
        void EnemyStep(float dt){
            engaged=false;
            TickImmunity(dt);
            TickGuardianShock(dt);
            foreach(var e in foes){
                if(e.room==6&&!spineActive&&e.hp>0)continue;
                if(e.hp>0&&Sleeping(e))continue;
                if(e.room>=8&&e.room!=10&&e.hp>0&&!OuterArena(e)){
                    if(e.wind>0||e.hit>0||e.p!=e.home){
                        e.wind=e.hit=e.recovery=e.stagger=e.reversal=e.evade=e.offCamera=0;
                        e.push=zero;e.p=e.home;
                        e.hitStart=-1;e.cooldown=.75f;
                        e.rig.Pose(0,-1,0,0,0,0,false);
                        if(e.mantle)SetMantlePose(e,-1);
                    }
                    continue;
                }
                bool recovering=e.hit>0;
                e.hit=Clamp01(1-(clock-e.hitStart)/.218f);
                if(e.hp<=0){
                    e.loft=0;
                    if(!e.rig.gameObject.activeSelf)continue;
                    e.death+=dt*(e==boss?.58f:1.85f);
                    if(e.kind>=4)FaunaCorpse(e);
                    else e.rig.Pose(0,-1,0,0,e.hit,e.death,false);
                    if(e.death>=1)e.rig.gameObject.SetActive(false);
                    continue;
                }
                bool king=e==boss;
                if(e.frenzy>0){
                    e.frenzy-=dt;
                    fx.Ring(e.p+up*1.45f,.59f,.075f,amber,e.rig.transform.right,76,.31f);
                    fx.Ring(e.p+up*1.45f,.59f,.075f,amber,-e.rig.transform.right,76,-.31f);
                }
                if(king&&arrival>0){Entry(dt);continue;}
                if(e.fracture>0){
                    e.fracture-=dt;
                    if(king||IsGuardian(e)||e.room==5)
                        fx.Ring(e.p+up*.25f,king?1.9f:.89f,.058f,frost,e.rig.transform.forward,265,.19f);
                    else fx.Ring(e.p+up*1.17f,.85f,.075f,frost,e.rig.transform.forward,91,.47f);
                }
                e.loft=Max(0,e.loft-dt);
                // Slow approach, never alter a committed windup or a projectile's clock.
                float step=dt;
                if(CampaignRun&&e.slow>0){
                    e.slow-=dt;
                    if(e.wind<=0&&e.stagger<=0&&e.recovery<=0&&e.kind!=Bat&&!IsGuardian(e)){
                        step*=.55f;
                        fx.Ring(e.p+up*.19f,.72f,.055f,counterBlue,e.rig.transform.forward,156,.16f);
                    }
                }
                if(TryDecoy(e,dt)){engaged=true;continue;}
                if(e.kind>=4){engaged=true;FaunaStep(e,step);continue;}
                var delta=pos-e.p;
                float d=delta.magnitude;
                if(e==stitcher||e==runner){
                    engaged=true;
                    e.rig.Pose(0,.27f,2,0,e.hit,0,false);
                    continue;
                }
                if(e.mantle&&e.wind<=0)SetMantlePose(e,-1);
                if(IsGuardian(e)){
                    WingGuardian(e,dt,recovering);
                    continue;
                }
                if(king?!awakeBoss:!(Initiation&&pairAwake&&e.room==0)&&!ActiveDefender(e)&&!Pursuing(e,d)&&e.wind<=0){
                    if(recovering||e.hit>0)e.rig.Pose(0,-1,0,0,e.hit,0,e.angry);
                    continue;
                }
                engaged=true;
                if(king&&e.hp<=e.life*.5f&&!e.angry){
                    shockOwner=null;
                    e.angry=ward=true;e.wind=0;locked=null;pulse=2;
                    music.Cue("slam");shake=.28f;
                    foreach(var guard in choir){
                        guard.rig.gameObject.SetActive(true);guard.Reset();fx.Spray(guard.p,fire,32);
                    }
                    fx.Wave(e.p+up*.16f,13,fire,.78f,.13f);
                    Say("The heart shields Vesper. Kill the two keepers to break their bond.");
                }
                if(king&&ward){GuardHeart(dt);continue;}
                if(king&&TickRecall(dt))continue;
                // Vesper and the two Black Heart keepers retain their original choreography.
                if(!king&&e.room!=5){DuelStep(e,step);continue;}
                e.cooldown-=dt;e.stagger-=dt;e.recovery-=dt;
                float speed=0,phase=-1;
                if(e.push.sqrMagnitude>.01f){e.p=city.Move(e.p,e.push*dt);e.push*=Exp(-8*dt);}
                if(e.stagger<=0&&e.wind<=0&&e.recovery<=0){
                    if(d>.01f)e.rig.transform.forward=Slerp(e.rig.transform.forward,delta.normalized,dt*10);
                    float distance=king?4.45f:2.7f;
                    if(d>distance&&!(king&&e.cooldown<=0&&e.pattern%3==1)){
                        speed=king?4.2f:3.1f;
                        if(e.frenzy>0)speed*=1.65f;
                        if(gardenChoice==2&&(!king||e.angry))speed*=1.14f;
                        e.p=city.Move(e.p,delta.normalized*speed*dt);
                    }else if(e.cooldown<=0&&CanCommit(e)&&guardianOwner==null&&shockOwner==null){
                        e.pattern++;
                        e.duration=king?(e.angry?.72f:1.04f):.98f;
                        e.wind=e.duration;e.aim=delta.normalized;
                        e.center=king&&e.pattern%3==2?pos:e.p;
                        e.radius=king?e.pattern%3==1?6.9f:e.pattern%3==2?4.5f:5.8f:3.9f;
                        music.Cue("windup");
                    }
                }
                if(e.wind>0){
                    e.wind-=dt;
                    float t=1-e.wind/e.duration;
                    phase=t*.46f;
                    var p=e.center+up*.135f;
                    fx.Ring(p,e.radius,.087f,fire);fx.Ring(p,e.radius*t,.16f,fire);
                    if(king&&t>.63f)fx.Spray(p,fire,3,5);
                    if(e.wind<=0){
                        if(king&&e.pattern%3==2){
                            fx.Spray(e.p+up,fire,50,10);
                            var landing=city.Move(e.center,-e.aim*1.7f);
                            e.p=landing;
                        }
                        if(Distance(pos,e.center)<e.radius)Hurt(e);
                        fx.Wave(p,e.radius,fire,.31f,.32f);
                        fx.Spray(p,fire,king?80:22,king?13:6);
                        music.Cue("slam");
                        if(king)shake=.2f;
                        e.recovery=king&&e.angry?.32f:.55f;
                        e.cooldown=king?(e.angry&&e.pattern%2==1?.34f:1.3f):1.74f;
                        if(king&&e.pattern%3==1)ScheduleGuardianShock(e,e.center);
                    }
                }else if(e.recovery>0)phase=1-.54f*Clamp01(e.recovery/(king&&e.angry?.32f:.55f));
                float space=king?2.25f:1.4f;
                var sep=e.p-pos;
                if(sep.magnitude<space)e.p=city.Move(e.p,(sep==zero?back:sep.normalized)*Min(space-sep.magnitude,dt*9));
                foreach(var other in foes){
                    if(other==e||other.hp<=0||Sleeping(other)||other.room==6&&!spineActive)continue;
                    var v=e.p-other.p;if(v.sqrMagnitude<1.96f)e.p=city.Move(e.p,v.normalized*dt*2.4f);
                }
                e.rig.transform.position=king?MoveTowards(e.rig.transform.position,e.p,dt*26):e.p;
                e.rig.Pose(speed/4,phase,e.pattern%3,0,e.hit,0,e.angry);
                if(e.mantle)SetMantlePose(e,phase);
            }
        }
    }
}
