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

            for(int seed=0;seed<1000;seed++){
                var d=First(seed);
                var c=d.campaign;
                var s=c.shop;
                Check(Valid(d)&&s.stock[0]<0&&s.stock[1]<0&&s.stock[4]>0&&s.stock[5]>0,"first inventory");
                Check(JsonUtility.ToJson(s)==JsonUtility.ToJson(First(seed).campaign.shop),"seed");
                int baseItem=s.stock[1],line=Line(baseItem);
                Check(!ApplyTrade(d,Trade.Alternate,baseItem)&&ApplyTrade(d,Trade.Buy,baseItem),"base");
                Check(c.cash==3&&c.Effective(0)==0&&Technique(c,1,line)==1,"owner isolation");
                Check(!ApplyTrade(d,Trade.Buy,baseItem)&&ApplyTrade(d,Trade.Reroll,0)&&s.stock[1]==0,"no refill");
                c.wing=1;
                c.stage=2;c.powers=d.learned=1;c.cash+=5;
                Restock(d);
                int held=s.stock[0];
                Check(Valid(d)&&ApplyTrade(d,Trade.Reserve,held)&&ApplyTrade(d,Trade.Reroll,0)&&s.stock[0]==held,"hold");
                c.stage=3;c.powers=d.learned=3;c.cash+=5;
                Restock(d);
                Check(s.stock[0]==held&&s.reserved==0&&Valid(d),"reservation persistence");
                Check(ApplyTrade(d,Trade.Socket,0)&&c.slots==3&&ApplyTrade(d,Trade.Buy,s.stock[4])&&
                    !ApplyTrade(d,Trade.Awaken,c.equipped),"circuit limit");
            }
            var sample=First();
            var order=sample.campaign;
            order.cash=100;
            Check(ApplyTrade(sample,Trade.Salvage,0)&&ApplyTrade(sample,Trade.Forge,0)&&
                !ApplyTrade(sample,Trade.Forge,0)&&order.shop.Fee==0,"facility ownership");
            // Different owners can specialize the same move independently.
            for(int i=0;i<2;i++){
                int item=-3-6*i;
                Put(order.shop,i,item);
                Check(ApplyTrade(sample,Trade.Buy,item),"moon");
                Put(order.shop,i,item);
                Check(ApplyTrade(sample,i==0?Trade.Buy:Trade.Alternate,item),"evolve");
            }
            Check(Technique(order,0,2)==2&&Technique(order,1,2)==3,"separate paths");
            // Exercise the production command and save boundary in isolation.
            string root=Path.Combine(Path.GetTempPath(),"CyberVeil-Armory-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var store=new ExpeditionStore(root);
                var live=First();
                Check(store.StartCampaign(ref live,false),"save fixture");
                int rev=live.revision;
                int item=live.campaign.shop.stock[4];
                store.writeProbe=after=>{if(!after)throw new IOException("disk full");};
                Check(!store.TryTrade(ref live,rev,Trade.Buy,item) && live.campaign.cash==5 &&
                    store.LoadCampaign().campaign.owned==0,"rollback");
                store.writeProbe=null;
                Check(store.TryTrade(ref live,rev,Trade.Buy,item)&&!store.TryTrade(ref live,rev,Trade.Buy,item),"stale");
                Check(store.TryTrade(ref live,live.revision,Trade.Awaken,item),"awaken");
                live=store.LoadCampaign();
                Check(live.campaign.cash==5-Price(item)&&live.campaign.shop.darkened&&
                    store.Launch(ref live,1)&&live.run.relics==item&&live.run.awakened==item&&
                    live.run.corruption==1&&!store.TryTrade(ref live,live.revision,Trade.Store,item),"locked projection");
            }
            finally { Directory.Delete(root,true); }
        }
    }
}
