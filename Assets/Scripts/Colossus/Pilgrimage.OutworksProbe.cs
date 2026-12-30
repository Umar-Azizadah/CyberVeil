using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // From the rear memorial, walk both routes including the narrow links
        // back to the two old alcoves. No teleport, health edit or debug kill.
        static readonly Vector3[] galleryRoute={
            At(0,-56),At(-78,-56),At(-78,12),At(-85,12),At(-54,12),
            At(-78,12),At(-78,-56),At(78,-56),At(78,12),At(85,12),At(54,12),
            At(78,12),At(78,-56),At(0,-56),At(0,-62),At(0,-56),At(0,-30)
        };
        int outerStep,caughtCount;
        bool outerProbe;

        bool PilotOutworks(float dt,out Intent cmd)
        {
            cmd=default;
            if(!outerProbe)return false;
            int i=outerStep;
            if(i>=galleryRoute.Length)return true;
            var delta=galleryRoute[i]-pos;
            cmd.run=true;
            cmd.dodge=OuterThreat(.045f);
            if(i==0&&pos.z< -45)Snap("70_Aqueduct");
            if(i==1&&pos.x< -23)Snap("71_Catwalk");
            if(i==2&&pos.z> -13)Snap("72_Starwell");
            if(i==4&&pos.x> -65)Snap("76_WestExit");
            if(i==7&&pos.x>25)Snap("77_Furnaces");
            if(i==8&&pos.z> -13)Snap("73_Bellows");
            if(i==10&&pos.x<65)Snap("78_EastExit");
            if(i==14&&pos.z< -58)Snap("79_Offering");
            var enemy=Closest(22);
            if(enemy!=null&&enemy.room>=8){
                delta=enemy.p-pos;
                cmd.light=delta.sqrMagnitude<3.65f*3.65f;
                cmd.power=gauge>=100;
                cmd.dodge=blinkCD<=0&&InDanger(.04f);
                if(cmd.dodge||delta.sqrMagnitude>4.8f)cmd.walk=delta.normalized;
            }else if(delta.sqrMagnitude>.66f){
                cmd.walk=delta.normalized;
            }else{
                bool ready=i switch{3=>(run.outworks&1)!=0,9=>(run.outworks&2)!=0,14=>(run.outworks&4)!=0,_=>true};
                if(!ready)cmd.use=true;
                else{
                    Debug.Log($"QA outworks {i} reached {pos} life={hp}");
                    progressTime=runtime;
                    outerStep++;
                    if(outerStep>=galleryRoute.Length){
                        bool pass=run.outworks==7&&profile.discoveries==7&&run.rerolls>0&&
                            gauge==100&&RoomCleared(8)&&RoomCleared(9)&&caughtCount==2;
                        Debug.Log($"QA {(pass?"PASS":"FAIL")} aqueduct circuit / 3 valves / {caughtCount} vent reversals / life={hp}");
                        FinishTest(pass?0:6);
                    }
                }
            }
            if(delta.sqrMagnitude>.04f)yaw=LerpAngle(yaw,Atan2(delta.x,delta.z)*Rad2Deg,dt*9);
            pitch=Lerp(pitch,enemy!=null?18:6,dt*7);
            return true;
        }
    }
}
