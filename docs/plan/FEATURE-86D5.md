# FEATURE-86D5 — Topic page split and cards

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-86d5-phase01-scrollbar-room`, `feature/feature-86d5-phase02-split-orientation`, `feature/feature-86d5-phase03-task-cards`, `feature/feature-86d5-phase04-timeline-cards`
**Run:** feature/2026-12-18-cards-packaging-release

## Objective

Make the topic page easier to read and to use:

- the list scrollbars no longer cover the items;
- the bar between the tasks and the timeline is easier to see and to grab;
- two buttons at the top choose a **side-by-side** split (tasks left, timeline right: the default) or a
  **stacked** one (tasks above, timeline below), and the bar drags in the matching direction;
- task rows become settings cards: the task's kind icon is the card's icon, a click anywhere opens the
  task, and a right click opens a context menu that replaces the "⋮" button;
- a timeline entry shows its date before its title, visible while collapsed, and its actions move to a
  context menu.

## Context & constraints

- Paths are relative to `src/Enigma.WorkTracker.Desktop/` unless they say otherwise.
- `Views/Pages/TopicPageView.axaml(.cs)`: the `SplitGrid` (three rows: tasks, splitter, timeline),
  `TopicSplit.Default` (the content-based default height split), `SplitRatio` on
  `TopicPageViewModel` (the dragged split, kept until another topic opens, never saved).
- Avalonia's Fluent `ScrollViewer` draws its vertical scrollbar **over** the content. GitClient keeps
  the content clear with the scroll viewer's `Padding`.
- **`SettingsCard`** (Enigma.Avalonia.Desktop 1.2.0, source in `C:\Dev\EnigmaLibs\Enigma.Avalonia`,
  read-only): `Header`, `Description` (strings), `IconData` (`Geometry`), `Command`,
  `CommandParameter`, `Content`. In command mode it runs its command **in `OnPointerPressed`, for any
  button**: a right click would open the task instead of a menu. Its template (`Themes/Controls/SettingsCard.axaml`):
  `Border#PART_Root` (`EnigmaSurfaceBrush`, `EnigmaBorderSubtleBrush`, thickness 1, radius 8, padding 16),
  a 40×40 icon box with a 20×20 `PathIcon`, the header (14, SemiBold) and description (12, secondary)
  with a 12-px margin on both sides, a 12×12 chevron; `:pointerover` → `EnigmaHoverBrush` /
  `EnigmaBorderBrush`, `:pressed` → `EnigmaPressedBrush`.
- **`SettingsCardExpander`** toggles on **any** press on its header, right button included.
- Settings live in Core (`src/Enigma.WorkTracker.Core/Settings/AppSettings.cs`), saved by
  `IAppSettingsStore` as camel-case JSON with enums as strings; tests in
  `tests/Enigma.WorkTracker.Core.UnitTests/Settings/JsonAppSettingsStoreTests.cs`.
- House rules (as in FEATURE-E2FC): at most four constructor parameters; no `[ObservableProperty]` /
  `[RelayCommand]`; `x:DataType` everywhere; colours through `{DynamicResource Enigma…}`; every
  icon-only button has `AutomationProperties.Name`; file-scoped usings above `namespace`; `dotnet build`
  0 warnings (XAML `AVLN` warnings included). No Desktop test project: testable logic goes to Core.

## Decisions

- The split orientation is saved in `settings.json` as `topicSplit` (`SideBySide` by default,
  `Stacked`). A file without it reads as `SideBySide`.
- The orientation buttons are two toggle buttons in the topic page header, left of Refresh: "Side by
  side" (`Columns` icon) and "Stacked" (`Rows` icon); the active one is checked.
- Side by side opens at half and half; stacked keeps today's content-based default. A dragged split is
  kept for the topic while the orientation stays; switching the orientation starts again from its
  default.
- The bar: a 16-px band that takes the pointer, with a visible 6-px rounded bar and a grip in its
  middle; it turns `EnigmaBorderBrush` under the pointer.
- The scrollbar room: `Padding="0,0,16,0"` on the page lists' scroll viewers (the topic page's two, the
  Projects page, the Dashboard and the Settings page), through one style class.
- The card is a `WorkCard` deriving from `SettingsCard`, with its own `ControlTheme` that reproduces
  the library card's look and adds a `Details` slot and an optional grip. It runs its command on a
  left-button tap (press and release in place), not on the press; any other button is left to its
  context menu. It is focusable; Enter and Space run the command.
- The task card: icon = the kind, header = the title (two lines at most), details = today's second
  line (status chip, priority, due date, requester, tags). The "mark done" check button goes: the
  context menu starts with "Mark done" (hidden for a closed task), then "Edit", the eight statuses, and
  "Delete".
