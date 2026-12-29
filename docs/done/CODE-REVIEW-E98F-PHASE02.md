# CODE-REVIEW-E98F-PHASE02 — [Medium] Workspace nodes own their actions

## Summary

A row of the Projects page carries its own actions: edit, archive, move, delete, the siblings it is
ordered among, and what a drag of it needs. The page's commands call the row and reload; no command asks
"project or topic?" any more.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/`: `WorkspaceNodeLevel.cs`,
  `WorkspaceSiblings.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/`: `ProjectReorderTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-E98F.md`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `ProjectsPageViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/`: `ProjectNodeViewModel.cs`, `TopicNodeViewModel.cs`,
  `WorkspaceNodeViewModel.cs`; `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `ProjectsPageView.axaml.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`: `ProjectsPageViewModelTests.cs`

## Deviations & follow-ups

- The "Open" command takes a topic only, so its type says what the check used to.
- `TopicNodeViewModel.ProjectName` had no reader and is gone.
- The view still recognises a pressed row by its class and type: that is `CODE-REVIEW-69FE`.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1107 total, 1026 passed, 81 skipped, 0 failed.
- Added: the commands on both kinds, a drop that steps over a hidden archived topic, and two drags with
  real pointer events in the headless window, from the press to the stored order.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Who does the edit, the node or the page? | The node, through the `IWorkspaceEditor` it is handed | The node knows its kind; the page keeps the service and the reload | Injecting the editor in every row |
