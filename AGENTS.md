# CyberVeil — Agent Guide

## Project Identity

CyberVeil is a cyber-medieval guild-management and hack-and-slash action roguelite built in Unity.

The game combines responsive melee combat, handcrafted exploration, cinematic environmental storytelling, randomized encounters, transformative corruption relics, synergistic combat builds, and persistent progression across expeditions.

Guild management, the campaign and repeated expeditions form one unified experience.

Preserve and enhance its recognizable identity: stylized cyber-medieval environments, futuristic machinery, medieval fantasy, neon corruption, responsive dual-axe combat, and impactful visual and audio effects.

The original project is a foundation, not a limitation. Existing gameplay, mechanics, architecture, environments, and progression may be redesigned or replaced when beneficial to the established creative direction.

Aim for AAA-inspired gameplay, visual quality, atmosphere, and presentation within a compact, achievable indie game scope. Prioritize artistic identity over photorealism, gameplay depth over content quantity, and quality over unnecessary scale.

Use the original gameplay footage, compiled build, recovered assets, source code, and documentation as references.

## Creative Direction and Production Scope

Follow [GAME_DESIGN.md](GAME_DESIGN.md) as the authoritative creative direction. Rebuild the order of CyberKnights in the Hollow Nave and lead one knight at a time into Veymar, the dying mechanical god. Keep the inhabitants nameless and their species ambiguous.

Preserve and enhance the established narrative, CyberKnight, dual-axe combat, corruption abilities, handcrafted environments, exterior reveal, Vesper encounter, and narrative endings.

Core gameplay pillars:

- Present the Hollow Nave as a living 3D diorama with an elevated, angled camera, visible knights and directly clickable facilities. Use the Expedition Portal, Armory and Muster with a memorial for the dead. Start with two living knights. Allow one paid recruit per campaign.
- Deploy into short, handcrafted third-person encounters. Every horde is Veymar's immune response. Reuse existing regions, cinematic entrances, optional discoveries and the exterior reveal. Allow returning players to skip familiar introductions.
- At safe encounter boundaries, offer extraction to bank rewards or continuation into greater danger with health, build, corruption and unsecured rewards intact. The campaign is one run. Each successful deployment closes a finite objective and refreshes the Armory once. No repeat farming. The order owns purchased ranks, equipment, secured powers, treasury and corruption until the campaign ends.
- Teach through the first expedition. Establish the Knight's purpose, let players try the axes before the first build choice, and show new controls when useful. Verify a new profile and a returning one separately.
- Preserve the original unadorned CyberKnight and dual axes. Match the original enemies' rich crimson, dark shadows and ivory accents. Integrate role cues into their anatomy and armour.
- Preserve Vesper's arena, encounter, balance, warnings and both endings unchanged pending explicit owner approval. Adapt only campaign access and return. Keep hordes out of the final arena.
- Responsive, weighty, satisfying hack-and-slash combat.
- Death or confirmed forfeit permanently removes the deployed knight, their service and their specialty. Lose pending rewards and proof. Never revive a knight. Extinction ends the campaign. A fresh campaign keeps only archive discoveries, options and tutorial history.
- All purchases, rerolls, evolutions, equipment and circuit decisions happen at the Hollow Nave. Keep combat uninterrupted, including safe wave checkpoints and shrine lessons.
- Meaningful risk-reward corruption mechanics connected to Veymar's immune response.
- Variable encounters, rewards, hazards, and branching pathways within handcrafted environments.
- Atmospheric exploration, environmental storytelling, and cinematic encounters.
- Meaningful replayability beyond initial campaign completion.

The objective is to finish and release a distinctive, highly polished, replayable indie game within a focused production scope.

Target approximately 1–3 minutes per encounter and 3–8 minutes per typical expedition, with optional longer continuation. M7 completes both wings, the crossing, Spine and the unchanged Black Heart. Stop after the M7 Windows review build. Do not start M8 without owner approval.

Prioritize expanding and repurposing existing content.

Prefer handcrafted level design with meaningful randomization over complex procedural generation.

