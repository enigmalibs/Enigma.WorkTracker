# FEATURE-BAD1 — Dashboard kind icons, no startup alert

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-bad1-phase01-dashboard-kind-icons`, `feature/feature-bad1-phase02-no-startup-warning`
**Run:** feature/2026-12-18-dashboard-kind-icons-release

## Objective

On the Dashboard, each reminder's icon becomes its task's **kind** (General, Meeting, Phone call, …:
the 19 `ActivityKind` icons) instead of the reason icon (warning circle, calendar, prohibit, flag, …).
The severity colour stays on the new icon: red for Critical, orange for High. And because the Dashboard
already shows what is overdue, the app no longer raises the "N overdue items need your attention."
InfoBar warning at startup.

## Context & constraints

- `ReminderItemViewModel` maps `ReminderKind` → `PhosphorIcon`; `DashboardPageView.axaml` binds it to
  an `ei:Icon` with the `critical` (`EnigmaErrorBrush`) and `high` (`EnigmaWarningBrush`) classes.
- `Reminder` (Core) is computed by `ReminderCalculator` from a `TaskItem`, never stored, and does not
  carry the task's `ActivityKind` (`TaskItem.Kind`, FEATURE-8CFA). Its only constructor calls are the
  calculator and the `ReminderFilterTests.New` helper.
- `KindIcons.IconOf(ActivityKind)` and `DisplayText.Label(ActivityKind)` (Desktop/Presentation) are the
  kind's icon and label everywhere else (topic task cards, the kind picker).
- The startup warning lives in `DashboardPageViewModel.ReloadAsync`, behind the `_loadedOnce` flag,
  through `IUserFeedback.Warning`. Nothing else uses `_loadedOnce`.
- The assistant maps `Reminder` to `ReminderDto` (`get_reminders`); that contract stays as it is.
- No Desktop test project exists; Core tests are xUnit v3 on Microsoft.Testing.Platform. Warnings are
  errors (`TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`).

## Decisions

- `Reminder` gains a last positional parameter `ActivityKind TaskKind`, set from `task.Kind` by the
  calculator. (`Kind` already names the `ReminderKind`, hence `TaskKind`.)
- The Dashboard icon is `KindIcons.IconOf(reminder.TaskKind)`; the reason-to-icon switch goes.
- The `critical` / `high` classes stay on the icon; Medium and Low keep the default foreground.
- The icon carries the kind label as its tooltip and automation name.
- The startup warning is removed outright, with `_loadedOnce`; no setting.

## PHASE01 — Task kind icons on the dashboard

**Status:** DONE
**Branch:** `feature/feature-bad1-phase01-dashboard-kind-icons`

### Steps

1. `Core/Reminders/Reminder.cs`: add `ActivityKind TaskKind` as the last positional parameter, with
   its `<param>` doc ("The kind of the task, e.g. a meeting or a phone call.").
2. `ReminderCalculator.Calculate`: pass `task.Kind`.
3. Tests: `ReminderFilterTests.New` passes a kind; `ReminderCalculatorTests` gains a theory showing
   the reminder carries the task's kind (e.g. `Meeting`, `PhoneCall`, `General`) whatever the rule.
4. `ReminderItemViewModel`: `Icon` becomes `KindIcons.IconOf(reminder.TaskKind)`; add `KindLabel`
   (`DisplayText.Label(reminder.TaskKind)`); drop the `ReminderKind` switch and its now-unused usings.
5. `DashboardPageView.axaml`: the item's `ei:Icon` keeps `Kind="{Binding Icon}"` and the
   `Classes.critical` / `Classes.high` bindings, and gains `ToolTip.Tip="{Binding KindLabel}"` and
   `AutomationProperties.Name="{Binding KindLabel}"`.

### Acceptance criteria

- A reminder carries its task's `ActivityKind` (new Core test, green).
- The Dashboard item icon is the kind's icon (the same one the topic cards show); Critical items draw
  it in `EnigmaErrorBrush`, High items in `EnigmaWarningBrush`, others in the default foreground.
- Hovering the icon shows the kind label; its automation name is the kind label.
- `dotnet build` 0 warnings / 0 errors; `dotnet test`: no failure the run's baseline did not have.

## PHASE02 — No overdue InfoBar at startup

**Status:** TODO
**Branch:** `feature/feature-bad1-phase02-no-startup-warning`

### Steps

1. `DashboardPageViewModel.ReloadAsync`: remove the first-load block that calls
   `_feedback.Warning("… overdue item(s) need your attention.")`, and the `_loadedOnce` field.
2. Keep the Overdue tile and its red count (`HasOverdue`): they are the Dashboard's own signal.

### Acceptance criteria

- No code path raises the "overdue items need your attention" warning (`grep` finds no such text).
- The Overdue tile still counts overdue reminders and turns red when there is one.
- `dotnet build` 0 warnings / 0 errors; `dotnet test`: no failure the run's baseline did not have.

## Out of scope

- The assistant's `ReminderDto` (no task kind added to the `get_reminders` result).
- A setting to bring the startup warning back.
- Icons elsewhere (topic cards, follow-ups) — already kind icons.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How does the Dashboard learn a task's kind? | `Reminder.TaskKind`, set by `ReminderCalculator` | The calculator already holds the task; the reminder stays self-contained for the filter and the view | A store lookup per reminder in the VM (duplicate data access); an `init` property (hides it from the positional contract) |
| Which icon per kind? | `KindIcons.IconOf` | One icon per kind across the app (topic cards, kind picker) | A Dashboard-specific mapping |
| Keep a reason icon too? | No; the Detail text keeps the reason | The request replaces the icon; two icons crowd the row | A second, smaller reason badge |
| Severity colour | The existing `critical` / `high` classes, on the new icon | As asked; no new style | Colouring the whole card |
| Accessibility of the icon | Tooltip and automation name = kind label | The icon alone says nothing to a screen reader; matches `TaskRowViewModel.AutomationName` | No label |
| Startup warning | Removed, with `_loadedOnce` | The user does not want it; the Overdue tile already signals it | A Settings toggle (gold-plating) |
| Assistant `ReminderDto` | Unchanged | Not requested; keeps the MCP tool contract stable | Adding `TaskKind` to the DTO |
| One phase or two? | Two | Two independent behaviours, each a small reviewable commit | One commit mixing both |
