using System;
using System.Collections;
using UnityEngine;
using ButtonId = UnityEngine.InputSystem.LowLevel.GamepadButton;

namespace CyberVeil.Colossus
{
    internal sealed partial class GuildProbe
    {
        internal static int Treatment { get; private set; }
        internal static bool Detours { get; private set; }
        bool saveGod,decline;

        IEnumerator WatchEnding()
        {
            // The coda advances on capped frame deltas. A slow first frame
            // after a cold launch can consume a wall-clock delay before input opens.
            Step("await ending input");
            var game=FindAnyObjectByType<Pilgrimage>();
            while(game && game.GuildPage=="End" && !game.EndingReady)yield return null;
            Check(game && game.EndingReady,"lost coda");
            Capture("Coda"+CampaignRead().campaign.ending);
            yield return null;
            yield return Press();
        }

        void CheckEnding()
        {
            var d=CampaignRead();
            var c=d.campaign;
            Check(home.Panel=="Summary" && d.run==null && c.Complete && c.ending!=0 &&
                d.result.outcome==ExpeditionOutcome.Victory && d.result.acknowledged &&
                (d.endings&c.ending)!=0,"missing victory");
            Capture("Victory"+c.ending);
            Debug.Log($"CV M7 victory ending={c.ending} clears={d.clears} memories={d.memories} corruption={c.corruption}");
        }

        IEnumerator Invest(int visit)
        {
            yield return Facility(3,"Armory");
            var c=CampaignRead().campaign;
            if(visit<=2){
                int index=Array.FindIndex(c.shop.stock,item=>item>0 && item!=32);
                Check(index>=4,"no guild relic");
                int relic=c.shop.stock[index];
                // The card rack collapses empty and fallen owner stations.
                for(int i=0;i<c.Living+index-4;i++)yield return Press(Right);
                yield return Press();
                yield return Press(ButtonId.DpadDown);
                yield return Press(Other);
                yield return Press();
                var purchase=CampaignRead().campaign;
                Check(purchase.equipped==(c.equipped|relic)&&purchase.awakened==(c.awakened|relic)&&
                    purchase.cash==c.cash-ExpeditionStore.Price(relic),"relic or circuit cost");
            }else if(visit==3){
                yield return Press(ButtonId.LeftShoulder);
                Capture("Socket");
                yield return Press();
            }else if(visit==4){
                Check(c.shop.voucher,"missing voucher");
                Capture("Voucher");
                yield return Press(Extra);
                var rolled=CampaignRead().campaign;
                Check(!rolled.shop.voucher && rolled.cash==c.cash && rolled.shop.Fee==2,"voucher fee");
            }else{
                yield return Press(Other);
                Check(CampaignRead().campaign.shop.reserved==0,"final visit allowed reservation");
                Capture("FinalShop");
            }
            var current=CampaignRead().campaign;
            Check(current.corruption==Math.Min(visit,decline?3:4),"wrong circuit count "+current.corruption);
            yield return Press(Back);
        }

        IEnumerator CampaignWalk(string mode)
        {
            bool risk=mode.Contains("Risk") || mode=="M7Altar";
            bool east=mode.Contains("East");
            Detours=risk;
            decline=mode.Contains("Decline");
            Treatment=risk?2:east?1:0;
            saveGod=!east;
            stopAt=mode;
            if(mode=="M7Resume"){
                Pilgrimage game;
                while(!(game=FindAnyObjectByType<Pilgrimage>()) || game.GuildPage!="End")yield return null;
                int clears=CampaignRead().clears;
                yield return WatchEnding();
                yield return AtCourt();
                CheckEnding();
                Check(CampaignRead().clears==clears,"duplicate ending");
                yield break;
            }
            yield return AtCourt();
            if(mode=="M7Restart"){
                CheckEnding();
                var old=CampaignRead();
                yield return Press();
                yield return Press();
                yield return AtCourt();
                var fresh=CampaignRead();
                Check(fresh.endings==old.endings && fresh.memories==old.memories && fresh.inducted &&
                    fresh.campaign.id!=old.campaign.id && fresh.campaign.stage==0 && fresh.campaign.cash==0 &&
                    fresh.campaign.powers==0 && fresh.campaign.corruption==0 && fresh.campaign.owned==0 &&
                    fresh.campaign.Living==2&&fresh.campaign.Effective(0)==0&&fresh.campaign.Effective(1)==0&&
                    !fresh.campaign.salvage&&!fresh.campaign.forge&&fresh.campaign.slots==2,"restart");
                yield break;
            }
            int start=CampaignRead().campaign.stage;
            if(mode=="M7RiskSpine"){
                var pending=CampaignRead().campaign;
                Check(home.Panel=="Keeper" && pending.keeperPending && pending.shop.voucher,"pending gift on reload");
                yield return Press();
                yield return Invest(4);
            }
            while(CampaignRead().campaign.stage<5){
                var c=CampaignRead().campaign;
                int zone=c.stage==1 && east?2:c.NextZone;
                yield return Deploy(zone,risk && zone>=1 && zone<=3);
                if(zone==3 && (mode=="M7RiskCrossing" || mode=="M7RiskGift") ||
                   zone==4 && mode=="M7RiskSpine"){
                    var saved=CampaignRead();
                    Check(mode=="M7RiskCrossing"?saved.run?.phase==ExpeditionPhase.Decision:
                        mode=="M7RiskGift"?saved.campaign.keeperPending:saved.run?.restRank==1,"cold boundary");
                    yield break;
                }
                int visit=c.stage+1;
                if(risk)yield return Invest(visit);
                if(visit==4)Check(CampaignRead().campaign.garden==(decline?0:Treatment),"keeper");
            }
            var d=CampaignRead();
            if(start==0){
                int remaining=risk?35-ExpeditionStore.SocketPrice:25;
                for(int bit=1;bit<=512;bit<<=1)
                    if((d.campaign.owned&bit)!=0)remaining-=ExpeditionStore.Price(bit);
                Check(d.campaign.cash==remaining,"campaign budget "+d.campaign.cash);
                Check(!risk || d.memories==7,"detours "+d.memories);
            }
            Debug.Log($"CV M7 frontier wing={d.campaign.wing} keeper={d.campaign.garden} cash={d.campaign.cash} memories={d.memories}");
            if(mode.Contains("Front"))yield break;
            if(mode=="M7Loss"){
                yield return Deploy(5,false,1);
                yield return Deploy(5,false,1);
                Check(CampaignRead().campaign.Extinct && home.Panel=="Summary","last life");
                yield break;
            }
            yield return Deploy(5);
        }
    }
}
