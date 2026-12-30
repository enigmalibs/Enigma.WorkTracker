# CODE-REVIEW-4290 — [Medium] Failed page load not logged

## Summary

A page that cannot load for a storage reason now logs the exception, inner exception included, as well as
showing its message. Both list pages get it from the shared reloader.

## Files/modules touched

- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-4290.md`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `PageReloader.cs`, `PageReloaderFactory.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`: `PageReloaderTests.cs`,
  `ProjectsPageViewModelTests.cs`

## Deviations & follow-ups

- The Dashboard needed no change: its failure goes through `IUserFeedback.Error`, which logs it.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1143 total, 1062 passed, 81 skipped, 0 failed.
- `PageReloaderTests` and `ProjectsPageViewModelTests` check that one `Error` entry holds the exception and
  that the page still shows its message.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
