# CODE-REVIEW-5A54-PHASE02 — [Medium] Settings sections as one collection

## Summary

The Settings page takes its sections as one collection, in the order they are registered, and draws each
through a data template. `SettingsSections` is gone; a new section needs a registration and a template.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/`: `ISettingsSection.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`: `SettingsPageViewModelTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-5A54.md`;
  `src/Enigma.WorkTracker.Desktop/Composition/`: `ServiceCollectionExtensions.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `SettingsPageViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/`: `AppearanceSettingsViewModel.cs`,
  `AssistantFileAccessSettingsViewModel.cs`, `AssistantSettingsViewModel.cs`,
  `AssistantSignInSettingsViewModel.cs`, `ReminderSettingsViewModel.cs`, `StorageSettingsViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `SettingsPageView.axaml`
- Deleted: `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/`: `SettingsSections.cs`

## Deviations & follow-ups

- The sections are registered under `ISettingsSection` only: nothing asked for one by its own type.
- The About card stays in the page: it is a link to a dialog, not a section with settings.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1187 total, 1106 passed, 81 skipped, 0 failed.
- `SettingsPageViewModelTests`: the order of the registrations, and in the real window every section drawn
  by its own view, from the top down. This is also the settings page test left out of `CODE-REVIEW-AA03`.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
