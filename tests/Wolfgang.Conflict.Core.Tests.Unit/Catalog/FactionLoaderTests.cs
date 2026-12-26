using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Wolfgang.Conflict.Core.Catalog;

namespace Wolfgang.Conflict.Core.Tests.Unit.Catalog;

public class FactionLoaderTests
{
    private const string MinimalFactionJson = """
        {
          "id": "blue",
          "displayName": "Blue",
          "color": "#1e88e5",
          "weapons": [
            {
              "id": "us-rifle-m4",
              "displayName": "M4 Carbine",
              "minRange": 1,
              "maxRange": 1,
              "accuracy": 70,
              "damageByArmor": { "infantry": 8, "lightArmor": 2 },
              "ammoCapacity": 30
            }
          ],
          "units": [
            {
              "id": "us-infantry",
              "displayName": "Infantry Squad",
              "archetype": "infantry",
              "maxHp": 10,
              "fuelCapacity": 0,
              "sightRange": 2,
              "movementPoints": 3,
              "armorClass": "infantry",
              "armor": 1,
              "dexterity": 3,
              "luck": 1,
              "canCapture": true,
              "canFly": false,
              "weaponSystemIds": ["us-rifle-m4"],
              "terrainMovementCosts": { "plain": 1, "forest": 2, "hills": 2, "urban": 1 }
            }
          ]
        }
        """;


    [Fact]
    public void Load_parses_top_level_faction_metadata()
    {
        var faction = FactionLoader.Load(MinimalFactionJson);

        Assert.Equal("blue", faction.Id);
        Assert.Equal("Blue", faction.DisplayName);
        Assert.Equal("#1e88e5", faction.Color);
    }


    [Fact]
    public void Load_indexes_weapon_systems_by_id()
    {
        var faction = FactionLoader.Load(MinimalFactionJson);

        var weapon = faction.WeaponSystems["us-rifle-m4"];

        Assert.Equal("M4 Carbine", weapon.DisplayName);
        Assert.Equal(1, weapon.MinRange);
        Assert.Equal(1, weapon.MaxRange);
        Assert.Equal(70, weapon.Accuracy);
        Assert.Equal(30, weapon.AmmoCapacity);
    }


    [Fact]
    public void Load_parses_damage_by_armor_with_enum_keys()
    {
        var faction = FactionLoader.Load(MinimalFactionJson);

        var damage = faction.WeaponSystems["us-rifle-m4"].DamageByArmor;

        Assert.Equal(8, damage[ArmorClass.Infantry]);
        Assert.Equal(2, damage[ArmorClass.LightArmor]);
        Assert.False(damage.ContainsKey(ArmorClass.HeavyArmor));
    }


    [Fact]
    public void Load_indexes_unit_types_by_id_and_parses_archetype()
    {
        var faction = FactionLoader.Load(MinimalFactionJson);

        var unit = faction.UnitTypes["us-infantry"];

        Assert.Equal("Infantry Squad", unit.DisplayName);
        Assert.Equal(UnitArchetype.Infantry, unit.Archetype);
        Assert.True(unit.CanCapture);
        Assert.False(unit.CanFly);
    }


    [Fact]
    public void Load_parses_terrain_movement_costs_with_enum_keys()
    {
        var faction = FactionLoader.Load(MinimalFactionJson);

        var costs = faction.UnitTypes["us-infantry"].TerrainMovementCosts;

        Assert.Equal(1, costs[Terrain.Plain]);
        Assert.Equal(2, costs[Terrain.Forest]);
        Assert.Equal(2, costs[Terrain.Hills]);
        Assert.Equal(1, costs[Terrain.Urban]);
        Assert.False(costs.ContainsKey(Terrain.Water)); // omitted = impassable
    }


    [Fact]
    public void Load_resolves_weapon_system_ids_referenced_by_units()
    {
        var faction = FactionLoader.Load(MinimalFactionJson);

        var unit = faction.UnitTypes["us-infantry"];

        Assert.Single(unit.WeaponSystemIds);
        Assert.Equal("us-rifle-m4", unit.WeaponSystemIds[0]);
        Assert.True(faction.WeaponSystems.ContainsKey(unit.WeaponSystemIds[0]));
    }


