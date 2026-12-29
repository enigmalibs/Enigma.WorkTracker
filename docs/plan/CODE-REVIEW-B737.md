# CODE-REVIEW-B737 — [Medium] Locator tests red on Linux

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-b737-portable-paths`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `TEST-02`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

The unit tests are green on Linux and on Windows.

## Finding

**Two locator tests pass on Windows only: the suite is red on Linux**

**Locations**
- `tests/Enigma.WorkTracker.Assistant.UnitTests/Cli/ClaudeCliLocatorTests.cs:33`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/Cli/ClaudeCliLocatorTests.cs:41`

**Why it matters** — both tests register their files as `C:\bin\claude.exe` while `ClaudeCliLocator` builds its candidates with `Path.Combine` (`src/Enigma.WorkTracker.Assistant/Cli/ClaudeCliLocator.cs:65`), which gives `C:\bin/claude.exe` on Linux, so the fake lookup misses. `dotnet test` exits non-zero on the Linux build machine, and a red baseline hides the next real failure. A neighbouring test with the same constraint already says `Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows paths.")` (`ClaudeCliArgumentsTests.cs:72`).

**Recommended fix** — build the registered file names with `Path.Combine`, as the expected values and line 13 of the same file already do, so both tests run on every OS; a skip guard is the fallback.

**Rule** — review-standards `reference/tests.md` §Isolation and determinism.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `ClaudeCliLocator` builds its candidates with `Path.Combine`; the two tests register
  `C:\bin\claude.exe` as a literal.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. In both tests, build the registered file names with `Path.Combine`, as the expected values
   already do.
2. Check `BrowserLocatorTests` for the same mistake.

## Acceptance criteria

- Both tests pass on Linux, without a skip.
- The locator itself does not change.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- Any change to `ClaudeCliLocator`.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Fix or skip off Windows? | Fix the paths | The review's first choice: the search order is worth testing on every system | `Assert.SkipUnless(OperatingSystem.IsWindows())` |
