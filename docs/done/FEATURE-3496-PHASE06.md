# FEATURE-3496-PHASE06 — Assistant panel

## Summary

- **The assistant panel is back beside every page**, ported from Beacon:
  - the 44 px strip on the right, with the toggle and the busy dot;
  - the resizable panel: 420 px by default, 320 to 720, and the page keeps 480;
  - `Ctrl+Shift+A`.
- **The panel** comes from Beacon's ViewModels and view: chat, tool activity chips, question cards, the
  stop button, a new conversation, and the file access badge.
  - The empty state offers "What should I focus on today?", "Create a task: " and "Log a follow-up: ".
- **What the app shows goes with each message.**
  - `IAssistantAppContext` / `AssistantAppContext` describe the node selected on the Projects page, while
    that page is visible: `Open in the app: project "<name>" (id <id>)`, followed by
    ` › topic "<name>" (id <id>)` for a topic.
  - `ProjectsPageViewModel.IsActive` follows its `OnAppearingAsync` / `OnDisappearingAsync`.
  - `AssistantPanelViewModel` takes the context as its fourth constructor parameter and passes
    `Describe()` to `SendAsync`.
- **Opening the assistant from a page.** `IPageNavigator.OpenAssistant(string)` is restored. The
  Dashboard's "Ask the assistant" button (icon `Sparkle`) suggests "What should I focus on today?".
- **Tool labels.** `ToolActivityText` has a running and a finished label for each of the 23 tools.
- **Registration.** The Desktop project references the Assistant project, and `App` calls
  `AddWorkTrackerAssistant()`.

## Files/modules touched

All under `src/Enigma.WorkTracker.Desktop/`.

Created:
- `ViewModels/Assistant/`: `AssistantPanelViewModel.cs`, `ChatMessageViewModel.cs`,
  `QuestionOptionViewModel.cs`, `QuestionViewModel.cs`, `ToolActivityViewModel.cs`
- `Views/Assistant/AssistantPanelView.axaml(.cs)`
- `Presentation/ToolActivityText.cs`
- `Services/IAssistantAppContext.cs`, `Services/AssistantAppContext.cs`

Modified:
- `Enigma.WorkTracker.Desktop.csproj`, `App.axaml.cs`, `Composition/ServiceCollectionExtensions.cs`
- `Navigation/IPageNavigator.cs`, `Navigation/PageNavigator.cs`
- `ViewModels/MainWindowViewModel.cs`, `Views/MainWindow.axaml(.cs)`
- `ViewModels/Pages/DashboardPageViewModel.cs`, `Views/Pages/DashboardPageView.axaml`
- `ViewModels/Pages/ProjectsPageViewModel.cs`

Also: `docs/roadmap.md`, `docs/plan/FEATURE-3496.md`.

## Deviations & follow-ups

- **New empty-state text.** The panel's title and caption are reworded: the data is now projects,
  topics, tasks and follow-ups, and only file access is a setting.
- **Labels keep Beacon's pairs.** Each label is a running and a finished text, such as "Reading your
  projects…" and "Read your projects". The plan's examples set the verbs; `ask_user` has a label too
  ("Asking you a question…").
- **No Desktop tests.** The solution has no Desktop test project, and creating one is outside the
  plan. `AssistantAppContext` and `ToolActivityText` were checked by inspection and by the launch.
  Follow-up: unit tests if a Desktop test project is added.
- **No real Claude turn** is part of this phase's checks.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where `IsActive` turns off | In `OnDisappearingAsync`, which never refuses | The page is left from that point; there is no "disappeared" hook |
| Ids in the context line | `D` format, invariant culture | The format every tool accepts and returns |
| `AssistantPanelViewModel` lifetime | Singleton, as in Beacon | One conversation for the whole run; `OpenAssistant` resolves the same instance |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`, green on the first run with no fix cycle: total 661, succeeded 588, failed 0,
  skipped 73. The skips are the live Claude, browser and database tests.
- **Launch check:** the app ran 10 s with a new `ENIGMA_WORKTRACKER_HOME` and was still running.
  - `assistant\mcp-config.json` existed, with the server `worktracker` at `http://127.0.0.1:<port>/mcp`.
  - The log read "Assistant MCP server listening on 127.0.0.1:<port>." and held 0 `[ERR]`/`[FTL]` lines.
  - The process was stopped by its id and the folder removed.
- **By inspection:** `ToolActivityText` has 23 tool names, each with a label (counted). No
  `super`/`categor`/`beacon` remains in the panel files.
- **§7 sweep:** only plan and done records mention the assistant; nothing to edit.
