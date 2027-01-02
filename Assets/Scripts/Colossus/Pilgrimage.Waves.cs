using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Reserve actors keep their rigs across pulses. Only completed regions
        // and earned powers enter a checkpoint, never these temporary identities.
        const int Swarm=10;
        readonly List<Foe> swarm=new(32);
        int response=-1, volley, packCount, survivors, openingCount, namedCount, lastWaveKills;
        float announce, fighting, ventLife, ventRest, aftermath;
        bool ventFlipped;
        Vector3 ventMark;
        bool InWave=>response>=0;
        bool WaveWon(int zone)=>(run.waves&(1<<zone))!=0;
        bool Sleeping(Foe e)=>GuildLesson||WaitingForLesson(e)||IsGuardian(e)&&run!=null&&!WaveWon(e.room)&&
            !(response==e.room&&volley==packCount&&announce<=0);

        bool ActiveDefender(Foe e)=>InWave&&(GuildRun
            ? !GuildLesson&&response==GuildZone&&(e.room==Swarm||LocalDefender(e))
            : e.room==Swarm||e.room==(response==4?6:response==3?7:response));

        // A named keeper grants growth only as the designated hunt target.
        // Damage calls this on the lethal crossing, after hp reaches zero.
        bool HarvestTarget(Foe e)=>GuildRun
            ? ActiveDefender(e)&&(e.room==Swarm||EliteHunt)
            : e.room==Swarm;
        Foe NearestDefender()
        {
            Foe nearest=null;
            float distance=float.PositiveInfinity;
            foreach(var e in foes){
                if(!ActiveDefender(e)||!Available(e))continue;
                float d=(e.p-pos).sqrMagnitude;
                if(d<distance){distance=d;nearest=e;}
            }
            return nearest;
        }

        void PopulateWaves()
        {
            void Reserve(int kind,int count,float life){
                for(int i=0;i<count;i++){
                    var at=At(0,0);
                    var e=new Foe{id="wave."+swarm.Count,kind=kind,room=Swarm,life=life,home=at,rig=Actor(kind,at)};
                    e.Reset();
                    e.hp=0;e.rig.gameObject.SetActive(false);
                    swarm.Add(e);foes.Add(e);
                }
            }
            Reserve(1,13,46);Reserve(2,2,82);Reserve(4,4,45);Reserve(5,8,58);Reserve(6,5,82);
        }

        void ResetWaves()
        {
            response=-1;volley=packCount=survivors=openingCount=namedCount=lastWaveKills=0;
            announce=fighting=ventLife=ventRest=aftermath=0;
            ventFlipped=false;
            foreach(var e in foes){
                e.spawn=0;
                if(Sleeping(e))e.rig.gameObject.SetActive(false);
            }
            ResetEvolution();
        }

        int NextResponse()
        {
            if(GuildRun){
                int zone=GuildZone;
                if(CampaignHeart||GuildLesson||WaveWon(zone))return -1;
                if(CampaignCrossing)return 3;
                if(CampaignSpine)return spineActive?4:-1;
                if(zone==0)return pos.z>=-10&&pos.z<11&&Abs(pos.x)<12?0:-1;
                float x=zone==1?-pos.x:pos.x;
                return x>20&&x<44&&pos.z> -5&&pos.z<27?zone:-1;
            }
            if(!WaveWon(0)&&Abs(pos.x)<12&&pos.z>=-10&&pos.z<11)return 0;
            if(pos.z>-4.7f&&pos.z<26.6f&&Abs(pos.x)>21&&Abs(pos.x)<43.8f){
                int wing=pos.x<0?1:2;
                if(!WaveWon(wing))return wing;
            }
            if(ForkCombat&&!WaveWon(3))return 3;
            if(spineActive&&!WaveWon(4))return 4;
            return -1;
        }

        // All sockets lie on the authored walk surfaces. In the Spine the
        // leading edge advances as the knight breaks through each rank.
        Vector3 WaveCenter=>response switch{
            1=>At(-32,11),2=>At(32,11),3=>At(0,42),4=>At(0,volley<=1?72:76),_=>At(0,0)
        };
        Vector3 Extent=>response switch{
            1 or 2=>At(11.4f,15.35f),3=>At(16,6.35f),4=>At(5.4f,10),_=>At(13.8f,12.8f)
        };
        Vector3 Confine(Vector3 p)
        {
            var c=WaveCenter;var b=Extent;
            return At(Clamp(p.x,c.x-b.x,c.x+b.x),
                response==4?Clamp(p.z,SpineRear,SpineExit):Clamp(p.z,c.z-b.z,c.z+b.z));
        }

        static bool FreeReserve(Foe e)=>e.hp<=0&&e.spawn<=0&&!e.rig.gameObject.activeSelf;

        Foe ReserveFor(int kind)
        {
            Foe biter=null,spare=null;
            foreach(var e in swarm){
                if(!FreeReserve(e))continue;
                if(e.kind==kind)return e;
                if(e.kind==1)biter??=e;
                spare??=e;
            }
            return biter??(GuildRun?spare:null);
        }

        bool CanStageRank(int count)
        {
            foreach(var e in swarm)if(FreeReserve(e)&&--count==0)return true;
            return false;
        }

        // Reserve the signature roles first so even the smallest pack
        // delivers the threat shown at the portal. Extra slots add pressure.
        int GuildRole(int slot,int phase)
        {
            if(CampaignCrossing)return slot switch{
                0=>Bearer,1=>Bat,2=>Slime,3 when BonusFight=>run.variant==0?Slime:Bat,
                4 when volley==2=>2,_=>1
            };
            if(CampaignSpine)return slot switch{
                0=>Bearer,1 or 4=>Bat,2=>Slime,3 when volley==2=>2,
                5 when volley==3=>Bearer,_=>1
            };
            if(BonusFight){
                // Substitute pressure within the advertised budget. The Crown
                // gets two leapers or two bats. A mobile Lung drops its shields.
                if(EliteHunt)return slot switch{
                    0 or 1=>run.variant==0?Slime:Bat,2=>run.variant==0?Bat:Slime,4=>Bearer,_=>1
                };
                if(run.variant==1)return slot switch{2 or 7=>Slime,4=>Bat,_=>1};
            }
            if(EliteHunt)return slot switch{0=>Bat,1=>Slime,4=>Bearer,_=>1};
            // After the first proof, replace a biter with a complementary
            // specialist. Keep the same reinforcement and attack budgets.
            if(CampaignRun && profile.campaign.stage==2 && !BonusFight && slot==6)
                return response==1?Bearer:Slime;
            if(response==2)return slot switch{
                0 or 1=>Bearer,4 or 5=>Bat,2=>phase%2==0?Slime:1,
                3 when volley==1=>2,8=>Slime,_=>1
            };
            if(response==1)return slot switch{
                0 or 1=>Slime,2=>volley==1?2:Bat,3=>phase%2==0?Slime:1,
                4 when volley==2=>Bearer,8=>Bat,_=>1
            };
            if(volley==1)return slot switch{0 or 4=>Slime,1 when !run.initiation=>Bat,_=>1};
            return slot switch{0=>Bat,1 or 5=>Slime,2 when !run.initiation=>Bearer,_=>1};
        }

        Vector3 GuildApproach(int i,int phase)
        {
            // The Lung advances behind paired shields with bolts from the
            // next line. Orchard flanks leave the Crown's charge lane open.
            int row=i/2;
            float side=(i+phase)%2==0?1:-1;
            float front=pos.z<=WaveCenter.z?1:-1;
            if(response==2)return At(side*(row%2==0?3:7.5f),front*(4+2*row));
            return At(side*(row%2==0?9:6),front*(2+2.6f*row));
        }

        void QueueRank()
        {
            int next=volley+1;
            int count=GuildRun?GuildPackSize(next):(response switch{0=>next==1?7:10,3=>10,4=>13,_=>next==packCount?8:11})
                +run.corruption+(run.route!=0&&response is 1 or 2?2:0);
            // An overlapping rank can still own dying rigs. Retry without spending
            // the ordinal, seed or interlude until the entire new rank fits.
            if(GuildRun&&!CanStageRank(count))return;
            volley=next;fighting=0;offeredRank=false;
            var seed=new System.Random(unchecked(run.seed+response*2389+volley*6719+(BonusFight?4217:0)));
            int phase=seed.Next(9);
            float spin=seed.Next(360)*Deg2Rad;
            var c=WaveCenter;
            announce=1.18f+interlude;
            interlude=0;
            openingCount=namedCount=0;
            if(CampaignRun)
                foreach(var e in foes)
                    if(e.hp>0&&LocalDefender(e)&&(!IsGuardian(e)||volley==packCount))namedCount++;
            for(int i=0;i<count;i++){
                int role=(i+phase)%9;
                int kind;
                if(GuildRun){
                    int slot=response==2||response==0&&volley==1?i:(i+phase)%count;
                    kind=GuildRole(slot,phase);
                    if(CampaignRun&&!BonusFight&&response==1&&run.routeChoice==1&&kind==Bat)kind=1;
                }else{
                    kind=role switch{
                        0=>4,1=>5,2=>6,3=>response==1?5:response==2?6:1,
                        4=>response==4||response==3?4:5,5=>response==2?4:1,_=>1
                    };
                    // The outer pack sends a hammer across the front rank.
                    if(response>0&&volley!=packCount&&role==2&&i<9)kind=2;
                    if(response==0&&volley==1)kind=i==0||i==count-2?5:i==1&&!run.initiation?4:1;
                    if(response==0&&run.initiation&&kind==6)kind=1;
                }
                var add=ReserveFor(kind);
                if(add==null)continue;
                float turn=spin+i*PI*2/count;
                Vector3 local=response switch{
                    1 or 2 when GuildRun=>GuildApproach(i,phase),
                    3=>At((i%2==0?1:-1)*(10+i%4),Sin(turn)*5),
                    4=>At(-4.4f+8.8f*(i%6)/5,volley==1&&i%4==0?-7:6+i/6),
                    0 when volley==1=>At(-8+16f*i/(count-1),2+Abs(i-count*.5f)*1.05f),
                    _=>At(Cos(turn)*9.5f,Sin(turn)*(response==0?10:12))
                };
                var point=c+local;
                if((point-pos).sqrMagnitude<25)point=c-local;
                add.home=Confine(point);
                add.spawn=announce+.092f*(i%6);
                if(response==0&&volley==1&&i%2==0)add.spawn+=.74f;
                if(response>0&&kind==Bat)add.spawn+=.46f;
                openingCount++;
                if(GuildDriving)Expect(city.Walk(add.home)&&add.kind==kind,"guild approach and reserved role");
            }
            if(GuildDriving)Expect(openingCount==count&&packCount==GuildRanks,"full forecast rank staged");
            music.Cue("windup");
            if(testing||GuildDriving)Debug.Log($"QA wave {response}/{volley} queued {openingCount} corruption {run.corruption}");
        }

        void SpawnRanks(float dt)
        {
            var before=announce;
            announce-=dt;
            if(before>0&&announce<=0){
                music.Cue("slam");
                Kick(back,.052f,.06f,1.6f,.28f);
                if(response is 1 or 2&&volley==packCount){
                    var keeper=foes[response==1?5:8];
                    if(keeper.hp>0){
                        keeper.rig.gameObject.SetActive(true);
                        keeper.cooldown=.85f;
                        Emerge(keeper);
                    }
                }
            }
            survivors=0;
            foreach(var e in swarm){
                if(e.spawn>0){
                    e.spawn-=dt;
                    var socket=e.home+up*.16f;
                    fx.Fissure(socket,e.kind==Bat?frost:new Color(.88f,.35f,.15f),e.spawn);
                    if(e.spawn<=0){
                        e.Reset(GuildRun?GuildStrength:1);e.rig.gameObject.SetActive(true);
                        e.rig.transform.forward=(pos-e.home).normalized;
                        e.stagger=.28f;
                        e.cooldown=(e.kind==Bearer?.44f:.72f)+Abs(e.home.x%4)*.14f;
                        if(run.corruption>=3&&response!=0)e.cooldown*=.78f;
                        Emerge(e);
                    }
                }
                if(e.hp>0){e.p=Confine(e.p);survivors++;}
                else if(e.spawn>0)survivors++;
            }
        }

        bool VentThreat(float queued)=>ventLife>0&&!ventFlipped&&
            IsPerfectBlink(ventLife,queued,(ventMark-pos).sqrMagnitude,3.8f);

        void AnswerVent(float queued)
        {
            if(!VentThreat(queued))return;
            ventFlipped=true;
            music.Cue("secret");
        }

        // The Lung stamps its own defenders. A late Blink widens the blast.
        void Furnace(float dt)
        {
            if(ventLife<=0){
                ventRest-=dt;
                if(ventRest>0||guardianOwner!=null||shockOwner!=null||survivors<3)return;
                if(GuildRun&&(!CanCommit()||!ClearLanding(1.45f)))return;
                ventLife=1.45f;ventMark=pos;ventFlipped=false;
                music.Cue("press");
            }
            ventLife-=dt;
            var p=ventMark+up*.21f;
            WarnBlast(p,3.8f,ventLife);
            if(ventLife>0)return;
            ventRest=4.5f;
            float radius=ventFlipped?6.7f:3.8f;
            fx.Wave(p,radius,ventFlipped?aquaGlow:amber,.34f,.26f);
            fx.Spray(p,amber,42,11);music.Cue("slam");
            foreach(var e in swarm)
                if(e.hp>0&&(e.p-ventMark).sqrMagnitude<radius*radius)
                    Damage(e,96,amber,(e.p-ventMark).normalized*6,Strike.Finish,true);
            if(!ventFlipped&&(pos-ventMark).sqrMagnitude<14.44f)Wound(20,(pos-ventMark).normalized,"Furnace vent",hazard:true);
            if(testing||GuildDriving)Debug.Log("QA Lung vent reversed="+ventFlipped);
        }

        void TickWaves(float dt)
        {
            aftermath-=dt;
            if(impactReview)return;
            if(Initiation&&(!GuildRun||GuildZone==0)){FirstLesson(dt);return;}
            if(interlude>0)interlude=Max(0,interlude-dt);
            if(!InWave){
                response=NextResponse();
                if(!InWave)return;
                volley=0;ventRest=BonusFight&&response==2&&run.variant==1?1.8f:3;ventLife=0;
                packCount=GuildRun?GuildRanks:response switch{0=>2,3=>1,4=>3,_=>run.route==0?2:3};
                lastWaveKills=run.hiveKills;
                QueueRank();
                if(volley==0){response=-1;return;}
            }
            pos=Confine(pos);
            SpawnRanks(dt);
            if(response==2&&!(CampaignRun&&!BonusFight&&run.routeChoice==2))Furnace(dt);
            if(page!=Page.Run)return;
            TraceBoundary();
            if(announce>0)return;
            fighting+=dt;
            if(response==0)teachingTime+=dt;
            if(testing&&fighting>1.05f)Snap("Horde"+response+"-"+volley);
            if(testing&&response==2&&volley==2&&fighting>1.35f&&fighting<3.3f)
                Snap("LungAngle"+FloorToInt((fighting-1.35f)*3));
            if(fighting<1.1f||ventLife>0)return;
            if(survivors>0&&(response==0&&run.initiation||volley==packCount||survivors>2&&fighting<13||survivors>7))return;
            int room=response==4?6:response==3&&(!CampaignRun||BonusFight)?7:response;
            if(volley==packCount&&!RoomCleared(room))return;
            // Spend XP once per break. Reserve surplus for the next wave and
            // keep the final push to the Heart free of redundant drafts.
            bool terminal=volley==packCount&&(response==4||GuildRun&&run.depth==2);
            bool evolve=!CampaignRun&&!terminal&&!offeredRank&&run.experience>=NextLevel&&GrowthLevel<18;
            if(GuildRun&&!QuietRank)return;
            if(evolve){
                offeredRank=true;
                OfferEvolution();
                return;
            }
            if(volley<packCount){
                // Only a quiet court is resumable. On reload volley already
                // names the saved rank, so queue its successor exactly once.
                if(CampaignRun&&run.restRank!=volley){
                    run.restRank=volley;
                    Camp(checkpointIndex);
                    if(page!=Page.Run)return;
                }
                QueueRank();
                return;
            }
            run.waves|=1<<response;
            if(testing)Debug.Log($"QA clear {response} kills={run.hiveKills-lastWaveKills} growth={run.growth} hp={hp}");
            int cleared=response;
            response=-1;
            aftermath=2.6f;
            fx.Wave(pos+up*.12f,5,aquaGlow,.52f,.1f,inward:true);
            music.Cue("interact");
            if(CampaignCrossing){
                if(BonusFight)run.conduitWon=true;
                else{
                    Unseal(2);
                    Say("Shelter lies ahead. A red mender slips into the garden below.",6);
                    Camp(3);
                }
            }
            if(cleared==0&&!GuildRun){
                Camp(0);
                if(!found[0]&&!found[1])Say("Two currents open the Heart. Choose the Orchard or the Lung.",5);
            }
        }

        void TraceBoundary()
        {
            var c=WaveCenter;
            var r=Extent;
            float alpha=.12f+.08f*contraction;
            for(int sign=-1;sign<=1;sign+=2){
                var x=Confine(c+right*r.x*sign);
                var z=Confine(c+forward*r.z*sign);
                if(Abs(pos.x-x.x)<3)Edge(x,forward,r.z);
                if(Abs(pos.z-z.z)<3)Edge(z,right,r.x);
            }
            void Edge(Vector3 edge,Vector3 axis,float length){
                float nearest=Round(Dot(pos-edge,axis)/1.75f)*1.75f;
                for(int i=-2;i<=2;i++){
                    float step=nearest+i*1.75f;
                    if(Abs(step)<length)fx.Fissure(edge+axis*step+up*alpha,clay,.29f+.13f*Sin(clock*3+i));
                }
            }
        }
    }
}
