# FEATURE-6294 — Release 2.1.0

## Summary

2.1.0 is prepared: the version is set, the release notes and the README's what's-new line describe
the assistant's sign-in (`FEATURE-74D7`, all four phases `DONE`), and the runbook's pre-flight ran in
Release on Linux, with the published build started once. No dependency moved. Nothing was tagged,
merged or pushed: those commands are at the end of this file.

## Files/modules touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-6294.md`

## Dependencies

`dotnet list package --outdated` (nuget.org reachable): no package moved.

| Package(s) | Current | Newest | Why held back |
|---|---|---|---|
| MySqlConnector | 3.0.0 | 3.1.0 | New since 2.0.0. Its storage contract tests need a MySQL server (`WORKTRACKER_TEST_MYSQL`); the build machine has none, and no container runtime |
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter | 12.1.4 | 12.1.6 (patch), 12.2.2 | A version-coupled set, moved only as one and on purpose |
| ModelContextProtocol.AspNetCore | 2.4.1 | 2.5.0 | Asks for .NET 11 `Microsoft.Extensions.*` assemblies (rejected since 1.0.0) |
| Microsoft.Extensions.* (4), Microsoft.Data.Sqlite, Microsoft.Bcl.Cryptography, System.Security.Cryptography.ProtectedData | 10.0.16 | 11.0.1 | .NET 11 majors; the app targets .NET 10 |
| Npgsql | 10.0.4 | 11.0.0 | New major |
| Serilog.Extensions.Hosting | 10.0.0 | 11.0.1 | New major |

`--highest-patch` lists only the Avalonia set; `--highest-minor` adds ModelContextProtocol.AspNetCore
and MySqlConnector. `--vulnerable --include-transitive`: no vulnerable package in any project. No
package moved, so the 1.0.0 licence audit (`docs/done/FEATURE-50BD-PHASE01.md`) still holds.

## Deviations & follow-ups

- **MySqlConnector 3.1.0 was held back**, though the plan moves non-coupled minors: nothing on the
  build machine can run the MySQL storage tests, so the build and the suite would have accepted it
  without exercising it. Follow-up: move it with `WORKTRACKER_TEST_MYSQL` set.
- **The suite is not fully green on Linux.** Two tests fail here and did before this run
  (`ClaudeCliLocatorTests.Path_IsSearchedInOrder`,
  `ClaudeCliLocatorTests.ConfiguredPath_ThatDoesNotExist_FallsBackToPath`): they build Windows paths
  with `Path.Combine`. The runbook asks for a green suite: run the pre-flight on Windows, where the
  earlier releases ran it, or fix the two tests first. Follow-up: a `BUG` item for them.
- **A turn that succeeds with a real API key was never run**: no key on the build machine. It is the
  first command below, before the tag.
- The launch check covers the start only. The Settings card was looked at in an off-screen render of
  the Debug build (`docs/done/FEATURE-74D7-PHASE03.md`), not in the published window, and Settings ›
  About was not opened: the version was read off the published assembly instead.
- The published build embeds the commit it was built from, `2.1.0+4728494…`, the tip before this
  release's own commit. A build made after the merge carries the merge commit.
- On Linux a `SIGTERM` does not close the window (see `docs/done/FEATURE-74D7-PHASE03.md`); the Debug
  check needed a `SIGKILL`, the published build stopped within 4 s.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-74D7-PHASE01.md`.
- `dotnet build Enigma.WorkTracker.slnx -c Release`: 0 warnings, 0 errors, no `AVLN` line.
- `dotnet test --solution Enigma.WorkTracker.slnx -c Release`: 917 total, 835 passed, 80 skipped,
  2 failed, the baseline's two.
- Version off the build: `Enigma.WorkTracker.Core.dll` (Release) → `2.1.0+47284947…`.
- `packaging/linux/publish.sh`: exit 0; `publish/` is 79 MB, with `app.ico` beside the executable;
  the published `Enigma.WorkTracker.Desktop.dll` reports `2.1.0+47284947…`.
- Launch check: the published executable started on a temporary `ENIGMA_WORKTRACKER_HOME`, still
  running after 9 s; its log has "Enigma.WorkTracker started." and no `[ERR]`, `[FTL]` or `[WRN]`
  line; nothing on stdout or stderr.
- `RELEASENOTES.md`: `## 2.1.0 — 2026-12-29` on top. Each statement was checked against the four
  completion records of `FEATURE-74D7`.

## Documentation sweep

- `README.md`: the what's-new line names 2.1 (this item's step). The export example keeps
  `"appVersion": "2.0.0"`: a file keeps the version that wrote it.
- Nothing else edited: `docs/RELEASE.md` needs no change for this release.

## Commands left to the user

Nothing below was run. From the repository root:

```bash
# 0. Before tagging: one real turn billed to an API key (the only path this run could not exercise).
WORKTRACKER_TEST_CLAUDE_API_KEY=<your key> dotnet test --project tests/Enigma.WorkTracker.Assistant.UnitTests --filter-method "*ARealTurn_WithAnApiKey*"

# 1. Review the run.
git log --first-parent main..feature/2026-12-29-assistant-api-key
git diff main...feature/2026-12-29-assistant-api-key

# 2. Merge into develop, then into main (docs/RELEASE.md, step 2).
git switch develop
git merge --no-ff feature/2026-12-29-assistant-api-key
git switch main
git merge --no-ff develop

# 3. Tag: bare X.Y.Z, as `git tag` shows for 2.0.0.
git tag 2.1.0

# 4. Push.
git push origin develop main
git push origin 2.1.0

# 5. Install on Linux (publishes, then installs under $HOME).
packaging/linux/install.sh
```

```powershell
# The Windows installer (needs: dotnet tool install --global wix). It runs git clean -dxf first.
powershell -ExecutionPolicy Bypass -File packaging\windows\buildmsi.ps1
```

Then the runbook's step 7: the launcher entry starts the application, Settings › About shows 2.1.0,
the existing data opens, and Settings › Assistant sign-in shows the sign-in you expect (an
installation with no `settings.json` starts on the API key).

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Move MySqlConnector to 3.1.0? | No, held back | Its tests cannot run here; a database driver should not change unexercised |
| The date of the notes | 2026-12-29 | The day of the build, as in the earlier sections |
| Fix the two Linux-only test failures before releasing? | No, recorded | They predate the run and are not part of the draft; the release is measured against the baseline |
| How to check the published version without the About dialog? | Read off the published assembly | No tool to drive the window on the build machine |
| The upgrade rule in the notes | Its own section | It is the one change an update can bring without being asked |
| Merge commands | The runbook's `--no-ff` forms | `docs/RELEASE.md` is the convention |
