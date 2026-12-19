# CyberVeil | Windows release plan

Approved milestones • [Design](Expedition-Design.md) · [Audit](Heart-Audit.md)

**Approved scope** — a single Heart campaign, with two mandatory wings in either order, one small risk fork, four drafts from eight relics, two guardian variants and Vesper. Prove that a second attempt feels different before investing in the full content set.

[Current playable review and evidence](Heart-M2.md)

## Milestones and dependencies

Evaluate each feature by gameplay value, complexity, maintainability and fit with the vision. Play the current build, collect evidence and refine it before expanding scope. Start asset rights verification with the restore.

| Priority and milestone | Requires | Stop condition and checkpoint |
|---|---|---|
| P0 · 0 Preserve the playable Heart | Design approval | Restore a private asset snapshot into an isolated checkout. Compare GUID manifest, rebuild, pass west/east/trial/pad and capture timings. Inventory shipped rights, hardware and warnings. Escalate unresolved rights early. |
| P0 · 1 Reconstruction | 0 | Both wings still work. Die after the first shrine, return to Nave, keep the move, lose the current. Suspend, relaunch and finish. Upgrade a v1 fixture and recover an interrupted write. |
| P0 · 2 Prove the wager | 1 | One wing, two packs, three relics, two notches, visible repair response and return conduit. Remove empty-cast gain. Test with five players. At least four explain the cost without coaching and three deliberately try another build. Otherwise revise before scaling. |
| P0 · 3 Complete the route | 2 | Both wing orders, fork, four roles, both guardians, press, Garden, Spine patrol, Vesper and full corruption. Test first clears without permanent unlocks. Time human runs. Freeze geography. |
| P0 · 4 Complete the campaign | 3 | All eight relics, four choices, three build families, anonymous discoveries, both codas, vows and repeat entry. No placeholder outcomes. Freeze mechanics. |
| P0 · 5 Presentation and balance | 4 | Two playtest passes. Resolve camera, tells, pacing, sound priorities, settings, input, UI scale, frame spikes and skill outliers. Freeze content. |
| P0 · 6 Release candidate | 5 and cleared rights | Rebuild privately, test unpacked archive on clean Windows, verify saves, notices, distribution contents and rollback. Tag the exact candidate after all gates pass. |

Keep a minimum of two distinct packs per wing, both guardians, corruption, meaningful builds, both endings and reliable reconstruction. Check human expedition pacing at milestone 3 and retune encounters before adding art. Keep a last passing player and test log per checkpoint.

**Stretch only after release gates** — third guardian rig, more relic families, a second side chamber, challenge seed sharing, extra vows and richer skyline motion. No walkable city, procedural dungeon, second mode, additional ending or online economy in this plan.

## Technical sequence

1. Keep HeartLayout, Cathedral, BodyRig, VeilAudio, the existing controller and combat timings. Let Pilgrimage keep frame order and camera orchestration. Extract only the lifetime boundaries first. Replace mixed shrine flags with explicit learned actions, active currents and stable memory IDs. Verify the saved floor rectangles, camera clearance, seals and interaction radii together when moving a corridor.
2. Store a schema-versioned local profile with action unlocks, discoveries, unspent remembrances, eligible relics, ending history, vows and last death. Store an optional run in the same atomic envelope with run ID, seed, content version, route, chosen packs, draft offers, defeated spawn IDs, resources, health, temporary effects and world flags. Keep settings independent. Write a temporary file in the same directory, flush, replace with previous-good backup and validate before load. Preserve unreadable or newer saves and offer recovery. Never clear a profile just to start a run.
3. On first import retain original v1 keys. Map old indices using the fixed legacy table before any roster change. Preserve learned moves, discoveries, settings and a one-time resumable route with matching seals, treatment and checkpoint. Do not infer an ending from an absent checkpoint. Test completed, partial and corrupt masks. Persist discovery and reward IDs once. Death or ending commits profile changes and clears the active run together. A resume restores the last safe room boundary, including the same offers. Suspend at cleared boundaries only. Explain rollback on quit. No mid-swing serialization.
4. Use small data tables for relic IDs, eligibility, effect text, encounters, socket positions and conflicts. Separate seeded draws from visual randomness. Serialize actual selections. Emit direct hit, fracture consumed, Blink, Surge and room-clear notifications from current combat code. Resolve in fixed order and mark generated hits so they cannot trigger chains. Dispose listeners on run end. Keep critical gate checks independent of relic ownership.
5. Extend the current Windows pilot to select by IDs and route intent. Add deterministic logic tests and a disposable real-save harness. Keep a no-save smoke path. Record build revision, private manifest, seed, choices, damage source, room splits, frame percentiles, memory and logs. Profile a development build before pooling or changing materials, then measure the shipping build separately.

## Ship only when all gates pass

- **Progress integrity.** Automated death, abandon, suspend, crash during replacement, duplicate grant, v1 import, both endings and post-clear relaunch tests pass. A 20-expedition soak leaves no stale flags, orphaned actors, double callbacks or rising retained memory trend.
- **Variation and fairness.** Validate 1,000 generated plans per wing order for accessible currents, legal offers, bounded triggers, compatible hazards and reachable endings. Play both orders at zero and maximum corruption on keyboard/mouse and controller. Every major threat has an audiovisual tell and a tested no-upgrade dodge route. No infinite healing, invulnerable loops or compulsory relics.
- **Difficulty.** At least 12 new target players, up to five attempts each, plus skilled repeat testers. Aim for at most 25% first-attempt wins and 40–75% reaching a first win by attempt five. Check actual counts and reasons for quitting. At least nine can explain their last death and how to respond. At least eight voluntarily retry. Record ten successful human runs with median 12–18 active minutes and three different winning build families. Adjust tells, pressure and recovery before enemy life. These are provisional acceptance targets, not measured results.
- **Presentation.** Review HUD-on footage at 720p, 1080p and ultrawide, both input schemes and reduced effects. No clipped choices, unreadable markers, camera-hidden lethal hits, missing audio, placeholder captions or broken controller focus. Confirm both endings communicate the cost and repeat entry skips watched scenes.
- **Performance.** Name and record the minimum PC and quality preset at milestone 0. On that PC at 1080p target p95 ≤16.7 ms and p99 ≤25 ms during play, no repeated spikes above 50 ms. Sample the most intense build, press, vista and ward, excluding loading and capture overhead. No recurring per-frame allocations in new combat code. Verify 30/60/120 fps input timing.
- **Release.** Zero open crashes, blockers, lost saves, progression failures, missing shipped references, compile errors or unreviewed warnings. All distributed content cleared or replaced, notices included. Two clean installs complete both endings offline. Test upgrade and rollback with backed-up profiles. Exclude raw sources, debug folders, test captures and private content from the player archive.
