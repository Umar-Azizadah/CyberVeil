using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;
using ButtonId = UnityEngine.InputSystem.LowLevel.GamepadButton;

namespace CyberVeil.Colossus
{
    // The order walkthrough uses normal UI and scene transitions. Only steering
    // and combat intents are automated. All assertions read committed saves.
    internal sealed partial class GuildProbe
    {
        internal static bool Driving { get; private set; }
        internal static bool Idle { get; private set; }
        internal static int FallAt { get; private set; }
        const ButtonId Accept=ButtonId.South, Back=ButtonId.East, Other=ButtonId.West,
            Extra=ButtonId.North, Right=ButtonId.DpadRight;
        HollowNave home;
        string stopAt;

        static IEnumerator Delay(float seconds)
        {
            float end=Time.unscaledTime+seconds;
            do {yield return null;}while(Time.unscaledTime<end);
        }

        IEnumerator Press(ButtonId input=Accept)
        {
            Button(input);
            yield return null;
            Release();
            yield return null;
            yield return Delay(.16f);
        }

        IEnumerator AtCourt()
        {
            while(!(home=FindAnyObjectByType<HollowNave>())||home.Loading)yield return null;
            yield return Delay(.7f);
            Owners(false);
            int living=CampaignRead().campaign.Living;
            int Count<T>() where T:Object => FindObjectsByType<T>().Length;
            Check(Count<HollowNave>()==1 && Count<GuildTravel>()==1 && Count<VeilAudio>()==1 &&
                  Count<Pilgrimage>()==0 && Count<BodyRig>()==living && Count<GuildProbe>()==1 &&
                  Count<Systems.SceneProgressManager>()==0 && Count<Systems.VeilRunManager>()==0 &&
                  Count<Player.PlayerStatsUpgradeManager>()==0,"stale owners or missing knights");
            Debug.Log($"CV M6 court living={living} objects={Count<GameObject>()} audio={Count<AudioSource>()} allocated={Profiler.GetTotalAllocatedMemoryLong()}");
            Capture("Court"+living);
        }

        IEnumerator Facility(int site,string name)
        {
            Step("open "+name);
            Check(home.Panel=="None","blocked facility");
            for(int i=0;i<4&&home.FocusedFacility!=site;i++)yield return Press(Right);
            yield return Press();
            Check(home.Panel==name,"expected "+name);
            Capture(name);
        }

