# Release Workflow Setup Guide

> **Wolfgang.Conflict.Modern:** releases are docs-only for now: a release runs the tests and publishes the versioned documentation, and nothing playable is attached to it. The game project sets `IsPackable` to `false`, so a release produces no `.nupkg` and `release.yaml` skips the NuGet publish job. The `NUGET_API_KEY` secret below is not needed unless a project here becomes packable.
>
> The release tag must match the `<Version>` in `src/Wolfgang.Conflict.Core/Wolfgang.Conflict.Core.csproj` (`v0.1.0` for `0.1.0`), or the `validate-release` job fails.

This guide explains how to configure a repository to use the standard `release.yaml` workflow. The same checklist applies whether you are bootstrapping a new repo from `repo-template` or auditing an existing one.

## Overview

The release workflow triggers when you **publish a GitHub Release** and implements a comprehensive validation and automatic deployment process that:
- ✅ Tests all target frameworks per test project on Windows
- ✅ Enforces the coverage gates (95 % line coverage for `src/`, 100 % for `tests/`)
- ✅ Validates NuGet package integrity with smoke tests and generates a CycloneDX SBOM
- ✅ Builds the DocFX documentation before publishing, so a docs failure blocks the package
- ✅ Records a SLSA build-provenance attestation for every package (`gh attestation verify`)
- ✅ Publishes to NuGet.org via OIDC trusted publishing — no stored API key
- ✅ Deploys the versioned documentation to `gh-pages`
- ✅ Attaches the packages, SBOM, provenance bundle and coverage report to the GitHub Release

## Required Configuration

Complete the following one-time setup so that the workflow can publish releases:

### Add NuGet API Key Secret

**Location:** Settings → Secrets and variables → Actions → New repository secret

