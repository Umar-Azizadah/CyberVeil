using System;
using Cut = CyberVeil.Colossus.ArmoryMounts.Cut;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class HollowNave
    {
        readonly Texture2D[] insignia=new Texture2D[16];
        int rack, kept, tradeAt;
        bool inventory, confirmingTrade, tradeKeys, secondOption;
        string tradeNote;
        Trade pendingTrade;
        readonly ArmoryMounts mounts=new();
        GUIStyle script;
        static readonly Color charcoal=new Color32(34,27,51,255), plum=new Color32(102,47,140,255),
            sapphire=new Color32(37,73,144,255), berry=new Color32(144,30,89,255);

        float BenchWidth => Min(1216,width-40);
        float BenchLeft => Mid-BenchWidth/2;
        float PageWidth => Max(306,BenchWidth*.29f);
        float PageLeft => BenchLeft+BenchWidth-PageWidth;
        float Shelf => PageLeft-BenchLeft-28;
        // Keep the order of the saved slots. Vacant stations never take up screen space.
        int CardCount => Campaign.Living+2;
        int SlotAt(int card)
        {
            var knights=Campaign.knights;
            for(int i=0;i<knights.Length;i++)
                if(!knights[i].dead && card--==0)return i;
            return 4+card;
        }
        float CardGap => CardCount>4?9:14;
        float RackWidth => (Shelf-CardGap*(CardCount-1))/CardCount;
        Rect RackRect(int i) => new(BenchLeft+i*(RackWidth+CardGap),!inventory && rack==i?136:150,RackWidth,350);
        Rect Projects => new(BenchLeft+Shelf*.443f,562,Shelf*.25f,54);
        bool ProjectsOffered => Campaign.stage<5 && (!Campaign.forge || Campaign.stage==1 && !Campaign.salvage);
        bool Choosing => confirmingTrade && (pendingTrade==Trade.Buy || pendingTrade==Trade.Salvage || pendingTrade==Trade.Forge);
        Rect OptionCard(bool second) => new(Mid+(second?9:-340),244,331,198);
        float BeltSpace => Shelf*.425f;
        int Places => Max(3,ExpeditionStore.UsedSlots(Campaign.owned));
        Rect KeptRect(int i)
        {
            float step=Min(67,(BeltSpace-12)/Places);
            return new Rect(BenchLeft+20+(BeltSpace-step*Places)*.5f+i*step,550,step,56);
        }
        Rect SocketRect => new(BenchLeft+24,607,BeltSpace-7,34);
        Rect TradeButton(int i)
        {
            if(confirmingTrade)return new Rect(Mid+(i==0?-296:8),514,288,52);
            if(data.campaign.shop.visit==0)return new Rect(Mid-121,502,242,50);
            return i switch{
                0=>new Rect(PageLeft+27,551,PageWidth-54,60),
                1=>new Rect(PageLeft+30,613,PageWidth-60,40),
                2=>new Rect(BenchLeft+Shelf*.72f,561,Shelf*.245f,55),
                _=>new Rect(BenchLeft,663,130,45)
            };
        }
        string TradeKey(string key,string button) => pad?button+"   ":tradeKeys?key+"   ":"";
        string TradeBack => pad||tradeKeys?CourtCancel:"";
        static string StockName(int item) => item>0?Pilgrimage.SigilName(item):Pilgrimage.TechName(ExpeditionStore.Line(item),1);
        static bool Rare(int item) => item==128 || item==256;
        static bool Evolution(CampaignData c,int item) =>
            item<0 && ((c.Effective(ExpeditionStore.Owner(item))>>(2*ExpeditionStore.Line(item)))&3)==1;
        static string Recipient(CampaignData c,int item) => c.knights[ExpeditionStore.Owner(item)].Role;
        static bool CanReserve(ShopData shop) => shop.visit>=2 && shop.visit<5;

        void EnterArmory()
        {
            rack=kept=0;
            tradeKeys=Keyboard.current?.enterKey.wasPressedThisFrame==true;
            confirmingTrade=inventory=false;
            tradeNote="";
            tradeAt=data.revision;
        }

        void DisposeArmory()
        {
            mounts.Release();
            foreach(var plate in insignia)if(plate)Destroy(plate);
        }

        static int InventoryItem(int mask,int index)
        {
            for(int item=1;item<=512;item*=2)
                if((mask&item)!=0 && index--==0)return item;
            return 0;
        }

        int Inspected => inventory?InventoryItem(data.campaign.owned,kept):data.campaign.shop.stock[SlotAt(rack)];

        void TickArmory()
        {
            var keys=Keyboard.current;
            var gp=Gamepad.current;
            bool click=Mouse.current?.leftButton.wasPressedThisFrame==true;
            if(click || Mouse.current?.delta.ReadValue().sqrMagnitude>.5f)tradeKeys=false;
            else if(keys?.anyKey.wasPressedThisFrame==true)tradeKeys=true;
            bool ok=keys?.enterKey.wasPressedThisFrame==true || gp?.buttonSouth.wasPressedThisFrame==true;
            bool back=keys?.escapeKey.wasPressedThisFrame==true || gp?.buttonEast.wasPressedThisFrame==true ||
                gp?.startButton.wasPressedThisFrame==true || Mouse.current?.rightButton.wasPressedThisFrame==true;
            bool extra=keys?.xKey.wasPressedThisFrame==true || gp?.buttonWest.wasPressedThisFrame==true;
            bool reroll=keys?.rKey.wasPressedThisFrame==true || gp?.buttonNorth.wasPressedThisFrame==true;
            bool socket=keys?.fKey.wasPressedThisFrame==true || gp?.leftShoulder.wasPressedThisFrame==true;
            bool projects=keys?.gKey.wasPressedThisFrame==true || gp?.rightShoulder.wasPressedThisFrame==true;
            if(gp!=null && (gp.buttonNorth.wasPressedThisFrame || gp.leftShoulder.wasPressedThisFrame ||
                gp.rightShoulder.wasPressedThisFrame))pad=true;
            bool Hit(Rect r)=> click && r.Contains(pointer);
            if(back || Hit(TradeButton(3)))
            {
                if(confirmingTrade){ confirmingTrade=false;tradeNote=""; }
                else Open(View.None);
                return;
            }
            var c=data.campaign;
            if(c.shop.visit==0)return;
            bool next=keys?.rightArrowKey.wasPressedThisFrame==true || keys?.tabKey.wasPressedThisFrame==true ||
                gp?.dpad.right.wasPressedThisFrame==true;
            bool previous=keys?.leftArrowKey.wasPressedThisFrame==true || gp?.dpad.left.wasPressedThisFrame==true;
            if(confirmingTrade)
            {
                if(Choosing)
                {
                    if(next || previous)secondOption=!secondOption;
                    if(Hit(OptionCard(false)))secondOption=false;
                    if(Hit(OptionCard(true)))secondOption=true;
                    if(pendingTrade!=Trade.Buy){
                        if(c.forge)secondOption=true;
                        if(c.stage!=1 || c.salvage)secondOption=false;
                        pendingTrade=secondOption?Trade.Salvage:Trade.Forge;
                    }
                }
                if(ok || Hit(TradeButton(0)))MakeTrade(pendingTrade==Trade.Buy && secondOption?Trade.Alternate:pendingTrade);
                return;
            }
            if(ProjectsOffered && (projects || Hit(Projects)))
            {
                tradeNote="";
                pendingTrade=c.forge?Trade.Salvage:Trade.Forge;
                secondOption=c.forge;
                confirmingTrade=true;
                sound.Cue("ui");
                return;
            }
            int count=ExpeditionStore.UsedSlots(c.owned);
            bool vertical=keys?.downArrowKey.wasPressedThisFrame==true || keys?.upArrowKey.wasPressedThisFrame==true ||
                gp?.dpad.down.wasPressedThisFrame==true || gp?.dpad.up.wasPressedThisFrame==true;
            if(next || previous || vertical)
            {
                if(vertical)inventory=!inventory && count>0;
                else if(inventory)kept=(kept+(next?1:count-1))%count;
                else rack=(rack+(next?1:CardCount-1))%CardCount;
                tradeNote="";
                sound.Cue("ui");
                return;
            }
            for(int i=0;i<CardCount;i++)
                if(Hit(RackRect(i))){rack=i;inventory=false;tradeNote="";sound.Cue("ui");return;}
            for(int i=0;i<count;i++)
                if(Hit(KeptRect(i))){kept=i;inventory=true;tradeNote="";sound.Cue("ui");return;}
            if(c.slots==2 && Hit(KeptRect(2)) && count<=2){
                MakeTrade(Trade.Socket);
                return;
            }
            bool equipped=(Inspected&c.equipped)!=0;
            if(Inspected!=0 && (ok || Hit(TradeButton(0))))MakeTrade(!inventory?Trade.Buy:equipped?Trade.Store:Trade.Equip);
            else if(Inspected!=0 && (inventory?(c.awakened&Inspected)==0:CanReserve(c.shop)) && (extra || Hit(TradeButton(1))))
                MakeTrade(inventory?Trade.Awaken:Trade.Reserve);
            else if(reroll || Hit(TradeButton(2)))MakeTrade(Trade.Reroll);
            else if(socket || c.slots==2 && c.powers==3 && Hit(SocketRect))MakeTrade(Trade.Socket);
        }

        string TradeLock(Trade action)
        {
            var c=data.campaign;
            var s=c.shop;
            if(store.Blocked)return store.Notice;
            if(data.run!=null)return "Equipment is locked until this expedition ends.";
            if(c.Extinct)return "The order has fallen.";
            if(c.Complete)return "This campaign is closed.";
            if(s.visit==0)return "Clear the Nave to unlock the Armory.";
            if(action==Trade.Forge || action==Trade.Salvage){
                if(action==Trade.Forge && (c.forge || c.stage>=5))return "Forge unavailable.";
                if(action==Trade.Salvage && (c.salvage || c.stage!=1))return "Contract unavailable.";
                return c.cash<2?"You need "+(2-c.cash)+" more to invest.":"";
            }
            if(action==Trade.Reroll)
                return s.rolls>=2?"No rerolls left this visit.":!ExpeditionStore.CanReroll(data)?"No new offers available.":
                    c.cash<s.Fee?$"You need {s.Fee-c.cash} more to reroll.":"";
            int item=Inspected;
            if(action!=Trade.Socket && item==0)return "Select another offer.";
            if((action==Trade.Buy || action==Trade.Alternate) && c.cash<ExpeditionStore.Price(item))
                return $"You need {ExpeditionStore.Price(item)-c.cash} more to buy {StockName(item)}.";
            if(action==Trade.Reserve && !CanReserve(s))return "Reservations require the first wing and a future visit.";
            if(action==Trade.Equip && ExpeditionStore.UsedSlots(c.equipped)>=c.slots)return "Store a relic to free a socket.";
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
            if(!confirmingTrade && (action==Trade.Awaken || action==Trade.Socket || action==Trade.Buy && Evolution(Campaign,item)))
            {
                confirmingTrade=true;
                pendingTrade=action;
                secondOption=false;
                sound.Cue("ui");
                waitRelease=true;
                return;
            }
            confirmingTrade=false;
            if(!store.TryTrade(ref data,tradeAt,action,action==Trade.Forge || action==Trade.Salvage?0:item))
            {
                tradeNote=string.IsNullOrEmpty(store.Notice)?"The order changed. Reopen the Armory.":store.Notice;
                return;
            }
            tradeAt=data.revision;
            var c=data.campaign;
            if(action==Trade.Buy && item>0)kept=ExpeditionStore.UsedSlots(c.owned&(item-1));
            tradeNote=action switch
            {
                Trade.Forge=>"Forge restored. First reroll free each visit.",
                Trade.Salvage=>"Salvage secured. Each optional objective pays one more fragment.",
                Trade.Reserve=>c.shop.reserved!=0?"Kept through rerolls and the next visit.":"Reservation released.",
                Trade.Reroll=>c.shop.reserved!=0?$"{StockName(c.shop.reserved)} stays reserved.":"",
                Trade.Socket=>"Third socket unlocked. One circuit darkened.",
                Trade.Awaken=>StockName(item)+" awakened. One circuit darkened.",
                Trade.Equip=>StockName(item)+" equipped.",
                Trade.Store=>StockName(item)+" stored.",
                _=>item<0?Recipient(c,item)+" learned "+Pilgrimage.TechName(ExpeditionStore.Line(item),
                    (c.Effective(ExpeditionStore.Owner(item))>>(2*ExpeditionStore.Line(item)))&3)+".":
                    StockName(item)+((c.equipped&item)!=0?" equipped.":" stored.")
            };
            sound.Cue(action==Trade.Awaken?"surge":action==Trade.Buy?"secret":"ui");
            waitRelease=true;
        }

        void Illustration(int item,float x,float y,float size)
        {
            // Ten shared relics and six technique illustrations, independent of owner.
            int index=item>0?ExpeditionStore.UsedSlots(item-1):10+ExpeditionStore.Line(item);
            if(!insignia[index])insignia[index]=ArmoryIcons.Draw(item>0?item:9-index);
            GUI.DrawTexture(new Rect(x-size*.5f,y-size*.5f,size,size),insignia[index]);
        }

        static string Recall(CampaignData c) => c.wing==1?"the Lung's piston":"the Orchard's charge";

        static string CircuitRisk(CampaignData c)
        {
            int level=c.corruption+1;
            if(level==4)return (c.stage==4?$"Spine brings 3 waves of {ExpeditionStore.PackSize(4,false,1,level)}. ":"")+"The Heart recalls "+Recall(c)+".";
            if(c.stage==5)return "This circuit adds no danger at the Heart.";
            int zone=c.NextZone;
            int first=ExpeditionStore.PackSize(zone,false,1,level);
            string waves=zone<3?$"{first} then {ExpeditionStore.PackSize(zone,false,2,level)} enemies":
                $"{(zone==4?3:2)} waves of {first} enemies";
            string threat=level switch {
                1=>zone<3?"Couriers rally attackers.":"One extra foe per wave.", 2=>"Three can attack together.", _=>"Waves close in faster."
            };
            return waves+". "+threat;
        }

        static string EffectHint(int item) => item<0?ExpeditionStore.Line(item) switch {
            0=>"Piercing charge", 1=>"Chain lightning", 2=>"Orbiting blades",
            3=>"Blink combos", 4=>"Veil on finish", _=>"Riposte recovery"
        }:item switch{
            1=>"Third hit", 2=>"Echo strike", 4=>"Gather foes", 8=>"Slowing trail",
            16=>"Absorb damage", 32=>"Power for life", 64=>"Target switching",
            128=>"Two signatures", 256=>"Spectral strikes", _=>"Faster footwork"
        };

        void Type(string value,Rect r,int size,Color tint,bool strong=false,bool wrap=false,
                  TextAnchor align=TextAnchor.MiddleCenter)
        {
            script??=new GUIStyle{clipping=TextClipping.Clip};
            script.font=strong?serif:sans;
            script.fontStyle=strong?FontStyle.Bold:FontStyle.Normal;
            script.alignment=align;
            script.fontSize=size;
            script.wordWrap=wrap;
            script.normal.textColor=tint;
            caption.text=value;
            if(wrap){
                while(script.fontSize>13 && script.CalcHeight(caption,r.width)>r.height)script.fontSize--;
            }else{
                float w=script.CalcSize(caption).x;
                if(w>r.width)script.fontSize=Max(11,FloorToInt(size*r.width/w));
            }
            GUI.Label(r,caption,script);
        }

        void Price(float x,float y,int amount,Color tint)
        {
            Argent.Icon("shard",new Rect(x-22,y-14,22,28),Argent.Blue);
            Type(amount.ToString(),new Rect(x+1,y-18,22,36),24,tint,true);
        }

        void DrawOffers(CampaignData c)
        {
            for(int i=0;i<CardCount;i++){
                int slot=SlotAt(i);
                int item=c.shop.stock[slot];
                var r=RackRect(i);
                bool selected=!inventory && rack==i;
                bool hot=!pad && r.Contains(pointer);
                float x=r.center.x,y=r.y,w=r.width;
                Color color=item>0?Argent.Violet:Argent.Blue;
                Color main=selected?charcoal:Argent.White;
                Color tint=selected?(item>0?plum:sapphire):color;
                if(hot||selected)Argent.Shine(x,y+163,w*1.65f,548,new Color(color.r,color.g,1,.28f));
                mounts.Draw(r,selected?Cut.Ivory:Cut.Night);
                Argent.Jewel(x,y+r.height-2,36,hot?color:Argent.White);
                if(item==0){
                    Argent.Icon("check",new Rect(x-29,y+105,58,58),tint);
                    Type("Sold",new Rect(r.x+12,y+179,w-24,46),25,main,true);
                    continue;
                }
                mounts.Jewel(x,y+4,selected?54:45,item>0);
                bool reserved=c.shop.reserved==item;
                bool evolved=Evolution(c,item);
                string tag=item<0?Recipient(c,item):Rare(item)?"Rare relic":"Relic";
                if(Rare(item))Argent.Shine(x,y+96,w*1.7f,252,new Color(.98f,.58f,.18f,.32f));
                Type(tag,new Rect(r.x+8,y+27,w-16,29),18,Rare(item)&&!selected?new Color(1,.84f,.54f):tint,true);
                float size=Min(w-16,selected?139:127);
                if(!selected)Argent.Shine(x,y+119,w*1.3f,193,new Color(color.r,color.g,1,hot?.31f:.16f));
                Illustration(item,x,y+120,size);
                Type(StockName(item),new Rect(r.x+8,y+186,w-16,48),w<130?18:25,main,true,w<130);
                string detail=reserved?"Reserved":evolved?"Evolve":EffectHint(item);
                Type(detail,new Rect(r.x+10,y+235,w-20,46),17,reserved||evolved?tint:selected?charcoal:Argent.Muted,reserved||evolved,true);
                Price(x,y+306,c.shop.prices[slot],c.cash>=c.shop.prices[slot]?main:selected?berry:Argent.Red);
            }
        }

        void DrawLoadout(CampaignData c)
        {
            mounts.Draw(new Rect(BenchLeft,540,Shelf,108),Cut.Belt);
            int count=ExpeditionStore.UsedSlots(c.owned);
            int free=c.slots-ExpeditionStore.UsedSlots(c.equipped);
            for(int i=0;i<Places;i++){
                int item=InventoryItem(c.owned,i);
                var r=KeptRect(i);
                float x=r.center.x,y=r.center.y,side=Min(57,r.width-2);
                bool selected=inventory && kept==i;
                bool lit=selected||(!pad && r.Contains(pointer) && item!=0);
                bool active=(item&c.equipped)!=0;
                if(lit)Argent.Shine(x,y,side*2,90,new Color(.76f,.57f,1,.6f));
                Argent.Icon("socket",new Rect(x-side/2,y-side/2,side,side),
                    lit?Argent.White:active?Argent.Blue:new Color(.66f,.65f,.79f,.72f));
                if(item==0){
                    if(i>=c.slots)Argent.Icon("lock",new Rect(x-12,y-12,24,24),Argent.Muted);
                    continue;
                }
                GUI.color=active||lit?Color.white:new Color(.72f,.72f,.83f,.65f);
                Illustration(item,x,y,side*.72f);
                GUI.color=Color.white;
                if(active)Argent.Icon("check",new Rect(x-9,y+12,18,18),Argent.Blue);
                if((c.awakened&item)!=0)mounts.Jewel(x,y-19,15,true);
                if(selected)Argent.Jewel(x,y-29,13,Argent.Violet);
            }
            bool unlock=c.slots==2 && c.powers==3;
            string slots=unlock?TradeKey("F","LB")+"Open slot · "+ExpeditionStore.SocketPrice+" fragments":count==0?"Shared relics":
                $"{c.slots-free} of {c.slots} equipped";
            Type(slots,SocketRect,16,unlock?Argent.Blue:Argent.Muted,unlock);
            if(ProjectsOffered){
                bool over=!pad && Projects.Contains(pointer);
                mounts.Draw(Projects,over?Cut.Button:Cut.Reroll);
                Type(TradeKey("G","RB")+"Upgrades",new Rect(Projects.x+13,Projects.y,Projects.width-26,Projects.height),
                    19,over?Argent.White:Argent.Blue,true);
            }else Type(c.shop.visit==5?"Final visit":$"Visit {c.shop.visit} of 5",Projects,18,Argent.White,true);
            Rect reroll=TradeButton(2);
            bool enabled=TradeLock(Trade.Reroll)=="";
            var s=c.shop;
            bool hover=!pad && reroll.Contains(pointer);
            mounts.Draw(reroll,hover&&enabled?Cut.Button:Cut.Reroll);
            string label=s.rolls>=2?"Rerolls spent":s.voucher?"Reroll free":"Reroll";
            bool paid=!s.voucher && s.rolls<2;
            var area=reroll;
            area.x+=13;area.width-=paid?65:26;
            Type((enabled?TradeKey("R","Y"):"")+label,area,19,enabled?Argent.White:Argent.Muted,true);
            if(paid)Price(reroll.xMax-39,reroll.center.y,s.Fee,enabled?Argent.White:Argent.Muted);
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
            else Illustration(item,Mid,179,72);
            void Row(string label,int y,int size,Color tint,bool bold=false)=>
                Type(label,new Rect(x+35,y,670,35),size,tint,bold);
            Row(socket?"Open the third relic slot?":"Awaken "+StockName(item)+"?",218,31,Argent.White,true);
            Row(socket?"Equip one more relic.":Pilgrimage.SigilGift(item),260,22,Argent.Blue);
            string cost=socket?$"Spend {ExpeditionStore.SocketPrice} fragments, keep {c.cash-ExpeditionStore.SocketPrice}.  ":"";
            Row(cost+$"Corruption rises to {c.corruption+1} of 4",305,21,Argent.Pink,true);
            Argent.Rule(x+79,356,582,Argent.Violet);
            Row("Next expedition",367,21,Argent.White,true);
            Row(CircuitRisk(c),402,20,Argent.White);
            Row("Uses this visit’s circuit. Corruption lasts all campaign.",453,18,Argent.Muted);
            CourtAction(TradeButton(0),pad||tradeKeys?CourtOK:"",socket?"Open slot":"Awaken",Argent.Blue,true);
            CourtAction(TradeButton(3),TradeBack,"Cancel",lilac);
        }

        void DrawChoice(CampaignData c)
        {
            bool technique=pendingTrade==Trade.Buy;
            int item=Inspected;
            int line=technique?ExpeditionStore.Line(item):0;
            Argent.Panel(new Rect(Mid-370,115,740,492),Argent.Blue);
            Type(technique?"Evolve "+StockName(item):"Hollow Nave",new Rect(Mid-325,143,650,48),32,Argent.White,true);
            Type(technique?Recipient(c,item)+"   ·   Choose one permanent evolution":"Improvements last for the entire campaign",
                new Rect(Mid-325,193,650,30),19,Argent.Blue);
            for(int i=0;i<2;i++){
                bool right=i==1;
                var r=OptionCard(right);
                bool available=technique || (right?c.stage==1 && !c.salvage:!c.forge);
                bool selected=right==secondOption;
                if(available && !pad && r.Contains(pointer))Argent.Shine(r.center.x,r.center.y,411,285,new Color(.24f,.55f,1,.38f));
                mounts.Draw(r,selected?Cut.Ivory:Cut.Night);
                string title=technique?Pilgrimage.TechName(line,i+2):right?"Salvage contract":"Repair the forge";
                string text=technique?Pilgrimage.TechText(line,i+2):right?
                    "Bank one extra fragment for each optional objective. Three opportunities remain.":
                    "The first reroll each visit is free."+(c.shop.rolls>0?" Starts next visit.":" Starts now.");
                if(!available)text=right&&!c.salvage?"The contract was available after the Nave assault.":"Already secured.";
                Color ink=selected?charcoal:available?Argent.White:Argent.Muted;
                Color accent=selected?sapphire:available?Argent.Blue:Argent.Muted;
                Argent.Jewel(r.center.x,r.y+7,27,accent);
                Type(title,new Rect(r.x+18,r.y+26,r.width-36,35),24,accent,true);
                Type(text,new Rect(r.x+24,r.y+64,r.width-48,86),20,ink,false,true);
                if(available)Price(r.center.x,r.y+165,2,c.cash>=2?ink:selected?berry:Argent.Red);
            }
            string reason=TradeLock(pendingTrade);
            string hint=reason.Length>0?reason:"You keep "+Bounty(c.cash-2);
            Type(hint,new Rect(Mid-300,454,600,44),19,reason.Length>0?Argent.Pink:Argent.White);
            var btn=TradeButton(0);
            string verb=technique?"Learn "+Pilgrimage.TechName(line,secondOption?3:2):secondOption?"Sign contract":"Repair forge";
            if(reason.Length==0)CourtAction(btn,pad||tradeKeys?CourtOK:"",verb,Argent.Blue,true);
            else{
                mounts.Draw(btn,Cut.Inactive);
                Type(verb,btn,19,Argent.Muted,true);
            }
            CourtAction(TradeButton(3),TradeBack,"Cancel",lilac);
        }

        void DrawLockedArmory()
        {
            float x=Mid-369;
            Argent.Panel(new Rect(x,162,738,423),Argent.Blue);
            Argent.Icon("armory",new Rect(Mid-38,206,76,76),Argent.White);
            Text("Armory",new Rect(x,295,738,45),35,Argent.White,true);
            Argent.Rule(Mid-150,366,300,Argent.Blue);
            Text("Clear the Nave to unlock the Armory and earn 5 fragments.",new Rect(x+48,398,642,38),21,Argent.Blue);
            CourtAction(TradeButton(3),TradeBack,"Back",lilac);
        }

        void InspectOffer(CampaignData c,int item)
        {
            var s=c.shop;
            float x=PageLeft+32,w=PageWidth-64,mid=x+w/2;
            mounts.Draw(new Rect(PageLeft,112,PageWidth,564),Cut.Folio);
            Argent.Jewel(mid,668,39,Argent.White);
            void Row(string label,int y,int h,int size,Color tint,bool bold=false,bool wrap=false) =>
                Type(label,new Rect(x,y,w,h),size,tint,bold,wrap);
            void Divider(int y){
                Fill(new Rect(x,y,w,1),new Color(.19f,.14f,.32f,.28f));
                Argent.Icon("facet",new Rect(mid-6,y-6,12,12),plum);
            }

            if(item==0){
                Argent.Icon("check",new Rect(mid-32,222,64,64),sapphire);
                Row("Sold",292,54,33,charcoal,true);
                if(tradeNote!="")Row(tradeNote,358,72,20,charcoal,false,true);
                return;
            }
            bool relic=item>0;
            bool equipped=relic && (c.equipped&item)!=0;
            bool awake=relic && (c.awakened&item)!=0;
            bool fits=ExpeditionStore.UsedSlots(c.equipped)<c.slots;
            bool evolution=Evolution(c,item);
            string state=inventory?equipped?"Equipped":"Stored":relic?
                (Rare(item)?"Rare":"Guild")+" relic   ·   "+(fits?"Equip on purchase":"Store on purchase"):
                Recipient(c,item)+(evolution?"   ·   Evolution":"   ·   Technique");
            Row(StockName(item),145,48,33,charcoal,true);
            Row(state,190,30,17,relic?plum:sapphire,true);
            string benefit=relic?Pilgrimage.SigilBase(item):Pilgrimage.TechText(ExpeditionStore.Line(item),1);
            Row(benefit,222,78,20,charcoal,false,true);
            Divider(311);
            if(relic){
                Illustration(item,mid,356,69);
                Row(awake?"Awakened":"Awaken    +1 corruption",393,32,19,berry,true);
                Row(Pilgrimage.SigilGift(item),428,64,18,charcoal,false,true);
            }else{
                int line=ExpeditionStore.Line(item);
                Row(evolution?"Choose one branch":"Later evolutions",316,32,17,sapphire,true);
                for(int i=0;i<2;i++){
                    Row(Pilgrimage.TechName(line,2+i),348+i*74,25,18,plum,true);
                    Row(Pilgrimage.TechText(line,2+i),373+i*74,46,16,charcoal,false,true);
                }
            }
            Divider(500);

            Trade action=inventory?equipped?Trade.Store:Trade.Equip:Trade.Buy;
            string reason=TradeLock(action);
            int balance=c.cash-s.prices[SlotAt(rack)];
            string hint=reason!=""?reason:inventory?"":
                "You keep "+Bounty(balance);
            Row(hint,504,43,16,reason==""?charcoal:berry,false,true);
            var buy=TradeButton(0);
            bool enabled=reason=="";
            if(enabled&&!pad && buy.Contains(pointer)){
                buy.y-=2;
                Argent.Shine(mid,buy.center.y,buy.width*1.5f,135,new Color(.22f,.43f,.95f,.36f));
            }
            mounts.Draw(buy,enabled?Cut.Button:Cut.Inactive);
            string verb=inventory?equipped?"Store":"Equip":evolution?"Evolve":relic?"Buy":"Learn";
            if(!inventory){
                buy.width-=48;
                Price(mid+Min(77,w*.32f),buy.center.y,s.prices[SlotAt(rack)],Argent.White);
            }
            Type((enabled?TradeKey("Enter","A"):"")+verb,buy,23,enabled?Argent.White:Argent.Muted,true);
            if(inventory?!awake:CanReserve(s)){
                var alt=TradeButton(1);
                bool valid=TradeLock(inventory?Trade.Awaken:Trade.Reserve)=="";
                string extra=inventory?"Awaken":item==s.reserved?"Release offer":"Reserve for later";
                Type((valid?TradeKey("X","X"):"")+extra,alt,17,valid?plum:charcoal,true);
                if(valid && !pad && alt.Contains(pointer))Fill(new Rect(mid-71,646,142,1),plum);
            }
        }

        void DrawArmory()
        {
            var c=data.campaign;
            var s=c.shop;
            Fill(new Rect(0,0,width,720),new Color(.018f,.016f,.052f,.88f));
            if(s.visit==0){DrawLockedArmory();return;}
            if(Choosing){DrawChoice(c);return;}
            if(confirmingTrade){DrawCircuit(c);return;}
            float x=BenchLeft,w=BenchWidth;
            Argent.Shine(Mid,301,w*1.5f,1010,new Color(.32f,.23f,.55f,.19f));
            Type("Armory",new Rect(Mid-196,12,392,67),51,Argent.White,true);
            Argent.Crown(Mid,92,302,Argent.Violet);
            Argent.Icon("shard",new Rect(x+9,34,42,49),Argent.Blue);
            Type(c.cash.ToString(),new Rect(x+52,27,53,63),35,Argent.White,true);
            Type(c.cash==1?"Fragment":"Fragments",new Rect(x+111,43,136,30),19,Argent.White,true,false,TextAnchor.MiddleLeft);
            for(int i=0;i<4;i++)Argent.Jewel(x+w-142+36*i,44,29,i<c.corruption?Argent.Pink:Argent.Muted);
            Type("Corruption",new Rect(x+w-178,63,180,27),16,Argent.Muted);
            DrawOffers(c);
            DrawLoadout(c);
            InspectOffer(c,Inspected);
            CourtAction(TradeButton(3),TradeBack,"Back",lilac);
            string guide=tradeNote;
            if(!pad && !tradeKeys){
                for(int i=0;i<ExpeditionStore.UsedSlots(c.owned);i++)
                    if(KeptRect(i).Contains(pointer))guide=StockName(InventoryItem(c.owned,i));
                if(c.slots==2 && c.powers==3 && SocketRect.Contains(pointer))guide="+1 corruption";
            }
            if(guide=="" && inventory && (c.awakened&Inspected)==0 && data.run==null &&
                (tradeKeys || pad || TradeButton(1).Contains(pointer)))guide=TradeLock(Trade.Awaken);
            if(guide!="")Type(guide,new Rect(x+151,663,Shelf-151,45),17,tradeNote!=""?Argent.Blue:Argent.Muted,false,false,TextAnchor.MiddleRight);
        }
    }
}
