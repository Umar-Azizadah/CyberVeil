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
                run.depth == 2 && (!found[WingZone-1] || city.Closed(WingZone-1))) return;
            SetPage(Page.Decision);
            CreditObjective();
        }

        bool CreditObjective()
        {
            if (run.phase == ExpeditionPhase.Decision) return true;
            WriteSnapshot(GuildZone);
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

        void Decide(bool further)
        {
            if (page != Page.Decision || elapsed < .35f || Transferring) return;
            if (profile.run == null) { ReturnHome(); return; }
            if (run.phase != ExpeditionPhase.Decision) { CreditObjective(); return; }
            if (further)
            {
                if (run.depth != 1) return;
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
            int n = 0;
            for (int id=1; id<=128; id*=2)
            {
                if ((run.relics&id)==0) continue;
                float x = left + n++ * (w/2);
                Color tint = SigilColor(id);
                Medal(x+22,y+94,id,53,tint,.6f);
                Label(SigilName(id),x+57,y+83,w/2-65,19,tint,true);
                Label((run.awakened&id)!=0?"Awakened":"Bound",x+57,y+110,w/2-65,17,dim);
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

        void DrawDecision()
        {
            float l = width/2-355;
            bool cap = run.depth==2;
            Box(0,0,width,720,Fade(ink,.85f));
            Box(l-38,44,786,627,ink);
            Box(l-38,44,786,2,gold);
            Center(cap?EliteHunt?"The Crown has fallen":"The wing falls silent":"The Nave falls silent",109,37,paper,true);
            Center("V E Y M A R     /     "+(cap?"0 2":"0 1")+"     /     R E S P O N S E    B R O K E N",68,16,gold);
            if (run.phase!=ExpeditionPhase.Decision)
            {
                Center(saveNotice,345,22,rose);
                if(Command(Key("Enter","A"),"Retry save",width/2-135,438,270,true,gold))CreditObjective();
                return;
            }
            Center($"{run.cargo} fragments at risk       /       {profile.secured} secured at home",165,23,gold);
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
            Box(0,0,width,720,Fade(ink,.96f));
            float l = width/2-325;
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
