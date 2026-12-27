# Review flow map — Wolfgang.Conflict.Modern

The thorough code review (`claude-sessions/standards/code-review.md`) uses this map. A **file pass** reads every file. A **flow pass** traces each flow below end to end, through every file it crosses, and checks the invariants listed against it. When a reviewer finds a flow that is missing, they add it here in the ledger PR.

Wolfgang.Conflict.Modern is a modern-warfare remake of the 1991 strategy game *Conflict*, planned as a Blazor WebAssembly app. Today it holds one project, `Wolfgang.Conflict.Core` (net10.0): a pure, deterministic engine with a hex map and pathfinding, faction catalogs loaded from JSON (`data/factions/blue.json`, `red.json`), an immutable `GameState`, a `GameEngine` that applies `MoveCommand` and `EndTurnCommand`, a standalone `CombatResolver`, and a per-faction `VisionSystem`. Combat and vision are not yet wired into `GameEngine.Apply`, and there is no UI project yet; add flows here when they land. The code lives on `develop`, and every code and docs PR targets it; `main` still holds only the repo-template scaffold. This map describes `develop` as it is now.

## Areas

A file belongs to the first area whose pattern it matches.

| # | Area | Paths | Files | Lines (approx.) |
|---|---|---|---|---|
| 1 | core | `src/`, `data/` (`Wolfgang.Conflict.Core` and the bundled faction JSON) | 40 | 2.4k |
| 2 | tests | `tests/` (`Wolfgang.Conflict.Core.Tests.Unit`) | 25 | 2.8k |
| 3 | ci-build-docs | `*` (everything else: `.github/`, `scripts/`, `docfx_project/`, `docs/`, `changelog/`, `benchmarks/`, `examples/`, root `*.md`, `LICENSE`, and the root build and config files `Directory.Build.props`, `.editorconfig`, `.globalconfig`, `BannedSymbols.txt`, `*.slnx`, `coverlet.runsettings`, `.gitleaks.toml`, `.gitattributes`, `.gitignore`, `global.json`, `.config/`, `.githooks/`, `.template-version`) | 102 | 18.6k |

Skipped from the line counts (binary): `docfx_project/apple-touch-icon.png` and `docfx_project/favicon.ico` (docs-site icons). Both belong to area 3.

## Invariants

| Id | Name | Meaning |
|---|---|---|
| I1 | immutable-state | `GameEngine.Apply` returns a new `GameState` in an `ApplyResult` and leaves the input state, its unit dictionary and every `Unit` record untouched. |
| I2 | legal-equals-accepted | A command is legal exactly when `Apply` accepts it: every `MoveCommand` from `GetLegalMoves` / `GetLegalCommands` applies, and every other move (wrong side, unit already moved, path not contiguous, off-map, through an occupied or impassable hex, over the movement budget) throws `InvalidOperationException` with no state change. |
| I3 | events-match-state | The `GameEvent`s in an `ApplyResult` (`UnitMoved`, `TurnEnded`) describe exactly the change between the input and output states, in order. |
| I4 | turn-order | `EndTurnCommand` advances `CurrentSideIndex` through `SideOrder`, increments `TurnNumber` only when a round completes, and resets `HasMoved` / `HasAttacked` on every unit. `RulesConfig` (`TurnOrderMode`, `UnitActionPolicy`) is not read by the engine yet; behaviour matches the defaults (`Igougo`, `Classic`) until it is. |
| I5 | determinism | The engine is pure: same state and command give the same result. `CombatResolver.Resolve` takes its `Random` from the caller and draws one `Next(1, 101)` roll per attempt, so a seeded `Random` reproduces a combat. `EstimateHitChance` agrees with the probability `Resolve` uses, and is 0 for an attempt `Resolve` rejects. |
| I6 | path-cost | `HexPathfinder.FindPath` / `FindReachable` return least-cost paths under the unit type's terrain costs, never enter impassable or off-map hexes, and agree with the cost `ValidatePathAndComputeCost` charges. `HexLine.Draw` returns a contiguous line that includes both end hexes. |
| I7 | catalog-validation | `FactionLoader.Load` rejects malformed or inconsistent faction JSON (missing, null or unknown fields, duplicate ids, unknown weapon references, out-of-range accuracy, range, ammo or HP) with a clear message, and `Save` then `Load` round-trips a `FactionDefinition`. The bundled `data/factions/*.json` files load cleanly. |
| I8 | vision | `VisionSystem.ComputeVisibility` unions the sight of a faction's units, using terrain vision modifiers (`TerrainVision`) and `HasLineOfSight`, and an airborne observer (`observerIsAirborne`) is treated as the XML docs say. The `RulesConfig` fog and detection options (`FogMode`, `SharedVisionPerFaction`, `DetectionRevealsIdentity`) are not read yet. |
| I9 | fail-closed | A CI or release gate that cannot evaluate fails instead of passing. Coverage floors read real results. |

