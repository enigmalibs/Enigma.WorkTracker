# FEATURE-1AE3-PHASE03 — Import service: create or update by id

## Summary

`IWorkspaceExchangeService.ImportAsync` writes exchanged data to the store, matching by id only: an
unknown id is created, a stored id is replaced by the given version (timestamps included), nothing is
deleted. Existing projects and topics keep their position; new ones go after the stored ones in the
given order, and a topic the data moves to another project goes last there. Invalid data and names held
by another stored item are refused before any write. Without a transaction, parents are written first
(projects, topics, tasks, follow-ups), so a failure half-way leaves a valid tree and a second import
finishes the job. One change notification per written item is raised after the lock is released, also
after a failure. `ExchangeCounts` and `ImportResult` report what was created and updated.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Exchange/ExchangeCounts.cs`, `ImportResult.cs`
- Modified: `src/Enigma.WorkTracker.Core/Exchange/WorkspaceExchangeService.cs`
- Created: `tests/Enigma.WorkTracker.Core.UnitTests/Exchange/WorkspaceImportTests.cs`,
  `WorkspaceExchangeRoundTripTests.cs`
- Modified: `tests/Enigma.WorkTracker.Core.UnitTests/Exchange/WorkspaceExchangeServiceTests.cs` (the
  constructor's new notifier)
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-1AE3.md`

## Deviations & follow-ups

- None from the plan.
- The name-clash checks run only once the data is valid: they read names and parents the validator
  guarantees, so invalid data reports its validation errors first, and the clashes on the next try.
- A cancellation half-way is not logged as an error (it is not a write failure); the items written
  before it are still notified, and importing again finishes the job.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Project named in a topic clash | The file's version of the project | The name the project will have once imported, which is what the user sees in the dialog |
| An update that finds the item gone | Insert the same prepared item (its position included) | The plan's rule; the position was already chosen for it |
| Constructor order | `(store, writeLock, notifier, logger)` | Data dependencies first, the logger last, as the other services |

## Build/test evidence

- Baseline: the run's, recorded in `docs/done/FEATURE-1AE3-PHASE01.md` (clean: 0 warnings, 0 failures).
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings / 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 821 total, 745 passed, 76 skipped, 0 failed (first
  run, no fix cycle).
- Tests added (13): `WorkspaceImportTests` — into an empty store (counts, records, positions renumbered,
  event order); the same data again (all updated, store unchanged); an update replacing every field and
  keeping the position; new and moved items placed last; absent items untouched; project and topic name
  clashes refused with nothing written and no event; two projects swapping names; an unclosed selection;
  a write failure half-way (a decorator failing the second task insert) then a finishing re-import;
  follow-up dates normalized (seconds, UTC); the lock wait. `WorkspaceExchangeRoundTripTests` — JSON
  store → file → SQLite → file → JSON store with equal records.
- Documentation sweep: no UI yet; nothing user-facing is stale.
