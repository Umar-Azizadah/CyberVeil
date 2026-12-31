using System;
using System.IO;
using UnityEngine;

namespace CyberVeil.Colossus
{
    internal sealed partial class ExpeditionStore
    {
        internal static void ShopSelfTest()
        {
            void Check(bool ok,string label)
            {
                if(!ok)throw new InvalidOperationException("Armory QA: "+label);
            }
            ExpeditionData First(int seed=5122)
            {
                var d=NewOrder(seed);
                d.campaign.stage=1;
                d.campaign.cash=5;
                Restock(d);
                return d;
            }

            // A mixed population. Some orders lost their first knight before income,
            // and some profiles have memories left by a previous order.
            for(int wing=1;wing<=2;wing++)
            for(int seed=0;seed<1000;seed++)
            {
                var d=NewOrder(seed);
                d.memories=seed%8;
                var c=d.campaign;
                if(seed%3!=0){
                    int lost=seed%3-1;
                    c.knights[lost].dead=true;
                    c.selected=1-lost;
                }
                c.stage=1;
                c.cash=5;
                Restock(d);
                var s=c.shop;
                string label=wing+"/"+seed;
                int relic=s.stock[0], rank=s.stock[1];
                Check(ValidShop(c) && rank<0 && relic==Pilgrimage.links[-rank-1] &&
                    Array.Exists(c.knights,k=>!k.dead && k.specialty==-rank-1) &&
                    s.prices[0]<=c.cash && s.prices[1]<=c.cash,"starter pair "+label);
                void Verify()
                {
                    Check(ValidShop(c),"unique prices and caps "+label);
                    foreach(int offer in c.shop.stock)if(offer>0){
                        Check(offer!=32 || (d.memories&4)!=0,"Touch "+label);
                        Check(offer!=64 || (d.memories&c.powers&1)!=0,"Roots "+label);
                        Check(offer!=128 || (d.memories&c.powers&2)!=0,"Iron "+label);
                        Check((offer&24)==0 || (c.owned&1)!=0 || (c.powers&2)!=0 || c.corruption>=2,
                            "mark source "+label);
                    }
                }
                Verify();
                Check(!Array.Exists(s.stock,i=>i==0),"four offers "+label);
                string before=JsonUtility.ToJson(s);
                c.shop=new ShopData();
                Restock(d);
                Check(before==JsonUtility.ToJson(c.shop),"same seed "+label);
                Check(ApplyTrade(d,Trade.Buy,relic) && ApplyTrade(d,Trade.Reserve,rank),"opening "+label);
                var saved=JsonUtility.FromJson<ShopData>(JsonUtility.ToJson(c.shop));
                Check(ApplyTrade(d,Trade.Reroll,0) && c.cash==0 && c.shop.stock[0]==0 &&
                    c.shop.stock[1]==rank && c.shop.reserved==rank,"reserved roll "+label);
                before=JsonUtility.ToJson(c.shop);
                c.shop=saved;
                c.cash=1;
                Check(ApplyTrade(d,Trade.Reroll,0) && JsonUtility.ToJson(c.shop)==before,"reload "+label);
                Verify();
                c.wing=wing;
                d.run=new ExpeditionRun();
                Check(SettleStage(d,ExpeditionOutcome.Death,"QA") && JsonUtility.ToJson(c.shop)==before &&
                    c.owned==relic && c.cash==0,"loss "+label);
                if(c.Extinct)continue;
                d.run=new ExpeditionRun{zone=wing,currents=1<<(wing-1),phase=ExpeditionPhase.Decision,cargo=5};
                Check(SettleStage(d,ExpeditionOutcome.Extract,"") && c.shop.visit==2 && c.shop.stock[0]==rank &&
                    c.shop.reserved==0 && c.shop.rolls==0 && c.cash==5,"carry "+label);
                Verify();
            }

            var test=First();
            var order=test.campaign;
            bool TradeNow(Trade action,int item=0)=>ApplyTrade(test,action,item);
            order.cash=0;
            Check(!TradeNow(Trade.Buy,1) && !TradeNow(Trade.Reroll) && order.cash==0,"no funds");
            order.shop.voucher=true;
            Check(TradeNow(Trade.Reroll) && !order.shop.voucher && order.cash==0 && order.shop.Fee==2,"voucher");
            order.cash=2;
            Check(TradeNow(Trade.Reroll) && order.cash==0 && !CanReroll(test),"two rolls");
            order.cash=100;
            foreach(int item in order.shop.stock)Check(TradeNow(Trade.Buy,item),"sell-through");
            Check(!TradeNow(Trade.Reroll) && !TradeNow(Trade.Buy),"sold out");

            test=First();
            order=test.campaign;
            order.knights[0].service=2;
            order.purchased=1;
            Check(TradeNow(Trade.Buy,-1) && order.Effective(0)==3 && (order.Effective(1)&3)==2,
                "specialty and veteran overlap");
            order.cash=100;
            order.owned=7;
            order.equipped=3;
            order.stage++;
            Restock(test);
            Check(!TradeNow(Trade.Equip,4) && TradeNow(Trade.Awaken,1) && !TradeNow(Trade.Awaken,2) &&
                TradeNow(Trade.Store,1) && TradeNow(Trade.Equip,4) && order.awakened==1 &&
                order.corruption==1 && !TradeNow(Trade.Socket),"full sockets and stored awakening");
            order.powers=3;
            Check(!TradeNow(Trade.Socket),"one circuit per visit");
            order.stage++;
            Restock(test);
            Check(TradeNow(Trade.Socket) && order.slots==3 && order.cash==95 && order.corruption==2 &&
                !TradeNow(Trade.Awaken,2) && TradeNow(Trade.Equip,1) && order.awakened==1,"third socket");
            order.corruption=4;
            order.stage++;
            order.purchased=4095;
            order.owned=255;
            Restock(test);
            Check(!TradeNow(Trade.Awaken,2) && TradeNow(Trade.Store,2) && TradeNow(Trade.Equip,16) &&
                !CanReroll(test) && Array.TrueForAll(order.shop.stock,i=>i==0),"corruption and catalog caps");

            // Exercise the production command and save boundary in isolation.
            string root=Path.Combine(Path.GetTempPath(),"CyberVeil-Armory-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var store=new ExpeditionStore(root);
                var live=First();
                Check(store.StartCampaign(ref live,false),"save fixture");
                int rev=live.revision;
                store.writeProbe=after=>{if(!after)throw new IOException("disk full");};
                Check(!store.TryTrade(ref live,rev,Trade.Buy,1) && live.campaign.cash==5 &&
                    store.LoadCampaign().campaign.owned==0,"rollback");
                store.writeProbe=null;
                Check(store.TryTrade(ref live,rev,Trade.Buy,1) && !store.TryTrade(ref live,rev,Trade.Buy,1) &&
                    !store.TryTrade(ref live,rev,Trade.Reserve,-1),"stale click");
                Check(store.TryTrade(ref live,live.revision,Trade.Awaken,1) &&
                    store.TryTrade(ref live,live.revision,Trade.Reserve,-1),"awaken and reserve");
                live=store.LoadCampaign();
                Check(live.campaign.cash==1 && live.campaign.shop.reserved==-1 && live.campaign.shop.darkened &&
                    store.Launch(ref live,1) && live.run.relics==1 && live.run.awakened==1 &&
                    live.run.corruption==1 && !store.TryTrade(ref live,live.revision,Trade.Store,1),"locked projection");
            }
            finally { Directory.Delete(root,true); }
        }
    }
}
