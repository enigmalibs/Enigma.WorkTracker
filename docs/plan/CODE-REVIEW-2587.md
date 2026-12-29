# CODE-REVIEW-2587 — [Medium] Failed storage copy left half

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-2587-atomic-copy`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `EXC-05`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

A storage copy either completes or leaves the target empty, so it can be tried again.

## Finding

**A storage copy that fails midway leaves a half-filled target that the retry refuses**

**Locations**
- `src/Enigma.WorkTracker.Core/Storage/StorageTransferService.cs:17-23`
- `src/Enigma.WorkTracker.Core/Storage/StorageTransferService.cs:27-48`

**Why it matters** — `CopyAllAsync` inserts projects, topics, tasks and follow-ups one by one, with no transaction and no clean-up. If the connection drops or the user cancels halfway, the new storage keeps the rows written so far; the next attempt stops at the "already holds data" check, and the user has to empty a database by hand to try again. The source is untouched, so nothing is lost.

**Recommended fix** — make the copy all-or-nothing: a unit of work on `IWorkTrackerStore` (one transaction in the SQL stores, one write per collection in the JSON store — the batch API of PERF-02), or on failure delete what this run inserted before rethrowing.

**Rule** — review-standards *Severities* (a failure path with user-visible impact); `reference/performance.md` §I/O and data access (one unit of work).

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- Built after `PERF-02` (`CODE-REVIEW-0297`): each collection is already written as a batch.
- A dropped connection also prevents any clean-up afterwards.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. `IWorkTrackerStore` gets one operation that inserts projects, topics, tasks and follow-ups
   together: one transaction in the SQL store; in the JSON store the four files, restored when one
   write fails.
2. `StorageTransferService` uses it.
3. Contract tests: success, failure in the last collection leaves the store empty, a retry works,
   cancellation.

## Acceptance criteria

- After a failure or a cancellation in any collection the target holds nothing, on JSON and SQLite.
- The retry succeeds.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- Making the import atomic: it is documented as resumable.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Transaction or clean-up after a failure? | Transaction | Clean-up needs the connection that just failed | Deleting what was inserted |
