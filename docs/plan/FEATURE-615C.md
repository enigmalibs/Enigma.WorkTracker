# FEATURE-615C — Task and follow-up editor pages

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-615c-phase01-task-editor-page`, `feature/feature-615c-phase02-follow-up-editor-page`
**Run:** feature/2026-12-18-feature-e378-plus-3

## Objective

Creating or editing a task or a follow-up no longer opens a dialog. It goes to a page that fills the
content area, with Save, Cancel and Delete in its header and the description taking the remaining
height. Closing the page returns to where it was opened from.

## Context & constraints

- Build this item after `FEATURE-E2FC`: returning to a topic uses the topic page that item adds
  (`IPageNavigator.OpenTopic`).
- Everything is in `src/Enigma.WorkTracker.Desktop/`. Paths below are relative to that folder.
- Today:
  - `Services/TaskEditorDialog.cs` (`ITaskEditorDialog`) and `Services/FollowUpEditorDialog.cs`
    (`IFollowUpEditorDialog`) load the item, show `Views/Tasks/TaskEditorView` or
    `Views/FollowUps/FollowUpEditorView` in the window's `ContentDialog`, and create, update or
    delete through `ITaskService` / `IFollowUpService`.
  - The forms are `ViewModels/Tasks/TaskEditorViewModel` and
    `ViewModels/FollowUps/FollowUpEditorViewModel`: `InitializeAsync(existing, topicId)`,
    `ToDraft()`, `IsValid`, `Error` / `HasError`. **They stay as they are**, apart from their
    summaries.
  - Callers: `TopicTasksViewModel` (new task, edit task), `TopicTimelineViewModel` (new follow-up,
    edit follow-up) and `DashboardPageViewModel.OpenAsync` (edit the task of a reminder).
- **Navigation.** `INavigationService.NavigateToAsync(Control page, object? parameter)` shows a page
  the rail does not list. Before leaving a page the service awaits
  `INavigationViewModel.OnDisappearingAsync()` of its view model: returning `false` cancels the
  navigation. A navigation requested while another one runs is dropped, and the service holds its
  lock during `OnAppearingAsync`: never navigate from inside it.
- The editors of `Enigma.Avalonia.Desktop` (`editors:TextEditor`, `editors:MultiLineTextEditor`) lay
  themselves out in a `StackPanel`: they **do not stretch vertically**. A description that fills
  the height is a plain `TextBox`, as the follow-up editor's "Write" tab already is.
- House rules for the Desktop project: at most four constructor parameters per class; no
  `[ObservableProperty]` or `[RelayCommand]`; compiled bindings with `x:DataType`;
  `{DynamicResource Enigma…Brush}`; `AutomationProperties.Name` on icon-only buttons; `using`
  directives above the `namespace` line; `dotnet build` ends with 0 warnings (XAML warnings
  included) and 0 errors.
- Project and topic editors stay dialogs.

## Decisions

- An editor is loaded **before** the navigation: when the item no longer exists or the load fails,
  an error is shown and the current page stays. The editor page never appears empty.
- The editor page view models and views are transient: one per opening.
- Closing an editor returns to the page it was opened from: the topic page of the topic it was
  opened in, or the Dashboard. A task moved to another topic in the editor still returns to the
  topic it was opened from.
- Leaving an editor with changes that were not saved asks "Discard changes". Save and Delete leave
  without asking.
- A refused save (`DomainValidationException`) shows its message at the top of the page and stays on
  the page with the values.
- `Ctrl+S` saves; `Escape` cancels.
- The follow-up description keeps its Write and Preview tabs.

## PHASE01 — Task editor page

**Status:** DONE
**Branch:** `feature/feature-615c-phase01-task-editor-page`

### Steps

1. Create `Navigation/EditorRequests.cs`:
   ```csharp
   /// <summary>The page an editor returns to when it closes.</summary>
   public enum EditorOrigin
   {
       /// <summary>The topic page of the request's topic.</summary>
       Topic,

       Dashboard,
   }

   /// <summary>Opens the task editor: a new task in <paramref name="TopicId"/>, or the task <paramref name="TaskId"/>.</summary>
   /// <param name="TopicId">The topic of a new task, and the topic page to return to.</param>
   /// <param name="TaskId">The task to edit; <see langword="null"/> creates one.</param>
   /// <param name="Origin">Where the editor returns.</param>
   public sealed record TaskEditorRequest(Guid TopicId, Guid? TaskId, EditorOrigin Origin);
   ```
2. `Navigation/IPageNavigator.cs`: add
   ```csharp
   /// <summary>Loads the task editor and shows its page; reports an error and stays when the task cannot be opened.</summary>
   Task OpenTaskEditorAsync(TaskEditorRequest request);

   /// <summary>Leaves an editor page: back to the Dashboard, or to the page of <paramref name="topicId"/>.</summary>
   void ReturnFromEditor(EditorOrigin origin, Guid topicId);
   ```
3. `Navigation/PageNavigator.cs`:
   ```csharp
   public async Task OpenTaskEditorAsync(TaskEditorRequest request)
   {
       ArgumentNullException.ThrowIfNull(request);
       TaskEditorPageViewModel viewModel = _services.GetRequiredService<TaskEditorPageViewModel>();
       if (!await viewModel.LoadAsync(request))
       {
           return;
       }

       TaskEditorPageView page = _services.GetRequiredService<TaskEditorPageView>();
       page.DataContext = viewModel;
       await _navigation.NavigateToAsync(page);
   }

   public void ReturnFromEditor(EditorOrigin origin, Guid topicId)
   {
       if (origin == EditorOrigin.Dashboard)
       {
           NavigateTo(AppPage.Dashboard);
       }
       else
       {
           OpenTopic(topicId);
       }
   }
   ```
4. Create `ViewModels/Pages/TaskEditorPageViewModel.cs`:
   `public sealed class TaskEditorPageViewModel : ObservableObject, INavigationViewModel`.
   - Constructor: `(TaskEditorViewModel form, ITaskService tasks, IPageNavigator navigator, IUserFeedback feedback)`.
   - Fields: `TaskEditorRequest? _request`, `string _originalTitle`, `bool _isDirty`, `bool _closing`.
   - Members: `TaskEditorViewModel Form { get; }`; observable `string PageTitle` ("New task" /
     "Edit task"), `string SaveText` ("Create" / "Save"), `bool IsExisting`;
     `AsyncRelayCommand SaveCommand` (can execute when `_request` is set and `Form.IsValid`);
     `RelayCommand CancelCommand`; `AsyncRelayCommand DeleteCommand` (can execute when `IsExisting`).
   - `public async Task<bool> LoadAsync(TaskEditorRequest request, CancellationToken cancellationToken = default)`:
     1. when `request.TaskId` is set, `await tasks.GetAsync(id)`; when it returns `null`,
        `feedback.Error("The task no longer exists.")` and return `false`;
     2. `await Form.InitializeAsync(existing, request.TopicId, cancellationToken)`;
     3. set `_request`, `IsExisting`, `PageTitle`, `SaveText`, `_originalTitle`;
     4. **then** subscribe to `Form.PropertyChanged` (loading the values is not an edit) and call
        `NotifyCanExecuteChanged()` on `SaveCommand` and `DeleteCommand`;
     5. return `true`.
     Any exception except `OperationCanceledException`:
     `feedback.Error($"The task could not be opened: {exception.Message}", exception)`, return `false`.
   - `Form.PropertyChanged` handler: `Error` and `HasError` are ignored; `IsValid` calls
     `SaveCommand.NotifyCanExecuteChanged()`; any other property sets `_isDirty = true`.
   - Save: clear `Form.Error`; `tasks.UpdateAsync(id, Form.ToDraft())` or
     `tasks.CreateAsync(Form.ToDraft())`.
     - `DomainValidationException`: `Form.Error = exception.Message`, stay.
     - Any other exception except `OperationCanceledException`:
       `feedback.Error($"The task could not be saved: {exception.Message}", exception)`, stay.
     - Success: `_closing = true`, then close.
   - Delete: `feedback.ConfirmAsync("Delete task", $"Delete task \"{_originalTitle}\"? This cannot be undone.", "Delete")`;
     when confirmed, `tasks.DeleteAsync(id)`; a failure is reported as
     `"The task could not be deleted: …"` and stays; success sets `_closing = true`, then closes.
   - Cancel: close.
   - Close: `navigator.ReturnFromEditor(_request.Origin, _request.TopicId)`.
   - `OnAppearingAsync(object? parameter = null)`: `Task.CompletedTask`.
   - `OnDisappearingAsync()`: `true` when `_closing` or not `_isDirty`; otherwise the result of
     `feedback.ConfirmAsync("Discard changes", "This task has changes that were not saved. Leave without saving?", "Discard")`.
5. Create `Views/Pages/TaskEditorPageView.axaml` and `.axaml.cs`
   (`x:DataType="vm:TaskEditorPageViewModel"`):
   ```xml
   <UserControl.KeyBindings>
     <KeyBinding Gesture="Ctrl+S" Command="{Binding SaveCommand}" />
     <KeyBinding Gesture="Escape" Command="{Binding CancelCommand}" />
   </UserControl.KeyBindings>
   <Grid Margin="24" RowSpacing="12">
     <Grid.RowDefinitions>
       <RowDefinition Height="Auto" />
       <RowDefinition Height="Auto" />
       <RowDefinition Height="Auto" />
       <RowDefinition Height="*" MinHeight="160" />
     </Grid.RowDefinitions>
     …
   </Grid>
   ```
   - Row 0, `Grid ColumnDefinitions="Auto,*,Auto" ColumnSpacing="12"`:
     - a Back button bound to `CancelCommand` (`ArrowLeft` icon, `AutomationProperties.Name="Back"`,
       `ToolTip.Tip="Back (Esc)"`);
     - `TextBlock Classes="page-title" Text="{Binding PageTitle}" VerticalAlignment="Center"`;
     - a horizontal `StackPanel Spacing="8"`: `Button Content="Delete"`
       (`IsVisible="{Binding IsExisting}"`, `DeleteCommand`), `Button Content="Cancel"`
       (`CancelCommand`), `Button Classes="accent" Content="{Binding SaveText}"` (`SaveCommand`,
       `ToolTip.Tip="Ctrl+S"`).
   - Row 1: the error `TextBlock` (`IsVisible="{Binding Form.HasError}"`, `Text="{Binding Form.Error}"`,
     wrapping, `EnigmaErrorBrush`).
   - Row 2, `StackPanel Spacing="12"`, with the controls of the old `TaskEditorView.axaml`, their
     bindings prefixed with `Form.`:
     1. the Title `editors:TextEditor`, named `TitleEditor`;
     2. a `WrapPanel Orientation="Horizontal" ItemSpacing="16" LineSpacing="12"` holding five
        captioned blocks (`StackPanel Spacing="4"`: caption, then control): Topic (`ComboBox`
        `Width="360"`), Status (`Width="180"`), Priority (`Width="180"`), Due date (the
        `CalendarDatePicker` and its Clear button), Requester (`editors:TextEditor` without `Title`,
        `Width="260"`, caption "Requester" above);
     3. the Tags editor and its suggestion chips (move the `ToggleButton.tag` style to this view).
   - Row 3, `DockPanel`: a caption "Description" docked to the top (`Margin="0,0,0,4"`), then
     ```xml
     <TextBox Text="{Binding Form.Description, Mode=TwoWay}"
              AcceptsReturn="True"
              TextWrapping="Wrap"
              VerticalContentAlignment="Top"
              ScrollViewer.VerticalScrollBarVisibility="Auto"
              AutomationProperties.Name="Description" />
     ```
   - Code-behind: when the view is attached to the visual tree, post
     `TitleEditor.Focus()` at `DispatcherPriority.Loaded`.
6. `ViewModels/Projects/TopicTasksViewModel.cs`: the constructor takes `IPageNavigator navigator` in
   place of `ITaskEditorDialog editor`. New task:
   `_navigator.OpenTaskEditorAsync(new TaskEditorRequest(topicId, null, EditorOrigin.Topic))`. Edit:
   the same with `taskId`, using the list's `TopicId`; nothing happens while `TopicId` is `null`.
7. `ViewModels/Pages/DashboardPageViewModel.cs`: remove the `ITaskEditorDialog` parameter and field.
   `OpenAsync(reminder)` becomes
   `_navigator.OpenTaskEditorAsync(new TaskEditorRequest(reminder.TopicId, reminder.TaskId, EditorOrigin.Dashboard))`.
8. `Composition/ServiceCollectionExtensions.cs`: remove the `ITaskEditorDialog` and `TaskEditorView`
   registrations; keep `AddTransient<TaskEditorViewModel>()`; add
   `AddTransient<TaskEditorPageViewModel>()` and `AddTransient<TaskEditorPageView>()`.
9. Delete `Services/ITaskEditorDialog.cs`, `Services/TaskEditorDialog.cs`,
   `Views/Tasks/TaskEditorView.axaml` and `Views/Tasks/TaskEditorView.axaml.cs`. Remove the `using`
   directives that only they needed.
10. `ViewModels/Tasks/TaskEditorViewModel.cs`: update the summaries that say "dialog" (the class, and
    `Error`: "shown above the fields").

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure.
- Launch check (PowerShell, repository root): start
  `src\Enigma.WorkTracker.Desktop\bin\Debug\net10.0\Enigma.WorkTracker.Desktop.exe` with
  `ENIGMA_WORKTRACKER_HOME` set to a new temporary folder, wait 8 seconds, the process is still
  running; stop it; the newest log file holds no Error or Fatal entry. Without a display, record the
  check as not run.
- A search for `ITaskEditorDialog`, `TaskEditorDialog` and `TaskEditorView` (whole words) in `src/`
  finds nothing.
- By inspection of `TaskEditorPageViewModel`: four constructor parameters; it subscribes to
  `Form.PropertyChanged` after `InitializeAsync`; Save and Delete set `_closing` before closing;
  nothing navigates from `OnAppearingAsync` or `LoadAsync`.
- By inspection of `TaskEditorPageView.axaml`: the description is in the `*` row; no control has a
  fixed `Width` except the five blocks of the `WrapPanel`.

## PHASE02 — Follow-up editor page

**Status:** TODO
**Branch:** `feature/feature-615c-phase02-follow-up-editor-page`

The same change for follow-ups. A follow-up editor is only opened from a topic page.

### Steps

1. `Navigation/EditorRequests.cs`: add
   ```csharp
   /// <summary>Opens the follow-up editor: a new follow-up in <paramref name="TopicId"/>, or the follow-up <paramref name="FollowUpId"/>.</summary>
   /// <param name="TopicId">The topic of a new follow-up, and the topic page to return to.</param>
   /// <param name="FollowUpId">The follow-up to edit; <see langword="null"/> creates one.</param>
   public sealed record FollowUpEditorRequest(Guid TopicId, Guid? FollowUpId);
   ```
2. `IPageNavigator` and `PageNavigator`: add `Task OpenFollowUpEditorAsync(FollowUpEditorRequest request)`,
   written like `OpenTaskEditorAsync` with `FollowUpEditorPageViewModel` and `FollowUpEditorPageView`.
3. Create `ViewModels/Pages/FollowUpEditorPageViewModel.cs`, the counterpart of
   `TaskEditorPageViewModel`:
   - constructor `(FollowUpEditorViewModel form, IFollowUpService followUps, IPageNavigator navigator, IUserFeedback feedback)`;
   - titles "New follow-up" / "Edit follow-up"; save text "Create" / "Save";
   - messages: "The follow-up no longer exists.", "The follow-up could not be opened: …",
     "The follow-up could not be saved: …", "The follow-up could not be deleted: …",
     "Delete follow-up" / `Delete follow-up "<title>"? This cannot be undone.` / "Delete",
     "Discard changes" / "This follow-up has changes that were not saved. Leave without saving?" /
     "Discard";
   - close: `navigator.ReturnFromEditor(EditorOrigin.Topic, _request.TopicId)`.
4. Create `Views/Pages/FollowUpEditorPageView.axaml` and `.axaml.cs`
   (`x:DataType="vm:FollowUpEditorPageViewModel"`): the same key bindings, root grid and header row
   as `TaskEditorPageView`. Then:
   - row 1: the error `TextBlock`, bound to `Form.HasError` / `Form.Error`;
   - row 2, `StackPanel Spacing="12"`: the Title editor (named `TitleEditor`), then the `WrapPanel`
     of the old `FollowUpEditorView.axaml` (Date, Time with "No time", "Approximate date") with one
     more block at its end: the Topic `ComboBox`, `Width="360"`, under its caption. Bindings prefixed
     with `Form.`;
   - row 3, `DockPanel`: the caption "Description (markdown)" docked to the top, then the
     `TabControl` with the Write and Preview tabs, moved unchanged with `Form.` in their bindings.
   - Code-behind: focus `TitleEditor` as in `TaskEditorPageView`.
5. `ViewModels/Projects/TopicTimelineViewModel.cs`: the constructor takes `IPageNavigator navigator`
   in place of `IFollowUpEditorDialog editor`. New follow-up:
   `_navigator.OpenFollowUpEditorAsync(new FollowUpEditorRequest(topicId, null))`. Edit: the same with
   the follow-up id, using the list's `TopicId`.
6. `Composition/ServiceCollectionExtensions.cs`: remove the `IFollowUpEditorDialog` and
   `FollowUpEditorView` registrations; keep `AddTransient<FollowUpEditorViewModel>()`; add
   `AddTransient<FollowUpEditorPageViewModel>()` and `AddTransient<FollowUpEditorPageView>()`.
7. Delete `Services/IFollowUpEditorDialog.cs`, `Services/FollowUpEditorDialog.cs`,
   `Views/FollowUps/FollowUpEditorView.axaml` and `.axaml.cs`.
8. `ViewModels/FollowUps/FollowUpEditorViewModel.cs`: update the summaries that say "dialog".
9. `README.md`: if a sentence says tasks or follow-ups are edited in a dialog, reword it to "on their
   own page". Add nothing otherwise.

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure.
- The launch check of PHASE01 passes.
- A search for `IFollowUpEditorDialog`, `FollowUpEditorDialog` and `FollowUpEditorView` (whole
  words) in `src/` finds nothing. A search for `EditorDialog` in `src/` finds nothing.
- By inspection: `IContentDialogService` is still used by `WorkspaceEditor` and `UserFeedback`
  only; `FollowUpEditorPageViewModel` has four constructor parameters.
- By inspection of `FollowUpEditorPageView.axaml`: the `TabControl` is in the `*` row and has no
  `Height`.

## Out of scope

- The project and topic editors, which stay dialogs.
- A live side-by-side markdown preview.
- Asking about unsaved changes when the window closes.
- The assistant's "Open in the app" context on an editor page: it stays empty there.
- The kind picker: `FEATURE-8CFA` adds it to both pages.
- Changing the size bounds of the window's `ContentDialog` host.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Load before or after navigating? | Before | A missing item is reported on the page the user is on, as the dialogs did; the editor never shows empty. Navigating from `OnAppearingAsync` is impossible anyway (the service holds its lock) | Navigate, then load: an empty page with an error and only a Back button |
| Keep the form view models? | Yes, wrapped by a page view model | Their validation and draft building already work; the page adds commands, loading and closing | One merged class per editor: more than four constructor parameters |
| Unsaved changes when leaving? | A "Discard changes" confirmation | A full page is left by a rail click as easily as by Cancel, and a follow-up can hold a long text | Leaving silently, as the dialogs' Cancel did. Auto-saving: a save can be refused |
| How is "changed" known? | Any property of the form changing after it was loaded | Simple and safe: it may ask once too often, never once too little | Comparing drafts: `ToDraft` normalizes nothing, so the comparison would need its own rules |
| Where does the editor return? | To the page it was opened from, carried by the request | The user comes back to what they were looking at | Always the topic page: wrong from the Dashboard. A history stack: more state than two cases need |
| A task moved to another topic? | Return to the topic it was opened from | That is the list the user left | Following the task to its new topic |
| Description control? | A plain `TextBox` in the `*` row | The library's `MultiLineTextEditor` does not stretch vertically | A fixed number of lines: the draft asks for the remaining height |
| Follow-up description: tabs or side by side? | The existing Write and Preview tabs | Asked: "the same thing"; a live preview of a long markdown text on every keystroke is a cost nobody asked for | A split live preview |
| Shortcuts? | `Ctrl+S` saves, `Escape` cancels | Expected on a full-page editor; the dialogs had Enter and Escape | None |
| One base class for the two page view models? | No | The two dialogs they replace were written the same way; two readable classes of about a hundred lines | An abstract generic base: indirection for two cases |
| Success message after a save? | None | The list the user returns to shows the result; the dialogs showed none | A notification on each save |
