# CODE-REVIEW-AA03-PHASE01 — [Medium] UI dispatcher and timer abstractions

## Summary

The ViewModels and services reach the UI thread through `IUiDispatcher`, and their timers run on the
injected `TimeProvider`. The debounce and the 15-minute refresh are tested without waiting.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Services/`: `IUiDispatcher.cs`, `MessageBar.cs`,
  `ReminderInvalidation.cs`, `UiDispatcher.cs`, `UiSettings.cs`, `UiTimer.cs`, `UiTimerFactory.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`: `ManualTimeProvider.cs`, `QueuedDispatcher.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/`: `ReminderInvalidationTests.cs`,
  `UiSettingsTests.cs`, `UiTimerTests.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`:
  `PageReloaderFactoryTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-AA03.md`;
  `src/Enigma.WorkTracker.Desktop/Composition/`: `ServiceCollectionExtensions.cs`;
  `src/Enigma.WorkTracker.Desktop/Services/`: `ReminderFeed.cs`, `UserFeedback.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/`: `AssistantPanelViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `PageReloader.cs`, `PageReloaderFactory.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/`: `AssistantSettingsViewModel.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/`: `UserFeedbackTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`: `PageReloaderTests.cs`,
  `ProjectsPageViewModelTests.cs`

## Deviations & follow-ups

- `ReminderInvalidation` replaces the `ReminderFeedTriggers` record now, not in `CODE-REVIEW-5A54`: it owns
  both subscriptions and the refresh timer, which `ReminderFeed` had no room for.
- The debounce moved from `PageReloader` to its factory, which also listens to the data changes.
- `UiSettings` raises the settings changes on the UI thread for the two assistant ViewModels, and
  `MessageBar` shows messages from any thread for `UserFeedback`: neither gained a fifth dependency.
- `UnhandledExceptionHandler` still names Avalonia's dispatcher: it listens to that very event.
- The 15 minutes count from the start of the application, not from the Dashboard's first load.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1153 total, 1072 passed, 81 skipped, 0 failed.
- Added `UiTimerTests`, `ReminderInvalidationTests`, `UiSettingsTests` and `PageReloaderFactoryTests`, over
  `ManualTimeProvider` and `QueuedDispatcher`.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| May any thread start a `UiTimer`? | Yes, it locks | The assistant changes data from its own threads; the page then needs no post of its own | Posting each change to the UI thread first |
