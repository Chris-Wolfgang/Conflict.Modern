using System.Text.Json;
using System.Text.Json.Serialization;

namespace Wolfgang.Conflict.Core.Catalog;

/// <summary>
/// Loads <see cref="FactionDefinition"/> values from JSON content. The loader
/// is content-only and never touches the file system — host applications
/// (Blazor, MAUI, MonoGame, etc.) supply the JSON string from wherever
/// they host their content (wwwroot, embedded resources, downloaded packs).
/// </summary>
/// <remarks>
/// A faction file is one JSON object with <c>id</c>, <c>displayName</c>, <c>color</c>,
/// <c>weapons</c> (a list of <see cref="WeaponSystemDefinition"/>) and <c>units</c> (a list of
/// <see cref="UnitTypeDefinition"/>). Every field of the faction, of each weapon and of each unit
/// is required, spelled in camel case exactly as the member it fills; there are no defaults, and
/// a field that is not part of the format is an error. An armor class left out of
/// <c>damageByArmor</c> or a terrain left out of <c>terrainMovementCosts</c> is allowed and has
/// the meaning given on those members.
/// </remarks>
public static class FactionLoader
{
    /// <summary>
    /// JSON serialization options used by <see cref="Load"/> and <see cref="Save"/>.
    /// Exposed so hosts can reuse the same options for related catalog files.
    /// </summary>
    /// <remarks>
    /// A missing constructor parameter and an unknown JSON property are both errors.
    /// The instance is read-only: changing it throws <see cref="InvalidOperationException"/>.
    /// To use different settings, copy it with <c>new JsonSerializerOptions(FactionLoader.JsonOptions)</c>
    /// and change the copy.
    /// </remarks>
    public static JsonSerializerOptions JsonOptions { get; } = CreateJsonOptions();


    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DictionaryKeyPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            RespectRequiredConstructorParameters = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
        };

        options.MakeReadOnly(populateMissingResolver: true);

        return options;
    }


    /// <summary>
    /// Parse a JSON faction definition and validate it.
    /// </summary>
    /// <param name="json">UTF-8 text in the faction JSON schema.</param>
    /// <returns>The parsed and validated <see cref="FactionDefinition"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">
    /// The JSON is malformed, is missing a field or has <see langword="null"/> for one, has an
    /// unknown or misspelled field (the message names the field), contains duplicate
    /// IDs, has a value outside its allowed range (for example a terrain
    /// movement cost below 1 or a negative damage value), or references a
    /// weapon ID not declared in the file.
    /// </exception>
    public static FactionDefinition Load(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        FactionFileDto? dto;

        try
        {
            dto = JsonSerializer.Deserialize<FactionFileDto>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException
            (
                $"Faction JSON could not be parsed: {ex.Message}",
                ex
            );
        }

        if (dto is null)
        {
            throw new InvalidOperationException("Faction JSON parsed to null.");
        }

        return BuildAndValidate(dto);
    }


    /// <summary>
    /// Serialize a faction back to JSON. Useful for the future map editor
    /// and for round-trip tests.
    /// </summary>
    public static string Save(FactionDefinition faction)
    {
        ArgumentNullException.ThrowIfNull(faction);

        var dto = new FactionFileDto
        (
            faction.Id,
            faction.DisplayName,
            faction.Color,
            faction.WeaponSystems.Values.ToList(),
            faction.UnitTypes.Values.ToList()
        );

        return JsonSerializer.Serialize(dto, JsonOptions);
    }


    private static FactionDefinition BuildAndValidate(FactionFileDto dto)
    {
        RequireNonEmpty(dto.Id, nameof(dto.Id));
        RequireNonEmpty(dto.DisplayName, nameof(dto.DisplayName));
        RequireNonEmpty(dto.Color, nameof(dto.Color));

        var weapons = ToDictionary
        (
            dto.Weapons ?? throw new InvalidOperationException("Faction weapons is required."),
            w => w.Id,
            "weapon system"
        );

        var units = ToDictionary
        (
            dto.Units ?? throw new InvalidOperationException("Faction units is required."),
            u => u.Id,
            "unit type"
        );

        foreach (var weapon in weapons.Values)
        {
            ValidateWeapon(weapon);
        }

        foreach (var unit in units.Values)
        {
            ValidateUnit(unit);

            foreach (var weaponId in unit.WeaponSystemIds)
            {
                RequireNonEmpty(weaponId, $"unit '{unit.Id}' weaponSystemIds entry");

                if (!weapons.ContainsKey(weaponId))
                {
                    throw new InvalidOperationException
                    (
                        $"Unit '{unit.Id}' references unknown weapon system '{weaponId}'."
                    );
                }
            }
        }

        return new FactionDefinition
        (
            dto.Id,
            dto.DisplayName,
            dto.Color,
            weapons,
            units
        );
    }


    private static void ValidateWeapon(WeaponSystemDefinition w)
    {
        RequireNonEmpty(w.DisplayName, $"weapon '{w.Id}' displayName");

        if (w.MinRange < 0)
            throw new InvalidOperationException($"Weapon '{w.Id}' minRange must be >= 0 (got {w.MinRange}).");

        if (w.MaxRange < w.MinRange)
            throw new InvalidOperationException($"Weapon '{w.Id}' maxRange ({w.MaxRange}) must be >= minRange ({w.MinRange}).");

        if (w.Accuracy is < 0 or > 100)
            throw new InvalidOperationException($"Weapon '{w.Id}' accuracy must be 0–100 (got {w.Accuracy}).");

        if (w.AmmoCapacity < 0)
            throw new InvalidOperationException($"Weapon '{w.Id}' ammoCapacity must be >= 0 (got {w.AmmoCapacity}).");

        if (w.DamageByArmor is null)
            throw new InvalidOperationException($"Weapon '{w.Id}' damageByArmor is required.");

        foreach (var (armorClass, damage) in w.DamageByArmor)
        {
            RequireDefined(armorClass, $"weapon '{w.Id}' damageByArmor");

            if (damage < 0)
                throw new InvalidOperationException($"Weapon '{w.Id}' damageByArmor for {armorClass} must be >= 0 (got {damage}).");
        }
    }


    private static void ValidateUnit(UnitTypeDefinition u)
    {
        RequireNonEmpty(u.DisplayName, $"unit '{u.Id}' displayName");
        RequireDefined(u.Archetype, $"unit '{u.Id}' archetype");
        RequireDefined(u.ArmorClass, $"unit '{u.Id}' armorClass");

        if (u.MaxHp <= 0)
            throw new InvalidOperationException($"Unit '{u.Id}' maxHp must be > 0 (got {u.MaxHp}).");

        if (u.Armor < 0)
            throw new InvalidOperationException($"Unit '{u.Id}' armor must be >= 0 (got {u.Armor}).");

        if (u.Dexterity < 0)
            throw new InvalidOperationException($"Unit '{u.Id}' dexterity must be >= 0 (got {u.Dexterity}).");

        if (u.Luck < 0)
            throw new InvalidOperationException($"Unit '{u.Id}' luck must be >= 0 (got {u.Luck}).");

        if (u.FuelCapacity < 0)
            throw new InvalidOperationException($"Unit '{u.Id}' fuelCapacity must be >= 0 (got {u.FuelCapacity}).");

        if (u.SightRange < 0)
            throw new InvalidOperationException($"Unit '{u.Id}' sightRange must be >= 0 (got {u.SightRange}).");

        if (u.MovementPoints <= 0)
            throw new InvalidOperationException($"Unit '{u.Id}' movementPoints must be > 0 (got {u.MovementPoints}).");

        if (u.WeaponSystemIds is null)
            throw new InvalidOperationException($"Unit '{u.Id}' weaponSystemIds is required.");

        if (u.TerrainMovementCosts is null)
            throw new InvalidOperationException($"Unit '{u.Id}' terrainMovementCosts is required.");

        foreach (var (terrain, cost) in u.TerrainMovementCosts)
        {
            RequireDefined(terrain, $"unit '{u.Id}' terrainMovementCosts");

            if (cost < 1)
                throw new InvalidOperationException($"Unit '{u.Id}' terrainMovementCosts for {terrain} must be >= 1 (got {cost}).");
        }
    }


    private static void RequireNonEmpty(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException
            (
                $"Faction definition is missing required field '{fieldName}'."
            );
        }
    }


    private static void RequireDefined<TEnum>(TEnum value, string fieldName)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new InvalidOperationException
            (
                $"Faction definition field '{fieldName}' has an undefined {typeof(TEnum).Name} value: {value}."
            );
        }
    }


    private static Dictionary<string, T> ToDictionary<T>
    (
        IReadOnlyList<T> items,
        Func<T, string> keySelector,
        string itemKind
    )
    {
        var result = new Dictionary<string, T>(StringComparer.Ordinal);

        foreach (var item in items)
        {
            if (item is null)
            {
                throw new InvalidOperationException
                (
                    $"Faction definition contains a null {itemKind} entry."
                );
            }

            var key = keySelector(item);
            RequireNonEmpty(key, $"{itemKind} id");

            if (!result.TryAdd(key, item))
            {
                throw new InvalidOperationException
                (
                    $"Duplicate {itemKind} id '{key}' in faction definition."
                );
            }
        }

        return result;
    }


    /// <summary>JSON-shaped DTO for a faction file (list-based for authoring).</summary>
    private sealed record FactionFileDto
    (
        string Id,
        string DisplayName,
        string Color,
        IReadOnlyList<WeaponSystemDefinition>? Weapons,
        IReadOnlyList<UnitTypeDefinition>? Units
    );
}
