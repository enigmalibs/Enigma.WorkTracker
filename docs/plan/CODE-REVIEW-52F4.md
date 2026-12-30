# CODE-REVIEW-52F4 — [Low] Desktop async without a token

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-52f4-desktop-tokens`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `ASYNC-01`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

Desktop's asynchronous interfaces accept a token and pass it to Core.

## Finding

**Desktop's async interfaces take no `CancellationToken`**

**Locations**
- `src/Enigma.WorkTracker.Desktop/Navigation/IPageNavigator.cs:19`
- `src/Enigma.WorkTracker.Desktop/Navigation/IPageNavigator.cs:22`
- `src/Enigma.WorkTracker.Desktop/Services/IWorkspaceEditor.cs:14-39`
- `src/Enigma.WorkTracker.Desktop/Services/IWorkspaceExchanger.cs:11`
- `src/Enigma.WorkTracker.Desktop/Services/IWorkspaceExchanger.cs:17`
- `src/Enigma.WorkTracker.Desktop/Services/IAboutDialogService.cs:9`
- `src/Enigma.WorkTracker.Desktop/Services/IUserFeedback.cs:24`
- `src/Enigma.WorkTracker.Desktop/Services/IUserFeedback.cs:27`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicTasksViewModel.cs:118`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicTimelineViewModel.cs:116`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicPaneViewModel.cs:49`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:142`
- `src/Enigma.WorkTracker.Assistant/Cli/ProcessRunner.cs:44`

**Why it matters** — Core and Assistant accept and pass a token everywhere; the Desktop layer consistently does not, so a load started for a page the user has already left runs to its end and a long import cannot be cancelled from the UI. A consistent divergence, hence one Low finding.

**Recommended fix** — add `CancellationToken cancellationToken = default` as the last parameter of these members and pass it down to the Core calls; pages cancel their token source in `OnDisappearingAsync`.

**Rule** — dotnet-async *CancellationToken*.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- Built late: the earlier items move most of these members.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. `CancellationToken cancellationToken = default` as the last parameter of the members of the
   finding, passed down to every call that takes one.
2. The list pages cancel their load when the page is left; a cancelled load shows no error.
3. `IRunningProcess.ReadErrorAsync` takes a token too.
4. Tests: leaving a page cancels its load.

## Acceptance criteria

- Every `Task`-returning member of a Desktop interface takes a token.
- No cancellation shows or logs an error.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- A Cancel button on the import.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Cancel a save when the page is left? | No, only loads | A write in progress must finish | Cancelling everything |
