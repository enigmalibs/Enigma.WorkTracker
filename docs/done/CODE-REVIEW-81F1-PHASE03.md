# CODE-REVIEW-81F1-PHASE03 — [Medium] Shared editor header, form and node menu

## Summary

The two editor pages share `EditorHeaderView`: the way back, the actions, the error line, the title and the
kind. The project and topic dialogs share `NamedEditorView`, with room for a field of their own. Every row of
the projects page opens the same context menu, which takes the row it is opened on.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `IEditorPage.cs`;
  `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `EditorHeaderView.axaml`, `EditorHeaderView.axaml.cs`;
  `src/Enigma.WorkTracker.Desktop/Views/Projects/`: `NamedEditorView.axaml`, `NamedEditorView.axaml.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/`: `NodeMenuTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-81F1.md`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/`: `IEditorForm.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `EditorPageViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/`: `WorkspaceNodeCommands.cs`;
  `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `FollowUpEditorPageView.axaml`,
  `FollowUpEditorPageView.axaml.cs`, `ProjectsPageView.axaml`, `TaskEditorPageView.axaml`,
  `TaskEditorPageView.axaml.cs`; `src/Enigma.WorkTracker.Desktop/Views/Projects/`:
  `ProjectEditorView.axaml`, `TopicEditorView.axaml`; `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/`:
  `ViewLoadTests.cs`

## Deviations & follow-ups

- `EditorHeaderView` binds to a new interface, `IEditorPage`: the base class of the two pages is generic,
  which a compiled binding cannot name. `IEditorForm` gained the title and the kinds.
- The two key bindings (Ctrl+S, Escape) stay on each page: they must work wherever the focus is on it. The
  topic box stays too: it is one field, at another place on each page.
- The command that opens a topic now takes any row and ignores a project, so that one menu can carry it.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1212 total, 1131 passed, 81 skipped, 0 failed.
- `NodeMenuTests`: the menu opened on a project, a topic and the project again shows the right actions, each
  with that row as its parameter.
- 52 off-screen renders before and after: no difference beyond the few icon pixels of the previous phase.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
