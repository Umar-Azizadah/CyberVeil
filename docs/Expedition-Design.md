# CyberVeil | The cost of a heartbeat

Approved design • [Vision](../GAME_DESIGN.md) · [Baseline](Heart-Audit.md) · [Production](Release-Plan.md)

[Current review notes](Journey.md) and [the game design](../GAME_DESIGN.md) govern the playable campaign. The following economy and pacing examples describe the earlier design. Regional waves now provide the main combat rhythm, with fast upgrades at breaks, an introductory skirmish before the first relic, and a quieter approach to the existing Vesper encounter.

**Every time the Knight takes power, show where it came from.** Pull life through a conduit and the axes grow a second edge. A row of lamps above goes dark. A red creature abandons the fight to stitch the wound. By the time Vesper kneels, the player has personally repeated the act that is killing the world.

The opening order is to cleanse the heart. The last choice is who will pay to keep the city alive. Between those moments, one campaign runs through the same physical place. Timing, damage and economy values below are starting hypotheses.

## A successful expedition

| Active minutes | What the player does | What changes on return |
|---|---|---|
| 0–1 | Wake beneath the Hollow Nave in the service cradle. Move immediately. Cut a feeder loose, evade one clearly marked strike, choose the first of three relics. See two lit routes and their risks. | A scar on the cradle marks the last cause of death. Skip the order and start moving in five seconds. First draft stays. |
| 1–4 | Pick Orchard of Glass or Red Lung. Fight through an approach and its guardian, recover Phantom or Gravity, use it on the seal and draft again. | The learned action is available at spawn. Reclaim the chamber's current to power this expedition's seal. |
| 4–7 | Cross the upper return. Choose an exposed conduit with a reward or a sheltered repair path. Clear the other wing under changed conditions and take the third draft. | The second wing gets one reinforcement pattern telegraphed by the first wing's departing red courier. Order changes the test. |
| 7–9 | Open the junction, defend or drain the repair line. Follow the mender through the Nave wall to the optional Forgotten Garden. Take the last draft at the junction. | A known passage gets a direct map mark. The keeper remembers prior treatment but offers a fresh choice. |
| 9–11 | Step onto the Spinal Walk. Let the music fall away as the hand rises. After the footfall, cross a moving pressure front and fight a mixed patrol in the lee of the wrist. | Keep the vista in motion without camera lock. Change the patrol and the side the pressure front starts on. |
| 11–15 | Enter the Black Heart, fight Vesper, read the final memory and choose an ending. | Both outcomes remain available. Shorten the entrance after it has played once. |

Measure **12–18 minutes median for successful human runs**, excluding pause and time spent reading. The present automated route is very short. Prototype the timed route before expanding it. If it runs short, add decisions under pressure to existing spaces, then retest. Keep empty return trips under 20 seconds. Never pad a room with health or unskippable waits.

## Death is how the campaign remembers

- On death, identify the killing attack, last corruption threshold and one actionable counter. Show the memory or technique retained. One input reconstructs in the Nave. Reset health to base, temporary life, Veil, corruption, relics, current, enemies, doors, hazards and Garden treatment. Abandon requires confirmation and gives no extra reward. Pause offers resume, suspend or abandon.
- First shrine contact permanently teaches the corresponding action. A first perfect press reversal records the press timing at the cradle. First ward break reveals the tether counter in the archive. An early death still records the last threat and its tell. Three existing memorials award one **remembrance** each, once per profile. Spend one at the cradle to add one of three advanced relics to future drafts, in any order. No repeat currency farm, permanent damage ladder or required death.
- The first victory is possible on the first expedition. A victory records the decision, plays its coda and closes that timeline. Re-enter through the cradle's stored memory of the last night. Leave the original ending on the profile. New choices add alternate memories without undoing the sacrifice.
- After first victory, optional vows appear at that same cradle. Start at one corruption or forgo sheltered repairs. Clear either to combine both. Record the hardest clear, relic set, seed and endings. Reward a changed crest and final inscription. No parallel queue, separate campaign, endless waves or mandatory grind.

## Two gauges, one difficult decision

**Veil** is the short combat rhythm. Earn it on actual hits, precise dodges and successful press reversals. Empty casts, hazard idling and secondary effects give nothing. Spend 100 on the existing Surge. Test seven seconds of enhanced cuts, one second of protection and 12 life restored. Keep the three-hit cadence, heavy release, lock, directional Blink, hitstop and 1.45-second riposte window.

**Corruption** is the expedition cost. Four visible notches persist through Surge. At each draft, take a normal relic free or draw directly from the conduit for one notch and awaken that relic. At four, normal picks remain available. Let the player preview the consequence before confirming. Each notch lights an axe vein and extinguishes one overhead circuit.

| Notches | Power | Immune response |
|---|---|---|
| 0 | Full base moves and normal relics | Standard authored pack |
| 1 | First awakened effect | A visible red courier marks the next reinforcement socket |
| 2 | Surge also fractures nearby foes on entry | One repair tether in the next eligible pack. Sever its source or interrupt the channel |
| 3 | A successful riposte leaves a delayed axe arc | One delayed pressure ring after a marked guardian attack, including Vesper |
| 4 | The first fracture broken per Surge repeats the consuming cut | Vesper recalls the last extracted wing's attack after the ward breaks |

Responses begin at the next safe encounter boundary. Replace an attack where needed to preserve a safe line. Never stack an extra ring with a mandatory pulse. Repeat cuts cannot generate more repeats. The vulnerable courier can be intercepted to cancel its reinforcement.

