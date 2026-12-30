# CyberVeil art restoration

> Visual reference and asset provenance for Heart. See the [game design](../GAME_DESIGN.md) and [project audit and implementation plan](../IMPLEMENTATION_PLAN.md).

## What the two recordings establish

Times are in seconds from the start of the original recordings on 16 December. Both clips are 1920 × 1080 at 60 fps. The first playable Heart campaign is the comparison build.

| Recording and time | What is visible | Decision for Heart |
|---|---|---|
| 12-47-34, 2.1–4.3 | An ornate white wordmark and a large, compact knight appear against black. The helmet, dark sockets, luminous visor and two oversized axe heads carry the silhouette. | Restore the original title treatment, face and proportions. Show the knight against the Cleanser on the title screen. |
| 12-47-34, 6.4–10.6 | Silver ribs and a slotted floor frame a small moving figure. The path opens into dark, uneven soil. A broken sword, a large machine, a luminous tree and a distant gold threshold sit at different depths. | Keep the grate in the service tunnel. Let the nave open sideways around a half-buried machine and an overgrown relic. Reserve bright gold for destinations and the skyline. |
| 12-47-34, 14.77–15.33 and 12-48-45, 4.64–5.27 | A blue flash gathers at the feet. Thin, irregular white coils stack above the takeoff point. The knight disappears. A few blue vertical streaks remain, then purple fragments re-form farther ahead. | Keep the emission at takeoff while the actor moves. Layer the source Teleport particles, an HDR core, coil highlights, filaments and the original dissolve material. Hide the axes during the dissolve. Compare takeoff, disappearance and re-entry separately. |
| 12-47-34, 19.1–23.0 | A pink slash sweeps beyond the body. The paired weapons settle across the back. | Use the two hand transforms for the trails and the original slash shapes for the larger silhouettes. Drive the new poses from the attack clock. |
| 12-48-45, opening and 8.3–11.7 | Cold white machinery cuts across red earth and purple plants. Red Mushroom silhouettes stay legible through bright curved strikes. | Let the two side chambers differ through canopy, exposed pressure vessels and ruptured ducts. Keep the original creatures and stagger the impact flash, cut and recovery. |
| 12-48-45, 13.3 onward | A huge spiked, warm gold opening dominates the distance. | Rebuild the portal around the recovered Cleanser frame. The energy surface clears when the corresponding seal opens. |

The first Heart iteration repeated paving, gold trim, pillars and circular forms across the route. It was easy to read the travel direction, but difficult to identify a room from the ground or silhouette alone. The revised route keeps the same connections. The orchard grows around a broken conduit, the lung exposes hanging machinery and torn cables, and the outer walk reveals the face between broken ribs. The darker floor gives the knight, enemy tells and destination lights separate ranges of brightness.

## Source trail

- `Tools/Colossus/RecoverAnatomy.py` reads the original Windows player's Level 1 terrain and mesh instances using UnityPy 1.25.2 and NumPy. It preserves local assembly offsets, material groups, UVs and normals, including pieces combined by static batching. The terrain height samples are rescaled and blended with new displacement to fit the campaign paths.
- `Archive.cs` binds the original UI and surface maps. The new Relics and Corona shaders supply the portal, terrain, luminous vegetation, suspended dust and light shafts. HeartLights adds local illumination from the saved lights.
- `Tools/Colossus/Knight/Extract.py` reads `MAINPLAYER.fbx` with Blender and writes the twelve joint pivots to a preview export in `Build/Stock/Knight`. Run `FromPlayer.py` afterward with the original Windows `CyberVeil_Data` directory, UnityPy and NumPy. It restores all 135,678 textured vertices with their UV seams, reweights them for the new choreography and extracts the three back-axe pieces. The two hands share that mesh. Native Level 1 dimensions in the unrotated bind pose are 1.123 × 1.315 × 0.748 Unity units. The combat and save systems still use the campaign controller.
- `Assets/Vfx/Shaders/toon shader1.shadergraph` is the shared base shader. `Archive.Bind` connects the existing `playerMaterial`, `MushroomMaterial`, `GolemMaterial` and the MonsterPack3D plate material. The original axe textures move to the same shader on runtime copies. The teleports and Surge temporarily replace the normal materials and restore them after each effect.
- `Tools/Colossus/Bestiary/Restore.ps1` checks the recovered MonsterPack3D models. `BestiaryRig.cs` samples project clips on the combat clock. Vesper uses a Golem skeleton with a crown, shoulder crystals and a mantle.
- `LegacyEffects.Capture` reads the original Level 2 in a preview scene. The Combat prefab holds Teleport, three slash variants, Surge slash, hit, impact and both Veil Surge effects. Runtime materials adapt the older particle blending for URP. The extra launch highlights and weapon ribbons share the campaign effects mesh.
- `HeartLayout` saves the environment as editable groups in the Heart scene. The regional fog, camera occlusion, heart pulse and moving characters remain live during play. The movement surface and encounter coordinates are separate from the scenery.

## Review in motion

Compare the player's height against the tunnel, the launch rings against the dark floor, and each axe tip against its trail at normal speed. Check the camera against the side walls while circling enemies. The room should be recognizable from a still frame with the HUD hidden. For Vesper, check whether a player can anticipate the second strike during Surge and track both keepers during the tether phase. Automated route tests exercise progression and capture frames. Human play is still needed to judge reaction windows and combat feel.
