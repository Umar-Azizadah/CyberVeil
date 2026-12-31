# CyberVeil — Game Design

> **Approved campaign design.** M7 extends the M6 opening through the remaining wing, the crossing, the Spine and Vesper. One order carries its build and losses through the entire campaign.

## Game Vision

CyberVeil is a 3D cyber-medieval guild-management and hack-and-slash action roguelite. Players rebuild an order of CyberKnights within the Hollow Nave, then personally lead individual knights into the dying mechanical god Veymar through short, cinematic combat expeditions.

The game has two complementary perspectives: an elevated, angled management view of a living miniature headquarters and a cinematic third-person action view during expeditions. The campaign, guild progression and roguelite mechanics form one unified experience, not separate modes.

The objective is a compact, difficult, rewarding indie game with AAA-inspired presentation. Depth comes from combat mastery, meaningful management decisions, risk-taking and build experimentation rather than a large traversable world or a lengthy campaign.

### Design pillars

- **A living order:** CyberKnights physically inhabit the headquarters; the player develops a roster rather than managing an abstract collection of statistics.
- **Cinematic combat:** Handcrafted arenas, dramatic entrances, readable enemies and responsive, weighty dual-axe combat.
- **Risk and return:** The wings and crossing let the player bank progress or stake a knight and the entire haul on one more encounter.
- **Transformative corruption:** Combat evolutions and relics change how the player fights, with greater power provoking a stronger immune response.
- **Compact, replayable scope:** Reuse the existing world and assets through varied encounter sequences instead of building an open world.

## Story

Veymar is an ancient cyber mechanical god of unknown origin. For countless ages, civilizations have flourished upon and within its colossal body. Its heart sustains life, its veins distribute energy, and its machinery supports entire ecosystems.

Veymar itself is the world.

But Veymar is dying. Its internal systems are collapsing, corruption is spreading, and its civilizations are falling into darkness.

The player rebuilds the order of CyberKnights in the Hollow Nave. Its ancient machinery preserves the record of those who served. It cannot bring back a lost consciousness. Living knights take up their predecessors' weapons and descend into Veymar to restore its heart.

Throughout repeated expeditions, the order discovers that hostile creatures are manifestations of Veymar's immune system. The inhabitants' excessive extraction of energy is slowly killing the very being that sustains their existence. The knights' own pursuit of power participates in this conflict.

At the Black Heart, the deployed CyberKnight confronts Vesper, Veymar's final guardian, and must decide between two endings:

- **Save Veymar:** Sacrifice the CyberKnight's energy to restore Veymar's heart.
- **Carry the City:** Allow Veymar to rest and inherit the responsibility of sustaining its civilization.

Preserve the existing Vesper encounter, arena, attack warnings and ending content unchanged pending the owner's explicit redesign. Only the surrounding campaign access and return flow may be adapted as necessary.

The inhabitants remain nameless, with their origins and biology deliberately ambiguous. Do not reference humanity or identify a specific species. Preserve the mystery surrounding Veymar, the CyberKnights and the world beyond the Colossus.

## One campaign, one run

All quantities are first playtest values. See the [implementation plan](IMPLEMENTATION_PLAN.md) for the migration and evidence.

A run begins when the order lights the Hollow Nave. It ends when the last knight dies, the player explicitly retires the campaign, or the existing ending plays. Between those points the same order, treasury, equipment, darkened circuits and decisions travel through every expedition. Closing the game suspends the campaign.

The central question changes as the order advances. Early on, which move should carry this run? After a narrow escape, is a third knight worth more than a second relic? At the Spine, is one more darkened circuit worth carrying into the Heart?

### The campaign route

A campaign seed fixes shop draws, entry directions and enemy combinations within each challenge. Each wing draws one of two familiar pressures for its optional fight, disclosed at the portal. In the hunt, favor a leaper flank or ranged cover. In the Lung, favor shield pairs or a vent with mobile biters. Substitute roles within the budget. The player chooses the wing order. Each row below represents **one required deployment** on a deathless route. A successful return closes that objective and opens one new shop. The Armory shows the upcoming prices before the first deployment but has no stock until the first extraction. No paid stage can be repeated. The first five each pay five fragments. The sixth resolves the story.

