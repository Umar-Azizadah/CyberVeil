# CyberVeil — Game Design

> **Approved direction for the four-knight guild redesign.** The [implementation plan](IMPLEMENTATION_PLAN.md) separates the existing M7 Windows build from future work. Item names, numbers, prices and example encounters below are prototypes for playtesting.

## Game vision

CyberVeil is a cyber-medieval guild roguelike with cinematic third-person dual-axe combat. Rebuild the Hollow Nave and send one CyberKnight at a time into the dying mechanical god Veymar. Play boldly, discover powerful combinations and decide whose abilities to invest in before risking them in the field.

Keep the action central. Every purchase should be easy to understand alone and fun to combine. A brilliant build can overwhelm a crowd. Reading attacks, positioning, timing and knowing when to extract should still matter.

## Story

Veymar is an ancient cyber mechanical god of unknown origin. For countless ages, civilizations have flourished upon and within its colossal body. Its heart sustains life, its veins distribute energy, and its machinery supports entire ecosystems.

Veymar itself is the world.

But Veymar is dying. Its internal systems are collapsing, corruption is spreading, and its civilizations are falling into darkness.

The player rebuilds the order of CyberKnights in the Hollow Nave. Its ancient machinery preserves the record of those who served. It cannot bring back a lost consciousness. The remaining order takes up its axes and descend into Veymar to restore its heart.

Throughout repeated expeditions, the order discovers that hostile creatures are manifestations of Veymar's immune system. The inhabitants' excessive extraction of energy is slowly killing the very being that sustains their existence. The knights' own pursuit of power participates in this conflict.

At the Black Heart, the deployed CyberKnight confronts Vesper, Veymar's final guardian, and must decide between two endings:

- **Save Veymar:** Sacrifice the CyberKnight's energy to restore Veymar's heart.
- **Carry the City:** Allow Veymar to rest and inherit the responsibility of sustaining its civilization.

Preserve the existing Vesper encounter, arena, attack warnings and ending content unchanged pending the owner's explicit redesign. Only the surrounding campaign access and return flow may be adapted as necessary.

The inhabitants remain nameless, with their origins and biology deliberately ambiguous. Do not reference humanity or identify a specific species. Preserve the mystery surrounding Veymar, the CyberKnights and the world beyond the Colossus.

## One campaign, one run

**The guild's entire journey is the run.** A deployment is one stage. Fight with one lead and one living supporter, bank a finite objective, then build the order at home. The most interesting purchase may be a spectacular technique for a knight you haven't deployed yet.

| Event | Consequence |
| --- | --- |
| Press on | Keep the same lead, support, techniques, relics, wounds, Veil, charge, cooldowns, proof and unsecured haul. No shop or swap. |
| Extract | Secure the objective and haul once. Advance the frontier and refresh the Armory once. A declined detour closes for this run. |
| Death or confirmed forfeit | The deployed knight and their techniques are permanently lost. Lose pending proof and cargo. The supporter survives. No refund, free stock or payment. Another survivor can retry the unresolved objective. |
| No recruited knight remains alive | **Immediate campaign failure**, even with enough money to hire someone. No emergency recruitment, revival or inheritance. Zero fragments alone never ends a campaign. |
| Quit | Suspend the same attempt at the last safe boundary. Commit lethal outcomes before showing results. Reload cannot reverse death or reroll stock. |
| Confirm retirement | Close the run voluntarily. Require explicit confirmation before replacing a live campaign. |
| Resolve either ending | Victory closes the campaign. The final sacrifice counts as victory even with one knight remaining. A death before victory follows normal loss rules. |

**Within the run**, surviving knights keep all purchased techniques and chosen evolutions, even while benched. The guild retains its roster, treasury, shared relic collection and awakenings, sockets, headquarters upgrades, corruption, shop state, secured proofs and route choices through failed expeditions. After a failed Heart attempt a survivor may retry the gate with the remaining resources.

