using UnityEngine;
using static UnityEngine.Mathf;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        const float GuildStrength = 1.28f, HuntStrength = 1.6f;

        // The Crown belongs to the hunt alone. The Lung's extra response is
        // an assault by the swarm, never a second appearance by the Guard.
        bool LocalDefender(Foe e)
        {
            if (CampaignHeart) return e == boss;
            if (CampaignSpine) return e.room == 6;
            if (CampaignCrossing) return e.room == (BonusFight ? 7 : 3);
            if (e.room != GuildZone) return false;
            if (EliteHunt) return e.id == "f5";
            if (!CampaignRun) return true;
            return !BonusFight && e.id != "f5";
        }

        // Keep the authored foe identities, including the indices used by the
        // sentry lesson and courier. Hidden actors must also leave combat queries.
        void StageEncounter(bool continuing)
        {
            ResetKnightActions();
            ResetTechniques();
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
                if (CampaignRun)
                {
                    calls = run.courierCalls;
                    repairs = run.repairs;
                }
                // Keep the current Surge's repeat entitlement and timed buffs.
                trackingDash = cutting = false;
                seamTime = arcDelay = repeatDelay = 0;
                cutBySeam.Clear();
                wireA = wireB = null;
                wireLife = 0;
                fx.ResetRun();
                effects.Tick(2); // Expire old arena particles and the Blink dissolve.
            }

            int room = GuildZone;
            foreach (var e in foes)
            {
                // Keep the original boss at its authored strength and state.
                // At the altar its defeat was already committed by Camp(5).
                if (CampaignHeart && e == boss) continue;
                bool local = LocalDefender(e) && !WaveWon(room) &&
                    System.Array.IndexOf(run.fallen, e.id) < 0;
                if (local) e.Reset(Initiation ? 1 : EliteHunt ? HuntStrength : GuildStrength);
                if (!local)
                {
                    e.hp = e.spawn = e.wind = 0;
                    if (e.kind == Bat) e.fauna.projectile.gameObject.SetActive(false);
                }
                e.rig.gameObject.SetActive(local && e.hp > 0 && !Sleeping(e) && !CampaignSpine);
            }
            if (!CampaignHeart) finished = awakeBoss = ward = false;
        }

        // The first memory sits in the narrow approach. Keep the approach open
        // before the response, then use the same court as the original waves.
        static Vector3 EncounterPoint(int zone, Vector3 p, bool approach)
        {
            if (zone == 3)
            {
                // The approach includes the shelter and the west garden passage.
                if (approach) return At(Clamp(p.x,-19.5f,16),Clamp(p.z,28.4f,49.8f));
                return At(Clamp(p.x,-16,16),Clamp(p.z,35.65f,48.35f));
            }
            if (zone == 4) return At(Clamp(p.x,-5.4f,5.4f),Clamp(p.z,43,SpineExit));
            if (zone == 1 || zone == 2)
            {
                // Remain on the saved side walk to the memory. The first
                // cast closes the detour when the main encounter wakes.
                if (approach && (zone==1 ? -p.x : p.x)>43.4f && p.z>=8.4f && p.z<=15.6f)
                    return At(Clamp(p.x,-56.5f,56.5f),Clamp(p.z,8.45f,15.55f));
                float x = zone == 1 ? -32 : 32;
                return At(Clamp(p.x,x-11.4f,x+11.4f), Clamp(p.z,-4.35f,26.35f));
            }
            if (approach && p.z < -14.57f) return At(Clamp(p.x,-4.5f,4.5f), Max(p.z,-34));
            return At(Clamp(p.x,-13.8f,13.8f), Clamp(p.z,approach ? -14.5f : -12.8f,12.8f));
        }

        void ConfineEncounter()
        {
            if (!GuildRun || CampaignHeart) return;
            bool approach = GuildZone switch {
                0 => !InWave && !WaveWon(0),
                3 => WaveWon(3) && !BonusFight,
                _ => GuildLesson
            };
            pos = EncounterPoint(GuildZone, pos, approach);
            // Swarm units already use Confine. Keep named defenders on the same
            // walkable floor after knockback so they can pursue across the court.
            foreach (var e in foes)
                if (e.hp > 0 && LocalDefender(e))
                    e.p = EncounterPoint(GuildZone, e.p, GuildZone == 0 && approach);
        }

        // A break can retain a sleeping keeper. Extraction cannot. Read the live
        // actors instead of the previous tick's survivors count or HUD state.
        bool QuietRank
        {
            get
            {
                if (hp <= 0 || dash > 0 || stun > 0 || stop.Holding || pendingWeight > 0 ||
                    announce > 0 || ventLife > 0 || OuterBusy || pressure >= 0 || waveLive || spineActive && !CampaignSpine ||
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

        bool SafeClear => GuildRun && !CampaignHeart && !InWave && WaveWon(GuildZone) &&
                          (CampaignSpine ? SpineCleared :
                           RoomCleared(CampaignCrossing && BonusFight ? 7 : GuildZone)) && QuietRank;

        // Entry-only probe. Restore all temporary values even on assertion
        // failure. No actors are reset, moved on screen, spawned or damaged.
        void CheckEncounterGuards()
        {
            foreach (var e in foes)
                if (!LocalDefender(e))
                    Expect(e.hp <= 0 && !e.rig.gameObject.activeSelf, "isolated " + e.id);
            Expect(!awakeBoss && !finished && !ward, "Heart remains dormant");
            foreach (var p in new[] { At(-100,-100), At(100,-100), At(-100,100), At(100,100) })
                Expect(city.Walk(EncounterPoint(0,p,true)) && city.Walk(EncounterPoint(0,p,false)) &&
                       city.Walk(EncounterPoint(1,p,false)) &&
                       city.Walk(EncounterPoint(2,p,false)), "arena boundary on walk surface");
            Expect(Vector3.Distance(EncounterPoint(1,Cathedral.Seals[0],false), Cathedral.Seals[0]) < 7,
                   "Phantom seal reachable");
            Expect(Vector3.Distance(EncounterPoint(2,Cathedral.Seals[1],false), Cathedral.Seals[1]) < 7,
                   "Gravity seal reachable");

            var saved = run;
            var life = foes.ConvertAll(e => e.hp);
            var spawns = swarm.ConvertAll(e => e.spawn);
            var keeper = foes[5];
            var prior = (pos, keeper.p, response, hp, ventLife, arcDelay, shockOwner);
            var hazard = (ventFlipped, ventMark, guardianOwner, guardianTime, glassAttack, shattered, laneEnd);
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
                Expect(QuietRank && !SafeClear && GuildLesson, "sleeping keeper at the shrine");
                pos = At(-32,24);
                Expect(NextResponse() == -1 && !Available(keeper), "no combat during shrine lesson");
                run.seals = 1;
                Expect(QuietRank && !SafeClear && NextResponse() == 1, "sleeping keeper between ranks");
                pos = At(0,0);
                Expect(NextResponse() == -1, "no off-route response");
                pos = At(-43,26);
                keeper.p = At(-21,-4);
                response = 1;
                run.waves = 3;
                float distance = Vector3.Distance(keeper.p,pos);
                Expect(distance > 30 && Pursuing(keeper,distance) && NearestDefender() == keeper && !QuietRank,
                       "far survivor pursues and blocks completion");
                Expect(!HarvestTarget(keeper), "ordinary keeper excluded from harvest");
                run.destination = GuildDestination.Hunt;
                Expect(ActiveDefender(keeper) && HarvestTarget(keeper) && HarvestTarget(swarm[0]) &&
                       !ActiveDefender(foes[3]) && !HarvestTarget(foes[4]) && !ActiveDefender(boss),
                       "hunt targets only the Crown and its escorts");
                Expect(GuildRanks == 1 && GuildPackSize(1) == 4 && GuildRole(0,0) == Bat &&
                       GuildRole(1,0) == Slime, "hunt escort forecast");
                run.destination = GuildDestination.Lung;
                run.seals = 2;
                response = -1;
                Expect(!SafeClear && NextResponse() == -1, "Orchard cannot clear or start the Lung");
                pos = At(32,-2);
                Expect(NextResponse() == 2, "Lung response at the eastern entry");
                response = 2;
                Expect(ActiveDefender(foes[8]) && !ActiveDefender(keeper) && !HarvestTarget(foes[8]),
                       "Lung defender isolation");
                Expect(GuildRanks == 2 && GuildRole(0,0) == Bearer && GuildRole(4,0) == Bat,
                       "Lung shield and ranged cover");
                ventLife = 1;
                Expect(!CanCommit(foes[8]), "vent reserves the keeper's attack lane");
                ventMark = pos;
                ventLife = .12f;
                ventFlipped = false;
                Expect(!VentThreat(.06f) && VentThreat(.02f), "vent counter timing");
                AnswerVent(.02f);
                Expect(ventFlipped && !VentThreat(0), "turn vent only once");
                ventLife = 0;
                guardianOwner = foes[8];
                glassAttack = shattered = false;
                laneEnd = pos;
                guardianTime = .13f;
                Expect(!GuardianThreat(.06f) && GuardianThreat(.02f), "piston counter timing");
                AnswerGuardian(.02f);
                Expect(shattered && !GuardianThreat(0), "break piston only once");
            }
            finally
            {
                run = saved;
                for (int i=0;i<foes.Count;i++) foes[i].hp = life[i];
                for (int i=0;i<swarm.Count;i++) swarm[i].spawn = spawns[i];
                (pos, keeper.p, response, hp, ventLife, arcDelay, shockOwner) = prior;
                (ventFlipped, ventMark, guardianOwner, guardianTime, glassAttack, shattered, laneEnd) = hazard;
            }
            Debug.Log("QA PASS encounter bounds, far survivor, reserve exhaustion, clear guards, hunt, vent and piston");
        }
    }
}
