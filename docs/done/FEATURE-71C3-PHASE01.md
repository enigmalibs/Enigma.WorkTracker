# FEATURE-71C3-PHASE01 — Project & topic tree

## Summary

The Projects page replaces its placeholder:
- **Layout:** the project/topic tree on the left (300 px, minimum 220, `GridSplitter`) and the selection
  on the right.
- **Tree:** each node shows its name and open tasks. "Show archived" shows archived nodes dimmed and
  suffixed "(archived)". Expansion and selection survive a reload; a vanished selection falls back to its
  project, then to nothing.
- **Context menus:** New topic (projects only), Edit, Move up/down, Archive/Unarchive, Delete.
- **Right pane:** for a project, its header, buttons, markdown description and a clickable topic list
  ("No topic yet" when empty). For a topic, the `TopicPane` header, counts and description. With nothing
  selected, the hint, or "No project yet" with a New project button.
- **Editing:** goes through `WorkspaceEditor`, which shows the project and topic editors in the
  `ContentDialog` and confirms deletes with the counts. Every failure is reported through
  `IUserFeedback`.
- **Reloads:** data changes from any thread are posted to the UI thread and debounced into one reload
  150 ms after the last one.
- **Navigation:** `IPageNavigator.OpenTopic` opens a topic on the page.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Desktop/Controls/MarkdownView.axaml(.cs)` (ported)
- `src/Enigma.WorkTracker.Desktop/Presentation/EditorOption.cs` (ported)
- `src/Enigma.WorkTracker.Desktop/Services/IWorkspaceEditor.cs`, `WorkspaceEditor.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/`: `NamedEditorViewModel.cs`,
  `ProjectEditorViewModel.cs`, `TopicEditorViewModel.cs`, `WorkspaceNodeViewModel.cs`,
  `ProjectNodeViewModel.cs`, `TopicNodeViewModel.cs`, `TopicPaneViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Projects/ProjectEditorView.axaml(.cs)`, `TopicEditorView.axaml(.cs)`

Modified:
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml`
- `src/Enigma.WorkTracker.Desktop/Navigation/IPageNavigator.cs`, `PageNavigator.cs`
- `src/Enigma.WorkTracker.Desktop/Composition/ServiceCollectionExtensions.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-71C3.md`

## Deviations & follow-ups

- **A refused save reopens the dialog.** The library's `ContentDialog` always closes on its primary
  button, and it has no closing event to cancel. On a `DomainValidationException`, `WorkspaceEditor`
  opens the same form again, with the typed values and the service's message above the fields. The
  dialog flickers shut and open, but nothing typed is lost.
- **The page always loads the full workspace.** It calls `GetOverviewAsync(includeArchived: true)` and
  filters archived nodes itself, instead of passing `ShowArchived`. Otherwise a project's delete
  confirmation would leave out the tasks and follow-ups of its archived topics, since it takes its counts
  from the node's `ProjectOverview`.
- `EditorOption.cs` is ported here, not in PHASE02: the topic editor's project list needs it.
- Additions to the planned members:
  - Nodes carry a `WorkspaceNodeCommands` record of the page's commands. A context menu opens in a
    popup, outside the page's visual tree, so a `$parent[…]` binding is unreliable there.
  - The page adds `SelectNodeCommand` for the clickable topic list, plus `LoadError` and
    `ShowsSelectionHint` (compiled bindings cannot combine `IsNothingSelected` and `!IsEmpty`).
- The editor view models have no dependencies. `WorkspaceEditor` creates them, and their views, with
  `new`, as its planned constructor takes no `IServiceProvider`. Only `IWorkspaceEditor` and
  `TopicPaneViewModel` are registered.
- **Not exercised at runtime:** the tree, the dialogs and the context menus. The app opens on the
  Dashboard and no UI automation is available. They are covered by the compiled XAML bindings and by
  inspection only.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Shared editor code | Abstract `NamedEditorViewModel` (name, description, error, `IsValid`) | Both forms share the fields and the dialog loop needs one type |
| Projects offered by the topic editor | Active projects, plus the topic's own project when archived | Same rule as Beacon's archived categories; moving into an archived project would hide the topic |
| Exceptions `WorkspaceEditor` catches | Exactly `DomainValidationException`, `KeyNotFoundException`, `StorageException` | Satisfies the plan's inspection check. Anything else is a bug and stays visible |
| Open-task count on a project node | Sum over the shown topics | Matches what the tree shows |
| A load failure | `LoadError` text in the left pane | The page's four constructor parameters leave no room for `IUserFeedback` |
| Reload when the page appears | Every time | Cheap, and recovers from a failed load |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 394, succeeded 325, failed 0, skipped 69 (the three server contract classes).
- **Launch check** on a new temporary home: `HasExited` after 8 s is `False`; the newest log holds no
  `[ERR]`/`[FTL]` line.
- **Extra launch** with one seeded project and topic: alive after 8 s, no error, both collections loaded.
- **Inspection:**
  - The constructors with the most parameters, `ProjectsPageViewModel`, `WorkspaceEditor` and
    `TopicNodeViewModel`, have 4 each.
  - No `[ObservableProperty]`/`[RelayCommand]` in `src/`.
  - The `Changed` handler posts to `Dispatcher.UIThread`.
  - All 10 public methods of `WorkspaceEditor` catch through `IsReported`, which names the three types.
- §7 sweep: no doc describes the Projects page yet (README is FEATURE-5D93's), so nothing to edit.
