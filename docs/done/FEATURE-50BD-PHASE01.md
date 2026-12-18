# FEATURE-50BD-PHASE01 — Dependency refresh and license audit

## Summary

Before 1.0.0, the dependencies were checked against nuget.org and their licences read. One package
moves: **Enigma.Avalonia.Desktop 1.2.0 → 1.3.0** (backward compatible, same Avalonia 12.1.4 floor, no
API or theme-key change per its notes). Everything else outdated is held back, each for a stated
reason. No package is vulnerable, and every licence of what ships is permissive, with one flag: the
SqlClient SNI native library's Microsoft redistributable terms.

## Files/modules touched

- Modified: `Directory.Packages.props`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-50BD.md` (status; the branch name, see below)
- Modified: `docs/done/FEATURE-60B9-PHASE03.md` (a wrong sentence, see *Documentation sweep*)

## Version changes

| Package | Old | New |
|---|---|---|
| Enigma.Avalonia.Desktop | 1.2.0 | 1.3.0 |

## Held back

| Package(s) | Current | Newest | Why |
|---|---|---|---|
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter | 12.1.4 | 12.2.2 | A version-coupled set, held unless opted in (house rule); bump it as one later |
| Microsoft.Extensions.* (5), Microsoft.Data.Sqlite, System.Security.Cryptography.ProtectedData, Microsoft.Bcl.Cryptography | 10.0.16 | 11.0.1 | New major (.NET 11 band); the app targets .NET 10 |
| Npgsql | 10.0.4 | 11.0.0 | New major |
| Serilog.Extensions.Hosting | 10.0.0 | 11.0.1 | New major |
| ModelContextProtocol.AspNetCore | 2.4.1 | 2.5.0 | A minor, but it requires `Microsoft.Extensions.*.Abstractions` 11.0.1 and `Microsoft.Extensions.AI.Abstractions` 11.1.0: .NET 11 assemblies over the ASP.NET Core 10 shared framework. Restored, then reverted |

The `Microsoft.Bcl.Cryptography` transitive pin stays: `Microsoft.Data.SqlClient` is still 8.0.0, which
asks for the vulnerable 10.0.15.

## Licence audit (runtime packages of `src/`, transitive included: 72)

| Licence | Packages |
|---|---|
| MIT (51) | Avalonia 12.1.4 and its platform packages (Win32, X11, Native, FreeDesktop, FreeDesktop.AtSpi, Skia, HarfBuzz, Remote.Protocol, Themes.Fluent, Fonts.Inter, Desktop, BuildServices), SkiaSharp 3.119.4 and natives, HarfBuzzSharp 8.3.1.3 and natives, MicroCom.Runtime, Tmds.DBus.Protocol, CommunityToolkit.Mvvm 8.4.2, Markdown.Avalonia.Tight 12.0.2 with ColorDocument/ColorTextBlock.Avalonia, BouncyCastle.Cryptography 2.6.2, Microsoft.Data.SqlClient 8.0.0 (+ Abstractions, Internal.Logging), Microsoft.SqlServer.Server, Microsoft.Data.Sqlite(.Core) 10.0.16, MySqlConnector 3.0.0, Microsoft.Extensions.* 10.0.x, Microsoft.IO.RecyclableMemoryStream, System.* 10.0.x |
| Apache-2.0 (12) | Dapper 2.1.100, ModelContextProtocol(.Core, .AspNetCore) 2.4.1, Serilog 4.4.2, Serilog.Extensions.Hosting/Logging 10.0.0, Serilog.Sinks.File 8.0.0, SQLitePCLRaw.* 2.1.14 |
| PostgreSQL (1) | Npgsql 10.0.4 (permissive, BSD-like) |
| MIT, own (5) | Enigma.Avalonia.Desktop 1.3.0, Enigma.Core, Enigma.Icons, Enigma.Icons.Avalonia, Enigma.Icons.Phosphor 1.0.0 (`LICENSE.md`, Josué Clément) |
| BSD-3-Clause (1) | Avalonia.Angle.Windows.Natives (ANGLE; `LICENSE` file) |
| **Microsoft redistributable (1) — flagged** | Microsoft.Data.SqlClient.SNI.runtime 8.0.0: `Microsoft.Data.SqlClient.SNI.dll` ships in the Windows publish. Its terms allow distributing it inside an application (not standalone) and ask that end users be bound by terms at least as protective; the SQL Server provider needs it. Not a blocker; recorded for the release |
| Not shipped (1) | AvaloniaUI.DiagnosticsSupport 2.2.3 (no licence metadata): Debug only, its assets are excluded from Release (`IncludeAssets None`); absent from the publish folder |

Also inside shipped packages: the Inter font (SIL OFL 1.1) in Avalonia.Fonts.Inter, the Phosphor
icon artwork (MIT) in Enigma.Icons.Phosphor. Build-time only: Avalonia.BuildServices.

## Deviations & follow-ups

- The dev branch is `feature/feature-50bd-phase01-dependencies`, not the plan's
  `…-dependency-refresh`; the plan's Branch line now names it.
- `WorkCard`'s theme copies the 1.2.0 card template; the 1.3.0 sources are not at hand to diff, so the
  look was compared on screenshots (below) instead.
- Follow-up: bump the Avalonia set to 12.2.x as one change after the release.

## Build/test evidence

Baseline: see `docs/done/FEATURE-86D5-PHASE01.md` (0 warnings; 707 tests, 631 passed, 76 skipped).

- `dotnet list Enigma.WorkTracker.slnx package --outdated`: the list above.
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 710 total, 634 passed, 76 skipped, 0 failed.
- `dotnet list Enigma.WorkTracker.slnx package --vulnerable --include-transitive`: no vulnerable package
  in any of the five projects.
- Launch check: running after 8 s, no `Error` or `Fatal` entry.
- Headless harness on the topic page with 1.3.0: the library's expanders (timeline) and the `WorkCard`s
  (tasks) look as before, side by side on one screenshot; their interactions unchanged.

## Documentation sweep

- `docs/done/FEATURE-60B9-PHASE03.md`: one sentence said the installer's `--rid` default changed; it did
  not (only the closing terminal hint did). Corrected.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| ModelContextProtocol 2.5.0 | Held at 2.4.1 | It pulls .NET 11 extension assemblies into a .NET 10 app: a major move in effect |
| Enigma.Avalonia.Desktop 1.3.0 | Taken | Same Avalonia floor, no API or theme change, looks identical |
