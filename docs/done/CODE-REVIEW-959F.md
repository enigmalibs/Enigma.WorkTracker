# CODE-REVIEW-959F — [Medium] Services know page ViewModels

## Summary

The cycle from the navigator through the assistant panel and the topic page back to the navigator is gone.
The topic open in the application is a service of its own, the panel is opened through a launcher, and the
pages come from a factory, so nothing in `Services/` or `Navigation/` names a page's ViewModel.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Composition/`: `PageFactory.cs`;
  `src/Enigma.WorkTracker.Desktop/Navigation/`: `AssistantLauncher.cs`, `CurrentTopic.cs`,
  `IPageFactory.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/Composition/`: `PageFactoryTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/`: `AssistantAppContextTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-959F.md`;
  `src/Enigma.WorkTracker.Desktop/Composition/`: `ServiceCollectionExtensions.cs`;
  `src/Enigma.WorkTracker.Desktop/Navigation/`: `IPageNavigator.cs`, `PageNavigator.cs`;
  `src/Enigma.WorkTracker.Desktop/Services/`: `AssistantAppContext.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/`: `MainWindowViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `DashboardPageViewModel.cs`, `TopicPageViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicLocation.cs ->
  src/Enigma.WorkTracker.Desktop/Navigation/`: `TopicLocation.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`: `FakePageNavigator.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Headless/`: `HeadlessShell.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/`: `MainWindowViewModelTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`: `DashboardPageViewModelTests.cs`,
  `TopicPageViewModelTests.cs`

## Deviations & follow-ups

- The shell answers the launcher, not the panel: it already holds the panel, which has no room for a fifth
  dependency.
- The Dashboard calls the launcher itself; `IPageNavigator.OpenAssistant` is gone.
- `CurrentTopic` also finds the topic in the workspace, which the topic page did before.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1182 total, 1101 passed, 81 skipped, 0 failed.
- The headless tests build the container with `ValidateOnBuild` and `ValidateScopes`; `PageFactoryTests`
  makes every page from it.
- Added `AssistantAppContextTests`, and a test that the Dashboard's question opens the panel.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where does the class that needs `IServiceProvider` live? | `Composition/PageFactory` | Making a page at each navigation is composition; every other class gets its dependencies by constructor | Leaving the provider in the navigator |
