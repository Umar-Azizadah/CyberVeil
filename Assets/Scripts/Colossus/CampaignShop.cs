using System;
using System.Collections.Generic;

namespace CyberVeil.Colossus
{
    internal enum Trade { Buy, Alternate, Reserve, Reroll, Equip, Store, Awaken, Socket, Salvage, Forge }

    [Serializable]
    internal sealed class ShopData
    {
        public int[] stock = new int[6], prices = new int[6];
        public int[] seen = new int[4];
        public int reserved, rolls, visit, seenRelics, missedEvolution;
        public bool darkened, voucher;
        public int Fee => voucher && rolls == 0 ? 0 : rolls + 1;
    }

    internal sealed partial class ExpeditionStore
    {
        // Roster indices are stable for the entire run, including fallen knights.
        // Four named technique shelves followed by two shared relics.
        internal const int SocketPrice=5;
        internal static int Line(int item) => (-item-1)%6;
        internal static int Owner(int item) => (-item-1)/6;
        internal static int Price(int item) => item==0?0:item<0?2:item is 128 or 256?5:3;
        static bool Relic(int item) => item>0&&item<=512&&(item&(item-1))==0;
        internal static int UsedSlots(int mask) {
            int n=0;
            for(;mask!=0;mask&=mask-1)n++;
            return n;
        }

        static int Technique(CampaignData c,int owner,int line) => (c.Effective(owner)>>(line*2))&3;
        static void ClearOffer(ShopData s,int slot) {
            if(s.stock[slot]==s.reserved)s.reserved=0;
            s.stock[slot]=s.prices[slot]=0;
        }
        static void Put(ShopData s,int slot,int id) {
            s.stock[slot]=id;
            s.prices[slot]=Price(id);
        }

        internal static bool ValidShop(CampaignData c)
        {
            var s=c.shop;
            if(s==null||s.stock?.Length!=6||s.prices?.Length!=6||s.seen?.Length!=4||
                s.visit!=Math.Min(5,c.stage)||(uint)s.rolls>2||s.voucher&&s.rolls!=0||
                s.darkened&&c.corruption==0||UsedSlots(c.equipped)>c.slots||
                (c.slots==3&&c.powers!=3)||UsedSlots(c.awakened)+c.slots-2+(c.garden==2?1:0)>c.corruption)return false;
            for(int i=0;i<6;i++){
                int item=s.stock[i];
                if(s.prices[i]!=Price(item))return false;
                if(item==0)continue;
                if(s.visit==0||Array.IndexOf(s.stock,item)!=i)return false;
                if(i<4){
                    if(i>=c.knights.Length||c.knights[i].dead||item>=0||item< -24||Owner(item)!=i||
                       Technique(c,i,Line(item))>1)return false;
                }else if(!Relic(item)||(c.owned&item)!=0)return false;
            }
            return s.reserved==0||s.visit>=2&&s.visit<5&&Array.IndexOf(s.stock,s.reserved)>=0;
        }

        static System.Random DrawSeed(CampaignData c,int slot) =>
            new System.Random(unchecked(c.seed*7919+c.shop.visit*1013+c.shop.rolls*337+slot*127));

        static void DrawTechnique(CampaignData c,int i,bool reroll)
        {
            var s=c.shop;
            if(i>=c.knights.Length||c.knights[i].dead)return;
            var rng=DrawSeed(c,i);
            int previous=s.stock[i], best=int.MinValue, pick=0;
            bool canEvolve=false;
            for(int line=0;line<6;line++){
                int rank=Technique(c,i,line);
                if(rank>1)continue;
                int id=-(1+line+6*i);
                bool repeat=false;
                for(int j=0;j<4;j++)
                    if(j!=i&&s.stock[j]<0&&Line(s.stock[j])==line)repeat=true;
                bool evolve=rank==1;
                canEvolve|=evolve;
                int score=rng.Next(100);
                if(evolve)score+=(s.missedEvolution&(1<<i))!=0?500:50;
                if(!repeat)score+=200;
                if((s.seen[i]&(1<<line))==0)score+=70;
                if(id==previous)score-=1000;
                if(score>best){pick=id;best=score;}
            }
            Put(s,i,pick);
            if(pick==0)return;
            s.seen[i]|=1<<Line(pick);
            if(Technique(c,i,Line(pick))==1)s.missedEvolution&=~(1<<i);
            else if(canEvolve&&!reroll)s.missedEvolution|=1<<i;
        }