| Departure | Required objective | Decision or escalation |
| --- | --- | --- |
| 1. Nave assault | Clear the sentries and two assault waves. | Teach the axes and Blink. Return for the first shop. No extra fight on the first visit. |
| 2. First wing | Choose Orchard or Red Lung. Learn Phantom or Gravity at its shrine and use it on the seal. Break the response. | Choose the power and regional threats to face first. A single optional fight follows the clear. |
| 3. Other wing | Secure the missing proof and second power. | Add a complementary role to the existing formation within the attack budget. Offer a different optional fight. |
| 4. Crossing | Survive the crossing and reach shelter. | Take the sheltered return or risk the existing extra surge for the bonus and one shop reroll. |
| 5. Spine | Preserve the exterior reveal, then clear the final front. | Combine learned counters under the existing front pressure. Return for final preparations. No optional wave beyond the front. |
| 6. Black Heart | Pass the original threshold and face Vesper. | Preserve the fight, choice and coda. No shop, extraction, extra waves or ordinary bounty inside. |

Keep staging short. Reuse stepped entrances and the authored routes. Start at the current frontier, even on a retry. Advance difficulty primarily through formation, shield cover, flanking, environmental pressure and combinations of familiar tells. Keep M5's stronger individuals, smaller packs and limits on simultaneous attacks. Do not multiply enemy life by both stage and corruption. Vesper takes no campaign difficulty modifier.

### Extract or press on

At a safe wing or crossing boundary the portal displays the knight, current life, five fragments at risk, proof, actual next threats, corruption and exact additional payout. Offer **Return** or **Press on**. This is the only economic decision in the field. No build, loot, recruitment or shop overlays interrupt attacks or wave breaks.

- Returning banks five, secures the objective and opens the next shop. In a wing, the shrine power becomes available to the whole order. Forgoing a side challenge closes it permanently for this run.
- Pressing on keeps the same knight, wounds, Veil, cooldowns and build. One extra encounter only. A mixed assault or the crossing surge adds three. An elite hunt adds four. The Orchard offers the Crown hunt. Break the seal first, then clear two resident guards and the waves. Reserve the Crown for the hunt so the same keeper never fights twice. The Lung keeps its Costal Guard and offers a mixed assault. The crossing offers its existing surge. Vary entries and escorts by seed.
- Winning the optional encounter banks the whole haul and returns home. Dying anywhere before extraction loses the haul, the pending proof and the knight. Choosing a wing locks the order on deployment. Retrying a failed wing cannot change the first wing. Another living knight may retry that same stage and offer. No payment, new stock or recovery tick occurs on failure. No farming kills, repeatable contracts, passive income or restocking by reloading. An extra fight consumes no second shop visit.
- The portal shows the optional threat before departure, too. Preserve the shrine's safe first cast, the gold memory and optional environmental discoveries. A discovered memory can enter the archive immediately. Story proofs, spendable rewards and newly taught combat powers require extraction. No repeated memory pays fragments.

## The Hollow Nave and the order

Keep the elevated, angled 3D diorama. Preserve the silver and ivory machinery, violet currents, fog, golden portal, clear central floor and small visible knights. Click a knight or facility directly. Support mouse, keyboard and controller. Show fragments, living knights, darkened circuits and the next objective at the edges. Approach each return as a short scene. The survivor walks in, the haul settles, and a vacant station makes a loss visible.

| Place | Player action |
| --- | --- |
| Expedition Portal | Inspect the next required objective, choose a wing when available, see threats and payout, select one living knight and confirm deployment. |
| Armory | Buy evolution ranks, inspect relic links, reroll stock, equip relics and decide whether to darken a circuit. Preview the selected knight's effective build. |
| Muster and memorial | Reuse the left chamber's footprint and machinery as an oath station. Inspect the reserve, recruit one new knight or read a fallen knight's record. Remove revival controls and reconstruction imagery. |

