using Wolfgang.Conflict.Core.Catalog;
using Wolfgang.Conflict.Core.Combat;
using Wolfgang.Conflict.Core.Tests.Unit.Combat;

namespace Wolfgang.Conflict.Core.Tests.Unit.Catalog;

/// <summary>
/// Integration tests over the bundled <c>data/factions/*.json</c> files.
/// These catch JSON syntax errors, schema drift, and dangling weapon
/// references in the actual content packs we ship with v1.
/// </summary>
public class BundledFactionFilesTests
{
    /// <summary>Every rifle and machine gun an infantry unit carries.</summary>
    private static readonly HashSet<string> InfantryGunIds = new(StringComparer.Ordinal)
    {
        "us-small-arms",
        "ussr-small-arms"
    };

    /// <summary>Every other gun up to 40 mm.</summary>
    private static readonly HashSet<string> MountedGunIds = new(StringComparer.Ordinal)
    {
        "us-m1a2-coax",
        "us-m2-50cal",
        "us-apache-30mm",
        "us-m61a2-20mm",
        "ussr-t90-coax",
        "ussr-kpvt-145",
        "ussr-nsvt-127",
        "ussr-mi28-30mm",
        "ussr-gsh301"
    };

    /// <summary>Tank main guns, howitzers and missiles.</summary>
    private static readonly HashSet<string> OtherWeaponIds = new(StringComparer.Ordinal)
    {
        "us-m1a2-120mm",
        "us-m109-155mm",
        "us-hellfire",
        "us-aim120",
        "us-aim9",
        "ussr-t90-125mm",
        "ussr-2s19-152mm",
        "ussr-ataka",
        "ussr-r77"
    };


