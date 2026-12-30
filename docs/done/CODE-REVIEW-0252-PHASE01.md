# CODE-REVIEW-0252-PHASE01 — [Medium] One debounced reloader

## Summary

One class, `PageReloader`, owns the debounce, the one-load-at-a-time loop and the loading and error state.
The projects page and the topic page each give it their load; their own timers, flags and loops are gone.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `PageReloader.cs`, `PageReloaderFactory.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`: `PageReloaderTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-0252.md`;
  `src/Enigma.WorkTracker.Desktop/Composition/`: `ServiceCollectionExtensions.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `ProjectsPageViewModel.cs`, `TopicPageViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `ProjectsPageView.axaml`, `TopicPageView.axaml`,
  `TopicPageView.axaml.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`:
  `ProjectsPageViewModelTests.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/`:
  `ProjectReorderTests.cs`
- Deleted: `src/Enigma.WorkTracker.Desktop/Services/`: `PageShell.cs`

## Deviations & follow-ups

- `PageShell`, the record bundling the navigator and the feedback, is gone: the reloader now needs the
  feedback, not the pages.
- A failed storage read is still shown without being logged: `CODE-REVIEW-4290` adds it, in one place now.
- The timer is still Avalonia's: `CODE-REVIEW-AA03` replaces it.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1123 total, 1042 passed, 81 skipped, 0 failed.
- Added `PageReloaderTests`: requests during a load give one more load; a burst of changes is one load and
  none on a hidden page; a storage failure stays on the page until a load succeeds; an unexpected one is
  shown as a message and does not block the next load.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How does a page get its reloader? | From a factory that also follows the data changes | The load is a method of the page, so the container cannot supply it | A base class for the pages |
| How does a load say it found nothing? | It returns the text to show | The topic page has that case, and a text is already what the page shows | An exception for a normal outcome |
