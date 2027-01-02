# Release notes

## 2.4.0 — 2027-01-02

The application has a new window: it draws its own title bar, and the navigation bar takes less room. You
choose what both show. **The new window was run on Linux only, not yet on Windows or macOS.**

### The window

- **The title bar** has the icon and the title on the left, and three buttons on the right: switch between the
  light and the dark theme, About, and Settings. Switching the theme is the same as choosing it in Settings: it is
  saved, and a system theme is no longer followed until you choose *System* again.
- **The navigation bar** shows small icons, with the name in a tooltip. For the former look, choose *Large icons
  with names* in Settings › Shell.
- **Settings › Shell** is new. It puts the navigation bar on the left, on the right, at the top or at the bottom,
  draws its entries in one of four ways, and shows or hides the icon, the title and each button of the title bar.
  A change applies at once.
- On Linux with X11, the window has rounded corners. Windows and macOS draw the corners themselves.
- The assistant has not moved: its button and its panel are on the right of the page.

### Text fields

- **Fixed: in the description of a project or of a topic, a long line was not wrapped** and ran out of the box. The
  box was also one line high when the form opened; it now shows six.
- The descriptions of tasks and follow-ups and the assistant's message box look and behave like the other fields.
- Every text field has a menu with Cut, Copy and Paste on a right click. Most had none.
- The names of the fields are easier to read, and a field stands out more when it has the cursor.

### Settings

- **Fixed:** when a new theme could not be saved, going back to the former one did nothing.

### Compatibility

- Your data and your settings are used as they are. `settings.json` gets a `shell` part the first time a setting is
  changed; 2.3.0 ignores it, and drops it when it saves a setting itself.
- The application still runs on .NET 10 and ASP.NET Core 10: there is nothing new to install.

### Dependencies

- Enigma.Avalonia.Desktop 1.4.0 → 1.6.0.
- Nothing is held back, and no package has a known vulnerability.

## 2.3.0 — 2026-12-31

Every library the application is built on is now at its latest version. That changes how dialogs open, and
two errors with database servers were found and fixed on the way. If your data is on a PostgreSQL, MySQL or
MariaDB server, read *Database servers* before you update.

### Dialogs

- **A confirmation opens on Cancel.** Pressing Enter as soon as it appears changes nothing: to delete, choose
  the other button. Until now the keyboard stayed on the page behind the dialog.
- The forms of a project and of a topic open with the cursor in the name box, as those of a task and of a
  follow-up already did.
- The export and import dialogs open on their main button.

### Database servers

- **Fixed: follow-ups could not be read on MariaDB**: the database reported an error in the SQL syntax. The
  cause is a word that MySQL and SQL Server reserve as well, so the correction should hold for them too.
- **Fixed: the open tasks could not be read on PostgreSQL**, which the reminders need.
- **PostgreSQL:** take `Multiplexing` and `Write Coalescing Buffer Threshold Bytes` out of your connection
  string, even if they are turned off. The driver no longer knows them, and the storage does not open.
- **MySQL and MariaDB:** the driver fixes four security advisories, and checks certificates more strictly. With
  `SslMode=VerifyCA` or `VerifyFull`, a certificate your computer does not trust is now refused. Have your
  computer trust it; for MariaDB, `DeferCertificateValidation=True` brings the previous behaviour back.

### Compatibility

- Your data and your settings are used as they are: no change to the JSON files, the databases, the export
  file or `settings.json`.
- The application still runs on .NET 10 and ASP.NET Core 10: there is nothing new to install.
- The storage was tested on JSON files, SQLite, PostgreSQL 19 and MariaDB 12.3, and not on a real SQL Server or
  MySQL server.

### Dependencies

- Enigma.Avalonia.Desktop 1.3.0 → 1.4.0, which no longer brings Enigma.Core and BouncyCastle.Cryptography;
  Enigma.Icons.Avalonia 1.0.0 → 1.1.1.
- Avalonia, as one set: 12.1.4 → 12.2.2.
- `Microsoft.Extensions.*`, Microsoft.Bcl.Cryptography and System.Security.Cryptography.ProtectedData 10.0.16 →
  11.0.1; Serilog.Extensions.Hosting 10.0.0 → 11.0.1; ModelContextProtocol.AspNetCore 2.4.1 → 2.5.0.
