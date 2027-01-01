using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // A first visit uses the actual Nave sentries. Their normal save IDs
        // also handle the case where the player leaves halfway through.
        bool Initiation=>run!=null&&run.initiation&&(CampaignRun ? GuildZone==0&&!run.lessonDone : run.drafts==0&&!run.pending);
        Vector3? memorialOrigin;
        bool pairAwake,offeredRank,spentSurge;
        float welcomeRest,interlude,teachingTime;
        bool WaitingForLesson(Foe e)=>Initiation&&e.room==0&&e!=foes[0]&&!pairAwake;

        void PrepareLesson()
        {
            pairAwake=offeredRank=spentSurge=false;
            welcomeRest=interlude=teachingTime=0;
            var memory=city.shrines[4];
            memorialOrigin??=memory.position;
            memory.position=Initiation?city.Surface(At(1.65f,-27.7f)):memorialOrigin.Value;
            foes[0].home=Initiation?At(0,-9):At(-2,-1);
            foes[1].home=Initiation?At(-2.45f,2):At(3,1);
            foes[2].home=Initiation?At(2.45f,2):At(0,6);
        }
        void FirstLesson(float dt)
        {
            // A pilgrim who has chosen the long aqueduct route may approach
            // a wing from behind. Give them their equipment at its entrance.
            if(!CampaignRun&&(Abs(pos.x)>47||pos.z< -39)){
                for(int i=1;i<=2;i++)if(foes[i].hp>0)foes[i].rig.gameObject.SetActive(true);
                OfferRelics();
                return;
            }
            pos.z=Min(pos.z,10);
            if(pos.z>=-12)pos.x=Clamp(pos.x,-10,10);
            if(foes[0].hp>0){
                pos.z=Min(pos.z,-5);
                return;
            }
            welcomeRest+=dt;
            if(!pairAwake){
                pos.z=Min(pos.z,0);
                if(welcomeRest<.75f)return;
                pairAwake=true;
                welcomeRest=0;
                for(int i=1;i<=2;i++){
                    var e=foes[i];
                    if(e.hp<=0)continue;
                    e.cooldown=1;
                    e.rig.gameObject.SetActive(true);
                    Emerge(e);
                }
                music.Cue("windup");
                if(testing)Debug.Log("QA sentries awaken");
            }
            if(!RoomCleared(0)){
                welcomeRest=0;
                return;
            }
            if(welcomeRest<.85f)return;
            if(CampaignRun){
                if(!QuietRank)return;
                run.lessonDone=true;
                profile.inducted=true;
                Camp(0);
                return;
            }
            if(testing)Debug.Log($"QA first relic after {hitCount} axe impacts, {perfectBlinks} perfect blinks");
            OfferRelics();
        }
        string LessonPrompt()
        {
            if(Initiation){
                if(pos.z< -21&&!engaged)return Key("WASD   Move     ·     Mouse   Look","Left stick   Move     ·     Right stick   Look");
                if(foes[0].wind>0&&hitCount==0)return Key("Space    Blink as it lunges","A    Blink as it lunges");
                if(foes[0].hp>0&&hitCount==0)return Key("Hold left click    Chain axe strikes","Hold X    Chain axe strikes");
                if(!RoomCleared(0)&&perfectBlinks==0)
                    return Key("Space    Blink on the enemy’s gold flash","A    Blink on the enemy’s gold flash");
                if(pairAwake&&!RoomCleared(0))return charge>0?"Release on gold":Key("Hold right click    Charge","Hold RT    Charge");
                return "";
            }
            if(GuildRun&&GuildZone is 1 or 2&&!InWave&&!engaged&&(GuildLesson||WaveWon(GuildZone)))return Task();
            if(GuildRun&&InWave&&volley==1&&fighting<5&&ventLife<=0&&guardianOwner==null){
                if(EliteHunt)return Key("Space    Blink through the Crown’s charge","A    Blink through the Crown’s charge");
                if(GuildZone==2&&BonusFight&&run.variant==1)return Key("Space    Turn the vent as it erupts","A    Turn the vent as it erupts");
                if(GuildZone==2&&ShieldInReach())return BreakShieldPrompt();
            }
            if(!run.initiation||awakeBoss||finished||arrival>0||pressure>=0||guardianOwner!=null||ventLife>0)return "";
            if(gauge>=100&&!spentSurge&&engaged)
                return Key("X    Surge to heal and strike faster","B    Surge to heal and strike faster");
            if(response==0&&volley==1&&teachingTime<5&&perfectBlinks==0)
                return Key("Space    Blink through a lunge","A    Blink through a lunge");
            if(response==0&&volley==2&&fighting<4)
                return Key("Hold right click    Release on gold to split the floor","Hold RT    Release on gold to split the floor");
            if(InWave&&run.route==0&&volley==1&&fighting<5&&ShieldInReach())return BreakShieldPrompt();
            if(!GuildRun&&!InWave&&!engaged&&notice<=0&&WaveWon(0)&&district==1&&run.route==0)
                return Key("Tab    Locate the two shrines","View    Locate the two shrines");
            return "";
        }

        bool ShieldInReach()
        {
            foreach(var e in swarm)
                if(e.kind==Bearer&&Available(e)&&(e.p-pos).sqrMagnitude<10*10)return true;
            return false;
        }
        string BreakShieldPrompt()=>Key("Right click    Break the shield","RT    Break the shield");
    }
}
