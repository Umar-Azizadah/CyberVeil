using System;
using System.IO;
using UnityEngine;

namespace CyberVeil.Colossus
{
    // Legacy stays zero so the Heart-only player and pre-guild runs retain their route.
    internal enum ExpeditionPhase { Legacy, Entry, Reward, Decision }
    internal enum ExpeditionOutcome { None, Extract, Death, Abandon, Victory }
    internal enum GuildDestination { Orchard = 0, Lung = 1, Hunt = 2 }

    [Serializable]
    internal struct ExpeditionResult
    {
        public ExpeditionOutcome outcome;
        public string runId, knightId, cause;
        public int banked, lost, xp, learned, memories;
        public bool acknowledged;
    }

    internal sealed partial class ExpeditionStore
    {
        // Until recruitment, learned belongs to the founder and also gates the relic pool.
        public const string Founder = "founder";
        public static bool GuildTesting
        {
            get
            {
#if UNITY_EDITOR
                if (UnityEditor.SessionState.GetBool("CyberVeil.GuildQA", false)) return true;
#endif
                return Array.IndexOf(Environment.GetCommandLineArgs(), "-cvGuildTest") >= 0;
            }
        }

        public static ExpeditionStore OpenGuild()
        {
            if (!GuildTesting) return new ExpeditionStore(Path.Combine(Application.persistentDataPath, "Heart"));
            string slot = "default";
#if UNITY_EDITOR
            slot = UnityEditor.SessionState.GetString("CyberVeil.GuildSlot", slot);
#else
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-cvGuildSlot");
            if (i >= 0) slot = i + 1 < args.Length ? args[i + 1] : "";
#endif
            // Reject invalid IDs instead of silently aliasing two tests to one directory.
            if (string.IsNullOrEmpty(slot) || slot.Length > 64 ||
                !System.Text.RegularExpressions.Regex.IsMatch(slot, @"\A[a-zA-Z0-9]+\z"))
                throw new ArgumentException("Guild QA slot must be 1–64 letters or digits.");
            return new ExpeditionStore(Path.Combine(Application.temporaryCachePath, "GuildQA", slot));
        }

        static void AdoptFounder(ExpeditionData data)
        {
            data.revision = data.secured = data.founderXp = data.seenIntros = 0;
            data.founderFallen = false;
            data.result = default;
            var run = data.run;
            if (run == null) return;
            run.knightId = Founder;
            run.phase = ExpeditionPhase.Legacy;
            run.restRank = 0;
            run.evolving = false;
            run.depth = run.cleared = run.cargo = run.startLearned = run.startMemories = 0;
            run.blinkCD = run.phantomCD = run.gravityCD = run.surge = 0;
        }

        static GuildDestination NextDestination(int seed, int previous)
        {
            if (previous < 0) return GuildDestination.Orchard;
            // Pick one of the two other objectives without consuming the formation or draft RNG.
            int offset = new System.Random(seed ^ 0x5b84e7).Next(1, 3);
            return (GuildDestination)((previous + offset) % 3);
        }

        static int WingRoom(GuildDestination d) => d == GuildDestination.Lung ? 2 : 1;
        internal static int WingReward(GuildDestination d) => d == GuildDestination.Hunt ? 6 : 5;

        // The forecast and spawner must count the same reinforcements. Keepers are separate.
        internal static int PackSize(int zone, bool hunt, int rank, int corruption)
        {
            if ((uint)zone > 4 || rank < 1 || rank > (zone == 4 ? 3 : 2)) return 0;
            int pressure = corruption >= 3 ? 2 : corruption > 0 ? 1 : 0;
            if (zone == 3) return 8 + pressure;
            if (zone == 4) return 9 + pressure;
            if (zone == 1 && hunt) return rank == 1 ? 4 + pressure : 0;
            int count = zone == 0 ? (rank == 1 ? 6 : 8) : (rank == 1 ? 8 : 7);
            return count + pressure;
        }

        // Only credited objectives count, irrespective of interim kills or suspended rewards.
        static int Haul(ExpeditionRun run) => run.cleared switch
        {
            0 => 0, 1 => 3, 2 => 3 + WingReward(run.destination), _ => -1
        };