**Across new runs**, retain settings, tutorial and intro history, archive discoveries, memories and ending records. No mechanical advantage transfers. Start with a fresh seed, two starting knights, two relic sockets, zero fragments and corruption, a fresh route and no purchases, upgrades or proofs. No inherited technique, gear, stats or previous survivor.

### The campaign route

Preserve the finite route and skippable cinematic entrances. Reuse the authored regions, expanding them into interconnected spaces with landmarks, optional paths and quiet stretches. Use the seed to vary compatible enemy roles, side routes and encounter setups. Make the threat and extra reward visible before commitment. Keep the chosen wing order through retries.

| Departure | Required objective | Decision or escalation |
| --- | --- | --- |
| Nave assault | Clear the sentries and initial response. | Try the axes, Blink and Firstborn's signature before the first purchase. Return directly. |
| First wing | Choose Orchard or Red Lung. Activate the shrine, break the seal and secure regional proof. | Pick an approach based on enemy composition, discoveries and the active build. |
| Other wing | Secure the remaining proof. | Meet a new combination of familiar roles. Bank the objective or risk a detour. |
| Crossing | Reach shelter through the immune response. | Help the wounded keeper or consider its gift. Risk the extra surge for cargo and a reroll voucher. |
| Spine | Preserve the exterior reveal and overcome the final front. | Combine learned counters. Return for the last preparations. |
| Black Heart | Pass the original threshold and face Vesper. | Preserve the fight, ending choice and coda. No ordinary waves, shops or extraction inside. |

Shrines are landmarks, story and switches. Every knight can activate a seal directly. Preserve blue Orchard and violet Lung guidance. No shrine unlocks, mandatory casts or permanent grants of Phantom or Gravity. Proof records a secured objective independently of combat abilities. Collecting a memory can update the archive immediately but never pays repeat currency.

### Extract or press on

At a safe optional boundary show current life, knight, unsecured proof and haul, actual next threat and exact extra payout. Offer **Return** or **Press on**. A successful detour adds to the same receipt. No repeat farming, field drafts, wave shopping, Guild Beacons or mid-expedition rotation.

Use the existing five paid returns as the starting economy. Five fragments each, plus four for the optional Crown hunt and three each for the Lung and crossing risks, give 25 on the safe route or 35 plus a voucher at full risk. Reward completing a route, never raw wave count. More enemies must not require more shop visits.

## The Hollow Nave and the order

Keep the elevated, angled sanctuary, gold portal, ancient machinery, violet vegetation, visible autonomous knights and clear central floor. Click facilities or knights directly. Let the player spend as little time as they wish at home. Tell the story of reconstruction through working machinery and the knights' activity.

| Place | Role in the run |
| --- | --- |
| Muster | Start with Firstborn and Veylith. After the opening, offer both Riftbinder and Ascendant in either order. Each can join once. All four may live and fight in one run. Keep the existing simple memorial only. |
| Armory | Compare named technique offers, manage shared relics and commit circuits. Forge repairs can add an offer reservation or a discount on the first reroll. |
| Portal | Preview routes, threats and stakes, choose lead and support, then deploy. Securing both wing proofs restores the mechanism for a third shared relic socket. |

Facility upgrades belong to the order. Reveal physical repairs at meaningful milestones. No calendar, timers, expanded memorial, passive income or second currency.

### Four CyberKnights

Keep one original unadorned model and the shared dual-axe rig for now. Titles identify combat roles. All retain manual combos, charged strikes, Blink, Perfect Blink, ripostes and Veil Surge. Give each one passive, one signature on the same input and one support action. Every signature works on recruitment.

| Knight | Passive | Signature | Support from the Nave |
| --- | --- | --- | --- |
| **Firstborn** · original heavy melee knight | Axe blows inflict more stagger. | Great Cleave fuses both axes into an enormous greataxe. Sweep across the front and flanks, then strike back harder. | Break enemy guards in front of the lead. |
| **Veylith** · spectral mobility | Shorter Blink cooldown. | Leave an anchor, phase through enemies with Phantom's crossing cut, then optionally recast to teleport back. | Spectral decoys draw pursuers away. |
| **Riftbinder** · gravity and control | Longer axe reach. | Pull enemies together with Gravity and crush them at the center. | Throw a spectral axe that cuts on its outward and return paths. |
| **Ascendant** · aerial combat | Charged attacks launch smaller enemies. | Rise and dive into a devastating impact, usable from the ground or against launched prey. | Summon a knight to dive onto the target. |

