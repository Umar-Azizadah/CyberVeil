using UnityEngine;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Run only after the final enemy, projectile, damage and interaction steps.
        void CheckObjective()
        {
            if (!SafeClear || run.pending || run.evolving || hp <= 0 ||
                GuildZone is 1 or 2 && (!found[WingZone-1] || city.Closed(WingZone-1)) ||
                CampaignCrossing && !BonusFight && (Abs(pos.x)>=5 || pos.z<48.65f)) return;
            SetPage(Page.Decision);
            CreditObjective();
        }

        bool CreditObjective()
        {
            if (run.phase == ExpeditionPhase.Decision) return true;
            WriteSnapshot(CampaignRun ? checkpointIndex : GuildZone);
            if (!store.TryClear(ref profile,run.id,run.depth))
            {
                saveNotice = "Could not record the clear. Confirm to retry.";
                return false;
            }
            run = profile.run;
            saveNotice = "";
            saveFailed = false;
            music.Cue("secret");
            return true;
        }

        bool CanPress => run.depth == 1 && (!CampaignRun || GuildZone is 1 or 2 or 3);

        void Decide(bool further)
        {
            if (page != Page.Decision || elapsed < .35f || Transferring) return;
            if (profile.run == null) { ReturnHome(); return; }
            if (run.phase != ExpeditionPhase.Decision) { CreditObjective(); return; }
            if (further)
            {
                if (!CanPress) return;
                if (store.TryContinue(ref profile,run.id))
                {
                    run = profile.run;
                    SetPage(Page.Run);
                    PrepareFight(true);
                    return;
                }
            }
            else if (ResolveGuild(ExpeditionOutcome.Extract))
            {
                ReturnHome();
                return;
            }
            saveNotice = store.Notice;
        }

        void BuildSummary(float left,float y,float w)
        {
            Label($"Life   {CeilToInt(hp)} / {MaxHealth}       Veil   {RoundToInt(gauge)}%       Corruption   {run.corruption} / 4",
                left,y,w,21,paper);
            string progress = run.depth==2 && (EliteHunt || volley==GuildRanks || WaveWon(GuildZone)) ?
                    "Final build" : $"XP   {Min(run.experience,NextLevel)} / {NextLevel}";
            Label($"Evolution   {GrowthLevel}       {progress}       Wave kills   {run.hiveKills}",left,y+33,w,18,dim);
            float slotWidth = w / 2;
            int n = 0;
            for (int id=1; id<=128; id*=2)
            {
                if ((run.relics&id)==0) continue;
                float x = left + n++ * slotWidth;
                Color tint = SigilColor(id);
                Medal(x+22,y+94,id,53,tint,.6f);
                Label(SigilName(id),x+57,y+83,slotWidth-65,19,tint,true);
                Label((run.awakened&id)!=0?"Awakened":"Bound",x+57,y+110,slotWidth-65,17,dim);
            }
            string ranks = "";
            for (int i=0; i<links.Length; i++)
                if (Rank(i)>0) ranks += evolutions[i]+" "+Rank(i)+"      ";
            Label(ranks,left,y+146,w,19,gold);
        }

        string Forecast()
        {
            bool hunt = run.destination == GuildDestination.Hunt;
            int Count(int rank) => ExpeditionStore.PackSize(WingZone,hunt,rank,run.corruption);
            string threat = hunt ? $"Elite Crown and {Count(1)} escorts. Break its charge or face a second pass." :
                WingZone == 2 ? $"Waves of {Count(1)} and {Count(2)} plus keepers. Shields, bats and furnace vents." :
                $"Waves of {Count(1)} and {Count(2)} plus keepers. Leapers and the Glass Crown.";
            return threat;
        }

        // The portal, field map and extraction prompt share the spawner's
        // variant and pressure count. There is one optional rank per risk.
        internal static string BonusForecast(int zone, int variant, int corruption)
        {
            int count = ExpeditionStore.PackSize(zone,zone==1,1,corruption);
            if (zone==1)
                return $"Glass Crown + {count} escorts. " + (variant==0 ? "Leaper flank." : "Ranged cover.");
            if (zone==3)
                return $"Two guards + {count}. " + (variant==0 ? "Twin leapers." : "Twin bats.");
            return $"{count} attackers. " + (variant==0 ? "Two shields and vents." : "Early vent. Fast biters.");
        }

        string CampaignForecast()
        {
            if (CampaignHeart) return profile.campaign.Living==1 ?
                "No extraction. If Vesper wins, the campaign ends." :
                "No extraction. A surviving knight can retry Vesper at full HP.";
            if (CampaignSpine) return $"Blink through the pressure front. Patrol and three waves of {GuildPackSize(1)}.";
            if (BonusFight) return BonusForecast(GuildZone,run.variant,run.corruption);
            bool second = profile.campaign.stage==2;
            string formation = GuildZone switch {
                1 => second ? "Guards, shields and leapers." : "Two guards and leapers.",
                2 => second ? "Costal Guard, leapers and vents." : "Costal Guard, shields and vents.",
                3 => "Two guards, bats and shields.",
                _ => "Nave sentries."
            };
            return $"{formation} Waves of {GuildPackSize(1)} and {GuildPackSize(2)}.";
        }

        // Keep loss, payout and health visible together when choosing whether
        // to risk a proof. The optional payout includes the unbanked reward.
        string Prize => GuildZone switch {
            0 => "Unlock the Armory and choose your first wing.",
            1 => "Keep Phantom for every knight.",
            2 => "Keep Gravity for every knight.",
            3 when run.garden==1 => "Guard the first Heart pulse.",
            3 when run.garden==2 => "Decide the keeper's gift at home.",
            3 => "Open the way to the Spine.",
            _ => "Visit the Armory once more before Vesper."
        };

        void FieldStat(string icon,string value,float x,float y,float w,Color tint)
        {
            Argent.Icon(icon,new Rect(x,y-14,28,28),tint);
            Label(value,x+35,y,w-37,19,paper,true);
        }

        void FieldCondition(float x,float y,float w)
        {
            var c=profile.campaign;
            FieldStat("knight",c.knights[c.selected].Role,x,y,w*.23f,paper);
            FieldStat("heart",$"{CeilToInt(hp)} / {MaxHealth} HP",x+w*.23f,y,w*.25f,Argent.Red);
            FieldStat("bolt",$"Veil {RoundToInt(gauge)}%",x+w*.48f,y,w*.23f,Argent.Blue);
            FieldStat("shard",$"Corruption {run.corruption} / 4",x+w*.71f,y,w*.29f,Argent.Pink);
        }

        void DrawCampaignOffer()
        {
            var c=profile.campaign;
            string place=GuildZone==0?"Nave assault":WingName;
            float mid=width*.5f;
            if(run.phase!=ExpeditionPhase.Decision){
                Argent.Panel(new Rect(mid-323,208,646,304),Argent.Red);
                Center("Save interrupted",274,33,paper,true);
                Center(saveNotice,344,21,Argent.Red);
                if(Command(Key("Enter","A"),"Retry save",mid-135,432,270,true,aqua))CreditObjective();
                return;
            }
            if(!CanPress){
                Argent.Panel(new Rect(mid-353,119,706,482),Argent.Blue);
                Argent.Icon("shard",new Rect(mid-27,148,54,54),Argent.Blue);
                Center(place+" cleared",232,34,paper,true);
                Center($"+{run.cargo} fragments",301,43,Argent.Blue,true);
                Center($"Treasury after return    {c.cash+run.cargo}",346,20,dim);
                Argent.Rule(mid-252,382,504,Argent.Blue);
                Center(Prize,420,22,paper);
                string next=CampaignCrossing?"First reroll free at your next Armory visit.":
                    GuildZone is 1 or 2 ? c.stage==2?"You can now buy a third relic slot.":"The other wing opens next." :
                    CampaignSpine?"Each knight enters the Black Heart at full HP." :
                    c.Living>1?"A different knight can deploy at full HP.":"Use five fragments to hire a reserve.";
                if(next.Length>0) Center(next,454,19,Argent.Violet);
                if(Command(Key("Enter","A"),"Return to the Hollow Nave",mid-180,526,360,true,aqua))Decide(false);
            }else{
                float span=Min(960,width-42),l=mid-span*.5f+36,w=span-72;
                Argent.Panel(new Rect(l-36,65,span,590),Argent.Blue);
                Center(place+" cleared",119,23,Argent.Blue,true);
                Center("Return or press on?",170,40,paper,true);
                FieldCondition(l+15,236,w-30);
                float side=(w-20)/2,other=mid+10;
                int extra=GuildZone==1?4:3;
                Argent.Tile(new Rect(l,279,side,259),Argent.Blue,false);
                Argent.Tile(new Rect(other,279,side,259),Argent.Pink,false);
                void Option(float x,bool safe)
                {
                    var tint=safe?Argent.Blue:Argent.Pink;
                    x+=22;
                    float wide=side-44;
                    Argent.Icon(safe?"shield":"axe",new Rect(x,304,31,31),tint);
                    Label(safe?"Secure now":$"Win one fight    +{extra} bonus",x+43,319,wide-43,21,tint,true);
                    Label(safe?$"{run.cargo} fragments":$"{run.cargo+extra} fragments total",x,366,wide,31,paper,true);
                    Label(safe?Prize:BonusForecast(GuildZone,run.variant,run.corruption),x,407,wide,19,paper);
                    Label(safe?"Skip the bonus. Restock the Armory.":
                        CampaignCrossing?"Also earn a free Armory reroll.":"Keep current HP and cooldowns.",x,439,wide,18,dim);
                    if(Command(safe?Key("Enter","A"):"X",safe?"Return to the Nave":"Press on",x,490,wide,safe,tint))
                        Decide(!safe);
                }
                Option(l,true);
                Option(other,false);
                string risk=CampaignCrossing?"crossing progress":(GuildZone==1?"Phantom":"Gravity");
                Center(c.Living==1?"Last knight. Death ends the campaign.":
                    $"Death costs this knight, {run.cargo} fragments and {risk}.",580,21,Argent.Red,true);
                Center(CampaignCrossing?(run.garden==0?"Pressing on keeps your HP and cooldowns.":
                    "Press on with your current HP and cooldowns. Death also loses the keeper's gift."):
                    c.Living==1?"Returning saves the knight and makes this power permanent.":"Survivors keep all purchases and banked fragments.",614,18,dim);
            }
            if(saveNotice.Length>0)Center(saveNotice,683,19,Argent.Red);
        }

        void DrawDecision()
        {
            Box(0,0,width,720,Fade(ink,.76f));
            if (CampaignRun) { DrawCampaignOffer(); return; }
            float l = width/2-355;
            bool cap = run.depth==2;
            Argent.Panel(new Rect(l-38,44,786,627),aqua);
            Center(CampaignSpine?"The Spinal Walk falls silent":CampaignCrossing?"Shelter at the crossing":
                EliteHunt?"The Crown has fallen":GuildZone>0?"The wing falls silent":"The Nave falls silent",109,37,paper,true);
            Center("V E Y M A R     /     "+(cap?"0 2":"0 1")+"     /     R E S P O N S E    B R O K E N",68,16,gold);
            if (run.phase!=ExpeditionPhase.Decision)
            {
                Center(saveNotice,345,22,rose);
                if(Command(Key("Enter","A"),"Retry save",width/2-135,438,270,true,gold))CreditObjective();
                return;
            }
            int bank = profile.secured;
            Center($"{run.cargo} fragments at risk       /       {bank} secured at home",165,23,gold);
            Box(l,199,710,1,Fade(dim,.32f));
            BuildSummary(l,230,710);
            Box(l,407,710,1,Fade(dim,.32f));
            if (!cap)
            {
                Label(WingName,l,439,385,23,WingColor,true);
                Label($"Higher threat    /    +{ExpeditionStore.WingReward(run.destination)} fragments",l+385,439,325,21,gold,false,TextAnchor.MiddleRight);
                Label(Forecast(),l,477,710,20,paper);
                string risk = run.corruption switch {
                    0 or 2 => "Awakening adds one foe per wave.",
                    1 => "Awakening enables enemy repairs.",
                    _ => "Watch for guardian aftershocks."
                };
                Label(risk+" Fall here and lose all unsecured fragments.",l,512,710,18,dim);
                if (Command("X","Explore further",l+379,590,331,false,WingColor)) { Decide(true); return; }
            }
            else
            {
                Center((EliteHunt?"Orchard hunt":WingName)+"    /    Cleared",459,24,WingColor,true);
                string power = WingZone==2 ? "Gravity" : "Phantom";
                Center($"Return to bank both rewards. {power} stays with your knight.",505,21,paper);
            }
            if (Command(Key("Enter","A"),"Return to the Hollow Nave",cap?width/2-180:l,590,360,true,gold))
                Decide(false);
            Center(saveNotice.Length>0?saveNotice:$"Returning secures {run.cargo} fragments and ends this expedition.",642,18,dim);
        }

        void DrawRoute()
        {
            Box(0,0,width,720,Fade(ink,.82f));
            if (CampaignRun)
            {
                var c=profile.campaign;
                float span=Min(980,width-40),left=(width-span)*.5f+42,w=span-84,cell=w/6;
                Argent.Panel(new Rect(left-42,38,span,644),Argent.Blue);
                bool orchardFirst=c.wing!=2;
                for(int i=0;i<6;i++){
                    string name=i switch{
                        0=>"Nave",1 or 2=>(i==1)==orchardFirst?"Orchard":"Lung",
                        3=>"Crossing",4=>"Spine",_=>"Heart"
                    };
                    bool current=i==c.stage;
                    float x=left+(i+.5f)*cell;
                    var tint=current?Argent.Blue:i<c.stage?paper:dim;
                    if(i<5)Argent.Rule(x+21,97,cell-42,i<c.stage?Argent.Blue:Fade(dim,.46f));
                    if(current)Argent.Jewel(x,97,28,tint);
                    else Argent.Icon(i<c.stage?"check":"lock",new Rect(x-12,85,24,24),tint);
                    Label(name,x-cell*.49f,133,cell*.98f,18,tint,current,TextAnchor.MiddleCenter);
                }
                Center(GuildZone==0?"Nave assault":WingName,193,35,paper,true);
                Center(Task(),240,23,Argent.Blue,true);
                string forecast=CampaignHeart&&finished?"Vesper has fallen. Choose the city's fate." :
                    CampaignCrossing&&WaveWon(3)&&!BonusFight?(run.garden==0?"Visit the keeper before reaching the northern shelter.":"Return safely to secure the keeper's gift."):
                    CampaignForecast();
                Center(forecast,279,20,paper);
                if(CanPress){
                    string reward=CampaignCrossing?"+3 fragments and a free reroll":GuildZone==1?"+4 fragments":"+3 fragments";
                    Center($"Optional    {reward}    /    "+BonusForecast(GuildZone,run.variant,run.corruption),318,18,Argent.Pink);
                }
                Argent.Rule(left,359,w,Argent.Blue);
                FieldCondition(left,406,w);
                float col=w/2;
                FieldStat("shield",$"{c.Living} knight"+(c.Living==1?" left":"s alive"),left,473,col,Argent.Blue);
                Label(c.Living==1?"Death ends the campaign.":"Death permanently costs this knight.",left,515,col-22,19,c.Living==1?Argent.Red:dim);
                if(CampaignHeart){
                    FieldStat("heart","Final deployment",left+col,473,col,Argent.Pink);
                    Label(gardenChoice!=0?Oath():"No fragment reward at the Heart.",left+col,515,col,19,dim);
                }else{
                    FieldStat("shard",$"{run.cargo} fragments at risk",left+col,473,col,Argent.Violet);
                    Label($"Already secured in the Nave    {c.cash}",left+col,515,col,19,dim);
                }
                if(Command(Key("Tab","View"),"Back to the field",width/2-157,605,314,true,aqua))SetPage(Page.Run);
                return;
            }
            float l = width/2-325;
            Argent.Panel(new Rect(l-48,53,746,624),aqua);
            Center("Expedition",106,38,paper,true);
            Label("Nave assault",l,196,260,26,run.depth==1?gold:dim,true);
            Box(l+220,196,90,1,WingColor);
            Gem(l+310,196,9,WingColor);
            Label(WingName,l+320,196,330,22,run.depth==2?gold:WingColor,true,TextAnchor.MiddleRight);
            Center(Task(),251,22,gold);
            Center(Forecast(),291,18,WingColor);
            BuildSummary(l,338,650);
            Center($"{profile.secured} secured     /     {run.cargo} at risk",539,20,dim);
            if(Command(Key("Tab","View"),"Close",width/2-128,612,256,true,gold))SetPage(Page.Run);
        }
    }
}
