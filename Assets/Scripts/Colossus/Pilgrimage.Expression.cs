using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        sealed class Expression
        {
            public Renderer[] skin;
            public float heat,arrival,flight,bank;
            public bool released;
            public Vector3 fall;
            public void Reset()
            {
                if(heat>0)WarmEdge(skin,0);
                heat=arrival=flight=bank=0;
                released=false;
                fall=zero;
            }
        }

        // A brief cue on the original toon material. Leave the atlas, ambient
        // fill and hit silhouette alone. Clear the override on release or reset.
        static readonly int rim=Shader.PropertyToID("_RimColor");
        static MaterialPropertyBlock warning;
        static void WarmEdge(Renderer[] skin,float heat)
        {
            warning??=new MaterialPropertyBlock();
            foreach(var part in skin){
                if(heat<=0){part.SetPropertyBlock(null);continue;}
                var mat=part.sharedMaterial;
                if(!mat||!mat.HasProperty(rim))continue;
                warning.SetColor(rim,Color.Lerp(mat.GetColor(rim),new Color(3.4f,1.8f,.38f),heat));
                part.SetPropertyBlock(warning);
            }
        }

        float Bearing(Foe e)=>Dot(eye.transform.right,(e.p-pos).normalized)*.72f;
        void FoeCommit(Foe e)
        {
            e.expression.released=false;
            music.Rouse(e.kind,Bearing(e),e.cut==Cut.Reversal||e.cut==Cut.Thorn);
        }

        // The light is tied to release, never to the entire windup. An interrupted
        // windup loses its voice and edge without queuing a phantom strike.
        void FoeTell(Foe e,float t)
        {
            var x=e.expression;
            if(x.skin==null)x.skin=System.Array.FindAll(e.rig.GetComponentsInChildren<Renderer>(true),
                part=>part.sharedMaterial&&part.sharedMaterial.HasProperty(rim));
            bool guardian=IsGuardian(e);
            float left=guardian?guardianTime:e.wind;
            float preparation=e.kind==Bat?SpitStart:e.kind==Slime?LeapStart:e.kind==Bearer?RushStart:.71f;
            bool launch=t>=preparation;
            if(launch&&!x.released){
                x.released=true;
                music.Release(e.kind,Bearing(e));
                if(e.kind!=Bat)fx.Scuff(e.p,e.aim,e.kind==2?1.3f:.7f);
            }
            float heat=SmoothStep(0,1,InverseLerp(.34f,.145f,left))*(.26f+.74f*Clamp01(left/.065f));
            if(e.kind==Bat||e.kind==Slime)heat=Max(0,Sin(PI*Clamp01(t/(preparation+.18f))))*.78f;
            if(x.heat!=heat)WarmEdge(x.skin,heat);
            x.heat=heat;
            if(testing&&Dot(eye.transform.forward,(city.Surface(e.p)+up-eye.transform.position).normalized)>.89f){
                if(t>.36f&&t<.51f)Snap("Draw"+(guardian?"Guardian"+e.room:e.kind>=4?e.rig.name:e.cut.ToString()));
                if(t>.78f&&t<.95f)Snap("Release"+(guardian?"Guardian"+e.room:e.kind>=4?e.rig.name:e.cut.ToString()));
            }
        }

        float nextClash;
        void Recoil(Foe e,Vector3 force,bool braced,bool lethal)
        {
            if(e==boss)return;
            var aim=force.sqrMagnitude>.001f?force.normalized:(e.p-pos).normalized;
            var x=e.expression;
            if(braced&&Time.unscaledTime>nextClash){
                nextClash=Time.unscaledTime+.14f;
                music.Clash(Bearing(e));
                fx.Scuff(e.p+e.rig.transform.forward*.76f+up*.93f,-aim,.66f,true);
            }
            if(!lethal)return;
            x.flight=Clamp(.34f+force.magnitude*.055f,.36f,1.28f)*(e.kind==2?.44f:1);
            x.fall=city.Move(e.p,aim*x.flight)-e.p;
            x.bank=Sign(Dot(aim,e.rig.transform.right))*(e.kind==2?9:19);
            if(IsGuardian(e)){
                stop.DoHitstop(.18f,.32f);
                Kick(-aim,.135f,.068f,-4,.45f);
                music.Clash(Bearing(e));
            }
        }

        void Emerge(Foe e)
        {
            e.expression.arrival=IsGuardian(e)?.68f:.26f;
            if(IsGuardian(e)){
                e.rig.transform.forward=(pos-e.p).normalized;
                music.Rouse(2,Bearing(e),true);
            }
        }

        void PresentFoes(float dt)
        {
            foreach(var e in foes){
                if(e==boss||!e.rig.gameObject.activeSelf)continue;
                var x=e.expression;
                if(x.heat>0&&(e.hp<=0||e.wind<=0&&guardianOwner!=e)){
                    x.heat=0;WarmEdge(x.skin,0);
                }
                var root=e.rig.transform;
                if(e.hp<=0){
                    if(x.flight<=0)continue;
                    float tumble=Clamp01(e.death/.81f);
                    float arc=4*tumble*(1-tumble);
                    root.position=city.Surface(e.p+x.fall*(1-(1-tumble)*(1-tumble)))+up*(arc*x.flight*.30f);
                    // Root rotation is reset on pool checkout. Derive from the
                    // original orientation so pause and hitstop cannot add spin.
                    root.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(root.forward,up).normalized)*
                        Quaternion.Euler(0,0,x.bank*arc);
                    continue;
                }
                if(x.arrival<=0)continue;
                bool elite=IsGuardian(e);
                float old=x.arrival;
                x.arrival=Max(0,old-dt);
                float u=1-x.arrival/(elite?.68f:.26f);
                float touch=elite?.63f:.74f;
                var lift=elite?2.65f:e.kind==Bat?1.4f:.64f;
                float h=lift*(1-Pow(Clamp01(u/touch),2));
                if(!elite)h-=lift*(1-SmoothStep(0,1,u/.33f));
                root.position+=up*h;
                if(old>(1-touch)*(elite?.68f:.26f)&&u>=touch){
                    fx.Scuff(e.p,root.forward,elite?1.74f:.54f);
                    if(elite){music.Cue("slam");Kick(back,.064f,.095f,2.1f,.33f);}
                }
            }
        }

        bool OccludingEnemy(out Vector3 point)
        {
            var lens=eye.transform.position;
            var centre=city.Surface(pos)+up;
            var ray=(lens-centre).normalized;
            float length=Distance(lens,centre);
            foreach(var e in foes){
                if(!Available(e))continue;
                var offset=city.Surface(e.p)+up*(e.kind==2?1.6f:e.kind==Bat?1.9f:.89f)-centre;
                float z=Dot(offset,ray);
                if(z<.08f||z>length)continue;
                float width=e.kind==2?1.72f:e.kind==Bearer?1.16f:.88f;
                if((offset-ray*z).sqrMagnitude<width*width){point=e.p;return true;}
            }
            point=zero;
            return false;
        }
    }
}
