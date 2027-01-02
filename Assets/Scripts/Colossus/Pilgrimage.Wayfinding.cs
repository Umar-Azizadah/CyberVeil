using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Match the shrine pins on the map. Short rivulets flow away from the
        // knight and fork at the nave. The garden has its own living guide.
        static readonly Color orchardLight=Masonry.Ink("66CFFF",true);
        static readonly Color lungLight=Masonry.Ink("CD81FF",true);
        static readonly Color heartLight=Masonry.Ink("FFCB78",true);

        void GuidePath()
        {
            if(page!=Page.Run||InWave||engaged||dash>0||awakeBoss||finished||pos.z>=52||
               ForkCombat||OuterRegion!=0||InGarden||pressure>=0&&pressure<PressAt)return;

            if(GuildRun){
                if(GuildZone==0)FlowTo(zero,heartLight);
                else if(CampaignCrossing){
                    if(WaveWon(3)&&!BonusFight)
                        FlowTo(Abs(pos.x)>4.5f?At(0,pos.z<35?32:42):At(0,49.6f),heartLight);
                }
                else if(CampaignSpine)FlowTo(At(0,65),heartLight);
                else {
                    int index=WingZone-1;
                    var glow=index==0?orchardLight:lungLight;
                    if(CampaignRun&&GuildLesson){
                        if(run.routeChoice==0&&Abs(pos.x)>39&&Abs(pos.x)<51)
                            FlowTo(WingDial,glow);
                        if(!found[index+2]&&Abs(pos.z-12)<3)
                            FlowTo(At(index==0?-54:54,12),heartLight);
                        if(Abs(pos.x)>43){
                            if(found[index+2]||Abs(pos.x)>51)
                                FlowTo(At(camps[WingZone].x,12),glow);
                            return;
                        }
                    }
                    if(!found[index])FlowTo(camps[WingZone],glow);
                    else if(city.Closed(index))FlowTo(Cathedral.Seals[index],glow);
                }
                return;
            }
            float x=Abs(pos.x);
            int wing=pos.x<0?0:1;
            int side=wing==0?-1:1;
            bool both=found[0]&&found[1];
            var light=wing==0?orchardLight:lungLight;
            if(pos.z>=35){
                // Reach the junction before turning towards the shortcut or
                // the final seal. Never aim across a gap between two walks.
                if(x>3.5f||city.Closed(2)){
                    FlowTo(At(0,42),heartLight);
                }else FlowTo(At(0,both?51:0),both?heartLight:found[0]?lungLight:orchardLight);
                return;
            }
            if(x>20){
                if(x>44){
                    FlowTo(At(side*34,12),light);
                    return;
                }
                if(!found[wing]){
                    var shrine=city.shrines[wing].position;
                    FlowTo(At(shrine.x,shrine.z),light);
                }else if(Abs(x-32)>4&&pos.z<27&&(city.Closed(wing)||both||city.Closed(2))){
                    FlowTo(At(side*32,25),light);
                }else if(city.Closed(wing))FlowTo(Cathedral.Seals[wing],light);
                else if(both||city.Closed(2)){
                    FlowTo(At(side*32,pos.z<24?26:42),heartLight);
                }else if(Abs(pos.z)>3)FlowTo(At(side*30,0),light);
                else FlowTo(zero,wing==0?lungLight:orchardLight);
                return;
            }
            if(pos.z< -13||!WaveWon(0)&&pos.z<0){
                FlowTo(zero,heartLight);
                return;
            }
            if(both&&!city.Closed(2)){
                FlowTo(x>4.6f?At(0,x>14?0:13):At(0,51),heartLight);
                return;
            }
            if(pos.z>14){
                FlowTo(zero,heartLight);
                return;
            }
            // On returning from an outer route the knight can have stolen
            // both currents without ever opening the crossing.
            if(!found[0]||both)FlowTo(At(Abs(pos.z)>4?-13:-30,0),orchardLight);
            if(!found[1]||both)FlowTo(At(Abs(pos.z)>4?13:30,0),lungLight);
        }

        void FlowTo(Vector3 end,Color tint)
        {
            float reach=Min(10,Distance(pos,end)-.45f);
            if(reach<1.5f)return;
            var axis=(end-pos).normalized;
            // One pair of tapered crescents and a pearl per heartbeat. Draw
            // into the existing effects mesh so the pulse follows deck height
            // and disappears immediately when a combat telegraph takes over.
            float t=Clamp01(beatAge/Lerp(1.29f,1.16f,oxygen));
            for(int i=0;i<3;i++){
                float u=Repeat(t-i*.09f,1);
                float weight=Sin(PI*u);
                if(weight<.04f)continue;
                var p=pos+axis*Lerp(.75f,reach,u)+up*(.19f+weight*.09f);
                if(!city.Walk(p))continue;
                var c=tint;
                c.a=weight*.7f+contraction*.1f;
                if(i==0)fx.Ring(p,.025f,.087f*weight,c,axis,360,.43f);
                else fx.Ring(p-axis*.55f,.55f,.106f*weight,c,axis,i==1?95:59);
            }
        }
    }
}
