using System;
using System.Collections.Generic;

namespace CyberVeil.Colossus
{
    internal enum Trade { Buy, Reserve, Reroll, Equip, Store, Awaken, Socket }

    // Signed catalog IDs keep relic masks directly usable in battle.
    // -1 through -6 buy an evolution rank, zero is an empty rack.
    [Serializable]
    internal sealed class ShopData
    {
        public int[] stock = new int[4], prices = new int[4];
        public int reserved, rolls, seen, visit;
        public bool darkened, voucher;
        public int Fee => voucher && rolls == 0 ? 0 : rolls + 1;
    }

    internal sealed partial class ExpeditionStore
    {
        internal const int SocketPrice = 5;
        internal static int Price(int item) => item == 0 ? 0 : item > 0 ? 4 : 3;
        static int CatalogBit(int item) => item > 0 ? item : 1 << (7-item);
        static int Purchased(CampaignData c, int index) => (c.purchased >> (index*2)) & 3;
        static bool Relic(int value) => value > 0 && value <= 128 && (value & (value-1)) == 0;
        internal static int UsedSlots(int mask)
        {
            int count=0;
            while(mask>0){ mask &= mask-1; count++; }
            return count;
        }

        internal static bool ValidShop(CampaignData c)
        {
            var s=c.shop;
            if(s==null || s.stock?.Length!=4 || s.prices?.Length!=4 || s.visit!=Math.Min(5,c.stage) ||
               (uint)s.rolls>2 || (uint)s.seen>16383 || (s.voucher && s.rolls!=0) ||
               (s.darkened && c.corruption==0) || (uint)c.purchased>4095 || (uint)c.owned>255 ||
               (c.equipped & ~c.owned)!=0 || (c.awakened & ~c.owned)!=0 ||
               c.slots<2 || c.slots>3 || UsedSlots(c.equipped)>c.slots ||
               !HasMarkSource(c,c.equipped)) return false;
            int displayed=0;
            for(int i=0;i<4;i++)
            {
                int item=s.stock[i];
                if(s.prices[i]!=Price(item))return false;
                if(item==0)continue;
                if(item<0 ? item< -6 || Purchased(c,-item-1)>=3 : !Relic(item) || (c.owned & item)!=0)return false;
                int bit=CatalogBit(item);
                if((displayed & bit)!=0 || (s.seen & bit)==0)return false;
                displayed |= bit;
            }
            if(s.visit==0 && (displayed!=0 || s.rolls!=0 || s.darkened || s.voucher))return false;
            return s.reserved==0 || s.visit<5 && Array.IndexOf(s.stock,s.reserved)>=0;
        }

        // The player may store the Bell without losing ownership. Dependent
        // items are still available to buy, but need a mark source to equip.
        static bool Marks(CampaignData c,int relics) =>
            (relics&1)!=0 || (c.powers&2)!=0 || c.corruption>=2;
        internal static bool HasMarkSource(CampaignData c,int mask) =>
            (mask & (8|16))==0 || Marks(c,mask);

        static int EligibleStock(ExpeditionData data)
        {
            var c=data.campaign;
            int pool=Pilgrimage.Pool(data.memories,c.powers) & ~c.owned;
            if(!Marks(c,c.owned))pool &= ~(8|16);
            for(int i=0;i<6;i++)if(Purchased(c,i)<3)pool |= CatalogBit(-i-1);
            return pool;
        }

        internal static void Restock(ExpeditionData data)
        {
            var c=data.campaign;
            if(c.shop.visit>=c.stage)return;
            int carry=c.shop.reserved;
            c.shop=new ShopData { visit=c.stage, reserved=carry };
            Deal(data,false);
            c.shop.reserved=0;
        }

