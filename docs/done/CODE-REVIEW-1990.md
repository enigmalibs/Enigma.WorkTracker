# CODE-REVIEW-1990 — [Low] Pluralisation duplicated

## Summary

`Presentation/Quantity` writes every count of the Desktop project: `Of(3, "open task")` and
`List(…)` for "3 topics, 12 tasks and 1 follow-up". The nine sites of the finding use it and the texts are
the same.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Presentation/`: `Quantity.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Presentation/`: `QuantityTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-1990.md`;
  `src/Enigma.WorkTracker.Desktop/Presentation/`: `ExchangeText.cs`;
  `src/Enigma.WorkTracker.Desktop/Services/`: `WorkspaceEditor.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Exchange/`: `ExchangeNodeViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/`: `ProjectNodeViewModel.cs`, `TopicNodeViewModel.cs`,
  `TopicPaneViewModel.cs`, `TopicTasksViewModel.cs`, `TopicTimelineViewModel.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Presentation/`: `ExchangeTextTests.cs`

## Deviations & follow-ups

- The delete prompt and the exchange texts each had their own copy of the "a, b and c" join: `Quantity.List`
  replaces both.
- `is`/`are` and `exists`/`exist` stay where they are: they agree with a total, they are not nouns.
- The nouns are regular ("s"), which the helper says; none in use needs more.
- Core keeps `ReminderCalculator.Days` as its only one, as planned.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1283 total, 1175 passed, 108 skipped, 0 failed.
- `QuantityTests`: 0, 1 and 2, a noun of two words, and the lists; the ViewModels' tests of the texts are
  unchanged.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
