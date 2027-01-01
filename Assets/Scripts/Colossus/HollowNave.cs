using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class HollowNave : MonoBehaviour
    {
        public Shader lit, unlit;
        enum View { None, Portal, Knight, Muster, Armory, Order, Recruit, Release, Result, Restart, Summary, Import, SaveError, Keeper, Coda }
        View panel;
        Camera eye;
        NaveDiorama court;
        ExpeditionStore store;
        ExpeditionData data;
        GuildTravel travel;
        VeilAudio sound;
        Font serif, sans;
        GUIStyle face;
        readonly GUIContent caption = new();
        int focus, viewed, wing, arriving = -1;
        Vector2 lastMouse, pointer;
        bool highlight, showControls, inspecting, mouseMode;
        Rect Details => new(Mid-403,503,245,46);
        bool pad, waitRelease = true, hasFocus = true;
        float volume, age, scale, width, clock, opened;
        string message;
        static Color gold => Argent.White;
        static Color silver => Argent.White;
        static Color lilac => Argent.Muted;
        static Color night => Argent.Black;
        static Color blue => Argent.Blue;

        internal string Panel => panel.ToString();
        internal int FocusedFacility => focus;
        public bool Loading => travel && travel.Busy;
        public Vector3 Anchor(int id) => court.Anchor(id == 1 ? NaveDiorama.KnightSite(viewed) : id);
        CampaignData Campaign => data.campaign;
        bool HasResult => data.result.outcome != ExpeditionOutcome.None;
        bool Receipt => HasResult && !data.result.acknowledged;
        bool Finished => Campaign.Complete || Campaign.Extinct;
        bool Altar => Campaign.stage == 5 && data.run?.checkpoint == 5;
        bool CanAbsorb => Campaign.corruption < 4 && !Campaign.shop.darkened;
        bool CanChooseWing => Campaign.stage == 1 && Campaign.wing == 0;
        bool FounderLeads => Campaign.stage == 0 && !data.inducted && data.deaths == 0;
        bool Vacancy => Campaign.stage > 0 && Campaign.knights.Length == 2 && !Finished && data.run == null;
        View CourtPanel => Finished ? View.Summary : Campaign.keeperPending ? View.Keeper : View.None;
        bool Roster => panel == View.Knight || panel == View.Muster;
        bool HasReview => panel == View.Order && HasResult || panel == View.Summary ||
            panel == View.Muster && Vacancy ||
            panel == View.Portal && data.run == null && !FounderLeads && Campaign.Living > 1;
        string Mark(int i) => Campaign.knights[i].Role;
        static string Specialty(int i) => Pilgrimage.evolutions[i];
        float Mid => width * .5f;
        Rect Order => new(width-167,9,146,46);
        Rect Main => new(Mid+177,616,238,52);
        Rect Back => new(Mid-415,616,139,52);
        Rect Review => panel==View.Order ? new Rect(Mid-415,616,212,52) : new Rect(Mid-70,616,232,52);
        Rect Option => Roster ? new Rect(Mid+74,355,170,43) :
            panel==View.Portal && CanChooseWing ? new Rect(Mid-414,358,406,74) :
            panel==View.Summary ? new Rect(Mid-415,616,164,52) :
            panel==View.Order ? new Rect(Mid+16,616,146,52) :
            new Rect(Mid-253,616,270,52);
        Rect Second => Roster ? new Rect(Mid+254,355,161,43) :
            panel==View.Portal && CanChooseWing ? new Rect(Mid+8,358,406,74) :
            new Rect(Mid-193,616,197,52);
        Rect CourtOpen => new(Mid-116,666,232,42);
        Rect CourtTag(int id)
        {
            var p=eye.WorldToScreenPoint(Anchor(id));
            float w=id==1?164:139;
            float y=Clamp((Screen.height-p.y)/scale-47,68,495);
            return new Rect(Clamp(p.x/scale-w/2,18,width-w-18),y,w,42);
        }

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1;
            travel = gameObject.AddComponent<GuildTravel>();
            store = ExpeditionStore.OpenCampaign();
            data = store.LoadCampaign();
            message = store.Notice;
            if (store.Blocked) panel = View.SaveError;
            else if (data.revision == 0)
            {
                if (store.ImportAvailable) panel = View.Import;
                else if (!store.StartCampaign(ref data,false)) { panel = View.SaveError; message = store.Notice; }
            }
            else if (Receipt)
            {
                // Victory is already permanent. Return to the closing scene
                // until the player has watched it and returned to the Nave.
                panel = Campaign.Complete ? View.Coda : View.Result;
                if (data.result.outcome == ExpeditionOutcome.Extract) arriving = Campaign.selected;
            }
            else panel = CourtPanel;
            viewed = Campaign.selected;
            eye = new GameObject("Sanctuary camera", typeof(AudioListener)).AddComponent<Camera>();
            eye.tag = "MainCamera";
            court = new NaveDiorama(eye,lit,unlit,Campaign);
            volume = PlayerPrefs.GetFloat("CyberVeil.Heart.v1.volume",.74f);
            sound = gameObject.AddComponent<VeilAudio>();
            sound.Init();
            sans = Argent.Body;
            serif = Argent.Heading;
            lastMouse = Mouse.current?.position.ReadValue() ?? Vector2.zero;
            Measure();
            GuildProbe.Attach();
            if (panel == View.Coda) travel.Go(GuildTravel.Heart);
        }

        void OnDestroy()
        {
            DisposeArmory();
            court?.Dispose();
        }

        void OnApplicationFocus(bool active)
        {
            if (active == hasFocus) return;
            hasFocus = active;
            // Ignore held confirmations on return. A focus notification with
            // neutral input must not discard the next new button edge.
            if (active) waitRelease = GuildTravel.Held;
        }

        void Measure()
        {
            scale = Min(Max(1,Screen.width)/960f,Max(1,Screen.height)/720f);
            width = Screen.width/scale;
        }

        void Open(View value)
        {
            panel = value;
            inspecting=false;
            if (value==View.None && !pad) highlight=showControls=false;
            opened = clock;
            waitRelease = true;
            sound.Cue("ui");
            if (!store.Blocked) message = "";
            if (value == View.Armory) EnterArmory();
            if (value == View.None) viewed = Campaign.selected;
        }

        void Inspect()
        {
            if (focus == 0)
            {
                if (Finished) { Open(View.Summary); return; }
                wing = data.run?.zone ?? Campaign.NextZone;
            }
            Open((View)(focus+1));
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Failed()
        {
            message = string.IsNullOrEmpty(store.Notice) ? "The order could not be updated. Reopen the sanctuary." : store.Notice;
            waitRelease = true;
        }

        void Begin(bool import)
        {
            if (!store.StartCampaign(ref data,import)) { Failed(); return; }
            Open(View.None);
        }

        bool CanLead(int index) => !Finished && !Campaign.knights[index].dead && data.run == null && (index == 0 || !FounderLeads);

        void ResolveKeeper(int choice)
        {
            if (!store.TryKeeper(ref data,choice)) { Failed(); return; }
            focus = 0;
            Open(View.None);
            if (choice == 2) sound.Cue("surge");
        }

        void Confirm()
        {
            waitRelease = true;
            switch (panel)
            {
                case View.None: Inspect(); return;
                case View.SaveError: Quit(); return;
                case View.Import: Begin(true); return;
                case View.Coda: travel.Go(GuildTravel.Heart); return;
                case View.Keeper:
                    if (CanAbsorb) ResolveKeeper(2);
                    else ResolveKeeper(0);
                    return;
                case View.Portal:
                    if (data.run == null && !store.Launch(ref data,wing)) break;
                    sound.Cue("reveal");
                    travel.Go(GuildTravel.Heart);
                    return;
                case View.Knight:
                case View.Muster:
                    if (Finished) { Open(View.Summary); return; }
                    if (CanLead(viewed) && viewed != Campaign.selected && !store.SelectKnight(ref data,viewed)) break;
                    focus = 0;
                    Open(View.None);
                    return;
                case View.Recruit:
                    if (!store.Recruit(ref data)) break;
                    viewed = 2;
                    Open(View.Muster);
                    sound.Cue("secret");
                    return;
                case View.Release:
                    if (!store.TryResolve(ref data,data.run.id,ExpeditionOutcome.Abandon)) break;
                    Open(View.Result);
                    return;
                case View.Result:
                    if (!Receipt) { Open(View.Order); return; }
                    if (!store.TryAcknowledge(ref data,data.result.runId)) break;
                    focus = 0;
                    Open(CourtPanel);
                    return;
                case View.Restart:
                    if (!store.RestartCampaign(ref data)) break;
                    arriving = -1;
                    focus = 0;
                    Open(View.None);
                    return;
                case View.Summary:
                    Open(View.Restart);
                    return;
                default: Open(View.None); return;
            }
            Failed();
        }

        void BackOut()
        {
            switch (panel)
            {
                case View.Import:
                case View.Coda:
                case View.Keeper:
                case View.SaveError: Quit(); break;
                case View.Result:
                    if (!Receipt) Open(View.Order);
                    else if (store.Blocked) Quit();
                    break;
                case View.Release: Open(View.Portal); break;
                case View.Recruit: Open(View.Muster); break;
                case View.Restart: Open(Finished ? View.Summary : View.Order); break;
                case View.Summary: break;
                default: Open(CourtPanel); break;
            }
        }

        void Additional()
        {
            if (panel == View.Order && HasResult) Open(View.Result);
            else if (panel == View.Summary) { viewed = Campaign.selected; Open(View.Muster); }
            else if (panel == View.Muster && Vacancy)
            {
                if (Campaign.cash >= 5) Open(View.Recruit);
                else message = Campaign.stage==5 ? "Hire for 5 fragments. No bounties remain." :
                    "Save 5 fragments to recruit.";
            }
            else if (panel == View.Portal && data.run == null && !FounderLeads && Campaign.Living > 1)
            {
                int n = Campaign.knights.Length;
                int i = Campaign.selected;
                do { i = (i+1)%n; } while (Campaign.knights[i].dead);
                if (!store.SelectKnight(ref data,i)) Failed();
                else sound.Cue("ui");
            }
        }

        void Update()
        {
            Measure();
            float dt = Time.unscaledDeltaTime;
            clock += dt;
            age += dt;
            int site = focus == 1 ? NaveDiorama.KnightSite(viewed) : focus;
            court.Tick(clock,panel==View.None && highlight ? site : -1,Campaign,arriving);
            sound.Mix(0,false,1,volume*(Loading ? .25f : 1),0);
            if (Loading || (!hasFocus && !ExpeditionStore.GuildTesting)) return;
            if (waitRelease)
            {
                waitRelease = GuildTravel.Held;
                return;
            }
            var gp = Gamepad.current;
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            var point = mouse?.position.ReadValue() ?? Vector2.zero;
            pointer = new Vector2(point.x,Screen.height-point.y)/scale;
            bool click = mouse?.leftButton.wasPressedThisFrame == true;
            bool moved = (point-lastMouse).sqrMagnitude > .5f;
            lastMouse = point;
            if (click || moved || keys?.anyKey.wasPressedThisFrame == true) pad = false;
            if(click || moved)mouseMode=true;
            if(keys?.anyKey.wasPressedThisFrame==true)mouseMode=false;
            bool ok = keys?.enterKey.wasPressedThisFrame == true || gp?.buttonSouth.wasPressedThisFrame == true;
            bool cancel = keys?.escapeKey.wasPressedThisFrame == true || gp?.buttonEast.wasPressedThisFrame == true ||
                          gp?.startButton.wasPressedThisFrame == true || mouse?.rightButton.wasPressedThisFrame == true;
            bool other = keys?.xKey.wasPressedThisFrame == true || gp?.buttonWest.wasPressedThisFrame == true;
            bool review = keys?.rKey.wasPressedThisFrame == true || gp?.buttonNorth.wasPressedThisFrame == true;
            bool tab = keys?.tabKey.wasPressedThisFrame == true || gp?.selectButton.wasPressedThisFrame == true;
            int nav = gp?.dpad.left.wasPressedThisFrame == true || keys?.leftArrowKey.wasPressedThisFrame == true ? -1 :
                gp?.dpad.right.wasPressedThisFrame == true || keys?.rightArrowKey.wasPressedThisFrame == true || tab ? 1 : 0;
            if (gp != null && (gp.buttonSouth.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame ||
                gp.startButton.wasPressedThisFrame || gp.buttonWest.wasPressedThisFrame || gp.dpad.IsPressed() ||
                gp.selectButton.wasPressedThisFrame || gp.buttonNorth.wasPressedThisFrame)) pad = true;
            if(pad)mouseMode=false;
            if (panel == View.Armory) { TickArmory(); return; }
            bool Hit(Rect r) => click && r.Contains(pointer);
            if (panel != View.None)
            {
                if (panel==View.Muster && !Campaign.knights[viewed].dead && (other || Hit(Details)))
                {
                    inspecting=!inspecting;
                    sound.Cue("ui");
                    return;
                }
                if (ok || Hit(Main)) Confirm();
                else if (cancel || panel!=View.Order && panel!=View.Summary && Hit(Back)) BackOut();
                else if (HasReview && (review || Hit(Review))) Additional();
                else if (panel == View.Order && data.run == null && (tab || Hit(Second))) Open(View.Restart);
                else if (panel == View.Import && (other || Hit(Option))) Begin(false);
                else if (panel == View.Keeper && (other || Hit(Option))) ResolveKeeper(0);
                else if ((panel == View.Order || panel == View.Summary) && (other || Hit(Option))) Quit();
                else if (panel == View.Portal && data.run != null && !Altar && (other || Hit(Option))) Open(View.Release);
                else if (Roster || panel == View.Portal && CanChooseWing)
                {
                    if (Hit(Option)) nav = -1;
                    if (Hit(Second)) nav = 1;
                    if (nav == 0) return;
                    if (Roster) {
                        viewed = (viewed+nav+Campaign.knights.Length)%Campaign.knights.Length;
                        inspecting=false;
                    }
                    else wing = nav < 0 && click ? 1 : click ? 2 : 3-wing;
                    sound.Cue("ui");
                }
                return;
            }
            if (cancel || Hit(Order)) { Open(View.Order); return; }
            if (nav != 0)
            {
                highlight = showControls = true;
                focus = (focus+nav+4)%4;
                viewed = Campaign.selected;
                sound.Cue("ui");
                return;
            }
            if (ok || showControls && Hit(CourtOpen)) { Inspect(); return; }
            if ((!moved && !click) || showControls && CourtOpen.Contains(pointer)) return;
            showControls=false;
            bool knightTag=highlight && focus==1;
            highlight=false;
            if(Order.Contains(pointer))return;
            // The plaques are as clickable as the buildings. Keep the same
            // focus order for players switching back to the D-pad.
            for(int i=0;i<4;i++){
                if(i==1 && !knightTag || !CourtTag(i).Contains(pointer))continue;
                highlight=true;
                focus=i;
                if(click) Inspect();
                return;
            }
            int target = court.Pick(point);
            if (target < 0) return;
            highlight=true;
            focus = target > 3 ? 1 : target;
            viewed = focus != 1 ? Campaign.selected : target == 1 ? 0 : target-3;
            if (click) Inspect();
        }
        static void Fill(Rect r,Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        void Text(string value,Rect r,int size,Color color,bool title=false,TextAnchor align=TextAnchor.MiddleCenter)
        {
            face ??= new GUIStyle { wordWrap = false, clipping = TextClipping.Clip };
            face.font = title ? serif : sans;
            face.fontSize = size;
            face.fontStyle = title && size>=26?FontStyle.Italic:FontStyle.Normal;
            face.alignment = align;
            face.normal.textColor = color;
            caption.text = value;
            float measured = face.CalcSize(caption).x;
            if (measured > r.width) face.fontSize = Max(12,FloorToInt(size*r.width/measured));
            GUI.Label(r,caption,face);
        }
        void Diamond(float x,float y,float radius,Color color)
        {
            Argent.Jewel(x,y,2*radius,color);
        }

        void OnGUI()
        {
            if (court == null || Event.current.type != EventType.Repaint) return;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            if (panel == View.None) CourtHome();
            else if (panel == View.Armory) DrawArmory();
            else
            {
                float t=SmoothStep(0,1,Clamp01((clock-opened)/.16f));
                Fill(new Rect(0,0,width,720),new Color(.015f,.021f,.035f,.59f*t));
                GUI.matrix *= Matrix4x4.Translate(new Vector3(0,12*(1-t),0));
                if (panel == View.Portal) CourtPortal();
                else if (Roster) CourtRoster();
                else if (panel == View.Order || panel == View.Summary) CourtRecord();
                else if (panel == View.Result) CourtResult();
                else CourtDecision();
            }
            string notice = travel.Error.Length > 0 && (panel == View.Portal || panel == View.Coda) ? travel.Error : message;
            if (!string.IsNullOrEmpty(notice))
            {
                float y=panel==View.None?156:panel==View.Armory?5:78;
                Argent.Tile(new Rect(Mid-373,y,746,48),Argent.Red,true);
                Text(notice,new Rect(Mid-344,y,688,48),19,silver);
            }
            if (age < .4f) Fill(new Rect(0,0,width,720),new Color(.012f,.018f,.026f,1-age/.4f));
            GUI.matrix = saved;
        }

        static string ZoneName(int zone) => zone switch
        {
            0 => "Nave assault", 1 => "Orchard of Glass", 2 => "Red Lung",
            3 => "The Crossing", 4 => "The Spine", _ => "The Black Heart"
        };

        string Ending => Campaign.ending == 1 ? "Save Veymar" : "Carry the City";
        string CourtOK => pad?"A":"Enter";
        string CourtExtra => pad?"Y":"R";
        string CourtCancel => pad?"B":"Esc";
        string Condition(KnightData k) => k.dead ? "Fallen" : Campaign.stage==5 ? "100 HP" :
            k.winded ? "75 HP (winded)" : "100 HP";
        void CourtLine(string value,float x,float y,float w,int size,Color color,bool bold=false)
            => Text(value,new Rect(x,y-19,w,38),size,color,bold,TextAnchor.MiddleLeft);

        void CourtAction(Rect r,string key,string label,Color tint,bool primary=false)
        {
            bool hover=!pad && r.Contains(pointer);
            bool pressed=hover && Mouse.current?.leftButton.isPressed==true;
            if(pressed){r.y+=2;r.height-=2;}
            if(mouseMode)key="";
            string captionText=key.Length==0?label:key+"    "+label;
            if(primary){
                if(hover)Argent.Shine(r.center.x,r.center.y,r.width*1.4f,r.height*1.7f,new Color(.3f,.6f,1,.6f));
                mounts.Draw(r,tint==Argent.Red?ArmoryMounts.Cut.Inactive:ArmoryMounts.Cut.Button);
                Type(captionText,new Rect(r.x+19,r.y,r.width-38,r.height),20,silver,true);
            }else{
                if(hover)Argent.Button(r,tint,false,true);
                Type(captionText,new Rect(r.x+9,r.y,r.width-18,r.height),18,hover?silver:lilac);
            }
        }

        void CourtHome()
        {
            var c=Campaign;
            // Spendable fragments, lives and pressure share one strip.
            Argent.Mist(new Rect(-170,-36,780,166),.62f);
            Argent.Mist(new Rect(width-265,-42,368,168),.58f);
            Argent.Rule(27,56,434,blue);
            Argent.Icon("shard",new Rect(32,18,24,25),blue);
            CourtLine(c.cash+(c.cash==1?" fragment":" fragments"),66,30,115,17,silver,true);
            Argent.Icon("knight",new Rect(191,18,25,25),silver);
            CourtLine(c.Living+" alive",224,30,65,17,c.Living==1?Argent.Red:silver,true);
            CourtLine("Corruption",296,30,92,17,lilac);
            for(int i=0;i<4;i++)
                Argent.Jewel(398+i*18,30,15,i<c.corruption?Argent.Pink:Argent.Muted);
            if(Order.Contains(pointer))Argent.Button(Order,blue,false,true);
            Text(pad?"Start":"Esc",new Rect(width-160,10,58,40),17,lilac,true);
            Fill(new Rect(width-104,21,1,19),new Color(.66f,.62f,.82f,.42f));
            Text("Order",new Rect(width-91,10,67,40),17,lilac,true);
            Argent.Rule(width-160,51,138,blue);
            // The only floating labels belong to the three facilities.
            // A knight's name appears on inspection so the floor stays clear.
            for(int i=0;i<4;i++){
                if(i==1 && (!highlight || focus!=1)) continue;
                bool lit=highlight && i==focus;
                var r=CourtTag(i);
                var accent=i==3?Argent.Violet:i==2?silver:blue;
                Argent.Mist(new Rect(r.x-39,r.y-13,r.width+78,68),.66f);
                if(lit)Argent.Button(r,accent,true,!pad&&r.Contains(pointer));
                Argent.Icon(CourtSymbol(i),new Rect(r.x+17,r.y+8,26,26),lit?silver:accent);
                Text(i switch{0=>"Portal",1=>Mark(viewed),2=>"Muster",_=>"Armory"},
                    new Rect(r.x+45,r.y,r.width-55,r.height),17,lit||i==2?silver:lilac,true);
                if(!lit)Argent.Rule(r.x+17,r.yMax-3,r.width-34,accent);
            }
            if(!highlight)return;
            string hint=focus switch{
                0=>Altar?"Return to the altar":data.run!=null?"Resume "+ZoneName(data.run.zone):
                    CanChooseWing?"Choose your first wing":ZoneName(c.NextZone),
                1=>viewed==c.selected?"Leading the order":"Reserve",
                2=>Vacancy?"Recruit   ·   5 fragments":"Roster and memorial",
                _=>data.run!=null?"Equipment locked during expeditions":
                    c.stage==0?"Unlock after the Nave assault":c.shop.voucher?"Free reroll available":"Equipment and upgrades"
            };
            var tint=focus==3?Argent.Violet:blue;
            // A single contextual line leaves the actor and the path in view.
            Argent.Mist(new Rect(Mid-370,showControls?568:605,740,160),.85f);
            Text(hint,new Rect(Mid-302,showControls?613:654,604,39),20,silver,true);
            if(showControls)CourtAction(CourtOpen,CourtOK,focus switch{
                0=>"Open portal",1=>"Inspect",2=>"Muster",_=>"Armory"
            },tint,true);
        }

        static string CourtSymbol(int id) => id switch{0=>"gate",1=>"knight",2=>"muster",_=>"armory"};

        // Keep the court and actors visible above the active sheet. Group
        // irreversible choices away from the main action at bottom right.
        void CourtSheet(float top,string icon,string kicker,string title,Color accent,float titleWidth=735)
        {
            Argent.Panel(new Rect(Mid-448,top,896,700-top),accent);
            Argent.Icon(icon,new Rect(Mid-411,top+26,52,52),accent);
            CourtLine(kicker,Mid-342,top+34,titleWidth,15,accent,true);
            Type(title,new Rect(Mid-342,top+43,titleWidth,42),30,silver,true,false,TextAnchor.MiddleLeft);
            Argent.Rule(Mid-408,top+94,816,accent);
        }

        void CourtFact(float y,string icon,string value,Color tint,bool emphasis=false)
        {
            if(string.IsNullOrEmpty(value))return;
            Argent.Icon(icon,new Rect(Mid-406,y-12,24,24),tint);
            CourtLine(value,Mid-368,y,775,emphasis?21:19,tint,emphasis);
        }

        static string Bounty(int count) => count==1?"1 fragment":count+" fragments";
        static string Service(KnightData knight) => knight.service==1?"1 bounty":knight.service+" bounties";

        // Short stats share a baseline. Their icons separate the values.
        void CourtStat(float x,float y,string icon,string value,Color tint,float span=215)
        {
            Argent.Icon(icon,new Rect(Mid+x,y-14,28,28),tint);
            CourtLine(value,Mid+x+38,y,span-38,21,silver,true);
        }

        void CourtPortal()
        {
            var c=Campaign;
            var r=data.run;
            var knight=c.knights[c.selected];
            string health=r==null?Condition(knight):CeilToInt(r.hp)+" HP";
            var accent=wing==2?Argent.Violet:blue;
            string subtitle="Expedition "+(c.stage+1)+" of 6";
            string warning=c.Living==1?"Last knight. Death ends the campaign.":"Death permanently costs this knight and their specialty.";
            if(r!=null)warning=c.Living==1?"Death or forfeit ends the campaign.":"Death or forfeit costs this knight.";
            string mission, bonus;
            if(Altar){
                mission="Touch the Heart to decide the city's fate.";
                bonus="Victory secured. This choice is final.";
            }else if(r!=null){
                mission=r.phase==ExpeditionPhase.Decision?"Return with your bounty or risk it.":
                    r.depth==2?"Finish the bonus fight with your current health.":
                    "Resume at the checkpoint. Equipment locked.";
                bonus="";
            }else{
                mission=wing switch {
                    0=>"Defeat the sentries, then survive two waves.",
                    1=>"Break the seal and defeat the leapers.",
                    2=>"Break the seal and defeat the Costal Guard.",
                    3=>"Clear the crossing.",
                    4=>$"Defeat the patrol and three waves of {ExpeditionStore.PackSize(4,false,1,c.corruption)}.",
                    _=>"Defeat Vesper and reach the altar. No extraction."
                };
                if(wing>=1 && wing<=3){
                    string reward=wing==1?"4 fragments":wing==2?"3 fragments":"3 fragments and a reroll";
                    bonus="Optional   "+Pilgrimage.BonusForecast(wing,ExpeditionStore.Variant(c,wing),c.corruption)+"   Earn "+reward+".";
                }
                else if(wing==5){
                    bonus=c.corruption==4?"Vesper recalls "+Recall(c)+". ":"";
                    bonus+=c.garden==1?"The keeper shields the first pulse.":c.garden==2?"Heart pulses come faster.":"All knights start at full life.";
                }else bonus=wing==0?"Unlock the Armory and recruitment.":
                    "Unlock the final Armory visit.";
            }
            if(CanChooseWing){
                CourtSheet(245,"gate",subtitle,"Choose your first wing",accent);
                void Wing(Rect tile,int zone,string gift,Color hue){
                    bool chosen=wing==zone;
                    Argent.Tile(tile,hue,chosen,!pad&&tile.Contains(pointer));
                    Argent.Icon(zone==1?"bolt":"wave",new Rect(tile.x+18,tile.y+18,38,38),hue);
                    CourtLine(ZoneName(zone),tile.x+68,tile.y+24,261,21,silver,true);
                    CourtLine(gift,tile.x+68,tile.y+51,316,17,chosen?hue:lilac);
                    if(chosen)Argent.Icon("check",new Rect(tile.xMax-47,tile.y+14,23,23),hue);
                }
                Wing(Option,1,"Phantom dashes through foes",blue);
                Wing(Second,2,"Gravity pulls foes together",Argent.Violet);
                CourtLine("Deploying commits you to this wing.",
                    Mid-404,454,812,17,lilac);
            }else{
                string stage=r!=null?"Expedition suspended":wing==c.wing && wing!=0 && c.stage==1?"Locked route":subtitle;
                CourtSheet(358,"gate",stage,Altar?"Return to the altar":ZoneName(wing),accent);
            }
            CourtStat(-406,485,"knight",knight.Role,accent);
            CourtStat(-171,485,"heart",health,Argent.Red);
            if(wing<5)CourtStat(90,485,"shard",r==null?"+5 fragments":Bounty(r.cargo)+" at risk",blue,317);
            CourtFact(519,"axe",mission,silver);
            CourtFact(551,wing==5?"heart":wing>=1&&wing<=3?"shard":"star",bonus,accent);
            if(!Altar)CourtFact(585,"death",warning,Argent.Red);
            if(r!=null&&!Altar)CourtAction(Option,"X","Forfeit knight",Argent.Red);
            if(HasReview)CourtAction(Review,CourtExtra,"Switch knight",blue);
            CourtAction(Back,CourtCancel,"Back",lilac);
            CourtAction(Main,CourtOK,travel.Error.Length>0?"Retry portal":r!=null?"Resume":"Deploy",accent,true);
        }
        void CourtRoster()
        {
            var c=Campaign;
            var k=c.knights[viewed];
            var accent=k.dead?Argent.Red:blue;
            string status=k.dead?"Memorial":viewed==c.selected?"Leading the order":"Reserve";
            CourtSheet(330,k.dead?"death":"knight",status,k.Role,accent,386);
            CourtAction(Option,"","Previous",lilac);
            CourtAction(Second,"","Next",lilac);
            if(k.dead){
                CourtStat(-406,457,"death",k.cause,Argent.Red,420);
                CourtStat(85,457,"star",Service(k),blue);
                CourtFact(504,"shield",Pilgrimage.CounterTip(k.cause),silver);
                CourtFact(553,"lock","Personal ranks lost. Purchased ranks stay with the order.",lilac);
            }else{
                bool detail=panel==View.Knight || inspecting;
                int personal=k.service>=2?2:1;
                int shared=(c.purchased>>(k.specialty*2))&3;
                int rank=(c.Effective(viewed)>>(k.specialty*2))&3;
                CourtStat(-406,457,"heart",Condition(k),Argent.Red,239);
                if(detail)CourtStat(-155,457,"star",Service(k),blue);
                Illustration(-1-k.specialty,Mid+102,457,39);
                CourtLine(Specialty(k.specialty),Mid+132,457,181,21,silver,true);
                if(panel==View.Muster){
                    Argent.Icon("eye",new Rect(Details.x+6,Details.y+11,24,24),blue);
                    CourtAction(Details,"X",detail?"Hide details":"Inspect knight",blue);
                }
                if(detail){
                    for(int i=0;i<3;i++)Argent.Jewel(Mid+327+i*29,457,22,i<rank?blue:Argent.Muted);
                    float x=panel==View.Muster?Mid-131:Mid-403;
                    CourtLine(Pilgrimage.GrowthText(k.specialty,rank),x,510,Mid+405-x,19,blue,true);
                    string progress=personal==2?"Veteran":k.service==0?"2 wins to veteran":"1 win to veteran";
                    string source=shared>0?$"{personal} personal + {shared} shared":$"Rank {rank}";
                    CourtLine($"Waves   ·   {source}   ·   {progress}",x,540,Mid+405-x,17,lilac);
                }
                CourtFact(575,"shield",Finished?"Campaign complete.":data.run!=null?"Leader locked during expeditions.":
                    c.stage==5?"Wave ranks have no effect against Vesper.":FounderLeads?"The Founder leads the first assault.":
                    k.winded?"Win with another knight to restore full health.":
                    "A win leaves this knight winded at 75 HP.",silver);
            }
            bool choose=CanLead(viewed)&&c.selected!=viewed;
            if(choose)CourtAction(Back,CourtCancel,"Back",lilac);
            if(HasReview)CourtAction(Review,CourtExtra,"Recruit · 5 fragments",Argent.Violet);
            CourtAction(Main,CourtOK,choose?"Make leader":Finished?"Final record":"Return",accent,true);
        }

        void CourtRecord()
        {
            var c=Campaign;
            bool summary=panel==View.Summary;
            var accent=c.Extinct?Argent.Red:blue;
            string title=summary?c.Complete?Ending:"The order has fallen":"The order";
            string status=summary?c.Complete?"Victory":"Campaign ended":"Campaign record";
            CourtSheet(177,c.Extinct?"death":summary?"star":"muster",status,title,accent);
            float x=Mid-405;
            CourtStat(-405,309,"gate",$"{c.stage} of 6 stages",blue);
            CourtStat(-153,309,"death",$"{c.knights.Length-c.Living} fallen",Argent.Red);
            CourtStat(60,309,"shard",Bounty(c.cash),blue);
            for(int i=0;i<4;i++)Argent.Jewel(x+725+22*i,309,19,i<c.corruption?Argent.Pink:Argent.Muted);
            string powers=c.powers switch{3=>"Phantom and Gravity",2=>"Gravity",1=>"Phantom",_=>"None yet"};
            string ranks="",relics="";
            for(int i=0;i<Pilgrimage.evolutions.Length;i++){
                int rank=(c.purchased>>(i*2))&3;
                if(rank>0)ranks+=Pilgrimage.evolutions[i]+" "+rank+"    ";
            }
            for(int bit=1;bit<=128;bit<<=1)
                if((c.equipped&bit)!=0)relics+=Pilgrimage.SigilName(bit)+((c.awakened&bit)!=0?" +":"")+"    ";
            string memories=((data.memories&1)!=0?"Roots   ":"")+((data.memories&2)!=0?"Iron   ":"")+((data.memories&4)!=0?"Touch   ":"");
            void Row(string icon,string key,string value,float y){
                Argent.Icon(icon,new Rect(x,y-12,24,24),blue);
                CourtLine(key,x+38,y,171,17,lilac,true);
                CourtLine(value,x+211,y,597,19,silver);
            }
            Row("bolt","Powers",powers,354);
            Row("axe","Shared ranks",ranks.Length==0?"None":ranks,391);
            Row("star","Equipped relics",relics.Length==0?"None":relics,428);
            Row("eye","Archive",(memories==""?"No memories yet":memories)+
                "      Endings   "+ExpeditionStore.UsedSlots(data.endings&3)+" of 2",465);
            Argent.Rule(Mid-407,497,814,accent);
            CourtFact(532,"gate",c.Extinct?"Last loss in "+ZoneName(c.NextZone)+"     "+data.lastDeath:
                c.Complete?Mark(c.selected)+" defeated Vesper.":
                Altar?"Return to the altar to decide Veymar's fate.":
                CanChooseWing?"Choose your first wing.":"Next stop, "+ZoneName(c.NextZone),accent,true);
            if(summary || data.run!=null)CourtLine(summary?"A new order keeps your archive.":
                "Finish or forfeit this expedition before starting over.",x,575,812,18,lilac);
            if(summary)CourtAction(Review,CourtExtra,"Memorial",blue);
            else{
                if(HasResult)CourtAction(Review,CourtExtra,"Last expedition",blue);
                if(data.run==null)CourtAction(Second,pad?"View":"Tab","New campaign",Argent.Violet);
            }
            CourtAction(Option,"X","Quit",lilac);
            CourtAction(Main,CourtOK,summary?"New campaign":"Return",blue,true);
        }

        void CourtResult()
        {
            var c=Campaign;
            var r=data.result;
            var member=System.Array.Find(c.knights,knight=>knight.id==r.knightId);
            bool win=r.outcome==ExpeditionOutcome.Extract;
            var accent=win?blue:Argent.Red;
            CourtSheet(338,win?"check":"death",win?"Expedition complete":"Knight lost",
                member.Role+(win?" returns":" has fallen"),accent);
            if(win){
                CourtStat(-406,465,"check","+"+Bounty(r.banked),blue);

                CourtStat(103,465,"shard",$"{c.cash} in treasury",blue);
                string power=(r.learned&1)!=0?"Phantom":"Gravity";
                CourtFact(506,"star",c.stage switch{
                    1=>"Visit the Armory or recruit at the Muster.",
                    2=>power+" for all knights. Next stop, "+ZoneName(c.NextZone)+".",
                    3=>power+" secured. A third slot costs 5 fragments and 1 corruption.",
                    4=>r.banked==8?"Free reroll before the Spine.":"The Spine awaits.",
                    _=>"Last chance to shop before Vesper."
                },blue);
                CourtFact(543,"heart",c.stage==5?"Every knight enters the Black Heart at 100 HP.":
                    "Winded at 75 HP. Win with another knight to recover.",silver);
                CourtFact(580,"bolt",c.keeperPending?"The keeper offers a gift.":
                    c.stage==4 && c.garden==1?"The keeper will block the first heart pulse.":
                    member.service==2?Specialty(member.specialty)+" gained a second personal rank.":"",Argent.Violet);
            }else{
                CourtStat(-406,465,"death",r.cause,Argent.Red,254);
                CourtStat(-143,465,"shard",Bounty(r.lost)+" lost",Argent.Red,235);
                CourtStat(103,465,"shard",$"{c.cash} in treasury",blue);
                CourtFact(509,"shield",r.outcome==ExpeditionOutcome.Abandon?
                    "A forfeited knight cannot return.":Pilgrimage.CounterTip(r.cause),silver);
                CourtFact(552,"knight",c.Extinct?"No knights remain. The campaign ends here.":
                    (c.Living==1?"Last knight. ":"")+Mark(c.selected)+" inherits your gear and shared ranks.",blue);
            }
            if(Receipt && store.Blocked)CourtAction(Back,CourtCancel,"Quit",lilac);
            CourtAction(Main,CourtOK,!Receipt?"Back to order":c.Extinct?"Final record":c.keeperPending?"Review gift":"Return",accent,true);
        }

        void CourtDecision()
        {
            var c=Campaign;
            string title,subtitle,body,detail,note="",action,icon;
            string extra="";
            bool danger=panel==View.Release || panel==View.Restart || panel==View.SaveError;
            var accent=danger?Argent.Red:panel==View.Keeper?Argent.Violet:blue;
            bool quit=panel==View.Import || panel==View.Keeper || panel==View.Coda;
            switch(panel){
                case View.Import:
                    title="Recover your discoveries?";
                    subtitle="Earlier save found"; icon="eye";
                    body="Keep memories, ending history and tutorials.";
                    detail="Begin with new knights and equipment.";
                    note="Your original save stays intact.";
                    extra="Start fresh";
                    action="Import archive";
                    break;
                case View.SaveError:
                    title="Campaign unavailable";
                    subtitle="Save error"; icon="lock";
                    body="The order could not be opened safely.";
                    detail="Check your save folder and available space before reopening.";
                    action="Quit";
                    break;
                case View.Coda:
                    title=Ending;
                    subtitle="Victory recorded"; icon="star";
                    body="Vesper has fallen.";
                    detail="Return to Veymar for the closing scene.";
                    action="Continue";
                    break;
                case View.Keeper:
                    title=CanAbsorb?"Accept the keeper's gift?":"The last mender";
                    subtitle="The crossing"; icon="heart";
                    body=CanAbsorb?$"Corruption rises to {c.corruption+1} of 4. Uses this visit's circuit.":"All circuits are dark.";
                    detail=CanAbsorb?"Gain Veil 50% faster. Enemies and Heart pulses speed up.":"The mender takes up its work again.";
                    note=CanAbsorb?CircuitRisk(c):"";
                    if(CanAbsorb)extra="Leave the gift";
                    action=CanAbsorb?"Accept gift":"Leave gift";
                    break;
                case View.Release:
                    title="Forfeit the "+Mark(c.selected)+"?";
                    subtitle="Permanent loss"; icon="death";
                    body=$"The knight dies. You lose {Bounty(data.run.cargo)}.";
                    detail=c.Living==1?"This is your last knight. Forfeiting ends the campaign.":
                        "Survivors keep your gear and treasury.";
                    note="Quit from Order to keep this expedition.";
                    action="Forfeit knight";
                    break;
                case View.Recruit:
                    title="Recruit the "+(c.candidate==2?"Sentinel":"Vanguard")+"?";
                    subtitle="Final recruit"; icon="muster";
                    body=$"Spend 5 fragments. You will have {c.cash-5} left.";
                    int rank=Min(3,1+((c.purchased>>(2*c.candidate))&3));
                    detail=c.stage==5?"One more attempt at Vesper. Wave ranks are dormant.":
                        Specialty(c.candidate)+" works in waves. "+Pilgrimage.GrowthText(c.candidate,rank);
                    note="Starts at 100 HP. Only one hire per campaign.";
                    action="Recruit";
                    break;
                default:
                    title=Finished?"Start a new campaign?":"Retire this order?";
                    subtitle="New campaign"; icon="reroll";
                    body="Lose all knights, gear, powers and fragments.";
                    detail="Keep memories, tutorials and endings.";
                    note="This cannot be undone.";
                    action="Start anew";
                    break;
            }
            CourtSheet(349,icon,subtitle,title,accent);
            CourtFact(481,icon,body,silver,true);
            CourtFact(524,danger?"shield":"star",detail,silver);
            CourtFact(567,"bolt",note,accent);
            if(panel!=View.SaveError)CourtAction(Back,CourtCancel,quit?"Quit":"Back",lilac);
            if(extra.Length>0)CourtAction(Option,"X",extra,blue);
            CourtAction(Main,CourtOK,action,accent,true);
        }
    }
}
