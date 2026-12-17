# FEATURE-71C3-PHASE03 — Topic follow-up timeline

## Summary

**Core.** `FollowUpDate.Compose` and `FollowUpDate.Format` own how a follow-up date is entered and worded:
approximate, exact or day, as `≈ d`, `g` or `d`. Both are tested.

**Timeline tab.** A selected topic gains a second tab, **Timeline**:
- New follow-up, a search box over title and description, and the count.
- One row per follow-up, newest first: the date in a fixed 150 px column, and a card with the title,
  a one-line preview, a chevron that expands the card to its rendered markdown, and Edit and Delete.
- Only expanded cards render markdown. A reload of the same topic keeps expanded cards expanded.
- Empty states: "No follow-up in this topic" with a New follow-up button, or "No follow-up matches".

**Follow-up editor dialog** (820 × 600):
- Title.
- Date, required, starting today.
- Time, starting now, with a "No time" button; disabled while "Approximate date" is checked.
- "Approximate date", with its hint.
- The `Project › Topic` list; changing it moves the follow-up.
- A markdown description with Write and Preview tabs.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Core/Domain/FollowUpDate.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/Domain/FollowUpDateTests.cs`
- `src/Enigma.WorkTracker.Desktop/Presentation/TopicOptions.cs`
- `src/Enigma.WorkTracker.Desktop/Services/IFollowUpEditorDialog.cs`, `FollowUpEditorDialog.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/FollowUpEditorViewModel.cs`, `FollowUpCardViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicTimelineViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/FollowUps/FollowUpEditorView.axaml(.cs)`

Modified:
- `src/Enigma.WorkTracker.Desktop/ViewModels/Tasks/TaskEditorViewModel.cs` (uses `TopicOptions`)
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicPaneViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml`
- `src/Enigma.WorkTracker.Desktop/Composition/ServiceCollectionExtensions.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-71C3.md` (FEATURE-71C3 is now `DONE`)

## Deviations & follow-ups

- **New shared helper.** The `Project › Topic` list now lives in `Presentation/TopicOptions.cs`. The task
  editor (PHASE02) and the follow-up editor use it, so the two lists cannot drift apart.
- **Editor dialog behaviour.** The follow-up dialog mirrors `TaskEditorDialog`: a Delete secondary button
  when editing, and the editor reopens with the service's message after a refused save.
- **Additions.** The timeline uses a `CollectionViewSource` (`CardsView`) for the search, as the task
  list does. It adds `HasNoFollowUp` and `ShowsNoMatch`, and the cards add `ToggleText` and `SearchText`.
- **Chevron.** A card without a description shows no chevron: its `ToggleCommand` cannot execute.
- **Not exercised at runtime:** the timeline and the editor dialog. The app opens on the Dashboard and
  there is no UI automation. They are covered by compiled bindings, inspection and the `FollowUpDate`
  tests.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Time of a new follow-up | The current local time to the minute, from `TimeProvider` | Plan default; seconds are dropped by the service anyway |
| Preview | Line endings replaced by spaces, then the first 240 characters | Replacing first keeps the preview on one line |
| Format of an unknown precision | `ArgumentOutOfRangeException` | A new enum value must not render silently |
| Card actions | Edit and Delete icon buttons with `AutomationProperties.Name` | The plan lists both on the card |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 403, succeeded 334, failed 0, skipped 69 (the three server contract classes).
- `FollowUpDateTests` alone: 9 tests, 0 failed. They cover each `Compose` branch, each `Format`
  precision in the invariant culture, the use of the given culture, and an unknown precision.
- **Launch check** on a new temporary home: alive after 8 s, newest log without `[ERR]`/`[FTL]`.
- **Inspection of the timeline template:** `MarkdownView Markdown="{Binding RenderedDescription}"` with
  `IsVisible="{Binding IsExpanded}"`. `RenderedDescription` is `null` while collapsed.
- **Inspection of `FollowUpEditorViewModel`:** `Precision` is read from an existing follow-up and set only
  in `ToDraft`, from the value `FollowUpDate.Compose` returns.
- §7 sweep: no doc describes the page yet, so nothing to edit.
