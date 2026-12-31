# FEATURE-B8CF — Release 2.3.0

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-b8cf-release-2-3-0`
**Run:** feature/2026-12-31-release-2-3-0

## Objective

Prepare **2.3.0**, the release that carries the package updates of `FEATURE-93C4`. The version is set, the
release notes and the README's what's-new line are written, and the runbook's pre-flight runs in Release. The
tag, the merges, the push and the installers are printed for the user.

## Context & constraints

- An application, not a library: no `PackageId`, nothing goes to NuGet. `docs/RELEASE.md` is the runbook.
- The version lives in `Directory.Build.props` for the whole solution: 2.2.0 → **2.3.0** (the request's
  "x.y+1.z", as from 2.1.0 to 2.2.0).
- 2.2.0 is tagged, and `main` carries it.
- `RELEASENOTES.md`: `# Release notes`, one `## X.Y.Z — YYYY-MM-DD` section per release, newest first, `###`
  sub-sections by subject, a closing *Dependencies*.
- The Windows installer needs no committed profile: `buildmsi.ps1` writes it at each build.
- A build never tags, pushes, merges into `develop` or `main`, or runs `buildmsi.ps1` (it runs
  `git clean -dxf`), and never touches the user's own `~/.config/Enigma.WorkTracker`.

## Steps

1. `Directory.Build.props`: `<Version>2.3.0</Version>`.
2. `RELEASENOTES.md`: prepend `## 2.3.0 — <the date of the build>`: what a user can notice (the dialogs, what
   the libraries fixed in controls this application uses), what a user of a database server must know, then
   *Compatibility* and *Dependencies* with every `old → new`. Each statement is checked against the source or
   the library's own notes.
3. `README.md`: the what's-new line names 2.3. Any statement the release made untrue is fixed.
4. Pre-flight (Release), per `docs/RELEASE.md` §1: build, whole suite, the version read off the build;
   `packaging/linux/publish.sh`; then start the published build on two temporary homes: an empty one, and one
   that 2.2.0 wrote.
5. The completion doc ends with the commands left to the user, exactly as typed, with the tests this machine
   cannot run first.

## Acceptance criteria

- `dotnet build -c Release`: 0 warnings, 0 errors; the Release test run has no failure the baseline did not
  have.
- The built `Enigma.WorkTracker.Core.dll` and the published application report a version starting with `2.3.0`;
  both starts are still running after 8 s with no `[ERR]` or `[FTL]` line, and 2.2.0's data is unchanged.
- `RELEASENOTES.md` has a dated `2.3.0` section on top and the earlier sections are unchanged; the README
  what's-new line names 2.3.
- No outdated package is left, or it is named with the reason; no vulnerable package.
- No tag was created, nothing was pushed, `develop` and `main` are untouched.

## Out of scope

- Tagging, merging into `develop` or `main`, pushing, building the MSI: the user's.
- `SECURITY.md`, `CHANGELOG.md`, a committed MSI profile.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which version? | 2.3.0 | The request asks for the next minor; the last digit restarts at 0, as in every release so far | 2.3.x with another last digit; 3.0.0 |
| Release shape | One phase, as 2.0.0 to 2.2.0 | The runbook and the packaging exist | The four phases of a first release |
| An item of its own, or a phase of `FEATURE-93C4`? | Its own | Every release so far has one, and it can be redone without the updates | A fifth phase |
| Tag, merge, push, MSI | Printed in the completion doc | A run may not do them | Running them |
