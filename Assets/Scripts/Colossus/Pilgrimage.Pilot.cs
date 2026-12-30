using UnityEngine;
using System.IO;
using System.Collections.Generic;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Opt-in integration run. No warp, invulnerability, direct damage or save writes.
        bool brawl;
        bool testing,east,clean,vowTest,trial,charged,chargedHit,pressHit,pulseTurned;
        readonly HashSet<string> shots=new();
        string capturePath,frame;
        float runtime,progressTime,reportTime;
        float blinkTest=-1;
        int step,retries,gardenStep;
        int Treatment=>trial?0:east?2:1;
        static readonly Vector3[] detour={At(0,32),At(-10.5f,32),At(-12.35f,32),At(0,32)};
        readonly List<float> frameTimes=new();
        float[] soundSamples;
        float peak;
        void Measure(){
            if(page!=Page.Run)return;
            frameTimes.Add(Time.unscaledDeltaTime*1000);
            if(Time.frameCount%8!=0)return;
            soundSamples??=new float[512];
            AudioListener.GetOutputData(soundSamples,0);
            foreach(var sample in soundSamples)peak=Mathf.Max(peak,Mathf.Abs(sample));
        }
        void Profile(){
            Debug.Log($"QA perfect blinks {perfectBlinks}, ripostes {counterHits}, press restored {vented}, press damage {pressHit}, pulse returned {pulseTurned}");
            frameTimes.Sort();
            int n=frameTimes.Count;
            if(n==0)return;
            Debug.Log($"QA profile {n} gameplay frames including captures, p50 {frameTimes[n/2]:F2} ms, p95 {frameTimes[(int)(n*.95f)]:F2} ms, audio peak {peak:F4}, hits {hitCount}, fractures {resoundingHits}, treatment {gardenChoice}, shield spent {gardenChoice==1&&!mercyReady}");
        }
        static readonly Vector3[] route={
            At(0,-29),At(0,0),At(-32,0),At(-32,12),At(-53,12),At(-32,12),At(-32,18),
            At(-32,25),At(-32,42),At(0,42),At(0,0),At(32,0),At(32,12),At(53,12),
            At(32,12),At(32,18),At(32,25),At(32,42),At(0,42),At(0,72),At(0,98),At(0,119)
        };
        TrialMix trialMix;
        // Short, repeatable opening exchange using the same movement and damage tests as play.
        bool impactReview,recordStrikes;
        int lastFrameMs;
        readonly List<(string shot,Texture2D texture)> stills=new();
        float impactTime;
        bool impactPending;
        readonly HashSet<Foe> marked=new();
        void CheckDamageSkins(){
            foreach(var e in foes){
                if(e.kind==4||e.kind==5)continue;
                bool red=e.hit>.46f;
                if(red==marked.Contains(e)||!e.rig.gameObject.activeSelf)continue;
                int count=0;
                foreach(var skin in e.rig.GetComponentsInChildren<SkinnedMeshRenderer>())
                    if(skin.sharedMaterial==archive.damage)count++;
                if((count>0)!=red)
                    throw new System.InvalidOperationException("Damage material mismatch on "+e.rig.name);
                if(red)marked.Add(e);else marked.Remove(e);
            }
        }
        void CheckImpact(Strike strike,float hold,float weight){
            if(!archive.damage||!archive.damage.shader.isSupported||Time.timeScale>.13f||
               impulse.sqrMagnitude<.001f||hold<.018f||hold>.095f)
                throw new System.InvalidOperationException("Invalid impact feedback on "+strike);
            if(!impactReview){
                if(strike==Strike.Gravity)Snap("43_GravityHit");
                if(strike==Strike.Phantom)Snap("44_PhantomHit");
                if(awakeBoss&&!ward)Snap("45_VesperHit");
            }
            if(!impactPending){
                impactTime=Time.unscaledTime;
                impactPending=true;
            }
            Debug.Log($"QA impact {strike} weight {weight:F2}, target {hold*1000:F1} ms, kick {impulse.magnitude:F3} m, timing {swing:F3}, surge {surge>0}");
        }
        float reviewStart;
        string reviewCut;
        void ReviewStrike(){
            reviewCut=chargedHit?"Charge":move==2?"Finish":move==1?"Return":"Light";
            reviewStart=Time.unscaledTime;
            Snap("40_"+reviewCut);
        }
        void ReviewRecovery(){
            float age=Time.unscaledTime-reviewStart;
            if(age>.095f)Snap("41_"+reviewCut);
            if(age>.245f)Snap("42_"+reviewCut);
            if(age<.32f||reviewCut!=(trial?"Charge":"Finish"))return;
            bool pass=shots.Contains("42_"+reviewCut)&&(trial?chargedHit:shots.Contains("40_Light")&&shots.Contains("40_Return"));
            pass&=marked.Count==0&&!impactPending&&Time.timeScale==1&&impulseAge>=impulseLength;
            Debug.Log($"QA impact {(pass?"PASS":"FAIL")} opening {reviewCut}");
            FinishTest(pass?0:5);
        }
        void InitPilot(){
            InitExpeditionProbe();
            brawl=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvBrawl")>=0;
            impactReview=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvImpact")>=0;
            recordStrikes=impactReview&&!Application.isEditor&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvReel")>=0;
            if(impactReview&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvThirty")>=0)
                Application.targetFrameRate=30;
            if(!IsPerfectBlink(.16f,0,3.99f,2)||IsPerfectBlink(.1f,.07f,1,2)||
                IsPerfectBlink(.1f,0,4,2)||IsPerfectBlink(0,0,0,2))
                throw new System.InvalidOperationException("Perfect Blink boundary check failed");
            if(recordStrikes||System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvMix")>=0)
                trialMix=eye.gameObject.AddComponent<TrialMix>();
            east=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvEast")>=0;
            vowTest=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvVow")>=0;
            clean=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvClean")>=0;
            trial=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvTrial")>=0;
            capturePath=Path.GetFullPath(Path.Combine(Application.dataPath,"..",Application.isEditor?"Build":"..","CampaignQA",System.DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")));
            Directory.CreateDirectory(capturePath);Debug.Log("QA   "+capturePath);
            if(!Application.isEditor&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvPad")>=0)
                padProbe=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
            #if UNITY_EDITOR
            if(UnityEditor.SessionState.GetBool("CyberVeil.Film",false)){
                UnityEditor.SessionState.EraseBool("CyberVeil.Film");
                StartCoroutine(RecordHighlights());
            }
            #endif
        }
        void Snap(string name){
            if(frame!=null||!shots.Add(name))return;
            if(Application.isEditor)ScreenCapture.CaptureScreenshot(Path.Combine(capturePath,name+".png"));
            else frame=name;
            Debug.Log("QA image "+name+"  "+pos+"  "+runtime);
        }
        // Hidden windows can have an empty presentation buffer. Ask the gameplay
        // camera for a separate frame at the end of the requested simulation tick.
        void LateUpdate(){
            // Optional short footage on the listener clock. Keep the extra camera
            // render and encoding out of the performance and progression routes.
            int ms=recordStrikes?trialMix.Milliseconds:0;
            bool capture=recordStrikes&&page==Page.Run&&runtime>3.45f&&ms-lastFrameMs>=15;
            if(frame==null&&!capture)return;
            var shot=frame;frame=null;
            var before=RenderTexture.active;
            var prior=eye.targetTexture;
            var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
            var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try{
                eye.targetTexture=rt;
                eye.Render();
                RenderTexture.active=rt;
                texture.ReadPixels(new Rect(0,0,1280,720),0,0);
                texture.Apply();
                if(capture){
                    lastFrameMs=ms;
                    File.WriteAllBytes(Path.Combine(capturePath,$"Strike-{ms:D6}.jpg"),texture.EncodeToJPG(93));
                }
                if(shot!=null){
                    // PNG encoding can take longer than the entire light hitstop.
                    // Hold the nine opening stills until the timing checks finish.
                    if(impactReview&&shot.StartsWith("4")){
                        stills.Add((shot,texture));
                        texture=null;
                    }else File.WriteAllBytes(Path.Combine(capturePath,shot+".png"),texture.EncodeToPNG());
                }
            }finally{
                eye.targetTexture=prior;RenderTexture.active=before;
                RenderTexture.ReleaseTemporary(rt);Destroy(texture);
            }
        }
        void FinishTest(int code){
            if(trialMix)trialMix.Save(capturePath);
            foreach(var item in stills){
                File.WriteAllBytes(Path.Combine(capturePath,item.shot+".png"),item.texture.EncodeToPNG());
                Destroy(item.texture);
            }
            stills.Clear();
            testing=false;
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
            #else
            Application.Quit(code);
            #endif
        }
        void Monitor(float raw){
            runtime+=raw;Measure();
            if(impactPending&&Time.timeScale==1){
                Debug.Log($"QA restored {(Time.unscaledTime-impactTime)*1000:F1} ms");
                impactPending=false;
            }
            if(impactReview&&reviewCut!=null)ReviewRecovery();
            CaptureHud();
            if(awakeBoss&&pos.z<90.99f){
                Debug.LogError("QA escaped Vesper's arena");FinishTest(4);return;
            }
            if(runtime>reportTime){
                Debug.Log($"QA {runtime:F1}s  {page}  waypoint {step}  {pos}  health {hp}  names {Names}  boss {boss.hp}  fps {Time.frameCount/Time.realtimeSinceStartup:F1}");
                reportTime=runtime+4;
            }
            if(runtime>390||retries>2||runtime-progressTime>65||page==Page.Triage&&elapsed>4){Debug.LogError("QA failed to progress");Snap("Stuck");FinishTest(2);return;}
            switch(page){
                case Page.Title:
                    if(elapsed>.65f)Snap("01_Title");
                    if(elapsed>1.35f){
                        if(soakProbe){ProbeReset();return;}
                        if(vowTest){
                            profile.endings=profile.learned=3;profile.vowsWon=1;
                            profile.memories=7;profile.remembrances=3;
                            CycleVow();CycleVow();CycleVow();
                        }
                        if(impactReview||outerProbe)profile.inducted=true;
                        Begin(resumeProbe);
                        if(resumeProbe)CheckResume();
                    }
                    break;
                case Page.Evolve:
                    if(elapsed>.37f)Snap("Evolution"+GrowthLevel);
                    if(elapsed>.67f){
                        progressTime=runtime;
                        TakeEvolution((GrowthLevel+Treatment)%growthCount);
                    }
                    break;
                case Page.Fork:
                    if(elapsed>.74f)ChooseFork(east?2:1);
                    break;
                case Page.Draft:
                    if(elapsed>.36f)Snap("Draft"+run.drafts);
                    if(elapsed>.74f){
                        if(east&&CanReroll)Reroll();
                        int id=run.drafts switch{
                            0=>trial?4:east?1:2,
                            1=>trial?2:east?4:1,
                            _=>run.offers[0]
                        };
                        if(vowTest)foreach(int slot in run.offers)if(slot>=32)id=slot;
                        if(System.Array.IndexOf(run.offers,id)<0)id=run.offers[0];
                        SelectRelic(id,!trial&&!clean&&!impactReview&&run.corruption<4);
                    }
                    break;
                case Page.Dead:
                    Snap("15_Fallen");
                    if(elapsed>1.5f){
                        retries++;
                        step=gardenStep=0;
                        progressTime=runtime;
                        Reconstruct();
                        AssertRebuilt();
                    }
                    break;
                case Page.Triage:
                    if(elapsed>.58f)Snap("27_Choice");
                    if(elapsed>1.35f){
                        Decide(Treatment);
                        Expect(page==Page.Run,"Garden choice blocked");
                        gardenStep=3;progressTime=runtime;
                        Debug.Log($"QA garden {gardenChoice} hp {hp} veil {gauge}");
                    }
                    break;
                case Page.Choice:
                    if(elapsed>.5f)Snap("12_Choice");
                    if(elapsed>1.25f)End(!east);
                    break;
                case Page.End:
                    if(elapsed>.45f)Snap("13_End");
                    if(elapsed>2.8f)Snap("66_Dawn");
                    if(elapsed>3.15f){
                        Profile();
                        bool pass=(run.waves&23)==23&&(!east||WaveWon(3))&&run.hiveKills>0&&GrowthLevel>0&&profile.run==null&&(profile.endings&(east?2:1))!=0&&
                            (!vowTest||run.vow==3&&(profile.vowsWon&4)!=0)&&run.drafts==4&&run.finalDraft&&SpineCleared&&run.fork==(east?2:1)&&
                            (!east||run.returned&&run.conduitWon&&run.rerolls==0)&&
                            run.corruption==(trial||clean?0:4)&&
                            (trial?pressHit&&!vented:vented&&!pressHit&&counterHits>0)&&(!east||pulseTurned)&&
                            gardenStep==4&&gardenChoice==Treatment&&gateFired&&hitCount>0&&
                            (gardenChoice!=1||!mercyReady)&&resoundingHits>0&&shots.Contains("27_Choice")&&shots.Contains("29_VesperArrival")&&Names==3&&finished&&found[0]&&found[1]&&!city.Closed(3)&&spare!=east&&
                            !city.Closed(0)&&!city.Closed(1)&&!city.Closed(2)&&shots.Contains("14_Bond")&&
                            (!trial||chargedHit&&retries==1&&shots.Contains("15_Fallen")&&shots.Contains("23_Crush"));
                        Debug.Log($"QA {(pass?"PASS":"FAIL")} after {runtime:F1}s with {retries} retries, average {Time.frameCount/Time.realtimeSinceStartup:F1} fps");
                        FinishTest(pass?0:3);
                    }
                    break;
            }
        }
        Intent Pilot(float dt){
            if(arrival>0){
                if(arrival<1.02f)Snap("29_VesperArrival");
                return default;
            }
            if(Initiation&&step==0&&elapsed<2.25f){if(elapsed>.9f)Snap("Awakening");return default;}
            if(step==1&&found[4]&&PilotOutworks(dt,out var outerInput))return outerInput;
            if(trial&&run.drafts==2&&retries==0&&engaged&&pos.z>34){
                // Remain in danger to verify a lethal hit after earning the first current without editing HP.
                return default;
            }
            if(pressure>.32f&&pressure<.67f)Snap("33_Press");
            if(pressure>=PressAt&&pressure<1.1f)Snap("34_Impact");
            if(pressure>1.47f&&pressure<2.8f)Snap("35_Breath");
            if(counterFlash>0&&counterFlash<.19f)Snap("32_Riposte");
            else if(counterTime>0&&dash<.13f)Snap("31_Perfect");
            if(pos.z> -16&&step==1)Snap("02_Nave");
            if(!impactReview&&step==1&&swing>.46f)Snap("03_Slash");
            if(pos.z>6&&step==(east?12:3))Snap("04_Orchard");
            if(step==7&&pos.z>20)Snap("05_Seal");
            if(step==(east?3:12)&&pos.z>6)Snap("06_Lung");
            if(step==19&&pos.z>63)Snap("07_Reveal");
            if(step==20&&pos.z>82)Snap("08_Heart");
            if(awakeBoss&&boss.wind>.25f)Snap("09_Vesper");
            if(awakeBoss&&shots.Contains("09_Vesper")&&boss.wind>.03f&&boss.wind<.2f)Snap("30_Tell");
            if(awakeBoss&&boss.angry&&boss.wind>.12f)Snap("10_Second");
            if(finished&&pos.z>113)Snap("11_Altar");
            if(ward&&pulse<1.31f)Snap("14_Bond");
            var input=new Intent{run=true,use=true,power=gauge>=100};
            if(run.drafts==2&&suspendProbe&&CanSuspend){
                SetPage(Page.Pause);
                SuspendRun();
                CheckSuspended();
                return default;
            }
            if(Vector3.Distance(pos,returnPoint)<4.5f)input.use=false;
            if(step==1&&pos.z> -20&&blinkTest<0&&!Initiation&&run.drafts>0&&!run.initiation){input.dodge=true;blinkTest=clock;}
            if(blinkTest>0){
                if(clock-blinkTest>.10f)Snap("16_Blink");
                if(clock-blinkTest>.26f)Snap("17_Vanish");
                if(clock-blinkTest>.43f)Snap("18_Return");
            }
            if(surge>0&&swing>.33f)Snap("19_Surge");
            if(step==1&&pos.z> -11)Snap("20_Threshold");
            if(step==1&&pos.z> -6)Snap("21_Valley");
            if(trial&&charge>.8f)Snap("22_Charge");
            if(!impactReview&&trial&&swing>.52f&&force>100)Snap("23_Crush");
            if(phantomCD>3.12f&&phantomCD<3.25f)Snap("24_Phantom");
            if(gravityCD>4.65f&&gravityCD<4.8f)Snap("25_Gravity");
            var target=route[Mathf.Min(step,route.Length-1)];
            if(east)target.x=-target.x;
            int first=east?1:0,second=1-first;
            var d=target-pos;
            if(d.magnitude<1.2f&&step<route.Length-1){
                bool ready=step switch{
                    0=>found[4],4=>found[first+2],6=>found[first],7=>!city.Closed(first),13=>found[second+2],15=>found[second],16=>!city.Closed(second),_=>true
                };
                if(ready){step++;progressTime=runtime;}
            }
            if(step==(east?16:7)&&pos.z>22&&city.Closed(0))input.phantom=true;
            if(step==(east?7:16)&&pos.z>22&&city.Closed(1))input.gravity=true;
            if(pressure>0&&pressure<PressAt&&step==(east?8:17)){
                yaw=Mathf.LerpAngle(yaw,0,dt*9);
                return new Intent{walk=Vector3.forward,run=true,dodge=!trial&&PressThreat(0)&&pressure>PressAt-.12f};
            }
            if(east&&ward&&!pulseTurned){
                if(pulse<.12f&&pulse>0)return new Intent{walk=Vector3.right,dodge=true};
                return default;
            }
            if(pulseTurned&&counterTime>0)Snap("36_Reversal");
            var foe=InWave?NearestDefender():Closest(awakeBoss?30:spineActive?24:pos.z>35&&pos.z<50?19:10.5f);
            if(PilotGuardianDodge()||PilotSpineDodge()||!brawl&&(FaunaThreat(.03f)||VentThreat(.03f))){
                var facing=foe==null?Vector3.forward:(foe.p-pos).normalized;
                return new Intent{walk=facing,dodge=true};
            }
            if((InWave||step==10&&ForkCombat)&&foe==null)return default;
            if(step==10&&gardenStep<4&&foe==null&&!city.Closed(2)){
                if(east&&CanReturn){
                    var approach=returnPoint-pos;
                    return approach.magnitude<2.3f?new Intent{use=true}:new Intent{walk=approach.normalized,run=true};
                }
                if(gardenStep==3&&runtime-progressTime<1.23f){
                    if(runtime-progressTime>.85f)Snap("28_Oath");
                    return default;
                }
                d=detour[gardenStep]-pos;
                float aim=gardenStep==0?180:gardenStep==3?90:-90;
                yaw=Mathf.LerpAngle(yaw,aim,dt*9);
                pitch=Mathf.Lerp(pitch,12,dt*6);
                if(d.magnitude<.52f){
                    if(gardenStep==1)Snap("26_Garden");
                    if(gardenStep==2)return new Intent{use=true};
                    gardenStep++;progressTime=runtime;
                    return default;
                }
                return new Intent{walk=d.normalized,run=gardenStep!=2};
            }
            if(foe!=null){
                d=foe.p-pos;input.light=d.magnitude<3.65f;
                // Start winding up while approaching. At melee range the pilot
                // otherwise cancels the strike by dodging the first headbutt.
                if(trial&&!charged&&d.magnitude<8.4f){
                    input.light=false;input.heavy=charge<.96f;
                    if(!input.heavy){charged=true;Debug.Log("QA release charged attack");}
                }
                if(d.magnitude<6){
                    input.gravity=Learned(1)&&(InWave||step>(east?7:16));
                    input.phantom=Learned(0)&&(InWave||step>(east?16:7))&&(!input.gravity||gravityCD>0);
                }
                // Let the first attack land on a real Blink, then answer with the axes.
                if(!brawl&&!impactReview&&!trial&&step==1&&perfectBlinks==0&&runtime<13){
                    input.light=false;
                    foreach(var e in foes)if(e.hp>0&&e.wind>0&&e.wind<=.12f&&Vector3.Distance(pos,e.center)<e.radius){
                        input.dodge=true;break;
                    }
                    input.walk=d.magnitude>1.3f||input.dodge?d.normalized:Vector3.zero;
                    return input;
                }
                foreach(var e in foes)if((!brawl||!InWave)&&counterTime<=0&&e.hp>0&&e.wind>0&&e.wind<.12f&&Vector3.Distance(pos,e.center)<e.radius+.45f){
                    input.dodge=true;d=Vector3.Cross(Vector3.up,d.normalized)*4;break;
                }
            }
            if(d.magnitude>(foe==null?.58f:2.45f))input.walk=d.normalized;
            if(locked==null&&d.sqrMagnitude>.2f)yaw=Mathf.LerpAngle(yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,dt*9);
            return input;
        }
    }
}
