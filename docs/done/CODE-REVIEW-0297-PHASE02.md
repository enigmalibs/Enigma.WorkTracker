# CODE-REVIEW-0297-PHASE02 — [Medium] Use them in import, copy and delete

## Summary

The import, the storage copy and both multiple deletes call the repository once per collection: one file
write in the JSON store, one transaction in the SQL store, however many items there are.

## Files/modules touched

- Created: `tests/Enigma.WorkTracker.Core.UnitTests/Fakes/`: `CountingStore.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-0297.md`;
  `src/Enigma.WorkTracker.Core/Exchange/`: `WorkspaceExchangeService.cs`;
  `src/Enigma.WorkTracker.Core/Services/`: `FollowUpService.cs`, `TaskService.cs`;
  `src/Enigma.WorkTracker.Core/Storage/`: `StorageTransferService.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Exchange/`: `WorkspaceImportTests.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Services/`: `FollowUpServiceTests.cs`, `TaskServiceTests.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Storage/`: `StorageTransferServiceTests.cs`

## Deviations & follow-ups

- One expectation of the import tests changed, against the plan's "same expectations": a failure among the
  tasks now stores none of them, where it kept those written before it. Projects and topics written earlier
  stay, as documented, and importing again finishes the work.
- A multiple delete that fails deletes nothing, so it has nothing to notify any more.
- Reordering still updates its siblings one by one; the finding does not name it.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1236 total, 1146 passed, 90 skipped, 0 failed.
- `CountingStore` counts the writes per collection: an import that mixes new and stored items, a copy, and
  both deletes make one each.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
