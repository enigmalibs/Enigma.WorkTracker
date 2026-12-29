# FEATURE-6294 — Release 2.1.0

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-6294-release-2-1-0`
**Run:** feature/2026-12-29-assistant-api-key

## Objective

Prepare **2.1.0** once `FEATURE-74D7` (the assistant's sign-in: API key or subscription) is in: the
version set, the dependencies refreshed where safe, the release notes and the README's what's-new
line written, and the runbook's pre-flight run in Release. The tag, the merges, the push and the
installers are printed for the user.

## Context & constraints

- Build this item **after every phase of `FEATURE-74D7`**. If one of its phases is not `DONE`, the
  release notes describe only what was built, and the completion doc says what is missing.
- An application, not a library: no `PackageId`, nothing goes to NuGet (no pack, no push, no
  `PackageReleaseNotes`). `docs/RELEASE.md` is the runbook.
- The version lives in `Directory.Build.props` (`<Version>2.0.0</Version>`) for the whole solution.
  The draft asks for `x.y+1.z`: 2.0.0 → **2.1.0**.
- `RELEASENOTES.md`: `# Release notes`, one `## X.Y.Z — YYYY-MM-DD` section per release, newest
  first, with `###` sub-sections by subject and a closing *Dependencies*.
- `README.md` line 5: `> **What's new in 2.0** — …`.
- Held back since 1.0.0 (see `docs/done/FEATURE-1E74.md`): the `Avalonia.*` set (coupled, 12.1.4),
  the .NET 11 majors of the `Microsoft.*` packages, Npgsql 11, Serilog.Extensions.Hosting 11 and
  ModelContextProtocol.AspNetCore 2.5.0 (needs .NET 11 assemblies).
- When this plan was written `git tag` listed `2.0.0` (bare, no `v`) and the repository had a remote,
  `origin`, with `main` as its default branch and `develop` beside it. Read both again at build time.
- The build machine is Linux this time: the publish script is `packaging/linux/publish.sh`.
- There is no committed MSI profile: `buildmsi.ps1` writes it at each build from
  `Directory.Build.props`, so a release changes nothing for the installer.
- A build never tags, pushes, merges into `develop` or `main`, or runs `buildmsi.ps1` (it runs
  `git clean -dxf`).

## Steps

1. `Directory.Build.props`: `<Version>2.1.0</Version>`.
2. Dependency refresh: `dotnet list Enigma.WorkTracker.slnx package --outdated` and
   `--vulnerable --include-transitive`. Move non-coupled packages to their newest patch or minor in
   `Directory.Packages.props`; hold back the `Avalonia.*` set, new majors, and anything the build or
   the tests reject (revert it, record why). A moved runtime package has its licence read from its
   `.nuspec`. Feed unreachable → record it and move on.
3. `RELEASENOTES.md`: prepend `## 2.1.0 — <the date of the build>`:
   - a short opening paragraph: the assistant can now be paid for with an Anthropic API key or with
     a Claude subscription;
   - `### The assistant's sign-in`: the new "Assistant sign-in" card; the two choices; the API key
     as the first-use choice; where the key is stored and how it reaches Claude Code; what the
     assistant says without a key or with a refused one; the panel's status line; Claude Code is
     still needed;
   - `### Upgrading from 2.0`: a `settings.json` from an earlier version keeps the subscription; an
     installation that never changed a setting starts on the API key and switches in one click;
   - `### File access`: "App folder" can no longer read `settings.json`;
   - `### Compatibility`: the data is untouched; `settings.json` gains two values; an earlier version
     ignores them;
   - `### Dependencies`: every `old → new`, and what was held back and why.

   Write only what the build of `FEATURE-74D7` delivered: read its `docs/done/` records first.
4. `README.md`: the what's-new line becomes `> **What's new in 2.1** — the assistant works with an
   Anthropic API key or a Claude subscription, chosen in Settings. See RELEASENOTES.md.`; the
   export example's `"appVersion": "2.0.0"` is left (a file keeps the version that wrote it); any
   README statement the release made untrue is fixed.
5. Pre-flight (Release), per `docs/RELEASE.md` §1: `dotnet build Enigma.WorkTracker.slnx -c
   Release`, `dotnet test --solution Enigma.WorkTracker.slnx -c Release`, the version read off the
   build; `packaging/linux/publish.sh`, then the launch check: the published executable running
   after 8 s with a temporary `ENIGMA_WORKTRACKER_HOME`, no `[ERR]` or `[FTL]` line in its log, and,
   when the window can be driven on the build machine, Settings › About showing 2.1.0 and the
   "Assistant sign-in" card.
6. The completion doc ends with the commands left to the user, exactly as typed: the merges into
   `develop` then `main`, `git tag 2.1.0`, the MSI build, the Linux install, and the pushes to
   `origin`.

## Acceptance criteria

- `dotnet build -c Release`: 0 warnings / 0 errors; the Release test run has no failure the baseline
  did not have.
- The built `Enigma.WorkTracker.Core.dll` and the published executable report a version starting
  with `2.1.0`; the published executable passes the launch check.
- `RELEASENOTES.md` has a dated `2.1.0` section on top, and it states nothing `FEATURE-74D7` did not
  deliver; the README what's-new line names 2.1.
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
| Which version? | 2.1.0 | The draft asks for `x.y+1.z`, and the change adds a feature without breaking data | 2.0.1; 3.0.0 |
| Release shape | One phase (routine release), as `FEATURE-1E74` | The runbook and the licence audit exist since 1.0.0 | The four phases of a first release |
| One item or a phase of `FEATURE-74D7`? | Its own item | The draft lists it apart ("when done"); the earlier releases were items | A fifth phase |
| Refresh dependencies? | Non-coupled patch and minor only | A release should not ship stale patches; coupled sets and majors need their own testing | Everything to latest; nothing |
| Publish and launch check? | Yes, on Linux, the build machine | The Desktop project has no tests; launching the published build is the only end-to-end check | Build and tests only |
| MSI profile | None committed | `buildmsi.ps1` writes it at each build; the repository's convention wins over the release skill's default | A `.msipkg.json` per version |
| Tag, merge, push, MSI | Printed in the completion doc | A build may not tag, merge into `develop` or `main`, push, or `git clean` | Running them |