        // No UnityEngine.Random calls. A roll never touches the route, formation
        // or recruitment streams. The accepted offers are persisted verbatim.
        static bool Deal(ExpeditionData data,bool reroll)
        {
            var c=data.campaign;
            var s=c.shop;
            int roll=reroll?s.rolls+1:0;
            var rng=new Random(unchecked(c.seed*397 ^ (s.visit*5171+roll*23743)));
            var pool=new List<int>(14);
            int eligible=EligibleStock(data);
            for(int i=1;i<=128;i*=2)if((eligible&i)!=0)pool.Add(i);
            for(int i=-1;i>=-6;i--)if((eligible&CatalogBit(i))!=0)pool.Add(i);
            var stock=new int[4];
            var slots=new List<int>(4);
            int old=0;
            for(int i=0;i<4;i++)
            {
                int item=s.stock[i];
                if(item!=0)old |= CatalogBit(item);
                if(!reroll || item!=0 && item!=s.reserved)slots.Add(i);
                else if(item!=0){stock[i]=item;pool.Remove(item);}
            }
            if(reroll && (slots.Count==0 || (eligible & ~old)==0))return false;

            void Add(int item)
            {
                if(slots.Count==0 || !pool.Remove(item))return;
                stock[slots[0]]=item;
                slots.RemoveAt(0);
            }
            if(!reroll)
            {
                Add(s.reserved);
                if(s.visit==1)
                {
                    // Both initial specialties have a starter relic in the base pool.
                    int primary=c.seed & 1;
                    if(c.knights[primary].dead)primary=1-primary;
                    int line=c.knights[primary].specialty;
                    Add(Pilgrimage.links[line]);
                    Add(-1-line);
                }
                else
                {
                    var links=new List<int>();
                    for(int i=0;i<6;i++)
                    {
                        int link=Pilgrimage.links[i];
                        if((c.owned&link)!=0 && pool.Contains(-i-1))links.Add(-i-1);
                        if(Purchased(c,i)>0 && pool.Contains(link))links.Add(link);
                    }
                    if(links.Count>0)Add(links[rng.Next(links.Count)]);
                }
            }
            while(pool.Count>0 && slots.Count>0)
            {
                int relics=0,ranks=0;
                foreach(int offer in stock)if(offer>0)relics++;else if(offer<0)ranks++;
                // New stock outranks the category preference. Fill shortages
                // with previously seen items before leaving a rack empty.
                int best=-1, chosen=0, ties=0;
                foreach(int item in pool)
                {
                    int bit=CatalogBit(item);
                    int score=((s.seen&bit)==0?4:0)+((old&bit)==0?2:0)+(item>0?relics<2?1:0:ranks<2?1:0);
                    if(score<best)continue;
                    if(score>best){best=score;ties=0;}
                    if(rng.Next(++ties)==0)chosen=item;
                }
                Add(chosen);
            }
            s.stock=stock;
            for(int i=0;i<4;i++)
            {
                s.prices[i]=Price(stock[i]);
                if(stock[i]!=0)s.seen |= CatalogBit(stock[i]);
            }
            s.rolls=roll;
            return true;
        }

        internal static bool CanReroll(ExpeditionData data)
        {
            var s=data.campaign.shop;
            if(s.rolls>=2 || s.visit==0)return false;
            int options=EligibleStock(data);
            bool freeRack=false;
            foreach(int item in s.stock)
            {
                if(item==0)continue;
                if(item!=s.reserved)freeRack=true;
                options &= ~CatalogBit(item);
            }
            return freeRack && options!=0;
        }

        internal bool TryTrade(ref ExpeditionData data,int revision,Trade action,int item=0)
        {
            if(data==null || !data.IsCampaign || data.revision!=revision)return false;
            string id=data.campaign.id;
            return Commit(ref data,next=>next.campaign.id==id && next.revision==revision &&
                ApplyTrade(next,action,item));
        }

        static bool ApplyTrade(ExpeditionData data,Trade action,int item)
        {
            var c=data.campaign;
            if(!AtHome(data) || c.stage==0 || c.Extinct || c.Complete || c.keeperPending || !ValidShop(c))return false;
            var s=c.shop;
            int index=Array.IndexOf(s.stock,item);
            bool equipped=Relic(item) && (c.equipped&item)!=0;
            bool canDarken=!s.darkened && c.corruption<4;
            switch(action)
            {
                case Trade.Buy:
                    if(item==0 || index<0 || c.cash<s.prices[index] ||
                        (EligibleStock(data)&CatalogBit(item))==0)return false;
                    if(item<0)c.purchased+=1<<((-1-item)*2);
                    else
                    {
                        c.owned |= item;
                        if(UsedSlots(c.equipped)<c.slots && HasMarkSource(c,c.equipped|item))
                            c.equipped |= item;
                    }
                    c.cash-=s.prices[index];
                    s.stock[index]=s.prices[index]=0;
                    if(s.reserved==item)s.reserved=0;
                    return true;
                case Trade.Reserve:
                    if(item==0 || index<0 || c.Complete || s.visit>=5)return false;
                    s.reserved=s.reserved==item ? 0 : item;
                    return true;
                case Trade.Reroll:
                    int fee=s.Fee;
                    if(!CanReroll(data) || c.cash<fee || !Deal(data,true))return false;
                    c.cash-=fee;
                    s.voucher=false;
                    return true;
                case Trade.Equip:
                    if(!Relic(item) || equipped || (c.owned&item)==0 || UsedSlots(c.equipped)>=c.slots ||
                       !HasMarkSource(c,c.equipped|item))return false;
                    c.equipped |= item;
                    return true;
                case Trade.Store:
                    if(!equipped || !HasMarkSource(c,c.equipped&~item))return false;
                    c.equipped &= ~item;
                    return true;
                case Trade.Awaken:
                    if(!canDarken || !equipped || (c.awakened&item)!=0)return false;
                    c.awakened |= item;
                    break;
                case Trade.Socket:
                    if(!canDarken || c.slots!=2 || c.powers!=3 || c.cash<SocketPrice)return false;
                    c.cash-=SocketPrice;
                    c.slots++;
                    break;
                default: return false;
            }
            s.darkened=true;
            c.corruption++;
            return true;
        }
    }
}
