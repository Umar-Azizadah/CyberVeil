# CyberVeil

A cyber-medieval action roguelite in development. The design brings together management of a small order of CyberKnights in the Hollow Nave and third-person expeditions into Veymar, the dying mechanical god that sustains the city.

![CyberVeil](Assets/Art/UI/CyberVeilMainMenu.png)

## Current direction

[Game design](GAME_DESIGN.md) defines the creative direction. The [project audit and implementation plan](IMPLEMENTATION_PLAN.md) describes the transition to guild management and shorter expeditions. Development guidance is in [AGENTS.md](AGENTS.md).

## Current playable build

The four-knight Windows playtest follows one order from the Hollow Nave to Vesper. Lead Firstborn through the gold portal with Veylith in support. After banking the first five fragments, spend them on a named technique and a shared relic, hire Riftbinder or Ascendant for five, or invest in headquarters. Both recruits can eventually join. At the Portal use **R** to change lead and **X** to choose support before leaving.

The Armory rolls a technique for each eligible living knight, including reserves. A later offer for a learned technique lets you choose one of two permanent evolutions. The purchase belongs to the named knight for this campaign. Relics, awakenings, facility repairs, secured proofs, fragments and corruption belong to the order.

In the field, **Q** or **LB** triggers the lead's signature. Firstborn fuses both axes for two sweeping strikes, Veylith phases through a target and can return with a second press, Riftbinder gathers and crushes foes, and Ascendant dives onto enemies launched by a charged attack. Land axe blows and Perfect Blinks to fill the support gauge. **R** or **RB** calls the chosen ally outside the Black Heart.

Choose the Orchard of Glass or Red Lung at the Portal. Explore the outer deck to silence the roost or vent the furnace before the fight. Activate the shrine and use **E** or **Y** at the seal with any knight. Return with five fragments or risk them and the proof for four more against the Glass Crown or three more in the Lung. Death or confirmed forfeit costs the lead, their techniques and unbanked rewards. Survivors keep their builds and remaining stock. Losing the last knight ends the campaign even with enough fragments to hire.

Secure the other wing to unlock the third socket purchase. At the crossing, look for the keeper in the west passage before heading north to shelter. Pressing on risks the crossing for three more fragments and a free reroll. Break the pressure front and patrol on the Spine to unlock the last visit to the Armory. A survivor can retry Vesper if the lead falls. Touch the altar and confirm the ending to return home. A new campaign keeps discoveries, archive records, options and tutorial history.

Use **Tab** or **View** in the field to see the route, current objective and rewards at risk. Pause with **Esc** or **Start** to inspect equipped relics and corruption. While paused, **Tab** or **View** shows controls and active evolutions. **F2** or **RB** cycles camera shake through Full, Reduced and Off.

Heavy strikes open shields. Blink just before a vent erupts to turn it against the pack. Break the hunted Crown’s charge to prevent a second pass.

Extract the whole ZIP and open `CyberVeil/CyberVeil.exe`. See `PLAY.txt` beside it for controls. To try the first visit separately from your existing save, run `.\CyberVeil.exe -cvGuildTest -cvGuildSlot FirstVisit` in that folder. This uses a temporary profile. Normal launches save under `Heart/FourKnights`. You can copy discoveries, tutorial and ending history from an older order. The old campaign remains in its original slot and requires the previous player to resume.

For local development, restore the owner-only content first. Git alone lacks the complete Heart scene and recovered assets. In Unity 6000.7.0f1 use **CyberVeil / Guild / Configure build scenes**, then open `Assets/Scenes/CyberVeil_HollowNave.unity`. The Guild Windows build command supplies its own scene list. Use [package_guild.py](Tools/Colossus/package_guild.py) to package it and [check_campaign.py](Tools/Colossus/check_campaign.py) to exercise the unpacked player. The separate Heart build command and [Heart controls and test guide](docs/Colossus.md) remain available for campaign and Vesper regression checks.

## Original project archive

The remainder describes the earlier three-level game, including its historical setup and controls. Keep it for reference.

## About CyberVeil

CyberVeil is a stylized action game set in a fractured cyber-medieval world. Fight through enemy waves, adapt to trial curses, cleanse the portal, choose upgrades, and push through three increasingly dangerous levels.

The game combines fast melee combat with a fantasy world, neon corruption, and futuristic technology.

## Why I Made It

About a year ago, I wanted to start my first coding project. Making a game sounded like the most fun way to learn, so I began building CyberVeil.

