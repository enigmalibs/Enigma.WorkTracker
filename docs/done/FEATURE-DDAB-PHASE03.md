# FEATURE-DDAB-PHASE03 — Title bar buttons

## Summary

The right of the title bar has three buttons: switch to the other theme, About, and Settings. The theme's icon and
tooltip say what a click gives. A switch is the same as a choice on the Settings page: applied, saved, and shown there.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/ViewModels/TitleBarViewModel.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/`: `Fakes/RecordingTheme.cs`, `ViewModels/TitleBarViewModelTests.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/`: `Composition/ServiceCollectionExtensions.cs`,
  `Services/IThemeService.cs`, `Services/ThemeService.cs`, `ViewModels/MainWindowViewModel.cs`,
  `ViewModels/Settings/AppearanceSettingsViewModel.cs`, `Views/MainWindow.axaml`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/`: `ViewModels/Settings/AppearanceSettingsViewModelTests.cs`,
  `Views/ShellTests.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-DDAB.md`

## Deviations & follow-ups

- Fixed on the way: after a save of the theme that failed, going back to the previous theme was not applied. With a
  button that only goes back and forth, every second click would have done nothing.
- The three buttons are no tab stops, like the window's own: this is how the library makes them. The keyboard reaches
  all three on the Settings page.

## Build/test evidence

- Baseline: see `FEATURE-DDAB-PHASE01.md`.
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors, no `AVLN` line. One fix cycle: a test did not compile.
- Whole suite: 1345 total, 1237 passed, 108 skipped, 0 failed. 7 tests added: the switch from a light and from a dark
  system, the text after the system changed, About and Settings, the theme after a failed save, and in the real window
  a click on each button.
- Off-screen renders of the Dashboard and the About dialog, in Dark and Light.

## Documentation sweep

- Nothing stale: the README names the Settings page, which is still where it says.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The theme button's icon | The theme a click gives | It matches the tooltip, which says what happens | The theme on screen |
| How the button changes the theme | Through the Appearance section | One place applies and saves, and the Settings page is never out of step | A second save in the title bar |
