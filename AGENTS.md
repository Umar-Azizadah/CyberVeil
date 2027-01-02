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

The approved four-knight design supersedes the M7 progression rules and the earlier guild review proposal. Use [IMPLEMENTATION_PLAN.md](IMPLEMENTATION_PLAN.md) for delivery status. Keep historical implementation notes and frozen regression expectations separate from new gameplay requirements.

### Guild and progression

- One guild journey is one roguelike run. Each expedition is a stage. Deploy one lead and select one other living knight for a manual support call when available. Keep the same lead and support throughout. A lone survivor can play solo. No Guild Beacons, field shopping, mid-expedition swaps, inheritance or expanded memorial systems.
- Start with Firstborn and Veylith. Allow both Riftbinder and Ascendant to join in either order. All four can coexist. Never duplicate, revive or replace a fallen knight. Keep the current shared CyberKnight model and dual axes.
- Firstborn has increased stagger, a two-sweep signature that fuses both axes into one enormous greataxe and guard-breaking support. Veylith has faster Blink recovery, a spectral phase strike with anchor return and decoy support. Riftbinder has extended reach, a gravity pull and crush, and a returning spectral axe for support. Ascendant launches small foes with charged attacks, dives from above and summons a diving support strike.
- All share axe combos, Blink, Perfect Blink, ripostes and Veil Surge. Move Phantom to Veylith and Gravity to Riftbinder. No shared casts, shrine grants or gates requiring either knight. Both wing orders must remain completable after any legal loss.
- Techniques are permanent purchases for the named knight for this run only. Offer randomized techniques per living owner each Armory refresh, including benched knights. The same technique may appear for another owner on later visits. Support mutually exclusive evolutions through purchases. No personal XP, service ranks, fatigue progression, mastery levels, skill trees or shared technique ranks.
- Give fair coverage, avoid invalid and redundant offers, allow deliberate rerolls and save all rolled stock by owner. Changing lead, loss and reload cannot refresh the shop. A successful objective pays and refreshes once. All build decisions happen at home.
- Shared relics, awakenings, headquarters improvements, secured proofs, treasury and corruption persist through expeditions and deaths within a run. Death or confirmed forfeit removes the lead and their techniques plus unbanked rewards and proof. No survivors means immediate failure regardless of funds. Retirement and either ending close the run. New runs retain only archive and discovery records, settings and tutorial history. Normal quit suspends play.

### Combat and world

- Favor simple, striking upgrades with emergent combinations. Keep orbiting blades, rare powerful relics, economic investments, defense, mobility, utility, risk and transformative effects. Preserve spectacular peaks. Control runaway recursion, unattended damage and unreadable effects through observed play. Avoid mandatory Fracture and prescribed item pairs.
- Present the Hollow Nave as an elevated living 3D diorama with clickable Portal, Armory and Muster. Show repairs through the existing facilities. Keep navigation light, inspection deliberate and costs, ownership and consequences clear.
- Teach axes before the first purchase and new actions when useful. Test fresh and returning profiles. Preserve short skippable introductions, atmospheric exploration and cinematic storytelling.
- Build larger interconnected expeditions with branching routes, discoveries, distinct enemy roles, varied objectives and hazards. Every horde is Veymar's immune response. Use pacing and escalation beyond wave counts. Preserve the handcrafted regions, exterior reveal, original crimson enemies, dark shadows and ivory accents.
- Preserve Vesper's arena, encounter, balance, warnings and both endings unchanged pending explicit owner approval. Adapt only campaign access and return. Keep hordes out of the final arena.

The objective is to finish and release a distinctive, highly polished, replayable indie game within a focused production scope.

M7 is the verified baseline. The new guild direction is approved for design. Implement only within the current authorized task. Do not start M8 balance and release work without owner approval. Treat previous encounter lengths as observations to revisit with larger routes.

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

Start with the matching local skill below. If discovery misses it, open its SKILL.md directly. Load another only when the task crosses that boundary.

- [Gameplay](.agents/skills/cyberveil-gameplay/SKILL.md) covers C#, combat, progression and persistence.
- [Presentation](.agents/skills/cyberveil-presentation/SKILL.md) covers UI/UX, 3D and audio. Follow only the relevant section.
- [Diagnostics](.agents/skills/cyberveil-diagnostics/SKILL.md) covers failures, profiling and optimization.
- [Playtest](.agents/skills/cyberveil-playtest/SKILL.md) covers Windows packaging and automated campaign checks.

For Unity work use the Unity Agent plugin's using-unity index and the closest applicable guide once. Prefer Unity CLI with the project's Pipeline. Match `unity status --format json` to the absolute workspace, ProjectVersion.txt and ready main Editor before control. In Windows sandboxes check the user-shell alias before diagnosing a missing CLI. Use Unity MCP only as a verified fallback. Reserve desktop control for gaps in supported automation.

Use targeted searches, filtered logs and representative captures. Load the [tool audit](docs/Tooling.md) only for setup, fallback or drift. Never buy credits or subscriptions or initiate paid jobs without explicit approval. Use licensed free assets and record provenance.

## Multi-Agent Development

Parallelize only substantial independent work with disjoint outputs. Pass narrow context and request findings, paths and evidence. Keep coupled work and small fixes local.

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
- Inspect heavy waves with fog, projectiles, dodges and evolved attacks active. Check both wing orders, branching paths, all four recruits, solo and paired deployments, owner-specific purchases and evolutions, death, extinction, new-run resets, shop persistence, save migration and the unpacked Windows player. Check distant survivors and softlocks.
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
