# FEATURE-5D93 — Project README

## Summary

The one-line `README.md` is replaced by a document with the plan's eleven sections, in order:
1. Enigma.WorkTracker;
2. Concepts;
3. Requirements;
4. Build, test, run;
5. Where the data lives;
6. Storage;
7. Assistant;
8. Project layout;
9. Tests that need something external;
10. Adding a database engine;
11. License.

Every fact was taken from the code or from a completion record in `docs/done/`, not from the plans.

## Files/modules touched

Modified:
- `README.md`
- `docs/roadmap.md`, `docs/plan/FEATURE-5D93.md`

## Deviations & follow-ups

- **Statement tests only.** As FEATURE-7CD8-PHASE03 records, PostgreSQL, SQL Server and MySQL were never
  run against a real server; the README says so. JSON and SQLite run the store contract in the suite.
- **Facts the plan did not list, added because the code has them:**
  - the Dashboard's reminder kinds and their two default durations (3 and 7 days);
  - the follow-up date precisions by name;
  - the tag limits (40 characters, 20 per task);
  - "Copy current data" requires an empty target;
  - `settings.json` is written only on the first change: the launch check showed no file after a start.
- **Two paths that are not in the repository.** `%APPDATA%\Enigma.WorkTracker` and
  `~/.config/Enigma.WorkTracker` are where `AppPaths.CreateDefault` resolves
  `Environment.SpecialFolder.ApplicationData`, on Windows and on Linux.
  - Assumption: the Linux path follows .NET's mapping of that folder. Linux was not run, and the README
    says so.
- **Linux, Edge and Chrome are not verified.** The README states the plan's platform position (Linux
  expected to work, macOS untested) and names the browsers that `BrowserLocator` looks for. None of
  these was exercised during the run.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Name each assistant tool? | No: one line per tool group | As the plan decides; the list is in `WorkTrackerMcpTools.cs` |
| Warn about the server contract tests | "Never point them at a database that holds real data" | `ServerStoreContractTests` drops the five tables after each test |
| How deletion confirmation is described | As instructions to the model, not as a guarantee | Nothing in the code enforces it; the system prompt asks for it |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- **Section 4 commands, run from the repository root:**
  - `dotnet build`: Build succeeded, 0 warnings, 0 errors.
  - `dotnet test`: total 661, succeeded 588, failed 0, skipped 73.
  - `dotnet run --project src/Enigma.WorkTracker.Desktop`, checked as the plan says: the built
    executable was started with a new `ENIGMA_WORKTRACKER_HOME`. After 8 s it was still running and
    had created `assistant/`, `data/`, `files/` and `logs/`, with 0 `[ERR]`/`[FTL]` lines. It was
    stopped by its id and the folder removed.
- **Token check:** a script listed every backticked token of the README and looked it up as a path, or
  with `git grep` in `src/`, `tests/`, `global.json` and `Directory.Packages.props`. All were found
  except:
  - `StorageSettingsViewModel.Providers`, a member reference: the property exists;
  - the two home-folder paths above.
- **"Beacon"** in `README.md`: 0 matches.
- **`git status --short`** before the commit: `README.md`, the roadmap, the plan, and this record once
  written.
- **§7 sweep:** the README is the only living document; no other doc changed.
