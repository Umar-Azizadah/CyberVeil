# CyberVeil | Reconstruction review

[Controls](Colossus.md) · [Approved design](Expedition-Design.md) · [Release gates](Release-Plan.md)

The local Windows x64 review archive is `Build/CyberVeil-M2-Windows-x64.zip`. Extract it in full, then launch `CyberVeil/CyberVeil.exe`. The locally unpacked copy is in `Build/M2-Unpacked`. The archive is for private playtesting. Keep it and the recovery snapshot out of source control.

## Review path

Start a fresh expedition to see all three drafts. Try Afterimage and choose Awaken. Look for the missing light and the red courier in the first wing. Learn Phantom at the western shrine. After death, reconstruct and try the move immediately. Both currents are still needed to reach the Spine. On another attempt draw twice, interrupt a gold repair tether and visit the turquoise ring around the lamp on the upper crossing. Returning power costs the last awakening. Check the pause menu for the actual effects.

## Milestone 0 | Reproducible Heart baseline

Restored the Git index at 1223da8 with local LFS data into an isolated ignored project, then restored all 65 private files from `Build/Veymar-Private-Content-20261219.zip`. Verified SHA-256 before import and private GUIDs after import. Unity 6000.7.0f1 rebuilt the Heart-only player using ColossusBuild.Windows. Original build, active scene settings and legacy asset state were preserved. No unused legacy recovery required. The snapshot remains on the same machine.

West, east, deliberate retry and virtual controller all exited zero on the restored player. Gameplay p95 was 8.46, 8.39 and 8.43 ms respectively. Baseline logs are `Build/M0*.log`. The test PC is a Ryzen AI 9 465, Radeon 880M, approximately 32 GB RAM, PC quality preset, D3D11. Use this as the provisional minimum test target. Controlled 1080p, uncapped frame pacing and lower-end validation remain release work.

The baseline build log lists 417 distinct project paths in the used assets report, including scripts and resources. Inventory exported locally to `Build/Heart-packed-assets.txt`. Prioritize verification of the original player meshes, 16 combat clips, Knight, MonsterPack3D, MedievalTimes, Hovl, Free Slash VFX, Matthew Guz, Polytope textures and embedded materials before external distribution. Reconcile with [credits](Colossus.md) and [notices](../THIRD_PARTY_NOTICES.md). Cinzel, Rajdhani and bundled TMP font notices are in the archive. Presence in a build does not prove redistribution rights.

## Milestone 1 | Durable progress

The v2 profile in the Heart subfolder of Unity's persistent data directory and its optional active expedition commit together. Settings stay in PlayerPrefs. A supported v1 checkpoint imports with the original room and spawn mapping. Finished v1 saves do not invent an ending. Recovery checks the committed file, temporary write and backup, and blocks writes on unreadable or newer data. Fixtures and pilot runs use disposable files or memory, never the player's campaign save.

Actual play now ends a run on death. The next draft retains learned moves and permanent memories, clears the gates, wounds, foes, temporary upgrades and currents, and switches Orchard formation. Resume returns to a refuge. Both endings and confirmed abandonment close the active expedition. Remembrances are banked once per discovery. Their spending system belongs to milestone 4.

## Milestone 2 | Playable, awaiting human evaluation

Three relics, three binding opportunities, two corruption notches and two Orchard formations are live. A courier rallies an existing biter. A crowned healer can be interrupted. Restoring a circuit weakens the current build. Later wounded drafts offer a repair instead. Empty casts no longer charge Surge. Room clears replace per-kill healing and the final refuge no longer erases damage. The full eight-relic pool, broader route variation, guardians, four-tier response and post-clear vows remain future work.

| Final Windows check | Observation |
|---|---|
| West | Save Veymar, shield spent, p95 8.49 ms |
| East | Returned an awakening, absorbed the wound, severed repairs, reversed a pulse, Carry the City, p95 8.42 ms |
| Trial | Charged pull, lethal hammer after Phantom, fresh formation, retained ability, finished after one death, p95 8.42 ms |
| Suspend / Resume | Separate processes restored the same ID, two drafts, current, resources and cleared pack, then finished |
| Soak | 20 synthetic reconstructions, 1,000 seeded draws, repair, empty casts, migration, interrupted writes and backup recovery passed |
| Controller | Virtual device selected and awakened a relic, checked map, pause and Blink |
| Editor | Inspected HUD-on title, relics, combat, Garden, death and ending captures. Also reviewed player camera captures |

The Heart-only Mono player build succeeded with zero errors and 31 warnings. The Editor returned to IL2CPP with no new Console errors. Existing deprecated Unity calls, unused fields, shader and mesh warnings still need release review. Logs are under `Build/M2-Route-*.log` and `Build/M2-Probe-*.log`. A pilot timing is not human pacing data. Runs were capped at 120 fps with captures and some concurrent workloads. The soak checks logical resets, not retained memory.

The 138-file archive passed ZIP integrity and extracted byte comparisons. The extracted player's virtual controller, storage checks and full east route passed. For another package use the same Heart-only Windows Mono build directed to `Build/Heart-M2`, include the controls and OFL files and run all three routes with fresh logs before `python Tools/Colossus/package_player.py --m2 --all-routes`.

**Next gate.** Observe five players without explaining extraction. Ask what awakening cost, which cue showed the consequence, and why they changed or kept their next build. Target at least four correct explanations and three deliberate build changes. Record damage sources, abandoned attempts and confusing prompts. Refine the loop before expanding. Human difficulty, replay appeal and physical controller ergonomics remain unverified.
