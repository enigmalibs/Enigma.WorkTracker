# FEATURE-937D — Release 1.1.0

## Summary

Enigma.WorkTracker is set to **1.1.0** (`Directory.Build.props`), with a dated `1.1.0` section on top of
`RELEASENOTES.md` (the Dashboard's kind icons and the dropped startup warning of FEATURE-BAD1, and the
dependencies held back) and the README's what's-new line moved to 1.1. The dependency check moved
nothing. The runbook's pre-flight (`docs/RELEASE.md` §1 and §5) ran in Release and is green.

Nothing was merged into `develop` or `main`, tagged or pushed: those steps are the user's, listed below.

## Files/modules touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-937D.md`

## Dependencies

`dotnet list package --outdated` (nuget.org reachable): no package moves.

| Package(s) | Current | Newest | Why held back |
|---|---|---|---|
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter | 12.1.4 | 12.2.2 | A version-coupled set, moved only as one and on purpose |
| ModelContextProtocol.AspNetCore | 2.4.1 | 2.5.0 | Asks for .NET 11 `Microsoft.Extensions.*` assemblies (rejected for the same reason at 1.0.0) |
| Microsoft.Extensions.* (4), Microsoft.Data.Sqlite, System.Security.Cryptography.ProtectedData, Microsoft.Bcl.Cryptography | 10.0.16 | 11.0.1 | New major (.NET 11); the app targets .NET 10 |
| Npgsql | 10.0.4 | 11.0.0 | New major |
| Serilog.Extensions.Hosting | 10.0.0 | 11.0.1 | New major |

`--outdated --highest-minor` lists only the two minor candidates above. `--vulnerable
--include-transitive`: no vulnerable package in any project. No package moved, so the 1.0.0 licence
audit (`docs/done/FEATURE-50BD-PHASE01.md`) still holds.

## Deviations & follow-ups

- **1.0.0 was never tagged or merged into `main`.** `git tag` is empty and `main` holds only the first
  two commits, while `develop` has had 1.0.0 since `b18244a`. The commands below tag 1.0.0 on that
  commit first, so both releases get their tag.
- The repository now has a remote (`origin`, GitHub). The push step applies.
- Follow-up, unchanged since 1.0.0: move the Avalonia set to 12.2.x as one change.

## Build/test evidence

Baseline: see `docs/done/FEATURE-BAD1-PHASE01.md` (0 warnings; 710 total, 634 passed, 76 skipped).

- `dotnet build Enigma.WorkTracker.slnx -c Release`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx -c Release`: 714 total, 638 passed, 76 skipped,
  0 failed.
- `Enigma.WorkTracker.Core.dll` (Release) ProductVersion: `1.1.0+e43daafc…`.
- `packaging\windows\publish.ps1`: exit 0. The published `Enigma.WorkTracker.Desktop.exe` reports
  ProductVersion `1.1.0+e43daafc…`, FileVersion `1.1.0.0`, and passes the launch check: still running
  after 8 s with a temporary `ENIGMA_WORKTRACKER_HOME` holding five sample tasks, and no `Error` or
  `Fatal` entry in its log.
- `git tag`: empty. Nothing pushed; `develop` and `main` untouched.

## Documentation sweep

- `README.md`: the what's-new line now names 1.1 (the plan's step 4). Nothing else made stale.
  `docs/RELEASE.md` still describes this release exactly.

## Commands left to the user

From the repository root, after reviewing the run branch:

```powershell
# 1.0.0 was never tagged: tag it on the develop commit that carries it.
git tag 1.0.0 b18244a

git switch develop
git merge --no-ff feature/2026-12-18-dashboard-kind-icons-release
git switch main
git merge --no-ff develop
git tag 1.1.0

# The Windows installer (needs: dotnet tool install --global wix). It runs git clean -dxf first.
powershell -ExecutionPolicy Bypass -File packaging\windows\buildmsi.ps1
# -> artifacts\Enigma.WorkTracker.1.1.0.msi

git push origin develop main
git push origin 1.0.0 1.1.0
```

On a Linux machine, from a clone of `main`:

```bash
./packaging/linux/install.sh
```

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Tag 1.0.0 too? | Printed as the first command, on `b18244a` | The 1.0.0 tag was never created; a 1.1.0 tag alone would leave the first release unmarked |
| Data for the launch check | A copy of the sample tasks of FEATURE-BAD1 | Exercises the Dashboard list in the published build, not only an empty start |