Phantom belongs to Veylith, Gravity to Riftbinder. Remove both as universal actions. A fixed or heavy enemy can resist displacement while still taking the hit. Anchor returns must respect walls and ledges. Keep aerial targets readable, reachable and within the camera frame.

Choose a different living knight to support the lead. Build a single call through connected axe swings and perfect dodges. Trigger it manually. The supporter briefly manifests without taking control, inheriting the lead's equipment or running a second full combat rig. A lone survivor remains fully playable without a call. No progression from service, fatigue, XP, personal mastery levels or skill trees. Let offers and encounter matchups encourage rotation at home.

## Armory and build development

**Techniques belong to one knight. Relics and headquarters belong to the guild.** Name the recipient before the price. “Veylith · Iron Moon” permanently teaches only Veylith for this run. If Firstborn later sees Iron Moon, that is an independent purchase. Duplicate copies on different owners are valid. A surviving knight never loses a technique on extraction, failure by another lead, support duty or a change of equipment.

### Controlled randomness

- Each fresh shop draws one named offer per eligible living knight plus two shared relic offers. Show all recipients together. The lead has no priority. New hires receive their own seeded offer without rerolling existing stock. A reserved technique retains its owner and occupies that owner's next slot. A reserved relic occupies a shared slot.
- Draw from each knight's compatible unowned techniques and eligible evolutions. Avoid the same base technique twice on a rack when alternatives exist, prefer unseen options and avoid repeating a declined offer immediately. Allow the same technique on different knights across visits. Broad techniques are open to everyone. Signature changes must match the recipient.
- Once a knight owns a base technique, periodically surface its evolution alongside opportunities to start something different. After a missed refresh, prioritize an eligible evolution next time. Keep shared offers varied and suppress owned uniques, exhausted upgrades and effects with no remaining use. Let a player reserve an unsold offer or pay to reroll unsold stock at home. Respect the named owner and never replace a purchase.
- Persist the generated inventory, owner IDs, exclusions, paid rerolls, reservation and offer history. Reopening, changing lead, dying or reloading never generates a new hand. Retire offers for a fallen owner without free replacement. A newly banked objective refreshes once. All prices, counts and rarity weights are playtest values.

### Specialize through purchases

A technique changes play immediately. A later offer for that same owner can **evolve** it once. Choose one of two mutually exclusive transformations at purchase. No branching prerequisites, level grind or separate menu. Show one sentence for the base effect and the two outcomes only on inspection. Mix new tricks, simple improvements and exceptional late combinations. The following are prototype examples, not a fixed catalog.

| Technique | Immediate benefit | Pick one evolution when offered |
| --- | --- | --- |
| Iron Moon | Land a combo finisher to release orbiting blades for a short time. | **Crescent** sends the blades outward on the next heavy. **Eclipse** tightens the orbit and intercepts ordinary shots. |
| Arc | A finisher sends lightning through nearby enemies. | **Storm** jumps farther through crowds. **Return** sends the last bolt back into the original target. |
| Backdraft | Blink carries the current combo forward. | **Slipstream** extends the dash. **Reprise** lets a perfect dodge repeat the previous slash. |
| Toll | Charged blows penetrate ordinary guards. | **Hammer** greatly increases stagger. **Fault** sends a narrow ground cut through the line. |
| Red Feast | A completed combo restores extra Veil. | **Hunger** trades some Veil gain for healing. **Frenzy** briefly accelerates the next combo. |

