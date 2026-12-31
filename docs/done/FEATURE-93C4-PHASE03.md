# FEATURE-93C4-PHASE03 — .NET 11 packages, Serilog and MCP

## Summary

The `Microsoft.Extensions.*` and cryptography packages go to 11.0.1, Serilog.Extensions.Hosting to 11.0.1 and the MCP
SDK to 2.5.0. The application stays on .NET 10. It now ships its own `Microsoft.Extensions` set instead of taking half of
it from the ASP.NET Core 10 runtime.

## Files/modules touched

- Modified: `Directory.Packages.props`; `src/Enigma.WorkTracker.Desktop/Enigma.WorkTracker.Desktop.csproj`,
  `src/Enigma.WorkTracker.Assistant/Enigma.WorkTracker.Assistant.csproj`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-93C4.md`

## Packages

| Package(s) | Old | New | Licence |
|---|---|---|---|
| Microsoft.Extensions.DependencyInjection(.Abstractions), .Logging(.Abstractions), .Hosting | 10.0.16 | 11.0.1 | MIT |
| Microsoft.Bcl.Cryptography, System.Security.Cryptography.ProtectedData | 10.0.16 | 11.0.1 | MIT |
| Serilog.Extensions.Hosting, Serilog.Extensions.Logging | 10.0.0 | 11.0.1 | Apache-2.0 |
| ModelContextProtocol.AspNetCore, ModelContextProtocol, .Core | 2.4.1 | 2.5.0 | Apache-2.0 |
| Microsoft.Extensions.AI.Abstractions (transitive) | 10.11.0 | 11.1.0 | MIT |

New in what ships, all MIT and at 11.0.1: the rest of the `Microsoft.Extensions` set, System.Text.Json,
System.Text.Encodings.Web, System.IO.Pipelines, System.Diagnostics.DiagnosticSource and .EventLog. Until now these came
from the runtime.

## Deviations & follow-ups

- **`Microsoft.Extensions.Hosting` is referenced again.** Without it the application ran the host and the configuration of
  ASP.NET Core 10 on abstractions, logging and options at 11. With it, everything it uses of the set is 11.0.1.
  ASP.NET Core itself stays at 10.
- The comment on the `Microsoft.Bcl.Cryptography` pin still holds: SqlClient 8.0.0 is the latest, and asks for 10.0.15.
- `ToContentBlock`, whose output changed in MCP 2.5.0, is not used: the tools return a `CallToolResult`.
- **Follow-up, older than this run: the chat can stop short of its last line while an answer grows.**
  `LongListTests.TheChat_EndsAtItsLastLine_WhileAnAnswerGrows` failed once here, while a ReadyToRun compile ran beside the
  suite. Measured with every core busy, 18 runs each: 5 failures on 2.2.0's source, 8 on this one, always after
  line 29. It passes on a machine that is not saturated. The list never catches up in the 500 tries that follow, so it
  looks like a missed scroll and not only a slow test: worth a `BUG` item.
- Not run: the turns with Claude Code (`WORKTRACKER_TEST_CLAUDE`), which count against a subscription.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-93C4-PHASE01.md`.
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors (NU1510 does not come back at version 11).
- Whole suite: 1334 total, 1226 passed, 108 skipped, 0 failed. The run before it had the failure above.
- `packaging/linux/publish.sh`: exit 0; 74 MB. The published build on an empty temporary home: running after 9 s, no
  `[ERR]`, `[FTL]` or `[WRN]` line.
- The published build's own MCP server, over HTTP with its token: `initialize`, 23 tools, `create_project`, then
  `list_projects` gives the project back.
- `--vulnerable --include-transitive`: no vulnerable package in the 8 projects.

## Documentation sweep

- Nothing stale: the README asks for the .NET 10 and ASP.NET Core 10 runtimes, which has not changed.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| A `Microsoft.Extensions` set of two majors? | One version, by referencing Hosting in the Desktop and in the Assistant | The Desktop calls `Host` itself, and the Assistant's tests then run on what ships | Leave the mix, which happened to work |
| The chat test that can fail under load | Recorded, not touched | Proven older than this run, and unrelated to the packages | Fix it here; a longer wait, which would hide it |
