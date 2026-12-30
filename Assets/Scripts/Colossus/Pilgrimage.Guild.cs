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

        void EnterFromHome()
        {
            travel = gameObject.AddComponent<GuildTravel>();
            if (profile.run == null || SaveBlocked) { ReturnHome(); return; }
            Begin(true);
            if (!GuildRun) return;
            if (!Initiation && !run.pending && run.drafts == 0) OfferRelics();
            StartEntry();
        }

        void StartEntry()
        {
            arrivalTarget = page;
            shotLength = (profile.seenIntros & (1 << run.depth)) == 0 ? 2.2f : .55f;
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
            int flag = 1 << run.depth;
            if ((profile.seenIntros & flag) == 0)
            {
                profile.seenIntros |= flag;
                CommitProfile();
            }
            SetPage(arrivalTarget);
        }

        void FrameEntry()
        {
            float t = 1 - Mathf.SmoothStep(0,1,elapsed/shotLength);
            var camera = eye.transform;
            camera.position += new Vector3(3.1f,3.6f,-2.8f)*t;
            camera.rotation = Quaternion.Slerp(camera.rotation,Quaternion.LookRotation(
                city.Surface(pos)+Vector3.up*1.7f+Vector3.forward*3-camera.position),t);
        }

        void DrawEntry()
        {
            Box(0,0,width,61,ink);
            Box(0,659,width,61,ink);
            Center(run.depth == 1 ? "Nave assault" : "Orchard of Glass",31,27,gold,true);
            Center(Key("Enter    Skip","A    Skip"),690,18,paper);
        }

        void ReturnHome()
        {
            if (Transferring) return;
            stop.Release();
            locked = focus = null;
            Shader.SetGlobalInteger(contactCount,0);
            travel.Go(GuildTravel.Home);
        }
    }
}
