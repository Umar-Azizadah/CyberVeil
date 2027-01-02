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
        static readonly Color paper=Argent.White,gold=Argent.Blue,ink=Argent.Black,aqua=Argent.Blue,
            purple=Argent.Violet,rose=Argent.Red,dim=Argent.Muted;
        static Color Fade(Color color,float a){color.a*=Mathf.Clamp01(a);return color;}
        void InitType(){serif=Argent.Heading;sans=Argent.Body;InitIllustrations();PrepareCurtain();}
        string Key(string keyboard,string gamepad)=>pad?gamepad:keyboard;
        string Interact(string s)=>Key("E","Y")+"     "+s;
        bool pointerMenu;
        void SelectPrompts(Gamepad gp){
            if(Keyboard.current?.anyKey.wasPressedThisFrame==true)pointerMenu=false;
            else if(Cursor.visible && (Input.GetMouseButtonDown(0) || Mouse.current?.delta.ReadValue().sqrMagnitude>1))pointerMenu=true;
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
        bool replaceRun,confirmAbandon,showArchive,showControls;
        void Menus(){
            var gp=Gamepad.current;
            bool ok=Input.GetKeyDown(KeyCode.Return)||gp!=null&&gp.buttonSouth.wasPressedThisFrame;
            bool back=Input.GetKeyDown(KeyCode.Escape)||gp!=null&&gp.startButton.wasPressedThisFrame;
            bool map=Input.GetKeyDown(KeyCode.Tab)||gp!=null&&gp.selectButton.wasPressedThisFrame;
            SelectPrompts(gp);
            if(travel && travel.Error.Length>0 && profile.run==null){
                if(ok)ReturnHome();
                return;
            }
            if(page==Page.Decision){
                if(elapsed>.35f){
                    if(ok)Decide(false);
                    else if(Input.GetKeyDown(KeyCode.X)||gp?.buttonWest.wasPressedThisFrame==true)Decide(true);
                }
                return;
            }
            if(page==Page.Evolve){ChooseEvolution(gp,ok);return;}
            if(page==Page.Draft){ChooseDraft(gp,ok);return;}
            if(page==Page.Fork){
                if(elapsed<=.25f)return;
                if(ok)ChooseFork(1);
                else if(Input.GetKeyDown(KeyCode.X)||gp!=null&&gp.buttonNorth.wasPressedThisFrame)ChooseFork(2);
                return;
            }
            if(page==Page.Triage){ChooseTreatment(gp,back);return;}
            if(page==Page.Title){
                if(showArchive){
                    if(back||map||ok||gp!=null&&gp.buttonEast.wasPressedThisFrame)showArchive=false;
                    return;
                }
                if(replaceRun){
                    if(back||gp!=null&&gp.buttonEast.wasPressedThisFrame)replaceRun=false;
                    else if(ok){replaceRun=false;Begin(false);}
                }else if(map&&HasArchive)showArchive=true;
                else if(profile.endings>0&&(Input.GetKeyDown(KeyCode.V)||gp!=null&&gp.buttonNorth.wasPressedThisFrame))CycleVow();
                else if(ok)Begin(HasSave);
                else if(Input.GetKeyDown(KeyCode.N)||gp!=null&&gp.buttonWest.wasPressedThisFrame){
                    if(HasSave)replaceRun=true;
                    else Begin(false);
                }else if(Input.GetKeyDown(KeyCode.Escape)||gp!=null&&gp.buttonEast.wasPressedThisFrame)Quit();
            }else if(page==Page.Pause){
                if(CampaignRun&&saveFailed&&!confirmAbandon){
                    if(ok&&CommitProfile())ResumeGame();
                    return;
                }
                bool cancel=back||gp!=null&&gp.buttonEast.wasPressedThisFrame;
                if(!confirmAbandon&&map){showControls=!showControls;return;}
                if(showControls){if(cancel||ok)showControls=false;return;}
                if(confirmAbandon){
                    if(cancel)confirmAbandon=false;
                    else if(ok)FinishPause(true);
                }else if(cancel||ok)ResumeGame();
                else if(GuildRun&&(Input.GetKeyDown(KeyCode.F2)||gp?.rightShoulder.wasPressedThisFrame==true))CycleShake();
                else if(!AtAltar&&(Input.GetKeyDown(KeyCode.T)||gp!=null&&gp.buttonWest.wasPressedThisFrame))confirmAbandon=true;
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
                else if(Input.GetKeyDown(KeyCode.X)||gp!=null&&gp.buttonEast.wasPressedThisFrame)End(false);
            }else if(page==Page.End&&elapsed>1&&ok)Restart();
        }
        void CycleShake(){
            impactScale=impactScale>.5f?.5f:impactScale>0?0:1;
            ClearGuildImpact();
        }
        void RememberSettings(){
            confirmAbandon=showControls=false;
            if(!testing&&!ExpeditionStore.GuildTesting){
                PlayerPrefs.SetFloat(SaveKey+"volume",volume);
                PlayerPrefs.SetFloat(SaveKey+"look",sensitivity);
                if(GuildRun)PlayerPrefs.SetFloat(SaveKey+"shake",impactScale);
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
        void Gem(float x,float y,float s,Color color)=>Argent.Jewel(x,y,s,color);
        void Label(string s,float x,float y,float w,int size,Color c,bool title=false,TextAnchor align=TextAnchor.MiddleLeft){
            var style=title?display:small;
            style.alignment=align;style.fontSize=size;
            style.fontStyle=title&&size>=26?FontStyle.Italic:FontStyle.Normal;
            captionText.text=s;
            if(w>0){
                float fit=style.CalcSize(captionText).x;
                if(fit>w)style.fontSize=Max(11,FloorToInt(size*w/fit));
            }
            var r=new Rect(x,y-size*.83f,w,size*1.66f);
            GUI.color=c;GUI.Label(r,s,style);GUI.color=Color.white;
        }
        void Center(string s,float y,int size,Color color,bool title=false)=>Label(s,0,y,width,size,color,title,TextAnchor.MiddleCenter);
        // One hierarchy for keyboard prompts, controller prompts and clickable
        // choices. The emphasized action never relies on hover for legibility.
        bool Command(string key,string caption,float x,float y,float w,bool primary,Color accent){
            var rect=new Rect(x,y-24,w,48);
            bool hot=!testing&&!pad&&rect.Contains(Event.current.mousePosition);
            Argent.Button(rect,accent,primary,hot);
            var text=hot?accent:primary?paper:dim;
            if(key.Length>0 && (pad || !pointerMenu)){
                float kw=Max(32,Min(w*.34f,14+key.Length*10));
                Label(key,x+12,y,kw,17,accent,true,TextAnchor.MiddleCenter);
                Box(x+kw+16,y-10,1,20,Fade(text,.36f));
                x+=kw+17;
                w-=kw+17;
            }
            Label(caption,x+10,y,w-20,21,text,true,TextAnchor.MiddleCenter);
            if(!testing&&GUI.Button(rect,GUIContent.none,GUIStyle.none)){music.Cue("ui");return true;}
            return false;
        }
        bool Button(string caption,float x,float y,float w=300){
            int split=caption.IndexOf("  ",System.StringComparison.Ordinal);
            return split>0?Command(caption.Substring(0,split),caption.Substring(split).TrimStart(),x,y,w,false,gold):
                Command("",caption,x,y,w,false,gold);
        }
        void Bar(float x,float y,float w,float h,float amount,Color c){
            Box(x-2,y-2,w+4,h+4,ink);Box(x,y,w,h,new Color(.18f,.23f,.3f,.88f));
            Box(x,y,w*Clamp01(amount),h,c);Box(x,y,w*Clamp01(amount),1,Fade(paper,.72f));
        }
        float lifeGhost=-1;
        void Socket(float x,float y,float remaining,float duration,Color color,string key){
            string state=remaining>0?CeilToInt(remaining).ToString():key;
            Argent.Mist(new Rect(x-22,y-21,44,42),.8f);
            Label(state,x-14,y,28,19,remaining>0?dim:paper,true,TextAnchor.MiddleCenter);
            if(remaining>0)Bar(x-13,y+12,26,2,1-remaining/duration,color);
        }

        void Heraldry(){
            var r=new Rect(9,604,348,65.25f);
            GUI.DrawTexture(r,archive.healthBack);
            // Keep the original artwork intact. Only clip the red fill mask.
            float fraction=Clamp01(hp/MaxHealth);
            lifeGhost=lifeGhost<fraction?fraction:MoveTowards(lifeGhost,fraction,Time.unscaledDeltaTime*.5f);
            void Life(float f,Color color){
                float end=(224+804*f)/1600;
                GUI.color=color;
                GUI.DrawTextureWithTexCoords(new Rect(r.x,r.y,r.width*end,r.height),archive.healthFill,new Rect(0,0,end,1));
                GUI.color=Color.white;
            }
            if(lifeGhost>fraction)Life(lifeGhost,new Color(1,.62f,.77f,.58f));
            Life(fraction,Color.white);
            GUI.DrawTexture(r,archive.healthRim);
            if(CampaignRun){
                Socket(253,637,SignatureCharges>0||AnchorReady?0:run.signatureCD,SignatureInterval,aqua,Key("Q","LB"));
                if(SignatureCharges==2)Gem(265,623,8,aqua);
                if(!SaveBlocked&&(AnchorReady||readyCue>0)){
                    bool call=!AnchorReady&&run.support>=0&&run.supportCharge>=100&&!CampaignHeart;
                    string cue=AnchorReady?"Return":call?SupportName(run.support):SignatureName(run.role);
                    float x=call?294:253;
                    Argent.Mist(new Rect(x-92,570,184,60));
                    Label(cue,x-74,600,148,18,call?gold:aqua,true,TextAnchor.MiddleCenter);
                    if(AnchorReady)Bar(x-27,612,54,2,anchorTime/2.8f,aqua);
                }
                if(run.support>=0&&!CampaignHeart){
                    Socket(294,637,0,1,purple,Key("R","RB"));
                    Bar(281,649,26,3,run.supportCharge/100,run.supportCharge>=100?gold:purple);
                    if(run.supportCharge>=100)Gem(308,624,9,gold);
                }
            }
            if(!CampaignRun&&Learned(0))Socket(253,637,phantomCD,3.4f,aqua,Key("Q","LB"));
            if(!CampaignRun&&Learned(1))Socket(294,637,gravityCD,5,purple,Key("R","RB"));

            bool ready=gauge>=100, active=surge>0;
            Color tint=active||ready?Argent.Pink:purple;
            var plate=new Rect(36,660,294,43);
            Argent.Mist(new Rect(plate.x-76,plate.y-16,plate.width+130,87));
            Argent.Icon("heart",new Rect(47,667,22,24),Argent.Red);
            Label($"{CeilToInt(hp)} / {RoundToInt(MaxHealth)}",74,680,84,17,paper,true);
            if(active||gauge>0||CampaignHeart||awakeBoss){
                Argent.Icon("bolt",new Rect(155,667,22,24),tint);
                string power=active?$"Surge  {CeilToInt(surge)}s":ready?Key("X   Surge","B   Surge"):$"Veil   {FloorToInt(gauge)}%";
                Label(power,179,678,135,16,ready||active?tint:paper,true);
                Bar(179,690,127,3,active?surge/7:gauge/100,tint);
            }
            if(!Initiation&&CampaignRun && (run.relics!=0||run.corruption>0)){
                float x=width-36;
                int slots=ExpeditionStore.UsedSlots(run.relics);
                float span=(CampaignHeart?94:0)+slots*39+(run.corruption>0?72:0);
                x-=span;
                if(CampaignHeart){
                    Argent.Mist(new Rect(x-43,615,span+145,155));
                    Label(Key("Tab  Route","View  Route"),x+2,680,78,16,dim,true);
                    x+=99;
                }else Argent.Mist(new Rect(x-54,633,span+100,94));
                for(int id=1;id<=512;id*=2){
                    if((run.relics&id)==0)continue;
                    bool lit=(run.awakened&id)!=0;
                    if(lit)Stamp(halo,x,680,52,Fade(Argent.Pink,.52f));
                    Sigil(x,679,id,.69f,SigilColor(id));
                    if(lit)Gem(x+12,693,9,Argent.Pink);
                    if(id==16&&run.guardCD<=0||id==2&&echoCut>0||id==128&&SignatureCharges==2)
                        Gem(x+10,666,8,seaglass);
                    x+=39;
                }
                if(run.corruption>0)
                    for(int i=0;i<4;i++)Gem(x+15*i,680,13,i<run.corruption?Argent.Pink:Fade(dim,.4f));
            }
            if(SaveBlocked)Label("Progress won't save",30,594,210,18,rose);
        }
        Texture2D curtain;
        void PrepareCurtain(){
            if(!curtain){
                curtain=new Texture2D(128,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                for(int i=0;i<128;i++)curtain.SetPixel(i,0,new Color(.029f,.042f,.065f,.98f*(1-SmoothStep(0,1,i/101f))));
                curtain.Apply();
            }
        }
        void Shade(){
            PrepareCurtain();
            GUI.DrawTexture(new Rect(0,0,width,720),curtain);
        }
        void PhaseBacking(float center,string text,float y,float a){
            // Shield the lettering from silver ribs and moving tethers. Fade
            // both ends before they reach the tips of the health bar.
            PrepareCurtain();
            display.fontSize=29;
            captionText.text=text;
            float half=Min(170,display.CalcSize(captionText).x*.5f+10);
            GUI.color=Fade(Color.white,.82f*a);
            GUI.DrawTextureWithTexCoords(new Rect(center-half-52,y-23,52,46),curtain,new Rect(1,0,-1,1));
            GUI.DrawTextureWithTexCoords(new Rect(center-half,y-23,half*2,46),curtain,new Rect(0,0,.004f,1));
            GUI.DrawTexture(new Rect(center+half,y-23,52,46),curtain);
            GUI.color=Color.white;
        }
        void PhaseTitle(float center,string text){
            Argent.Mist(new Rect(center-293,-15,586,116));
            Argent.Rule(center-174,16,348,Argent.Violet);
            Center(text,39,22,paper,true);
        }
        string Task(){
            if(Initiation)return foes[0].hp>0?"Follow the lamps into the Nave":"Defeat the two sentries";
            if(InWave)return EliteHunt?"Slay the Crown and its escort":$"Break wave {volley} of {packCount}";
            if(GuildRun){
                if(CampaignHeart)return finished?"Touch the heart":!awakeBoss?"Approach the Black Heart":
                    ward?"Cut the living tethers":"Defeat Vesper";
                if(CampaignSpine)return spineActive?"Break the Spine patrol":waveLive?"Blink through the pressure front":"Cross the Spine";
                if(CampaignCrossing){
                    if(BonusFight)return "Break the conduit surge";
                    if(!WaveWon(3))return "Break the crossing guard";
                    return run.garden==0?"Reach shelter north or visit the keeper west":"Reach the northern shelter";
                }
                if(GuildZone==0)return "Enter the Nave and break the response";
                if(CampaignRun&&!found[WingZone-1])return WingZone==2?"Activate the Lung shrine":"Activate the Orchard shrine";
                if(CampaignRun&&city.Closed(WingZone-1))return "Open the seal";
                if(!found[WingZone-1])return WingZone==2?"Take Gravity at the Lung shrine":"Take Phantom at the blue shrine";
                if(city.Closed(WingZone-1))return WingZone==2?Key("R    Break the Lung seal","RB    Break the Lung seal"):
                    Key("Q    Split the blue seal","LB    Split the blue seal");
                if(BonusFight)return EliteHunt?"Hunt the Glass Crown":"Break the Lung counterattack";
                return WaveWon(GuildZone)?"Wing cleared":"Defeat the keepers";
            }
            if(district>=7)return OuterObjective;
            if(InGarden)return gardenChoice==0?"Approach the wounded keeper":"Return to the nave";
            if(finished)return "Touch the heart";
            if(awakeBoss)return ward?"Cut the living tethers":"Defeat Vesper";
            if(run.fork==2&&!run.conduitWon)return "Defeat the conduit ambush";
            if(spineActive&&!SpineCleared)return "Break the Spine patrol";
            if(waveLive)return "Blink through the red pressure wave";
            if(pos.z>52)return "Cross the spine";
            if(district==2&&!found[0]||district==3&&!found[1])return "Clear the shrine and take its current";
            if(district==2&&city.Closed(0))return "Split the orchard seal with Phantom";
            if(district==3&&city.Closed(1))return "Break the amber seal with Gravity";
            if(run.fork==0&&(!city.Closed(0)||!city.Closed(1)))return "Choose a path at the upper crossing";
            if(found[0]&&found[1])return "Reach the north gate";
            return !found[0]&&!found[1]?"Find the two organ shrines":found[0]?"Take the eastern current":"Take the western current";
        }
        readonly GUIContent captionText=new GUIContent();
        string lastStory,lastHint;
        float storyAt,hintAt,startedAt=-1;
        void Caption(string text,float y,float alpha,bool prompt){
            var style=small;
            int size=prompt?19:21;
            style.fontSize=size;
            captionText.text=text;
            float span=Min(width-46,style.CalcSize(captionText).x+54);
            float x=(width-span)*.5f;
            y+=5*(1-alpha);
            GUI.color=Fade(Color.white,alpha);
            Argent.Mist(new Rect(x-66,y-38,span+132,76));
            if(prompt)Argent.Rule(x+4,y+19,span-8,aqua);
            GUI.color=Color.white;
            Label(text,x+18,y,span-36,size,Fade(paper,alpha),false,TextAnchor.MiddleCenter);
        }
        void Guidance(){
            if(startedAt<0)startedAt=clock;
            float age=clock-startedAt;
            string message=hint;
            if(Initiation&&pos.z< -31.4f)message="";
            if(counterFlash>0)message="Riposte";
            else if(counterTime>0)message=!engaged?"Perfect Blink":Key("Perfect Blink    ·    Left click","Perfect Blink    ·    X");
            else if(message.Length==0&&(notice<=0||engaged))message=LessonPrompt();
            if(message.Length==0&&!awakeBoss&&!finished){
                if(InWave&&response==2&&ventLife>0)message=Key("Space    Blink to turn the vent","A    Blink to turn the vent");
                else if(run.initiation&&engaged&&hitCount==0&&district==1)message=Key("Left click    Slash","X    Slash");
                else if(run.initiation&&engaged&&charge>0&&age<24)message="Release on gold";
                else if(!InWave&&notice<=0&&run.fork==2&&!run.conduitWon)message="Defeat the ambush to earn a reroll";
                else if(!InWave&&notice<=0&&spineActive&&!SpineCleared)message="Clear the Spine patrol";
                else if(!GuildRun&&notice<=0&&!engaged&&run.fork==0&&pos.z>32&&pos.z<49)message="Follow the upper crossing to the junction";
                else if(!engaged&&age>7&&age<14&&notice<=0)message=GuildRun?"":Key("Tab    ·    Map","View    ·    Map");
            }
            if(message!=lastHint){lastHint=message;hintAt=clock;}
            if(story!=lastStory){lastStory=story;storyAt=clock;}
            if(message.Length>0)Caption(message,notice>0?531:568,SmoothStep(0,1,(clock-hintAt)*8),true);
            if(notice>0)Caption(story,578,SmoothStep(0,1,Min(notice*2.6f,(clock-storyAt)*6)),false);
        }
        void ShowHUD(){
            if(Event.current.type!=EventType.Repaint)return;
            if(arrival>0){
                float a=SmoothStep(0,1,Min(arrival,1.62f-arrival)*5);
                Box(0,0,width,56*a,Fade(ink,a));Box(0,720-56*a,width,56*a,Fade(ink,a));
                Center("VESPER",519+(1-a)*8,48,Fade(paper,a),true);
                Center("K E E P E R    O F    T H E    L A S T    B E A T",569,18,Fade(gold,a));
                return;
            }
            if(hurt>0)Box(0,0,width,720,Fade(rose,hurt*.34f));
            Foe guardian=null;
            if(!awakeBoss&&engaged){
                foreach(var e in foes){
                    if(!IsGuardian(e)||!Available(e))continue;
                    if((e.p-pos).sqrMagnitude<15*15||guardianOwner==e){guardian=e;break;}
                }
            }
            foreach(var e in foes){
                if(!Available(e)||e==boss||Vector3.Distance(pos,e.p)>13)continue;
                if(e==guardian&&locked!=e)continue;
                bool markedFoe=e==stitcher||e==courier;
                if(!markedFoe&&locked!=e&&e.hp>=e.life&&e.fracture<=0)continue;
                float height=e.kind switch{1 or 6=>1.75f,4=>e.fauna.frame.localPosition.y+1.75f,5=>e.fauna.frame.localPosition.y+1.45f,_=>3.28f};
                var p=eye.WorldToScreenPoint(city.Surface(e.p)+Vector3.up*height);
                if(p.z<=0)continue;
                float x=p.x/scale,y=(Screen.height-p.y)/scale;
                if(y<97||y>590)continue;
                Bar(x-27,y,54,4,e.hp/e.life,rose);
                if(e.fracture>0)Bar(x-27,y+7,54,2,e.fracture/2.45f,aqua);
                if(locked==e)Gem(x,y-12,7,gold);
                if(markedFoe){
                    Argent.Mist(new Rect(x-64,y-55,128,44));
                    Label(e==stitcher?"Repair":"Courier",x-44,y-33,88,16,e==stitcher?gold:rose,false,TextAnchor.MiddleCenter);
                }
            }
            if(charge>0){
                // A pair of ticks converge on the same frame as the weapon flash.
                float cx=width*.5f, gap=Max(0,1-charge/.79f)*42;
                bool ready=InGoldWindow;
                if(ready)Stamp(halo,cx,468,61,Fade(amber,.53f));
                Box(cx-48,467,96,2,Fade(ink,.82f));
                Box(cx-48,467,48-gap,2,ready?amber:paper);
                Box(cx+gap,467,48-gap,2,ready?amber:paper);
                Gem(cx,468,ready?13:9,ink);
                Gem(cx,468,ready?10:6,ready?amber:dim);
                if(!ready)Gem(cx,468,4,ink);
            }
            if(!Initiation||pos.z>=-19)Heraldry();
            ResponseHud();
            if(GuildRun&&!Initiation&&!CampaignHeart&&run.cargo>0){
                Argent.Tile(new Rect(24,22,231,46),Argent.Pink,false);
                Argent.Icon("shard",new Rect(37,32,24,26),Argent.Pink);
                Label(run.cargo==1?"1 fragment at risk":$"{run.cargo} fragments at risk",69,45,172,18,paper,true);
            }
            if(awakeBoss){
                float x=width*.5f;
                PhaseTitle(x,ward?"Cut the two living tethers":boss.angry?"Vesper  ·  Second Pulse":"Vesper");
                Bar(x-213,63,426,6,boss.hp/boss.life,ward?purple:rose);
                Gem(x-218,66,12,Argent.Pink);Gem(x+218,66,12,Argent.Pink);
                if(boss.fracture>0&&!ward)Bar(x-213,74,426,3,boss.fracture/2.45f,aqua);
            }else if(guardian!=null){
                float center=width*.5f;
                PhaseTitle(center,guardian.room==1?"Glass Crown":"Costal Guard");
                Color tint=guardianOwner==guardian?gold:rose;
                Bar(center-158,64,316,5,guardian.hp/guardian.life,tint);
                if(guardian.fracture>0)Bar(center-158,73,316,2,guardian.fracture/2.45f,aqua);
            }else if(areaTime>0&&district>0&&!engaged){
                float total=district==4?1.3f:3;
                float a=SmoothStep(0,1,Min(areaTime,total-areaTime)*2.5f);
                float y=74+7*(1-a);
                PhaseBacking(width*.5f,areas[district],y,a);
                Center(areas[district],y,29,Fade(paper,a),true);
                GUI.color=Fade(Color.white,a);
                Argent.Rule(width/2-108,y+26,216,Argent.Blue);
                GUI.color=Color.white;
            }
            Guidance();
        }
        string Oath(){
            if(gardenChoice==2)return "Marked   ·   +50% Veil gain";
            return mercyReady?"Mender   ·   First pulse guarded":"Mender   ·   Oath fulfilled";
        }
        void ShowMap(){
            Box(0,0,width,720,Fade(ink,.96f));
            float mid=width*.34f, x=width*.672f, col=width-x-36, ux=Min(width*.0031f,5);
            const float uz=2.95f;
            float Z(float z)=>432-z*uz;
            float X(float v)=>mid+v*ux;
            Stamp(faceplate,mid,Z(35),Min(640,mid*1.8f),Fade(gold,.09f));
            Color stone=new Color32(58,46,78,255),wet=new Color32(28,67,81,255);
            void Road(float h,float z,float w,float d,bool lit=false){
                Box(X(h-w/2),Z(z+d/2),w*ux,d*uz,lit?wet:stone);
            }
            void Place(string name,float h,float z,float span,Color tint){
                float room=span*ux;
                Label(name,X(h)-room*.5f,Z(z),room,18,tint,false,TextAnchor.MiddleCenter);
            }
            void Pin(Vector3 p,bool done,Color tint){
                float a=X(p.x),b=Z(p.z);
                Gem(a,b,11,done?dim:tint);
                Gem(a,b,8,ink);
                if(!done)Gem(a,b,5,tint);
            }
            Road(0,21,9,170);Road(0,0,28,27);Road(0,0,67,8);
            Road(0,42,74,10);Road(0,108,34,33);
            for(int i=-1;i<=1;i+=2){
                Road(i*32,11,22,31);
                Road(i*32,29,9,27);
                Road(i*59,12,38,7);
                bool open=(run.outworks&(i<0?1:2))!=0;
                Road(i*78,12,25,25,open);
                Road(i*78,-28,7,62,open);
                Road(i*39,-56,78,7,open);
            }
            Road(0,-56,23,20,(run.outworks&4)!=0);
            if(!city.Closed(2)){
                Road(-10,32,20,4);Road(-15.5f,31,9,7);
                Gem(X(-16),Z(32),7,gardenChoice==0?purple:dim);
                Place("Garden",-17,40,22,purple);
            }
            for(int i=0;i<4;i++){
                if(!city.Closed(i))continue;
                var a=Cathedral.Seals[i];Box(X(a.x)-5*ux,Z(a.z)-2,10*ux,4,rose);
            }
            for(int i=0;i<5;i++)Pin(city.shrines[i].position,found[i],i==0?aqua:i==1?purple:gold);
            for(int i=0;i<3;i++)Pin(valves[i],(run.outworks&(1<<i))!=0,seaglass);
            Place("Black Heart",0,107,31,blush);
            Place(SpineBusy?"Patrol":"Spine",15,71,20,SpineBusy?blush:dim);
            Place(run.fork==0?"Crossing":run.fork==1?"Shelter":"Conduit",18,51,31,run.fork==0?gold:run.fork==1?seaglass:blush);
            Place("Orchard",-32,6,22,aqua);Place("Lung",32,6,22,purple);
            Place("Nave",0,0,26,paper);
            Place("Starwell",-78,31,30,seaglass);Place("Bellows",78,31,30,seaglass);
            Place("Hanging Aqueduct",0,-76,57,seaglass);
            var pin=new Vector2(X(pos.x),Z(pos.z));
            Stamp(halo,pin.x,pin.y,61,Fade(aqua,.55f+.15f*Sin(Time.unscaledTime*4)));
            var old=GUI.matrix;
            GUIUtility.RotateAroundPivot(yaw,pin);
            Gem(pin.x,pin.y,13,ink);
            Gem(pin.x,pin.y,10,paper);
            Gem(pin.x,pin.y-14,5,paper);
            GUI.matrix=old;
            Box(x-30,66,1,580,Fade(dim,.22f));
            Label("Veymar",x,94,col,38,paper,true);
            Label(district==0?"The Hollow Nave":areas[district],x,167,col,21,gold,true);
            Label(Task(),x,202,col,20,paper);
            void KeyToMap(int row,Color tint,string title){
                Gem(x+7,285+row*36,8,tint);
                Label(title,x+32,285+row*36,col-32,19,tint);
            }
            KeyToMap(0,paper,"You");
            KeyToMap(1,blush,"Sealed passage");
            KeyToMap(2,aqua,found[0]?"Phantom claimed":"Phantom shrine");
            KeyToMap(3,purple,found[1]?"Gravity claimed":"Gravity shrine");
            KeyToMap(4,gold,"Memories    "+Names+" / 3");
            KeyToMap(5,seaglass,(run.outworks&4)!=0?"Lightning bound":"Outer valves    "+((run.outworks&1)+((run.outworks>>1)&1))+" / 2");
            if(gardenChoice!=0)Label(Oath(),x,521,col,18,gardenChoice==2?blush:aqua);
            if(CanReturn)Label("Return power at the crossing",x,554,col,18,seaglass);
            if(Command(Key("Tab","View"),"Return",x,616,Min(col,240),false,gold))SetPage(Page.Run);
        }
        void OnGUI(){
            if(eye==null||serif==null||sans==null||Transferring)return;
            if(small==null){
                small=new GUIStyle(GUI.skin.label){font=sans,clipping=TextClipping.Overflow,wordWrap=false,padding=new RectOffset()};
                small.normal.textColor=Color.white;display=new GUIStyle(small){font=serif};
            }
            scale=Min(Max(1,Screen.height)/720f,Max(1,Screen.width)/960f);
            width=Screen.width/scale;
            var saved=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float x=width*.083f;
            var current=page;
            if(current!=Page.Run&&current!=Page.Dead){
                float fade=SmoothStep(0,1,elapsed/.24f);
                GUI.matrix*=Matrix4x4.Translate(new Vector3(0,6*(1-fade),0));
            }
            if(travel && travel.Error.Length>0 && profile.run==null){
                Box(0,0,width,720,ink);
                if(Command(Key("Enter","A"),"Retry return",width/2-140,380,280,true,gold))ReturnHome();
            }
            else if(page==Page.Decision)DrawDecision();
            else if(page==Page.Arrival)DrawEntry();
            else if(page==Page.Title)DrawFrontPage();
            else if(page==Page.Run)ShowHUD();
            else if(page==Page.Map){if(GuildRun)DrawRoute();else ShowMap();}
            else if(page==Page.Triage)DrawTreatment();
            else if(page==Page.Evolve)DrawEvolution();
            else if(page==Page.Draft)DrawDraft();
            else if(page==Page.Fork)DrawFork();
            else if(page==Page.Pause)DrawRest();
            else if(page==Page.Dead)DrawReconstruction();
            else if(page==Page.Choice)DrawLastChoice(x);
            else if(page==Page.End)DrawCoda();
            if(current!=Page.Run&&current!=Page.Dead&&elapsed<.24f){
                GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
                float weight=current==Page.Pause||current==Page.Map?.44f:1;
                Box(0,0,width,720,Fade(ink,weight*(1-SmoothStep(0,1,elapsed/.24f))));
            }
            if(travel && travel.Error.Length>0)Center(travel.Error,45,20,gold);
            GUI.matrix=saved;
        }
    }
}
