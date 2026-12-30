# CODE-REVIEW-C88B — [Low] Lists rebuilt on each reload

## Summary

A reload of the projects page or of the dashboard changes the bound collections in place, by id: a row that
stays is updated, the others are added, removed or moved. A reload of unchanged data raises no event. The helper
is `ObservableCollectionExtensions.BringTo`.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/ViewModels/`: `ObservableCollectionExtensions.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/`: `ObservableCollectionExtensionsTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-C88B.md`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Dashboard/`: `ReminderGroupViewModel.cs`,
  `ReminderItemViewModel.cs`; `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`:
  `DashboardPageViewModel.cs`, `ProjectsPageViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/`: `ProjectNodeViewModel.cs`, `TopicNodeViewModel.cs`,
  `WorkspaceNodeViewModel.cs`; `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `ProjectsPageView.axaml.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`: `DashboardPageViewModelTests.cs`,
  `ProjectsPageViewModelTests.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/`:
  `ProjectReorderTests.cs`

## Deviations & follow-ups

- An item moved down the list is one move, not one for each row it passed.
- A drag used to end on every reload, because the rows were rebuilt. It now ends when the rows of its own list
  come, go or move, and goes on when only a text or a count changed.
- The choices of the three filters are handled the same way.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1318 total, 1210 passed, 108 skipped, 0 failed.
- Tests: one event per change, 2 000 random pairs of lists, no event for unchanged data on both pages, a renamed
  topic that keeps its card and the focus, and a drag with a change under it.
- Off-screen renders: 50 of 52 are the same as before. The dashboard with a filter that matches nothing differs in
  2 pixels (dark) and 3 pixels (light), by at most 2 levels of 255. It cannot be seen; the cause was not looked for.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
