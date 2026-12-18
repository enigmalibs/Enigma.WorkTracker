# FEATURE-1AE3 — Import and export

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-1ae3-phase01-time-ordered-ids`, `feature/feature-1ae3-phase02-exchange-file`, `feature/feature-1ae3-phase03-import-service`, `feature/feature-1ae3-phase04-selection-tree`, `feature/feature-1ae3-phase05-export-dialog`, `feature/feature-1ae3-phase06-import-dialog`
**Run:** feature/2026-12-18-feature-1ae3-feature-1e74

## Objective

The user can **export** projects, topics, tasks and timeline items (follow-ups) to **one JSON file**
and **import** such a file again, whatever storage is in use (JSON files or a database). Items are
matched **by id only**: an import creates the items whose id is unknown and updates those whose id
exists, so a renamed item is never duplicated. New ids are time-ordered, like a ULID. The Projects
page gains **Import** and **Export** buttons; each opens a dialog with a tree of checkboxes (projects,
their topics, the tasks and timeline items of each topic), everything selected by default.

## Context & constraints

- **The ids already exist.** `Project`, `Topic`, `TaskItem` and `FollowUp` (`Core/Domain/`) each have
  `required Guid Id`. The JSON store writes it as `"id"` in `projects.json`, `topics.json`,
  `tasks.json`, `follow-ups.json`; the SQL stores have `id VARCHAR(36) PRIMARY KEY` (a `D`-format
  GUID, `RowMapper.FromGuid` / `ToGuid`). Every repository is keyed by id (`IRepository<T>`:
  `GetAsync(Guid)`, `UpdateAsync` and `DeleteAsync` by id, `InsertAsync` refuses a duplicate id). No
  repository and no schema changes. Only the generation changes: the four services call
  `Guid.NewGuid()` (random, version 4).
- `Guid.CreateVersion7(DateTimeOffset)` and `Guid.Version` are in the BCL (the solution targets
  `net10.0`). Checked on this machine's SDK: version 7, the 48 leading bits are the timestamp's Unix
  milliseconds, and the `D` strings sort by time.
- Services (`Core/Services/`): constructor `(IWorkTrackerStore, IDataChangeNotifier, TimeProvider,
  DataWriteLock)`; every write takes the one `DataWriteLock` (not re-entrant) and notifies after
  releasing it. Rules live in the services, not the stores: project names are unique (case ignored),
  topic names are unique within their project, field limits are in `DomainRules` (internal).
  `ProjectService.Ordered` / `TopicService.Ordered` (internal static) give the display order.
- No store has a transaction across repositories. The house answer (`ProjectService.DeleteAsync`,
  `StorageTransferService`) is an order that leaves a valid tree at every step. The JSON store
  rewrites a whole file per write.
- Every `IDataChangeNotifier.Changed` subscriber reloads on any event, debounced (150 ms).
- JSON conventions (`JsonWorkTrackerStore.SerializerOptions`): camelCase, indented, enums by name.
  Checked: System.Text.Json refuses a missing `required` property, a malformed GUID and an unknown
  enum name (`JsonException`), but accepts a numeric enum value, a `null` for a non-nullable string
  and a `null` list item: those must be validated by hand.
- Desktop: dialogs go through `IContentDialogService` (host `HostDialog`, min 420, max 900 × 720; a
  dialog always closes on its primary button, so a refused action reopens it: see
  `WorkspaceEditor.RunEditorAsync` / `ShowAsync`). Pickers: `IFileDialogService` string overloads
  (`using Enigma.Avalonia.Desktop.Services;`). Messages: `IUserFeedback`. The house limit is **four
  constructor dependencies** (bundles: `SettingsSections`, `ReminderFeedTriggers`);
  `ProjectsPageViewModel` already has four. ViewModels: `ObservableObject`, `field`-keyword
  properties, explicit `RelayCommand` / `AsyncRelayCommand` properties, no source generators. Views
  need `x:DataType`. No `TreeView` is used in the app yet. Icons: `<ei:Icon Kind="…"/>`; the Phosphor
  names used below exist in the referenced package.
- Tests: xUnit v3 on Microsoft.Testing.Platform, `Core.UnitTests` only (`InternalsVisibleTo`); fakes
  in `tests/Enigma.WorkTracker.Core.UnitTests/Fakes/` (`InMemoryWorkTrackerStore`,
  `RecordingNotifier`, `FixedTimeProvider`, `Entities`). **No Desktop test project.**
  `TreatWarningsAsErrors` and `EnforceCodeStyleInBuild` are on; every file declares its usings; Core
  awaits with `ConfigureAwait(false)`, Desktop does not.
- Commands: `dotnet build Enigma.WorkTracker.slnx`, `dotnet test --solution Enigma.WorkTracker.slnx`.

## Decisions

- **Ids.** The type stays `Guid`; new ids are version 7 UUIDs made by `EntityId.New(now)`. Their text
  form stays the 36-character `D` form everywhere (files, databases, the assistant's tools). Ids made
  before this change stay as they are.
- **Namespace** `Enigma.WorkTracker.Core.Exchange` (folder `Core/Exchange/`), apart from
  `Core/Storage/StorageTransferService` (which copies a whole store into an empty one).
- **One file**, JSON, extension `.json`:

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

  The four lists hold the domain records as the JSON store writes them (the sample shortens them).
  A file is **closed**: every topic's project and every task's and follow-up's topic is in it.
- **An import creates or updates by id and never deletes.** The file's version of an existing item
  replaces the stored one, timestamps included. Positions: an existing project or topic keeps its
  `SortOrder`; a new one goes after the existing ones, in the file's order.
- **A name clash is refused before anything is written**: an imported project (or topic) whose name
  is held by a stored project (or a stored topic of the same project) with another id that the import
  does not itself replace.
- **No transaction**: parents first (projects, topics, tasks, follow-ups). A failure half-way leaves
  a valid tree, and importing the same file again finishes the job (the import is idempotent).
- **Selection** (both dialogs). Each node has a checkbox. Two rules:
  1. unchecking a node unchecks everything under it;
  2. checking a node checks everything under it **and every node above it** (an item is never
     exported or imported without its parents).

  Unchecking the children one by one leaves the parent selected: "the topic, without its tasks". The
  box shows three states: checked (the item and everything under it), a dash (the item, but not
  everything under it), empty (not the item). A click on a dash unchecks.
- **Tree shape**: project → topic → a `Tasks` group and a `Timeline` group (each only when it has
  items) → the tasks / the follow-ups. A group has no item of its own: it is selected exactly when
  one of its children is. Archived projects and topics are listed, suffixed "(archived)".
- The selection rules live in Core (`ExchangeTree`), where they are tested; the Desktop ViewModels
  wrap them.
- Export: the dialog first, then the save picker. Import: the open picker first, then the dialog,
  then a confirmation **only when a selected item already exists**.

## PHASE01 — Time-ordered ids (UUID v7)

**Status:** DONE
**Branch:** `feature/feature-1ae3-phase01-time-ordered-ids`

### Steps

1. Create `src/Enigma.WorkTracker.Core/Domain/EntityId.cs`: `public static class EntityId` with
   `public static Guid New(DateTimeOffset timestamp) => Guid.CreateVersion7(timestamp);`. Its doc
   says: the id of a project, topic, task or follow-up; a version 7 UUID (RFC 9562) whose 48 leading
   bits are `timestamp` in Unix milliseconds and whose other bits are random; like a ULID, ids sort
   by creation time (their `D` text too) and are unique across machines.
2. `Core/Services/ProjectService.cs`, `TopicService.cs`, `TaskService.cs`, `FollowUpService.cs`: in
   `CreateAsync`, `Id = Guid.NewGuid()` becomes `Id = EntityId.New(now)` (`now` is already read from
   `_time` just above in each).
3. Tests:
   - `tests/Enigma.WorkTracker.Core.UnitTests/Domain/EntityIdTests.cs`: `Version == 7`;
     `Convert.ToInt64(id.ToString("N")[..12], 16) == timestamp.ToUnixTimeMilliseconds()`; two ids of
     the same timestamp differ; the `D` string of an id made 1 ms earlier sorts first
     (`string.CompareOrdinal`).
   - `Services/ProjectServiceTests.cs`, `TopicServiceTests.cs`, `TaskServiceTests.cs`,
     `FollowUpServiceTests.cs`: one test each, `Create_GivesATimeOrderedId`: the created item's id
     has version 7 and carries the fixed clock's time (same expression as above).
4. `README.md`, *Concepts*: a bullet after **Follow-up** — "**Ids**: every project, topic, task and
   follow-up gets an id when it is created, and keeps it for life: a version 7 UUID, which starts
   with its creation time, so ids sort in creation order (the idea of a ULID, in the standard UUID
   form)."

### Acceptance criteria

- `git grep -n "Guid.NewGuid" -- src/Enigma.WorkTracker.Core` prints nothing.
- The new tests pass; no existing test changes.
- `dotnet build`: 0 warnings / 0 errors. `dotnet test`: no failure the baseline did not have.

## PHASE02 — Exchange file and export service

**Status:** DONE
**Branch:** `feature/feature-1ae3-phase02-exchange-file`

### Steps

All new files are in `src/Enigma.WorkTracker.Core/Exchange/`, namespace
`Enigma.WorkTracker.Core.Exchange`.

1. `WorkspaceData.cs`: `public sealed record WorkspaceData(IReadOnlyList<Project> Projects,
   IReadOnlyList<Topic> Topics, IReadOnlyList<TaskItem> Tasks, IReadOnlyList<FollowUp> FollowUps)`
   with `public static WorkspaceData Empty { get; }` and `public int Count` (the four counts added).
2. `ExchangeFormat.cs`: `public static class ExchangeFormat` — `public const string FormatName =
   "enigma-work-tracker"`, `public const int CurrentFormatVersion = 1`, `public const string
   FileExtension = "json"`, `internal const long MaxFileBytes = 256L * 1024 * 1024`, and `internal
   static readonly JsonSerializerOptions SerializerOptions`: camelCase, `WriteIndented`, a
   `JsonStringEnumConverter`, `Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)` (accented
   letters stay readable).
3. `ExchangeDocument.cs`: `internal sealed class ExchangeDocument` with settable `string? Format`,
   `int FormatVersion`, `string? AppVersion`, `List<Project>? Projects`, `List<Topic>? Topics`,
   `List<TaskItem>? Tasks`, `List<FollowUp>? FollowUps`.
4. `ExchangeFileException.cs`: `public sealed class ExchangeFileException : Exception` (the two
   usual constructors) — the export file could not be written, or the import file could not be read
   or is not valid.
5. `Core/Services/DomainRules.cs`: add `public const int MinFollowUpYear = 1900;` and `MaxFollowUpYear
   = 2200;`; `FollowUpService` uses them in place of its private `MinYear` / `MaxYear`.
6. `ExchangeValidator.cs`: `internal static class ExchangeValidator` with `public static
   IReadOnlyList<string> Validate(WorkspaceData data)`. It never throws and treats every reference
   as possibly `null`. A `null` item gives `The data holds an empty item.`; every other error is
   `<Kind> "<name or title; the id in D form when blank>": <message>` with Kind `Project`, `Topic`,
   `Task` or `Follow-up`:

   | Item | Checks (messages) |
   |---|---|
   | each | id `Guid.Empty` → `the id is missing.`; id already met in any of the four lists → `its id is used twice.` |
   | Project | `DomainRules.RequireLength`: name required, ≤ `NameMaxLength`; description ≤ `DescriptionMaxLength`. Name held by an earlier project of `data` (`OrdinalIgnoreCase`) → `another project has this name.` |
   | Topic | name and description as a project; `ProjectId` not a project of `data` → `its project is missing.`; name held by an earlier topic of the same project → `another topic of its project has this name.` |
   | Task | title required, ≤ `TitleMaxLength`; description ≤ `DescriptionMaxLength`; requester ≤ `RequesterMaxLength`; `Status`, `Priority`, `Kind` not defined → `the status / priority / kind is not valid.`; `Tags` null, or `DomainRules.NormalizeTags` reports an error or returns another sequence → `its tags are not valid.`; `TopicId` not a topic of `data` → `its topic is missing.` |
   | Follow-up | title required, ≤ `TitleMaxLength`; description ≤ `FollowUpDescriptionMaxLength`; `Precision`, `Kind` not defined → as above; year outside `MinFollowUpYear`..`MaxFollowUpYear` → `the date is out of range.`; `TopicId` → `its topic is missing.` |

7. `ImportFile.cs`: `public sealed record ImportFile(WorkspaceData Data, IReadOnlySet<Guid>
   ExistingIds)` — a file's content and the ids of its items that the store already holds.
8. `WorkspaceExchangeService.cs`: `public interface IWorkspaceExchangeService` and `public sealed
   class WorkspaceExchangeService` with the constructor `(IWorkTrackerStore store, DataWriteLock
   writeLock, ILogger<WorkspaceExchangeService> logger)`:
   - `Task<WorkspaceData> ReadWorkspaceAsync(CancellationToken cancellationToken = default)`: under
     the write lock, reads the four lists; leaves out a topic whose project is missing and a task or
     follow-up whose (remaining) topic is missing, logging one warning with their number when there
     is any; returns the lists in **canonical order**: projects by `ProjectService.Ordered`; topics
     project by project, each by `TopicService.Ordered`; tasks and follow-ups by `CreatedAt`, then
     `Id`. Archived items are included.
   - `Task ExportAsync(string filePath, WorkspaceData data, CancellationToken cancellationToken =
     default)`: validates (`ExchangeValidator`; any error → `DomainValidationException(errors)`,
     nothing written); builds the document (`Format`, `FormatVersion`, `AppVersion =
     ProductInformation.Version`, the lists in canonical order whatever order `data` has); writes it
     to `filePath + ".tmp"`, then `File.Move(tmp, filePath, overwrite: true)`. `IOException`,
     `UnauthorizedAccessException` or `NotSupportedException` → the temporary file is removed (best
     effort) and `ExchangeFileException("The file {path} could not be written: {message}")`. Logs,
     at Information, the four counts and the path. The token is checked before the write; the write
     itself is not cancelled.
   - `Task<ImportFile> ReadFileAsync(string filePath, CancellationToken cancellationToken =
     default)`: every failure is an `ExchangeFileException` naming the path — the file does not
     exist; it is larger than `MaxFileBytes` (`is too large to be an export.`); it cannot be read;
     `JsonException` or a `null` document (`is not a valid export: {message}`); `Format` is not
     `FormatName` (`is not an {ProductInformation.DisplayName} export.`); `FormatVersion` above
     `CurrentFormatVersion` (`was created by a newer version of {DisplayName} (format version
     N).`) or below 1 (`has no valid format version.`); validation errors (`is not valid:` followed
     by the first 5 errors and, beyond, ` (and N more)`). Missing lists read as empty. Then it reads
     the four store lists (no lock) and returns the data with the ids of its items found in the
     list of the **same kind**.
9. `Core/ServiceCollectionExtensions.cs`: `services.AddSingleton<IWorkspaceExchangeService,
   WorkspaceExchangeService>();`; `ServiceCollectionExtensionsTests` asserts it resolves.
10. Tests, in `tests/Enigma.WorkTracker.Core.UnitTests/Exchange/`:
    - `SampleWorkspace.cs`: a helper building a workspace with every field used — two projects (one
      archived, one with a description), three topics, tasks with tags (one accented, `"été"`), a
      due date, a `Done` task with `CompletedAt`, follow-ups of the three precisions.
    - `ExchangeValidatorTests.cs`: the sample has no error; one case per row and message of the
      table above (a `null` item, a `null` name and `null` tags included).
    - `WorkspaceExchangeServiceTests.cs` (`InMemoryWorkTrackerStore`, a temporary directory removed
      in `Dispose`): export then `ReadFileAsync` gives back every record field for field (compare
      tags as `StorageTransferServiceTests` does); the file's text has `"format":
      "enigma-work-tracker"`, `"formatVersion": 1`, `"status": "Done"` and `été` unescaped; a subset
      is written as given; an unclosed selection (a topic without its project) throws
      `DomainValidationException` and leaves no file; a missing target folder throws
      `ExchangeFileException` and leaves no `.tmp`; `ReadFileAsync` refuses, each with its message:
      a missing file, text that is not JSON, `{}`, `formatVersion` 2 and 0, an item without `id`, an
      unknown status name, a numeric status `99`, a topic whose project is absent, the same id
      twice, a `null` item; `ExistingIds` holds exactly the ids present in the store, by kind;
      `ReadWorkspaceAsync` returns archived items, in canonical order, without orphans.

### Acceptance criteria

- A file written by `ExportAsync` is read back by `ReadFileAsync` with equal records.
- Exporting the same selection twice gives byte-identical files.
- Every refusal listed in step 10 is an `ExchangeFileException` (reading) or a
  `DomainValidationException` (exporting) with the message given; no partial or temporary file stays.
- `dotnet build`: 0 warnings / 0 errors. `dotnet test`: no failure the baseline did not have.

## PHASE03 — Import service: create or update by id

**Status:** DONE
**Branch:** `feature/feature-1ae3-phase03-import-service`

### Steps

1. `Core/Exchange/ExchangeCounts.cs`: `public readonly record struct ExchangeCounts(int Projects,
   int Topics, int Tasks, int FollowUps)` with `public int Total`.
   `Core/Exchange/ImportResult.cs`: `public sealed record ImportResult(ExchangeCounts Created,
   ExchangeCounts Updated)`.
2. `WorkspaceExchangeService`: the constructor gains `IDataChangeNotifier notifier` (four
   dependencies); the interface gains `Task<ImportResult> ImportAsync(WorkspaceData data,
   CancellationToken cancellationToken = default)`. Under the write lock, for the whole call (never
   call `ReadWorkspaceAsync` from it: the lock is not re-entrant):
   1. Read the four stored lists.
   2. Collect errors, and throw `DomainValidationException(errors)` before any write when there is
      one: `ExchangeValidator.Validate(data)`; then, for each project of `data`, a stored project
      with the same name (`OrdinalIgnoreCase`) whose id is **not** an id of `data.Projects` → `A
      project named "{name}" already exists.`; for each topic of `data`, a stored topic with the
      same `ProjectId` and name whose id is not an id of `data.Topics` → `A topic named "{name}"
      already exists in the project "{project name}".`
   3. Projects, in `ProjectService.Ordered(data.Projects)` order: a stored id → `UpdateAsync(project
      with { SortOrder = stored.SortOrder })`; an unknown id → `InsertAsync(project with { SortOrder
      = next++ })`, `next` starting at the stored maximum + 1 (0 for an empty store).
   4. Topics, project by project in that order, each by `TopicService.Ordered`: a stored id in the
      same project → update keeping the stored `SortOrder`; a stored id in another project (the file
      moves it) or an unknown id → update or insert with the next `SortOrder` of its project (the
      maximum among the stored topics of that project + 1, then counting up).
   5. Tasks, then follow-ups, in the order given: update when the id is stored, insert otherwise,
      fields as given — except a follow-up's `OccurredAt`, stored as
      `DomainRules.NormalizeOccurredAt(OccurredAt, Precision)`.
   6. An `UpdateAsync` that returns `false` (the item went away meanwhile) is followed by an
      `InsertAsync` and counts as created. `cancellationToken.ThrowIfCancellationRequested()` before
      each item.
3. After the lock is released, in a `finally` (so also when a write failed): one
   `notifier.Notify(kind, Created | Updated, id)` per item written, in the order written. On
   success, log at Information the created and updated totals; when a write throws, log the
   exception at Error with the number of items written so far, and let it propagate.
4. Tests, `Exchange/WorkspaceImportTests.cs` (`InMemoryWorkTrackerStore`, `RecordingNotifier`):
   - into an empty store: everything is created; the counts; the records equal the given ones with
     `SortOrder` renumbered from 0 in the given order; one `Created` event per item, projects before
     topics before tasks before follow-ups;
   - the same data again: everything is updated, the store is unchanged;
   - an update replaces the name, description, archive flag, status, tags, dates, `CreatedAt` and
     `UpdatedAt`, and keeps the stored `SortOrder`;
   - a new project lands after the stored ones, new topics after the stored topics of their project,
     both in the given order; a topic the data moves to another project lands last there;
   - stored items absent from the data are untouched;
   - a project name held by another stored id is refused with its message, nothing is written, no
     event is raised; the same for a topic in its project; no refusal when the stored holder of the
     name is replaced by the same import (two projects swapping names);
   - an unclosed selection is refused with nothing written;
   - a write failure half-way (a test decorator whose task repository throws `StorageException` on
     its second insert): the exception propagates, the projects and topics are stored, events were
     raised for exactly what was written, and importing again completes;
   - a follow-up with seconds, or with `DateTimeKind.Utc`, is stored normalized;
   - the import waits for the write lock.
5. `Exchange/WorkspaceExchangeRoundTripTests.cs`: a `JsonWorkTrackerStore` holding the sample →
   `ReadWorkspaceAsync` → `ExportAsync` → `ReadFileAsync` → `ImportAsync` into an empty SQLite
   `SqlWorkTrackerStore` gives equal records, and the same from SQLite back to JSON (store set-up as
   in `StorageTransferServiceTests`).

### Acceptance criteria

- Importing a file twice changes nothing the second time and reports every item as updated.
- A refused import (name clash, invalid data) writes nothing.
- The round trip JSON store → file → SQLite store → file → JSON store preserves every record.
- `dotnet build`: 0 warnings / 0 errors. `dotnet test`: no failure the baseline did not have.

## PHASE04 — Selection tree with cascading checks

**Status:** TODO
**Branch:** `feature/feature-1ae3-phase04-selection-tree`

### Steps

1. `Core/Exchange/ExchangeNodeKind.cs`: `public enum ExchangeNodeKind { Project, Topic, TaskGroup,
   FollowUpGroup, Task, FollowUp }`.
2. `Core/Exchange/ExchangeNode.cs`: `public sealed class ExchangeNode` (internal constructor, built
   by the tree):
   - `Kind`; `ExchangeNode? Parent`; `IReadOnlyList<ExchangeNode> Children`;
   - `Project? Project`, `Topic? Topic`, `TaskItem? TaskItem`, `FollowUp? FollowUp`: the one that
     matches `Kind` is set; all are `null` for a group;
   - `bool Exists`: the item's id is in the tree's `existingIds` (always `false` for a group);
   - `bool IsIncluded`: for a group, one of its children is included; otherwise the node's own flag,
     `true` at construction;
   - `bool? CheckState`: `false` when not included; `true` when included and every child's
     `CheckState` is `true` (so `true` for an included leaf); `null` otherwise;
   - `void SetChecked(bool isChecked)`: `true` sets the flag of the node, of every node under it and
     of every node above it; `false` clears the flag of the node and of every node under it.
3. `Core/Exchange/ExchangeTree.cs`: `public sealed class ExchangeTree`:
   - `static ExchangeTree Build(WorkspaceData data, IReadOnlySet<Guid>? existingIds = null)`: roots
     are the projects (`ProjectService.Ordered`); under each, its topics (`TopicService.Ordered`);
     under a topic, a `TaskGroup` when it has tasks (open before closed, then by title,
     `StringComparer.CurrentCultureIgnoreCase`) and a `FollowUpGroup` when it has follow-ups
     (`OccurredAt`, then `CreatedAt`, both descending). An item whose parent is not in `data` is
     left out.
   - `IReadOnlyList<ExchangeNode> Roots`; `void SetAll(bool isChecked)`;
   - `WorkspaceData Selected()`: the items of the included nodes, in tree order;
   - `ExchangeCounts CountSelected()` and `ExchangeCounts CountSelectedExisting()` (included and
     `Exists`).
4. Tests, `Exchange/ExchangeTreeTests.cs` (over `SampleWorkspace`):
   - the shape, the order, no group for an empty list, archived items present, `Exists` from the
     set; at first every `CheckState` is `true` and `Selected()` is the whole data;
   - unchecking a project: everything under it is `false` and leaves `Selected()`;
   - unchecking one task: the task `false`; its group, topic and project `null`; the topic and the
     project still selected;
   - unchecking every task and follow-up of a topic one by one: both groups `false`, the topic
     `null` and still in `Selected()` without any of its items;
   - unchecking a group: its children `false`, the other group unchanged;
   - checking a task under an unchecked project: the task, its topic and its project are selected;
     its siblings and the project's other topics stay unchecked;
   - checking an unchecked project: everything under it `true`;
   - `SetAll(false)` gives `Selected().Count == 0`; `SetAll(true)` gives everything;
   - the counts, with and without `existingIds`;
   - closure: after 200 `SetChecked` calls on nodes and values drawn from `new Random(1234)`,
     `ExchangeValidator.Validate(tree.Selected())` is empty.

### Acceptance criteria

- The two rules of *Decisions › Selection* hold, as the tests above state them.
- `Selected()` is always a closed selection.
- `dotnet build`: 0 warnings / 0 errors. `dotnet test`: no failure the baseline did not have.

## PHASE05 — Export button and dialog

**Status:** TODO
**Branch:** `feature/feature-1ae3-phase05-export-dialog`

### Steps

1. `Desktop/Presentation/ExchangeText.cs`: `public static class ExchangeText` with `public static
   string Describe(ExchangeCounts counts)`: "1 project, 2 topics, 9 tasks and 1 follow-up" — zero
   counts left out, "and" before the last, `nothing` when all are zero.
2. `Desktop/ViewModels/Exchange/ExchangeNodeViewModel.cs` (`ObservableObject`), constructor
   `(ExchangeNode node, ExchangeNodeViewModel? parent, Action changed)`; it builds `Children` from
   `node.Children`.
   - `Label`: the project's or topic's name, suffixed ` (archived)` when archived; `Tasks`;
     `Timeline`; a task's or follow-up's title.
   - `Caption`: a project: "3 topics"; a topic: "12 tasks · 5 follow-ups"; a group: its number of
     children; a task: `DisplayText.Label(status)`; a follow-up: `OccurredAt.ToString("d",
     CultureInfo.CurrentCulture)`.
   - `PhosphorIcon Icon`: `Folder`, `Notebook`, `ListChecks`, `ClockCounterClockwise`, and
     `KindIcons.IconOf(kind)` for a task or a follow-up.
   - `bool Exists` (from the node); `bool IsExpanded` (settable; `true` for a project at first).
   - `bool? IsChecked`: the getter returns `node.CheckState`; the setter calls
     `node.SetChecked(value == true)`, raises `IsChecked` on this node, on every node under it and
     on every node above it, then calls `changed`.
   - `void Refresh()`: raises `IsChecked` on this node and on every node under it.
3. `Desktop/ViewModels/Exchange/ExchangeDialogViewModel.cs` (`ObservableObject`), constructor
   `(ExchangeTree tree)`: `Tree`; `Roots`; `Summary` — `Selected: {Describe(CountSelected())}`,
   followed, when `CountSelectedExisting().Total` is above zero, by ` — N already exist(s) and will
   be updated`; `HasSelection` (`CountSelected().Total > 0`); `string? Error` and `HasError` (as
   `NamedEditorViewModel`); `SelectAllCommand` and `SelectNoneCommand` (`Tree.SetAll`, `Refresh` on
   each root). Every change of the selection raises `Summary` and `HasSelection`.
4. `Desktop/Views/Exchange/ExchangeDialogView.axaml(.cs)`: a `UserControl`, `Width="640"`,
   `x:DataType="vm:ExchangeDialogViewModel"`, top to bottom:
   - the error, visible with `HasError` (`EnigmaErrorBrush`, wrapping);
   - a row with `Summary` (class `caption`, wrapping) and the buttons "Select all" and "Select none";
   - a `TreeView`, `Height="420"`, `ItemsSource="{Binding Roots}"`, with a `Style` for
     `TreeViewItem` (`x:DataType="vm:ExchangeNodeViewModel"`) binding `IsExpanded` two-way, and a
     `TreeDataTemplate` (`ItemsSource="{Binding Children}"`) holding, in a horizontal row: a
     `CheckBox` (`IsChecked="{Binding IsChecked, Mode=TwoWay}"`, `IsThreeState="False"`,
     `Focusable="False"`, `AutomationProperties.Name="{Binding Label}"`), `<ei:Icon Kind="{Binding
     Icon}" Size="16"/>`, the label, the caption (class `caption`) and a `Border` of class `chip`
     with the text "Update", visible with `Exists`.

   Code-behind: a tunnelling `KeyDown` handler on the tree — Space toggles the selected node
   (`node.IsChecked = node.IsChecked != true`) and marks the event handled.
