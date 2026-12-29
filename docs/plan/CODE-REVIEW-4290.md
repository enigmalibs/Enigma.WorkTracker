# CODE-REVIEW-4290 — [Medium] Failed page load not logged

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-4290-log-load-failures`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `LOG-01`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

A page that cannot load leaves the exception in the log.

## Finding

**A failed load is shown on the page but never logged**

**Locations**
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:223-226`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TopicPageViewModel.cs:162-165`

**Why it matters** — every other failure goes through `IUserFeedback.Error`, which logs the exception (`Services/UserFeedback.cs:47`). These two set `LoadError` from `exception.Message` and drop the exception, so the most likely storage failure — a main page that cannot load — leaves no stack trace and no inner exception in the log file.

**Recommended fix** — inject a logger into both ViewModels, or route both through the shared reloader of SOLID-05, and call `LogError` with the exception as first argument before setting `LoadError`.

**Rule** — review-standards `reference/logging.md` §Exceptions in logs, §Boundaries.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- Built after `SOLID-05` (`CODE-REVIEW-0252`): both pages share one reloader.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. The reloader takes a logger and calls `LogError` with the exception as first argument before
   setting the error state.
2. The dashboard's query failure is checked against the same rule.
3. Tests with a recording logger.

## Acceptance criteria

- A `StorageException` during a reload of either page gives one `Error` entry with the exception,
  and the page still shows its message.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- The wording shown to the user: `EXC-03` (`CODE-REVIEW-B113`).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Log in the pages or in the reloader? | In the reloader | One place, and no fifth constructor parameter | A logger in each ViewModel |
