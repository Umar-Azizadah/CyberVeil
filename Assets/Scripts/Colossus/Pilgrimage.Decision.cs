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
                run.depth == 2 && (!found[0] || city.Closed(0))) return;
            SetPage(Page.Decision);
            CreditObjective();
        }

        bool CreditObjective()
        {
            if (run.phase == ExpeditionPhase.Decision) return true;
            WriteSnapshot(run.depth-1);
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
            else if (store.TryResolve(ref profile,run.id,ExpeditionOutcome.Extract))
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
            Label($"Evolution   {GrowthLevel}       XP   {run.experience} / {NextLevel}       Defenders slain   {run.hiveKills}",
                left,y+33,w,18,dim);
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

        void DrawDecision()
        {
            float l = width/2-355;
            bool cap = run.depth==2;
            Box(0,0,width,720,Fade(ink,.85f));
            Box(l-38,44,786,627,ink);
            Box(l-38,44,786,2,gold);
            Center(cap?"Orchard secured":"The Nave falls silent",109,37,paper,true);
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
                Label("Orchard of Glass",l,446,420,25,aqua,true);
                Label("Higher threat    /    +5 fragments",l+372,446,338,21,gold,false,TextAnchor.MiddleRight);
                Label("Two waves and the Glass Crown. Corruption draws more defenders.",l,483,710,20,paper);
                Label("Keep your wounds and powers. Fall here and lose all unsecured fragments.",l,516,710,19,dim);
                if (Command(Key("X","X"),"Explore further",l+379,590,331,false,aqua)) { Decide(true); return; }
            }
            else
            {
                Center("The route ends at the broken seal.",459,24,aqua,true);
                Center("Return to bank both rewards. Phantom stays with your knight.",505,21,paper);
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
            Box(l+252,196,122,1,aqua);
            Gem(l+374,196,9,aqua);
            Label("Orchard of Glass",l+390,196,260,23,run.depth==2?gold:aqua,true,TextAnchor.MiddleRight);
            Center(Task(),264,22,gold);
            BuildSummary(l,338,650);
            Center($"{profile.secured} secured     /     {run.cargo} at risk",539,20,dim);
            if(Command(Key("Tab","View"),"Close",width/2-128,612,256,true,gold))SetPage(Page.Run);
        }
    }
}
