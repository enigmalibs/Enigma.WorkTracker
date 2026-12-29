# CODE-REVIEW-5A54-PHASE01 — [Medium] Reminder invalidation, exchange commands

## Summary

The projects page is split where its bundle hid two more dependencies: `WorkspaceNodeCommands` acts on the
projects and topics listed, `WorkspaceExchangeViewModel` holds the import and export buttons, and the page
keeps the list and its loads. `ProjectsPageActions` is gone.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/ViewModels/Exchange/`: `WorkspaceExchangeViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/`: `WorkspaceNodeCommands.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-5A54.md`;
  `src/Enigma.WorkTracker.Desktop/Composition/`: `ServiceCollectionExtensions.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `PageReloader.cs`, `ProjectsPageViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/`: `WorkspaceNodeViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `ProjectsPageView.axaml`, `ProjectsPageView.axaml.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`: `FakeWorkspaceEditor.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`: `PageReloaderTests.cs`,
  `ProjectsPageViewModelTests.cs`
- Deleted: `src/Enigma.WorkTracker.Desktop/Services/`: `ProjectsPageActions.cs`

## Deviations & follow-ups

- `ReminderFeedTriggers` was already replaced by `ReminderInvalidation` in `CODE-REVIEW-AA03-PHASE01`.
- The row commands moved as well, which the plan did not name: with the exchange commands alone taken out,
  the page would still have had five dependencies.
- After a change the commands raise an event and the page reloads by itself, so a reload that fails is now
  shown under the page's own headline.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1185 total, 1104 passed, 81 skipped, 0 failed.
- `ProjectsPageViewModelTests` covers the commands through their new owners, a new topic shown in its
  project, and an import that did or did not change the store.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