Once per run at the junction, return one notch and deactivate the most recent awakening to restore a dark circuit. The Garden offers a different bargain. Give 20 life, leaving at least one, for the first-pulse shield, absorb for one notch and faster Veil, or leave. Disable absorption at cap. Remove the automatic full heal before Vesper. Offer a limited repair **before** the Garden. Keep choices legible even when already wounded. Test replacing kill healing with one small heal per cleared room.

## Eight relics, four picks

Offer three distinct unowned choices. Start with five eligible relics. When fewer than three qualify, fill spare slots with one small repair and one awakening of a held normal relic at its usual cost. Allow passing even if every slot is exhausted. Always offer a free choice. Never draft a move the player cannot use. The guaranteed route tools stay outside this pool.

| Relic | Normal effect | Awakened effect |
|---|---|---|
| Split Bell | Third cut marks one target for fracture | The mark jumps once when consumed |
| Afterimage | Perfect Blink leaves a cutting echo | The echo repeats the next heavy instead if charged in time |
| Lodestone | Charged hits draw nearby light foes inward | Release also pulls exposed repair threads into axe reach |
| Glass Wake | Blink through a marked foe to leave a cutting seam | A finisher detonates the seam |
| Suture | Breaking a fracture stores one hit of stagger protection | Spending it emits a short interrupt |
| Press Choir | A timed dodge arms the next heavy with a pressure ring | A ring crossing a seam fires along it |
| Borrowed Edge | Crossing an enemy with Phantom primes the next reverse cut from behind | The return cut carries the target's fracture to a second foe |
| Heartwire | Gravity links two pulled foes for the next direct axe impact | A linked kill snaps the thread across intervening foes |

Start with the first five. Unlock the last three with remembrances. Borrowed Edge needs Phantom and Heartwire needs Gravity. Bias one slot toward a held interaction when eligible. Preserve a choice outside that interaction whenever possible.

**Three ways to play the same room**

- Split Bell + Glass Wake + Press Choir. Finish the chain, Blink through the marked guardian's reply, release a heavy down the seam. Position the line through its escorts.
- Lodestone + Heartwire. Pull two escorts together, link them and charge the weaker one. Aim the breaking thread through the guardian. Against a lone boss, let Gravity link a ward anchor instead.
- Afterimage + Suture + Split Bell. Hold close enough to bait a strike, Blink late, break a mark with the riposte and spend the stored protection committing to a heavy. Suture prevents stagger only. Greed still costs life.

## How Veymar fights back

Use the existing Mushroom as a chasing biter and a bright-crested courier. Reuse the Golem as a committed hammer and a stationary stitcher that channels a visible, interruptible repair. Never compel the player to kill the friendly Garden mender. Teach each role alone before combining it.

- **Orchard guardian** wears a branching glass crown. It plants two crystal lanes, then charges the marked lane. Bait it into a growth to shatter its armor. A precise dodge yields a faster opening. Neither solution needs Phantom.
- **Lung guardian** braces behind a piston. Step out of the press, then hit the exposed back, or reverse the press with Blink. Never require Gravity to win it. If Lung comes second, let Phantom slip behind the brace. If Orchard comes second, Gravity can pull a biter into the lane.
- **Vesper** keeps the arrival, hammer, two shield keepers, reversible pulse and paired second phase. Expose the crown as the warning silhouette. At high corruption, reuse one wing tell on the next recovery. Keep the ward break as a real damage window. The last strike stops the score and exposes a conduit running upward to the city.

Pick one of three hand-tested packs per wing approach and crossing, one of two patrols on the Spine, and a hazard socket from a compatible list. Draw once per expedition with independent encounter and reward seeds. Show route icons for threat, repair or draft enhancement before committing. Exposed conduit grants one reroll, sheltered route repairs 20 life. Choose once. Exclude the last opening pack if alternatives exist. Give spawned enemies a visible entrance. Cap simultaneous melee commitments at two and major ground tells at one. No attacks from an unseen spawn, hard counters to a build, sealed exits without a current, or unavoidable damage on entry.

## Story and presentation

The first feeder sends power uphill. At the press, a repair creature shields a vein. The three anonymous memories show a planted forest, a shield patch and a hand feeling iron breathe. In the Garden, the same creatures tend one another. On the wrist the lit windows sit directly above extraction pipes. The last conduit pulses in time with the failing heart. Deliver the extraction revelation here even if the Garden was missed. On returns change one line or prop per discovery, and keep a short optional archive at the cradle. Leave origins and the world beyond the silhouette unexplained.

**Save Veymar** drains the axes and then the cradle. The city rises with a single step as the Knight goes still. **Carry the City** quiets the pistons. The skyline lights in sequence across the Knight's shoulders. Use the existing vista, two camera moves, light states and two arrangements of the same pulse. Neither ending requires a perfect run or a morality score.

Keep the crest and cooldown sockets fixed through bosses. Put four distinct tooth shapes beside the spendable Veil arc. Show the next immune response in the draft, current effects on pause, and the reason for damage on death. Offer text scale, subtitles, separate music/effects, reduced flash, shake and camera motion, and remapping. Pair danger red with a closing ring and low knock, safe reversal with a split ring and bright chime. Reserve magenta for player cuts. Duck music on the tell, thin particles around the feet and silhouette the Knight against the dark floor. Preserve the original axes, impact timing, mechanical ribs and sunset. Pull the boss camera back while maintaining lock when the crown hides the Knight.
