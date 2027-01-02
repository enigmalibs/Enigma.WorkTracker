# Enigma.WorkTracker

Enigma Work Tracker is a desktop application to track your work by project and topic. Each topic holds its tasks and a timeline of follow-ups: calls, meetings, decisions, notes. A Dashboard shows what needs attention, and an AI assistant reads and changes your data, with your own Anthropic API key or Claude subscription.

> **What's new in 2.4** — a window with its own title bar and a narrow navigation bar, which Settings › Shell changes, and long descriptions that wrap in every form. See RELEASENOTES.md.

## Concepts

- **Project**: groups topics. It has a name (unique, case ignored) and a markdown description.
- **Topic**: belongs to one project and holds tasks and follow-ups. Its name is unique within its project. A topic can move to another project and takes its tasks and follow-ups with it.
- **Task**: belongs to one topic.
  - Fields: a title, a kind, a markdown description, a status, a priority, a requester, a due date and tags.
  - Kinds: `General`, `Meeting`, `PhoneCall`, `Email`, `Message`, `ClientVisit`, `Development`, `Bug`, `Repair`, `Test`, `Review`, `Documentation`, `Research`, `Decision`, `Deployment`, `Administrative`, `Training`, `Support` and `Planning`. The kind is shown as an icon.
  - Statuses: `Idea`, `Todo`, `InProgress`, `Waiting`, `Blocked`, `ToTest`, `Done` and `Cancelled`. `Done` and `Cancelled` are the closed statuses.
  - Priorities: `Low`, `Normal`, `High` and `Urgent`.
  - Tags: short words stored in lower case, at most 40 characters each and 20 per task.
- **Follow-up**: something that happened in a topic. It has a date, a kind, a title and a markdown description, from one sentence to a full meeting summary. Its kinds are those of a task. The date has one of three precisions:
  - `Exact`: the date and time are known;
  - `Day`: the day is known, not the time;
  - `Approximate`: the day is an estimate.
- **Ids**: every project, topic, task and follow-up gets an id when it is created, and keeps it for life: a version 7 UUID, which starts with its creation time, so ids sort in creation order (the idea of a ULID, in the standard UUID form). Export and import match items by their id.
- **Archive or delete**: archiving a project or a topic hides it, with its tasks and follow-ups. Nothing is removed: the Projects page shows archived items when "Show archived" is checked, and they can be unarchived.
  - Deleting cannot be undone.
  - Deleting a project deletes its topics and all their tasks and follow-ups.
  - Deleting a topic deletes its tasks and follow-ups.
  - The app asks for a confirmation that gives these counts.

A topic's page shows its tasks and its timeline side by side (the default) or one above the other. The two buttons at the top of the page switch between them, and the choice is remembered. Drag the bar between the two lists to share the room differently.

The Dashboard lists the tasks that need attention: overdue, due today, due soon (3 days by default), blocked, of high or urgent priority, to test, or waiting for too long (7 days by default). Settings › Reminders changes both durations.

The window has a navigation bar on the left and its own title bar, with three buttons: switch between the light and the dark theme, About, and Settings. Settings › Shell puts the navigation bar on another side, shows the names of its entries or larger icons, and chooses what the title bar shows.

## Requirements

- The .NET 10 SDK, to build.
- The .NET 10 and ASP.NET Core 10 runtimes, to run. The ASP.NET Core runtime is needed because the assistant hosts a small local server.
- Windows is the main platform. Linux is expected to work but was not tested; macOS is untested.
- For the assistant only: Claude Code installed, and an Anthropic API key or a Claude subscription.
  - Use the native installation: `claude.exe` on Windows, `claude` on Linux.
  - With an API key: enter it in Settings › Assistant sign-in. Claude Code does not need to be signed in.
  - With a Claude subscription: run `claude`, then `/login`, and choose "Claude subscription" in Settings › Assistant sign-in.
  - Everything else works without it.

## Build, test, run

From the repository root:

```
dotnet build
dotnet test
dotnet run --project src/Enigma.WorkTracker.Desktop
```

