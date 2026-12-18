# Release notes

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
