using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // The saved bridge spans x ±6 from z 46 to 96. Keep the footfall and
        // skyline clear, and stop combat short of the refuge trigger at z 84.
        const float SpineEntry = 66, SpineRear = 63, CatchLine = 75, SpineExit = 83.5f;
        const float FrontRadius = 17, FrontEdge = 6.2f, FrontSpeed = 12;
        readonly Foe[] patrol = new Foe[3];
        bool spineActive, waveLive, waveTurned;
        float frontZ, frontDelay;

        bool SpineBusy => spineActive || waveLive;
        bool SpineCleared => run != null && run.frontCleared && RoomCleared(6) && WaveWon(4);

        void PopulatePatrol()
        {
            void Add(int slot, string id, int kind)
            {
                var foe = new Foe {
                    id = id, room = 6, kind = kind, life = kind == 1 ? 64 : 210,
                    rig = Actor(kind, At(0, 80))
                };
                foe.rig.gameObject.SetActive(false);
                patrol[slot] = foe;
                foes.Add(foe);
            }
            Add(0, "spine.left", 1);
            Add(1, "spine.right", 1);
            Add(2, "spine.hammer", 2);
        }

        void ResetPatrol()
        {
            spineActive = waveLive = waveTurned = false;
            // A suspended game from before this encounter may already be at the altar.
            bool beyond = run.checkpoint >= 4;
            if (beyond) {run.frontCleared=true;run.waves|=16;}
            bool pincer = run.spinePack == 0;
            patrol[0].home = pincer ? At(-3.8f, 77) : At(-4, 82);
            patrol[1].home = pincer ? At(3.8f, 77) : At(3, 80);
            patrol[2].home = pincer ? At(0, 82) : At(-1, 77);
            foreach (var e in patrol)
            {
                e.p = e.home;
                e.rig.gameObject.SetActive(false);
                if (beyond) e.hp = 0;
            }
        }

        // Use the same circular front for the ground trace, damage sweep and
        // perfect dodge. The near rail is hit first, buying time across the span.
        float SourceX => run.frontSide == 0 ? -FrontEdge : FrontEdge;
        float WaveAt(float x)
        {
            float offset = x - SourceX;
            return frontZ + FrontRadius - Sqrt(Max(0, FrontRadius * FrontRadius - offset * offset));
        }
        float WaveTime => (WaveAt(pos.x) - pos.z) / FrontSpeed;
        bool SpineThreat(float queued) => waveLive && frontDelay <= 0 &&
            IsPerfectBlink(WaveTime, queued, 0, 1);
        bool PilotSpineDodge() => SpineThreat(0) && WaveTime <= .115f;

        void AnswerSpine(float queued)
        {
            if (SpineThreat(queued)) waveTurned = true;
        }

        void DrawFront()
        {
            // Trace the catch line before the pilot can reach the edge. Keep
            // the red front distinct from this stationary gold floor seam.
            for (int i = -5; i <= 5; i++)
                fx.Ring(At(i, CatchLine) + up * .13f, .32f, .065f, amber, forward, 104);
            float arc = Asin(2 * FrontEdge / FrontRadius) * Rad2Deg;
            var axis = Quaternion.Euler(0, Sign(SourceX) * arc * .5f, 0) * back;
            var center = At(SourceX, frontZ + FrontRadius);
            fx.Ring(center + up * .16f, FrontRadius, .31f, fire, axis, arc);
            fx.Ring(center + up * .32f, FrontRadius - .55f, .15f, amber, axis, arc);
            for (int i = 0; i < 3; i++)
            {
                float x = -6 + 4 * i;
                var a = At(x, WaveAt(x));
                var b = At(x + 4, WaveAt(x + 4));
                fx.Strand(a, b, fire, clock + i);
            }
        }

        void WakePatrol()
        {
            waveLive = false;
            run.frontCleared = true;
            if (SpineCleared) return;
            spineActive = true;
            var tint = waveTurned ? counterBlue : fire;
            foreach (var e in patrol)
            {
                if (e.hp <= 0) continue;
                e.rig.transform.position = city.Surface(e.home);
                e.rig.gameObject.SetActive(true);
                e.stagger = waveTurned ? .95f : .45f;
                if (waveTurned) e.fracture = 3.5f;
                else if (run.spinePack == 1 && e == patrol[1]) e.frenzy = 4;
                fx.Wave(e.home + up * .17f, 1.6f, tint, .48f, .15f, inward:true);
                fx.Spray(e.home, tint, 16, 6);
            }
            music.Cue(waveTurned ? "secret" : "slam");
            Say(waveTurned ? "The wave breaks their armor. Strike the violet marks." :
                "Veymar seals the bridge. Break the patrol.", 3);
            if (testing) Debug.Log($"QA Spine patrol {run.spinePack} side={run.frontSide} reversed={waveTurned}");
        }

        void TickSpine(float dt)
        {
            if (SpineCleared)
            {
                if (spineActive)
                {
                    spineActive = false;
                    music.Cue("interact");
                    fx.Wave(At(0, SpineExit), 5, aquaGlow, .55f);
                    if (testing) Debug.Log("QA Spine clear");
                }
                return;
            }
            if (!SpineBusy)
            {
                if (pos.z < SpineEntry) return;
                pos.z = Min(pos.z, CatchLine);
                if (!gateFired) return;
                if (run.frontCleared) WakePatrol();
                else
                {
                    waveLive = true;
                    frontZ = 83;
                    frontDelay = .4f;
                    music.Cue("windup");
                    Say("Veymar steps. Blink as the red wave reaches your feet.", 3);
                    fx.Spray(At(SourceX, frontZ), fire, 24, 7);
                }
            }

            pos.z = Clamp(pos.z, SpineRear, waveLive ? CatchLine : SpineExit);
            if (waveLive)
            {
                frontDelay -= dt;
                if (frontDelay <= 0) frontZ -= FrontSpeed * dt;
                DrawFront();
                if (testing && WaveTime < .55f) Snap("60_Pressure");
                if (!waveTurned && WaveTime > 0) return;
                fx.Wave(pos + up * .18f, 4, waveTurned ? counterBlue : fire, .36f);
                if (!waveTurned) Wound(21, back, "Pressure wave");
                if (hp <= 0) return;
                WakePatrol();
            }

            foreach (var e in patrol)
                if (e.hp > 0) e.p.z = Clamp(e.p.z, SpineRear, SpineExit);
            fx.Strand(At(-6, SpineExit), At(6, SpineExit), fire, clock);
            fx.Strand(At(-6, SpineRear), At(6, SpineRear), fire, clock);
            if (testing && spineActive) Snap("61_Patrol");
        }
    }
}
