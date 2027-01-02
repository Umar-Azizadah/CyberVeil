using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        static readonly Color slate=new Color32(22,28,37,248),inset=new Color32(39,49,65,246);
        int draftIndex;
        int[] shownOffers;

        static readonly Color seaglass=new Color32(102,239,209,255),blush=new Color32(255,157,171,255);
        internal static string SigilName(int id)=>id switch{
            32=>"Hollow Crown",64=>"Heartwire",128=>"Spare Spring",256=>"Choir of Steel",512=>"Feathersteel",
            _=>LegacyName(id)
        };
        internal static string SigilBase(int id)=>id switch{
            1=>"Hit the same foe 3 times for 30 extra damage.",
            2=>"After Blink, repeat 30% of your next axe hit.",
            4=>"Finishers pull smaller foes together.",
            8=>"Blink leaves a slowing trail for 2 seconds.",
            16=>"Block 12 damage every 12 seconds of combat.",
            32=>"+20% axe damage. Lose 15 maximum life.",
            64=>"Switch targets to carry 35% of the last hit.",
            128=>"Store a second signature charge.",
            256=>"Surge echoes your combo finishers.",
            _=>"Move faster while swinging your axes."
        };
        internal static string SigilGift(int id)=>id switch{
            1=>"The third blow interrupts ordinary foes.",
            2=>"The echo repeats 50% damage.",
            4=>"Finishers also grant 5 Veil.",
            8=>"Cross your trail to sprint briefly.",
            16=>"The shield prevents stagger too.",
            32=>"Raise the damage bonus to 30%.",
            64=>"Carried damage also slows the target.",
            128=>"Recover a use when pressing on.",
            256=>"Also echo the opening slash.",
            _=>"Move faster while charging a heavy."
        };
        internal static string LegacyName(int id)=>id switch{
            1=>"Split Bell",2=>"Afterimage",4=>"Lodestone",8=>"Glass Wake",16=>"Suture",
            32=>"Press Choir",64=>"Borrowed Edge",128=>"Heartwire",_=>""
        };
        internal static Color SigilColor(int id)=>id switch{
            1=>Argent.White,2=>aqua,4=>purple,8=>seaglass,16=>blush,32=>Argent.Blue,
            64=>new Color32(185,165,255,255),128=>new Color32(250,130,179,255),_=>paper
        };
        internal static string LegacyRule(int id)=>id switch{
            1=>"The third slash in a combo marks a foe.",
            2=>"A perfect Blink leaves an echo that strikes.",
            4=>"Charged hits pull small biters toward you.",
            8=>"Blink through a mark to leave a cutting trail.",
            16=>"Break a mark to block the next stagger.",
            32=>"Perfect Blink adds a blast to your next heavy.",
            64=>"Phantom boosts your second slash from behind.",
            _=>"Gravity links two foes. Hit one to hurt both."
        };
        internal static string LegacyGift(int id)=>id switch{
            1=>"A heavy hit moves the mark to another foe.",
            2=>"Charge a heavy hit to make the echo copy it.",
            4=>"Charged strikes pull in healers and stop repairs.",
            8=>"Finish a combo to detonate the trail.",
            16=>"Blocking a stagger also stuns nearby foes.",
            32=>"The blast spreads along Glass Wake trails.",
            64=>"The second slash can spread a mark.",
            _=>"A linked kill hits foes between the pair."
        };
        string SigilLesson(int id)=>id switch{
            1=>Key("Right click to break the mark.","Use RT to break the mark."),
            2=>Key("Press Space just before impact.","Press A just before impact."),
            4=>Key("Hold right click. Release on gold.","Hold RT. Release on gold."),
            8=>"Cross a marked foe to cut enemies in your wake.",
            16=>"Hit a marked foe with a heavy to gain guard.",
            32=>"Blink at impact, then swing a heavy.",
            64=>Key("Use Q, then chain two slashes.","Use LB, then chain two slashes."),
            _=>Key("Pull two foes with R. Hit either one.","Pull two foes with RB. Hit either one.")
        };
        float focusAt;
        void SyncDraft(){
            if(shownOffers==run.offers)return;
            shownOffers=run.offers;
            draftIndex=0;
        }
        void FocusDraft(int i){
            if(i==draftIndex)return;
            draftIndex=i;
            focusAt=Time.unscaledTime;
            music.Cue("ui");
        }
        // Keep the alternate card out of the saved draw and reroll pool.
        int DraftCount=>shownOffers.Length+(HeldCandidate!=0?1:0);
        int DraftId(int index)=>index<shownOffers.Length?shownOffers[index]:HeldCandidate;
        void BindDraft(bool awaken){
            if(draftIndex<shownOffers.Length)SelectRelic(shownOffers[draftIndex],awaken);
            else if(awaken&&HeldCandidate!=0)AwakenHeld();
            else if(shownOffers.Length==0)FinishDraft();
            else FocusDraft(0);
        }
        void ChooseDraft(Gamepad gp,bool take){
            SyncDraft();
            int n=DraftCount;
            if(elapsed>=.22f){
                if(run.rerolls>0&&CanReroll&&(Input.GetKeyDown(KeyCode.F)||gp!=null&&gp.buttonEast.wasPressedThisFrame)){Reroll();return;}
                if(CanMend&&(Input.GetKeyDown(KeyCode.R)||gp!=null&&gp.buttonWest.wasPressedThisFrame)){MendInstead();return;}
            }
            if(n==0){if(elapsed>=.22f&&take)FinishDraft();return;}
            bool left=Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A)||
                gp!=null&&(gp.leftShoulder.wasPressedThisFrame||gp.dpad.left.wasPressedThisFrame||gp.leftStick.left.wasPressedThisFrame);
            bool right=Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D)||
                gp!=null&&(gp.rightShoulder.wasPressedThisFrame||gp.dpad.right.wasPressedThisFrame||gp.leftStick.right.wasPressedThisFrame);
            if(left||right)FocusDraft((draftIndex+(left?n-1:1))%n);
            for(int i=0;i<n;i++)
                if(Input.GetKeyDown(KeyCode.Alpha1+i))FocusDraft(i);
            if(elapsed<.22f)return;
            if(take)BindDraft(false);
            else if(run.corruption<4&&(Input.GetKeyDown(KeyCode.X)||gp!=null&&gp.buttonNorth.wasPressedThisFrame))
                BindDraft(true);
        }

        void Notches(float x,float y,int amount,bool preview=false){
            for(int i=0;i<4;i++){
                float px=x+i*19;
                bool next=preview&&i==amount;
                var tint=i<amount||next?rose:Fade(dim,.6f);
                Gem(px,y,10,tint);
                Gem(px,y,8,slate);
                if(i<amount)Gem(px,y,6,rose);
                else if(next)Gem(px,y,6,Fade(rose,.5f+.4f*Sin(Time.unscaledTime*5)));
            }
        }
        void DraftCard(int i,float x,float w){
            int id=DraftId(i);
            bool selected=i==draftIndex;
            var tint=SigilColor(id);
            var frame=new Rect(x,99,w,281);
            bool hover=!testing&&!pad&&frame.Contains(Event.current.mousePosition);
            float cx=x+w*.5f;
            float focus=selected?SmoothStep(0,1,(Time.unscaledTime-focusAt)*7):0;
            float lift=10*focus-SmoothStep(22,0,(elapsed-i*.045f)*3.9f);
            Argent.Tile(frame,tint,selected,hover);
            if(hover||selected){
                Stamp(halo,cx,245,370,Fade(tint,.08f+focus*.08f));
                Box(cx-w*.34f,377,w*.68f,1.5f,Fade(tint,selected?.84f:.35f));
                Gem(cx,377,selected?8:5,tint);
            }
            if(i>0)Box(x-9,177,1,144,Fade(dim,.17f));
            Medal(cx,224-lift,id,147+focus*36,selected||hover?tint:Fade(tint,.7f),focus);
            int fs=w<307?23:26;
            Label(LegacyName(id),x,318,w,fs,selected?paper:tint,true,TextAnchor.MiddleCenter);
            Label(LegacyRule(id),x,349,w,w<295?16:18,selected?paper:dim,false,TextAnchor.MiddleCenter);
            if(i==shownOffers.Length)Label("BOUND",x,109,w,16,gold,false,TextAnchor.MiddleCenter);
            else if(!pad)Label((i+1).ToString(),x,110,w,16,selected?gold:dim,false,TextAnchor.MiddleCenter);
            if(!testing&&GUI.Button(frame,GUIContent.none,GUIStyle.none))FocusDraft(i);
        }
        void DrawDraft(){
            SyncDraft();
            int n=DraftCount;
            bool bound=n>0&&draftIndex==shownOffers.Length;
            float cx=width*.5f,w=Min(340,(width-82)/3);
            Box(0,0,width,720,Fade(ink,.91f));
            Center("Choose a relic",43,33,paper,true);
            // The current is already earned. The choice below is a separate reward.
            if(run.drafts==0)Center("Keep its power for this expedition.",81,19,gold);
            else if(run.drafts<3&&checkpointIndex==1)Center(Key("Q","LB")+"    Phantom     /     Cut through foes and open the Orchard seal.",81,19,aqua);
            else if(run.drafts<3&&checkpointIndex==2)Center(Key("R","RB")+"    Gravity     /     Pull foes together and break the Lung seal.",81,19,purple);
            else Center("Final relic before the Spine",81,19,gold);
            float left=cx-(n*(w+18)-18)/2;
            for(int i=0;i<n;i++)DraftCard(i,left+i*(w+18),w);
            if(n==0)Center("No relics remain",230,28,dim,true);
            else if(n>1)Center(Key("A  /  D     Select","LB  /  RB     Select"),405,17,dim);
            int id=n==0?0:DraftId(draftIndex),level=run.corruption;
            bool strong=n>0&&level<4;
            if(n>0){
                // The free choice and the risk occupy the same columns as their actions.
                float start=strong?cx-324:cx-156;
                Label(bound?"ALREADY BOUND":strong?"NO COST":"CORRUPTION FULL",start,449,312,16,gold);
                Label(SigilLesson(id),start,479,312,19,paper);
                int link=System.Array.IndexOf(links,id);
                if(link>=0&&Rank(link)>0)
                    Label(evolutions[link]+"   /   "+GrowthLink(link),start,508,312,17,seaglass);
            }
            if(strong){
                Box(cx,439,1,85,Fade(dim,.22f));
                Label("AWAKEN    +1 CORRUPTION",cx+22,449,225,16,blush);
                Notches(cx+255,449,level,true);
                Label(LegacyGift(id),cx+22,479,302,19,paper);
                string toll=level switch{
                    0=>"Larger waves. Couriers enrage foes.",
                    1=>"Larger waves. Gold threads heal foes.",
                    2=>"Guardians unleash aftershocks.",
                    _=>"Vesper recalls a guardian strike."
                };
                if(GuildRun)toll=level switch{
                    0=>"One more foe per wave. A lamp fades.",
                    1=>EliteHunt?"The Crown gains gold-thread repairs.":"Gold threads heal. More foes can strike.",
                    2=>"Extra foes and guardian aftershocks.",
                    _=>"The last circuit goes dark."
                };
                Label(toll,cx+22,508,302,17,blush);
            }
            string action=shownOffers.Length==0?"Pass":bound?"Back to new relics":"Take "+SigilName(id);
            bool take=Command(Key("Enter","A"),action,strong?cx-324:cx-156,565,312,!bound,gold);
            bool awaken=strong&&Command(Key("X","Y"),"Awaken "+SigilName(id),cx+12,565,312,bound,blush);
            bool roll=run.rerolls>0&&CanReroll,mend=CanMend;
            if(mend){
                int life=CeilToInt(Min(24,MaxHealth-hp));
                if(Command(Key("R","X"),"Skip for +"+life+" life",roll?cx-324:cx-156,648,312,false,seaglass)&&elapsed>=.22f){MendInstead();return;}
            }
            if(roll&&Command(Key("F","B"),"Reroll",mend?cx+12:cx-156,648,312,false,gold)&&elapsed>=.22f){Reroll();return;}
            if(elapsed>=.22f&&(take||awaken))BindDraft(awaken);
        }
        void DrawFork(){
            float cx=width/2,w=Min(424,width*.42f);
            Box(0,0,width,720,Fade(ink,.89f));
            Center("U P P E R   C R O S S I N G",92,16,gold);
            Center("Choose your path",141,39,paper,true);
            Box(cx,199,1,310,Fade(dim,.22f));
            int heal=(run.vow&2)!=0?0:CeilToInt(Min(20,Max(0,MaxHealth-hp)));
            int choice=0;
            for(int i=0;i<2;i++){
                bool safe=i==0;
                float x=cx+(safe?-1:1)*(w/2+12);
                var tint=safe?seaglass:blush;
                Medal(x,280,safe?0:64,149,tint,.72f);
                Label(safe?"Shelter":"Conduit",x-w/2,393,w,29,paper,true,TextAnchor.MiddleCenter);
                string offer=safe?heal>0?"Recover "+heal+" life.":"Avoid the ambush.":"Beat an extra wave to reroll relics.";
                Label(offer,x-w/2,433,w,20,tint,false,TextAnchor.MiddleCenter);
                if(Command(safe?Key("Enter","A"):Key("X","Y"),safe?"Take shelter":"Fight",x-130,500,260,false,tint))choice=i+1;
            }
            Center("Life    "+CeilToInt(hp)+" / "+(int)MaxHealth,589,20,dim);
            if(choice!=0&&elapsed>.25f)ChooseFork(choice);
        }
        void SaveMessage(float y){
            if(!string.IsNullOrEmpty(saveNotice))Center(saveNotice,y,18,SaveBlocked?rose:gold);
            else if(SaveBlocked)Center("Progress cannot be saved. Existing data is protected.",y,18,rose);
        }
        internal static string CounterTip(string cause)=>cause switch{
                "Forfeit"=>"Suspend in a quiet court to leave without losing a knight.",
                "Bat bolt"=>"Keep moving across its aim, or Blink at impact to return the bolt.",
                "Slime leap"=>"Move clear of the landing ring. Strike as the slime flattens.",
                "Shield bash"=>"Sidestep the rush. Break its guard with a heavy strike.",
                "Furnace vent"=>"Blink just before impact to turn the blast against the swarm.",
                "Heart pulse"=>"Blink inside the pulse as its rings meet to fracture both keepers.",
                "Anchor hook"=>"Sidestep the falling hook or break the cast with a heavy.",
                "Thorn rush"=>"Sidestep when the spines fold back.",
                "Pressure vent"=>"Blink on the pulse or turn the valve first.",
                "Lung press"=>"Wait outside the ring, then cross as the pistons lift.",
                "Glass charge"=>"Dodge sideways to draw the charge into crystal.",
                "Costal piston"=>"Evade the slam, then strike from behind the brace.",
                "Pressure wave"=>"Blink as the red wave reaches your feet to fracture the patrol.",
                "Aftershock"=>"Leave the scorched ground or Blink as it flares.",
                "Paired strike"=>"Give the second swing room. Strike after both blows.",
                "Headbutt"=>"Sidestep the lunge, then close in with both axes.",
                "Vesper’s leap"=>"Leave the landing circle before Vesper hits the ground.",
                _=>"Blink as the attacker flashes gold. Strike immediately to riposte."
            };
        void DrawReconstruction(){
            Box(0,0,width,720,Fade(ink,.79f*Clamp01(elapsed*3)));
            if(elapsed<.16f)return;
            string cause=GuildRun?deathCause:profile.lastDeath;
            float f=SmoothStep(0,1,(elapsed-.16f)*2.5f),mid=width*.5f;
            Argent.Panel(new Rect(mid-391,83,782,552),Argent.Red);
            Argent.Icon("death",new Rect(mid-35,117,70,70),Fade(Argent.Red,f));
            var knightData=CampaignRun?System.Array.Find(profile.campaign.knights,k=>k.id==run.knightId):null;
            Center(CampaignRun?knightData.Role+" has fallen":"A beat missed",233,39,Fade(paper,f),true);
            Center(cause,290,23,Fade(Argent.Red,f),true);
            Center(CounterTip(cause),334,19,Fade(paper,f));
            Argent.Rule(mid-314,379,628,Argent.Red);
            if(CampaignRun){
                string loss=(run.currents&~run.startLearned)!=0?"     /     Proof lost":"";
                Center($"{run.cargo} fragments lost{loss}",420,20,Fade(paper,f));
                string fate=profile.run!=null?"Confirm to record the loss and return." :
                    profile.campaign.Extinct?"No knights remain. The campaign has ended." :
                    CampaignHeart?"A surviving knight can retry Vesper at full HP. The guild keeps its relics." :
                    profile.campaign.Living==1?"One knight remains. The guild keeps its relics." :
                    "Survivors keep guild relics and savings.";
                Center(fate,467,20,Fade(profile.campaign.Extinct?Argent.Red:dim,f));
            }else{
                Center(GuildRun?$"{run.cargo} lost     /     {profile.secured} secured     /     +{run.cleared} knight XP":
                    "Memories and learned abilities stay with you.",420,21,dim);
                Center(GuildRun?"Return to your order.":"Relics and wave powers fade.",467,20,dim);
            }
            if(elapsed>.6f&&Command(Key("Enter","A"),travel?"Return to the Hollow Nave":"Reconstruct",mid-184,547,368,true,aqua))Reconstruct();
            SaveMessage(596);
        }

        // Use Unity's slider for keyboard/mouse capture and draw just its value
        // and the faceted thumb. D-pad adjustments still go through Menus().
        GUIStyle dialTrack,dialThumb;
        float Setting(string name,string value,float x,float y,float w,float current,float low,float high)
        {
            dialTrack??=new GUIStyle { fixedHeight=24 };
            dialThumb??=new GUIStyle { fixedWidth=18,fixedHeight=24 };
            Label(name,x,y,w-75,19,paper);
            Label(value,x+w-74,y,74,19,aqua,true,TextAnchor.MiddleRight);
            var area=new Rect(x,y+11,w,24);
            current=GUI.HorizontalSlider(area,current,low,high,dialTrack,dialThumb);
            float t=InverseLerp(low,high,current);
            Box(x+9,y+22,w-18,3,inset);
            Box(x+9,y+22,(w-18)*t,3,aqua);
            Argent.Jewel(x+9+(w-18)*t,y+23,18,area.Contains(Event.current.mousePosition)?paper:aqua);
            return current;
        }

        void DrawControls(float x,float left,float r,float col)
        {
            Label("Controls",x,86,left,31,paper,true);
            Argent.Rule(x,121,left,aqua);
            void ActionKey(string key,string action,int row){
                float y=156+row*36;
                Label(key,x,y,left*.37f,18,aqua,true);
                Label(action,x+left*.38f,y,left*.62f,18,paper);
            }
            ActionKey(Key("WASD","Left stick"),"Move",0);
            ActionKey(Key("Shift","LT"),"Sprint",1);
            ActionKey(Key("Mouse","Right stick"),"Turn camera",2);
            ActionKey(Key("F","Right stick click"),"Lock on",3);
            ActionKey(Key("Left click","X"),"Hold to chain cuts",4);
            ActionKey(Key("Right click","RT"),"Charge a heavy hit",5);
            ActionKey(Key("Space","A"),"Blink to evade",6);
            ActionKey(Key("X","B"),"Surge at full Veil",7);
            ActionKey(Key("E","Y"),"Interact",8);
            int next=9;
            if(CampaignRun){
                ActionKey(Key("Q","LB"),SignatureName(run.role),next++);
                if(run.support>=0&&!CampaignHeart)ActionKey(Key("R","RB"),SupportName(run.support),next++);
            }
            if(!CampaignRun&&Learned(0))ActionKey(Key("Q","LB"),"Phantom dash",next++);
            if(!CampaignRun&&Learned(1))ActionKey(Key("R","RB"),"Gravity pull",next++);
            ActionKey(Key("Tab","View"),GuildRun?"Expedition route":"Map",next);
            if(Command(Key("Tab","View"),"Back",x,613,left,true,aqua))showControls=false;

            Label(CampaignRun?"Techniques":"Wave powers",r,86,col,30,paper,true);
            Argent.Rule(r,121,col,Argent.Violet);
            int row=0;
            for(int i=0;i<links.Length;i++){
                int rank=Rank(i);
                if(rank==0)continue;
                int id=links[i];
                float y=154+row++*85;
                Argent.Icon(evolutions[i],new Rect(r,y-6,45,45),Argent.Blue);
                if(CampaignRun){
                    Label(TechName(i,rank),r+62,y,col-62,20,paper,true);
                    Label(TechText(i,rank),r+62,y+26,col-62,18,dim);
                    continue;
                }
                Label($"{evolutions[i]}   /   Rank {rank}",r+62,y,col-62,20,paper,true);
                Label(GrowthText(i,rank),r+62,y+24,col-62,18,dim);
                Label(Linked(i)?SigilName(id)+"   /   "+GrowthLink(i):"Pairs with "+SigilName(id),
                    r+62,y+47,col-62,17,Linked(i)?Argent.Green:Argent.Violet);
            }
            if(row==0){
                Label(CampaignRun?"Train this knight at the Armory.":"Win waves to unlock new powers.",r,163,col,20,dim);
                row++;
            }
            if(row<=4){
                float y=Max(343,158+row*85);
                Argent.Rule(r,y-35,col,Argent.Blue);
                Label("Fighting tips",r,y,col,23,paper,true);
                Label("Blink just before impact. Slash to counterattack.",r,y+36,col,18,dim);
                Label("Release a heavy hit on the gold flash to break shields.",r,y+65,col,18,dim);
                Label("Use a heavy hit on a marked foe for 25% extra damage.",r,y+94,col,18,dim);
                Label("Surge restores 12 HP and boosts damage for 7 seconds.",r,y+123,col,18,dim);
            }
        }

        void DrawLoadout(float r,float col)
        {
            Label("Equipped relics",r,86,col-105,29,paper,true);
            if(run.vow>0)Label(VowName(run.vow),r+col-180,86,180,18,blush,false,TextAnchor.MiddleRight);
            Argent.Rule(r,121,col,Argent.Violet);
            int slot=0;
            for(int id=1;id<=512;id*=2){
                if((run.relics&id)==0)continue;
                bool awake=(run.awakened&id)!=0;
                float y=154+slot++*86;
                Argent.Setting(r+32,y+20,67,true);
                Sigil(r+32,y+20,id,1.04f,awake?Argent.Violet:paper);
                if(awake)Argent.Jewel(r+32,y+53,12,Argent.Pink);
                Label(SigilName(id),r+81,y,col-81,21,paper,true);
                Label(SigilBase(id),r+81,y+27,col-81,18,paper);
                if(awake)Label(SigilGift(id),r+81,y+51,col-81,18,Argent.Pink);
            }
            if(slot==0){
                Argent.Icon("armory",new Rect(r,155,55,55),aqua);
                Label("No relics equipped",r+71,172,col-71,21,paper,true);
                Label(CampaignRun?"Equip relics at the Armory between trips.":"Win fights to unlock relics.",r+71,202,col-71,18,dim);
            }
            if(CampaignRun)Label($"{slot} / {profile.campaign.slots}",r+col-98,86,98,23,aqua,true,TextAnchor.MiddleRight);
            float status=Max(321,171+slot*86);
            if(slot<=3){
                Argent.Rule(r,status-30,col,Argent.Blue);
                Argent.Icon("heart",new Rect(r,status-14,28,28),Argent.Red);
                Label($"{CeilToInt(hp)} / {RoundToInt(MaxHealth)} HP",r+40,status,col-40,21,paper,true);
                if(run.cargo>0){
                    Argent.Icon("shard",new Rect(r+col*.48f,status-14,28,28),aqua);
                    Label(run.cargo==1?"1 fragment at risk":$"{run.cargo} fragments at risk",r+col*.48f+36,status,col*.52f-36,19,aqua);
                }
            }
            Argent.Rule(r,466,col,Argent.Violet);
            Label("Corruption",r,502,col,21,paper,true);
            for(int i=0;i<4;i++)
                Argent.Jewel(r+col-107+i*30,502,22,i<run.corruption?Argent.Pink:Argent.Muted);
            string risk=run.corruption switch{
                0=>"Standard waves. Awakening a relic adds corruption.",
                1=>"Larger waves. Couriers can rally other enemies.",
                2=>"Healers can repair allies.",
                3=>"Guardians can trigger aftershocks.",
                _=>GuildRun&&!CampaignHeart?"All circuits are dark.":
                    "Vesper recalls a wing."
            };
            if(run.corruption>0)Label(risk,r,539,col,18,Argent.Pink);
            if(CampaignRun){
                var c=profile.campaign;
                bool last=c.Living==1;
                string state=AtAltar?"Vesper has fallen. Return to the altar.":
                    last?"Last knight. Death ends this campaign.":
                    CampaignHeart?"A survivor can retry Vesper at full HP." :
                    $"{c.Living} alive. Only shared gear survives.";
                Argent.Icon(AtAltar?"check":last?"death":"knight",new Rect(r,588,37,37),last&&!AtAltar?Argent.Red:aqua);
                Label(state,r+49,607,col-50,18,last&&!AtAltar?Argent.Red:paper,true);
            }else if((run.outworks&4)!=0)Label("Perfect Blinks fracture nearby foes.",r,606,col,18,aqua);
        }

        void DrawRest(){
            Box(0,0,width,720,Fade(ink,.78f));
            float mid=width*.5f;
            if(CampaignRun&&saveFailed&&!confirmAbandon){
                Argent.Panel(new Rect(mid-333,180,666,360),Argent.Red);
                Argent.Icon("lock",new Rect(mid-24,219,48,48),Argent.Red);
                Center("Checkpoint interrupted",310,32,paper,true);
                SaveMessage(361);
                if(Command(Key("Enter","A"),"Retry save",mid-135,451,270,true,aqua)&&CommitProfile())ResumeGame();
                return;
            }
            if(confirmAbandon){
                Argent.Panel(new Rect(mid-371,143,742,434),Argent.Red);
                Argent.Icon("death",new Rect(mid-32,185,64,64),Argent.Red);
                if(CampaignRun){
                    bool last=profile.campaign.Living==1;
                    Center(last?"End your campaign?":"Forfeit this knight?",291,35,paper,true);
                    Center(last?"Your last knight will die. This order will fall.":"This knight will die and lose their techniques.",352,22,Argent.Red,true);
                    Center(last?"You will need to start over with a new order.":
                        CampaignHeart?"A survivor can retry Vesper at full HP with your gear and treasury.":
                        run.cargo>0?$"Lose {run.cargo} fragments and this stage. Keep purchases and savings.":
                        "Lose this stage's progress. Keep purchases and savings.",396,20,dim);
                }else{
                    Center("Abandon this expedition?",292,34,paper,true);
                    Center(GuildRun?$"Lose {run.cargo} unsecured fragments, relics and wave powers.":
                        "Relics and wave powers fade. Learned abilities and memories stay.",356,21,dim);
                }
                if(Command(Key("Esc","B"),"Keep playing",mid-319,478,307,true,aqua))confirmAbandon=false;
                if(Command(Key("Enter","A"),CampaignRun?"Forfeit knight":"Abandon",mid+12,478,307,false,Argent.Red))FinishPause(true);
                SaveMessage(535);
                return;
            }
            float span=Min(1060,width-40),x=(width-span)*.5f+50;
            float left=(span-100)*.385f,r=x+left+66,col=width-r-x;
            Argent.Panel(new Rect(x-50,26,span,648),Argent.Blue);
            if(showControls){ DrawControls(x,left,r,col);return; }
            Label("Paused",x,86,left,33,paper,true);
            Label(Task(),x,131,left,19,Argent.Blue);
            if(Command(Key("Esc","A"),"Resume",x,193,left,true,aqua))ResumeGame();
            if(Command(Key("Tab","View"),"Controls & techniques",x,255,left,false,Argent.Blue))showControls=true;
            if(CanSuspend){
                if(Command(Key("S","Y"),travel?"Save & return to Nave":"Save & return to title",x,317,left,false,Argent.Blue))FinishPause(false);
            }else{
                Argent.Icon("lock",new Rect(x+15,303,26,26),dim);
                Label(SaveBlocked?"Saving unavailable":"Leave after combat",x+52,317,left-65,19,dim);
            }
            Argent.Rule(x,365,left,Argent.Blue);
            volume=Setting(Key("Volume","Volume   ·   D-pad ← →"),$"{RoundToInt(volume*100)}%",x,395,left,volume,0,1);
            sensitivity=Setting(Key("Look sensitivity","Look   ·   D-pad ↑ ↓"),$"{sensitivity:F1}",x,454,left,sensitivity,.35f,5);
            if(GuildRun){
                string level=impactScale>.5f?"Full":impactScale>0?"Reduced":"Off";
                if(Command(Key("F2","RB"),"Camera shake    "+level,x,529,left,false,aqua))CycleShake();
            }
            float quit=AtAltar?left:left*.39f;
            if(Command("","Quit",x,593,quit,false,dim)){RememberSettings();Quit();}
            if(!AtAltar&&Command(Key("T","X"),CampaignRun?"Forfeit knight":"Abandon",x+quit+12,593,left-quit-12,false,Argent.Red))confirmAbandon=true;
            Label("Quit reloads the last checkpoint.",x,640,left,17,dim);
            DrawLoadout(r,col);
            SaveMessage(697);
        }
    }
}
