using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        GUIStyle small,display;
        Font serif,sans;
        float width,scale;
        static readonly Color paper=new Color32(255,249,255,255),gold=new Color32(237,192,255,255),
            ink=new Color32(11,4,20,225),aqua=new Color32(163,144,254,255),purple=new Color32(237,119,255,255),
            rose=new Color32(255,87,113,255),dim=new Color32(188,180,206,255);
        static Color Fade(Color color,float a){color.a*=Mathf.Clamp01(a);return color;}
        void InitType(){serif=Resources.Load<Font>("Cinzel");sans=Resources.Load<Font>("Rajdhani");}
        string Key(string keyboard,string gamepad)=>pad?gamepad:keyboard;
        string Interact(string s)=>Key("E","Y")+"     "+s;
        void Menus(){
            var gp=Gamepad.current;
            bool ok=Input.GetKeyDown(KeyCode.Return)||gp!=null&&gp.buttonSouth.wasPressedThisFrame;
            bool back=Input.GetKeyDown(KeyCode.Escape)||gp!=null&&gp.startButton.wasPressedThisFrame;
            bool map=Input.GetKeyDown(KeyCode.Tab)||gp!=null&&gp.selectButton.wasPressedThisFrame;
            if(gp!=null&&(gp.buttonSouth.wasPressedThisFrame||gp.startButton.wasPressedThisFrame||gp.selectButton.wasPressedThisFrame))pad=true;
            if(page==Page.Triage){ChooseTreatment(gp,back);return;}
            if(page==Page.Title){
                if(ok)Begin(HasSave);else if(Input.GetKeyDown(KeyCode.N))Begin(false);
                else if(back)Quit();
            }else if(page==Page.Pause){
                if(back||ok)ResumeGame();
                else if(Input.GetKeyDown(KeyCode.Z))Respawn();
                else if(Input.GetKeyDown(KeyCode.T))Restart();
            }else if(page==Page.Dead){
                if(elapsed>.6f&&(ok||Input.GetKeyDown(KeyCode.Z)))Respawn();
            }else if(page==Page.Map){
                if(back||map||ok)SetPage(Page.Run);
            }else if(page==Page.Run){
                if(back)SetPage(Page.Pause);
                else if(map)SetPage(Page.Map);
            }else if(page==Page.Choice&&elapsed>.35f){
                if(Input.GetKeyDown(KeyCode.E)||gp!=null&&gp.buttonNorth.wasPressedThisFrame)End(true);
                if(Input.GetKeyDown(KeyCode.X)||gp!=null&&gp.buttonEast.wasPressedThisFrame)End(false);
            }else if(page==Page.End&&elapsed>1&&ok)Restart();
        }
        void ResumeGame(){
            PlayerPrefs.SetFloat(SaveKey+"volume",volume);PlayerPrefs.SetFloat(SaveKey+"look",sensitivity);PlayerPrefs.Save();SetPage(Page.Run);
        }
        void Quit(){
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
            #else
            Application.Quit();
            #endif
        }
        void Box(float x,float y,float w,float h,Color color){
            GUI.color=color;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void Gem(float x,float y,float s,Color color){
            var a=GUI.matrix;
            GUI.matrix=a*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,45),Vector3.one);
            Box(-s/2,-s/2,s,s,color);GUI.matrix=a;
        }
        void Label(string s,float x,float y,float w,int size,Color c,bool title=false,TextAnchor align=TextAnchor.MiddleLeft){
            var style=title?display:small;
            style.alignment=align;style.fontSize=size;
            var r=new Rect(x+1.4f,y-size*.83f+2,w,size*1.66f);
            GUI.color=new Color(0,0,.03f,.86f*c.a);GUI.Label(r,s,style);
            r.x-=1.4f;r.y-=2;GUI.color=c;GUI.Label(r,s,style);GUI.color=Color.white;
        }
        void Center(string s,float y,int size,Color color,bool title=false)=>Label(s,0,y,width,size,color,title,TextAnchor.MiddleCenter);
        bool Button(string caption,float x,float y,float w=300){
            var r=new Rect(x,y-22,w,44);
            bool hover=!testing&&r.Contains(Event.current.mousePosition);
            Box(x,y-22,w,44,hover?new Color(.37f,.18f,.24f,.93f):ink);
            Box(x,y-21,3,42,hover?paper:gold);Gem(x+23,y,7,gold);
            Label(caption,x+45,y,w-47,21,hover?gold:paper);
            if(!testing&&GUI.Button(r,GUIContent.none,GUIStyle.none)){music.Cue("ui");return true;}return false;
        }
        void Bar(float x,float y,float w,float h,float amount,Color c){
            Box(x-2,y-2,w+4,h+4,ink);Box(x,y,w,h,new Color(.28f,.22f,.34f,.74f));
            Box(x,y,w*Clamp01(amount),h,c);Box(x,y,w*Clamp01(amount),1,Fade(paper,.72f));
        }
        void Heraldry(){
            float x=width*.5f-175;
            if(!awakeBoss){
                GUI.DrawTexture(new Rect(x,-17,350,117),archive.meter);
                float fill=surge>0?surge/7:gauge/100;
                for(int k=0;k<16;k++){
                    int n=RoundToInt(16*fill);if(k>=n)break;
                    Box(x+46+k*17.6f,35,14.4f,12,Color.Lerp(aqua,purple,k/15f));
                }
            }
            var r=new Rect(20,23,267,51);
            GUI.DrawTexture(r,archive.healthBack);
            GUI.BeginGroup(new Rect(r.x,r.y,37+174*hp/MaxHealth,r.height));
            GUI.DrawTexture(new Rect(0,0,r.width,r.height),archive.healthFill);
            GUI.EndGroup();GUI.DrawTexture(r,archive.healthRim);
            if(awakeBoss)Bar(47,80,215,5,surge>0?surge/7:gauge/100,purple);
        }
        Texture2D curtain;
        void Shade(){
            if(!curtain){
                curtain=new Texture2D(128,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                for(int i=0;i<128;i++)curtain.SetPixel(i,0,new Color(.028f,.019f,.063f,.94f*(1-SmoothStep(0,1,i/101f))));
                curtain.Apply();
            }
            GUI.DrawTexture(new Rect(0,0,width,720),curtain);
        }
        string Task(){
            if(InGarden)return gardenChoice==0?"Approach the wounded keeper":"Return to the nave";
            if(finished)return "Touch the heart";
            if(awakeBoss)return "Defeat Vesper";
            if(pos.z>52)return "Cross the spine";
            if(found[0]&&found[1])return "Reach the north gate";
            if(district==2&&!found[0]||district==3&&!found[1])return "Defeat the keepers and claim the relic";
            if(district==2&&city.Closed(0))return "Split the orchard seal with Phantom";
            if(district==3&&city.Closed(1))return "Break the amber seal with Gravity";
            return !found[0]&&!found[1]?"Find the two organ shrines":found[0]?"Seek Gravity in the east":"Seek Phantom in the west";
        }
        void Slot(float x,string key,string name,Color c,bool active,float cd){
            Box(x,641,137,44,ink);Box(x,683,137,2,active?c:dim);
            Label(key,x+11,663,30,20,active?c:dim);Label(active?cd>0?CeilToInt(cd)+" s":name:"Sealed",x+42,663,95,19,active?paper:dim);
        }
        void ShowHUD(){
            if(arrival>0){
                float a=Clamp01(Min(arrival,1.62f-arrival)*5);
                Box(0,0,width,56*a,ink);Box(0,720-56*a,width,56*a,ink);
                Center("Vesper",504,50,Fade(paper,a),true);
                Center("K E E P E R    O F    T H E    L A S T    B E A T",556,18,Fade(gold,a));
                return;
            }
            if(hurt>0)Box(0,0,width,720,Fade(rose,hurt*.5f));
            foreach(var e in foes){
                if(!Available(e)||e==boss||Vector3.Distance(pos,e.p)>13)continue;
                var p=eye.WorldToScreenPoint(city.Surface(e.p)+Vector3.up*(e.kind==1?1.75f:3.28f));
                if(p.z<=0)continue;
                float x=p.x/scale,y=720-p.y/scale;
                if(y<93||y>625)continue;
                Bar(x-32,y,64,5,e.hp/e.life,rose);
                if(e.fracture>0)Bar(x-32,y+7,64,3,e.fracture/2.45f,aqua);
                if(locked==e)Gem(x,y-12,8,gold);
            }
            Heraldry();
            if(gardenChoice!=0)Label(gardenChoice==2?"MARKED    /    +50% Veil":mercyReady?"MENDER    /    Guard ready":"MENDER    /    Oath kept",38,143,356,17,gardenChoice==2?purple:gold);
            if(gauge>=100||surge>0)Label(surge>0?"V E I L   S U R G E":Key("X","B")+"     Veil Surge ready",38,112,275,19,purple);
            if(awakeBoss){
                Box(width/2-240,18,480,70,Fade(ink,.68f));
                Center(ward?"Cut the two living tethers":boss.angry?"Vesper   /   Second Pulse":"Vesper   /   Keeper of the Heart",45,22,paper,true);
                Bar(width/2-213,72,426,8,boss.hp/boss.life,rose);
                if(boss.fracture>0&&!ward)Bar(width/2-213,83,426,3,boss.fracture/2.45f,aqua);
            }else{
                Label(areas[district],width-478,41,440,22,gold,true,TextAnchor.MiddleRight);
                Label(Task(),width-508,72,470,20,paper,false,TextAnchor.MiddleRight);
                Label(Key("TAB","VIEW")+"    Map    /    "+Names+" of 3 names",width-465,98,427,17,dim,false,TextAnchor.MiddleRight);
            }
            if(areaTime>0&&!awakeBoss){
                float a=Min(areaTime,3-areaTime)*2;
                float y=district==4?135:177;
                Center(areas[district],y,38,Fade(paper,a),true);
                Box(width/2-86,y+34,172,1,Fade(gold,a));Gem(width/2,y+34,7,Fade(gold,a));
            }
            if(hint.Length>0){
                Box(width/2-190,486,380,44,ink);Center(hint,508,22,gold);
            }
            if(notice>0){
                Box(width/2-415,582,830,42,Fade(ink,notice));Center(story,603,21,Fade(paper,notice*2));
            }
            Slot(35,Key("Q","LB"),"Phantom",aqua,found[0],phantomCD);
            Slot(181,Key("R","RB"),"Gravity",gold,found[1],gravityCD);
            if(engaged||clock<38)
                Label(Key("LMB   Cut    /    Hold RMB   Crush    /    Space   Dash    /    F   Lock","X   Cut    /    RT   Crush    /    A   Dash    /    RS   Lock"),width-642,665,605,18,paper,false,TextAnchor.MiddleRight);
        }
        void ShowMap(){
            Box(0,0,width,720,Fade(ink,1.12f));float mid=width*.4f;
            float Z(float z)=>528-z*3.65f;
            float X(float x)=>mid+x*5.6f;
            void Road(float x,float z,float w,float d){Box(X(x-w/2),Z(z+d/2),w*5.6f,d*3.65f,new Color32(64,54,86,255));}
            Road(0,38,10,138);if(!city.Closed(2)){Road(-10,32,20,4);Road(-15.5f,31,9,7);Gem(X(-16),Z(32),10,gardenChoice==0?purple:dim);}
            Road(0,0,30,30);Road(0,0,69,9);Road(0,42,76,12);Road(0,106,34,32);
            for(int i=-1;i<=1;i+=2){Road(i*32,12,23,32);Road(i*32,29,10,28);Road(i*47,12,18,8);}
            for(int i=0;i<4;i++)if(city.Closed(i)){var a=Cathedral.Seals[i];Box(X(a.x)-28,Z(a.z),56,4,rose);}
            for(int i=0;i<5;i++){
                var a=city.shrines[i].position;Gem(X(a.x),Z(a.z),12,found[i]?dim:i==0?aqua:gold);
            }
            Label("VESPER",mid-74,Z(106),148,19,rose,false,TextAnchor.MiddleCenter);
            Label("GLASS",X(-32)-56,Z(8),112,18,aqua,false,TextAnchor.MiddleCenter);
            Label("LUNG",X(32)-56,Z(8),112,18,gold,false,TextAnchor.MiddleCenter);
            Gem(X(pos.x),Z(pos.z),11,paper);
            float x=width*.71f;
            Label("Aureon",x,142,365,41,gold,true);
            Label("NORTH    /    THE HEART",x,202,375,18,dim);
            Label("White    /    You",x,264,365,21,paper);
            Label("Red    /    Sealed passage",x,300,365,21,rose);
            Label("West    /    Phantom",x,336,365,21,aqua);
            Label("East    /    Gravity",x,372,365,21,gold);
            if(!city.Closed(2))Label("Garden    /    West of the shortcut",x,411,400,19,purple);
            Label("Names recovered     "+Names+" / 3",x,448,365,21,dim);
            if(Button(Key("Tab     Return","View     Return"),x,563,240))SetPage(Page.Run);
        }
        void OnGUI(){
            if(eye==null||serif==null||sans==null)return;
            if(small==null){
                small=new GUIStyle(GUI.skin.label){font=sans,clipping=TextClipping.Overflow,wordWrap=false,padding=new RectOffset()};
                small.normal.textColor=Color.white;display=new GUIStyle(small){font=serif};
            }
            scale=Screen.height/720f;width=Screen.width/scale;
            var saved=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float x=width*.083f;
            if(page==Page.Title){
                Shade();
                GUI.DrawTexture(new Rect(x-65,12,570,380),archive.title,ScaleMode.ScaleToFit);
                Label("A dying god. A city asleep on his shoulders.",x,329,614,22,dim);
                var original=small.font;
                if(archive.lettering)small.font=archive.lettering;
                if(Button(HasSave?"CONTINUE":"ENTER",x,427,254))Begin(HasSave);
                if(HasSave&&Button("NEW PILGRIMAGE",x,485,254))Begin(false);
                if(Button("LEAVE",x,HasSave?543:485,254))Quit();
                small.font=original;
                Label(Key("ENTER    Begin       /       ESC    Leave","A    Begin"),x,664,500,17,dim);
            }else if(page==Page.Run)ShowHUD();
            else if(page==Page.Map)ShowMap();
            else if(page==Page.Triage)DrawTreatment();
            else if(page==Page.Pause){
                Box(0,0,width,720,ink);
                Label("Rest",x,110,550,54,paper,true);
                if(Button("Resume",x,215))ResumeGame();
                if(Button("Retry from refuge",x,272))Respawn();
                if(Button("Return to title",x,329))Restart();
                if(Button("Leave game",x,386))Quit();
                Label("Volume",x,470,290,21,gold);
                volume=GUI.HorizontalSlider(new Rect(x,492,300,22),volume,0,1);
                Label("Look sensitivity",x,552,300,21,gold);
                sensitivity=GUI.HorizontalSlider(new Rect(x,576,300,22),sensitivity,.35f,5);
                float r=width*.49f;
                Label("Knight's oath",r,122,475,34,gold,true);
                string[] tips=pad?new[]{"LS     Move       LT     Sprint       RS     Camera","X     Chain cuts       RT     Hold and release","A     Dash       RS click     Lock on","LB     Phantom       RB     Gravity","B     Veil Surge       Y     Interact","View     Map       Start     Pause"}:
                    new[]{"WASD     Move       Shift     Sprint       Mouse     Look","LMB     Chain cuts       RMB     Hold and release","Space     Dash       F     Lock on","Q     Phantom       R     Gravity","X     Veil Surge       E     Interact","Tab     Map       Esc     Pause"};
                for(int j=0;j<tips.Length;j++)Label(tips[j],r,219+j*41,605,21,paper);
                Label("Strike to build corruption. Surge to heal.",r,523,565,21,purple);
                Label("Dash as the red rings meet.",r,564,565,21,rose);
            }else if(page==Page.Dead){
                Box(0,0,width,720,Fade(ink,elapsed));Center("A beat missed",274,54,paper,true);
                Center("The bell calls you back.",345,23,dim);
                if(elapsed>.6f&&Button(Key("Z    Rise again","A    Rise again"),width/2-150,444))Respawn();
            }else if(page==Page.Choice){
                Shade();Label("One beat left",x,191,675,54,paper,true);
                Label("The city needs a new heart. Aureon needs rest.",x,277,678,23,gold);
                Label("Whose life will you bind to the bell?",x,318,680,22,paper);
                if(Button(Key("E","Y")+"     Give him yours",x,421,335))End(true);
                if(Button(Key("X","B")+"     Take his place",x,483,335))End(false);
            }else{
                Box(0,0,width,720,new Color(.05f,.026f,.083f,.79f));
                Center(spare?"The gift":"The bearer",190,55,gold,true);
                Center(spare?"Your little heart starts the great one. At dawn, Aureon takes a step.":"Aureon closes his eyes. The weight of a city settles on your shoulders.",294,24,paper);
                Center(Names==3?"Three names sound from the tower. For the first time, the city answers.":"Far above, a single bell rings for the unnamed.",340,22,dim);
                if(gardenChoice!=0)Center(gardenChoice==1?"In the garden a keeper rises. A little red hand waves.":"The wound closes around your name. The red hands keep searching.",386,20,purple);
                Center("C Y B E R V E I L     /     "+Names+"   O F   3   N A M E S",442,18,gold);
                if(Button("Return to title",width/2-150,541))Restart();
            }
            GUI.matrix=saved;
        }
    }
}
