# CODE-REVIEW-AA03-PHASE03 — [Medium] Tests of the page ViewModels

## Summary

The page ViewModels have unit tests over the real Core services: load, reload on a data change, commands
and error state. They need no window, except the main window's own.

## Files/modules touched

- Created: `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`: `FailingWorkspace.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/`: `MainWindowViewModelTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`: `DashboardPageViewModelTests.cs`,
  `TopicPageViewModelTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-AA03.md`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`: `ProjectsPageViewModelTests.cs`

## Deviations & follow-ups

- The settings page has no load and one command; its test comes with `CODE-REVIEW-5A54-PHASE02`, which
  rewrites its constructor.
- `MainWindowViewModel` is tested in the headless window: F5 goes to the page the navigation shows, which
  is a control.
- The two editor pages got their tests in `CODE-REVIEW-0252-PHASE03`.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1178 total, 1097 passed, 81 skipped, 0 failed.
- Added `DashboardPageViewModelTests` (6), `TopicPageViewModelTests` (5) and `MainWindowViewModelTests` (1);
  `ProjectsPageViewModelTests` gained 3.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