1. Click **"New repository secret"**
2. **Name:** `NUGET_API_KEY`
3. **Value:** Your NuGet.org API key
   - Get your key from [NuGet.org Account → API Keys](https://www.nuget.org/account/apikeys)
   - Recommended scopes: **Push new packages and package versions**
   - Set expiration date (recommended: 1 year)
4. Click **"Add secret"**

**What this does:** Allows the workflow to authenticate with NuGet.org and publish packages. The workflow validates this secret exists before attempting to publish.

### Verify Branch Protection Rules

**Location:** Settings → Branches → main (or Settings → Rules → Rulesets)

> **Note:** Repos created from `repo-template` ship with `scripts/Setup-BranchRuleset.ps1`, which configures branch protection interactively (option `[1]` for single-developer mode, `[2]` for multi-developer mode). The script may not be present in older repos — if it is missing, configure the equivalent settings manually using the checklist below.

Ensure the following settings are enabled:

- ✅ **Require a pull request before merging**
  - **Single developer repos:** 0 approvals (default)
  - **Multi-developer repos:** 1+ approvals (recommended)
- ✅ **Require status checks to pass before merging**, with these contexts:
  - "Protected Files Guard"
  - "Detect .NET Projects"
  - "Stage 1: Linux Tests + Coverage Gate"
  - "Stage 2: Windows Tests"
  - "Stage 3: macOS Tests"
  - "Stage 4: Linux ARM64 Tests"
  - "Stage 5: Windows ARM64 Tests"
  - "AOT smoke (linux-arm64)"
  - "Security Scan (DevSkim)"
  - "Security Scan (CodeQL) (csharp)"
  - "Secrets Scan (gitleaks)"
  - "Changelog Fragment Check"

  Stage 4, Stage 5 and the arm64 AOT leg are listed in the template's ruleset, but a repository requires each one only after that check has passed on its own `main` HEAD: a required check that never reports blocks every PR. Until then, leave it out of that repository's ruleset.

  A required check name says what is checked, never how: no TFM ranges, OS or tool versions, because a ruleset requires a check by exact name and renaming the job blocks every PR until the ruleset is edited. The TFMs each stage ran are listed in that job's step summary.

- ✅ **Require conversation resolution before merging**
- ✅ **Block force pushes** and **Restrict deletions**
- ✅ **Require linear history** — `Setup-BranchRuleset.ps1` adds it by default (and limits merges to squash/rebase; `-AllowMergeCommits` opts out); stacked PRs then use `scripts/restack.ps1` after each merge, see [STACKED-PRS.md](STACKED-PRS.md).

**What this does:** Ensures all code merged to `main` has passed comprehensive validation, preventing broken releases.

## Testing the Release Workflow

After completing the setup, test the workflow by creating a GitHub Release:

1. Go to your repository's **Releases** page
2. Click **"Draft a new release"**
3. Choose or create a tag that matches the csproj `<Version>` (e.g., `v0.1.0`)
4. Add a title and description (optional for a test)
5. Check **"Set as a pre-release"** for test releases
6. Click **"Publish release"**

The workflow triggers automatically when the release is published.

### Expected Workflow Behavior

1. **Job 1: validate-release** (3-10 minutes)
   - Runs all framework tests with coverage
   - Enforces 95% coverage threshold
   - Uploads coverage report
   - ✅ Auto-passes if tests succeed

2. **Job 2: pack-and-validate** (2-5 minutes)
   - Packs NuGet packages
   - Performs smoke test installation
   - Uploads packages as artifacts
   - ✅ Auto-passes if packages are valid

6. **update-release-artifacts** — attaches the `.nupkg` / `.snupkg` / `.bom.json` files, the `<repo>-<tag>.intoto.jsonl` provenance bundle (which Scorecard's Signed-Releases check reads) and the zipped coverage report to the GitHub Release with `gh release upload`

### Monitoring the Workflow

- **Actions Tab:** Shows workflow progress in real-time
- **Artifacts:** Each job uploads artifacts (coverage reports, packages)
- **Releases:** Check the Releases page after successful completion

## Troubleshooting

### "NUGET_API_KEY secret not configured" Error

**Problem:** The `publish-nuget` job fails with secret validation error.

**Solution:**
1. Verify the secret name is exactly `NUGET_API_KEY` (case-sensitive)
2. Re-add the secret in Settings → Secrets → Actions
3. Re-run the workflow from the Actions tab (do not re-publish the release)

### Tests Fail on Specific Framework

**Problem:** Tests pass on some frameworks but fail on others (e.g., net462).

**Solution:**
1. Check the test logs for framework-specific issues
2. Fix compatibility issues in your code
3. Test locally: `dotnet test --framework net462`
4. Push fix, then re-publish the release (or re-run the workflow from the Actions tab)

### Coverage Below 95% Threshold

**Problem:** Workflow fails at coverage validation step.

**Solution:**
1. Review `CoverageReport/Summary.txt` artifact
2. Add tests for uncovered code paths
3. Ensure tests run on all frameworks
4. Push fix, then re-publish the release (or re-run the workflow from the Actions tab)

### Smoke Test Fails to Install Package

**Problem:** Package packs successfully but fails smoke test installation.

**Solution:**
1. Check package dependencies in `.csproj`
2. Verify framework compatibility in `<TargetFrameworks>`
3. Test locally: `dotnet pack` then try installing in a test project
4. Fix packaging issues and re-publish the release (or re-run the workflow from the Actions tab)

## Production Release Checklist

Before publishing a production GitHub Release (for example `v1.0.0`):

- [ ] All PRs merged to `main`; `pr.yaml` green on the last one
- [ ] Every `src/` change since the last release has a changelog fragment (or the `no-changelog` label)
- [ ] `pwsh ./scripts/changelog.ps1 assemble -Version X.Y.Z` run and merged
- [ ] `<Version>X.Y.Z</Version>` set in the `src/` csproj(s) (the tag must match one of them) and merged
- [ ] First release of a new calendar year: `<Copyright>` in `Directory.Build.props` bumped to `<first-year>-<this-year>` in the same PR (a literal year, never the build clock, so the tag rebuilds byte-identical; `LICENSE` kept in step)
- [ ] Local dry run passes: `pwsh ./scripts/build-pr.ps1`
- [ ] Security tab shows no open High/Critical alerts

**After the workflow completes:**
- [ ] Verify the packages appear on NuGet.org and restore into a clean project
- [ ] Verify the docs deployed: `pwsh ./scripts/Validate-DocsDeploy.ps1`
- [ ] Verify the assets are attached to the release
- [ ] If the repo enables package validation, bump `PackageValidationBaselineVersion` to the new version in a follow-up PR once the package is on the CDN

## Workflow Architecture

```
┌─────────────────────────────────────────────────────────────┐
│  Trigger: Published GitHub Release                          │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│  Job 1: validate-release (Windows)                          │
│  • Restore & Build                                          │
│  • Test all frameworks (net5.0-10.0, net462-481)           │
│  • Collect coverage                                         │
│  • Enforce 95% threshold                                    │
│  • Upload coverage artifacts                                │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼ (only if tests pass)
┌─────────────────────────────────────────────────────────────┐
│  Job 2: pack-and-validate (Windows)                         │
│  • Restore & Build (fresh)                                  │
│  • Pack NuGet packages                                      │
│  • Smoke test installation                                  │
│  • Upload package artifacts                                 │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌──────────────────────────────────────────────────────────────┐
│  update-release-artifacts                                    │
│  • gh release upload: *.nupkg, *.snupkg, *.bom.json,         │
│    *.intoto.jsonl, release-coverage.zip                      │
└──────────────────────────────────────────────────────────────┘
```

## Key Improvements Over Previous Workflow

| Issue | Before | After |
|-------|--------|-------|
| **Framework Coverage** | Default framework only | All frameworks (net5.0-10.0, net462-481) |
| **Code Coverage** | Not enforced | 95% threshold enforced |
| **Package Validation** | None | Smoke test installation |
| **Deployment** | Incomplete publish script | Automatic publishing after validation |
| **Secret Validation** | None | Validates before publishing |
| **GitHub Releases** | Not used as trigger | Workflow triggered by published release |
| **Build Efficiency** | Duplicate builds in each job | Build once per job with dependencies |
| **Test Logging** | No logger parameter | Console logging with verbosity |
| **Permissions** | Read-only | Write access for releases |

## Support

If you encounter issues not covered in this guide:

1. Check the [Actions tab](../../actions) for detailed logs
2. Review artifacts uploaded by failed jobs
3. Consult the [GitHub Actions documentation](https://docs.github.com/en/actions)
4. Open an issue in this repository with:
   - Workflow run URL
   - Error message and logs
   - Steps to reproduce
