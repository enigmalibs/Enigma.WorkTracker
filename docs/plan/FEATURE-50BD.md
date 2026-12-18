# FEATURE-50BD — First release 1.0.0

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-50bd-phase01-dependency-refresh`, `feature/feature-50bd-phase02-release-notes`, `feature/feature-50bd-phase03-release-runbook`
**Run:** feature/2026-12-18-cards-packaging-release

## Objective

Prepare the first release of Enigma.WorkTracker, **1.0.0**, once FEATURE-86D5, FEATURE-6CE1 and
FEATURE-60B9 are in: the dependencies refreshed and their licences checked, the version set, the
release notes and the README written, and a release runbook that says what to merge, tag and build.

## Context & constraints

- An application, not a library: no `PackageId`, nothing goes to NuGet, so there is no package
  metadata, no pack and no push. What a release produces is a tag on `main` and the installers of
  FEATURE-60B9 (`buildmsi.ps1`, `install.sh`).
- The version lives in `Directory.Build.props` (`<Version>0.1.0</Version>`) and covers the whole
  solution (Core, Assistant, Desktop ship as one application).
- `RELEASENOTES.md` exists and is empty. Enigma.GitClient's, the sibling application, is headed
  `# Release notes` with one `## X.Y.Z — YYYY-MM-DD` section per release, newest first; its 1.0.0
  section describes the whole application by area.
- Enigma.GitClient's `docs/RELEASE.md` is the model runbook for an application (pre-release checks,
  merge `develop` then `main`, bare `X.Y.Z` tag, push, publish, install, post-release checks).
- This repository has **no remote and no tag**. Work is integrated on `develop`; `main` is the default
  branch.
- A /vibe run never runs `git tag`, `git push`, a merge into `develop`/`main`, or `buildmsi.ps1`: the
  runbook prints them for the user.
- Version-coupled sets are held back unless chosen together: the four `Avalonia.*` packages share one
  version; the Enigma packages carry an Avalonia floor.

## Decisions

- Tag format: bare `1.0.0`, as GitClient's.
- Release notes in GitClient's shape (`# Release notes`, `## 1.0.0 — <date>`), the first section
  describing the application by area: projects and topics, tasks, follow-ups, the Dashboard, the
  assistant, storage, settings, installing; then *Compatibility*, *Dependencies* (if any moved).
- Dependency refresh: non-coupled packages to their latest patch or minor version; a major version and
  the coupled sets are held back and named in the notes.
- No `SECURITY.md`: the repository is not published anywhere a report could be sent through. No
  `CHANGELOG.md`.
- The third-party licence audit covers what the installers ship (runtime packages), not test-only
  packages; it is recorded in the completion doc.

## PHASE01 — Dependency refresh and license audit

**Status:** DONE
**Branch:** `feature/feature-50bd-phase01-dependencies`

### Steps

1. `dotnet list Enigma.WorkTracker.slnx package --outdated` (and `--include-transitive` for the pinned
   transitive `Microsoft.Bcl.Cryptography`). If the feed cannot be reached, record it and skip to
   step 4.
2. In `Directory.Packages.props`, move each non-coupled package to its newest patch/minor version.
   Hold back: the `Avalonia.*` set, a package whose newest version is a new major, and anything the
   build or tests reject after a bump (revert it and record why).
3. Re-check the transitive pin comment (`Microsoft.Bcl.Cryptography`): keep it while SqlClient still
   asks for a vulnerable version; `dotnet list package --vulnerable --include-transitive` reports
   nothing.
4. Licence audit of the runtime packages (the `PackageReference`s of `src/` and what they bring):
   read each package's licence from its `.nuspec` in the NuGet cache; record package · version ·
   licence · ships (yes/no) in the completion doc. Flag anything not permissive.

### Acceptance criteria

- `dotnet build` 0 warnings / 0 errors; `dotnet test`: no new failure.
- Every version change is listed `old → new` in the completion doc (the notes take it in PHASE02);
  every held-back package says why.
- `dotnet list package --vulnerable --include-transitive` reports no vulnerable package (or the run
  records that the feed was unreachable).

## PHASE02 — Version, release notes and README

