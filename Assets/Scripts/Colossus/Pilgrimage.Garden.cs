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
            garden.Tick(pos,clock,gardenChoice);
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
            if(gardenChoice!=0)guide=1;
            float t=SmoothStep(0,1,guide);
            var red=Lerp(At(-2.5f,32),At(-14.52f,31.09f),t);
            red.z+=.26f*Sin(clock*3);
            mender.transform.position=city.Surface(red);
            mender.transform.forward=guide<1?left:(sickbed-red).normalized;
            mender.Pose(guide>0&&guide<1?.9f:0,-1,0,0,0,0,false);
            float healed=gardenChoice==1?SmoothStep(0,1,clock-decidedAt):0;
            float life=gardenChoice==2?.63f:.575f*(1-healed);
            patient.Pose(0,-1,0,0,0,life,false);
            var wound=sickbed+up*(1.42f+healed*.85f)+right*.78f;
            if(gardenChoice!=2 && guide>=1){
                fx.Strand(red+up*.82f,wound,gardenChoice==1?aquaGlow:amber,clock);
                fx.Ring(wound,.38f+.13f*Sin(clock*5),.033f,gardenChoice==1?aquaGlow:veil);
            }
            if(gardenChoice==0&&guide>0&&pos.z<37){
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
            if(gardenChoice!=0||Distance(pos,sickbed)>5.35f)return false;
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
            if(page!=Page.Triage||elapsed<.36f||choice==2&&run.corruption>=2)return;
            SetPage(Page.Run);pan=zero;hint="";
            if(choice==0){Say("The mender takes up its work again.");return;}
            gardenChoice=choice;decidedAt=clock;
            mercyReady=choice==1;
            var p=sickbed+up;
            if(mercyReady){
                hp=Max(1,hp-20);music.Cue("secret");
                Say("A stitch of light circles your wrist. It will catch the first heart pulse.",5);
            }else{
                gauge=100;run.corruption++;run.latestAwakened=0;music.Cue("phantom");
                Say("The blood knows your name. The Veil fills faster. Vesper quickens.",5);
            }
            fx.Wave(p,5,mercyReady?aquaGlow:veil,.66f,.19f,inward:!mercyReady);
            fx.Spray(p,mercyReady?aquaGlow:veil,55);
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
            float x=width*.064f;
            Label("F O R G O T T E N    G A R D E N",x,124,540,17,gold);
            Label("A stitch in the dark",x,183,625,40,paper,true);
            Label("The red creatures are Veymar’s immune system.",x,250,635,23,paper);
            Label("You saw enemies. They saw an open wound.",x,284,635,22,dim);
            if(Button(Key("E","Y")+"     Give life",x,366,296))Decide(1);
            Label("Give up to 20 life. The mender shields you from Vesper’s first pulse.",x,409,690,19,gold);
            if(run.corruption>=2)Label("Corruption full",x,466,296,23,rose,true);
            else if(Button(Key("X","B")+"     Absorb the wound",x,466,296))Decide(2);
            Label(run.corruption>=2?run.returned?"The city cannot spare another light.":"Return power at the upper crossing to make room.":"Gain one notch, full Veil and 50% faster Veil gain. Defenses quicken.",x,509,690,19,purple);
            if(Button(Key("ESC","A")+"     Leave it be",x,582,296))Decide(0);
        }
    }
}
