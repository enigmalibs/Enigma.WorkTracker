# FEATURE-E2FC-PHASE06 — Drag to reorder projects and topics

## Summary

- **Projects, and topics inside their project, are reordered by dragging.**
  - A press on a tile's header or a topic row, outside any button, starts a drag once the pointer has
    moved 4 px.
  - The row fades to 0.35 in its place, and a 2 px accent line marks the gap it would land in.
  - The list scrolls when the pointer is held near its top or bottom edge.
  - The pointer wears the `DragMove` cursor.
  - Release drops the row; Escape, a lost capture, leaving the page or a reload call the drag off.
- **`SiblingReorder.Offset` (Core)** converts the gap among the rows shown into the offset that
  `IProjectService.MoveAsync` / `ITopicService.MoveAsync` take over all siblings. With "Show
  archived" off, a drop lands just before the shown sibling after the gap, or just after the last one
  shown.
- **`ProjectsPageViewModel.MoveToSlotAsync`** calls `IWorkspaceEditor` only when the offset is not 0,
  and reloads when something moved.
- **The grip icons** of the tile headers and topic rows are now shown.
- **Ported from Enigma.GitClient** (read only): `Views/ReorderGesture.cs` and `Views/EdgeAutoScroll.cs`,
  without the floating copy of the row, the dashed placeholder or the `Stack` geometry.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Core/Services/SiblingReorder.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/Services/SiblingReorderTests.cs`
- `src/Enigma.WorkTracker.Desktop/Views/ReorderGesture.cs`, `Views/EdgeAutoScroll.cs`

Modified:
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/WorkspaceNodeViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml(.cs)`
- `docs/roadmap.md`, `docs/plan/FEATURE-E2FC.md`

## Deviations & follow-ups

- **Extra tests.** `SiblingReorderTests` has the plan's cases and three more: a hidden item moves
  nothing, the slot is clamped, and the property test runs with and without a hidden sibling.
- **The release recomputes the slot** from the release position, as the reference does from its
  `PointerReleased` position, rather than reusing the last mark.
- **The drag was not tried by hand.** The launch check cannot drive the UI. Follow-up: drag a project
  and a topic, with "Show archived" on and off; press Escape mid-drag.
- **FEATURE-E2FC is complete** with this phase.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Index of the dragged row | `IndexFromContainer` of the realized container whose data context is the node | The plan's rule; the lists are not virtualized, so every row is realized |
| A reload or detach while a press is pending (not yet a drag) | The pending press is dropped too | Its node belongs to the rows a reload replaced |
| Escape handler lifetime | Added in `OnAttachedToVisualTree`, removed in `OnDetachedFromVisualTree` | As the reference; the view is transient |

## Build/test evidence

Baseline: see `docs/done/FEATURE-E378.md` (clean, strict rule).

Green on the first run, with no fix cycle:
- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 675 (661 + 14 new), succeeded 602, failed 0, skipped 73.
- `SiblingReorderTests` alone: 14 passed, 0 failed.
- **Launch check:** the app was still running after 8 s. The newest log has 0 `[ERR]`/`[FTL]` lines.
- **By inspection of `ProjectsPageView.axaml.cs`:**
  - `RowAt` returns nothing for a press on a `Button` or its content.
  - Release, Escape, capture lost, detaching and a `Projects` change all end in `StopDragging`.
  - The Escape handler is removed from the `TopLevel` on detach.
- **Search:** `DoDragDrop` in `src/` source files: no match.
- **By inspection of `MoveToSlotAsync`:** the editor is called only inside `if (offset != 0)`.
- **§7 sweep:** the README does not describe reordering; nothing to edit.
