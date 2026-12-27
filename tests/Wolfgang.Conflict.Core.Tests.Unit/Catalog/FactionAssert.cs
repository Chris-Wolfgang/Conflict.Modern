using Wolfgang.Conflict.Core.Catalog;

namespace Wolfgang.Conflict.Core.Tests.Unit.Catalog;

/// <summary>
/// Compares two factions member by member. The definitions are records, but their
/// collections compare by reference, so each collection is compared by content and then
/// swapped out for the record comparison. That comparison covers every other member,
/// including any added later.
/// </summary>
internal static class FactionAssert
{
    public static void Equivalent(FactionDefinition expected, FactionDefinition actual)
    {
        Assert.Equal
        (
            expected,
            actual with { WeaponSystems = expected.WeaponSystems, UnitTypes = expected.UnitTypes }
        );
        Assert.Equal(expected.WeaponSystems.Keys.Order(StringComparer.Ordinal), actual.WeaponSystems.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(expected.UnitTypes.Keys.Order(StringComparer.Ordinal), actual.UnitTypes.Keys.Order(StringComparer.Ordinal));

        foreach (var (id, weapon) in expected.WeaponSystems)
        {
            Equivalent(weapon, actual.WeaponSystems[id]);
        }

        foreach (var (id, unitType) in expected.UnitTypes)
        {
            Equivalent(unitType, actual.UnitTypes[id]);
        }
    }


    private static void Equivalent(WeaponSystemDefinition expected, WeaponSystemDefinition actual)
    {
        Assert.Equal(expected.DamageByArmor.OrderBy(kv => kv.Key), actual.DamageByArmor.OrderBy(kv => kv.Key));
        Assert.Equal(expected, actual with { DamageByArmor = expected.DamageByArmor });
    }


    private static void Equivalent(UnitTypeDefinition expected, UnitTypeDefinition actual)
    {
        Assert.Equal(expected.WeaponSystemIds, actual.WeaponSystemIds);
        Assert.Equal(expected.TerrainMovementCosts.OrderBy(kv => kv.Key), actual.TerrainMovementCosts.OrderBy(kv => kv.Key));
        Assert.Equal
        (
            expected,
            actual with
            {
                WeaponSystemIds = expected.WeaponSystemIds,
                TerrainMovementCosts = expected.TerrainMovementCosts
            }
        );
    }
}
