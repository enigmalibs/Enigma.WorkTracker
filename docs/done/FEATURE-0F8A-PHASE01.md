# FEATURE-0F8A-PHASE01 — Repo config & solution skeleton

## Summary

Created the buildable solution skeleton: the house root configuration copied from Enigma.Beacon,
`Enigma.WorkTracker.slnx` with the Core library and its xUnit v3 test project, and a single smoke test
so the test run is not empty (PHASE02 deletes it). Built by the `/bulk` run
`feature/2026-12-17-feature-0f8a-plus-6`.

## Files/modules touched

Created:
- `.gitignore`, `.gitattributes`, `.editorconfig`, `global.json`, `LICENSE.md`, `Directory.Packages.props` (copied unchanged)
- `Directory.Build.props`
- `RELEASENOTES.md` (empty)
- `Enigma.WorkTracker.slnx`
- `src/Enigma.WorkTracker.Core/Enigma.WorkTracker.Core.csproj`
- `tests/Enigma.WorkTracker.Core.UnitTests/Enigma.WorkTracker.Core.UnitTests.csproj`
- `tests/Enigma.WorkTracker.Core.UnitTests/SmokeTests.cs`

Modified: `docs/roadmap.md`, `docs/plan/FEATURE-0F8A.md` (status).

## Deviations & follow-ups

- `Directory.Build.props`: the `Version` comment in Beacon ended with "packaging/windows/buildmsi.ps1 reads
  it." That clause was dropped because this repository has no packaging folder; the rest is unchanged.
- `Directory.Packages.props` is copied unchanged, so it already lists the Desktop, storage and
  assistant packages that later phases reference. Central Package Management ignores unused entries.
- Line endings: the copied `.gitattributes` normalizes text to LF (`* text=auto eol=lf`) while the
  existing `docs/` files were committed with this machine's `core.autocrlf` conversion. Recommendation
  only: run `git add --renormalize .` once if whole-file churn appears in `docs/`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Keep the packaging reference in the `Version` comment? | Drop it | It names a script this repository does not have |

## Build/test evidence

Baseline (run-wide, taken on the run branch after the claim commit `ed8fddd`): no solution and no test
project existed, so there was nothing to build or test. Every dev of this run is therefore held to the
strict rule: 0 warnings, every test passing.

- SDK: .NET 10.0.405 (`global.json` pins 10.0.100 with `latestFeature` roll-forward).
- `dotnet build` at the root: Build succeeded, 0 warnings, 0 errors.
- `dotnet test` at the root: total 1, succeeded 1, failed 0, skipped 0.
- `git status --short`: only the files listed above (`bin/` and `obj/` are ignored).
- Search for "Beacon" outside `docs/`: no match.
