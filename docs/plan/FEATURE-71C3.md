# FEATURE-71C3 — Projects page

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-71c3-phase01-project-topic-tree`, `feature/feature-71c3-phase02-topic-tasks`, `feature/feature-71c3-phase03-topic-timeline`
**Run:** feature/2026-12-17-feature-0f8a-plus-6

## Objective

The Projects page is where the user works: a tree of projects and topics on the left; on the right,
the selected project or topic. A topic shows its tasks and the timeline of its follow-ups. Projects,
topics, tasks and follow-ups are created, edited, archived, ordered and deleted from here.

## Context & constraints

- Depends on `FEATURE-0F8A` (shell, placeholder page), `FEATURE-4B5E` (services) and `FEATURE-7CD8`
  (services registered, storage started).
- Reference in `C:\Dev\EnigmaLibs\Enigma.Beacon\src\Enigma.Beacon.Desktop`: `Services/TaskEditorDialog.cs`
  (how a view is shown in a `ContentDialog` and saved), `ViewModels/Tasks/*`, `Views/Tasks/*`,
  `Views/Pages/TasksPageView.axaml` (the look of a task row), `ViewModels/FollowUps/FollowUpEditorViewModel.cs`
  and the editor half of `Views/Pages/FollowUpsPageView.axaml` (Write / Preview tabs),
  `Controls/MarkdownView.axaml(.cs)`, `Presentation/DisplayText.cs`, `Presentation/EditorOption.cs`.
  **Never modify the Beacon repository.**
- House rules for the Desktop project: `CommunityToolkit.Mvvm` without source generators (explicit
  properties with `SetProperty(ref field, value)`, get-only `…Command` properties created in the
  constructor, private handlers); at most four constructor parameters per class; compiled bindings, so
  every view root and every `DataTemplate` declares `x:DataType`; theme brushes through
  `{DynamicResource Enigma…Brush}`; an icon button carries `AutomationProperties.Name`; `using`
  directives at file scope above the `namespace` line.
- Data changes can come from another thread (the assistant, `FEATURE-3496`). A handler of
  `IDataChangeNotifier.Changed` posts to the UI thread before it touches a view model, and several
  notifications within 150 ms cause one reload (Beacon's `ReminderFeed` shows the pattern).
- Icons are Phosphor names used through `Enigma.Icons.Avalonia`. If a name below does not compile,
  use the closest existing one and note it in the completion record.
- Paths are under `src/Enigma.WorkTracker.Desktop/` unless the step names another project.

### Porting rules

They apply to every step that says "port".

1. Copy the named file from Beacon to the same relative path, with `Enigma.Beacon` replaced by
   `Enigma.WorkTracker` in folder, project and file names.
2. Rename inside the file: namespace `Enigma.Beacon` → `Enigma.WorkTracker`; a type or member prefix
   `Beacon` → `WorkTracker`; "Enigma.Beacon" or "Beacon" shown to the user → "Enigma.WorkTracker" or
   "WorkTracker".
3. Keep the behaviour, the XML documentation and the code style. Remove only what the step lists.
4. If a ported file needs a type that no phase so far provides, and the step does not say what to do,
   port that type's file too and name it under *Deviations & follow-ups* in the completion record.

## Decisions

- Layout: two columns separated by a `GridSplitter`. Left, 300 px wide (minimum 220): the tree.
  Right: the detail pane.
- Tree: projects at the root, their topics beneath, in the services' order. Each node shows its name
  and the number of open tasks. Archived nodes appear only with "Show archived" checked, dimmed and
  suffixed "(archived)". Expansion and selection survive a reload.
- Right pane by selection: nothing selected → an empty state with a "New project" button; a project →
  its name, description and topic list; a topic → its header and two tabs, **Tasks** and **Timeline**.
- Editing happens in dialogs (`ContentDialog`). A dialog saves through the service and stays open with
  the error when the service refuses the input.
- Deleting asks for confirmation and states what goes with it, for example: `Delete project "ERP
  rollout"? Its 3 topics, 12 tasks and 5 follow-ups are deleted too. This cannot be undone.`
- Descriptions and follow-ups render as markdown through `MarkdownView`. A follow-up card renders its
  markdown only when expanded.
- A follow-up date is shown through `FollowUpDate.Format`: `Exact` → the culture's short date and
  short time, `Day` → the short date, `Approximate` → `≈ ` and the short date.
- Not on this page: multi-selection and bulk actions, grouping, drag and drop, search across topics.

## PHASE01 — Project & topic tree

**Status:** DONE
**Branch:** `feature/feature-71c3-phase01-project-topic-tree`

### Steps

1. Port `Controls/MarkdownView.axaml(.cs)`.
2. Create `ViewModels/Projects/ProjectEditorViewModel.cs` (`ObservableValidator`; `Name` required, at
   most 100 characters; `Description` optional, at most 20 000) with
   `Views/Projects/ProjectEditorView.axaml(.cs)` (a `TextEditor` for the name, a `MultiLineTextEditor`
   for the description), and `ViewModels/Projects/TopicEditorViewModel.cs` with
   `Views/Projects/TopicEditorView.axaml(.cs)` (the same two fields plus a "Project" `ComboBox` of all
   projects, used to move a topic). Follow `ViewModels/Tasks/TaskEditorViewModel.cs` of Beacon for the
   validation style.
3. Create `Services/IWorkspaceEditor.cs` and `Services/WorkspaceEditor.cs`
   (`WorkspaceEditor(IContentDialogService dialogs, IProjectService projects, ITopicService topics, IUserFeedback feedback)`):
   ```csharp
   public interface IWorkspaceEditor
   {
       Task<Guid?> CreateProjectAsync();
       Task<bool> EditProjectAsync(Guid projectId);
       Task<bool> SetProjectArchivedAsync(Guid projectId, bool isArchived);
       Task<bool> MoveProjectAsync(Guid projectId, int offset);
       Task<bool> DeleteProjectAsync(ProjectOverview project);
       Task<Guid?> CreateTopicAsync(Guid projectId);
       Task<bool> EditTopicAsync(Guid topicId);
       Task<bool> SetTopicArchivedAsync(Guid topicId, bool isArchived);
       Task<bool> MoveTopicAsync(Guid topicId, int offset);
       Task<bool> DeleteTopicAsync(TopicOverview topic);
   }
   ```
   The create and edit methods show the editor in a `ContentDialog` and save the way Beacon's
   `TaskEditorDialog` does. Every method reports a `DomainValidationException`,
   `KeyNotFoundException` or `StorageException` through `IUserFeedback` and returns `false` or `null`;
   none lets an exception escape. The delete methods confirm first with the counts of the overview.
4. Create `ViewModels/Projects/WorkspaceNodeViewModel.cs` (abstract: `Guid Id`, `string Name`,
   `bool IsArchived`, `int OpenTasks`, observable `bool IsExpanded`),
   `ProjectNodeViewModel.cs` (`ProjectOverview Overview`, `ObservableCollection<TopicNodeViewModel> Topics`)
   and `TopicNodeViewModel.cs` (`TopicOverview Overview`, `Guid ProjectId`, `string ProjectName`).
5. Create `ViewModels/Projects/TopicPaneViewModel.cs`: observable `Title` (`Project › Topic`),
   `Description`, `HasDescription`, `CountsText` (`4 open tasks · 2 closed · 7 follow-ups`) and
   `Task ShowAsync(TopicNodeViewModel topic)`. Later phases add the tabs.
6. Replace the placeholder `ViewModels/Pages/ProjectsPageViewModel.cs`
   (`ProjectsPageViewModel(IWorkspaceService workspace, IWorkspaceEditor editor, IDataChangeNotifier notifier, TopicPaneViewModel topicPane)`):
   - `ObservableCollection<ProjectNodeViewModel> Projects`, `WorkspaceNodeViewModel? SelectedNode`,
     `bool ShowArchived`, `bool IsLoading`, `bool IsEmpty`, `bool IsProjectSelected`,
     `bool IsTopicSelected`, `bool IsNothingSelected`, `ProjectNodeViewModel? SelectedProject`,
     `TopicPaneViewModel TopicPane`.
   - Commands: `RefreshCommand`, `NewProjectCommand`, `NewTopicCommand` (in the selected project, or
     the project of the selected topic), and, each taking a `WorkspaceNodeViewModel`: `EditCommand`,
     `ToggleArchivedCommand`, `MoveUpCommand`, `MoveDownCommand`, `DeleteCommand`.
   - `Task SelectTopicAsync(Guid topicId)`: reloads, turns `ShowArchived` on if the topic or its
     project is archived, expands the project and selects the topic.
   - Reload: `GetOverviewAsync(ShowArchived)`, rebuild the nodes, restore `IsExpanded` and the
     selection by id; a selection that no longer exists falls back to its project, then to nothing.
     A new project is expanded and selected after creation; a new topic is selected.
   - `Changed` of the notifier triggers the debounced reload described under *Context & constraints*.
7. Replace `Views/Pages/ProjectsPageView.axaml(.cs)`:
   - Left: the title "Projects", a "New project" button (icon `Plus`), a "Show archived" check box,
     and a `TreeView` bound to `Projects` with a `TreeDataTemplate` per node type and
     `SelectedItem` bound two-way to `SelectedNode`. A `Style` for `TreeViewItem` binds `IsExpanded`
     two-way. Each node has a context menu: New topic (projects only), Edit, Move up, Move down,
     Archive or Unarchive, Delete.
   - Right, project selected: name (`page-title`), buttons New topic, Edit, Archive/Unarchive, Delete,
     the description in a `MarkdownView`, then the topics as a list (name, open tasks, follow-ups);
     a click on a topic selects it in the tree. With no topic: "No topic yet" and a "New topic" button.
   - Right, topic selected: `TopicPane.Title`, buttons Edit, Archive/Unarchive, Delete, the
     description, `CountsText`.
   - Right, nothing selected: "Select a project or a topic", or "No project yet" with a "New project"
     button when the tree is empty.
8. Add `void OpenTopic(Guid topicId)` to `IPageNavigator` and `PageNavigator`: navigate to
   `AppPage.Projects`, then call `ProjectsPageViewModel.SelectTopicAsync`.
9. Register the new services and view models in `AddWorkTrackerDesktop` (singletons, as Beacon's
   pages and dialogs).

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure.
- Launch check (PowerShell, repository root): start
  `src\Enigma.WorkTracker.Desktop\bin\Debug\net10.0\Enigma.WorkTracker.Desktop.exe` with
  `ENIGMA_WORKTRACKER_HOME` set to a new temporary folder, wait 8 seconds, the process is still
  running; stop it; the newest log file holds no Error or Fatal entry. Without a display, record the
  check as not run.
- By inspection: no view model constructor has more than four parameters; no `[ObservableProperty]`
  or `[RelayCommand]` attribute in the project; the handler of `Changed` posts to
  `Dispatcher.UIThread`.
- By inspection of `WorkspaceEditor.cs`: every public method catches the three exception types named
  in step 3.

## PHASE02 — Topic task list & task editor

**Status:** TODO
**Branch:** `feature/feature-71c3-phase02-topic-tasks`

### Steps

1. Port `Presentation/DisplayText.cs` (remove the follow-up kind and category texts) and
   `Presentation/EditorOption.cs`.
2. Port `ViewModels/Tasks/TaskRowViewModel.cs`: the constructor takes a `TaskItem`, today's date and
   the row actions. Remove the category, follow-up and selection members. Add
   `IReadOnlyList<string> Tags` and `bool HasTags`; `SearchText` covers title, requester and tags.
   Keep `EditCommand` and `SetStatusCommand`; add `DeleteCommand`.
3. Port `Services/ITaskEditorDialog.cs` and `Services/TaskEditorDialog.cs` with
   `Task<bool> ShowCreateAsync(Guid topicId, CancellationToken cancellationToken = default)` and
   `Task<bool> ShowEditAsync(Guid taskId, CancellationToken cancellationToken = default)`.
4. Port `ViewModels/Tasks/TaskEditorViewModel.cs` and `Views/Tasks/TaskEditorView.axaml(.cs)`:
   - Remove the category and follow-up fields.
   - Add "Topic": a `ComboBox` of `EditorOption<Guid>` labelled `Project › Topic`, built from
     `IWorkspaceService.GetOverviewAsync()`, plus the task's current topic when it is archived.
     Changing it moves the task.
   - Add "Tags": a text box holding the tags separated by commas, and beneath it up to 12 chips with
     the most used tags (`ITaskService.GetTagsAsync`). A click on a chip adds the tag to the text, or
     removes it when present. On save the text is split on commas; the service normalizes.
   - Keep title, status, priority, requester, due date (with its clear button) and description.
5. Create `ViewModels/Projects/TopicTasksViewModel.cs`
   (`TopicTasksViewModel(ITaskService tasks, ITaskEditorDialog editor, IUserFeedback feedback, TimeProvider time)`):
   `ObservableCollection<TaskRowViewModel> Rows`, a `CollectionViewSource TasksView` over them (filter
   attached before the source; `Refresh()` after a filter change), `string SearchText`,
   `bool ShowClosed` (default `false`), `string CountText`, `bool IsEmpty`, `NewTaskCommand`,
   `Task LoadAsync(Guid topicId)`. It loads with
   `new TaskQuery { TopicId = topicId, IncludeClosed = true }` and keeps the service's order. Marking
   a task done and deleting a task (after confirmation) go through the service and report errors
   through `IUserFeedback`.
6. `TopicPaneViewModel` gains `TopicTasksViewModel Tasks` (constructor parameter) and loads it in
   `ShowAsync`; the page's reload refreshes it. `Views/Pages/ProjectsPageView.axaml`: under the topic
   header, a `TabControl` with the tab "Tasks": a search box (icon `MagnifyingGlass`), "Show closed",
   a "New task" button, then the rows — a "mark done" button (icon `CheckCircle`), title, status
   chip, priority, due date (highlighted when overdue), tag chips, requester, and a menu with the
   other statuses, Edit and Delete. A double click on a row opens the editor. Take the row's look from
   Beacon's `Views/Pages/TasksPageView.axaml`. Empty state: "No task in this topic" with a "New task"
   button; with a filter and no match: "No task matches".
7. Register the new types.

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure.
- The launch check of PHASE01 passes.
- A search for `Category` and `FollowUp` in `ViewModels/Tasks/` and `Views/Tasks/` finds nothing.
- By inspection of `TaskEditorViewModel.cs`: the draft it builds carries `TopicId` and the tags split
  from the text box; it does not normalize tags itself.

## PHASE03 — Topic follow-up timeline

**Status:** TODO
**Branch:** `feature/feature-71c3-phase03-topic-timeline`

### Steps

1. In the Core project, create `src/Enigma.WorkTracker.Core/Domain/FollowUpDate.cs`:
   ```csharp
   public static class FollowUpDate
   {
       public static (DateTime OccurredAt, FollowUpDatePrecision Precision) Compose(DateOnly date, TimeOnly? time, bool approximate);
       public static string Format(DateTime occurredAt, FollowUpDatePrecision precision, IFormatProvider culture);
   }
   ```
   `Compose`: `approximate` → `Approximate` at `00:00`, whatever the time; otherwise a time → `Exact`
   at that time; otherwise `Day` at `00:00`. `Format`: `Exact` → `"g"`, `Day` → `"d"`,
   `Approximate` → `"≈ "` followed by `"d"`. Add
   `tests/Enigma.WorkTracker.Core.UnitTests/Domain/FollowUpDateTests.cs` covering each branch.
2. Create `Services/IFollowUpEditorDialog.cs` and `Services/FollowUpEditorDialog.cs` on the pattern of
   `TaskEditorDialog`: `Task<bool> ShowCreateAsync(Guid topicId, CancellationToken cancellationToken = default)`
   and `Task<bool> ShowEditAsync(Guid followUpId, CancellationToken cancellationToken = default)`.
3. Create `ViewModels/FollowUps/FollowUpEditorViewModel.cs` and
   `Views/FollowUps/FollowUpEditorView.axaml(.cs)`, taking the Write / Preview tabs and the validation
   style from Beacon's `FollowUpEditorViewModel` and the editor half of `FollowUpsPageView.axaml`:
   - "Title" (required, at most 200).
   - "Date": a `CalendarDatePicker`, required. A new follow-up starts with today.
   - "Time": a `TimePicker` and a "No time" button that clears it. A new follow-up starts with the
     current time. Disabled while "Approximate date" is checked.
   - "Approximate date": a check box with the hint "Check when you do not remember the exact day."
   - "Topic": the same `Project › Topic` list as the task editor; changing it moves the follow-up.
   - "Description": markdown, a "Write" tab with a multi-line editor and a "Preview" tab with a
     `MarkdownView`, at most 500 000 characters.
   - The draft is built with `FollowUpDate.Compose`. The view root sets `Width="820"` and
     `Height="600"`; the description takes the remaining height.
4. Create `ViewModels/FollowUps/FollowUpCardViewModel.cs`: `Guid Id`, `string Title`,
   `string DateText` (`FollowUpDate.Format` with the current culture), `string Preview` (the first 240
   characters of the description with line breaks replaced by spaces), `bool HasDescription`,
   observable `bool IsExpanded`, `string? RenderedDescription` (the description when expanded, `null`
   otherwise), `ToggleCommand`, `EditCommand`, `DeleteCommand`.
5. Create `ViewModels/Projects/TopicTimelineViewModel.cs`
   (`TopicTimelineViewModel(IFollowUpService followUps, IFollowUpEditorDialog editor, IUserFeedback feedback)`):
   `ObservableCollection<FollowUpCardViewModel> Cards` in the service's order (newest first),
   `string SearchText` (title and description, ignoring case), `string CountText`, `bool IsEmpty`,
   `NewFollowUpCommand`, `Task LoadAsync(Guid topicId)`. A reload keeps the cards that were expanded
   expanded.
6. `TopicPaneViewModel` gains `TopicTimelineViewModel Timeline`; the page reload refreshes it.
   `Views/Pages/ProjectsPageView.axaml`: second tab "Timeline": a search box, a "New follow-up"
   button (icon `Plus`), then one row per follow-up — `DateText` in a fixed 150 px column on the
   left, and on the right a card (`Classes="card"`) with the title, the preview on one line with an
   ellipsis, a chevron (`CaretRight`) that expands the card to the `MarkdownView`, and Edit and
   Delete buttons. Empty state: "No follow-up in this topic" with a "New follow-up" button.
7. Register the new types.

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure, and
  `FollowUpDateTests` passes.
- The launch check of PHASE01 passes.
- By inspection of the timeline template: the `MarkdownView` is bound to `RenderedDescription` and is
  visible only when `IsExpanded` is true.
- By inspection of `FollowUpEditorViewModel.cs`: precision is never set directly; it comes from
  `FollowUpDate.Compose`.

## Out of scope

- A view of all tasks or all follow-ups of a project across its topics.
- Multi-selection, bulk actions, grouping and column sorting of the task list.
- Drag and drop in the tree; search in the tree.
- Printing or exporting a timeline (the assistant's `save_pdf` covers reports).
- A Desktop test project.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How to present projects and topics? | One page with a tree on the left and the detail on the right | The draft names a single Projects page; a tree shows many subjects at once | A page per level with back navigation (Beacon's categories): three clicks to change topic |
| Tasks and follow-ups of a topic: one list or two views? | Two tabs, Tasks and Timeline | They answer different questions: what is left to do, and what happened | One mixed feed: due dates and past events do not sort together |
| Edit in the page or in a dialog? | Dialogs | No unsaved-changes handling when the selection or the data changes underneath | Beacon's in-page follow-up editor with dirty tracking |
| How does the user enter an uncertain date? | Date required; time optional; an "Approximate date" check box | Three clicks at most, and the common case (now) is pre-filled | A precision drop-down (one more concept to learn); free text |
| Default time of a new follow-up | The current time | Most entries are written right after the event; "No time" clears it otherwise | No time by default: the common case costs an extra step |
| How to enter tags? | A comma-separated text box with the most used tags as chips | No control to build; fast with the keyboard; chips prevent near-duplicates | A dedicated tag-input control: the control library has none |
| Render every follow-up's markdown in the list? | Only for an expanded card | A topic may hold hundreds of long summaries | Rendering all cards: slow lists |
| Where does the date wording live? | `FollowUpDate` in Core, tested | The editor, the timeline and the assistant must agree | Formatting in the view model: untested, the Desktop project has no tests |
| Bulk selection in the task list (Beacon had it) | Left out | The assistant handles bulk changes; the per-topic lists are short | Porting Beacon's selection model |
