# CODE-REVIEW-948A-PHASE03 — Headless load test of the views

## Summary

Every view of the application is loaded by a test, in the real main window over the real container and a
temporary home, without a screen. A test fails when a view does not show its data, when a binding logs an
error, or when the markup asks for a resource key that does not exist.

## Files/modules touched

- Created, under `tests/Enigma.WorkTracker.Desktop.UnitTests/`: `Headless/HeadlessSession.cs`,
  `Headless/HeadlessShell.cs`, `Views/ViewLoadTests.cs`, `Views/ResourceKeyTests.cs`
- Modified: `Directory.Packages.props` (`Avalonia.Headless`), the Desktop test project file,
  `docs/roadmap.md`, `docs/plan/CODE-REVIEW-948A.md`

## Deviations & follow-ups

- Views are loaded through the application's own navigation and dialogs, not one by one: the test then
  covers how each view gets its ViewModel too. Only Claude Code is replaced.
- Added beyond the plan: `ResourceKeyTests`. A missing resource key raises nothing at run time, which the
  load tests alone did not show; both kinds of key were broken on purpose to check it.
- Added beyond the plan: a test that lists the views no test loads.
- A wrong binding path is already a build error (compiled bindings), so it needs no test.
- `Avalonia.Headless` has to follow the version of the Avalonia set at each upgrade.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1088 total, 1005 passed, 81 skipped, the baseline's
  2 failed. 14 tests added; together they take about 1.5 s.
- Tried by hand and restored: a wrong `DynamicResource` key in the dashboard and a wrong
  `StaticResource` key in the reminder settings each make `ResourceKeyTests` fail.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| `Avalonia.Headless.XUnit`? | No, its session used directly | The package is built for xunit.v3 3.x; this solution is on 4.x | An older xunit |
| Real or faked drawing? | Avalonia's headless drawing | No native library needed on a build server | Skia |
