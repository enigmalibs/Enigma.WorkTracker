# CODE-REVIEW-73A7 — [Low] System clock read directly

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-73a7-inject-clock`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `SOLID-04`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

Every date in the product code comes from the injected `TimeProvider`.

## Finding

**Two call sites read the system clock although `TimeProvider` is registered**

**Locations**
- `src/Enigma.WorkTracker.Desktop/Services/WorkspaceExchanger.cs:65`
- `src/Enigma.WorkTracker.Core/Settings/JsonAppSettingsStore.cs:54`

**Why it matters** — the export file name and the name of a set-aside settings file come from `DateTime.Today` and `DateTime.Now`. They are the only two places that bypass the injected clock, and tests of those paths cannot pin the date.

**Recommended fix** — inject `TimeProvider` into both classes and use `GetLocalNow()`.

**Rule** — dotnet-di-design (clocks arrive by constructor injection).

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `TimeProvider.System` is registered by Core.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. `WorkspaceExchanger` (or the class that names the export file by then) and `JsonAppSettingsStore`
   take a `TimeProvider` and use `GetLocalNow()`.
2. Tests pin the export file name and the set-aside name.

## Acceptance criteria

- No `DateTime.Now`, `DateTime.Today` or `DateTimeOffset.Now` in `src/`.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Local or UTC for the names? | Local, as today | The user reads them | UTC |
