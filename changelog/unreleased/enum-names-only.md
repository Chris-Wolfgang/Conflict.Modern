type: fix

`FactionLoader.Load` rejects numbers and undefined values where an enum name is expected, such as in `armorClass` or `archetype`.
