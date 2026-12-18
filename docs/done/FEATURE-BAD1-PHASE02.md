# FEATURE-BAD1-PHASE02 — No overdue InfoBar at startup

## Summary

The app no longer raises the "N overdue item(s) need your attention." warning in the InfoBar when the
Dashboard first loads: the Dashboard itself shows what is overdue (the red Overdue tile, the Critical
group). The first-load block in `DashboardPageViewModel.ReloadAsync` and the `_loadedOnce` flag that
guarded it are gone. The Overdue tile, its count and its red alert colour (`HasOverdue`) are unchanged.

## Files/modules touched

- Modified: `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/DashboardPageViewModel.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-BAD1.md`

## Deviations & follow-ups

- None. `IUserFeedback.Warning` stays: Settings › Storage still uses it.

## Build/test evidence

Baseline: see `docs/done/FEATURE-BAD1-PHASE01.md` (0 warnings; 710 total, 634 passed, 76 skipped).

- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 714 total, 638 passed, 76 skipped, 0 failed.
- `grep -rn "need.*your attention" src`: only the Dashboard's empty-state comment ("Nothing needs your
  attention") is left; no warning text.
- Checked in the running app (Debug build, temporary `ENIGMA_WORKTRACKER_HOME` with one overdue task,
  window captured 4 s after start, well inside the warning's former 8 s): no InfoBar shown; the Overdue
  tile reads 1 in red; the log holds no warning, error or fatal entry.

## Documentation sweep

Nothing made stale: neither the README nor the release notes mention the startup warning.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Keep `IUserFeedback.Warning`? | Yes | Still used by the storage settings |
