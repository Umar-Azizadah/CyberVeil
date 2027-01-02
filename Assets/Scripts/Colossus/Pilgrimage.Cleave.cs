using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        const float CleaveLength=1.04f, CleaveReach=6.4f, HalfArc=115;
        const float FirstDraw=.23f, FirstEnd=.47f, ReturnDraw=.58f, ReturnEnd=.85f;
        readonly HashSet<Foe> cleaveHits=new();
        bool Cleaving => castTime>0&&run.role==0&&CampaignRun;

        // The weapon, afterimage and hit test share the same timeline. There
        // is a brief loaded pause on the left before the heavier return.
        static float CleaveAngle(float t)
        {
            float stroke=SmoothStep(0,1,InverseLerp(FirstDraw,FirstEnd,t));
            float backhand=SmoothStep(0,1,InverseLerp(ReturnDraw,ReturnEnd,t));
            return HalfArc*(1-2*stroke+2*backhand);
        }

        static bool CrossedBlade(float bearing,float before,float now)
        {
            // Clip to the committed sector, allowing the leading edge of the
            // blade to touch slightly before its centre passes the target.
            return Abs(bearing)<=HalfArc&&bearing>=Min(before,now)-11&&bearing<=Max(before,now)+11;
        }

        void GreatCleave(float previous,float time)
        {
            swing=castTime<=0?-1:time/CleaveLength;
            if(previous<.14f&&time>=.14f){
                fx.Spray(pos+up*.76f+castAim*.55f,amber,16,5);
                fx.Wave(pos+up*.65f,1.55f,amber,.14f,.1f,inward:true);
            }
            if(previous<FirstEnd&&time>=FirstEnd){
                music.Attack(1,1,(ReturnDraw+ReturnEnd)*.5f-time);
            }
            if(previous<FirstEnd&&time>=FirstEnd||previous<ReturnEnd&&time>=ReturnEnd){
                var tip=Quaternion.AngleAxis(time<ReturnDraw?-HalfArc:HalfArc,up)*castAim;
                fx.Scuff(pos+tip*5.1f,Cross(up,tip)*(time<ReturnDraw?-1:1),.72f,true);
            }
            bool returning=time>=ReturnDraw;
            if(returning&&previous<ReturnDraw)cleaveHits.Clear();
            if(time<(returning?ReturnDraw:FirstDraw)||previous>=(returning?ReturnEnd:FirstEnd))return;
            float before=CleaveAngle(previous),now=CleaveAngle(time);
            var side=Cross(up,castAim);
            foreach(var e in foes){
                if(!Available(e)||cleaveHits.Contains(e))continue;
                var delta=e.p-pos;
                float range=CleaveReach+(e==boss?1:0);
                if(delta.sqrMagnitude>range*range)continue;
                float bearing=Atan2(Dot(delta,side),Dot(delta,castAim))*Rad2Deg;
                if(!CrossedBlade(bearing,before,now))continue;
                cleaveHits.Add(e);
                var away=delta.sqrMagnitude>.001f?delta.normalized:castAim;
                // Keep the pack in reach for the backswing, then scatter it.
                var force=returning?away*16+side*4:away*1.2f-side*2;
                Damage(e,(returning?145:98)*(surge>0?1.25f:1),amber,force,Strike.Finish);
            }
        }

        void PresentCleave()
        {
            var rig=knight.Knight;
            if(!Cleaving||hp<=0){
                rig.ReleaseGreataxe();
                return;
            }
            float time=CleaveLength-castTime;
            float grip=SmoothStep(0,1,Min(time/.14f,(CleaveLength-time)/.12f));
            float size=SmoothStep(0,1,Min((time-.115f)/.115f,(.96f-time)/.11f));
            float angle=CleaveAngle(time);
            float bank=SmoothStep(-1,1,InverseLerp(FirstEnd,ReturnDraw,time));
            rig.Greataxe(angle,grip,size,bank);

            // A short wedge behind the current edge leaves the rear and the
            // next telegraph open. Conform the spark line to the floor.
            float start=time>=ReturnDraw?ReturnDraw:FirstDraw;
            float tail=CleaveAngle(Max(start,time-.135f));
            float arc=Abs(tail-angle);
            if(arc<1)return;
            var middle=Quaternion.AngleAxis((tail+angle)*.5f,up)*castAim;
            var tint=time>=ReturnDraw?new Color(2.4f,1.33f,.4f):amber;
            float width=Clamp01(arc/70);
            fx.Ring(pos+up*.94f,5.4f,.52f*width,tint,middle,arc,.025f*bank);
            fx.Ring(pos+up*.98f,5.91f,.11f*width,new Color(3,2.3f,1.4f),middle,arc);
            fx.Ring(pos+up*.78f,4.64f,.12f*width,veil,middle,arc);
            fx.Ring(pos+up*.12f,CleaveReach,.063f*width,amber,middle,arc);
        }
    }
}
