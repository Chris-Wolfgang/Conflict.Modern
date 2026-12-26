namespace Wolfgang.Conflict.Core.Catalog;

/// <summary>
/// Static definition of a weapon system carried by a unit. This record is
/// pure data; it holds no runtime state.
/// </summary>
/// <param name="Id">
/// Stable identifier referenced by <see cref="UnitTypeDefinition.WeaponSystemIds"/>
/// (e.g. <c>"us-rifle-m4"</c>, <c>"us-aim120-amraam"</c>).
/// </param>
/// <param name="DisplayName">Human-readable name shown in the UI.</param>
/// <param name="MinRange">Minimum hex range (inclusive). Typically <c>1</c> for direct-fire weapons.</param>
/// <param name="MaxRange">Maximum hex range (inclusive).</param>
/// <param name="Accuracy">
/// Base to-hit accuracy in 0–100. The combat resolver derives the final hit
/// chance by subtracting the defender's evasion (dexterity and luck) and terrain cover.
/// </param>
/// <param name="DamageByArmor">
/// Fixed damage of a successful hit, before the defender's flat armor is subtracted,
/// keyed by the defender's <see cref="ArmorClass"/>.
/// Missing entries mean the weapon cannot meaningfully damage that armor class
/// (treated as zero).
/// </param>
/// <param name="AmmoCapacity">
/// Maximum number of shots a unit can carry of this weapon when fully loaded.
/// Ammo use is not tracked yet.
/// </param>
public sealed record WeaponSystemDefinition
(
    string Id,
    string DisplayName,
    int MinRange,
    int MaxRange,
    int Accuracy,
    IReadOnlyDictionary<ArmorClass, int> DamageByArmor,
    int AmmoCapacity
);