**Status:** DONE
**Branch:** `feature/feature-50bd-phase02-release-notes`

### Steps

1. `Directory.Build.props`: `<Version>1.0.0</Version>`.
2. `RELEASENOTES.md`: `# Release notes`, then `## 1.0.0 — <today>`: a short paragraph, then one
   `###` sub-section per area (*Decisions*), written from the README and the roadmap's done items,
   including this run's changes (side-by-side or stacked topic page, cards, drag preview, icon,
   installers); *Compatibility* (Windows main platform, Linux expected to work; .NET 10 and ASP.NET
   Core 10 runtimes, bundled by the Linux installer; Claude Code for the assistant); *Dependencies*
   from PHASE01 if anything moved.
3. `README.md`: a what's-new line after the introduction
   (`> **What's new in 1.0** — the first release: … See RELEASENOTES.md.`), and the facts this run
   changed brought up to date (requirements, layout, packaging sections).

### Acceptance criteria

- `dotnet build -c Release` 0 warnings / 0 errors; `dotnet test`: no new failure.
- `strings`-free check: the built `Enigma.WorkTracker.Core.dll`'s
  `AssemblyInformationalVersion` starts with `1.0.0` (read with PowerShell reflection over the file,
  or `[System.Diagnostics.FileVersionInfo]::GetVersionInfo`).
- By inspection: every README statement about versions, requirements and installation is true.

## PHASE03 — Release runbook and pre-flight

**Status:** TODO
**Branch:** `feature/feature-50bd-phase03-release-runbook`

### Steps

1. `docs/RELEASE.md`, from GitClient's, for this repository: pre-release checks (version, notes,
   README, Release build, Release tests with `dotnet test --solution Enigma.WorkTracker.slnx -c Release`,
   the version read off the build), merge the run's branch into `develop` then `develop` into `main`,
   tag `X.Y.Z` (bare), push (once a remote exists), publish (`publish.ps1` / `publish.sh`), install
   (`buildmsi.ps1`, `install.sh`), post-release checks (launcher entry, Installed apps, the data folder
   kept on uninstall).
2. Run the pre-flight the runbook names, in Release: `dotnet build Enigma.WorkTracker.slnx -c Release`,
   `dotnet test --solution Enigma.WorkTracker.slnx -c Release`, `packaging\windows\publish.ps1`; read
   the published version.
3. `README.md`, **Project layout**: `docs/RELEASE.md` named in the `docs/` row.
4. The completion doc ends with the commands left to the user, exactly as they are to be typed: the
   merges, `git tag 1.0.0`, the MSI build and the Linux install.

### Acceptance criteria

- The Release build has 0 warnings / 0 errors; the Release test run has no new failure; the published
  executable passes the launch check (8 s with a temporary `ENIGMA_WORKTRACKER_HOME`, no `Error` or
  `Fatal` in the log) and reports 1.0.0.
- `docs/RELEASE.md` names no command this repository cannot run (no `dotnet pack`, no `nuget push`).
- No tag was created and nothing was pushed (`git tag` is empty).

## Out of scope

- Creating the tag, merging into `develop` or `main`, pushing, building the MSI: the user's.
- NuGet packaging; code signing; an update mechanism.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What does "create a first release" cover in a run? | Everything in the repository; the tag, merges and MSI build are printed | A /vibe run may not tag, push, merge into the starting branch, or run `git clean` | Tagging: forbidden in the run |
| Release-notes shape? | GitClient's (`# Release notes`, `## 1.0.0 — date`) | The sibling application's convention; the skill's template is written for NuGet libraries | The template's `# Enigma.WorkTracker v1.0.0 Release Notes` |
| Refresh dependencies? | Patch and minor, non-coupled only | A 1.0.0 should not ship stale patches; majors and Avalonia need their own testing | Everything to latest; nothing |
| `SECURITY.md`? | No | No public repository to report through | The template: it would point nowhere |
| MSI profile in `msiProfiles/`? | No | `buildmsi.ps1` (FEATURE-60B9) writes it at each build, as GitClient's | A second, committed profile |
| One phase or three? | Three | Each is a reviewable unit with its own checks | One phase mixing dependency bumps with documents |
