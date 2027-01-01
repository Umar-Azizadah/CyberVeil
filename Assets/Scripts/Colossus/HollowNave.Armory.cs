using System;
using Cut = CyberVeil.Colossus.ArmoryMounts.Cut;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class HollowNave
    {
        readonly Texture2D[] insignia=new Texture2D[135];
        int rack, kept, tradeAt;
        bool inventory, confirmingTrade, tradeKeys;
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
        float RackWidth => (Shelf-42)/4;
        Rect RackRect(int i) => new(BenchLeft+i*(RackWidth+14),!inventory && rack==i?136:150,RackWidth,350);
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
        static int LinkId(int item) => item>0?item:Pilgrimage.links[-item-1];
        static string StockName(int item) => item>0?Pilgrimage.SigilName(item):Pilgrimage.evolutions[-item-1];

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
            if(click || Mouse.current?.delta.ReadValue().sqrMagnitude>.5f)tradeKeys=false;
            else if(keys?.anyKey.wasPressedThisFrame==true)tradeKeys=true;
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
            if(c.slots==2 && Hit(KeptRect(2)) && count<=2){
                MakeTrade(Trade.Socket);
                return;
            }
            bool equipped=(Inspected&c.equipped)!=0;
            if(Inspected!=0 && (ok || Hit(TradeButton(0))))MakeTrade(!inventory?Trade.Buy:equipped?Trade.Store:Trade.Equip);
            else if(Inspected!=0 && (inventory?(c.awakened&Inspected)==0:c.shop.visit<5) && (extra || Hit(TradeButton(1))))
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
                Trade.Reserve=>c.shop.reserved!=0?"Kept through rerolls and the next visit.":"Reservation released.",
                Trade.Reroll=>c.shop.reserved!=0?$"{StockName(c.shop.reserved)} stays reserved.":"",
                Trade.Socket=>"Third socket unlocked. One circuit darkened.",
                Trade.Awaken=>StockName(item)+" awakened. One circuit darkened.",
                Trade.Equip=>StockName(item)+" equipped.",
                Trade.Store=>StockName(item)+" stored.",
                _=>StockName(item)+(item<0?" improved for the order.":(c.equipped&item)!=0?" equipped.":" stored.")
            };
            sound.Cue(action==Trade.Awaken?"surge":action==Trade.Buy?"secret":"ui");
            waitRelease=true;
        }

        void Illustration(int item,float x,float y,float size)
        {
            // Positive IDs are relic bit masks. Store the six negative rank IDs above them.
            int index=item>0?item:128-item;
            if(!insignia[index])insignia[index]=ArmoryIcons.Draw(item);
            GUI.DrawTexture(new Rect(x-size*.5f,y-size*.5f,size,size),insignia[index]);
        }

        static string Recall(CampaignData c) => c.wing==1?"the Lung's piston":"the Orchard's charge";

        static string CircuitRisk(CampaignData c)
        {
            int level=c.corruption+1;
            string gift=level switch {
                2=>"Surge marks enemies. ", 3=>"Ripostes echo. ", 4=>"Surge repeats a break. ", _=>""
            };
            if(level==4)return gift+(c.stage==4?$"Spine brings 3 waves of {ExpeditionStore.PackSize(4,false,1,level)}. ":"")+"The Heart recalls "+Recall(c)+".";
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
            for(int i=0;i<4;i++){
                int item=c.shop.stock[i];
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
                string tag=reserved?"Reserved":item>0?"Relic":c.stage==5?"Waves only":"Evolution";
                Type(tag,new Rect(r.x+12,y+27,w-24,29),16,tint,true);
                float size=Min(w-22,selected?139:127);
                if(!selected)Argent.Shine(x,y+119,w*1.3f,193,new Color(color.r,color.g,1,hot?.31f:.16f));
                Illustration(item,x,y+122,size);
                Type(StockName(item),new Rect(r.x+13,y+192,w-26,43),26,main,true);
                Type(EffectHint(item),new Rect(r.x+19,y+235,w-38,48),18,selected?charcoal:Argent.Muted,false,true);
                Price(x,y+306,c.shop.prices[i],c.cash>=c.shop.prices[i]?main:selected?berry:Argent.Red);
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
            float mid=BenchLeft+Shelf*.578f;
            var title=new Rect(mid-Shelf*.13f,572,Shelf*.26f,40);
            string context=c.shop.visit==5?"Final visit":$"Visit {c.shop.visit} of 5";
            if(!pad && !tradeKeys){
                for(int i=0;i<count;i++)
                    if(KeptRect(i).Contains(pointer))context=StockName(InventoryItem(c.owned,i));
                if(unlock && SocketRect.Contains(pointer))context="+1 corruption";
            }
            Type(context,title,18,Argent.White,true);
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
                Row("Purchased",292,54,33,charcoal,true);
                if(tradeNote!="")Row(tradeNote,358,72,20,charcoal,false,true);
                return;
            }
            bool relic=item>0;
            int link=relic?Array.IndexOf(Pilgrimage.links,item):-item-1;
            int partner=LinkId(item);
            bool equipped=(c.equipped&partner)!=0;
            bool awake=(c.awakened&partner)!=0;
            bool fits=ExpeditionStore.UsedSlots(c.equipped)<c.slots && ExpeditionStore.HasMarkSource(c,c.equipped|partner);
            int current=link<0?0:(c.Effective(c.selected)>>(2*link))&3;
            int shared=link<0?0:(c.purchased>>(2*link))&3;
            string state=inventory?equipped?"Equipped":"Stored":relic?fits?"Equips on purchase":"Goes into storage":
                c.stage==5?"Waves only":$"Guild rank {shared} to {shared+1}";
            Row(StockName(item),145,48,33,charcoal,true);
            Row(state,190,30,17,relic?plum:sapphire,true);
            string benefit=item==1?"Every third slash marks a foe. Heavy hits break the mark for 45% more damage.":
                relic?Pilgrimage.SigilBase(item):Pilgrimage.GrowthText(link,Min(3,current+1));
            Row(benefit,225,76,19,charcoal,false,true);
            Divider(310);
            if(link>=0 && c.stage<5){
                int pair=relic?-link-1:partner;
                bool ready=relic?(inventory?equipped:fits)&&current>0:equipped;
                string status=ready?"Works with ":"Pair with ";
                Illustration(pair,x+24,359,51);
                Type(status+StockName(pair),new Rect(x+55,322,w-55,30),19,plum,true,false,TextAnchor.MiddleLeft);
                string synergy=link==0?"Heavy blasts mark survivors.":Pilgrimage.GrowthLink(link);
                Type(synergy,new Rect(x+55,350,w-55,48),17,charcoal,false,true,TextAnchor.MiddleLeft);
            }else{
                string tip=item switch{
                    1=>"Break a mark with a charged strike.",
                    2=>"Blink just before impact to strike back.",
                    4=>"Vesper resists the pull. Awaken to interrupt healers.",
                    8=>"Mark enemies with Gravity, then Blink through them.",
                    16=>"Cast Gravity, then hit a marked foe with a heavy attack.",
                    32=>"Land a heavy hit within 5 seconds of a perfect Blink.",
                    64=>"Cast Phantom, then chain two slashes within 5 seconds.",
                    128=>"Pull two foes. Strike one within 4 seconds.",
                    _=>"Wave ranks have no effect against Vesper."
                };
                Row(tip,320,76,18,relic?charcoal:berry,false,true);
            }
            Divider(405);
            if(relic){
                Row(awake?"Awakened":"Awaken    +1 corruption",414,32,18,berry,true);
                Row(Pilgrimage.SigilGift(item),447,52,17,charcoal,false,true);
            }else{
                Row("After purchase",416,30,18,sapphire,true);
                string ranks="";
                for(int i=0;i<c.knights.Length;i++){
                    if(c.knights[i].dead)continue;
                    int rank=(c.Effective(i)>>(2*link))&3;
                    ranks+=Mark(i)+(rank==3?" capped":$" {rank} to {rank+1}")+"     ";
                }
                Row(ranks.TrimEnd(),446,54,17,charcoal,false,true);
            }

            Trade action=inventory?equipped?Trade.Store:Trade.Equip:Trade.Buy;
            string reason=TradeLock(action);
            int balance=c.cash-s.prices[rack];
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
            string verb=inventory?equipped?"Store":"Equip":"Buy";
            if(!inventory){
                buy.width-=48;
                Price(mid+59,buy.center.y,s.prices[rack],Argent.White);
            }
            Type((enabled?TradeKey("Enter","A"):"")+verb,buy,23,enabled?Argent.White:Argent.Muted,true);
            if(inventory?!awake:s.visit<5){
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
            string guide=Inspected==0?"":tradeNote;
            if(guide=="" && inventory && (c.awakened&Inspected)==0 && data.run==null &&
                (tradeKeys || pad || TradeButton(1).Contains(pointer)))guide=TradeLock(Trade.Awaken);
            if(guide!="")Type(guide,new Rect(x+151,663,Shelf-151,45),17,tradeNote!=""?Argent.Blue:Argent.Muted,false,false,TextAnchor.MiddleRight);
        }
    }
}
