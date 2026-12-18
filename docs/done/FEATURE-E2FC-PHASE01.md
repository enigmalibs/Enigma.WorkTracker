# FEATURE-E2FC-PHASE01 — Topic page and navigation

## Summary

- **A topic has its own page.** `TopicPageView` / `TopicPageViewModel` are a page of the navigation
  service that the rail does not list.
  - The page shows the topic's title, counts, description, and the Tasks and Timeline tabs, moved
    unchanged from the Projects page.
  - It has a Back button (to the Projects page) and Refresh.
  - It reloads after a data change, debounced, only while it is visible.
  - A topic that no longer exists shows "This topic no longer exists." and the Back button; the page
    never navigates on its own.
- **`PageNavigator.OpenTopic`** now navigates to the topic page with the topic's id. The Dashboard's
  topic link therefore opens the topic page.
- **The Projects page keeps its tree.** A selected topic now shows its name, its two counts and an
  accent "Open" button, in place of the tabs.
- **The assistant's "Open in the app" context** is the topic of the topic page while that page is
  shown. The Projects page gives none.
- **The `Button.row-title` styles** moved to `Styles/AppStyles.axaml`.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicLocation.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TopicPageViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml(.cs)`

Modified:
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicPaneViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml(.cs)`
- `src/Enigma.WorkTracker.Desktop/Navigation/PageNavigator.cs`, `Navigation/IPageNavigator.cs`
- `src/Enigma.WorkTracker.Desktop/Composition/ServiceCollectionExtensions.cs`
- `src/Enigma.WorkTracker.Desktop/Services/AssistantAppContext.cs`
- `src/Enigma.WorkTracker.Desktop/Styles/AppStyles.axaml`
- `README.md` (section Assistant)
- `docs/roadmap.md`, `docs/plan/FEATURE-E2FC.md`

## Deviations & follow-ups

- **`Grid.Row="3"` was dropped from the moved `TabControl`.** It sat in a `DockPanel`, where the
  attached property means nothing. The control is otherwise unchanged.
- **Opening an archived topic from the Dashboard** no longer turns "Show archived" on, since the
  Projects tree is not involved any more. The topic page shows archived topics like any other.
- **The topic page was not opened** by the launch check, which cannot drive the UI. The new page's
  dependencies (`IWorkspaceService`, `IDataChangeNotifier`, `IPageNavigator`, `TopicPaneViewModel`)
  are registered. Follow-up: open a topic once by hand.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Body of one load of the topic page | A separate `LoadOnceAsync`, called from the copied loop | Keeps the copied one-load-at-a-time loop identical to `ProjectsPageViewModel`'s |
| Layout of the two captions of a selected topic | A horizontal `StackPanel`, 16 px apart, below the header | The same spacing as the counts of the project's topic list |

## Build/test evidence

Baseline: see `docs/done/FEATURE-E378.md` (clean, strict rule).

Green on the first run, with no fix cycle:
- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 661, succeeded 588, failed 0, skipped 73.
- **Launch check:** the app was still running after 8 s. The newest log has 0 `[ERR]`/`[FTL]` lines.
- **Searches in `src/`:**
  - `SelectTopicAsync`: no match.
  - whole word `TopicPane`: no match.
  - `TabControl`: in `TopicPageView.axaml` (and the unrelated follow-up editor), not in
    `ProjectsPageView.axaml`.
- **By inspection:**
  - `TopicPageViewModel` has four constructor parameters.
  - Its `Changed` handler posts to `Dispatcher.UIThread`.
  - Only `BackCommand` uses the navigator.
  - `PageNavigator.OpenTopic` no longer calls `NavigateTo(AppPage.Projects)`.
- **§7 sweep:** `README.md` Assistant section updated, as the plan's step 10 says. No other README
  text describes the tree or the tabs.
