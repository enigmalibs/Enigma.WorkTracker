# CODE-REVIEW-02AD — [Low] Hand-written backing field

## Summary

`ProjectsPageViewModel.ShowArchived` uses the `field` keyword like every other observable property. The load
reads the property instead of the field.

## Files/modules touched

- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-02AD.md`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `ProjectsPageViewModel.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`: `ProjectsPageViewModelTests.cs`

## Deviations & follow-ups

None.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1304 total, 1196 passed, 108 skipped, 0 failed.
- Test: a change loads the page once more, the same value does not.
- No `SetProperty(ref _…)` is left in Desktop.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