5. `Desktop/Services/IWorkspaceExchanger.cs` (`Task ExportAsync();`) and `WorkspaceExchanger.cs`,
   constructor `(IWorkspaceExchangeService exchange, IContentDialogService dialogs,
   IFileDialogService files, IUserFeedback feedback)`. `ExportAsync`:
   1. `ReadWorkspaceAsync()`; no item → `feedback.Info("There is nothing to export.")`, return.
   2. Build the tree and the dialog ViewModel. Loop: show the dialog (title "Export", primary
      "Export", close "Cancel", `DefaultButton.Primary`, `IsPrimaryButtonEnabled` following
      `HasSelection` through `PropertyChanged`, as `WorkspaceEditor.ShowAsync`); anything but
      `DialogResult.Primary` returns.
   3. `ShowSaveFileDialogAsync(title: "Export to", suggestedFileName:
      "enigma-work-tracker-{today:yyyy-MM-dd}", defaultExtension: ExchangeFormat.FileExtension,
      fileTypeChoices: [new FilePickerFileType("Enigma Work Tracker export") { Patterns = ["*.json"]
      }])`; `null` (cancelled) goes back to the dialog, the selection kept.
   4. `ExportAsync(path, tree.Selected())`, then `feedback.Success("Exported {Describe(counts)} to
      {file name}.")`.
   5. `ExchangeFileException`, `DomainValidationException` or `StorageException` anywhere above →
      `feedback.Error("The export failed: {message}", exception)`.