        static bool ValidGuild(ExpeditionData data)
        {
            if (data.revision < 0 || data.secured < 0 || data.founderXp < 0 || data.seenIntros < 0) return false;
            if (data.IsCampaign) return ValidCampaign(data);
            if (data.lastDestination < -1 || data.lastDestination > (int)GuildDestination.Hunt) return false;
            var result = data.result;
            var run = data.run;
            if (result.outcome != ExpeditionOutcome.None)
            {
                if ((uint)result.outcome > (uint)ExpeditionOutcome.Abandon || string.IsNullOrEmpty(result.runId) ||
                    result.knightId != Founder || result.banked < 0 || result.lost < 0 || result.xp < 0 ||
                    (result.learned & ~data.learned) != 0 || (result.memories & ~data.memories) != 0 ||
                    (run != null && (!result.acknowledged || result.runId == run.id))) return false;
            }
            if (data.founderFallen && (run != null || result.outcome != ExpeditionOutcome.Death)) return false;
            if (run == null) return true;
            if (run.knightId != Founder || (uint)run.phase > (uint)ExpeditionPhase.Decision) return false;
            if (run.phase == ExpeditionPhase.Legacy) return run.depth == 0 && run.cleared == 0 && run.cargo == 0;
            bool decided = run.phase == ExpeditionPhase.Decision;
            bool hunt = run.depth == 2 && run.destination == GuildDestination.Hunt;
            return run.depth >= 1 && run.depth <= 2 && run.cleared == (decided ? run.depth : run.depth - 1) &&
                (uint)run.destination <= (uint)GuildDestination.Hunt && (int)run.destination == data.lastDestination &&
                run.checkpoint == (run.depth == 1 ? 0 : WingRoom(run.destination)) &&
                (uint)run.restRank <= (hunt ? 1u : 2u) && (!run.evolving || run.restRank > 0 && run.phase == ExpeditionPhase.Reward && !run.pending) &&
                run.cargo == Haul(run) && !(decided && run.pending) &&
                (run.startLearned & ~data.learned) == 0 && (run.startMemories & ~data.memories) == 0 &&
                run.blinkCD >= 0 && run.blinkCD <= .72f && run.phantomCD >= 0 && run.phantomCD <= 3.4f &&
                run.gravityCD >= 0 && run.gravityCD <= 5 && run.surge >= 0 && run.surge <= 7;
        }

        // Only called on discrete decisions. Keep the live profile and its arrays
        // untouched until the candidate has been validated, verified and installed.
        bool Commit(ref ExpeditionData profile, Func<ExpeditionData, bool> apply)
        {
            if (Blocked || profile == null) return false;
            var next = JsonUtility.FromJson<ExpeditionData>(JsonUtility.ToJson(profile));
            if (profile.run == null) next.run = null;
            try
            {
                if (!apply(next)) return false;
                Save(next);
                profile = next;
                Notice = "";
                return true;
            }
            catch (Exception e) when (e is NotSupportedException || e is IOException || e is UnauthorizedAccessException ||
                                      e is InvalidDataException || e is OverflowException)
            {
                if (!Blocked) Notice = "Could not save this choice. Retry or reload the last save.";
                return false;
            }
        }

        public bool TryDeploy(ref ExpeditionData profile, int seed, int vow, GuildDestination? force = null)
            => Commit(ref profile, data => Deploy(data, seed, vow, force));

        static bool Deploy(ExpeditionData data, int seed, int vow, GuildDestination? force = null)
        {
            if (data.IsCampaign || data.run != null || data.founderFallen ||
                (data.result.outcome != ExpeditionOutcome.None && !data.result.acknowledged) ||
                (uint)vow > 3 || (vow != 0 && data.endings == 0) || (vow == 3 && data.vowsWon == 0)) return false;
            int pack = (seed & int.MaxValue) % 3;
            if (pack == data.lastPack) pack = (pack + 1 + (seed & 1)) % 3;
            data.lastPack = pack;
            var destination = force ?? NextDestination(seed, data.lastDestination);
            data.lastDestination = (int)destination;
            data.run = new ExpeditionRun
            {
                phase = ExpeditionPhase.Entry, depth = 1, seed = seed, pack = pack, destination = destination,
                vow = vow, corruption = vow & 1, initiation = !data.inducted && vow == 0,
                startLearned = data.learned, startMemories = data.memories
            };
            data.run.Plan();
            return true;
        }

