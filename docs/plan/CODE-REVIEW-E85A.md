# CODE-REVIEW-E85A — [Medium] Statics with state or process

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-e85a-restart-service`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `SOLID-03`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

Restarting the application is an injected service, and the icon lookup holds no mutable state.

## Finding

**Static helpers hold state and start a process**

**Locations**
- `src/Enigma.WorkTracker.Desktop/Presentation/KindIcons.cs:12`
- `src/Enigma.WorkTracker.Desktop/Services/AppRestart.cs:14-24`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/StorageSettingsViewModel.cs:229`

**Why it matters** — `AppRestart.Restart()` starts a new process and shuts the application down from a static method that a ViewModel calls directly, so the storage-switch command cannot run in a test without restarting the test host. `KindIcons` keeps a static mutable dictionary that is safe only while every caller is on the UI thread.

**Recommended fix** — register a restart service (singleton) around the current body and inject it into `StorageSettingsViewModel`; make the geometry cache of `KindIcons` a registered singleton, or fill it once and keep it read-only.

**Rule** — dotnet-di-design (no statics for state or I/O); review-standards `reference/solid.md` §Single responsibility.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `Program` still needs the constant `--restarted` before any container exists.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. `IAppRestarter` with one implementation around the current body of `AppRestart.Restart`; injected
   into `StorageSettingsViewModel`.
2. `KindIcons`: a read-only table filled once.
3. Tests: the storage switch asks for a restart exactly once after a confirmed change, never after a
   refused one or a failure.

## Acceptance criteria

- No static method starts a process or stops the application.
- `KindIcons` has no mutable static.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- Moving icons out of the ViewModels: `SOLID-09` (`CODE-REVIEW-AA03`).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where does `RestartedArgument` live? | A constant on the implementation | `Program` reads it before the host exists; a constant is no state | Injecting it |