6. `Desktop/Services/ProjectsPageActions.cs`: `public sealed record
   ProjectsPageActions(IWorkspaceEditor Editor, IWorkspaceExchanger Exchanger)`, documented like
   `SettingsSections` (it keeps the page within four dependencies).
   `Composition/ServiceCollectionExtensions.cs`: `AddSingleton<IWorkspaceExchanger,
   WorkspaceExchanger>()` and `AddSingleton<ProjectsPageActions>()`.
7. `ProjectsPageViewModel`: the constructor becomes `(IWorkspaceService workspace,
   ProjectsPageActions actions, IDataChangeNotifier notifier, IPageNavigator navigator)`;
   `ExportCommand = new AsyncRelayCommand(OnExportAsync, () => !IsEmpty)`, and the `IsEmpty` setter
   calls `ExportCommand.NotifyCanExecuteChanged()` when the value changes.
8. `ProjectsPageView.axaml`: the header grid gets one more `Auto` column; after "New project", a
   button (not `accent`) with `<ei:Icon Kind="UploadSimple" Size="16"/>` and the text "Export",
   `ToolTip.Tip="Export projects, topics, tasks and timeline items to a file"`; Refresh stays last.

### Acceptance criteria

- The Projects page shows "Export" between "New project" and Refresh; it is disabled when there is
  no project.