        IEnumerator Deploy(int zone,bool risk=false,int lose=0,bool forfeit=false)
        {
            var before=CampaignRead();
            var c=before.campaign;
            var k=c.knights[c.selected];
            FallAt=lose;
            Idle=forfeit;
            yield return Facility(0,"Portal");
            if(zone==2&&c.wing==0)yield return Press(Right);
            yield return Press();
            Step("depart for "+zone);
            if(home && !home.Loading){
                Check(home.GetComponent<GuildTravel>().Error.Length==0,"portal failure");
                yield return Press();
            }
            Check(!home || home.Loading,"deployment did not start");
            while(home)yield return null;
            var launch=CampaignRead().run;
            Check(launch.knightId==k.id && launch.zone==zone && launch.relics==c.equipped &&
                  launch.growth==c.Effective(c.selected) && launch.corruption==c.corruption &&
                  launch.role==k.specialty && launch.support==c.SupportRole &&
                  (before.run!=null || launch.hp==((c.equipped&32)!=0?85:100)),"launch projection");
            string carry="",state="";
            int photo=0;
            float report=0;
            var seen=new System.Collections.Generic.HashSet<string>();
            while(true)
            {
                yield return null;
                var game=FindAnyObjectByType<Pilgrimage>();
                if(!game || game.Transferring){
                    if(FindAnyObjectByType<HollowNave>())break;
                    continue;
                }
                if(game.GuildPage=="Title")continue;
                if(state!=game.GuildPage){
                    state=game.GuildPage;
                    Step(game.FightState);
                    if(state=="Arrival" && carry.Length>0){
                        Check(carry==game.Carry,"lost carry");
                        carry="";
                    }
                    if(state=="Run")Owners(true);
                }
                Check(state!="Evolve"&&state!="Draft","field choice");
                if(state=="Run"){
                    Check(game.FrontierValid,"Heart isolation");
                    if(Time.unscaledTime>report){
                        Debug.Log("CV M7 "+game.FightState+" "+game.CampaignMoment);
                        report=Time.unscaledTime+6;
                    }
                    string moment=game.CampaignMoment;
                    if(moment!="" && seen.Add(moment)){
                        if(moment=="Front")Check(seen.Contains("Skyline"),"front before skyline");
                        if(moment=="Recall")Check(game.CorrectRecall,"wrong remembered wing");
                        Capture(moment+zone);
                    }
                    if(stopAt=="M7RiskEast" && zone==1 && game.GuildPage=="Run" && seen.Add("Reference")){
                        yield return Press(ButtonId.Select);
                        Check(game.GuildPage=="Map","route input");
                        yield return Delay(.3f);
                        Capture("Overview");
                        yield return Press(ButtonId.Select);
                        yield return Press(ButtonId.Start);
                        Check(game.GuildPage=="Pause","pause input");
                        yield return Delay(.3f);
                        Capture("Paused");
                        yield return Press(ButtonId.Select);
                        Capture("Controls");
                        yield return Press(ButtonId.Select);
                        yield return Press();
                        Check(game.GuildPage=="Run","resume input");
                    }
                    if(stopAt=="M7RiskSpine" && zone==4 && game.RankNumber==2){
                        Check(CampaignRead().run.restRank==1,"missing patrol checkpoint");
                        yield break;
                    }
                    if(stopAt=="M7Altar" && moment=="Altar"){
                        Check(CampaignRead().run.checkpoint==5,"altar not committed");
                        yield break;
                    }
                    if(forfeit){yield return Delay(.35f);yield return Press(ButtonId.Start);}
                    else if(game.Dense&&photo!=game.Depth*10+game.RankNumber){
                        photo=game.Depth*10+game.RankNumber;
                        Capture("Wave"+zone+photo);
                    }
                    continue;
                }
                if(state=="Arrival"){
                    if(stopAt=="OrderEntry" && game.Depth==2){
                        Check(CampaignRead().run.depth==2,"entry not committed");
                        yield break;
                    }
                    continue;
                }
                if(state=="Pause"){
                    if(Application.isEditor && !forfeit){
                        Debug.Log("CV M6 resume after Editor focus change");
                        yield return Press();
                        continue;
                    }
                    Check(forfeit,"unexpected pause");
                    yield return Press(game.Confirming?Accept:Other);
                    continue;
                }
                yield return Delay(.78f);
                if(state=="Dead"){
                    Check(lose==game.Depth,"unexpected casualty");
                    Capture("Fallen"+lose);
                    yield return Press();
                    continue;
                }
                if(state=="Triage"){
                    Capture("Triage");
                    Check(Treatment!=0,"unexpected keeper");
                    yield return Press(Treatment==1?Extra:Back);
                    continue;
                }
                if(state=="Choice"){
                    Capture("Choice");
                    yield return Press(saveGod?Extra:Back);
                    continue;
                }
                if(state=="End"){
                    Check(CampaignRead().campaign.Complete,"ending not saved");
                    if(stopAt=="M7Coda")yield break;
                    yield return WatchEnding();
                    continue;
                }
                Check(state=="Decision","unknown screen "+state);
                Check(CampaignRead().run.phase==ExpeditionPhase.Decision,"unsaved decision");
                Capture("Decide"+zone+game.Depth);
                if(stopAt=="OrderDecision"&&game.Depth==1 || stopAt=="OrderFinal"&&game.Depth==2)yield break;
                if(stopAt=="M7RiskCrossing" && zone==3 && game.Depth==1){
                    var checkpoint=CampaignRead().run;
                    Check(checkpoint.cargo==5 && checkpoint.garden==Treatment,"crossing save");
                    yield break;
                }
                if(risk&&game.Depth==1){
                    carry=game.Carry;
                    yield return Press(Other);
                }else yield return Press();
            }
            Idle=false;
            FallAt=0;
            yield return AtCourt();
            var after=CampaignRead();
            var next=after.campaign;
            var r=after.result;
            bool death=lose!=0||forfeit;
            if(zone==5 && !death){
                Check(next.cash==c.cash && next.shop.visit==5 && after.clears==before.clears+1 &&
                    r.runId==launch.id && next.ending==(saveGod?1:2),"final credit");
                CheckEnding();
                yield break;
            }
            int reward=death?0:!risk?5:(zone==1?9:8)+(c.salvage?1:0);
            if(death){
                // Losing the lead retires only that owner's offer, without generating new stock.
                if(c.shop.reserved==c.shop.stock[c.selected])c.shop.reserved=0;
                c.shop.stock[c.selected]=c.shop.prices[c.selected]=0;
                Check(JsonUtility.ToJson(c.shop)==JsonUtility.ToJson(next.shop)&&next.Effective(c.selected)==0,
                    "defeat changed another offer or retained the lost knight's techniques");
            }
            for(int i=0;i<c.knights.Length;i++)
                if(!death || i!=c.selected)Check(c.Effective(i)==next.Effective(i),"changed survivor technique");
            Check(home.Panel=="Result" && after.run==null && !r.acknowledged && r.runId==launch.id &&
                r.knightId==k.id && next.knights[c.selected].dead==death && next.stage==c.stage+(death?0:1) &&
                r.banked==reward && r.lost==(lose==2?5:0) && next.cash==c.cash+reward &&
                next.powers==(zone>=1&&zone<=2&&!death?c.powers|zone:c.powers) && next.owned==c.owned &&
                next.equipped==c.equipped && next.awakened==c.awakened && next.corruption==c.corruption &&
                next.shop.visit==next.stage,
                "bad settlement "+JsonUtility.ToJson(r));
            Debug.Log($"CV M6 receipt {r.runId} zone={zone} {r.outcome} banked={reward} lost={r.lost} cash={next.cash} living={next.Living}");
            Capture("Receipt"+zone+lose);
            if(stopAt=="OrderReceipt")yield break;
            yield return Press();
            Check(CampaignRead().result.acknowledged,"acknowledge");
            yield return Delay(1);
            if(next.keeperPending){
                Check(home.Panel=="Keeper","missing keeper");
                Capture("Keeper");
                if(stopAt=="M7RiskGift")yield break;
                yield return Press(decline?Other:Accept);
                var resolved=CampaignRead().campaign;
                Check(!resolved.keeperPending && resolved.garden==(decline?0:2) &&
                    resolved.corruption==c.corruption+(decline?0:1),"keeper resolution");
            }
            Capture("Order"+next.Living);
            yield return null;
        }

