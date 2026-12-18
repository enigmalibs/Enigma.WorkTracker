# FEATURE-615C-PHASE01 — Task editor page

## Summary

- **Creating or editing a task opens a page**, not a dialog: `TaskEditorPageView` /
  `TaskEditorPageViewModel`, one per opening, not listed in the rail.
  - The header holds Back, the title ("New task" / "Edit task"), Delete (existing tasks), Cancel and
    Create / Save.
  - Below it: a refused save's message, the title, a wrapping row of Topic, Status, Priority, Due
    date and Requester, the tags with their suggestions, then the description in a plain `TextBox`
    filling the remaining height.
  - `Ctrl+S` saves, `Escape` cancels, and the title has the focus.
- **The editor is loaded before navigating** (`IPageNavigator.OpenTaskEditorAsync`). A missing task
  or a failed load is reported and the current page stays.
- **Closing returns where it was opened** (`ReturnFromEditor`): the topic page it was opened in, or the
  Dashboard.
- **Unsaved changes are confirmed.** Leaving with changes asks "Discard changes"; Save and Delete leave
  without asking.
- **A refused save** (`DomainValidationException`) shows its reason at the top and keeps the values.
- **Removed:** `ITaskEditorDialog`, `TaskEditorDialog` and `Views/Tasks/TaskEditorView`. The form,
  `TaskEditorViewModel`, is unchanged apart from two summaries.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Desktop/Navigation/EditorRequests.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TaskEditorPageViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TaskEditorPageView.axaml(.cs)`

Modified:
- `src/Enigma.WorkTracker.Desktop/Navigation/IPageNavigator.cs`, `Navigation/PageNavigator.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicTasksViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/DashboardPageViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Tasks/TaskEditorViewModel.cs` (summaries)
- `src/Enigma.WorkTracker.Desktop/Composition/ServiceCollectionExtensions.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-615C.md`

Deleted:
- `src/Enigma.WorkTracker.Desktop/Services/ITaskEditorDialog.cs`, `Services/TaskEditorDialog.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Tasks/TaskEditorView.axaml(.cs)`

## Deviations & follow-ups

- **`AutomationProperties.Name="Requester"`** was added to the requester editor, which lost its
  `Title` label as the plan asks.
- **`EditorOrigin.Dashboard` got a summary**, for symmetry with `Topic`.
- **Not tried by hand.** The launch check cannot drive the UI. Follow-up:
  - create, edit and delete a task from a topic page, and edit one from the Dashboard;
  - leave with unsaved changes;
  - try a refused save.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Delete without a task id | Does nothing | `DeleteCommand` cannot execute for a new task; the guard only satisfies the compiler |
| Comment in `OnNewTaskAsync` | "The topic page reloads when the editor returns to it" | The old comment named the dialog's change notification; the return navigation now reloads the page |

## Build/test evidence

Baseline: see `docs/done/FEATURE-E378.md` (clean, strict rule).

Green on the first run, with no fix cycle:
- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 675, succeeded 602, failed 0, skipped 73.
- **Launch check:** the app was still running after 8 s. The newest log has 0 `[ERR]`/`[FTL]` lines.
- **Search** for `ITaskEditorDialog`, `TaskEditorDialog`, `TaskEditorView` (whole words) in `src/`:
  no match.
- **By inspection of `TaskEditorPageViewModel`:**
  - It has four constructor parameters.
  - It subscribes to `Form.PropertyChanged` after `InitializeAsync`.
  - Save and Delete set `_closing` before `Close()`.
  - `OnAppearingAsync` and `LoadAsync` never navigate.
- **By inspection of `TaskEditorPageView.axaml`:**
  - The description `TextBox` is in the `*` row.
  - Fixed widths are only on the five `WrapPanel` blocks (the due date picker sits inside its block).
- **§7 sweep:** the README never says tasks are edited in a dialog; nothing to edit.