- The timeline header reads `<date> · <title>`; collapsed, the description is the preview only.
  Edit and Delete move from the buttons beside the card to its context menu.

## PHASE01 — Scrollbar room and a wider split bar

**Status:** DONE
**Branch:** `feature/feature-86d5-phase01-scrollbar-room`

### Steps

1. `Styles/AppStyles.axaml`: add
   `<Style Selector="ScrollViewer.page-list"><Setter Property="Padding" Value="0,0,16,0" /></Style>`
   with a comment: the Fluent scrollbar is drawn over the content; the padding keeps the items clear.
2. Add `Classes="page-list"` to the scroll viewers of `TasksScroll`, `TimelineScroll`
   (`Views/Pages/TopicPageView.axaml`), `ProjectScroll` (`Views/Pages/ProjectsPageView.axaml`), the
   reminders list (`Views/Pages/DashboardPageView.axaml`) and the Settings page
   (`Views/Pages/SettingsPageView.axaml`). Check each page's own margins so nothing ends up doubled.
3. `Styles/AppStyles.axaml`, the split bar:
   - `GridSplitter.section-splitter`: `Background="Transparent"`, a template made of a centred
     `Border#PART_Bar` (`CornerRadius` 3, `Background` `{DynamicResource EnigmaBorderSubtleBrush}`);
   - rows (`[ResizeDirection=Rows]`): the splitter `Height` 16, the bar `Height` 6, stretched across;
     columns (`[ResizeDirection=Columns]`): `Width` 16, the bar `Width` 6, stretched down;
   - `:pointerover` and `:pressed` (dragging): the bar `EnigmaBorderBrush`.
   Keep it a `GridSplitter` (keyboard resizing comes with it).
4. `Views/Pages/TopicPageView.axaml`: the splitter takes `Classes="section-splitter"`, `Height="16"`;
   remove the 1-px line `Border`; keep the `DotsSix` grip icon over the bar's middle
   (`IsHitTestVisible="False"`, drawn above the bar, below the splitter's pointer area: put it in the
   splitter's template instead if the z-order requires).
5. `TopicPageView.axaml.cs`: `TryApplySplit` keeps subtracting the splitter's actual size.

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML included), 0 errors. `dotnet test`: no new failure.
- Launch check: start `src\Enigma.WorkTracker.Desktop\bin\Debug\net10.0\Enigma.WorkTracker.Desktop.exe`
  with `ENIGMA_WORKTRACKER_HOME` set to a new temporary folder, wait 8 s: still running; stop it; the
  newest log holds no `Error` or `Fatal` entry.
- By inspection: the five scroll viewers carry `page-list`; the splitter is 16 px with a 6-px bar.

## PHASE02 — Side-by-side or stacked split

**Status:** DONE
**Branch:** `feature/feature-86d5-phase02-split-orientation`

### Steps

1. Core, `src/Enigma.WorkTracker.Core/Settings/TopicSplitOrientation.cs`:
   `public enum TopicSplitOrientation { SideBySide, Stacked }` with summaries (tasks left and timeline
   right; tasks above the timeline). `AppSettings`: `public TopicSplitOrientation TopicSplit { get; init; } = TopicSplitOrientation.SideBySide;`
2. Tests in `JsonAppSettingsStoreTests`: `Stacked` round-trips and is written `"topicSplit": "Stacked"`;
   a file without `topicSplit` loads `SideBySide`; the defaults have `SideBySide`.
3. `ViewModels/Projects/TopicLayoutViewModel.cs`, a singleton
   `public sealed class TopicLayoutViewModel : ObservableObject`, constructor
   `(IAppSettingsStore settings, IUserFeedback feedback)`:
   - `TopicSplitOrientation Orientation` (observable, read from `settings.Current.TopicSplit`); setting
     it raises `IsSideBySide` and `IsStacked` and saves `Current with { TopicSplit = value }`; a failed
     save calls `feedback.Error("The layout could not be saved: …", exception)` and keeps the layout;
   - `bool IsSideBySide` and `bool IsStacked`, each with a setter that only acts on `true` (a checked
     toggle that is clicked again stays checked);
   - register it in `Composition/ServiceCollectionExtensions.cs`.
4. `TopicPaneViewModel` takes it as a third constructor parameter and exposes `Layout`.
5. `TopicPageViewModel`: `SplitRatio` becomes the share of the **first** section (tasks), whatever the
   orientation; it is reset to `null` when the orientation changes (subscribe to `Layout`'s
   `PropertyChanged` in the constructor; the page is a singleton).
