using System;
using System.IO;
using UnityEngine;

namespace CyberVeil.Colossus
{
    // Same opt-in path as the Heart storage fixtures. Each invocation owns a disposable directory.
    internal sealed partial class ExpeditionStore
    {
        static void GuildSelfTest()
        {
            void Check(bool pass, string operation)
            {
                if (!pass) throw new InvalidOperationException("Guild save check failed: " + operation);
            }
            void ArmFounder(ExpeditionRun run)
            {
                run.hp = 61;
                run.veil = 47;
                run.experience = 4;
                run.growth = 5;
                run.relics = run.awakened = run.latestAwakened = 2;
                run.corruption = 1;
                run.blinkCD = .5f;
                run.phantomCD = 2;
                run.gravityCD = 1;
                run.surge = 3;
                run.drafts = 1;
            }
            var slot = new ExpeditionStore(Path.Combine(Path.GetTempPath(), "CyberVeil-guild-" + Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(slot.folder);
            try
            {
                var data = slot.Load(false);
                Check(!slot.Blocked && data.run == null && data.secured == 0 && !data.founderFallen, "new order");
                data.secured = 10;
                slot.Save(data);
                Check(slot.TryDeploy(ref data, 5122, 0), "first deployment");
                string id = data.run.id;
                Check(data.run.depth == 1 && data.run.knightId == Founder && data.run.initiation &&
                    !slot.TryDeploy(ref data, 6893, 0), "no second active knight");
                Check(!slot.TryResolve(ref data, id, ExpeditionOutcome.Extract) &&
                    !slot.TryContinue(ref data, id), "no early departure");
                ArmFounder(data.run);
                data.inducted = true;
                data.run.phase = ExpeditionPhase.Reward;
                data.run.waves = 1;
                slot.Save(data);
                data = slot.Load(false);
                Check(data.run.phase == ExpeditionPhase.Reward && slot.TryClear(ref data, id, 1), "resume reward");
                Check(data.run.phase == ExpeditionPhase.Decision && data.run.cargo == 3 && data.secured == 10 &&
                    !slot.TryClear(ref data, id, 1), "first payout once");
                var stale = slot.Load(false);
                slot.writeProbe = after => { if (!after) throw new IOException("simulated full disk"); };
                Check(!slot.TryResolve(ref data, id, ExpeditionOutcome.Extract) &&
                    data.secured == 10 && data.run.id == id, "rollback before replace");
                Check(slot.Load(false).run.cargo == 3, "committed decision wins");
                slot.writeProbe = after => { if (after) throw new IOException("simulated lost acknowledgment"); };
                Check(slot.TryResolve(ref data, id, ExpeditionOutcome.Extract), "recognize committed receipt");
                slot.writeProbe = null;
                Check(!slot.TryResolve(ref data, id, ExpeditionOutcome.Extract) &&
                    !slot.TryContinue(ref stale, id), "stale commands refused");
                data = slot.Load(false);
                Check(data.secured == 13 && data.founderXp == 2 && data.result.banked == 3 &&
                    data.result.runId == id && data.run == null && slot.TryAcknowledge(ref data, id), "bank once");

                Check(slot.TryDeploy(ref data, 6893, 0) && data.run.id != id, "redeploy");
                id = data.run.id;
                Check(data.run.hp == 100 && data.run.cargo == 0 && data.run.corruption == 0 &&
                    data.run.relics == 0 && data.run.experience == 0 && data.run.growth == 0, "clean fighter");
                ArmFounder(data.run);
                data.run.waves = 1;
                Check(slot.TryClear(ref data, id, 1) && slot.TryContinue(ref data, id), "choose Orchard");
                data = new ExpeditionStore(slot.folder).Load(false);
                var arrival = data.run;
                Check(arrival.phase == ExpeditionPhase.Entry && arrival.depth == 2 && arrival.id == id &&
                    arrival.cargo == 3 && arrival.hp == 61 && arrival.veil == 47 && arrival.experience == 4 &&
                    arrival.growth == 5 && arrival.relics == 2 && arrival.awakened == 2 && arrival.corruption == 1 &&
                    arrival.blinkCD == .5f && arrival.phantomCD == 2 && arrival.gravityCD == 1 && arrival.surge == 3 &&
                    !slot.TryContinue(ref data, id), "durable carry");
                data.run.waves |= 2;
                Check(slot.TryClear(ref data, id, 2) && !slot.TryContinue(ref data, id) &&
                    data.run.cargo == 8 && slot.TryResolve(ref data, id, ExpeditionOutcome.Extract) &&
                    data.secured == 21 && data.founderXp == 6 && slot.TryAcknowledge(ref data, id), "two clears and cap");

                Check(slot.TryDeploy(ref data, 123, 0), "loss attempt");
                id = data.run.id;
                data.run.waves = 1;
                data.memories = data.run.memories = 4;
                data.learned = 1;
                data.remembrances = 1;
                Check(slot.TryClear(ref data, id, 1) && slot.TryContinue(ref data, id) &&
                    slot.TryResolve(ref data, id, ExpeditionOutcome.Death, "Shield bash"), "fallen");
                data = slot.Load(false);
                Check(data.secured == 21 && data.result.lost == 3 && data.result.cause == "Shield bash" &&
                    data.founderXp == 7 && data.founderFallen && data.memories == 4 && data.learned == 1 &&
                    data.deaths == 1 && data.run == null && !slot.TryDeploy(ref data, 1, 0), "retained progress");
                Check(slot.TryAcknowledge(ref data, id) && slot.TryRecover(ref data, id) &&
                    !slot.TryRecover(ref data, id) && slot.TryDeploy(ref data, 1, 0), "founder available");
                id = data.run.id;
                Check(slot.TryResolve(ref data, id, ExpeditionOutcome.Abandon) &&
                    data.secured == 21 && data.founderXp == 7 && !data.founderFallen, "abandon");

                foreach (int schema in new[] { 2, 3, 4, 5 })
                {
                    var old = new Envelope {schema = schema, active = true,
                        payload = "{\"learned\":3,\"memories\":5,\"endings\":1,\"clears\":1,\"run\":{" +
                            "\"id\":\"old-heart\",\"currents\":3,\"checkpoint\":5,\"hp\":102,\"seals\":15," +
                            "\"fallen\":[\"f12\"],\"offers\":[]}}"};
                    old.checksum = Checksum(old);
                    var original = JsonUtility.ToJson(old);
                    File.WriteAllText(slot.path, original);
                    data = slot.Load(false);
                    Check(!slot.Blocked && data.run.phase == ExpeditionPhase.Legacy && data.run.checkpoint == 5 &&
                        data.run.fallen[0] == "f12" && data.learned == 3 && data.memories == 5 &&
                        data.endings == 1 && data.secured == 0, "schema " + schema);
                    slot.Save(data);
                    Check(File.ReadAllText(slot.PreMigration) == original, "migration backup");
                    File.Delete(slot.PreMigration);
                }
                var empty = new ExpeditionData { revision = data.revision };
                slot.Save(empty);
                Check(slot.TryDeploy(ref empty, 7, 0), "empty start");
                id = empty.run.id;
                Check(slot.TryResolve(ref empty, id, ExpeditionOutcome.Death, "Headbutt") &&
                    slot.TryAcknowledge(ref empty, id), "first fight loss");
                empty = slot.Load(false);
                Check(slot.TryRecover(ref empty, id) && empty.secured == 0 && empty.founderXp == 0 &&
                    slot.TryDeploy(ref empty, 8, 0), "zero fragment reconstruction");
            }
            finally
            {
                foreach (var file in Directory.GetFiles(slot.folder)) File.Delete(file);
                Directory.Delete(slot.folder);
            }
        }
    }
}
