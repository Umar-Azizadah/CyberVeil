using UnityEngine;
using UnityEngine.InputSystem;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        GuildTravel travel;
        Page arrivalTarget;
        bool entryHeld;
        float shotLength;
        internal string GuildPage => page.ToString();
        public bool Transferring => travel && travel.Busy;
        internal bool FirstStrike => swing >= 0 || blinkCD > 0;
        bool GuildRun => run != null && run.phase != ExpeditionPhase.Legacy;

        // The campaign's checkpoint names the physical court. Depth only
        // distinguishes a required encounter from the risk in that same court.
        bool CampaignRun => run != null && run.campaign;
        int WingZone => run.destination == GuildDestination.Lung ? 2 : 1;
        int GuildZone => CampaignRun ? run.checkpoint : GuildRun && run.depth == 2 ? WingZone : 0;
        bool BonusFight => CampaignRun && run.depth == 2;
        bool EliteHunt => CampaignRun ? BonusFight && GuildZone == 1 :
            GuildRun && run.depth == 2 && run.destination == GuildDestination.Hunt;
        int GuildRanks => BonusFight || EliteHunt ? 1 : 2;
        int GuildPackSize(int rank) => ExpeditionStore.PackSize(GuildZone,EliteHunt,rank,run.corruption);
        int IntroFlag => 1 << (CampaignRun ? GuildZone + (BonusFight ? 3 : 1) :
            run.depth == 1 ? 1 : 2 + (int)run.destination);
        // A migrated, partly cleared Orchard keeps its original post-combat shrine.
        bool GuildLesson => GuildRun && GuildZone > 0 && run.restRank == 0 && !WaveWon(GuildZone) &&
                            (run.seals & (1 << (GuildZone-1))) == 0;
        internal static string DestinationName(GuildDestination destination) => destination switch
        {
            GuildDestination.Lung => "The Red Lung",
            GuildDestination.Hunt => "Hunt the Glass Crown",
            _ => "Orchard of Glass"
        };
        string WingName => BonusFight ? GuildZone == 1 ? "Hunt the Glass Crown" : "Lung counterattack" :
            DestinationName(run.destination);
        Color WingColor => WingZone == 2 ? purple : aqua;

        void EnterFromHome()
        {
            travel = gameObject.AddComponent<GuildTravel>();
            if (profile.run == null || SaveBlocked) { ReturnHome(); return; }
            Begin(true);
            if (!GuildRun) return;
            PrepareFight(false);
        }

        void PrepareFight(bool continuing)
        {
            ClearGuildImpact();
            StageEncounter(continuing);
            if (GuildDriving && GuildZone == 0 && run.drafts == 0 && !run.pending) CheckEncounterGuards();
            checkpointIndex = GuildZone;
            checkpoint = camps[checkpointIndex];
            if (GuildZone > 0)
            {
                pos = GuildLesson && !found[WingZone-1] ? At(checkpoint.x,12) : checkpoint;
                if (GuildLesson) Say("Break the seal to wake the defenders.",4);
            }
            pan = Vector3.zero;
            readPitch = shake = 0;
            yaw = GuildZone > 0 && !GuildLesson && !WaveWon(GuildZone) ? 180 : 0;
            pitch = 14;
            knight.transform.rotation = Quaternion.Euler(0,yaw,0);
            blinkCD = run.blinkCD;
            phantomCD = run.phantomCD;
            gravityCD = run.gravityCD;
            surge = run.surge;
            if (run.phase == ExpeditionPhase.Decision)
            {
                SetPage(Page.Decision);
                return;
            }
            if (run.restRank > 0 && !WaveWon(GuildZone))
            {
                // A saved lull owes the chosen evolution or the next wave, never a replay of the last rank.
                response = GuildZone;
                packCount = GuildRanks;
                volley = run.restRank;
                announce = 0;
                fighting = 2;
                offeredRank = true;
                if (!CampaignRun && run.evolving) OfferEvolution();
            }
            if (!CampaignRun && !Initiation && !run.pending && run.drafts == 0) OfferRelics();
            if (!CampaignRun && GuildDriving && GuildProbe.Fresh && run.depth == 1) AssertRebuilt();
            if (run.pending || run.evolving) return;
            StartEntry();
        }

        void StartEntry()
        {
            arrivalTarget = page;
            shotLength = (profile.seenIntros & IntroFlag) == 0 ? 2.2f : .55f;
            entryHeld = true;
            SetPage(Page.Arrival);
            music.Cue("windup");
        }

        void TickEntry()
        {
            var gp = Gamepad.current;
            SelectPrompts(gp);
            bool held = GuildTravel.Held;
            if (entryHeld)
            {
                entryHeld = held;
                if (held) elapsed = 0;
                return;
            }
            if (held || Keyboard.current?.spaceKey.isPressed == true) elapsed = shotLength;
            if (elapsed < shotLength || held) return;
            int flag = IntroFlag;
            if ((profile.seenIntros & flag) == 0)
            {
                profile.seenIntros |= flag;
                CommitProfile();
            }
            SetPage(CampaignRun && saveFailed ? Page.Pause : arrivalTarget);
        }

        void FrameEntry()
        {
            float t = 1 - Mathf.SmoothStep(0,1,elapsed/shotLength);
            var camera = eye.transform;
            float side = GuildZone == 2 ? -1 : 1;
            camera.position += new Vector3(side*3.1f,3.6f,-2.8f)*t;
            camera.rotation = Quaternion.Slerp(camera.rotation,Quaternion.LookRotation(
                city.Surface(pos)+Vector3.up*1.7f+knight.transform.forward*3-camera.position),t);
        }

        void DrawEntry()
        {
            Box(0,0,width,61,ink);
            Box(0,659,width,61,ink);
            Center(GuildZone == 0 ? "Nave assault" : WingName,31,27,gold,true);
            Center(Key("Enter    Skip","A    Skip"),690,18,paper);
        }

        void ReturnHome()
        {
            if (Transferring) return;
            ClearGuildImpact();
            stop.Release();
            locked = focus = null;
            Shader.SetGlobalInteger(contactCount,0);
            travel.Go(GuildTravel.Home);
        }
    }
}
