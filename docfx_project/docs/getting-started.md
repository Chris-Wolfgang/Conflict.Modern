# Getting Started

This guide will help you quickly get up and running with Wolfgang.Conflict.Modern.

## Prerequisites

<!-- List any prerequisites needed. For example:
- .NET 10.0 SDK
- Visual Studio 2022 or Visual Studio Code
-->

## Installation

There is no NuGet package; Wolfgang.Conflict.Modern is a game. The game code is on the `develop` branch, so clone the repository, check out `develop` and build it:

```bash
git clone https://github.com/Chris-Wolfgang/Conflict.Modern.git
cd Conflict.Modern
git checkout develop
dotnet build --configuration Release
```

## Quick Start

The game rules are in the `Wolfgang.Conflict.Core` project. This example builds a small map and measures the distance between two of its hexes:

```csharp
using Wolfgang.Conflict.Core.Catalog;
using Wolfgang.Conflict.Core.Hex;
using Wolfgang.Conflict.Core.Map;

var map = HexMap.OfRectangle(width: 10, height: 8, Terrain.Plain);
var start = HexCoord.Origin;
var target = new HexCoord(3, 2);

Console.WriteLine($"{map.Count} hexes; {start} to {target} is {start.DistanceTo(target)} steps.");
```

## Next Steps

- Explore the [API Reference](../api/index.md) for detailed documentation
- Read the [Introduction](introduction.md) to learn more about Wolfgang.Conflict.Modern
- Check out example projects in the [GitHub repository](https://github.com/Chris-Wolfgang/Conflict.Modern)

## Common Issues

<!-- Add common issues and their solutions here -->

## Additional Resources

- [GitHub Repository](https://github.com/Chris-Wolfgang/Conflict.Modern)
- [Contributing Guidelines](https://github.com/Chris-Wolfgang/Conflict.Modern/blob/main/CONTRIBUTING.md)
- [Report an Issue](https://github.com/Chris-Wolfgang/Conflict.Modern/issues)
