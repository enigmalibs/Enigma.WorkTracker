# CODE-REVIEW-81F1-PHASE02 — [Medium] Icon-and-label control

## Summary

`IconLabel` draws an icon and its label on one line; it replaces the 12 button contents typed out by hand and
the item of the two kind pickers. A button that holds one is read to the user as its label: before, those
without a name of their own were read as `Avalonia.Controls.StackPanel`.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Controls/`: `IconLabel.cs`;
  `src/Enigma.WorkTracker.Desktop/Styles/`: `IconLabel.axaml`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Controls/`: `IconLabelTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-81F1.md`; `src/Enigma.WorkTracker.Desktop/`:
  `App.axaml`; `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `DashboardPageView.axaml`,
  `FollowUpEditorPageView.axaml`, `ProjectsPageView.axaml`, `TaskEditorPageView.axaml`,
  `TopicPageView.axaml`; `src/Enigma.WorkTracker.Desktop/Views/Settings/`:
  `AssistantFileAccessSettingsView.axaml`

## Deviations & follow-ups

- Three explicit automation names that only repeated the label are gone (Import, Export, Ask the assistant).
- The chips of the assistant panel stay as they are: 14-pixel icons, several of them, and a smaller text.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1211 total, 1130 passed, 81 skipped, 0 failed.
- `IconLabelTests`: the names of the buttons of the projects page, as a screen reader gets them.
- 52 off-screen renders before and after: 46 identical; in the kind pickers of the editors (6 renders) a few
  single antialiasing pixels of the icons differ, by at most 32 of 255.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
