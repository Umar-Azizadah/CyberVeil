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
        static string SigilName(int id)=>id switch{
            1=>"Split Bell",2=>"Afterimage",4=>"Lodestone",8=>"Glass Wake",16=>"Suture",
            32=>"Press Choir",64=>"Borrowed Edge",128=>"Heartwire",_=>""
        };
        static Color SigilColor(int id)=>id switch{
            1=>gold,2=>aqua,4=>purple,8=>seaglass,16=>blush,32=>new Color32(255,169,116,255),
            64=>new Color32(185,165,255,255),128=>new Color32(250,130,179,255),_=>paper
        };
        static string SigilBase(int id)=>id switch{
            1=>"Third cuts fracture a foe.",
            2=>"Perfect Blinks leave a cutting echo.",
            4=>"Charged hits gather biters.",
            8=>"Blink through marks to cut a seam.",
            16=>"Break a mark to resist one stagger.",
            32=>"Perfect Blinks arm a heavy pulse.",
            64=>"Phantom primes a back strike.",
            _=>"Gravity links two foes for one hit."
        };
        static string SigilGift(int id)=>id switch{
            1=>"Broken marks jump to another foe.",
            2=>"Your echo repeats a charged heavy.",
            4=>"Heavy releases pull in healers.",
            8=>"Finishers detonate the seam.",
            16=>"Your spent guard interrupts nearby foes.",
            32=>"The pulse travels down glass seams.",
            64=>"Your return cut passes a fracture on.",
            _=>"Linked kills cut through foes between."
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
            var frame=new Rect(x,126,w,254);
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
            Center("Choose a relic",53,34,paper,true);
            for(int i=0;i<4;i++)Gem(cx+(i-1.5f)*18,85,i==run.drafts?7:4,i<=run.drafts?gold:Fade(dim,.35f));
            float left=cx-(n*(w+18)-18)/2;
            for(int i=0;i<n;i++)DraftCard(i,left+i*(w+18),w);
            if(n==0)Center("No relics remain",230,28,dim,true);
            else if(n>1)Center(Key("A  /  D     Change relic","LB  /  RB     Change relic"),409,16,dim);
            int id=n==0?0:DraftId(draftIndex),level=run.corruption;
            bool strong=n>0&&level<4;
            if(strong){
                // Only the selected awakening is revealed. Its cost and its
                // consequence stay next to one another, even on narrow screens.
                Box(cx-354,446,708,83,Fade(inset,.75f));
                Box(cx-354,446,2,83,SigilColor(id));
                Label("AWAKENING",cx-328,468,210,15,SigilColor(id));
                Label(SigilGift(id),cx-328,501,350,19,paper);
                Box(cx+12,458,1,59,Fade(dim,.23f));
                Label("+1 CORRUPTION",cx+44,468,180,15,blush);
                Notches(cx+174,468,level,true);
                string toll=level switch{
                    0=>"Couriers enrage other foes.",
                    1=>"Gold tethers heal the wounded.",
                    2=>"Guardians unleash aftershocks.",
                    _=>"Vesper recalls a guardian strike."
                };
                Label(toll,cx+44,501,285,19,paper);
            }else if(n>0)Center("Corruption full",480,23,blush);
            string action=shownOffers.Length==0?"Pass":bound?"Back to new relics":"Take "+SigilName(id);
            bool take=Command(Key("Enter","A"),action,strong?cx-324:cx-156,583,312,!bound,gold);
            bool awaken=strong&&Command(Key("X","Y"),"Awaken "+SigilName(id),cx+12,583,312,bound,blush);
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
                string offer=safe?heal>0?"Recover "+heal+" life.":"Avoid the ambush.":"Survive the ambush for a reroll.";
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
        void DrawReconstruction(){
            Box(0,0,width,720,Fade(ink,.86f*elapsed));
            if(elapsed<.16f)return;
            string cause=profile.lastDeath;
            string counter=cause switch{
                "Heart pulse"=>"Blink inside the pulse as its rings meet to fracture both keepers.",
                "Anchor hook"=>"Run past the landing ring or break the cast with a heavy.",
                "Thorn rush"=>"Step across the red threads before the rush.",
                "Pressure vent"=>"Blink on the pulse or turn the valve first.",
                "Lung press"=>"Wait outside the ring, then cross as the pistons lift.",
                "Glass charge"=>"Step out of the marked lane as the guardian commits.",
                "Costal piston"=>"Evade the slam, then strike from behind the brace.",
                "Pressure wave"=>"Blink as the red wave reaches your feet to fracture the patrol.",
                "Aftershock"=>"Watch the second ring. Blink as it closes.",
                "Paired strike"=>"Give the second swing room. Strike after both blows.",
                "Headbutt"=>"Sidestep the lunge, then close in with both axes.",
                "Vesper’s leap"=>"Leave the landing circle before Vesper hits the ground.",
                _=>"Blink as the red rings meet. Strike immediately to riposte."
            };
            float f=SmoothStep(0,1,(elapsed-.16f)*2.5f);
            Medal(width*.5f,211-17*f,0,146+18*f,Fade(gold,f),.9f);
            Center("A beat missed",322,43,Fade(paper,f),true);
            Center(cause,387,22,Fade(blush,f));
            Center(counter,426,21,Fade(dim,f));
            if(elapsed>.6f&&Command(Key("Enter","A"),"Reconstruct",width/2-146,529,292,true,gold))Reconstruct();
            SaveMessage(645);
        }
        void DrawRest(){
            Box(0,0,width,720,new Color32(10,6,21,232));
            float x=width*.5f-Min(501,width*.434f);
            if(confirmAbandon){
                Center("Abandon this expedition?",241,38,paper,true);
                Center("Lose relics and currents. Keep learned powers and memories.",315,22,dim);
                if(Button(Key("Esc    Keep playing","B    Keep playing"),width/2-311,425))confirmAbandon=false;
                if(Button(Key("Enter    Abandon","A    Abandon"),width/2+11,425))FinishPause(true);
                return;
            }
            float r=x+Min(width*.407f,454);
            float col=width-r-x;
            if(showControls){
                var controls=pad?gamepadTips:keyboardTips;
                Center("Controls",108,34,paper,true);
                for(int i=0;i<controls.Length;i++)Center(controls[i],203+i*52,22,paper);
                if(Command(Key("Tab","View"),"Back",width/2-122,582,244,false,gold))showControls=false;
                return;
            }
            Label("Paused",x,75,350,38,paper,true);
            Label(Task(),x,128,r-x-58,18,gold);
            if(Command(Key("Esc","A"),"Resume",x,192,295,true,gold))ResumeGame();
            if(CanSuspend){
                if(Button(Key("S","Y")+"    Suspend to title",x,250,295))FinishPause(false);
            }else Label(SaveBlocked?"Saving unavailable":"Suspend after combat",x,250,290,19,dim);
            if(Button(Key("Tab","View")+"    Controls",x,308,295))showControls=true;
            if(Button(Key("T","X")+"    Abandon expedition",x,366,295))confirmAbandon=true;
            if(Button("Quit",x,424,295)){RememberSettings();Quit();}
            Label("Quitting restores the last save.",x,470,296,17,dim);
            Label(Key("Volume","Volume    ·    D-pad left / right"),x,516,296,18,gold);
            volume=GUI.HorizontalSlider(new Rect(x,536,295,22),volume,0,1);
            Label(Key("Look sensitivity","Sensitivity    ·    D-pad up / down"),x,585,296,18,gold);
            sensitivity=GUI.HorizontalSlider(new Rect(x,605,295,22),sensitivity,.35f,5);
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
            if(slot==0)Label("No relics bound",r,146,col,20,dim);
            Box(r,505,col,1,Fade(dim,.25f));
            Label("Corruption",r,544,153,20,gold,true);
            Notches(r+174,544,run.corruption);
            string risk=run.corruption switch{
                0=>"Veymar rests.",
                1=>"Red couriers call a frenzy.",
                2=>"Gold tethers heal. Surge fractures foes.",
                3=>"Ripostes echo. Guardians send aftershocks.",
                _=>"A fracture repeats. Vesper recalls a wing."
            };
            Label(risk,r,582,col,19,run.corruption==0?dim:blush);
            if((run.outworks&4)!=0)Label("Perfect Blinks fracture nearby foes.",r,618,col,19,aqua);
            SaveMessage(664);
        }
    }
}