## Flows

| Id | Flow | Path | Invariants |
|---|---|---|---|
| F1 | Load faction catalogs | `data/factions/blue.json` / `red.json` → `FactionLoader.Load(json)` (`JsonOptions`, `FactionFileDto`, `BuildAndValidate`, `ValidateWeapon`, `ValidateUnit`) → `FactionDefinition` (`UnitTypeDefinition`, `WeaponSystemDefinition`, `ArmorClass`, `UnitArchetype`, `Terrain` costs) → `FactionLoader.Save` for the round trip | I7 |
| F2 | Build a game | `HexMap` (`OfRectangle`, `Tile`, `StructureType`) + `Unit` / `UnitStatus` + `RulesConfig` → `GameState` (`SideOrder`, `CurrentSideFactionId`, `UnitAt`, `UnitsOfFaction`) → `new GameEngine(factions)` | I1 I4 |
| F3 | Query legal commands | `GameEngine.GetLegalCommands(state, factionId)` / `GetLegalMoves(state, unitId)` → `CanInitiateMove` → `ResolveUnitType` → `HexPathfinder.FindReachable` with `NeighborsForUnit` (`HexCoord`, `HexDirection`, `HexPath`) → `MoveCommand` / `EndTurnCommand` | I2 I5 I6 |
| F4 | Apply a move | `GameEngine.Apply(state, MoveCommand)` → `ApplyMove` → `CanInitiateMove` → `ValidatePathAndComputeCost` / `ValidatePathStep` → new `Unit` with `Position` and `HasMoved` → new `GameState` → `ApplyResult` with `UnitMoved` | I1 I2 I3 I5 I6 |
| F5 | End a turn | `GameEngine.Apply(state, EndTurnCommand)` → `ApplyEndTurn` → unit flag reset → `CurrentSideIndex` / `TurnNumber` advance → `ApplyResult` with `TurnEnded` | I1 I3 I4 I5 |
| F6 | Resolve combat | `CombatAttempt` (attacker type, weapon, defender armor, `TerrainCover`) → `CombatResolver.EstimateHitChance` → `CombatResolver.Resolve(attempt, Random)` → `CombatResult`. Standalone today; called by no engine command yet | I5 I7 |
| F7 | Compute vision | `new VisionSystem(factions)` → `ComputeVisibility(state, factionId)` → per-unit sight range + `TerrainVision` → `HasLineOfSight` → `HexLine.Draw` → visible hex set | I5 I6 I8 |
| F8 | Build, packaging and release | `Directory.Build.props` → `Wolfgang.Conflict.Core.csproj` → test project links `data/factions/*.json` into its output → `changelog/unreleased` fragments → `release.yaml` (pack, push) → `docfx.yaml` (`docfx_project/`) → `gh-pages` | I9 |
| F9 | CI gates | `pr.yaml` (gitleaks, Detect .NET Projects, Changelog Fragment Check, InspectCode, Stage 1 Linux + coverage gate, Stage 2 Windows, Stage 3 macOS, Stage 4 Linux ARM64, Stage 5 Windows ARM64, DevSkim) with `scripts/build-pr.ps1`, `BannedSymbols.txt` and the analyzer config. `pr.yaml` runs on `pull_request` into `main` or `develop` and on `push` to `main`; a pull request is checked by its own copy of the workflow and config files. `codeql.yaml`, `reproducible-build.yaml`, `aot-smoke.yaml` and `stryker.yaml` also run on pull requests into `main` or `develop` (`stryker.yaml` only for source, test or Stryker config changes); `actions-audit.yaml`, `license-audit.yaml`, `sbom.yaml`, `semgrep.yaml` and `sourcelink.yaml` run on every pull request. `protected-files.yaml` fails a pull request that mixes protected files with others. It is the only `pull_request_target` workflow, and GitHub reads such a workflow from the default branch, so `main`'s copy decides which base branches it guards. `build-all-versions.yaml` is manual (`workflow_dispatch`) | I9 |
