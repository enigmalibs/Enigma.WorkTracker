# CODE-REVIEW-9733 — [Low] Blocking test constructors

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-9733-async-setup`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `TEST-05`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

No test blocks on asynchronous code.

## Finding

**Three test classes block on async code in their constructors**

**Locations**
- `tests/Enigma.WorkTracker.Core.UnitTests/Reminders/ReminderServiceTests.cs:41-42`
- `tests/Enigma.WorkTracker.Core.UnitTests/Services/TaskServiceTests.cs:31-32`
- `tests/Enigma.WorkTracker.Core.UnitTests/Services/FollowUpServiceTests.cs:32-33`

**Why it matters** — `.GetAwaiter().GetResult()` in a constructor is the blocking call the async rules forbid; it is harmless only while the fake store completes synchronously, and it ignores the test's cancellation token.

**Recommended fix** — implement `IAsyncLifetime` and move the two inserts to `InitializeAsync` (a `ValueTask` in xUnit v3), passing `TestContext.Current.CancellationToken`.

**Rule** — dotnet-async *General rules*; xunit-v3 *Writing tests*.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- xUnit v3's `IAsyncLifetime` returns `ValueTask`.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. The three classes implement `IAsyncLifetime`; the inserts move to `InitializeAsync` with the
   test's token.
2. Search the test projects for other blocking calls.

## Acceptance criteria

- No `.GetAwaiter().GetResult()`, `.Result` or `.Wait()` on a task in `tests/`.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Sites outside the finding? | Fixed too when found | Same rule, same change | Only the three classes |
