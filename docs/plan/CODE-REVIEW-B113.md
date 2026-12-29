# CODE-REVIEW-B113 — [Low] Raw exception text shown

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-b113-known-messages`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `EXC-03`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

The user reads the application's own words; a framework or provider message stays in the log.

## Finding

**Catch-all handlers show the raw `exception.Message` to the user**

**Locations**
- `src/Enigma.WorkTracker.Desktop/Navigation/PageNavigator.cs:148`
- `src/Enigma.WorkTracker.Desktop/Services/StartupService.cs:37`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/AssistantPanelViewModel.cs:359`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/DashboardPageViewModel.cs:171`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/DashboardPageViewModel.cs:306`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/FollowUpEditorPageViewModel.cs:97`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/FollowUpEditorPageViewModel.cs:156`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/FollowUpEditorPageViewModel.cs:178`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TaskEditorPageViewModel.cs:97`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TaskEditorPageViewModel.cs:156`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TaskEditorPageViewModel.cs:178`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicLayoutViewModel.cs:78`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AppearanceSettingsViewModel.cs:48`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantFileAccessSettingsViewModel.cs:121`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantFileAccessSettingsViewModel.cs:133`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantSettingsViewModel.cs:167`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantSettingsViewModel.cs:228`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantSignInSettingsViewModel.cs:138`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantSignInSettingsViewModel.cs:155`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantSignInSettingsViewModel.cs:177`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/ReminderSettingsViewModel.cs:66`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/StorageSettingsViewModel.cs:192`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/StorageSettingsViewModel.cs:215`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/StorageSettingsViewModel.cs:233`
- `src/Enigma.WorkTracker.Assistant/Mcp/WorkTrackerMcpTools.cs:348`

**Why it matters** — where the exception type is not known, its message — a provider's connection error with host and user, a file path, a framework text in English — is appended to the info bar as it is, or returned to the assistant. The exception does reach the log through `IUserFeedback.Error`, so the cost is wording and a little disclosure, not diagnosis. Applied the same way at every site: one finding.

**Recommended fix** — in `UserFeedback.Error`, append the message only for the app's own exception types (`StorageException`, `DomainValidationException`, `ExchangeFileException`, `AssistantToolException`) and a fixed "see the log" sentence otherwise; the call sites then pass the headline only.

**Rule** — review-standards `reference/exceptions.md` §UI command handlers; `reference/security.md` §Data at rest and in the UI.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `UserFeedback.Error(message, exception)` logs the exception and is the one place most sites go
  through.

## Steps

1. One function decides what may be shown: the message of the application's own exception types, a
   fixed sentence pointing to the log otherwise.
2. `UserFeedback.Error` appends it; the listed call sites pass a headline only.
   `WorkTrackerMcpTools` applies the same rule to what it returns to the assistant.
3. A `StorageException` carries a provider's message inside its own: check what it discloses and
   reword where it names a host or a user.
4. Tests for each known type and an unknown one.

## Acceptance criteria

- No listed site passes `exception.Message` to the user.
- The log still has the full exception.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- Translating messages.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Remove provider text from `StorageException`? | Keep it | It is what tells a user why a server refused them, and they typed that server's address | A generic sentence for every storage failure |
