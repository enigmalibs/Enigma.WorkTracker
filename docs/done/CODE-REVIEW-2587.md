# CODE-REVIEW-2587 — [Medium] Failed storage copy left half

## Summary

A storage copy adds the four collections in one operation of the target, `InsertAllAsync`: they all arrive,
or the target stays empty and the copy can be tried again.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Storage/Json/`: `IPendingChange.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-2587.md`;
  `src/Enigma.WorkTracker.Core/Storage/`: `IWorkTrackerStore.cs`, `StorageSwitchService.cs`,
  `StorageTransferService.cs`, `UnavailableWorkTrackerStore.cs`;
  `src/Enigma.WorkTracker.Core/Storage/Json/`: `JsonFileCollection.cs`, `JsonWorkTrackerStore.cs`;
  `src/Enigma.WorkTracker.Core/Storage/Sql/`: `SqlRepository.cs`, `SqlWorkTrackerStore.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Exchange/`: `WorkspaceImportTests.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Fakes/`: `CountingStore.cs`, `InMemoryWorkTrackerStore.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Storage/`: `StorageTransferServiceTests.cs`,
  `UnavailableWorkTrackerStoreTests.cs`, `WorkTrackerStoreContractTests.cs`

## Deviations & follow-ups

- In the JSON store the four temporary files are written first, and only then renamed over the real ones, so
  a full disk or a cancellation touches no file. If a rename fails, the files already replaced are written
  back; if that fails as well it is logged, and the first failure is the one reported.
- `InsertAllAsync` takes the `WorkspaceData` record the import and the export already use, which makes the
  storage namespace refer to the exchange one.
- If the copy succeeds and saving the settings then fails, the target keeps the data: the next attempt has to
  be made without copying.
- Not run here: the same contract tests against SQL Server, PostgreSQL and MySQL, which need a server.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1252 total, 1153 passed, 99 skipped, 0 failed.
- New contract tests on JSON and SQLite: success, a failure in the last collection followed by a successful
  retry, a cancellation while the last collection is read. For JSON also a rename that fails after three.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
