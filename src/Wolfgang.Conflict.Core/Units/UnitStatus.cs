namespace Wolfgang.Conflict.Core.Units;

/// <summary>
/// Runtime status of a unit. Most units are <see cref="Active"/>.
/// </summary>
/// <remarks>
/// The engine only checks that a unit is <see cref="Active"/> before letting it
/// move. It never changes a status itself yet.
/// </remarks>
public enum UnitStatus
{
    /// <summary>Unit is fully operational.</summary>
    Active,

    /// <summary>
    /// Unit has run out of fuel and cannot move.
    /// </summary>
    OutOfFuel,

    /// <summary>
    /// Unit has surrendered (typically because it ran out of viable options).
    /// Surrendered units cannot move.
    /// </summary>
    Surrendered
}