- Microsoft.Data.Sqlite 10.0.16 → 11.0.1, with SQLite 3.53.4; Npgsql 10.0.4 → 11.0.0; MySqlConnector 3.0.0 →
  3.1.1.
- Nothing is held back, and no package has a known vulnerability.

## 2.2.0 — 2026-12-30

No new screen this time: the whole application was reviewed, and this release brings what came out of
it. Your files and secrets are better protected, a failure is shown and logged instead of lost, and
long lists build only what you look at.

### Protection

- **HTML to PDF.** The page the assistant prints is now given to the browser by the application itself,
  and the browser reaches nothing else: no network, and no file but the images, fonts, style sheets and
  scripts beside the page. Until now, nothing kept a page from opening any file your account can read.
- **On Linux and macOS**, `settings.json`, which may hold your API key and your connection string, and
  the assistant's `mcp-config.json` can be opened by your account only. So can the application's
  folder. What an earlier version left open is closed at the first start. A folder of your own, set
  with `ENIGMA_WORKTRACKER_HOME`, keeps its permissions; the two files in it are closed. Windows needed
  no change.
- **SQL Server.** The example connection string no longer turns off the check of the server's
  certificate. A note under the box says when `TrustServerCertificate=True` is needed, and what it
  does. A connection string already saved is not changed.

### When something goes wrong

- An unexpected error in the open window no longer closes the application: a message says so, the
  details are in the log, and what you were typing is still there.
- A page that cannot be loaded, and work that fails in the background, are now shown and logged.
- When `settings.json` cannot be read, the application starts with the default settings, the default
  storage included, and tells you, instead of not starting. Until the next start it saves no setting,
  so your file is never replaced by the defaults.
- Copying the data to a new storage is all or nothing: if it fails, the new storage is still empty and
  you can try again.
- An import writes the projects, the topics, the tasks and the follow-ups each in one go. If one of them
  fails, nothing of it is stored; importing the same file again still finishes the job. When the
  assistant deletes several tasks or follow-ups at once, either all go or none does.
- Messages are in the application's own words. The technical text of an error it did not expect is in the
  log only, and is no longer given to the assistant.
- At each start, one line of the log gives the version, the build, the application's folder, the
  storage, and the assistant's file access and sign-in: the line to copy into a bug report.

### Everyday use

- The task list, the timeline and the assistant's chat build only the items in view, however long they
  are.
- When the data changes, the Dashboard and the Projects page update the rows that changed and keep the
  others, with the focus where it was.
- In Settings, the path of Claude Code is saved when you leave its box or press Enter, and the reminders'
  numbers shortly after the last key, instead of at every key.
- A screen reader reads the label of the buttons that have an icon and a text; some were read as a
  technical name.
- On the dark theme, the shadow of a card being dragged can be seen.

### Compatibility

- Your data and your settings are used as they are: no change to the JSON files, the databases, the
  export file or `settings.json`.
- Coming from 2.0, read the 2.1.0 section below as well: it says which account the assistant uses after
  the update.
- The way the databases are read and written was reworked. As before, it was tested on SQLite, and not
  on a real PostgreSQL, SQL Server or MySQL server.

### Dependencies

- No change. Still held back: the Avalonia set (12.1.4; 12.1.6 and 12.2.2 are out, to be moved as one),
  MySqlConnector 3.1.0, whose storage tests need a MySQL server, the .NET 11 majors of the `Microsoft.*`
  packages, Npgsql 11 and Serilog.Extensions.Hosting 11, and ModelContextProtocol.AspNetCore 2.5.0,
  which asks for .NET 11 assemblies. No package has a known vulnerability.

## 2.1.0 — 2026-12-29

The assistant can now be paid for in two ways, chosen in Settings: an Anthropic API key, or the Claude
subscription Claude Code is signed in with. Until now only the subscription worked.

### The assistant's sign-in

- Settings has a new card, **Assistant sign-in**, between "Assistant" and "Assistant file access". Its
  "Sign in with" list offers **Anthropic API key** and **Claude subscription**. The choice is saved at
  once and used from the next message.