6. `Views/Pages/TopicPageView.axaml`, header grid: two `ToggleButton`s before Refresh, bound
   `IsChecked="{Binding Pane.Layout.IsSideBySide, Mode=TwoWay}"` / `IsStacked`, icons `Columns` and
   `Rows` (16), `ToolTip.Tip` and `AutomationProperties.Name` "Tasks and timeline side by side" and
   "Tasks above the timeline". Group them (spacing 4) so they read as one switch.
7. `TopicPageView.axaml.cs`: `ApplyOrientation(TopicSplitOrientation)` rebuilds `SplitGrid`:
   - side by side: three columns (`*` MinWidth 280, `Auto`, `*` MinWidth 280), one row; the sections
     in columns 0 and 2, the splitter in column 1, `ResizeDirection="Columns"`, `Width` 16,
     `Height` NaN, stretched vertically; the grip icon `DotsSixVertical`;
   - stacked: today's three rows (MinHeight 120), `ResizeDirection="Rows"`, the grip `DotsSix`;
   - clears the other set of definitions and the other attached `Grid.Row`/`Grid.Column` values.
   Called on attach and when `Pane.Layout.Orientation` changes (unsubscribe on detach). It re-arms
   `_splitApplied` so the split is computed again.
8. `TryApplySplit`: side by side → `SplitRatio` or half and half (`TopicSplit.FromRatio(0.5)`) on the
   column definitions; stacked → today's behaviour. `OnSplitterDragCompleted` measures widths or heights
   to match the orientation.
9. Each section's search box: `Width="260"` becomes `MinWidth="160"` and `MaxWidth="260"` so a half-width
   column still shows the toolbar (check the wrap panel still wraps cleanly).
10. `README.md`, under **Concepts** or a new short **Topic page** paragraph: the two layouts and that the
    choice is remembered.

### Acceptance criteria

- `dotnet build` 0 warnings / 0 errors; `dotnet test` passes, including the three new settings tests.
- Launch check of PHASE01, with a `settings.json` holding `"topicSplit": "Stacked"` and without one.
- By inspection: the default `AppSettings` has `SideBySide`; `TopicLayoutViewModel` has two
  constructor parameters; nothing else writes `TopicSplit`.

## PHASE03 — Task cards with a context menu

**Status:** DONE
**Branch:** `feature/feature-86d5-phase03-task-cards`

### Steps

1. `Controls/WorkCard.cs`: `public class WorkCard : SettingsCard` (namespace
   `Enigma.WorkTracker.Desktop.Controls`), summary: a settings card that opens on a click and leaves the
   right click to its context menu.
   - `Details` (`StyledProperty<object?>`): an optional line under the description;
   - `ShowsGrip` (`StyledProperty<bool>`): a drag grip at the left edge;
   - constructor: `Focusable = true`; `AddHandler(TappedEvent, …)`: runs `Command` with
     `CommandParameter` when it can execute, and marks the event handled;
   - `OnPointerPressed` override that **does not call the base** (the base runs the command on any
     press): on a left press add `:pressed`, nothing else;
   - `OnKeyDown`: Enter or Space runs the command and handles the key;
   - `StyleKeyOverride` stays its own type (its theme is below).
2. `Styles/WorkCard.axaml`, a `ResourceDictionary` with `ControlTheme x:Key="{x:Type controls:WorkCard}"`:
   the library card's template (see *Context*), plus:
   - column 0: the grip (`DotsSixVertical`, 16, secondary foreground, `IsVisible` = `ShowsGrip`), then
     the 40×40 icon box;
   - the header `TextBlock#PART_HeaderText` wraps on two lines at most, with an ellipsis;
   - under the description, a `ContentPresenter#PART_Details` for `Details` (margin top 6, hidden when
     null);
   - the chevron always shown;
   - styles: `:pointerover`, `:pressed`, `:focus-visible` (border `EnigmaAccentBrush`), and
     `.muted /template/ TextBlock#PART_HeaderText` (secondary foreground).
   Merge it in `App.axaml`'s `MergedDictionaries`, after the library theme.
3. `ViewModels/Tasks/TaskRowViewModel.cs`: add `Geometry KindGeometry` (`KindIcons.GeometryOf`) and
   `string AutomationName => $"{KindLabel}: {Title}"`; drop `KindIcon` if nothing reads it any more.
