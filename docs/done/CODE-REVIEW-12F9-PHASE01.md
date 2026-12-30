# CODE-REVIEW-12F9-PHASE01 — [Medium] Scoped queries on the repositories

## Summary

The repositories answer the questions the services ask: the topics of a project, the tasks and follow-ups of
a topic, the tasks without their descriptions, and the counts per topic. The SQL store uses a `WHERE` or a
`GROUP BY`, the JSON store filters in memory. Nothing uses them yet: that is the next phase.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Storage/`: `TaskCount.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-12F9.md`;
  `src/Enigma.WorkTracker.Core/Storage/`: `Repositories.cs`, `UnavailableWorkTrackerStore.cs`;
  `src/Enigma.WorkTracker.Core/Storage/Json/`: `JsonFileCollection.cs`, `JsonWorkTrackerStore.cs`;
  `src/Enigma.WorkTracker.Core/Storage/Sql/`: `Rows.cs`, `SqlRepository.cs`, `SqlWorkTrackerStore.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Exchange/`: `WorkspaceImportTests.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Fakes/`: `InMemoryWorkTrackerStore.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Storage/`: `UnavailableWorkTrackerStoreTests.cs`,
  `WorkTrackerStoreContractTests.cs`

## Deviations & follow-ups

- The tasks without descriptions can include the closed ones: the list of tags needs them too.
- The counts of tasks are per topic and status. Which status is closed stays a rule of the domain, not SQL.
- Not run here: the same contract tests against SQL Server, PostgreSQL and MySQL, which need a server.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1267 total, 1159 passed, 108 skipped, 0 failed.
- New contract tests on JSON and SQLite for each member, with complete items, order and unknown parents.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