- Export opens a dialog titled "Export" listing every project (archived ones included), expanded to
  its topics; a topic unfolds to `Tasks` and `Timeline`; every box is checked; "Export" is the
  default button.
- Unchecking a project unchecks everything under it; unchecking one task shows a dash on its group,
  topic and project; checking a task under an unchecked project checks its topic and project;
  "Select none" disables "Export"; arrows move in the tree and Space toggles the selected row.
- "Export" asks for a file (`enigma-work-tracker-<date>.json` proposed), writes it, and a success
  bar names the counts and the file; the file holds exactly the selection. Cancelling the picker
  shows the dialog again with the same selection.
- No `AVLN` warning in the Desktop build; `dotnet build` 0 warnings / 0 errors; `dotnet test`: no
  failure the baseline did not have; the application starts (a temporary `ENIGMA_WORKTRACKER_HOME`)
  with no `[ERR]` or `[FTL]` line in its log.

## PHASE06 — Import button, dialog and confirmation

**Status:** TODO
**Branch:** `feature/feature-1ae3-phase06-import-dialog`

### Steps

1. `Desktop/Views/LoadingCard.axaml(.cs)`: the `TextBlock` is named `MessageText`; the code-behind
   gains `public string Message` (get and set `MessageText.Text`); the default text stays "Loading
   your data…".
