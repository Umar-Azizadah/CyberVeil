using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        bool GuildDriving => GuildRun && GuildProbe.Driving;
        internal string FightState => $"{page} depth={run.depth} {pos} hp={hp:F1} wave={response}/{volley} alive={survivors} hits={hitCount} kills={run.hiveKills}";
        internal string Carry => $"{run.id} hp={hp:R} veil={gauge:R} growth={run.growth} xp={run.experience} relics={run.relics} awake={run.awakened} corruption={run.corruption} cargo={run.cargo} timers={Max(0,blinkCD):R},{Max(0,phantomCD):R},{Max(0,gravityCD):R},{Max(0,surge):R}";
        internal int Depth => run.depth;
        internal bool Confirming => confirmAbandon;
        internal int Hits => hitCount;
        internal int RankNumber => InWave ? volley : 0;

        // Drive the same PlayerStep and Explore paths as player input. Derive the
        // next goal from live objective state so a resumed slot needs no waypoint.
        Intent GuildPilot(float dt)
        {
            if (!GuildDriving || !GuildRun || page != Page.Run || run.phase == ExpeditionPhase.Decision)
                return default;

            if(GuildProbe.Idle) return default;
            if(GuildProbe.FallAt==run.depth){
                var victimGoal=run.depth==1?At(0,-8):At(-32,9);
                return new Intent { walk=(victimGoal-pos).normalized, run=true };
            }
            bool nave = run.depth == 1;
            var cmd = new Intent { run = true };
            Vector3 goal = nave ? At(0, 0) : At(-32, 11);
            var foe = InWave ? NearestDefender() : Closest(10.5f);
            if (blinkCD <= 0 && InDanger(.03f))
            {
                // Blink through the attacker so the next swing can riposte.
                return new Intent { dodge = true, walk = foe == null ? forward : (foe.p - pos).normalized };
            }

            if (foe != null)
            {
                goal = foe.p;
                float distance = Distance(pos, goal);
                cmd.power = gauge >= 100;
                cmd.light = distance < 3.65f;
                if (InWave && distance < 6)
                {
                    cmd.gravity = Learned(1) && gravityCD <= 0;
                    cmd.phantom = Learned(0) && !cmd.gravity && phantomCD <= 0;
                }
                if (counterTime <= 0 && swing < 0 && distance < 4.5f &&
                    (foe.kind == Bearer || IsGuardian(foe)) && charge < .79f)
                {
                    cmd.light = false;
                    cmd.heavy = true;
                }
            }
            else if (InWave) return default; // Waiting for the next rank to emerge.
            else if (nave && Initiation && !found[4] && pos.z < -21)
            {
                goal = city.shrines[4].position;
                cmd.use = true;
            }
            else if (!nave && WaveWon(1) && RoomCleared(1))
            {
                if (!found[0])
                {
                    goal = city.shrines[0].position;
                    cmd.use = true;
                }
                else if (city.Closed(0))
                {
                    // Approach from inside the court. The seal itself is beyond the arena bounds.
                    goal = At(-32, 24);
                    cmd.phantom = Distance(pos, Cathedral.Seals[0]) < 5.5f && phantomCD <= 0;
                }
                else return default;
            }
            else if (nave && WaveWon(0)) return default;

            goal.y = 0;
            var delta = goal - pos;
            if (delta.magnitude > (foe == null ? .58f : 2.35f)) cmd.walk = delta.normalized;
            if (locked == null && delta.sqrMagnitude > .2f)
                yaw = LerpAngle(yaw, Atan2(delta.x, delta.z) * Rad2Deg, dt * 9);
            return cmd;
        }
    }
}
