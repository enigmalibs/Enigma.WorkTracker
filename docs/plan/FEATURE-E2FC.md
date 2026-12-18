# FEATURE-E2FC — Project tiles and topic page

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-e2fc-phase01-topic-page`, `feature/feature-e2fc-phase02-split-view`, `feature/feature-e2fc-phase03-task-rows`, `feature/feature-e2fc-phase04-timeline-expanders`, `feature/feature-e2fc-phase05-project-tiles`, `feature/feature-e2fc-phase06-drag-reorder`
**Run:** feature/2026-12-18-feature-e378-plus-3

## Objective

Replace the Projects page's tree and detail pane by two screens:

- **Projects**: full-width project tiles. A tile expands to show its topics. Projects, and topics
  inside a project, are reordered by dragging. An "Open" button on a topic goes to its page.
- **Topic page**: the topic's tasks above its timeline, separated by a bar the user drags. Task rows
  have two lines (title, then the rest). Timeline entries are `SettingsCardExpander` cards, with
  "Expand all" and "Collapse all".

## Context & constraints

- Everything is in `src/Enigma.WorkTracker.Desktop/` unless a path says otherwise. Paths below are
  relative to that folder.
- Today `Views/Pages/ProjectsPageView.axaml` holds a `TreeView` on the left and, on the right, the
  selected project or topic; a topic shows a `TabControl` with the Tasks and Timeline tabs.
  `ViewModels/Pages/ProjectsPageViewModel.cs` owns the tree; `ViewModels/Projects/TopicPaneViewModel.cs`
  owns the topic's title, counts and the two lists (`TopicTasksViewModel`, `TopicTimelineViewModel`).
- **Navigation.** `INavigationService.NavigateToAsync(Control page, object? parameter)` shows a page
  the rail does not list, and hands `parameter` to the view model's `OnAppearingAsync`. While such a
  page is shown the rail has no selected item, and clicking "Projects" in the rail goes to the
  Projects page. **A navigation requested while another one runs is dropped**, and the service holds
  its lock while `OnAppearingAsync` runs: never navigate from inside `OnAppearingAsync`.
- **`SettingsCardExpander`** (`xmlns:enigma="using:Enigma.Avalonia.Desktop.Controls"`): properties
  `Header` (string), `Description` (string, wraps), `IconData` (`Geometry`), `IsExpanded` (bind it
  `Mode=TwoWay`), and its content, shown when expanded. A press anywhere on its header toggles it.
  It has **no slot for buttons in the header**.
- **Reference for the drag gesture** (read it, never modify that repository):
  `C:\Dev\EnigmaLibs\Enigma.GitClient\src\Enigma.GitClient.Desktop\Views\Pages\RepositoriesPageView.axaml.cs`
  and `…\Views\EdgeAutoScroll.cs`. It is a gesture run from pointer events, not a platform
  drag-and-drop. PHASE06 says what to keep and what to leave out.
- **Ordering in Core.** `IProjectService.MoveAsync(id, offset)` and `ITopicService.MoveAsync(id, offset)`
  move an item by `offset` places among **all** its siblings, archived ones included. The Desktop
  calls them through `IWorkspaceEditor.MoveProjectAsync` / `MoveTopicAsync`, which report their own
  errors and return whether something moved.
- House rules for the Desktop project:
  - at most four constructor parameters per class;
  - no `[ObservableProperty]` or `[RelayCommand]`: properties use `SetProperty(ref field, value)`,
    commands are created in the constructor;
  - compiled bindings: `x:DataType` on every view root and every `DataTemplate`;
  - colours through `{DynamicResource Enigma…Brush}`;
  - every icon-only button has `AutomationProperties.Name`;
  - `using` directives at file scope, above the `namespace` line;
  - views are registered transient, page view models singleton
    (`Composition/ServiceCollectionExtensions.cs`);
  - a handler of `IDataChangeNotifier.Changed` posts to `Dispatcher.UIThread` and reloads after a
    150 ms debounce (copy the timer code of `ProjectsPageViewModel`);
  - `dotnet build` ends with 0 warnings (`AVLN` XAML warnings included) and 0 errors.
- There is no Desktop test project. Logic that needs a test goes in
  `src/Enigma.WorkTracker.Core/` with tests in `tests/Enigma.WorkTracker.Core.UnitTests/`.
- Icon names used below exist in `Enigma.Icons.Phosphor` 1.0.0: `ArrowLeft`, `ArrowRight`,
  `ArrowClockwise`, `CaretRight`, `CaretDown`, `DotsSix`, `DotsSixVertical`, `DotsThreeVertical`,
  `ArrowsOutLineVertical`, `ArrowsInLineVertical`, `Note`, `Plus`, `PencilSimple`, `Trash`.
- The task and follow-up editors stay dialogs in this item: `FEATURE-615C` turns them into pages.
  The kind icons come with `FEATURE-8CFA`.

## Decisions

- The topic page and the Projects page are two pages of the navigation service. The topic page is
  not listed in the rail.
- "Back" on the topic page always goes to the Projects page.
- The topic page shows the topic only. Editing, archiving, moving and deleting a topic stay on the
  Projects page, in the topic row's menu.
- The assistant's "Open in the app" context is the topic of the topic page while that page is shown.
  The Projects list has no selection, so it gives no context.
- Default split when a topic opens: a section whose content needs less than half of the height gets
  exactly that height and the other section takes the rest; when both need more than half, each gets
  half. A split the user dragged is kept for that topic until another topic is opened; it is not
  saved to disk.
- Project tiles are a custom tile, not `SettingsCardExpander`: the header needs buttons and takes
  part in the drag gesture. A click on the header expands or collapses it.
- A project seen for the first time is expanded unless it is archived. The expanded state is kept
  while the app runs, not saved to disk.
- Drag feedback: the dragged row fades and a 2 px accent line marks the gap it would land in. There
  is no floating copy of the row.
- A topic is reordered inside its project only.
- "Move up" and "Move down" stay in the row menus: they are the keyboard path for reordering.

## PHASE01 — Topic page and navigation

**Status:** DONE
**Branch:** `feature/feature-e2fc-phase01-topic-page`

The topic gets its own page, reached with "Open". Its content is today's two tabs, moved as they
are. The Projects page keeps its tree for now; its right pane no longer shows the tabs.

### Steps

1. Create `ViewModels/Projects/TopicLocation.cs`:
   ```csharp
   /// <summary>A topic and its project, by id and name.</summary>
   public sealed record TopicLocation(Guid ProjectId, string ProjectName, Guid TopicId, string TopicName);
   ```
2. In `ViewModels/Projects/TopicPaneViewModel.cs`, replace `ShowAsync(TopicNodeViewModel topic)` by
   `ShowAsync(ProjectOverview project, TopicOverview topic)` (both from
   `Enigma.WorkTracker.Core.Services`). Same body, reading `project.Project.Name`, `topic.Topic.Name`,
   `topic.Topic.Description`, `topic.OpenTasks`, `topic.ClosedTasks`, `topic.FollowUps` and
   `topic.Topic.Id`. Update the class summary: "The content of the topic page".
3. Create `ViewModels/Pages/TopicPageViewModel.cs`:
   `public sealed class TopicPageViewModel : ObservableObject, INavigationViewModel, IRefreshablePage`.
   - Constructor: `(IWorkspaceService workspace, IDataChangeNotifier notifier, IPageNavigator navigator, TopicPaneViewModel pane)`.
   - Members:
     - `TopicPaneViewModel Pane { get; }`
     - `Guid? TopicId { get; private set; }` — plain property.
     - `TopicLocation? Location { get; private set; }` — plain property; `null` until a load found
       the topic.
     - `bool IsActive { get; private set; }` — plain property, `true` between appearing and
       disappearing.
     - `bool IsLoading`, `bool HasTopic`, `string? LoadError` — observable, private setters;
       `bool HasLoadError => LoadError is not null` (raise it when `LoadError` changes).
     - `AsyncRelayCommand RefreshCommand` (runs the reload) and the explicit
       `IAsyncRelayCommand IRefreshablePage.RefreshCommand`.
     - `RelayCommand BackCommand`: `navigator.NavigateTo(AppPage.Projects)`.
   - `OnAppearingAsync(object? parameter = null)`: when `parameter is Guid id` and `id != TopicId`,
     set `TopicId = id`, `Location = null`, `HasTopic = false`. Then `IsActive = true` and return the
     reload task.
   - `OnDisappearingAsync()`: `IsActive = false`, return `true`.
   - Reload: copy the one-load-at-a-time loop (`_reloading`, `_reloadQueued`) and the debounce timer
     of `ProjectsPageViewModel`. The timer's tick reloads **only when `IsActive`**. One load:
     1. return when `TopicId` is `null`;
     2. `WorkspaceOverview overview = await workspace.GetOverviewAsync(includeArchived: true);`
     3. find the `ProjectOverview` and `TopicOverview` whose `Topic.Id` is `TopicId`;
     4. not found: `Location = null`, `HasTopic = false`, `LoadError = "This topic no longer exists."`;
     5. found: `LoadError = null`, `Location = new TopicLocation(…)`, `HasTopic = true`,
        `await Pane.ShowAsync(project, topic)`.
     A `StorageException` sets `LoadError = $"The topic could not be loaded: {exception.Message}"`.
     `IsLoading` is `true` from the start of the reload to its `finally`.
   - Never navigate from the reload: a missing topic shows its message and the Back button.
4. Create `Views/Pages/TopicPageView.axaml` and `.axaml.cs` (`x:DataType="vm:TopicPageViewModel"`).
   Root: `<DockPanel Margin="24">` with, docked to the top in this order:
   - a `Grid ColumnDefinitions="Auto,*,Auto" ColumnSpacing="12" Margin="0,0,0,8"`:
     - column 0: a `Button` bound to `BackCommand`, content `<ei:Icon Kind="ArrowLeft" Size="16" />`,
       `AutomationProperties.Name="Back to projects"`, `ToolTip.Tip="Back to projects"`;
     - column 1: `TextBlock Classes="page-title"`, `Text="{Binding Pane.Title}"`,
       `TextTrimming="CharacterEllipsis"`, `VerticalAlignment="Center"`;
     - column 2: the Refresh button, copied from `ProjectsPageView.axaml`;
   - `<ProgressBar IsIndeterminate="True" IsVisible="{Binding IsLoading}" Margin="0,0,0,4" />`;
   - the error `TextBlock` (`IsVisible="{Binding HasLoadError}"`, `Text="{Binding LoadError}"`,
     wrapping, `EnigmaErrorBrush`).

   The remaining child is `<DockPanel IsVisible="{Binding HasTopic}">` holding, docked to the top,
   the counts caption (`Text="{Binding Pane.CountsText}"`) and the `controls:MarkdownView`
   (`MaxHeight="200"`, `IsVisible="{Binding Pane.HasDescription}"`,
   `Markdown="{Binding Pane.Description}"`, `Margin="0,8"`), then the **`TabControl` moved unchanged**
   from `ProjectsPageView.axaml`, except its two `DataContext` bindings, which become
   `{Binding Pane.Tasks}` and `{Binding Pane.Timeline}`.
   - Copy the `xmlns` prefixes the moved markup needs (`projects`, `tasks`, `followUps`, `controls`,
     `editors`, `domain`, `ei`).
   - Move the `TextBlock.closed` and `TextBlock.overdue` styles to this view's `UserControl.Styles`.
   - Move the three `Button.row-title` style blocks (with their comment) to `Styles/AppStyles.axaml`:
     two pages will use them.
   - Move `OnTaskRowDoubleTapped` to `TopicPageView.axaml.cs`.
5. `Navigation/PageNavigator.cs`, `OpenTopic(Guid topicId)` becomes:
   ```csharp
   TopicPageView page = _services.GetRequiredService<TopicPageView>();
   page.DataContext = _services.GetRequiredService<TopicPageViewModel>();
   _ = _navigation.NavigateToAsync(page, topicId);
   ```
   In `Navigation/IPageNavigator.cs`, its summary becomes "Shows the page of the topic."
6. `Composition/ServiceCollectionExtensions.cs`: add `services.AddTransient<TopicPageView>();` and
   `services.AddSingleton<TopicPageViewModel>();` next to the other pages.
7. `ViewModels/Pages/ProjectsPageViewModel.cs`:
   - the fourth constructor parameter becomes `IPageNavigator navigator` (kept in a field);
   - remove the `TopicPane` property and the `TopicPane.ShowAsync` call in the `SelectedNode` setter;
   - remove `SelectTopicAsync`, `_revealPending`, `IsArchivedInTree` and the block of `Rebuild` that
     uses them;
   - remove `IsActive` (its only reader was `AssistantAppContext`); `OnAppearingAsync` and
     `OnDisappearingAsync` stay;
   - add `TopicNodeViewModel? SelectedTopic => SelectedNode as TopicNodeViewModel;` and raise it in
     the `SelectedNode` setter with the other derived properties;
   - add `RelayCommand<WorkspaceNodeViewModel?> OpenTopicCommand`: when the parameter is a
     `TopicNodeViewModel`, call `_navigator.OpenTopic(topic.Id)`.
8. `Views/Pages/ProjectsPageView.axaml`, the "A topic" grid of the right pane: keep its header row,
   bind the title to `SelectedTopic.DisplayName` (`FallbackValue={x:Null}`), and add as the first
   button of the header's `StackPanel`:
   ```xml
   <Button Classes="accent" Command="{Binding OpenTopicCommand}" CommandParameter="{Binding SelectedNode}">
     <StackPanel Orientation="Horizontal" Spacing="6">
       <TextBlock Text="Open" VerticalAlignment="Center" />
       <ei:Icon Kind="ArrowRight" Size="16" VerticalAlignment="Center" />
     </StackPanel>
   </Button>
   ```
   Replace the counts caption by two captions bound to `SelectedTopic.OpenTasksText` and
   `SelectedTopic.FollowUpsText` (`FallbackValue={x:Null}`). Remove the topic `MarkdownView` and the
   whole `TabControl`. Remove the `xmlns` prefixes, styles and the code-behind handler that nothing
   in the file uses any more.
9. `Services/AssistantAppContext.cs`: the constructor takes `TopicPageViewModel topicPage` instead of
   `ProjectsPageViewModel`. `Describe()` returns `null` unless `topicPage.IsActive` and
   `topicPage.Location` is not `null`; otherwise the same text as today's topic line:
   `Open in the app: project "<ProjectName>" (id <ProjectId>) › topic "<TopicName>" (id <TopicId>)`.
   Update the class summary.
10. `README.md`, section **Assistant**: replace "when the Projects page is open, the selected project
    or topic" by "when a topic's page is open, that topic".

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure.
- Launch check (PowerShell, repository root): start
  `src\Enigma.WorkTracker.Desktop\bin\Debug\net10.0\Enigma.WorkTracker.Desktop.exe` with
  `ENIGMA_WORKTRACKER_HOME` set to a new temporary folder, wait 8 seconds, the process is still
  running; stop it; the newest log file holds no Error or Fatal entry. Without a display, record the
  check as not run.
- A search for `SelectTopicAsync` in `src/` finds nothing. A whole-word search for `TopicPane` in
  `src/` finds nothing (the type `TopicPaneViewModel` and the property `Pane` remain).
- A search for `TabControl` finds it in `Views/Pages/TopicPageView.axaml` and not in
  `Views/Pages/ProjectsPageView.axaml`.
- By inspection: `TopicPageViewModel` has four constructor parameters; its `Changed` handler posts
  to `Dispatcher.UIThread`; nothing in it calls the navigator except `BackCommand`.
- By inspection of `PageNavigator.OpenTopic`: it no longer calls `NavigateTo(AppPage.Projects)`.

## PHASE02 — Tasks and timeline split view

**Status:** DONE
**Branch:** `feature/feature-e2fc-phase02-split-view`

The two tabs become two sections of one screen, tasks above the timeline, separated by a bar.

### Steps

1. `ViewModels/Pages/TopicPageViewModel.cs`: add
   `public double? SplitRatio { get; set; }` (plain property) with the summary "The share of the
   height the user gave the tasks by dragging the separator; null until they do." Set it to `null`
   in `OnAppearingAsync` when the topic id changes.
2. `Views/Pages/TopicPageView.axaml`: replace the `TabControl` by
   ```xml
   <Grid x:Name="SplitGrid">
     <Grid.RowDefinitions>
       <RowDefinition Height="*" MinHeight="120" />
       <RowDefinition Height="Auto" />
       <RowDefinition Height="*" MinHeight="120" />
     </Grid.RowDefinitions>
     <DockPanel x:Name="TasksSection" Grid.Row="0" …> … </DockPanel>
     <Border Grid.Row="1" Height="1" VerticalAlignment="Center" IsHitTestVisible="False"
             Background="{DynamicResource EnigmaBorderSubtleBrush}" />
     <ei:Icon Grid.Row="1" Kind="DotsSix" Size="14" HorizontalAlignment="Center" VerticalAlignment="Center"
              IsHitTestVisible="False" Foreground="{DynamicResource EnigmaForegroundSecondaryBrush}" />
     <GridSplitter x:Name="SectionSplitter" Grid.Row="1" Height="13" ResizeDirection="Rows"
                   HorizontalAlignment="Stretch" Background="Transparent"
                   AutomationProperties.Name="Resize the tasks and the timeline"
                   DragCompleted="OnSplitterDragCompleted" />
     <DockPanel x:Name="TimelineSection" Grid.Row="2" …> … </DockPanel>
   </Grid>
   ```
   - `TasksSection` and `TimelineSection` are the two `DockPanel`s that were inside the `TabItem`s,
     with their `DataContext` and `x:DataType` unchanged and `Margin="0"`.
   - The `GridSplitter` is the last of the three elements of row 1, so it is on top and takes the
     pointer.
   - Name the two list `ScrollViewer`s `TasksScroll` and `TimelineScroll`.
   - In each section's toolbar `WrapPanel`, add as first child a
     `TextBlock Classes="section-title" VerticalAlignment="Center"` with `Text="Tasks"` and
     `Text="Timeline"`.
   - Lower the topic description's `MaxHeight` from 200 to 120.
3. `Views/Pages/TopicPageView.axaml.cs`: add, above the view class, in the same file:
   ```csharp
   /// <summary>How the tasks and the timeline share the height when a topic opens.</summary>
   internal static class TopicSplit
   {
       /// <summary>The least a section is given.</summary>
       public const double MinSection = 120;

       /// <summary>The room an empty list's message needs.</summary>
       public const double EmptyList = 96;

       /// <summary>
       /// A section that needs less than half gets what it needs and the other takes the rest; two
       /// sections that both need more share the height equally.
       /// </summary>
       public static (GridLength Tasks, GridLength Timeline) Default(double tasks, double timeline, double available)
       {
           GridLength star = new(1, GridUnitType.Star);
           double half = available / 2;
           if (tasks < half && tasks <= timeline)
           {
               return (new GridLength(Math.Max(tasks, MinSection)), star);
           }

           return timeline < half ? (star, new GridLength(Math.Max(timeline, MinSection))) : (star, star);
       }

       public static (GridLength Tasks, GridLength Timeline) FromRatio(double ratio)
           => (new GridLength(ratio, GridUnitType.Star), new GridLength(1 - ratio, GridUnitType.Star));
   }
   ```
4. In the view class:
   - fields `private bool _splitApplied;` and `private TopicPageViewModel? _page;`
   - constructor, after `InitializeComponent()`: `SplitGrid.SizeChanged += (_, _) => PostSplit();`
   - `OnAttachedToVisualTree`: keep `DataContext as TopicPageViewModel` in `_page`, subscribe
     `OnPagePropertyChanged` to its `PropertyChanged`, call `PostSplit()`.
   - `OnDetachedFromVisualTree`: unsubscribe and clear `_page` (the view model outlives the view).
   - `OnPagePropertyChanged`: call `PostSplit()` when the property is `IsLoading` or `HasTopic`.
   - `private void PostSplit() => Dispatcher.UIThread.Post(TryApplySplit, DispatcherPriority.Loaded);`
   - ```csharp
     // Once per view, so once per opening of the page: later reloads keep the split as it is.
     private void TryApplySplit()
     {
         if (_splitApplied || DataContext is not TopicPageViewModel { HasTopic: true, IsLoading: false } page)
         {
             return;
         }

         double available = SplitGrid.Bounds.Height - SectionSplitter.Bounds.Height;
         if (available <= 0)
         {
             return;
         }

         _splitApplied = true;
         (GridLength tasks, GridLength timeline) = page.SplitRatio is { } ratio
             ? TopicSplit.FromRatio(ratio)
             : TopicSplit.Default(NaturalHeight(TasksSection, TasksScroll), NaturalHeight(TimelineSection, TimelineScroll), available);
         SplitGrid.RowDefinitions[0].Height = tasks;
         SplitGrid.RowDefinitions[2].Height = timeline;
     }

     // What the section needs to show its whole list: its toolbar plus the list's full extent.
     private static double NaturalHeight(Control section, ScrollViewer scroll)
         => section.Bounds.Height - scroll.Bounds.Height + Math.Max(scroll.Extent.Height, TopicSplit.EmptyList) + 2;

     private void OnSplitterDragCompleted(object? sender, VectorEventArgs e)
     {
         double tasks = TasksSection.Bounds.Height;
         double timeline = TimelineSection.Bounds.Height;
         if (tasks + timeline > 0 && DataContext is TopicPageViewModel page)
         {
             page.SplitRatio = tasks / (tasks + timeline);
         }
     }
     ```
     (`VectorEventArgs` is in `Avalonia.Input`.)

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure.
- The launch check of PHASE01 passes.
- A search for `TabControl` and `TabItem` in `Views/Pages/TopicPageView.axaml` finds nothing.
- By inspection of `TopicSplit.Default`: `(100, 900, 800)` gives a 120 px tasks row and a star
  timeline row; `(900, 100, 800)` gives a star tasks row and a 120 px timeline row;
  `(300, 900, 800)` gives a 300 px tasks row; `(900, 900, 800)` gives two star rows.
- By inspection: the view unsubscribes from the view model when it leaves the visual tree; the row
  heights are written in `TryApplySplit` only.

## PHASE03 — Two-line task rows

**Status:** TODO
**Branch:** `feature/feature-e2fc-phase03-task-rows`

### Steps

1. `ViewModels/Tasks/TaskRowViewModel.cs`: add `public bool HasDueDate => DueDate is not null;`.
2. `Views/Pages/TopicPageView.axaml`, the task row template: keep the outer
   `Border Classes="card"` and its `DoubleTapped`; replace its `Grid` by
   `<Grid ColumnDefinitions="28,*,Auto" RowDefinitions="Auto,Auto" ColumnSpacing="12" RowSpacing="4">`:
   - column 0, `Grid.RowSpan="2"`: the "Mark done" button, unchanged;
   - column 1, row 0: the title button, unchanged except its `TextBlock`, which becomes
     `TextWrapping="Wrap" MaxLines="2" TextTrimming="CharacterEllipsis" FontWeight="SemiBold"`;
   - column 1, row 1: a `WrapPanel Orientation="Horizontal" ItemSpacing="12" LineSpacing="4"` with,
     in this order, each `VerticalAlignment="Center"`:
     1. the status chip;
     2. the priority `StackPanel` (flag and label);
     3. the due label, with `IsVisible="{Binding HasDueDate}"`;
     4. the requester, unchanged (`IsVisible="{Binding HasRequester}"`, `MaxWidth="160"`);
     5. the tags `ItemsControl`, whose `ItemsPanel` becomes
        `<WrapPanel ItemSpacing="4" LineSpacing="4" />`;
   - column 2, `Grid.RowSpan="2"`: the "Task actions" button and its flyout, unchanged.

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure.
- The launch check of PHASE01 passes.
- By inspection of the task row template: the title is alone on the first line; no fixed-width
  column holds status, priority, due date, requester or tags; every element of the old row is still
  there (mark done, title, tags, requester, priority, due date, status, actions).

## PHASE04 — Timeline expander cards

**Status:** TODO
**Branch:** `feature/feature-e2fc-phase04-timeline-expanders`

### Steps

1. `ViewModels/FollowUps/FollowUpCardViewModel.cs`:
   - when the description is cut, `Preview` ends with `…` (`flat[..PreviewLength] + "…"`);
   - add `public string Summary => IsExpanded || !HasDescription ? DateText : $"{DateText} — {Preview}";`
     and raise it in the `IsExpanded` setter;
   - remove `ToggleCommand` and `ToggleText`.
2. `ViewModels/Projects/TopicTimelineViewModel.cs`:
   - in `LoadAsync`, a card is expanded when its id was expanded before:
     `card.IsExpanded = expanded.Contains(card.Id);`
   - add `RelayCommand ExpandAllCommand` and `RelayCommand CollapseAllCommand`: they set
     `IsExpanded` to `true` / `false` on every item of `Cards`; both can execute when
     `Cards.Count > 0`; call `NotifyCanExecuteChanged()` on both at the end of `LoadAsync`.
3. `Views/Pages/TopicPageView.axaml`:
   - add `xmlns:enigma="using:Enigma.Avalonia.Desktop.Controls"`;
   - in the timeline toolbar, after the search box, add two buttons bound to `ExpandAllCommand` and
     `CollapseAllCommand`, each a horizontal `StackPanel` with an icon (`ArrowsOutLineVertical`,
     `ArrowsInLineVertical`, `Size="16"`) and the text "Expand all" / "Collapse all";
   - replace the follow-up card template by:
     ```xml
     <DataTemplate x:DataType="followUps:FollowUpCardViewModel">
       <Grid ColumnDefinitions="*,Auto" ColumnSpacing="8" Margin="0,0,0,8">
         <enigma:SettingsCardExpander Grid.Column="0"
                                      Header="{Binding Title}"
                                      Description="{Binding Summary}"
                                      IconData="{ei:IconGeometry Note}"
                                      IsExpanded="{Binding IsExpanded, Mode=TwoWay}"
                                      AutomationProperties.Name="{Binding Title}">
           <Panel>
             <controls:MarkdownView IsVisible="{Binding HasDescription}" Markdown="{Binding RenderedDescription}" />
             <TextBlock Classes="caption" IsVisible="{Binding !HasDescription}" Text="No description" />
           </Panel>
         </enigma:SettingsCardExpander>
         <StackPanel Grid.Column="1" Orientation="Horizontal" Spacing="4" VerticalAlignment="Top" Margin="0,16,0,0">
           <!-- the Edit and Delete buttons of the old card, unchanged -->
         </StackPanel>
       </Grid>
     </DataTemplate>
     ```
     The 150 px date column disappears: the date is the start of `Summary`.

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure.
- The launch check of PHASE01 passes.
- A search for `ToggleCommand` and `ToggleText` in `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/`
  and in `Views/Pages/TopicPageView.axaml` finds nothing.
- By inspection: `RenderedDescription` is still `null` while a card is collapsed; the Edit and Delete
  buttons are outside the `SettingsCardExpander`, each with `AutomationProperties.Name`.

## PHASE05 — Project tiles with topic lists

**Status:** TODO
**Branch:** `feature/feature-e2fc-phase05-project-tiles`

The tree, the splitter and the right pane are replaced by one list of project tiles.

### Steps

1. `ViewModels/Projects/WorkspaceNodeViewModel.cs`: in the `WorkspaceNodeCommands` record, rename the
   last member `Select` to `Open` (same type). Update its summary: the commands of a row's menu and
   buttons.
2. `ViewModels/Projects/ProjectNodeViewModel.cs`: add
   - `RelayCommand ToggleExpandedCommand` (flips `IsExpanded`), created in the constructor;
   - `string SummaryText`: `"{n} topics · {m} open tasks"` with singular forms for 1, where `n` is
     `Topics.Count` and `m` is `OpenTasks`, formatted with `CultureInfo.CurrentCulture` like
     `TopicNodeViewModel.OpenTasksText`.
3. `ViewModels/Pages/ProjectsPageViewModel.cs`:
   - remove `SelectedNode`, `SelectedProject`, `SelectedTopic`, `IsProjectSelected`,
     `IsTopicSelected`, `IsNothingSelected`, `ShowsSelectionHint`, `SelectNodeCommand`,
     `OnSelectNode`, `Find` and the selection code of `Rebuild`;
   - `OpenTopicCommand` stays and is passed as the `Open` member of `WorkspaceNodeCommands`;
   - `NewTopicCommand` uses its parameter only (a project node, or a topic node for its project);
   - rename `_pendingSelection` to `_pendingReveal` and `SelectAfterReloadAsync` to
     `RevealAfterReloadAsync`. In `Rebuild`, after the list is rebuilt, expand the project whose id
     is `_pendingReveal` or that holds the topic with that id, then clear `_pendingReveal`;
   - expansion in `Rebuild`: before clearing `Projects`, keep two sets: the ids of all current
     projects (`known`) and the ids of the expanded ones (`expanded`). A rebuilt project is expanded
     when `known.Contains(id) ? expanded.Contains(id) : !project.Project.IsArchived`.
4. `Views/Pages/ProjectsPageView.axaml`: replace the whole content of the root by a
   `<DockPanel Margin="24">` with, docked to the top:
   - a `Grid ColumnDefinitions="*,Auto,Auto,Auto" ColumnSpacing="12" Margin="0,0,0,8"`: the
     "Projects" page title; the "Show archived" `CheckBox` (`VerticalAlignment="Center"`); an accent
     "New project" button (plus icon and text); the Refresh button;
   - the `ProgressBar` and the error `TextBlock`, unchanged.

   The remaining child is a `Panel` holding the "No project yet" block (unchanged,
   `IsVisible="{Binding IsEmpty}"`) and
   `<ScrollViewer x:Name="ProjectScroll" IsVisible="{Binding !IsEmpty}">` with
   `<ItemsControl x:Name="ProjectList" ItemsSource="{Binding Projects}" Margin="0,6">`.
5. The project template (`x:DataType="projects:ProjectNodeViewModel"`):
   ```xml
   <Border Classes="card project-tile" Classes.archived="{Binding IsArchived}" Margin="0,0,0,8" Padding="0">
     <StackPanel>
       <Grid Classes="tile-header" Background="Transparent" Margin="12" Tapped="OnProjectHeaderTapped"
             ColumnDefinitions="Auto,Auto,*,Auto,Auto,Auto" ColumnSpacing="12">
         <!-- 0 --> <ei:Icon Kind="DotsSixVertical" Size="16" VerticalAlignment="Center" IsVisible="False"
                             Foreground="{DynamicResource EnigmaForegroundSecondaryBrush}" />
         <!-- 1 --> <Button Classes="row-title" Command="{Binding ToggleExpandedCommand}"
                            AutomationProperties.Name="Expand or collapse the project">
                      <Panel>
                        <ei:Icon Kind="CaretRight" Size="14" IsVisible="{Binding !IsExpanded}" />
                        <ei:Icon Kind="CaretDown" Size="14" IsVisible="{Binding IsExpanded}" />
                      </Panel>
                    </Button>
         <!-- 2 --> <TextBlock Text="{Binding DisplayName}" FontSize="16" FontWeight="SemiBold"
                               TextTrimming="CharacterEllipsis" VerticalAlignment="Center" />
         <!-- 3 --> <TextBlock Classes="caption" Text="{Binding SummaryText}" VerticalAlignment="Center" />
         <!-- 4 --> "New topic" button: Command="{Binding Commands.NewTopic}" CommandParameter="{Binding}"
         <!-- 5 --> actions button
       </Grid>
       <StackPanel IsVisible="{Binding IsExpanded}" Margin="12,0,12,12" Spacing="8">
         <controls:MarkdownView MaxHeight="160" IsVisible="{Binding HasDescription}" Markdown="{Binding Description}" />
         <ItemsControl Classes="topic-list" ItemsSource="{Binding Topics}" IsVisible="{Binding HasTopics}"> … </ItemsControl>
         <TextBlock Classes="caption" IsVisible="{Binding !HasTopics}" Text="No topic yet" />
       </StackPanel>
     </StackPanel>
   </Border>
   ```
   - The grip icon of column 0 is hidden in this phase; PHASE06 shows it.
   - The actions button of column 5: content `<ei:Icon Kind="DotsThreeVertical" Size="16" />`,
     `AutomationProperties.Name="Project actions"`, and a
     `MenuFlyout Placement="BottomEdgeAlignedRight"` with the items of the old project context menu
     except "New topic": Edit, Move up, Move down, `{Binding ArchiveText}`, a separator, Delete. Each
     item keeps its `Command="{Binding Commands.…}"` and `CommandParameter="{Binding}"`.
6. The topic template (`x:DataType="projects:TopicNodeViewModel"`):
   ```xml
   <Border Classes="topic-row" Classes.archived="{Binding IsArchived}" Margin="0,0,0,6" Padding="12,8"
           CornerRadius="8" Background="{DynamicResource EnigmaSurfaceHighBrush}"
           DoubleTapped="OnTopicRowDoubleTapped">
     <Grid ColumnDefinitions="Auto,*,Auto,Auto,Auto,Auto" ColumnSpacing="16">
       <!-- 0 --> the hidden grip icon, as in the project header
       <!-- 1 --> <TextBlock Text="{Binding DisplayName}" TextTrimming="CharacterEllipsis" VerticalAlignment="Center" />
       <!-- 2 --> <TextBlock Classes="caption" Text="{Binding OpenTasksText}" VerticalAlignment="Center" />
       <!-- 3 --> <TextBlock Classes="caption" Text="{Binding FollowUpsText}" VerticalAlignment="Center" />
       <!-- 4 --> "Open" button: text "Open" and an ArrowRight icon,
                  Command="{Binding Commands.Open}" CommandParameter="{Binding}"
       <!-- 5 --> actions button, AutomationProperties.Name="Topic actions": Edit, Move up, Move down,
                  {Binding ArchiveText}, separator, Delete
     </Grid>
   </Border>
   ```
7. Styles of the view: remove the `TreeViewItem` and `Grid.node.archived` styles; add
   `Border.project-tile.archived` and `Border.topic-row.archived` with `Opacity` 0.55.
8. `Views/Pages/ProjectsPageView.axaml.cs`:
   - `OnProjectHeaderTapped(object? sender, TappedEventArgs e)`: return when `e.Source` is, or is
     inside, a `Button` (walk `((Visual)e.Source).GetSelfAndVisualAncestors()` up to `sender`);
     otherwise flip `IsExpanded` of the header's `ProjectNodeViewModel` data context;
   - `OnTopicRowDoubleTapped`: same `Button` guard, then run the row's `Commands.Open` with the row's
     `TopicNodeViewModel`.

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure.
- The launch check of PHASE01 passes.
- A search for `TreeView`, `GridSplitter` and `SelectedNode` in `Views/Pages/ProjectsPageView.axaml`
  and `ViewModels/Pages/ProjectsPageViewModel.cs` finds nothing.
- By inspection: every command the old tree's context menus offered is reachable from a tile or a
  topic row (New topic, Edit, Move up, Move down, Archive / Unarchive, Delete); the two actions
  buttons and the caret button have `AutomationProperties.Name`.
- By inspection of `Rebuild`: a reload keeps each known project's expanded state; a project created
  from the page is expanded after the reload.

## PHASE06 — Drag to reorder projects and topics

**Status:** TODO
**Branch:** `feature/feature-e2fc-phase06-drag-reorder`

### Steps

1. Core, create `src/Enigma.WorkTracker.Core/Services/SiblingReorder.cs`:
   ```csharp
   /// <summary>Turns a drop among the siblings shown into the offset the services' MoveAsync takes.</summary>
   public static class SiblingReorder
   {
       /// <param name="all">Every sibling in stored order, the hidden (archived) ones included.</param>
       /// <param name="shown">The siblings displayed, in the same order: a subset of <paramref name="all"/>.</param>
       /// <param name="moved">The dragged item.</param>
       /// <param name="slot">The gap it is dropped into among <paramref name="shown"/>: 0 is before the first, <c>shown.Count</c> is after the last.</param>
       /// <returns>The offset in <paramref name="all"/>; 0 when the drop moves nothing or an id is unknown.</returns>
       public static int Offset(IReadOnlyList<Guid> all, IReadOnlyList<Guid> shown, Guid moved, int slot)
   }
   ```
   Algorithm (`IndexOf` is a plain loop returning -1):
   1. `from = IndexOf(shown, moved)`, `fullFrom = IndexOf(all, moved)`; return 0 when either is -1.
   2. Clamp `slot` to `0..shown.Count`. Return 0 when `slot == from` or `slot == from + 1`.
   3. When `slot < shown.Count`: `anchor = IndexOf(all, shown[slot])`; return 0 when -1;
      `target = anchor > fullFrom ? anchor - 1 : anchor` (just before the anchor).
   4. Otherwise: `anchor = IndexOf(all, shown[^1])`; return 0 when -1;
      `target = anchor > fullFrom ? anchor : anchor + 1` (just after the last one shown).
   5. Return `target - fullFrom`.
2. Create `tests/Enigma.WorkTracker.Core.UnitTests/Services/SiblingReorderTests.cs`. With four ids
   A, B, C, D and `shown == all == [A, B, C, D]`: A to slot 2 gives 1; D to slot 0 gives -3; A to
   slot 4 gives 3; C to slot 4 gives 1; B to slot 1 and B to slot 2 give 0. With
   `all == [A, X, B, C]` and `shown == [A, B, C]`: C to slot 1 gives -1; A to slot 2 gives 2; A to
   slot 3 gives 3. An unknown `moved` gives 0. One more test applies each non-zero offset to a copy of
   `all` (remove at `fullFrom`, insert at `fullFrom + offset`) and asserts the moved id sits
   immediately before `shown[slot]`, or immediately after `shown[^1]` for the last slot.
3. Create `Views/ReorderGesture.cs`:
   ```csharp
   /// <summary>The arithmetic of dragging a row to another place of its list.</summary>
   internal static class ReorderGesture
   {
       public const double Threshold = 4;
       public const double ScrollBand = 32;
       public const double ScrollStep = 24;

       /// <summary>Whether the pointer moved far enough from where it was pressed to be dragging.</summary>
       public static bool IsDrag(Point origin, Point current)

       /// <summary>The gap a pointer is over: before the first row whose middle is below it, else after the last row.</summary>
       public static int SlotFor(double y, IReadOnlyList<(double Top, double Height)> rows)

       /// <summary>False for the two gaps around the row itself.</summary>
       public static bool Moves(int from, int slot) => slot != from && slot != from + 1;

       /// <summary>How far to scroll per tick when the pointer is within a band of an edge; 0 elsewhere.</summary>
       public static double ScrollFor(double y, double viewportHeight)
   }
   ```
   Copy the bodies from `RepositoryReorderGesture.SlotFor` and `BranchDragGesture.IsDrag`,
   `ScrollFor` and `Depth` in the reference repository.
4. Create `Views/EdgeAutoScroll.cs`: copy the reference class without its `Follow(PointerEventArgs)`
   overload, calling `ReorderGesture.ScrollFor`.
5. `ViewModels/Projects/WorkspaceNodeViewModel.cs`: add three observable `bool` properties,
   `IsDragged`, `ShowsDropBefore`, `ShowsDropAfter`.
6. `ViewModels/Pages/ProjectsPageViewModel.cs`:
   - keep the ids of all projects, in order, from the last overview: in `Rebuild`,
     `_allProjectIds = [.. overview.Projects.Select(p => p.Project.Id)];`
   - add `public async Task MoveToSlotAsync(WorkspaceNodeViewModel node, int slot)`:
     - a project: `offset = SiblingReorder.Offset(_allProjectIds, [.. Projects.Select(p => p.Id)], project.Id, slot)`;
       when it is not 0, `await _editor.MoveProjectAsync(project.Id, offset)`;
     - a topic: find its parent in `Projects` by `topic.ProjectId`;
       `offset = SiblingReorder.Offset([.. parent.Overview.Topics.Select(t => t.Topic.Id)], [.. parent.Topics.Select(t => t.Id)], topic.Id, slot)`;
       when it is not 0, `await _editor.MoveTopicAsync(topic.Id, offset)`;
     - reload when the editor returned `true`.
7. `Views/Pages/ProjectsPageView.axaml`:
   - set `IsVisible="True"` on the two grip icons;
   - wrap the project tile in a `Panel` that takes the tile's `Margin="0,0,0,8"`, and the topic row
     in a `Panel` that takes its `Margin="0,0,0,6"`. In each `Panel`, after the tile or row, add
     ```xml
     <Border Classes="insertion" VerticalAlignment="Top" Margin="0,-5,0,0" IsVisible="{Binding ShowsDropBefore}" />
     <Border Classes="insertion" VerticalAlignment="Bottom" Margin="0,0,0,-5" IsVisible="{Binding ShowsDropAfter}" />
     ```
     (`-4` instead of `-5` for topic rows);
   - on the tile and on the topic row add `Classes.dragged="{Binding IsDragged}"`;
   - styles: `Border.insertion` (`Height` 2, `CornerRadius` 1, `IsHitTestVisible` False,
     `Background` `{DynamicResource EnigmaAccentBrush}`); `Border.project-tile.dragged` and
     `Border.topic-row.dragged` with `Opacity` 0.35.
8. `Views/Pages/ProjectsPageView.axaml.cs`: port the gesture of the reference
   `RepositoriesPageView.axaml.cs` — the same four tunnel handlers (`PointerPressed`, `PointerMoved`,
   `PointerReleased`, `PointerCaptureLost`), the `KeyDown` handler on the `TopLevel` for Escape, the
   pointer capture on `ProjectList`, the `DragMove` cursor, `StopDragging` as the one way out, and
   `EdgeAutoScroll` on `ProjectScroll`. Differences:
   - The pending drag is `record PendingDrag(WorkspaceNodeViewModel Node, ItemsControl List, Point Origin)`.
   - Finding what was pressed: walk `GetSelfAndVisualAncestors()` from `e.Source`.
     - A `Button` first: nothing.
     - A `Border` with class `topic-row` whose data context is a `TopicNodeViewModel`: that topic;
       its list is the nearest `ItemsControl` ancestor with class `topic-list`.
     - A `Grid` with class `tile-header` whose data context is a `ProjectNodeViewModel`: that
       project; its list is `ProjectList`.
     - `ProjectList` itself: nothing.
   - No ghost, no dashed placeholder, no `Stack`: rows do not move during the drag. "Lifting" sets
     `Node.IsDragged = true`. Marking sets `ShowsDropBefore` on the node of the row after the gap, or
     `ShowsDropAfter` on the last row's node, and clears the flag set before.
   - The rows of a list: its realized containers ordered by `IndexFromContainer`. A row's top is
     `row.TranslatePoint(default, list)?.Y`, its height `row.Bounds.Height`. The dragged row's index
     is the index of the container whose data context is `Node`.
   - The pointer is kept in `ProjectScroll` coordinates (`_lastPointer`) and translated to the list
     with `ProjectScroll.TranslatePoint(_lastPointer, list)` each time the slot is computed, so the
     mark follows while `EdgeAutoScroll` scrolls.
   - On release, when `ReorderGesture.Moves(from, slot)`: `_ = page.MoveToSlotAsync(node, slot);`.
   - `StopDragging` also clears `IsDragged` and the drop flags.
   - Subscribe to `Projects.CollectionChanged` of the page view model while attached to the visual
     tree: a reload during a drag calls `StopDragging()`.
   - `OnProjectHeaderTapped` stays. A drag never ends in a tap: the pointer moved more than the tap
     distance.

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure, and
  `SiblingReorderTests` passes.
- The launch check of PHASE01 passes.
- By inspection of `ProjectsPageView.axaml.cs`: a press on a `Button` never starts a drag; every end
  of a drag (release, Escape, capture lost, detaching, a reload) goes through `StopDragging`; the
  Escape handler is removed from the `TopLevel` when the view is detached.
- By inspection: no call to `DragDrop.DoDragDrop` anywhere in `src/`.
- By inspection of `MoveToSlotAsync`: it calls `IWorkspaceEditor` only with a non-zero offset.

## Out of scope

- The task and follow-up editors (`FEATURE-615C`) and the kind icons (`FEATURE-8CFA`).
- Moving a topic to another project by dragging.
- Saving the expanded projects or the split position to disk.
- A floating copy of the dragged row.
- A keyboard toggle for `SettingsCardExpander`: it belongs in `Enigma.Avalonia.Desktop`.
- Edit, archive and delete buttons on the topic page.
- Virtualizing the lists.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How does the topic become a page? | `INavigationService.NavigateToAsync` with a page the rail does not list | It is what the library offers for such pages, and `OnDisappearingAsync` will give `FEATURE-615C` its unsaved-changes check | A sub-page host in the main window: the rail would keep "Projects" selected, but clicking it would do nothing and leaving would need its own guard |
| What does the rail show on the topic page? | No selected item | That is how the navigation service behaves for an unlisted page; "Projects" in the rail is then a way back | Forcing "Projects" selected: setting the selection navigates |
| Where does Back go? | Always to the Projects page | It is the topic's parent; one rule, no history to keep | A history stack: more state for one extra case (arriving from the Dashboard) |
| What is "Open in the app" for the assistant now? | The topic of the topic page while it is shown | The list has no selection; a topic page is unambiguous | The expanded project: several can be expanded |
| Default split? | Content height for a section under half, the rest to the other; half each otherwise | It covers the draft's case (an empty section takes the minimum) and the near-empty one (two tasks do not get half the screen) | Minimum only when a section is empty: one task would still take half |
| Is a manual split kept? | For that topic, until another topic is opened | Editing a task leaves the page and comes back: losing the split each time would annoy | Never kept: reset after each edit. Saved to disk: not asked |
| Project tile: `SettingsCardExpander`? | A custom tile | The header needs "New topic", a menu and the drag gesture; the control toggles on press and has no header slot | `SettingsCardExpander` with the buttons in its content: hidden while collapsed |
| How to toggle a tile? | A click anywhere on the header, plus a caret button | The draft finds a small arrow too small; the caret keeps a keyboard path | The caret only |
| Initial expansion? | A project not seen before is expanded unless archived | The topics, and their Open buttons, are visible at once, as the tree was | All collapsed: one more click per project at each start |
| Where is the project description? | Rendered at the top of the expanded tile | It was in the detail pane, which is gone | A one-line preview in the header: markdown reads badly flattened |
| Edit and Delete on a timeline card? | Two icon buttons beside the card | The card's header has no slot, and inside the content they would be hidden while collapsed | A context menu only: not discoverable |
| What does a collapsed timeline card show? | Title, then date and the start of the description | Today's card shows the same preview | Date only: the list could not be scanned |
| Expand all on which cards? | All cards of the topic | One rule; a card hidden by the search stays hidden either way | Only the cards listed |
| Drag feedback? | Faded row and an accent line in the gap | Enough to aim, and rows do not move, so the slot arithmetic stays simple with nested lists | GitClient's floating copy and dashed placeholder: a copy of an expanded project tile is as tall as its topics |
| What starts a drag? | A press on a project header or a topic row, outside any button, moved by 4 px | As in GitClient | A grip handle only: a smaller target |
| Dragging while archived items are hidden? | Allowed; the drop is converted to an offset in the full order | The services order all siblings; a pure function in Core does the conversion and is tested | Disabling drag unless "Show archived" is checked. A new move-to-index service method: two services and their interfaces for one caller |
| Topic drag across projects? | No | The draft asks to reorder | Cross-project drop: a different operation (a move) |
| Keep Move up / Move down? | Yes, in the row menus | Reordering without a pointer | Removing them |
