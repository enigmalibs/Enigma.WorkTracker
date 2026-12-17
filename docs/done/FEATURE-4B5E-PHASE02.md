# FEATURE-4B5E-PHASE02 — Project & topic services

## Summary

Added `ProjectService`, `TopicService` and `WorkspaceService` in Core, following Beacon's
`CategoryService`: every write takes the shared `DataWriteLock` before reading what it validates and
releases it in `finally`; names are trimmed and unique (ignoring case, archived items counted —
per project for topics); new items go last; `MoveAsync` clamps and renumbers from 0; deletes cascade
children first and raise one notification; `WorkspaceService` builds the project → topic tree with
open/closed task and follow-up counts.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Core/Services/ProjectService.cs`, `TopicService.cs`, `WorkspaceService.cs`,
  `SortOrdering.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/Fakes/Entities.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/Services/ProjectServiceTests.cs`, `TopicServiceTests.cs`,
  `WorkspaceServiceTests.cs`

Modified: `docs/roadmap.md`, `docs/plan/FEATURE-4B5E.md`.

## Deviations & follow-ups

- `MoveAsync` raises **one** `Updated` notification, for the item the caller moved, and none when
  nothing changed. Beacon's `CategoryService` notified every renumbered sibling; the plan's rule
  "one notification per call" wins. Listeners reload on any change, so they still see the new order.
- Renumbered siblings keep their `UpdatedAt`: the order is layout, not content.
- The move logic shared by projects and topics lives in a new internal `SortOrdering.MoveAsync`.
- `TopicService.GetAllAsync` without `includeArchived` also leaves out the topics of archived projects
  (the same rule `TaskQuery` applies to tasks). `GetByProjectAsync` only filters archived topics, and
  returns an empty list for an unknown project.
- An unknown project in a topic draft is a validation error ("The project does not exist."), as
  Beacon reports an unknown category; an unknown topic id is a `KeyNotFoundException`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Notifications of a move | One `Updated` for the moved item | The plan's "one notification per call" rule |
| `UpdatedAt` of renumbered siblings | Unchanged | Reordering is not an edit of the sibling |
| Topics of archived projects in `TopicService.GetAllAsync()` | Hidden | Consistent with `TaskQuery` and the overview |
| Shared helper for test entities | `Fakes/Entities.cs` | The delete and overview tests seed whole trees directly in the store |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: 0 warnings, 0 errors.
- `dotnet test`: total 61, succeeded 61, failed 0, skipped 0 (33 new tests).
- Covered: create places last; duplicate refused ignoring case and counting archived; same topic name
  in two projects; unknown id → `KeyNotFoundException`; move clamps (`int.MinValue`/`int.MaxValue`)
  and renumbers; moving a topic to another project (placed last, name checked there); project delete
  removes topics, tasks and follow-ups, keeps other projects, returns `(2, 3, 1)` and raises one
  notification; overview counts and hides archived items by default.
- By inspection: three constructors with at most four parameters; every write method waits on
  `DataWriteLock` before its first read and releases it in `finally`.
