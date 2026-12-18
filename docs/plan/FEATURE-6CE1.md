# FEATURE-6CE1 — Projects page cards and drag preview

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-6ce1-phase01-topic-cards`, `feature/feature-6ce1-phase02-drag-preview`
**Run:** feature/2026-12-18-cards-packaging-release

## Objective

On the Projects page:

- a topic is a settings card with a border: a click anywhere opens it, a right click opens a context
  menu with its actions (open, edit, move, archive, delete); the "Open" and "⋮" buttons go;
- a project tile's actions move to a context menu on its header too;
- dragging a project or a topic shows a copy of its tile under the pointer, fades the original, and
  opens a dashed gap where it will land, the rows below moving down to make room, as Enigma.GitClient's
  repositories list does.

## Context & constraints

- Paths are relative to `src/Enigma.WorkTracker.Desktop/` unless they say otherwise.
- `WorkCard` (`Controls/WorkCard.cs`, theme `Styles/WorkCard.axaml`) comes from FEATURE-86D5 PHASE03:
  a `SettingsCard` that runs its command on a left tap, leaves other buttons to its context menu, has a
  `Details` slot, a `ShowsGrip` grip and a `.muted` class. If that phase is not merged, create it here
  as that plan describes.
- `Views/Pages/ProjectsPageView.axaml(.cs)`: project tiles (`Border.project-tile` with a
  `Grid.tile-header`), each listing its topics (`ItemsControl.topic-list`, rows `Border.topic-row`).
  The drag gesture (tunnelling pointer handlers, capture on `ProjectList`, `EdgeAutoScroll`, Escape)
  marks the gap with a 2-px line through `WorkspaceNodeViewModel.IsDragged`, `ShowsDropBefore` and
  `ShowsDropAfter`. A drag never ends in a tap: the pointer moved more than the tap distance.
- The page commands reach the rows through `WorkspaceNodeCommands` (`Open`, `Edit`, `MoveUp`,
  `MoveDown`, `ToggleArchived`, `Delete`, `NewTopic`): a menu lives in a popup, so the nodes carry the
  commands.
- **Reference** (read, never modify): `C:\Dev\EnigmaLibs\Enigma.GitClient\src\Enigma.GitClient.Desktop\Views\Pages\RepositoriesPageView.axaml(.cs)`:
  `RepositoryReorderGesture.Stack` and `GhostTop`, the `DragLayer` canvas and `DragGhost` items control,
  `Lift`, `MoveTheGhost`, `OpenTheGap`, `SlotAt` on the unopened geometry, `Mark` with the
  `insertbefore` / `insertafter` container classes, the `Panel.placeholder` styles.
- House rules of FEATURE-86D5 apply. No Desktop test project.

## Decisions

- A topic card: `ShowsGrip` on, icon `Notebook`, header the topic's display name, description
  "3 open tasks · 5 follow-ups", command `Commands.Open`, `.muted` and the 0.55 opacity when archived.
- Topic menu: Open, Edit, Move up, Move down, Archive/Unarchive, Delete (Delete after a separator).
  Project header menu: New topic, Edit, Move up, Move down, Archive/Unarchive, Delete. The project
  tile keeps its caret and its "New topic" button; the "⋮" button goes.
- The drag follows GitClient: a ghost copy under the pointer, held where it was grabbed and clamped
  to the list; the original at 0.35 opacity; a dashed placeholder (accent stroke 1.5, dash 4,3, accent
  fill at 0.08) opening in the gap. A dragged project's ghost and placeholder show its header only: an
  expanded tile can be taller than the window.
- The drag state moves from the view models to the view: container classes set by the code-behind
  replace `IsDragged`, `ShowsDropBefore` and `ShowsDropAfter`, which are removed.

## PHASE01 — Topic cards and context menus

**Status:** DONE
**Branch:** `feature/feature-6ce1-phase01-topic-cards`

### Steps

1. `ViewModels/Projects/TopicNodeViewModel.cs`: add `SummaryText` ("3 open tasks · 5 follow-ups",
   current culture, the existing plural rules) and `AutomationName` ("Topic <name>, 3 open tasks,
   5 follow-ups").
2. `Views/Pages/ProjectsPageView.axaml`, the topic template: a `controls:WorkCard`
   (`Classes="topic-card"`, `Classes.archived`, `Classes.muted="{Binding IsArchived}"`,
   `ShowsGrip="True"`, `IconData="{ei:IconGeometry Notebook}"`, `Header="{Binding DisplayName}"`,
   `Description="{Binding SummaryText}"`, `Command="{Binding Commands.Open}"`,
   `CommandParameter="{Binding}"`, `AutomationProperties.Name="{Binding AutomationName}"`), with the
   topic `ContextMenu` of *Decisions* (menu icons: `ArrowSquareIn`, `PencilSimple`, `ArrowUp`,
   `ArrowDown`, `Archive`, `Trash`). Keep the drop-line borders of today for now (PHASE02 replaces
   them). The card's padding: keep the library's 16, or 12 if the list looks too tall (record it).
3. The project header: a `ContextMenu` with the project menu of *Decisions* on `Grid.tile-header`;
   remove the "⋮" button and its flyout. `OnProjectHeaderTapped` stays (left click expands or
   collapses).
4. `ProjectsPageView.axaml.cs`:
   - `RowAt`: a topic is now found as a `WorkCard` with class `topic-card` whose data context is a
     `TopicNodeViewModel` (its list: the nearest `ItemsControl.topic-list`); the `Button` rule stays
     for the header's buttons;
   - remove `OnTopicRowDoubleTapped` (the card's tap opens the topic);
   - update the class remarks.
5. Styles: `controls|WorkCard.topic-card.archived` opacity 0.55, `.dragged` 0.35; drop the
   `Border.topic-row` styles.

### Acceptance criteria

- `dotnet build` 0 warnings / 0 errors; `dotnet test`: no new failure.
- Launch check: start `src\Enigma.WorkTracker.Desktop\bin\Debug\net10.0\Enigma.WorkTracker.Desktop.exe`
  with `ENIGMA_WORKTRACKER_HOME` set to a new temporary folder, wait 8 s: still running; stop it; the
  newest log holds no `Error` or `Fatal` entry.
- A search finds no `DotsThreeVertical`, no `OnTopicRowDoubleTapped` and no `topic-row` in the
  Projects page files.

## PHASE02 — Drag preview with a moving tile

**Status:** TODO
**Branch:** `feature/feature-6ce1-phase02-drag-preview`

### Steps

1. `Views/ReorderGesture.cs`: add `Stack(double top, IReadOnlyList<double> heights)` and
   `GhostTop(double pointer, double grab, double height, double layer)`, ported from
   `RepositoryReorderGesture` with their remarks.
2. `ProjectsPageView.axaml`, resources: three `DataTemplate`s so the list and the ghost draw the same
   thing — `TopicCard` (the PHASE01 card), `ProjectHeader` (the header row content) and
   `ProjectGhost` (a `Border.project-tile` holding the header only). Each row template wraps its tile in
   a `StackPanel`: a placeholder before, the tile, a placeholder after.
3. Placeholders, one class name per level so a project's classes never reach its topics' placeholders:
   - `Panel.project-placeholder.before/.after` (height: the header's, about 56; `Margin="0,0,0,8"`),
     shown by `ContentPresenter.project-insertbefore` / `.project-insertafter` on the project row's
     container, with child selectors (`>`);
   - `Panel.topic-placeholder.before/.after` (height: a topic card's, about 64; `Margin="0,0,0,6"`),
     shown by `ContentPresenter.topic-insertbefore` / `.topic-insertafter`;
   - the dashed look of the reference (`EnigmaAccentBrush` instead of its `ActionAccentBrush`), never
     hit-testable.
   Faded original: `ContentPresenter.dragged > StackPanel > Border.project-tile` and
   `ContentPresenter.dragged > StackPanel > controls|WorkCard` at 0.35.
4. Over the scroll viewer, in the same grid cell, the `Canvas x:Name="DragLayer"`
   (`IsHitTestVisible="False"`, `ClipToBounds="True"`) holding `ItemsControl x:Name="DragGhost"`
   (`Classes="ghost"`, opacity 0.92, hidden), and the ghost style (`BoxShadow` `0 6 18 0 #50000000`).
