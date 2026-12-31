namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        bool CampaignCrossing => CampaignRun && run.zone==3;
        bool CampaignSpine => CampaignRun && run.zone==4;
        bool CampaignHeart => CampaignRun && run.zone==5;
        bool AtAltar => CampaignHeart && run.checkpoint==5;

        // The ending and archive credit commit before the film. A separate
        // acknowledgment lets an interrupted film play again without a new kill.
        void EndCampaign(bool saveGod)
        {
            if(page!=Page.Choice || !AtAltar)return;
            if(!store.TryFinish(ref profile,run.id,saveGod)){
                saveNotice="Could not save the ending. Choose again to retry.";
                return;
            }
            PlayCoda();
        }

        void PlayCoda()
        {
            saveNotice="";
            spare=profile.campaign.ending==1;
            SetPage(Page.End);
            music.Cue("win");
        }

        bool ResumeCoda()
        {
            if(SaveBlocked || !profile.IsCampaign || !profile.campaign.Complete || profile.result.acknowledged)
                return false;
            var c=profile.campaign;
            // Only the active scene receives this presentation snapshot.
            // The ledger has already closed the expedition.
            run=new ExpeditionRun {
                id=profile.result.runId, knightId=profile.result.knightId, campaign=true,
                phase=ExpeditionPhase.Entry, depth=1, zone=5, checkpoint=5, currents=3,
                frontCleared=true, waves=16, seals=15, garden=c.garden,
                lastWing=3-c.wing, corruption=c.corruption, relics=c.equipped,
                awakened=c.equipped&c.awakened, growth=c.Effective(c.selected)
            };
            ResetWorld();
            StageEncounter(false);
            pos=At(0,116);
            PlayCoda();
            return true;
        }

        bool AcknowledgeEnding()
        {
            if(profile.result.acknowledged || store.TryAcknowledge(ref profile,run.id))return true;
            saveNotice="Could not save the return. Confirm to retry.";
            return false;
        }
    }
}
