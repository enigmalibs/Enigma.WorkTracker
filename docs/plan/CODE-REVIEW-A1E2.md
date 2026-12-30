# CODE-REVIEW-A1E2 — [Medium] Unreadable settings stop start

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-a1e2-settings-fallback`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `EXC-04`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

A settings file that cannot be read never stops the application, is reported once, and is never
overwritten.

## Finding

**An unreadable settings file stops the app at startup without a message**

**Locations**
- `src/Enigma.WorkTracker.Core/Settings/JsonAppSettingsStore.cs:46-58`
- `src/Enigma.WorkTracker.Desktop/App.axaml.cs:58`

**Why it matters** — `Load` handles `JsonException` only. An `IOException` or `UnauthorizedAccessException` from `File.ReadAllText` (a file locked by a sync or backup tool, permissions) or from the `File.Move` that sets a corrupt file aside escapes `settings.Load()` during framework initialisation: the process ends before the first window, and with no last-resort handler (EXC-01) nothing is logged or shown.

**Recommended fix** — catch `IOException` and `UnauthorizedAccessException` in `Load` too: log at `Error`, fall back to the defaults and expose the failure so the shell shows it once through `IUserFeedback`; refuse to overwrite the unreadable file on the next save, since it still holds the user's settings.

**Rule** — review-standards `reference/exceptions.md` §Catch blocks, §UI command handlers.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `SOLID-04` (`CODE-REVIEW-73A7`) later injects the clock used for the set-aside name in the same
  method.
- A corrupt file (`JsonException`) is already renamed and replaced by the defaults.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. `Load` also catches `IOException` and `UnauthorizedAccessException`, from the read and from the
   rename: log at `Error`, use the defaults, expose the failure on `IAppSettingsStore`.
2. After such a failure `SaveAsync` refuses with a `StorageException` that names the file and asks
   for a restart: the values in memory are the defaults, and saving them would lose the user's own.
3. The shell shows the failure once, after the start, through `IUserFeedback`.
4. Tests: an unreadable file, a failed rename, save refused, a normal load afterwards.

## Acceptance criteria

- The application starts with an unreadable `settings.json`, with one message and one log line.
- That file's content is unchanged after a save attempt.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- Merging the defaults with a partly readable file.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| When the file becomes readable again during the session? | Saves stay refused until a restart | What is in memory comes from the defaults; the restart reads the real file | Reloading silently in the middle of a session; saving the defaults over it |
