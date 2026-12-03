# Economy System (Proposal)

This document describes a proposed economy system; it is not implemented yet. It builds on the current gold-based shops, item rarity/stat values, and Charisma shop discounts. See [Reputation.md](Reputation.md) for faction standing and how it affects trade.

## Goals

- Make higher-tier equipment require increasingly more gold, similar to an exponential XP curve.
- Let prices rise and fall in response to activity, without permanently inflating the whole world.
- Keep common supplies affordable and prevent discounts or trading loops from breaking the economy.
- Make reputation useful in shops without replacing item value or player progression.

## Price progression

Give each item a base value from its useful stats and category, then apply a tier multiplier. A starting curve is:

`tier multiplier = 1.6 ^ (tier - 1)`

| Tier | Example rarity | Multiplier | Example cost for 10-gold base item |
| --- | --- | ---: | ---: |
| 1 | Common | 1.00 | 10 |
| 2 | Uncommon | 1.60 | 16 |
| 3 | Rare | 2.56 | 26 |
| 4 | Epic | 4.10 | 41 |
| 5 | Legendary | 6.55 | 66 |
| 6 | Mythical | 10.49 | 105 |

Round to the nearest whole gold and enforce a small minimum price. The exact base-value formula and tier mapping can be tuned after playtesting. Keep ordinary quest and encounter rewards growing more slowly than this curve, so top-tier purchases take sustained play rather than one lucky reward. Gold rewards can still increase with challenge, but should not automatically match each item's price multiplier.

## Final shop price

Calculate each offered price in this order:

1. `tier price = base item value * tier multiplier`
2. `market price = tier price * local market index`
3. Apply the buyer's reputation and Charisma modifiers.
4. Round and apply the minimum price.

Suggested bounds:

- Local market index: `0.75` to `1.75` of baseline.
- Combined reputation and Charisma modifier: `0.65` to `1.10` of market price. Positive modifiers can never reduce the total price by more than 35%; negative standing can add at most 10%.
- Prices must never become zero or negative.

The current maximum Charisma shop discount is 40%. If this system is adopted, cap the **combined** discount from Charisma and reputation at 35%, rather than stacking the full discounts. Reputation bands and modifiers are specified in [Reputation.md](Reputation.md).

## Action-based market movement

Keep a separate market index for each settlement and item category (for example, weapons, armor, and potions). Start each at `1.00`.

- Each player purchase raises that local category index by about `0.03` to `0.05`, reflecting reduced stock and increased demand.
- Selling an item back lowers it by about `0.02` to `0.04`, reflecting increased supply. A sale should not lower the index below its floor.
- A completed delivery, crafting contribution, or local supply quest can lower the affected category index by a small amount.
- A shortage, dangerous travel route, or story event can raise it; a restored route or successful supply quest can lower it.
- Move each index gradually toward `1.00` after in-game days or visits, such as 5% of the remaining difference per day. Do not reset it immediately when the player leaves.

These are starting values, not fixed balance requirements. Keep changes small, bounded, and local: buying potions in one town should not inflate armor prices everywhere. Do not let repeated buy-and-sell actions create gold or push prices beyond the bounds.

## Player-facing feedback

Show the final price before purchase. When a price changes meaningfully, tell the player why (low stock, local demand, a supply delivery, or faction standing). Optionally show a simple stock label such as `Plentiful`, `Normal`, or `Scarce`; avoid exposing hidden calculation details if that does not fit the game's presentation.

## Integration notes

- Current shop prices use item rarity and combat stats in `Services/ShopSystem.cs`; this proposal would replace or extend that calculation.
- Current Charisma discounts are provided by `StatCalculator.ShopDiscountPercent`.
- Current gold comes from combat, quests, exploration, and dungeon rewards. Review those rewards against the tier curve before raising them globally.
- Store market indices and any persistent reputation with the character or world save so prices remain consistent across sessions.
- This design does not change the existing XP curve. XP provides a progression analogy, not a shared currency or a direct price formula.
