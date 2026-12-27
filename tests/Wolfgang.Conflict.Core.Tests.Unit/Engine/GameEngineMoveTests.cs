using Wolfgang.Conflict.Core.Catalog;
using Wolfgang.Conflict.Core.Commands;
using Wolfgang.Conflict.Core.Events;
using Wolfgang.Conflict.Core.Hex;
using Wolfgang.Conflict.Core.Map;
using Wolfgang.Conflict.Core.State;
using Wolfgang.Conflict.Core.Units;
using GameUnit = Wolfgang.Conflict.Core.Units.Unit;

namespace Wolfgang.Conflict.Core.Tests.Unit.Engine;

public class GameEngineMoveTests
{
    [Fact]
    public void GetLegalMoves_returns_a_command_for_each_reachable_hex_within_movement_points()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        var moves = engine.GetLegalMoves(state, blue.Id).ToList();

        // Plain costs 1 and infantry has 3 movement points, so every hex up to 3 steps away.
        var expected = state.Map.Coords.Where(c => HexCoord.Origin.DistanceTo(c) is >= 1 and <= 3);
        Assert.Equal(InReadingOrder(expected), InReadingOrder(moves.Select(m => m.Path[^1])));
        Assert.All(moves, m => Assert.InRange(m.Path.Count - 1, 1, 3));
        Assert.All(moves, m => Assert.Equal(blue.Id, m.UnitId));
        Assert.All(moves, m => Assert.Equal(HexCoord.Origin, m.Path[0]));
        Assert.All(moves, m => Assert.NotEqual(HexCoord.Origin, m.Path[^1]));
    }


    [Fact]
    public void GetLegalMoves_returns_nothing_when_unit_belongs_to_other_side()
    {
        var red = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.RedFactionId, HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(red);
        var engine = GameEngineTestFixture.CreateEngine();

        var moves = engine.GetLegalMoves(state, red.Id).ToList();

        Assert.Empty(moves);
    }


    [Fact]
    public void GetLegalMoves_returns_nothing_when_unit_has_already_moved()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin)
            with { HasMoved = true };
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        Assert.Empty(engine.GetLegalMoves(state, blue.Id));
    }


    [Fact]
    public void GetLegalMoves_returns_nothing_when_unit_is_out_of_fuel()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin)
            with { Status = UnitStatus.OutOfFuel };
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        Assert.Empty(engine.GetLegalMoves(state, blue.Id));
    }


    [Fact]
    public void GetLegalMoves_does_not_include_hexes_occupied_by_other_units()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var blocker = GameEngineTestFixture.Infantry(2, GameEngineTestFixture.RedFactionId, new HexCoord(1, 0));
        var state = GameEngineTestFixture.CreateState(blue, blocker);
        var engine = GameEngineTestFixture.CreateEngine();

        var destinations = engine.GetLegalMoves(state, blue.Id).Select(m => m.Path[^1]).ToHashSet();

        Assert.DoesNotContain(new HexCoord(1, 0), destinations);
    }


    [Fact]
    public void Apply_moves_unit_to_destination_and_marks_HasMoved()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        var move = new MoveCommand(blue.Id, [HexCoord.Origin, new HexCoord(1, 0)]);
        var result = engine.Apply(state, move);

        var moved = result.State.Units[blue.Id];
        Assert.Equal(new HexCoord(1, 0), moved.Position);
        Assert.True(moved.HasMoved);
    }


    [Fact]
    public void Apply_emits_a_UnitMoved_event_with_path_and_total_cost()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        var path = new List<HexCoord> { HexCoord.Origin, new(1, 0), new(2, 0) };
        var result = engine.Apply(state, new MoveCommand(blue.Id, path));

        var moved = Assert.Single(result.Events.OfType<UnitMoved>());
        Assert.Equal(blue.Id, moved.UnitId);
        Assert.Equal(path, moved.Path);
        Assert.Equal(2, moved.TotalCost); // 2 plain hexes at cost 1 each
    }


    [Fact]
    public void Apply_throws_when_path_starts_at_wrong_hex()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        var move = new MoveCommand(blue.Id, [new HexCoord(5, 5), new HexCoord(5, 4)]);

        Assert.Throws<InvalidOperationException>(() => engine.Apply(state, move));
    }


    [Fact]
    public void Apply_throws_when_path_step_is_not_adjacent()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        var move = new MoveCommand(blue.Id, [HexCoord.Origin, new HexCoord(3, 0)]);

        Assert.Throws<InvalidOperationException>(() => engine.Apply(state, move));
    }


    [Fact]
    public void Apply_throws_when_path_exceeds_movement_points()
    {
        // Infantry has MovementPoints = 3 and Plain costs 1 per hex.
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        var path = new List<HexCoord>
        {
            HexCoord.Origin, new(1, 0), new(2, 0), new(3, 0), new(4, 0)
        };
        var move = new MoveCommand(blue.Id, path);

        Assert.Throws<InvalidOperationException>(() => engine.Apply(state, move));
    }


    [Fact]
    public void Apply_throws_when_path_enters_an_occupied_hex()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var blocker = GameEngineTestFixture.Infantry(2, GameEngineTestFixture.RedFactionId, new HexCoord(1, 0));
        var state = GameEngineTestFixture.CreateState(blue, blocker);
        var engine = GameEngineTestFixture.CreateEngine();

        var move = new MoveCommand(blue.Id, [HexCoord.Origin, new HexCoord(1, 0)]);

        Assert.Throws<InvalidOperationException>(() => engine.Apply(state, move));
    }


    [Fact]
    public void Apply_throws_when_unit_belongs_to_other_side()
    {
        var red = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.RedFactionId, HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(red);
        var engine = GameEngineTestFixture.CreateEngine();

        var move = new MoveCommand(red.Id, [HexCoord.Origin, new HexCoord(1, 0)]);

        Assert.Throws<InvalidOperationException>(() => engine.Apply(state, move));
    }


    [Fact]
    public void Apply_throws_when_command_argument_is_null()
    {
        var engine = GameEngineTestFixture.CreateEngine();
        var state = GameEngineTestFixture.CreateState();

        Assert.Throws<ArgumentNullException>(() => engine.Apply(state, null!));
    }


    [Fact]
    public void Apply_throws_when_state_argument_is_null()
    {
        var engine = GameEngineTestFixture.CreateEngine();

        Assert.Throws<ArgumentNullException>(() => engine.Apply(null!, new EndTurnCommand()));
    }


    [Fact]
    public void Constructor_throws_when_factions_is_null()
    {
        Assert.Throws<ArgumentNullException>(() => new Core.Engine.GameEngine(null!));
    }


    private sealed record UnsupportedCommand : Command;


    private static GameState StateWithWaterEastOfOrigin(params GameUnit[] units)
    {
        var state = GameEngineTestFixture.CreateState(units);
        var tiles = state.Map.Coords.ToDictionary(c => c, _ => new Tile(Terrain.Plain));
        tiles[new HexCoord(1, 0)] = new Tile(Terrain.Water);

        return state with { Map = new HexMap(tiles) };
    }


    [Fact]
    public void Apply_throws_when_command_type_is_not_supported()
    {
        var state = GameEngineTestFixture.CreateState();
        var engine = GameEngineTestFixture.CreateEngine();

        var ex = Assert.Throws<InvalidOperationException>(() => engine.Apply(state, new UnsupportedCommand()));

        Assert.Contains(nameof(UnsupportedCommand), ex.Message);
    }


    [Fact]
    public void Apply_throws_when_path_is_null()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        var ex = Assert.Throws<InvalidOperationException>(() => engine.Apply(state, new MoveCommand(blue.Id, null!)));

        Assert.Contains("path is null", ex.Message);
    }


    [Fact]
    public void Apply_throws_when_path_has_no_destination_hex()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        var ex = Assert.Throws<InvalidOperationException>(() => engine.Apply(state, new MoveCommand(blue.Id, [HexCoord.Origin])));

        Assert.Contains("at least one destination", ex.Message);
    }


    [Fact]
    public void Apply_throws_when_path_leaves_the_map()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        var move = new MoveCommand(blue.Id, [HexCoord.Origin, new HexCoord(-1, 0)]);

        var ex = Assert.Throws<InvalidOperationException>(() => engine.Apply(state, move));

        Assert.Contains("leaves the map", ex.Message);
    }


    [Fact]
    public void Apply_throws_when_path_enters_terrain_the_unit_cannot_cross()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var state = StateWithWaterEastOfOrigin(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        var move = new MoveCommand(blue.Id, [HexCoord.Origin, new HexCoord(1, 0)]);

        var ex = Assert.Throws<InvalidOperationException>(() => engine.Apply(state, move));

        Assert.Contains("cannot enter Water", ex.Message);
    }


    [Fact]
    public void GetLegalMoves_does_not_include_terrain_the_unit_cannot_cross()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var state = StateWithWaterEastOfOrigin(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        var moves = engine.GetLegalMoves(state, blue.Id).ToList();

        Assert.DoesNotContain(moves, m => m.Path.Contains(new HexCoord(1, 0)));

        // The way around the water costs 3: enough for the hex behind it, not for the next one.
        var destinations = moves.Select(m => m.Path[^1]).ToList();
        Assert.Contains(new HexCoord(2, 0), destinations);
        Assert.DoesNotContain(new HexCoord(3, 0), destinations);
    }


    [Fact]
    public void Apply_throws_when_unit_belongs_to_an_unknown_faction()
    {
        var green = GameEngineTestFixture.Infantry(1, "green", HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(green);
        var engine = GameEngineTestFixture.CreateEngine();

        var move = new MoveCommand(green.Id, [HexCoord.Origin, new HexCoord(1, 0)]);

        var ex = Assert.Throws<InvalidOperationException>(() => engine.Apply(state, move));

        Assert.Contains("unknown faction 'green'", ex.Message);
    }


    [Fact]
    public void Apply_throws_when_unit_has_an_unknown_unit_type()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin) with
        {
            UnitTypeId = "no-such-type"
        };
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        var move = new MoveCommand(blue.Id, [HexCoord.Origin, new HexCoord(1, 0)]);

        var ex = Assert.Throws<InvalidOperationException>(() => engine.Apply(state, move));

        Assert.Contains("no unit type 'no-such-type'", ex.Message);
    }


    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Moves_across_terrain_with_a_cost_below_one_are_rejected_by_both_the_query_and_Apply(int plainCost)
    {
        // The loader rejects such a cost; a definition built in code can still carry one.
        var unitType = GameEngineTestFixture.InfantryDefinition() with
        {
            TerrainMovementCosts = new Dictionary<Terrain, int> { [Terrain.Plain] = plainCost }
        };
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine(unitType);

        var path = new List<HexCoord>
        {
            HexCoord.Origin, new(1, 0), new(2, 0), new(3, 0), new(4, 0)
        };

        Assert.Throws<InvalidOperationException>(() => engine.GetLegalMoves(state, blue.Id).ToList());
        Assert.Throws<InvalidOperationException>(() => engine.Apply(state, new MoveCommand(blue.Id, path)));
    }


    [Fact]
    public void Apply_reports_an_illegal_command_when_the_unit_id_is_unknown()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        var move = new MoveCommand(99, [HexCoord.Origin, new HexCoord(1, 0)]);

        var ex = Assert.Throws<InvalidOperationException>(() => engine.Apply(state, move));

        Assert.Contains("No unit with id 99", ex.Message);
    }


    [Fact]
    public void GetLegalMoves_throws_at_the_call_when_state_is_null()
    {
        var engine = GameEngineTestFixture.CreateEngine();

        Assert.Throws<ArgumentNullException>(() => engine.GetLegalMoves(null!, 1));
    }


    [Fact]
    public void GetLegalMoves_throws_at_the_call_when_the_unit_id_is_unknown()
    {
        var state = GameEngineTestFixture.CreateState();
        var engine = GameEngineTestFixture.CreateEngine();

        Assert.Throws<KeyNotFoundException>(() => engine.GetLegalMoves(state, 99));
    }


    [Fact]
    public void GetLegalMoves_throws_at_the_call_when_the_unit_type_is_unknown()
    {
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin) with
        {
            UnitTypeId = "no-such-type"
        };
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine();

        Assert.Throws<InvalidOperationException>(() => engine.GetLegalMoves(state, blue.Id));
    }


    [Fact]
    public void Apply_throws_when_the_summed_path_cost_exceeds_the_int_range()
    {
        var unitType = GameEngineTestFixture.InfantryDefinition() with
        {
            TerrainMovementCosts = new Dictionary<Terrain, int> { [Terrain.Plain] = int.MaxValue }
        };
        var blue = GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin);
        var state = GameEngineTestFixture.CreateState(blue);
        var engine = GameEngineTestFixture.CreateEngine(unitType);

        var move = new MoveCommand(blue.Id, [HexCoord.Origin, new HexCoord(1, 0), new HexCoord(2, 0)]);

        var ex = Assert.Throws<InvalidOperationException>(() => engine.Apply(state, move));

        Assert.Contains("Move costs 4294967294", ex.Message);
    }


    private static IEnumerable<HexCoord> InReadingOrder(IEnumerable<HexCoord> hexes) =>
        hexes.OrderBy(h => h.R).ThenBy(h => h.Q);


    /// <summary>
    /// Two blue infantry and a red one on a map with every terrain near them.
    /// </summary>
    private static GameState MixedTerrainStateWithBlockers()
    {
        var state = GameEngineTestFixture.CreateState
        (
            GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, new HexCoord(2, 2)),
            GameEngineTestFixture.Infantry(2, GameEngineTestFixture.BlueFactionId, new HexCoord(1, 2)),
            GameEngineTestFixture.Infantry(3, GameEngineTestFixture.RedFactionId, new HexCoord(2, 3))
        );
        var tiles = state.Map.Coords.ToDictionary(c => c, _ => new Tile(Terrain.Plain));
        tiles[new HexCoord(3, 2)] = new Tile(Terrain.Forest);
        tiles[new HexCoord(2, 1)] = new Tile(Terrain.Hills);
        tiles[new HexCoord(3, 1)] = new Tile(Terrain.Water);
        tiles[new HexCoord(1, 3)] = new Tile(Terrain.Urban);
        tiles[new HexCoord(1, 1)] = new Tile(Terrain.Mountain);

        return state with { Map = new HexMap(tiles) };
    }


    [Fact]
    public void Every_legal_command_applies_and_a_move_ends_on_its_destination()
    {
        var state = MixedTerrainStateWithBlockers();
        var engine = GameEngineTestFixture.CreateEngine();

        var commands = engine.GetLegalCommands(state, GameEngineTestFixture.BlueFactionId).ToList();
        var results = commands.Select(c => (Command: c, Result: engine.Apply(state, c))).ToList();

        var moves = results.Where(r => r.Command is MoveCommand).ToList();
        Assert.Equal([1, 2], moves.Select(r => ((MoveCommand)r.Command).UnitId).Distinct().Order());
        Assert.Single(commands.OfType<EndTurnCommand>());
        Assert.All
        (
            moves,
            r =>
            {
                var move = (MoveCommand)r.Command;
                var moved = Assert.Single(r.Result.Events.OfType<UnitMoved>());
                Assert.Equal(move.Path[^1], r.Result.State.Units[move.UnitId].Position);
                Assert.InRange(moved.TotalCost, 1, GameEngineTestFixture.InfantryDefinition().MovementPoints);
            }
        );
    }


    [Fact]
    public void Apply_leaves_the_input_state_untouched()
    {
        var hasActed = GameEngineTestFixture.Infantry(2, GameEngineTestFixture.BlueFactionId, new HexCoord(3, 3))
            with { HasMoved = true, HasAttacked = true };
        var state = GameEngineTestFixture.CreateState
        (
            GameEngineTestFixture.Infantry(1, GameEngineTestFixture.BlueFactionId, HexCoord.Origin),
            hasActed
        );
        var original = state with { };
        var originalUnits = state.Units.Values.ToList();
        var engine = GameEngineTestFixture.CreateEngine();

        engine.Apply(state, new MoveCommand(1, [HexCoord.Origin, new HexCoord(1, 0)]));
        engine.Apply(state, new EndTurnCommand());

        Assert.Equal(original, state);
        Assert.Equal([1, 2], state.Units.Keys);
        Assert.Equal(originalUnits, state.Units.Values);
    }
}
