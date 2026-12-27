using Wolfgang.Conflict.Core.Catalog;

namespace Wolfgang.Conflict.Core.Combat;

/// <summary>
/// Inputs to a single shot from one weapon at one defender. The caller
/// builds this from the current state and passes it to
/// <see cref="CombatResolver.Resolve"/>, which keeps no state of its own.
/// </summary>
/// <param name="Weapon">The weapon system being fired.</param>
/// <param name="DefenderArmorClass">Defender's armor category — keys the weapon damage table.</param>
/// <param name="DefenderArmor">Flat armor value subtracted from damage on a successful hit.</param>
/// <param name="DefenderDexterity">Defender's evasion contribution to to-hit.</param>
/// <param name="DefenderLuck">Defender's luck contribution to to-hit.</param>
/// <param name="DefenderTerrain">Terrain at the defender's hex (provides cover to a defender on the ground).</param>
/// <param name="Distance">Hex distance between attacker and defender.</param>
/// <param name="HasLineOfSight">Whether the attacker has LOS to the defender.</param>
/// <param name="DefenderIsAirborne">
/// Whether the defender is flying (<see cref="UnitTypeDefinition.CanFly"/>). A flying defender
/// gets no cover from <paramref name="DefenderTerrain"/>.
/// </param>
public sealed record CombatAttempt
(
    WeaponSystemDefinition Weapon,
    ArmorClass DefenderArmorClass,
    int DefenderArmor,
    int DefenderDexterity,
    int DefenderLuck,
    Terrain DefenderTerrain,
    int Distance,
    bool HasLineOfSight,
    bool DefenderIsAirborne
);