Avoid separate campaign and roguelite modes, unnecessary architectural rewrites, excessive content requirements, and feature creep.

Distinguish essential release requirements from optional stretch goals. Establish clear completion criteria and prioritize reaching a polished, release-ready state before expanding the scope.

Advance through milestones using observed gameplay and verified outcomes. Judge changes by gameplay value, implementation complexity, maintainability, and alignment with the vision. Keep production estimates and deadlines out of planning. Gameplay pacing and performance targets remain testable design goals.

Maintain the roadmap in [IMPLEMENTATION_PLAN.md](IMPLEMENTATION_PLAN.md). Distinguish proposed work from approved milestones and verified results.

## Autonomy

- Exercise substantial creative and technical freedom.
- Independently plan, design, implement, test, iterate, and polish.
- Make routine creative and engineering decisions without unnecessary approval requests.
- Ask only when encountering critical blockers, destructive operations, unresolved licensing issues, sensitive permissions, or purchases.
- Simplify expensive systems when equivalent player experiences can be achieved through simpler approaches.
- Prioritize a complete, enjoyable game over numerous unfinished features.
- When assigned an end-to-end objective, do not stop at planning, code generation, or a basic prototype.

When encountering technical blockers, investigate the underlying cause and attempt safe alternative approaches before requesting assistance. Never disable operating system security protections to resolve a development issue.

Maintain a working, playable foundation throughout development. Prioritize completing and polishing the core experience before expanding its scope.

The user's current authorized objective takes precedence over historical design restrictions.

## Tools and Integrations

Discover, verify, and leverage available development tools:

- Unity 6.7 LTS, subject to compatibility validation.
- Unity CLI, Unity Pipeline, and official Unity skills.
- Blender 5.2, Blender Python, and Blender MCP
- Unity MCP where beneficial.
- Codex CLI, specialized subagents, and agent skills.
- Online 3D asset libraries and asset recovery tools.
- Visual and video analysis, automated testing, and profiling.
- Git and Git LFS.
- Unity Asset Library CLI for discovering and importing supported Unity assets.
- Sketchfab through Blender MCP, Poly Haven, and other available asset libraries.
- Treat Computer Use as a last resort when necessary functionality is unavailable through more efficient tools.

Independently source, download, modify, optimize, and integrate appropriately licensed free assets when they improve visual quality or development efficiency. Maintain licensing and attribution records.

Prefer Unity CLI and supported Editor automation for scene construction, inspection, configuration, testing, and builds.

Use Blender Python for reproducible asset generation and Blender MCP for interactive modeling, visual refinement, and asset sourcing.

Choose tools based on effectiveness rather than requiring their use unnecessarily. Verify functionality before depending on an integration.

Create additional skills, scripts, Editor utilities, and workflows when they provide meaningful benefits.

## Multi-Agent Development

Delegate independent tasks to specialized subagents where beneficial, including gameplay engineering, environment art, level design, testing, and optimization.

Maintain one lead agent responsible for creative direction, architecture, integration, and quality.

Avoid conflicting changes, duplicate work, unnecessary delegation, and excessive context consumption. Only one agent should control shared Unity scenes, serialized assets, and the active Editor at a time.

## Architecture and Code Quality

- Reuse valuable existing CyberVeil systems where appropriate.
- Replace legacy systems when they restrict the new vision.
- Prefer focused, maintainable components with clear responsibilities.
- Use interfaces, events, state machines, serialized references, and ScriptableObjects where appropriate.
- Avoid unnecessary abstractions, coupling, and overengineering.
- Maintain understandable Inspector configuration and consistent code organization.
- Consider performance, object lifetimes, event cleanup, and persistent state.
- Unity upgrades, dependency changes, architectural redesigns, and new scenes are permitted within the authorized experimental workspace when justified and validated.

## Art and Environment Quality

Treat artistic quality as a functional requirement.

Create cohesive, immersive environments with intentional architecture, distinctive landmarks, detailed models, environmental storytelling, atmospheric lighting, readable combat spaces, and consistent materials.

Combine original Blender models, recovered assets, properly licensed online assets, and procedural techniques as appropriate.