    private static async Task<FactionDefinition> LoadBundledAsync(string fileName) =>
        FactionLoader.Load(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "data", "factions", fileName)));


    private static int DamageOnHit(WeaponSystemDefinition weapon, UnitTypeDefinition defender)
    {
        var attempt = CombatTestFixture.Attempt
        (
            weapon,
            defenderArmorClass: defender.ArmorClass,
            defenderArmor: defender.Armor,
            distance: weapon.MinRange
        );

        // Roll 1 is at or below the 5% floor, so it always hits.
        return CombatResolver.Resolve(attempt, new FixedRollRandom(1)).Damage;
    }


    [Theory]
    [InlineData("blue.json")]
    [InlineData("red.json")]
    public async Task Every_bundled_weapon_is_classed_as_a_gun_or_as_another_weapon(string fileName)
    {
        // A weapon added to a faction file must be added to one of the three sets above,
        // so the gun rules below cannot skip it unnoticed.
        var faction = await LoadBundledAsync(fileName);
        var classified = InfantryGunIds
            .Concat(MountedGunIds)
            .Concat(OtherWeaponIds)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Empty(faction.WeaponSystems.Keys.Where(id => !classified.Contains(id)));
    }


    [Theory]
    [InlineData("blue.json")]
    [InlineData("red.json")]
    public async Task Every_bundled_unit_has_a_gun(string fileName)
    {
        var faction = await LoadBundledAsync(fileName);

        foreach (var unit in faction.UnitTypes.Values)
        {
            var guns = unit.Archetype == UnitArchetype.Infantry ? InfantryGunIds : MountedGunIds;

            Assert.True(unit.WeaponSystemIds.Any(guns.Contains), $"{unit.Id} has no gun.");
        }
    }


    [Theory]
    [InlineData("blue.json", "red.json")]
    [InlineData("red.json", "blue.json")]
    public async Task Every_mounted_gun_can_hurt_every_enemy_unit(string attackerFile, string defenderFile)
    {
        var attacker = await LoadBundledAsync(attackerFile);
        var defender = await LoadBundledAsync(defenderFile);

        foreach (var gun in attacker.WeaponSystems.Values.Where(w => MountedGunIds.Contains(w.Id)))
        {
            foreach (var target in defender.UnitTypes.Values)
            {
                Assert.True(DamageOnHit(gun, target) > 0, $"{gun.Id} cannot hurt {target.Id}.");
            }
        }
    }


    [Theory]
    [InlineData("blue.json", "red.json")]
    [InlineData("red.json", "blue.json")]
    public async Task Infantry_can_hurt_every_enemy_unit_except_heavy_armor(string attackerFile, string defenderFile)
    {
        var attacker = await LoadBundledAsync(attackerFile);
        var defender = await LoadBundledAsync(defenderFile);
        var infantry = attacker.UnitTypes.Values.Single(u => u.Archetype == UnitArchetype.Infantry);

        foreach (var target in defender.UnitTypes.Values)
        {
            var canHurt = infantry.WeaponSystemIds.Any(id => DamageOnHit(attacker.WeaponSystems[id], target) > 0);

            Assert.True
            (
                canHurt == (target.ArmorClass != ArmorClass.HeavyArmor),
                $"{infantry.Id} against {target.Id} ({target.ArmorClass}): can hurt = {canHurt}."
            );
        }
    }


    [Theory]
    [InlineData("blue.json",   "blue",   "Blue",  6, 10)]
    [InlineData("red.json", "red",    "Red",         6, 10)]
    public async Task Bundled_faction_file_loads_with_expected_metadata_and_catalog_size
    (
        string fileName,
        string expectedId,
        string expectedDisplayName,
        int expectedUnitCount,
        int expectedWeaponCount
    )
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data", "factions", fileName);
        var json = await File.ReadAllTextAsync(path);

        var faction = FactionLoader.Load(json);

        Assert.Equal(expectedId, faction.Id);
        Assert.Equal(expectedDisplayName, faction.DisplayName);
        Assert.Equal(expectedUnitCount, faction.UnitTypes.Count);
        Assert.Equal(expectedWeaponCount, faction.WeaponSystems.Count);
    }


    [Theory]
    [InlineData("blue.json")]
    [InlineData("red.json")]
    public async Task Bundled_faction_file_includes_all_six_v1_archetypes(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data", "factions", fileName);
        var json = await File.ReadAllTextAsync(path);

        var faction = FactionLoader.Load(json);
        var archetypes = faction.UnitTypes.Values.Select(u => u.Archetype).ToHashSet();

        Assert.Contains(UnitArchetype.Infantry, archetypes);
        Assert.Contains(UnitArchetype.Tank, archetypes);
        Assert.Contains(UnitArchetype.Artillery, archetypes);
        Assert.Contains(UnitArchetype.Recon, archetypes);
        Assert.Contains(UnitArchetype.Helicopter, archetypes);
        Assert.Contains(UnitArchetype.Fighter, archetypes);
    }


    [Theory]
    [InlineData("blue.json")]
    [InlineData("red.json")]
    public async Task Bundled_faction_infantry_can_capture_and_other_archetypes_cannot(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data", "factions", fileName);
        var json = await File.ReadAllTextAsync(path);

        var faction = FactionLoader.Load(json);

        foreach (var unit in faction.UnitTypes.Values)
        {
            if (unit.Archetype == UnitArchetype.Infantry)
            {
                Assert.True(unit.CanCapture, $"{unit.Id} (infantry) should be able to capture.");
            }
            else
            {
                Assert.False(unit.CanCapture, $"{unit.Id} ({unit.Archetype}) should not capture.");
            }
        }
    }


    [Theory]
    [InlineData("blue.json")]
    [InlineData("red.json")]
    public async Task Bundled_faction_aircraft_can_fly_and_ground_units_cannot(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data", "factions", fileName);
        var json = await File.ReadAllTextAsync(path);

        var faction = FactionLoader.Load(json);

        foreach (var unit in faction.UnitTypes.Values)
        {
            var isAir = unit.Archetype is UnitArchetype.Helicopter or UnitArchetype.Fighter;
            Assert.Equal(isAir, unit.CanFly);
        }
    }


    [Theory]
    [InlineData("blue.json")]
    [InlineData("red.json")]
    public async Task Bundled_faction_file_survives_a_save_and_reload(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data", "factions", fileName);
        var original = FactionLoader.Load(await File.ReadAllTextAsync(path));

        var reloaded = FactionLoader.Load(FactionLoader.Save(original));

        FactionAssert.Equivalent(original, reloaded);
    }
}
