using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CyberVeil.Colossus
{
    internal sealed partial class GuildProbe
    {
        // -cvGuildTest -cvGuildSlot <fresh> -cvGuildLoop Kits
        IEnumerator ExerciseKits()
        {
            Driving=Idle=true;
            pad=InputSystem.AddDevice<Gamepad>();
            yield return AtCourt();
            var data=CampaignRead();
            Check(data.run==null&&data.campaign.stage==0&&!data.inducted,"Kits needs a fresh campaign");
            yield return Facility(0,"Portal");
            yield return Press();
            if(home&&!home.Loading)yield return Press();
            Step("Kits • deploy");
            while(home)yield return null;
            Pilgrimage game;
            while(!(game=FindAnyObjectByType<Pilgrimage>())||game.GuildPage!="Run")yield return null;
            yield return Delay(.3f);
            Owners(true);
            Step("Kits • practice court");
            var before=CampaignRead();
            yield return game.ExerciseKits(Capture);
            var after=CampaignRead();
            Check(after.revision==before.revision&&after.run.knightId==before.run.knightId&&
                  after.run.role==0&&after.run.support==1,"temporary kit state persisted");
            Debug.Log("CV KITS PASS • four solo leads and twelve pairs");
        }
    }
}
