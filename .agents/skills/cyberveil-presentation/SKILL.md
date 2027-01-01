---
name: cyberveil-presentation
description: Build or review CyberVeil UI/UX, Hollow Nave composition, 3D assets, lighting, VFX, sound effects or music. For combat logic use cyberveil-gameplay.
---

# Compare the same moment before and after

Use only the relevant section. Evaluate from the player camera or actual gameplay mix.

## UI and UX

Trace HollowNave.cs, HollowNave.Armory.cs and NaveDiorama.cs for headquarters, Pilgrimage.Interface.cs for combat. Inspect runtime GUI scaling and input ownership. Use Figma for a linked design or requested prototype. Check small window and widescreen, hover, focus, disabled states, keyboard and pad. Verify modal click blocking, cancel focus, cursor recovery and contrast over the brightest scene.

## Art

Inspect docs/CyberVeil-Art.md and project imports first. Use unity-assetlibrary for licensed gaps. Record provenance in THIRD_PARTY_NOTICES.md. Keep private assets local. Check upload scope and cost before authorized Meshy generation.

Prefer Blender background Python. Inspect Tools/Colossus/Forge.py destinations and keys before invoking Blender with --background --factory-startup --python-exit-code 1 --python Tools/Colossus/Forge.py -- MODEL_KEY. Omitting the key can regenerate the collection. Use Blender MCP for live edits after checking add-on status and scene identity. Verify scale, pivot, normals, rig, materials, bounds and GUIDs after import. Compare silhouette and combat clearance in Game View.

## Sound

Trace VeilAudio.cs and TrialMix.cs. Follow Tools/Colossus/Audio/README.md for private clips and use recover_combat.py with --check for comparison. Inspect PressAudio.py outputs before regenerating cues. Use Sound via audiogen:generate-audio by default for new original music and as appropriate for effects. Check cost before submission.

Audition isolated and in a heavy wave. Check contact timing, repetition, warning audibility, clipping, seams and a single listener across transitions. Use optimize-audio for imports and route-audio-to-mixer-groups for routing.
