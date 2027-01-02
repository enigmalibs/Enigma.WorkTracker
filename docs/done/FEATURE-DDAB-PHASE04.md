# FEATURE-DDAB-PHASE04 — Shell settings section

## Summary

A *Shell* card on the Settings page, after *Theme*, chooses the side of the navigation bar, how its entries are drawn,
and whether the title bar shows the icon, the title and each of its three buttons. A change shows at once and is saved
in `settings.json`, under `shell`. A file of an earlier version reads as the defaults: on the left, small icons with
tooltips, everything in the title bar.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Settings/`: `ShellSettings.cs`, `NavigationBarSide.cs`, `NavigationBarStyle.cs`;
  `src/Enigma.WorkTracker.Desktop/`: `ViewModels/Settings/ShellSettingsViewModel.cs`,
  `Views/Settings/ShellSettingsView.axaml`, `Views/Settings/ShellSettingsView.axaml.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Settings/ShellSettingsViewModelTests.cs`
- Modified: `src/Enigma.WorkTracker.Core/Settings/`: `AppSettings.cs`, `JsonAppSettingsStore.cs`;
  `src/Enigma.WorkTracker.Desktop/`: `Composition/ServiceCollectionExtensions.cs`, `ViewModels/MainWindowViewModel.cs`,
  `Views/MainWindow.axaml`, `Views/MainWindow.axaml.cs`, `Views/Pages/SettingsPageView.axaml`;
  `tests/`: `JsonAppSettingsStoreTests.cs`, `SettingsPageViewModelTests.cs`, `ShellTests.cs`, `ViewLoadTests.cs`
- Modified: `README.md`, `docs/roadmap.md`, `docs/plan/FEATURE-DDAB.md`

## Deviations & follow-ups

- None against the plan.
- Like every other section, this one saves the whole settings with its own part changed. Two sections changed within
  the few milliseconds of a write could lose the first change; this was so before.

## Build/test evidence

- Baseline: see `FEATURE-DDAB-PHASE01.md`.
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors, no `AVLN` line. One fix cycle: the test that lists the
  sections of the page did not know the new one.
- Whole suite: 1356 total, 1248 passed, 108 skipped, 0 failed. 11 tests added: the settings file (round trip, a file
  without the section); the section (opening, each change, each side and style, a list without a selection, a failed
  save); the window on each of the four sides with the assistant open at the smallest width, and the title bar's content.
  The `null` section was added to an existing test.
- Off-screen renders, looked at: the section in Dark and Light, the left and top sides in Dark, the right and bottom
  sides in Light, over three of the four styles.

## Documentation sweep

- `README.md`: a paragraph on the window and its settings; the list of what `settings.json` holds.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| A hidden icon | Taken out of the title bar | Only hidden, it would leave its margin before the title | Hiding the picture |
| What the card says about hidden buttons | One line under the check boxes | Nobody should think that hiding a button removes the function | Nothing |
