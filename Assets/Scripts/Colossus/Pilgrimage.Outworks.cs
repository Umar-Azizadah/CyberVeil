using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        Outworks aqueduct;
        static readonly Vector3[] valves={At(-85,12),At(85,12),At(0,-62)};
        const float VentTime=.95f,VentRadius=4.9f;
        float ventClock;
        int ventSide;
        bool ventCaught;
        int OuterRegion=>pos.z< -43?9:Abs(pos.x)>57?pos.x<0?7:8:pos.z< -34?9:0;
        bool OuterBusy=>ventClock>0;
        bool OuterArena(Foe e)=>pos.z> -1&&pos.z<26&&(e.room==8?pos.x< -65:pos.x>65);

        string OuterObjective {
            get{
                if(OuterBusy)return "Blink as the rings meet";
                if(run.outworks==7)return "Return to the Nave or either wing";
                if(OuterRegion==7&&(run.outworks&1)==0)return RoomCleared(8)?"Turn the star dial":"Clear the Starwell";
                if(OuterRegion==8&&(run.outworks&2)==0)return RoomCleared(9)?"Vent the furnace":"Clear the Bellows";
                return (run.outworks&3) switch{
                    1=>"Vent the eastern Bellows",
                    2=>"Turn the western star dial",
                    3=>"Claim the gift at the aqueduct",
                    _=>"Restore the two pressure lines"
                };
            }
        }

        void InitOutworks()
        {
            aqueduct=new Outworks(city,surface);
            void Guard(int id,int room,int type,float x,float z){
                var p=At(x,z);
                var e=new Foe{id="watch."+id,kind=type,room=room,home=p,rig=Actor(type,p),life=type==1?68:197};
                e.Reset();
                foes.Add(e);
            }
            Guard(0,8,1,-74,8); Guard(1,8,1,-74,16); Guard(2,8,2,-82,12);
            Guard(3,9,2,75,16); Guard(4,9,1,73,11); Guard(5,9,2,82,7);
            outerProbe=testing&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cvExplore")>=0;
        }

        void DisposeOutworks()=>aqueduct?.Dispose();

        void ResetOutworks()
        {
            ventSide=0;
            ventClock=0;
            ventCaught=false;
            outerStep=0;
            caughtCount=0;
            aqueduct.Tick(pos,0,0,run.outworks,profile.discoveries,run.corruption);
        }

        Vector3 VentCenter=>At(78*ventSide,-25);
        bool OuterThreat(float queued)=>ventClock>0&&!ventCaught&&
            IsPerfectBlink(ventClock,queued,(pos-VentCenter).sqrMagnitude,VentRadius);

        void AnswerOuter(float queued)
        {
            if(OuterThreat(queued)){
                ventCaught=true;
                Feed(20);
                music.Cue("secret");
                fx.Wave(VentCenter+up*.16f,VentRadius,counterBlue,.38f,.18f,inward:true);
                if(testing){caughtCount++;Debug.Log("QA reversed vent "+ventSide);}
            }
            if((run.outworks&4)==0)return;
            // A circuit completed at the aqueduct grounds a perfect dodge in
            // nearby targets. It marks once and cannot proc on secondary hits.
            foreach(var e in foes){
                if(!Available(e)||(pos-e.p).sqrMagnitude>49)continue;
                e.fracture=Max(e.fracture,2.5f);
                fx.Strand(pos+up,e.p+up,aquaGlow,clock);
                fx.Wave(e.p+up*.54f,1.21f,aquaGlow,.31f,.11f,inward:true);
            }
        }

        void TickOutworks(float dt)
        {
            aqueduct.Tick(pos,clock,contraction,run.outworks,profile.discoveries,run.corruption);
            if(stitcher!=null&&stitcher.room>=8&&!OuterArena(stitcher))BreakTether();
            if(OuterRegion==0&&ventClock==0)return;
            // A shut valve leaves the channel pressurised. Trigger once per
            // crossing; the central line can be taken safely in either direction.
            if(ventClock<=0){
                if(Abs(pos.z+25)>14){ventSide=0;return;}
                int side=pos.x<0?-1:1;
                if(ventSide==side||(run.outworks&(side<0?1:2))!=0)return;
                if((pos-At(78*side,-25)).sqrMagnitude>9*9)return;
                ventClock=VentTime;ventSide=side;ventCaught=false;
                music.Cue("windup");
            }
            ventClock=Max(0,ventClock-dt);
            var p=VentCenter+up*.14f;
            if(ventClock>0){
                if(!ventCaught){
                    fx.Ring(p,VentRadius,.11f,fire);
                    fx.Ring(p,VentRadius*(1-ventClock/VentTime),.17f,fire);
                }
                if(testing&&ventClock<.59f)Snap(ventSide<0?"74_WellVent":"75_ForgeVent");
                return;
            }
            var c=ventCaught?counterBlue:fire;
            fx.Wave(p,VentRadius,c,.47f,.17f);
            fx.Spray(p,c,28,9);
            if(!ventCaught){
                music.Cue("slam");
                if((pos-VentCenter).sqrMagnitude<VentRadius*VentRadius)
                    Wound(18,(pos-VentCenter).normalized,"Pressure vent");
            }
        }

        void ExploreOutworks(Intent input)
        {
            if(OuterRegion==0)return;
            if(OuterBusy){
                hint=Key("Space    ·    Blink","A    ·    Blink");
                return;
            }
            // Relieved channels carry the knight downhill toward the junction.
            if(input.run&&dash<=0&&stun<=0&&swing<0&&charge<=0&&
               (run.outworks&(pos.x<0?1:2))!=0){
                Vector3 current=zero;
                if(Abs(pos.x)>74&&Abs(pos.x)<82&&pos.z< -3&&pos.z> -50)current=back;
                else if(Abs(pos.z+56)<3.8f&&Abs(pos.x)>15&&Abs(pos.x)<72)current=-Sign(pos.x)*right;
                if(Dot(input.walk,current)>.78f){
                    pos=city.Move(pos,current*(Min(.05f,Time.deltaTime)*6));
                    fx.Spray(pos+up*.18f,aquaGlow,1,1.4f);
                }
            }
            for(int slot=0;slot<3;slot++){
                int bit=1<<slot;
                var point=valves[slot];
                float d=(pos-point).sqrMagnitude;
                if(d>21*21||(run.outworks&bit)!=0)continue;
                bool locked=slot==2?(run.outworks&3)!=3:!RoomCleared(slot+8);
                var color=locked?amber:aquaGlow;
                fx.Ring(point+up*.13f,1.36f+.12f*Sin(3*clock),.06f,color);
                if(d>3.25f*3.25f)continue;
                if(locked){hint=slot==2?"Open both valves":OuterObjective;return;}
                hint=Interact(slot switch{0=>"Turn dial  ·  Reroll",1=>"Vent furnace  ·  Full Veil",_=>"Bind lightning to Blink"});
                if(!input.use||engaged||justAnswered)return;
                bool first=(profile.discoveries&bit)==0;
                run.outworks|=bit;
                profile.discoveries|=bit;
                if(slot==0)run.rerolls++;
                if(slot==1)gauge=100;
                fx.Wave(point+up*.35f,7,aquaGlow,.8f,.15f);
                fx.Spray(point+up,aquaGlow,50,7);
                music.Cue(slot==2?"reveal":"secret");
                Say(slot switch{
                    0=>first?"The stars are lamps. Someone is still awake.   +1 reroll":"The western line sings.   +1 reroll",
                    1=>first?"His lungs were pumping smoke away from those roofs.   Veil restored":"The eastern line breathes.   Veil restored",
                    _=>"The circuit closes. Perfect Blink fractures nearby foes."
                },4.5f);
                Camp(checkpointIndex);
                if(testing)Debug.Log("QA outworks bound "+slot+" mask="+run.outworks+" veil="+gauge+" rolls="+run.rerolls);
                return;
            }
        }
    }
}
