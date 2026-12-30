# CODE-REVIEW-D4D0 — [Medium] Integration tests among units

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-d4d0-integration-projects`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `TEST-03`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

The unit-test projects need nothing external; what needs a server, Claude Code or a browser lives in
integration-test projects run on purpose.

## Finding

**Tests that need a database server, a live Claude Code or a browser live in the `*.UnitTests` projects**

**Locations**
- `tests/Enigma.WorkTracker.Core.UnitTests/Storage/Sql/PostgreSqlWorkTrackerStoreTests.cs:6`
- `tests/Enigma.WorkTracker.Core.UnitTests/Storage/Sql/SqlServerWorkTrackerStoreTests.cs:6`
- `tests/Enigma.WorkTracker.Core.UnitTests/Storage/Sql/MySqlWorkTrackerStoreTests.cs:6`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/LiveClaudeCliTests.cs:23`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/Tools/HeadlessBrowserPdfConverterTests.cs:135`

**Why it matters** — 78 of 917 tests — the whole store contract on three server engines, the real CLI turns, the real PDF conversion — are skipped unless an environment variable is set. The default run, the one a dev and `/build` rely on, never executes them and reports them as skips mixed into the unit results; nothing in the repository says who runs them, or when.

**Recommended fix** — move them to `tests/Enigma.WorkTracker.Core.IntegrationTests` and `tests/Enigma.WorkTracker.Assistant.IntegrationTests`, keeping their skip conditions, so the unit projects are green without skips and the integration projects are run on purpose, by a documented command or a CI job with service containers.

**Rule** — review-standards `reference/tests.md` §Isolation and determinism; xunit-v3 *Naming*.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- The store contract (`WorkTrackerStoreContractTests`) is shared: JSON and SQLite run it as unit
  tests, the three servers as integration tests.
- `README.md` (*Tests that need something external*) and `docs/RELEASE.md` describe the current
  layout.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. `tests/Enigma.WorkTracker.Core.IntegrationTests`: the three server test classes and
   `ServerStoreContractTests`, with the contract and its helpers linked from the unit project.
2. `tests/Enigma.WorkTracker.Assistant.IntegrationTests`: `LiveClaudeCliTests` and the real print of
   `HeadlessBrowserPdfConverterTests`.
3. Both in the `.slnx`, so they always compile; `InternalsVisibleTo` where a moved test needs it;
   the environment variables and skip reasons unchanged. A run where everything is skipped must not
   make `dotnet test --solution` fail.
4. README and RELEASE.md: the projects, and the command that runs each group.

## Acceptance criteria

- The unit projects report no skip for a server, Claude Code or a browser.
- The number of tests over the solution does not change.
- `dotnet test --solution Enigma.WorkTracker.slnx` exits 0 on a machine with nothing external.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- A CI job with service containers: the repository has no CI.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Keep them in the solution? | Yes | They must keep compiling with the code they test | Outside the `.slnx` (they would rot) |
| Share the contract how? | Linked source files | One definition, no third project | A shared test library; a copy |
