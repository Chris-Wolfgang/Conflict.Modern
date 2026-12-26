# Workflow Security

## Overview

This document describes the security measures implemented in the GitHub Actions workflows for this repository, particularly focusing on the PR validation workflow (`.github/workflows/pr.yaml`).

## Security Architecture

### 1. Workflow YAML Protection

**Mechanism**: `pull_request_target` trigger

The PR workflow uses `pull_request_target` instead of `pull_request`. This means:
- The workflow YAML file is always executed from the base branch (main)
- Pull requests cannot modify the workflow logic that validates them
- Prevents malicious PRs from weakening or bypassing validation checks

**Code Reference**:
```yaml
on:
  pull_request_target:  # Runs from the main branch, not from PR branch
    branches:
      - main
```

- The workflow file, the code and every analyzer/config file come from the PR's merge commit, so what is validated is what merges.
- GitHub gives a `pull_request` run a **read-only `GITHUB_TOKEN`** and **no repository secrets** when the PR comes from a fork; `pr.yaml` declares `permissions: contents: read` so same-repo PRs get the same. Nothing in `pr.yaml` reads a secret.
- The push-to-`main` run re-validates the merged result and is the only run that uploads the InspectCode SARIF, so the InspectCode alert set tracks `main`. A `pull_request` run uploads nothing: it gets the InspectCode gate, which lists its error-severity findings in the job log, and the `inspectcode-sarif` artifact with every finding (#756).

**Problem**: While `pull_request_target` protects the workflow YAML, the checked-out code includes configuration files (`.editorconfig`, `BannedSymbols.txt`, etc.) that control:
- Code analyzer behavior
- Code quality standards
- Security scanning rules

A malicious PR could modify these files to disable security checks.

**Solution**: After checking out the PR code, we fetch and overwrite configuration files from the trusted main branch.

**Protected Configuration Files**:
- `.editorconfig` - Code style and analyzer rules
- `Directory.Build.props` - MSBuild properties
- `Directory.Build.targets` - MSBuild targets
- `BannedSymbols.txt` - Banned API usage rules
- `*.globalconfig` - Global analyzer configuration
- `*.ruleset` - Code analysis rulesets
- `.github/workflows/*.yml` and `.github/workflows/*.yaml` - Workflow definitions

**Protected files** — everything that shapes what CI checks:
- `.github/workflows/*.yml` / `*.yaml` — the workflows themselves
- `.editorconfig` (root and nested), `*.globalconfig`, `*.ruleset`, `*.DotSettings` — analyzer and InspectCode severities
- `Directory.Build.props`, `Directory.Build.targets`, `BannedSymbols.txt` — build properties and banned-API rules
- `coverlet.runsettings` — coverage collection (exclusions, instrumentation)
- `.config/dotnet-tools.json` — the pinned versions of every CI tool (`dotnet tool restore`); a PR must not be able to redirect which tool code CI executes
- `.github/license-audit/*.json` — license-audit policy (allow-list, ignored packages, URL mappings, overrides), read by `license-audit.yaml`
- `.github/requirements/*` — the hash-pinned Python dependencies CI installs and then EXECUTES (`pip install --require-hashes -r .github/requirements/zizmor.txt`, and the same for semgrep); the hashes live in the same file, so they are no defence against a PR editing it
- `.gitleaks.toml` — secrets-scan rules and allowlist
- `scripts/changelog.ps1`, `scripts/tfm-parity.ps1`, `scripts/build-pr.ps1`, `scripts/third-party-notices.ps1` — the CI scripts `pr.yaml` and `license-audit.yaml` run from the PR's tree

**Implementation** (in jobs that consume project source — e.g. `detect-projects`, the test stages, and the security scans; *not* the `secrets-scan` job, which only fetches `.gitleaks.toml`):
```yaml
- name: Fetch trusted configuration files from main branch
  run: |
    echo "Fetching configuration files from main branch to prevent malicious overrides..."
    
    # Fetch the main branch
    git fetch origin main:main-branch
    
    # List of configuration files that should come from trusted main branch
    config_files=(
      ".editorconfig"
      "Directory.Build.props"
      "Directory.Build.targets"
      "BannedSymbols.txt"
      "*.globalconfig"
      "*.ruleset"
    )
    
    # Copy each configuration file from main branch if it exists
    for config_file in "${config_files[@]}"; do
      # [Copy logic - see workflow file for full implementation]
    done
```

**Public repositories need an Actions event policy for it.** GitHub's default Actions policy blocks `pull_request_target` in public repositories (enforced from 2026-12-02). A blocked run is a `startup_failure` with no jobs: the required check never reports, the PR is stuck, and the run cannot be re-run. Create a repository-level policy that allows the event for `.github/workflows/protected-files.yaml` only — never an unscoped one, which would block every other event — as described in [repo-template repository-baseline.md, item 25](https://github.com/Chris-Wolfgang/repo-template/blob/main/docs/repository-baseline.md#25-actions-policy-allows-pull_request_target-for-the-protected-files-guard). It is a repository setting and must be created once per repository.

### 3. Credential Protection

**Mechanism**: `persist-credentials: false`

All checkout steps include `persist-credentials: false` to prevent the checkout token from being written to git config:

```yaml
- name: Checkout code
  uses: actions/checkout@v6
  with:
    ref: refs/pull/${{ github.event.pull_request.number }}/head
    persist-credentials: false
```

**Note**: This prevents the token from being stored in git config, but does NOT prevent steps from accessing `GITHUB_TOKEN` if explicitly exposed.

### 4. Minimal Permissions

The workflow runs with minimal required permissions:

```yaml
permissions:
  contents: read
```

is the workflow default. The only elevation is `security-events: write` (+ `actions: read`) on `inspectcode-upload`, scoped to that job, which runs on push to `main` only, never on `pull_request`.

### 5. No Write Scope in Any Job That Builds PR Code

**Mechanism**: job split — `inspectcode` (checks out and builds the code, `contents: read` only, hands `inspect.sarif` off as an artifact) and `inspectcode-upload` (runs on push to `main` only, checks out the pushed branch, downloads the artifact and is the only job holding `security-events: write`).

Every job that runs the PR's code — `detect-projects`, `inspectcode`, the three test stages, `security-scan` — holds `contents: read` and nothing else, so a PR's MSBuild targets, tests or analyzers can reach neither the repository nor Code Scanning through the job token. `inspectcode-upload` never runs on `pull_request`, same-repository, fork or Dependabot alike (#756), so no PR run holds a write scope at all; every PR still gets the InspectCode gate and the `inspectcode-sarif` artifact.

### 6. Pinned Actions and Audited Workflow Files

Every external action referenced by `uses:` in `.github/workflows/` is pinned to a full commit SHA with a `# vMAJOR.MINOR.PATCH` comment (repository baseline item 11; a same-repository reference such as `uses: ./.github/workflows/docfx.yaml` needs no pin — it runs at the calling commit); Dependabot's `github-actions` ecosystem moves the pins. `actions-audit.yaml` runs on every PR: `actionlint` (workflow YAML + embedded shell via shellcheck) is a hard gate, and `zizmor` uploads every finding to the Security tab and **fails the job on High-severity findings**. The one deliberate pattern zizmor objects to — `protected-files.yaml`'s `pull_request_target` — is accepted with an inline `# zizmor: ignore[dangerous-triggers]` on the flagged key, never with a config file (`zizmor` only reads `.github/zizmor.yml`; a root `.zizmor.yml` is silently ignored). Because any such change touches a workflow file, it also trips the protected-files guard and is reviewed by a maintainer.

## Attack Scenarios Prevented

### Scenario 1: Malicious Workflow Modification
**Attack**: PR modifies `.github/workflows/pr.yaml` to disable security checks
**Prevention**: `pull_request_target` ensures workflow runs from main branch
**Status**: ✅ Protected

### Scenario 2: Configuration File Tampering
**Attack**: PR modifies `.editorconfig` to disable security analyzers
**Prevention**: Configuration files are fetched from main branch after checkout
**Status**: ✅ Protected

### Scenario 3: Credential Theft
**Attack**: PR contains malicious code that tries to access GitHub credentials
**Prevention**: `persist-credentials: false` + minimal permissions
**Status**: ✅ Protected

### Scenario 4: Code Analysis Bypass
**Attack**: PR modifies `BannedSymbols.txt` or `.ruleset` to allow dangerous APIs
**Prevention**: These files are fetched from main branch after checkout
**Status**: ✅ Protected

## Validation

The following manual validation scenarios can be used when reviewing changes to the workflow security model:

1. **Configuration Fetch Validation**: Confirm that configuration files are fetched from the `main` branch during workflow execution
2. **Malicious Modification Validation**: Simulate a PR that modifies `.editorconfig` to disable analyzers and confirm the workflow replaces it with the trusted version from `main`

## Maintenance

### Making Changes to Protected Configuration Files

To update protected configuration files (`.editorconfig`, `BannedSymbols.txt`, etc.), follow this workflow:

1. **Create a PR with your configuration changes**
   - Make changes to the configuration file(s) in your PR branch
   - The PR workflow will still fetch and use the current main branch version for testing
   - This means your PR will be tested against the **existing** configuration standards

2. **Get your PR reviewed and merged to main**
   - Once merged, your configuration changes become the new "trusted" version on main
   - Future PRs will automatically use your updated configuration

3. **Why this works:**
   - Configuration changes are intentionally one commit behind during PR validation
   - This ensures you can't weaken security standards in the same PR that adds problematic code
   - After merge, the new standards apply to all subsequent PRs

**Example Workflow:**
```
PR #1: Update .editorconfig to add new rule
  ↓ (tested with old .editorconfig from main)
  ↓ (approved and merged)
  ↓
Main: Now has updated .editorconfig

PR #2: New feature
  ↓ (tested with updated .editorconfig from main)
  ↓ (builds/tests using new rules)
```

**Important Notes:**
- If you need to relax a security rule AND add code that violates the old rule in the same change, you'll need two PRs:
  1. First PR: Update the configuration file only
  2. Second PR: Add the code that requires the relaxed rules
- This is intentional security design to prevent simultaneous weakening of standards and addition of problematic code

### Adding New Protected Configuration Files

When adding new configuration files that control code quality or security:

1. Add the file to `protected-files.yaml` — the fixed-name `case` list for an exact name, or the `grep -iE` pattern for a wildcard.
2. Update the list in this document. It is the only copy: [CONTRIBUTING.md](../CONTRIBUTING.md)
   characterises the categories and links here rather than repeating the names.

## References

- [GitHub Actions Security Hardening](https://docs.github.com/en/actions/security-guides/security-hardening-for-github-actions)
- [Keeping your GitHub Actions secure](https://docs.github.com/en/actions/security-guides/security-hardening-for-github-actions#using-third-party-actions)
- [Understanding pull_request_target](https://securitylab.github.com/research/github-actions-preventing-pwn-requests/)
