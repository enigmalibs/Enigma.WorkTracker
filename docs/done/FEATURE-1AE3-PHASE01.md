# FEATURE-1AE3-PHASE01 — Time-ordered ids (UUID v7)

## Summary

New projects, topics, tasks and follow-ups get a version 7 UUID made by `EntityId.New(now)`
(`Guid.CreateVersion7`), in place of a random version 4 `Guid.NewGuid()`. The 48 leading bits are the
creation time in Unix milliseconds, so ids — and their `D` text — sort by creation time, like a ULID.
The type stays `Guid` and the text form stays the 36-character `D` form: the JSON files, the SQL
columns and the assistant's tools are unchanged. Existing ids are left as they are. The README's
*Concepts* gains an **Ids** bullet.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Domain/EntityId.cs`
- Created: `tests/Enigma.WorkTracker.Core.UnitTests/Domain/EntityIdTests.cs`
- Modified: `src/Enigma.WorkTracker.Core/Services/ProjectService.cs`, `TopicService.cs`, `TaskService.cs`,
  `FollowUpService.cs`
- Modified: `tests/Enigma.WorkTracker.Core.UnitTests/Services/ProjectServiceTests.cs`,
  `TopicServiceTests.cs`, `TaskServiceTests.cs`, `FollowUpServiceTests.cs`
- Modified: `README.md`, `docs/roadmap.md`, `docs/plan/FEATURE-1AE3.md`

## Deviations & follow-ups

- None from the plan.
- The service tests read an id's timestamp through `EntityIdTests.TimestampOf` (the plan's expression,
  `Convert.ToInt64(id.ToString("N")[..12], 16)`, written once).

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Repeat the timestamp expression in five test classes? | One `internal static` helper on `EntityIdTests` | Same expression, one place; the service tests already share fakes the same way |

## Build/test evidence

- **Run baseline** (on `feature/2026-12-18-feature-1ae3-feature-1e74` at the claim commit `d89a944`,
  before any dev branch): `dotnet build Enigma.WorkTracker.slnx` 0 warnings / 0 errors;
  `dotnet test --solution Enigma.WorkTracker.slnx` 731 total, 655 passed, 76 skipped (SQL Server,
  PostgreSQL, MySQL, live Claude Code and browser tests not turned on), 0 failed. Clean baseline: no
  pre-existing warning or failure. Later devs of this run cite this record.
- This dev: `dotnet build Enigma.WorkTracker.slnx` 0 warnings / 0 errors;
  `dotnet test --solution Enigma.WorkTracker.slnx` 739 total, 663 passed, 76 skipped, 0 failed (first
  run, no fix cycle).
- Tests added (8): `EntityIdTests` (version 7, timestamp bits, two ids of one timestamp differ, text
  sorts by time); `Create_GivesATimeOrderedId` in the project, topic, task and follow-up service tests.
- `git grep -n "Guid.NewGuid" -- src/Enigma.WorkTracker.Core` prints nothing.
- Documentation sweep: the README *Concepts* bullet is the plan's own step; nothing else is stale.
