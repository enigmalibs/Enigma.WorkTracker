# CODE-REVIEW-C2F6 — [Medium] Long lists not virtualised

## Summary

The task list, the timeline and the chat build the items in view and half a view more on each side, instead
of every item. The dashboard and the projects page are unchanged: their drag gesture needs built rows.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Controls/`: `SteadyStackPanel.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Headless/`: `HeadlessCollection.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/`: `LongListTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-C2F6.md`;
  `src/Enigma.WorkTracker.Desktop/Styles/`: `AppStyles.axaml`;
  `src/Enigma.WorkTracker.Desktop/Views/Assistant/`: `AssistantPanelView.axaml`;
  `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `TopicPageView.axaml`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Composition/`: `PageFactoryTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Controls/`: `IconLabelTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Headless/`: `HeadlessSession.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Presentation/`: `IconGeometryConverterTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/`: `FormDialogServiceTests.cs`,
  `StartupServiceTests.cs`, `UnhandledExceptionHandlerTests.cs`, `UserFeedbackTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/`: `MainWindowViewModelTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`: `SettingsPageViewModelTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/`: `NodeMenuTests.cs`, `ProjectReorderTests.cs`,
  `ResourceKeyTests.cs`, `ViewLoadTests.cs`

## Deviations & follow-ups

- The plan asked for a plain `VirtualizingStackPanel`. With it, opening a card in the middle of a long
  timeline made that card jump out of view: the panel estimates anew where every item is when one changes
  height. `Controls/SteadyStackPanel` derives from it and puts the first item in view back where it was.
- The stacked split reads the lists' extents, which are now estimates for the items never shown: a long list
  gets the same share as before, since both are capped by the page.
- Fixed on the way, in the tests: the headless tests ran beside the others, and any of those that made an
  Avalonia object (a `CollectionViewSource`) while Avalonia was starting took its UI thread. One full run
  failed on it. They are now one collection that never runs in parallel (`HeadlessCollection`); a class
  that forgets it does not compile (xUnit1041).

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1276 total, 1168 passed, 108 skipped, 0 failed.
- `LongListTests`, with 500 tasks and 500 follow-ups: at most 60 cards built, the last follow-up can be
  reached, an opened card stays where it is, Tab goes through 40 cards in order, and the chat ends at its
  last line while an answer grows.
- Fix cycles: 1. The race was reproduced with a temporary stress test (failures in every run), which then
  passed 7 runs of 7; the Desktop suite passed 5 more runs in parallel.
- Off-screen renders of every page: 52 of 52 identical to the previous ones.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
