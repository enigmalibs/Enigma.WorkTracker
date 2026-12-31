# FEATURE-B8CF — Release 2.3.0

## Summary

2.3.0 is prepared: the version is set, and the release notes and the README's what's-new line describe what the
package updates of `FEATURE-93C4` change for the user. The runbook's pre-flight ran in Release on Linux, and the
published build opened what 2.2.0 wrote. Nothing was tagged, merged into `develop` or `main`, or pushed: those
commands are at the end of this file.

## Files/modules touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-B8CF.md`

## Dependencies

Every `old → new` and its licence is in the four `docs/done/FEATURE-93C4-PHASENN.md`. In all 8 projects:
`dotnet list package --outdated`: no update left; `--vulnerable --include-transitive`: none; `--deprecated`: none.

## Deviations & follow-ups

- **To do before the tag: print a PDF with a real browser.** Still open since 2.2.0: this machine has no Edge, Chrome
  or Chromium. It is the first command below.
- **Still never run:** a turn that succeeds with a real API key, and the storage tests on SQL Server and on MySQL
  itself. The notes say the latter. The turns with Claude Code were not run either, although the MCP SDK moved: they
  count against a subscription. The published build's MCP server was called over HTTP instead.
- **A user of PostgreSQL or MySQL may have to edit the connection string** (*Database servers* in the notes).
- **The chat can stop short of its last line on a busy machine**, in 2.2.0 too: see `docs/done/FEATURE-93C4-PHASE03.md`.
  Its test, `TheChat_EndsAtItsLastLine_WhileAnAnswerGrows`, can fail when something else uses every core.
- The launch checks cover the start and the MCP server: no tool here drives the window, so Settings › About was not
  opened. The Windows build was published in `FEATURE-93C4-PHASE04`, but not started, and the MSI was not built.
- The Release build carries `2.3.0+4125f01…`, the commit before this one. A build made after the merge carries the merge
  commit.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-93C4-PHASE01.md`.
- `dotnet build Enigma.WorkTracker.slnx -c Release --no-incremental`: 0 warnings, 0 errors.
- Release suite, the five projects side by side, with PostgreSQL 19.0 and MariaDB 12.3.4 on loopback: 1334 total, 1292
  passed, 42 skipped, 0 failed. The skips need SQL Server, Claude Code, a browser or Windows.
- `packaging/linux/publish.sh`, in a copy of the source: exit 0; 74 MB (2.2.0: 79 MB). It reports 2.3.0.
- Empty home (`ENIGMA_WORKTRACKER_HOME`): running after 9 s; no `[ERR]`, `[FTL]` or `[WRN]` line; nothing on stdout or
  stderr.
- Homes written by a published 2.2.0, one on JSON files and one on SQLite (a project, a topic, three tasks, a
  follow-up): 2.3.0 runs after 9 s with no such line, and its MCP server gives the same projects, tasks, follow-ups and
  reminders. The data files are the same byte for byte.
- The notes' advice on certificates, on MariaDB: `VerifyCA` and `VerifyFull` are refused, and both work with
  `DeferCertificateValidation=True`.
- `RELEASENOTES.md`: only additions, on top.

## Documentation sweep

- `README.md`: the what's-new line names 2.3 (this item's step). Nothing else was stale.

## Commands left to the user

Nothing below was run. From the repository root:

```bash
# 0. Before tagging, on a machine with Edge, Chrome or Chromium: the PDF tool with a real browser.
WORKTRACKER_TEST_BROWSER=1 dotnet test --project tests/Enigma.WorkTracker.Assistant.IntegrationTests/Enigma.WorkTracker.Assistant.IntegrationTests.csproj --filter-class "*LiveBrowserPdfTests"
# If you have a key: one real turn billed to it.
WORKTRACKER_TEST_CLAUDE_API_KEY=<your key> dotnet test --project tests/Enigma.WorkTracker.Assistant.IntegrationTests/Enigma.WorkTracker.Assistant.IntegrationTests.csproj --filter-method "*ARealTurn_WithAnApiKey*"
# If you have SQL Server or MySQL: the storage tests, on a database they may fill and empty.
WORKTRACKER_TEST_SQLSERVER="<connection string>" dotnet test --project tests/Enigma.WorkTracker.Core.IntegrationTests/Enigma.WorkTracker.Core.IntegrationTests.csproj
WORKTRACKER_TEST_MYSQL="<connection string>" dotnet test --project tests/Enigma.WorkTracker.Core.IntegrationTests/Enigma.WorkTracker.Core.IntegrationTests.csproj

# 1. Review the run.
git log --first-parent main..feature/2026-12-31-release-2-3-0
git diff main...feature/2026-12-31-release-2-3-0

# 2. Merge into develop, then into main (docs/RELEASE.md, step 2).
git switch develop
git merge --no-ff feature/2026-12-31-release-2-3-0
git switch main
git merge --no-ff develop

# 3. Tag: bare X.Y.Z, as `git tag` shows for the earlier releases.
git tag 2.3.0

# 4. Push.
git push origin develop main
git push origin 2.3.0

# 5. Install on Linux (publishes, then installs under $HOME).
packaging/linux/install.sh
```

```powershell
# The Windows installer (needs: dotnet tool install --global wix). It runs git clean -dxf first.
powershell -ExecutionPolicy Bypass -File packaging\windows\buildmsi.ps1
```

Then the runbook's step 7: the launcher entry starts the application, Settings › About shows 2.3.0, and the existing
data opens.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What comes first in the notes? | The dialogs, then the database servers | The first is seen by everyone; the second can keep a storage from opening, so the introduction points at it | The list of packages |
| Say that SQL Server's follow-ups are fixed? | "Should hold for them too" | The word is reserved there, but no server was run | A plain "fixed"; saying nothing |
| Tests not run here: hold the release back? | Prepare it, with those tests first in the commands | The tag is the user's | Quarantine |
