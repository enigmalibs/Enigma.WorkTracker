# FEATURE-E2FC-PHASE05 — Project tiles with topic lists

## Summary

- **One list of full-width project tiles** replaces the tree, the splitter and the right pane.
- **The page header** holds the title, "Show archived", an accent "New project" button and Refresh.
- **A tile's header** shows:
  - a caret button;
  - the project's name;
  - "n topics · m open tasks" (`ProjectNodeViewModel.SummaryText`);
  - a "New topic" button;
  - an actions menu: Edit, Move up, Move down, Archive / Unarchive, Delete.
- **Expanding a tile.** A click anywhere on the header outside its buttons expands or collapses it,
  as does the caret. An expanded tile shows the project's description, then its topics.
- **A topic row** shows its name, open tasks, follow-ups, an "Open" button and an actions menu (Edit,
  Move up, Move down, Archive / Unarchive, Delete). A double click outside its buttons opens it.
- **The page has no selection any more.**
  - `WorkspaceNodeCommands.Select` became `Open` and carries `OpenTopicCommand`.
  - `NewTopicCommand` uses its parameter only.
- **Expansion across reloads.** A project seen before keeps its state; a new one is expanded unless
  archived. Creating a project or a topic expands its tile after the reload (`RevealAfterReloadAsync`).
- **Archived tiles and rows** are dimmed to 0.55, as the tree's nodes were.

## Files/modules touched

Modified:
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/WorkspaceNodeViewModel.cs`,
  `ViewModels/Projects/ProjectNodeViewModel.cs`, `ViewModels/Projects/TopicNodeViewModel.cs` (summary)
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml(.cs)`
- `src/Enigma.WorkTracker.Desktop/Styles/AppStyles.axaml`
- `docs/roadmap.md`, `docs/plan/FEATURE-E2FC.md`

## Deviations & follow-ups

- **`Button.category-row` was removed from `AppStyles.axaml`.** Its only user was the topic list of
  the old right pane, removed here; nothing else in `src/` used it.
- **Tooltips added.** The two actions buttons carry the tooltip "Edit, move, archive, delete", in the
  style of the task rows' actions button.
- **Not checked by eye.** The launch check opens the Dashboard and cannot drive the UI. Follow-up:
  open Projects, expand and collapse tiles, create a project and a topic.
- **The grip icons** are in place but hidden; PHASE06 shows them.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The `Button` guard of the two handlers | One helper `IsInButton`, walking `GetSelfAndVisualAncestors()` from the source up to the row | The plan's walk, shared by both handlers |
| Content of the "New topic" button | Plus icon and "New topic", as the old project pane's button | The plan names the button, not its content |

## Build/test evidence

Baseline: see `docs/done/FEATURE-E378.md` (clean, strict rule).

Green on the first run, with no fix cycle:
- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 661, succeeded 588, failed 0, skipped 73.
- **Launch check:** the app was still running after 8 s. The newest log has 0 `[ERR]`/`[FTL]` lines.
- **Search** for `TreeView`, `GridSplitter`, `SelectedNode` in `ProjectsPageView.axaml` and
  `ProjectsPageViewModel.cs`: no match.
- **By inspection:**
  - Every command of the old context menus is reachable: New topic (tile header); Edit, Move up,
    Move down, Archive / Unarchive and Delete (both menus).
  - The caret button and both actions buttons have `AutomationProperties.Name`.
  - `Rebuild` keeps a known project's state from `expanded`.
  - A project created from the page is unknown, hence expanded, and `_pendingReveal` expands it too.
- **§7 sweep:** README's "the Projects page shows archived items when 'Show archived' is checked"
  stays true; nothing to edit.