### Service, succession and permanent death

- **Start with two living knights.** The original CyberKnight leads the first tutorial. A second already stands watch, so an early mistake leaves a real choice of successor. No resource payment is required to switch. Both keep the original silhouette and axes. The inhabitants remain nameless. Use role icons, personal marks and service records.
- **Specialties change play.** The founder contributes one rank of Toll, the reserve one rank of Backdraft. After the Nave, offer one candidate with Iron Moon or Glass Rain, fixed by seed and visible before purchase. Recruiting costs five fragments. At most three distinct knights can ever serve in a campaign, including those who die. No dismissal, replacement supply or emergency revival.
- **Service matters.** After two successful extractions by the same knight, their specialty contributes a second rank. One service mark per banked stage. Kills and optional fights award no additional marks. Sum personal and purchased ranks up to the existing rank-three cap. Preview overlap and show which ranks another knight would inherit. No hidden loss of a purchased rank.
- **Why rotate?** A successful knight returns winded. On their next departure they start with 75% life unless another knight has banked a stage since. A fresh knight starts at full life. A winded knight can always deploy. Benched knights visibly rest and recover only on another's successful return. No stacking penalty, timers or paid healing. Normalize starting life to full for every Black Heart attempt and show this at the portal. No recovery within a continued expedition beyond existing combat effects.
- **Death is final.** Record the fatal blow, a counter tip, service and lost cargo. Extinguish the knight's station. Remove that identity from selection forever within this campaign, including the founder. Their specialty and service die with them. The order keeps its purchases, treasury, powers already secured, proofs and corruption. With one survivor left, show an explicit last-knight warning. With none, close the campaign immediately, even if a recruit was affordable. No last-chance shop.
- **A choice after loss.** A winded founder and a fresh reserve reach the Lung with five fragments. Recruit a third knight, buy a relic, or buy an evolution and save two. Sending the reserve preserves the founder and rewards dodging. Sending the founder risks a veteran for stronger heavy blows. No background missions, consumable upkeep or passive fragment production.

## Armory and build development

The order owns the build. Only the deployed knight's specialty changes when swapping. Equipment can be rearranged freely at headquarters, including after a death. Deployment locks the loadout until return. Keep the existing six evolutions, eight relics, manual inputs and proc rules. Let the player see which action triggers an effect and what a linked upgrade adds.

| Offer | Starting rule |
| --- | --- |
| Evolution | Three fragments per rank. Up to three purchased ranks per line. Ranks are always active. Show effective rank before and after for every survivor. |
| Relic | Four fragments for a unique relic. Own any purchased relics for the campaign. Equip two initially. Stored relics grant no effects. |
| Third socket | Five fragments and one permanent corruption. Always available once both wing proofs are banked, provided corruption is below four. |
| Reroll | One fragment, then two, then locked for this shop. A crossing voucher waives the first fee, consuming that roll. Never reroll a recruit. |
| Awaken | No fragments. Add one corruption to awaken an equipped, unawakened relic. Preview the gift and the next threat. No refunds or resale. |

Each of five successful returns deals four offers, normally two evolution ranks and two relics. Purchases remove offers until the next roll or restock. A reroll replaces only unsold offers. Preserve one unbought offer for the next shop for free by marking it before deployment. It occupies one of the next four spaces. No reservation beyond the final shop. Taking a loss preserves the exact stock, prices, reservation and remaining rerolls. Reopening a window changes nothing.

1. Filter owned relics, capped lines, duplicates and effects with unavailable prerequisites. Keep Press Choir tied to Touch, Borrowed Edge to Roots and campaign Phantom, Heartwire to Iron and campaign Gravity. Require a working mark source for effects that need one. Keep the memory discoveries reachable using existing local detours. Keep denied offers out of rerolls.
2. The first shop guarantees an affordable rank and a relic that links to a living knight's specialty. Include that evolution in the same deal. The specialty lets the player try the pair immediately for four fragments. On subsequent first deals, include one compatible complement to something owned when possible. Keep the other draws random. A synergy offer need not be the strongest immediate purchase.
3. Draw without replacement. Favor unseen offers on rerolls. Fill shortages from the other category. Show fewer offers if necessary. Disable paid rolls with no possible change. Never charge for an invalid purchase. No debt, interest, idle earnings or random shop events.
4. Show a compact comparison before spending. For example, Split Bell marks the third slash. Toll makes a heavy erupt and their link fractures survivors. A reserve carrying Afterimage can instead Blink through a windup, leave a Backdraft blast with extra reach, then release an echoed charged heavy if awakened. Heartwire and Arc reward tightly packed targets once Gravity is secured. Preserve the rule that generated hits cannot start another chain.

