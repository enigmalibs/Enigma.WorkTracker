# FEATURE-50BD-PHASE02 — Version, release notes and README

## Summary

The solution's version is now **1.0.0** (`Directory.Build.props`, which every project takes). The empty
`RELEASENOTES.md` holds the first release's notes in Enigma.GitClient's style: a short introduction,
then one section per area (projects and topics, tasks and the timeline, the Dashboard, storage, the
assistant, look and installation), *Compatibility*, *Dependencies* and *Version*, written from the
README, the roadmap's delivered items and this run's changes. The README gained the what's-new line
after its introduction.

## Files/modules touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-50BD.md`

## Deviations & follow-ups

- No `CHANGELOG.md`: `RELEASENOTES.md` is the single release-notes source (house rule).
- The application is not a NuGet package: no `PackageReleaseNotes`, no pack step.
- Every claim of the notes was checked against the README and the code (19 kinds, 8 statuses, the
  shortcuts `Ctrl+Shift+A`, `Ctrl+S`, `Escape`, the themes System/Light/Dark, the dashboard's filters,
  macOS "untested" as in **Requirements**).

## Build/test evidence

Baseline: see `docs/done/FEATURE-86D5-PHASE01.md` (0 warnings; 707 tests, 631 passed, 76 skipped).

- `dotnet build Enigma.WorkTracker.slnx -c Release`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 710 total, 634 passed, 76 skipped, 0 failed.
- `[System.Diagnostics.FileVersionInfo]::GetVersionInfo` on the Release
  `Enigma.WorkTracker.Core.dll`: ProductVersion `1.0.0+849fc3d…`, FileVersion `1.0.0.0`.
- No source file mentions the old `0.1.0`.
- Launch check: running after 8 s, no `Error` or `Fatal` entry.

## Documentation sweep

- `README.md`: the what's-new line. The requirements, layout and packaging sections were already
  brought up to date by FEATURE-60B9; nothing else names a version.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Release date in the notes | 2026-12-18, the run's date | The tag is the user's; the notes can be re-dated if it lands later |
