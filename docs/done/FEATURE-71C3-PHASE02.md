# FEATURE-71C3-PHASE02 — Topic task list & task editor

## Summary

A selected topic now shows a **Tasks** tab:
- **Toolbar:** New task, a search box over title, requester and tags, "Show closed" (off by default) and
  the count.
- **Rows**, in the service's order: a mark-done button, a link-like title, tag chips, requester,
  priority (a flag for high and urgent), due date (red when overdue), a status chip, and a "…" menu with
  every status (the current one disabled), Edit and Delete.
- **Editing:** a double click or the title opens the editor. Delete asks first.
- **Empty states:** "No task in this topic" with a New task button, or "No task matches".

The ported task editor drops category and follow-up and gains:
- a "Topic" list (`Project › Topic`; changing it moves the task);
- a comma-separated "Tags" box with up to 12 most-used tags as toggle chips.

The page's change-driven reload refreshes the list through `TopicPaneViewModel.ShowAsync`.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Desktop/Presentation/DisplayText.cs` (ported)
- `src/Enigma.WorkTracker.Desktop/Services/ITaskEditorDialog.cs`, `TaskEditorDialog.cs` (ported)
- `src/Enigma.WorkTracker.Desktop/ViewModels/Tasks/TaskRowViewModel.cs`, `TaskEditorViewModel.cs` (ported),
  `TagSuggestionViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Tasks/TaskEditorView.axaml(.cs)` (ported)
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicTasksViewModel.cs`

Modified:
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicPaneViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml(.cs)`
- `src/Enigma.WorkTracker.Desktop/Composition/ServiceCollectionExtensions.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-71C3.md`

## Deviations & follow-ups

- **A refused save reopens the editor.** On a `DomainValidationException`, `TaskEditorDialog` opens the
  editor again with the typed values and the service's message (`TaskEditorViewModel.Error`), as
  PHASE01 does for projects and topics. Beacon closed and showed an InfoBar; the plan's decision asks
  the dialog to stay open. Other failures are still reported through `IUserFeedback`, as in Beacon.
- **Delete message.** Beacon's edit dialog keeps its secondary Delete button. Its confirmation now names
  the task: `Delete task "X"? This cannot be undone.`
- **Additions.** `TaskRowActions` gains `Delete`. `TopicTasksViewModel` adds `HasNoTask` and
  `ShowsNoMatch` to tell the two empty states apart, and `TopicId`.
- **Double click** is a `DoubleTapped` handler in `ProjectsPageView.axaml.cs`: compiled bindings have no
  event-to-command.
- **Not exercised at runtime:** the list, the menus and the editor dialog. The app opens on the Dashboard
  and there is no UI automation. They are covered by the compiled XAML bindings and by inspection.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| "The other statuses" in the row menu | All eight, the current one disabled through `SetStatusCommand.CanExecute` | Static menu, no per-row list building |
| Status chip | Display only; status changes live in the "…" menu | One menu per row, as the plan lists it |
| Reload after a row action | Rely on the services' change notification (page reload → `ShowAsync` → `LoadAsync`) | One reload path; a second direct load would double the work |
| Overlapping loads | A load counter: the newest load wins | Fast selection changes must not show another topic's tasks |
| Tag chip matching | Trimmed, case-insensitive comparison of the typed entries | A UI match only; the draft keeps `TagsText.Split(',')` raw |
| Topics offered by the editor | Active topics of active projects, plus the task's own topic when archived | Same rule as the topic editor's projects |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 394, succeeded 325, failed 0, skipped 69 (the three server contract classes).
- **Launch check** on a new temporary home: alive after 8 s, newest log without `[ERR]`/`[FTL]`.
- **Search** for `category|followup`, ignoring case, in `ViewModels/Tasks/` and `Views/Tasks/`: no match.
- **Inspection of `TaskEditorViewModel.ToDraft`:** `TopicId = SelectedTopic.Value` and
  `Tags = TagsText.Split(',')`, with no trim, lower-casing or de-duplication; the service normalizes.
- §7 sweep: no doc describes the page yet, so nothing to edit.
