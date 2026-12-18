#if UNITY_EDITOR
using UnityEditor.Media;
using UnityEngine;
using System.IO;
namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Editor-only visual review. Sample the actual Game view including the
        // HUD, skipping long traversal gaps. Keep this out of performance runs.
        MediaEncoder reel;
        Texture2D frameBuffer;
        void OnDisable()=>FinishRecording();
        void FinishRecording()
        {
            reel?.Dispose();
            reel=null;
            if(frameBuffer)Destroy(frameBuffer);
            frameBuffer=null;
        }
        System.Collections.IEnumerator RecordHighlights()
        {
            const int fps=24;
            float next=0;
            int frames=0;
            var end=new WaitForEndOfFrame();
            while(testing&&runtime<81){
                yield return end;
                bool shot=runtime<8.7f || runtime>=10&&runtime<16 ||
                    page==Page.Triage || InGarden&&page==Page.Run ||
                    pressure>0 || counterFlash>0 || runtime>=42&&runtime<46 || step>=19&&runtime<68 || awakeBoss&&runtime>=70&&runtime<76;
                if(!shot){next=runtime;continue;}
                if(runtime<next)continue;
                next=Mathf.Max(runtime-.02f,next)+1f/fps;
                if(reel==null){
                    int w=Screen.width&~1,h=Screen.height&~1;
                    if(w<2||h<2)continue;
                    frameBuffer=new Texture2D(w,h,TextureFormat.RGBA32,false);
                    var track=new VideoTrackAttributes{width=(uint)w,height=(uint)h,frameRate=new MediaRational(fps),
                        includeAlpha=false,bitRateMode=UnityEditor.VideoBitrateMode.High};
                    reel=new MediaEncoder(Path.Combine(capturePath,"CyberVeil.mp4"),track);
                }
                if(Screen.width<frameBuffer.width||Screen.height<frameBuffer.height)break;
                frameBuffer.ReadPixels(new Rect(0,0,frameBuffer.width,frameBuffer.height),0,0,false);
                if(!reel.AddFrame(frameBuffer)){Debug.LogWarning("QA recording stopped at "+frames);break;}
                frames++;
            }
            FinishRecording();
            Debug.Log("QA recorded "+frames+" frames at "+fps+" fps");
        }
    }
}
#endif
