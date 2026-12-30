using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static CyberVeil.Colossus.Masonry;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // A charged cut can be held indefinitely. The first flash passes the
        // blow through the guard and leaves a fault under enemies behind it.
        float goldTime;
        bool tempered;
        bool InGoldWindow=>goldTime>0;

        void WindAxes(float dt)
        {
            if(charge<=0){
                goldTime=0;
                if(combo%3==2&&chain>0)charge=.36f;
                music.Cue("charge");
            }
            goldTime-=dt;
            float before=charge;
            charge=Min(1,charge+dt*1.15f);
            if(before<.79f&&charge>=.79f){
                goldTime=.22f;
                fx.Wave(pos+up*.42f,1.56f,amber,.22f,.105f,inward:true);
                music.Cue("interact");
            }
            fx.Charge(charge);
            if(!InGoldWindow)return;
            var axis=knight.transform.forward;
            fx.Ring(pos+up*.49f,1.28f,.14f,amber,axis,145);
            fx.Ring(pos+up*.49f,1.28f,.14f,amber,-axis,145);
        }

        void SplitFloor(Vector3 axis)
        {
            var point=city.Move(pos,axis*8);
            var tangent=Cross(up,axis);
            fx.Wave(pos+up*.18f,Distance(pos,point),amber,.29f,.12f,axis,32);
            for(int sign=-1;sign<=1;sign+=2)
                fx.Strand(pos+up*.19f+tangent*(sign*.97f),point+up*.19f,amber,clock);
            foreach(var target in foes){
                if(!Available(target)||LaneDistance(target.p,pos,point)>1.67f)continue;
                target.fracture=Max(target.fracture,2.85f);
                fx.Wave(target.p+up*.43f,1.2f,frost,.27f,.11f,inward:true);
            }
            if(testing)Debug.Log("QA gold release");
        }

        static Vector3 WingPoint(Foe e,Vector3 p)
        {
            float side=e.room==1?-1:1;
            return At(side*Clamp(side*p.x,20.7f,43.3f),Clamp(p.z,-4.3f,26.3f));
        }

        bool Pursuing(Foe e,float distance)
        {
            // Retreating from a colonnade is allowed. Inside the actual chamber
            // a defender always comes back, even after an eleven-metre rush.
            if(e.room==1||e.room==2){
                float x=pos.x*(e.room==1?-1:1);
                bool inHall=x>20&&x<44&&pos.z>=-5&&pos.z<27;
                return inHall||distance<=(e.frenzy>0?17:IsGuardian(e)?11:10);
            }
            if(e.room==3||e.room==7){
                if(pos.z>=35&&pos.z<=49&&Abs(pos.x)<10)return true;
                return distance<=(e.room==7?24:14);
            }
            if(e.room==6)return spineActive;
            if(e.room>=8)return OuterArena(e);
            return distance<=(e.room==5?45:14);
        }

        // The harpoon lands exactly at the marked point. Running wide works,
        // and an incoming heavy can break the cast before the tip descends.
        void WindHunter(Foe e)
        {
            e.center=pos;
            e.duration=e.wind=e.catching?1.16f:.79f;
            e.radius=e.catching?2.63f:2.04f;
            if(testing)Debug.Log("QA hunter "+(e.catching?"hook ":"thorn ")+e.id);
        }

        void DrawHunter(Foe e,float t)
        {
            if(e.catching){
                var source=e.p+up*2.65f;
                var aim=Lerp(source,e.center+up*.2f,t)+up*(3.8f*Sin(PI*t));
                fx.Strand(source,aim,fire,clock);
                fx.Ring(aim,.4f,.1f,fire);
                fx.Ring(aim+up*.17f,.27f,.07f,amber);
                if(testing&&t>.48f)Snap("70_Harpoon");
            }else{
                var side=Cross(up,e.aim)*.45f;
                fx.Strand(e.p+side+up*.34f,e.center+up*.11f,fire,clock);
                fx.Strand(e.p-side+up*.34f,e.center+up*.11f,fire,clock);
                if(t>.67f)e.p=city.Move(e.p,(e.center-e.p)*Clamp01(Time.deltaTime/Max(.001f,e.wind+Time.deltaTime)));
                if(testing&&t>.47f)Snap("71_Thorn");
            }
        }

        void LandHunter(Foe e)
        {
            if(Distance(pos,e.center)>=e.radius)return;
            if(e.catching)Wound(19,(e.p-pos).normalized,"Anchor hook");
            else Wound(e.frenzy>0?22:16,e.aim,"Thorn rush");
        }

        void ResetHunters()
        {
            tempered=false;goldTime=0;
            foreach(var e in foes){
                e.barbed=e.kind==1&&(e.room>=7||
                    e.room==1&&run.pack!=0&&e==foes[4]||
                    e.room==2&&e==foes[run.lungPack==2?7:9]||
                    e.room==6&&e==patrol[run.spinePack]);
                e.harpoon=e.kind==2&&(e.room>=7||e.room==6&&run.spinePack==1||
                    e.room==3&&e==foes[run.crossingPack==1?11:10]);
                if((e.barbed||e.harpoon)&&!e.mantle)e.mantle=ForgeMantle(e);
                if(!e.mantle)continue;
                e.mantle.gameObject.SetActive(e.hp>0&&(e.barbed||e.harpoon));
                SetMantlePose(e,-1);
            }
        }

        // Pair of swept teeth on a thorn. A counterweighted anchor on a
        // winch frame gives the slow thrower a much taller silhouette.
        Transform ForgeMantle(Foe e)
        {
            var m=new Masonry(armour,e.rig.transform);
            var iron=Ink("332538");
            var copper=Ink("D28F44");
            var light=Ink(e.barbed?"FF3960":"FFB452",true);
            for(int s=-1;s<=1;s+=2){
                var side=s*right;
                if(e.barbed){
                    var a=side*.39f;
                    var b=side*.77f+back*.28f+up*.21f;
                    var c=side*1.07f+back*.86f+up*.66f;
                    m.Spire(a,b,.17f,.22f,iron,5);
                    m.Spire(b,c,.22f,.015f,copper,5);
                    m.Beam(b+forward*.18f,c,.057f,light);
                    m.Spire(a+back*.14f,side*.91f+back*.72f+up*.12f,.13f,.012f,light,5);
                }else{
                    var a=side*.65f+back*.59f;
                    var b=side*1.05f+up*.62f;
                    m.Spire(a,b,.3f,.2f,iron,8);
                    m.Spire(b,b+side*.36f,.29f,.21f,copper,10);
                    m.Spire(b+side*.36f,b+side*.42f,.21f,.12f,light,10);
                    m.Beam(a,b+up*.3f,.1f,copper);
                    var hook=side*.68f+up*.96f;
                    m.Spire(up*.67f,hook,.185f,.15f,iron,6);
                    m.Spire(hook,hook+up*.58f-side*.19f,.2f,.01f,copper,6);
                    m.Beam(hook+forward*.14f,up*.69f+forward*.15f,.05f,light);
                }
            }
            if(e.harpoon){
                m.Spire(up*.38f,up*1.73f,.2f,.105f,iron);
                m.Spire(up*1.62f,up*1.88f,.11f,.005f,light);
                m.Block(up*1.23f+forward*.13f,one*.23f,light,Quaternion.Euler(0,0,45));
            }
            return m.Finish(e.barbed?"Swept thorns":"Anchor windlass").transform;
        }

        static void SetMantlePose(Foe e,float phase)
        {
            float tension=phase<0?0:Clamp01(phase/.46f)*Clamp01((1-phase)/.54f);
            var p=e.mantle;
            p.localPosition=e.barbed?up*(1.18f-.15f*tension)+back*.1f:up*(2.04f+.29f*tension)+back*.44f;
            p.localRotation=Quaternion.Euler((e.barbed?-32:21)*tension,0,0);
        }

        // Isolated -cvSoak cases for the charge overshoot and first-windup
        // damage material regressions. Campaign pilots still walk and fight.
        void ProbeHunters()
        {
            var glass=foes[5];
            var ram=foes[8];
            pos=camps[1];
            glass.p=At(-21,-4);
            float far=Distance(pos,glass.p);
            WingGuardian(glass,.033f,false);
            Expect(far>11&&Distance(pos,glass.p)<far,"Crown returns to the shrine");
            for(int i=0;i<36;i++){
                var ray=Quaternion.Euler(0,i*10,0)*forward*32;
                Expect(city.Walk(WingPoint(glass,glass.home+ray))&&city.Walk(WingPoint(ram,ram.home+ray)),
                    "guardian lane confined to its own wing");
            }
            pos=ram.p+back*2;
            ram.hit=1;ram.cooldown=0;
            WingGuardian(ram,.016f,false);
            Expect(guardianOwner==ram,"piston ready when struck");
            CheckDamageSkins();
            ram.hp=ram.life*.45f;
            FinishGuardianAttack(ram,laneEnd);
            Expect(guardianOwner==ram&&followThrough,"one return stroke");
            shattered=true;
            FinishGuardianAttack(ram,laneEnd);
            Expect(guardianOwner==null&&ram.fracture>0,"breaking the mechanism stops the return");
            combo=2;chain=1;
            WindAxes(.016f);
            Expect(charge>=.36f&&!InGoldWindow,"second cut preloads the heavy");
            for(int i=0;i<8;i++)WindAxes(.05f);
            Expect(InGoldWindow,"gold release window");
            SplitFloor(forward);
            Expect(ram.fracture>2.8f&&gauge==0,"charged seam leaves a mark without Veil");
            for(int i=0;i<5;i++)WindAxes(.05f);
            Expect(!InGoldWindow&&charge==1,"held heavy remains usable");
            ResetWorld();
            SetPage(Page.Draft);
            Debug.Log("QA PASS guardian pursuit, ram skin, return stroke and gold release");
        }

        void DisposeHunters()
        {
            foreach(var e in foes)if(e.mantle){
                Destroy(e.mantle.GetComponent<MeshFilter>().sharedMesh);
                Destroy(e.mantle.gameObject);
            }
        }
    }
}
