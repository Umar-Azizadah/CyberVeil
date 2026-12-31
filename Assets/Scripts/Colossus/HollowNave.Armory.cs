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
        // All hit targets use the same reference coordinates as their silverwork.
        float BenchWidth => Min(1120,width-32);
        float BenchLeft => Mid-BenchWidth/2;
        float RackWidth => (BenchWidth-100)/4;
        Rect RackRect(int i) => new(BenchLeft+32+i*(RackWidth+12),108,RackWidth,186);
        Rect KeptRect(int i)
        {
            float slot=Min(66,(BenchWidth-454)/8);
            return new Rect(BenchLeft+201+i*slot,317,slot-5,60);
        }
        Rect SocketRect => new(BenchLeft+BenchWidth-246,319,214,54);
        Rect TradeButton(int i)
        {
            if(confirmingTrade)return new Rect(Mid+(i==0?-296:8),514,288,52);
            if(data.campaign.shop.visit==0)return new Rect(Mid-121,502,242,50);
            return new Rect(BenchLeft+32+i*(RackWidth+12),573,RackWidth,52);
        }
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
            if(c.shop.visit==0)return;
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
                return s.rolls>=2?"No rerolls left this visit.":!ExpeditionStore.CanReroll(data)?"No new offers available.":
                    c.cash<s.Fee?$"You need {s.Fee-c.cash} more to reroll.":"";
            int item=Inspected;
            if(action!=Trade.Socket && item==0)return "Select another offer.";
            if(action==Trade.Buy && c.cash<ExpeditionStore.Price(item))return $"You need {ExpeditionStore.Price(item)-c.cash} more to buy {StockName(item)}.";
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
                if(c.corruption>=4)return "Corruption is full. You can still equip and store relics.";
                if(s.darkened)return s.visit==5?"The last visit's circuit is spent.":"Circuit spent. The next shop allows one more.";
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
                Trade.Reroll=>c.shop.reserved!=0?$"New offers. {StockName(c.shop.reserved)} stays reserved.":"New offers. Purchased items stay yours.",
                Trade.Socket=>"Third socket unlocked. One circuit darkened.",
                Trade.Awaken=>StockName(item)+" awakened. One circuit darkened.",
                Trade.Equip=>StockName(item)+" equipped.",
                Trade.Store=>StockName(item)+" stored. Equip again for free.",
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
            if(level==4)return gift+(c.stage==4?$"Spine   /   3 waves of {ExpeditionStore.PackSize(4,false,1,level)}. ":"")+"The Heart recalls "+Recall(c)+".";
            if(c.stage==5)return gift+"This circuit adds no danger at the Heart.";
            int zone=c.NextZone;
            int first=ExpeditionStore.PackSize(zone,false,1,level);
            string waves=zone<3?$"{first} then {ExpeditionStore.PackSize(zone,false,2,level)} enemies":
                $"{(zone==4?3:2)} waves of {first} enemies";
            string threat=level switch {
                1=>zone<3?"Couriers rally attackers.":"One extra foe per wave.", 2=>"Three can attack together.", _=>"Waves close in faster."
            };
            return gift+waves+". "+threat;
        }

        static string EffectHint(int item) => item switch {
            -1=>"Heavy hit blast", -2=>"Chain lightning", -3=>"Orbiting blades",
            -4=>"Blink blast", -5=>"Longer Surge", -6=>"Riposte blast",
            1=>"Mark on third slash", 2=>"Blink echo", 4=>"Heavy attack pull",
            8=>"Blink trap", 16=>"Stagger guard", 32=>"Heavy pulse",
            64=>"Phantom follow-up", _=>"Gravity link"
        };

        // Ranks change the wave response. Their effects and relic links are
        // dormant during the last duel. Keep the actual offers selectable.
        void DrawOffers(CampaignData c)
        {
            for(int i=0;i<4;i++)
            {
                int item=c.shop.stock[i];
                bool selected=!inventory && i==rack;
                var r=RackRect(i);
                bool hot=!pad && r.Contains(pointer);
                bool saved=item!=0 && c.shop.reserved==item;
                bool waveOnly=c.stage==5 && item<0;
                Color tint=waveOnly?Argent.Muted:item>0?Argent.Violet:Argent.Blue;
                float mid=r.center.x;
                Argent.Tile(r,tint,selected,hot);
                if(selected)Argent.Crown(mid,r.y+2,152,tint);
                void Row(string label,float y,int size,Color color,bool bold=false) =>
                    Text(label,new Rect(r.x+9,r.y+y,r.width-18,30),size,color,bold);
                if(item==0)
                {
                    Argent.Icon("check",new Rect(mid-18,r.y+50,36,36),Argent.Muted);
                    Row("Sold",98,21,Argent.Muted,true);
                    continue;
                }
                int price=c.shop.prices[i];
                string kind=saved?"Reserved":waveOnly?"Waves only":item>0?"Relic":"Evolution";
                Text(kind,new Rect(r.x+17,r.y+12,r.width-82,26),17,saved?Argent.Pink:tint,true,TextAnchor.MiddleLeft);
                var priceColor=c.cash>=price?Argent.White:Argent.Red;
                Argent.Icon("shard",new Rect(r.xMax-57,r.y+14,21,21),priceColor);
                Text(price.ToString(),new Rect(r.xMax-36,r.y+10,22,28),21,priceColor,true);
                float size=selected?72:60;
                Argent.Shine(mid,r.y+77,155,122,new Color(tint.r,tint.g,tint.b,selected?.22f:.09f));
                Argent.Setting(mid,r.y+77,88,selected||hot);
                var emblem=new Rect(mid-size/2,r.y+77-size/2,size,size);
                if(item>0)Engraved(item,emblem,selected?Argent.White:tint);
                else Argent.Icon(Pilgrimage.evolutions[-item-1],emblem,selected?Argent.White:tint);
                Row(StockName(item),115,25,waveOnly?Argent.Muted:Argent.White,true);
                Row(EffectHint(item),144,18,selected?tint:Argent.Muted);
            }
        }

        void DrawLoadout(CampaignData c)
        {
            float x=BenchLeft+38;
            int used=ExpeditionStore.UsedSlots(c.equipped);
            Text("Relics",new Rect(x,317,146,30),23,Argent.White,true,TextAnchor.MiddleLeft);
            Text($"{used} of {c.slots} equipped",new Rect(x,347,155,26),17,Argent.Muted,false,TextAnchor.MiddleLeft);
            if(c.owned==0)
                Text("Your knights share all equipped relics.",new Rect(x+161,318,BenchWidth-457,58),19,Argent.Muted);
            for(int i=0;i<8;i++)
            {
                int relic=InventoryItem(c.owned,i);
                if(relic==0)break;
                Rect r=KeptRect(i);
                bool active=(relic&c.equipped)!=0;
                bool selected=inventory && kept==i;
                Argent.Tile(r,active?Argent.Blue:Argent.Violet,selected,!pad && r.Contains(pointer));
                Argent.Setting(r.center.x,r.center.y,46,active||selected);
                Engraved(relic,new Rect(r.center.x-20,r.center.y-20,40,40),active?Argent.White:Argent.Muted);
                if(active)Argent.Icon("check",new Rect(r.xMax-21,r.yMax-20,19,19),Argent.Blue);
                if((c.awakened&relic)!=0)Argent.Jewel(r.xMax-10,r.y+9,14,Argent.Pink);
            }
            var socket=SocketRect;
            bool unlocked=c.slots==3, locked=TradeLock(Trade.Socket)!="";
            string label=unlocked?"All slots open":c.powers!=3?"Slot 3 after both wings":
                Shortcut("F","LB")+"   Slot 3   /   5 fragments";
            Argent.Button(socket,Argent.Violet,false,!pad && socket.Contains(pointer),locked);
            Text(label,new Rect(socket.x+12,socket.y,socket.width-24,socket.height),18,
                unlocked?Argent.Green:locked?Argent.Muted:Argent.White,true);
        }

        void ShopAction(int index,string key,string label,bool enabled=true)
        {
            var r=TradeButton(index);
            bool primary=index==0 && enabled;
            Argent.Button(r,index==1?Argent.Violet:Argent.Blue,primary,!pad && r.Contains(pointer),!enabled);
            float keyWidth=key.Length>2?48:27;
            var tint=primary?Argent.White:enabled?Argent.Muted:Color.Lerp(Argent.Muted,Argent.Black,.23f);
            if(enabled)Text(key,new Rect(r.x+12,r.y,keyWidth,r.height),16,primary?Argent.Blue:Argent.Violet,true);
            float start=enabled?keyWidth+21:13;
            Text(label,new Rect(r.x+start,r.y,r.width-start-13,r.height),20,tint,true);
        }

        void DrawCircuit(CampaignData c)
        {
            bool socket=pendingTrade==Trade.Socket;
            int item=Inspected;
            float x=Mid-370;
            Argent.Panel(new Rect(x,115,740,492),Argent.Pink);
            var badge=new Rect(Mid-36,143,72,72);
            Argent.Setting(Mid,179,86,true);
            if(socket)Argent.Icon("shard",badge,Argent.Violet);
            else Engraved(item,badge,Argent.White);
            void Row(string label,int y,int size,Color tint,bool bold=false)=>
                Text(label,new Rect(x+35,y,670,35),size,tint,bold);
            Row(socket?"Open the third relic slot?":"Awaken "+StockName(item)+"?",218,31,Argent.White,true);
            Row(socket?"Equip one more relic.":Pilgrimage.SigilGift(item),260,22,Argent.Blue);
            string cost=socket?$"Spend 5 fragments, keep {c.cash-5}":"No fragments needed";
            Row(cost+$"     /     Corruption rises to {c.corruption+1} of 4",305,21,Argent.Pink,true);
            Argent.Rule(x+79,356,582,Argent.Violet);
            Row("Next expedition",367,21,Argent.White,true);
            Row(CircuitRisk(c),402,20,Argent.White);
            Row("Only one circuit per visit. Corruption lasts until the campaign ends.",453,18,Argent.Muted);
            ShopAction(0,Shortcut("Enter","A"),socket?"Open slot":"Awaken");
            ShopAction(3,Shortcut("Esc","B"),"Cancel");
        }

        void DrawLockedArmory()
        {
            float x=Mid-369;
            Argent.Panel(new Rect(x,126,738,468),Argent.Blue);
            Argent.Icon("armory",new Rect(Mid-40,156,80,80),Argent.White);
            Text("Armory",new Rect(x,243,738,45),35,Argent.White,true);
            Text("Clear the Nave to open the shop and earn 5 fragments.",new Rect(x+55,302,628,34),21,Argent.Blue);
            for(int i=0;i<3;i++)
            {
                float left=x+51+i*212;
                string what=i==0?"Evolution rank":i==1?"Relic":"Third slot";
                Argent.Icon(i==0?"axe":i==1?"shard":"lock",new Rect(left+84,364,44,44),i==1?Argent.Violet:Argent.Blue);
                Text(what,new Rect(left,411,212,30),21,Argent.White,true);
                Text(i==2?"5 + 1 corruption":$"{i+3} fragments",new Rect(left,442,212,29),18,Argent.Muted);
            }
            ShopAction(3,Shortcut("Esc","B"),"Back");
        }

        void InspectOffer(CampaignData c,int item)
        {
            float x=BenchLeft+40, span=BenchWidth-80;
            float left=span*.54f, right=x+left+39, tail=span-left-39;
            void MainLine(string label,int y,Color tint,bool title=false) =>
                Text(label,new Rect(x,y,left,32),title?24:19,tint,title,TextAnchor.MiddleLeft);
            void LinkLine(string label,int y,Color tint,bool title=false) =>
                Text(label,new Rect(right,y,tail,32),title?21:18,tint,title,TextAnchor.MiddleLeft);
            if(item==0)
            {
                MainLine("Keep building your order",408,Argent.White,true);
                MainLine(c.owned==0?"Select another offer or return to the Nave.":
                    "Select a relic above to equip, store or awaken it.",452,Argent.Muted);
                MainLine("Your purchases stay with every surviving knight.",489,Argent.Blue);
                LinkLine("Equipped for "+Mark(c.selected),408,Argent.White,true);
                string ranks="";
                for(int i=0;i<6;i++)
                {
                    int rank=(c.Effective(c.selected)>>(2*i))&3;
                    if(rank!=0)ranks+=Pilgrimage.evolutions[i]+" "+rank+"     ";
                    if(i==2){LinkLine(ranks.TrimEnd(),452,Argent.Blue);ranks="";}
                }
                LinkLine(ranks.TrimEnd(),489,Argent.Blue);
                return;
            }
            int link=item<0?-item-1:Array.IndexOf(Pilgrimage.links,item);
            int relic=LinkId(item);
            bool active=(c.equipped&relic)!=0;
            bool ready=ExpeditionStore.UsedSlots(c.equipped)<c.slots && ExpeditionStore.HasMarkSource(c,c.equipped|relic);
            if(item>0)
            {
                string state=inventory?active?"Equipped":"Stored, inactive":ready?"Equips on purchase":"Buy for storage";
                MainLine(StockName(item)+"    /    "+state,404,Argent.White,true);
                MainLine(item==1?"Heavy hits break marks for +45% damage.":Pilgrimage.SigilBase(item),441,Argent.White);
                MainLine((item&c.awakened)!=0?"Awakened":"Awaken   /   +1 corruption",481,Argent.Pink,true);
                MainLine(Pilgrimage.SigilGift(item),515,Argent.Muted);
            }
            else
            {
                int shared=(c.purchased>>(link*2))&3;
                int prior=(c.Effective(c.selected)>>(link*2))&3;
                MainLine($"{StockName(item)}    /    Guild rank {shared} to {shared+1}",404,Argent.White,true);
                string preview=Pilgrimage.GrowthText(link,Min(3,prior+1));
                MainLine(Mark(c.selected)+"    /    "+preview,441,Argent.White);
                MainLine("Each knight's rank after purchase",481,Argent.Blue,true);
                string changes="";
                for(int i=0;i<c.knights.Length;i++)
                {
                    if(c.knights[i].dead)continue;
                    int n=(c.Effective(i)>>(link*2))&3;
                    changes+=Mark(i)+(n==3?"   capped":$"   {n} to {n+1}")+"      ";
                }
                MainLine(changes.TrimEnd(),515,Argent.Muted);
            }

            if(link>=0 && c.stage<5)
            {
                string partner=item>0?Pilgrimage.evolutions[link]:Pilgrimage.SigilName(relic);
                string source="";
                if(item<0)source=active?"Equipped":(c.owned&relic)!=0?"Stored":"Not owned";
                else if(((c.purchased>>(link*2))&3)>0)source="All knights";
                else foreach(var k in c.knights)
                    if(!k.dead && k.specialty==link){source=k.Role;break;}
                LinkLine("Pair with "+partner,404,Argent.Violet,true);
                LinkLine(link==0?"Heavy blasts mark surviving enemies.":Pilgrimage.GrowthLink(link),441,Argent.White);
                bool enabled=item<0 || inventory?active:ready;
                bool selectedHasRank=item<0 || ((c.Effective(c.selected)>>(link*2))&3)>0;
                bool linked=enabled && selectedHasRank;
                bool alreadyLinked=active && ((c.Effective(c.selected)>>(link*2))&3)>0;
                string status=linked?alreadyLinked?"Active":"Activates on purchase":
                    enabled && source!=""?"Deploy the "+source:"Pair inactive";
                string need=item<0?partner+"   /   "+source:source==""?"Buy a rank of "+partner+" to link.":
                    enabled?source+"   /   "+partner:"Equip "+StockName(item)+" to link with "+partner+".";
                LinkLine(status,481,linked?Argent.Green:Argent.Muted,true);
                LinkLine(need,515,Argent.Muted);
            }
            else if(c.stage==5 && item<0)
            {
                LinkLine("Waves only",404,Argent.Pink,true);
                LinkLine("This rank has no effect against Vesper.",441,Argent.White);
                LinkLine("Save your fragments for relics or a recruit.",481,Argent.Muted);
            }
            else
            {
                string tip=item switch{
                    1=>"Hit a mark with a heavy attack to break it.",
                    2=>"Blink just before a hit to leave an echo.",
                    4=>"No biters here. Vesper resists the pull.",
                    8=>"Use Gravity to mark foes, then Blink through.",
                    16=>"After Gravity, use a heavy attack to break a mark.",
                    32=>"Blink at impact, then land a heavy in 5s.",
                    64=>"Use Phantom, then chain two slashes in 5s.",
                    _=>"Pull two foes. Strike one within 4s."
                };
                LinkLine("How to use",404,Argent.Blue,true);
                LinkLine(tip,441,Argent.White);
                if(item==32)LinkLine("The awakening requires Glass Wake traps.",481,Argent.Muted);
                else if(item==4)LinkLine("Awaken to interrupt a healer during the ward.",481,Argent.Muted);
                else if(c.stage==5)LinkLine("Evolution pairs only work during waves.",481,Argent.Muted);
            }
        }

        void DrawArmory()
        {
            var c=data.campaign;
            var s=c.shop;
            Fill(new Rect(0,0,width,720),new Color(.01f,.011f,.031f,.74f));
            if(s.visit==0){ DrawLockedArmory(); return; }
            if(confirmingTrade){ DrawCircuit(c); return; }
            float x=BenchLeft,w=BenchWidth;
            Argent.Mist(new Rect(Mid-w*.78f,-205,w*1.56f,1120),.84f);
            Argent.Crown(Mid,30,404,Argent.Violet);
            Text("The Armory",new Rect(Mid-190,43,380,56),42,Argent.White,true);
            Argent.Icon("shard",new Rect(x+38,41,27,32),Argent.Blue);
            Text(c.cash+(c.cash==1?" fragment":" fragments"),new Rect(x+76,35,182,41),22,Argent.White,true,TextAnchor.MiddleLeft);
            Text(s.visit==5?"Final visit":$"Visit {s.visit} of 5",new Rect(x+76,69,182,24),16,Argent.Muted,false,TextAnchor.MiddleLeft);
            Text($"Corruption   {c.corruption}/4",new Rect(x+w-314,44,153,37),18,Argent.Muted,true);
            for(int i=0;i<4;i++)
                Argent.Jewel(x+w-141+i*30,62,21,i<c.corruption?Argent.Pink:Argent.Muted);
            DrawOffers(c);
            DrawLoadout(c);
            Argent.Rule(x+32,394,w-64,Argent.Blue);
            int item=Inspected;
            InspectOffer(c,item);
            bool equipped=inventory && (item&c.equipped)!=0;
            Trade action=inventory?equipped?Trade.Store:Trade.Equip:Trade.Buy;
            string locked=TradeLock(action);
            string primary=inventory?equipped?"Store":"Equip":item==0?"Sold":
                c.cash>=s.prices[rack]?$"Buy   /   {c.cash-s.prices[rack]} left":$"Need {s.prices[rack]-c.cash} more";
            ShopAction(0,Shortcut("Enter","A"),primary,locked=="");
            if(inventory || s.visit<5)
            {
                bool awake=inventory && (c.awakened&item)!=0;
                string extra=inventory?awake?"Awakened":"Awaken":item!=0 && item==s.reserved?"Release":"Reserve";
                ShopAction(1,"X",extra,TradeLock(inventory?Trade.Awaken:Trade.Reserve)=="");
            }
            ShopAction(2,Shortcut("R","Y"),s.rolls>=2?"Rerolls spent":
                s.voucher?"Reroll free":$"Reroll   /   {s.Fee}",TradeLock(Trade.Reroll)=="");
            ShopAction(3,Shortcut("Esc","B"),"Back");

            string guide=inventory?"Store or equip for free. Awakening uses this visit's circuit.":
                s.voucher?"Crossing reward   /   Your first reroll is free. The next costs 2 fragments.":
                s.visit==5?"Final visit   /   Take relics into the Heart. Evolution ranks only affect waves.":
                s.reserved!=0?StockName(s.reserved)+" stays through rerolls and carries into the next shop.":
                "Reserve one offer for free. It stays through rerolls and into the next shop.";
            if(data.run!=null)guide="Finish your expedition before changing the order's build.";
            else if(inventory && locked!="")guide=locked;
            else if(inventory && TradeLock(Trade.Awaken)!="")guide=TradeLock(Trade.Awaken);
            if(tradeNote!="")guide=tradeNote;
            Text(guide,new Rect(x+38,639,w-298,32),18,tradeNote!=""?Argent.Blue:Argent.Muted,false,TextAnchor.MiddleLeft);
            Text(Shortcut("Arrows","D-pad")+"    Browse",new Rect(x+w-228,639,190,32),18,Argent.White,true,TextAnchor.MiddleRight);
        }
    }
}
