# FEATURE-5D93 — Project README

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-5d93-project-readme`
**Run:** feature/2026-12-17-feature-0f8a-plus-6

## Objective

Replace the one-line `README.md` by a document that lets someone build, run and understand
Enigma.WorkTracker: what it is, how the data is organized, where it is stored, how to point it at a
database, what the assistant can do and what it needs.

## Context & constraints

- Built last, after `FEATURE-0F8A`, `FEATURE-4B5E`, `FEATURE-7CD8`, `FEATURE-71C3`, `FEATURE-8FE6` and
  `FEATURE-3496`. The README describes what those items delivered: **read the code and the completion
  records in `docs/done/` before writing, and describe what exists**, including any deviation they
  record.
- Reference for structure and tone: `C:\Dev\EnigmaLibs\Enigma.Beacon\README.md`. **Never modify the
  Beacon repository.**
- Only `README.md` changes. `RELEASENOTES.md` stays empty until a release.
- Plain markdown, in English, no badge, no screenshot (none exists), no emoji.

## Decisions

- Sections, in this order:
  1. **Enigma.WorkTracker** — two or three sentences: a desktop app to track work by project and
     topic, with tasks, a timeline of follow-ups, a dashboard and an AI assistant.
  2. **Concepts** — project, topic, task (fields, the eight statuses, the four priorities, tags),
     follow-up (date with its three precisions, title, markdown description); archive versus delete;
     what deleting a project or a topic removes.
  3. **Requirements** — .NET 10 SDK to build; the .NET 10 and ASP.NET Core 10 runtimes to run
     (the assistant hosts a local MCP server); Windows as the main platform, Linux expected to work,
     macOS untested; for the assistant, the Claude Code CLI installed and signed in.
  4. **Build, test, run** — `dotnet build`, `dotnet test`,
     `dotnet run --project src/Enigma.WorkTracker.Desktop`.
  5. **Where the data lives** — the home folder (`%APPDATA%\Enigma.WorkTracker`), its sub-folders,
     `settings.json`, the override `ENIGMA_WORKTRACKER_HOME`, one running instance per home folder.
  6. **Storage** — the five providers; for each database one example connection string (the
     watermarks of the storage settings); the SQLite rules (blank means `worktracker.db` in the data
     folder, a relative path is resolved against the data folder); the database must exist on a
     server engine and the app creates its tables; the connection string is stored protected on
     Windows and in plain text elsewhere; switching storage and copying the data; a shared database
     is last-writer-wins.
  7. **Assistant** — how it works in two sentences (Claude Code CLI, local MCP server); what it can
     do (the tool groups, not the full list); that it may delete and how it is told to confirm; the
     three file-access levels; the default model and where to change it; that a conversation lasts
     for one run of the app.
  8. **Project layout** — the three source projects and two test projects, one line each; `docs/`
     with the roadmap, plans and completion records.
  9. **Tests that need something external** — the environment variables
     `WORKTRACKER_TEST_POSTGRES`, `WORKTRACKER_TEST_SQLSERVER`, `WORKTRACKER_TEST_MYSQL`,
     `WORKTRACKER_TEST_CLAUDE`, `WORKTRACKER_TEST_BROWSER`, what each enables and what it needs.
  10. **Adding a database engine** — the five places to touch (dialect class, provider enum,
      `SqlDialects.For`, the provider list of the settings page, the package).
  11. **License** — MIT, pointing to `LICENSE.md`.
- State plainly which database engines were run against a real server during the build and which
  were verified by statement tests only (from the completion record of `FEATURE-7CD8` PHASE03).
- No promise about features that do not exist (import from Beacon, export, packaging).

## Steps

1. Read `docs/done/*.md` and note every deviation from the plans.
2. Check each command of section 4 by running it (`dotnet run` only as the launch check: start the
   built executable with `ENIGMA_WORKTRACKER_HOME` set to a new temporary folder, wait 8 seconds,
   stop it).
3. Check each fact against the code: the home folder and override (`AppPaths.cs`), the provider list
   and connection-string rules (`WorkTrackerStoreFactory.cs`, `SqliteDialect.cs`), the tool names
   (`WorkTrackerMcpTools.cs`), the file-access levels (`AssistantFileAccess.cs`), the default model
   (`AssistantSettings.cs`), the test variables (search `WORKTRACKER_TEST_` in `tests/`).
4. Write `README.md` with the eleven sections.

## Acceptance criteria

- `README.md` has the eleven sections in order.
- Every command in it was run and worked; every path, type name and environment variable in it
  exists in the repository (check with a search for each).
- A search for "Beacon" in `README.md` finds nothing.
- `git status --short` lists `README.md`, the roadmap, this plan and the completion record only.
- `dotnet build`: 0 warnings, 0 errors (nothing else changed).

## Out of scope

- User guides under `docs/guides/`, release notes, a `SECURITY.md`, NuGet or installer packaging
  (release work).
- Screenshots.
- Documentation of the Beacon-to-WorkTracker differences.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| When is the README written? | As the last item | It describes what was built, checked against the code | Writing it first: it would describe intentions |
| One README or a set of guides? | One README | The project has no release yet; guides belong to the release work | A `docs/guides/` tree now |
| List all 23 assistant tools? | No, the groups only | The list lives in the code and would go stale | A full reference table |
| Say which databases were really tested? | Yes | Two engines may have been verified without a server; a reader must know | Listing all four as equally supported |
