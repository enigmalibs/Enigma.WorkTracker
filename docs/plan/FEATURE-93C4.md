# FEATURE-93C4 — Update the NuGet packages

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-93c4-phase01-enigma-desktop`, `feature/feature-93c4-phase02-avalonia-set`, `feature/feature-93c4-phase03-net11-packages`, `feature/feature-93c4-phase04-database-drivers`
**Run:** feature/2026-12-31-release-2-3-0

## Objective

Every NuGet package of the solution is at its latest stable version, `Enigma.Avalonia.Desktop` first,
and the application behaves as before or better. The application itself stays on .NET 10.

## Context & constraints

- `dotnet list package --outdated` on 2026-12-31 (nuget.org reachable), against 7077651:

  | Package(s) | Current | Latest | Phase |
  |---|---|---|---|
  | Enigma.Avalonia.Desktop | 1.3.0 | 1.4.0 | 01 |
  | Avalonia, .Desktop, .Themes.Fluent, .Fonts.Inter, .Headless | 12.1.4 | 12.2.2 | 02 |
  | Enigma.Icons.Avalonia | 1.0.0 | 1.1.1 | 02 |
  | Microsoft.Extensions.* (5) , System.Security.Cryptography.ProtectedData, Microsoft.Bcl.Cryptography | 10.0.16 | 11.0.1 | 03 |
  | Serilog.Extensions.Hosting | 10.0.0 | 11.0.1 | 03 |
  | ModelContextProtocol.AspNetCore | 2.4.1 | 2.5.0 | 03 |
  | Microsoft.Data.Sqlite | 10.0.16 | 11.0.1 | 04 |
  | Npgsql | 10.0.4 | 11.0.0 | 04 |
  | MySqlConnector | 3.0.0 | 3.1.1 | 04 |

  Already the latest: AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, Dapper,
  Markdown.Avalonia.Tight, Microsoft.Data.SqlClient, Microsoft.Testing.Extensions.CodeCoverage,
  Serilog.Sinks.File, xunit.v3.
- Releases 1.0 to 2.2 held most of these back (`docs/done/FEATURE-EDA0.md`). The request asks for the
  latest of all of them, so that decision is replaced.
- Every new version has a `net10.0` build: the target framework does not move, nor do the .NET 10 and
  ASP.NET Core 10 runtimes a user needs.
- **The order of phases 03 and 04 is imposed:** Npgsql 11 asks for `Microsoft.Extensions.*` 11.0.0, and a
  central version below a dependency's floor fails the restore (NU1605).
- **`DefaultButton` did nothing in Enigma.Avalonia.Desktop 1.3.0; in 1.4.0 it names the button that gets the
  focus when a dialog opens.** Two consequences for this application:
  - `UserFeedback.ConfirmAsync` names the primary button, and every confirmation is one of "Delete … This
    cannot be undone", "Discard changes", "Turn on" (unlimited file access), "Remove" (the API key),
    "Update" (existing items) or "Restart". Unchanged, Enter (or its key repeat, after choosing Delete in a
    menu with the keyboard) would delete at once;
  - in the "New project" and "New topic" dialogs, "Create" is disabled until there is a name, so the focus
    would go to **Cancel**, and Enter would dismiss the form.
- The other behaviour changes of 1.4.0 were checked against the source and need nothing: no dialog is shown
  from a button's command of another (`FormDialogService` submits after the dialog has closed), no
  `DecimalEditor`, `DoubleEditor` or `SingleEditor`, no `Base64Editor`/`HexadecimalEditor`, no use of
  `Enigma.Core` or BouncyCastle, no `Closed` handler, commands from CommunityToolkit.Mvvm only.
- `WorkCard` derives from `SettingsCard` and says in its comments that the library runs its command on any
  button; since 1.4.0 that is the left one only, still on the press. `Styles/WorkCard.axaml` says it copies
  the 1.2.0 template.
- The build machine is Linux, without a database server, a container runtime, a browser Work Tracker can
  print with, or a tool to drive a window. Views are looked at in an off-screen render made in the
  scratchpad, never in the repository.
- Shared root file: `Directory.Packages.props`. Each phase edits its own lines only.

## Acceptance criteria (every phase)

- `dotnet build Enigma.WorkTracker.slnx`: no warning the baseline did not have; the whole suite has no
  failure the baseline did not have.
- `dotnet list package --vulnerable --include-transitive`: no vulnerable package.
- The licences of the packages that come in or move are read, and are permissive; the exceptions are named.

## PHASE01 — Enigma.Avalonia.Desktop 1.4.0

**Status:** DONE

1. `Directory.Packages.props`: Enigma.Avalonia.Desktop 1.3.0 → 1.4.0.
2. `UserFeedback.ConfirmAsync`: the default button is the one that changes nothing, **Cancel**.
3. `NamedEditorView` (projects and topics): the name box takes the focus when the form opens, as
   `EditorHeaderView` does for tasks and follow-ups.
4. Tests, in the window's real dialog: a confirmation opens with Cancel focused, and Enter answers "no"; the
   confirm button still answers "yes"; the project form opens with its name box focused, and again when it
   comes back after a refusal.
5. `WorkCard`: its comments say what 1.4.0 does; the card theme is compared with 1.4.0's.

Accepted when the tests of step 4 pass (and the confirmation one fails without step 2), and renders of the
main pages and of a dialog look as before.

## PHASE02 — Avalonia 12.2.2 and the icons

**Status:** TODO

1. `Directory.Packages.props`: the five `Avalonia*` packages 12.1.4 → 12.2.2, as one set;
   Enigma.Icons.Avalonia 1.0.0 → 1.1.1. Correct the group's comment if it counts wrong.
2. 12.2 brings Fluent 2, "an updated default theme": check which theme `<FluentTheme />` gives, and keep the
   current look unless the library's own theme moved with it.
3. Fix what the build or the tests report; no new API is adopted for its own sake.

Accepted when renders of the main pages, a dialog and the menus, in Dark and Light, show no unwanted change
against 12.1.4, and the Debug application starts without an error in its log.

## PHASE03 — .NET 11 packages, Serilog and MCP

**Status:** TODO

1. `Directory.Packages.props`: Microsoft.Extensions.* (5), System.Security.Cryptography.ProtectedData and
   Microsoft.Bcl.Cryptography → 11.0.1; Serilog.Extensions.Hosting → 11.0.1; ModelContextProtocol.AspNetCore
   → 2.5.0. The comment on the SqlClient pin follows.
2. The shared frameworks stay at 10. Look at which `Microsoft.Extensions.*` assemblies the application then
   ships beside those it takes from the framework, and reference what is needed for the set to be of one
   version, if the mix is a problem.
3. `ToContentBlock` changed in MCP 2.5.0: check that no tool result goes through it.

Accepted when the MCP server's tests pass, the published build starts on a temporary home with no `[ERR]` or
`[FTL]` line, and a tool call over HTTP to the in-process server works on the shipped assemblies.

## PHASE04 — Database drivers

**Status:** TODO

1. `Directory.Packages.props`: Microsoft.Data.Sqlite → 11.0.1, Npgsql → 11.0.0, MySqlConnector → 3.1.1.
2. Npgsql 11 removed multiplexing: a connection string that still has `Multiplexing` or `Write Coalescing
   Buffer Threshold Bytes` is refused. MySqlConnector 3.1 checks certificates more strictly. Check what the
   application says for a connection string its driver refuses, and tell the user in the release notes.
3. SQLitePCLRaw moves from 2.1 to 3.0: check that the native library is in the Linux and Windows publishes,
   and that a database written with the old version opens.
4. Run the storage contract tests on real servers where a server can be run without installing anything:
   PostgreSQL and MariaDB from their official archives, in the scratchpad, with the old drivers too if
   something fails.

Accepted when the SQLite tests pass, and the engines that were not run are named in the completion doc with
the command that runs them.

## Out of scope

- Moving the application to .NET 11 (`net11.0`, SDK, runtimes), or adopting new APIs of the packages.
- `AccentPalette` (new in Enigma.Avalonia.Desktop 1.4.0).
- The version, the release notes and the README's what's-new line: `FEATURE-B8CF`.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Do "all the other packages" include the majors held back so far? | Yes, all of them | The request says "latest version" without exception, and each has a `net10.0` build | Minor and patch only; asking |
| One change or several? | Four phases by risk: Enigma controls, Avalonia, .NET 11 set, drivers | Each can be reviewed, and reverted, alone; NuGet's floors impose the order of the last two | One commit; one per package |
| Does the application move to .NET 11? | No | Not asked; it would change what users must install | `net11.0` |
| Which button does a confirmation focus? | Cancel, for all of them | Most cannot be undone, and one rule is easier to learn; a mouse user sees no difference | Primary, as the code says today; `FocusMainButton="False"`, which leaves the focus behind the dialog; a parameter per confirmation |
| Focus in the project and topic forms? | The name box | Otherwise the update puts it on Cancel; the task and follow-up editors do the same | Leave it on Cancel |
| Drivers whose servers are not here? | Move them, run PostgreSQL and MariaDB from archives in the scratchpad, and name what was not run | The request covers them, and MySqlConnector 3.1 fixes four security advisories | Hold them back again |
| `Microsoft.Extensions.Hosting`, a central version no project references | Moved with its set | It must not fall behind if it is referenced again | Leave it at 10 |

