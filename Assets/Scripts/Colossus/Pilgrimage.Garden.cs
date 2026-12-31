using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        Garden garden;
        BodyRig patient,mender;
        int gardenChoice; // 0 can still walk away, 1 mended, 2 drained, 3 gift returned
        // Show the keeper's response while its gift is still unsecured. Combat
        // continues to read gardenChoice, which only changes on a new deployment.
        int FieldTreatment => CampaignCrossing ? run.garden : gardenChoice;
        bool mercyReady,gardenSeen,justAnswered;
        float guide,decidedAt=-10;
        static readonly Vector3 sickbed=At(-16.6f,32);
        static readonly Color aquaGlow=Masonry.Ink("62FFDA",true);
        bool InGarden=>pos.x< -5&&pos.x> -20.1f&&pos.z>27.6f&&pos.z<34.6f;
        void InitGarden(){
            city.OpenGarden();
            garden=new Garden(city,lit,unlit);
            patient=Actor(2,sickbed);
            patient.name="Keeper of the last seed";
            patient.transform.rotation=Quaternion.Euler(0,79,0);
            patient.transform.localScale=one*1.28f;
            mender=Actor(1,At(-2,32));
            mender.name="Marrow mender";
            mender.transform.localScale=one*.77f;
        }
        void GardenLife(float dt){
            int choice=FieldTreatment;
            garden.Tick(pos,clock,choice);
            if(page==Page.Title||pos.z<11||pos.z>54||pos.x>14||pos.x< -26){
                if(patient.gameObject.activeSelf)patient.gameObject.SetActive(false);
                if(mender.gameObject.activeSelf)mender.gameObject.SetActive(false);
                return;
            }
            if(!patient.gameObject.activeSelf)patient.gameObject.SetActive(true);
            if(!mender.gameObject.activeSelf)mender.gameObject.SetActive(true);
            if(!city.Closed(2)&&pos.z<36&&pos.z>24&&Abs(pos.x)<9)guide=Max(guide,.001f);
            if(guide>0)guide=Min(1,guide+dt*.55f);
            if(page==Page.Triage)guide=1;
            if(choice!=0)guide=1;
            float t=SmoothStep(0,1,guide);
            var red=Lerp(At(-2.5f,32),At(-14.52f,31.09f),t);
            red.z+=.26f*Sin(clock*3);
            mender.transform.position=city.Surface(red);
            mender.transform.forward=guide<1?left:(sickbed-red).normalized;
            mender.Pose(guide>0&&guide<1?.9f:0,-1,0,0,0,0,false);
            float healed=choice==1?SmoothStep(0,1,clock-decidedAt):0;
            float life=choice==2?.63f:.575f*(1-healed);
            patient.Pose(0,-1,0,0,0,life,false);
            var wound=sickbed+up*(1.42f+healed*.85f)+right*.78f;
            if(choice!=2 && guide>=1){
                fx.Strand(red+up*.82f,wound,choice==1?aquaGlow:amber,clock);
                fx.Ring(wound,.38f+.13f*Sin(clock*5),.033f,choice==1?aquaGlow:veil);
            }
            if(choice==0&&guide>0&&pos.z<37){
                for(int i=0;i<12;i++){
                    float x=-3-Repeat(clock*1.8f+i,11);
                    fx.Ring(At(x,32+.2f*Cos(x*2))+up*.16f,.052f,.032f,amber);
                }
            }
        }
        bool TendGarden(Intent input){
            if(!InGarden)return false;
            if(!gardenSeen&&pos.x< -9){
                gardenSeen=true;
                Say("Each time the wound opens, the little red hands stitch it closed.",5);
            }
            if(FieldTreatment!=0||Distance(pos,sickbed)>5.35f)return false;
            hint=Interact("Listen to the wounded keeper");
            if(engaged){hint="The keeper flinches. Draw the sentries away.";return false;}
            if(!input.use||justAnswered)return false;
            SetPage(Page.Triage);locked=null;swing=-1;buffer=charge=0;music.Cue("interact");
            return true;
        }
        void GardenView(){
            var focus=city.Surface(sickbed);
            eye.transform.position=focus+new Vector3(7.85f,4.2f,1.74f);
            eye.transform.LookAt(focus+new Vector3(1.15f,1.54f,-1.68f));
        }
        void Decide(int choice){
            if(page!=Page.Triage||elapsed<.36f||choice==2&&run.corruption>=4)return;
            SetPage(Page.Run);pan=zero;hint="";
            if(choice==0){Say("The mender takes up its work again.");return;}
            decidedAt=clock;
            var p=sickbed+up;
            if(CampaignCrossing){
                run.garden=choice;
                run.shieldSpent=false;
                if(choice==1)hp=Max(1,hp-20);
                music.Cue(choice==1?"secret":"phantom");
                Say(choice==1?"Return safely to shield the order against the first heart pulse.":
                    "Carry the gift home. The order must choose whether to bind it.",5);
            }else if(choice==1){
                gardenChoice=choice;mercyReady=true;
                hp=Max(1,hp-20);music.Cue("secret");
                Say("A stitch of light circles your wrist. It will catch the first heart pulse.",5);
            }else{
                gardenChoice=choice;mercyReady=false;
                gauge=100;run.corruption++;run.latestAwakened=0;music.Cue("phantom");
                Say("The blood knows your name. The Veil fills faster. Vesper quickens.",5);
            }
            fx.Wave(p,5,choice==1?aquaGlow:veil,.66f,.19f,inward:choice!=1);
            fx.Spray(p,choice==1?aquaGlow:veil,55);
            Camp(checkpointIndex);
        }
        void ChooseTreatment(Gamepad gp,bool back){
            if(elapsed<.36f)return;
            if(back||gp!=null&&gp.buttonSouth.wasPressedThisFrame)Decide(0);
            else if(Input.GetKeyDown(KeyCode.E)||gp!=null&&gp.buttonNorth.wasPressedThisFrame)Decide(1);
            else if(Input.GetKeyDown(KeyCode.X)||gp!=null&&gp.buttonEast.wasPressedThisFrame)Decide(2);
        }
        void DrawTreatment(){
            Shade();
            float x=width*.063f, w=Min(452,width*.445f);
            Argent.Panel(new Rect(x-32,56,w+64,610),Argent.Violet);
            Argent.Icon("heart",new Rect(x,95,49,49),Argent.Pink);
            Label("The last mender",x+66,119,w-66,33,paper,true);
            Label("It was trying to close the wound.",x,176,w,21,dim);
            Argent.Rule(x,213,w,Argent.Violet);

            int cost=CeilToInt(Clamp(hp-1,0,20));
            Label($"Your life    {CeilToInt(hp)} HP now    /    {CeilToInt(Max(1,hp-20))} HP left",x,255,w,19,Argent.Blue,true);
            if(Command(Key("E","Y"),"Give "+cost+" HP",x,305,w,false,aqua))Decide(1);
            Label(CampaignCrossing?"Return alive to block the first Heart pulse.":
                "Block the first Heart pulse.",x,360,w,20,paper);

            bool full=run.corruption>=4;
            if(full){
                Argent.Icon("lock",new Rect(x,404,30,30),dim);
                Label("Corruption full",x+41,419,w-41,22,dim,true);
            }else if(Command(Key("X","B"),CampaignCrossing?"Carry the gift home":"Absorb   +1 corruption",x,420,w,false,Argent.Pink))Decide(2);
            Label(full?"You cannot accept another gift.":
                CampaignCrossing?"At home, choose whether to gain Veil 50% faster.":
                "Fill your Veil. Gain it 50% faster.",x,471,w,19,paper);
            if(!full)Label(CampaignCrossing?"Accepting costs 1 corruption and this visit's circuit.":"Enemies and the Heart quicken.",x,502,w,18,Argent.Pink);
            if(Command(Key("Esc","A"),"Walk away",x,586,w,false,dim))Decide(0);
        }
    }
}
