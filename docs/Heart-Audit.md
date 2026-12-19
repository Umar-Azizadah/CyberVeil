# CyberVeil | Playable baseline and release risks

19 December 2026 • feat/cyberveil-reborn • starting revision 9417ab7 plus local content • rename 9d2096d

This is the pre-reconstruction baseline. See [the M2 player](Heart-M2.md) for the current implementation.

**Verdict.** There is a working short campaign with expressive combat and a strong central reveal. The next investment should be a reason to choose differently after death. The current campaign restores a checkpoint, offers two fixed powers and ends without a persistent campaign record. Extending the map first would leave those problems intact.

[Authoritative vision](../GAME_DESIGN.md) · [Approved experience](Expedition-Design.md) · [Delivery and release gates](Release-Plan.md) · [Current controls](Colossus.md)

## What actually runs

- Local Unity 6000.7.0f1 and Unity CLI 1.4.0 connected to the Heart scene in this workspace. Only Heart is locally enabled. The checked-in build list still points at the earlier HomeScreen and levels. HomeScreen, Levels 1–3, MainScene, PlayGround and SampleScene are disabled locally. The root Windows player and earlier project remain historical references. Tested the Heart-Restored player and a separate new player.
- [Pilgrimage](../Assets/Scripts/Colossus/Pilgrimage.cs) creates camera, rig, state machine, city, music, hitstop, particles, enemies and animated organs. Its partial files share frame order, flags and lists. [Cathedral](../Assets/Scripts/Colossus/Cathedral.cs) and HeartLayout combine saved scenery with runtime atmosphere and custom floor and gate tests. A moved mesh alone cannot change traversal. Preserve these bindings. The legacy WaveManager, TrialCurseModifier and upgrade menus belong to a different flow. Their existence does not give Heart randomized encounters.
- [Combat](../Assets/Scripts/Colossus/Pilgrimage.Combat.cs) fixes eight Mushrooms, four Golems, Vesper and two reserve shield guards in place. Basic life values are 64, 210 and 1,720. Three directional cuts, heavy release, lock, dash cancels, hitstop, damage skins and [Perfect Blink](../Assets/Scripts/Colossus/Pilgrimage.Counter.cs) give skill expression. Gravity fractures into Phantom or a heavy. The press and shield pulse reuse this dodge vocabulary. Vesper has a real phase change but shares the Golem silhouette.
- Both wings are required. Their order changes when each ability arrives. The upper shortcut, optional mender, reversible press, exterior step and two choices at the altar give the route structure. The Garden already connects compassion and power to combat. Healing trades up to 20 life for a pulse shield. Absorbing fills Veil, increases gain by half and speeds defenses. A full heal before the boss erases much of the cost. Empty casts feed 16/18 Veil, kills heal seven, shrines heal fully, three memories add 45 maximum life and Surge restores 32. Tune this economy before increasing enemy health.
- Camp writes six possible positions and positional masks under CyberVeil.Heart.v1 in PlayerPrefs. Begin restores flags by index. Respawn resets living foes and restores life while preserving cleared rooms and powers. End removes the checkpoint key. Reordering the enemy list risks reassigning kills. There is no durable profile, procedural reward draw or expedition-wide immune ladder. Keep the save keys intact for this rename.
- [Interface](../Assets/Scripts/Colossus/Pilgrimage.Interface.cs) draws title, map, crest, cooldowns, pause/settings and ending pages. Music switches by area and engagement. Captures show the repeated bright gold wing gates, purple glass against red organ walls, crown and articulated hand. The exterior composition sells the scale especially well. In close Vesper frames the body obscures the Knight and a thin pink ring crosses a red floor. Keep the vista and simplify the combat background. The optional Garden explains immunity directly. The extraction motive needs evidence on the mandatory path.

## Rename and restoration

