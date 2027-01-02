# FEATURE-2B65 — Release 2.4.0

**Status:** TODO
**Type:** FEATURE
**Run:** feature/2027-01-02-shell-window-editors

## Objective

Prepare **2.4.0**, the release that carries the shell window (`FEATURE-DDAB`) and the editors (`FEATURE-82CB`). The
version is set, the release notes and the README's what's-new line are written, and the runbook's pre-flight runs in
Release. The tag, the merges, the push and the installers are printed for the user.

## Context & constraints

- An application, not a library: no `PackageId`, nothing goes to NuGet. `docs/RELEASE.md` is the runbook.
- The version lives in `Directory.Build.props`: 2.3.0 → **2.4.0** (the request's "x.y+1.z").
- 2.3.0 is tagged, and `main` carries it.
- On 2027-01-02, Enigma.Avalonia.Desktop is the only package with an update.
- A build never tags, pushes, merges into `develop` or `main`, or runs `buildmsi.ps1` (it runs `git clean -dxf`),
  and never touches the user's own `~/.config/Enigma.WorkTracker`.

## Steps

1. `Directory.Build.props`: `<Version>2.4.0</Version>`.
2. `RELEASENOTES.md`: prepend `## 2.4.0 — <the date of the build>`: the window, its settings, the text fields,
   *Compatibility*, *Dependencies*. It says where the window was run and where it was not.
3. `README.md`: the what's-new line names 2.4. Any statement the release made untrue is fixed.
4. Pre-flight (Release), per `docs/RELEASE.md` §1: build, whole suite, the version read off the build;
   `packaging/linux/publish.sh` in a copy of the source; then start the published build on two temporary homes: an
   empty one, and one with a `settings.json` of 2.3.0.
5. The completion doc ends with the commands left to the user.

## Acceptance criteria

- `dotnet build -c Release`: 0 warnings, 0 errors; the Release test run has no failure the baseline did not have.
- The built `Enigma.WorkTracker.Core.dll` reports a version starting with `2.4.0`; both starts are still running
  after 8 s with no `[ERR]` or `[FTL]` line, and the settings of 2.3.0 are read.
- `RELEASENOTES.md` has a dated `2.4.0` section on top and the earlier sections are unchanged; the README's
  what's-new line names 2.4.
- No outdated or vulnerable package.
- No tag was created, nothing was pushed, `develop` and `main` are untouched.

## Out of scope

- Tagging, merging into `develop` or `main`, pushing, building the MSI: the user's.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which version? | 2.4.0 | The request asks for the next minor; the last digit restarts at 0, as in every release so far | 2.4.x with another last digit |
| Release shape | One phase, an item of its own | As every release so far | A phase of `FEATURE-DDAB` |
| Tag, merge, push, MSI | Printed in the completion doc | A run may not do them | Running them |