### Economy check

The safe route pays **25** before Vesper. Taking every optional fight pays **35** plus one reroll voucher. Then the shop closes on deployment. A safe player can afford four ranks (12), two relics (8) and a third knight (5), or buy two ranks (6), three relics (12) and the socket (5), leaving two. The full-risk route can buy four ranks (12), three relics (12), a socket (5), a recruit (5) and one paid first reroll (1). These are possible budgets, never guaranteed stock. No purchase, proof or finale entry requires the optional money.

Example opening with five fragments and an offered Toll and Split Bell. Buy the Bell for four and keep one. The founder's specialty activates the link immediately. Reserve Toll for the next deal. After a safe wing extraction the order has six. Two ranks cost all six, a new knight leaves one, or one rank and a reroll leave two. If the founder dies before banking, the reserve inherits the Bell but must purchase Toll to recreate that combination. The same offer survives the loss.

## Campaign corruption

Each campaign starts with four lit circuits at zero corruption under normal rules. Darken at most **one circuit per new shop**, either to awaken a relic or to open the third socket. Unused opportunities expire when the next shop arrives. Failure never refreshes the allowance. This makes early investment valuable and prevents buying every gift just before Vesper. Awakening and opening the third socket each darken one lamp at headquarters. Make these steps deliberate, with a separate confirmation. Equipped awakened relics grant their gifts. Storing one turns off the gift and leaves its circuit dark. Re-equipping costs nothing. Never allow a fifth point. At the cap, ordinary purchases and swapping remain available.

| Level | Power and pressure, cumulative unless stated |
| --- | --- |
| 0 | Standard loadout and existing base packs. |
| 1 | First gift or socket. One extra reinforcement per ordinary wave. Couriers can rally their partner where present. |
| 2 | Surge marks enemies. Repairs become possible. Allow a third committed attack in wing assaults, retaining the smaller hunt budget. |
| 3 | Ripostes echo. Keepers can send aftershocks. Two extra reinforcements total per wave. |
| 4 | Surge can repeat a break. Preserve Vesper's original maximum-corruption recall using the last secured wing. |

Only equipped relics can be awakened. A third awakening requires buying the third slot or temporarily swapping a relic. A fourth point is possible through the socket and three awakenings even without a vow. Before each commitment show the active gift, any new shared perk, the next room's changed composition and the unrecoverable cost. Show the actual hazard when unlocked without revealing Vesper early. On the last visit explicitly warn if a level adds no remaining field penalty. Holding back therefore leaves room for one final opportunity. Keep the old conduit cleanse out of this campaign. Any existing vow or keeper option that changes corruption must consume the same budget once. Defer enabling those variants until tested. Keep their story and legacy saves intact.

## Combat, teaching and presentation

Preserve and enhance responsive, weighty manual dual-axe combat: combos, charged attacks, dodging, Blink, ripostes, existing corruption abilities and Veil Surge. Retain impactful audio, hitstop, screen shake, weapon trails, enemy damage flashes and contact-point effects. Prioritize responsive controls and readable combat over spectacle that obscures threats.

Open on the city going dark. Highlight the first knight, the reserve and the Portal. The first sentry teaches reach. The pair teaches Blink, riposte and charged attacks. The gold memory remains optional. Flow straight into the waves. Kills still trigger combat effects, streaks, feedback and Veil generation. Drop kill XP, field drafts and the in-combat upgrade bar. Show the current wave, danger, equipped effects and secured objective progress. Explain first purchases only once the knight brings money home.

