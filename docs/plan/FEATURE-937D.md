# FEATURE-937D — Release 1.1.0

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-937d-release-1-1-0`
**Run:** feature/2026-12-18-dashboard-kind-icons-release

## Objective

Prepare **1.1.0** (x.y+1.z from 1.0.0) once FEATURE-BAD1 is in: the version set, the dependencies
refreshed where safe, the release notes and the README's what's-new line written, and the runbook's
pre-flight run in Release. The tag, the merges and the MSI build are printed for the user.

## Context & constraints

- An application, not a library: no `PackageId`, nothing goes to NuGet (no pack, no push, no
  `PackageReleaseNotes`). `docs/RELEASE.md` is the runbook (FEATURE-50BD-PHASE03).
- The version lives in `Directory.Build.props` (`<Version>1.0.0</Version>`) for the whole solution.
- `RELEASENOTES.md`: `# Release notes`, one `## X.Y.Z — YYYY-MM-DD` section per release, newest first.
- `README.md` line 5: `> **What's new in 1.0** — …`.
- 1.0.0 (FEATURE-50BD-PHASE01) held back the `Avalonia.*` set (coupled, 12.1.4 → 12.2.x), the .NET 11
  majors, Npgsql 11, Serilog.Extensions.Hosting 11 and ModelContextProtocol.AspNetCore 2.5.0 (needs
  .NET 11 assemblies).
- A run never tags, pushes, merges into `develop`/`main`, or runs `buildmsi.ps1` (`git clean -dxf`).
- `buildmsi.ps1` writes the MSI profile from `Directory.Build.props`; the upgrade code never changes.

## Steps

1. `Directory.Build.props`: `<Version>1.1.0</Version>`.
2. Dependency refresh: `dotnet list Enigma.WorkTracker.slnx package --outdated` and
   `--vulnerable --include-transitive`. Move non-coupled packages to their newest patch/minor in
   `Directory.Packages.props`; hold back the `Avalonia.*` set, new majors, and anything the build or
   tests reject (revert it, record why). A moved runtime package has its licence read from its
   `.nuspec`. Feed unreachable → record it and move on.
3. `RELEASENOTES.md`: prepend `## 1.1.0 — <today>`: a short paragraph, *The Dashboard* (kind icons
   with the severity colour; no startup warning), *Dependencies* (every `old → new`, what was held
   back) if anything moved.
4. `README.md`: the what's-new line becomes `> **What's new in 1.1** — …. See RELEASENOTES.md.`; any
   README statement FEATURE-BAD1 made untrue is fixed.
5. Pre-flight (Release), per `docs/RELEASE.md` §1: `dotnet build Enigma.WorkTracker.slnx -c Release`,
   `dotnet test --solution Enigma.WorkTracker.slnx -c Release`, the version read off the build;
   `packaging\windows\publish.ps1`, then the launch check (the published exe running after 8 s with a
   temporary `ENIGMA_WORKTRACKER_HOME`, no `Error`/`Fatal` in its log).
6. The completion doc ends with the commands left to the user, exactly as typed: the merges into
   `develop` then `main`, `git tag 1.1.0`, the MSI build, the Linux install, the push once a remote
   exists.

## Acceptance criteria

- `dotnet build -c Release` 0 warnings / 0 errors; the Release test run has no failure the run's
  baseline did not have.
- The built `Enigma.WorkTracker.Core.dll` and the published exe report a ProductVersion starting with
  `1.1.0`; the published exe passes the launch check.
- `RELEASENOTES.md` has a dated `1.1.0` section on top; the README what's-new line names 1.1.
- Every dependency change is listed `old → new` (completion doc and notes); every held-back package
  says why; no vulnerable package (or the feed was unreachable, recorded).
- No tag was created, nothing was pushed, `develop` and `main` are untouched.

## Out of scope

- Tagging, merging into `develop`/`main`, pushing, building the MSI: the user's.
- The coupled `Avalonia.*` bump and the .NET 11 majors.
- A committed MSI profile (`buildmsi.ps1` writes it), `SECURITY.md`, `CHANGELOG.md`.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which version is x.y+1.z? | 1.1.0 | 1.0.0 → minor bump, patch stays 0 | 1.1.1; 2.0.0 |
| Release shape | One phase (routine release) | dotnet-release's routine shape; 1.0.0 already wrote the runbook and audit | Three phases as for 1.0.0 |
| Refresh dependencies? | Non-coupled patch/minor only | A release should not ship stale patches; coupled sets and majors need their own testing | Everything to latest; nothing |
| Run the publish and launch check? | Yes | The Desktop project has no tests; launching the published build is the only end-to-end check | Build and tests only |
| Tag, merge, MSI | Printed in the completion doc | A run may not tag, merge into `develop`/`main`, or `git clean` | Running them |
