using UnityEngine;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        // Keep the authored foe identities, including the indices used by the
        // sentry lesson and courier. Hidden actors must also leave combat queries.
        void StageEncounter(bool continuing)
        {
            if (!GuildRun) return;
            if (continuing)
            {
                stop.Release();
                locked = focus = null;
                engaged = pinAxes = chargeReleased = false;
                pendingWeight = charge = buffer = heavyBuffer = dodgeBuffer = chain = 0;
                dash = stun = hurt = foot = stride = shake = extraction = 0;
                swing = -1;
                combo = move = 0;
                impulseAge = 1;
                state.ChangeState(Core.CharacterState.Idle);
                ResetCounter();
                ResetWaves();
                ResetGuardians();
                bellMark = ringing = courier = runner = stitcher = recipient = null;
                echoDelay = callTime = repairTime = 0;
                // Keep the current Surge's repeat entitlement and timed buffs.
                trackingDash = cutting = false;
                seamTime = arcDelay = repeatDelay = 0;
                cutBySeam.Clear();
                wireA = wireB = null;
                wireLife = 0;
                fx.ResetRun();
                effects.Tick(2); // Expire old arena particles and the Blink dissolve.
            }

            int room = run.depth - 1;
            foreach (var e in foes)
            {
                bool local = e.room == room && !WaveWon(room) &&
                    System.Array.IndexOf(run.fallen, e.id) < 0;
                if (local && continuing) e.Reset();
                if (!local)
                {
                    e.hp = e.spawn = e.wind = 0;
                    if (e.kind == Bat) e.fauna.projectile.gameObject.SetActive(false);
                }
                e.rig.gameObject.SetActive(local && e.hp > 0 && !Sleeping(e));
            }
            // Vesper is dormant, never a defeated actor in these encounters.
            finished = awakeBoss = ward = false;
        }

        // The first memory sits in the narrow approach. Keep the approach open
        // before the response, then use the same court as the original waves.
        static Vector3 EncounterPoint(int depth, Vector3 p, bool approach)
        {
            if (depth == 2) return At(Clamp(p.x,-43.4f,-20.6f), Clamp(p.z,-4.35f,26.35f));
            if (approach && p.z < -14.57f) return At(Clamp(p.x,-4.5f,4.5f), Max(p.z,-34));
            return At(Clamp(p.x,-13.8f,13.8f), Clamp(p.z,approach ? -14.5f : -12.8f,12.8f));
        }

        void ConfineEncounter()
        {
            if (!GuildRun) return;
            bool approach = !InWave && !WaveWon(0);
            pos = EncounterPoint(run.depth, pos, approach);
            // Swarm units already use Confine. Keep named defenders on the same
            // walkable floor after knockback so they can pursue across the court.
            foreach (var e in foes)
                if (e.hp > 0 && e.room == run.depth - 1)
                    e.p = EncounterPoint(run.depth, e.p, approach);
        }

        // A break can retain a sleeping keeper. Extraction cannot. Read the live
        // actors instead of the previous tick's survivors count or HUD state.
        bool QuietRank
        {
            get
            {
                if (hp <= 0 || dash > 0 || stun > 0 || stop.Holding || pendingWeight > 0 ||
                    announce > 0 || ventLife > 0 || OuterBusy || pressure >= 0 || SpineBusy ||
                    guardianOwner != null || shockOwner != null || courier != null || stitcher != null ||
                    echoDelay > 0 || arcDelay > 0 || repeatDelay > 0 || seamTime > 0 ||
                    cinderLife > 0 || arcLife > 0 || wireLife > 0) return false;
                foreach (var e in foes)
                {
                    if (e.spawn > 0 || (e.hp > 0 && !Sleeping(e))) return false;
                    if (e.kind == Bat && e.fauna.projectile.gameObject.activeInHierarchy) return false;
                }
                return true;
            }
        }

        bool SafeClear => GuildRun && !InWave && WaveWon(run.depth - 1) &&
                          RoomCleared(run.depth - 1) && QuietRank;

        // Entry-only probe. Restore all temporary values even on assertion
        // failure. No actors are reset, moved on screen, spawned or damaged.
        void CheckEncounterGuards()
        {
            foreach (var e in foes)
                if (e.room != run.depth - 1)
                    Expect(e.hp <= 0 && !e.rig.gameObject.activeSelf, "isolated " + e.id);
            Expect(!awakeBoss && !finished && !ward, "Heart remains dormant");
            foreach (var p in new[] { At(-100,-100), At(100,-100), At(-100,100), At(100,100) })
                Expect(city.Walk(EncounterPoint(1,p,true)) && city.Walk(EncounterPoint(1,p,false)) &&
                       city.Walk(EncounterPoint(2,p,false)), "arena boundary on walk surface");
            Expect(Vector3.Distance(EncounterPoint(2,Cathedral.Seals[0],false), Cathedral.Seals[0]) < 7,
                   "Phantom seal reachable");

            var saved = run;
            var life = foes.ConvertAll(e => e.hp);
            var spawns = swarm.ConvertAll(e => e.spawn);
            var keeper = foes[5];
            var prior = (pos, keeper.p, response, hp, ventLife, arcDelay, shockOwner);
            try
            {
                foreach (var e in foes) e.hp = 0;
                run = new ExpeditionRun { depth = 2, phase = ExpeditionPhase.Entry, waves = 3 };
                Expect(SafeClear, "empty completed court");
                hp = 0;
                Expect(!SafeClear, "simultaneous death");
                hp = prior.hp;
                ventLife = 1;
                Expect(!SafeClear, "vent pending");
                ventLife = 0;
                arcDelay = .2f;
                Expect(!SafeClear, "delayed riposte");
                arcDelay = 0;
                shockOwner = keeper;
                Expect(!SafeClear, "aftershock pending");
                shockOwner = null;
                foreach (var e in swarm) e.spawn = 1;
                Expect(!SafeClear && !CanStageRank(1) && ReserveFor(Bat) == null, "full pool");
                foreach (var e in swarm) if (e.kind == Slime) e.spawn = 0;
                Expect(ReserveFor(Bat)?.kind == Slime && !QuietRank, "role fallback and pending spawn");
                foreach (var e in swarm) e.spawn = 0;
                keeper.hp = 1;
                Expect(!SafeClear, "live keeper");
                run.waves = 1;
                Expect(QuietRank && !SafeClear, "sleeping keeper between ranks");
                pos = At(0,0);
                Expect(NextResponse() == -1, "no off-route response");
                pos = At(-43,26);
                keeper.p = At(-21,-4);
                response = 1;
                run.waves = 3;
                float distance = Vector3.Distance(keeper.p,pos);
                Expect(distance > 30 && Pursuing(keeper,distance) && NearestDefender() == keeper && !QuietRank,
                       "far survivor pursues and blocks completion");
            }
            finally
            {
                run = saved;
                for (int i=0;i<foes.Count;i++) foes[i].hp = life[i];
                for (int i=0;i<swarm.Count;i++) swarm[i].spawn = spawns[i];
                (pos, keeper.p, response, hp, ventLife, arcDelay, shockOwner) = prior;
            }
            Debug.Log("QA PASS encounter bounds, far survivor, reserve exhaustion and clear guards");
        }
    }
}
