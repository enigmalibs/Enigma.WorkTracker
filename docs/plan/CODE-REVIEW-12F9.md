# CODE-REVIEW-12F9 — [Medium] Queries load whole tables

**Status:** IN PROGRESS
**Type:** CODE-REVIEW
**Branch:** one per phase — `review/code-review-12f9-phase01-scoped-queries`, `review/code-review-12f9-phase02-use-scoped-queries`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `PERF-01`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

Listing one topic, computing the reminders and counting the workspace read only the rows and columns
they need.

## Finding

**Every query loads whole tables and filters them in memory**

**Locations**
- `src/Enigma.WorkTracker.Core/Storage/IRepository.cs:15`
- `src/Enigma.WorkTracker.Core/Services/FollowUpService.cs:59-61`
- `src/Enigma.WorkTracker.Core/Services/TaskService.cs:60-62`
- `src/Enigma.WorkTracker.Core/Services/TaskService.cs:249`
- `src/Enigma.WorkTracker.Core/Services/TopicService.cs:62-63`
- `src/Enigma.WorkTracker.Core/Services/TopicService.cs:78`
- `src/Enigma.WorkTracker.Core/Services/TopicService.cs:93`
- `src/Enigma.WorkTracker.Core/Services/TopicService.cs:126`
- `src/Enigma.WorkTracker.Core/Services/TopicService.cs:157`
- `src/Enigma.WorkTracker.Core/Services/ProjectService.cs:56`
- `src/Enigma.WorkTracker.Core/Services/ProjectService.cs:71`
- `src/Enigma.WorkTracker.Core/Services/ProjectService.cs:103`
- `src/Enigma.WorkTracker.Core/Services/ProjectService.cs:131`
- `src/Enigma.WorkTracker.Core/Services/ProjectService.cs:162`
- `src/Enigma.WorkTracker.Core/Services/WorkspaceService.cs:42-45`
- `src/Enigma.WorkTracker.Core/Reminders/ReminderService.cs:37-39`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TopicPageViewModel.cs:181`

**Why it matters** — the repository interface offers `GetAllAsync` and a lookup by id only, so listing one topic's tasks, computing the reminders or finding the one topic of the open page reads all projects, topics, tasks and follow-ups — descriptions of up to 500,000 characters included — and every data change triggers those reads again on the open pages. Harmless with a small JSON store; with a PostgreSQL, SQL Server or MySQL database over a network the cost grows with the whole history.

**Recommended fix** — add parent-scoped queries to the repositories (by topic, by project, and a list projection without `Description`), implemented with a `WHERE` in the SQL store and an in-memory filter in the JSON store; have the services and `TopicPageViewModel` use them.

**Rule** — review-standards `reference/performance.md` §I/O and data access.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `IRepository` says filtering and sorting live in the services, so every provider behaves the same:
  text search, sorting and rules stay there.
- Descriptions go up to 500,000 characters.
- No behaviour, text or file format changes beyond what the objective says.

## PHASE01 — Scoped queries on the repositories

**Status:** DONE

### Steps

1. By parent: topics of a project, tasks and follow-ups of a topic. Without descriptions: the open
   tasks for the reminders, and the counts per topic for the overview.
2. SQL: a `WHERE` or `GROUP BY`. JSON: a filter in memory under the lock.
3. Contract tests on every engine; the unavailable store and the fake follow.

### Acceptance criteria

- Each new member has contract tests that pass on JSON and SQLite.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE02 — Services and topic page use them

**Status:** TODO

### Steps

1. `TaskService`, `FollowUpService`, `TopicService`, `ProjectService`, `WorkspaceService`,
   `ReminderService` and `TopicPageViewModel` use the narrowest query that answers them.
2. Tests that a topic-scoped list and the reminders no longer call `GetAllAsync` on tasks and
   follow-ups.

### Acceptance criteria

- Opening a topic reads that topic's tasks and follow-ups only.
- Every service test passes with the same expectations.
- What still reads a whole table is listed in the completion record, with the reason.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- Database indexes: `CREATE INDEX` is not idempotent on every engine and needs its own migration.
- Paging.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Push text search to SQL? | No | Case and accent rules differ per engine; the services keep one behaviour | `LIKE` / full-text |