Keep Iron Moon spectacular. Start by testing two blades for three seconds after a connected finisher, with a short reactivation delay. Each enemy can take one blade hit per interval across the whole orbit. Extra blades increase coverage while contact damage scales from the lead's basic axe strike. Refresh duration instead of stacking unlimited orbits. Tune damage, interval, coverage and uptime separately. Standing idle cannot keep an orbit alive.

Some offers can transform signatures directly. Firstborn could advance with the backswing, Veylith could leave a damaging echo on return, Riftbinder could delay the crush for a wider pull, and Ascendant could rebound into a second dive. Keep these occasional. A general technique can feel different on every knight without a class restriction.

### Shared relics

Store and freely re-equip purchased relics at home. Two equipped initially, up to three. The lead uses the shared loadout. Awakenings stay on the relic. Use shared actions to produce combinations without hard-coded pairs. A rare offer should change a plan, never be necessary to finish. Start with these candidates.

| Relic | One rule | Awakening idea |
| --- | --- | --- |
| Feathersteel · movement | Move faster while swinging. | Keep that speed while charging a heavy. |
| Split Bell · offense | Every third direct axe hit on one foe adds a heavy blow. | Interrupt ordinary windups. |
| Suture · defense | Absorb part of a hit, then recharge in combat. | Prevent stagger on that hit. |
| Glass Wake · mobility | Blink leaves a slowing trail. | Crossing it grants a burst of speed. |
| Lodestone · control | Finishers gather nearby smaller foes. | Gain Veil even against a fixed target. |
| Heartwire · target switching | Carry part of the previous axe hit onto a different target. | Slow that target. |
| Afterimage · ability | Repeat part of the first axe hit after Blink. | Repeat a larger share. |
| Hollow Crown · risk | Sacrifice maximum life for stronger direct blows. | Increase the damage bonus. |
| Spare Spring · rare | Store a second signature use. | Restore a use on entering a new encounter. |
| Choir of Steel · rare | During Surge a spectral knight mirrors each manual combo finisher. | Mirror the opening slash as well. |

Make a few powerful interactions visible. Riftbinder can gather a pack and land Arc through the crush. As support, Riftbinder can sweep Firstborn's guarded lane twice with the returning axe. Ascendant can launch prey, dive and release Iron Moon with a finisher. Veylith can Blink between targets to combine Afterimage and Heartwire. A mirrored hit cannot recursively mirror itself. Count a swing once for support charge. Let deliberate timing, positioning and setup produce extraordinary peaks.

### Spending choices

Starting prices for testing are five fragments per recruit, two per technique or evolution, three per ordinary relic, five per rare relic and five plus one circuit for the third socket. At 25 fragments a player can recruit both, buy two ordinary relics and make four technique purchases with one fragment left. The full-risk route can add a rare relic and a socket. Test concentrating four purchases on one lead against spreading them across the order.

Include economic upgrades alongside combat choices. For example, a two-fragment salvage contract adds one fragment on each successful optional objective for the rest of this run. Show it early enough to profit and preview the remaining eligible rewards. Another option is a forge improvement that discounts rerolls. Keep the upside tied to decisions. No farming or rewards for sacrificing knights.

## Campaign corruption

Start with four lit circuits. At home darken at most one per new shop to awaken an equipped relic, open the third socket or accept the keeper's gift. Storing an awakened relic disables its bonus without refunding corruption. No fifth point or cleansing through death. Keep ordinary shopping and swapping available at the cap.

The selected gift supplies the power. Preview cumulative pressure before confirmation. Start with reinforcements and rallies, then repairs and more simultaneous attackers, then faster guardian responses, then maximum pressure and the existing Heart recall. Preserve the keeper's alternative of giving life for protection from the first Heart pulse. Distinguish the keeper's faster Veil gain and faster threats from ordinary awakenings. Reflect darkened circuits in the sanctuary.

Keep Fracture as an optional reward for a precisely released heavy. The next heavy exploits the opening. Retire universal shrine marks, mandatory mark-source equipment checks, fixed relic links and automatic corruption attack copies in field combat. Preserve the protected finale. Favor rare dramatic moments over uniform damage bonuses.

