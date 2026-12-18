# FEATURE-50BD-PHASE03 — Release runbook and pre-flight

## Summary

`docs/RELEASE.md` is this repository's release runbook, from Enigma.GitClient's: pre-release checks
(version, notes, what's-new line, Release build and tests, the version read off the build, since the
application has no About dialog), the merges into `develop` then `main`, the bare `X.Y.Z` tag, the push
once a remote exists, publishing, installing (MSI on Windows, `install.sh` on Linux) and the
post-release checks, plus the Windows installer's identity (its upgrade code). The release pre-flight
it names was run in Release and is green. The README's `docs/` row names the runbook.

Nothing was merged, tagged or pushed: those steps are the user's, listed below.

## Files/modules touched

- Created: `docs/RELEASE.md`
- Modified: `README.md`, `docs/roadmap.md`, `docs/plan/FEATURE-50BD.md`

## Deviations & follow-ups

- The MSI was not built here (`buildmsi.ps1` runs `git clean -dxf`, and needs the WiX CLI): building
  and installing it is the first step left to the user.
- No test pins the MSI upgrade code (GitClient's `WindowsInstallerIdentityTests` lives in a Desktop
  test project this repository does not have); the runbook records the code instead.

## Build/test evidence

Baseline: see `docs/done/FEATURE-86D5-PHASE01.md` (0 warnings; 707 tests, 631 passed, 76 skipped).

- `dotnet build Enigma.WorkTracker.slnx -c Release`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx -c Release`: 710 total, 634 passed, 76 skipped,
  0 failed.
- `packaging\windows\publish.ps1`: exit 0. The published `Enigma.WorkTracker.Desktop.exe` reports
  ProductVersion `1.0.0+ae88646…`, FileVersion `1.0.0.0`, and passes the launch check (running after
  8 s with a temporary `ENIGMA_WORKTRACKER_HOME`, no `Error` or `Fatal` entry).
- `docs/RELEASE.md` names no `dotnet pack` or `nuget push` command (it says why there is none).
- `git tag`: empty. Nothing pushed (the repository has no remote).

## Documentation sweep

- `README.md`, **Project layout**: the `docs/` row names `docs/RELEASE.md`.

## Commands left to the user

From the repository root, after reviewing the run branch:

```powershell
git switch develop
git merge --no-ff feature/2026-12-18-cards-packaging-release
git switch main
git merge --no-ff develop
git tag 1.0.0

# The Windows installer (needs: dotnet tool install --global wix). It runs git clean -dxf first.
powershell -ExecutionPolicy Bypass -File packaging\windows\buildmsi.ps1
# -> artifacts\Enigma.WorkTracker.1.0.0.msi
```

On a Linux machine, from a clone of `main`:

```bash
./packaging/linux/install.sh
```

Once a remote exists: `git push origin develop main` and `git push origin 1.0.0`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How to read the version without an About dialog | `FileVersionInfo.ProductVersion` (or `strings`) on the build | Gives `X.Y.Z+<sha>`, the commit the build was cut from |
| Push step | Kept, "once the repository has a remote" | There is no remote today; the runbook is reusable |
