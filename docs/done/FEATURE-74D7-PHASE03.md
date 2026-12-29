# FEATURE-74D7-PHASE03 — Sign-in card in Settings

## Summary

The Settings page has a new card, "Assistant sign-in", between "Assistant" and "Assistant file access".
It chooses the account the assistant is billed to (Anthropic API key or Claude subscription, saved at
once) and takes the API key: typed in a masked box, saved on request, never shown again, removable
after a confirmation. The Assistant card's status now follows the chosen sign-in and is checked again
by itself when the sign-in or the key changes.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantSignInSettingsViewModel.cs`,
  `src/Enigma.WorkTracker.Desktop/Views/Settings/AssistantSignInSettingsView.axaml`,
  `src/Enigma.WorkTracker.Desktop/Views/Settings/AssistantSignInSettingsView.axaml.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantSettingsViewModel.cs`,
  `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/SettingsSections.cs`,
  `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/SettingsPageViewModel.cs`,
  `src/Enigma.WorkTracker.Desktop/Views/Pages/SettingsPageView.axaml`,
  `src/Enigma.WorkTracker.Desktop/Views/Settings/AssistantSettingsView.axaml`,
  `src/Enigma.WorkTracker.Desktop/Composition/ServiceCollectionExtensions.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-74D7.md`

## Deviations & follow-ups

- A refused key is caught as `DomainValidationException` (the type PHASE01 chose), shown as a warning.
- Added beyond the plan: under the subscription, a line says when an API key is still saved and
  unused, and how to remove it. The key box and its Remove button are hidden there, and outside
  Windows the key sits in `settings.json` as plain text.
- Added beyond the plan: the card tells a saved key that cannot be read on this system from a
  usable one ("A key is saved, but it cannot be read on this system. Enter it again.").
- The API-key description also says that Claude Code must be installed and need not be signed in.
- `SignedOutText` and `OtherLoginText` now point to the API key as the other way.
- **How the card was checked.** The Desktop project has no tests, and the build machine has no tool
  to drive a window, so the card was rendered off-screen by a throwaway program kept outside the
  repository (Avalonia.Headless with Skia, the application's own container over a temporary home).
  It walked the flow with the real services and saved a picture at each step. Seen: a fresh home
  selects "Anthropic API key" and says no key is saved; a value with a space is refused with a
  warning and nothing is saved; a saved key empties the box, enables Remove, and the Assistant card
  turns to "Ready: the assistant uses your Anthropic API key." by itself; choosing the subscription
  hides the key box and the Assistant card shows the subscription login; removing the key asks first,
  then the Assistant card says no key is saved.
- **Not checked on the real window:** keyboard order and the screen reader names of the new
  controls. Follow-up for a manual pass.
- Pre-existing, seen during the launch check: on Linux a `SIGTERM` stops the host ("Application is
  shutting down...") but the window stays open; the check ended the process with `SIGKILL`.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-74D7-PHASE01.md`.
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors, no `AVLN` line.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 906 total, 824 passed, 80 skipped, 2 failed, the
  baseline's two. No test was added: the new code is Desktop-only.
- Launch check: the Debug build started on a temporary `ENIGMA_WORKTRACKER_HOME`, still running
  after 9 s, no `[ERR]`, `[FTL]` or `[WRN]` line in its log.
- Off-screen render, final build: the five steps above, each with the expected texts; the saved
  `settings.json` held `"authentication": "ApiKey"` and a `plain:` key, then `null` after Remove.

## Documentation sweep

- Nothing edited. The README still describes the subscription as the only sign-in; its rewrite is
  PHASE04's own step.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How to look at the card with no window tools? | An off-screen render outside the repository | No screenshot of the user's desktop, no new project in the solution |
| The key section under the subscription? | Hidden, with a note when a key is still saved | The plan hides it; the note keeps a plain-text key from being forgotten |
| How does the card know a key is unreadable? | It reads only `Problem` from the current sign-in | No new member on the service; the key is not kept |
| When is the status checked again? | Whenever the sign-in or the saved key changes, queued if a check runs | A status shown for one sign-in says nothing of the other |
| Save with an empty box? | Disabled | The text box updates per keystroke, so the button follows the typing |
