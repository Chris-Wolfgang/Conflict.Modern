# Copilot Coding Agent Instructions

## Repository Summary

Wolfgang.Conflict.Modern is a turn-based modern warfare game written in C#. It is an application, not a NuGet library: nothing is packed or published to NuGet.

- **Target framework**: `net10.0` only
- **Primary language**: C#
- **Active development**: the `develop` branch. `main` carries the repository infrastructure (workflows, scripts, docs) and does not have the game code yet.

## Projects (on `develop`)

```
root/
├── Conflict.Modern.slnx                          # Solution
├── src/
│   └── Wolfgang.Conflict.Core/                   # Game rules: hex map, units, combat, commands, engine
└── tests/
    └── Wolfgang.Conflict.Core.Tests.Unit/        # xUnit tests for Wolfgang.Conflict.Core
```

## Build and Validation

### Prerequisites
- The .NET SDK pinned in `global.json`
- Local tools pinned in `.config/dotnet-tools.json` (ReportGenerator, DevSkim, Stryker, DocFX, InspectCode and others). Restore them with:
  ```powershell
  dotnet tool restore
  ```
  Do not install them globally with `dotnet tool install -g`.

### Local gate
`scripts/build-pr.ps1` runs the build, the tests and the coverage gate locally. Run it before pushing:
```powershell
pwsh ./scripts/build-pr.ps1
```

Plain build and test:
```powershell
dotnet restore
dotnet build --no-restore --configuration Release
dotnet test --no-build --configuration Release
```

### Requirements enforced by `.github/workflows/pr.yaml`
- **Line coverage**: at least 95% for production assemblies (`src/`, `CODECOV_MINIMUM`) and 100% for test assemblies (`tests/`, `CODECOV_TEST_MINIMUM`)
- **Test legs**: Linux x64, Linux ARM64, Windows x64, Windows ARM64 and macOS ARM64 must all pass
- **Changelog**: a pull request that changes `src/` adds a fragment under `changelog/unreleased/` (see `changelog/unreleased/README.md` for the format and the `scripts/changelog.ps1 check` command)
- **Static analysis**: InspectCode, DevSkim, CodeQL and Semgrep run on every pull request; warnings are errors

## Conventions

- Follow `.editorconfig` (file-scoped namespaces, Allman braces, analyzer severities)
- Test names follow `MethodUnderTest_when_condition_expected_result`
- Protected files (`.editorconfig`, `Directory.Build.*`, `BannedSymbols.txt`, `*.globalconfig`, `*.ruleset`, `.github/workflows/*`) go in their own pull request

## Key Files

- `README.md`, `CONTRIBUTING.md`, `CHANGELOG.md`
- `docs/` - repository docs (formatting guide, workflow security, reproducible builds)
- `docfx_project/` - the documentation site published to https://chris-wolfgang.github.io/Conflict.Modern/
- `.github/workflows/pr.yaml` - the pull request pipeline
- `.github/dependabot.yml` - dependency updates