What started as a first project became something I put a lot of passion into. Along the way, I learned far more than how to write individual scripts: I learned how to organize a growing codebase, separate responsibilities, debug interactions between systems, work with state and events, iterate on game feel, and make technical decisions without losing sight of the player experience.

CyberVeil is still evolving, but it represents a year of learning, experimentation, and care.

## Project Structure

```text
Assets/
|-- Art/                    Models, materials, animations, shaders, and UI art
|-- Audio/                  Music and sound effects
|-- Scenes/                 Home screen and playable levels
`-- Scripts/
    |-- Audio/              Audio feedback components
    |-- Combat/             Damage, health, knockback, and combat coordination
    |-- Core/               Shared interfaces and character state infrastructure
    |-- Enemies/            Enemy AI, attacks, and damage responses
    |-- Player Scripts/     Movement, attacks, abilities, and player progression
    |-- Systems/            Waves, curses, scene flow, cameras, audio, and feedback
    |-- UI/                 Menus, tutorials, dialogue, HUD, and shard archive
    |-- VFX/                Dissolves, particles, and hit effects
    `-- World/              NPCs, crystals, portals, and interaction components
```

## Features

- Responsive camera-relative movement, sprinting, and blink-style dashing
- Three-hit light attack combo and a charged heavy attack
- Veil Surge ability that temporarily accelerates combat and bypasses attack locking
- Enemy state machines with patrol, chase, melee, charge, leap, shield, and projectile behaviors
- Configurable enemy waves, spawn groups, and level progression
- Trial curses that modify encounters
- Portal-based upgrades and persistent player stat improvements
- Three playable level scenes connected by cinematic fades
- Hit stop, screen shake, dissolve effects, particles, combat audio, and damage feedback
- Animated shard archive home screen with keyboard and mouse navigation
- In-game tutorial, interaction prompts, dialogue, settings, and death/restart flow

## Controls

| Input | Action |
| --- | --- |
| `W` `A` `S` `D` | Move |
| Mouse | Look around |
| Left mouse button | Light attack / continue combo |
| Hold and release right mouse button | Charge and release a heavy attack |
| `Space` | Blink / dash |
| Left `Shift` | Start a timed sprint |
| `X` | Activate Veil Surge when ready |
| `E` | Interact with nearby characters, crystals, and portals |
| `Z` | Restart after death |

The home screen supports the mouse, arrow keys or `W`/`S`, `Enter` to confirm, and `Escape` to go back.

## Getting Started

### Requirements

- [Unity Hub](https://unity.com/download)
- Unity `6000.0.26f1`
- Git, used by Unity Package Manager to resolve the Unity MCP development package

### Run the project

1. Clone the repository:

   ```bash
   git clone https://github.com/Umar-Azizadah/CyberVeil.git
   ```

2. Add the cloned folder as a project in Unity Hub.
3. Open it with Unity `6000.0.26f1` and allow Unity to import the assets and restore packages.
4. Open `Assets/Scenes/CyberVeil_HomeScreen.unity`.
5. Enter Play Mode.

The enabled build sequence is:

1. `CyberVeil_HomeScreen`
2. `CyberVeil_Level1`
3. `CyberVeil_Level2`
4. `CyberVeil_Level3`

## Technical Highlights

- State-driven player and enemy behavior
- Interface-based damage, interaction, attack, knockback, sound, and visual-response contracts
- Event-driven wave, tutorial, curse, and upgrade flow
- Scene-persistent progression and fade management
- Data-configurable encounters and stat upgrades
- Coroutine-driven attacks, VFX, cinematics, UI animation, and scene transitions
- Unity Input System alongside focused legacy-input integrations
- Universal Render Pipeline, Shader Graph, Visual Effect Graph, and AI Navigation

## Documentation

- [Heart controls, build and testing guide](docs/Colossus.md)
- [Crimson playtest record](docs/Journey.md)
- [Original artwork and recovery notes](docs/CyberVeil-Art.md)
- [Earlier project documents in Git history](https://github.com/Umar-Azizadah/CyberVeil/tree/e698b8d5ab0e2c29336df0f2fe2ae511e8c2f5ed/docs)
- [Third-party software and asset notices](THIRD_PARTY_NOTICES.md)

## Project Status

CyberVeil is a personal learning project and a work in progress. Systems, balance, presentation, and content may continue to change as the game develops.

## License and Assets

No project-wide license has been added yet. The repository also contains third-party Unity packages and art assets; their respective rights remain with their original creators.