2. `IUserFeedback`: `Task<T> RunBusyAsync<T>(string message, Func<Task<T>> work);` — shows a card
   with `message` over the whole window while `work` runs. `UserFeedback` takes `IOverlayService`
   (its fourth dependency): `await overlay.ShowAsync(new LoadingCard { Message = message })`, then
   `try { return await work(); } finally { await overlay.HideAsync(); }`.
3. `IWorkspaceExchanger`: `Task<bool> ImportAsync();` — `true` when the store may have changed.
   `WorkspaceExchanger.ImportAsync`:
   1. `ShowOpenFileDialogAsync(title: "Import from", fileTypeFilter: [the same file type,
      FilePickerFileTypes.All])`; no file → `false`.
   2. `ReadFileAsync(path)`; no item → `feedback.Warning("The file holds nothing to import.")`,
      `false`.
   3. `ExchangeTree.Build(file.Data, file.ExistingIds)` and the dialog ViewModel. Loop:
      - show the dialog (title "Import", primary "Import", close "Cancel", as for the export);
        anything but `Primary` → `false`;
      - when `tree.CountSelectedExisting().Total > 0`: `feedback.ConfirmAsync("Update existing
        items", "{Describe(existing)} already exist(s) here and will be replaced by the file's
        version. This cannot be undone.", "Update")`; declined → the dialog again;
      - `result = await feedback.RunBusyAsync("Importing…", () =>
        exchange.ImportAsync(tree.Selected()))`; a `DomainValidationException` sets the dialog
        ViewModel's `Error` to its message and shows the dialog again;
      - `feedback.Success("Imported {Describe(all)}: {created} created, {updated} updated.")`,
        `true`.
   4. `ExchangeFileException` → `feedback.Error("The file could not be imported: {message}",
      exception)`, `false`. `StorageException` → `feedback.Error("The import stopped: {message}
      Import the file again to finish it.", exception)`, `true`.