    [Fact]
    public void UnitTypeIds_enumerates_all_unit_types_in_catalog()
    {
        var faction = FactionLoader.Load(MinimalFactionJson);

        Assert.Equal(["us-infantry"], faction.UnitTypeIds);
    }


    [Fact]
    public void Load_throws_when_json_is_null()
    {
        Assert.Throws<ArgumentNullException>(() => FactionLoader.Load(null!));
    }


    [Fact]
    public void Load_throws_when_json_is_malformed()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load("{ not json"));

        Assert.Contains("could not be parsed", ex.Message, StringComparison.Ordinal);
    }


    [Fact]
    public void Load_throws_when_id_is_missing()
    {
        const string json = """
            {
              "displayName": "Blue",
              "color": "#1e88e5",
              "weapons": [],
              "units": []
            }
            """;

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(json));

        Assert.Contains("'id'", ex.Message, StringComparison.Ordinal);
    }


    [Fact]
    public void Load_throws_when_unit_references_unknown_weapon()
    {
        const string json = """
            {
              "id": "blue",
              "displayName": "Blue",
              "color": "#1e88e5",
              "weapons": [],
              "units": [
                {
                  "id": "us-infantry",
                  "displayName": "Infantry",
                  "archetype": "infantry",
                  "maxHp": 10, "fuelCapacity": 0, "sightRange": 2, "movementPoints": 3,
                  "armorClass": "infantry", "armor": 1, "dexterity": 3, "luck": 1,
                  "canCapture": true, "canFly": false,
                  "weaponSystemIds": ["us-imaginary-weapon"],
                  "terrainMovementCosts": { "plain": 1 }
                }
              ]
            }
            """;

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(json));

        Assert.Contains("us-imaginary-weapon", ex.Message, StringComparison.Ordinal);
    }


    [Fact]
    public void Load_throws_when_two_weapons_share_an_id()
    {
        const string json = """
            {
              "id": "blue",
              "displayName": "Blue",
              "color": "#1e88e5",
              "weapons": [
                { "id": "dup", "displayName": "A", "minRange": 1, "maxRange": 1, "accuracy": 50, "damageByArmor": {}, "ammoCapacity": 1 },
                { "id": "dup", "displayName": "B", "minRange": 1, "maxRange": 1, "accuracy": 50, "damageByArmor": {}, "ammoCapacity": 1 }
              ],
              "units": []
            }
            """;

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(json));

        Assert.Contains("Duplicate", ex.Message, StringComparison.Ordinal);
        Assert.Contains("dup", ex.Message, StringComparison.Ordinal);
    }


    [Fact]
    public void Save_then_Load_round_trips_to_an_equivalent_faction()
    {
        var original = FactionLoader.Load(MinimalFactionJson);

        var json = FactionLoader.Save(original);
        var roundTripped = FactionLoader.Load(json);

        FactionAssert.Equivalent(original, roundTripped);
    }


    [Fact]
    public void Save_throws_when_faction_is_null()
    {
        Assert.Throws<ArgumentNullException>(() => FactionLoader.Save(null!));
    }


    [Fact]
    public void Load_throws_when_json_is_the_null_literal()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load("null"));

        Assert.Contains("parsed to null", ex.Message, StringComparison.Ordinal);
    }


    [Fact]
    public void Load_throws_when_weapons_contains_a_null_entry()
    {
        const string json = """
            { "id": "blue", "displayName": "Blue", "color": "#1e88e5", "weapons": [null], "units": [] }
            """;

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(json));

        Assert.Contains("null weapon system entry", ex.Message, StringComparison.Ordinal);
    }


    [Theory]
    [InlineData("\"minRange\": -1, \"maxRange\": 1, \"accuracy\": 50, \"damageByArmor\": {}, \"ammoCapacity\": 1", "minRange must be >= 0")]
    [InlineData("\"minRange\": 2, \"maxRange\": 1, \"accuracy\": 50, \"damageByArmor\": {}, \"ammoCapacity\": 1", "maxRange (1) must be >= minRange (2)")]
    [InlineData("\"minRange\": 1, \"maxRange\": 1, \"accuracy\": -1, \"damageByArmor\": {}, \"ammoCapacity\": 1", "accuracy must be")]
    [InlineData("\"minRange\": 1, \"maxRange\": 1, \"accuracy\": 101, \"damageByArmor\": {}, \"ammoCapacity\": 1", "accuracy must be")]
    [InlineData("\"minRange\": 1, \"maxRange\": 1, \"accuracy\": 50, \"damageByArmor\": {}, \"ammoCapacity\": -1", "ammoCapacity must be >= 0")]
    [InlineData("\"minRange\": 1, \"maxRange\": 1, \"accuracy\": 50, \"damageByArmor\": { \"infantry\": -1 }, \"ammoCapacity\": 1", "damageByArmor for Infantry must be >= 0 (got -1)")]
    [InlineData("\"minRange\": 1, \"maxRange\": 1, \"accuracy\": 50, \"damageByArmor\": null, \"ammoCapacity\": 1", "damageByArmor is required")]
    public void Load_throws_when_a_weapon_field_is_invalid(string weaponFields, string expectedMessage)
    {
        var json = "{ \"id\": \"blue\", \"displayName\": \"Blue\", \"color\": \"#1e88e5\", \"units\": [], "
            + "\"weapons\": [ { \"id\": \"w\", \"displayName\": \"W\", " + weaponFields + " } ] }";

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(json));

        Assert.Contains(expectedMessage, ex.Message, StringComparison.Ordinal);
    }


    [Theory]
    [InlineData("\"maxHp\": 0, \"fuelCapacity\": 0, \"sightRange\": 2, \"movementPoints\": 3, \"terrainMovementCosts\": {}", "maxHp must be > 0")]
    [InlineData("\"maxHp\": 10, \"fuelCapacity\": -1, \"sightRange\": 2, \"movementPoints\": 3, \"terrainMovementCosts\": {}", "fuelCapacity must be >= 0")]
    [InlineData("\"maxHp\": 10, \"fuelCapacity\": 0, \"sightRange\": -1, \"movementPoints\": 3, \"terrainMovementCosts\": {}", "sightRange must be >= 0")]
    [InlineData("\"maxHp\": 10, \"fuelCapacity\": 0, \"sightRange\": 2, \"movementPoints\": 0, \"terrainMovementCosts\": {}", "movementPoints must be > 0")]
    [InlineData("\"maxHp\": 10, \"fuelCapacity\": 0, \"sightRange\": 2, \"movementPoints\": 3, \"terrainMovementCosts\": { \"plain\": 0 }", "terrainMovementCosts for Plain must be >= 1 (got 0)")]
    [InlineData("\"maxHp\": 10, \"fuelCapacity\": 0, \"sightRange\": 2, \"movementPoints\": 3, \"terrainMovementCosts\": { \"plain\": 1, \"hills\": -1 }", "terrainMovementCosts for Hills must be >= 1 (got -1)")]
    [InlineData("\"maxHp\": 10, \"fuelCapacity\": 0, \"sightRange\": 2, \"movementPoints\": 3, \"terrainMovementCosts\": null", "terrainMovementCosts is required")]
    public void Load_throws_when_a_unit_field_is_invalid(string unitFields, string expectedMessage)
    {
        var json = "{ \"id\": \"blue\", \"displayName\": \"Blue\", \"color\": \"#1e88e5\", \"weapons\": [], "
            + "\"units\": [ { \"id\": \"u\", \"displayName\": \"U\", \"archetype\": \"infantry\", "
            + "\"armorClass\": \"infantry\", \"armor\": 1, \"dexterity\": 1, \"luck\": 1, "
            + "\"canCapture\": true, \"canFly\": false, \"weaponSystemIds\": [], " + unitFields + " } ] }";

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(json));

        Assert.Contains(expectedMessage, ex.Message, StringComparison.Ordinal);
    }


    [Theory]
    [InlineData("armor")]
    [InlineData("dexterity")]
    [InlineData("luck")]
    public void A_negative_armor_dexterity_or_luck_is_rejected(string field)
    {
        var json = Regex.Replace(MinimalFactionJson, $"\"{field}\": \\d+", $"\"{field}\": -1", RegexOptions.None, TimeSpan.FromSeconds(1));

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(json));

        Assert.Contains($"{field} must be >= 0 (got -1)", ex.Message, StringComparison.Ordinal);
    }


    [Theory]
    [InlineData("null")]
    [InlineData("\"\"")]
    [InlineData("\"us-rifle-m4\", null")]
    public void Load_names_the_unit_and_field_when_a_weapon_id_is_null_or_empty(string weaponIds)
    {
        var json = MinimalFactionJson.Replace("[\"us-rifle-m4\"]", $"[{weaponIds}]", StringComparison.Ordinal);

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(json));

        Assert.Contains("unit 'us-infantry' weaponSystemIds entry", ex.Message, StringComparison.Ordinal);
    }


    public static TheoryData<string, string> EveryField()
    {
        var data = new TheoryData<string, string>();
        var faction = ParseMinimalFaction();

        foreach (var (name, _) in faction)
        {
            data.Add("faction", name);
        }

        foreach (var (name, _) in FirstOf(faction, "weapons"))
        {
            data.Add("weapons", name);
        }

        foreach (var (name, _) in FirstOf(faction, "units"))
        {
            data.Add("units", name);
        }

        return data;
    }


    private static JsonObject ParseMinimalFaction() => JsonNode.Parse(MinimalFactionJson)!.AsObject();


    private static JsonObject FirstOf(JsonObject faction, string listName) => faction[listName]![0]!.AsObject();


    private static JsonObject ObjectHolding(JsonObject faction, string owner) =>
        string.Equals(owner, "faction", StringComparison.Ordinal) ? faction : FirstOf(faction, owner);


    [Theory]
    [MemberData(nameof(EveryField))]
    public void A_missing_field_is_rejected_by_name(string owner, string field)
    {
        var faction = ParseMinimalFaction();
        Assert.True(ObjectHolding(faction, owner).Remove(field));

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(faction.ToJsonString()));

        Assert.Contains($"'{field}'", ex.Message, StringComparison.Ordinal);
    }


    [Theory]
    [MemberData(nameof(EveryField))]
    public void A_null_field_is_rejected(string owner, string field)
    {
        var faction = ParseMinimalFaction();
        ObjectHolding(faction, owner)[field] = null;

        Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(faction.ToJsonString()));
    }


    [Theory]
    [InlineData("weapons", "weapons is required")]
    [InlineData("units", "units is required")]
    public void A_null_list_in_the_faction_is_rejected_by_name(string field, string expectedMessage)
    {
        var faction = ParseMinimalFaction();
        faction[field] = null;

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(faction.ToJsonString()));

        Assert.Contains(expectedMessage, ex.Message, StringComparison.Ordinal);
    }


    [Fact]
    public void A_null_weapon_id_list_is_rejected_by_unit_and_name()
    {
        var faction = ParseMinimalFaction();
        FirstOf(faction, "units")["weaponSystemIds"] = null;

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(faction.ToJsonString()));

        Assert.Contains("'us-infantry' weaponSystemIds is required", ex.Message, StringComparison.Ordinal);
    }


    [Theory]
    [InlineData("faction", "colour")]
    [InlineData("weapons", "acuracy")]
    [InlineData("units", "sightrange")]
    public void An_unknown_or_misspelled_field_is_rejected_by_name(string owner, string field)
    {
        // Every required field is still there, so only the extra one can be the reason.
        var faction = ParseMinimalFaction();
        ObjectHolding(faction, owner)[field] = 4;

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(faction.ToJsonString()));

        Assert.Contains($"'{field}'", ex.Message, StringComparison.Ordinal);
    }


    [Fact]
    public void JsonOptions_cannot_be_changed_by_a_host()
    {
        Assert.True(FactionLoader.JsonOptions.IsReadOnly);
        Assert.Throws<InvalidOperationException>
        (
            () => FactionLoader.JsonOptions.PropertyNameCaseInsensitive = true
        );
    }


    [Fact]
    public void JsonOptions_can_be_copied_and_the_copy_changed()
    {
        var copy = new System.Text.Json.JsonSerializerOptions(FactionLoader.JsonOptions)
        {
            WriteIndented = false
        };

        Assert.False(copy.WriteIndented);
        Assert.True(FactionLoader.JsonOptions.WriteIndented);
        Assert.Equal(FactionLoader.JsonOptions.Converters, copy.Converters);
    }


    [Theory]
    [InlineData("\"archetype\": \"infantry\"", "\"archetype\": 42")]
    [InlineData("\"archetype\": \"infantry\"", "\"archetype\": 0")]
    [InlineData("\"archetype\": \"infantry\"", "\"archetype\": \"42\"")]
    [InlineData("\"armorClass\": \"infantry\"", "\"armorClass\": 7")]
    [InlineData("\"armorClass\": \"infantry\"", "\"armorClass\": \"7\"")]
    [InlineData("\"plain\": 1", "\"9\": 1")]
    [InlineData("\"plain\": 1", "\"swamp\": 1")]
    [InlineData("\"lightArmor\": 2", "\"9\": 2")]
    [InlineData("\"lightArmor\": 2", "\"0\": 2")]
    public void Load_throws_when_an_enum_value_is_not_one_of_the_defined_names(string validJson, string invalidJson)
    {
        var json = MinimalFactionJson.Replace(validJson, invalidJson, StringComparison.Ordinal);
        Assert.NotEqual(MinimalFactionJson, json);

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(json));

        Assert.Contains("could not be parsed", ex.Message, StringComparison.Ordinal);
    }


    [Theory]
    [InlineData("\"archetype\": \"infantry\"", "\"archetype\": \"artillery, helicopter\"", "unit 'us-infantry' archetype")]
    [InlineData("\"plain\": 1", "\"hills, urban\": 1", "unit 'us-infantry' terrainMovementCosts")]
    public void Load_throws_when_a_list_of_enum_names_combines_to_an_undefined_value(string validJson, string invalidJson, string expectedField)
    {
        // The JSON enum converter reads "a, b" as the two values combined, even for an enum without flags.
        var json = MinimalFactionJson.Replace(validJson, invalidJson, StringComparison.Ordinal);

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(json));

        Assert.Contains($"{expectedField}' has an undefined", ex.Message, StringComparison.Ordinal);
    }


    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Load_accepts_weapon_values_at_the_edge_of_their_allowed_range(int accuracy)
    {
        var json = "{ \"id\": \"blue\", \"displayName\": \"Blue\", \"color\": \"#1e88e5\", \"units\": [], "
            + "\"weapons\": [ { \"id\": \"w\", \"displayName\": \"W\", \"minRange\": 0, \"maxRange\": 0, "
            + $"\"accuracy\": {accuracy}, " + "\"damageByArmor\": { \"infantry\": 0 }, \"ammoCapacity\": 0 } ] }";

        var weapon = FactionLoader.Load(json).WeaponSystems["w"];

        Assert.Equal(0, weapon.MinRange);
        Assert.Equal(0, weapon.MaxRange);
        Assert.Equal(accuracy, weapon.Accuracy);
        Assert.Equal(0, weapon.DamageByArmor[ArmorClass.Infantry]);
        Assert.Equal(0, weapon.AmmoCapacity);
    }


    [Fact]
    public void Load_accepts_unit_values_at_the_edge_of_their_allowed_range()
    {
        const string json = """
            {
              "id": "blue", "displayName": "Blue", "color": "#1e88e5", "weapons": [],
              "units": [
                {
                  "id": "u", "displayName": "U", "archetype": "infantry",
                  "maxHp": 1, "fuelCapacity": 0, "sightRange": 0, "movementPoints": 1,
                  "armorClass": "infantry", "armor": 1, "dexterity": 1, "luck": 1,
                  "canCapture": true, "canFly": false,
                  "weaponSystemIds": [],
                  "terrainMovementCosts": { "plain": 1 }
                }
              ]
            }
            """;

        var unit = FactionLoader.Load(json).UnitTypes["u"];

        Assert.Equal(1, unit.MaxHp);
        Assert.Equal(0, unit.FuelCapacity);
        Assert.Equal(0, unit.SightRange);
        Assert.Equal(1, unit.MovementPoints);
        Assert.Equal(1, unit.TerrainMovementCosts[Terrain.Plain]);
    }


    private const string ValidWeaponFields = "\"minRange\": 1, \"maxRange\": 1, \"accuracy\": 50, \"damageByArmor\": {}, \"ammoCapacity\": 1";

    private const string ValidUnitFields = "\"archetype\": \"infantry\", \"maxHp\": 10, \"fuelCapacity\": 0, \"sightRange\": 2, "
        + "\"movementPoints\": 3, \"armorClass\": \"infantry\", \"armor\": 1, \"dexterity\": 1, \"luck\": 1, "
        + "\"canCapture\": true, \"canFly\": false, \"weaponSystemIds\": [], \"terrainMovementCosts\": { \"plain\": 1 }";


    private static string FactionJson(string weapons, string units) =>
        "{ \"id\": \"blue\", \"displayName\": \"Blue\", \"color\": \"#1e88e5\", "
        + $"\"weapons\": [{weapons}], \"units\": [{units}] " + "}";


    [Fact]
    public void Load_throws_when_two_units_share_an_id()
    {
        const string unit = "{ \"id\": \"dup\", \"displayName\": \"U\", " + ValidUnitFields + " }";

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(FactionJson("", $"{unit}, {unit}")));

        Assert.Contains("Duplicate unit type id 'dup'", ex.Message, StringComparison.Ordinal);
    }


    [Fact]
    public void Load_throws_when_units_contains_a_null_entry()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(FactionJson("", "null")));

        Assert.Contains("null unit type entry", ex.Message, StringComparison.Ordinal);
    }


    [Theory]
    [InlineData("\"displayName\": \"W\"", "id")]
    [InlineData("\"id\": \" \", \"displayName\": \"W\"", "weapon system id")]
    [InlineData("\"id\": \"w\", \"displayName\": \"\"", "weapon 'w' displayName")]
    public void Load_throws_when_a_weapon_has_no_id_or_display_name(string nameFields, string expectedMessage)
    {
        var json = FactionJson("{ " + nameFields + ", " + ValidWeaponFields + " }", "");

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(json));

        Assert.Contains(expectedMessage, ex.Message, StringComparison.Ordinal);
    }


    [Theory]
    [InlineData("\"displayName\": \"U\"", "id")]
    [InlineData("\"id\": \" \", \"displayName\": \"U\"", "unit type id")]
    [InlineData("\"id\": \"u\", \"displayName\": \"\"", "unit 'u' displayName")]
    public void Load_throws_when_a_unit_has_no_id_or_display_name(string nameFields, string expectedMessage)
    {
        var json = FactionJson("", "{ " + nameFields + ", " + ValidUnitFields + " }");

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(json));

        Assert.Contains(expectedMessage, ex.Message, StringComparison.Ordinal);
    }


    [Theory]
    [InlineData("\"displayName\": \"Blue\"", "\"displayName\": \"\"", "'DisplayName'")]
    [InlineData("\"color\": \"#1e88e5\"", "\"color\": \" \"", "'Color'")]
    public void Load_throws_when_the_faction_display_name_or_color_is_blank(string validJson, string blankJson, string expectedMessage)
    {
        var json = MinimalFactionJson.Replace(validJson, blankJson, StringComparison.Ordinal);

        var ex = Assert.Throws<InvalidOperationException>(() => FactionLoader.Load(json));

        Assert.Contains(expectedMessage, ex.Message, StringComparison.Ordinal);
    }
}
