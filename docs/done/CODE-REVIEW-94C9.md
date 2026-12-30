# CODE-REVIEW-94C9 — [Low] Settings saved per keystroke

## Summary

Typing a path or a number in the settings writes `settings.json` once. The path is saved when its box is left or
Enter is pressed, a number 800 ms after the last key. Choices in a list are still saved at once.

## Files/modules touched

- Created: `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Settings/`:
  `AssistantSettingsViewModelTests.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/`:
  `TypedSettingsTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-94C9.md`; `src/Enigma.WorkTracker.Desktop/`:
  `App.axaml.cs`; `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `SettingsPageViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/`: `AssistantSettingsViewModel.cs`,
  `ISettingsSection.cs`, `ReminderSettingsViewModel.cs`; `src/Enigma.WorkTracker.Desktop/Views/Settings/`:
  `AssistantSettingsView.axaml`, `AssistantSettingsView.axaml.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Settings/`: `ReminderSettingsViewModelTests.cs`

## Deviations & follow-ups

- The path is saved by a command that the view calls, instead of a binding that updates on lost focus: what is
  typed is then known to the view model, which can save it when the page is left or the application ends.
- `ISettingsSection.CommitAsync` saves what a card still holds. The page calls it when it is left, one card after
  the other, since each save writes the whole settings. `App` calls it on exit.
- Browse and Auto-detect wait for the save before they check Claude Code; the check could read the old path.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1326 total, 1218 passed, 108 skipped, 0 failed.
- Tests: keys typed in the real box, then Enter, Tab or another page: one save. The pause with the manual clock.
- All 52 off-screen renders are the same as before.
- The save on exit is compiled, not run: the application itself was not started here.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
