type: fix

`HexPathfinder.FindReachable` and `GameEngine.Apply` no longer treat a very large movement cost (such as `int.MaxValue` for impassable) as affordable because the sum wrapped around.