        IEnumerator RunLoop(string mode)
        {
            Driving=true;
            pad=InputSystem.AddDevice<Gamepad>();
            if(!Application.isEditor){QualitySettings.vSyncCount=0;Application.targetFrameRate=100;}
            Treatment=FallAt=0;
            Detours=Idle=false;
            if(mode.StartsWith("M7")){
                yield return CampaignWalk(mode);
                Debug.Log("CV M7 PASS "+mode);
                yield break;
            }
            yield return AtCourt();
            string original=CampaignRead().campaign.id;
            if(mode=="OrderSeries"){
                // Repeated owner teardown in a single process. Spend neither
                // money nor lives outside the QA slot, including on a retry.
                for(int i=0;i<3;i++){
                    yield return Deploy(0,false,0,true);
                    yield return Deploy(0,false,0,true);
                    Check(home.Panel=="Summary","last knight");
                    yield return Press();
                    yield return Press();
                    yield return AtCourt();
                    Check(CampaignRead().campaign.Living==2,"missing new roster");
                }
            }else if(mode=="OrderFunds"){
                yield return Deploy(0);
                yield return Deploy(1,false,0,true);
                Check(CampaignRead().campaign.selected==1,"Firstborn forfeit");
                yield return Deploy(1,false,0,true);
                var lost=CampaignRead().campaign;
                Check(home.Panel=="Summary" && lost.Extinct && lost.cash==5,"last chance shop");
            }else if(mode=="OrderReview"){
                var last=CampaignRead();
                Check(home.Panel=="Result" && !last.result.acknowledged && last.result.banked==9 &&
                    last.campaign.stage==2 && last.campaign.cash==11,"pending receipt");
                yield return Press();
                yield return Press(ButtonId.Start);
                yield return Press(Extra);
                Check(home.Panel=="Result","no archived receipt");
                yield return Press();
                yield return Press(Back);
                yield return Facility(3,"Armory");
                yield return Press(Other);
                int offer=last.campaign.shop.stock[0];
                Check(offer<0 && ExpeditionStore.Owner(offer)==0 && CampaignRead().campaign.shop.reserved==offer,"second shop reserve");
                Capture("NamedReserve");
                yield return Press();
                var order=CampaignRead().campaign;
                Check(order.cash==9 && order.shop.reserved==0 && order.Effective(1)==0 &&
                    order.Effective(0)==1<<(2*ExpeditionStore.Line(offer)),"named technique after receipt");
                yield return Press(Back);
                yield return Facility(0,"Portal");
            }else if(mode=="OrderExtinct"){
                yield return Deploy(0,false,1);
                Check(CampaignRead().campaign.selected==1,"successor");
                yield return Facility(2,"Muster");
                yield return Press(Right);
                Capture("Memorial");
                yield return Press(Back);
                yield return Deploy(0,false,0,true);
                Check(home.Panel=="Summary"&&CampaignRead().campaign.Extinct,"order survives");
                Capture("Extinction");
                yield return Press();
                Check(home.Panel=="Restart","no confirmation");
                yield return Press();
                yield return AtCourt();
                var fresh=CampaignRead().campaign;
                Check(fresh.id!=original&&fresh.Living==2&&fresh.stage==0&&fresh.cash==0,"restart");
            }else{
                if(CampaignRead().campaign.stage==0)yield return Deploy(0);
                if(mode=="OrderRecruit"){
                    yield return Facility(2,"Muster");
                    yield return Press(Extra);
                    Check(home.Panel=="Recruit","no hire confirmation");
                    Capture("Recruit");
                    yield return Press();
                    yield return Press();
                    yield return AtCourt();
                    var roster=CampaignRead().campaign;
                    Check(roster.Living==3&&roster.cash==0&&roster.selected==2,"hire");
                    Check(roster.knights[2].specialty==2&&ExpeditionStore.Owner(roster.shop.stock[2])==2,"Riftbinder stock");
                    yield return Deploy(1);
                    yield return Facility(2,"Muster");
                    yield return Press(Extra);
                    Check(home.Panel=="Recruit","missing fourth knight");
                    yield return Press();
                    yield return Press();
                    yield return AtCourt();
                    var full=CampaignRead().campaign;
                    Check(full.Living==4&&full.selected==3&&full.knights[3].specialty==3&&full.cash==0,"Ascendant hire");
                    for(int i=0;i<4;i++)Check(full.shop.stock[i]<0&&ExpeditionStore.Owner(full.shop.stock[i])==i,"owner coverage");
                    yield return Facility(3,"Armory");
                    Capture("FullRack");
                    yield return Press(Back);
                    yield return Facility(0,"Portal");
                    yield return Press(Other);
                    Check(CampaignRead().campaign.support!=full.support,"support switch");
                    yield return Press(Back);
                    yield return Press(ButtonId.Start);
                    yield return Press(ButtonId.Select);
                    Check(home.Panel=="Restart","retirement warning");
                    yield return Press();
                    Check(CampaignRead().campaign.id!=original,"retirement");
                }else{
                    if(CampaignRead().campaign.owned==0){
                        yield return Facility(3,"Armory");
                        var offers=CampaignRead().campaign;
                        int slot=System.Array.FindIndex(offers.shop.stock,relic=>relic>0&&ExpeditionStore.Price(relic)==3);
                        Check(slot>=4,"fixture requires an ordinary shared relic");
                        int item=offers.shop.stock[slot];
                        for(int i=0;i<offers.Living+slot-4;i++)yield return Press(Right);
                        yield return Press();
                        Check(CampaignRead().campaign.equipped==item,"relic purchase");
                        Capture("SharedRelic");
                        if(mode=="OrderLung"){
                            yield return Press(Extra);
                            yield return Press(ButtonId.DpadDown);
                            yield return Press(Other);
                            Capture("Awaken");
                            yield return Press();
                            var dark=CampaignRead().campaign;
                            Check(dark.awakened==item&&dark.corruption==1&&dark.cash==1&&dark.shop.rolls==1,"awaken");
                        }
                        yield return Press(Back);
                        yield return Facility(1,"Knight");
                        yield return Press(Right);
                        Capture("Veylith");
                        yield return Press(Back);
                    }
                    var stock=CampaignRead().campaign;
                    Check(stock.shop.reserved==0 && stock.equipped!=0 && stock.owned==stock.equipped &&
                        stock.cash==(mode=="OrderLung"?1:2),"shop persistence");
                    if(mode=="OrderDecision"||mode=="OrderEntry"||mode=="OrderFinal"||mode=="OrderReceipt"){
                        var saved=CampaignRead().run;
                        if(mode!="OrderDecision")Check(saved!=null && saved.cargo==5+(mode=="OrderReceipt"?4:0) &&
                            saved.phase==(mode=="OrderFinal"?ExpeditionPhase.Entry:ExpeditionPhase.Decision) &&
                            saved.depth==(mode=="OrderEntry"?1:2),"wrong checkpoint");
                        stopAt=mode;
                        yield return Deploy(1,true);
                        var boundary=CampaignRead();
                        Check(mode=="OrderDecision"?boundary.run?.phase==ExpeditionPhase.Decision&&boundary.run.depth==1:
                            mode=="OrderEntry"?boundary.run?.phase==ExpeditionPhase.Entry&&boundary.run.depth==2:
                            mode=="OrderFinal"?boundary.run?.phase==ExpeditionPhase.Decision&&boundary.run.depth==2:
                            boundary.run==null&&!boundary.result.acknowledged,"boundary not reached");
                        Debug.Log("CV M6 PASS "+mode);
                        yield break;
                    }
                    if(mode=="OrderLoss")yield return Deploy(1,true,2);
                    if(mode!="OrderShop"){
                        yield return Deploy(mode=="OrderLung"?2:1,mode=="OrderCrown"||mode=="OrderLung");
                        var newVisit=CampaignRead().campaign;
                        Check(newVisit.shop.visit==2&&newVisit.owned==stock.owned,"lost guild relic");
                        yield return Facility(3,"Armory");
                        Capture("SecondShop");
                        yield return Press(Back);
                        yield return Facility(0,"Portal");
                        Check(CampaignRead().run==null,"unexpected departure");
                    }
                }
            }
            Debug.Log("CV M6 PASS "+mode);
        }
    }
}
