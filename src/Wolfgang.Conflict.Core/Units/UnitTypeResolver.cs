using Wolfgang.Conflict.Core.Catalog;

namespace Wolfgang.Conflict.Core.Units;

/// <summary>
/// Looks up the <see cref="UnitTypeDefinition"/> behind a <see cref="Unit"/>. Shared by
/// every system that reads a unit's static stats, so they all fail the same way.
/// </summary>
internal static class UnitTypeResolver
{
    /// <summary>
    /// The definition of <paramref name="unit"/>'s type in its owning faction's catalog.
    /// </summary>
    /// <param name="factions">All factions in the match, keyed by faction id.</param>
    /// <param name="unit">The unit to look up.</param>
    /// <exception cref="InvalidOperationException">The unit's faction or unit type is not in the catalogs.</exception>
    public static UnitTypeDefinition Resolve(IReadOnlyDictionary<string, FactionDefinition> factions, Unit unit)
    {
        if (!factions.TryGetValue(unit.OwnerFactionId, out var faction))
        {
            throw new InvalidOperationException
            (
                $"Unit {unit.Id} references unknown faction '{unit.OwnerFactionId}'."
            );
        }

        if (!faction.UnitTypes.TryGetValue(unit.UnitTypeId, out var unitType))
        {
            throw new InvalidOperationException
            (
                $"Faction '{unit.OwnerFactionId}' has no unit type '{unit.UnitTypeId}'."
            );
        }

        return unitType;
    }
}
