using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        float readPitch;
        void TitleView(ref float fov)
        {
            // Frame the knight against the low sun. The left half of the sky
            // belongs to the title even on narrower displays.
            fov=39;
            float span=Clamp(eye.aspect,1.2f,2.2f);
            float swing=Sin(clock*.195f);
            var angle=Quaternion.Euler(-4.4f+.6f*Cos(clock*.16f),-42+swing*1.8f,0);
            float distance=4.25f+.16f*swing;
            eye.transform.rotation=angle;
            eye.transform.position=city.Surface(pos)+up*.91f-angle*(forward+right*(span*.16f))*distance;
        }

        void LastLight(ref float fov)
        {
            bool end=page==Page.End;
            float t=end?SmoothStep(0,1,elapsed*.25f):0;
            var heart=city.heart.position;
            var origin=city.Surface(pos);
            var lens=At(-3,104)+up*(2.6f+.21f*Sin(clock));
            var target=At(-5,122)+up*5.8f;
            if(end){
                // The same distance opens in opposite directions. One pulse
                // returns to the heart. The other comes to rest on the knight.
                var at=pos+up*.78f;
                var to=heart+up*1.7f;
                to.y-=city.Height(to.x,to.z);
                var col=spare?aquaGlow:amber;
                var a=spare?at:to;
                var b=spare?to:at;
                var thread=Lerp(a,b,SmoothStep(0,1,elapsed*.65f));
                fx.Strand(a,thread,col,clock);
                fx.Ring(thread,.25f,.08f,col,forward,300,.5f);
                if(elapsed<2.4f)fx.Spray(thread,col,2,3);
                if(elapsed>1.5f){
                    for(int i=0;i<3;i++){
                        float u=Repeat((elapsed-1.5f)*.54f+i/3f,1);
                        fx.Ring(b+up*(u*1.8f),.2f+u*(spare?6:2),.129f*(1-u),col);
                    }
                }
                if(spare){
                    knight.transform.localScale=one*Max(.01f,1-SmoothStep(0,1,(elapsed-.8f)*.68f));
                    lens=Lerp(lens,new Vector3(-8,6,111),t);
                    target=Lerp(target,heart+up*1.6f,t);
                }else{
                    lens=Lerp(lens,origin+new Vector3(-3,1.37f,-4),t);
                    target=Lerp(target,origin+up*.51f,t);
                    city.heart.localScale*=1-.38f*t;
                }
            }
            eye.transform.position=lens;
            eye.transform.LookAt(target);
            fov=Lerp(48,39,t);
        }
    }
}