        static void DrawRelic(CampaignData c,int i,int avoid)
        {
            var s=c.shop;
            int other=s.stock[9-i];
            var rng=DrawSeed(c,i);
            int pick=0,best=int.MinValue;
            for(int bit=1;bit<=512;bit<<=1){
                if(((c.owned|other)&bit)!=0)continue;
                int score=rng.Next(100)-(bit is 128 or 256?40:0);
                if((s.seenRelics&bit)==0)score+=60;
                if((avoid&bit)!=0)score-=500;
                if(score>best){pick=bit;best=score;}
            }
            Put(s,i,pick);
            s.seenRelics|=pick;
        }

        internal static void Restock(ExpeditionData data)
        {
            var c=data.campaign;
            var s=c.shop;
            if(s.visit>=c.stage)return;
            s.visit=c.stage;
            s.rolls=0;s.darkened=false;s.voucher=c.forge;
            int avoid=s.stock[4]|s.stock[5];
            for(int i=0;i<6;i++){
                if(s.reserved!=0&&s.stock[i]==s.reserved)continue;
                if(i<4)DrawTechnique(c,i,false);
                else DrawRelic(c,i,avoid);
            }
            s.reserved=0;
        }

        internal static bool CanReroll(ExpeditionData data)
        {
            var c=data.campaign;
            var s=c.shop;
            if(s.rolls>=2||s.visit==0)return false;
            foreach(int item in s.stock){
                if(item==0||item==s.reserved)continue;
                if(item>0){
                    if((c.owned|s.stock[4]|s.stock[5])!=1023)return true;
                }else for(int j=0;j<6;j++)
                    if(j!=Line(item)&&Technique(c,Owner(item),j)<2)return true;
            }
            return false;
        }

        internal bool TryTrade(ref ExpeditionData data,int revision,Trade action,int item=0)
        {
            if(data==null||!data.IsCampaign||data.revision!=revision)return false;
            string id=data.campaign.id;
            return Commit(ref data,next=>next.campaign.id==id&&next.revision==revision&&ApplyTrade(next,action,item));
        }

        static bool ApplyTrade(ExpeditionData data,Trade action,int item)
        {
            var c=data.campaign;
            if(!AtHome(data)||c.stage==0||c.Extinct||c.Complete||c.keeperPending||!ValidShop(c))return false;
            var s=c.shop;
            int index=Array.IndexOf(s.stock,item);
            bool equipped=Relic(item)&&(c.equipped&item)!=0;
            bool circuit=!s.darkened&&c.corruption<4;
            switch(action){
                case Trade.Buy:
                case Trade.Alternate:
                    if(index<0||item==0||c.cash<Price(item))return false;
                    if(item<0){
                        int shift=Line(item)*2, rank=Technique(c,index,Line(item));
                        if(rank==0&&action==Trade.Alternate)return false;
                        int next=rank==0?1:action==Trade.Buy?2:3;
                        c.knights[index].techniques=(c.Effective(index)&~(3<<shift))|(next<<shift);
                    }else{
                        if(action==Trade.Alternate)return false;
                        c.owned|=item;
                        if(UsedSlots(c.equipped)<c.slots)c.equipped|=item;
                    }
                    c.cash-=Price(item);
                    ClearOffer(s,index);
                    return true;
                case Trade.Reserve:
                    if(c.stage<2||c.stage>=5||index<0||item==0)return false;
                    s.reserved=s.reserved==item?0:item;
                    return true;
                case Trade.Reroll:
                    if(!CanReroll(data)||c.cash<s.Fee)return false;
                    c.cash-=s.Fee;s.rolls++;s.voucher=false;
                    int avoid=s.stock[4]|s.stock[5];
                    for(int i=0;i<6;i++){
                        if(s.stock[i]==0||s.stock[i]==s.reserved)continue;
                        if(i<4)DrawTechnique(c,i,true);
                        else DrawRelic(c,i,avoid);
                    }
                    return true;
                case Trade.Equip:
                    if(!Relic(item)||equipped||(c.owned&item)==0||UsedSlots(c.equipped)>=c.slots)return false;
                    c.equipped|=item;
                    return true;
                case Trade.Store:
                    if(!equipped)return false;
                    c.equipped&=~item;
                    return true;
                case Trade.Forge:
                    if(c.forge||c.cash<2||c.stage>=5)return false;
                    c.cash-=2;c.forge=true;s.voucher=s.rolls==0;
                    return true;
                case Trade.Salvage:
                    if(c.salvage||c.cash<2||c.stage!=1)return false;
                    c.cash-=2;c.salvage=true;
                    return true;
                case Trade.Awaken:
                    if(!circuit||!equipped||(c.awakened&item)!=0)return false;
                    c.awakened|=item;
                    break;
                case Trade.Socket:
                    if(!circuit||c.slots!=2||c.powers!=3||c.cash<SocketPrice)return false;
                    c.cash-=SocketPrice;c.slots++;
                    break;
                default:return false;
            }
            s.darkened=true;
            c.corruption++;
            return true;
        }
    }
}