- **Anthropic API key** is the choice of a first use. Each message is billed to your Anthropic API
  account, at the model's price per token. Create a key in the Claude Console (platform.claude.com),
  type it in the "API key" box and press **Save**.
- The key is never shown again: the box holds only what you type. Enter another key to replace it, or
  press **Remove**, which asks first.
- The key is saved in `settings.json`: on Windows, encrypted for the current Windows user (DPAPI);
  elsewhere, in plain text, and the card says so.
- The key is given to Claude Code as the `ANTHROPIC_API_KEY` variable of its process only, never on a
  command line or in the log. Only the key entered in Settings is used: an `ANTHROPIC_API_KEY` in your
  own environment is still ignored, as are `ANTHROPIC_AUTH_TOKEN`, `ANTHROPIC_BASE_URL` and the
  Bedrock, Vertex and Foundry switches.
- **Claude subscription** works as before: sign in once with `claude`, then `/login`. A key saved
  earlier stays saved and unused, and the card says so.
- Claude Code is needed in both cases. With an API key it does not need to be signed in.

### What the assistant says

- Without a saved key, the assistant starts nothing and answers: "No API key is saved. Enter your
  Anthropic API key in Settings > Assistant sign-in, or choose your Claude subscription there."
- A key is not checked when it is saved. A key Anthropic refuses is reported when you send a message:
  "Anthropic refused the API key. Check it in Settings > Assistant sign-in, or choose your Claude
  subscription there."
- A key that cannot be read, because it was encrypted for another Windows user or on another system,
  must be entered again. The card and the assistant say so.
- The panel's status line names the account. Before the first message: "Uses your Anthropic API
  key." or "Uses your Claude subscription." After an answer: the model, with "API key" or with the
  subscription's 5-hour limit.
- The Assistant card in Settings shows the state of the chosen sign-in, and checks it again by itself
  when the sign-in or the key changes.

### Upgrading from 2.0

- An installation that has a `settings.json` keeps the Claude subscription: nothing changes.
- An installation where no setting was ever changed has no `settings.json`. It starts on the API key,
  as a first use does, and the assistant asks for a key. To keep the subscription, choose **Claude
  subscription** in Settings › Assistant sign-in.

### File access

- With **App folder** access, the assistant can no longer read `settings.json`, which may hold your
  API key. As before, it cannot change it.
- With **Unlimited** access nothing is out of reach, `settings.json` and the key included.

### Compatibility

- Your data is untouched: no change to the JSON files, the databases or the export file.
- `settings.json` gains two values under `assistant`: `authentication` and `apiKey`. An earlier
  version ignores them, and drops them the next time it saves a setting.

### Dependencies

- No change. MySqlConnector 3.1.0 is out and was held back: its storage tests need a MySQL server,
  which the build machine does not have. Still held back: the Avalonia set (12.1.4; 12.1.6 and 12.2.2
  are out, to be moved as one), the .NET 11 majors of the `Microsoft.*` packages, Npgsql 11 and
  Serilog.Extensions.Hosting 11, and ModelContextProtocol.AspNetCore 2.5.0, which asks for .NET 11
  assemblies. No package has a known vulnerability.

## 2.0.0 — 2026-12-18

Your work can now leave the application and come back: export projects, topics, tasks and timelines to
one file, and import them again, here or on another computer, whatever the storage.

### Import and export

- The Projects page has two new buttons between "New project" and Refresh: **Import**, always
  available, and **Export**, once there is a project.
- Both show the same tree: the projects (archived ones included, marked "(archived)"), their topics,
  and under each topic a **Tasks** and a **Timeline** group with their items. Everything is selected
  at first; "Select all" and "Select none" reset the tree, and Space toggles the selected row.
- Two rules keep a selection whole: unchecking an item unchecks everything under it; checking one
  checks everything under it and every item above it, so a task never travels without its topic and
  project. A dash shows an item selected without everything under it.
- **Export** asks for a file, proposing `enigma-work-tracker-<date>.json`, and writes one JSON file,
  whatever storage the data is in.
- **Import** asks for a file, then shows its content. It matches items by id: what is new is created;
  what exists, marked "Update" in the tree, is replaced by the file's version after a confirmation
  that gives the counts. Nothing is deleted, and what exists keeps its place; new projects and topics
  go last. An "Importing…" card covers the window while it runs, then a message gives the created and
  updated counts.