4. `ProjectsPageViewModel`: `ImportCommand = new AsyncRelayCommand(OnImportAsync)`, always enabled;
   `OnImportAsync` reloads the page when `ImportAsync()` returns `true`.
5. `ProjectsPageView.axaml`: one more `Auto` column; between "New project" and "Export", a button
   with `<ei:Icon Kind="DownloadSimple" Size="16"/>` and the text "Import", `ToolTip.Tip="Import
   projects, topics, tasks and timeline items from a file"`.
6. `README.md`:
   - a section **Import and export**, after *Storage*: what the two buttons do; the tree and its two
     selection rules; that an import matches items by id, creates the unknown ones, replaces the
     existing ones after a confirmation, never deletes, keeps the position of what exists and puts
     new items last; that a name already used by another item is refused; that the file is plain,
     unencrypted JSON holding the selected content and nothing from the settings; that an import
     interrupted by a storage error is finished by importing the file again; the file's shape (the
     sample of *Decisions*);
   - *Concepts › Ids*: one more sentence — export and import match items by their id;
   - *Project layout*: the Core row also names the import and export.

### Acceptance criteria

- The header reads: Show archived, New project, Import, Export, Refresh. Import works with no
  project at all.
- Import asks for a file, then shows a dialog titled "Import" with the file's content, everything
  checked; the items whose id is already stored carry an "Update" chip, and the summary says how
  many will be updated.
