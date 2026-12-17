using UnityEngine;
using System.IO;
using System.Collections.Generic;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Opt-in integration run. No warp, invulnerability, direct damage or save writes.
        bool testing,east,trial,charged,chargedHit;
        readonly HashSet<string> shots=new();
        string capturePath,frame;
        float runtime,progressTime,reportTime;
        float blinkTest=-1;
        int step,retries;
        static readonly Vector3[] route={
            At(0,-29),At(0,0),At(-32,0),At(-32,12),At(-53,12),At(-32,12),At(-32,18),
            At(-32,25),At(-32,42),At(0,42),At(0,0),At(32,0),At(32,12),At(53,12),
            At(32,12),At(32,18),At(32,25),At(32,42),At(0,42),At(0,72),At(0,98),At(0,119)
        };
        void InitPilot(){
            east=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvEast")>=0;
            trial=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvTrial")>=0;
            capturePath=Path.GetFullPath(Path.Combine(Application.dataPath,"..",Application.isEditor?"Build":"..","CampaignQA",System.DateTime.Now.ToString("yyyyMMdd-HHmmss")));
            Directory.CreateDirectory(capturePath);Debug.Log("QA   "+capturePath);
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
            if(frame==null)return;
            var path=Path.Combine(capturePath,frame+".png");frame=null;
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
                File.WriteAllBytes(path,texture.EncodeToPNG());
            }finally{
                eye.targetTexture=prior;RenderTexture.active=before;
                RenderTexture.ReleaseTemporary(rt);Destroy(texture);
            }
        }
        void FinishTest(int code){
            testing=false;
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
            #else
            Application.Quit(code);
            #endif
        }
        void Monitor(float raw){
            runtime+=raw;
            if(runtime>reportTime){
                Debug.Log($"QA {runtime:F1}s  {page}  waypoint {step}  {pos}  health {hp}  names {Names}  boss {boss.hp}  fps {Time.frameCount/Time.realtimeSinceStartup:F1}");
                reportTime=runtime+4;
            }
            if(runtime>190||retries>2||runtime-progressTime>45){Debug.LogError("QA failed to progress");Snap("Stuck");FinishTest(2);return;}
            switch(page){
                case Page.Title:
                    if(elapsed>.65f)Snap("01_Title");
                    if(elapsed>1.35f)Begin(false);
                    break;
                case Page.Dead:
                    Snap("15_Fallen");
                    if(elapsed>1.5f){
                        retries++;step=checkpointIndex switch{1=>east?16:7,2=>east?7:16,3=>found[1]&&found[0]?19:10,4=>20,_=>1};Respawn();
                    }
                    break;
                case Page.Choice:
                    if(elapsed>.5f)Snap("12_Choice");
                    if(elapsed>1.25f)End(!east);
                    break;
                case Page.End:
                    if(elapsed>.45f)Snap("13_End");
                    if(elapsed>1.45f){
                        bool pass=Names==3&&finished&&found[0]&&found[1]&&!city.Closed(3)&&spare!=east&&
                            !city.Closed(0)&&!city.Closed(1)&&!city.Closed(2)&&shots.Contains("14_Bond")&&
                            (!trial||chargedHit&&retries==1&&shots.Contains("15_Fallen")&&shots.Contains("23_Crush"));
                        Debug.Log($"QA {(pass?"PASS":"FAIL")} after {runtime:F1}s with {retries} retries, average {Time.frameCount/Time.realtimeSinceStartup:F1} fps");
                        FinishTest(pass?0:3);
                    }
                    break;
            }
        }
        Intent Pilot(float dt){
            if(trial&&awakeBoss&&retries==0){
                // Remain in danger to verify player death and the last refuge without editing HP.
                return default;
            }
            if(pos.z> -16&&step==1)Snap("02_Nave");
            if(step==1&&swing>.46f)Snap("03_Slash");
            if(pos.z>6&&step==(east?12:3))Snap("04_Orchard");
            if(step==7&&pos.z>20)Snap("05_Seal");
            if(step==(east?3:12)&&pos.z>6)Snap("06_Lung");
            if(step==19&&pos.z>63)Snap("07_Reveal");
            if(step==20&&pos.z>82)Snap("08_Heart");
            if(awakeBoss&&boss.wind>.25f)Snap("09_Vesper");
            if(awakeBoss&&boss.angry&&boss.wind>.12f)Snap("10_Second");
            if(finished&&pos.z>113)Snap("11_Altar");
            if(ward&&pulse<1.31f)Snap("14_Bond");
            var input=new Intent{run=true,use=true,power=gauge>=100};
            if(step==1&&pos.z> -20&&blinkTest<0){input.dodge=true;blinkTest=clock;}
            if(blinkTest>0){
                if(clock-blinkTest>.10f)Snap("16_Blink");
                if(clock-blinkTest>.26f)Snap("17_Vanish");
                if(clock-blinkTest>.43f)Snap("18_Return");
            }
            if(surge>0&&swing>.33f)Snap("19_Surge");
            if(step==1&&pos.z> -11)Snap("20_Threshold");
            if(step==1&&pos.z> -6)Snap("21_Valley");
            if(trial&&charge>.8f)Snap("22_Charge");
            if(trial&&swing>.52f&&force>100)Snap("23_Crush");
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
            var foe=Closest(awakeBoss?30:10.5f);
            if(foe!=null){
                d=foe.p-pos;input.light=d.magnitude<3.65f;
                // Start winding up while approaching. At melee range the pilot
                // otherwise cancels the strike by dodging the first headbutt.
                if(trial&&!charged&&d.magnitude<8.4f){
                    input.light=false;input.heavy=charge<.96f;
                    if(!input.heavy){charged=true;Debug.Log("QA release charged attack");}
                }
                if(d.magnitude<6){
                    input.gravity=found[1]&&step>(east?7:16);
                    input.phantom=found[0]&&step>(east?16:7);
                }
                foreach(var e in foes)if(e.hp>0&&e.wind>0&&e.wind<.165f&&Vector3.Distance(pos,e.center)<e.radius+.45f){
                    input.dodge=true;d=Vector3.Cross(Vector3.up,d.normalized)*4;break;
                }
            }
            if(d.magnitude>(foe==null?.58f:2.45f))input.walk=d.normalized;
            if(locked==null&&d.sqrMagnitude>.2f)yaw=Mathf.LerpAngle(yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,dt*9);
            return input;
        }
    }
}