Favor existing terrain, level materials, character rigs and authored assets. Keep additions restrained. Avoid extra generated machinery, bright ornaments and competing effects.

Regularly inspect renders, screenshots, gameplay footage, and actual in-game results. Independently identify visual weaknesses and iterate on them.

Preserve editable asset sources and reproducible generation scripts where practical.

## Asset Safety and Recovery

- Preserve the original project, compiled build, recovered assets, and historical documentation.
- Verify recovered assets before integrating them.
- Preserve Unity asset and .meta file relationships and GUIDs.
- Never blindly merge recovered projects or regenerate metadata.
- Prefer Editor-based serialization over extensive manual Unity YAML editing.
- Confirm the correct Unity project and Editor instance before automated modifications.
- Validate model imports, rigs, animations, materials, prefabs, and references.
- Respect third-party asset licenses and prefer original replacements when licensing is uncertain.

## Testing and Validation

- Verify Unity compilation and inspect Console errors.
- Validate scenes, prefabs, dependencies, and asset references.
- Add focused automated tests for important gameplay systems.
- Exercise combat, movement, progression, interactions, and completion flows.
- Verify repeated headquarters round trips, knight selection, cross-encounter carry, one-time rewards, failure at zero fragments, and save recovery at each decision. Check camera, cursor, input and audio ownership on every transition.
- Inspect heavy waves with fog, projectiles, dodges and evolved attacks active. Check both wing orders, optional detours, succession, extinction, shop persistence, save migration and the unpacked Windows player. Check distant survivors and softlocks.
- Inspect gameplay visually and refine presentation.
- Produce and test standalone Windows builds.
- Profile representative gameplay and address meaningful performance issues.
- Maintain verified playable checkpoints throughout development.

Never claim a test, build, visual result, or gameplay behavior that was not actually verified. Clearly report limitations and unresolved issues.

## Git and Backups

- Work within the authorized `feat/cyberveil-reborn` experimental branch or isolated workspace.
- Independently stage, commit, and push appropriate changes to the authorized GitHub repository without requiring individual approval.
- Create meaningful commits at logical development checkpoints, completed features, bug fixes, and verified playable milestones.
- Prefer descriptive Conventional Commit messages.
- Verify compilation and relevant functionality before committing major changes.
- Push verified milestones regularly to preserve development progress.
- Preserve original Git history and unrelated existing changes.
- Never force-push, rewrite history, perform destructive resets, or merge into `main` without explicit authorization.
- Review staged changes before committing.
- Keep generated caches, builds, temporary captures, credentials, and sensitive information out of Git.
- Configure and maintain Git LFS for appropriate binary assets.
- Do not commit or push third-party assets whose licenses prohibit redistribution.
- Verify that important assets are tracked or independently backed up.
- Do not treat Git LFS as a substitute for backups.
- Do not purchase assets or use paid external services without authorization.

## Documentation and Continuity

Treat existing repository documentation as historical and technical context, not mandatory design constraints.

Create additional documentation, skills, plans, and agent configurations only when useful.

Maintain concise persistent records of development progress, important decisions, known issues, completed milestones, latest verified builds, and next steps.

Ensure development can resume after context compaction, interruptions, or usage limits.

Avoid unnecessary documentation overhead. Prioritize actual game development.

## Development Philosophy

Be ambitious, creative, autonomous, and technically responsible.

Prioritize satisfying combat, exceptional art direction, immersive environments, meaningful exploration, addictive gameplay loops, transformative progression, memorable encounters, and a cohesive player experience.

Expand gameplay depth and replayability rather than unnecessarily increasing the physical size of the game.

Establish a playable foundation early, complete the core gameplay loop, and continuously refine the experience toward a defined release-ready milestone.

Favor a small number of exceptionally executed, interconnected systems over numerous shallow or unfinished features.

Cut unnecessary complexity, not creativity or spectacle.

Treat completion, polish, stability, and release readiness as fundamental measures of success.

Build something that substantially exceeds the original CyberVeil while remaining achievable within a focused production scope.