- With no selected item already stored, "Import" imports at once. Otherwise a confirmation "Update
  existing items" names the counts; "Cancel" returns to the tree with the selection kept; "Update"
  imports.
- During the import a card "Importing…" covers the window; afterwards a success bar gives the
  created and updated counts and the Projects page shows the result without a manual refresh.
- A file exported by PHASE05 and imported into an empty home recreates everything; imported a second
  time, it reports everything as updated and changes nothing.
- A file that is not an export, or a newer format, shows an error bar and changes nothing. A project
  name held by another project reopens the dialog with the refusal above the tree, and nothing was
  imported.
- The README describes the feature and the file as built.
- No `AVLN` warning; `dotnet build` 0 warnings / 0 errors; `dotnet test`: no failure the baseline
  did not have; the application starts with no `[ERR]` or `[FTL]` line in its log.

## Out of scope

- Re-keying existing data to version 7 ids, and any data migration (the application is not live).
- A ULID text form (26 characters) for ids, and a ULID package.
- Deleting or archiving stored items that a file does not contain (an import is not a
  synchronisation), and merging two versions of an item field by field.
- Renaming an imported item automatically when its name is taken.
- Bulk repository operations and cross-repository transactions; an import writes item by item.
- Exporting the settings, the assistant's files, or to another format (CSV, a zip).
- Import and export through the assistant's tools.
- A Desktop test project (headless Avalonia).
- The 2.0.0 release: `FEATURE-1E74`.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Do the stores lack ids? | No: nothing to add to the JSON files, the tables or the repositories | The four entities, both stores and every repository are already keyed by a `Guid` id | Adding an id column or property that exists |
| "ULID-like with .NET and Guid" | `Guid.CreateVersion7(now)` behind `EntityId.New`; type and text form unchanged | Built in, time-ordered like a ULID, no dependency, and the files, columns and assistant tools keep working | A ULID package; writing ids as 26-character Crockford text in files and databases (a codec across four surfaces for a look the UI never shows); staying on version 4 |
| Existing ids | Left as they are | Valid and unique; "no migration"; rewriting them would break nothing less | Re-keying |
| File shape | One JSON file: an envelope (`format`, `formatVersion`, `appVersion`) and four flat lists of the domain records | The draft's "one file, JSON"; the same records and conventions as the JSON store; ids carry the links | A nested tree; a zip of the four store files; separate DTOs |
| An export date in the file | None | The file's own date and its proposed name carry it; a clock would be the service's fifth dependency | `exportedAt` |
| What an import does | Create unknown ids, replace known ids, delete nothing; the file's fields win, timestamps included | "Duplicates and renames are handled with the ids"; replacing is what "updated" announces | Skipping existing items; a field-by-field merge; mirroring the file (deleting the rest) |
| Positions | Existing items keep their `SortOrder`; new ones go last in the file's order | An import must not reshuffle the user's own order | Taking the file's numbers as they are |
| A name used by another id | Refused before any write, naming it | The uniqueness rules stay true; nothing is silently renamed; a rename or a deselection settles it | Automatic "(2)" suffix; dropping the uniqueness rule |
| Atomicity | Parents first, idempotent, no transaction | No store has one across repositories; the house deletes the same way | A transaction API in every store |
| Bulk writes | Item by item, as `StorageTransferService` | Enough for a personal tracker; a bulk repository API is a contract change in three stores | `UpsertManyAsync` |
| Is an export checked? | Yes, with the validator the import uses | A file the application writes must be a file it reads | Writing whatever the store holds |
| Selection rules | Uncheck cascades down; check cascades down and up; three-state display | The draft's rule, plus the one that keeps a file importable; a dash shows a partial project even when folded | The installer-style tree where a parent drops out with its last child (a topic could not be exported without its tasks); two states only |
| Tree shape | `Tasks` and `Timeline` groups under each topic | One click excludes all tasks or the whole timeline of a topic; tells the two kinds apart | Tasks and follow-ups mixed directly under the topic |
| Where the rules live | `Core/Exchange/ExchangeTree`, wrapped by ViewModels | Testable without a Desktop test project, as `SiblingReorder` | Logic in an untested ViewModel |
| "Select all" / "Select none" | Added | Keeping one project out of twenty otherwise takes nineteen clicks | None |
| Update confirmation | A dialog only when a selected item exists, plus an "Update" chip per row | The draft asks for the message; the chip lets the user decide before it | Always confirming; no per-row hint |
| Order of dialog and picker | Export: tree, then file. Import: file, then tree | The draft's wording; the import's tree comes from the file | The picker first for both |
| Busy indication | `IUserFeedback.RunBusyAsync` over the window's overlay | An import can take seconds on JSON files; it keeps `WorkspaceExchanger` at four dependencies | No indication; a fifth dependency |
| The four-dependency limit | `ProjectsPageActions` bundles the editor and the exchanger | The house pattern (`SettingsSections`, `ReminderFeedTriggers`) | A fifth constructor parameter |
| One Core service or two | One `IWorkspaceExchangeService` | Export and import share the format, the validator and the lock | Separate export and import services, which the Desktop would have to bundle again |
| File extension | `.json` | The draft says JSON; any editor opens it | A custom extension |
| Tests | Core tests on the in-memory, JSON and SQLite stores; Desktop checked by build, launch and inspection | No Desktop test project; no new test infrastructure | A headless Avalonia project |
| Phases | Six: ids, file and export, import, tree, export UI, import UI | Each is one reviewable commit and leaves the application working | One commit; Core and Desktop as two |
