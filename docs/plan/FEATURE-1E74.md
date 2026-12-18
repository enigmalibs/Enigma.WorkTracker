# FEATURE-1E74 — Release 2.0.0

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-1e74-release-2-0-0`
**Run:** feature/2026-12-18-feature-1ae3-feature-1e74

## Objective

Prepare **2.0.0** once `FEATURE-1AE3` (import and export, time-ordered ids) is in: the version set,
the dependencies refreshed where safe, the release notes and the README's what's-new line written,
and the runbook's pre-flight run in Release. The tag, the merges, the push and the MSI build are
printed for the user.

## Context & constraints

- Build this item **after every phase of `FEATURE-1AE3`**. If one of its phases is not `DONE`, the
  release notes describe only what was built, and the completion doc says what is missing.
- An application, not a library: no `PackageId`, nothing goes to NuGet (no pack, no push, no
  `PackageReleaseNotes`). `docs/RELEASE.md` is the runbook.
- The version lives in `Directory.Build.props` (`<Version>1.2.0</Version>`) for the whole solution.
- `RELEASENOTES.md`: `# Release notes`, one `## X.Y.Z — YYYY-MM-DD` section per release, newest
  first, with `###` sub-sections by subject and a closing *Dependencies*.
- `README.md` line 5: `> **What's new in 1.2** — …`.
- Held back since 1.0.0 (see `docs/done/FEATURE-CD2D.md`): the `Avalonia.*` set (coupled, 12.1.4 →
  12.2.x), the .NET 11 majors of the `Microsoft.*` packages, Npgsql 11, Serilog.Extensions.Hosting
  11 and ModelContextProtocol.AspNetCore 2.5.0 (needs .NET 11 assemblies).
- When this plan was written `git tag` listed no tag (1.0.0, 1.1.0 and 1.2.0 were printed for the
  user, not run) and the repository had a remote, `origin`. Read both again at build time.
- There is no committed MSI profile: `buildmsi.ps1` writes it at each build from
  `Directory.Build.props`, so a release changes nothing for the installer.
- A build never tags, pushes, merges into `develop` or `main`, or runs `buildmsi.ps1` (it runs
  `git clean -dxf`).

## Steps

1. `Directory.Build.props`: `<Version>2.0.0</Version>`.
2. Dependency refresh: `dotnet list Enigma.WorkTracker.slnx package --outdated` and
   `--vulnerable --include-transitive`. Move non-coupled packages to their newest patch or minor in
   `Directory.Packages.props`; hold back the `Avalonia.*` set, new majors, and anything the build or
   the tests reject (revert it, record why). A moved runtime package has its licence read from its
   `.nuspec`. Feed unreachable → record it and move on.
3. `RELEASENOTES.md`: prepend `## 2.0.0 — <the date of the build>`:
   - a short opening paragraph: your work can now leave the application and come back, in one file;
   - `### Import and export`: the two buttons on the Projects page; the tree (projects, topics,
     `Tasks` and `Timeline`), everything selected, the two selection rules and the dash; one JSON
     file whatever the storage; an import matches by id, creates what is new, replaces what exists
     after a confirmation, deletes nothing; a name held by another item is refused; the file is not
     encrypted and holds no setting;
   - `### Ids`: new projects, topics, tasks and follow-ups get a time-ordered id (a version 7 UUID,
     the idea of a ULID); existing ids are unchanged;
   - `### Compatibility`: the data of 1.x opens as it is, in JSON files and in every database (no
     schema change); the export file is format version 1, and a file from a newer format is
     refused; why the number is 2.0: the first release that moves data in and out of the
     application;
   - `### Dependencies`: every `old → new`, and what was held back and why.

   Write only what the build of `FEATURE-1AE3` delivered: read its `docs/done/` records first.
4. `README.md`: the what's-new line becomes `> **What's new in 2.0** — export your projects, topics,
   tasks and timeline to one file and import them again, matched by id. See RELEASENOTES.md.`; any
   README statement the release made untrue is fixed.
5. Pre-flight (Release), per `docs/RELEASE.md` §1: `dotnet build Enigma.WorkTracker.slnx -c
   Release`, `dotnet test --solution Enigma.WorkTracker.slnx -c Release`, the version read off the
   build; `packaging\windows\publish.ps1`, then the launch check: the published exe running after
   8 s with a temporary `ENIGMA_WORKTRACKER_HOME`, Settings › About showing 2.0.0, the Projects page
   showing Import and Export, no `[ERR]` or `[FTL]` line in its log.
6. The completion doc ends with the commands left to the user, exactly as typed: the tags of the
   earlier releases if `git tag` still lacks them (on the commits `docs/done/FEATURE-CD2D.md`
   names), the merges into `develop` then `main`, `git tag 2.0.0`, the MSI build, the Linux install,
   and the pushes to `origin`.

## Acceptance criteria

- `dotnet build -c Release`: 0 warnings / 0 errors; the Release test run has no failure the baseline
  did not have.
- The built `Enigma.WorkTracker.Core.dll` and the published exe report a ProductVersion starting
  with `2.0.0`; the published exe passes the launch check.
- `RELEASENOTES.md` has a dated `2.0.0` section on top, and it states nothing `FEATURE-1AE3` did not
  deliver; the README what's-new line names 2.0.
- Every dependency change is listed `old → new` (completion doc and notes); every held-back package
  says why; no vulnerable package (or the feed was unreachable, recorded).
- No tag was created, nothing was pushed, `develop` and `main` are untouched.

## Out of scope

- Tagging, merging into `develop` or `main`, pushing, building the MSI: the user's.
- The coupled `Avalonia.*` bump and the .NET 11 majors.
- A committed MSI profile, `SECURITY.md`, `CHANGELOG.md`.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which version? | 2.0.0 | The draft names it | 1.3.0, which is what the changes alone would call for: nothing breaks, and the notes say so |
| Release shape | One phase (routine release), as `FEATURE-CD2D` and `FEATURE-937D` | The runbook and the licence audit exist since 1.0.0 | The four phases of a first release |
| One item or a phase of `FEATURE-1AE3`? | Its own item | The draft lists it apart ("when done"); the earlier releases were items | A seventh phase |
| Refresh dependencies? | Non-coupled patch and minor only | A release should not ship stale patches; coupled sets and majors need their own testing | Everything to latest; nothing |
| Publish and launch check? | Yes, with the two new buttons looked for | The Desktop project has no tests; launching the published build is the only end-to-end check | Build and tests only |
| MSI profile | None committed | `buildmsi.ps1` writes it at each build; the repository's convention wins over the release skill's default | A `.msipkg.json` per version |
| Tag, merge, push, MSI | Printed in the completion doc | A build may not tag, merge into `develop` or `main`, push, or `git clean` | Running them |
