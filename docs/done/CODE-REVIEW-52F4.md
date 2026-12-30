# CODE-REVIEW-52F4 — [Low] Desktop async without a token

## Summary

Every asynchronous member of a Desktop interface takes a token and passes it down. The dashboard, the
projects page and the topic page cancel their load when they are left; nothing is shown or logged for it.

## Files/modules touched

- Created: `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`: `WaitingWorkspace.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-52F4.md`; `src/Enigma.WorkTracker.Assistant/`:
  `ClaudeCliAssistantClient.cs`; `src/Enigma.WorkTracker.Assistant/Cli/`: `ProcessRunner.cs`;
  `src/Enigma.WorkTracker.Assistant/Tools/`: `HtmlToPdfConverter.cs`;
  `src/Enigma.WorkTracker.Core/Exchange/`: `WorkspaceExchangeService.cs`;
  `src/Enigma.WorkTracker.Core/Storage/Sql/`: `SchemaMigrator.cs`, `SqlWorkTrackerStore.cs`;
  `src/Enigma.WorkTracker.Desktop/Composition/`: `PageFactory.cs`;
  `src/Enigma.WorkTracker.Desktop/Navigation/`: `IPageFactory.cs`, `IPageNavigator.cs`, `PageNavigator.cs`;
  `src/Enigma.WorkTracker.Desktop/Services/`: `AboutDialogService.cs`, `FormDialogService.cs`,
  `IAboutDialogService.cs`, `IFormDialogService.cs`, `IPathPicker.cs`, `IUserFeedback.cs`,
  `IWorkspaceEditor.cs`, `IWorkspaceExchanger.cs`, `PathPicker.cs`, `UserFeedback.cs`, `WorkspaceEditor.cs`,
  `WorkspaceExchanger.cs`; `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `DashboardPageViewModel.cs`,
  `PageReloader.cs`, `PageReloaderFactory.cs`, `ProjectsPageViewModel.cs`, `TopicPageViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/`: `TopicPaneViewModel.cs`, `TopicTasksViewModel.cs`,
  `TopicTimelineViewModel.cs`; `tests/Enigma.WorkTracker.Assistant.UnitTests/Cli/`:
  `SystemProcessRunnerTests.cs`; `tests/Enigma.WorkTracker.Assistant.UnitTests/Fakes/`:
  `FakeProcessRunner.cs`; `tests/Enigma.WorkTracker.Core.UnitTests/Storage/Sql/`:
  `SqliteWorkTrackerStoreTests.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`:
  `FakeFormDialog.cs`, `FakePageNavigator.cs`, `FakePathPicker.cs`, `FakeWorkspaceEditor.cs`,
  `RecordingFeedback.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/`: `PathPickerTests.cs`,
  `WorkspaceExchangerTests.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`:
  `DashboardPageViewModelTests.cs`, `PageReloaderFactoryTests.cs`, `PageReloaderTests.cs`,
  `ProjectsPageViewModelTests.cs`, `TopicPageViewModelTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/`: `ViewLoadTests.cs`

## Deviations & follow-ups

- `PageReloader.Cancel` is called instead of each page owning a token source. A page opened again before its
  stopped load has ended is loaded again.
- A newer load of the dashboard stops the one before it: the last to end used to win.
- The library's dialogs and pickers take no token. There a cancellation keeps the window from opening, or a
  form from opening again, and does not close an open one; the interfaces say so.
- Some database providers report a cancelled command as a failure of the database. The SQL store turns that
  into a cancellation, else leaving a page could have shown an error.
- The errors of the PDF browser are read under its time limit: a child of it that kept the pipe open could have
  held the conversion for ever.
- `await using` in the exchange service now has its `ConfigureAwait(false)`, the last one missing in Core.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1303 total, 1195 passed, 108 skipped, 0 failed.
- Tests: leaving each of the three pages during a load, a page opened again too early, a cancelled command of
  the SQL store, and a child process whose errors never end.
- Not tried against a real SQL Server, PostgreSQL or MySQL: there is none here.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