- A project name used by another project, or a topic name used in the same project, is refused before
  anything is written, and the dialog says which.
- A storage error half-way leaves what was written: importing the same file again finishes the job.
- The file is plain JSON: it is not encrypted, and holds no setting.

### Ids

- New projects, topics, tasks and follow-ups get a time-ordered id: a version 7 UUID, which starts
  with its creation time (the idea of a ULID, in the standard UUID form). Existing ids are unchanged.

### Compatibility

- The data of 1.x opens as it is, in JSON files and in every database: no schema change.
- The export file is format version 1. A file from a newer format is refused with a message, as is a
  file that is not an export.
- Why 2.0: this is the first release that moves your data in and out of the application, and its file
  is a new format meant to last.

### Dependencies

- No change. Still held back: the Avalonia set (12.1.4; 12.1.6 and 12.2.2 are out, to be moved as
  one), the .NET 11 majors of the `Microsoft.*` packages, Npgsql 11 and Serilog.Extensions.Hosting 11,
  and ModelContextProtocol.AspNetCore 2.5.0, which asks for .NET 11 assemblies. No package has a known
  vulnerability.

## 1.2.0 — 2026-12-18

The application now introduces itself by its name in words, Enigma Work Tracker, and says which build
is running in a new About dialog.

### The name

- The title bar, the taskbar and the messages say **Enigma Work Tracker** instead of
  `Enigma.WorkTracker`: the storage restart question, the storage errors at startup, the assistant
  panel's and the Settings page's texts, and the assistant when it introduces itself or names its
  folder. On Windows, Task Manager and the executable's properties show it too.
- Nothing moves: the data folder (`%APPDATA%\Enigma.WorkTracker`, `~/.config/Enigma.WorkTracker`),
  `ENIGMA_WORKTRACKER_HOME`, the executable and the installer keep their names, so an update finds
  your projects, tasks and settings where they were.

### About

- Settings ends with an **About** card. Its "About Enigma Work Tracker" button opens a dialog with
  the application's icon, its name, its version, the build it was cut from (a short commit, which can
  be selected and copied into a bug report) and its copyright.

### Dependencies

- No change. Still held back: the Avalonia set (12.1.4; 12.2.2 is out, to be moved as one), the .NET 11
  majors of the `Microsoft.*` packages, Npgsql 11 and Serilog.Extensions.Hosting 11, and
  ModelContextProtocol.AspNetCore 2.5.0, which asks for .NET 11 assemblies. No package has a known
  vulnerability.

## 1.1.0 — 2026-12-18

A Dashboard refinement: its rows now say what each task is, and it no longer greets you with a warning
it already shows.

### The Dashboard

- Each task shows its kind's icon (a meeting, a phone call, a bug, … the same icon as on the topic's
  cards) in place of the reason icon. The colour still tells the urgency: red for Critical, orange for
  High. The reason stays in the row's text ("Overdue by 2 days", "Blocked", …), and hovering the icon
  names the kind.
- The "N overdue items need your attention" warning no longer appears at startup: the Overdue tile and
  the Critical group already show it.

### Dependencies

- No change. Still held back: the Avalonia set (12.1.4; 12.2.2 is out, to be moved as one), the .NET 11
  majors of the `Microsoft.*` packages, Npgsql 11 and Serilog.Extensions.Hosting 11, and
  ModelContextProtocol.AspNetCore 2.5.0, which asks for .NET 11 assemblies.

## 1.0.0 — 2026-12-18

The first release: a desktop application to track your work by project and topic. Each topic holds its
tasks and a timeline of follow-ups (calls, meetings, decisions, notes); a Dashboard shows what needs
attention; and an AI assistant reads and changes your data through your own Claude subscription.

### Projects and topics

