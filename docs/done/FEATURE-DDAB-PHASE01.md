# FEATURE-DDAB-PHASE01 — Enigma.Avalonia.Desktop 1.6.0

## Summary

Enigma.Avalonia.Desktop goes from 1.4.0 to 1.6.0. The navigation rail and the editors get the library's new look.
The editors' titles are now semi-bold, so the application's own labels above lists, pickers and boxes take the same
look: before, both were grey.

## Files/modules touched

- Modified: `Directory.Packages.props`; `src/Enigma.WorkTracker.Desktop/`: `Styles/AppStyles.axaml`,
  `Views/Pages/EditorHeaderView.axaml`, `Views/Pages/FollowUpEditorPageView.axaml`,
  `Views/Pages/TaskEditorPageView.axaml`, `Views/Projects/TopicEditorView.axaml`,
  `Views/Settings/AssistantSettingsView.axaml`, `Views/Settings/AssistantSignInSettingsView.axaml`,
  `Views/Settings/AssistantFileAccessSettingsView.axaml`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-DDAB.md`

## Packages

| Package | Old | New | Licence |
|---|---|---|---|
| Enigma.Avalonia.Desktop | 1.4.0 | 1.6.0 | MIT, own |

It brings the same dependencies as before.

## Deviations & follow-ups

- Not in the plan: the labels (`field-label`), for the reason above.
- The library's card did not change between 1.4.0 and 1.6.0, so `WorkCard` needs nothing.
- Seen on the way, in 1.4.0 too: the description box of the project and topic forms ignores its `MinLines`. It is
  taken up by `FEATURE-82CB`.

## Build/test evidence

- **Baseline of the run**, at e9e2852 (the run branch adds only the planning commit's documents to it), Debug: 0
  warnings, 0 errors; 1334 tests, 1226 passed, 108 skipped, 0 failed. The skips need a database server, Claude Code,
  a browser or Windows.
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors, no `AVLN` line.
- Whole suite, its projects run side by side and the Desktop's in parts: 1334 total, 1226 passed, 108 skipped, 0
  failed.
- Off-screen renders of 11 views, in Dark and Light, looked at on a sample against 1.4.0: the rail, the editors and
  the labels differ.

## Documentation sweep

- Nothing stale: the README does not describe the look of the rail or of the fields.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Labels beside the editors' new titles | The same look, as a style of the application | Grey and semi-bold labels side by side on one form looked like a mistake | Leaving them grey; restyling the library's titles |
