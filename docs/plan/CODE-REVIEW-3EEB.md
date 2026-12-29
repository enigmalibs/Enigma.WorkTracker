# CODE-REVIEW-3EEB — [Low] Lock tests wait 50 ms

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-3eeb-observable-wait`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `TEST-04`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

The two lock tests prove that the call waits for the lock.

## Finding

**Two lock tests assert "not finished after 50 ms"**

**Locations**
- `tests/Enigma.WorkTracker.Core.UnitTests/Exchange/WorkspaceExchangeServiceTests.cs:267`
- `tests/Enigma.WorkTracker.Core.UnitTests/Exchange/WorkspaceImportTests.cs:272`

**Why it matters** — a delay followed by `Assert.False(task.IsCompleted)` cannot fail by accident — which is why this is Low and not the checklist's Medium — but it passes just as well when the call needs more than 50 ms for any other reason, so the test proves less than its name says.

**Recommended fix** — make the wait observable: a fake store whose first call completes a `TaskCompletionSource`; assert that it has not been reached while the lock is held, release the lock, then await the result.

**Rule** — review-standards `reference/tests.md` §Isolation and determinism.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `InMemoryWorkTrackerStore` is the fake store of the Core tests.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. The fake store signals its first call; the tests assert that it was not reached while the lock is
   held, release the lock, then await the result.

## Acceptance criteria

- No `Task.Delay` in the two tests.
- Removing the lock from the service makes both fail (tried once by hand).
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Signal from the store or from the lock? | From the store | It shows what matters: no data was touched | A test hook in `DataWriteLock` |
