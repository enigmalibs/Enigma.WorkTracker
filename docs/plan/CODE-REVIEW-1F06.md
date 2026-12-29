# CODE-REVIEW-1F06 — [Low] Silent stream and schema probes

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-1f06-debug-traces`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `LOG-02`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

A skipped stream line and a failed column probe leave a trace.

## Finding

**Unparseable stream lines and a failed schema probe leave no trace**

**Locations**
- `src/Enigma.WorkTracker.Assistant/Cli/ClaudeStreamParser.cs:55-62`
- `src/Enigma.WorkTracker.Core/Storage/Sql/SchemaMigrator.cs:95-98`

**Why it matters** — a line of the CLI's stream that is not the expected JSON is dropped silently, so a change of the stream format shows up as an assistant that says nothing, with an empty log. `HasColumnAsync` reads any `DbException` — a timeout or a missing permission as much as a missing column — as "column absent"; the migration then fails on the `ALTER TABLE` with a misleading message.

**Recommended fix** — have the client log skipped lines at `Debug` (their length, never their content) and the probe log its exception at `Debug`, or ask the dialect for the column list instead of probing.

**Rule** — review-standards `reference/logging.md` §Boundaries; `reference/exceptions.md` §Catch blocks.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `ClaudeStreamParser` is created per turn by `ClaudeCliAssistantClient`, which has a logger.
- A line may hold the user's text: its content is never logged.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. The parser tells its caller that it skipped a line; the client logs the line's length at `Debug`.
2. `SchemaMigrator` logs a failed probe at `Debug` with its exception, through a logger the store
   gives it.
3. Tests with a recording logger; one asserts that the content is absent.

## Acceptance criteria

- A malformed line gives one `Debug` entry with its length and none of its text.
- A failed probe gives one `Debug` entry with the exception.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- Asking each engine for its column list.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Probe or ask the dialect? | Keep the probe, log it | The review allows either; the probe works on every engine | Five catalogue queries |
