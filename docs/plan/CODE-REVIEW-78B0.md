# CODE-REVIEW-78B0 — [Low] Two misleading security texts

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-78b0-security-texts`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `SEC-03`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

Neither text leads a user to a worse security choice.

## Finding

**Two texts users rely on for a security decision mislead**

**Locations**
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/StorageSettingsViewModel.cs:58`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantFileAccessSettingsViewModel.cs:21`

**Why it matters** — the only SQL Server example offered contains `TrustServerCertificate=True`, which teaches users to switch certificate validation off for remote servers as well; the confirmation for unlimited file access speaks of "your Windows account" on Linux and macOS too.

**Recommended fix** — show the example without `TrustServerCertificate`, with a note for local test servers; say "your account", as the description at line 78 of the same file already does.

**Rule** — review-standards `reference/security.md` §Transport and crypto.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- The file-access description already says "your account".

## Steps

1. The SQL Server example loses `TrustServerCertificate=True`; a note says when a local test server
   needs it.
2. The confirmation for unlimited access says "your account".
3. Tests on both texts; the README's example is checked.

## Acceptance criteria

- `TrustServerCertificate` appears only in the note.
- No text names Windows on every system.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Drop the option entirely? | Keep it as a note | A local server with a self-signed certificate is a common first try | No mention |