## Combat, teaching and presentation

Keep the camera close to the action, hits weighty and silhouettes legible. Preserve contact effects, weapon trails, impact audio, hitstop and adjustable shake. Stage bursts around the player's actions, leaving enemy tells visible. Teach the first move when it becomes useful, then let players experiment. Show the support crest when relevant. Keep detailed stats, next evolutions and exact timing in inspection. No permanent instructions or combat build menus.

## Expedition variety

Build larger interconnected expeditions around changes in what the player does. Let a scout retreat to rally a patrol, shield bearers escort a repairer, a leaper stalk a flank or a ranged nest overlook a narrow crossing. Mix ambushes, pursuit, breaking a formation, navigating a live hazard, isolated duels and open horde battles. Alternate these with discoveries and quiet vistas. Keep enemies readable before increasing simultaneous attacks.

In the Orchard a high path might silence ranged cover before the courtyard, while a lower crystal passage offers a memory and a flanking pack. In the Lung a side valve might vent the next chamber or leave the hazard active for a shorter route. Reconnect branches at landmarks. Keep optional payouts finite and preserve the meaningful extraction decision. More waves are a tool for pacing, never the primary source of variety.

## The Immune Response and Enemy Design

The knight is the invader. Signal immune surges through sound, light, environmental reactions and visible enemy entry points. Give crowds a readable front, room to move and a limited number of simultaneous threats.

Give each region its own combat identity.

- The first Nave rush teaches cleaving and evasion.
- The Orchard favors leaps, flanks and crystal lanes.
- The Lung favors shield pressure and ranged cover.
- The second wing may react to the first extraction through encounter configuration or narrative state.
- At the crossing, preserve the sheltered route and the dangerous extra surge with a reroll redeemable at home.
- Preserve the skyline reveal and the final front along the Spine as curated campaign encounters.

Use memories, the wounded keeper, quiet passages and the optional Starwell and Bellows circuit to vary pacing. Adapt these into encounter events or short local detours instead of requiring lengthy traversal.

Keep the original crimson enemy palette, recognizable ivory details, atmospheric fog and CyberKnight silhouette without added ornaments.

### Reading a fight

Communicate enemy attacks primarily through animation, stance, sound and weapon motion rather than generic ground circles. A biter compresses under its cap before lunging. A hammer twists through its front swing and can guard into a backhand. A shield bearer can answer an idle block, while its exposed side takes extra damage. Bats bank away after firing. Slimes commit to a landing.

Use contrasting calls and brief highlights to reinforce poses. Keep floor warnings for genuine area hazards and marked landings. Preserve Vesper's existing warnings unchanged. Enemies should actively challenge the player's positioning, timing and aggression, with readable recovery windows and mixed-role encounters.

## Presentation and scope

Keep the world's gold portals, crimson enemies and violet corruption. Take the interface from the original CyberVeil health bar. Carry its engraved silver points and paired blue and violet stones into slender, symmetrical flourishes, open corners and fine dividers. Give headings a flowing serif hand. Leave space around each decision, with a soft shadow wherever the landscape competes with the words. Keep the knight and the scenery visible.

Use the same engraving for each relic or technique wherever it appears. Place paired gemstones around the main action and use a hollow silver setting for an empty corruption slot. Explain an upgrade through its owner, trigger and effect. Show the actual cost, remaining treasury and consequences before a commitment. Compare taking a bounty home with risking it side by side, including what death would take.

Headquarters uses an elevated diorama camera, visible autonomous knights, clickable facilities, a compact resource display and contextual management panels. Expedition gameplay uses the existing third-person camera and HUD, with clear objective tracking, health, Veil Surge, active build indicators and unsecured rewards. Keep the center of the screen unobstructed.

Use the shared model until the owner supplies visual redesigns. Identify the lead, supporter and offer recipient with consistent role glyphs, titles and motion. Keep detailed knight information behind deliberate inspection. Do not use color alone to distinguish an owner, risk or rare offer.
