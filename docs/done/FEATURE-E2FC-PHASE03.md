# FEATURE-E2FC-PHASE03 — Two-line task rows

## Summary

- **A task row has two lines.**
  - The first holds the title alone: semi-bold, wrapping on at most two lines, then trimmed.
  - The second is a `WrapPanel` with the status chip, the priority, the due date, the requester and
    the tags, in that order.
- **No fixed column:** the details wrap under the title when the row is narrow.
- **No empty due label:** the due date is hidden when the task has none
  (`TaskRowViewModel.HasDueDate`).
- **Unchanged:** the "Mark done" button and the actions menu span both lines, as do the row's double
  click and every command.

## Files/modules touched

Modified:
- `src/Enigma.WorkTracker.Desktop/ViewModels/Tasks/TaskRowViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml`
- `docs/roadmap.md`, `docs/plan/FEATURE-E2FC.md`

## Deviations & follow-ups

- None: the step was applied as written.
- **Not checked by eye.** The launch check cannot drive the UI. Follow-up: look at a topic with long
  titles and many tags.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| None | — | The plan fixed the layout and the order |

## Build/test evidence

Baseline: see `docs/done/FEATURE-E378.md` (clean, strict rule).

Green on the first run, with no fix cycle:
- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 661, succeeded 588, failed 0, skipped 73.
- **Launch check:** the app was still running after 8 s. The newest log has 0 `[ERR]`/`[FTL]` lines.
- **By inspection of the task row template:**
  - The title is alone in row 0 of column 1.
  - The grid has the columns `28,*,Auto`; status, priority, due date, requester and tags are in the
    row-1 `WrapPanel`.
  - Every element of the old row is still there: mark done, title, tags, requester, priority, due
    date, status, actions.
- **§7 sweep:** no user doc describes the task rows; nothing to edit.
