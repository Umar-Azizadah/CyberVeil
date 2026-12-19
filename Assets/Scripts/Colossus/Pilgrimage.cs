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
        enum Page { Title, Run, Pause, Map, Dead, Choice, End, Triage }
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
        float MaxHealth=>100+Names*15;
        bool HasSave=>padProbe!=null||!testing&&PlayerPrefs.HasKey(SaveKey+"checkpoint");
        static Vector3 At(float x,float z)=>new Vector3(x,0,z);
        static readonly Vector3[] camps={At(0,-18),At(-32,18),At(32,18),At(0,43),At(0,87),At(0,110)};
        static readonly string[] areas={"","The Hollow Nave","Orchard of Glass","The Red Lung","The Spinal Walk","Chamber of the Last Beat","The Forgotten Garden"};

        void Start(){
            testing=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvTest")>=0;
            #if UNITY_EDITOR
            testing=UnityEditor.SessionState.GetBool("CyberVeil.TestRoute",false);
            UnityEditor.SessionState.EraseBool("CyberVeil.TestRoute");
            #endif
            if(testing)Application.runInBackground=true;
            if(testing&&!Application.isEditor){QualitySettings.vSyncCount=0;Application.targetFrameRate=120;}
            volume=testing?.35f:PlayerPrefs.GetFloat(SaveKey+"volume",.74f);
            sensitivity=testing?2.2f:PlayerPrefs.GetFloat(SaveKey+"look",2.2f);
            eye=new GameObject("Pilgrim camera",typeof(AudioListener)).AddComponent<Camera>();
            eye.tag="MainCamera";eye.nearClipPlane=.08f;eye.farClipPlane=315;eye.allowHDR=true;
            archive=Archive.Load();
            city=new Cathedral(this,eye);
            fx=new PulseField(surface,eye,city);
            music=gameObject.AddComponent<VeilAudio>();music.Init();
            stop=HitstopManager.Instance?HitstopManager.Instance:new GameObject("Sword impact").AddComponent<HitstopManager>();
            knight=Actor(0,camps[0]);state=knight.gameObject.AddComponent<CharacterStateMachine>();
            checkpoint=camps[0];pos=At(1.85f,14.3f);knight.transform.rotation=Quaternion.Euler(0,206,0);
            knight.transform.position=city.Surface(pos);
            effects=gameObject.AddComponent<LegacyEffects>();effects.Init(unlit,knight.transform,eye);
            Populate();InitGarden();
            wayside=new Wayside(city,surface);chancel=new Chancel(lit,unlit);
            lung=new LungPress(city,surface);
            strideScene=new ColossusStep(lit,unlit);InitType();SetPage(Page.Title);
            if(testing)InitPilot();
        }
        BodyRig Actor(int kind,Vector3 where){
            var o=new GameObject(kind==0?"CyberKnight":kind==1?"Mushroom":kind==2?"Golem":"Vesper");
            o.transform.position=city.Surface(where);var rig=o.AddComponent<BodyRig>();rig.Init(kind,lit,unlit);return rig;
        }
        void SetPage(Page p){
            // A menu confirm and Blink share a button. Consume the whole transition frame.
            if(p==Page.Run&&page!=Page.Run)justAnswered=true;
            page=p;elapsed=0;
            if(testing)return;
            Cursor.lockState=p==Page.Run?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=p!=Page.Run;
        }
        void OnApplicationFocus(bool focus){
            if(!focus&&!testing&&page==Page.Run)SetPage(Page.Pause);
        }
        void OnDestroy(){
            if(curtain)Destroy(curtain);
            ReleasePad();
            DisposeCounter();lung?.Dispose();
            chancel?.Dispose();wayside?.Dispose();garden?.Dispose();strideScene?.Dispose();
            if(!testing){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
            Shader.SetGlobalInteger(contactCount,0);
            if(stop)stop.Release();
        }
        void Say(string s,float seconds=4){story=s;notice=seconds;}
        void Camp(int index){
            checkpointIndex=index;checkpoint=camps[index];
            if(testing)return;
            int f=0,k=0,g=0;
            for(int i=0;i<5;i++)if(found[i])f|=1<<i;
            for(int i=0;i<4;i++)if(!city.Closed(i))g|=1<<i;
            for(int i=0;i<foes.Count;i++)if(foes[i].hp<=0)k|=1<<i;
            PlayerPrefs.SetInt(SaveKey+"garden",gardenChoice);
            PlayerPrefs.SetInt(SaveKey+"lung",vented?1:0);
            PlayerPrefs.SetInt(SaveKey+"checkpoint",index);PlayerPrefs.SetInt(SaveKey+"relics",f);
            PlayerPrefs.SetInt(SaveKey+"seals",g);PlayerPrefs.SetInt(SaveKey+"fallen",k);
            PlayerPrefs.Save();
        }
        void Begin(bool resume){
            if(resume&&!testing){
                gardenChoice=Clamp(PlayerPrefs.GetInt(SaveKey+"garden",0),0,2);
                int flags=PlayerPrefs.GetInt(SaveKey+"relics"),g=PlayerPrefs.GetInt(SaveKey+"seals"),k=PlayerPrefs.GetInt(SaveKey+"fallen");
                checkpointIndex=Clamp(PlayerPrefs.GetInt(SaveKey+"checkpoint"),0,camps.Length-1);
                checkpoint=camps[checkpointIndex];
                for(int i=0;i<5;i++)if((flags&(1<<i))!=0){found[i]=true;city.shrines[i].gameObject.SetActive(false);}
                for(int i=0;i<4;i++)if((g&(1<<i))!=0)city.Open(i);
                for(int i=0;i<foes.Count;i++)if((k&(1<<i))!=0){foes[i].hp=0;foes[i].rig.gameObject.SetActive(false);}
                vented=PlayerPrefs.GetInt(SaveKey+"lung",0)!=0;
                revealed=gateFired=checkpointIndex>=4;finished=boss.hp<=0;
            }else Camp(0);
            Respawn();
            Say(resume?"Veymar remembers your footsteps.":"Veymar carried our city for a thousand years. Tonight, his heart is failing.",6);
        }
        void Respawn(){
            pos=checkpoint;pan=zero;fallen=0;hp=MaxHealth;invincible=1;gauge=0;
            dash=blinkCD=surge=charge=buffer=phantomCD=gravityCD=stun=hurt=chain=0;
            swing=-1;combo=0;awakeBoss=false;locked=null;focus=null;engaged=false;
            stop.Release();pinAxes=false;pendingWeight=0;
            ward=false;arrival=0;impulseAge=1;heavyBuffer=dodgeBuffer=0;
            ResetCounter();pressure=-1;music.StopPress();
            mercyReady=gardenChoice==1;
            foreach(var guard in choir){guard.hp=0;guard.rig.gameObject.SetActive(false);}
            yaw=0;pitch=14;knight.transform.rotation=Quaternion.identity;
            foreach(var e in foes)if(e.hp>0)e.Reset();
            SetPage(Page.Run);music.Cue("interact");
        }
        void Restart(){
            #if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            #else
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
            #endif
        }
        void End(bool saveGod){
            spare=saveGod;SetPage(Page.End);music.Cue("win");
            if(!testing){PlayerPrefs.DeleteKey(SaveKey+"checkpoint");PlayerPrefs.Save();}
        }
        void Update(){
            float raw=Min(Time.unscaledDeltaTime,.08f);
            float dt=Min(Time.deltaTime,.05f);
            elapsed+=raw;
            justAnswered=false;
            if(testing&&padProbe==null)Monitor(raw);
            else Menus();
            fx.Clear();
            if(page==Page.Run&&!justAnswered){
                clock+=dt;notice-=dt;areaTime-=dt;
                var input=testing&&padProbe==null?Pilot(dt):arrival>0?default:ReadInput(dt);
                if(!stop.Holding)pinAxes=false;
                if(arrival<=0){
                    PlayerStep(input,dt);
                    ResolveImpact();
                }
                else{invincible=.4f;stride=0;swing=-1;charge=0;}
                // Includes dash and hit reactions, which return early from PlayerStep.
                if(awakeBoss&&pos.z<91)pos.z=91;
                if(page==Page.Run)TickPress(dt);
                if(page==Page.Run)EnemyStep(dt);
                if(testing)CheckDamageSkins();
                if(page==Page.Run)Explore(input);
            }else if(page==Page.Dead)fallen=Min(1,fallen+dt);
            else if(page==Page.Title||page==Page.End||page==Page.Choice)clock+=dt;
            if(padProbe!=null)CheckPad(raw);
            knight.transform.position=city.Surface(pos);
            effects.Surge(surge>0&&hp>0);
            music.SetSurge(surge>0&&hp>0);
            foreach(var e in foes)if(e.hp>0&&(!ward||e!=boss))e.rig.transform.position=city.Surface(e.p);
            if(page!=Page.Pause&&page!=Page.Map&&page!=Page.Triage){
                // Pin the authored contact pose through hitstop without discarding
                // fractional swing time or closing the next input window.
                float poseSwing=pinAxes&&swing>=ContactPhase?ContactPhase:swing;
                knight.Pose(page==Page.Run?stride:0,charge>0?.18f:poseSwing,charge>0?2:move,dash*5,hurt*4,fallen,surge>0);
                if(page==Page.Run)fx.Blades(knight.Tip,knight.LeftTip,poseSwing,move,surge>0,dt);
            }
            VitalSigns(dt);
            city.Animate(pos,clock,contraction,oxygen);
            float effectsDelta=page==Page.Pause||page==Page.Map||page==Page.Triage?0:dt;
            if(page==Page.Run&&strideScene.Tick(pos,dt)&&!gateFired){
                gateFired=true;
                Kick(back,.105f,.26f,4,.68f);
                music.Cue("slam");Say("The horizon tilts. Veymar has taken a step.",4);
            }
            GardenLife(effectsDelta);
            Direct(raw);
            chancel.Tick(pos,clock,contraction,oxygen);DrawPress();
            UpdateContacts();
            effects.Tick(effectsDelta);
            bool jaws=pressure>=.78f&&pressure<1.92f&&(pos-LungPress.Center).sqrMagnitude<36;
            bool duel=awakeBoss&&!ward&&arrival<=0&&boss.hp>0;
            effects.TrackKnight(page==Page.Run&&(jaws||duel),jaws?LungPress.Center:boss.p);
            fx.Render(effectsDelta,clock,pos);
            music.Mix(page==Page.Title?0:page==Page.End?5:awakeBoss?4:revealed?3:InGarden||pos.x< -15?2:1,engaged,hp/MaxHealth,
                volume*(page==Page.Pause?.5f:1));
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
                if(e.hp>0&&!(ward&&e==boss)&&(pos-e.p).sqrMagnitude<484)Add(e.p,e==boss?2.7f:e.kind==2?1.62f:.92f);
            if(InGarden){Add(sickbed,2);Add(mender.transform.position,.73f);}
            Shader.SetGlobalVectorArray(contactData,contacts);
            Shader.SetGlobalInteger(contactCount,count);
        }
        void Direct(float dt){
            var pivot=city.Surface(pos)+up*1.45f;
            float fov=56;
            if(page==Page.Title){
                eye.transform.position=city.Surface(pos)+At(-.72f,-3.71f)+up*1.01f;
                eye.transform.rotation=Quaternion.Euler(-1,-9+Sin(clock*.23f)*1.25f,0);
                fov=43;
            }else if(page==Page.Triage){
                GardenView();fov=44;
            }else if(page==Page.Choice||page==Page.End){
                eye.transform.position=At(-3,104)+up*(2.6f+.32f*Sin(clock));
                eye.transform.LookAt(At(-5,122)+up*5.8f);fov=48;
            }else{
                bool vista=pos.z>54&&pos.z<87;
                if(locked!=null&&(locked.hp<=0||Distance(pos,locked.p)>19))locked=null;
                if(locked!=null){
                    var d=locked.p-pos;
                    yaw=LerpAngle(yaw,Atan2(d.x,d.z)*Rad2Deg,1-Exp(-10*dt));
                    pitch=Lerp(pitch,locked.kind==3?13:20,dt*6);
                }
                float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(52,61,pos.z))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(80,92,pos.z)));
                // Look down over Vesper's mantle in melee. Preserve the player's
                // stored angles and let the existing camera spring ease the change.
                float melee=awakeBoss?Mathf.InverseLerp(9,2,Distance(pos,boss.p)):0;
                var rot=Quaternion.Euler(Lerp(pitch,Max(pitch,29),melee)-8*lift,yaw,0);
                float dist=awakeBoss?10.4f+melee*1.15f:engaged?9.1f:8.35f;
                pan=Slerp(pan,rot*Vector3.back*dist,pan==zero?1:1-Exp(-25*dt));
                var offset=up*(awakeBoss?1.12f:engaged?.55f:.44f);
                var p=pivot+pan+offset;
                p.y=Max(city.Height(p.x,p.z)+.48f,p.y);
                shake=MoveTowards(shake,0,dt*.82f);
                var recoil=CameraRecoil(dt,ref fov);
                eye.transform.position=p+Random.insideUnitSphere*(shake*.52f)+recoil;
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
        void Explore(Intent input){
            hint="";
            int region=InGarden?6:pos.z>89?5:pos.z>52?4:pos.x< -18?2:pos.x>18?3:1;
            if(district!=region){
                district=region;
                if(visited.Add(region))areaTime=region==4?1.3f:3;
            }
            for(int j=0;j<5;j++){
                if(found[j])continue;
                var p=city.shrines[j].position;
                p.y=0;
                if(Distance(pos,p)>13)continue;
                var c=j==0?frost:amber;
                fx.Ring(p+up*.14f,1.6f+.12f*Sin(clock*3),.05f,c);
                if(Random.value<.46f)fx.Spray(p+up*1.45f,c,1,2);
                if(Distance(pos,p)>3.4f)continue;
                bool guard=false;
                foreach(var e in foes)if(e.hp>0&&e.room==j+1&&j<2)guard=true;
                hint=guard?"Defeat the keepers":Interact(j==0?"Take Phantom":j==1?"Take Gravity":"Recover a memory");
                if(!guard&&input.use){
                    found[j]=true;city.shrines[j].gameObject.SetActive(false);
                    music.Cue(j<2?"interact":"secret");fx.Wave(p+up*.15f,7,c);fx.Spray(p+up,c,85);
                    hp=MaxHealth;
                    Say(j switch{
                        0=>"Phantom   /   "+Key("Q","LB")+"   •   Cross a foe in a flash. Split the orchard seal.",
                        1=>"Gravity   /   "+Key("R","RB")+"   •   Drag enemies together. Shatter the amber seal.",
                        2=>"ROOTS   /   Someone grew a forest in his lungs so we could breathe.     +15 life",
                        3=>"IRON   /   A shield still patches a torn lung.     +15 life",
                        _=>"TOUCH   /   A child laid a hand on iron. It breathed.     +15 life"
                    },6);
                    Camp(j<2?j+1:checkpointIndex);
                }
            }
            for(int i=0;i<2;i++){
                if(!city.Closed(i)||Distance(pos,Cathedral.Seals[i])>6.8f)continue;
                hint=!found[i]?"Its power sleeps inside the chamber":i==0?Key("Q","LB")+"    Split the seal":Key("R","RB")+"    Break the seal";
            }
            if(city.Closed(2)&&pos.z>35&&Abs(pos.x)<6){
                Unseal(2);Camp(3);Say("The nave opens below. A red creature slips into a crack in the west wall.");
            }
            if(city.Closed(2)&&Distance(pos,Cathedral.Seals[2])<6)hint="Barred from the upper crossing";
            if(city.Closed(3)&&Distance(pos,Cathedral.Seals[3])<7){
                if(found[0]&&found[1]){
                    Unseal(3);Camp(3);Say("Two currents meet. The spine flexes beneath your feet.");
                }else hint="Both powers must answer";
            }
            if(pressure>=0&&pressure<PressAt&&Distance(pos,LungPress.Center)<7.7f)
                hint=Key("Space    ·    Blink as the rings meet","A    ·    Blink as the rings meet");
            if(TendGarden(input))return;
            if(!revealed&&pos.z>58){revealed=true;music.Cue("reveal");Say("His crown breaks the cloud line. The city is still asleep.",6);}
            if(!finished&&pos.z>84&&checkpointIndex!=4){hp=MaxHealth;Camp(4);Say("Last refuge   /   Life restored");}
            if(!awakeBoss&&!finished&&pos.z>92){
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
                Camp(checkpointIndex);
                if(i==1)Say("The press is seizing. A perfect Blink can free it.",3.4f);
                else if(found[1])Say("Gravity fractures a target. Strike the violet mark with Phantom or a heavy.",6);
            }
        }
    }
}
