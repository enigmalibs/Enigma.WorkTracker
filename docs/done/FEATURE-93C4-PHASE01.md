# FEATURE-93C4-PHASE01 — Enigma.Avalonia.Desktop 1.4.0

## Summary

Enigma.Avalonia.Desktop goes from 1.3.0 to 1.4.0. The library now focuses a dialog's default button when it
opens, so the application was adapted: a confirmation opens on **Cancel**, and the project and topic forms open
on their name box. One workaround for a defect the library fixed is gone.

## Files/modules touched

- Created: `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/TimelineCardTests.cs`
- Modified: `Directory.Packages.props`; `src/Enigma.WorkTracker.Desktop/`: `Services/UserFeedback.cs`,
  `Services/IUserFeedback.cs`, `Views/Projects/NamedEditorView.axaml`, `Views/Projects/NamedEditorView.axaml.cs`,
  `Views/Pages/TopicPageView.axaml`, `Views/Pages/TopicPageView.axaml.cs`, `Controls/WorkCard.cs`,
  `Styles/WorkCard.axaml`; `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/`: `UserFeedbackTests.cs`,
  `FormDialogServiceTests.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-93C4.md`

## Packages

| Package | Old | New | Licence |
|---|---|---|---|
| Enigma.Avalonia.Desktop | 1.3.0 | 1.4.0 | MIT, own |
| Enigma.Core, BouncyCastle.Cryptography (transitive) | 1.0.0, 2.6.2 | gone | — |

## Deviations & follow-ups

- **Not in the plan: `TopicPageView.OnTimelinePointerPressed` was removed.** It kept a right press from toggling
  a timeline card, which 1.4.0 does itself. A test now holds both halves: left toggles, right opens the menu.
- `WorkCard` stays: the library's card still runs its command on the press, which would open an item when a drag
  starts. Since 1.4.0 a card is disabled while its own command runs. `WorkCard` does not draw that state.
- The export and import dialogs open with their main button focused, as the library does by default: neither
  changes anything by surprise ("Update existing items" is a confirmation, so it opens on Cancel).

## Build/test evidence

- **Baseline of the run**, on the run branch at 8b21978, Debug: 0 warnings, 0 errors; 1329 tests, 1221 passed, 108
  skipped, 0 failed. The skips need a database server, Claude Code, a browser or Windows. A Release build of the
  same source: 0 warnings.
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors, no `AVLN` line.
- Whole suite, the five projects run side by side: 1334 total, 1226 passed, 108 skipped, 0 failed (5 new).
  The first run had one failure, in the new form test itself: it looked for the focus one level too high.
- With the default button put back to Primary in a copy, `AConfirmation_OpensOnCancel_…` fails.
- Off-screen renders, 1.3.0 against 1.4.0, 20 views in Dark and Light: only the two dialogs differ, by their focus.
  (The expanded settings differ by the random name of the temporary folder they show.)
- `--vulnerable --include-transitive`: no vulnerable package in the 8 projects.

## Documentation sweep

- Nothing stale: the README says nothing about the focus of dialogs.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The timeline's right-press workaround | Removed, with a test | Its comment had become false, and it repeated what the library does | Correct the comment and keep dead code |
| The library's new disabled look on `WorkCard` | Left out | Cards would only flash while their own command runs | Copy the 0.5 opacity |
