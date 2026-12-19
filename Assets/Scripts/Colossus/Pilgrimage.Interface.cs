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
        static readonly Color paper=new Color32(255,249,255,255),gold=new Color32(244,211,158,255),
            ink=new Color32(11,4,20,225),aqua=new Color32(126,193,255,255),purple=new Color32(237,119,255,255),
            rose=new Color32(255,87,113,255),dim=new Color32(209,201,220,255);
        static Color Fade(Color color,float a){color.a*=Mathf.Clamp01(a);return color;}
        void InitType(){serif=Resources.Load<Font>("Cinzel");sans=Resources.Load<Font>("Rajdhani");}
        string Key(string keyboard,string gamepad)=>pad?gamepad:keyboard;
        string Interact(string s)=>Key("E","Y")+"     "+s;
        void SelectPrompts(Gamepad gp){
            // Legacy anyKeyDown also fires on joystick buttons.
            if(gp==null||Keyboard.current?.anyKey.wasPressedThisFrame==true||
               Input.GetMouseButtonDown(0)||Input.GetMouseButtonDown(1)||Input.GetMouseButtonDown(2))pad=false;
            if(gp!=null&&(gp.leftStick.ReadValue().sqrMagnitude>.05f||gp.rightStick.ReadValue().sqrMagnitude>.05f||
               gp.buttonSouth.wasPressedThisFrame||gp.buttonEast.wasPressedThisFrame||
               gp.buttonNorth.wasPressedThisFrame||gp.buttonWest.wasPressedThisFrame||
               gp.startButton.wasPressedThisFrame||gp.selectButton.wasPressedThisFrame||
               gp.leftShoulder.wasPressedThisFrame||gp.rightShoulder.wasPressedThisFrame||
               gp.leftTrigger.wasPressedThisFrame||gp.rightTrigger.wasPressedThisFrame||
               gp.rightStickButton.wasPressedThisFrame||gp.dpad.ReadValue().sqrMagnitude>.05f))pad=true;
        }
        bool replaceRun,confirmAbandon;
        void Menus(){
            var gp=Gamepad.current;
            bool ok=Input.GetKeyDown(KeyCode.Return)||gp!=null&&gp.buttonSouth.wasPressedThisFrame;
            bool back=Input.GetKeyDown(KeyCode.Escape)||gp!=null&&gp.startButton.wasPressedThisFrame;
            bool map=Input.GetKeyDown(KeyCode.Tab)||gp!=null&&gp.selectButton.wasPressedThisFrame;
            SelectPrompts(gp);
            if(page==Page.Draft){ChooseDraft(gp,ok);return;}
            if(page==Page.Triage){ChooseTreatment(gp,back);return;}
            if(page==Page.Title){
                if(replaceRun){
                    if(back||gp!=null&&gp.buttonEast.wasPressedThisFrame)replaceRun=false;
                    else if(ok){replaceRun=false;Begin(false);}
                }else if(ok)Begin(HasSave);
                else if(Input.GetKeyDown(KeyCode.N)||gp!=null&&gp.buttonWest.wasPressedThisFrame){
                    if(HasSave)replaceRun=true;
                    else Begin(false);
                }else if(Input.GetKeyDown(KeyCode.Escape))Quit();
            }else if(page==Page.Pause){
                bool cancel=back||gp!=null&&gp.buttonEast.wasPressedThisFrame;
                if(confirmAbandon){
                    if(cancel)confirmAbandon=false;
                    else if(ok)FinishPause(true);
                }else if(cancel||ok)ResumeGame();
                else if(Input.GetKeyDown(KeyCode.T)||gp!=null&&gp.buttonWest.wasPressedThisFrame)confirmAbandon=true;
                else if((Input.GetKeyDown(KeyCode.S)||gp!=null&&gp.buttonNorth.wasPressedThisFrame)&&CanSuspend)FinishPause(false);
                else if(gp!=null){
                    var d=gp.dpad.ReadValue();
                    volume=Clamp01(volume+d.x*Time.unscaledDeltaTime*.5f);
                    sensitivity=Clamp(sensitivity+d.y*Time.unscaledDeltaTime*2,.35f,5);
                }
            }else if(page==Page.Dead){
                if(elapsed>.6f&&(ok||Input.GetKeyDown(KeyCode.Z)))Reconstruct();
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
        void RememberSettings(){
            confirmAbandon=false;
            if(!testing){
                PlayerPrefs.SetFloat(SaveKey+"volume",volume);
                PlayerPrefs.SetFloat(SaveKey+"look",sensitivity);
                PlayerPrefs.Save();
            }
        }
        void FinishPause(bool abandon){
            RememberSettings();
            if(abandon)AbandonRun();
            else SuspendRun();
        }
        void ResumeGame(){
            RememberSettings();
            SetPage(Page.Run);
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
            Box(x,y-22,w,44,hover?new Color(.22f,.115f,.295f,.92f):Fade(ink,.8f));
            Box(x,y+21,w,1,Fade(gold,hover?.94f:.32f));Gem(x+20,y,hover?8:5,hover?paper:gold);
            Label(caption,x+39,y,w-40,21,hover?gold:paper);
            if(!testing&&GUI.Button(r,GUIContent.none,GUIStyle.none)){music.Cue("ui");return true;}return false;
        }
        void Bar(float x,float y,float w,float h,float amount,Color c){
            Box(x-2,y-2,w+4,h+4,ink);Box(x,y,w,h,new Color(.28f,.22f,.34f,.74f));
            Box(x,y,w*Clamp01(amount),h,c);Box(x,y,w*Clamp01(amount),1,Fade(paper,.72f));
        }
        // Source-pixel positions of the uneven facets in corruptionMeter.png.
        static readonly int[] facets={288,394,485,624,692,806,945,1086,1217,1337,1438,1571,1606,1737,1836,1949,2080};
        static readonly string[] secondsLeft={"","1","2","3","4","5"};
        float lifeGhost=-1;
        void VeilMeter(float x,float y,float w){
            float unit=w/2171;
            GUI.DrawTexture(new Rect(x,y-371*unit,w,724*unit),archive.meter);
            float fill=Clamp01(surge>0?surge/7:gauge/100);
            // A shear follows the slanted metal separators. Respect partial fill so
            // the final gap closes only when Surge can actually be used.
            var saved=GUI.matrix;
            var shear=Matrix4x4.identity;
            shear.m01=-.26f;shear.m03=y*.26f;
            GUI.matrix=saved*shear;
            for(int i=0;i<facets.Length-1;i++){
                float t=Clamp01(fill*16-i);
                if(t<=0)break;
                float start=x+facets[i]*unit;
                float span=(facets[i+1]-facets[i]-12)*unit*t;
                Color tint=Color.Lerp(aqua,purple,i/15f);
                if(surge>0)tint=Color.Lerp(tint,paper,.36f+.2f*Sin(clock*7-i*.38f));
                Box(start,y-32*unit,span,64*unit,tint);
                Box(start,y-32*unit,span,14*unit,Fade(paper,.48f));
            }
            GUI.matrix=saved;
        }
        void Socket(float x,float y,float remaining,float duration,Color color,string key){
            if(remaining<=0&&!engaged)return;
            Label(remaining>0?secondsLeft[Clamp(CeilToInt(remaining),1,5)]:key,x-21,y,42,17,paper,false,TextAnchor.MiddleCenter);
            if(remaining>0)Bar(x-14,y-16,28,2,1-remaining/duration,color);
        }
        void Heraldry(){
            var r=new Rect(8,646,284,53.25f);
            GUI.DrawTexture(r,archive.healthBack);
            // The red mask spans pixels 224–1028 of the 1600px texture.
            float fraction=Clamp01(hp/MaxHealth);
            if(lifeGhost<0||lifeGhost<fraction)lifeGhost=fraction;
            else lifeGhost=MoveTowards(lifeGhost,fraction,Time.unscaledDeltaTime*.5f);
            void Life(float f,Color color){
                float end=(224+804*f)/1600;
                GUI.color=color;
                GUI.DrawTextureWithTexCoords(new Rect(r.x,r.y,r.width*end,r.height),archive.healthFill,new Rect(0,0,end,1));
                GUI.color=Color.white;
            }
            if(lifeGhost>fraction)Life(lifeGhost,new Color(1,.62f,.77f,.44f));
            Life(fraction,Color.white);
            GUI.DrawTexture(r,archive.healthRim);
            if(Learned(0))Socket(207,672,phantomCD,3.4f,aqua,Key("Q","LB"));
            if(Learned(1))Socket(241,672,gravityCD,5,purple,Key("R","RB"));
            DrawCorruption();
            if(awakeBoss)VeilMeter(14,625,251);
            else VeilMeter(width*.5f-157,48,314);
            if(gauge>=100||surge>0){
                string s=surge>0?"Veil Surge":Key("X    Veil Surge","B    Veil Surge");
                if(awakeBoss)Label(s,15,599,250,17,paper,true,TextAnchor.MiddleCenter);
                else Center(s,77,17,paper,true);
            }
        }
        Texture2D curtain;
        void PrepareCurtain(){
            if(!curtain){
                curtain=new Texture2D(128,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                for(int i=0;i<128;i++)curtain.SetPixel(i,0,new Color(.028f,.019f,.063f,.94f*(1-SmoothStep(0,1,i/101f))));
                curtain.Apply();
            }
        }
        void Shade(){
            PrepareCurtain();
            GUI.DrawTexture(new Rect(0,0,width,720),curtain);
        }
        void PhaseTitle(float center,string text){
            // Shield the lettering from silver ribs and moving tethers. Fade
            // both ends before they reach the tips of the health bar.
            PrepareCurtain();
            display.fontSize=21;
            captionText.text=text;
            float half=Min(170,display.CalcSize(captionText).x*.5f+10);
            GUI.color=Fade(Color.white,.82f);
            GUI.DrawTextureWithTexCoords(new Rect(center-half-52,20,52,38),curtain,new Rect(1,0,-1,1));
            GUI.DrawTextureWithTexCoords(new Rect(center-half,20,half*2,38),curtain,new Rect(0,0,.004f,1));
            GUI.DrawTexture(new Rect(center+half,20,52,38),curtain);
            GUI.color=Color.white;
            Center(text,39,21,paper,true);
        }
        string Task(){
            if(InGarden)return gardenChoice==0?"Approach the wounded keeper":"Return to the nave";
            if(finished)return "Touch the heart";
            if(awakeBoss)return ward?"Cut the living tethers":"Defeat Vesper";
            if(pos.z>52)return "Cross the spine";
            if(district==2&&!found[0]||district==3&&!found[1])return "Clear the shrine and take its current";
            if(district==2&&city.Closed(0))return "Split the orchard seal with Phantom";
            if(district==3&&city.Closed(1))return "Break the amber seal with Gravity";
            if(found[0]&&found[1])return "Reach the north gate";
            return !found[0]&&!found[1]?"Find the two organ shrines":found[0]?"Take the eastern current":"Take the western current";
        }
        readonly GUIContent captionText=new GUIContent();
        string lastStory,lastHint;
        float storyAt,hintAt,startedAt=-1;
        void Caption(string text,float y,float alpha,bool prompt){
            var style=prompt?display:small;
            int size=prompt?18:21;
            style.fontSize=size;
            captionText.text=text;
            float span=Min(width-46,style.CalcSize(captionText).x+54);
            float x=(width-span)*.5f;
            y+=5*(1-alpha);
            Box(x,y-21,span,42,Fade(ink,.92f*alpha));
            if(prompt){
                Gem(x+10,y,4,Fade(gold,alpha));Gem(x+span-10,y,4,Fade(gold,alpha));
            }
            Center(text,y,size,Fade(paper,alpha),prompt);
        }
        void Guidance(){
            if(startedAt<0)startedAt=clock;
            float age=clock-startedAt;
            string message=hint;
            if(counterFlash>0)message="Riposte";
            else if(counterTime>0)message=!engaged?"Perfect Blink":Key("Perfect Blink    ·    Left click","Perfect Blink    ·    X");
            if(message.Length==0&&!awakeBoss&&!finished){
                if(engaged&&hitCount==0&&district==1)message=Key("Left click    ·    Slash","X    ·    Slash");
                else if(engaged&&hitCount>0&&age<11&&blinkCD<=0)message=Key("Space    ·    Blink as the rings meet","A    ·    Blink as the rings meet");
                else if(!engaged&&age>7&&age<14&&notice<=0)message=Key("Tab    ·    Map","View    ·    Map");
            }
            if(message!=lastHint){lastHint=message;hintAt=clock;}
            if(story!=lastStory){lastStory=story;storyAt=clock;}
            if(message.Length>0)Caption(message,notice>0?(awakeBoss?499:537):560,SmoothStep(0,1,(clock-hintAt)*8),true);
            if(notice>0)Caption(story,awakeBoss?557:605,SmoothStep(0,1,Min(notice*2.6f,(clock-storyAt)*6)),false);
        }
        void ShowHUD(){
            if(Event.current.type!=EventType.Repaint)return;
            if(arrival>0){
                float a=SmoothStep(0,1,Min(arrival,1.62f-arrival)*5);
                Box(0,0,width,56*a,Fade(ink,a));Box(0,720-56*a,width,56*a,Fade(ink,a));
                Center("Vesper",519+(1-a)*8,48,Fade(paper,a),true);
                Center("K E E P E R    O F    T H E    L A S T    B E A T",569,18,Fade(gold,a));
                return;
            }
            if(hurt>0)Box(0,0,width,720,Fade(rose,hurt*.34f));
            foreach(var e in foes){
                if(!Available(e)||e==boss||Vector3.Distance(pos,e.p)>13)continue;
                if(locked!=e&&e.hp>=e.life&&e.fracture<=0)continue;
                var p=eye.WorldToScreenPoint(city.Surface(e.p)+Vector3.up*(e.kind==1?1.75f:3.28f));
                if(p.z<=0)continue;
                float x=p.x/scale,y=720-p.y/scale;
                if(y<97||y>590)continue;
                Bar(x-27,y,54,4,e.hp/e.life,rose);
                if(e.fracture>0)Bar(x-27,y+7,54,2,e.fracture/2.45f,aqua);
                if(locked==e)Gem(x,y-12,7,gold);
            }
            Heraldry();
            if(awakeBoss){
                float x=width*.5f;
                PhaseTitle(x,ward?"Cut the two living tethers":boss.angry?"Vesper  ·  Second Pulse":"Vesper");
                Bar(x-213,63,426,6,boss.hp/boss.life,ward?purple:rose);
                Gem(x-220,66,6,gold);Gem(x+220,66,6,gold);
                if(boss.fracture>0&&!ward)Bar(x-213,74,426,3,boss.fracture/2.45f,aqua);
            }else if(areaTime>0&&district>0&&!engaged){
                float total=district==4?1.3f:3;
                float a=SmoothStep(0,1,Min(areaTime,total-areaTime)*2.5f);
                float y=122+7*(1-a);
                Center(areas[district],y,29,Fade(paper,a),true);
                Box(width/2-69,y+26,138,1,Fade(gold,a));Gem(width/2,y+26,5,Fade(gold,a));
            }
            Guidance();
        }
        string Oath(){
            if(gardenChoice==2)return "Marked   ·   +50% Veil gain";
            return mercyReady?"Mender   ·   First pulse guarded":"Mender   ·   Oath fulfilled";
        }
        void ShowMap(){
            Box(0,0,width,720,new Color(.032f,.018f,.058f,.95f));
            float mid=width*.345f,x=width*.66f;
            float unit=Min(5.55f,width*.00475f);
            float Z(float z)=>535-z*3.62f;
            float X(float value)=>mid+value*unit;
            Color path=new Color32(64,48,83,255);
            void Road(float h,float z,float w,float d)=>Box(X(h-w/2),Z(z+d/2),w*unit,d*3.62f,path);
            void MapName(string name,float h,float z,float span,Color tint){
                Label(name,X(h)-span/2,Z(z),span,17,tint,true,TextAnchor.MiddleCenter);
            }
            Road(0,38,10,138);
            Road(0,0,30,30);Road(0,0,69,9);Road(0,42,76,12);Road(0,106,34,32);
            for(int i=-1;i<=1;i+=2){Road(i*32,12,23,32);Road(i*32,29,10,28);Road(i*47,12,18,8);}
            if(!city.Closed(2)){
                Road(-10,32,20,4);Road(-15.5f,31,9,7);
                Gem(X(-16),Z(32),10,gardenChoice==0?purple:dim);
            }
            for(int i=0;i<4;i++)if(city.Closed(i)){var a=Cathedral.Seals[i];Box(X(a.x)-28,Z(a.z),56,4,rose);}
            for(int i=0;i<5;i++){
                var a=city.shrines[i].position;
                Gem(X(a.x),Z(a.z),12,found[i]?Fade(dim,.42f):i==0?aqua:gold);
            }
            MapName("Heart",0,106,148,rose);
            MapName("Orchard",-32,6,112,aqua);MapName("Lung",32,6,112,gold);
            MapName("Nave",0,0,112,dim);
            Gem(X(pos.x),Z(pos.z),18,Fade(aqua,.42f+.18f*Sin(Time.unscaledTime*4)));
            Gem(X(pos.x),Z(pos.z),10,paper);
            Box(x-38,88,1,540,Fade(dim,.31f));
            Label("Veymar",x,115,365,39,paper,true);
            int mapSize=width<1100?17:20;
            Label(areas[district],x,178,410,mapSize+1,gold,true);
            Label(Task(),x,210,450,mapSize,paper);
            Label("White    /    Your position",x,282,365,19,paper);
            Label("Red    /    Sealed passage",x,313,365,19,rose);
            Label(Key("West    /    Phantom   ·   Q","West    /    Phantom   ·   LB"),x,344,365,19,aqua);
            Label(Key("East    /    Gravity   ·   R","East    /    Gravity   ·   RB"),x,375,365,19,purple);
            if(!city.Closed(2))Label("Garden    /    West of the shortcut",x,406,400,19,dim);
            if(!city.Closed(2)&&!run.returned&&run.corruption>0&&!awakeBoss&&!finished)
                Label("Return power at the upper crossing",x,437,400,mapSize,aqua);
            Label("Memories found     "+Names+" / 3",x,476,365,21,paper);
            if(gardenChoice!=0)Label(Oath(),x,509,390,19,gardenChoice==2?rose:aqua);
            if(Button(Key("Tab     Return","View     Return"),x,603,240))SetPage(Page.Run);
        }
        static readonly string[] gamepadTips={
            "LS     Move       LT     Sprint       RS     Camera",
            "X     Chain cuts       RT     Hold and release",
            "A     Blink       RS click     Lock on",
            "LB     Phantom       RB     Gravity",
            "B     Veil Surge       Y     Interact",
            "View     Map       Start     Pause"
        };
        static readonly string[] keyboardTips={
            "WASD     Move       Shift     Sprint       Mouse     Look",
            "LMB     Chain cuts       RMB     Hold and release",
            "Space     Blink       F     Lock on",
            "Q     Phantom       R     Gravity",
            "X     Veil Surge       E     Interact",
            "Tab     Map       Esc     Pause"
        };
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
            var current=page;
            if(current!=Page.Run&&current!=Page.Dead){
                float fade=SmoothStep(0,1,elapsed/.24f);
                GUI.matrix*=Matrix4x4.Translate(new Vector3(0,6*(1-fade),0));
            }
            if(page==Page.Title){
                Shade();
                GUI.DrawTexture(new Rect(x-65,12,570,380),archive.title,ScaleMode.ScaleToFit);
                Label("A dying god. A city asleep on his shoulders.",x,324,614,22,dim);
                Box(x,359,85,1,Fade(gold,.78f));Gem(x+91,359,4,gold);
                if(replaceRun){
                    Label("Abandon this expedition?",x,411,620,25,paper,true);
                    Label("Lose relics and currents. Keep learned powers and memories.",x,455,590,21,dim);
                    if(Button(Key("Esc    Keep save","B    Keep save"),x,518))replaceRun=false;
                    if(Button(Key("Enter    Start over","A    Start over"),x,577)){replaceRun=false;Begin(false);}
                }else{
                    var original=small.font;
                    if(archive.lettering)small.font=archive.lettering;
                    if(Button(HasSave?"Continue":"Enter",x,427,254))Begin(HasSave);
                    if(HasSave&&Button("New expedition",x,485,254))replaceRun=true;
                    if(Button("Leave",x,HasSave?543:485,254))Quit();
                    small.font=original;
                    if(profile!=null&&profile.endings!=0){
                        Gem(x+293,427,8,gold);
                        Label("Remembered endings",x+313,427,310,18,gold,true);
                        Label("Save Veymar",x+313,465,290,21,(profile.endings&1)!=0?paper:Fade(dim,.47f));
                        Label("Carry the City",x+313,499,290,21,(profile.endings&2)!=0?paper:Fade(dim,.47f));
                        if((profile.endings&1)!=0)Gem(x+293,465,6,aqua);
                        if((profile.endings&2)!=0)Gem(x+293,499,6,purple);
                    }
                    if(profile!=null&&profile.deaths+profile.learned+profile.endings+profile.memories>0)
                        Label(ProfileLine(),x,598,width-x-20,19,gold);
                    Label(HasSave?Key("Enter    Continue       /       N    New","A    Continue       /       X    New"):
                        Key("Enter    Begin       /       Esc    Leave","A    Begin"),x,664,500,18,dim);
                }
                SaveMessage(630);
            }else if(page==Page.Run)ShowHUD();
            else if(page==Page.Map)ShowMap();
            else if(page==Page.Triage)DrawTreatment();
            else if(page==Page.Draft)DrawDraft();
            else if(page==Page.Pause)DrawRest();
            else if(page==Page.Dead)DrawReconstruction();
            else if(page==Page.Choice){
                Shade();Label("One beat left",x,191,675,54,paper,true);
                Label("The city needs a new heart. Veymar needs rest.",x,277,678,23,gold);
                Label("Whose life will sustain the heart?",x,318,680,22,paper);
                if(Button(Key("E","Y")+"     Save Veymar",x,421,335))End(true);
                if(Button(Key("X","B")+"     Carry the City",x,483,335))End(false);
            }else{
                Box(0,0,width,720,new Color(.05f,.026f,.083f,.79f));
                Center(spare?"The gift":"The bearer",190,55,gold,true);
                Center(spare?"Your little heart starts the great one. At dawn, Veymar takes a step.":"Veymar closes his eyes. The weight of a city settles on your shoulders.",294,24,paper);
                Center(Names==3?"A forest. A shield. A hand on iron. The city remembers.":"Somewhere above, a child takes a breath.",340,22,dim);
                if(gardenChoice!=0)Center(gardenChoice==3?"Far above the garden, one lamp burns again.":gardenChoice==1?"In the garden a keeper rises. A little red hand waves.":"The wound closes around your name. The red hands keep searching.",386,20,purple);
                Center("C Y B E R V E I L     /     "+Names+"   O F   3   M E M O R I E S",442,18,gold);
                if(Button("Return to title",width/2-150,541))Restart();
            }
            if(current!=Page.Run&&current!=Page.Dead&&elapsed<.24f){
                GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
                float weight=current==Page.Pause||current==Page.Map?.44f:1;
                Box(0,0,width,720,Fade(ink,weight*(1-SmoothStep(0,1,elapsed/.24f))));
            }
            GUI.matrix=saved;
        }
    }
}
