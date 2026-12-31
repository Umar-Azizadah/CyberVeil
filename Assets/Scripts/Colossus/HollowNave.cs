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
        Texture2D mark;
        GUIStyle face;
        readonly GUIContent caption = new();
        int focus, viewed, wing, arriving = -1;
        Vector2 lastMouse, pointer;
        bool pad, waitRelease = true, hasFocus = true;
        float volume, age, scale, width, clock;
        string message;
        static readonly Color gold = new Color32(255,215,148,255), silver = new Color32(237,237,255,255),
            lilac = new Color32(202,184,237,255), night = new Color32(12,7,26,235), blue = new Color32(141,214,255,255);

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
        string Mark(int i) => Campaign.knights[i].Role;
        static string Specialty(int i) => Pilgrimage.evolutions[i];
        float Mid => width * .5f;
        Rect Order => new(width-166,24,140,43);
        Rect Main => new(Mid+182,608,238,48);
        Rect Back => new(Mid+182,661,238,38);
        Rect Review => new(Mid+182,557,238,40);
        Rect Option => new(Mid-421,654,285,42);
        Rect Second => new(Mid-120,654,275,42);
        Rect Tag
        {
            get
            {
                Vector3 p = eye.WorldToScreenPoint(Anchor(focus));
                const float w=184;
                return new Rect(Clamp(p.x/scale-w/2,16,width-w-16),
                    Clamp((Screen.height-p.y)/scale-53,86,535),w,39);
            }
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
            sans = Resources.Load<Font>("Rajdhani");
            serif = Resources.Load<Font>("Cinzel");
            mark = Archive.Load().title;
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
                else message = Campaign.stage==5 ? "Recruitment costs five fragments. No bounties remain." :
                    "Recruitment costs five fragments. Save the next bounty.";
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
            court.Tick(clock,site,Campaign,arriving);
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
            if (panel == View.Armory) { TickArmory(); return; }
            bool Hit(Rect r) => click && r.Contains(pointer);
            if (panel != View.None)
            {
                if (ok || Hit(Main)) Confirm();
                else if (cancel || Hit(Back)) BackOut();
                else if (review || Hit(Review)) Additional();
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
                    if (Roster) viewed = (viewed+nav+Campaign.knights.Length)%Campaign.knights.Length;
                    else wing = nav < 0 && click ? 1 : click ? 2 : 3-wing;
                    sound.Cue("ui");
                }
                return;
            }
            if (cancel || Hit(Order)) { Open(View.Order); return; }
            if (nav != 0)
            {
                focus = (focus+nav+4)%4;
                viewed = Campaign.selected;
                sound.Cue("ui");
                return;
            }
            if (ok || Hit(Tag)) { Inspect(); return; }
            if ((!moved && !click) || Order.Contains(pointer) || Tag.Contains(pointer)) return;
            int target = court.Pick(point);
            if (target < 0) return;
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
            face.alignment = align;
            face.normal.textColor = color;
            caption.text = value;
            float measured = face.CalcSize(caption).x;
            if (measured > r.width) face.fontSize = Max(12,FloorToInt(size*r.width/measured));
            GUI.Label(r,caption,face);
        }
        void Diamond(float x,float y,float radius,Color color)
        {
            var m = GUI.matrix;
            GUI.matrix = m * Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,45),Vector3.one);
            Fill(new Rect(-radius,-radius,radius*2,radius*2),color);
            GUI.matrix = m;
        }

        void OnGUI()
        {
            if (court == null || Event.current.type != EventType.Repaint) return;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            var c = Campaign;
            string objective = c.Complete ? "Campaign complete" : c.Extinct ? "Order fallen" :
                Altar ? "Return to the altar" : data.run != null ? "Resume expedition" :
                c.keeperPending ? "The wounded keeper" : CanChooseWing ? "Choose a wing" : ZoneName(c.NextZone);
            Fill(new Rect(26,24,471,43),night);
            Diamond(50,45,9,gold);
            Diamond(50,45,6,night);
            Diamond(50,45,3,gold);
            Text(c.cash+" FRAGMENTS",new Rect(70,24,123,43),18,gold,false,TextAnchor.MiddleLeft);
            Text(c.Living+" LIVING",new Rect(195,24,88,43),18,silver);
            for (int i=0; i<4; i++)
            {
                Diamond(313+15*i,45,5,lilac);
                if (i<c.corruption) Diamond(313+15*i,45,4,night);
            }
            Text(c.corruption+" / 4 DARK",new Rect(375,24,103,43),18,lilac);
            Fill(new Rect(width-437,24,267,43),night);
            Text(objective,new Rect(width-427,24,247,43),19,gold,true);
            if (panel == View.None)
            {
                Fill(Order,night);
                Text(pad ? "ORDER    /    Start" : "ORDER    /    Esc",Order,18,Order.Contains(pointer) ? gold : silver);
                var tag = Tag;
                Color accent = focus == 0 ? gold : blue;
                Fill(tag,night);
                Fill(new Rect(tag.x,tag.yMax-1,tag.width,1),accent);
                Diamond(tag.center.x,tag.yMax+2,5,accent);
                Text(focus switch { 0=>"Expedition Portal", 1=>Mark(viewed), 2=>"Muster", _=>"Armory" },tag,17,accent,true);
                Fill(new Rect(Mid-343,603,686,97),night);
                Fill(new Rect(Mid-60,603,120,1),gold);
                Text("The Hollow Nave",new Rect(Mid-330,608,660,38),25,silver,true);
                string line = Altar ? "The guardian has fallen. Select the portal to return to the altar." :
                    data.run != null ? "An expedition awaits. Select the portal to resume." :
                    c.Living == 1 ? "Last knight. If the "+Mark(c.selected)+" falls, the order dies." :
                    focus == 3 ? "Inspect your shared equipment and the next Armory offers." :
                    focus == 2 ? "Recruit a knight, choose a leader or read the memorial." :
                    focus == 1 ? Mark(viewed)+"    /    "+Specialty(c.knights[viewed].specialty)+"    /    "+Condition(c.knights[viewed]) :
                    FounderLeads ? "The city is going dark. Lead the Founder through the portal. The Warden stands watch." :
                    c.stage == 0 ? "The order stands ready. Choose a knight or inspect the portal." :
                    c.stage == 5 ? "Make your final purchases. Every knight enters the Black Heart at full life." :
                    c.shop.voucher ? "A crossing voucher awaits. Your first reroll at the Armory is free." :
                    "Prepare at the Armory, visit the Muster or select the portal to deploy.";
                Text(line,new Rect(Mid-330,645,660,27),19,lilac);
                Text(pad ? "D-pad     Select       /       A     Inspect" : "Click to inspect      /      Tab    Select      /      Enter    Inspect",
                    new Rect(Mid-330,671,660,23),16,gold);
            }
            else if (panel == View.Armory) DrawArmory();
            else DrawPanel();
            string notice = travel.Error.Length > 0 && (panel == View.Portal || panel == View.Coda) ? travel.Error : message;
            if (!string.IsNullOrEmpty(notice))
            {
                Fill(new Rect(Mid-355,80,710,35),night);
                Text(notice,new Rect(Mid-340,80,680,35),19,gold);
            }
            if (age < .45f) Fill(new Rect(0,0,width,720),new Color(.04f,.02f,.08f,1-age/.45f));
            GUI.matrix = saved;
        }

        string Condition(KnightData k) => k.dead ? "Fallen" : Campaign.stage==5 ? "Full life    /    100 HP" :
            k.winded ? "Winded    /    75 HP" : "Ready    /    100 HP";

        static string ZoneName(int zone) => zone switch
        {
            0 => "Nave assault", 1 => "Orchard of Glass", 2 => "Red Lung",
            3 => "The Crossing", 4 => "The Spine", _ => "The Black Heart"
        };

        string Ending => Campaign.ending == 1 ? "Save Veymar" : "Carry the City";
        string Archives => "Memories    /    "+((data.memories&1)!=0?"Roots":"-")+"    "+
            ((data.memories&2)!=0?"Iron":"-")+"    "+((data.memories&4)!=0?"Touch":"-")+
            "        Endings    /    "+ExpeditionStore.UsedSlots(data.endings&3)+" of 2";

        void DrawRecord()
        {
            // This strip leaves the court visible and works with no survivor.
            var c=Campaign;
            string ranks="", relics="";
            for(int i=0;i<Pilgrimage.evolutions.Length;i++)
            {
                int rank=(c.purchased>>(i*2))&3;
                if(rank>0)ranks+=Pilgrimage.evolutions[i]+" "+rank+"     ";
            }
            for(int bit=1;bit<=128;bit<<=1)
                if((c.equipped&bit)!=0)relics+=Pilgrimage.SigilName(bit)+((c.awakened&bit)!=0?" +":"")+"     ";
            Fill(new Rect(Mid-445,119,890,115),night);
            Text("Order ranks     /     "+(ranks.Length==0?"None":ranks),new Rect(Mid-420,128,840,30),19,silver,false,TextAnchor.MiddleLeft);
            Text("Equipped     /     "+(relics.Length==0?"None":relics),new Rect(Mid-420,160,840,30),19,gold,false,TextAnchor.MiddleLeft);
            Text(Archives,new Rect(Mid-420,192,840,30),18,lilac,false,TextAnchor.MiddleLeft);
        }

        static string Talent(int i) => i switch
        {
            0 => "Heavy blows erupt on impact.",
            2 => "An orbiting blade cuts nearby enemies.",
            3 => "Blink leaves a delayed blast.",
            _ => "A riposte shatters the nearby ranks."
        };

        void DrawPanel()
        {
            var c = Campaign;
            var run = data.run;
            var k = c.knights[c.selected];
            string title, body, detail, note="", action="Close", extra="", second="", review="";
            string warning = c.Living == 1 ? "Last knight. Death ends the campaign." : "Death permanently takes this knight.";
            string selected = k.Role+"    /    "+Specialty(k.specialty)+"    /    "+Condition(k);
            const string previous = "Left", next = "Right";
            string back = "Back";
            switch (panel)
            {
                case View.Import:
                    title = "An older order";
                    body = "Import discoveries, tutorial progress and ending history?";
                    detail = "Knights, powers, fragments and unfinished battles stay in the older save.";
                    note = "Both choices leave the original file untouched.";
                    extra = "X     Start without import";
                    action = "Import archive";
                    back = "Quit";
                    break;
                case View.SaveError:
                    title = "Campaign unavailable";
                    body = "The order could not be opened safely.";
                    detail = "Check your save folder and available space before reopening.";
                    action = "Quit";
                    back = "";
                    break;
                case View.Coda:
                    title = Ending;
                    body = "Your victory is recorded.";
                    detail = "Return to Veymar for the final scene.";
                    action = "Continue";
                    back = "Quit";
                    break;
                case View.Keeper:
                    title = "The last mender";
                    if (CanAbsorb)
                    {
                        body = $"Absorb the gift?    /    Corruption {c.corruption} to {c.corruption+1}    /    One circuit this visit";
                        detail = "Gain Veil 50% faster. Enemies quicken and the Heart pulses faster.";
                        note = CircuitRisk(c);
                        extra = "X     Leave the gift";
                        action = "Absorb";
                    }
                    else
                    {
                        body = "No circuit can accept the gift.";
                        detail = "The mender takes up its work again.";
                        action = "Leave the gift";
                    }
                    back = "Quit";
                    break;
                case View.Portal:
                    title = ZoneName(wing);
                    if (Altar)
                    {
                        body = "Vesper has fallen.";
                        detail = "Your knight awaits the final choice at the altar.";
                    }
                    else if (run != null)
                    {
                        body = $"{k.Role}    /    {CeilToInt(run.hp)} HP    /    {run.cargo} fragments at risk";
                        detail = run.depth == 2 ? "Optional fight in progress. Your wounds and build are unchanged." :
                            "Resume from the last safe point. The order and equipment are locked.";
                        note = warning;
                        extra = "X     Forfeit knight";
                    }
                    else
                    {
                        body = selected+(wing==5 ? "" : "    /    5 fragments");
                        if (wing == 0)
                        {
                            detail = "Survive the sentries and two waves. Return to open the Armory.";
                            note = warning;
                        }
                        else if (wing==5)
                        {
                            detail = "Cross the threshold at full life. No extraction, bounty or shop inside.";
                            note = c.corruption==4 ? "The Heart recalls "+Recall(c)+". " : "";
                            note += c.garden==1 ? "The mender blocks the first pulse." :
                                c.garden==2 ? "The mark quickens the pulses." : "";
                            if (note.Length==0) note = "Defeat the guardian and reach the altar.";
                        }
                        else if (wing==4)
                        {
                            detail = $"Blink through the pressure front. Patrol and three waves of {ExpeditionStore.PackSize(4,false,1,c.corruption)}.";
                            note = "Secure the Spine to open the final shop.";
                        }
                        else
                        {
                            detail = wing switch {
                                1 => c.stage==2 ? "Learn Phantom. Break the seal. Shields cover the leapers." :
                                    "Learn Phantom. Break the seal and face the leapers.",
                                2 => c.stage==2 ? "Learn Gravity. Break the seal. Leapers flank the Costal Guard." :
                                    "Learn Gravity. Break the seal and face the Costal Guard.",
                                _ => "Reach shelter through shield lines and bat fire. Look west for the keeper."
                            };
                            note = (wing==3 ? "Optional +3 and a free reroll" : wing==1 ? "Optional +4" : "Optional +3")+
                                "     /     "+Pilgrimage.BonusForecast(wing,ExpeditionStore.Variant(c,wing),c.corruption);
                            if (CanChooseWing)
                            {
                                extra = previous+"     Orchard";
                                second = next+"     Red Lung";
                            }
                            else if (wing<3) extra = c.stage==2 ? "Second wing" : "Wing locked until victory";
                        }
                        if (c.Living>1 && !FounderLeads) review = "Next knight";
                    }
                    action = travel.Error.Length > 0 ? "Retry portal" : run != null ? "Resume" : "Deploy";
                    break;
                case View.Release:
                    title = "Forfeit the "+k.Role+"?";
                    body = $"This kills the knight and loses {run.cargo} unsecured fragments.";
                    detail = warning;
                    note = "To keep your expedition, go back and quit from the Order menu.";
                    action = "Forfeit";
                    break;
                case View.Muster:
                case View.Knight:
                    k = c.knights[viewed];
                    title = k.dead ? "In memory    /    "+k.Role : k.Role+(viewed == c.selected ? "    /    Leading" : "    /    Reserve");
                    body = $"{Condition(k)}    /    Service {k.service}    /    {Specialty(k.specialty)}";
                    if (k.dead)
                    {
                        detail = "Fallen to "+k.cause+(data.result.knightId==k.id ? $"    /    {data.result.lost} fragments lost" : "");
                        note = Pilgrimage.CounterTip(k.cause);
                    }
                    else
                    {
                        int shared = (c.purchased>>(2*k.specialty))&3;
                        int rank = (c.Effective(viewed)>>(2*k.specialty))&3;
                        detail = $"Guild {shared}  +  Personal {(k.service>=2 ? 2 : 1)}     /     Rank {rank} of 3.   "+Talent(k.specialty);
                        note = Finished ? "This record is sealed." :
                            run != null ? "The expedition has begun. Your leader is locked." :
                            c.stage==5 ? "Every knight enters the Black Heart at full life." :
                            FounderLeads ? "The Founder leads the first lesson." :
                            k.winded ? "Winded until another knight returns with a bounty." :
                            k.service<2 ? "Bank two stages with one knight for a second personal rank." :
                            "Veteran. Only the guild ranks pass to another knight.";
                        if (CanLead(viewed) && viewed != c.selected) action = "Select knight";
                    }
                    if (panel == View.Muster && Vacancy) review = Specialty(c.candidate)+"   /   Hire for 5";
                    extra = previous+"     Previous record";
                    second = next+"     Next record";
                    break;
                case View.Recruit:
                    title = "Take the oath?";
                    body = $"Spend 5 fragments    /    {c.cash-5} remain    /    Fresh knight at 100 HP";
                    detail = Specialty(c.candidate)+"    /    "+Talent(c.candidate);
                    note = "The third oath is the last. Fallen knights cannot be replaced.";
                    action = "Recruit";
                    break;
                case View.Result:
                    var r = data.result;
                    var member = System.Array.Find(c.knights, knight=>knight.id==r.knightId);
                    if (r.outcome == ExpeditionOutcome.Extract)
                    {
                        title = member.Role+" returns";
                        body = $"+{r.banked} fragments    /    Service {member.service}    /    "+Condition(member);
                        string power = (r.learned&1)!=0 ? "Phantom" : "Gravity";
                        detail = c.stage switch {
                            1 => "Spend at the Armory or hire a third knight at the Muster.",
                            2 => power+" joins the order. Prepare for the "+ZoneName(c.NextZone)+".",
                            3 => power+" secured. Both proofs unlock a third socket for 5 and one circuit.",
                            4 => "Crossing secured. "+(r.banked==8?"Your first reroll at the Armory is free.":"The Spine awaits."),
                            _ => "Spine secured. Prepare at the final shop before entering the Black Heart."
                        };
                        note = c.keeperPending ? "The keeper's gift awaits your decision here in the Nave." :
                            c.stage==4 && c.garden==1 ? "The mender will shield your knight against the first heart pulse." :
                            c.stage==5 ? "The Heart restores every knight to full life on entry." :
                            member.service==2 ? Specialty(member.specialty)+" has gained a second personal rank." :
                            "This knight recovers when another brings home a bounty.";
                    }
                    else
                    {
                        title = member.Role+" fallen";
                        body = $"{r.cause}    /    Service {member.service}    /    {r.lost} lost    /    {c.cash} secured";
                        detail = Pilgrimage.CounterTip(r.cause);
                        note = c.Extinct ? "The last knight has fallen. The order ends here." :
                            (c.Living == 1 ? "Last knight. " : "")+k.Role+" inherits the guild equipment. "+Specialty(member.specialty)+" loses its personal ranks.";
                    }
                    action = !Receipt ? "Close" : c.Extinct ? "Final record" : c.keeperPending ? "Review gift" : "Return to court";
                    back = Receipt ? store.Blocked ? "Quit" : "" : "Back";
                    break;
                case View.Summary:
                    DrawRecord();
                    title = c.Complete ? Ending : "The order has fallen";
                    body = $"{c.stage} of 6 stages secured    /    {data.deaths} fallen    /    {c.cash} fragments";
                    detail = c.Complete ? "The Black Heart    /    Victory    /    "+k.Role :
                        ZoneName(c.NextZone)+"    /    Last knight lost to "+data.lastDeath;
                    note = "Start again with a fresh order. Your discoveries stay in the archive.";
                    action = "New campaign";
                    extra = "X     Quit game";
                    review = "Read memorial";
                    back = "";
                    break;
                case View.Restart:
                    title = Finished ? "Light a new order?" : "Retire this campaign?";
                    body = "All knights, fragments, powers and equipment will be reset.";
                    detail = "Discoveries, tutorial progress and ending history remain.";
                    note = "This cannot be undone.";
                    action = "Start anew";
                    break;
                default:
                    GUI.DrawTexture(new Rect(Mid-152,68,304,195),mark,ScaleMode.ScaleToFit);
                    title = "Order archive";
                    body = $"{c.stage} stages secured    /    {data.deaths} fallen    /    Seed {c.seed}";
                    detail = Archives;
                    note = Altar ? "Resume at the altar to decide Veymar's fate." :
                        run != null ? "Quit to suspend. Finish or forfeit this expedition to start a new order." :
                        "Quit to keep your current campaign.";
                    if (run == null) second = (pad?"View":"Tab")+"     New campaign";
                    if (HasResult) review = "Last expedition";
                    extra = "X     Quit game";
                    break;
            }

            Fill(new Rect(Mid-445,516,890,197),night);
            Fill(new Rect(Mid-445,516,890,1),gold);
            void Line(string value,float y,int size,Color tint,bool heading=false) =>
                Text(value,new Rect(Mid-420,y,579,32),size,tint,heading,TextAnchor.MiddleLeft);
            Line(title,528,26,gold,true);
            Line(body,560,20,silver);
            Line(detail,590,18,lilac);
            Line(note,620,18,gold);
            if (panel == View.Portal && wing != 0 && run == null)
                Text(c.Living == 1 ? "LAST KNIGHT  /  Death ends the order" :
                    CanChooseWing ? "Deploy to lock this wing" : "Death is permanent",new Rect(Mid+182,524,238,33),17,gold);
            void Link(string label,Rect r,bool chosen=false)
            {
                if (label.Length == 0) return;
                if (chosen) Fill(r,new Color32(63,47,79,255));
                Text(label,r,18,r.Contains(pointer) ? silver : chosen ? blue : gold);
            }
            Link(extra,Option,panel==View.Portal && CanChooseWing && wing==1);
            Link(second,Second,panel==View.Portal && CanChooseWing && wing==2);
            if (review.Length>0) Link((pad?"Y":"R")+"     "+review,Review);
            Fill(Main,Main.Contains(pointer) ? silver : gold);
            Text(action+(pad?"    /    A":"    /    Enter"),new Rect(Main.x+10,Main.y,Main.width-20,Main.height),20,night);
            if (back.Length>0) Text((pad?"B":"Esc")+"     "+back,Back,17,Back.Contains(pointer)?gold:silver);
        }
    }
}
