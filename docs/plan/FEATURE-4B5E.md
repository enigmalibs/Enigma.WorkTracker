# FEATURE-4B5E — Domain model & services

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-4b5e-phase01-domain-model`, `feature/feature-4b5e-phase02-project-topic-services`, `feature/feature-4b5e-phase03-task-followup-services`, `feature/feature-4b5e-phase04-reminder-engine`
**Run:** feature/2026-12-17-feature-0f8a-plus-6

## Objective

Define the work data of Enigma.WorkTracker and the rules around it, in `Enigma.WorkTracker.Core`:
projects contain topics; a topic contains tasks and follow-ups. Services validate, order, cascade and
notify; a reminder engine says what needs attention. Everything is tested against an in-memory store;
the real storage back-ends come with `FEATURE-7CD8`.

## Context & constraints

- Depends on `FEATURE-0F8A` (solution, Core project, settings model).
- Reference: `C:\Dev\EnigmaLibs\Enigma.Beacon\src\Enigma.Beacon.Core` (`Domain`, `Services`,
  `Reminders`, `Storage/IRepository.cs`) and its tests. **Never modify the Beacon repository.**
- Beacon's rule stays: repositories only store and load. Filtering, ordering, uniqueness and integrity
  live in the services, so every storage back-end behaves the same. There are no foreign keys.
- Services throw `DomainValidationException` (with the list of errors) for invalid input and
  `KeyNotFoundException` for an unknown id, as Beacon's do.
- **No dependency-injection change in this item.** `FEATURE-7CD8` PHASE04 registers the services
  together with the store.
- All paths below are under `src/Enigma.WorkTracker.Core/` unless they start with `tests/`
  (`tests/Enigma.WorkTracker.Core.UnitTests/`).

### Porting rules

They apply to every step that says "port".

1. Copy the named file from Beacon to the same relative path, with `Enigma.Beacon` replaced by
   `Enigma.WorkTracker` in folder, project and file names.
2. Rename inside the file: namespace `Enigma.Beacon` → `Enigma.WorkTracker`; a type or member prefix
   `Beacon` → `WorkTracker` (`IBeaconStore` → `IWorkTrackerStore`); "Enigma.Beacon" or "Beacon" in
   messages → "Enigma.WorkTracker" or "WorkTracker".
3. Keep the behaviour, the XML documentation and the code style. Remove only what the step lists.
4. If a ported file needs a type that no phase so far provides, and the step does not say what to do,
   port that type's file too and name it under *Deviations & follow-ups* in the completion record.

## Decisions

### Entities

Records in the style of Beacon's `Domain/TaskItem.cs` (`sealed record`, `required` + `init`).
Timestamps are `DateTimeOffset` in UTC, taken from the injected `TimeProvider`.

| Record | Properties |
|---|---|
| `Project` | `Guid Id` · `string Name` · `string? Description` · `int SortOrder` · `bool IsArchived` · `CreatedAt` · `UpdatedAt` |
| `Topic` | `Guid Id` · `Guid ProjectId` · `string Name` · `string? Description` · `int SortOrder` · `bool IsArchived` · `CreatedAt` · `UpdatedAt` |
| `TaskItem` | `Guid Id` · `Guid TopicId` · `string Title` · `string? Description` · `TaskItemStatus Status` (default `Todo`) · `TaskPriority Priority` (default `Normal`) · `string? Requester` · `DateOnly? DueDate` · `IReadOnlyList<string> Tags` (default `[]`) · `CreatedAt` · `UpdatedAt` · `DateTimeOffset? CompletedAt` |
| `FollowUp` | `Guid Id` · `Guid TopicId` · `DateTime OccurredAt` · `FollowUpDatePrecision Precision` (default `Exact`) · `string Title` · `string? Description` · `CreatedAt` · `UpdatedAt` |

- `TaskItemStatus` (`Idea`, `Todo`, `InProgress`, `Waiting`, `Blocked`, `ToTest`, `Done`, `Cancelled`,
  with `IsClosed()`) and `TaskPriority` (`Low`, `Normal`, `High`, `Urgent`) are Beacon's, unchanged.
- A task has no category and no link to a follow-up. A follow-up has no kind, no participants, no
  review date and no open/closed state.
- Drafts carry what a caller may set: `ProjectDraft { Name, Description, IsArchived }`,
  `TopicDraft { ProjectId, Name, Description, IsArchived }`,
  `TaskDraft { TopicId, Title, Description, Status, Priority, Requester, DueDate, Tags }`,
  `FollowUpDraft { TopicId, OccurredAt, Precision, Title, Description }`.

### The date of a follow-up

`OccurredAt` is a local wall-clock `DateTime` (`Kind` = `Unspecified`): the time the user means, not
a UTC instant. `FollowUpDatePrecision` says how much of it is known:

| Precision | Meaning | Stored value | Shown as (see `FEATURE-71C3`) |
|---|---|---|---|
| `Exact` | date and time known | seconds and below set to zero | `12.12.2026 14:30` |
| `Day` | date known, time not | time set to `00:00` | `12.12.2026` |
| `Approximate` | the date is an estimate | time set to `00:00` | `≈ 12.12.2026` |

A follow-up always has a date, so a topic always sorts into a timeline; the precision keeps the record
honest when the entry is written days or weeks later.

### Rules

- Limits (`DomainRules`): project and topic name 100; title 200; project, topic and task description
  20 000; requester 200; follow-up description 500 000; tag 40; at most 20 tags per task.
- Names are trimmed. A project name is unique among all projects and a topic name is unique within its
  project, both ignoring case and counting archived items.
- Optional text is `null` when blank. Markdown descriptions keep their leading whitespace
  (`BlankToNull`); one-line values are trimmed (`TrimToNull`).
- Tags are free text, created by use. Normalization: trim, lower-case with `ToLowerInvariant`, drop
  empty entries, drop duplicates keeping the first, keep the order given. A tag that contains a comma
  or is longer than 40 characters is a validation error, as is a task with more than 20 tags.
- A task and a follow-up must name an existing topic; a topic must name an existing project.
  Archived parents are accepted.
- Order: projects by `SortOrder`, topics by `SortOrder` within their project. A new item is placed
  last. `MoveAsync(id, offset)` clamps to the ends and renumbers `SortOrder` from 0, as Beacon's
  `CategoryService.MoveAsync`.
- Deleting a project deletes its topics, their tasks and their follow-ups. Deleting a topic deletes
  its tasks and follow-ups. **Children are deleted first, the parent last**, so a failure half-way
  leaves a valid tree and a retry finishes the job.
- One notification per call: a cascade raises a single `Deleted` for the project or topic the caller
  named. Listeners treat it as "everything beneath is gone".
- All services share one write lock (`DataWriteLock`, a singleton), so "create a task in a topic" and
  "delete that topic" cannot interleave.

## PHASE01 — Domain model & store contracts

**Status:** DONE
**Branch:** `feature/feature-4b5e-phase01-domain-model`

### Steps

1. Port `Domain/TaskItemStatus.cs`, `Domain/TaskPriority.cs`, `Domain/DomainValidationException.cs`.
2. Create `Domain/Project.cs`, `Domain/Topic.cs`, `Domain/TaskItem.cs`, `Domain/FollowUp.cs`,
   `Domain/FollowUpDatePrecision.cs` and the four drafts `Domain/ProjectDraft.cs`,
   `Domain/TopicDraft.cs`, `Domain/TaskDraft.cs`, `Domain/FollowUpDraft.cs`, as the tables above say.
3. Create `Domain/DeletionSummary.cs`: `sealed record DeletionSummary(int Topics, int Tasks, int FollowUps)`.
4. Port `Storage/IRepository.cs` unchanged.
5. Create `Storage/Repositories.cs`:
   - `IProjectRepository : IRepository<Project>`
   - `ITopicRepository : IRepository<Topic>` with
     `Task<int> DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)`
   - `ITaskRepository : IRepository<TaskItem>` and `IFollowUpRepository : IRepository<FollowUp>`,
     each with `Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default)`
   The three delete methods return the number of items removed.
6. Create `Storage/IWorkTrackerStore.cs`: `IWorkTrackerStore : IAsyncDisposable` with `Projects`,
   `Topics`, `Tasks`, `FollowUps` and `Task InitializeAsync(CancellationToken cancellationToken = default)`.
7. Port `Services/DataChanges.cs` with `DataEntityKind { Project, Topic, Task, FollowUp }`.
8. Port `Services/DomainRules.cs`. Constants: `NameMaxLength = 100`, `TitleMaxLength = 200`,
   `DescriptionMaxLength = 20_000`, `RequesterMaxLength = 200`,
   `FollowUpDescriptionMaxLength = 500_000`, `TagMaxLength = 40`, `MaxTagsPerTask = 20`. Remove the
   participants, content and category-name constants. Add:
   - `static IReadOnlyList<string> NormalizeTags(IEnumerable<string>? tags, List<string> errors)` —
     the tag rules above; errors are appended, not thrown.
   - `static DateTime NormalizeOccurredAt(DateTime value, FollowUpDatePrecision precision)` — returns
     a `DateTimeKind.Unspecified` value, truncated to the minute for `Exact`, to the date otherwise.
9. Create `Services/DataWriteLock.cs`: `sealed class DataWriteLock : IDisposable` wrapping one
   `SemaphoreSlim(1, 1)` with `Task WaitAsync(CancellationToken cancellationToken = default)` and
   `void Release()`.
10. Tests: port `tests/…/Fakes/InMemoryBeaconStore.cs` as `InMemoryWorkTrackerStore.cs` with the four
    repositories and the three `DeleteBy…` methods; port `tests/…/Fakes/RecordingNotifier.cs`. Add
    `tests/…/Services/DomainRulesTests.cs` covering `NormalizeTags` (trim, lower case, duplicates,
    comma, too long, more than 20) and `NormalizeOccurredAt` (each precision).

### Acceptance criteria

- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: all pass, none skipped.
- A search for `Category`, `FollowUpKind`, `Participants`, `NextReviewDate` and `IsClosed {` in
  `src/Enigma.WorkTracker.Core` finds nothing.
- `TaskItem` has no `CategoryId` and no `FollowUpId`; `FollowUp` has exactly the properties listed.

## PHASE02 — Project & topic services

**Status:** DONE
**Branch:** `feature/feature-4b5e-phase02-project-topic-services`

### Steps

1. Create `Services/ProjectService.cs` with the interface and its implementation
   (`ProjectService(IWorkTrackerStore store, IDataChangeNotifier notifier, TimeProvider time, DataWriteLock writeLock)`):
   ```csharp
   public interface IProjectService
   {
       Task<IReadOnlyList<Project>> GetAllAsync(bool includeArchived = false, CancellationToken cancellationToken = default);
       Task<Project?> GetAsync(Guid id, CancellationToken cancellationToken = default);
       Task<Project> CreateAsync(ProjectDraft draft, CancellationToken cancellationToken = default);
       Task<Project> UpdateAsync(Guid id, ProjectDraft draft, CancellationToken cancellationToken = default);
       Task<Project> MoveAsync(Guid id, int offset, CancellationToken cancellationToken = default);
       Task<DeletionSummary> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
   }
   ```
2. Create `Services/TopicService.cs` the same way:
   ```csharp
   public interface ITopicService
   {
       Task<IReadOnlyList<Topic>> GetAllAsync(bool includeArchived = false, CancellationToken cancellationToken = default);
       Task<IReadOnlyList<Topic>> GetByProjectAsync(Guid projectId, bool includeArchived = false, CancellationToken cancellationToken = default);
       Task<Topic?> GetAsync(Guid id, CancellationToken cancellationToken = default);
       Task<Topic> CreateAsync(TopicDraft draft, CancellationToken cancellationToken = default);
       Task<Topic> UpdateAsync(Guid id, TopicDraft draft, CancellationToken cancellationToken = default);
       Task<Topic> MoveAsync(Guid id, int offset, CancellationToken cancellationToken = default);
       Task<DeletionSummary> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
   }
   ```
3. Behaviour of both, taken from Beacon's `Services/CategoryService.cs` (lock around every write,
   unique name check, `MoveAsync` renumbering, notification after the write):
   - Lists are ordered by `SortOrder`, then `Name`; `GetAllAsync` of topics orders by project order
     first. Archived items are left out unless `includeArchived` is true.
   - `UpdateAsync` of a topic with another `ProjectId` moves the topic: the target project must exist,
     the name must be unique there, and the topic is placed last in it.
   - `ProjectService.DeleteAsync`: for each topic of the project call `Tasks.DeleteByTopicAsync` and
     `FollowUps.DeleteByTopicAsync`; then `Topics.DeleteByProjectAsync`; then delete the project.
     Returns the counts. `TopicService.DeleteAsync`: tasks, follow-ups, then the topic
     (`DeletionSummary.Topics` is 1).
   - `IsArchived` is set through `UpdateAsync` (it is part of the draft).
4. Create `Services/WorkspaceService.cs`:
   ```csharp
   public sealed record TopicOverview(Topic Topic, int OpenTasks, int ClosedTasks, int FollowUps);
   public sealed record ProjectOverview(Project Project, IReadOnlyList<TopicOverview> Topics);
   public sealed record WorkspaceOverview(IReadOnlyList<ProjectOverview> Projects);

   public interface IWorkspaceService
   {
       Task<WorkspaceOverview> GetOverviewAsync(bool includeArchived = false, CancellationToken cancellationToken = default);
   }
   ```
   `WorkspaceService(IWorkTrackerStore store)` loads the four collections once and builds the tree in
   the order above. With `includeArchived` false, archived projects and archived topics are left out.
5. Tests: `tests/…/Services/ProjectServiceTests.cs`, `TopicServiceTests.cs`,
   `WorkspaceServiceTests.cs`, on `InMemoryWorkTrackerStore`, `RecordingNotifier` and
   `FixedTimeProvider`. Cover at least: create places last; duplicate name refused ignoring case and
   counting archived items; the same topic name allowed in two projects; unknown id →
   `KeyNotFoundException`; move clamps and renumbers; moving a topic to another project; a project
   delete removes topics, tasks and follow-ups, leaves other projects intact, returns the right counts
   and raises one notification; overview counts open and closed tasks and follow-ups per topic and
   hides archived items by default.

### Acceptance criteria

- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: all pass, none skipped.
- Each constructor has at most four parameters.
- By inspection: every write method takes `DataWriteLock` before reading the data it validates
  against, and releases it in a `finally` block.

## PHASE03 — Task & follow-up services

**Status:** DONE
**Branch:** `feature/feature-4b5e-phase03-task-followup-services`

### Steps

1. Create `Services/TaskQuery.cs`:
   ```csharp
   public sealed record TaskQuery
   {
       public Guid? ProjectId { get; init; }
       public Guid? TopicId { get; init; }
       public TaskItemStatus? Status { get; init; }
       public TaskPriority? Priority { get; init; }
       public string? Tag { get; init; }
       public string? Search { get; init; }
       public bool IncludeClosed { get; init; }
       public bool IncludeArchived { get; init; }
   }
   public sealed record TagUsage(string Tag, int Count);
   ```
2. Port `Services/TaskService.cs` with this interface and
   `TaskService(IWorkTrackerStore store, IDataChangeNotifier notifier, TimeProvider time, DataWriteLock writeLock)`:
   ```csharp
   public interface ITaskService
   {
       Task<IReadOnlyList<TaskItem>> GetAllAsync(TaskQuery? query = null, CancellationToken cancellationToken = default);
       Task<TaskItem?> GetAsync(Guid id, CancellationToken cancellationToken = default);
       Task<TaskItem> CreateAsync(TaskDraft draft, CancellationToken cancellationToken = default);
       Task<TaskItem> UpdateAsync(Guid id, TaskDraft draft, CancellationToken cancellationToken = default);
       Task<TaskItem> SetStatusAsync(Guid id, TaskItemStatus status, CancellationToken cancellationToken = default);
       Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
       Task<int> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
       Task<IReadOnlyList<TagUsage>> GetTagsAsync(CancellationToken cancellationToken = default);
   }
   ```
   - Keep Beacon's `CompletedAt` rule (`NextCompletedAt`) and its `DeleteManyAsync`.
   - Validation: title required, limits from `DomainRules`, tags through `NormalizeTags`, the topic
     must exist. Remove the category and follow-up checks.
   - `GetAllAsync` with a null query behaves as `new TaskQuery()`. Filters: `TopicId`; `ProjectId`
     (tasks of that project's topics); `Status`; `Priority`; `Tag` (compared after trim and
     lower-case); `Search` (ignoring case, in title, description, requester and tags). Closed tasks
     are left out unless `IncludeClosed` is true or `Status` is set. Tasks under an archived project
     or topic are left out unless `IncludeArchived` is true or `TopicId` is set.
   - Order: open before closed; then due date ascending, tasks without a due date last; then priority
     from `Urgent` to `Low`; then title ignoring case.
   - `GetTagsAsync` counts tags over all tasks, ordered by count descending, then tag.
3. Create `Services/FollowUpQuery.cs`: `sealed record FollowUpQuery` with `Guid? ProjectId`,
   `Guid? TopicId`, `DateOnly? From`, `DateOnly? To`, `string? Search`, `bool IncludeArchived`.
4. Port `Services/FollowUpService.cs` with the same constructor shape and this interface:
   ```csharp
   public interface IFollowUpService
   {
       Task<IReadOnlyList<FollowUp>> GetAllAsync(FollowUpQuery? query = null, CancellationToken cancellationToken = default);
       Task<FollowUp?> GetAsync(Guid id, CancellationToken cancellationToken = default);
       Task<FollowUp> CreateAsync(FollowUpDraft draft, CancellationToken cancellationToken = default);
       Task<FollowUp> UpdateAsync(Guid id, FollowUpDraft draft, CancellationToken cancellationToken = default);
       Task<FollowUp> AppendDescriptionAsync(Guid id, string markdown, CancellationToken cancellationToken = default);
       Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
       Task<int> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
   }
   ```
   - Validation: title required (200); description optional (500 000); the topic must exist;
     `OccurredAt` goes through `NormalizeOccurredAt`; a year before 1900 or after 2200 is refused.
   - `AppendDescriptionAsync` is Beacon's `AppendContentAsync` applied to `Description` (a blank line
     between the old text and the new; the limit is checked on the result).
   - `GetAllAsync`: `From` and `To` are inclusive and compare the date part of `OccurredAt`; `Search`
     looks in title and description ignoring case; archived parents as for tasks. Order: `OccurredAt`
     descending, then `CreatedAt` descending.
   - `DeleteManyAsync` follows `TaskService.DeleteManyAsync`.
5. Tests: port `tests/…/Services/TaskServiceTests.cs` and `FollowUpServiceTests.cs`, dropping the
   category, kind, participants, review and linked-task cases, and add: unknown topic refused; tags
   normalized on create and update; every `TaskQuery` filter; the task order; `GetTagsAsync`; the
   three precisions stored as the table says; date range and search of follow-ups; the follow-up
   order; append; `DeleteManyAsync` of both services.

### Acceptance criteria

- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: all pass, none skipped.
- A test proves that a task under an archived topic is absent from `GetAllAsync()` and present with
  `IncludeArchived = true`.
- A test proves that a `Day` follow-up created with `2026-12-12 14:37:21` is stored as
  `2026-12-12 00:00` and an `Exact` one as `2026-12-12 14:37`.

## PHASE04 — Reminder engine

**Status:** TODO
**Branch:** `feature/feature-4b5e-phase04-reminder-engine`

### Steps

1. Port `Reminders/Reminder.cs`:
   - `ReminderKind { TaskOverdue, TaskDueToday, TaskBlocked, TaskDueSoon, TaskHighPriority, TaskToTest, TaskWaitingStale }`
   - `ReminderSeverity` unchanged.
   - `sealed record Reminder(ReminderKind Kind, ReminderSeverity Severity, string Title, string Detail, DateOnly? Date, Guid TaskId, Guid TopicId, Guid ProjectId, string ProjectName, string TopicName, IReadOnlyList<string> Tags)`.
2. Port `Reminders/ReminderCalculator.cs`. Keep the seven task rules, their order, severities and
   texts exactly. Remove the two follow-up rules and their parameters. `Calculate` receives the tasks,
   the topics and the projects; a task whose topic or project is missing or archived produces no
   reminder; each reminder carries the project and topic of its task. Keep the final order
   (severity, date with null last, title).
3. Create `Reminders/ReminderFilter.cs`:
   ```csharp
   public sealed record ReminderFilter
   {
       public Guid? ProjectId { get; init; }
       public Guid? TopicId { get; init; }
       public string? Tag { get; init; }

       public bool Matches(Reminder reminder);
       public IReadOnlyList<Reminder> Apply(IEnumerable<Reminder> reminders);
   }
   ```
   A null or blank member does not filter. `Tag` is compared after trim and lower-case.
4. Port `Reminders/ReminderService.cs`:
   `ReminderService(IWorkTrackerStore store, IAppSettingsStore settings, TimeProvider time)` and
   `Task<IReadOnlyList<Reminder>> GetRemindersAsync(ReminderFilter? filter = null, CancellationToken cancellationToken = default)`.
   It reads the three collections from the store, calls the calculator with `ReminderSettings` and
   today's local date, then applies the filter.
5. Tests: port `tests/…/Reminders/ReminderCalculatorTests.cs` and `ReminderServiceTests.cs` without
   the follow-up cases, and add: archived topic → no reminder; archived project → no reminder;
   reminder carries project and topic names and tags; `ReminderFilter` by project, by topic, by tag,
   and combined.

### Acceptance criteria

- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: all pass, none skipped.
- A search for `FollowUpReviewDue`, `MeetingOpenActions` and `RecentMeetingDays` in `src/` and
  `tests/` finds nothing.
- `ReminderCalculator` has no dependency on a service, the clock or the settings store: it is a
  static class with a pure `Calculate`.

## Out of scope

- Storage back-ends and dependency-injection registration (`FEATURE-7CD8`).
- Any UI.
- Reminders for follow-ups: a follow-up has no review date or open state any more.
- Sub-topics, task dependencies, recurring tasks, attachments.
- A trash or undo for deletions.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How to record a follow-up whose date is not remembered exactly? | A mandatory date plus a precision: `Exact`, `Day`, `Approximate` | The timeline always sorts, and the record says how reliable the date is | An optional date (breaks the timeline); a free-text date (cannot sort); a from–to range (two dates to fill for every entry) |
| UTC instant or local wall-clock time for `OccurredAt`? | Local wall-clock (`DateTime`, unspecified kind) | "The call was at 14:30" must read 14:30 everywhere; no time-zone conversion can shift the day | `DateTimeOffset`: a past entry would move when the machine's zone changes |
| May a task or follow-up exist without a topic? | No | The draft's hierarchy is project → topic → items; an "unsorted" bucket recreates the old problem | A nullable topic with an Inbox |
| Tags: managed list or free text? | Free text, lower-cased, stored on the task | Creating categories before use was the stated pain; lower case avoids `ERP`/`erp` twins | A tag table with ids (create-before-use again); case-preserving tags (duplicates by casing) |
| Is a follow-up description mandatory? | Title mandatory, description optional | The draft says a follow-up is sometimes one sentence: the title can be that sentence | Rejecting an empty description |
| Delete a project that still has content? | Yes, cascading, children first | The draft asks that everything can be removed; archive is the non-destructive option | Refusing while in use (Beacon's category rule): forces dozens of manual deletions |
| Do archived projects and topics still raise reminders? | No | Archiving means "out of sight"; a dashboard full of archived work defeats it | Keeping reminders for archived items |
| Manual order for projects and topics? | Yes (`SortOrder`, `MoveAsync`) | Beacon's categories had it; adding a column later means a migration on four database engines | Alphabetical only |
| One lock per service or one shared lock? | One shared `DataWriteLock` | Cross-entity rules (parent exists, cascade) need it | Per-service locks: a task could be created in a topic being deleted |
| Where do list filters live? | In the services (`TaskQuery`, `FollowUpQuery`, `ReminderFilter`) | The UI and the assistant share them and they are testable | Filtering in view models and again in the assistant tools, as Beacon did |
