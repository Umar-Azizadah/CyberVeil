using System.Collections.Generic;
using CyberVeil.Core;
using CyberVeil.Systems;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage : MonoBehaviour
    {
        public Shader lit,unlit,sky,surface;
        enum Page { Title, Run, Pause, Map, Dead, Choice, End, Triage, Draft, Fork, Evolve, Arrival, Decision }
        Page page;
        Camera eye;
        ColossusStep strideScene;
        Chancel chancel;
        Wayside wayside;
        Cathedral city;
        BodyRig knight;
        CharacterStateMachine state;
        HitstopManager stop;
        PulseField fx;
        LegacyEffects effects;
        Archive archive;
        VeilAudio music;
        Vector3 pos,pan,checkpoint;
        float yaw,pitch=15,shake,clock,elapsed,foot,notice,areaTime,hurt,fallen;
        float volume=.74f,sensitivity=2.2f;
        string story="",hint="";
        bool pad,revealed,awakeBoss,finished,spare,engaged;
        int district,checkpointIndex;
        readonly bool[] found=new bool[5];
        readonly HashSet<int> visited=new();
        readonly Color fire=Masonry.Ink("FF3358",true),amber=Masonry.Ink("FFAF32",true),
            frost=Masonry.Ink("7549FF",true),veil=Masonry.Ink("EC0EFF",true);
        const string SaveKey="CyberVeil.Heart.v1.";
        int Names=>(found[2]?1:0)+(found[3]?1:0)+(found[4]?1:0);
        float MaxHealth=>100+Names*15-(CampaignRun&&(run.relics&32)!=0?15:0);
        static Vector3 At(float x,float z)=>new Vector3(x,0,z);
        static readonly Vector3[] camps={At(0,-18),At(-32,18),At(32,18),At(0,43),At(0,87),At(0,110)};
        static readonly string[] areas={"","The Hollow Nave","Orchard of Glass","The Red Lung","The Spinal Walk","Chamber of the Last Beat","The Forgotten Garden","The Starwell","The Bellows","The Hanging Aqueduct"};

        void Start(){
            testing=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvTest")>=0;
            #if UNITY_EDITOR
            testing=UnityEditor.SessionState.GetBool("CyberVeil.TestRoute",false);
            UnityEditor.SessionState.EraseBool("CyberVeil.TestRoute");
            #endif
            if(testing)Application.runInBackground=true;
            if(testing&&!Application.isEditor){QualitySettings.vSyncCount=0;Application.targetFrameRate=120;}
            volume=testing?.35f:PlayerPrefs.GetFloat(SaveKey+"volume",.74f);
            impactScale=testing||ExpeditionStore.GuildTesting?1:Clamp01(PlayerPrefs.GetFloat(SaveKey+"shake",1));
            sensitivity=testing?2.2f:PlayerPrefs.GetFloat(SaveKey+"look",2.2f);
            eye=new GameObject("Pilgrim camera",typeof(AudioListener)).AddComponent<Camera>();
            eye.tag="MainCamera";eye.nearClipPlane=.08f;eye.farClipPlane=315;eye.allowHDR=true;
            archive=Archive.Load();
            city=new Cathedral(this,eye);
            fx=new PulseField(surface,eye,city);
            music=gameObject.AddComponent<VeilAudio>();music.Init();
            stop=HitstopManager.Instance?HitstopManager.Instance:new GameObject("Sword impact").AddComponent<HitstopManager>();
            knight=Actor(0,camps[0]);state=knight.gameObject.AddComponent<CharacterStateMachine>();
            checkpoint=camps[0];pos=At(-1.1f,71);knight.transform.rotation=Quaternion.Euler(0,-75,0);
            knight.transform.position=city.Surface(pos);
            effects=gameObject.AddComponent<LegacyEffects>();effects.Init(unlit,knight.transform,eye);
            Populate();PopulatePatrol();PopulateFork();InitGarden();
            wayside=new Wayside(city,surface);chancel=new Chancel(lit,unlit);
            InitOutworks();
            lung=new LungPress(city,surface);
            strideScene=new ColossusStep(lit,unlit);InitType();SetPage(Page.Title);
            InitConduit();
            PopulateWaves();
            InitMist();
            if(testing)InitPilot();
            LoadProfile();
            if(!testing && GuildTravel.InGuild)EnterFromHome();
        }
        BodyRig Actor(int kind,Vector3 where){
            if(kind>=4)return FaunaActor(kind,where);
            var o=new GameObject(kind==0?"CyberKnight":kind==1?"Mushroom":kind==2?"Golem":"Vesper");
            o.transform.position=city.Surface(where);var rig=o.AddComponent<BodyRig>();rig.Init(kind,lit,unlit);return rig;
        }
        void SetPage(Page p){
            // A menu confirm and Blink share a button. Consume the whole transition frame.
            if(p==Page.Run&&page!=Page.Run)justAnswered=true;
            page=p;elapsed=0;
            if(p==Page.Dead)RecordDeath();
            if(testing)return;
            Cursor.lockState=p==Page.Run?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=p!=Page.Run;
        }
        void OnApplicationFocus(bool focus){
            if(!focus&&!testing&&page==Page.Run)SetPage(Page.Pause);
            if(!focus&&page==Page.Arrival&&arrivalTarget==Page.Run)arrivalTarget=Page.Pause;
        }
        void OnDestroy(){
            if(curtain)Destroy(curtain);
            fx?.Dispose();city?.Dispose();
            DisposeFauna();DisposeMist();DisposeIllustrations();DisposeOutworks();
            DisposeConduit();DisposeGuardians();
            ReleasePad();
            DisposeWingDetour();DisposeCounter();lung?.Dispose();
            chancel?.Dispose();wayside?.Dispose();garden?.Dispose();strideScene?.Dispose();
            if(!testing){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
            Shader.SetGlobalInteger(contactCount,0);
            if(stop)stop.Release();
        }
        void Say(string s,float seconds=4){story=s;notice=seconds;}
        void Respawn(){
            pos=checkpoint;pan=zero;fallen=0;hp=MaxHealth;invincible=1;gauge=0;
            dash=blinkCD=surge=charge=buffer=phantomCD=gravityCD=stun=hurt=chain=0;
            swing=-1;combo=0;awakeBoss=false;locked=null;focus=null;engaged=false;
            stop.Release();pinAxes=false;pendingWeight=0;
            ward=false;arrival=0;impulseAge=1;heavyBuffer=dodgeBuffer=0;
            ResetCounter();pressure=-1;music.StopPress();
            mercyReady=gardenChoice==1;
            foreach(var guard in choir){guard.hp=0;guard.rig.gameObject.SetActive(false);}
            yaw=readPitch=0;pitch=14;knight.transform.rotation=Quaternion.identity;

            SetPage(Page.Run);music.Cue("interact");
        }
        void Restart(){
            if(CampaignHeart&&page==Page.End&&!AcknowledgeEnding())return;
            if(travel){ReturnHome();return;}
            #if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            #else
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
            #endif
        }
        void End(bool saveGod){
            if(CampaignHeart){EndCampaign(saveGod);return;}
            spare=saveGod;SetPage(Page.End);music.Cue("win");
            profile.endings|=saveGod?1:2;
            profile.clears++;
            profile.lastBuild=run.relics;profile.lastSeed=run.seed;
            if(run.vow>0)profile.vowsWon|=1<<(run.vow-1);
            profile.run=null;
            CommitProfile();
        }
        void Update(){
            if(Transferring)return;
            float raw=Min(Time.unscaledDeltaTime,.08f);
            float dt=Min(Time.deltaTime,.05f);
            elapsed+=raw;
            justAnswered=false;
            if(page==Page.Arrival)TickEntry();
            else if(testing&&padProbe==null)Monitor(raw);
            else Menus();
            if(Transferring)return;
            fx.Clear();
            if(page==Page.Run&&!justAnswered){
                clock+=dt;notice-=dt;areaTime-=dt;
                var input=testing&&padProbe==null?Pilot(dt):GuildDriving?GuildPilot(dt):arrival>0?default:ReadInput(dt);
                if(!stop.Holding)pinAxes=false;
                if(page==Page.Run&&arrival<=0){
                    PlayerStep(input,dt);
                    if(GuildRun)ConfineEncounter();
                    if(!CampaignRun)TickBonds(dt);
                    if(!CampaignRun)TickHeirlooms(dt);
                    TickEvolution(dt);
                    ResolveImpact();
                }
                else{invincible=.4f;stride=0;swing=-1;charge=0;}
                // Includes dash and hit reactions, which return early from PlayerStep.
                if(awakeBoss&&pos.z<91)pos.z=91;
                if(page==Page.Run&&!GuildRun)TickPress(dt);
                if(page==Page.Run&&(!GuildRun||CampaignSpine))TickSpine(dt);
                if(page==Page.Run&&!GuildRun)TickOutworks(dt);
                if(page==Page.Run)TickWaves(dt);
                if(page==Page.Run)EnemyStep(dt);
                if(testing)CheckDamageSkins();
                if(page==Page.Run)Explore(input,dt);
                if(page==Page.Run&&GuildRun&&!CampaignHeart)CheckObjective();
                if(page==Page.Run)GuidePath();
            }else if(page==Page.Dead)fallen=Min(1,fallen+dt);
            else if(page==Page.Title||page==Page.End||page==Page.Choice)clock+=dt;
            if(padProbe!=null)CheckPad(raw);
            knight.transform.position=city.Surface(pos);
            effects.Surge(surge>0&&hp>0);
            music.SetSurge(surge>0&&hp>0);
            foreach(var e in foes)if(e.hp>0&&(!ward||e!=boss))e.rig.transform.position=city.Surface(e.p);
            if(page!=Page.Decision&&page!=Page.Pause&&page!=Page.Map&&page!=Page.Triage&&page!=Page.Draft&&page!=Page.Fork&&page!=Page.Evolve){
                // Pin the authored contact pose through hitstop without discarding
                // fractional swing time or closing the next input window.
                float poseSwing=pinAxes&&swing>=ContactPhase?ContactPhase:swing;
                knight.Pose(page==Page.Run?stride:0,charge>0?.18f:poseSwing,charge>0?2:move,dash*5,hurt*4,fallen,surge>0);
                PresentCleave();
                if(page==Page.Run)fx.Blades(knight.Tip,knight.LeftTip,Cleaving?-1:poseSwing,move,surge>0,dt);
            }
            PresentKnightActions();
            PresentFoes(page==Page.Run?dt:0);
            VitalSigns(dt);
            city.Animate(pos,clock,contraction,oxygen);
            float effectsDelta=page==Page.Arrival||page==Page.Decision||page==Page.Pause||page==Page.Map||page==Page.Triage||page==Page.Draft||page==Page.Fork||page==Page.Evolve?0:dt;
            if(page==Page.Run&&strideScene.Tick(pos,dt)&&!gateFired){
                gateFired=true;
                Kick(back,.105f,.26f,4,.68f);
                music.Cue("slam");Say("The horizon tilts. Veymar has taken a step.",4);
            }
            GardenLife(effectsDelta);
            Direct(raw);
            if(page==Page.Arrival)FrameEntry();
            TickMist(effectsDelta);
            DrawConduit(effectsDelta);
            chancel.Tick(city.Surface(pos),clock,contraction,oxygen);DrawPress();
            UpdateContacts();
            effects.Tick(effectsDelta);
            bool jaws=pressure>=.78f&&pressure<1.92f&&(pos-LungPress.Center).sqrMagnitude<36;
            bool duel=awakeBoss&&!ward&&arrival<=0&&boss.hp>0;
            Vector3 body=zero;
            bool screen=page==Page.Run&&!awakeBoss&&engaged&&OccludingEnemy(out body);
            effects.TrackKnight(page==Page.Run&&(jaws||duel||screen),jaws?LungPress.Center:screen?body:boss.p);
            fx.Render(effectsDelta,clock,pos);
            music.Mix(page==Page.Title?0:page==Page.End?5:awakeBoss?4:revealed?3:InGarden||pos.x< -15?2:1,engaged,hp/MaxHealth,
                volume*(page==Page.Pause?.5f:1),run?.corruption??0);
        }
        readonly Vector4[] contacts=new Vector4[12];
        static readonly int contactData=Shader.PropertyToID("_VeilContacts");
        static readonly int contactCount=Shader.PropertyToID("_VeilCount");
        void UpdateContacts(){
            int count=0;
            void Add(Vector3 center,float radius){
                if(count<contacts.Length)contacts[count++]=new Vector4(center.x,center.z,1/(radius*radius),0);
            }
            if(dash<=0)Add(pos,.79f);
            foreach(var e in foes)
                if(Available(e)&&(pos-e.p).sqrMagnitude<484)Add(e.p,e==boss?2.7f:e.kind==2?1.62f:.92f);
            if(InGarden){Add(sickbed,2);Add(mender.transform.position,.73f);}
            Shader.SetGlobalVectorArray(contactData,contacts);
            Shader.SetGlobalInteger(contactCount,count);
        }
        void Direct(float dt){
            var pivot=city.Surface(pos)+up*1.45f;
            float fov=56;
            if(page==Page.Title){
                TitleView(ref fov);
            }else if(page==Page.Triage){
                GardenView();fov=44;
            }else if(page==Page.Choice||page==Page.End){
                LastLight(ref fov);
            }else{
                bool vista=pos.z>54&&pos.z<87;
                if(locked!=null&&(!Available(locked)||Distance(pos,locked.p)>19))locked=null;
                if(locked!=null){
                    var d=locked.p-pos;
                    yaw=LerpAngle(yaw,Atan2(d.x,d.z)*Rad2Deg,1-Exp(-10*dt));
                    pitch=Lerp(pitch,locked.kind==3?13:20,dt*6);
                }
                float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(52,61,pos.z))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(80,92,pos.z)));
                // Look down over Vesper's mantle in melee. Preserve the player's
                // stored angles and let the existing camera spring ease the change.
                float melee=awakeBoss?Mathf.InverseLerp(9,2,Distance(pos,boss.p)):0;
                float floor=InWave?26:engaged&&guardianOwner!=null?26:engaged?21:waveLive?24:pitch;
                readPitch=Lerp(readPitch,Max(0,floor-pitch),1-Exp(-6*dt));
                var rot=Quaternion.Euler(Lerp(pitch+readPitch,Max(pitch,29),melee)-8*lift*(engaged||waveLive?0:1),yaw,0);
                float dist=awakeBoss?10.4f+melee*1.15f:InWave?10.65f:engaged?9.25f:7.85f;
                pan=Slerp(pan,rot*Vector3.back*dist,pan==zero?1:1-Exp(-25*dt));
                var offset=up*(awakeBoss?1.12f:engaged?.55f:.44f);
                var p=pivot+pan+offset;
                p.y=Max(city.Height(p.x,p.z)+.48f,p.y);
                shake=MoveTowards(shake,0,dt*.82f);
                var recoil=CameraRecoil(dt,ref fov);
                eye.transform.position=p+Random.insideUnitSphere*(shake*.52f*(GuildRun?impactScale:1))+recoil;
                if(arrival>0){
                    float cut=Clamp01(Min((1.62f-arrival)*3,arrival*2.5f));
                    var target=city.Surface(boss.p);
                    eye.transform.position=Lerp(eye.transform.position,target+new Vector3(-3.2f,3.25f,-12.95f),SmoothStep(0,1,cut));
                    pivot=Lerp(pivot,target+up*2.53f,SmoothStep(0,1,cut));
                    fov-=cut*10;
                }
                // Carry the strike through the aim as well as the lens. Otherwise
                // LookAt cancels most of the sideways movement near the target.
                eye.transform.LookAt(pivot+offset+up*lift*.72f+(arrival>0?zero:recoil));
                fov+=dash>0?10:surge>0?5:vista?7:0;
            }
            eye.fieldOfView=Lerp(eye.fieldOfView,fov,1-Exp(-11*dt));
            city.ClearView(pivot,eye.transform.position);
        }
        void Explore(Intent input,float dt){
            hint="";
            int region=OuterRegion;
            if(region==0)region=InGarden?6:pos.z>89?5:pos.z>52?4:pos.x< -18?2:pos.x>18?3:1;
            if(district!=region){
                district=region;
                if(visited.Add(region))areaTime=region==4?1.3f:3;
            }
            if(CampaignRun&&TryWingDetour(input))return;
            for(int j=0;j<5;j++){
                if(found[j])continue;
                if(GuildRun){
                    if(GuildZone==0){if(j!=4||InWave||engaged)continue;}
                    else if(GuildZone>2||j!=WingZone-1&&(!GuildLesson||j!=WingZone+1))continue;
                }
                var p=city.shrines[j].position;
                p.y=0;
                if(Distance(pos,p)>13)continue;
                var c=j==0?frost:amber;
                fx.Ring(p+up*.14f,1.6f+.12f*Sin(clock*3),.05f,c);
                if(Random.value<.46f)fx.Spray(p+up*1.45f,c,1,2);
                if(Distance(pos,p)>3.4f)continue;
                bool guard=j<2&&!GuildLesson&&!WaveWon(j+1);
                foreach(var e in foes)if(e.hp>0&&e.room==j+1&&j<2&&!GuildLesson)guard=true;
                hint=guard?"Defeat the keepers":Interact(CampaignRun&&j<2?"Activate shrine":j==0?"Take Phantom":j==1?"Take Gravity":"Recover a memory");
                if(!guard&&input.use){
                    found[j]=true;city.shrines[j].gameObject.SetActive(false);
                    music.Cue(j<2?"interact":"secret");fx.Wave(p+up*.15f,7,c);fx.Spray(p+up,c,85);
                    hp=Min(MaxHealth,hp+(j<2?8:15));
                    Say(CampaignRun&&j<2?"The seal can now be opened.":j switch{
                        0=>"Phantom   /   "+Key("Q","LB")+"   •   Cross a foe in a flash. Split the orchard seal.",
                        1=>"Gravity   /   "+Key("R","RB")+"   •   Drag enemies together. Shatter the amber seal.",
                        2=>"ROOTS   /   Someone grew a forest in his lungs so we could breathe.     +15 life",
                        3=>"IRON   /   A shield still patches a torn lung.     +15 life",
                        _=>"TOUCH   /   A child laid a hand on iron. It breathed.     +15 life"
                    },6);
                    TakeShrine(j);
                    return;
                }
            }
            for(int i=0;i<2;i++){
                if(!city.Closed(i)||Distance(pos,Cathedral.Seals[i])>6.8f)continue;
                if(CampaignRun){
                    hint=found[i]?Interact("Open seal"):"Activate the shrine first";
                    if(found[i]&&input.use){Unseal(i);return;}
                    continue;
                }
                hint=!found[i]?"Its power sleeps inside the chamber":i==0?Key("Q","LB")+"    Split the seal":Key("R","RB")+"    Break the seal";
            }
            if(GuildRun){
                if(CampaignCrossing&&WaveWon(3)&&!BonusFight){
                    if(TendGarden(input))return;
                    if(hint.Length==0)hint=InGarden?"Return east, then head north to shelter.":
                        run.garden!=0?"North to shelter.":
                        pos.z<35?"West to the mender. North to shelter.":
                        "North to shelter    /    Optional garden behind you";
                }
                if(CampaignSpine||CampaignHeart)ExploreSpine(input);
                return;
            }
            if(TickFork(dt))return;
            if(city.Closed(2)&&Distance(pos,Cathedral.Seals[2])<6)hint="Barred from the upper crossing";
            if(city.Closed(3)&&Distance(pos,Cathedral.Seals[3])<7){
                if(!found[0]||!found[1])hint="Both powers must answer";
                else if(city.Closed(2)||ForkCombat||!RoomCleared(3))hint="Secure the upper crossing";
                else{
                    Unseal(3);checkpointIndex=3;
                    Say("Two currents meet. The spine flexes beneath your feet.");
                    if(!run.finalDraft){run.finalDraft=true;OfferRelics();return;}
                    Camp(3);
                }
            }
            if(pressure>=0&&pressure<PressAt&&Distance(pos,LungPress.Center)<7.7f)
                hint=Key("Space    ·    Blink just before impact","A    ·    Blink just before impact");
            if(ReturnCurrent(input)||TendGarden(input))return;
            ExploreOutworks(input);
            ExploreSpine(input);
        }

        // Keep one copy of the authored reveal, threshold and altar triggers.
        void ExploreSpine(Intent input){
            if(!revealed&&pos.z>58){revealed=true;music.Cue("reveal");Say("His crown breaks the cloud line. The city is still asleep.",6);}
            if(SpineCleared&&!awakeBoss&&!finished&&pos.z>84&&checkpointIndex!=4){
                Camp(4);
                Say("Every light in the city draws from this wound.",5);
            }
            if(SpineCleared&&!awakeBoss&&!finished&&pos.z>92){
                awakeBoss=true;music.Cue("reveal");boss.cooldown=.86f;locked=boss;
                arrival=1.62f;
                Say("Vesper guards the last beat. Dodge as the red circles close.");
            }
            if(finished&&Distance(pos,At(0,120))<4.8f){
                hint=Interact("Touch the heart");
                if(input.use){SetPage(Page.Choice);music.Cue("interact");}
            }
        }
        void Unseal(int i){
            city.Open(i);music.Cue("slam");shake=.23f;
            var p=Cathedral.Seals[i];fx.Spray(p+up*3,i==0?frost:amber,120,13);
            if(i<2){
                bool wake=GuildLesson;
                Camp(checkpointIndex);
                if(wake){
                    StageEncounter(false);
                    // The seal faces away from the arena. Show the response before attacks begin.
                    yaw=180;pan=zero;
                    knight.transform.rotation=Quaternion.Euler(0,180,0);
                    Say(EliteHunt?"The Glass Crown answers. Blink through its charge.":
                        i==1?"Blink as the vent erupts to turn it against the pack.":
                        CampaignRun?"Watch the flanks. Blink through the leap.":"Watch the flanks. Blink through the charge.",4);
                }
                if(GuildRun)return;
                if(i==1)Say("The press is seizing. A perfect Blink can free it.",3.4f);
                else if(found[1])Say("Gravity fractures a target. Strike the violet mark with Phantom or a heavy.",6);
            }
        }
    }
}
