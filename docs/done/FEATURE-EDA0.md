# FEATURE-EDA0 — Release 2.2.0

## Summary

2.2.0 is prepared: the version is set, the release notes and the README's what's-new line describe what
the 39 items of the review of 2026-12-29 changed for the user, and the runbook's pre-flight ran in Release
on Linux, with the published build started on an empty home and on one in the shape 2.0 left. No
dependency moved. Nothing was tagged, merged into `develop` or `main`, or pushed: those commands are at
the end of this file.

## Files/modules touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-EDA0.md`

## Dependencies

`dotnet list package --outdated` (nuget.org reachable): no package moved, so the 1.0.0 licence audit
(`docs/done/FEATURE-50BD-PHASE01.md`) still holds for what ships.

| Package(s) | Current | Newest | Why held back |
|---|---|---|---|
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter, Avalonia.Headless (tests) | 12.1.4 | 12.1.6 (patch), 12.2.2 | A version-coupled set, moved only as one and on purpose |
| MySqlConnector | 3.0.0 | 3.1.0 | Its storage tests need a MySQL server; none here, and no container runtime |
| ModelContextProtocol.AspNetCore | 2.4.1 | 2.5.0 | Asks for .NET 11 `Microsoft.Extensions.*` assemblies |
| Microsoft.Extensions.*, Microsoft.Data.Sqlite, Microsoft.Bcl.Cryptography, System.Security.Cryptography.ProtectedData | 10.0.16 | 11.0.1 | .NET 11 majors; the app targets .NET 10 |
| Npgsql | 10.0.4 | 11.0.0 | New major |
| Serilog.Extensions.Hosting | 10.0.0 | 11.0.1 | New major |

`--vulnerable --include-transitive`: no vulnerable package in any project. `--deprecated`: none.

## Deviations & follow-ups

- **To do before the tag: print a PDF with a real browser.** The PDF tool was rewritten for a High security
  finding (`CODE-REVIEW-6203`), and its record asks for its two browser tests before a release. This machine
  has no Edge, Chrome or Chromium, so nobody has yet seen a PDF made this way. It is the first command below.
- That record names the two tests `ARealBrowser_*`; they are `AReport_BecomesAPdf` and
  `APage_ReachesNeitherAFileNorAServer`, in `LiveBrowserPdfTests`.
- **Still never run: a turn that succeeds with a real API key** (follow-up of 2.1.0), and the storage tests
  on PostgreSQL, SQL Server and MySQL, whose SQL layer was reworked since. The notes say the latter.
- **2.1.0 was never tagged** and `main` is at 2.0.0, so `main` goes from 2.0.0 to 2.2.0. The notes keep both
  sections, and 2.2.0's sends a user of 2.0 to 2.1.0's.
- The plan speaks of the branch `feature/feature-fa63-release-2-1-1`. It was left for `develop`, at the same
  commit, before the run branch was cut, and no longer exists, neither by this run: the run starts from
  `develop`.
- The launch checks cover the start only: no tool here drives the window, so Settings › About was not opened.
  The version was read off the published assemblies and the log.
- On Linux a `SIGTERM` still does not close the window (known since `FEATURE-74D7-PHASE03`); the checks ended
  with a `SIGKILL`.
- The published build embeds the commit it was built from, `2.2.0+623fb0b…`, the plan's. A build made after
  the merge carries the merge commit.

## Build/test evidence

- Baseline, on the run branch at 623fb0b, Release: 0 warnings, 0 errors; 1329 tests, 1221 passed, 108 skipped,
  0 failed. The two tests that failed on Linux in 2.1.0 pass since `CODE-REVIEW-B737`.
- `dotnet build Enigma.WorkTracker.slnx -c Release --no-incremental`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx -c Release`: 1329 total, 1221 passed, 108 skipped, 0 failed.
  The skips need a database server, Claude Code, a browser or Windows.
- Version off the build and off the three published assemblies: `2.2.0+623fb0b5…`.
- `packaging/linux/publish.sh`: exit 0; `publish/` is 79 MB, with `app.ico` beside the executable.
- Launch, empty home (`ENIGMA_WORKTRACKER_HOME`): running after 9 s; no `[ERR]`, `[FTL]` or `[WRN]` line; the
  log starts with version, build, folder, storage and assistant; nothing on stdout or stderr.
- Launch, default home as 2.0 left it (`XDG_CONFIG_HOME`; folders 0755, files 0644, no `authentication`): running
  after 9 s; no `[ERR]`, `[FTL]` or `[WRN]` line; the sign-in is `Subscription`; `settings.json` and the four data
  files are the same byte for byte; folders are 0700, `settings.json` and `mcp-config.json` 0600.
  A first try used a file with `"fileAccess": "Off"`, which no version ever wrote (the value is `None`); it was
  set aside with a warning, as intended for an invalid file.
- `RELEASENOTES.md`: only additions, on top. Its statements were checked against the source, and several were
  narrowed for it.

## Documentation sweep

- `README.md`: the what's-new line names 2.2 (this item's step). The export example keeps
  `"appVersion": "2.0.0"`: a file keeps the version that wrote it.
- Nothing else edited: `docs/RELEASE.md` and the rest of the README followed the review's own items.

## Commands left to the user

Nothing below was run. From the repository root:

```bash
# 0. Before tagging, on a machine with Edge, Chrome or Chromium: the PDF tool with a real browser.
WORKTRACKER_TEST_BROWSER=1 dotnet test --project tests/Enigma.WorkTracker.Assistant.IntegrationTests --filter-class "*LiveBrowserPdfTests"
# And, if you have a key: one real turn billed to it.
WORKTRACKER_TEST_CLAUDE_API_KEY=<your key> dotnet test --project tests/Enigma.WorkTracker.Assistant.IntegrationTests --filter-method "*ARealTurn_WithAnApiKey*"

# 1. Review the run.
git log --first-parent develop..feature/2026-12-30-release-2-2-0
git diff develop...feature/2026-12-30-release-2-2-0

# 2. Merge into develop, then into main (docs/RELEASE.md, step 2).
git switch develop
git merge --no-ff feature/2026-12-30-release-2-2-0
git switch main
git merge --no-ff develop

# 3. Tag: bare X.Y.Z, as `git tag` shows for 2.0.0.
git tag 2.2.0

# 4. Push.
git push origin develop main
git push origin 2.2.0

# 5. Install on Linux (publishes, then installs under $HOME).
packaging/linux/install.sh
```

```powershell
# The browser tests on Windows, where Edge is installed:
$env:WORKTRACKER_TEST_BROWSER = "1"
dotnet test --project tests/Enigma.WorkTracker.Assistant.IntegrationTests --filter-class "*LiveBrowserPdfTests"

# The Windows installer (needs: dotnet tool install --global wix). It runs git clean -dxf first.
powershell -ExecutionPolicy Bypass -File packaging\windows\buildmsi.ps1
```

Then the runbook's step 7: the launcher entry starts the application, Settings › About shows 2.2.0, and the
existing data opens.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The untested PDF tool: hold the release back? | Prepare it, and put the test first in the commands | The tag is the user's; the test only needs a machine with a browser | Quarantine; a line in the notes about a missing test |
| What does the what's-new line say? | Protection and failures | They are what an update brings to everyone | The long lists; the number of findings |
| Say the reworked SQL layer was not run on a server? | Yes, in *Compatibility* | A user of those engines should back up first or wait; 1.0.0 said the same | In this record only |
| Speed | No claim | Nothing was measured | "Faster" |