4. `Views/Pages/TopicPageView.axaml`, the task template becomes a
   `controls:WorkCard` (`Margin="0,0,0,6"`) with `Header="{Binding Title}"`,
   `IconData="{Binding KindGeometry}"`, `Command="{Binding EditCommand}"`,
   `Classes.muted="{Binding IsClosed}"`, `AutomationProperties.Name="{Binding AutomationName}"`, and as
   `Details` today's `WrapPanel` of chips (status, priority, due, requester, tags) unchanged.
   Its `ContextMenu`: "Mark done" (`SetStatusCommand`, `Done`, hidden when `IsClosed`, icon `CheckCircle`),
   "Edit" (icon `PencilSimple`), a separator, the eight statuses, a separator, "Delete" (icon `Trash`).
   Remove the check button, the small kind icon and the "⋮" button with its flyout.
5. `TopicPageView.axaml.cs`: remove `OnTaskRowDoubleTapped` (a single click opens now).
6. Check by reading Avalonia's behaviour (a right release raises `ContextRequested`; the menu key and
   Shift+F10 raise it on the focused control). If the menu key does not open the card's menu, open it
   from `WorkCard.OnKeyDown` (`ContextMenu?.Open(this)`).

### Acceptance criteria

- `dotnet build` 0 warnings / 0 errors; `dotnet test`: no new failure; the launch check of PHASE01.
- A search finds no `DotsThreeVertical` and no `OnTaskRowDoubleTapped` in `TopicPageView.axaml(.cs)`.
- By inspection: `WorkCard.OnPointerPressed` never runs the command; a `Tapped` handler and Enter/Space
  do; the task card's icon is the kind's geometry.

## PHASE04 — Timeline dates and context menu

**Status:** TODO
**Branch:** `feature/feature-86d5-phase04-timeline-cards`

### Steps

1. `ViewModels/FollowUps/FollowUpCardViewModel.cs`: `HeaderText => $"{DateText} · {Title}"`;
   `Summary` → the preview while collapsed and there is a description, `null` otherwise (rename it
   `PreviewText`); `AutomationName` becomes `"{KindLabel}, {DateText}: {Title}"`.
2. `Views/Pages/TopicPageView.axaml`, the timeline template: the `SettingsCardExpander` alone
   (`Margin="0,0,0,8"`), `Header="{Binding HeaderText}"`, `Description="{Binding PreviewText}"`, with
   a `ContextMenu` holding "Edit" (`PencilSimple`) and "Delete" (`Trash`). Remove the side buttons and
   the wrapping grid.
3. A right click must not toggle the card: in `TopicPageView`, a tunnelling `PointerPressed` handler
   on `TimelineScroll` marks a press handled when it is not the left button and lands inside a
   `SettingsCardExpander` (walk the visual ancestors). The right release still opens the menu.
4. `README.md`: nothing to change unless it describes the timeline's buttons (check).

### Acceptance criteria

- `dotnet build` 0 warnings / 0 errors; `dotnet test`: no new failure; the launch check of PHASE01.
- A search finds no `PencilSimple` button and no `Trash` button left beside the timeline cards (only
  menu icons).
- By inspection: the header starts with the date; the right-press handler only handles non-left presses.

## Out of scope

- Grouping the timeline by day, or a date gutter.
- Saving a dragged split ratio to disk.
- The task and follow-up editor pages.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Use `SettingsCard` as it is? | A `WorkCard` deriving from it, with an app theme of the same look | The library card runs its command on any press, right click included, and has no room for the chips line | The library card: a right click would open the task; a hand-made `Border`: not a settings card |
| Keep the "mark done" check button? | No; "Mark done" heads the context menu | The kind icon takes the card's icon place, as asked; one right click marks done | A check button in the card's trailing slot: a button on a card meant to have none |
| Where does the timeline date go? | Before the title, in the header | One of the two places the draft offers; the header's weight makes it visible collapsed, with no extra height | Its own line in the grey description: still grey and small |
| Timeline Edit / Delete buttons? | A context menu, as for tasks and topics | The same gesture everywhere, and a half-width column needs the room | Keeping the buttons: the only list left with buttons |
| Save the orientation? | Yes, `topicSplit` in `settings.json` | A layout preference that resets at each start would be chosen again every day | Per session only |
| Where are the orientation buttons? | Topic page header, two toggles | "buttons on the top" | A setting in Settings › Appearance: far from where it matters |
| Side-by-side default split? | Half and half | The two lists are as long as the window in both columns; the content-based rule measures heights | The content-based rule on widths: meaningless |
| How wide is the bar? | 16-px band, 6-px visible bar | Clearly visible and easy to grab, still slim | A wider visible bar: takes room from the lists |
| Which scroll viewers get the room? | The page lists of the topic, Projects, Dashboard and Settings pages | The same overlap on each; one style class | Only the two lists named in the draft: the defect would stay elsewhere |
| A dragged split after switching orientation? | Back to the new orientation's default | A height share means nothing as a width share | Reusing the ratio |
