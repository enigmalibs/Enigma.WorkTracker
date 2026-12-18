# FEATURE-615C-PHASE02 — Follow-up editor page

## Summary

- **Creating or editing a follow-up opens a page**, not a dialog: `FollowUpEditorPageView` /
  `FollowUpEditorPageViewModel`, the counterpart of the task editor page of PHASE01.
  - The header holds Back, "New follow-up" / "Edit follow-up", Delete, Cancel and Create / Save.
  - Below it: a refused save's message, the title, then one wrapping row of Date, Time ("No time"),
    "Approximate date" and Topic.
  - The description's Write and Preview tabs fill the remaining height.
  - `Ctrl+S` saves, `Escape` cancels, and the title has the focus.
- **The editor is loaded before navigating** (`IPageNavigator.OpenFollowUpEditorAsync`). It always
  returns to the topic page it was opened from.
- **Unsaved changes and refused saves** behave as on the task page: "Discard changes" on leaving,
  and the reason shown at the top with the values kept.
- **Removed:** `IFollowUpEditorDialog`, `FollowUpEditorDialog` and `Views/FollowUps/FollowUpEditorView`;
  the `Views/FollowUps` folder is gone.
- **FEATURE-615C is complete** with this phase.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/FollowUpEditorPageViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/FollowUpEditorPageView.axaml(.cs)`

Modified:
- `src/Enigma.WorkTracker.Desktop/Navigation/EditorRequests.cs`, `Navigation/IPageNavigator.cs`,
  `Navigation/PageNavigator.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicTimelineViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/FollowUpEditorViewModel.cs` (summaries)
- `src/Enigma.WorkTracker.Desktop/Composition/ServiceCollectionExtensions.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-615C.md`

Deleted:
- `src/Enigma.WorkTracker.Desktop/Services/IFollowUpEditorDialog.cs`, `Services/FollowUpEditorDialog.cs`
- `src/Enigma.WorkTracker.Desktop/Views/FollowUps/FollowUpEditorView.axaml(.cs)`

## Deviations & follow-ups

- **`IContentDialogService` is also named** by `App.axaml.cs`, which registers the host, and by
  `Composition/ServiceCollectionExtensions.cs`, which registers the service. Both are wiring, not
  use: the only consumers are `WorkspaceEditor` and `UserFeedback`, as the criterion asks.
- **Not tried by hand.** The launch check cannot drive the UI. Follow-up: create, edit and delete a
  follow-up from a topic page; leave with unsaved changes; use the Preview tab.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Writing the page view model | A copy of `TaskEditorPageViewModel` with the follow-up types and messages | The plan rejects a shared base; two readable classes |
| Indent of the follow-up `WrapPanel` | Kept at `LineSpacing="8"`, as in the old view | The plan moves the panel as it was, plus the Topic block |

## Build/test evidence

Baseline: see `docs/done/FEATURE-E378.md` (clean, strict rule).

Green on the first run, with no fix cycle:
- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 675, succeeded 602, failed 0, skipped 73.
- **Launch check:** the app was still running after 8 s. The newest log has 0 `[ERR]`/`[FTL]` lines.
- **Searches in `src/`:**
  - `IFollowUpEditorDialog`, `FollowUpEditorDialog`, `FollowUpEditorView` (whole words): no match.
  - `EditorDialog`: no match.
- **By inspection:**
  - `FollowUpEditorPageViewModel` has four constructor parameters.
  - The `TabControl` is in the `*` row of `FollowUpEditorPageView.axaml`, with no `Height`.
- **§7 sweep:** the README has no sentence about editing in a dialog (step 9 found nothing to reword).
