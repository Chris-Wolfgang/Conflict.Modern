type: fix

`CombatResolver.EstimateHitChance` returns 0 for a shot that `Resolve` would reject, such as one out of range or without line of sight, instead of showing odds for it.