5. `ProjectsPageView.axaml.cs`, the gesture as in the reference:
   - `Lift(pending)`: the row container gets `dragged`; the ghost gets the node and its template
     (`ProjectGhost` or `TopicCard`), the row's width and left, `_grab` (press − row top) and its height;
   - `MoveTheGhost` on each step: `Canvas.SetTop(DragGhost, ReorderGesture.GhostTop(…))`;
   - `OpenTheGap` replaces `MarkTheGap`: the container classes of the level being dragged;
   - `SlotAt` reads the rows' **unopened** heights (the tile's height and vertical margins, without
     the placeholders) and `ReorderGesture.Stack` from the first row's top, so the opening gap never
     moves the slot;
   - `StopDragging` hides and empties the ghost and clears `dragged` and the gap classes;
   - the drop, Escape, capture loss, the reload during a drag and the edge scrolling stay as they are.
6. Remove `IsDragged`, `ShowsDropBefore` and `ShowsDropAfter` from `WorkspaceNodeViewModel`, the
   `Border.insertion` style and the insertion borders.

### Acceptance criteria

- `dotnet build` 0 warnings / 0 errors; `dotnet test`: no new failure; the launch check of PHASE01.
- A search finds no `ShowsDropBefore`, `ShowsDropAfter`, `IsDragged` or `insertion` in `src/`.
- By inspection: the slot is computed on `Stack` of unopened heights; every way a drag ends goes
  through `StopDragging`, which hides the ghost.

## Out of scope

- Dragging a topic to another project.
- A platform drag-and-drop session.
- Collapsing the tiles during a project drag.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which card for a topic? | `WorkCard` (FEATURE-86D5) with grip, `Notebook` icon and counts as description | The draft asks for a settings card that opens on click, has a border, and no buttons; the grip still says it can be dragged | The library `SettingsCard`: it would open on the press that starts a drag, and on a right click |
| The project tile's "⋮" button? | A context menu on the header | The draft moves the topic and task actions to right-click menus; one gesture for every row | Keeping the button: the last "⋮" on the page |
| Keep "New topic" on the tile? | Yes | It creates, it is not a row action, and it is the tile's main call to action | Menu only: hidden |
| What does a dragged project carry? | Its header only, ghost and gap alike | An expanded tile with many topics can be taller than the list | The full tile, as GitClient's one-line tiles |
| Where does the drag state live? | Container classes in the view | It is presentation only, and the ghost shares the node: a view-model flag would fade the ghost too | Keeping `IsDragged` and the drop flags |
| Topic card padding? | The library's, unless it reads too tall (then 12, recorded) | Same look as the task cards | A different card per page |
