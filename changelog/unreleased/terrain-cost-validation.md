type: fix

`FactionLoader.Load` rejects terrain movement costs below 1 and negative damage values, and `HexPathfinder.FindReachable` and `GameEngine.Apply` reject movement costs below 1, so a bad cost can no longer give unlimited movement.
