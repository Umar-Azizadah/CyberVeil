using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed class HollowNave : MonoBehaviour
    {
        public Shader lit, unlit;
        enum View { None, Portal, Knight, Chamber, Armory, Order, Release, Result }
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
        int focus, vow;
        Vector2 lastMouse, pointer;
        bool pad, waitRelease = true, hasFocus = true;
        float volume, age, scale, width, clock;
        string message;
        static readonly Color gold = new Color32(255,215,148,255), silver = new Color32(237,237,255,255),
            lilac = new Color32(202,184,237,255), night = new Color32(12,7,26,235), blue = new Color32(141,214,255,255);

        internal string Panel => panel.ToString();
        internal int FocusedFacility => focus;
        public bool Loading => travel && travel.Busy;
        public Vector3 Anchor(int id) => court.Anchor(id);
        bool Receipt => data.result.outcome != ExpeditionOutcome.None && !data.result.acknowledged;
        float Mid => width * .5f;
        Rect Order => new(width-166,24,140,43);
        Rect Main => new(Mid+89,613,260,50);
        Rect Back => new(Mid+89,670,260,32);
        Rect Review => new(Mid+89,564,260,39);
        bool HasResult => data.result.outcome != ExpeditionOutcome.None;
        Rect Option => new(Mid-349,661,305,41);
        Rect Tag
        {
            get
            {
                Vector3 p = eye.WorldToScreenPoint(Anchor(focus));
                float w = focus == 2 ? 236 : 192;
                return new Rect(Clamp(p.x/scale-w/2,16,width-w-16),
                    Clamp(720-p.y/scale-55,86,535),w,39);
            }
        }

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1;
            travel = gameObject.AddComponent<GuildTravel>();
            store = ExpeditionStore.OpenGuild();
            data = store.Load(!ExpeditionStore.GuildTesting);
            message = store.Notice;
            eye = new GameObject("Sanctuary camera", typeof(AudioListener)).AddComponent<Camera>();
            eye.tag = "MainCamera";
            court = new NaveDiorama(eye,lit,unlit) { Fallen = data.founderFallen };
            focus = data.founderFallen ? 2 : 0;
            panel = Receipt ? View.Result : View.None;
            volume = PlayerPrefs.GetFloat("CyberVeil.Heart.v1.volume",.74f);
            sound = gameObject.AddComponent<VeilAudio>();
            sound.Init();
            sans = Resources.Load<Font>("Rajdhani");
            serif = Resources.Load<Font>("Cinzel");
            mark = Archive.Load().title;
            lastMouse = Mouse.current?.position.ReadValue() ?? Vector2.zero;
            Measure();
            GuildProbe.Attach();
        }

        void OnDestroy() => court?.Dispose();
        void OnApplicationFocus(bool active)
        {
            hasFocus = active;
            waitRelease = true;
        }
        void Measure()
        {
            scale = Max(1,Screen.height)/720f;
            width = Screen.width/scale;
        }
        void Open(View value)
        {
            panel = value;
            waitRelease = true;
            sound.Cue("ui");
            if (!store.Blocked) message = "";
        }
        void Inspect()
        {
            if (focus == 0 && data.founderFallen) focus = 2;
            Open((View)(focus+1));
        }
        void Confirm()
        {
            waitRelease = true;
            if (panel == View.None) { Inspect(); return; }
            if (store.Blocked) { Open(View.None); return; }
            switch (panel)
            {
                case View.Portal:
                    if (data.run == null)
                    {
                        int seed = ExpeditionStore.GuildTesting ? 5122 : System.Guid.NewGuid().GetHashCode() & int.MaxValue;
                        if (!store.TryDeploy(ref data,seed,vow,ExpeditionStore.GuildTesting ? GuildProbe.ForcedWing : null)) break;
                    }
                    else if (data.run.phase == ExpeditionPhase.Legacy && data.revision == 0)
                    {
                        try { store.Save(data); }
                        catch (System.Exception ex) { message = "Could not save the recovered route."; Debug.LogWarning(ex.Message); return; }
                    }
                    sound.Cue("reveal");
                    travel.Go(GuildTravel.Heart);
                    return;
                case View.Chamber when data.founderFallen:
                    if (!store.TryRecover(ref data,data.result.runId)) break;
                    court.Fallen = false;
                    sound.Cue("secret");
                    focus = 0;
                    Open(View.None);
                    return;
                case View.Release:
                    if (!store.TryResolve(ref data,data.run.id,ExpeditionOutcome.Abandon)) break;
                    Open(View.Result);
                    return;
                case View.Result:
                    if (!Receipt) { Open(View.Order); return; }
                    if (!store.TryAcknowledge(ref data,data.result.runId)) break;
                    focus = data.founderFallen ? 2 : 0;
                    Open(data.founderFallen ? View.Chamber : View.None);
                    return;
                default: Open(View.None); return;
            }
            message = store.Notice.Length > 0 ? store.Notice : "The order has changed. Reopen the sanctuary.";
        }
        void Alternate()
        {
            if (panel == View.Order)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
            else if (panel == View.Portal && !store.Blocked)
            {
                if (data.run != null) Open(View.Release);
                else if (data.endings > 0) vow = (vow+1) % (data.vowsWon > 0 ? 4 : 3);
            }
        }
        void Update()
        {
            Measure();
            float dt = Time.unscaledDeltaTime;
            clock += dt;
            age += dt;
            court.Tick(clock,focus);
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
            int nav = gp?.dpad.left.wasPressedThisFrame == true || keys?.leftArrowKey.wasPressedThisFrame == true ? -1 :
                gp?.dpad.right.wasPressedThisFrame == true || keys?.rightArrowKey.wasPressedThisFrame == true ||
                keys?.tabKey.wasPressedThisFrame == true ? 1 : 0;
            if (gp != null && (gp.buttonSouth.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame ||
                gp.startButton.wasPressedThisFrame || gp.buttonWest.wasPressedThisFrame || gp.dpad.IsPressed())) pad = true;
            if (panel != View.None)
            {
                if (ok || click && Main.Contains(pointer)) Confirm();
                else if (panel != View.Result && (cancel || click && Back.Contains(pointer)))
                    Open(panel == View.Release ? View.Portal : View.None);
                else if (panel==View.Order && HasResult && (click && Review.Contains(pointer) ||
                    keys?.rKey.wasPressedThisFrame==true || gp?.buttonNorth.wasPressedThisFrame==true)) Open(View.Result);
                else if (other || click && Option.Contains(pointer)) Alternate();
                return;
            }
            if (cancel || click && Order.Contains(pointer)) { Open(View.Order); return; }
            if (nav != 0)
            {
                do { focus = (focus+nav+4)%4; } while (focus == 1 && data.founderFallen);
                sound.Cue("ui");
            }
            if (ok || click && Tag.Contains(pointer)) { Inspect(); return; }
            if ((!moved && !click) || Order.Contains(pointer) || Tag.Contains(pointer)) return;
            int target = court.Pick(point);
            if (target < 0) return;
            focus = target;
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
            Fill(new Rect(26,24,221,47),night);
            Diamond(52,47,10,gold);
            Diamond(52,47,7,night);
            Diamond(52,47,4,gold);
            Text(data.secured.ToString(),new Rect(73,26,54,43),27,gold,false,TextAnchor.MiddleLeft);
            Text("SECURED",new Rect(133,26,101,43),18,silver);
            Fill(Order,night);
            Text(pad ? "ORDER    /    Start" : "ORDER    /    Esc",Order,18,Order.Contains(pointer) ? gold : silver);
            if (panel == View.None)
            {
                var tag = Tag;
                Color accent = focus == 0 || data.founderFallen ? gold : blue;
                Fill(tag,night);
                Fill(new Rect(tag.x,tag.yMax-1,tag.width,1),accent);
                Diamond(tag.center.x,tag.yMax+2,5,accent);
                Text(focus switch { 0 => "Expedition Portal", 1 => "CyberKnight", 2 => "Reconstruction Chamber",
                    _ => "Armory" },tag,17,accent,true);
                Fill(new Rect(Mid-309,606,618,92),night);
                Fill(new Rect(Mid-60,606,120,1),gold);
                Text("The Hollow Nave",new Rect(Mid-300,612,600,38),25,silver,true);
                string line = data.founderFallen ? "Choose the chamber to reconstruct your knight for free." :
                    data.run != null ? "An expedition awaits. Select the portal to resume." :
                    !data.inducted ? "The city is going dark. Take the portal into Veymar." :
                    "Select the portal to deploy or inspect your knight.";
                Text(line,new Rect(Mid-300,648,600,27),19,lilac);
                Text(pad ? "D-pad     Select       /       A     Inspect" : "Click to inspect      /      Tab    Select      /      Enter    Inspect",
                    new Rect(Mid-300,672,600,23),16,gold);
            }
            else DrawPanel();
            string notice = travel.Error.Length > 0 && panel == View.Portal ? travel.Error : message;
            if (!string.IsNullOrEmpty(notice))
            {
                Fill(new Rect(Mid-315,83,630,35),night);
                Text(notice,new Rect(Mid-300,83,600,35),19,gold);
            }
            if (age < .45f) Fill(new Rect(0,0,width,720),new Color(.04f,.02f,.08f,1-age/.45f));
            GUI.matrix = saved;
        }

        static string Discoveries(ExpeditionResult result)
        {
            string text="";
            if((result.learned&1)!=0) text+="Phantom  ";
            if((result.learned&2)!=0) text+="Gravity  ";
            if((result.memories&1)!=0) text+="Roots  ";
            if((result.memories&2)!=0) text+="Iron  ";
            if((result.memories&4)!=0) text+="Touch  ";
            return text.Length==0 ? "Memories and abilities retained" : "New    /    "+text;
        }

        void DrawPanel()
        {
            var run = data.run;
            string title, body, detail = "", action = "Close", extra = "";
            string condition = data.founderFallen ? "Fallen" : run != null ? "Deployed" : "Ready";
            switch (panel)
            {
                case View.Portal:
                    title = run?.phase == ExpeditionPhase.Legacy ? "Previous pilgrimage" :
                        run?.depth == 2 ? Pilgrimage.DestinationName(run.destination) : "Nave assault";
                    body = run == null ? "CyberKnight    /    Twin axes    /    100 HP" :
                        $"CyberKnight    /    {CeilToInt(run.hp)} HP    /    {run.cargo} at risk";
                    detail = run == null ? "Survive the assault. Return to secure 3 fragments." : "Your last refuge and powers are intact.";
                    action = travel.Error.Length > 0 ? "Retry portal" : run != null ? "Resume" : "Deploy";
                    if (run != null) extra = "Abandon expedition";
                    else if (data.endings > 0)
                    {
                        extra = "Vow    /    "+Pilgrimage.VowName(vow);
                        if (vow > 0) detail = Pilgrimage.VowTerms(vow);
                    }
                    break;
                case View.Release:
                    title = "Abandon expedition?";
                    body = $"Forfeit {run.cargo} fragments and all temporary powers.";
                    detail = "Your secured fragments and memories remain.";
                    action = "Abandon";
                    break;
                case View.Knight:
                    title = "CyberKnight";
                    body = $"{condition}    /    {data.founderXp} XP    /    Twin axes";
                    detail = "Blink"+((data.learned&1)!=0 ? "    /    Phantom" : "")+((data.learned&2)!=0 ? "    /    Gravity" : "");
                    break;
                case View.Chamber:
                    title = "Reconstruction Chamber";
                    body = $"CyberKnight    /    {condition}    /    {data.founderXp} XP";
                    detail = "Reconstruction preserves abilities, XP and memories.";
                    if (data.founderFallen) action = "Reconstruct free";
                    break;
                case View.Armory:
                    title = "Twin axes";
                    body = "Chain light cuts or charge a heavy strike.";
                    detail = "Blink through a blow to open a riposte.";
                    break;
                case View.Result:
                    var result = data.result;
                    title = result.outcome switch {
                        ExpeditionOutcome.Extract => "Expedition complete",
                        ExpeditionOutcome.Death => "CyberKnight fallen",
                        _ => "Expedition abandoned"
                    };
                    body = $"{result.banked} banked     /     {result.lost} lost     /     +{result.xp} knight XP";
                    detail = Discoveries(result);
                    action = !Receipt ? "Close" : data.founderFallen ? "To the chamber" : "Return to the order";
                    break;
                default:
                    GUI.DrawTexture(new Rect(Mid-152,68,304,195),mark,ScaleMode.ScaleToFit);
                    title = "Order archive";
                    body = $"{data.founderXp} XP    /    {data.deaths} deaths    /    {data.clears} victories";
                    detail = "Memories    /    "+((data.memories&1)!=0?"Roots":"—")+"    "+((data.memories&2)!=0?"Iron":"—")+"    "+((data.memories&4)!=0?"Touch":"—");
                    extra = "Quit game";
                    break;
            }
            Fill(new Rect(Mid-380,554,760,165),night);
            Fill(new Rect(Mid-380,554,760,1),gold);
            void Line(string value,float y,int size,Color tint,bool heading=false) =>
                Text(value,new Rect(Mid-349,y,418,38),size,tint,heading,TextAnchor.MiddleLeft);
            Line(title,565,27,gold,true);
            Line(body,602,20,silver);
            Line(detail,630,18,lilac);
            if (panel == View.Result)
            {
                var r = data.result;
                Line(r.outcome == ExpeditionOutcome.Death ? "Felled by "+r.cause+"    /    Reconstruction is free." :
                    "Temporary powers fade. Your secured fragments remain.",665,17,gold);
            }
            if (panel == View.Order && HasResult)
                Text((pad ? "Y" : "R")+"    Last expedition",Review,18,Review.Contains(pointer)?silver:gold);
            if (store.Blocked) { action = "Close"; if (panel != View.Order) extra = ""; }
            if (extra.Length > 0) Text("X     "+extra,Option,17,Option.Contains(pointer) ? silver : gold,false,TextAnchor.MiddleLeft);
            Fill(Main,Main.Contains(pointer) ? silver : gold);
            Text(action+(pad?"      /      A":"      /      Enter"),Main,21,night);
            if (panel != View.Result) Text(pad ? "B    Back" : "Esc    Back",Back,17,Back.Contains(pointer)?gold:silver);
        }
    }
}
