# FEATURE-CD2D — Release 1.2.0

## Summary

Version **1.2.0** (x.y+1.z from 1.1.0) is set in `Directory.Build.props`. `RELEASENOTES.md` has a dated
1.2.0 section on top (the name Enigma Work Tracker, the About dialog, dependencies), and the README's
what's-new line names 1.2. The dependency check moved nothing: every newer version is a coupled set,
a new major, or a package that needs .NET 11. No package is vulnerable. The Release pre-flight of
`docs/RELEASE.md` §1 passed, including the publish and the launch of the published exe.

## Files/modules touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-CD2D.md`

## Dependencies

| Package(s) | Current | Newest | Why held back |
|---|---|---|---|
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter | 12.1.4 | 12.2.2 | A version-coupled set, moved only as one and on purpose |
| ModelContextProtocol.AspNetCore | 2.4.1 | 2.5.0 | Asks for .NET 11 `Microsoft.Extensions.*` assemblies (rejected at 1.0.0 and 1.1.0 for the same reason) |
| Microsoft.Extensions.*, Microsoft.Data.Sqlite, Microsoft.Bcl.Cryptography, System.Security.Cryptography.ProtectedData | 10.0.16 | 11.0.1 | .NET 11 majors |
| Npgsql | 10.0.4 | 11.0.0 | New major |
| Serilog.Extensions.Hosting | 10.0.0 | 11.0.1 | New major |

`--highest-minor` lists only the Avalonia set and ModelContextProtocol.AspNetCore: there was no
non-coupled patch or minor to take. `--vulnerable --include-transitive`: no vulnerable package in any
project.

## Deviations & follow-ups

- None from the plan.
- Follow-up, unchanged since 1.0.0: move the Avalonia set to 12.2.x as one change.
- Follow-ups from FEATURE-B59D-PHASE02, for Enigma.Avalonia.Desktop: `ContentDialog` should move focus
  into itself on open, keep Tab inside and give focus back on close (today Escape works only once
  focus is inside a dialog); `NavigationItem` exposes no UI Automation name.
- No tag exists yet: neither 1.0.0 nor 1.1.0 was tagged, and `main` has not received `develop`. The
  commands below catch up.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Tag the two earlier releases too? | Printed first: `1.0.0` on `b18244a`, `1.1.0` on `7445770` (the develop commits that carry each version) | Neither was tagged; a 1.2.0 tag alone would leave both unmarked |
| Launch check | The About-dialog UI Automation check on the published exe | It covers the launch and also shows the version the user sees (1.2.0 and the build) |

## Build/test evidence

- Baseline: the run's, recorded in `docs/done/FEATURE-B59D-PHASE01.md`.
- `dotnet build Enigma.WorkTracker.slnx -c Release --no-incremental`: 0 warnings / 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx -c Release`: 731 total, 655 passed, 76 skipped
  (database servers, Claude Code and browser tests not turned on), 0 failed.
- `Enigma.WorkTracker.Core.dll` ProductVersion: `1.2.0+ff0f5ba248a32de29ef9ff0e62c2dce1d4b6df31`.
- `packaging\windows\publish.ps1`: exit 0. The published `Enigma.WorkTracker.Desktop.exe` reports
  ProductVersion `1.2.0+ff0f5ba…`, FileDescription and ProductName "Enigma Work Tracker".
- Launch check (temporary `ENIGMA_WORKTRACKER_HOME`): running after 8 s with the title "Enigma Work
  Tracker". Settings › About shows "1.2.0", "ff0f5ba" and the copyright; Escape (focus inside) and
  Close each close the dialog. No `[ERR]`/`[FTL]` line in the log.
- Documentation sweep: the README callout and the release notes are this dev's own edits; nothing else
  is stale.

## Left to the user

Nothing below was run: no tag, no merge into `develop` or `main`, no push, no MSI build.

```powershell
# The two earlier releases were never tagged: tag them on the develop commits that carry them.
git tag 1.0.0 b18244a
git tag 1.1.0 7445770

git switch develop
git merge --no-ff feature/2026-12-18-display-name-about-release
git switch main
git merge --no-ff develop
git tag 1.2.0

# The Windows installer (needs: dotnet tool install --global wix). It runs git clean -dxf first.
powershell -ExecutionPolicy Bypass -File packaging\windows\buildmsi.ps1
# -> artifacts\Enigma.WorkTracker.1.2.0.msi

git push origin develop main
git push origin 1.0.0 1.1.0 1.2.0
```

On a Linux machine, from a clone of `main`:

```bash
./packaging/linux/install.sh
```
