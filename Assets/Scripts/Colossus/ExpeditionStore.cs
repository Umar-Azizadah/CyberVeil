using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace CyberVeil.Colossus
{
    [Serializable]
    internal sealed class ExpeditionData
    {
        public CampaignData campaign;
        public bool IsCampaign => !string.IsNullOrEmpty(campaign?.id);
        public bool inducted;
        public int learned, memories, endings, deaths, remembrances;
        public int discoveries, vowsWon, clears, lastBuild, lastSeed;
        public int lastPack = -1, lastDestination = -1;
        public string lastDeath = "";
        public int revision, secured, founderXp, seenIntros;
        public bool founderFallen;
        public ExpeditionResult result;
        public ExpeditionRun run;
    }

    [Serializable]
    internal sealed class ExpeditionRun
    {
        public string id = Guid.NewGuid().ToString("N");
        public string knightId = ExpeditionStore.Founder;
        public ExpeditionPhase phase;
        public GuildDestination destination;
        public int depth, cleared, cargo, startLearned, startMemories;
        public int restRank;
        public bool evolving, campaign, lessonDone;
        public int zone, variant;
        public float blinkCD, phantomCD, gravityCD, surge;
        public int seed, checkpoint, currents, memories, seals, garden, route;
        public int outworks, vow;
        public int waves, experience, growth, hiveKills;
        public bool initiation;
        public int lungPack, crossingPack, spinePack, frontSide, fork, lastWing;
        public bool conduitWon, frontCleared, finalDraft, suture;
        public int courierCalls, repairs;
        public void Plan()
        {
            // Independent of relic choices and of all presentation randomness.
            var encounters=new System.Random(seed^0x14ec39);
            lungPack=encounters.Next(3);
            crossingPack=encounters.Next(3);
            spinePack=encounters.Next(2);
            frontSide=encounters.Next(2);
        }
        public int relics, awakened, latestAwakened, drafts, pack, corruption, rerolls;
        public bool lung, returned, shieldSpent, pending, courierStopped;
        public float hp = 100, veil;
        public string[] fallen = Array.Empty<string>();
        public int[] offers = Array.Empty<int>();
    }

    // Profile rewards and the checkpoint that granted them always commit together.
    internal sealed partial class ExpeditionStore
    {
        const int Schema = 9;
        const string Legacy = "CyberVeil.Heart.v1.";
        readonly string folder, path;
        string Backup => path + ".bak";
        string Temp => path + ".tmp";
        string PreMigration(int schema) => path + (schema < 6 ? ".pre-v6" : schema == 8 ? ".pre-v9" : ".pre-v7");
        Action<bool> writeProbe; // Fault injection in disposable QA slots only.
        public bool Blocked { get; private set; }
        public string Notice { get; private set; } = "";

        public ExpeditionStore(string folder)
        {
            this.folder = folder;
            path = Path.Combine(folder, "expedition.json");
        }

        [Serializable]
        sealed class Envelope
        {
            public int schema;
            // Unity can materialize a default inline object for a null run.
            public bool active;
            public string payload, checksum;
        }

        static string Checksum(Envelope file)
        {
            using var hash = SHA256.Create();
            return Convert.ToBase64String(hash.ComputeHash(
                Encoding.UTF8.GetBytes((file.active ? "1" : "0") + file.payload)));
        }

        static bool Valid(ExpeditionData data)
        {
            if (data == null || (uint)data.learned > 3 || (uint)data.memories > 7 ||
                (uint)data.endings > 3 || data.deaths < 0 || (uint)data.remembrances > 3 ||
                (uint)data.discoveries>7 || (uint)data.vowsWon>7 || data.clears<0 ||
                data.lastPack < -1 || data.lastPack > 2 || !ValidGuild(data)) return false;
            var run = data.run;
            if (run == null) return true;
            if (string.IsNullOrEmpty(run.id) || (uint)run.checkpoint > 5 || (uint)run.currents > 3 ||
                (uint)run.memories > 7 || (uint)run.seals > 15 || (uint)run.garden > 3 ||
                (uint)run.route > 2 || (uint)run.pack > 2 || (uint)run.corruption > 4 ||
                (uint)run.lungPack>2 || (uint)run.crossingPack>2 || (uint)run.spinePack>1 ||
                (uint)run.frontSide>1 || (uint)run.fork>2 || (uint)run.lastWing>2 ||
                (uint)run.waves>31 || (uint)run.experience>1024 || (uint)run.growth>4095 || run.hiveKills<0 ||
                (uint)run.outworks>7 || (uint)run.vow>3 || (uint)run.relics > 255 || (run.awakened & ~run.relics) != 0 ||
                (run.latestAwakened & ~run.awakened) != 0 ||
                (uint)run.drafts > 4 || run.rerolls < 0 || !(run.hp > 0 && run.hp <= 145) ||
                !(run.veil >= 0 && run.veil <= 100) || run.offers == null || run.offers.Length > 3 ||
                (run.pending && run.offers.Length == 0) || run.fallen == null) return false;
            int seen = 0;
            foreach (int offer in run.offers)
            {
                if ((offer<=0 || offer>128 || (offer&(offer-1))!=0 || (offer&run.relics)!=0) || (seen & offer) != 0) return false;
                seen |= offer;
            }
            var ids = new HashSet<string>();
            foreach (string id in run.fallen)
                if (string.IsNullOrEmpty(id) || !ids.Add(id)) return false;
            return true;
        }

        static ExpeditionData Read(string file) => Read(file, out _);

        static ExpeditionData Read(string file, out int schema)
        {
            schema = 0;
            string json = File.ReadAllText(file);
            try
            {
                var envelope = JsonUtility.FromJson<Envelope>(json);
                if (envelope == null) return null;
                if (envelope.schema > Schema) throw new NotSupportedException();
                if (envelope.schema < 2 || envelope.checksum != Checksum(envelope)) return null;
                schema = envelope.schema;
                var data = JsonUtility.FromJson<ExpeditionData>(envelope.payload);
                if (data == null || (envelope.active && data.run == null)) return null;
                if ((schema>=8)!=data.IsCampaign) return null;
                if (!envelope.active) data.run = null;
                else if (envelope.schema==2 && data.run!=null) UpgradeRoute(data.run);
                if(envelope.schema<5&&data.run!=null)CatchUp(data.run);
                if (schema < 6) AdoptFounder(data);
                if (schema < 7)
                {
                    // M4 offered only the Orchard. Keep active objectives, receipts and bank intact.
                    bool deployed = data.run != null && data.run.phase != ExpeditionPhase.Legacy;
                    data.lastDestination = deployed || data.result.outcome != ExpeditionOutcome.None
                        ? (int)GuildDestination.Orchard : -1;
                    if (deployed) data.run.destination = GuildDestination.Orchard;
                }
                if (schema == 8)
                {
                    // M6 had one wing and no distinct checkpoint/zone fields.
                    if ((uint)data.campaign.stage > 2 || (data.run != null && data.campaign.stage == 2)) return null;
                    if (data.run != null) data.run.zone = data.run.checkpoint;
                }
                return Valid(data) ? data : null;
            }
            catch (ArgumentException) { return null; }
        }

        static void CatchUp(ExpeditionRun saved)
        {
            if(saved.currents!=0||saved.checkpoint>0)saved.waves|=1;
            saved.waves|=saved.currents<<1;
            if(saved.fork==1||saved.conduitWon)saved.waves|=8;
            if(saved.checkpoint>=4)saved.waves|=16;
        }

        static void UpgradeRoute(ExpeditionRun saved)
        {
            saved.lastWing=saved.currents==3?(saved.route==2?1:2):saved.currents;
            // Old players beyond the junction already received its heal.
            if((saved.seals&4)!=0 || saved.checkpoint>=3)saved.fork=1;
            if((saved.seals&8)!=0 || saved.checkpoint>=4)saved.finalDraft=true;
            if(saved.checkpoint>=4)saved.frontCleared=true;
        }

        public ExpeditionData Load(bool importLegacy)
        {
            Notice = "";
            Blocked = false;
            bool found = false;
            try
            {
                // A valid committed file wins over a write interrupted before replacement.
                foreach (var file in new[] { path, Temp, Backup })
                {
                    if (!File.Exists(file)) continue;
                    found = true;
                    var data = Read(file);
                    if (data == null) continue;
                    if (file != path)
                    {
                        Notice = "Recovered the last intact save.";
                        // Preserve a damaged primary and the known-good backup separately.
                        if (File.Exists(path)) File.Move(path, path + ".damaged-" + Guid.NewGuid().ToString("N"));
                        if (file == Temp) File.Move(Temp, path);
                        else File.Copy(Backup, path);
                    }
                    return data;
                }
                if (found) return Block("Save damaged. Files preserved. Saving disabled.");
                if (!importLegacy || !(PlayerPrefs.HasKey(Legacy + "checkpoint") ||
                                       PlayerPrefs.HasKey(Legacy + "relics"))) return new ExpeditionData();

                int Get(string key) => PlayerPrefs.GetInt(Legacy + key);
                var migrated = Migrate(PlayerPrefs.HasKey(Legacy + "checkpoint"), Get("checkpoint"),
                    Get("relics"), Get("seals"), Get("fallen"), Get("garden"), Get("lung"));
                // Leave the original preferences intact until the first explicit save.
                Notice = migrated.run != null ? "Recovered the previous pilgrimage." : "Recovered previous memories.";
                return migrated;
            }
            catch (NotSupportedException) { return Block("Newer save detected. Saving disabled."); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return Block("Cannot access save files. Saving disabled.");
            }
        }

        ExpeditionData Block(string notice)
        {
            Notice = notice;
            Blocked = true;
            return new ExpeditionData();
        }

        public void Save(ExpeditionData data)
        {
            if (Blocked) return;
            if (!Valid(data)) throw new InvalidDataException("Invalid expedition progress.");
            Directory.CreateDirectory(folder);
            bool replace = File.Exists(path);
            if (replace)
            {
                ExpeditionData current;
                int schema;
                try { current = Read(path, out schema); }
                catch (NotSupportedException)
                {
                    Block("Newer save detected. Saving disabled.");
                    throw new IOException(Notice);
                }
                if (current == null)
                {
                    Block("Save damaged. Files preserved. Saving disabled.");
                    throw new IOException(Notice);
                }
                if (current.revision != data.revision) throw new IOException("Save changed. Reload to continue.");
                if (schema < 7 || schema == 8)
                {
                    string backup = PreMigration(schema);
                    // Preserve previous backups if an older profile has been restored into this slot.
                    if (File.Exists(backup) && File.ReadAllText(backup) != File.ReadAllText(path))
                        backup += "-" + Guid.NewGuid().ToString("N");
                    if (!File.Exists(backup)) File.Copy(path, backup);
                    if (Read(backup) == null || File.ReadAllText(backup) != File.ReadAllText(path))
                        throw new InvalidDataException("Could not verify pre-upgrade backup.");
                }
            }
            else if (data.revision != 0) throw new IOException("Save missing. Reload to continue.");

            // Publish the new revision only after its atomic install. A reported
            // I/O error can occur after replacement, so check the exact payload.
            int previous = data.revision;
            data.revision = checked(previous + 1);
            string payload;
            try { payload = JsonUtility.ToJson(data); }
            finally { data.revision = previous; }
            var envelope = new Envelope { schema = data.IsCampaign?Schema:7, active = data.run != null, payload = payload };
            envelope.checksum = Checksum(envelope);
            string json = JsonUtility.ToJson(envelope);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            try
            {
                using (var stream = new FileStream(Temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (Read(Temp) == null) throw new InvalidDataException("Could not verify expedition save.");
                writeProbe?.Invoke(false);
                if (replace) File.Replace(Temp, path, Backup);
                else File.Move(Temp, path);
                writeProbe?.Invoke(true);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                if (File.Exists(Temp)) File.Delete(Temp);
                if (!File.Exists(path) || File.ReadAllText(path) != json) throw;
            }
            data.revision = previous + 1;
        }

        // Fixed v1 indices. Slots 13 and 14 were temporary shield guards, often already
        // inactive at the entrance, so they must never count as permanent room kills.
        static ExpeditionData Migrate(bool active, int camp, int flags, int seals, int fallen, int garden, int lung)
        {
            var data = new ExpeditionData();
            if ((uint)flags > 31) return data;
            data.learned = flags & 3;
            data.memories = flags >> 2;
            for (int bits = data.memories; bits > 0; bits >>= 1) data.remembrances += bits & 1;
            if (!active || (uint)camp > 5 || (uint)seals > 15 || (uint)fallen > 32767 ||
                (uint)garden > 2 || (uint)lung > 1 || (seals & 3 & ~data.learned) != 0 ||
                (camp >= 4 && data.learned != 3)) return data;

            var kills = new List<string>();
            for (int i = 0; i <= 12; ++i)
                if ((fallen & (1 << i)) != 0) kills.Add("f" + i);
            data.lastPack = 0;
            data.run = new ExpeditionRun
            {
                checkpoint = camp, seed = Guid.NewGuid().GetHashCode(), currents = data.learned,
                memories = data.memories, seals = seals, fallen = kills.ToArray(),
                route = data.learned == 3 ? 0 : data.learned, garden = garden,
                lung = lung == 1, hp = 100 + 15 * data.remembrances
            };
            UpgradeRoute(data.run);
            CatchUp(data.run);
            return data;
        }

        // Run from the QA entry point only. No real PlayerPrefs or user files are touched.
        public static void SelfTest()
        {
            GuildSelfTest();
            void Require(bool pass, string test)
            {
                if (!pass) throw new InvalidOperationException("Expedition save test failed: " + test);
            }
            var store = new ExpeditionStore(Path.Combine(Path.GetTempPath(), "CyberVeil-" + Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(store.folder);
            try
            {
                Require(store.Load(false).run == null && !store.Blocked, "new profile");
                var data = Migrate(true, 1, 5, 1, (3 << 13) | 32, 0, 0);
                Require(data.run.currents == 1 && data.learned == 1 && data.memories == 1 &&
                    data.remembrances == 1 && data.run.fallen.Length == 1 && data.run.fallen[0] == "f5", "partial v1");
                Require(Migrate(true, 5, 31, 15, 32767, 1, 1).run.fallen.Length == 13, "v1 altar");
                Require(Migrate(true, 5, -1, 15, -1, 1, 1).run == null, "invalid masks");
                var completed = Migrate(false, 5, 31, 15, 32767, 1, 1);
                Require(completed.run == null && completed.endings == 0 && completed.learned == 3, "completed v1");
                data.run.pending = true;
                data.run.offers = new[] { 4, 1, 2 };
                store.Save(data);
                var resume = store.Load(false);
                Require(resume.run.id == data.run.id && resume.run.pending && resume.run.offers[0] == 4, "draft");
                File.WriteAllText(store.Temp, "{");
                Require(store.Load(false).run != null, "interrupted write");
                completed.revision = data.revision;
                store.Save(completed);
                Require(store.Load(false).run == null, "closed run");
                File.WriteAllText(store.path, "{}");
                Require(store.Load(false).run != null && !store.Blocked && File.Exists(store.Backup), "backup");
                data.run = new ExpeditionRun
                {
                    relics = 3, awakened = 2, latestAwakened = 2, drafts = 2, pack = 1,
                    corruption = 1, rerolls = 0, shieldSpent = true, returned = true,
                    courierStopped = true, veil = 37, hp = 44
                };
                data.deaths = 2;
                data.endings = 1;
                store.Save(data);
                var state = store.Load(false);
                Require(state.run.latestAwakened == 2 && state.run.veil == 37 && state.run.hp == 44
                    && state.run.courierStopped && state.deaths == 2 && state.endings == 1, "world and profile");
                var old = new Envelope { schema=2, active=true };
                data.run.checkpoint=4;
                data.run.currents=3;
                data.run.seals=15;
                old.payload=JsonUtility.ToJson(data);
                old.checksum=Checksum(old);
                File.WriteAllText(store.path,JsonUtility.ToJson(old));
                var oldRun=store.Load(false).run;
                Require(oldRun.frontCleared&&oldRun.finalDraft&&oldRun.fork==1,"M2 beyond crossing");
                string future = JsonUtility.ToJson(new Envelope { schema = Schema + 1 });
                File.WriteAllText(store.path, future);
                store.Load(false);
                store.Save(data);
                Require(store.Blocked && File.ReadAllText(store.path) == future, "newer schema preserved");
                File.WriteAllText(store.path, "{}");
                File.WriteAllText(store.Backup, "{}");
                store.Load(false);
                store.Save(data);
                Require(store.Blocked && File.ReadAllText(store.path) == "{}", "unreadable files preserved");
            }
            finally
            {
                foreach (string file in Directory.GetFiles(store.folder)) File.Delete(file);
                Directory.Delete(store.folder);
            }
        }
    }
}
