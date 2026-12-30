# CyberVeil implementation plan

**Approved through M4 only. Stop at the playable Windows review build.**

[Game design](GAME_DESIGN.md) governs the experience. The original audit below describes the project at `e698b8d`, including the updated working copy of the design and owner-only content. Use the verification record for subsequent changes. M5 and later remain proposals.

[Audit](#1-audit-of-the-existing-game) · [Playable slice](#2-the-first-playable-slice) · [HQ layout](#headquarters-composition) · [Architecture](#3-technical-design) · [Saves](#progression-and-save-contract) · [Campaign and Vesper](#campaign-and-finale) · [Milestones](#4-milestones-and-evidence-required) · [Decisions](#5-scope-and-decisions-for-review)

## Verification record

### M0 baseline

- Restored the clean `10e6dd6` index into `Build/GuildBaseline` with [restore_heart.py](Tools/Colossus/restore_heart.py). Verified 56 LFS objects, all 79 private files, their GUIDs after import and matching gameplay sources. The new private ZIP and SHA-256 manifest are outside the checkout in the owner's local profile. Only one data volume was available. A separate device copy is still advisable.
- [CheckHeart.cs](Tools/Colossus/CheckHeart.cs) passed on Unity 6000.7.0f1 with 1,219 objects, 736 occluders and 108 resources. A separate scan found none of the 31 legacy prefabs with import problems in the recursive dependencies of Heart and all Resources folders. The clean build log contains legacy C# obsolete API, empty statement and unused field warnings, plus shader deprecation, vector conversion and toon math warnings. Keep these under review. The running Editor reported no errors.
- The isolated Heart-only Mono Windows build succeeded. Retain `Build/GuildBaseline/Build/Heart-Restored` unchanged for comparison. Use [check_heart.py](Tools/Colossus/check_heart.py) with that player's `--exe` and an unused `--out` directory to repeat the checks. The real game view showed the crimson sentry, Orchard mixed wave, Lung, and Vesper against the skyline. Legacy progression managers were also active in Heart.

- All 11 Windows checks passed through shutdown in `Build/Guild-M0-QA/summary.json`, including both endings, the deliberate death, matched suspend/resume ID, pad, detours and soak. The West run measured 2.71 s from launch to pilot initialization, peak working set 1,140.6 MiB and gameplay p50/p95 of 8.33/8.38 ms. Seven concurrent workers, the 120 fps cap and captures limit performance conclusions. The separate Editor route passed with 130 impacts and no retry.

### M1 founder and receipts

- Schema 6 keeps a separate pre-migration copy on first write, validates the active founder and preserves old runs as legacy routes. Permanent learned moves still live on the one shared founder profile. Guild attempts pay 3 and 5 unsecured fragments. Per completed fight, extraction pays 2 founder XP and death pays 1. Abandonment pays nothing. Recovery costs zero. These are slice tuning values.
- Editor 6000.7.0f1 passed `ExpeditionStore.SelfTest` and `CheckDraftMigration` on disposable slots, including v1–5, invalid and newer saves, pending choices, the crossing and altar, injected faults on either side of replacement, stale revision, duplicate payouts, continuation and a zero-wallet death. The ledger owns settlement. Later milestones connect the actual player to it.

- The isolated `Build/GuildBaseline/Build/Guild-M1` Windows player passed West, Pad, Soak, Suspend and Resume through shutdown. The suspended ID, 130 HP and empty gauge matched on resume. Inspected the actual Orchard battle capture. Logs are in `Build/Guild-M1-QA`.

### M2 Hollow Nave and deployment

- The new scene contains a single presenter with explicit URP shader references. The court uses the original rig, axes, materials, props, procedural masonry, audio and typefaces. It includes four targets, the order archive, vow selection for eligible profiles, and a separate arrival shot. The legacy progression managers stay out of these two scenes. Use **CyberVeil / Guild / Configure build scenes** for Editor play after restoring private inputs. Open `CyberVeil_HollowNave`. **Build Windows x64** under Guild supplies both scenes explicitly, independently of the user's local build list.
- The focused Editor showed one input owner, camera and listener per scene, a free HQ pointer and a locked combat cursor. Inspected the real Game View before and after turning the knight toward the camera, correcting the fragment mark, resizing and deploying. Inspected the narrower Windows court with a camera render. A hidden desktop window could neither capture its screen nor receive reliable virtual mouse input. Batch mode accepts those inputs but has no OS pointer lock. Check cursor visibility there and lock in the focused Editor.

- `GuildProbe` passed in the Editor and in the Windows `Guild-M2c` player at 1280×720, 1280×800 and 960×720 (`Build/TravelD0.log` through `TravelD2.log`). Each fresh disposable slot drove the portal by mouse, forced and retried a failed load with Enter held, skipped arrival, moved with a virtual pad, paused on focus loss, suspended and returned with the same ID. No first-frame attack or duplicate listener.

### M3 two encounters

- Reused the actual manual combat path, defenders, ranked response pools, drafts, shrine and Phantom seal. Each guild fight has local bounds, threat and objective checks. An evolution at a quiet rank saves both the pending and selected state. The two-stage run ends at the Orchard decision. The unchanged Heart-only route remains available.
- Both first visit and redeployment reached the cap in Play Mode. The first draft followed six axe impacts on the fresh profile. The returning knight opened with a draft and 100 HP. Inspected live court, combat, risk screen and cap frames. The returning decision and arrival matched including 0.351 s of Blink cooldown, 1.751 s of Phantom cooldown and 0.418 s of Surge. The guard probe passed boundary, reserve exhaustion, pending spawn, far survivor, living keeper, delayed hit, lethal frame and hazard checks.
- The restored Windows player passed both fights in one process (`Build/Strike01.log`). A second run in five independent launches (`Build/M3ChainA*.log`) stopped at the relic draft, evolution, first decision and Orchard entry, then finished with Phantom and 8 at risk. The same ID, HP, Veil, growth, XP, relic bits, corruption, cargo and timers survived reload. QA drives axes through normal gameplay intents and menus with virtual devices. Human pacing and difficulty still need review.

### M4 Windows review checkpoint

**Engineering checks passed. Stop here for owner playtesting.** M0 `4af88f3`, M1 `ac07b7b`, M2 `2c0d034` and M3 `06845d4` precede this checkpoint. Recruitment, spending, campaign expansion and further balancing are outside this build.

- Unity 6000.7.0f1 Mono x64 player `37e0b696b0324783a9f9dcbc4abe275f` was built in the restored workspace. [package_guild.py](Tools/Colossus/package_guild.py) verified 141 files through extraction. The local archive is `Build/CyberVeil-M4-Windows-x64.zip`, SHA-256 `9b40e8154fd8034286898a2200ecbfe5f8931a3fd9d828b5b38ed4f21d4c6399`. The unpacked executable and controls are in `Build/CyberVeil-M4-Review/CyberVeil`.
- The Editor and unpacked player each passed 20 mixed deployments and returns. A real sentry kill at zero funds led to free recovery. A short extraction banked 3. A subsequent Orchard death lost 3 while retaining the bank. A full return added 8 and retained Phantom. The other cycles exercised pause, suspend, confirmed abandonment and clean redeployment. Inspected death advice, two results, losses and the knight in the cradle in Game View.
- In `Build/M4UnpackA0Mixed.log` the player logged 20 unique receipts. HQ cycles 5–20 held at 105 objects, 40 meshes, 80 materials, 29 audio sources and 38 clips. Allocated memory varied between 380.2 and 381.9 MB. The Editor reported 105 objects, 56 meshes, 180 materials and one active camera and listener at the final return. Runtime ownership checks and a code review covered subscriptions. No direct event subscriber census was taken.
- Four additional suites passed in 14 unpacked launches (`Build/M4-Restarts/summary.json`). Reopened draft, evolution, decision, Orchard entry, results and reconstruction across processes. Tested repeated receipt viewing, no double grants, free recovery, pad movement, mouse portal selection, held input, focus loss, failed load and retry. Run [check_guild.py](Tools/Colossus/check_guild.py) with the unpacked executable and a fresh output folder to repeat.
- The tested loop finished without a runtime fault. A later Editor Build and Run action logged a callback unregistration assertion at `UnityEditor.BuildPlayerWindow.BuildPlayerAndRun`. Its cause remains unverified. Use the packaged player for review. Human readability, pacing, controller feel and the appeal of extracting versus continuing remain open for the owner.

## Recommendation

Build **one small Hollow Nave headquarters scene** and keep **one Heart combat scene**. Load Heart once per expedition. Stage consecutive encounters at its existing coordinates, keeping the same player, camera, health and build alive. Return to headquarters only after resolving the attempt. This makes a short extraction a complete success and lets the story progress across visits.

Prove the decision to leave or risk another fight before adding a roster. A player who finishes the Nave wounded should see what they can take home, what the Orchard threatens and what they stand to gain. If the player pushes on, their first swing there should feel exactly like their last swing in the Nave.

| Review point | Deliverable | Depends on |
| --- | --- | --- |
| M0 | Reproducible Heart baseline and recovery evidence | Approval |
| M1 | One knight, durable run and settlement rules | M0 |
| M2 | Clickable diorama, deployment and return infrastructure | M1 |
| M3 | Two real encounters with safe continuation | M2 |
| **M4** | **Playable round trip, loss, reconstruction and repeat deployment** | **M3** |
| M5 | Combat, onboarding, threat and reward variety | M4 playtest |
| M6 | Small living order and meaningful spending | M4, using M5 balance observations |
| M7 | Campaign across expeditions and protected finale | M5 and M6 |
| M8 | Balance, presentation, performance and release validation | M7 |

M0–M4 are the first reviewable build. Keep the last passing Heart player and matching source, content and save fixtures at every step. Expand only after observing the loop with players. No calendar estimates or content quotas.

## 1. Audit of the existing game

### Evidence and limits

- Unity CLI 1.4.0 connected to this workspace's Unity **6000.7.0f1** Editor. Read-only inspection found `Assets/Scenes/CyberVeil_Heart.unity` open in Edit Mode, clean, with two roots and 1,219 GameObjects including inactive children. The scan found zero missing scripts, missing prefab instances, empty MeshFilter mesh references or null renderer material/shader slots. Console status reported no compilation failure, **0 errors and 60 warnings**. Warnings still need classification.
- `HeartLayout` has 14 path rectangles, 736 assigned occluders, five assigned shrines, four assigned seals and 526,338 relief bytes. Unity returned 43 paths from its recursive scene dependency query. Runtime `Resources.Load` calls require a separate inventory.
- The Editor recognized main asset types for all 108 files under `Assets/Colossus/Resources`. All 19 public Archive references resolved. The Editor reported no shader errors for its bound materials or the nine local shader files in that resource tree. This does not verify runtime sampling, particle playback or player shader variants.
- Reviewed source, scene and asset references, build settings, packaging, the existing `Build/Crimson-Comparison.jpg` capture and saved Crimson route and probe logs. The West log reaches an ending, Trial records a retry and the soak reports 20 reconstructions and 1,000 seeded plans per order. These are **prior runs**. No fresh compile, Play Mode run, player build, timing benchmark or user test was performed for this plan.
- Current technical references are [Heart controls, packaging and credits](docs/Colossus.md), [Crimson playtest record](docs/Journey.md), [art reference](docs/CyberVeil-Art.md) and [third-party notices](THIRD_PARTY_NOTICES.md). Earlier plans and checkpoints remain in Git history at `e698b8d`. They describe other versions.

### Two generations of gameplay

| Area | Observed implementation | Decision |
| --- | --- | --- |
| Project | [Manifest](Packages/manifest.json) includes URP 17.7.0, Input System 6.7.0, uGUI, Timeline, AI Navigation, Pipeline and Test Framework. Both input backends are enabled. | Pin current Editor, lockfile and rendering settings. No upgrade, new camera package, navigation bake or UI migration is needed for the slice. |
| Build selection | The local [build settings](ProjectSettings/EditorBuildSettings.asset) enable only Heart. The committed list enables HomeScreen and Levels 1–3. HomeScreenOld is also on disk. SampleScene, MainScene and PlayGround entries are disabled locally. [ColossusBuild.Windows](Assets/Scripts/Colossus/Editor/ColossusBuild.cs) supplies its own Heart-only list, targets Windows x64 Mono in `Build/Heart-Restored` and restores the previous backend. | Use an explicit ordered HQ + Heart build list for the new candidate. Preserve the Heart-only reference build separately. A change to Build Settings alone will miss the scripted build. |
| Earlier project | `Assets/Scripts/Player Scripts`, `Enemies`, `Combat`, `UI`, `World` and `Systems` contain the old controller, attack components, enemy state/attack selectors, WaveManager, curse/upgrade menus, SceneProgressManager and screen fades. Level scenes carry these components. A direct GUID scan found unresolved references in HomeScreen and all three levels. | Preserve as reference and use verified art through Heart. Re-enabling the old level chain would add a second health, camera, upgrade and progression model. |
| Startup interference | `VeilRunManager.Bootstrap` runs before scene load. `SceneProgressManager.EnsureInstance` and `PlayerStatsUpgradeManager.EnsureInstance` run after load. They can create persistent objects even without a legacy scene. Heart also uses shared `CharacterStateMachine` and `HitstopManager`. | Inventory live singletons and callbacks first. Limit legacy startup to its original entry points where needed. Retain the shared state and hitstop contracts. Keep the old corruption scale out of Heart. |
| Current runtime | [Pilgrimage.cs](Assets/Scripts/Colossus/Pilgrimage.cs) and its partials spread one MonoBehaviour across 35 files. `Start` creates the camera/listener, Cathedral, FX, audio, player and pooled actors, initializes title and loads the profile. `Update` orders input, attacks, hazards, waves, enemies, exploration and presentation. | Keep the combat frame order. Extract only lifecycle, data and encounter selection decisions. Keep scene references local. Avoid a new global manager hierarchy. |

### What is already playable in Heart

Paths below are relative to [Assets/Scripts/Colossus](Assets/Scripts/Colossus). A suffix such as `.Waves` denotes `Pilgrimage.Waves.cs`.

| System | Evidence and reuse | Change needed |
| --- | --- | --- |
| World and travel | `HeartLayout` and `Cathedral` bind saved geometry, height, walkable areas, seals, shrines and camera occlusion. Spatial groups 00–07 cover service tunnel, Nave, Orchard, Lung, crossing, Spine, final chamber and shared terrain/lighting. `Explore` infers the district and fires story events by position. | Keep coordinates and shared scenery. Select a local play area and permissible interactions explicitly. Moving a visual wall or toggling a whole scenery group cannot isolate combat. |
| Player | `.Combat` handles `ReadInput`, `PlayerStep`, `Damage` and `Wound`. `.Hunters`, `.Counter` and `.Impact` coordinate axe timing, charged release, Perfect Blink, riposte, hitstop and recoil. Phantom, Gravity, fracture combos and Veil Surge already work through this stack. | Preserve manual control, movement, targeting, recovery, attack windows, contact feedback and existing key bindings. Apply a selected knight's permanent loadout once at deployment. |
| Enemies | `.Tactics`, `.Fauna`, `.FaunaArt`, `.Relics.CanCommit` and `.Guardians` coordinate lanes, landings, windups, off-camera pressure and regional guardians. Biters compress, hammers can answer a swing, shield bearers expose a flank, bats bank away and slimes land. | Keep pose and sound cues, crimson/ivory contrast, impact spacing and recovery. Preserve one concurrent windup in the lesson, two in the Nave and the existing outer-wave limits of three or four with corruption. Test the hammer restriction. |
| Wave director | `.Waves.NextResponse` uses position and flags. `QueueRank` and `SpawnRanks` use seeded formations, staged arrivals and 32 reserved rigs. Roles can fall back to biters or skip when exhausted. `TickWaves` can overlap ranks, offer growth and mark a five-zone mask. Only Nave automatically calls `Camp` here. | Select one response per encounter. Count pending arrivals and named defenders. Validate the pool against overlapping ranks. A wave flag alone cannot authorize payout. |
| Builds and risk | `.Evolution.Harvest` awards temporary XP on swarm kills. Six evolutions each have three ranks. `.Draft`, `.Bonds`, `.Relics` and `.Heirlooms` supply eight relics, five initially eligible, awakening, rerolls, vows and synergies. `.Conduit` darkens lamps. Couriers, repairs and stronger responses make corruption visible. | Preserve effect links and non-recursive secondary damage. Balance offer cadence for fewer fights. `extraction` and `ReturnCurrent` concern circuit effects and refunds. Introduce a distinct expedition result. |
| Story and side events | `.Awakening` stages the single sentry, pair, memory and opening draft. `.Fork`, `.Garden`, `.Outworks`, `.Press` and `.Spine` implement the crossing, keeper, aqueduct, Starwell, Bellows, press, skyline and pressure front. | Keep these as local objectives, choices or curated interludes. Separate permanent access from run-only currents, seal masks and position checks. |
| Camera and interface | `Direct` drives a single camera with occlusion, lock and hit reactions. `.Light` handles title and finale. `.Interface`, `.Pages`, `.Illustrations`, `.Wayfinding`, draft and evolution screens use IMGUI with scaled coordinates, Cinzel/Rajdhani and the original crest. Keyboard/mouse and Input System gamepad share menu actions. | Reuse HUD, prompt switching, fonts, curtain, settings and artwork. Add compact HQ, deployment, decision, results and recovery panels. Replace obsolete map goals. Route mouse, keyboard and pad through the same commands. |
| Transitions | Title calls `Begin`. `SetPage` controls cursor and consumes confirmation. `RecordDeath` clears the active run, then `Reconstruct` starts another immediately. Suspend, abandon and ending confirmation can call `Restart` to reload the scene. Camera, music, pose, shader contacts and effects also run outside `Page.Run`. | Distinguish fresh deployment, resume, continuation, extraction, death and coda. Replace both menu and on-screen button routes. Explicitly gate presentation during transfers. |
| Saves | [ExpeditionStore.cs](Assets/Scripts/Colossus/ExpeditionStore.cs) schema 5 stores `ExpeditionData` with one optional `ExpeditionRun` under `persistentDataPath/Heart/expedition.json`. `.Expedition.Camp` records six possible checkpoints, resources, seals, fallen foe IDs and local choices. Settings live in PlayerPrefs. | Extend the existing store. There is no guild wallet, individual roster, unsecured balance or extraction receipt. `run.fallen` contains **enemy IDs**. `profile.remembrances` records memory awards. Neither should be repurposed. |
| Verification | `.Pilot`, `.ExpeditionProbe`, `.PadProbe` and `.OutworksProbe` exercise the existing route. [package_player.py](Tools/Colossus/package_player.py) checks fresh logs, four drafts, named clears, shutdown, DLL, level0, controls and font notices. | Keep baseline evidence. Add real HQ round trips and build-specific checks. The accelerated pilot bypasses much normal input and most save I/O. A passing old route cannot establish the new loop. |

### Art, audio and recovery

Keep the original unadorned silver CyberKnight, dual axes and toon materials. The local comparison frames show a ribbed silver tunnel, low dark floor, gold threshold, warm lamps, violet growth and a wide skyline reveal. Preserve the contrast between readable crimson enemies and the surroundings. Reserve the skyline composition for its campaign beat.

| Asset family | Reuse and constraint |
| --- | --- |
| `Assets/Colossus/Resources/Archive.asset`, `Archive.cs`, `HeartAtmosphere`, Firmament and Veymar shaders | Reuse title, emblem, health frames, surface maps, damage material, lighting and fog palette. Make an HQ-specific lighting setup without changing the shared combat profile. |
| `Actors/BodyRig`, `CyberKnightRig`, `BestiaryRig`, Knight bytes and Bestiary clips | Pose the same visual rig in HQ without combat scripts. Keep original animation sampling and Vesper's shared rig dependencies. Bound generated meshes and material instances to the visible roster. |
| `Forge/{Arcade,Pier,Lamp,Wheel,Reliquary}`, `Chancel/{Vault,Buttress,Piston}`, `Wayside` and recovered portal artwork | Assemble a small sanctuary using existing forms and finishes. Reuse lamps and mechanical joints for motion. Check original scale, shader bindings and permissions before placing recovered pieces. |
| `PulseField`, `LegacyEffects`, `Effects/Combat.prefab`, `Audio/VeilAudio`, `Sound` and `OriginalAudio` | Preserve axe trails, contact flashes, Blink dissolve, shake, 16 original combat recordings and adaptive mix. Use existing cues for the portal and a quiet HQ bed. Stop lingering Surge, combat and press sounds on exit. |

**Recovery finding.** Git ignores the local Heart scene, HeartGeometry, Anatomy, Knight data and portions of Bestiary, Effects and OriginalAudio. Of 79 ignored files under `Assets/Scenes` and `Assets/Colossus`, 65 matched `Build/Veymar-Private-Content-20261219.zip` byte for byte. That archive lacks `Bat.fbx`, `Brood.bytes`, `Dragon.png`, `Slime.png`, `Veil.png`, `SA_Bat_Down.anim` and `SA_Bat_Flap.anim` plus their seven metadata files. This comparison says nothing about other backups. The working tree also had 210 deleted legacy metadata files (199 model and 11 audio), modified materials, Level2 and project settings before this audit. Leave those changes isolated. Never regenerate GUIDs, overwrite the materialized Heart with `MakeScene` or treat a clean Git checkout as a complete asset restore.


## 2. The first playable slice

### What the player sees

1. **Hollow Nave.** One identifiable knight stands in a sheltered workshop. A short line establishes that the city is going dark and the order must reach Veymar's heart. The gold portal is the only highlighted action. The secured fragment count starts at zero.
2. **Deploy.** Click the portal, see the selected knight and destination, then confirm. A short portal shot hands control to the familiar third-person camera. No inventory setup or walking through HQ.
3. **Nave assault.** On a fresh profile, use the real sentry, companions and gold memory. Offer Split Bell, Afterimage and Lodestone after the exchange. Show the free effect and the cost of awakening. Fight the existing Nave response and take an earned evolution at a safe break.
4. **Decide.** After the last threat and rewards, show HP, build, corruption, unsecured fragments, the next location, its threat and potential gain. **Return to the Hollow Nave** banks the haul. **Explore further** moves to the Orchard with the same wounds and powers. No extraction during combat.
5. **Orchard.** Reuse its existing entrance, crystal lanes, waves and keeper. Resolve the shrine and give Phantom a safe first use. This is the slice cap. Show why only Return remains and bank both clears on confirmation.
6. **Resolve and replay.** Display secured, lost, retained and newly learned items separately. Returning to the same visible knight and wallet must survive quitting. Another deployment starts clean. Dying in either fight shows the killing blow, a counter and retained progress. Return to the chamber, reconstruct the original knight for free and deploy again.

Use one real layout per fight, one assault template with two configurations, a fixed second destination and minimal interfaces. The slice needs neither a full Armory economy nor simulated work. Defer recruitment, assignments, extra variants, campaign access changes and permanent scars. Keep the current finale available for regression outside the slice.

### Headquarters composition

The supplied screenshot establishes **staging and camera language**. Use its elevated oblique view, broad open center, perimeter silhouettes, small moving inhabitants, soft framing and sparse corner information. Translate the clearing into a sheltered metal court inside Veymar. Keep the knight large enough to recognize both axe heads. The screenshot's food, day counter, speed controls, arena countdown, medieval props and woodland palette have no role in this design.

```text
  Secured fragments                                Order / pause
       Cool silver ribs, violet haze and recessed city lights
  ╭───────────────────────────────────────────────────────────╮
  │ Reconstruction       Armory bench          Gold portal   │
  │ cradle + piston      axe rack + lamp       turning ring  │
  │      ╲                    │                     ╱        │
  │        ╲────── open grating and walking lanes ─╱          │
  │               CyberKnight      idle / training mark      │
  ╰──── dim foreground rail ──────── low pipes and cables ─────╯
              Context panel only when something is selected
```

- Start with a fixed perspective camera tipped down roughly 35–45 degrees. Fit the three silhouettes and walking lane at the narrowest supported aspect. Use depth, edge falloff and mist for miniature scale. Keep facilities, feet, cursor targets and labels sharp. No orbit or third-person locomotion in HQ.
- Place the recovery cradle left, a lower workbench along the back and the brightest portal on the right. Frame the edges with cutaway ribs and dim foreground machinery. Leave the middle clear for movement and selection. Show a fallen knight at the cradle and a ready knight on the floor. The Armory can remain scenery until introduced.
- Use generous authored pick volumes and a dedicated raycast mask. Check UI hit areas first, show a rim light and brief verb on hover or focus, require deliberate confirmation for deployment and spending. Let pad/keyboard cycle the same targets. Close panels before accepting world clicks. Keep a clear route from a zero-balance result to recovery.
- After the slice, assign a small set of station anchors and short, reserved paths for walking, idle, training and rest. One view per knight ID, with no combat AI. Animation illustrates the current assignment. Only completed attempts advance it. Avoid simulating absent knights every frame in Heart.

### Concrete acceptance walkthrough

Illustrative test values only. Let the bank start at 10, the Nave pay 3 and the Orchard pay 5. Use an injured save with a partial Veil gauge, a known evolution and an awakened relic.

| Action | Expected observable result |
| --- | --- |
| Clear Nave | 10 secured, 3 unsecured. One decision. No incoming hits. |
| Extract immediately, reopen results twice, restart app | 13 secured, no active run, one receipt and one XP grant. Portal works. |
| In a separate copy, continue | 10 secured, 3 unsecured, identical HP, gauge, XP, ranks, relic bits, awakening and corruption before the next fight. No lingering projectile or free repair. |
| Clear Orchard and return | 18 secured. A repeat confirm or reload cannot grant the 8 again. |
| Instead die in Orchard before its clear | 10 secured, 3 lost, no run powers, original knight fallen, retained discoveries intact. |
| Die at zero with no recruit | Free original-knight recovery is reachable, including after restart. A new run has a different ID and no inherited wounds, encounter flags or temporary bonuses. |

## 3. Technical design

### Scene and input ownership

**Proposed scene order** is `CyberVeil_HollowNave` followed by `CyberVeil_Heart`. The HQ is a new small scene, distinct from the combat location already called the Hollow Nave. Use distinct internal IDs and label the latter **Nave assault** on the portal. Keep a single campaign entry. Use the existing title artwork, archive, vow and settings options at HQ entry, and let a return land directly in results. Preserve the original Heart title path for baseline testing during the transition.

- Use single-scene asynchronous loads at deployment and return, with a short curtain driven by unscaled time. Commit a deployment snapshot before load. Heart reads that exact run and knight, initializes its own camera and listener, skips duplicate title/draft logic and acknowledges the arrival. HQ reads the committed result on return. Use the same store location in both scenes and a separate location for probes. No persistent player GameObject or second writable copy of the profile.
- A single transition owner rejects repeated confirmations, holds input until buttons are released and restores time, cursor and audio on success or failure. Honor `justAnswered` for Blink and menu confirmation. Release hitstop, lock, camera recoil and temporary shader globals. Disable outgoing input and listener before enabling incoming ones. Check teardown of procedural meshes, materials and subscriptions. A failed load must allow a retry from the saved deployment or result without another payment.
- Keep the HQ pointer free. Lock it only for normal combat. A short, independently skippable establishing move ends on the usual chase pose before enemies can strike. Record a seen-introduction flag by destination. Never reuse the boss-specific `arrival` timer. Focus loss must pause safely. Map and pause still expose learned controls and the current build.
- During continuation stay **inside Heart**. Fade, stage the next local encounter and reset the camera spring. Never call `Begin(false)`, `Respawn`, `Restart` or the whole-world `ResetWorld` for this path. Those operations initialize a different lifecycle. Keep the old flow testable until M4, then retire obsolete entry paths as coverage moves over.
- Split new-run creation out of `Begin` so the deployment write and Heart entry cannot each roll a new pack or advance the draft. Record whether arrival owes the first lesson, the returning draft, a pending choice or normal control. Today `Begin(true)` can restore a pending relic hand, while `TakeEvolution` returns to combat without a save. Cover both cases. Keep story introductions and combat instruction flags separate from `profile.inducted`, which can be set by an early death.

### Small code boundaries

These names describe proposed responsibilities. Start with ordinary C# types beside Colossus and a thin scene component. Introduce a data asset only when authors need to edit multiple configurations. Keep existing partials for frame-sensitive code.

| Boundary | Owns | Existing integration point |
| --- | --- | --- |
| HQ presenter | Camera, pick targets, station views, deployment and result UI | Shared Archive, rig poses, menu style and input conventions |
| Expedition flow | Legal phase transitions, one accepted action, selected knight, resume destination, result routing | `Pilgrimage.Start/SetPage/Update`, `.Interface.Menus` and matching GUI callbacks |
| Encounter definition and selector | Stable ID, region, zone/room, arrival pose, bounds, permitted actors, hazards, objective, preview, completion reward, prerequisites and allowed successors | `ExpeditionRun.Plan`, `.Waves`, `.Fork`, `.Spine`, `.Outworks` |
| Heart encounter adapter | Activate local content, step existing systems, collect completion evidence, tear down transients | `Explore`, `GuidePath`, `EnemyStep`, `Available`, `ActiveDefender`, `Camp` |
| Guild and settlement rules | Availability, wallet, XP, assignment ticks, unique receipts, recovery and campaign unlocks | Extend `ExpeditionData` and `ExpeditionRun`, serialize through `ExpeditionStore` |

**Flow** — HQ → deployment saved → arrival → combat → local objective and rewards → safe decision → next arrival or settlement → HQ results. Lethal damage routes directly to death settlement. Pause, map and a between-wave evolution are overlays, never an extraction opportunity. A terminal story encounter goes through the existing choice and coda. Keep the saved phase independent of the transient UI page.

### Encounter lifecycle

1. **Select and persist.** Use a short curated list filtered by unlocks, current story order, visited IDs, remaining depth and eligible objectives. Choose with the run seed and encounter ordinal, independently of presentation randomness. Store the selected ID and variation before showing the preview. Avoid immediate repeats. Keep the same preview on reload. At the cap or with no eligible successor, provide a guaranteed return.
2. **Stage.** Validate arrival, camera and enemy sockets against `Cathedral.Surface/Move` and seals. Keep original foe order and stable IDs. `ConfigurePack`, `FirstLesson`, `Alert` and `SpawnRanks` still assume particular indices such as `foes[5]` and `foes[8]`. Bind by explicit IDs at the adapter before any reordering. Sleeping or excluded actors must neither attack nor count as defeated. Gate target scans, projectiles, interactions, hazard ticks, discovery triggers and distant guidance as well as visibility.
3. **Fight.** Replace implicit `NextResponse` selection only for the active encounter. Use staging bounds before and after `Confine` takes effect. Preserve the approach lesson and local discovery space. Handle rank overlap, pending arrivals and guardian wake-up. Permit an evolution during a real lull, at most once per break. Resolve outstanding hostile damage and a simultaneous lethal strike before awarding a clear.
4. **Resolve once.** Require the objective, final rank, no queued or surviving local enemies, cleared mapped defenders and no dangerous vents, press, shock, delayed attack, shot or tether. Make distant survivors findable and recover unreachable ones to a validated socket without counting a kill twice. Resolve the shrine, reroll, optional reward and any pending choice in authored order. Persist a clear keyed by run ID and ordinal with its unsecured reward and next phase. Prevent overlapping drafts or a second payout after reload.
5. **Transfer.** Release pooled actors, pending spawns, lock, windups, input buffers, hitstop, tethers, delayed hits, hazards, trails and temporary camera effects. Preserve actual HP, Veil gauge, earned XP including overflow, evolution ranks, relics, corruption, consumable flags, rerolls and cargo. Freeze ongoing player buff/cooldown timers during the decision and transfer. Keep any surviving duration in the boundary snapshot. Do not refresh charges or let delayed damage hit new targets.

| Existing response | Local requirements and scope |
| --- | --- |
| 0 — Nave, room 0 | Real lesson and two ranks. Only the full assault opens the first decision. |
| 1 — Orchard, room 1 | Leaps, flanks, crystal lanes, guardian `f5`, Phantom and its seal. Second slice encounter. |
| 2 — Lung, room 2 | Shields and ranged cover, guardian `f8`, vent, press reversal and Gravity. First expansion within existing geography. |
| 3 — crossing, room 7 | Resolve room 3 and the fork. Shelter repairs where the vow permits. The dangerous option completes after `TickFork` marks `conduitWon` and grants one reroll. |
| 4 — Spine, room 6 | Stage the exterior reveal first. Require the moving front, patrol and final wave. End swarm activity before the refuge. |
| Black Heart, rooms 4 and 5 | Dedicated existing encounter with Vesper and the two reserve guards. Exclude from generic waves, modifiers and rewards. |

Use the current five-bit `run.waves` as compatibility information. It cannot represent two visits to one zone. Use a distinct encounter ordinal, completion marker and local foe state for new runs. Avoid repeat zones in the slice. If a later configuration revisits one, scope its clear, spawn and reward identities to that visit.

**Timing matters.** `TickWaves` currently runs before `EnemyStep` and `Explore`. Let it report a candidate clear. Have one end-of-step check accept or reject it after lethal damage, shrine interactions and local objectives have resolved. The existing room-clear heal and shrine benefit happen before the decision. Compare carry against the values displayed at the decision so these earned effects are neither removed nor applied a second time.


### Progression and save contract

| Lifetime | Data | Rule |
| --- | --- | --- |
| Guild | Secured fragments, roster and facility state, unlocked destinations, memories, discoveries, archive, relic eligibility, vows, endings, introduction and story flags | Spend only confirmed funds in HQ. Retain all permanent progress on defeat. Keep special permanent relic unlocks separate from run equipment. |
| Knight | Stable ID, XP, affinity, equipment, learned skills, condition and assignment | Only an available knight deploys. Deployed identity is fixed until resolution. Training and rewards belong to explicit IDs. |
| Expedition | Existing ID and seed, knight ID, route and depth, phase, preview, HP and Veil, XP and growth, relics, awakening, corruption, vow, currents, local bonuses, unsecured fragments and pending finds | Survive continuation and supported saves. Clear on settlement. Permanent XP is a separate award at resolution. |
| Encounter | Active definition, local objective and reward markers, live rivals, sockets, projectiles and timers | Save only a safe entry or decision, plus exact pending reward choices where supported. Rebuild transient combat state on entry. |
| Last result | Resolved run ID, outcome, knight, secured/lost amounts, XP, changes, cause and counter, acknowledgment | Display as often as needed. Viewing, closing or reloading a result has no economic effect. |

**One write per decision.** Build the next profile from the last committed state. Check the active run ID, expected phase, knight and unclaimed ordinal. Apply all changes to the candidate, validate and save, then publish the result. If the write fails, keep the prior state and offer retry. If success is uncertain, reload and check the receipt before retrying. Never increment a mutable balance twice. Disable destructive operations on blocked saves. Use the same rule for purchases and reconstruction.

| Outcome | Wallet and progression | Next state |
| --- | --- | --- |
| Continue | Add the just-earned reward to cargo once. Bank unchanged. No permanent XP or assignment tick. | Same knight and run, next saved arrival. |
| Extract | Move eligible cargo to the bank. Commit earned destination and recovery flags, knight XP and one assignment tick. | Knight available, active run cleared, receipt in HQ. No ending or vow clear. |
| Death | Lose all unsecured rewards. Retain secured funds and already permanent discoveries. Proposed XP only for completed objectives, below the successful return value. Tick assignments once for a resolved attempt with a completed objective, preventing an instant-death farm. | Mark the deployed knight fallen. Show the actual killing attack, counter and losses. Other ready knights can deploy. |
| Confirmed abandon | Explain forfeiture first. Proposed loss of cargo with no XP, tick, destination grant or automatic victory. | Release the knight and return to HQ. Suspend remains a separate action. |
| Ending | Preserve existing ending, clear, last-build, seed and vow writes. Settle remaining eligible cargo and XP once with those writes. | Show the unchanged coda before HQ. No permanent death or extra ending. |

Keep free reconstruction for the founder even when everyone else is unavailable. Prevent assigning away the last usable knight without an immediate cancel or recovery route. No wall-clock work, upkeep, penalties that accumulate indefinitely or resource requirement to continue the story. Start permanent upgrades with a bounded sidegrade or affinity using existing attacks. Preview its effect and cost. Defer final amounts to playtests.

**Save evolution**

- Add the next schema after 5. Keep `ExpeditionStore` validation, active flag, checksum, verified temporary write, replacement, backup recovery and protection for newer or unreadable data. Keep v1 PlayerPrefs import, v2 `UpgradeRoute` and pre-v5 `CatchUp`. Preserve a separate pre-migration copy and test on disposable slots.
- Initialize a stable founding knight from the old profile. Copy learned moves to that knight and preserve aggregate unlock history for `EligibleRelics`. Preserve induction, memories, discoveries, remembrances, vows, endings, deaths and best-known route information. Start new currency and XP at zero. Do not infer an extraction or award currency for historical kills. Keep `found[]` run life bonuses separate from permanent memory bits.
- For an active old run, preserve its ID, checkpoint, offers, pack, defeated IDs, powers, flags and pending draft. Prefer a one-time compatibility resume via the current route until it ends or the player confirms abandonment. Bind it to the founder and keep guild spending locked during that run. Preserve checkpoint 5 at the heart. Never silently reset an ambiguous slot. This is migration support only.
- Extend validation for unique knight IDs, roster limit, condition, assignment ownership, nonnegative balances, valid phase/encounter combinations and exactly one deployed knight per active run. Review existing limits before changing rewards, including HP ≤145, corruption ≤4, drafts ≤4, five wave bits and six two-bit evolution ranks.
- Centralize writes now spread across `Camp`, `OfferRelics`, `FinishDraft`, `TakeShrine`, `RecordDeath`, `AbandonRun` and `End`. Distinguish parked enemies from kills when serializing. Preserve immediate permanent memory and technique discoveries. Classify recoverable knights and unsecured finds as pending until a successful return. Persist the exact offers and selected next destination. A crash in a fight resumes its committed entry without bank changes or duplicated rewards. Manual suspension stays disabled in live combat. An active slot offers Resume or confirmed abandonment before another deployment.

### Campaign and finale

**Proposed access rule for review.** The first Nave clear offers immediate extraction or onward travel. A secured Nave clear opens both wings at the portal. A first successful wing objective records its proof on extraction or carries it forward within the same attempt. Both proofs, in either order and across any number of attempts, open the crossing. Do not require a currency grind, repeated Nave clear or mandatory death. A player who pushes on may use pending proofs for that run. Losing the haul must never revoke permanent memories or already secured access.

Use blue for the Orchard and violet for the Lung. Teach each ability near its shrine or seal before live targets. Route the second wing's response through the recorded order and corruption. Keep the risky conduit versus shelter, the wounded keeper, gold memories and optional Starwell/Bellows circuit as short local choices. Let the rear aqueduct retain a relic opportunity without skipping the first combat lesson or awarding the draft twice. Preserve the discovery that the knights are invading Veymar's immune system and that drawing power darkens the city. Keep the inhabitants nameless and their biology ambiguous.

A secured crossing unlocks the skyline approach. Play the reveal and the articulated step before the Spine front. A secured Spine objective unlocks the existing final approach. A later direct departure there must restore a legal pre-boss state using authored access flags, with a viable build opportunity on the approach. Test both immediate continuation and a fresh return. Do not invent cleared guardians, permanent run corruption or a new boss difficulty to compensate.

**Vesper is a protected boundary.** Change eligibility and return routing only. Preserve `SpineCleared` semantics on the original approach, checkpoint 4, `Explore` entry at z > 92, confinement, lock and `arrival`, guardian recall using `lastWing` and corruption, ward, choir, keeper effects, pulse, warning rings, timings, damage, visuals, arena and music. Keep regular waves, depth modifiers and extra spawns out. Preserve `Camp(5)` after the kill, touching the heart, `Page.Choice`, **Save Veymar** and **Carry the City**. Killing Vesper never presents a normal extract button.

`End` clears `profile.run`, but `DrawCoda` still reads the live run and `LastLight` changes the knight or heart scale. Keep that context until the coda completes. Then unload Heart and return to HQ with the saved result. A reload during the coda must restore the presentation or a safe acknowledgment without another award. Preserve both outcomes and existing post-clear vows. Compare identical pre-fight fixtures against the baseline before accepting any shared code change.

## 4. Milestones and evidence required

For implementation, record the revision, Editor and player version, content manifest, fixture or seed, observed result, logs and material regressions. Use disposable QA saves. Keep captures, binaries and private assets outside Git. Stop expansion and fix a failed gate before depending on it.

### M0 — Reproduce the starting point

**Requires** owner approval of the approach.

- Inventory the current local changes and private assets with metadata. Make and verify an independent owner-only backup. Restore into an isolated matching checkout with LFS before opening Unity. Validate GUIDs, runtime resource names, Archive, clips, shaders, HeartLayout and the actual build list. Keep the old snapshot and player intact.
- Capture a fresh baseline for first awakening, both wings, dense waves, press, exterior, boss warnings, both endings and controller prompts. Classify the Console warnings and separate legacy dependencies from shipped ones. Record frame pacing, memory and scene-load costs on the same target machine.
- **Pass when** the isolated Heart-only player builds and runs with the correct rigs, sounds and material bindings, no missing shipped references or compile errors. Run West, East, Trial, Clean, Vow and the existing Soak, Pad, Explore, Brawl, Suspend and Resume checks through shutdown. Confirm the suspended ID matches after relaunch. Preserve the baseline visuals and boss state for comparison.

### M1 — Make one attempt durable

**Requires** M0.

- Introduce the founder, secured wallet, cargo, phase, active knight, receipt and resolution rules. Isolate fresh deployment from resume and from resetting combat. Keep the original route available while exercising the new lifecycle with fixtures.
- **Pass when** storage tests cover fresh, v1, v2–5, pending draft, active wing, crossing, checkpoint 5, completed and damaged/newer slots. Inject failure before and after file replacement, retry the same command, replay a stale command and restart. Assert one wallet delta, one XP/assignment change at most, correct recovery and no overwrite of blocked data. Re-run baseline combat and save probes.
- Extend `ExpeditionStore.SelfTest` and the existing probe harness first. Use Edit Mode fixtures for pure rules where practical. Avoid moving all of Assembly-CSharp into new assemblies for testing.

### M2 — Put the knight in the Hollow Nave

**Requires** M1.

- Author the small diorama, one idle knight, selected portal, basic recovery target, wallet and contextual prompt. Wire explicit build scenes, guarded loading, single input ownership and a short arrival. Use an internal transition probe for the return until M3 supplies a legitimate clear.
- **Pass when** a fresh profile reaches the portal without a tutorial detour, clicks once to inspect and confirms once to deploy. The intended knight is controllable in Heart. Verify keyboard, mouse and virtual pad, held confirm, focus loss, skip, resize and failed load/retry. Inspect 16:9, 16:10 and a narrow display. Verify exactly one active listener and gameplay camera, correct cursor and time scale, no first-frame attack and no combat ticking in HQ.

### M3 — Prove two connected encounters

**Requires** M2.

- Adapt the Nave and Orchard responses to explicit entry, combat, reward, decision and exit. Keep position-based checks inside the selected arena. Add a compact threat preview, a forced cap after the second encounter and safe snapshot recovery.
- **Pass when** both encounters can be fought manually with the existing axes. Test the lesson and returning opening separately. Assert HP, Veil, ranks, XP, cooldowns, relics, corruption and cargo across the transfer and an independent process reload. Confirm no early extract during an evolution, pending spawn, live guardian, hazard or simultaneous death. Exercise clustered ranks, exhausted role pools, a distant survivor, attempts to leave the bounds and out-of-area enemies. No double clear, unsafe camera handoff or softlock.

### M4 — Close the vertical slice

**Requires** M3. **This is the first go/no-go decision for expansion.**

- Connect extraction, death, results, free recovery, confirmed abandonment, suspend/resume and repeat deployment. Add a real HQ-to-Heart player probe with separate logs. Update `AssertRebuilt`, pad flow and packaging expectations for this candidate while retaining the old reference checks.
- **Pass when** every row of the acceptance walkthrough passes in Editor and an unpacked Windows player. Run at least 20 mixed deploy/return cycles, including zero funds, deaths in both fights, rapid input and process restarts at arrival, reward, decision, results and reconstruction. Compare scene objects, material/mesh counts, subscriptions, audio and retained memory after warm-up. No steadily growing instances, repeated grants, stale knight, lost secured funds or blocked redeploy.
- **Playtest gate.** An uncoached newcomer can identify the portal, explain secured versus at-risk fragments and make a deliberate choice. A returning player can redeploy quickly and recognize the carried build. Observe whether both leaving and pushing on feel worthwhile. If either choice is automatic, refine preview, stakes, difficulty and pacing before adding content.


### M5 — Refine the fights and the first visit

**Requires** M4 playtest acceptance.

- Add the Red Lung configuration and one elite hunt using a current regional keeper. Start with assaults and that variant. Vary entry, role mix, environmental pressure and approach direction. Forecast actual threats and rewards. Use depth and corruption to change combinations within the simultaneous attack budget.
- Keep the first wave growth prompt, safe shrine use, counter guidance, awakened circuit cost and pause reference. Reuse the six evolutions and eight relics. Scope `ActiveDefender` and `Harvest` explicitly for the elite objective. Keep generated hits from recursively triggering more hits. Preserve current combat timings and effects.
- **Pass when** seeded selection has no impossible next room, repeated reward or accidental early story reveal across 1,000 plans per order. Run every rank, empty casts, heavy and riposte contacts, flank and shield responses, projectile spacing, slam and vent counters and high-corruption stress. Compare the existing 72-angle Lung check, 30 fps and normal-speed impacts and controller use. Inspect dense fights with fog, trails and evolved attacks. Players can name an enemy tell, explain one synergy and recognize the corruption cost. Measure active encounter and trip durations separately from menus.

### M6 — Make guild choices matter

**Requires** M4 and balance observations from M5.

- Introduce the Armory and Reconstruction Chamber after the first return. Recover a second knight on a secured objective. Add a third only if the choices remain distinct. Preserve the same silhouette and axes. Use individual XP, affinities, equipment and learned moves. Preview a focused permanent purchase and a simple training, recovery or resource assignment with its outcome.
- **Pass when** switching knights changes the intended ability or build without leaking another knight's XP, condition or equipment. Test recruit twice, full roster, insufficient funds, double purchase, interrupted save, cancel assignment, all fallen, only one available, loss while another trains and recovery after reopening. Verify one advance per qualifying attempt, none per encounter, reload or elapsed wall time. A second knight can deploy while the first is fallen. Watch idle, training and resting poses from the reference angle. No overlapping silhouettes or blocked click targets.

### M7 — Connect the campaign without touching the finale

**Requires** M5 and M6.

- Introduce saved access proofs, wing order, crossing, optional events, skyline and final approach. Adapt the guidance, archive and vow entry points. Preserve the ending choices and attach the HQ return after the existing coda.
- **Pass when** both wing orders reach the heart in a continuous push and across multiple extractions. Test death between proofs, skip every optional event, then take every detour, both crossing choices, all keeper treatments and both final approaches. Confirm the skyline precedes the front and the front ends before the final arena.
- Replay low and high corruption, each recall, ward and pulse, a boss death, resume at the heart, both endings, coda reload and post-clear vows. Compare baseline warning shapes, attack sequence and timing for identical inputs, shared shaders, arena, audio, text and camera. Require zero extra hordes, no ordinary extraction granting a clear and exactly one ending update. Verify the next HQ knight and subsequent heart render at normal scale.

### M8 — Validate the release candidate

**Requires** M7.

- Revisit only problems observed in play. Profile HQ idle and transitions as well as heavy fights. Inspect legibility, animation, sound balance, controller prompts, reduced motion, aspect ratios, focus recovery, saves and the desire to make another trip. Measure the design targets of roughly **1–3 minutes per encounter** and **3–8 minutes per typical expedition** with humans. Record optional longer pushes separately. Do not pad short routes.
- Add candidate-specific packaging checks for both scenes, content, current probe logs, actual shutdown and notices. Retain checks for the five original route cases where applicable. Require new evidence for shorter legal routes instead of forcing four drafts on every trip. Verify a clean-machine offline install, update from an older save and fallback to a separately backed-up compatible build and save.
- **Pass when** the unpacked Windows candidate completes the M4 and M7 matrices with no release-blocking exceptions, missing references, data loss or reproducible softlocks. Compare frame-time percentiles, allocations, memory trend and portal delay against M0 on the same hardware without captures. Resolve material regressions and remaining shipped warnings. Verify asset rights, required credits, private-source exclusion and independent restore before distribution. Obtain owner review of the experience.

## 5. Scope and decisions for review

The design sets ceilings. Start with the existing three layouts, two encounter types and one playable knight. Expand toward three knights, up to six configurations or up to five encounter types only where testing justifies them. Keep permanent Veil Scars, dedicated training and resting buildings, additional regions, weapons, procedural layouts, extensive crafting and calendar simulation outside the critical path.

| Proposed choice | Why it is the smallest useful test | Reconsider if |
| --- | --- | --- |
| Separate HQ scene, one Heart load per expedition | Keeps autonomous presentation independent of combat and preserves the same live fighter on continuation. | Measured deployment latency or memory churn harms frequent returns. Profile initialization before considering preload or additive scenes. |
| Fixed Nave → Orchard slice, return after two | Tests accumulated risk, a different arena and a real bank transaction with existing art. | Players cannot evaluate the choice. Improve the preview and costs before adding locations. |
| Successful objectives unlock persistent routes | Supports short trips and both wing orders while keeping story beats ordered. | A fresh late departure cannot reach the finale fairly. Adjust staging and earning opportunities outside Vesper. |
| Free founder recovery, reduced objective-based failure XP and no abandon reward | Keeps failure recoverable and discourages deliberate loss. | Players prefer intentional defeat or avoid experimenting. Adjust the economy before adding penalties. |

**Approval boundary.** The owner authorized M0 through M4 and a Windows build for personal evaluation. Leave further development pending that review.