- Projects group topics; both carry a Markdown description, and names are unique (a project's across
  the application, a topic's within its project, case ignored). A topic can move to another project
  with its tasks and follow-ups.
- The Projects page shows one tile per project. A click on its header unfolds its topics; a right
  click opens its menu: New topic, Edit, Move up, Move down, Archive, Delete.
- Each topic is a card with its open tasks and follow-ups counted. A click anywhere on it opens the
  topic; a right click (or the menu key) opens its menu: Open, Edit, Move up, Move down, Archive,
  Delete.
- Projects, and topics within their project, are reordered by dragging: a copy of the card follows the
  pointer, the card itself fades in its place, and a dashed tile opens where it will land. Escape
  calls the drag off.
- Archiving hides a project or a topic with everything in it, and "Show archived" brings it back.
  Deleting asks first, with the counts of what goes with it.

### Tasks and the timeline

- A topic's page shows its tasks and its timeline **side by side** (the default) or **one above the
  other**; two buttons at the top switch, the choice is remembered, and the bar between the lists
  drags to share the room.
- Tasks are cards: their kind's icon (a meeting, a phone call, a bug, development work, … 19 kinds),
  the title, then the status, priority, due date, requester and tags. A click anywhere opens the task;
  a right click opens Mark done, Edit, the eight statuses and Delete. Closed tasks are hidden until
  "Show closed".
- Follow-ups are dated cards, newest first, with the date in front of the title and a preview of the
  description while folded. A click unfolds the full Markdown description; a right click opens Edit
  and Delete. A date can be exact, a day, or approximate.
- Tasks and follow-ups are created and edited on full pages, with Save (`Ctrl+S`), Cancel (`Escape`)
  and Delete, and the description taking the rest of the height.
- Both lists have a search box.

### The Dashboard

- The tasks that need attention across every project: overdue, due today, due soon, blocked, high or
  urgent, to test, and waiting for too long, narrowed to a project, a topic or a tag. Settings ›
  Reminders sets "soon" (3 days) and "too long" (7 days).

### Storage

- JSON files by default, or SQLite, PostgreSQL, SQL Server and MySQL / MariaDB, chosen in Settings ›
  Storage, with a connection test and a copy of the current data into the new storage. On Windows the
  connection string is saved encrypted for the current user.
- PostgreSQL, SQL Server and MySQL were not run against a real server during development: their
  statements are covered by tests, their contract tests run when pointed at a server.

### The assistant

- Claude Code, on your computer and with your subscription, reads and changes your data through a
  local MCP server (`127.0.0.1` only, a token renewed at each start). Open it with `Ctrl+Shift+A`, the
  button on the window's right edge, or "Ask the assistant" on the Dashboard.
- It manages projects, topics, tasks and follow-ups, summarizes a period, reports what needs attention,
  and asks you a question with options to click when it needs you to choose. It deletes only what your
  own message asked for, confirms before larger deletions, and every deletion is logged.
- File access is off by default; "App folder" and "Unlimited" open it further.

### Look and installation

- Light, dark, or the system's theme (Settings › Appearance).
- The application has its icon, on the executable, the window and the shortcuts.
- Windows: `packaging\windows\buildmsi.ps1` builds an MSI that installs "Enigma Work Tracker" for all
  users, with desktop and program-menu shortcuts, and upgrades the next versions in place.
- Linux: `packaging/linux/install.sh` installs for the current user, with a launcher entry and icons,
  and `uninstall.sh` removes it. Your data is never touched by either.

### Compatibility

- Windows is the main platform. Linux is expected to work but was not tested; macOS is untested.
- Runs on the .NET 10 and ASP.NET Core 10 runtimes (the Linux installer bundles them by default).
- The assistant needs Claude Code, installed and signed in; everything else works without it.
- Data lives in `%APPDATA%\Enigma.WorkTracker` on Windows and `~/.config/Enigma.WorkTracker` on Linux,
  or in `ENIGMA_WORKTRACKER_HOME`.

### Dependencies

- Built on Avalonia 12.1.4, Enigma.Avalonia.Desktop 1.3.0 (moved from 1.2.0 for this release) and
  Enigma.Icons.Avalonia 1.0.0, CommunityToolkit.Mvvm 8.4.2, and ModelContextProtocol 2.4.1.
- Held back for later: the Avalonia 12.2 set, the .NET 11 packages, and ModelContextProtocol 2.5.0
  (it requires .NET 11 extension libraries).

### Version

- 1.0.0, for the whole solution (`Directory.Build.props`).
