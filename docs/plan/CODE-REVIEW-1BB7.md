# CODE-REVIEW-1BB7 — [Low] Start log lacks configuration

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-1bb7-startup-line`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `LOG-03`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

The start of the log says what ran.

## Finding

**Startup logs "started" but not the effective configuration**

**Locations**
- `src/Enigma.WorkTracker.Desktop/App.axaml.cs:60`

**Why it matters** — a log file sent by a user does not say which version ran, which storage provider and data folder were active, or the assistant's file-access mode: the first things needed to read the rest of it.

**Recommended fix** — one `Information` line after `settings.Load()` with the version, the storage provider kind, the root folder and the assistant mode — never the connection string or the key.

**Rule** — review-standards `reference/logging.md` §Boundaries.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `App` logs "Enigma.WorkTracker started." after loading the settings.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. One `Information` line after `settings.Load()`: version, storage provider, root folder, assistant
   file access and sign-in kind.
2. Never the connection string, a key or the database's name.
3. The text is built by a testable function; a test asserts that secrets are absent.

## Acceptance criteria

- A new log starts with that line; it holds no secret.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Log the sign-in kind too? | Yes | It decides which errors to expect; it is not a secret | File access only |
