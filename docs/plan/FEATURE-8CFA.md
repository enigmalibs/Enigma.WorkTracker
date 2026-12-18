# FEATURE-8CFA — Task and follow-up kinds with icons

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-8cfa-phase01-kind-domain-storage`, `feature/feature-8cfa-phase02-kind-assistant`, `feature/feature-8cfa-phase03-kind-picker-icons`
**Run:** feature/2026-12-18-feature-e378-plus-3

## Objective

Every task and every follow-up gets a **kind**: a meeting, a phone call, a visit to a client, a bug,
development work, and so on. The kind is picked from a fixed set in the editors, shown as an icon in
the task list and in the timeline, and set by the assistant when it creates items.

## Context & constraints

- Build this item after `FEATURE-E2FC` and `FEATURE-615C`: PHASE03 changes the topic page and the
  two editor pages those items create. PHASE01 and PHASE02 touch only Core and Assistant.
- **Domain** (`src/Enigma.WorkTracker.Core/Domain/`): `TaskItem`, `TaskDraft`, `FollowUp` and
  `FollowUpDraft` are records with `init` properties. `TaskService` and `FollowUpService` build the
  stored record from a validated draft and check enum values with `Enum.IsDefined`.
- **JSON store**: the domain records are serialized as they are, enums by name. A property with an
  initializer reads its default from a file that lacks it.
- **SQL store** (`src/Enigma.WorkTracker.Core/Storage/Sql/`):
  - `SqlSchema.Tables` describes the tables; `SqlSchema.Migrations` holds one migration, version 1,
    which creates them. `SchemaMigrator` runs each newer migration in one transaction, then records
    its version in `schema_version`.
  - `SqlDialect` knows `CREATE TABLE` only. Four dialects exist: SQLite, PostgreSQL, SQL Server,
    MySQL. Only SQLite runs in the default test run.
  - MySQL commits each schema statement on its own, so an interrupted migration can leave its work
    half done with the version not recorded. The test
    `AMigrationInterruptedBeforeItsVersionWasRecorded_RunsAgain` guards this for version 1: version 2
    must be safe to run again too.
  - `RowMapper` stores enums by name and throws `StorageException` for an unknown name.
    `SqlWorkTrackerStore` lists every column in the `Columns`, `Insert` and `Update` constants of
    each repository.
- **Assistant** (`src/Enigma.WorkTracker.Assistant/`): `Mcp/WorkTrackerMcpTools.cs` exposes the tools;
  each parameter's `[Description]` is what the model reads. `Tools/AssistantToolService.cs` turns
  the text arguments into drafts with `ToolParsing.ParseEnum<TEnum>(value, label)`, which ignores
  case, `_`, `-` and spaces, and lists the valid names in its error. `AssistantSystemPrompt.Text` is
  a constant.
- **Desktop**: icons come from `Enigma.Icons.Avalonia`. `<ei:Icon Kind="…">` takes a `PhosphorIcon`;
  a `SettingsCardExpander.IconData` slot takes a `Geometry`, made with
  `PhosphorIconSet.Instance.GetGlyph(icon, PhosphorWeight.Regular).ToGeometry()` (as
  `Navigation/PageNavigator.cs` does). Core must not reference the icon library.
- House rules: at most four constructor parameters; no `[ObservableProperty]` or `[RelayCommand]`;
  compiled bindings with `x:DataType`; `using` directives above the `namespace` line; `dotnet build`
  ends with 0 warnings (XAML warnings included) and 0 errors.

## Decisions

- One enum, `ActivityKind`, shared by tasks and follow-ups, with 19 members. `General` is the
  default and the value of everything created before this item.

  | Member | Label | Icon (`PhosphorIcon`) |
  |---|---|---|
  | `General` | General | `Note` |
  | `Meeting` | Meeting | `UsersThree` |
  | `PhoneCall` | Phone call | `Phone` |
  | `Email` | Email | `EnvelopeSimple` |
  | `Message` | Message | `ChatText` |
  | `ClientVisit` | Client visit | `MapPin` |
  | `Development` | Development | `Code` |
  | `Bug` | Bug | `Bug` |
  | `Repair` | Repair | `Wrench` |
  | `Test` | Test | `Flask` |
  | `Review` | Review | `Eye` |
  | `Documentation` | Documentation | `FileText` |
  | `Research` | Research | `MagnifyingGlass` |
  | `Decision` | Decision | `Gavel` |
  | `Deployment` | Deployment | `RocketLaunch` |
  | `Administrative` | Administrative | `Receipt` |
  | `Training` | Training | `GraduationCap` |
  | `Support` | Support | `Headset` |
  | `Planning` | Planning | `CalendarCheck` |

  The nineteen icon names exist in `Enigma.Icons.Phosphor` 1.0.0.
- The kind is stored by member name. In SQL it is a nullable `kind` column on `tasks` and
  `follow_ups`; `NULL` reads as `General`.
- `SqlSchema.Tables` describes the **current** schema, `kind` included. Migration 2 adds the column
  to a database that lacks it and skips a table that already has it.
- In the assistant, `kind` is a **required** argument of `create_task` and `create_follow_up`, and
  an optional one of `update_task` and `update_follow_up`.
- The picker is a list of chips, each an icon and its label, in both editor pages. The Dashboard is
  not changed.

## PHASE01 — Kind in the domain and the stores

**Status:** DONE
**Branch:** `feature/feature-8cfa-phase01-kind-domain-storage`

All paths are under `src/Enigma.WorkTracker.Core/` unless they start with `tests/`.

### Steps

1. Create `Domain/ActivityKind.cs`:
   ```csharp
   /// <summary>
   /// What a task or a follow-up is about; shown as an icon. Stored by name: never rename or remove a member.
   /// </summary>
   public enum ActivityKind
   {
       /// <summary>No specific kind; the default.</summary>
       General = 0,
       Meeting,
       PhoneCall,
       Email,

       /// <summary>A chat or text message.</summary>
       Message,

       /// <summary>On site at a client.</summary>
       ClientVisit,
       Development,
       Bug,

       /// <summary>Fixing or maintaining equipment.</summary>
       Repair,
       Test,
       Review,
       Documentation,
       Research,
       Decision,

       /// <summary>A release, an installation, a delivery.</summary>
       Deployment,

       /// <summary>A quote, an order, an invoice, paperwork.</summary>
       Administrative,
       Training,

       /// <summary>Helping someone use something.</summary>
       Support,
       Planning,
   }
   ```
2. Add `public ActivityKind Kind { get; init; } = ActivityKind.General;` to `Domain/TaskItem.cs` and
   `Domain/TaskDraft.cs` (after `Priority`), and to `Domain/FollowUp.cs` and
   `Domain/FollowUpDraft.cs` (after `Precision`).
3. `Services/TaskService.cs` and `Services/FollowUpService.cs`:
   - where the draft is validated (next to the `Enum.IsDefined` checks of status, priority and
     precision), add the error `"The kind is not valid."` when `!Enum.IsDefined(clean.Kind)`;
   - wherever a `TaskItem` or a `FollowUp` is built or updated from a draft, copy `Kind`.
   Methods that change one field with a `with` expression (`TaskService.SetStatusAsync`,
   `FollowUpService.AppendDescriptionAsync`) keep the kind without a change.
4. `Storage/Sql/Rows.cs`: add `public string? Kind { get; set; }` to `TaskItemRow` and `FollowUpRow`.
5. `Storage/Sql/RowMapper.cs`:
   - `ToRow`: `Kind = FromEnum(task.Kind)` and `Kind = FromEnum(followUp.Kind)`;
   - `ToDomain`: `Kind = ToKind(row.Kind)`;
   - add
     ```csharp
     /// <summary>A null column reads as <see cref="ActivityKind.General"/>: the row predates the kind.</summary>
     public static ActivityKind ToKind(string? value) => value is null ? ActivityKind.General : ToEnum<ActivityKind>(value);
     ```
   - add "a missing kind as General" to the class summary.
6. `Storage/Sql/SqlSchema.cs`:
   - add `Short("kind", 32, isNullable: true)` as the **last** column of `tasks` and of `follow_ups`;
   - the `SchemaMigration` record becomes
     ```csharp
     /// <summary>A column a migration adds to an existing table.</summary>
     public sealed record ColumnAddition(string Table, ColumnDefinition Column);

     /// <summary>
     /// One schema step: its statements, rendered for a dialect, then its added columns, all inside one
     /// transaction.
     /// </summary>
     public sealed record SchemaMigration(int Version, Func<SqlDialect, IReadOnlyList<string>> Statements)
     {
         /// <summary>Columns added after the statements; one the table already has is skipped.</summary>
         public IReadOnlyList<ColumnAddition> AddedColumns { get; init; } = [];
     }
     ```
   - `Migrations` gains
     ```csharp
     new SchemaMigration(2, _ => [])
     {
         AddedColumns = [Added("tasks", "kind"), Added("follow_ups", "kind")],
     },
     ```
     with
     `private static ColumnAddition Added(string table, string column) => new(table, Tables.Single(t => t.Name == table).Columns.Single(c => c.Name == column));`
   - in the summary of `Tables`, say: "The data tables as they are now, in creation order. Migration
     1 creates them; later migrations add what an older database lacks."
7. `Storage/Sql/SqlDialect.cs`: add
   ```csharp
   /// <summary>An <c>ALTER TABLE</c> statement adding a nullable column to an existing table.</summary>
   public string AddColumnStatement(string table, ColumnDefinition column)
   {
       ArgumentException.ThrowIfNullOrEmpty(table);
       ArgumentNullException.ThrowIfNull(column);
       if (!column.IsNullable || column.IsPrimaryKey)
       {
           throw new ArgumentException("Only a nullable column can be added to an existing table.", nameof(column));
       }

       return $"ALTER TABLE {table} {AddColumnKeyword} {column.Name} {TypeName(column)} NULL";
   }

   /// <summary>The words between the table and the new column.</summary>
   protected virtual string AddColumnKeyword => "ADD COLUMN";
   ```
   In `SqlServerDialect.cs`: `protected override string AddColumnKeyword => "ADD";`. Add "and the
   `ALTER TABLE … ADD` statement" to the summary of `SqlDialect`.
8. `Storage/Sql/SchemaMigrator.cs`, in the loop of `MigrateAsync`:
   - **before** `BeginTransactionAsync`, build `List<ColumnAddition> missing` with the additions of
     the migration for which `HasColumnAsync` is `false` (comment: on PostgreSQL a failed statement
     inside the transaction would abort it);
   - after the migration's statements and before the version insert, execute
     `_dialect.AddColumnStatement(addition.Table, addition.Column)` for each missing one, in the
     transaction;
   - add
     ```csharp
     // Valid on every engine and reads no row: it fails only when the column does not exist.
     private static async Task<bool> HasColumnAsync(DbConnection connection, ColumnAddition addition, CancellationToken cancellationToken)
     {
         try
         {
             string probe = $"SELECT {addition.Column.Name} FROM {addition.Table} WHERE 1 = 0";
             await connection.ExecuteAsync(new CommandDefinition(probe, cancellationToken: cancellationToken)).ConfigureAwait(false);
             return true;
         }
         catch (DbException)
         {
             return false;
         }
     }
     ```
9. `Storage/Sql/SqlWorkTrackerStore.cs`, in `SqlTaskRepository` and `SqlFollowUpRepository`: add
   `kind AS Kind` at the end of `Columns`; add `kind` to the column list and `@Kind` to the values of
   `Insert`; add `kind = @Kind` to `Update`.
10. Tests, in `tests/Enigma.WorkTracker.Core.UnitTests/`:
    - `Storage/Sql/SchemaMigratorTests.cs`: the expected version becomes 2 in the three tests that
      assert 1; `SecondRun_ChangesNothing` expects 2 rows in `schema_version`. Add:
      - `ADatabaseAtVersion1_GainsTheKindColumns`: create `tasks` and `follow_ups` with literal
        version-1 SQL (the columns of `SqlSchema` without `kind`, all `TEXT`), create
        `schema_version` with one row `1`, insert one task row; migrate; assert version 2, that
        `SELECT COUNT(*) FROM pragma_table_info('tasks') WHERE name = 'kind'` and the same for
        `follow_ups` return 1, and that the task row is still there with a `NULL` kind;
      - `AKindColumnAddedBeforeAnInterruption_IsNotAddedTwice`: the same start, then
        `ALTER TABLE tasks ADD COLUMN kind TEXT NULL` by hand; migrate; assert version 2 and that
        both tables have the column.
    - `Storage/Sql/SqlDialectTests.cs`: add `kind` to the four expected `CREATE TABLE` strings of
      `follow_ups` (last column, nullable, with the dialect's short-text type). Add one
      `AddColumn` test per dialect: SQLite gives `ALTER TABLE tasks ADD COLUMN kind TEXT NULL`, SQL
      Server gives `ALTER TABLE tasks ADD kind NVARCHAR(32) NULL`, PostgreSQL and MySQL give
      `ALTER TABLE tasks ADD COLUMN kind <their short-text type> NULL`. One test: a non-nullable
      column throws `ArgumentException`.
    - `Storage/Sql/RowMapperTests.cs`: a task and a follow-up with `Kind = PhoneCall` map to
      `"PhoneCall"` and back; a row with a `null` kind maps to `General`; a row with the kind
      `"Nope"` throws `StorageException`.
    - `Storage/WorkTrackerStoreContractTests.cs`: a task saved with `Kind = Meeting` and a follow-up
      saved with `Kind = ClientVisit` are read back with those kinds.
    - `Storage/Json/JsonWorkTrackerStoreTests.cs`: a `tasks.json` and a `follow-ups.json` written
      without a `kind` property (take the shape the store writes, and remove the property) load
      with `Kind == General`.
    - `Storage/StorageTransferServiceTests.cs`: in one existing transfer test, give a task a
      non-default kind and assert the copy has it.
    - `Services/TaskServiceTests.cs` and `Services/FollowUpServiceTests.cs`: create with a kind;
      update to another kind; `(ActivityKind)999` throws `DomainValidationException` containing
      "The kind is not valid."; `TaskService.SetStatusAsync` and
      `FollowUpService.AppendDescriptionAsync` keep the kind.
11. `README.md`, in the part about server databases (after "Enigma.WorkTracker creates its tables"):
    add "A database created by an earlier version is upgraded when the app starts."

### Acceptance criteria

- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: no failure; the new tests named in step 10
  pass.
- A search for `ActivityKind` in `src/Enigma.WorkTracker.Core/` finds the enum, the four records,
  the two services and `RowMapper.cs`.
- By inspection of `SqlWorkTrackerStore.cs`: `kind` appears in `Columns`, `Insert` and `Update` of
  the task and follow-up repositories, six places.
- By inspection of `SchemaMigrator.cs`: the probes run before the transaction begins; the
  `ALTER TABLE` statements and the version insert run inside it.
- Launch check (PowerShell, repository root): start
  `src\Enigma.WorkTracker.Desktop\bin\Debug\net10.0\Enigma.WorkTracker.Desktop.exe` with
  `ENIGMA_WORKTRACKER_HOME` set to a new temporary folder, wait 8 seconds, the process is still
  running; stop it; the newest log file holds no Error or Fatal entry. Without a display, record the
  check as not run.

## PHASE02 — Kind in the assistant

**Status:** TODO
**Branch:** `feature/feature-8cfa-phase02-kind-assistant`

All paths are under `src/Enigma.WorkTracker.Assistant/` unless they start with `tests/`.

### Steps

1. `Tools/ToolArgs.cs`: add `public string? Kind { get; init; }` to `CreateTaskArgs` and
   `CreateFollowUpArgs` (summary: "An `ActivityKind` name; null = General") and to `UpdateTaskArgs`
   and `UpdateFollowUpArgs` (summary: "An `ActivityKind` name; null = unchanged").
2. `Tools/ToolDtos.cs`: add the positional parameter `string Kind` right after `Title` in `TaskDto`
   and `FollowUpDto`. Fix every place that constructs them (the compiler lists them).
3. `Tools/AssistantToolService.cs`:
   - create: `Kind = string.IsNullOrWhiteSpace(args.Kind) ? ActivityKind.General : ToolParsing.ParseEnum<ActivityKind>(args.Kind, "kind")`;
   - update: `Kind = args.Kind is null ? existing.Kind : ToolParsing.ParseEnum<ActivityKind>(args.Kind, "kind")`;
   - both `ToDto` methods pass `task.Kind.ToString()` / `followUp.Kind.ToString()`.
4. `Mcp/WorkTrackerMcpTools.cs`:
   - add, next to `StatusHint`:
     ```csharp
     internal const string KindHint = "General, Meeting, PhoneCall, Email, Message, ClientVisit, Development, Bug, Repair, Test, Review, Documentation, Research, Decision, Deployment, Administrative, Training, Support or Planning.";
     ```
   - `create_task`: add the required parameter
     `[Description("What the task is about: " + KindHint)] string kind` right after `title`, pass
     `Kind = kind`, and insert "Always choose its kind. " after the first sentence of the tool's
     description;
   - `create_follow_up`: add
     `[Description("What happened: " + KindHint)] string kind` right after `occurredAt`, pass it, and
     insert "Always choose its kind. " after the first sentence of the description;
   - `update_task` and `update_follow_up`: add
     `[Description("The new kind: " + KindHint)] string? kind = null` as the last parameter before
     `cancellationToken`, and pass it.
   The tool count stays twenty-three.
5. `AssistantSystemPrompt.cs`, in `Text`:
   - in "The app's data", after the follow-up bullet, add:
     ```
     - Every task and every follow-up has a kind, shown as an icon in the lists: General, Meeting, PhoneCall, Email, Message (a chat or a text message), ClientVisit (on site at a client), Development, Bug, Repair (fixing or maintaining equipment), Test, Review, Documentation, Research, Decision, Deployment (a release, an installation, a delivery), Administrative (a quote, an order, an invoice, paperwork), Training, Support (helping someone use something), Planning.
     ```
   - after the section "The date of a follow-up", add a section:
     ```
     The kind of a task or a follow-up
     - Always set kind when you create a task or a follow-up. Choose what the item is about. For a task, it is the work to do: "call the supplier" is PhoneCall, "go and fix the printer at the client's" is Repair, "write the import module" is Development, "prepare Monday's meeting" is Meeting. For a follow-up, it is what happened: a call is PhoneCall, a visit is ClientVisit, a bug that appeared is Bug, a choice that was made is Decision.
     - Use General only when no other kind fits. When you update an item, leave its kind unchanged unless the user asks or the item became something else.
     ```
6. Tests, in `tests/Enigma.WorkTracker.Assistant.UnitTests/`:
   - `Tools/AssistantToolServiceTests.cs`:
     - `create_task` with `Kind = "phone_call"` returns a DTO whose `Kind` is `"PhoneCall"` and
       stores a task of that kind;
     - without `Kind` the DTO says `"General"`;
     - `Kind = "nope"` throws `AssistantToolException` whose message contains `Meeting`;
     - `update_task` without `Kind` keeps the kind, and with `Kind = "Bug"` changes it;
     - the same create and update cases for follow-ups.
   - `Mcp/WorkTrackerMcpServerTests.cs`: the tool count is still 23; add `kind` to the arguments of
     every existing call of `create_task` and `create_follow_up`; assert that the input schema of
     those two tools lists `kind` among its `required` properties.
   - a test that `WorkTrackerMcpTools.KindHint` contains every name of
     `Enum.GetNames<ActivityKind>()`;
   - `AssistantSystemPromptTests.cs`: a test that `AssistantSystemPrompt.Text` contains every name
     of `Enum.GetNames<ActivityKind>()`.
7. `README.md`, section **Assistant**, list "What it can do": add
   "- choose the kind of each task and follow-up it creates (a meeting, a phone call, a bug…);".

### Acceptance criteria

- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: no failure; the tests of step 6 pass.
- By inspection of `WorkTrackerMcpTools.cs`: `kind` has no default value in `create_task` and
  `create_follow_up`, and has `= null` in the two update tools.
- By inspection of `AssistantSystemPrompt.cs`: `Text` is still one constant, with no interpolation.
- A search for `ActivityKind` in `src/Enigma.WorkTracker.Assistant/` finds
  `AssistantToolService.cs` only.

## PHASE03 — Kind picker and list icons

**Status:** TODO
**Branch:** `feature/feature-8cfa-phase03-kind-picker-icons`

All paths are under `src/Enigma.WorkTracker.Desktop/`.

### Steps

1. `Presentation/DisplayText.cs`: add `public static string Label(ActivityKind kind)` with the
   labels of the table in *Decisions*, and `_ => kind.ToString()`.
2. Create `Presentation/KindIcons.cs`:
   ```csharp
   /// <summary>The icon of each kind (a presentation concern, kept out of Core).</summary>
   public static class KindIcons
   {
       private static readonly Dictionary<ActivityKind, Geometry> Geometries = [];

       public static PhosphorIcon IconOf(ActivityKind kind) => kind switch
       {
           ActivityKind.Meeting => PhosphorIcon.UsersThree,
           // … one line per member, from the table in Decisions …
           _ => PhosphorIcon.Note,
       };

       /// <summary>The icon as a geometry, for an <c>IconData</c> slot; made once per kind. UI thread only.</summary>
       public static Geometry GeometryOf(ActivityKind kind)
       {
           if (!Geometries.TryGetValue(kind, out Geometry? geometry))
           {
               geometry = PhosphorIconSet.Instance.GetGlyph(IconOf(kind), PhosphorWeight.Regular).ToGeometry();
               Geometries[kind] = geometry;
           }

           return geometry;
       }
   }
   ```
   (`using Avalonia.Media; using Enigma.Icons.Avalonia; using Enigma.Icons.Phosphor;`)
3. Create `Presentation/KindOption.cs`:
   ```csharp
   /// <summary>One choice of the kind picker.</summary>
   public sealed record KindOption(ActivityKind Kind, string Label, PhosphorIcon Icon)
   {
       /// <summary>Every kind, in the enum's order.</summary>
       public static IReadOnlyList<KindOption> All { get; } =
           [.. Enum.GetValues<ActivityKind>().Select(kind => new KindOption(kind, DisplayText.Label(kind), KindIcons.IconOf(kind)))];
   }
   ```
4. `ViewModels/Tasks/TaskEditorViewModel.cs` and `ViewModels/FollowUps/FollowUpEditorViewModel.cs`:
   - `public IReadOnlyList<KindOption> Kinds => KindOption.All;`
   - ```csharp
     public KindOption? SelectedKind
     {
         get;
         set
         {
             // A list box may clear its selection; the form always has a kind.
             if (value is not null)
             {
                 SetProperty(ref field, value);
             }
         }
     } = KindOption.All[0];
     ```
   - `InitializeAsync`: for an existing item, `SelectedKind = Kinds.First(option => option.Kind == existing.Kind);`
   - `ToDraft()`: `Kind = SelectedKind?.Kind ?? ActivityKind.General`.
5. `Styles/AppStyles.axaml`: add
   ```xml
   <!-- The kind picker: a wrapping row of selectable chips. -->
   <Style Selector="ListBox.kind-picker">
     <Setter Property="Background" Value="Transparent" />
     <Setter Property="Padding" Value="0" />
   </Style>
   <Style Selector="ListBox.kind-picker ListBoxItem">
     <Setter Property="Padding" Value="10,6" />
     <Setter Property="MinHeight" Value="0" />
     <Setter Property="CornerRadius" Value="8" />
   </Style>
   ```
6. `Views/Pages/TaskEditorPageView.axaml` and `Views/Pages/FollowUpEditorPageView.axaml`: in the
   form `StackPanel`, right after the Title editor, add (with
   `xmlns:presentation="using:Enigma.WorkTracker.Desktop.Presentation"`):
   ```xml
   <StackPanel Spacing="4">
     <TextBlock Classes="caption" Text="Kind" />
     <ListBox Classes="kind-picker"
              ItemsSource="{Binding Form.Kinds}"
              SelectedItem="{Binding Form.SelectedKind, Mode=TwoWay}"
              ScrollViewer.HorizontalScrollBarVisibility="Disabled"
              AutomationProperties.Name="Kind">
       <ListBox.ItemsPanel>
         <ItemsPanelTemplate>
           <WrapPanel Orientation="Horizontal" ItemSpacing="6" LineSpacing="6" />
         </ItemsPanelTemplate>
       </ListBox.ItemsPanel>
       <ListBox.ItemTemplate>
         <DataTemplate x:DataType="presentation:KindOption">
           <StackPanel Orientation="Horizontal" Spacing="6">
             <ei:Icon Kind="{Binding Icon}" Size="16" VerticalAlignment="Center" />
             <TextBlock Text="{Binding Label}" VerticalAlignment="Center" />
           </StackPanel>
         </DataTemplate>
       </ListBox.ItemTemplate>
     </ListBox>
   </StackPanel>
   ```
7. `ViewModels/Tasks/TaskRowViewModel.cs`: add `PhosphorIcon KindIcon` (`KindIcons.IconOf(task.Kind)`)
   and `string KindLabel` (`DisplayText.Label(task.Kind)`); add the lower-cased label to
   `SearchText`.
8. `ViewModels/FollowUps/FollowUpCardViewModel.cs`: add `Geometry KindGeometry`
   (`KindIcons.GeometryOf(followUp.Kind)`), `string KindLabel` and
   `string AutomationName => $"{KindLabel}: {Title}"`; add the lower-cased label to `SearchText`.
9. `Views/Pages/TopicPageView.axaml`:
   - task row, first line: put the title button in a
     `Grid ColumnDefinitions="Auto,*" ColumnSpacing="8"` with, in column 0,
     ```xml
     <ei:Icon Kind="{Binding KindIcon}" Size="16" VerticalAlignment="Top" Margin="0,2,0,0"
              Foreground="{DynamicResource EnigmaForegroundSecondaryBrush}"
              ToolTip.Tip="{Binding KindLabel}" AutomationProperties.Name="{Binding KindLabel}" />
     ```
   - timeline card: `IconData="{Binding KindGeometry}"` in place of `{ei:IconGeometry Note}`, and
     `AutomationProperties.Name="{Binding AutomationName}"`.
10. `README.md`, **Concepts**:
    - in the Task bullet, add "a kind" to the fields, and a sub-bullet:
      "Kinds: `General`, `Meeting`, `PhoneCall`, `Email`, `Message`, `ClientVisit`, `Development`,
      `Bug`, `Repair`, `Test`, `Review`, `Documentation`, `Research`, `Decision`, `Deployment`,
      `Administrative`, `Training`, `Support` and `Planning`. The kind is shown as an icon.";
    - in the Follow-up bullet, say it has "a date, a kind, a title and a markdown description" and
      that the kinds are those of a task.

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure.
- The launch check of PHASE01 passes.
- By inspection of `KindIcons.IconOf` and `DisplayText.Label(ActivityKind)`: one line per member of
  `ActivityKind`, matching the table in *Decisions*.
- A search for `Enigma.Icons` in `src/Enigma.WorkTracker.Core/` finds nothing.
- A search for `IconGeometry Note` in `Views/Pages/TopicPageView.axaml` finds nothing.
- By inspection: both editor pages hold the picker; `ToDraft()` of both forms sets `Kind`; opening
  an existing item selects its kind.

## Out of scope

- Kinds defined by the user, or a different set for tasks and for follow-ups.
- Filtering or grouping the lists by kind, in the app or in `list_tasks` / `list_follow_ups`.
- The kind on the Dashboard's reminders.
- A colour per kind.
- Guessing the kind of the items that already exist: they stay `General` until edited.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One set of kinds or two? | One enum for tasks and follow-ups | The draft's two lists overlap ("kinda same"); one vocabulary means one picker, one icon table and one list for the assistant | `TaskKind` and `FollowUpKind`: two near-identical lists to keep in step |
| Which kinds? | The 19 of the table | The draft's examples (meeting, phone call, client visit, bug, repair, develop, email) plus the usual rest of a working week, inside its "10 to 20" | Fewer: every item would end up `General`. `Idea`: already a task status, two meanings for one word in the assistant's tools |
| Nullable or a default? | Non-nullable, default `General` | Every list row has an icon; no null handling in the UI | A nullable kind: a "no icon" case in every template |
| Icons in Core? | No: Core has the enum, Desktop maps it to labels and icons | Core stays free of UI packages, as labels already are | A `PhosphorIcon` stored with the item |
| How to add the SQL column safely? | A structured "add column if missing" step, probed with `SELECT kind … WHERE 1 = 0` before the transaction | One code path for the four engines, testable on SQLite, and safe to run again after an interruption on MySQL | `ADD COLUMN IF NOT EXISTS`: PostgreSQL only. A catalog query per engine: four untested SQL texts |
| Does `SqlSchema.Tables` include `kind`? | Yes: it is the current schema | A new database gets the column from its first `CREATE TABLE`, and one definition says what a table looks like | Freezing `Tables` at version 1: the definition would lack a column that exists |
| A `NULL` kind in SQL? | Reads as `General` | Rows written before the upgrade have no value | A backfilling `UPDATE` in the migration: one more statement per engine for the same result |
| An unknown kind name in the data? | `StorageException`, as for the other enums | The same rule everywhere | Falling back to `General`: it would hide a damaged row |
| `kind` required for the assistant? | Required on the two create tools, optional on the two update tools | The draft wants the assistant to set it; a required argument cannot be forgotten | Optional with a default: the model can skip it and everything becomes `General` |
| How does the assistant know how to choose? | The names in the tool descriptions, and a short section with examples in the system prompt | The descriptions are read at each call; the examples settle the ambiguous cases | Names only: "prepare a meeting" could go either way |
| Picker control? | A `ListBox` of chips with icon and label, wrapping | Single selection, arrow keys and accessibility come with the control; the label teaches the icon | Icon-only buttons: quick, but the meaning is a tooltip away. A `ComboBox`: two clicks |
| Where in the editor? | Right after the title | It is the second thing one knows about an item | At the bottom of the form |
| The search boxes and the kind? | The kind's label is searched too | Typing "meeting" finds the meetings, for one line of code | A kind filter: not asked |
| The Dashboard? | Unchanged | The draft says its display is right | A kind icon on reminders |
