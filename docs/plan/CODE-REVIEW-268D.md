# CODE-REVIEW-268D — [High] Fire-and-forget loads hide errors

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-268d-observed-tasks`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `EXC-02`, severity High, of `docs/review/2026-12-29-solution.md`.

## Objective

A load started without being awaited reports whatever fails in it.

## Finding

**Fire-and-forget loads drop every failure they do not name**

**Locations**
- `src/Enigma.WorkTracker.Desktop/App.axaml.cs:109`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:71`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:196`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TopicPageViewModel.cs:138`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/DashboardPageViewModel.cs:317`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml.cs:202`

**Why it matters** — `_ = ReloadAsync()` discards the task. `ReloadAsync` catches `StorageException` only (`ProjectsPageViewModel.cs:223`, `TopicPageViewModel.cs:162`), the dashboard guards the query but not the rebuild that follows (`DashboardPageViewModel.cs:165-173`), and `OpenStorageAsync` has no catch around the overlay and the first navigation. Any other exception disappears: the page keeps showing stale data as current, or the shell stays empty after start, with no message and no log line.

**Recommended fix** — one helper in Desktop (an extension block on `Task` taking the logger and `IUserFeedback`) that awaits the task, logs a fault with its exception and shows it; call it at the six sites instead of `_ =`.

**Rule** — review-standards `reference/exceptions.md` §Async and cancellation; dotnet-async *General rules*.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- Built after `EXC-01` (`CODE-REVIEW-EC96`), whose handler would see such a task only at garbage
  collection.
- `IUserFeedback.Error(message, exception)` already logs the exception: a second logger would log it
  twice.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. `Services/TaskExtensions.cs`: an extension block on `Task` with a member that awaits it, ignores
   cancellation, and reports any other fault through `IUserFeedback.Error`.
2. Use it at the six sites of the finding. The drop in `ProjectsPageView` goes through a ViewModel
   method that starts and observes the move, so the view needs no service.
3. `PageNavigator`'s discarded navigation tasks are checked against the same rule.
4. Tests: fault reported once, cancellation silent, success silent.

## Acceptance criteria

- No `_ = …Async(` discards a task in `src/Enigma.WorkTracker.Desktop`.
- A reload that throws an unlisted exception shows a message and leaves a log line.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- The reload loop itself: `SOLID-05` (`CODE-REVIEW-0252`).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Pass a logger to the helper, as the review suggests? | No, `IUserFeedback` only | `UserFeedback.Error` logs with the exception already | Both (the failure would be logged twice) |
