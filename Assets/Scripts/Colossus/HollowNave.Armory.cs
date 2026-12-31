using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class HollowNave
    {
        readonly Texture2D[] insignia=new Texture2D[129];
        int rack, kept, tradeAt;
        bool inventory, confirmingTrade;
        string tradeNote;
        Trade pendingTrade;
        float BenchWidth => Min(964,width-40);
        float BenchLeft => Mid-BenchWidth/2;
        float RackWidth => (BenchWidth-60)/4;
        Rect RackRect(int i) => new(BenchLeft+18+i*(RackWidth+8),151,RackWidth,171);
        Rect KeptRect(int i) => new(BenchLeft+169+i*((BenchWidth-365)/8),337,(BenchWidth-365)/8-4,57);
        Rect SocketRect => new(BenchLeft+BenchWidth-190,338,170,55);
        Rect TradeButton(int i) => new(BenchLeft+18+i*(RackWidth+8),567,RackWidth,46);
        string Shortcut(string key,string button) => pad?button:key;
        static int LinkId(int item) => item>0?item:Pilgrimage.links[-item-1];
        static string StockName(int item) => item>0?Pilgrimage.SigilName(item):Pilgrimage.evolutions[-item-1];

        void EnterArmory()
        {
            rack=kept=0;
            confirmingTrade=inventory=false;
            tradeNote="";
            tradeAt=data.revision;
            for(int id=1;id<=128;id*=2)if(!insignia[id])insignia[id]=Pilgrimage.Etch(id);
        }

        void DisposeArmory()
        {
            foreach(var plate in insignia)if(plate)Destroy(plate);
        }

        static int InventoryItem(int mask,int index)
        {
            for(int item=1;item<=128;item*=2)
                if((mask&item)!=0 && index--==0)return item;
            return 0;
        }

        int Inspected => inventory?InventoryItem(data.campaign.owned,kept):data.campaign.shop.stock[rack];

        void TickArmory()
        {
            var keys=Keyboard.current;
            var gp=Gamepad.current;
            bool click=Mouse.current?.leftButton.wasPressedThisFrame==true;
            bool ok=keys?.enterKey.wasPressedThisFrame==true || gp?.buttonSouth.wasPressedThisFrame==true;
            bool back=keys?.escapeKey.wasPressedThisFrame==true || gp?.buttonEast.wasPressedThisFrame==true ||
                gp?.startButton.wasPressedThisFrame==true || Mouse.current?.rightButton.wasPressedThisFrame==true;
            bool extra=keys?.xKey.wasPressedThisFrame==true || gp?.buttonWest.wasPressedThisFrame==true;
            bool reroll=keys?.rKey.wasPressedThisFrame==true || gp?.buttonNorth.wasPressedThisFrame==true;
            bool socket=keys?.fKey.wasPressedThisFrame==true || gp?.leftShoulder.wasPressedThisFrame==true;
            if(gp!=null && (gp.buttonNorth.wasPressedThisFrame || gp.leftShoulder.wasPressedThisFrame))pad=true;
            bool Hit(Rect r)=> click && r.Contains(pointer);
            if(back || Hit(TradeButton(3)))
            {
                if(confirmingTrade){ confirmingTrade=false;tradeNote=""; }
                else Open(View.None);
                return;
            }
            var c=data.campaign;
            if(confirmingTrade)
            {
                if(ok || Hit(TradeButton(0)))MakeTrade(pendingTrade);
                return;
            }
            int count=ExpeditionStore.UsedSlots(c.owned);
            bool vertical=keys?.downArrowKey.wasPressedThisFrame==true || keys?.upArrowKey.wasPressedThisFrame==true ||
                gp?.dpad.down.wasPressedThisFrame==true || gp?.dpad.up.wasPressedThisFrame==true;
            bool next=keys?.rightArrowKey.wasPressedThisFrame==true || keys?.tabKey.wasPressedThisFrame==true ||
                gp?.dpad.right.wasPressedThisFrame==true;
            bool previous=keys?.leftArrowKey.wasPressedThisFrame==true || gp?.dpad.left.wasPressedThisFrame==true;
            if(next || previous || vertical)
            {
                if(vertical)inventory=!inventory && count>0;
                else if(inventory)kept=(kept+(next?1:count-1))%count;
                else rack=(rack+(next?1:3))%4;
                tradeNote="";
                sound.Cue("ui");
                return;
            }
            for(int i=0;i<4;i++)
                if(Hit(RackRect(i))){rack=i;inventory=false;tradeNote="";sound.Cue("ui");return;}
            for(int i=0;i<count;i++)
                if(Hit(KeptRect(i))){kept=i;inventory=true;tradeNote="";sound.Cue("ui");return;}
            bool equipped=(Inspected&c.equipped)!=0;
            if(ok || Hit(TradeButton(0)))MakeTrade(!inventory?Trade.Buy:equipped?Trade.Store:Trade.Equip);
            else if(extra || Hit(TradeButton(1)))MakeTrade(inventory?Trade.Awaken:Trade.Reserve);
            else if(reroll || Hit(TradeButton(2)))MakeTrade(Trade.Reroll);
            else if(socket || Hit(SocketRect))MakeTrade(Trade.Socket);
        }

        string TradeLock(Trade action)
        {
            var c=data.campaign;
            var s=c.shop;
            if(store.Blocked)return store.Notice;
            if(data.run!=null)return "Equipment is locked until this expedition ends.";
            if(c.Extinct)return "The order has fallen.";
            if(c.Complete)return "This campaign is closed.";
            if(s.visit==0)return "Clear the Nave to unlock the first four offers.";
            if(action==Trade.Reroll)
                return s.rolls>=2?"Both rerolls spent.":!ExpeditionStore.CanReroll(data)?"No new offers available.":
                    c.cash<s.Fee?"Not enough fragments.":"";
            int item=Inspected;
            if(action!=Trade.Socket && item==0)return "Select another offer.";
            if(action==Trade.Buy && c.cash<ExpeditionStore.Price(item))return "Not enough fragments.";
            if(action==Trade.Reserve && s.visit>=5)return "Final visit. No further reservations.";
            if(action==Trade.Store && !ExpeditionStore.HasMarkSource(c,c.equipped&~item))
                return "Store relics that need a mark first.";
            if(action==Trade.Equip)
            {
                if(ExpeditionStore.UsedSlots(c.equipped)>=c.slots)return "Store a relic to free a socket.";
                if(!ExpeditionStore.HasMarkSource(c,c.equipped|item))return "Equip Split Bell to mark enemies.";
            }
            if(action==Trade.Socket)
            {
                if(c.slots==3)return "All sockets unlocked.";
                if(c.powers!=3)return "Secure both wings to open a third socket.";
                if(c.cash<ExpeditionStore.SocketPrice)return "Not enough fragments.";
            }
            if(action==Trade.Awaken || action==Trade.Socket)
            {
                if(action==Trade.Awaken && (c.equipped&item)==0)return "Equip this relic first.";
                if(action==Trade.Awaken && (c.awakened&item)!=0)return "This relic is already awakened.";
                if(s.darkened)return "A circuit has already gone dark this visit.";
                if(c.corruption>=4)return "All circuits are dark.";
            }
            return "";
        }

        void MakeTrade(Trade action)
        {
            int item=Inspected;
            tradeNote=TradeLock(action);
            if(tradeNote.Length>0)return;
            if(!confirmingTrade && (action==Trade.Awaken || action==Trade.Socket))
            {
                confirmingTrade=true;
                pendingTrade=action;
                sound.Cue("ui");
                waitRelease=true;
                return;
            }
            confirmingTrade=false;
            if(!store.TryTrade(ref data,tradeAt,action,item))
            {
                tradeNote=string.IsNullOrEmpty(store.Notice)?"The order changed. Reopen the Armory.":store.Notice;
                return;
            }
            tradeAt=data.revision;
            var c=data.campaign;
            if(action==Trade.Buy && item>0)kept=ExpeditionStore.UsedSlots(c.owned&(item-1));
            tradeNote=action switch
            {
                Trade.Reserve=>c.shop.reserved!=0?StockName(item)+" reserved for next visit.":"Reservation released.",
                Trade.Reroll=>c.shop.reserved!=0?"Fresh stock. Your reserved item stays in place.":"Fresh stock.",
                Trade.Socket=>"Third socket unlocked. One circuit darkened.",
                Trade.Awaken=>StockName(item)+" awakened. One circuit darkened.",
                Trade.Equip=>StockName(item)+" equipped.",
                Trade.Store=>StockName(item)+" stored.",
                _=>StockName(item)+(item<0?" improved for the order.":(c.equipped&item)!=0?" equipped.":" stored.")
            };
            sound.Cue(action==Trade.Awaken?"surge":action==Trade.Buy?"secret":"ui");
            waitRelease=true;
        }

        void Engraved(int item,Rect rect,Color tint)
        {
            GUI.color=tint;
            GUI.DrawTexture(rect,insignia[LinkId(item)]);
            GUI.color=Color.white;
        }

        static string Recall(CampaignData c) => c.wing==1?"the Lung's piston":"the Orchard's charge";

        static string CircuitRisk(CampaignData c)
        {
            int level=c.corruption+1;
            string gift=level switch {
                2=>"Surge marks enemies. ", 3=>"Ripostes echo. ", 4=>"Surge repeats a break. ", _=>""
            };
            if(level==4)return gift+"The Heart will recall "+Recall(c)+".";
            if(c.stage==5)return gift+"This circuit adds no danger at the Heart.";
            int zone=c.NextZone;
            int first=ExpeditionStore.PackSize(zone,false,1,level);
            string waves=zone<3?$"{first} then {ExpeditionStore.PackSize(zone,false,2,level)}":
                $"{(zone==4?3:2)} waves of {first}";
            string threat=level switch {
                1=>"Couriers can rally.", 2=>"Three can attack together.", _=>"Waves close in faster."
            };
            return gift+"Next    /    "+waves+"    /    "+threat;
        }

        void DrawArmory()
        {
            var c=data.campaign;
            var s=c.shop;
            float w=BenchWidth, x=BenchLeft;
            Color muted=new Color32(151,148,182,255);
            Color surface=new Color32(39,31,58,255);
            Color raised=new Color32(60,48,79,255);
            Color accent=new Color32(247,142,167,255);
            Fill(new Rect(x,90,w,586),night);
            Fill(new Rect(x,90,w,2),gold);
            Text("Armory",new Rect(x+20,98,180,44),28,gold,true,TextAnchor.MiddleLeft);
            Text(s.visit>0?$"Visit   {s.visit}    /    {c.cash} fragments":"First stock after the Nave",
                new Rect(x+197,102,246,36),19,silver,false,TextAnchor.MiddleLeft);
            Text("*    "+c.knights[c.selected].Role,new Rect(x+448,102,w-710,36),18,blue);
            Text("Corruption",new Rect(x+w-255,102,112,36),18,lilac);
            for(int i=0;i<4;i++)
            {
                Diamond(x+w-119+i*29,120,8,i<c.corruption?accent:gold);
                if(i<c.corruption)Diamond(x+w-119+i*29,120,6,night);
            }
            for(int i=0;i<4;i++)
            {
                int offer=s.stock[i];
                Rect r=RackRect(i);
                bool selected=!inventory && rack==i;
                Fill(r, selected || r.Contains(pointer)?raised:surface);
                if(selected)Fill(new Rect(r.x,r.yMax-3,r.width,3),gold);
                if(offer==0)
                {
                    Text(s.visit>0?"Sold":"Sealed",r,20,muted,true);
                    continue;
                }
                var tint=Pilgrimage.SigilColor(LinkId(offer));
                float center=r.center.x;
                string type=offer>0?"Relic":"Evolution";
                bool saved=s.reserved==offer;
                Text(saved?"Reserved":type,new Rect(r.x+6,r.y+6,r.width-12,23),16,saved?gold:lilac);
                Engraved(offer,new Rect(center-31,r.y+31,62,62),tint);
                Text(StockName(offer),new Rect(r.x+5,r.y+95,r.width-10,31),21,silver,true);
                Text($"{s.prices[i]} fragments",new Rect(r.x+6,r.y+126,r.width-12,30),18,c.cash>=s.prices[i]?gold:muted);
            }
            Text("Relics",new Rect(x+20,336,132,29),19,silver,true,TextAnchor.MiddleLeft);
            int inUse=ExpeditionStore.UsedSlots(c.equipped);
            Text($"{inUse} / {c.slots} equipped",new Rect(x+20,363,141,30),17,lilac,false,TextAnchor.MiddleLeft);
            if(c.owned==0)Text("Relics fill empty sockets automatically.",new Rect(x+169,337,w-379,57),18,muted);
            for(int i=0;i<8;i++)
            {
                int relic=InventoryItem(c.owned,i);
                if(relic==0)break;
                Rect r=KeptRect(i);
                bool active=(relic&c.equipped)!=0;
                Fill(r,inventory && kept==i || r.Contains(pointer)?raised:surface);
                Engraved(relic,new Rect(r.center.x-19,r.center.y-19,38,38),active?Pilgrimage.SigilColor(relic):muted);
                if(active)Fill(new Rect(r.x,r.y,r.width,2),blue);
                if((c.awakened&relic)!=0)Diamond(r.xMax-8,r.y+9,5,accent);
                if(inventory && kept==i)Fill(new Rect(r.x,r.yMax-3,r.width,3),gold);
            }
            Fill(SocketRect,SocketRect.Contains(pointer)?raised:surface);
            Text(c.slots==3?"All sockets open":c.powers!=3?"Third  /  Both wings":
                Shortcut("F","LB")+"    Socket    /    5",SocketRect,17,c.powers==3?gold:muted);
            Fill(new Rect(x+18,408,w-36,1),raised);
            int item=Inspected;
            void Line(string str,int y,int size,Color color,bool title=false) =>
                Text(str,new Rect(x+22,y,w-44,30),size,color,title,TextAnchor.MiddleLeft);
            if(confirmingTrade)
            {
                bool socket=pendingTrade==Trade.Socket;
                Line(socket?"Open the third socket?":"Awaken "+StockName(item)+"?",418,23,gold,true);
                Line(socket?$"Equip one more relic. Spend 5 and keep {c.cash-5} fragments.":Pilgrimage.SigilGift(item),451,20,silver);
                Line($"Darken a circuit permanently    /    Corruption {c.corruption+1} of 4",485,19,accent);
                Line(CircuitRisk(c),518,19,lilac);
            }
            else if(item==0)
            {
                Line(s.visit==0?"Prove your order":"Choose another offer",422,22,gold,true);
                Line(s.visit==0?"Clear the Nave and bank five fragments to open the Armory.":
                    "Select a relic below the stock to equip, store or awaken it.",461,19,silver);
                string ranks="";
                for(int i=0;i<6;i++)
                {
                    int rank=(c.purchased>>(2*i))&3;
                    if(rank!=0)ranks+=Pilgrimage.evolutions[i]+" "+rank+"     ";
                }
                Line(ranks==""?"Evolution rank   3     /     Relic   4     /     Third socket   5 and one circuit":
                    "Order ranks     /     "+ranks,502,18,lilac);
            }
            else if(item>0)
            {
                string state=inventory?(item&c.equipped)==0?"Stored":"Equipped":
                    inUse<c.slots && ExpeditionStore.HasMarkSource(c,c.equipped|item)?"Equip on purchase":"Store on purchase";
                Line(StockName(item)+"     /     "+state,418,22,gold,true);
                Line(Pilgrimage.SigilBase(item),451,20,silver);
                int link=Array.IndexOf(Pilgrimage.links,item);
                if(link<0)
                    Line(item==32?"Perfect Blink, then land a heavy.":"Use the shrine power to prime the effect.",484,18,lilac);
                else
                {
                    string owner=((c.purchased>>(2*link))&3)>0?"Order":"";
                    if(owner=="")foreach(var k in c.knights)
                        if(!k.dead && k.specialty==link){owner=k.Role;break;}
                    Line((owner==""?"Pairs with ":owner+" link    /    ")+Pilgrimage.evolutions[link]+
                        "    /    "+Pilgrimage.GrowthLink(link),484,18,owner==""?lilac:blue);
                }
                Line(((item&c.awakened)!=0?"Awakened":"Awaken for one circuit")+"    /    "+Pilgrimage.SigilGift(item),517,18,accent);
            }
            else
            {
                int line=-item-1;
                int rank=(c.purchased>>(line*2))&3;
                Line($"{StockName(item)}    /    Order rank {rank} to {rank+1}",418,22,gold,true);
                int level=(c.Effective(c.selected)>>(line*2))&3;
                Line(Pilgrimage.GrowthText(line,Min(3,level+1)),451,20,silver);
                string comparison="";
                for(int i=0;i<c.knights.Length;i++)
                {
                    if(c.knights[i].dead)continue;
                    int prior=(c.Effective(i)>>(line*2))&3;
                    comparison+=c.knights[i].Role+(i==c.selected?" *":"")+(prior==3?"   capped":$"   {prior} to {prior+1}")+"        ";
                }
                Line(comparison,484,18,blue);
                Line(Pilgrimage.SigilName(LinkId(item))+"   /   "+Pilgrimage.GrowthLink(line),517,18,lilac);
            }
            void Control(int i,string label,bool primary=false)
            {
                var r=TradeButton(i);
                bool hot=r.Contains(pointer);
                Fill(r,primary?hot?silver:gold:hot?raised:surface);
                Text(label,new Rect(r.x+6,r.y,r.width-12,r.height),18,primary?night:silver);
            }
            if(confirmingTrade)Control(0,Shortcut("Enter","A")+"    Confirm",true);
            else
            {
                string verb=inventory?(item&c.equipped)!=0?"Store":"Equip":item==0?"Empty":
                    c.cash>=s.prices[rack]?$"Buy    /    {c.cash-s.prices[rack]} left":"Need fragments";
                Control(0,Shortcut("Enter","A")+"    "+verb,item!=0 && (inventory || c.cash>=s.prices[rack]));
                if(inventory || s.visit<5)Control(1,"X    "+(inventory?"Awaken":item!=0 && item==s.reserved?"Unreserve":"Reserve"));
                Control(2,Shortcut("R","Y")+"    "+(s.rolls>=2?"Rerolls spent":!ExpeditionStore.CanReroll(data)?"Unavailable":
                    s.voucher?"Reroll    /    Free":$"Reroll    /    {s.Fee}"));
            }
            Control(3,Shortcut("Esc","B")+"    "+(confirmingTrade?"Cancel":"Back"));
            string guidance=confirmingTrade?"One circuit per visit. Your choice lasts for the entire campaign.":
                data.run!=null?"Equipment is locked until this expedition ends.":
                s.visit>=5?"Final visit. Prepare for the Black Heart. No further reservations.":
                s.voucher?"Crossing voucher    /    First reroll free. A second reroll costs two fragments.":
                Shortcut("Arrows","D-pad")+"    Browse stock and relics      /      Reserve one offer for the next visit at no cost.";
            Text(tradeNote.Length>0?tradeNote:guidance,new Rect(x+22,626,w-44,32),18,tradeNote.Length>0?gold:lilac);
        }
    }
}
