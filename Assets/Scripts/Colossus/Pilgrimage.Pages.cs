using UnityEngine;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        bool HasArchive=>profile!=null&&(profile.deaths>0||profile.memories!=0||profile.learned!=0||profile.endings!=0||profile.discoveries!=0);
        internal static string VowName(int vow)=>vow switch{1=>"Blood Price",2=>"Famine",3=>"Blood Price + Famine",_=>"None"};
        internal static string VowTerms(int vow)=>vow switch{
            1=>"Begin with one notch of corruption.",
            2=>"No healing from rooms, relics or shelter.",
            3=>"One notch. No room, relic or shelter healing.",
            _=>""
        };
        void DrawFrontPage()
        {
            if(showArchive){DrawArchive();return;}
            Shade();
            float x=width*.083f,w=Min(334,width*.35f);
            // Keep the original title mark and give the entire right side to
            // the landscape. All secondary information lives in the archive.
            float logo=Min(541,width*.466f);
            GUI.DrawTexture(new Rect(x-logo*.117f,174-logo/3,logo,logo*2/3),archive.title,ScaleMode.ScaleToFit);
            float y=338+SmoothStep(16,0,elapsed*2);
            if(replaceRun){
                Label("Start over?",x,y-29,403,30,paper,true);
                Label("Keep your memories and learned powers.",x,y+12,406,20,dim);
                Label("Lose this route, its relics and wave powers.",x,y+37,406,20,dim);
                if(Command(Key("Esc","B"),"Keep save",x,y+105,w,true,gold))replaceRun=false;
                if(Command(Key("Enter","A"),"New expedition",x,y+165,w,false,blush)){replaceRun=false;Begin(false);}
            }else{
                bool resume=HasSave;
                var saved=profile.run;
                if(saved!=null){
                    string refuge=saved.checkpoint switch{
                        1=>"Orchard of Glass",2=>"Red Lung",3=>"Upper Crossing",
                        4=>"Spinal Walk",5=>"Black Heart",_=>"Hollow Nave"
                    };
                    Label("Last refuge     /     "+refuge,x,y-52,w,19,gold);
                }else if(!HasArchive)Label("A city sleeps on a dying god.",x,y-52,w,21,gold);
                else if(profile.endings==0)Label("The cradle remembers.",x,y-52,w,21,gold);
                if(Command(Key("Enter","A"),resume?"Continue":"Begin expedition",x,y,w,true,gold))Begin(resume);
                if(resume&&Command(Key("N","X"),"New expedition",x,y+=58,w,false,gold))replaceRun=true;
                if(profile.endings>0){
                    if(Command(Key("V","Y"),"Vow    /    "+VowName(ActiveVow),x,y+=58,w,false,aqua))CycleVow();
                    if(ActiveVow!=0)Label(VowTerms(ActiveVow),x,y+=42,w,17,aqua);
                }
                if(HasArchive&&Command(Key("Tab","View"),"Archive",x,y+=58,w,false,gold))showArchive=true;
                if(Command(Key("Esc","B"),"Quit",x,y+58,w,false,dim))Quit();
            }
            SaveMessage(687);
        }

        void DrawArchive()
        {
            Box(0,0,width,720,Fade(ink,.96f));
            float l=width*.5f-Min(475,width*.438f),r=width*.5f+62;
            float col=width*.5f-l-58;
            Argent.Panel(new Rect(l-32,29,width-2*l+64,664),Argent.Blue);
            Argent.Icon("eye",new Rect(l,63,39,39),aqua);
            Label("Archive",l+53,81,343,38,paper,true);
            Label("Memories",l,149,col,24,gold,true);
            Label("Recover them to unlock new relics.",l,181,col,18,dim);
            Argent.Rule(l,115,width-2*l,Argent.Blue);
            for(int j=0;j<3;j++){
                int id=j==0?64:j==1?128:32;
                int flag=1<<j;
                bool foundMemory=(profile.memories&flag)!=0;
                bool unlocked=(EligibleRelics&id)!=0;
                float y=237+j*98;
                Medal(l+32,y,foundMemory?id:0,69,foundMemory?SigilColor(id):Fade(dim,.42f),.4f);
                Label(foundMemory?j==0?"Roots":j==1?"Iron":"Touch":"Lost memory",l+85,y-14,col-85,21,foundMemory?paper:dim,true);
                string info=unlocked?SigilName(id)+" added to the relic pool":
                    foundMemory?j==0?"Learn Phantom to unlock Borrowed Edge":"Learn Gravity to unlock Heartwire":
                    j==0?"Search west of the Orchard":j==1?"Search east of the Lung":"Search behind the cradle";
                Label(info,l+85,y+16,col-85,18,dim);
            }
            Label("Endings",r,166,col,24,gold,true);
            for(int i=0;i<=1;i++){
                bool cleared=(profile.endings&(1<<i))!=0;
                Gem(r+9,221+i*39,11,cleared?gold:dim);
                if(!cleared)Gem(r+9,221+i*39,8,ink);
                Label(cleared?i==0?"Save Veymar":"Carry the City":"Undiscovered",r+34,221+i*39,col-34,22,cleared?paper:dim);
            }
            if(profile.endings>0){
                Label("Vows fulfilled",r,327,col,24,gold,true);
                for(int i=0;i<3;i++){
                    bool cleared=(profile.vowsWon&(1<<i))!=0;
                    Gem(r+9,377+i*39,11,cleared?aqua:dim);
                    if(!cleared)Gem(r+9,377+i*39,8,ink);
                    Label(i==2&&profile.vowsWon==0?"Fulfil a vow to unlock":VowName(i+1),r+34,377+i*39,col-34,21,cleared?paper:dim);
                }
            }
            Box(l,521,width-2*l,1,Fade(gold,.25f));
            Label(profile.deaths+" deaths     /     "+profile.clears+" victories",l,564,col,19,dim);
            if(profile.lastBuild!=0){
                Label("Last victory",r,564,132,19,gold);
                float iconX=r+138;
                for(int id=1;id<=128;id<<=1)if((profile.lastBuild&id)!=0){
                    Sigil(iconX,564,id,.85f,SigilColor(id));iconX+=43;
                }
            }
            if(Command(Key("Esc","B"),"Return",l,637,235,false,gold))showArchive=false;
        }
        void DrawLastChoice(float x)
        {
            Shade();
            float w=Min(420,width*.413f);
            Argent.Panel(new Rect(x-32,90,w+64,540),Argent.Violet);
            Argent.Icon("heart",new Rect(x,140,52,52),Argent.Pink);
            Label("One beat left",x+67,165,w-67,38,paper,true);
            Label("The city still needs a heart.",x,223,w,22,paper);
            Argent.Rule(x,265,w,Argent.Violet);
            if(Command(Key("E","Y"),"Save Veymar",x,324,w,false,aqua)&&elapsed>.35f)End(true);
            Label("Give your last spark to wake him.",x,385,w,20,paper);
            if(Command(Key("X","B"),"Carry the City",x,460,w,false,Argent.Pink)&&elapsed>.35f)End(false);
            Label("Let him rest. Bear the city in his place.",x,519,w,20,paper);
            if(CampaignHeart){
                Label("This choice concludes the campaign.",x,582,w,18,dim);
                SaveMessage(660);
            }
        }
        void DrawCoda()
        {
            float f=SmoothStep(0,1,elapsed*1.55f);
            var old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(new Vector3(width*.5f,720),Quaternion.Euler(0,0,-90),Vector3.one);
            GUI.DrawTexture(new Rect(0,-width*.5f,474,width),curtain);
            GUI.matrix=old;
            float mid=width*.5f;
            Argent.Rule(mid-144,417,288,Fade(Argent.Violet,f));
            Argent.Jewel(mid,417,26,Fade(spare?Argent.Blue:Argent.Pink,f));
            Center(spare?"The gift":"The bearer",466+12*(1-f),42,Fade(paper,f),true);
            string closing=spare?"Your axes fall silent. Beneath the city, a great heart beats again.":
                "Veymar sleeps. You feel every window light beneath your skin.";
            Center(closing,521,22,Fade(paper,f));
            // Expeditions reset life and local shrine flags. The coda reads
            // discoveries from the order's archive without granting extra HP.
            bool remembersAll=CampaignHeart?profile.memories==7:Names==3;
            string echo=gardenChoice switch{
                1=>"A red hand waves from the Garden.",
                2=>"In the Garden, a pair of hands keeps searching.",
                3=>"Above the Garden, one lamp shines again.",
                _=>run.corruption==4?"In the last dark house, someone strikes a match.":
                    remembersAll?"A forest. A shield. A hand on iron. The city remembers.":"Somewhere above, a child takes a breath."
            };
            Center(echo,556,20,Fade(dim,SmoothStep(0,1,elapsed-.35f)));
            if(elapsed>=1&&Command(Key("Enter","A"),travel?"Return to the Nave":"Return to title",mid-155,638,310,true,aqua))Restart();
            SaveMessage(694);
        }
    }
}
