# FEATURE-EDA0 — Release 2.2.0

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-eda0-release-2-2-0`
**Run:** feature/2026-12-30-release-2-2-0

## Objective

Prepare **2.2.0**: the 39 items of the solution review of 2026-12-29, all `DONE` and merged into
`develop`, reach the user as one release. The version is set, the dependencies are looked at again, the
release notes and the README's what's-new line are written, and the runbook's pre-flight runs in
Release. The tag, the merges, the push and the installers are printed for the user.

## Context & constraints

- An application, not a library: no `PackageId`, nothing goes to NuGet. `docs/RELEASE.md` is the runbook.
- The version lives in `Directory.Build.props` for the whole solution: 2.1.0 → **2.2.0**.
- **2.1.0 was prepared and merged into `develop` (58fb80e) but never tagged, and `main` is still at
  2.0.0** (852e9af), locally and on `origin`. `main` therefore goes from 2.0.0 to 2.2.0. The 2.1.0
  section of the notes stays as it is, so a user of 2.0.0 reads both.
- What changed since 2.1.0 is `git log 58fb80e..9ad5ba1`; what each item delivered is in its
  `docs/done/CODE-REVIEW-*.md`. Most items are refactorings and tests the user cannot see.
- No change since 2.1.0 to the database schema, the JSON files, the export format (version 1) or the
  values of `settings.json`: checked in the diff when this plan was written.
- `RELEASENOTES.md`: `# Release notes`, one `## X.Y.Z — YYYY-MM-DD` section per release, newest first,
  `###` sub-sections by subject, a closing *Dependencies*.
- Held back until now (`docs/done/FEATURE-6294.md`): the `Avalonia.*` set, the .NET 11 majors, Npgsql 11,
  Serilog.Extensions.Hosting 11, ModelContextProtocol.AspNetCore 2.5.0 and MySqlConnector 3.1.0.
- The build machine is Linux, without a database server, a container runtime or a browser Work Tracker
  can print with.
- A build never tags, pushes, merges into `develop` or `main`, or runs `buildmsi.ps1` (it runs
  `git clean -dxf`), and never touches the user's own `~/.config/Enigma.WorkTracker`.

## Steps

1. `Directory.Build.props`: `<Version>2.2.0</Version>`.
2. Dependencies: `dotnet list Enigma.WorkTracker.slnx package --outdated`, then `--vulnerable
   --include-transitive`. Move a non-coupled patch or minor only when the machine can run the tests that
   exercise it; hold back the rest and record why.
3. `RELEASENOTES.md`: prepend `## 2.2.0 — <the date of the build>`, with what a user can notice:
   - an opening paragraph: no new screen; a release about protecting files and secrets, not losing work
     when something fails, and long lists;
   - *Protection*: the PDF tool, the files off Windows, the SQL Server example;
   - *When something goes wrong*: unexpected failures, unreadable settings, storage copy, import and
     multiple deletes, messages, the log;
   - *Everyday use*: long lists, rows kept on a reload, the settings' text boxes, screen readers;
   - *Storage* and *Compatibility*: nothing to migrate; the database engines not run on a server;
   - *Dependencies*.

   Each statement is checked against the source, not only against the completion records. No claim of
   speed: nothing was measured.
4. `README.md`: the what's-new line names 2.2. Any statement the release made untrue is fixed.
5. Pre-flight (Release), per `docs/RELEASE.md` §1: build, whole suite, the version read off the build;
   `packaging/linux/publish.sh`; then the launch checks, each on a temporary folder:
   - an empty home: still running after 8 s, no `[ERR]` or `[FTL]` line in its log;
   - a default home in the shape 2.0 left it (`XDG_CONFIG_HOME` pointed at a temporary folder, files
     0644, folders 0755, a `settings.json` without `authentication`, some data): it starts, the data files
     are unchanged, and `settings.json` and the folders are closed to other users.
6. The completion doc ends with the commands left to the user, exactly as typed. First among them: the
   tests this machine cannot run and that `CODE-REVIEW-6203` asks for before a release (a real browser).

## Acceptance criteria

- `dotnet build -c Release`: 0 warnings, 0 errors; the Release test run has no failure the baseline did
  not have.
- The built `Enigma.WorkTracker.Core.dll` and the published application report a version starting with
  `2.2.0`; both launch checks pass.
- `RELEASENOTES.md` has a dated `2.2.0` section on top and the earlier sections are unchanged; the README
  what's-new line names 2.2.
- Every dependency change is listed `old → new`; every held-back package says why; no vulnerable package.
- No tag was created, nothing was pushed, `develop` and `main` are untouched.

## Out of scope

- Tagging (2.1.0 included), merging into `develop` or `main`, pushing, building the MSI: the user's.
- The coupled `Avalonia.*` bump and the .NET 11 majors.
- A committed MSI profile, `SECURITY.md`, `CHANGELOG.md`.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which version? | 2.2.0 | The request names it, although the branch it was made from is called `release-2-1-1`. It also fits: visible behaviour changes, nothing breaks | 2.1.1; asking |
| What happens to 2.1.0, never tagged? | Its section stays, and the notes of 2.2.0 come on top | It is a version of its own in the history, and may be installed somewhere | Merging both sections into 2.2.0; tagging it after the fact |
| New ID or the `FEATURE-FA63` of the branch name? | A new one | That ID has no row and no plan file: its branch holds no commit | Reusing it |
| Release shape | One phase, as 2.0.0 and 2.1.0 | The runbook and the licence audit exist since 1.0.0 | The four phases of a first release |
| How much of the review goes in the notes? | What a user can notice | The notes are for users; refactorings and tests are in `docs/done/` | One line per item |
| Refresh dependencies? | Non-coupled patch and minor that can be tested here | A driver should not change unexercised; coupled sets and majors need their own testing | Everything to latest; nothing |
| Upgrade check | Yes, on a made-up 2.0 home | Closing the files of an earlier version is a promise of this release, and it happens at the start only | Empty home only; the user's own home |
| Tag, merge, push, MSI | Printed in the completion doc | A run may not do them | Running them |
