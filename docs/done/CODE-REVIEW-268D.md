# CODE-REVIEW-268D — [High] Fire-and-forget loads hide errors

## Summary

Work started where nothing can await it (a property setter, a timer, a drop, the start) now goes through
`Task.Observe`: a failure is logged with its exception and shown, a cancellation is silent. No task is
discarded anywhere else in the Desktop project.

## Files/modules touched

- Created, under `src/Enigma.WorkTracker.Desktop/Services/`: `TaskExtensions.cs`, `PageShell.cs`
- Created, under `tests/Enigma.WorkTracker.Desktop.UnitTests/`: `Services/TaskExtensionsTests.cs`,
  `Services/UserFeedbackTests.cs`, `ViewModels/Pages/ProjectsPageViewModelTests.cs`,
  `Fakes/FakePageNavigator.cs`, `Fakes/FakeWorkspaceEditor.cs`
- Modified, under `src/Enigma.WorkTracker.Desktop/`: `App.axaml.cs`, `Composition/ServiceCollectionExtensions.cs`,
  `Navigation/PageNavigator.cs`, `Services/UserFeedback.cs`, the Dashboard, Projects and Topic page
  ViewModels, `TopicLayoutViewModel.cs`, the five settings ViewModels that save at once,
  `Views/Pages/ProjectsPageView.axaml.cs`
- Modified: `docs/roadmap.md`, `docs/plan/CODE-REVIEW-268D.md`

## Deviations & follow-ups

- Beyond the six sites of the finding: the settings ViewModels and the topic layout discarded their save
  too, each around its own `try`/`catch`. They use the helper now, with the same texts.
- A failed navigation is shown by `IUserFeedback` like every other error: its title is "Error", and
  "Navigation failed" starts the message.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1101 total, 1018 passed, 81 skipped, the baseline's
  2 failed. 7 tests added.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How does the topic page get `IUserFeedback` within four dependencies? | `PageShell`, a record of the navigator and the feedback, for both list pages | Same pattern as `ProjectsPageActions` | A fifth constructor parameter |
| Where does a failure of the message itself go? | To the log only | Showing it is what has just failed | Discarding it |
