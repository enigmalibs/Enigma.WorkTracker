# CODE-REVIEW-0297 — [Medium] Bulk writes one at a time

**Status:** IN PROGRESS
**Type:** CODE-REVIEW
**Branch:** one per phase — `review/code-review-0297-phase01-batch-repositories`, `review/code-review-0297-phase02-use-batches`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `PERF-02`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

An import, a storage copy or a multiple delete writes each collection once.

## Finding

**Bulk operations write one item at a time**

**Locations**
- `src/Enigma.WorkTracker.Core/Storage/IRepository.cs:15-25`
- `src/Enigma.WorkTracker.Core/Storage/Json/JsonFileCollection.cs:308-326`
- `src/Enigma.WorkTracker.Core/Storage/Sql/SqlWorkTrackerStore.cs:89-105`
- `src/Enigma.WorkTracker.Core/Exchange/WorkspaceExchangeService.cs:329-360`
- `src/Enigma.WorkTracker.Core/Storage/StorageTransferService.cs:27-48`
- `src/Enigma.WorkTracker.Core/Services/FollowUpService.cs:213-219`

**Why it matters** — an import, a storage copy or a multiple delete of n items calls the repository n times. The JSON store serialises and replaces the whole collection file on each call, so the work grows with n squared; the SQL store opens a connection and runs one statement per item, outside any transaction (EXC-05). A workspace of a few thousand follow-ups becomes thousands of full-file rewrites or round trips.

**Recommended fix** — add batch members to the repository interface (insert many, delete many): one write of the file in the JSON store, one connection and one transaction in the SQL store; use them in the import, the storage copy and the multiple delete.

**Rule** — review-standards `reference/performance.md` §I/O and data access.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- The JSON store rewrites a collection's file at each call; the SQL store opens a connection per
  call.
- `WorkspaceExchangeService.ImportAsync` promises: parents first, and a failure half-way leaves a
  valid tree.
- No behaviour, text or file format changes beyond what the objective says.

## PHASE01 — Batch members on the repositories

**Status:** DONE

### Steps

1. `IRepository<T>`: insert many, update many and delete many, each all-or-nothing for its
   collection.
2. JSON: one file write, rolled back in memory on failure. SQL: one connection and one transaction,
   with the statement run per row.
3. The unavailable store and the in-memory fake follow; the store contract tests cover the batches
   on every engine.

### Acceptance criteria

- The contract tests pass on JSON and SQLite; a failing batch leaves the collection as it was.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE02 — Use them in import, copy and delete

**Status:** TODO

### Steps

1. `WorkspaceExchangeService.WriteAsync`, `StorageTransferService.CopyAllAsync` and both
   `DeleteManyAsync` use the batches; notifications and counts stay the same.
2. Tests that count the writes.

### Acceptance criteria

- n items cost one file write per collection in the JSON store.
- The import, copy and delete tests pass with the same expectations.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- One transaction across collections: `EXC-05` (`CODE-REVIEW-2587`).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Multi-row `INSERT`? | No, one statement per row in one transaction | Parameter limits differ per engine, and the round trips are not what costs most | Multi-row statements; bulk-copy APIs |
