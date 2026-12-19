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

        static string SigilName(int id)=>id switch{1=>"Split Bell",2=>"Afterimage",_=>"Lodestone"};
        static Color SigilColor(int id)=>id switch{1=>gold,2=>aqua,_=>purple};
        static string SigilBase(int id)=>id switch{
            1=>"The third cut fractures a foe.",
            2=>"Perfect Blink leaves a cutting echo.",
            _=>"Charged hits pull in nearby biters."
        };
        static string SigilGift(int id)=>id switch{
            1=>"Break a fracture to pass it on once.",
            2=>"An echo can repeat a charged heavy.",
            _=>"Heavy releases pull in the healer."
        };
        void SyncDraft(){
            if(shownOffers==run.offers)return;
            shownOffers=run.offers;
            draftIndex=0;
        }
        void FocusDraft(int i){
            if(i==draftIndex)return;
            draftIndex=i;
            music.Cue("ui");
        }
        void ChooseDraft(Gamepad gp,bool take){
            SyncDraft();
            int n=shownOffers.Length;
            if(n==0)return;
            bool left=Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A)||
                gp!=null&&(gp.leftShoulder.wasPressedThisFrame||gp.dpad.left.wasPressedThisFrame||gp.leftStick.left.wasPressedThisFrame);
            bool right=Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D)||
                gp!=null&&(gp.rightShoulder.wasPressedThisFrame||gp.dpad.right.wasPressedThisFrame||gp.leftStick.right.wasPressedThisFrame);
            if(left||right)FocusDraft((draftIndex+(left?n-1:1))%n);
            for(int i=0;i<n;i++)
                if(Input.GetKeyDown(KeyCode.Alpha1+i))FocusDraft(i);
            if(elapsed<.22f)return;
            if(CanMend&&(Input.GetKeyDown(KeyCode.R)||gp!=null&&gp.buttonWest.wasPressedThisFrame))MendInstead();
            else if(take)SelectRelic(shownOffers[draftIndex],false);
            else if(run.corruption<2&&(Input.GetKeyDown(KeyCode.X)||gp!=null&&gp.buttonNorth.wasPressedThisFrame))
                SelectRelic(shownOffers[draftIndex],true);
        }

        // Use the same three silhouettes on the reliquary, the HUD and the pause screen.
        void Sigil(float x,float y,int id,float size,Color c){
            var was=GUI.matrix;
            GUI.matrix=was*Matrix4x4.TRS(new Vector3(x,y),Quaternion.identity,new Vector3(size,size,1));
            if(id==1){
                Gem(0,-12,7,c);
                for(int sign=-1;sign<=1;sign+=2){
                    Box(sign*7-2,-8,4,14,c);
                    Box(sign*10-2,3,4,5,c);
                    Box(sign*8-6,7,12,3,c);
                }
                Gem(0,13,4,c);
            }else if(id==2){
                for(int i=-1;i<=1;i++){
                    GUI.matrix=was*Matrix4x4.TRS(new Vector3(x+i*10*size,y),Quaternion.Euler(0,0,30),new Vector3(size,size,1));
                    Box(-2,i==0?-18:-10,4,i==0?36:20,Fade(c,i==0?1:.65f));
                }
            }else{
                Gem(0,0,10,c);
                for(int sign=-1;sign<=1;sign+=2){
                    Box(sign*13-2,-9,4,18,c);
                    Box(sign*10-4,-12,8,3,c);
                    Box(sign*10-4,9,8,3,c);
                }
            }
            GUI.matrix=was;
        }
        void Notches(float x,float y,int amount){
            for(int i=0;i<2;i++){
                float px=x+i*22;
                Gem(px,y,11,i<amount?rose:dim);
                Gem(px,y,8,slate);
                if(i<amount)Gem(px,y,6,rose);
            }
        }
        void DrawCorruption(){
            if(run==null)return;
            Box(20,24,194,38,Fade(ink,.88f));
            Label("Corruption",33,43,130,16,paper,true);
            Notches(165,43,run.corruption);
            float x=42;
            for(int id=1;id<=4;id*=2){
                if((run.relics&id)==0)continue;
                Gem(x,85,24,(run.awakened&id)!=0?rose:Fade(dim,.48f));
                Gem(x,85,22,slate);
                Sigil(x,85,id,.64f,SigilColor(id));
                x+=43;
            }
            if(SaveBlocked)Label("Progress won't save",27,120,210,18,rose);
        }
        void DraftCard(int i,float x,float w){
            int id=shownOffers[i];
            bool selected=i==draftIndex;
            var tint=SigilColor(id);
            var frame=new Rect(x,155,w,304);
            bool hover=!testing&&frame.Contains(Event.current.mousePosition);
            float cx=x+w*.5f;
            Box(x,160,w,304,Fade(ink,.80f));
            Box(x,155,w,304,Fade(tint,selected?.90f:hover?.68f:.30f));
            Box(x+2,157,w-4,300,selected||hover?inset:slate);
            Box(x+w*.22f,155,w*.56f,selected?4:1,tint);
            if(!pad)Label((i+1).ToString(),x+18,184,30,18,selected?paper:dim);
            float pulse=selected?.14f*(1+Sin(Time.unscaledTime*3)):0;
            Gem(cx,228,68,Fade(tint,.06f+pulse*.36f));
            Gem(cx,228,50,Fade(tint,.55f+pulse));
            Gem(cx,228,48,slate);
            Sigil(cx,228,id,1.38f,tint);
            int body=w<320?17:19;
            Label(SigilName(id),x,297,w,26,selected?paper:tint,true,TextAnchor.MiddleCenter);
            Label(SigilBase(id),x,336,w,body,paper,false,TextAnchor.MiddleCenter);
            Box(cx-45,365,90,1,Fade(tint,.40f));
            Label("A W A K E N E D",x,387,w,15,run.corruption<2?rose:dim,false,TextAnchor.MiddleCenter);
            Label(SigilGift(id),x,417,w,body,run.corruption<2?paper:dim,false,TextAnchor.MiddleCenter);
            if(selected)Gem(cx,459,10,tint);
            if(!testing&&GUI.Button(frame,GUIContent.none,GUIStyle.none))FocusDraft(i);
        }
        void DrawDraft(){
            SyncDraft();
            int n=shownOffers.Length;
            float cx=width*.5f,w=Min(342,(width-100)/3);
            Box(0,0,width,720,Fade(ink,.86f));
            Center("V E Y M A R     /     R E L I C    "+(run.drafts+1),42,17,gold);
            Center("Bind a relic",84,40,paper,true);
            Center(n==1?"One relic remains.":
                Key("A / D   or   click a relic to select","LB / RB   or   D-pad to select"),126,19,dim);
            float left=cx-(n*(w+20)-20)/2;
            for(int i=0;i<n;i++)DraftCard(i,left+i*(w+20),w);
            if(n==0)return;
            int id=shownOffers[draftIndex],level=run.corruption;
            Label("Corruption",cx-88,503,160,18,paper,true);
            Notches(cx+56,503,level);
            Center(level==0?"Awakening provokes a frenzy. Stop the red courier before it calls.":
                level==1?"Awakening gives Surge a fracture wave. Strike the gold tether’s source to stop repairs.":
                "Corruption is full. You can still take the relic without drawing power.",542,20,level<2?gold:dim);
            bool take=Button(Key("Enter","A")+"     Take "+SigilName(id),level<2?cx-323:cx-155,603,310);
            bool awaken=level<2&&Button(Key("X","Y")+"     Awaken   ·   +1 corruption",cx+13,603,310);
            if(CanMend){
                int life=CeilToInt(Min(24,MaxHealth-hp));
                if(Button(Key("R","X")+"     Forgo a relic   ·   +"+life+" life",cx-165,665,330)&&elapsed>=.22f)MendInstead();
            }else Center("Relics and corruption last until this expedition ends.",661,18,dim);
            if(elapsed>=.22f&&(take||awaken))SelectRelic(id,awaken);
        }
        string ProfileLine(){
            int memories=(profile.memories&1)+((profile.memories>>1)&1)+((profile.memories>>2)&1);
            string powers=profile.learned switch{1=>"Phantom",2=>"Gravity",3=>"Phantom + Gravity",_=>"Dual axes"};
            return powers+"     /     "+memories+" of 3 memories     /     Remembrances   "+profile.remembrances+
                "     /     Deaths   "+profile.deaths;
        }
        void SaveMessage(float y){
            if(!string.IsNullOrEmpty(saveNotice))Center(saveNotice,y,18,SaveBlocked?rose:gold);
            else if(SaveBlocked)Center("Progress cannot be saved. Existing data is protected.",y,18,rose);
        }
        void DrawReconstruction(){
            Box(0,0,width,720,Fade(ink,elapsed));
            string cause=profile.lastDeath;
            string counter=cause switch{
                "Heart pulse"=>"Blink inside the pulse as its rings meet to fracture both keepers.",
                "Lung press"=>"Wait outside the ring, then cross as the pistons lift.",
                "Paired strike"=>"Give the second swing room. Strike after both blows.",
                "Headbutt"=>"Sidestep the lunge, then close in with both axes.",
                "Vesper’s leap"=>"Leave the landing circle before Vesper hits the ground.",
                _=>"Blink as the red rings meet. Strike immediately to riposte."
            };
            Center("T H E    H O L L O W    N A V E",113,17,gold);
            Center("A beat missed",171,52,paper,true);
            Center(cause+"     /     Corruption "+(run?.corruption??0)+" of 2",244,24,rose);
            Center(counter,288,23,paper);
            Box(width*.5f-106,348,212,1,Fade(gold,.5f));
            Gem(width*.5f,348,8,gold);
            Center("The cradle remembers",398,25,gold,true);
            Center(ProfileLine(),444,22,paper);
            Center("The currents have faded. Your next expedition begins with a new relic.",491,20,dim);
            if(elapsed>.6f&&Button(Key("Enter    Reconstruct","A    Reconstruct"),width/2-150,572))Reconstruct();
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
            Label("Rest",x,86,400,46,paper,true);
            if(Button(Key("Esc","A")+"    Resume",x,180))ResumeGame();
            if(CanSuspend){
                if(Button(Key("S","Y")+"    Suspend to title",x,236))FinishPause(false);
            }else Label(SaveBlocked?"Saving unavailable":"Suspend at a cleared refuge",x,236,340,19,dim);
            if(Button(Key("T","X")+"    Abandon expedition",x,292))confirmAbandon=true;
            if(Button("Leave game",x,348))Quit();
            Label("Quitting returns you to your last save.",x,400,370,18,dim);
            Label(Key("Volume","Volume    ·    D-pad left / right"),x,476,360,20,gold);
            volume=GUI.HorizontalSlider(new Rect(x,497,300,22),volume,0,1);
            Label(Key("Look sensitivity","Look sensitivity    ·    D-pad up / down"),x,555,360,20,gold);
            sensitivity=GUI.HorizontalSlider(new Rect(x,576,300,22),sensitivity,.35f,5);
            Box(r-41,76,1,536,Fade(dim,.23f));
            Label("Relics",r,84,320,30,gold,true);
            if(run!=null){
                int slot=0;
                for(int id=1;id<=4;id*=2){
                    if((run.relics&id)==0)continue;
                    bool awake=(run.awakened&id)!=0;
                    float y=142+slot++*82;
                    Sigil(r+18,y+13,id,1,SigilColor(id));
                    Label(SigilName(id)+(awake?"    ·    Awakened":""),r+54,y,380,18,SigilColor(id),true);
                    Label(SigilBase(id),r+54,y+24,370,18,paper);
                    if(awake)Label(SigilGift(id),r+54,y+45,370,18,dim);
                }
                if(slot==0)Label("No relics bound",r,144,380,20,dim);
                Notches(r+8,389,run.corruption);
                Label(run.corruption==0?"Veymar rests":run.corruption==1?"Red couriers call a frenzy":"Gold tethers heal. Surge fractures nearby foes.",
                    r+55,389,390,19,run.corruption==0?dim:rose);
            }
            var tips=pad?gamepadTips:keyboardTips;
            for(int j=0;j<tips.Length;j++)Label(tips[j],r,441+j*30,500,width<1100?17:19,paper);
            SaveMessage(664);
        }
    }
}