Keep short skippable establishing shots, existing third-person movement, shrine interactions, blue Orchard and violet Lung guidance. Award local shrine powers automatically on interaction. Teach with a safe cast and live targets. Move any rear aqueduct reward into a discovery or shop eligibility, never an in-field build pick. Retain pause references and adjustable shake.

## The Immune Response and Enemy Design

The knight is the invader. Signal immune surges through sound, light, environmental reactions and visible enemy entry points. Give crowds a readable front, room to move and a limited number of simultaneous threats.

Preserve regional combat identities:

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

## What survives

| Lifetime | Contents | Boundary |
| --- | --- | --- |
| Profile | Settings, tutorial and intro flags, archive, memory discoveries, eligible content, ending history and unlocked vow options | Keep on a new campaign. No fragment stipend, combat ranks, free relics or automatic wing proofs. |
| Campaign | Seed, current frontier and secured powers, treasury, stock, purchases, roster and memorial, personal service, corruption, story choices | Persist through every deployment and loss. Seal the final record at victory, extinction or retirement. |
| Expedition | Deployed identity, temporary life, Veil, charge and cooldowns, encounter and pending rewards | Carry uninterrupted on continuation. Settle once. Start the next departure with its stated life, zero Veil and ready actions. |
| Encounter | Active actors, projectiles, effects, threat reservations and local hazards | Rebuild at an authored safe checkpoint. Never replay a paid result. |

A lethal hit commits loss before the return screen. A pending death cannot be suspended or converted into an extraction. An explicit forfeit after deployment has the same cost, with confirmation. Normal quit preserves the attempt and locked route at its last safe boundary. If Vesper kills the knight, another living knight can retry the same gate with the same economy. The boss fight starts fresh. Victory enters the unchanged ending sequence. The sacrifice in Save Veymar counts as a victory even with one knight left.

Show a short closing record with stage reached, knights lost, surviving build, ending or cause, and discoveries. **New campaign** requires explicit confirmation when replacing a live run. Start a new seed, treasury at zero, two fresh identities, empty purchases, the original two slots and a fresh route. No surviving knight crosses into the new campaign. Replay value comes from different wing orders, stock, affinities, linked builds, corruption commitments and both endings.

## Presentation and scope

Keep the world's gold portals, crimson enemies and violet corruption. Take the interface from the original CyberVeil health bar. Carry its engraved silver points and paired blue and violet stones into slender, symmetrical flourishes, open corners and fine dividers. Give headings a flowing serif hand. Leave space around each decision, with a soft shadow wherever the landscape competes with the words. Keep the knight and the scenery visible.

Use the same engraving for each relic or evolution wherever it appears. Place paired gemstones around the main action and use a hollow silver setting for an empty corruption slot. Explain an upgrade through its trigger, effect and equipped partner. Show the actual cost, remaining treasury and consequences before a commitment. Compare taking a bounty home with risking it side by side, including what death would take.

Headquarters uses an elevated diorama camera, visible autonomous knights, clickable facilities, a compact resource display and contextual management panels. Expedition gameplay uses the existing third-person camera and HUD, with clear objective tracking, health, Veil Surge, active build indicators and unsecured rewards. Keep the center of the screen unobstructed.

Retain the original exterior reveal, world, enemy palette, audio, environments, axe handling and both endings. No campaign modifier or ordinary defender enters Vesper's arena. Reuse the existing three regions and later authored approach. Limit the first version to assaults, one hunt, three facilities, three knights over a campaign, six evolution lines, eight relics and one currency. Keep encounter pacing near 1–3 minutes and typical expeditions around 3–8 minutes. Measure campaign pacing separately, including decisions at home.

**First approval test.** Play the Nave continuously, spend the first five fragments, choose a wing, lose the founder on a bonus fight and return as the reserve. The new knight must use the purchased effects, face the same unresolved frontier, and receive no duplicate income. Compare against a safe extraction and a campaign-ending loss. Expand to the full route only when this loop is worth replaying.
