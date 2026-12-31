using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        static readonly Color slate=new Color32(23,16,36,248),inset=new Color32(44,31,57,246);
        int draftIndex;
        int[] shownOffers;

        static readonly Color seaglass=new Color32(102,239,209,255),blush=new Color32(255,157,171,255);
        internal static string SigilName(int id)=>id switch{
            1=>"Split Bell",2=>"Afterimage",4=>"Lodestone",8=>"Glass Wake",16=>"Suture",
            32=>"Press Choir",64=>"Borrowed Edge",128=>"Heartwire",_=>""
        };
        internal static Color SigilColor(int id)=>id switch{
            1=>gold,2=>aqua,4=>purple,8=>seaglass,16=>blush,32=>new Color32(255,169,116,255),
            64=>new Color32(185,165,255,255),128=>new Color32(250,130,179,255),_=>paper
        };
        internal static string SigilBase(int id)=>id switch{
            1=>"Your third slash marks a foe.",
            2=>"Perfect Blinks leave a blade echo.",
            4=>"Charged hits pull in small biters.",
            8=>"Blink through marks to leave a trap.",
            16=>"Break a mark to resist one stagger.",
            32=>"Perfect Blinks arm a heavy pulse.",
            64=>"Phantom primes a back strike.",
            _=>"Gravity links two foes for one hit."
        };
        internal static string SigilGift(int id)=>id switch{
            1=>"Broken marks jump to another foe.",
            2=>"Your echo repeats a charged heavy.",
            4=>"Heavy releases pull in healers.",
            8=>"Combo finishers detonate the trap.",
            16=>"Your spent guard interrupts nearby foes.",
            32=>"The pulse runs along Glass Wake traps.",
            64=>"Your return cut passes a fracture on.",
            _=>"Linked kills cut through foes between."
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
        void DrawCorruption(){
            if(run==null)return;
            // All player resources share the crest. A red pin means awakened.
            var wash=GUI.matrix;
            GUI.matrix*=Matrix4x4.Translate(new Vector3(0,641,0));
            GUI.matrix*=Matrix4x4.Scale(new Vector3(1,.115f,1));
            GUI.DrawTexture(new Rect(0,0,417,720),curtain);
            GUI.matrix=wash;
            Notches(54,701,run.corruption);
            float x=138;
            for(int id=1;id<=128;id*=2){
                if((run.relics&id)==0)continue;
                bool active=(run.awakened&id)!=0;
                if(active)Stamp(halo,x,700,45,Fade(rose,.44f));
                Sigil(x,700,id,.56f,SigilColor(id));
                if(active)Gem(x,713,4,rose);
                if(id==16&&run.suture||id==32&&choirLife>0||id==64&&edgeLife>0||id==128&&wireLife>0)
                    Gem(x+10,692,5,seaglass);
                x+=31;
            }
            if(SaveBlocked)Label("Progress won't save",30,567,210,18,rose);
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
            if(hover||selected){
                Stamp(halo,cx,245,370,Fade(tint,.08f+focus*.08f));
                Box(cx-w*.34f,377,w*.68f,1.5f,Fade(tint,selected?.84f:.35f));
                Gem(cx,377,selected?8:5,tint);
            }
            if(i>0)Box(x-9,177,1,144,Fade(dim,.17f));
            Medal(cx,224-lift,id,147+focus*36,selected||hover?tint:Fade(tint,.7f),focus);
            int fs=w<307?23:26;
            Label(SigilName(id),x,318,w,fs,selected?paper:tint,true,TextAnchor.MiddleCenter);
            Label(SigilBase(id),x,349,w,w<295?16:18,selected?paper:dim,false,TextAnchor.MiddleCenter);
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
                Label(SigilGift(id),cx+22,479,302,19,paper);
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
            Box(0,0,width,720,Fade(ink,.86f*elapsed));
            if(elapsed<.16f)return;
            string cause=GuildRun?deathCause:profile.lastDeath;
            string counter=CounterTip(cause);
            float f=SmoothStep(0,1,(elapsed-.16f)*2.5f);
            Medal(width*.5f,211-17*f,0,146+18*f,Fade(gold,f),.9f);
            var fallenKnight=CampaignRun?System.Array.Find(profile.campaign.knights,k=>k.id==run.knightId):null;
            Center(CampaignRun?fallenKnight.Role+" has fallen":"A beat missed",322,43,Fade(paper,f),true);
            Center(cause,387,22,Fade(blush,f));
            Center(counter,426,21,Fade(dim,f));
            string kept=profile.learned switch{
                1=>"You keep Phantom.",2=>"You keep Gravity.",3=>"You keep Phantom and Gravity.",
                _=>profile.memories!=0?"The cradle keeps your memories.":"A memory waits behind the cradle."
            };
            string price=run.relics!=0||run.growth!=0?"Relics and wave powers fade.":"Return to the Hollow Nave.";
            if(CampaignRun){
                string loss=(run.currents&~run.startLearned)!=0?"     /     Shrine power lost":"";
                Center($"Service   {fallenKnight.service}     /     {run.cargo} fragments lost{loss}",480,21,Fade(gold,f));
                string fate=profile.run!=null?"Confirm to record the loss and return." :
                    profile.campaign.Extinct?"The last knight has fallen. The campaign ends." :
                    profile.campaign.Living==1?"One knight remains. The order keeps its purchases and treasury." :
                    "The knight is gone forever. The order keeps its purchases and treasury.";
                Center(fate,515,19,Fade(dim,f));
            }else if(GuildRun){
                Center($"{run.cargo} lost     /     {profile.secured} secured     /     +{run.cleared} knight XP",480,21,Fade(gold,f));
                Center("Memories and learned powers stay. The chamber can rebuild you for free.",515,19,Fade(dim,f));
            }else Center(kept+"   "+price,493,19,Fade(gold,f));
            if(elapsed>.6f&&Command(Key("Enter","A"),travel?"Return to the Hollow Nave":"Reconstruct",width/2-184,581,368,true,gold))Reconstruct();
            SaveMessage(645);
        }
        void DrawRest(){
            Box(0,0,width,720,new Color32(10,6,21,232));
            float x=width*.5f-Min(501,width*.434f);
            if(CampaignRun&&saveFailed&&!confirmAbandon){
                Center("Checkpoint interrupted",240,38,paper,true);
                SaveMessage(311);
                if(Command(Key("Enter","A"),"Retry save",width/2-135,418,270,true,gold)&&CommitProfile())ResumeGame();
                return;
            }
            if(confirmAbandon){
                if(CampaignRun){
                    Center("Forfeit this knight?",241,38,paper,true);
                    Center($"Lose this knight permanently and forfeit {run.cargo} unsecured fragments.",308,22,blush);
                    Center(profile.campaign.Living==1?"This is your last knight. Forfeiting ends the campaign.":
                        "The order keeps its gear and treasury. All pending progress is lost.",348,20,dim);
                }else{
                    Center("Abandon this expedition?",241,38,paper,true);
                    Center(GuildRun?$"Lose {run.cargo} unsecured fragments, relics and wave powers. Keep memories and abilities.":
                        "Relics and wave powers fade. Learned abilities and memories stay.",315,22,dim);
                }
                SaveMessage(524);
                if(Button(Key("Esc    Keep playing","B    Keep playing"),width/2-311,425))confirmAbandon=false;
                if(Button(CampaignRun?Key("Enter    Forfeit knight","A    Forfeit knight"):Key("Enter    Abandon","A    Abandon"),width/2+11,425))FinishPause(true);
                return;
            }
            float r=x+Min(width*.407f,454);
            float col=width-r-x;
            if(showControls){
                var controls=pad?gamepadTips:keyboardTips;
                Label("Controls",x,78,r-x-45,32,paper,true);
                float left=r-x-56;
                for(int i=0;i<controls.Length;i++){
                    if(i==3){
                        string phantom=Learned(0)?Key("Q","LB")+"     Phantom":"";
                        string gravity=Learned(1)?Key("R","RB")+"     Gravity":"";
                        Label(!Learned(0)&&!Learned(1)?"Learn powers at the two shrines.":(phantom+"       "+gravity).Trim(),
                            x,165+i*57,left,19,aqua);
                    }else Label(controls[i],x,165+i*57,left,19,paper);
                }
                Box(r-35,76,1,565,Fade(dim,.23f));
                Label(CampaignRun?"Evolutions":"Wave powers",r,78,col,29,paper,true);
                if(GrowthLevel==0){
                    Label(CampaignRun?"Buy evolutions at the Armory.":"Defeat waves to earn upgrades.",r,158,col,21,gold);
                    Label(CampaignRun?"Each rank stays with your order.":"They last for this expedition.",r,195,col,19,dim);
                    Label("Perfect Blink",r,282,col,23,aqua,true);
                    Label("Dodge just before impact.",r,320,col,19,paper);
                    Label("Slash as you reappear to strike back.",r,349,col,19,paper);
                    Label("Veil Surge",r,425,col,23,purple,true);
                    Label("Hits fill the gauge above your life.",r,463,col,19,paper);
                    Label("Spend it to heal and strengthen both axes.",r,492,col,19,paper);
                }else{
                    int row=0;
                    for(int i=0;i<links.Length;i++){
                        int rank=Rank(i);
                        if(rank==0)continue;
                        int id=links[i];
                        float y=147+row++*87;
                        Sigil(r+18,y+12,id,.86f,SigilColor(id));
                        Label(evolutions[i]+"   /   "+rank,r+56,y,col-56,19,SigilColor(id),true);
                        Label(GrowthText(i,rank),r+56,y+23,col-56,18,paper);
                        if(Linked(i))Label(SigilName(id)+"   /   "+GrowthLink(i),r+56,y+45,col-56,17,seaglass);
                    }
                }
                if(Command(Key("Tab","View"),"Back",x,600,244,false,gold))showControls=false;
                return;
            }
            Label("Paused",x,75,350,38,paper,true);
            Label(Task(),x,128,r-x-58,18,gold);
            if(Command(Key("Esc","A"),"Resume",x,192,295,true,gold))ResumeGame();
            if(CanSuspend){
                if(Button(Key("S","Y")+(travel?"    Suspend to the Nave":"    Suspend to title"),x,250,295))FinishPause(false);
            }else Label(SaveBlocked?"Saving unavailable":"Suspend after combat",x,250,290,19,dim);
            if(Command(Key("Tab","View"),GrowthLevel>0?CampaignRun?"Controls & evolutions":"Controls & wave powers":"Controls & combat tips",x,308,295,false,gold))showControls=true;
            if(!AtAltar&&Button(Key("T","X")+(CampaignRun?"    Forfeit knight":"    Abandon expedition"),x,366,295))confirmAbandon=true;
            if(Button("Quit",x,424,295)){RememberSettings();Quit();}
            Label("Quitting restores the last save.",x,470,296,17,dim);
            Label(Key("Volume","Volume    ·    D-pad left / right"),x,516,296,18,gold);
            volume=GUI.HorizontalSlider(new Rect(x,536,295,22),volume,0,1);
            Label(Key("Look sensitivity","Sensitivity    ·    D-pad up / down"),x,585,296,18,gold);
            sensitivity=GUI.HorizontalSlider(new Rect(x,605,295,22),sensitivity,.35f,5);
            if(GuildRun){
                string level=impactScale>.5f?"Full":impactScale>0?"Reduced":"Off";
                if(Button(Key("F2","RB")+"    Camera shake    /    "+level,x,661,295))CycleShake();
            }
            Box(r-41,76,1,560,Fade(dim,.23f));
            Label("Relics",r,78,184,29,paper,true);
            if(run.vow>0)Label(VowName(run.vow),r+191,79,col-191,18,blush,false,TextAnchor.MiddleRight);
            int slot=0;
            for(int id=1;id<=128;id*=2){
                if((run.relics&id)==0)continue;
                bool awake=(run.awakened&id)!=0;
                float y=146+slot++*92;
                Medal(r+30,y+18,id,66,SigilColor(id),.56f);
                Label(SigilName(id),r+83,y,col-83,20,SigilColor(id),true);
                Label(SigilBase(id),r+83,y+24,col-83,18,paper);
                if(awake)Label(SigilGift(id),r+83,y+45,col-83,18,blush);
            }
            if(slot==0&&CampaignRun){
                Label("No relics equipped",r,146,col,20,gold);
                Label("Buy and equip relics at the Hollow Nave.",r,180,col,18,paper);
                Label("Order",r,284,col,24,paper,true);
                Label(profile.campaign.Living==1?"Last knight. Death ends the campaign.":
                    "The next knight inherits your purchases.",r,325,col,19,dim);
                Label(CampaignHeart?"The Heart holds the final choice.":"Return alive to secure fragments and new powers.",r,358,col,19,dim);
            }else if(slot==0){
                Label("Win your first fight to earn a relic.",r,146,col,20,gold);
                Label("Take it freely or risk corruption for extra power.",r,180,col,18,paper);
                Label("Memories",r,284,col,24,paper,true);
                Label(GuildRun?"Recover the gold memory on your way in.":"Follow the side paths to unlock more relics.",r,325,col,19,dim);
                Label("The cradle keeps your discoveries after death.",r,358,col,19,dim);
            }
            Box(r,505,col,1,Fade(dim,.25f));
            Label("Corruption",r,544,153,20,gold,true);
            Notches(r+174,544,run.corruption);
            string risk=run.corruption switch{
                0=>"The city still has all its light.",
                1=>"Waves grow. Red couriers enrage foes.",
                2=>"Gold threads heal foes. Surge marks them.",
                3=>"Ripostes echo. Guardians send aftershocks.",
                _=>GuildRun&&!CampaignHeart?"Surge repeats a broken mark. All lamps are dark.":"Surge repeats a broken mark. Vesper recalls a wing."
            };
            Label(risk,r,582,col,19,run.corruption==0?dim:blush);
            if((run.outworks&4)!=0)Label("Perfect Blinks fracture nearby foes.",r,618,col,19,aqua);
            if(GrowthLevel>0){
                float xx=r;
                for(int i=0;i<links.Length;i++){
                    if(Rank(i)==0)continue;
                    Sigil(xx+11,661,links[i],.65f,SigilColor(links[i]));
                    Label(Rank(i).ToString(),xx+29,661,20,17,Linked(i)?seaglass:paper);
                    xx+=52;
                }
                Label(run.hiveKills+" slain",xx+4,661,106,18,gold);
            }
            SaveMessage(699);
        }
    }
}
