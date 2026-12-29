# CODE-REVIEW-1F06 — [Low] Silent stream and schema probes

## Summary

A line of Claude Code's output that is not the expected JSON is logged at `Debug` with its length, and the
line that ends a turn gives their number. `SchemaMigrator` logs a failed column probe at `Debug` with its
exception, through the store's logger.

## Files/modules touched

- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-1F06.md`; `src/Enigma.WorkTracker.Assistant/`:
  `ClaudeCliAssistantClient.cs`; `src/Enigma.WorkTracker.Assistant/Cli/`: `ClaudeStreamParser.cs`;
  `src/Enigma.WorkTracker.Core/Storage/Sql/`: `SchemaMigrator.cs`, `SqlWorkTrackerStore.cs`;
  `tests/Enigma.WorkTracker.Assistant.UnitTests/`: `ClaudeCliAssistantClientTests.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Storage/Sql/`: `SchemaMigratorTests.cs`

## Deviations & follow-ups

- The count on the end-of-turn line is an addition: a release build logs from `Information`, so the `Debug`
  entries alone would never be in a user's log, which is the case the finding describes.
- A line of an unknown type is not counted: Claude Code writes many that the application has no use for.
- The transaction of a migration is now disposed with `ConfigureAwait(false)`, as everywhere else in Core.
- Follow-up: nothing lets a user of a release build turn `Debug` on.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1285 total, 1177 passed, 108 skipped, 0 failed.
- `ClaudeCliAssistantClientTests`: one entry with the length, the count at the end, and none of the text at any
  level. `SchemaMigratorTests`: one entry, for the missing column only, with the exception.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
