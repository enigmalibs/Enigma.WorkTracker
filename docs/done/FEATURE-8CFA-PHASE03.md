# FEATURE-8CFA-PHASE03 — Kind picker and list icons

## Summary

- **Kind picker:** both editor pages show it right under the title. It is a wrapping `ListBox` of
  chips, each an icon and its label (`ListBox.kind-picker` styles in `AppStyles.axaml`).
  - A new item starts as `General`; an existing item opens with its own kind selected.
  - `ToDraft()` of both forms sets `Kind`.
  - The forms ignore a `null` selection, so an item always has a kind.
- **Topic page:**
  - Each task row shows its kind's icon before the title, with the label as tooltip and accessible
    name.
  - Each timeline card shows its kind's icon in place of the fixed note icon. Its accessible name is
    "Kind: Title".
- **Search:** both search boxes also match the kind's label ("meeting" finds the meetings).
- **Core has no icon reference:**
  - `Presentation/KindIcons.cs` maps each kind to a `PhosphorIcon` and caches one `Geometry` per kind
    for the cards.
  - `DisplayText.Label(ActivityKind)` gives the labels.
  - `Presentation/KindOption.cs` lists the picker's 19 choices.
- **README Concepts:** lists the kinds; a follow-up has a kind too.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Desktop/Presentation/KindIcons.cs`
- `src/Enigma.WorkTracker.Desktop/Presentation/KindOption.cs`

Modified:
- `src/Enigma.WorkTracker.Desktop/Presentation/DisplayText.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Tasks/TaskEditorViewModel.cs`, `Tasks/TaskRowViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/FollowUpEditorViewModel.cs`,
  `FollowUps/FollowUpCardViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Styles/AppStyles.axaml`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TaskEditorPageView.axaml`, `FollowUpEditorPageView.axaml`,
  `TopicPageView.axaml`
- `README.md`, `docs/roadmap.md`, `docs/plan/FEATURE-8CFA.md`

## Deviations & follow-ups

- **`IconOf` lists `General => Note` explicitly**, and `_ => Note` stays as the fallback. The
  acceptance criterion asks for one line per member, and the plan's sketch left `General` to the
  default.
- **Some summaries were added beyond the plan:** `Kinds`, `KindGeometry` and `AutomationName`.
- **No unit test:** the Desktop project has no test project, and the plan names none.
- **Not tried by hand.** The launch check cannot drive the UI. Follow-up:
  - pick a kind in both editors and save;
  - reopen an item: its kind is selected;
  - see the icons in the task list and the timeline, in both themes;
  - search "meeting" in each search box;
  - move through the chips with the arrow keys.
- **Open question:** whether a `ListBox` can clear its selection while the form ignores the `null`.
  If it can, the chip would look unselected and saving would keep the last kind. Check it by hand.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where `SelectedKind` sits in each form | After the priority (task), after the title (follow-up) | Beside the fields shown next to it on the page |
| Kind label in `SearchText` | After the title | As the plan asks; the label, not the enum name, is what the user types |
| The task row's icon and title | Wrapped in a nested `Grid` in column 1 | The plan's markup; the row's three-column grid is unchanged |

## Build/test evidence

Baseline: see `docs/done/FEATURE-E378.md` (clean, strict rule).

Green on the first run, with no fix cycle:
- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 707, succeeded 631, failed 0, skipped 76 (unchanged since PHASE02).
- **Launch check:** the app was still running after 8 s. The newest log has 0 `[ERR]`/`[FTL]` lines.
- **Searches:**
  - `Enigma.Icons` in `src/Enigma.WorkTracker.Core/` (`.cs`, `.csproj`): no match.
  - `IconGeometry Note` in `Views/Pages/TopicPageView.axaml`: no match.
  - `kind-picker` matches both editor pages.
- **By inspection:**
  - `KindIcons.IconOf` and `DisplayText.Label(ActivityKind)` have one line per member, matching the
    table in the plan's *Decisions*.
  - Both forms' `InitializeAsync` select the existing item's kind; both `ToDraft()` set `Kind`.
- **§7 sweep:** the README Concepts gained the kinds (plan step 10); no other README section describes
  the lists or the search.