        public bool TryClear(ref ExpeditionData profile, string runId, int ordinal)
            => Commit(ref profile, data => Clear(data.run, runId, ordinal));

        static bool Clear(ExpeditionRun run, string runId, int ordinal)
        {
            if (run == null || run.id != runId || run.depth != ordinal || run.cleared != ordinal - 1 ||
                (run.waves & (1 << (run.campaign ? run.zone : run.checkpoint))) == 0 ||
                run.pending || run.evolving || (run.phase != ExpeditionPhase.Entry && run.phase != ExpeditionPhase.Reward)) return false;
            if(run.campaign)return ClearStage(run);
            run.cleared = ordinal;
            run.cargo = Haul(run);
            run.restRank = 0;
            run.phase = ExpeditionPhase.Decision;
            return true;
        }

        public bool TryContinue(ref ExpeditionData profile, string runId)
            => Commit(ref profile, data => Continue(data.run, runId));

        static bool Continue(ExpeditionRun run, string runId)
        {
            if (run == null || run.id != runId || run.depth != 1 || run.phase != ExpeditionPhase.Decision) return false;
            if(run.campaign)return RiskStage(run);
            run.depth = 2;
            run.checkpoint = WingRoom(run.destination);
            run.fallen = Array.Empty<string>();
            run.phase = ExpeditionPhase.Entry;
            return true;
        }

        public bool TryResolve(ref ExpeditionData profile, string runId, ExpeditionOutcome outcome, string cause = "")
            => Commit(ref profile, data => Resolve(data, runId, outcome, cause));

        static bool Resolve(ExpeditionData data, string runId, ExpeditionOutcome outcome, string cause = "")
        {
            var run = data.run;
            if (run == null || run.id != runId || !ValidGuild(data)) return false;
            if(data.IsCampaign)return SettleStage(data,outcome,cause);
            var result = new ExpeditionResult
            {
                runId = run.id, knightId = run.knightId, outcome = outcome,
                learned = data.learned & ~run.startLearned, memories = data.memories & ~run.startMemories
            };
            switch (outcome)
            {
                case ExpeditionOutcome.Extract:
                    if (run.phase != ExpeditionPhase.Decision || run.hp <= 0) return false;
                    result.banked = run.cargo;
                    result.xp = run.cleared * 2;
                    data.secured = checked(data.secured + result.banked);
                    break;
                case ExpeditionOutcome.Death:
                    if (run.phase == ExpeditionPhase.Legacy || run.phase == ExpeditionPhase.Decision) return false;
                    data.founderFallen = true;
                    data.deaths = checked(data.deaths + 1);
                    data.lastDeath = result.cause = string.IsNullOrEmpty(cause) ? "Veymar" : cause;
                    result.lost = run.cargo;
                    result.xp = run.cleared;
                    break;
                case ExpeditionOutcome.Abandon:
                    result.lost = run.cargo;
                    if (run.phase == ExpeditionPhase.Legacy) result.learned = result.memories = 0;
                    break;
                default: return false;
            }
            data.founderXp = checked(data.founderXp + result.xp);
            data.result = result;
            data.run = null;
            return true;
        }

        public bool TryAcknowledge(ref ExpeditionData profile, string runId) => Commit(ref profile, data =>
        {
            if (data.run != null || data.result.outcome == ExpeditionOutcome.None ||
                data.result.runId != runId || data.result.acknowledged) return false;
            data.result.acknowledged = true;
            return true;
        });

        public bool TryRecover(ref ExpeditionData profile, string runId) => Commit(ref profile, data =>
        {
            if (data.run != null || !data.founderFallen || data.result.outcome != ExpeditionOutcome.Death ||
                data.result.runId != runId || !data.result.acknowledged) return false;
            data.founderFallen = false;
            return true;
        });
    }
}