Unity moved the Resources shader and metadata together. GUID `fd8795aa0e89ef443aa85146af72cae9` is unchanged. Both Resources.Load and Shader.Find resolved the same error-free CyberVeil/Veymar shader. After reopening Heart, the renamed walking-city root was present, zero missing MonoBehaviours were counted and the scene was clean. Byte comparisons against originals confirmed one name substitution each in the local Heart scene and HeartGeometry material and identical shader metadata. The three memorials now describe events without naming inhabitants. Their positions, rewards, masks and QA counters remain intact. Ending labels match the design.

Case-insensitive path and content scans including ignored project assets and the new player found no old spelling in searchable active content. Historical players, archives, generated caches, Git history and original backups are preserved. This check cannot identify text baked into pixels, spoken recordings or compressed streams.

**Private content risk.** Git ignores 32 Heart content files plus metadata, including the saved scene, geometry, Anatomy, Knight data, Bestiary, effects and 16 recovered recordings. This machine has a byte-verified 65-file snapshot with SHA-256 manifest at `Build/Veymar-Private-Content-20261219.zip`. Keep it private. A same-disk snapshot is not an independent backup. Restore into a separate matching checkout before opening Unity, keep the original metadata and verify the manifest. Explicitly select Heart. Do not generate a replacement scene via MakeScene. For an older private restore, update the walking-city root to `Veymar   /   the walking city` and the material sharing that shader GUID to `CyberVeil/Veymar`.

The starting tree also had 210 absent tracked metadata files for missing legacy models and audio, plus extensive material and settings changes. They remain outside this checkpoint. Local Heart includes 1,219 serialized GameObjects and 1,194 MeshRenderers. Resources contains 32 FBX, 42 WAV, eight shaders and two fonts. Investigate visibility, material variants and overdraw before increasing density. Check [notices](../THIRD_PARTY_NOTICES.md) and the [player credits](Colossus.md) against actual dependencies, especially recovered recordings, rigs, effects, lettering and source meshes. Establish redistribution evidence or replace unresolved assets before public release.

## Test evidence

Built only Heart for Windows x64 Mono in `Build/VeymarAudit`, leaving Heart-Restored intact. Unity's final build report recorded success, 275,512,142 bytes, zero errors and 94 warnings. Console showed no new errors or compilation failure. Original IL2CPP setting restored. Warnings include two meshes with Read/Write disabled, legacy obsolete API calls, unused fields, deprecated shader includes, numeric truncation and toon shader math. Triage against shipped dependencies before release.

| Local log under Build | Result | Active test time | Gameplay p50 / p95 |
|---|---|---:|---:|
| AuditBaseline.log, prior player east | Pass, absorb and turn pulse | 85.3 s | 8.33 / 8.45 ms |
| AuditWest.log, rebuilt west | Pass, shield spent, Save Veymar | 84.2 s | 8.33 / 8.45 ms |
| AuditTrial.log, rebuilt | Pass, charge, press damage, one death and retry | 109.0 s | 8.33 / 8.40 ms |
| AuditEast.log, rebuilt east | Pass, absorb, turn pulse, Carry the City | 85.1 s | 8.33 / 8.40 ms |
| AuditPad.log, rebuilt | Pass, virtual controller step 8, Run and deliberate Blink | — | — |

All exited zero. Run the Windows executable with `-batchmode -cvTest` plus optional `-cvEast`, `-cvTrial` or `-cvPad` and a distinct log. [Pilot assertions](../Assets/Scripts/Colossus/Pilgrimage.Pilot.cs) cover seals, both powers, three memories, Garden branches, Vesper, fracture hits and ending state. The pilot calls the ending directly. It bypasses real saves. The pad probe simulates Continue. QA targets 120 fps and includes capture work. The 16 combat clips loaded and audio peaks registered. Camera captures under Build/CampaignQA were visually sampled before and after the rename.

These tests establish route viability on one machine. Human difficulty, typical duration, physical input, HUD fit, listening quality, real save round trips, legacy scene operation, minimum hardware, private restore and public distribution clearance remain unverified. Neither the fast pilot nor old performance reports establish a 15-minute human experience.
