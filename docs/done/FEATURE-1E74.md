# FEATURE-1E74 — Release 2.0.0

## Summary

Enigma Work Tracker is set to **2.0.0** (`Directory.Build.props`). `RELEASENOTES.md` has a dated `2.0.0`
section on top, written from the `FEATURE-1AE3` completion records: import and export (the two buttons,
the tree and its rules, matching by id, the confirmation, the refusals, the plain JSON file), the
time-ordered ids, compatibility (no schema change, export format 1, why 2.0) and the dependencies held
back. The README's what's-new line names 2.0. The dependency check moved nothing. The runbook's
pre-flight (`docs/RELEASE.md` §1 and §5) ran in Release and is green.

Every phase of `FEATURE-1AE3` is `DONE`, so the notes describe all of it.

Nothing was merged into `develop` or `main`, tagged or pushed: those steps are the user's, listed below.

## Files/modules touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-1E74.md`

## Dependencies

`dotnet list package --outdated` (nuget.org reachable): no package moves.

| Package(s) | Current | Newest | Why held back |
|---|---|---|---|
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter | 12.1.4 | 12.1.6 (patch), 12.2.2 | A version-coupled set, moved only as one and on purpose |
| ModelContextProtocol.AspNetCore | 2.4.1 | 2.5.0 | Asks for .NET 11 `Microsoft.Extensions.*` assemblies (rejected at 1.0.0, 1.1.0 and 1.2.0) |
| Microsoft.Extensions.* (4), Microsoft.Data.Sqlite, Microsoft.Bcl.Cryptography, System.Security.Cryptography.ProtectedData | 10.0.16 | 11.0.1 | .NET 11 majors; the app targets .NET 10 |
| Npgsql | 10.0.4 | 11.0.0 | New major |
| Serilog.Extensions.Hosting | 10.0.0 | 11.0.1 | New major |

`--highest-patch` lists only the Avalonia set; `--highest-minor` the Avalonia set and
ModelContextProtocol.AspNetCore. `--vulnerable --include-transitive`: no vulnerable package in any
project. No package moved, so the 1.0.0 licence audit (`docs/done/FEATURE-50BD-PHASE01.md`) still holds.

## Deviations & follow-ups

- **No release was ever tagged, and `main` still holds only its first two commits.** `develop` carries
  1.0.0 (`b18244a`), 1.1.0 (`7445770`) and 1.2.0 (`e1a691c`), each the merge of its run. The commands
  below tag those three first, so every release gets its tag.
- Follow-up, unchanged since 1.0.0: move the Avalonia set (now 12.1.6 / 12.2.2) as one change.
- The roadmap diff of this dev is one row; while the item was `IN PROGRESS` the whole table was
  re-padded for the wider status, and padded back at `DONE`.

## Build/test evidence

- Baseline: the run's, recorded in `docs/done/FEATURE-1AE3-PHASE01.md` (clean: 0 warnings, 0 failures).
- `dotnet build Enigma.WorkTracker.slnx -c Release`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx -c Release`: 837 total, 761 passed, 76 skipped,
  0 failed.
- `Enigma.WorkTracker.Core.dll` (Release) ProductVersion: `2.0.0+8cb33159…` (the run branch's tip).
- `packaging\windows\publish.ps1`: exit 0. The published `Enigma.WorkTracker.Desktop.exe` reports
  ProductVersion `2.0.0+8cb33159…`, FileVersion `2.0.0.0`, and passes the launch check with a temporary
  `ENIGMA_WORKTRACKER_HOME` holding sample data (2 projects, 3 topics, 4 tasks, 2 follow-ups): still
  running after 12 s; the Projects page shows Import and Export, both enabled; Settings › About shows
  "Version 2.0.0", "Build 8cb3315" (screenshot); no `[ERR]`, `[FTL]` or `[WRN]` line in its log.
- `git tag`: empty. Nothing pushed; `develop` (`048ec0f`) and `main` (`62d6907`) untouched.

## Documentation sweep

- `README.md`: the what's-new line now names 2.0 (the plan's step 4); the *Import and export* section
  came with `FEATURE-1AE3-PHASE06`. Nothing else made stale. `docs/RELEASE.md` still describes this
  release exactly.

## Commands left to the user

From the repository root, after reviewing the run branch:

```powershell
# 1.0.0, 1.1.0 and 1.2.0 were never tagged: tag each on the develop merge that carries it.
git tag 1.0.0 b18244a
git tag 1.1.0 7445770
git tag 1.2.0 e1a691c

git switch develop
git merge --no-ff feature/2026-12-18-feature-1ae3-feature-1e74
git switch main
git merge --no-ff develop
git tag 2.0.0

# The Windows installer (needs: dotnet tool install --global wix). It runs git clean -dxf first.
powershell -ExecutionPolicy Bypass -File packaging\windows\buildmsi.ps1
# -> artifacts\Enigma.WorkTracker.2.0.0.msi

git push origin develop main
git push origin 1.0.0 1.1.0 1.2.0 2.0.0
```

On a Linux machine, from a clone of `main`:

```bash
./packaging/linux/install.sh
```

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Take the Avalonia 12.1.6 patch? | No | The plan holds the coupled set back as one change; a patch of it is still a move of the set |
| Release-notes date | 2026-12-18, the date of the build | The plan's rule |
| Tag the three earlier releases? | Printed first, on their develop merges | None was ever tagged; a 2.0.0 tag alone would leave them unmarked |
| Data for the launch check | The sample home of the `FEATURE-1AE3` checks | Exercises the Projects page with both buttons enabled |
