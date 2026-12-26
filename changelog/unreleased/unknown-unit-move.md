type: fix

`GameEngine.Apply` throws the documented `InvalidOperationException` when a move names a unit id that is not in the state, instead of `KeyNotFoundException`.