The tests run on the Microsoft Testing Platform (see `global.json`). Tests that need a database server, Claude Code or a browser are in the two `*.IntegrationTests` projects, and skipped unless you turn them on: see [Tests that need something external](#tests-that-need-something-external).

## Publish

The publish scripts run `dotnet publish` from any directory: a Release build compiled ReadyToRun, which
runs on the installed .NET 10 and ASP.NET Core 10 runtimes, with the application icon beside the
executable as `app.ico`.

| Platform | Script | Result |
|----------|--------|--------|
| Windows | `packaging\windows\publish.ps1` or `publish.bat` | `src\Enigma.WorkTracker.Desktop\bin\Release\net10.0\win-x64\publish\` |
| Linux | `packaging/linux/publish.sh` | `src/Enigma.WorkTracker.Desktop/bin/Release/net10.0/linux-x64/publish/` |

## Windows installer

`packaging\windows\buildmsi.ps1` (or `buildmsi.bat`, from a `cmd` prompt) builds
`artifacts\Enigma.WorkTracker.X.Y.Z.msi` in one step:

1. it runs `git clean -dxf`, which deletes **every file git does not track**: build output,
   `artifacts\`, IDE folders, and any new file you have not added yet;
2. it publishes with `publish.ps1`;
3. it packages the result, uncompressed, with Enigma.Msi. A copy of Enigma.Msi's worker is in
   `packaging\windows\Enigma.Msi.Worker\`.

The MSI installs **Enigma Work Tracker** for all users in `%ProgramFiles%\Enigma Work Tracker`, with a
shortcut on the desktop and one in the program menu. It replaces an earlier version installed from an
MSI. The version is the one in `Directory.Build.props`. Building it needs Windows and the WiX CLI
(`dotnet tool install --global wix`) as well as the .NET 10 SDK; the installed application needs the
.NET 10 and ASP.NET Core 10 runtimes (and, for the assistant, Claude Code, as under **Requirements**).
Your data stays where it was (see **Where the data lives**): installing, upgrading or uninstalling the
application does not touch it.

```powershell
.\packaging\windows\buildmsi.ps1
# Under Windows PowerShell's default execution policy, which refuses local scripts:
powershell -ExecutionPolicy Bypass -File packaging\windows\buildmsi.ps1
```

## Install on Linux

`packaging/linux/install.sh` builds the application from this repository and installs it for you (no
root, no `sudo`, nothing outside your home directory), so that **Enigma Work Tracker** is in your
application launcher:

```bash
./packaging/linux/install.sh
```

| What | Where (`XDG_DATA_HOME` and `XDG_BIN_HOME` are honoured) |
|------|---------------------------------------------------------|
| The application | `~/.local/share/enigma-work-tracker` |
| A launcher command, `enigma-work-tracker` | `~/.local/bin/enigma-work-tracker` |
| The desktop entry | `~/.local/share/applications/enigma-work-tracker.desktop` |
| The icon, in eight sizes | `~/.local/share/icons/hicolor/<N>x<N>/apps/enigma-work-tracker.png` |

By default the .NET runtimes are bundled with the application (about 150 MB), so it runs whatever is
installed on the machine. `--framework-dependent` builds against the installed .NET 10 and ASP.NET
Core 10 runtimes instead (about 46 MB); `--from DIR` installs a directory you published yourself, and
`--rid` picks another runtime identifier. Run the installer again to upgrade in place.
`./packaging/linux/uninstall.sh` removes those four things and nothing else: your data in
`~/.config/Enigma.WorkTracker` (or in `ENIGMA_WORKTRACKER_HOME`) is left as it is.

## Where the data lives

Everything lives in one home folder:
- `%APPDATA%\Enigma.WorkTracker` on Windows;
- `~/.config/Enigma.WorkTracker` on Linux.

To use another folder, set `ENIGMA_WORKTRACKER_HOME`.

| Path | Holds |
|------|-------|
| `settings.json` | The settings: appearance, shell, storage, reminders, assistant, with the assistant's API key when one is saved. It is written the first time a setting is changed; until then the defaults apply. |
| `data/` | The JSON files (`projects.json`, `topics.json`, `tasks.json`, `follow-ups.json`) and the default SQLite database, `worktracker.db`. |
| `assistant/` | The assistant's working folder, with `mcp-config.json`, rewritten at each start. |
| `files/` | The files the assistant creates, unless told to save them elsewhere. |
| `logs/` | One `worktracker-<date>.log` per day; the last seven are kept. |

Only one instance runs per home folder: a second start exits at once.

## Storage

Choose where the data is kept in Settings › Storage.

| Provider | Example connection string |
|----------|---------------------------|
| JSON files (the default) | None: a folder, `data/` by default |
| SQLite | `Data Source=worktracker.db` |
| PostgreSQL | `Host=localhost;Database=worktracker;Username=me;Password=…` |
| SQL Server | `Server=localhost;Database=worktracker;Trusted_Connection=True` |
| MySQL / MariaDB | `Server=localhost;Database=worktracker;User ID=me;Password=…` |

- **SQLite**:
  - an empty connection string means `worktracker.db` in the `data/` folder;
  - a relative file is resolved against the `data/` folder;
  - the folder of an absolute file is created if it is missing.
- **PostgreSQL, SQL Server and MySQL**: the database must exist. Enigma Work Tracker creates its tables. A database created by an earlier version is upgraded when the app starts.
- **SQL Server, on your own computer only**: if the server's certificate is refused, add `TrustServerCertificate=True`. It turns the check of the server's identity off: leave it out for any other server.
- **The connection string** is saved in `settings.json`:
  - on Windows, encrypted for the current Windows user (DPAPI);
  - elsewhere, in plain text, in a file only your account can open.

  An encrypted value cannot be read by another user or on another system: enter it again there.
- **Switching storage**:
  1. Pick the provider and enter its location.
  2. Optionally press **Test** to open the storage once.
  3. Press **Apply**. With "Copy current data to the new storage" (checked by default), every project, topic, task and follow-up is copied, ids unchanged. The new storage must then be empty.
  4. Restart, which the app offers to do: the change takes effect then.
- **Shared database**: several computers may use one server database, but nothing coordinates them. The last write wins, and a change made on another computer is not pushed to this one.

**What was tested.** The test suite runs the storage contract on JSON files and on SQLite. For version 2.3.0 it was also run on real PostgreSQL 19 and MariaDB 12.3 servers. SQL Server and MySQL itself were **not** run: their SQL statements and connection handling are covered by statement tests. The contract tests of the servers are skipped unless you point them at one (see below).

## Import and export

The Projects page has two buttons for moving data between homes, computers or storages:
- **Export** opens a tree of your projects, topics, tasks and timelines, archived ones included. Choose what goes in, press **Export**, then pick the file.
- **Import** asks for a file, then shows the same tree with the file's content. Items already stored here carry an "Update" chip, and the summary above the tree counts them.

Everything is checked at first. **Select all** and **Select none** reset the tree; Space toggles the selected row. Two rules keep a selection whole:
1. unchecking an item unchecks everything under it;
2. checking an item checks everything under it and every item above it: a task never travels without its topic and project.

A dash means the item is selected but not everything under it, such as a topic without its tasks.

**What an import does:**
- it matches items by id: an unknown id is created, a known id is replaced by the file's version, timestamps included. When the selection holds items that already exist, a confirmation "Update existing items" gives their counts first;
- it never deletes or archives anything the file does not hold;
- what exists keeps its position; new projects and topics go last, in the file's order;
- a project name already used by another project here, or a topic name already used in the same project, is refused before anything is written: the dialog opens again with the reason above the tree. Rename the item, or leave it out;
- a storage error stops it half-way, leaving what it wrote: import the same file again to finish it.

**The file** is plain, unencrypted JSON (`.json`), readable by any editor. It holds the selected projects, topics, tasks and follow-ups, and nothing from the settings. A file from a newer version of Enigma Work Tracker is refused. Its shape, shortened:

```json
{
  "format": "enigma-work-tracker",
  "formatVersion": 1,
  "appVersion": "2.0.0",
  "projects": [ { "id": "…", "name": "…", "description": null, "sortOrder": 0, "isArchived": false, "createdAt": "…", "updatedAt": "…" } ],
  "topics": [ { "id": "…", "projectId": "…", "name": "…" } ],
  "tasks": [ { "id": "…", "topicId": "…", "title": "…", "status": "Todo", "tags": [] } ],
  "followUps": [ { "id": "…", "topicId": "…", "occurredAt": "2026-12-12T14:37:00", "precision": "Exact", "title": "…" } ]
}
```

## Assistant

**How it works.** The assistant runs Claude Code on your computer, with your Anthropic API key or your Claude subscription. The app hosts a local MCP server, through which Claude Code reads and changes your data. The server listens on `127.0.0.1` only, on a random port, and requires a token renewed at each start.

Open it with the button on the right edge of the window or `Ctrl+Shift+A`, or with "Ask the assistant" on the Dashboard. With each message, the app sends the current date and time and, when a topic's page is open, that topic. So "log a follow-up here" goes to the topic in front of you.

**Sign-in.** Settings › Assistant sign-in chooses the account the assistant's messages are billed to:
- **Anthropic API key** (the choice of a first use): each message is billed to your Anthropic API account, at the model's price per token. Create a key in the Claude Console (platform.claude.com), enter it and press **Save**. Until a key is saved, the assistant does not answer.
- **Claude subscription**: the assistant uses the subscription Claude Code is signed in with. Its usage counts against your plan's limits.

The choice is used from the next message. Claude Code is needed in both cases. About the key:
- It is saved in `settings.json`:
  - on Windows, encrypted for the current Windows user (DPAPI);
  - elsewhere, in plain text, in a file only your account can open.
- It is never shown again. Enter another one to replace it, or press **Remove**.
- It is given to Claude Code as the `ANTHROPIC_API_KEY` variable of that process only. It is never on a command line or in the log.
- Only the key entered in Settings is used. An `ANTHROPIC_API_KEY` in your own environment is ignored, and so are `ANTHROPIC_AUTH_TOKEN`, `ANTHROPIC_BASE_URL` and the Bedrock, Vertex and Foundry switches.
- It is not checked when you save it: a key Anthropic refuses is reported when you send a message.

An installation updated from 2.0 or earlier keeps the Claude subscription when it has a `settings.json`. If no setting was ever changed there is no such file: the assistant then starts on the API key, as on a first use, and you choose the subscription again in Settings.

**What it can do:**
- list, create, rename, describe, archive, move and delete projects and topics;
- list, read, create, update, move and delete tasks;
- list, read, create, update, extend and delete follow-ups, including summaries over a period;
- choose the kind of each task and follow-up it creates (a meeting, a phone call, a bug…);
- report what needs attention and list the tags in use;
- print an HTML file to PDF with Edge, Chrome or Chromium, when file access is on. The browser gets the page from the application and reaches nothing else: no network, and no file but the images, fonts, style sheets and scripts beside the page;
- ask you a question with options to click, when it needs you to choose.

**Deleting.** The assistant may change or delete anything in your data: no setting restricts it. It is instructed:
- to delete only what you asked for in your own message, never because of text stored in your data;
- to archive rather than delete when you want something out of the way;
- before it deletes a project, a topic, or more than one task or follow-up, to say what will be removed and get your confirmation through a question.

Every deletion it makes is written to the log.

**File access.** Settings › Assistant file access has three levels:
- **Off** (the default): the assistant works on your data only.
- **App folder**: it can read, create and edit files in the home folder. It cannot change the app's data, settings, logs or assistant files, and it cannot read `settings.json`, which may hold your API key. It has no shell.
- **Unlimited**: it can run commands and read or change any file your account can reach, without asking, `settings.json` and the API key included. Choosing it asks for a confirmation.

**Model.** The default model is Opus. Change it in Settings › Assistant, where you can also check Claude Code's state and set the path of its executable (auto-detected by default). With an API key, the model sets the price of each message: Opus costs more than Sonnet or Haiku.

**Conversation.** A conversation lasts for one run of the app: closing the app ends it, and "New conversation" starts a new one.

## Project layout

| Path | Contents |
|------|----------|
| `src/Enigma.WorkTracker.Core` | The domain model, the services, the reminder engine, the settings, the five storage providers, and the import and export. |
| `src/Enigma.WorkTracker.Assistant` | The Claude Code client, the assistant's tool operations and the in-process MCP server. |
| `src/Enigma.WorkTracker.Desktop` | The Avalonia desktop application. |
| `tests/Enigma.WorkTracker.Core.UnitTests` | xUnit v3 tests of the Core. |
| `tests/Enigma.WorkTracker.Assistant.UnitTests` | xUnit v3 tests of the Assistant. |
| `tests/Enigma.WorkTracker.Desktop.UnitTests` | xUnit v3 tests of the Desktop application. |
| `tests/Enigma.WorkTracker.Core.IntegrationTests` | The storage contract on a real PostgreSQL, SQL Server or MySQL / MariaDB. |
| `tests/Enigma.WorkTracker.Assistant.IntegrationTests` | Real Claude Code turns and real PDF prints. |
| `packaging/` | The application icon's sources (`packaging/icon/`), the Windows publish and installer scripts with Enigma.Msi's worker (`packaging/windows/`), and the Linux publish and install scripts with their desktop entry and icons (`packaging/linux/`). |
| `docs/` | The roadmap (`docs/roadmap.md`), one plan per work item (`docs/plan/`), one completion record per delivered piece (`docs/done/`), and the release runbook (`docs/RELEASE.md`). |

A source file holds one top-level type and has its name. Families of small records are the exception, and share a file: `Rows.cs` in Core, `AssistantEvent.cs`, `ToolArgs.cs` and `ToolDtos.cs` in Assistant.

## Tests that need something external

These tests are in projects of their own, and skipped unless their environment variable is set:

| Variable | Set it to | Runs | Needs |
|----------|-----------|------|-------|
| `WORKTRACKER_TEST_POSTGRES` | A PostgreSQL connection string | The storage contract on PostgreSQL | A database the tests may fill and empty |
| `WORKTRACKER_TEST_SQLSERVER` | A SQL Server connection string | The storage contract on SQL Server | The same |
| `WORKTRACKER_TEST_MYSQL` | A MySQL or MariaDB connection string | The storage contract on MySQL / MariaDB | The same |
| `WORKTRACKER_TEST_CLAUDE` | `1` | Three real Claude Code turns, which count against your Claude subscription, and one with a key Anthropic refuses, which costs nothing | Claude Code installed and signed in with a subscription |
| `WORKTRACKER_TEST_CLAUDE_API_KEY` | An Anthropic API key | One real Claude Code turn, billed to that key | Claude Code installed |
| `WORKTRACKER_TEST_BROWSER` | `1` | A real HTML-to-PDF print, and a page that tries to reach a file and a server | Edge, Chrome or Chromium installed |

The first three are in `Enigma.WorkTracker.Core.IntegrationTests`, the others in `Enigma.WorkTracker.Assistant.IntegrationTests`. Set the variables, then run the project:

```bash
dotnet test --project tests/Enigma.WorkTracker.Core.IntegrationTests
dotnet test --project tests/Enigma.WorkTracker.Assistant.IntegrationTests
```

The database tests drop their tables after each test: never point them at a database that holds real data.

## Adding a database engine

Five places to touch:

1. A dialect class that derives from `SqlDialect`, in `src/Enigma.WorkTracker.Core/Storage/Sql/`: its name, connection, column types, description and pool clearing.
2. A value in `StorageProviderKind`, in `src/Enigma.WorkTracker.Core/Settings/StorageSettings.cs`.
3. Its case in `SqlDialects.For`.
4. Its entry, a label and an example connection string, in `StorageSettingsViewModel.Providers` (`src/Enigma.WorkTracker.Desktop/ViewModels/Settings/StorageSettingsViewModel.cs`).
5. Its ADO.NET package: a `PackageVersion` in `Directory.Packages.props` and a `PackageReference` in `src/Enigma.WorkTracker.Core/Enigma.WorkTracker.Core.csproj`.

To test it against a server, add a class that derives from `ServerStoreContractTests`, in `tests/Enigma.WorkTracker.Core.IntegrationTests`, as the three existing engines do.

## License

MIT: see [LICENSE.md](LICENSE.md).
