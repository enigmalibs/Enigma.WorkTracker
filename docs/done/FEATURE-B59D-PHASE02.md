# FEATURE-B59D-PHASE02 — About dialog

## Summary

An About dialog built like Enigma.GitClient's. The Settings page now ends with an **About** card whose
"About Enigma Work Tracker" button opens it. The dialog shows the 96 px application icon, "Enigma Work
Tracker", `Version X.Y.Z`, a quieter selectable `Build <sha>` line (only when the build recorded a
revision) and the copyright (only when the assembly carries one), with a single Close button.

`Core/Diagnostics/ProductVersion` (GitClient's parser) splits the informational version into the
version and a 7-character SHA, falling back to the assembly version and then `0.0.0`.
`ProductInformation` gains `Version`, `BuildSha` and `Copyright`, read once from the Core assembly.
`AboutViewModel`, `AboutView` and `IAboutDialogService` / `AboutDialogService` (over
`IContentDialogService`: no title, no icon, `Close` only) follow GitClient's shape.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Diagnostics/ProductVersion.cs`
- Created: `src/Enigma.WorkTracker.Desktop/Assets/app-256.png` (copy of `packaging/linux/icons/enigma-work-tracker-256.png`)
- Created: `src/Enigma.WorkTracker.Desktop/ViewModels/Dialogs/AboutViewModel.cs`
- Created: `src/Enigma.WorkTracker.Desktop/Views/Dialogs/AboutView.axaml`, `AboutView.axaml.cs`
- Created: `src/Enigma.WorkTracker.Desktop/Services/IAboutDialogService.cs`, `AboutDialogService.cs`
- Created: `tests/Enigma.WorkTracker.Core.UnitTests/Diagnostics/ProductVersionTests.cs`
- Modified: `src/Enigma.WorkTracker.Core/Diagnostics/ProductInformation.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/Composition/ServiceCollectionExtensions.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/SettingsPageViewModel.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/Views/Pages/SettingsPageView.axaml`
- Modified: `tests/Enigma.WorkTracker.Core.UnitTests/Diagnostics/ProductInformationTests.cs`
- Modified: `docs/RELEASE.md`, `docs/roadmap.md`, `docs/plan/FEATURE-B59D.md`

## Deviations & follow-ups

- **Escape** closes the dialog only once focus is inside it (after a click in the dialog, or on its
  Close button). Enigma.Avalonia.Desktop 1.3.0's `ContentDialog` handles Escape in its own `OnKeyDown`
  but neither moves focus into the dialog when it opens nor keeps Tab inside it. With focus left on the
  About button, Escape and Tab go to the page behind the scrim. Every dialog of the app behaves this way
  (the storage restart confirmation too), and so does GitClient's About. Follow-up for
  Enigma.Avalonia.Desktop: move focus into `ContentDialog` on open, keep Tab inside it, and give focus
  back on close. The plan's "Escape closes it" holds with focus inside the dialog.
- The navigation rail's items expose no UI Automation name (screen readers announce the class name).
  This is library behaviour, not changed here. Follow-up for `NavigationItem` in
  Enigma.Avalonia.Desktop.
- The image carries the product name as its automation name, a small addition to GitClient's view.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Interface and implementation | Two files, `IAboutDialogService.cs` and `AboutDialogService.cs` | WorkTracker's convention (`IUserFeedback` / `UserFeedback`); GitClient keeps both in one file |
| Constructor guards and `ConfigureAwait` | None, as in WorkTracker's other services | House style of this codebase over GitClient's |
| Fix the dialog's focus in the app | No: recorded as a library follow-up | A per-dialog workaround would leave every other dialog inconsistent; the fix belongs in `ContentDialog` |

## Build/test evidence

- Baseline: the run's, recorded in `docs/done/FEATURE-B59D-PHASE01.md` (0 warnings; 714 tests, 638
  passed, 76 skipped, 0 failed).
- This dev: `dotnet build Enigma.WorkTracker.slnx --no-incremental` 0 warnings / 0 errors (no AVLN
  warning); `dotnet test --solution Enigma.WorkTracker.slnx` 731 total, 655 passed, 76 skipped, 0
  failed. New: `ProductVersionTests` (11 cases: split, SHA shortening, fallbacks, `Unknown`) and
  `ProductInformationTests` +3 (version without `+` equal to the assembly's, short SHA, stamped
  copyright).
- UI check, UI Automation on the Debug exe with a temporary `ENIGMA_WORKTRACKER_HOME`: Settings › About
  button found (a focusable `Button`, name "About Enigma Work Tracker"). Invoking it shows "Enigma Work
  Tracker", "Version", "1.1.0", "Build", "8b054fc" and "Copyright © 2026 EnigmaLibs". Escape with focus
  on Close closes it; reopening and invoking Close closes it. Screenshot checked: centred icon, name,
  version, quieter build line, copyright, one Close button. The log has no error.
- Documentation sweep: `docs/RELEASE.md` §1 said "The application has no About dialog"; it now points
  to Settings › About as well.
