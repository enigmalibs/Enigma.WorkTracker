# CODE-REVIEW-0297-PHASE01 — [Medium] Batch members on the repositories

## Summary

`IRepository<T>` has three batches: insert many, save many (replace what is stored, add the rest) and delete
many. The JSON store writes its file once per batch, the SQL store uses one connection and one transaction.
Either way a batch that fails or is cancelled changes nothing.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Storage/Sql/`: `SqlRepository.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-0297.md`;
  `src/Enigma.WorkTracker.Core/Storage/`: `IRepository.cs`, `UnavailableWorkTrackerStore.cs`;
  `src/Enigma.WorkTracker.Core/Storage/Json/`: `JsonFileCollection.cs`;
  `src/Enigma.WorkTracker.Core/Storage/Sql/`: `SqlWorkTrackerStore.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Exchange/`: `WorkspaceImportTests.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Fakes/`: `InMemoryWorkTrackerStore.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Storage/`: `UnavailableWorkTrackerStoreTests.cs`,
  `WorkTrackerStoreContractTests.cs`; `tests/Enigma.WorkTracker.Core.UnitTests/Storage/Json/`:
  `JsonWorkTrackerStoreTests.cs`

## Deviations & follow-ups

- "Update many" became "save many": an import mixes new and stored items, and two batches would have written
  the file twice. Save many and delete many return the ids they added or removed, which the change
  notifications need.
- The JSON collection applies every change to a copy, writes it, and only then keeps it. That one rule
  replaced the four hand-written roll-backs.
- The four SQL repositories share a base class, `SqlRepository`; each keeps its columns and its mapping.
- Three `await using` in the touched code now have `ConfigureAwait(false)`.
- Not run here: the same contract tests against SQL Server, PostgreSQL and MySQL, which need a server.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1232 total, 1142 passed, 90 skipped, 0 failed.
- New contract tests on JSON and SQLite: the batches in the four repositories, a duplicate in the middle of
  a batch, a cancelled batch, a failed file write.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
