# Combat recordings

Run `python recover_combat.py "PATH_TO_CyberVeil_Data"` against the owner's original Windows IL2CPP release. Use UnityPy 1.25.2. Repeat with `--check` for a read-only comparison. The script checks SoundManager object references in both original levels, verifies each named AudioClip in `sharedassets0.assets`, then decodes the player's audio to PCM WAV. No resampling, normalization or edits are applied to the files. These are the recordings in the shipped player, which may have been compressed during its build.

The generated `Assets/Colossus/Resources/OriginalAudio` directory stays local. Keep source and decoded clips private until redistribution rights are verified. The recovery tool refuses to overwrite different recordings or reuse orphaned metadata. Let Unity import the WAVs before building. PCM with Decompress On Load avoids a second lossy encode.

| Original roles | Object IDs | How Heart uses them |
|---|---|---|
| ATTACK, SLASH | 340, 339 | Original swipe and sword pair for both light and heavy attacks. The sword transient is timed to axe contact. |
| ENEMYDAMAGE | 319, 310, 333 | Two NebulaSnails wet splats and one wet impact, with successive repeats avoided. |
| WALK, DASH | 327, 313 | Stone footfalls and Blink launch. |
| PLAYERDAMAGE, ENEMYDEATH | 314, 336 | Player hurt and enemy defeat. |
| VEILSURGEACTIVATION, VEILSURGEACTIVE | 309, 316 | Activation with the active layer entering 1.5 seconds later. |
| WINDUP, GROUNDSLAM1, MUSHROOMWHOOSH | 341, 325, 324 | Enemy tell, Golem slam and Mushroom headbutt. The slam gives heavy hits an additional low accent. |
| CHARGEUP, WHOOSH | 321, 338 | Veymar's charge accompanies a held heavy. The Golem whoosh adds air to Gravity. |

The first seven recovered files for attacks, enemy hits, footsteps and Blink are missing from the source audio folder. The other nine have corresponding project MP3s. The original player used the same ATTACK and SLASH recordings for both strengths. The heavier pitch, charge treatment, impact accent and tighter timing are new mix choices.

The score, UI, story cues, Phantom and Gravity beds come from `compose.py`. Phantom also layers the original slash. When recordings are unavailable, the mixer reports the count and substitutes campaign effects. A fully restored player logs `CyberVeil audio loaded 16/16 original combat clips.`
