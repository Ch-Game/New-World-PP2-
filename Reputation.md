# Reputation System (Proposal)

This document describes a proposed reputation system; it is not implemented yet. Reputation measures how a group views the player, and can rise or fall because of the player's choices. It is separate from the character's existing global `Morality` value. See [Economy.md](Economy.md) for dynamic prices and price bounds.

## Reputation tracks

Track standing from `-100` to `100` for each faction or settlement authority. A character can be trusted by one group and disliked by another. NPCs and shops should use the track relevant to their group, not a single world-wide reputation score.

| Score | Standing | Typical response | Reputation shop modifier |
| ---: | --- | --- | ---: |
| -100 to -51 | Hostile | Refuse service, impose consequences, or offer limited recovery paths | +10% |
| -50 to -11 | Disliked | Cautious service; some tasks or options unavailable | +5% |
| -10 to 10 | Neutral | Standard access and prices | 0% |
| 11 to 40 | Friendly | More dialogue or minor local opportunities | -3% |
| 41 to 75 | Respected | Better access, contracts, or services | -7% |
| 76 to 100 | Trusted | Highest trust-gated access and best standing-based prices | -10% |

Shop modifiers apply to the market price and then combine with Charisma within the bounds in [Economy.md](Economy.md). They should not stack beyond the documented combined discount/surcharge limits.

## Actions and standing changes

Change the relevant group's standing when the group learns about an action. Suggested starting ranges:

- Minor helpful or harmful action: `+1` to `+3` or `-1` to `-3`.
- Meaningful contribution, betrayal, theft, or public offense: `+5` to `+15` or `-5` to `-15`.
- Major quest outcome, saving or attacking a settlement, or a decisive faction choice: `+20` to `+30` or `-20` to `-30`.

Examples of positive actions include completing local contracts, protecting residents, returning important property, and supplying scarce goods. Examples of negative actions include theft, attacking members, breaking agreements, and helping a known enemy. A quest's outcome can affect multiple factions differently.

Only apply changes to factions that witnessed the action or received credible information about it. A witnessed crime can affect a group's standing immediately; rumors or reports can spread consequences to allied groups later. Unseen actions should not automatically change every faction's opinion.

## Rules for fair progression

- Clamp each track to `-100` through `100`.
- Apply reputation once per meaningful event, not per repeated interaction or enemy spawned. Repeating a farmable action should give sharply reduced or no additional standing.
- Weight rewards by meaningful risk, effort, and lasting outcome; avoid granting major standing for trivial purchases or routine combat.
- Do not silently erase consequences over time. Let players recover through relevant, difficult actions such as restitution, a public service, or a faction quest. Recovery should not instantly remove severe consequences.
- Explain large standing changes and show the affected faction and resulting standing band. Where appropriate, let the player learn about consequences through dialogue or reports rather than revealing all hidden faction information.

## Unlocks and consequences

Use standing bands as gates, not as a substitute for quests or character requirements. Possible effects include access to faction vendors, special contracts, safe passage, dialogue choices, training, or faction support. Hostile standing can close those options, increase local prices, or trigger a warning or other proportionate consequence. Important content should retain a reasonable alternate route so a single early mistake does not permanently block the main adventure.

Keep unlock requirements explicit and consistent. For example, a vendor might require `Friendly` standing, while a faction champion's quest might require `Respected` standing plus completion of a prerequisite quest. Reputation should not grant combat power automatically unless a reward explicitly says so.

## Relationship to morality and the economy

- `Morality` remains a broad character trait or alignment value. Reputation is the opinion of a particular organization or community; the two can disagree.
- Actions can affect morality and one or more reputation tracks, but neither value should be inferred automatically from the other.
- Reputation affects trade through the standing-based modifier table above. Local supply and demand affect prices separately, so a trusted player can still pay more for scarce goods.
- Quest, faction, and trade outcomes should be the main reputation sources. Gold, XP, and reputation are separate rewards and should be balanced independently.

## Persistence and implementation notes

Save each faction's standing with the character or world state so it survives reloads. Store event identifiers or equivalent completion state to prevent repeated reputation rewards. If the game has no faction data model yet, begin with a small named set of groups and expand only when content needs it.
