# CODE-REVIEW-B113 — [Low] Raw exception text shown

## Summary

The four exceptions the application words itself derive from `ReportedException`. `FailureText` shows their
message, "the item no longer exists" for an unknown id, and "The application's log has the details." for
anything else. `IUserFeedback.Error(headline, exception, advice)` applies it, and every call site passes a
headline only.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Diagnostics/`: `ReportedException.cs`;
  `src/Enigma.WorkTracker.Desktop/Presentation/`: `FailureText.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Presentation/`: `FailureTextTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-B113.md`;
  `src/Enigma.WorkTracker.Assistant/Mcp/`: `WorkTrackerMcpTools.cs`;
  `src/Enigma.WorkTracker.Assistant/Tools/`: `AssistantToolException.cs`;
  `src/Enigma.WorkTracker.Core/Domain/`: `DomainValidationException.cs`;
  `src/Enigma.WorkTracker.Core/Exchange/`: `ExchangeFileException.cs`;
  `src/Enigma.WorkTracker.Core/Settings/`: `JsonAppSettingsStore.cs`;
  `src/Enigma.WorkTracker.Core/Storage/`: `StorageException.cs`;
  `src/Enigma.WorkTracker.Desktop/Navigation/`: `PageNavigator.cs`;
  `src/Enigma.WorkTracker.Desktop/Services/`: `AppRestarter.cs`, `IUserFeedback.cs`, `StartupService.cs`,
  `TaskExtensions.cs`, `UserFeedback.cs`, `WorkspaceEditor.cs`, `WorkspaceExchanger.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/`: `AssistantTurnRunner.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `DashboardPageViewModel.cs`, `EditorPageViewModel.cs`,
  `PageReloader.cs`; `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/`: `TopicTasksViewModel.cs`,
  `TopicTimelineViewModel.cs`; `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/`:
  `AssistantFileAccessSettingsViewModel.cs`, `AssistantSettingsViewModel.cs`,
  `AssistantSignInSettingsViewModel.cs`, `StorageSettingsViewModel.cs`;
  `tests/Enigma.WorkTracker.Assistant.UnitTests/Mcp/`: `WorkTrackerMcpServerTests.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Settings/`: `JsonAppSettingsStoreTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`: `RecordingFeedback.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/`: `TaskExtensionsTests.cs`, `UserFeedbackTests.cs`,
  `WorkspaceExchangerTests.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Assistant/`:
  `AssistantTurnRunnerTests.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`:
  `PageReloaderTests.cs`, `ProjectsPageViewModelTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Settings/`: `StorageSettingsViewModelTests.cs`

## Deviations & follow-ups

- A base class instead of a list of types: an exception added later is shown or not by what it derives from.
- A settings file that cannot be written now gives a `StorageException`: the reason ("no space left") is worth
  showing, and the raw `IOException` would have been hidden.
- An unknown id used to show the id itself ("No task has the id …").
- What the assistant's tools return is stricter than the plan: it leaves the computer, so a `StorageException`
  that carries a provider's or the system's message is not passed on either. The user still sees that message in
  the application, as decided.
- Two messages keep a system text on purpose, in catch blocks that name the types: the path the assistant gave
  that is not valid, and the reason Claude Code could not be started, in the settings.
- "Navigation failed" now reads "The page could not be opened".

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1296 total, 1188 passed, 108 skipped, 0 failed.
- `FailureTextTests`: the four types, an unknown id, two foreign exceptions, and the advice.
- `JsonAppSettingsStoreTests`: a save that fails says so and keeps the settings in memory. The MCP server test
  checks that the path of the broken data folder is not returned.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What of the advice in a hidden message? | An `advice` parameter: "Start it again by hand." | The user needs it whatever the reason was | Losing it |
