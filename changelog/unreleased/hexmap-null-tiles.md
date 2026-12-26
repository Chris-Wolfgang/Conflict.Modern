type: fix

`HexMap` rejects null tiles with `ArgumentException`, and `HexMap.TryGetTile` tells the compiler that its tile may be null when it returns `false`.
