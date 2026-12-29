# CODE-REVIEW-3EEB — [Low] Lock tests wait 50 ms

## Summary

The two lock tests assert that no call reached the store while the lock is held, release it, then await the
result. They no longer wait 50 ms.

## Files/modules touched

- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-3EEB.md`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Exchange/`: `WorkspaceExchangeServiceTests.cs`,
  `WorkspaceImportTests.cs`; `tests/Enigma.WorkTracker.Core.UnitTests/Fakes/`: `CountingStore.cs`

## Deviations & follow-ups

- `CountingStore`, which stood before the store already, counts every call; no new fake was needed. The store in
  memory answers at once, so without the lock the call has used it before it returns.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1304 total, 1196 passed, 108 skipped, 0 failed.
- With the two waits for the lock taken out of the service by hand, both tests fail; the service was put back.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
