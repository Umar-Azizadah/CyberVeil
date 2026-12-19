# CyberVeil • Campaign progress

> Historical reference. See the [current audit](Heart-Audit.md), [game vision](../GAME_DESIGN.md) and [proposed release plan](Release-Plan.md).

The Heart of the Colossus proposal guides this campaign. The game's title remains **CyberVeil**. The saved Heart scene and owner-supplied original assets are the source of truth for local play. The older HomeScreen and Level scenes keep their own build flow.

## Concept audit • December 17, 2026

| Proposal | What can be played | Remaining work |
|---|---|---|
| Awakening and first hunt | The original CyberKnight wakes in the service tunnel with both axes. Three red creatures defend the nave. | An interactive axe recovery and a longer first pursuit remain open. |
| Hollow Crown | The sleeping city appears in the three recoverable names, the wrist settlement and the skyline. | The city lacks a walkable district, shops or inhabitants to visit. |
| Iron Cathedral | The Hollow Nave connects both wings, the upper return and the garden. Two stolen powers open their respective seals. | A moving machinery puzzle would give the return trip a second use. |
| Crimson Arteries | The Red Lung holds Gravity and a keeper encounter among ruptured machinery. | No blink currents or moving hazards yet. |
| Forgotten Gardens | The Orchard of Glass holds Phantom. A second, concealed garden off the nave shows a red mender tending a wounded Golem. Its orchids, sap and keeper react to the decision. | This is one optional room. The mender aids the player at a distance. |
| Spine | The Spinal Walk opens onto the face of Veymar. A jointed forearm rises against the sun and a footfall passes through the bridge. | The crossing is horizontal. Cloud separation and a collapsing city remain open. |
| Black Heart | Vesper guards a pulsing heart. Break the two tethers, survive the second pulse and choose between giving life and carrying the city. The names and keeper change the coda. | Two endings. Destruction of the consciousness remains unexplored. |
| Power combinations | Gravity pulls enemies and opens a 2.45 second fracture. Phantom crosses them for 108 damage instead of 64, or a finisher consumes the fracture for 45% more damage. Blink, charge and Surge remain. | Delayed Phantom slashes and wall traversal remain open. Overclock, Titan and Echo need distinct interactions before adding controls. |
| Corruption and curses | Absorbing the wound fills the Veil and accelerates gain, pursuit and the heart's repeated pulses. Healing protects the first pulse on each attempt. Leaving allows a return. | The decision persists independently of the spendable gauge. No five-tier threat simulation, roaming hunters or destabilized refuges. |
| Creatures and bosses | Original Mushroom and Golem rigs, a friendly mender and a crowned Golem variant. Vesper borrows the repair-thread idea and has a dedicated entrance. | The Hollow King, Seamstress and Last Cyber Knight remain concepts. Five distinct enemy archetypes and the proposed 30–45 minute duration are unverified goals. |

## Combat reference

In the original December 16 recording at 21:05:13, the slash flashes at approximately 2.77 and 5.53 seconds. The trailing arc clears quickly. Blink leaves low blue rings and a separate return. The recording distinguishes the swipe, a brighter scrape and a wet hit. The campaign's flash lasts 122 ms, the trail fades over 145 ms and the cut lands at 46% of the swing. Hitstop and a directional camera impulse fire once per connected swing, including a crowd hit. The heavy and finisher have longer follow-through.

The original Windows build contains 16 recovered recordings. Both original scene tables identify them. See [the role and source inventory](../Tools/Colossus/Audio/README.md). The recordings are local PCM decodes of shipped clips. Playback pitch, offsets, accents and mix differ. The old build used the same attack pair for both strengths. The new heavy combines those recordings with an existing charge and slam. The adaptive score and the two power beds are new.

## Reopening this checkpoint

Use the owner's local source backup with its matching metadata. Git excludes the private scene, height samples, recovered character data, particle prefab, and decoded audio. Keep the original character materials and shader references paired with their original GUIDs. The four Stride meshes are project-authored Blender exports from `Tools/Colossus/Stride.py`. Their joint positions are shared with `ColossusStep.cs`.

For controls, routes, build steps and asset credits see [Colossus.md](Colossus.md). Play Mode and the standalone tests leave the player's save untouched. Compare the Garden choice, hand silhouette and Vesper title against the previous captures whenever camera geometry changes.

## Verified checkpoint • December 17

The Heart scene compiled on Unity 6000.7.0f1. The scene scan covered 1,219 objects and found zero missing scripts and zero missing prefab links. The editor returned to the clean Heart scene with the Play Mode override cleared. The Windows build used Mono. The project returned to IL2CPP.

| Automated route | Outcome | Elapsed | Gravity combinations | Frame time p50 / p95 |
|---|---|---:|---:|---:|
| Play Mode | Heal, save Veymar | 86.9 s | 3 | 6.45 / 10.32 ms |
| Windows, west first | Heal, block first pulse, save Veymar | 87.0 s | 3 | 8.33 / 8.45 ms |
| Windows, east first | Absorb, gain 100 Veil, take his place | 88.9 s | 4 | 8.33 / 8.44 ms |
| Windows, retry | Leave, land a charged strike, die once and recover | 109.6 s | 2 | 8.33 / 8.43 ms |

Each run gathered all names, opened all four seals, reached the exterior step, broke Vesper's ward and finished. Each Windows player loaded 16/16 recordings. The recovered WAVs matched both original scene tables. Both character restoration tests passed.

