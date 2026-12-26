namespace Wolfgang.Conflict.Core.Commands;

/// <summary>
/// End the current side's turn and advance to the next side. The per-unit
/// turn flags (HasMoved / HasAttacked) of every unit reset each time a side
/// ends its turn; the turn number increments only when the last side does.
/// </summary>
public sealed record EndTurnCommand : Command;
