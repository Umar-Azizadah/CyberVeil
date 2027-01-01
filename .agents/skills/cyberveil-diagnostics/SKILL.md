---
name: cyberveil-diagnostics
description: Reproduce CyberVeil errors, softlocks, regressions, frame hitches, GPU cost or GC spikes. For routine campaign verification use cyberveil-playtest.
---

# Isolate one failure

Record build or commit, relevant dirty paths, profile state, input and first failing transition. Reproduce on a disposable profile with a working control.

After checking the Editor identity, use unity command console status --format json. Distinguish current groundTruth from captured history. Inspect unity command console get --help for level and tail filters. Preserve the original log. For players start with the first failing step log.

Trace the earliest project frame. Check scene, imports and GUIDs before treating missing visuals as code defects. For transitions inspect time scale, input maps, cameras, cursor and listeners. Change one cause and repeat both cases.

## Performance

Use the Unity Agent plugin's analyze-profiler-captures guide. Capture a warmed development player with Unity Profiler and compare windows with Profile Analyzer. Match hardware, resolution, quality, route, wave and capture settings. Run one player. Separate main thread, render thread, GPU and allocations. Identify the hot sample before optimizing.

Measure with fog, missiles, dodge and evolved attacks. Compare p50, p95, worst spikes and GC bytes per frame. Pilgrimage.Pilot captures can inflate timings. Repeat without screenshots or video. Check release visuals separately and report measured deltas and limitations.
