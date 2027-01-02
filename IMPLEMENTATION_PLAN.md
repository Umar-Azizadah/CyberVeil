# CyberVeil implementation plan

**Approved design, pending implementation.** [Game design](GAME_DESIGN.md) governs the new four-knight guild run. [M7 Windows review](#m7-windows-review) records the existing campaign. The approval covers the direction, not a claim that any redesign work has shipped. M8 balance and release validation remains a separate owner decision.

[Redesign sequence](#guild-redesign) · [M8](#m8--balance-replayability-and-release-validation) · [Verification record](#verification-record) · [Historical audit](#1-audit-of-the-existing-game)

## Guild redesign

Use the existing Hollow Nave and Heart scenes, one active rig and the current model. Keep the order's journey through both wings, crossing, Spine and Black Heart. Preserve Vesper, warnings, balance and both endings. No Guild Beacons, mid-expedition rotation, extra memorial features, inheritance or personal leveling systems. The steps below are unverified work in dependency order. Values in the design guide are starting hypotheses for owner playtests.

### 1. Prove the run boundary and a named purchase

- Version the ledger before modifying saves. Give each recruit a stable identity, archetype, living state and own purchased techniques with evolution choices. Remove service, specialty ranks, winded progression and universal power ownership from the new schema. Preserve existing slots and backups. Test legacy import on copies. Do not silently assign old guild ranks to an arbitrary knight or discard a live campaign. Keep a compatible resume path or an explicit choice to start fresh.
- Start with Firstborn and Veylith. Put both Riftbinder and Ascendant in Muster, each hireable once in either order. Test all four alive together, both recruitment orders and a fallen archetype with another hire still available.
- For the first playable proof, bank the Nave, buy Iron Moon for Veylith, equip a shared relic when affordable and deploy Firstborn. Only Veylith has the technique. Buy the same technique for Firstborn on a later deal and evolve the two differently. Reload, change the lead and verify ownership on each combat rig.
- Continue carries the same knight, support, wounds, Veil, cooldowns, build, charge and pending rewards. Extraction settles once. Death or confirmed forfeit removes only the lead and their techniques plus pending proof and cargo. Surviving purchases, shared relics, treasury, headquarters, secured objectives, corruption and shop state survive. No inheritance, replacement or farmable retry.
- **Pass when** a lone survivor can retry with zero money, the final death causes immediate failure even with an affordable hire, both endings count as success and retirement closes the run. Quit resumes the same attempt. Test a new run after each outcome. Preserve only archive and discovery records, settings and tutorial history.

### 2. Give each knight a distinct combat role

- Retain dual axes, Blink, Perfect Blink, ripostes and Veil Surge. One signature input and one support call. Reuse Phantom's traversal for Veylith and Gravity's gathering for Riftbinder. Remove universal casts, stale bindings, prompts, shop gates and power checks. Decouple shrine seals and story proofs from the old ability flags. Test both wing orders without either specialist.
- Firstborn tests stagger, overhead double-axe commitment and guard-breaking support. Veylith tests reduced Blink cooldown, phasing, valid anchor return and decoys. Riftbinder tests longer reach, pull and crush, and a returning spectral support axe. Ascendant tests charged launch on small enemies, manual airborne dive and a summoned diving strike.
- Select lead and one other living supporter at the Portal. Brief manifestations leave control with the lead. Award meter per connected action and perfect dodge, with no recursive grants from secondary hits. No AI party or mid-stage replacement.
- **Pass when** all 12 ordered pairs and four solo cases work, stationary bosses cannot be displaced, vertical targets settle safely and calls, death or transitions leave no stuck targets, cameras, duplicates or cooldown exploits. Regression-test original finale behavior before enabling any changed player actions there. Escalate conflicts with the protected encounter.

### 3. Deliver the randomized Armory and evolving builds

- Replace the legacy fixed links and shared rank stock in CampaignShop and HollowNave. Each fresh shop gives every eligible living recruit a named technique offer, including reserves, alongside guild relics. Use stable owner and item IDs. Give new hires an offer without refreshing other slots. Preview the actual recipient, effect, price and irreversible choice at purchase.
- Deal without redundant entries when alternatives exist. Weight unseen, usable items and track missed evolution opportunities per owner. Never force an exact pair. Suppress capped, mutually exclusive, invalid and already owned offers for that owner only. Allow a later copy for someone else. Resolve exhausted pools without loops.
- Save rolled stock, prices, reservation, paid rerolls, ownership, history and circuit use atomically. A banked objective grants exactly one new visit. Reload, UI navigation, swapping, loss and stale purchases cannot create new stock. Retire dead owners' offers. Verify a lone survivor can still shop.
- Prototype short, action-triggered Iron Moon orbits with Crescent and Eclipse alternatives. Add contrasting chain, mobility, defense, heavy and resource techniques. Evolution is one permanent purchase decision for one owner. No XP, mastery, service tracks or prerequisite trees. Keep Fracture optional.
- Test simple relics alongside transformative, defensive, risk-reward and rare effects. Keep relic ownership, equipment, awakenings, circuits, corruption and facility benefits guild-wide. No mandatory pair bonuses. Preserve powerful combinations while blocking self-triggering copies and unattended orbit refreshes.
- **Pass when** controlled seeds reproduce every offer and reroll after save recovery. Inspect distribution per living owner, repeated declines, rare availability, branch access, full racks and low funds. Compare recruiting both knights with specializing early. Test one affordable purchase on the first safe return. Verify spectacular attacks still leave threats readable.

### 4. Connect the Nave to larger expeditions

- Make repairs visible on existing facilities. Tie the forge to offer control and the Portal to secured wing proofs. Test optional salvage or reroll investments beside a combat purchase. Keep one currency and show the downside before spending a circuit.
- Prototype a branching Orchard route and a Lung hazard bypass before expanding other regions. Change enemy roles, arena goals, traversal, quiet discoveries, escorts, ambushes and flank pressure. Reconnect at clear landmarks. Show stakes at the existing extraction decision. Never charge a new shop visit for an optional room or reward a repeated objective.
- **Pass when** each route changes a fight or discovery, either approach can reach the objective with every knight, and support, loot and proof survive continuation and safe reload. Check navigation, camera, airborne recovery, distant survivors and readable elite attacks. Preserve the exterior reveal and unchanged Black Heart.

### 5. Windows review before balance

Run focused ledger and combat tests, check Unity compilation and Console, then package and test the unpacked player with isolated fresh, returning and migrated profiles. Cover both wing orders, optional routes, keeper choice, recruitment, shop persistence, all loss outcomes, restart, input and audio ownership, protected finale and both endings. Compare real footage of the same encounters across builds. Record what was actually observed, package location, regressions and owner feedback. Do not claim a new checkpoint based on M7 evidence.

### M8 — Balance, replayability and release validation

**Pending separate approval.** Start with the redesigned Windows review and observed owner playtests.

- **Economy and replayability.** Record seed, stage, stock, offers skipped, purchase order, reserves, rerolls, corruption decisions, knight usage, deaths and fragments stranded at the finale. Compare cautious, upgrade-first and early-recruit runs on matching seeds. Inspect whether a single owner, automatic damage loop, reroll policy, rare item or deliberate death dominates. Verify a first-stage loss still leaves a playable path. Adjust stock guarantees, then prices and optional bounties before changing combat. Preserve the finite reward cap and never rebalance Vesper to fix an upstream problem.
- **Human playtests.** Watch fresh and returning players separately. Measure fight duration, exploration, detour use, headquarters time and total campaign length separately. Compare orbit uptime, active and passive damage, missed activations and visibility of incoming threats. Preserve exceptional combinations that reward active play. Include controller, keyboard and mouse, all shake settings, deaths, last-knight decisions, a restart and a second build. Require players to explain one tell, a synergy, an irreversible cost and why they risked or banked the haul. Treat universal risk avoidance, mandatory bonuses, forced grinding, unavoidable losses from stock or indistinguishable builds as reasons to revise.
- **Regression and packaging.** Keep original Heart story tests and a frozen M5 suite. Update the campaign driver to buy through real HQ input and fail on any field draft. Compare frame times, allocations and memory trends against the M0 and M5 references without capture overhead. Exercise the transition and migration matrices, both endings, both wing orders and repeated fresh campaigns in the unpacked Windows player. Inspect fog, trails, dense attacks, focus recovery, controller navigation, small screens, audio and lighting. Verify clean-machine offline start, notices, content rights, slot isolation, backup restoration, shutdown and missing references.
- **Pass when** no reproducible softlocks, duplication, resurrection, lost secured state, serious performance regressions or release-blocking faults remain. Prove at least two viable builds and meaningful use of both extraction and risk in observed play. Obtain owner acceptance before distribution.

## Historical baseline through M7

The remainder is a record of past builds and earlier plans. Earlier instructions about one hire, fatigue, shared ranks, mandatory relic pairs, shrine powers and service are superseded for new work. Keep those details only for provenance, migration and legacy regression tests.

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

**Engineering checks passed in `0a0365a`.** M0 `4af88f3`, M1 `ac07b7b`, M2 `2c0d034` and M3 `06845d4` precede this checkpoint. Recruitment, spending and campaign expansion are outside this build.

- Unity 6000.7.0f1 Mono x64 player `37e0b696b0324783a9f9dcbc4abe275f` was built in the restored workspace. [package_guild.py](Tools/Colossus/package_guild.py) verified 141 files through extraction. The local archive is `Build/CyberVeil-M4-Windows-x64.zip`, SHA-256 `9b40e8154fd8034286898a2200ecbfe5f8931a3fd9d828b5b38ed4f21d4c6399`. The unpacked executable and controls are in `Build/CyberVeil-M4-Review/CyberVeil`.
- The Editor and unpacked player each passed 20 mixed deployments and returns. A real sentry kill at zero funds led to free recovery. A short extraction banked 3. A subsequent Orchard death lost 3 while retaining the bank. A full return added 8 and retained Phantom. The other cycles exercised pause, suspend, confirmed abandonment and clean redeployment. Inspected death advice, two results, losses and the knight in the cradle in Game View.
- In `Build/M4UnpackA0Mixed.log` the player logged 20 unique receipts. HQ cycles 5–20 held at 105 objects, 40 meshes, 80 materials, 29 audio sources and 38 clips. Allocated memory varied between 380.2 and 381.9 MB. The Editor reported 105 objects, 56 meshes, 180 materials and one active camera and listener at the final return. Runtime ownership checks and a code review covered subscriptions. No direct event subscriber census was taken.
- Four additional suites passed in 14 unpacked launches (`Build/M4-Restarts/summary.json`). Reopened draft, evolution, decision, Orchard entry, results and reconstruction across processes. Tested repeated receipt viewing, no double grants, free recovery, pad movement, mouse portal selection, held input, focus loss, failed load and retry. Run [check_guild.py](Tools/Colossus/check_guild.py) with the unpacked executable and a fresh output folder to repeat.
- The tested loop finished without a runtime fault. A later Editor Build and Run action logged a callback unregistration assertion at `UnityEditor.BuildPlayerWindow.BuildPlayerAndRun`. Its cause remains unverified. Use the packaged player for review. Human readability, pacing, controller feel and the appeal of extracting versus continuing remain open for the owner.

### M5 combat and encounter variety

The owner requested fewer, stronger enemies and more impact. The first deployment offers the Orchard. Subsequent seeds exclude the previous offer, including after a short extraction. The second encounter stays fixed across restarts. Both assaults bank 8 fragments total. The Glass Crown hunt banks 9. Death still loses the 3 carried from the Nave.

| Encounter | Base reinforcements | What to watch for |
| --- | --- | --- |
| Nave assault | 6 then 8, previously 7 then 10 | The sentry lesson keeps its original tuning. Six kills earn the first evolution. A matching relic brings its linked evolution to the first slot. |
| Orchard of Glass | 8 then 7, previously 11 then 8 | Leaping flanks, hammer and Crown. Draw the charge into crystal. |
| Red Lung | 8 then 7 | Shield pairs cover bats. A late Blink turns a vent. Get behind the braced Costal Guard. |
| Glass Crown hunt | 4 escorts and one elite | The Crown can make a second pass from full health. Breaking its charge cancels the return. At two corruption an escort can repair it. |

- Reinforcements exclude resident defenders. Each wave gains one at corruption 1–2 or two at 3–4. Two attacks may commit at once, rising to three in wing assaults at corruption 2+. A live vent reserves a slot. Guild fighters use about 28% more life and deal about 12% more damage. The hunt Crown has 60% more life than its original version and hunt enemies deal about 15% more damage. Furnace damage, player timing and Vesper remain unchanged.
- The shrine, second relic and safe seal cast now precede the wing combat. The cap ends without an unusable evolution. The hunt counts its elite once for growth. The existing six evolutions and eight relics keep their unlocks. Campaign access remains separate work.
- Axe hits use the strongest contact in a sweep. Directional recoil returns over 153–218 ms of unscaled time, capped at 0.25 m. Flashes and gold kill sparks remain visible when shake is disabled. Cycle Full, Reduced and Off with F2 or RB in pause. This setting affects guild play.
- Saves move to schema 7. A verified `.pre-v7` copy protects M4 saves before replacement. Keep the original folder if switching between players. A partially cleared M4 Orchard can still use its shrine after the fight.
- Private Windows build `b754fcb7a3094013a60a25f0fe1c3758` used Unity 6000.7.0f1 in the restored project. Verified 141 packaged files. Local player `Build/CyberVeil-M5-Review/CyberVeil/CyberVeil.exe`, archive `Build/CyberVeil-M5-Windows-x64.zip`, SHA-256 `1d1c30a1acce1fdc0e39b7a1a7bcc02570e32fb381c785ef0484f75ef188578f`.

**Verification for `ab22afa`**

- [Guild checks](Tools/Colossus/check_guild.py) passed 10 suites in 22 launches of the unpacked build (`Build/M5-QA/summary.json`). The 20-cycle session returned 20 distinct receipts. HQ cycles 5–20 held at 105 objects, 40 meshes, 80 materials, 29 audio sources and 38 clips. Covered both deaths, short and full banking, suspend, abandonment, reconstruction, failure and retry at the portal, and relaunch at the Lung shrine and evolution. A separate M4 executable wrote a real first decision. M5 carried that build into the Orchard, banked 8 and preserved a byte-identical backup (`Build/M5-upgrade-M4.log` and `Build/M5-upgrade-M5.log`).
- Inspected live Editor frames of the opening sentries, first relic pairing, threat previews, Lung shields, vent counter prompt, charged hits, Crown hunt and return. The Editor finished the Lung and hunt loops. Unpacked players exercised a reversed vent, piston counter, second Crown pass, maximum corruption and all three camera settings via virtual pad. The test driver supplies combat actions. Physical controller comfort remains a human check.
- The Lung runs recorded 41 contacts at a median contact frame of 33.3 ms and 40 at 8.3 ms. Both included charge and riposte and peaked at 0.245 m. The accelerated decision-making of the test driver produced 27.5–31.0 seconds of active play for the fresh two-room Lung runs, plus 9.2–9.8 seconds of other in-expedition time. The hunt run took 27.7 seconds active plus 8.1 seconds of other time. These measurements exclude the initial HQ and loading. The driver attacks continuously and reacts to internal windup values.
- The [Heart checks](Tools/Colossus/check_heart.py) exercised 4,000 guild plans across first visit and three previous offers, schema fixtures, all evolution ranks, empty casts, shield flanks, projectile spacing, guardian recovery, virtual controller input and 72 Lung views with 19 occlusions. Both wing orders completed Vesper and the opposite endings. Two concurrent players initially shared a timestamped capture folder. Use `Build/M5-HeartIsolated/summary.json` for separate East and West evidence and `Build/M5-HeartFinal/summary.json` for the death-and-retry trial. Separate legacy impact probes passed heavy and combo recovery at both frame rates.

**Owner review remains open.** Check whether a new player can name an attack tell, explain a relic pairing and predict the price of awakening. Compare shake comfort and time real encounters against the 1–3 minute goal and typical trips against 3–8 minutes. The automated routes are much faster. Confirm those observations before tuning for M6.

### M6 Windows review

**Play the private build** in `Build/CyberVeil-M6-Review/CyberVeil`. Launch `CyberVeil.exe` and see `PLAY.txt` for controls. The portable copy is `Build/CyberVeil-M6-Windows-x64.zip`. Unity 6000.7.0f1 produced Mono x64 build `1b0a496724304274b4ae2cb80f9f5f7d` in the restored project. Verified all 141 files through extraction. ZIP SHA-256 is `79edfb9bf8ab926d096db450ce8c31583649bc3bac839f9f188423a3cf4da70a`.

| Checkpoint | Verified result |
| --- | --- |
| M6.1 · `5e0c1ce` | Schema 8 lives in `Heart/Order`. Verified archive import from four v7 states, byte-identical originals, interrupted writes, duplicate settlement, locked objectives, permanent losses and restart. |
| M6.2 · `c87fbf1` | Played the sentries, continuous waves, both shrine lessons and both optional fights. Reloaded a second wave in a new process. Carried health, Veil, build, corruption, cooldowns and pending fragments into the bonus. |
| M6.3 · `4489e1d` | Unity passed legacy, campaign and shop self-tests. Checked 1,000 seeds per wing, then cleared the Crown with Split Bell and Toll and the Lung with Afterimage and Backdraft in Windows. Third socket and voucher tests use fixtures. |
| M6.4 · `668110f` | Inspected zero through three live knights, the reused court, Muster lanterns and Armory. Exercised hiring, selection, retirement, death before income, last-knight forfeit, extinction with five fragments and clean restart. A Unity fixture tested veteran loss, retained purchased ranks and a winded solo deployment. |
| M6.5 | Inspected live Editor HUD, purchase and awakening previews, Lung counterattack, Crown victory, founder killed by Glass charge, vacant post and Warden retry. Adjusted the return walk to reduce overlap. The last shop explains the review boundary and disables reservations. |

Run [check_campaign.py](Tools/Colossus/check_campaign.py) with the extracted `--exe`, an unused `--out` directory and `--jobs 5`. The review run in `Build/M6-QA/summary.json` passed 14 scenarios in 21 processes through shutdown. UI walkthroughs logged 23 unique receipts across profiles, comprising 12 extractions, two combat deaths and nine confirmed forfeits. Separate field fixtures and suspension are excluded.

- A six-launch sequence reloaded the shop, wing decision, hunt entry, bonus decision and pending result. Reviewing the receipt left ten fragments. Buying the reserved Toll rank left seven. An alternate loss kept one fragment and the Bell, dropped the five at risk and left Phantom unsecured. The Warden had to regain it. The safe Orchard return left six fragments.
- Checked camera, listener and input ownership, mouse portal selection, held input, failed load and retry, focus pause and suspend. Three consecutive extinction and restart cycles in one process returned to 103 court objects and 29 audio sources each. After warmup, allocated memory at two-knight returns ranged from 393.5 to 395.1 MB.
- Recorded 383 impacts including charged hits, ripostes and both spells. Peak kick was 0.246 m. The separate Heart build passed East and West through Vesper, Pad and Soak in `Build/M6-HeartQA`. Vesper and later campaign stages are outside the M6 route.
- QA uses virtual input and a combat pilot. The Editor supplied HUD captures and cursor checks. Hidden players supplied camera renders. Compilation passed with existing warnings. Concurrent runs cannot establish desktop frame rate. Human review remains open for pacing, physical controls, the first hire versus a linked purchase, and whether to extract or take the extra risk.

### M7 Windows review

**Blink follow-up.** UI source checkpoint `e955c56` was followed by `ae31648` for Blink. The local `Build/BlinkReview/Unpacked/CyberVeil` package passed travel, opening and counterattack checks. These checks covered the legacy campaign only.

**Contextual UI review.** Local Windows build `9fe1651d7407474cbb65cf5d396e368e` is in `Build/UXReview/Unpacked/CyberVeil`. It includes the working copy's headquarters and Armory changes. Muster separates role selection from inspection. The portal shows objectives, stakes and rewards. First-expedition prompts follow the opening story, and pause keeps detailed combat help under Controls. Verified 141 packaged files and six unpacked scenarios in 12 launches (travel, opening, roster, chain, funds, checkpoint). See `Build/UXReview/Checks/summary.json`. This pass did not repeat the full M7 campaign suite.

**Hollow Nave sanctuary revision.** The elevated court now frames the Muster pavilion, forge and ivory portal between Veymar's drive ribs and amethyst growth. Mouse users can click the facilities, their labels or the knights. Directional navigation reveals the action guide. The campaign and Vesper encounter are unchanged.

The local Windows review build `fec544a861564eb7b91c2f8cf5cb089a` includes the working copy's Armory UI. Launch `Build/SanctuaryReview/Unpacked/CyberVeil/CyberVeil.exe`. The package verified 141 files. Travel, opening and roster passed on the unpacked player with disposable profiles. See `Build/SanctuaryReview/Checks/summary.json`. In Play Mode all three buildings, three labels, two knights and Order opened and closed by simulated mouse input. The 1920 × 1080 capture is `Build/Hollow-Nave-Sanctuary.png`. Full campaign verification below belongs to the previous build.

#### Earlier M7 checkpoint

Launch `Build/CyberVeil-M7-Review/CyberVeil/CyberVeil.exe`. The controls are in `PLAY.txt` beside it. Unity 6000.7.0f1 produced Mono x64 build `4480cd033a044de59d15abf3f6de2914`. The private archive `Build/CyberVeil-M7-Windows-x64.zip` passed extraction and hash comparison for all 141 files. ZIP SHA-256 is `bce07b313d5f9598e80ecceab96af4837337a4aa1a7eb5f0e25c337efb90eaf2`.

- **Campaign.** `5694ec7` and `34e1a86` connect both wing orders, the keeper, crossing surge, Spine and Black Heart. Schema 9 backs up an M6 order before its first migrated write. A prior M7 test player took a copied M6 QA order through victory. Editor storage, campaign, shop, draft migration and frontier tests passed. The frontier test simulated proofs for 1,000 seeds per wing order with safe, risky and mixed policies.
- **Windows.** With `4854397`, [check_campaign.py](Tools/Colossus/check_campaign.py) passed 21 scenarios in 39 launches from the unpacked build. See `Build/M7-QA/summary.json`. Safe and full-risk runs in both orders reached both endings. Safe runs kept 25 fragments. Full-risk runs earned 35, spent 13, used the voucher, recovered three memories and reached four corruption. An alternate encounter seed covered declining the gift. Two successive deaths at Vesper left one survivor and then none. A seven-launch test resumed at the crossing decision, gift, Spine checkpoint, altar, coda and victory record with a single ending credit.
- **Presentation.** `db6d798` keeps the original health bar and uses [Argent](Assets/Scripts/Colossus/Argent.cs) for silver pen strokes, gems, icon engravings and soft contrast. The scaled IMGUI views use installed serif fonts with fallbacks. Inspect the route with Tab or View. Pause to inspect relics, then use Tab or View for controls and evolution effects. Live Editor checks included a narrow-height 944×418 view during iteration and 1920×1080 in the final pass. See `Build/M7-Visuals` for local captures, including the Armory, extraction comparison, keeper, Vesper, recruitment and memorial.
- **Regression and limits.** The separate Heart player passed West, East, Pad and Soak after the redesign in `Build/M7-ArtHeartQA`. Editor transitions occasionally warned about a missing audio listener during the scene handoff. Arrival checks found one active listener and the Windows logs lacked that warning. Legacy build warnings remain. The pilots used disposable profiles and virtual input. The Editor supplied UI captures and hidden Windows players captured the live camera. Neither verifies physical controls, subjective pacing, clean-machine font availability or frame-perfect equivalence with the original encounter.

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


## 2. Historical campaign slice

**Review target.** Test whether losing a specialist changes the next purchase while leaving the surviving knight a viable build. Use the [campaign rules and tuning table](GAME_DESIGN.md) for prices, slots, fatigue, threat levels and progression. Keep the previous M5 player available. M0–M5 above describe the existing player. The original audit remains historical context.

### What changes in M0–M5

| Existing checkpoint | Retain | M6 adaptation |
| --- | --- | --- |
| M0 baseline | Restored workspace, owner assets, Heart reference player, both ending captures, attack and performance probes | Freeze a separate M5 player and v7 fixtures. Keep the original Heart path for regression and old saves. |
| M1 durable settlement | `ExpeditionStore` envelope, revision checks, verified backups, candidate validation, `GuildLedger` receipts | Add a campaign inside the profile. Replace founder-only validation, fixed two-depth payout and founder recovery with roster membership, unique claims and terminal states. |
| M2 Hollow Nave | `HollowNave`, `NaveDiorama`, `GuildTravel`, one camera, one audio owner, portal transition and focus handling | Keep the gold portal on the right, workshop behind the floor and oath station on the left. Reuse the left station's mesh where appropriate. Replace reconstruction behavior, prompts and poses with living recruits and a memorial. |
| M3 linked encounters | `PrepareFight`, `StageEncounter`, `QuietRank`, `SafeClear`, cooldown carry and single live knight | Start at the current frontier. Separate story stage, physical room and encounter ordinal. An optional fight may reuse the same room with new defenders. Reload only local actors and hazards. |
| M4 return loop | Death cause, result, acknowledgment, archive, recovery from interrupted writes and repeated deployment tests | Commit permanent death once. Switch to a living knight or end the campaign. Remove free recovery, failure XP and the old abandon escape. Keep the original M5 player available separately for historic saves. No revival action exists in the proposed campaign. |
| M5 combat | Formations, role limits, named keeper, hunt targeting, shrine lesson, counters, impact, pause controls, effect masks and links | Swap random second destinations for a seeded frontier with player choice of first wing. Move effect ownership to the Armory. Preserve combat triggers. Replace reward screens with automatic progression between ranks. |

### M6 playtest walkthrough

1. Start with the founder and one living reserve. Select the founder and play the sentry exchange and both waves without a draft or evolution page. A safe return creates one five-fragment receipt and one four-offer shop.
2. Use a known seed with Split Bell. Buy it, equip it, reserve Toll and compare both knights. Close the game. Confirm identical offers, one fragment, reservation, specialty previews and loadout on relaunch.
3. Deploy into the Orchard. Teach Phantom at the shrine, open the seal and clear the assault. Confirm that the founder's Toll link works and no menu has interrupted a wave. Compare two separate test profiles from this point.
4. Extract on one. Check six fragments, one wing proof, retained Phantom, one service mark, a winded founder and the reserved rank. On the other, accept the Crown hunt at current life. Die after the charge. The founder's memorial, one fragment, Bell, unspent stock and reserve remain. No proof, Phantom, payout or shop refresh. Repeat with a successful hunt to verify nine additional fragments settled together.
5. Retry as the reserve with Backdraft, the same Bell and the same objective. Recover progress through play. In a separate test lose the last knight, then confirm a clean new campaign. Demonstrate the difference between losing a specialist and losing a run.

## 3. Historical technical design

### Save ownership and migration

Use the current two scenes, a single file per slot and existing write protocol. Keep names where practical. The existing C# type `ExpeditionRun` becomes the active sortie snapshot. Its name need not dictate the player's meaning of “run”.

| Owner | Data and invariants |
| --- | --- |
| `ExpeditionData` | Profile settings references, archive and seen introductions, memories, unlocked content, endings and revisions. One current campaign and a compact last result. Existing PlayerPrefs settings stay put. |
| New serializable campaign record | ID, seed, rules version, status, secured objective IDs, first and last wing, powers, staged narrative flags, roster, selected ID, treasury, stock, purchase ranks, owned/equipped/awakened masks, sockets, corruption, one-time flags and latest receipt. No duplicate mutable wallet on the profile. |
| Knight record | Unique campaign-local ID, role, service, winded flag, alive or dead and cause. Never reuse an ID. Death is irreversible. Existing `run.fallen` identifies defeated **enemies** and must never become the roster. |
| `ExpeditionRun` | Attempt ID, knight ID, stage, room, encounter ordinal, fixed offer, checkpoint, effective build, starting powers, local currents, pending proof, cargo and combat snapshot. Shop changes are illegal during deployment. Keep transient effects out of disk state. |

- Introduce a new envelope version only after migration tests. Schema 7 currently stores `secured`, `founderXp`, `founderFallen`, learned powers and a nullable active attempt on the profile. Do not silently reinterpret them as a new campaign. On first opt-in, verify a byte-identical backup and create the campaign in a separate slot. Import only approved archive, tutorials and content flags. Keep the original slot usable by its matching older build, including mid-draft, fallen founder and unacknowledged receipts. Show this choice in plain language. Never require abandonment or overwrite. Reject newer versions and preserve damaged files. Keep tests for prior schema migrations.
- Extend the existing validate → clone → apply → verify → publish transaction. Require matching revision, campaign ID, action ID and expected phase. Deployment commits the chosen knight, route, rolled content and loadout before loading. Retry a failed scene load with that snapshot. Persist each purchase, reroll, reservation, equip, recruitment, darkened circuit, decision, death and ending before revealing success. A failed write freezes that decision for retry. On ambiguous success read back its receipt.
- Use one claim per campaign and stage, bundling the optional bonus into that transaction. During the expedition, record clears as pending. A duplicate end callback, receipt review, load or failed mission never pays. A successful extraction also updates service and fatigue, commits powers and opens the next shop exactly once. Death commits the tombstone, drops pending rewards and preserves the prior shop. No death receipt may be treated as a suspend. Check lethal damage before accepting a same-frame clear.
- Suspend at safe boundaries. Resume with the same actor and checkpoint, enemy set, wounds, seed and liabilities. A forced close mid-wave replays that wave from its last committed start. Keep the same unresolved encounter and no fresh stock. Explicit forfeit kills the deployed knight. A saved death or terminal result cannot roll back via normal Continue. No anti-tamper service. Confirm retirement separately from quit. Create a new campaign and its initial state atomically before replacing the active pointer.

### Combat integration

- In `Pilgrimage.Guild`, `.Awakening`, `.Waves` and `.Expedition`, decouple the lesson from `drafts == 0`. Store sentry completion explicitly. End the lesson once and feed the first response directly. Remove campaign calls to `OfferRelics`, `OfferEvolution`, `MendInstead` and draft-driven saves, including returning deployment, shrine, fork and pre-Spine paths. Replace saved rank offers with an automatic safe checkpoint and next-wave announcement. Keep lethal, projectile, vent, delayed-hit and keeper checks. Leave the historical test flow callable separately.
- Retain `Harvest` for streaks, Red Feast, Veil and counters. Disable kill-XP accrual, the growth bar and prompt scheduling for campaigns. Reuse `Rank`, `Linked`, `GrowthText`, `GrowthLink`, sigil art and existing effect code. Project six capped two-bit ranks including the chosen specialty into `run.growth`. Copy equipped bits into `run.relics` and their intersection with awakened bits into `run.awakened`. Never write personal bonus ranks back to purchased ranks. Keep generated damage secondary. Test heavy splash, fracture transfer, Surge repeats and kill chains for recursion.
- Separate `Learned` in combat from profile discovery. The selected knight may use the order's secured powers plus this attempt's shrine grant. The shop uses the existing `Pool` gates with archive memories and secured powers. The seal still requires its local shrine. Prevent field scripts from mutating campaign corruption, offering a cleanse or silently promoting a temporary power on death.
- Replace M5 assumptions in `GuildZone`, `GuildRanks`, `GuildLesson`, `NextResponse`, `CheckObjective`, `WriteSnapshot` and `TryContinue`. A small explicit encounter definition should supply room, entry, active actors, rank count, proof, hazard rules and optional successor. Split local wave completion from secured stage flags. On same-court continuation clear local enemy defeat IDs, pending attacks and wave flags only. A hunt must activate f5 and its escort once, with no shrine replay or second proof. The Lung bonus must not respawn the Costal Guard. Preview the exact formation from the same seed and pressure used by spawning.
- Restore existing authored crossing and Spine controls selectively. M5 disables `TickSpine` during guild play and confines movement to the early courts. Do not remove these guards globally. Hand off at explicit stage boundaries, including the skyline reveal. At the Heart, leave the normal campaign wave director and guild damage modifiers inactive. Use the original `SpineCleared` gate, checkpoint 4, threshold, camera, warnings, audio, ward, recall, pulse, balance and end sequence. Pass legitimate corruption and last secured wing to the original rules. Preserve `Camp(5)` and the altar after a kill. Record an ending once after the original choice, resume the coda on interruption, then close the campaign. No normal reward or reconstruction there.

### Guild and shop integration

Keep the current immediate-mode panels and navigation. Extract only shared descriptions and eligibility from the draft view. Let the workshop call a small deterministic stock generator and ledger operations. Keep route, shop, recruit and visual random streams separate. Derive stock from campaign seed, shop index and roll index, then save the actual offer IDs, prices, sold slots, reservation and allowance. Revalidate costs, prerequisites, cap, stock identity and ownership on each action. No auto-equip over a full socket. A preview must show which knight gains a rank, the next attack change, darkened lamps and balance after purchase.

Put the selected knight in the foreground. The reserve waits or trains, a winded knight rests and a fallen knight leaves an empty stand with a dim record. Use the same rig, short authored paths and existing materials. The station offers a single identified recruit, never a revived founder. Make the first affordable shop action optional. Display a summary of banked and lost resources before moving focus back to the order. Show an explicit terminal summary at zero living knights. Keep the menu operable without a selected actor.

## 4. Earlier milestones and evidence requirements

M0–M7 below record the milestone acceptance criteria. See the verification record for measured results and remaining checks. M8 remains proposed.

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

### M6 — Prove one campaign across multiple expeditions

**Implemented for review.** Each step depends on the previous one. The M5 player remains available separately.

| Step | Deliverable | Acceptance and verification |
| --- | --- | --- |
| M6.1 | Profile, campaign, expedition and knight records. New campaign, loss, settlement and archive boundaries. | Round-trip all phases with Unity serialization. Test v7 onboarding from live, pending, fallen and completed saves without altering the originals. Inject file failures and duplicate callbacks. Confirm a paid stage cannot pay again and a dead ID cannot return. |
| M6.2 | Continuous combat and automatic wave checkpoints. Project a fixed test build onto either knight. | Play the sentry, a wing shrine and both ranks. No field build pages, XP stalls or premature clear. Verify pause, save, reload, empty casts, spells, dodges, heavy and riposte contacts, links, cleared hazards and carry. Compare M5 timings, attack budgets and shake. |
| M6.3 | Armory and campaign treasury. Four offers, rank purchases, sockets, activation, reroll and reservation. | For at least 1,000 seeds per wing order, verify a first pair linked to a living knight, uniqueness, gates, affordability, exclusions, deterministic reload and no stock changes on losses. Exercise sold-out stock, no funds, cap, swaps, full sockets, duplicate clicks, voucher, one darkening per shop and rank overlap. Demonstrate two distinct working combinations in real fights. |
| M6.4 | Living order, single recruit, service, fatigue, permanent deaths, memorial and restart. | Inspect the diorama with one, two, three and zero living knights. Check selection, occlusion, animations, controller focus, confirmation and last-knight warning. Test founder death before first income, recruit once, veteran loss, no-cost transfer of purchased effects, winded solo deployment, extinction with money, retirement and restart. No resurrection or passive income. |
| M6.5 | Integrate the Nave, both first-wing choices, their bonuses and a return to the next shop. End the test slice explicitly before unfinished stages. | Execute the walkthrough in section 2 on separate profiles in Editor and an unpacked Windows build. Include safe and risky wins, bonus loss and retry, same-room hunt, no stale actors, one camera/listener, focus and input ownership, power loss at each boundary and a second campaign. Verify 20 round trips across test profiles. |

**Review gate.** A new player can identify a linked purchase, show who owns it, predict the next corruption cost and explain exactly what will be lost by pressing on. Watch at least one voluntary extraction and one deliberate risk. If everyone buys the recruit first, compare its opportunity cost with a working early synergy before adding more systems.

### M7 — Finish the finite route through Vesper

**Requires** accepted M6 slice, including tested death and spending rules.

1. Enable both wing orders across deployments, the crossing, one optional surge and the Spine. Secure proofs only on extraction. Restore the existing safely staged discovery paths for Touch, Roots and Iron. Keep the keeper scene and narrative choices. Adapt any reward that changes a build into a pending HQ choice, with existing combat effects applied on the next departure. Keep the old conduit and vow variants unavailable in the new run until they respect the campaign budget.
2. Verify every entry in both orders with all three optional challenges taken and all skipped. Test death before each proof and during every bonus. Check the single voucher, all income totals, seed stability on retry, access after restart and identical skyline ordering. Ensure a clear cannot replay a fight for fragments. Test each optional pressure variant within the announced budget. Verify that changing purchases or rerolling cannot change the combat seed. Run 1,000 seeds per order through a safe policy, a risk-taking policy and mixed decisions. Assert 25 and 35 fragment gross ceilings, no zero-cost purchase loops, legal state or explicit defeat at each step, no story shortcuts and no dependence on buying a particular item.
3. Connect the existing Black Heart and coda only after the front is secured. Compare low and maximum corruption, both remembered wings, keeper outcomes, ward and pulse, arena boundaries, every warning, timing, camera, music and both endings against the Heart baseline with identical inputs and equivalent builds. Test boss death with a reserve and with none, quit after the kill, resume at the altar, both final choices and reload after each. Exactly one ending update. No new defenders, stat scaling, shop, revival or extraction at Vesper.

**Review gate.** Finish a safe campaign and a full-risk campaign on Windows. Confirm every run has a reachable ending with ordinary play or a clear loss state. Starting again retains the archive and options without transferring cash, proof, powers, ranks, roster or corruption.
