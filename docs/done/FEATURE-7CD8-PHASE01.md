# FEATURE-7CD8-PHASE01 — JSON file storage

## Summary

Ported Beacon's JSON storage over the four WorkTracker collections. `JsonWorkTrackerStore` keeps
`projects.json`, `topics.json`, `tasks.json` and `follow-ups.json` in one folder. Each file is
`{ "schemaVersion": 1, "items": [...] }`, written camelCase and indented, with enums as strings, and
replaced whole through a temporary file.

`JsonFileCollection<T>` gains `DeleteWhereAsync`, which does one write and rolls back on failure. The
`DeleteByProjectAsync` and `DeleteByTopicAsync` cascades use it. The store contract tests were rewritten
for the four repositories and run on JSON.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Core/Storage/Json/JsonFileCollection.cs`, `JsonWorkTrackerStore.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/Storage/WorkTrackerStoreContractTests.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/Storage/Json/JsonWorkTrackerStoreTests.cs`

Modified: `docs/roadmap.md`, `docs/plan/FEATURE-7CD8.md`.

## Deviations & follow-ups

- Step 1 (`StorageException`) was already done: the file was ported early in FEATURE-4B5E-PHASE01.
- Tasks are compared with a helper, `AssertSameTask`, instead of `Assert.Equivalent(…, strict: true)`.
  It compares the tags by value and in order, and everything else by record equality. That is stricter
  than `Equivalent`, which ignores collection order and treats some value types by their properties.
- Follow-up for PHASE03: the contract test `GetAll_KeepsTheInsertionOrder_InEveryRepository`
  follows the plan. A plain `SELECT` returns rows in insertion order on JSON and SQLite, but SQL Server
  and MySQL (InnoDB) return them in clustered-key (GUID text) order. The plan has no column that
  records insertion order. PHASE03 has to settle this for the server engines.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Rollback of a failed `DeleteWhereAsync` | Re-insert the removed items in ascending original index order | Each insert then lands at its original position; a test proves the order is kept |
| Concurrency of `DeleteWhereAsync` | Under the collection's existing semaphore | Same rule as every other mutation of the collection |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: 0 warnings, 0 errors.
- `dotnet test`: total 202, succeeded 202, failed 0, skipped 0 (35 new tests).
- Stored form, checked by reading the file a test writes
  (`WrittenFiles_AreIndentedJson_WithSchemaVersion1_StringEnums_TagArrays_AndZonelessOccurredAt`):
  - each of the four files has `schemaVersion` 1;
  - `tags` is a JSON array;
  - `occurredAt` reads `2026-12-12T14:37:00`, with no zone suffix.
- The contract covers, for each repository:
  - insert then get, and get of an unknown id;
  - update and delete of a known and of an unknown id;
  - insertion order, and data present after reopening.
- It also covers:
  - the two cascade deletes with their counts;
  - tasks with zero and with five tags;
  - text with accents, emoji, quotes and line breaks;
  - a 500 000-character description;
  - the three precisions, every status × priority, and null optional values.
- A dedicated test proves that a failed `DeleteWhereAsync` write leaves the collection unchanged and in
  order.
