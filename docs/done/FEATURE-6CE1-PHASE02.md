# FEATURE-6CE1-PHASE02 — Drag preview with a moving tile

## Summary

Reordering on the Projects page now looks like Enigma.GitClient's repository list: once a press on a
topic card or a project header has moved 4 px, a copy of the row follows the pointer (held where it was
grabbed, clamped to the list, with a shadow), the row itself fades in its place, and a dashed tile, as
tall as what would land, opens the gap the row would drop into; the rows below move down to make room.
A dragged project carries its header only (an expanded tile can be taller than the window). The drop,
Escape, a lost capture, a reload during the drag and the edge scrolling behave as before.

The slot is computed on the rows' heights with no gap open (`ReorderGesture.Stack`), so the opening gap
never moves the slot under the pointer. The drag state moved from the view models to the view: the
code behind sets container classes (`dragged`, `project-insert…`, `topic-insert…`), and the view models'
`IsDragged`, `ShowsDropBefore` and `ShowsDropAfter` are gone, with the old insertion line.

## Files/modules touched

- Modified: `src/Enigma.WorkTracker.Desktop/Views/ReorderGesture.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml`, `ProjectsPageView.axaml.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/WorkspaceNodeViewModel.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-6CE1.md`

## Deviations & follow-ups

- Placeholder heights are the measured sizes, not the plan's estimates: 56 px for a project (the
  header-only copy) and 74 px for a topic (its card), each with the row's bottom spacing.
- The ghost's template is chosen at lift time (`TopicRow` or `ProjectGhost`) and its height measured
  right away, so the clamp uses the copy's real height.
- `ReorderGesture.Stack` and `GhostTop` have no unit test: the Desktop project has no test project (house
  rule), as for the rest of `ReorderGesture`. They are exercised by the headless run below.

## Build/test evidence

Baseline: see `docs/done/FEATURE-86D5-PHASE01.md` (0 warnings; 707 tests, 631 passed, 76 skipped).

- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 710 total, 634 passed, 76 skipped, 0 failed.
- Launch check: running after 8 s, no `Error` or `Fatal` entry.
- `src/` holds no `ShowsDropBefore`, `ShowsDropAfter`, `IsDragged` or `insertion`.
- Headless run of the real main window (the scratch harness), two projects, four topics:
  - dragging the first topic below the second: the copy shows (1056 × 80) under the pointer, the
    original fades, a dashed gap opens; the drop gives Rollout, Design, Budget; the topic does not open;
  - dragging Alpha's header below Beta: a header-only copy (56 px), only `project-placeholder.after`
    visible (no topic placeholder), the drop gives Beta, Alpha; the copy is hidden afterwards and no
    `dragged` / `insert…` class is left on any container;
  - Escape during a topic drag: nothing moves, the copy is hidden, the page stays on Projects;
  - a click on a topic card afterwards opens the topic;
  - mid-drag screenshots checked against GitClient's look.

## Documentation sweep

No document described the drag's line marker; nothing to change.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Placeholder heights | Measured: 56 (project header copy), 74 (topic card) | The gap matches the copy that would land there |
| Reuse the header markup between tile and copy | A `ProjectHeader` template shown by a `ContentControl` in both | One header definition; the event handler and menu come along |