Windows measurements use a 120 fps target on AMD Radeon 880M graphics with D3D11, concurrent hidden windows at 1280 × 720, unscaled gameplay frame intervals including capture ticks and no startup frames. These timings describe the automated trial. The pilot bypasses hardware input and save I/O. A human playthrough is still needed to judge first-time discovery, pacing, controller handling and audio balance. Verify a cold continue with each oath before release.

## Presentation pass • 17 December 2026

The saved Heart layout supplies the campaign. The runtime pass adjusts the HeartAtmosphere instance, road shoulders and silver panels. Chancel animates two crank drives beneath the vaults. Wayside adds the grating transition, memorials, exposed couplings and arterial bridge. The CyberKnight and enemy rigs keep their original artwork and toon shader. A depth-tested trace follows the knight behind Vesper between Blinks.

| Final Windows x64 route | Outcome | Time | Gameplay frame time p50 / p95 |
|---|---|---:|---:|
| West first | Healed, shield used, saved Veymar | 87.1 s | 8.33 / 8.47 ms |
| East first | Absorbed, gained 100 Veil, carried the city | 89.2 s | 8.33 / 8.47 ms |
| Recovery | Left the wound, landed a charged attack, recovered from one death | 109.9 s | 8.33 / 8.47 ms |

The three automated Windows runs used concurrent hidden 1280 × 720 players capped at 120 fps, including capture frames. Each loaded all 16 original clips, collected three names, passed all four seals and defeated Vesper. The Unity 6000.7.0f1 editor route finished in 86.6 s while recording 918 frames. The final 138-file ZIP matched the tested Windows player. These runs bypass hardware input and save writes. Playtest a cold resume, controller prompts and shadow detail on a second display before release.

For review, set the single-use editor SessionState flags `CyberVeil.TestRoute` and `CyberVeil.Film` before entering Play Mode in Heart. The pilot saves a silent MP4 of selected gameplay intervals under `Build/CampaignQA`. Keep the Game view visible and at a fixed size. Use the standalone routes for performance measurements.

## The Living Colossus and Combat 2.0 • 18 December 2026

A Perfect Blink inside an actual attack during its last 160 ms earns one riposte. The axe reveal now finishes before contact. The Red Lung press shares the same timing. Dodge through the impact to restore circulation, quiet the press and earn up to 24 Veil. A successful reversal of Vesper’s unguarded pulse fractures both keepers. The north gate still opens when both powers reach it.

The knight stays visible behind the jaws and cannot be knocked beyond the arena boundary. Menus consume the confirmation press and ask before replacing a save. The eight-step virtual gamepad test canceled replacement, chose Continue, confirmed Map and Pause, then triggered a deliberate Blink. It uses a synthetic save slot. Physical controls and a cold resume with a real save still need hands-on testing.

| Windows route | Result | Time | Median / p95 frame time |
|---|---|---|---|
| Recovery | Took the press hit, landed a charged strike, died and retried once | 108.9 s | 8.33 / 8.44 ms |
| East first | Absorbed the wound, restored the lung, reversed Vesper’s pulse and carried the city | 85.0 s | 8.33 / 8.44 ms |
| West first | Healed the keeper, used its shield and saved Veymar | 84.8 s | 8.33 / 8.38 ms |

These are separate hidden 1280 × 720 runs capped at 120 fps with capture frames included. All three verified the four seals, three names, 16 original audio clips, final encounter and shutdown. Use `--all-routes` when packaging. Local review is in `Build/PressReview/Review.html`.

Built in an isolated copy of the saved Heart project on Unity 6000.7.0f1 to preserve unrelated unsaved edits. All 101 campaign assets matched the source. The clean import flagged 29 older prefabs with unresolved references. Their contents match the previous archive and none appeared in the dependencies of the Heart scene or any Resources folder under Assets. The editor scan found no missing scripts, broken prefab instances or shader errors in Heart. Keep the local source backup for owner-only art and audio.

## Combat impact • 18 December 2026

The reference is the original 12-48-45 recording. At 8.10–8.41 s and 11.59–11.86 s the bright cut crosses a dark, red-edged silhouette. The campaign now binds the original `Damage.mat` for that reaction, then fades back to the monster’s ToonShader1 colours. Vesper keeps the crown and windup. The game samples the axe pose at 46% of the swing and resolves the strongest confirmed contact once per frame for camera recoil, hitstop and the original impact recordings. Multiple victims still react individually. Surge shortens the hold.

| Opening hit | 120 fps cap | 30 fps cap |
|---|---:|---:|
| First axe | 30.6 ms | 33.3 ms |
| Return | 38.0 ms | 33.3 ms |
| Finisher with kill | 73.2 ms | 67.2 ms |
| Charged release with kill | 95.8 ms | 100.0 ms |

Measured with the Windows `-cvTest -cvImpact` pilot, without video recording. Contact stills are encoded after the exchange. `-cvThirty` tests slower frames. `-cvTrial` selects the charged release. `-cvReel` captures a separate audio and image sequence. The local comparison viewer is `Build/ImpactReview/Review.html`.

The three hidden 1280 × 720 routes passed in 109.0 s (death and recovery), 85.1 s (east first) and 83.9 s (west first). All 215 weighted impacts had a matching clock recovery. The renderer checks covered the red material and its removal on all three enemy types. Each route loaded the 16 recovered recordings. Median frame time was 8.33 ms, with a 95th percentile of 8.37–8.38 ms at the 120 fps cap. The build had the same 31 C# warnings as the previous version. The eight-step virtual controller check passed with `-batchmode`. A hidden window without that flag missed the first input in both the previous and current players. Physical input and subjective feel still need hands-on review.
