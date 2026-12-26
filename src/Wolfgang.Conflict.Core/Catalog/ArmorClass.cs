namespace Wolfgang.Conflict.Core.Catalog;

/// <summary>
/// The armor category a unit presents to incoming weapons. Damage tables
/// on weapons are keyed by this enum.
/// </summary>
public enum ArmorClass
{
    /// <summary>Soft targets — infantry and unarmored personnel.</summary>
    Infantry,

    /// <summary>Light armor — APCs, IFVs, recon vehicles, self-propelled artillery.</summary>
    LightArmor,

    /// <summary>Heavy armor — main battle tanks. Infantry small arms do nothing to it.</summary>
    HeavyArmor,

    /// <summary>Aircraft — fighters, bombers and helicopters, whichever direction the shot comes from.</summary>
    Aircraft
}
