# CyberVeil | The first awakening

This record covers the Crimson build before guild management. Review the Windows x64 player in `Build/Heart-Crimson` or extract `Build/CyberVeil-Crimson-Windows-x64.zip`. See [controls and credits](Colossus.md) and the [proposed implementation plan](../IMPLEMENTATION_PLAN.md). The existing Vesper encounter retains its timings and attacks. The shared hit flash updates on the first frame of a recalled attack.

## What to play

Start a new expedition without a vow to experience the new introduction on the first visit to this version. Continue keeps an existing route. A new expedition replaces the active run after confirmation. It preserves profile unlocks. Once a player has bound their first relic or fallen, reconstruction skips the introductory skirmish.

Look for a memory off the centre of the bridge. Listen for the sentry, learn the axe chain, then try the two sentries and the first relic. The Nave builds from melee pressure to a mixed wave. Follow a pulse to either shrine. Compare an awakened run through the exposed conduit with a low-corruption run through shelter. Try the rear aqueduct as an alternate opening. The exterior reveal precedes the Spine waves. The horde stops before the final arena.

## Combat and artwork

The Crimson build keeps the Immune build’s lighting, architecture, fog, sky, original toon materials, Surge skin and camera framing. Enemy tells use movement, distinct sounds and a short warm rim light. Look for cap compression before a lunge and a golem winding its shoulder back for a return sweep. Ground warnings remain for radial impacts, the moving pressure front and Vesper’s existing attacks.

## What changed during testing

- An early build offered a relic before movement and could show consecutive wave upgrades. The opening now begins on foot and allows one wave power per break. Overflow partially fills the next bar. The last Spine wave shows remaining defenders.
- The sprinting pilot could miss the Nave by running through a post-draft delay. Its extra recovery time now belongs to the first spawn warning.
- The bat now has the Animator needed to sample its original clips in a player. Mask, slime, cuffs and dragon shield use the owner's original material and mesh sources. Technical source files stay private. The unadorned Knight retains both axes.
- The moving pump obscured the Knight from some angles. Its moving parts participate in camera obstruction checks. An orbit test exercises the camera at 72 positions.
- Shield bearers rarely completed their rush because incidental strikes interrupted it. Frontal glancing hits and splash damage now leave their guard up. Flank them, break the guard with a heavy or Blink at impact.
- The first relic, seal controls and death advice are contextual. Floor pulses follow the current route. On pause, Controls lists learned moves and active wave powers. UI dial rotation uses the same scaled coordinate system as the icons.

## Reproduction

Use the owner workspace with the private Heart scene, recovered resources and Unity 6000.7.0f1. `Tools/Colossus/Bestiary/RestoreBrood.py` reads the original player data and separate recovered project to stage the bat, action clips and mesh data in ignored local Resources. Preserve the original build and recovery folders. The local Windows player uses Mono and only the Heart scene. [The guide](Colossus.md) lists test arguments and the packaging check. The protected save envelope accepts prior schemas and stores cleared regions, progress toward the next power, chosen ranks and introduction state. A wave in progress cannot be suspended.

## Verification

The Windows x64 player completed both wing orders, both endings, a clean run, combined vows and a trial with one death and reconstruction. Separate automated checks passed the aqueduct circuit, shield counters, 72 camera angles, three successive axe contacts including a riposte, virtual controller input and suspend/resume across processes. The soak covered 20 reconstructions and 1,000 seeded plans per wing order. The extracted ZIP matched the tested build across all 138 files and passed the controller and soak checks again.

The West route recorded 13,822 gameplay frames including captures, with a median of 8.33 ms and a 95th percentile of 8.45 ms in batch mode. This was one of several concurrent tests. Measure the visible player on target hardware before setting performance expectations. The Unity build reported zero errors and 57 warnings from older scripts and shaders.

The restored build was compared with the Immune captures of the bridge, the Nave, the Orchard and the exterior reveal. The editor recording covers the opening and mixed waves. The East Windows run logged one curl write error during startup and went on to complete the campaign. It did not recur on either standalone launch from the extracted ZIP. Check this on an independent install.

## Release review

Check the opening with new players who have no prior knowledge of the controls. Observe whether they can identify a useful opening relic, find both shrines, explain what awakening costs and recognize their cause of death. Repeat on a controller, at different aspect ratios and on target hardware. Fast automated routes exercise transitions and combat rules. They cannot establish human difficulty, pacing or enjoyment. Verify original asset distribution rights, independent backups and a clean-machine install before release. Vesper's new creative direction remains with the owner.
